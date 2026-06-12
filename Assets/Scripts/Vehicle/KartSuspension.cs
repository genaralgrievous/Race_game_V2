using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// FOUNDATION LAYER of the arcade kart physics — raycast suspension + surface-normal
    /// alignment + the custom gravity they depend on. This decouples the kart from
    /// "realistic" wheel physics so it can drive up banked walls, slopes, and loops with
    /// absolute control over its orientation (no flipping).
    ///
    /// How it works each physics step:
    ///  1. Cast rays straight down from N probe points (4 corners by default).
    ///  2. SUSPENSION: a Hooke's-law spring (springStrength) minus a damper (damperStrength)
    ///     pushes the body up toward <see cref="hoverHeight"/>, so it floats instead of
    ///     resting on a collider.
    ///  3. GRAVITY: when grounded, gravity points along -up (INTO the surface) so the spring
    ///     has something to push against and the kart sticks to banks/loops. When airborne,
    ///     gravity becomes a stronger straight-down pull for snappy, non-floaty arcs.
    ///  4. ALIGNMENT: average the hit normals and Slerp the kart's up-vector onto it, so the
    ///     body smoothly rotates to match the track surface.
    ///
    /// The Rigidbody hovers and never lets its collider touch the track — use a SPHERE or
    /// CAPSULE collider (for wall/kart bumps only) and keep the visual model as a child so it
    /// inherits the aligned rotation. The full drive/drift/collision layers build on top of
    /// the orientation and <see cref="IsGrounded"/>/<see cref="GroundNormal"/> this exposes.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class KartSuspension : MonoBehaviour
    {
        [Header("Suspension probes")]
        [Tooltip("Local-space ray origins. 4 corners by default; use one (0,0,0) for a single center ray.")]
        public Vector3[] probeOffsets =
        {
            new Vector3(-0.6f, 0f,  0.9f), // front-left
            new Vector3( 0.6f, 0f,  0.9f), // front-right
            new Vector3(-0.6f, 0f, -0.9f), // rear-left
            new Vector3( 0.6f, 0f, -0.9f), // rear-right
        };
        [Tooltip("Target float height: how far the probe origins hover above the ground.")]
        public float hoverHeight = 0.6f;
        [Tooltip("Ray length. Past this distance the kart counts as airborne. Keep > hoverHeight.")]
        public float maxSuspensionLength = 1.2f;
        [Tooltip("Layers treated as drivable ground. EXCLUDE the kart's own layer.")]
        public LayerMask groundMask = ~0;

        [Header("Spring (Hooke's law)")]
        [Tooltip("Spring constant k. Higher = stiffer, snaps to ride height faster (too high = bouncy).")]
        public float springStrength = 150f;
        [Tooltip("Damping c. Absorbs the spring's bounce. Too low = oscillates; too high = sluggish.")]
        public float damperStrength = 15f;

        [Header("Surface alignment")]
        [Tooltip("How fast the kart rotates to match the surface normal (Slerp rate). Higher = snappier on banks.")]
        public float alignSpeed = 9f;
        [Tooltip("In the air, how fast it returns to upright.")]
        public float airborneAlignSpeed = 3f;

        [Header("Custom gravity")]
        [Tooltip("Base gravity acceleration (presses into the surface when grounded).")]
        public float gravityStrength = 25f;
        [Tooltip("Gravity is multiplied by this when airborne for a heavy, snappy fall.")]
        public float airborneGravityMultiplier = 2.5f;

        [Header("Minimal test drive (placeholder — replace with the full controller)")]
        public bool readKeyboard = true;
        public float acceleration = 25f;
        public float maxSpeed = 22f;
        public float turnRate = 120f;
        [Tooltip("Sideways grip: fraction of lateral velocity removed each step (0..1).")]
        [Range(0f, 1f)] public float grip = 0.9f;

        [Header("Debug")]
        public bool drawProbeRays = true;

        // ---- Exposed state for the layers built on top (drive, drift, AI, items) ----
        public bool IsGrounded { get; private set; }
        public Vector3 GroundNormal { get; private set; } = Vector3.up;

        // Drive intent — set these from the real controller / AI; or let readKeyboard fill them.
        [HideInInspector] public float SteerInput;
        [HideInInspector] public float ThrottleInput;

        Rigidbody _rb;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = false;                                  // we apply custom gravity
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            // We dictate orientation via MoveRotation; freezing rotation stops collisions
            // from tumbling the kart while still allowing MoveRotation to steer it.
            _rb.constraints = RigidbodyConstraints.FreezeRotation;
        }

        void Update()
        {
            if (!readKeyboard) return;
            float s = (Key(KeyCode.D) || Key(KeyCode.RightArrow) ? 1f : 0f)
                    - (Key(KeyCode.A) || Key(KeyCode.LeftArrow) ? 1f : 0f);
            float t = (Key(KeyCode.W) || Key(KeyCode.UpArrow) ? 1f : 0f)
                    - (Key(KeyCode.S) || Key(KeyCode.DownArrow) ? 1f : 0f);
            SteerInput = s;
            ThrottleInput = t;
        }

        static bool Key(KeyCode k) => Input.GetKey(k);

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Vector3 up = transform.up;

            // ---- 1. Probe the ground from each corner ----
            int hits = 0;
            float compressionSum = 0f;
            Vector3 normalSum = Vector3.zero;

            foreach (var local in probeOffsets)
            {
                Vector3 origin = transform.TransformPoint(local);
                if (Physics.Raycast(origin, -up, out RaycastHit hit, maxSuspensionLength, groundMask, QueryTriggerInteraction.Ignore))
                {
                    hits++;
                    compressionSum += hoverHeight - hit.distance; // + = compressed (too low)
                    normalSum += hit.normal;
                    if (drawProbeRays) Debug.DrawLine(origin, hit.point, Color.green);
                }
                else if (drawProbeRays)
                {
                    Debug.DrawRay(origin, -up * maxSuspensionLength, Color.red);
                }
            }

            bool grounded = hits > 0;
            IsGrounded = grounded;
            GroundNormal = grounded ? (normalSum / hits).normalized : Vector3.up;

            // ---- 2. Suspension spring (Hooke) + damper, applied along up ----
            if (grounded)
            {
                float avgCompression = compressionSum / hits;
                float upVelocity = Vector3.Dot(up, _rb.linearVelocity);
                float springAccel = avgCompression * springStrength - upVelocity * damperStrength;
                _rb.AddForce(up * springAccel, ForceMode.Acceleration);
            }

            // ---- 3. Custom gravity ----
            if (grounded)
                _rb.AddForce(-up * gravityStrength, ForceMode.Acceleration);            // into the surface
            else
                _rb.AddForce(Vector3.down * gravityStrength * airborneGravityMultiplier, // heavy snappy fall
                             ForceMode.Acceleration);

            // ---- 4. Surface-normal alignment (Slerp up -> normal), preserving heading ----
            float rate = grounded ? alignSpeed : airborneAlignSpeed;
            Quaternion toSurface = Quaternion.FromToRotation(transform.up, GroundNormal) * _rb.rotation;
            Quaternion aligned = Quaternion.Slerp(_rb.rotation, toSurface, 1f - Mathf.Exp(-rate * dt));

            // ---- 5. Steering yaw around the (aligned) local up ----
            float yaw = SteerInput * turnRate * dt;
            _rb.MoveRotation(aligned * Quaternion.AngleAxis(yaw, Vector3.up));

            // ---- 6. Minimal drive + grip (placeholder for the full movement layer) ----
            if (grounded)
            {
                Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, GroundNormal).normalized;
                _rb.AddForce(fwd * (ThrottleInput * acceleration), ForceMode.Acceleration);

                // Kill sideways slide for predictable cornering (drift will modulate this later).
                Vector3 right = transform.right;
                Vector3 lateral = Vector3.Project(_rb.linearVelocity, right);
                _rb.AddForce(-lateral * grip, ForceMode.VelocityChange);

                // Clamp planar speed.
                Vector3 planar = Vector3.ProjectOnPlane(_rb.linearVelocity, GroundNormal);
                if (planar.magnitude > maxSpeed)
                {
                    Vector3 vertical = _rb.linearVelocity - planar;
                    _rb.linearVelocity = planar.normalized * maxSpeed + vertical;
                }
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Application.isPlaying && IsGrounded ? Color.green : Color.yellow;
            if (probeOffsets == null) return;
            foreach (var local in probeOffsets)
            {
                Vector3 origin = transform.TransformPoint(local);
                Gizmos.DrawSphere(origin, 0.06f);
                Gizmos.DrawLine(origin, origin - transform.up * maxSuspensionLength);
            }
            // Ride-height ring marker.
            Gizmos.color = Color.cyan;
            foreach (var local in probeOffsets)
            {
                Vector3 origin = transform.TransformPoint(local);
                Gizmos.DrawWireCube(origin - transform.up * hoverHeight, new Vector3(0.12f, 0.01f, 0.12f));
            }
        }
    }
}
