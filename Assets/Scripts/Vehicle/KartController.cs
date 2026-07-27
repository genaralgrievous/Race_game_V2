using System;
using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// Arcade kart physics + the drift / mini-turbo skill loop — the mechanical heart
    /// of the game and the first system worth prototyping.
    ///
    /// Feel comes from a few deliberate choices:
    ///  * Forward speed is an explicit scalar with an immediate accel curve, not organic
    ///    force accumulation.
    ///  * Each physics step the velocity is rebuilt from (forward * speed) plus a damped
    ///    sideways remainder. High "grip" kills the sideways part fast; a drift lowers
    ///    grip so the kart slides through the corner.
    ///  * We seed from the Rigidbody's post-collision velocity, so wall/kart contacts
    ///    inject a sideways "bump" that grip then bleeds off — a momentum penalty, not a
    ///    spin-out.
    ///
    /// Drift loop: hop (R) -> while still holding R, steer past a threshold to commit to a
    /// drift -> hold to build charge through Blue/Orange/Purple tiers -> release R to fire
    /// a mini-turbo whose speed and duration scale with the tier reached.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class KartController : MonoBehaviour
    {
        public enum DriftPhase { None, Drifting }

        [Header("Tuning")]
        public KartStats stats;

        [Tooltip("Engine class scalar (50/100/150/200cc). Multiplies max speed & accel.")]
        public float SpeedClassMultiplier = 1f;

        [Header("Character / weight class (set by KartCharacter)")]
        public float topSpeedMult = 1f;
        public float accelMult = 1f;
        public float handlingMult = 1f;

        [Header("Power-up tuning")]
        public float starTopSpeedMult = 1.3f;   // Star: blazing fast + immune
        public float shrinkTopSpeedMult = 0.55f; // Lightning shrink: slow + small
        public float trickBoostSpeed = 30f;      // jump-pad aerial trick landing boost
        public float trickBoostDuration = 0.9f;

        [Header("Ground / ride")]
        public LayerMask groundMask = ~0;
        [Tooltip("How far below the kart's origin we probe for ground.")]
        public float groundProbeDistance = 2f;
        public float groundProbeRadius = 0.35f;
        [Tooltip("Resting height of the kart's origin above the ground contact point.")]
        public float rideHeight = 0.35f;

        // ---- Input source (any IKartInput: human, AI, ghost replay) ----
        IKartInput _input;

        // ---- Cached / runtime ----
        Rigidbody _rb;
        float _forwardSpeed;          // signed scalar speed along facing
        float _verticalVel;           // managed vertical velocity (hop + gravity + ground-stick)
        bool _grounded;               // is there ground within probe range below us
        float _groundContactY;
        Vector3 _groundNormal = Vector3.up;
        bool _airborne;               // true from a hop until we land
        bool _justLanded;

        DriftPhase _phase = DriftPhase.None;
        bool _driftArmed;             // hopped & still holding R: a steer will start the drift
        int _driftDir;                // -1 / +1, locked at drift start
        float _driftCharge;           // seconds held in current drift
        int _driftTier;               // 0 = none, 1..N = tier index

        float _boostTimer;
        float _boostSpeed;
        float _hitTimer;               // >0 while spun out by a hazard (banana/shell)
        float _invincibleTimer;        // >0 while a Star is active (immune + faster)
        float _shrinkTimer;            // >0 while shrunk by a Lightning bolt (slow + small)
        bool _trickWindow, _trickDone; // jump-pad aerial-trick state
        float _zoneSurface = 1f;       // off-road volumes (SurfaceZone) via SetSurfaceMultiplier
        float _groundSurface = 1f;     // off-road detected under the wheels (OffRoadSurface marker)

        bool _prevDriftHeld;
        float _collisionSpeedScrub;   // queued forward-speed loss from a collision

        // ---- Events for VFX / UI / audio / AI (decoupled, fire-and-forget) ----
        public event Action OnHop;
        public event Action<bool> OnDriftStateChanged;   // entered / exited drift
        public event Action<int> OnDriftTierChanged;     // 0..N
        public event Action<int> OnMiniTurbo;            // tier index that fired
        public event Action OnHit;                       // spun out by a hazard
        public event Action<bool> OnInvincibleChanged;   // Star on/off (for VFX)
        public event Action<bool> OnShrinkChanged;       // shrunk on/off (for VFX)
        public event Action OnTrick;                     // aerial trick landed mid-air

        // ---- Read-only state for everything else to query ----
        public float Speed => _forwardSpeed;
        public float NormalizedSpeed => stats != null
            ? Mathf.Clamp01(_forwardSpeed / (stats.maxSpeed * Mathf.Max(0.01f, SpeedClassMultiplier)))
            : 0f;
        public bool IsGrounded => _grounded && !_airborne;
        public bool IsDrifting => _phase == DriftPhase.Drifting;
        public int DriftTier => _driftTier;
        public bool IsBoosting => _boostTimer > 0f;
        public float LastSteer { get; private set; } // last frame's steer input, for wheel visuals
        public bool ItemHeldInput { get; private set; } // last frame's item button, for the item holder
        public bool IsStunned => _hitTimer > 0f;
        public bool IsInvincible => _invincibleTimer > 0f; // Star active
        public bool IsShrunk => _shrinkTimer > 0f;         // Lightning shrink active

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.constraints = RigidbodyConstraints.FreezeRotation; // we drive yaw ourselves
            _rb.useGravity = false;                                // manual gravity (hops, anti-grav later)
            _input = GetComponent<IKartInput>() as IKartInput;
        }

        /// <summary>Lets a spawner inject a non-MonoBehaviour input (AI, ghost replay).</summary>
        public void SetInput(IKartInput input) => _input = input;

        void FixedUpdate()
        {
            if (stats == null) return;
            float dt = Time.fixedDeltaTime;

            KartInputState k = _input != null ? _input.Read() : default;
            LastSteer = k.Steer;
            ItemHeldInput = k.ItemHeld;
            if (_hitTimer > 0f) _hitTimer -= dt;
            if (_invincibleTimer > 0f) { _invincibleTimer -= dt; if (_invincibleTimer <= 0f) OnInvincibleChanged?.Invoke(false); }
            if (_shrinkTimer > 0f) { _shrinkTimer -= dt; if (_shrinkTimer <= 0f) OnShrinkChanged?.Invoke(false); }
            bool driftPressed = k.DriftHeld && !_prevDriftHeld;
            bool driftReleased = !k.DriftHeld && _prevDriftHeld;

            GroundCheck();
            TryHop(k, driftPressed);
            // Jump-pad aerial trick: tap the drift button while airborne in the trick window.
            if (_airborne && _trickWindow && driftPressed && !_trickDone) { _trickDone = true; OnTrick?.Invoke(); }
            UpdateVertical(dt);
            if (_justLanded && _trickWindow)
            {
                if (_trickDone) ApplyBoost(trickBoostSpeed, trickBoostDuration); // reward a landed trick
                _trickWindow = false; _trickDone = false;
            }
            ResolveDrift(k, driftReleased, dt);
            UpdateForwardSpeed(k, dt);
            ApplySteering(k, dt);
            ComposeVelocity();

            _prevDriftHeld = k.DriftHeld;
        }

        // ----------------------------------------------------------------------

        void GroundCheck()
        {
            Vector3 origin = _rb.position + Vector3.up * 0.1f;
            if (Physics.SphereCast(origin, groundProbeRadius, Vector3.down,
                    out RaycastHit hit, groundProbeDistance, groundMask, QueryTriggerInteraction.Ignore))
            {
                _grounded = true;
                _groundContactY = hit.point.y;
                _groundNormal = hit.normal;
                var off = hit.collider.GetComponentInParent<OffRoadSurface>();
                _groundSurface = off != null ? off.GetMultiplier(stats) : 1f;
            }
            else
            {
                _grounded = false;
                _groundNormal = Vector3.up;
                _groundSurface = 1f;
            }
        }

        void TryHop(KartInputState k, bool driftPressed)
        {
            if (driftPressed && !_airborne && _grounded && _forwardSpeed > 1f && _hitTimer <= 0f)
            {
                _verticalVel = stats.hopForce;
                _airborne = true;
                _driftArmed = true; // holding R through the hop arms a drift
                OnHop?.Invoke();
            }
        }

        void UpdateVertical(float dt)
        {
            _justLanded = false;
            float targetY = _groundContactY + rideHeight;

            if (_airborne)
            {
                _verticalVel -= stats.gravity * dt;
                float nextY = _rb.position.y + _verticalVel * dt;
                if (_verticalVel <= 0f && _grounded && nextY <= targetY)
                {
                    _airborne = false;
                    _justLanded = true;
                }
            }

            if (!_airborne)
            {
                if (_grounded)
                {
                    // Stick to ride height (also lets the kart follow gentle slopes).
                    _verticalVel = Mathf.Clamp((targetY - _rb.position.y) / dt, -6f, 6f);
                }
                else
                {
                    // Drove off an edge with no ground beneath: fall.
                    _verticalVel -= stats.gravity * dt;
                }
            }
        }

        void ResolveDrift(KartInputState k, bool driftReleased, float dt)
        {
            // Spun out: no drifting.
            if (_hitTimer > 0f)
            {
                if (_phase == DriftPhase.Drifting) EndDrift(applyBoost: false);
                _driftArmed = false;
                return;
            }

            // Disarm / end on release.
            if (driftReleased)
            {
                if (_phase == DriftPhase.Drifting) EndDrift(applyBoost: true);
                _driftArmed = false;
            }

            // Commit to a drift: armed, grounded, holding R, steering, moving.
            if (_driftArmed && _phase == DriftPhase.None && IsGrounded && k.DriftHeld
                && Mathf.Abs(k.Steer) >= stats.minSteerToDrift && _forwardSpeed > 2f)
            {
                _phase = DriftPhase.Drifting;
                _driftDir = (int)Mathf.Sign(k.Steer);
                _driftCharge = 0f;
                SetDriftTier(0);
                OnDriftStateChanged?.Invoke(true);
            }

            // Build charge while drifting; releasing throttle also ends it.
            if (_phase == DriftPhase.Drifting)
            {
                _driftCharge += dt;
                int tier = TierForCharge(_driftCharge);
                if (tier != _driftTier) SetDriftTier(tier);
                if (k.Throttle <= 0.01f) EndDrift(applyBoost: true);
            }
        }

        int TierForCharge(float charge)
        {
            int tier = 0;
            var tiers = stats.miniTurboTiers;
            for (int i = 0; i < tiers.Length; i++)
                if (charge >= tiers[i].chargeTime) tier = i + 1;
            return tier;
        }

        void SetDriftTier(int tier)
        {
            _driftTier = tier;
            OnDriftTierChanged?.Invoke(tier);
        }

        void EndDrift(bool applyBoost)
        {
            if (applyBoost && _driftTier > 0)
            {
                MiniTurboTier t = stats.miniTurboTiers[_driftTier - 1];
                ApplyBoost(t.boostSpeed, t.boostDuration);
                OnMiniTurbo?.Invoke(_driftTier);
            }
            _phase = DriftPhase.None;
            _driftCharge = 0f;
            SetDriftTier(0);
            OnDriftStateChanged?.Invoke(false);
        }

        void UpdateForwardSpeed(KartInputState k, float dt)
        {
            // Spun out: bleed to a stop, ignore throttle.
            if (_hitTimer > 0f)
            {
                _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, 0f, stats.braking * 1.5f * dt);
                return;
            }

            float classMax = stats.maxSpeed * SpeedClassMultiplier * topSpeedMult;
            if (_invincibleTimer > 0f) classMax *= starTopSpeedMult;      // Star: blazing fast
            else if (_shrinkTimer > 0f) classMax *= shrinkTopSpeedMult;   // shrunk: crawl

            float target;
            if (_boostTimer > 0f)
            {
                target = _boostSpeed * SpeedClassMultiplier; // boost overrides off-road (per spec)
                _boostTimer -= dt;
            }
            else if (k.Brake > 0.01f && _forwardSpeed <= 0.5f)
            {
                target = -stats.reverseSpeed * k.Brake; // reverse only once nearly stopped
            }
            else
            {
                // Star ignores off-road; everyone else is clamped by the surface.
                float surface = _invincibleTimer > 0f ? 1f : Mathf.Min(_zoneSurface, _groundSurface);
                target = classMax * k.Throttle * surface;
            }

            float rate;
            if (k.Brake > 0.01f && _forwardSpeed > 0f) rate = stats.braking;
            else if (Mathf.Abs(target) > Mathf.Abs(_forwardSpeed)) rate = stats.acceleration * SpeedClassMultiplier * accelMult;
            else rate = stats.braking * 0.5f; // gentle coast-down

            _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, target, rate * dt);

            if (_collisionSpeedScrub > 0f)
            {
                _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, 0f, _collisionSpeedScrub);
                _collisionSpeedScrub = 0f;
            }
        }

        void ApplySteering(KartInputState k, float dt)
        {
            // Spun out: whip the kart around.
            if (_hitTimer > 0f)
            {
                _rb.MoveRotation(_rb.rotation * Quaternion.AngleAxis(540f * dt, Vector3.up));
                return;
            }

            float yaw;
            if (_phase == DriftPhase.Drifting)
            {
                yaw = DriftYaw(k, dt);
            }
            else
            {
                float authority = Mathf.Clamp01(Mathf.Abs(_forwardSpeed) / 3f);
                float hiSpeed = Mathf.Lerp(1f, stats.steerSpeedFalloff,
                                           Mathf.Clamp01(Mathf.Abs(_forwardSpeed) / Mathf.Max(0.01f, stats.maxSpeed)));
                float dir = _forwardSpeed >= 0f ? 1f : -1f;
                yaw = k.Steer * stats.turnRate * handlingMult * authority * hiSpeed * dir * dt;
            }

            _rb.MoveRotation(_rb.rotation * Quaternion.AngleAxis(yaw, Vector3.up));
        }

        /// <summary>
        /// Closed-loop drift steering. Instead of spinning the body at a fixed rate and
        /// hoping grip produces a sane slip angle, we pick a *target* slip angle and rotate
        /// the heading to hold that angle relative to the kart's actual velocity. As the
        /// velocity curves through the corner the heading tracks it, so the drift sustains
        /// along the apex; any slip beyond the target is actively corrected, so the kart
        /// settles at a predictable angle instead of spinning out.
        /// </summary>
        float DriftYaw(KartInputState k, float dt)
        {
            Vector3 planarVel = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);

            // Too slow to define a heading yet (drift just started / nearly stopped):
            // swing toward the drift with a capped rate so an angle can establish.
            if (planarVel.sqrMagnitude < 1f)
                return _driftDir * stats.driftTurnRate * dt;

            Vector3 velDir = planarVel.normalized;

            // Target slip angle: base + live steer (into the drift widens, countersteer tightens),
            // clamped so it can never reach a spin-out.
            float steerInto = k.Steer * _driftDir;                 // +1 into the drift, -1 countersteer
            float targetAngle = stats.driftTargetAngle + steerInto * stats.driftSteerAngle;
            targetAngle = Mathf.Clamp(targetAngle, 0f, stats.driftMaxAngle);

            // Where the nose should point: velocity rotated by the target slip, in the drift's sense.
            Vector3 desiredFwd = Quaternion.AngleAxis(_driftDir * targetAngle, Vector3.up) * velDir;

            // Rotate the heading toward that target, proportional to error, capped by driftTurnRate.
            float headingErr = Vector3.SignedAngle(transform.forward, desiredFwd, Vector3.up);
            float yaw = headingErr * Mathf.Clamp01(stats.driftAngleResponse * handlingMult * dt);
            float cap = stats.driftTurnRate * dt;
            return Mathf.Clamp(yaw, -cap, cap);
        }

        void ComposeVelocity()
        {
            Vector3 v = _rb.linearVelocity;                 // seed from post-collision velocity
            Vector3 planar = new Vector3(v.x, 0f, v.z);

            Vector3 forward = transform.forward;
            Vector3 right = transform.right;

            float gripFactor = _phase == DriftPhase.Drifting ? stats.driftGrip : stats.grip;
            Vector3 sideways = Vector3.Project(planar, right);
            Vector3 retainedSide = sideways * (1f - gripFactor);

            Vector3 newPlanar = forward * _forwardSpeed + retainedSide;
            _rb.linearVelocity = new Vector3(newPlanar.x, _verticalVel, newPlanar.z);
        }

        // ---- Public seams used by the track layer (boost pads, off-road volumes) ----

        /// <summary>Boost pad / mushroom / mini-turbo: snap toward a higher target speed.</summary>
        public void ApplyBoost(float speed, float duration)
        {
            _boostSpeed = Mathf.Max(speed, Mathf.Abs(_forwardSpeed));
            _boostTimer = Mathf.Max(_boostTimer, duration);
        }

        /// <summary>Hit by a hazard (banana/shell): spin out and stop for a moment.
        /// A Star makes you immune.</summary>
        public void ApplyHit(float duration)
        {
            if (_invincibleTimer > 0f) return; // Star: invincible
            _hitTimer = Mathf.Max(_hitTimer, duration);
            _boostTimer = 0f;
            OnHit?.Invoke();
        }

        /// <summary>Star power-up: invincible, immune to everything, and blazing fast.</summary>
        public void ApplyStar(float duration)
        {
            bool was = _invincibleTimer > 0f;
            _invincibleTimer = Mathf.Max(_invincibleTimer, duration);
            _hitTimer = 0f; _shrinkTimer = 0f; // a Star cleanses spin-out and shrink
            if (!was) OnInvincibleChanged?.Invoke(true);
        }

        /// <summary>Lightning bolt: shrink, slow to a crawl for a while. Stars are immune.</summary>
        public void ApplyShrink(float duration)
        {
            if (_invincibleTimer > 0f) return;
            bool was = _shrinkTimer > 0f;
            _shrinkTimer = Mathf.Max(_shrinkTimer, duration);
            if (!was) OnShrinkChanged?.Invoke(true);
        }

        /// <summary>Boost-pad ramp: launch into the air and open the aerial-trick window.</summary>
        public void Launch(float upForce)
        {
            _verticalVel = Mathf.Max(_verticalVel, upForce);
            _airborne = true;
            _trickWindow = true;
            _trickDone = false;
        }

        /// <summary>Off-road volumes call this to clamp top speed; 1 = normal road.</summary>
        public void SetSurfaceMultiplier(float multiplier) => _zoneSurface = Mathf.Clamp01(multiplier);

        void OnCollisionEnter(Collision c)
        {
            // Star steamrolls any kart it touches.
            var otherKart = c.collider.GetComponentInParent<KartController>();
            if (_invincibleTimer > 0f && otherKart != null && otherKart != this)
                otherKart.ApplyHit(1.2f);

            // Light knockable props (cones, boxes) shove aside without costing speed.
            if (c.rigidbody != null && c.rigidbody.mass < 20f) return;

            // Arcade bump: lose forward speed proportional to how head-on the contact was.
            Vector3 n = c.GetContact(0).normal;
            float headOn = Mathf.Clamp01(Vector3.Dot(-transform.forward, n));
            _collisionSpeedScrub = Mathf.Max(_collisionSpeedScrub, headOn * Mathf.Abs(_forwardSpeed) * 0.5f);
        }

        void OnDrawGizmosSelected()
        {
            if (_rb == null && !Application.isPlaying) return;
            Vector3 p = Application.isPlaying ? _rb.position : transform.position;
            Gizmos.color = IsGrounded ? Color.green : Color.red;
            Gizmos.DrawWireSphere(p + Vector3.up * 0.1f + Vector3.down * groundProbeDistance, groundProbeRadius);
        }
    }
}
