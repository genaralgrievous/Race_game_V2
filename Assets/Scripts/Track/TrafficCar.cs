using System.Collections.Generic;
using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// A civilian car that endlessly drives the circuit the WRONG way — classic
    /// kart-racer traffic hazard. It rides the same central spline the racers use
    /// (parameter t decreasing, so it comes at the pack head-on), holding a fixed
    /// lane offset plus a gentle sway so it feels driven rather than railed.
    ///
    /// The body is a kinematic Rigidbody moved with MovePosition, so karts collide
    /// with it like a wall (the controller's momentum scrub applies) and on top of
    /// that any kart it touches is stunned for a few seconds via the same
    /// <see cref="KartController.ApplyHit"/> path bananas use. A per-kart cooldown
    /// makes one crash cost one stun, not a machine-gun of them while overlapping.
    /// Stars are immune (ApplyHit already ignores invincible karts).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class TrafficCar : MonoBehaviour
    {
        public TrackPath path;

        [Tooltip("Progress around the loop (0..1). Decreases over time: traffic drives opposite to race direction.")]
        public float t;
        [Tooltip("Cruise speed in m/s. Keep well below kart top speed so it reads as dodgeable scenery, not a rival.")]
        public float speed = 11f;
        [Tooltip("Sideways offset from the track centerline (its lane).")]
        public float lateralOffset = 3f;
        [Tooltip("Extra sideways sway (m) so the car drifts about its lane a little.")]
        public float swayAmplitude = 0.5f;
        public float swayFrequency = 0.35f;
        [Tooltip("World Y the car's wheels sit at (the road surface height).")]
        public float rideY = 0.06f;

        [Header("Impact")]
        [Tooltip("How long a kart is stunned when it hits this car (seconds).")]
        public float stunDuration = 2.5f;
        public float perKartCooldown = 3f;

        /// <summary>Live traffic registry so AI drivers can cheaply glance for cars to dodge.</summary>
        public static readonly List<TrafficCar> All = new();

        Rigidbody _rb;
        float _swayPhase;

        readonly Dictionary<KartController, float> _lastStun = new();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.isKinematic = true;
            // Kinematic bodies can't use sweep-based continuous detection; speculative
            // contacts keep fast karts from tunneling through us.
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            _swayPhase = lateralOffset * 7.31f + t * 40f; // stable, per-car desync
        }

        void FixedUpdate()
        {
            if (path == null || !path.IsValid) return;

            float len = Mathf.Max(1f, path.Length());
            t = Mathf.Repeat(t - (speed / len) * Time.fixedDeltaTime, 1f);

            float sway = Mathf.Sin((Time.fixedTime + _swayPhase) * swayFrequency * 2f * Mathf.PI) * swayAmplitude;
            Vector3 pos = path.SamplePosition(t) + path.SampleRight(t) * (lateralOffset + sway);
            pos.y = rideY;

            Vector3 facing = -path.SampleTangent(t); // nose pointing against race direction
            _rb.MovePosition(pos);
            _rb.MoveRotation(Quaternion.LookRotation(facing, Vector3.up));
        }

        void OnCollisionEnter(Collision c)
        {
            var kart = c.collider.GetComponentInParent<KartController>();
            if (kart == null) return;
            if (_lastStun.TryGetValue(kart, out float last) && Time.time - last < perKartCooldown) return;
            _lastStun[kart] = Time.time;
            kart.ApplyHit(stunDuration);
        }
    }
}
