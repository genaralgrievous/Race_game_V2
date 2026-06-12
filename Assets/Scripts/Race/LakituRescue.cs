using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// The "Lakitu" safety net from the spec. If a car falls off the world, strays too far
    /// from the track spline, or gets stuck against geometry for too long, it is lifted back
    /// onto the nearest point of the spline, re-aimed down the track, and its momentum zeroed.
    /// </summary>
    [RequireComponent(typeof(KartController))]
    [RequireComponent(typeof(Rigidbody))]
    public class LakituRescue : MonoBehaviour
    {
        public TrackPath path;
        public float maxDistanceFromSpline = 22f;
        public float minHeight = -8f;
        public float stuckSpeed = 1.2f;
        public float stuckSeconds = 3.5f;
        public float rideHeight = 0.4f;

        Rigidbody _rb;
        KartController _kart;
        float _stuckTimer;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _kart = GetComponent<KartController>();
        }

        void FixedUpdate()
        {
            if (path == null || !path.IsValid) return;

            bool offWorld = transform.position.y < minHeight;

            float t = path.NearestT(transform.position, 96);
            float distFromLine = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(path.SamplePosition(t).x, 0f, path.SamplePosition(t).z));
            bool offTrack = distFromLine > maxDistanceFromSpline;

            // "Stuck" = trying to move (throttle implied) but barely going anywhere.
            if (Mathf.Abs(_kart.Speed) < stuckSpeed) _stuckTimer += Time.fixedDeltaTime;
            else _stuckTimer = 0f;
            bool stuck = _stuckTimer > stuckSeconds;

            if (offWorld || offTrack || stuck)
                Rescue(t);
        }

        void Rescue(float t)
        {
            Vector3 pos = path.SamplePosition(t) + Vector3.up * rideHeight;
            Vector3 fwd = path.SampleTangent(t);

            _rb.position = pos;
            _rb.rotation = Quaternion.LookRotation(fwd, Vector3.up);
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            _stuckTimer = 0f;
        }
    }
}
