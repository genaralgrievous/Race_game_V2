using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// CPU driver. Implements <see cref="IKartInput"/> so it feeds the SAME physics the
    /// player uses — no special-case AI movement. It reads the track spline, aims at a
    /// speed-scaled look-ahead point (offset to a personal racing line), eases the throttle
    /// for upcoming curvature, and hops into a drift through sharp sustained corners to
    /// bank a mini-turbo on exit.
    /// </summary>
    [RequireComponent(typeof(KartController))]
    public class AIKartInput : MonoBehaviour, IKartInput
    {
        public TrackPath path;
        KartController _kart;

        [Header("Driving line")]
        [Tooltip("Sideways offset from the centerline (meters). Spread cars across the road.")]
        public float lineOffset = 0f;
        public float lookaheadBase = 9f;
        public float lookaheadPerSpeed = 0.55f;

        [Header("Skill")]
        [Range(0f, 1f)] public float skill = 0.9f;     // throttle commitment in corners
        [Tooltip("Throttle floor in the sharpest corners (0..1).")]
        public float minCornerThrottle = 0.55f;
        public float steerSharpness = 28f;             // deg of aim error => full steer

        [Header("Drift")]
        public bool useDrift = true;
        public float driftEnterAngle = 42f;            // corner sharpness to start drifting (deg)
        public float driftExitAngle = 22f;             // hysteresis: stop below this
        public float driftMinSpeed = 9f;

        [Header("Traffic avoidance")]
        public bool avoidTraffic = true;
        [Tooltip("How far ahead (m) an oncoming car registers as a threat.")]
        public float dodgeDistance = 24f;
        [Tooltip("Lateral distance (m) under which a car ahead forces a swerve.")]
        public float dodgeWidth = 2.8f;

        bool _cornering;
        KartItemHolder _holder;
        float _itemTimer;

        void Awake()
        {
            _kart = GetComponent<KartController>();
            _holder = GetComponent<KartItemHolder>();
        }

        public KartInputState Read()
        {
            var s = new KartInputState { Throttle = 1f };
            if (path == null || !path.IsValid || _kart == null) return s;
            if (_kart == null) _kart = GetComponent<KartController>();

            Vector3 pos = transform.position;
            float myT = path.NearestT(pos, 96);
            float speed = Mathf.Max(0f, _kart.Speed);
            float lookFrac = (lookaheadBase + speed * lookaheadPerSpeed) / path.Length();

            // Aim point on our personal line.
            float aimT = myT + lookFrac;
            Vector3 target = path.SamplePosition(aimT) + path.SampleRight(aimT) * lineOffset;

            Vector3 fwd = transform.forward; fwd.y = 0f;

            // Oncoming traffic: shove the aim point sideways, away from any car about to
            // cross our nose. Skill-independent — even beginners dodge a bus head-on.
            if (avoidTraffic)
            {
                float dodge = 0f;
                foreach (var car in TrafficCar.All)
                {
                    if (car == null) continue;
                    Vector3 rel = car.transform.position - pos;
                    float ahead = Vector3.Dot(rel, fwd);
                    if (ahead < 2f || ahead > dodgeDistance) continue;
                    float side = Vector3.Dot(rel, transform.right);
                    if (Mathf.Abs(side) > dodgeWidth) continue;
                    // The closer to dead-ahead, the harder the push toward the free side.
                    dodge += (dodgeWidth - Mathf.Abs(side)) * (side >= 0f ? -1f : 1f);
                }
                if (dodge != 0f) target += transform.right * Mathf.Clamp(dodge, -3.2f, 3.2f);
            }

            Vector3 to = target - pos; to.y = 0f;
            float aimError = Vector3.SignedAngle(fwd, to, Vector3.up);
            s.Steer = Mathf.Clamp(aimError / steerSharpness, -1f, 1f);

            // Upcoming curvature: how much the spline bends between near and far look-ahead.
            Vector3 tanNear = path.SampleTangent(myT + lookFrac * 0.25f);
            Vector3 tanFar = path.SampleTangent(myT + lookFrac * 1.6f);
            float corner = Vector3.Angle(tanNear, tanFar);

            float cornerT = Mathf.Clamp01((corner - 12f) / 70f);
            s.Throttle = Mathf.Lerp(1f, minCornerThrottle, cornerT) * Mathf.Lerp(0.85f, 1f, skill);

            // Drift through sharp, sustained corners (hysteresis avoids on/off chatter).
            if (useDrift && speed > driftMinSpeed)
            {
                if (!_cornering && corner > driftEnterAngle) _cornering = true;
                else if (_cornering && corner < driftExitAngle) _cornering = false;
            }
            else _cornering = false;

            // Holding the drift button across hop->land->drift, then releasing, fires the
            // mini-turbo automatically via the controller's edge detection.
            s.DriftHeld = _cornering;

            // Use whatever item we're holding after a short, randomized delay.
            if (_holder != null && _holder.Current != ItemType.None)
            {
                _itemTimer -= Time.fixedDeltaTime;
                if (_itemTimer <= 0f) { s.ItemHeld = true; _itemTimer = Random.Range(0.6f, 2.2f); }
            }
            else _itemTimer = 0.4f;

            return s;
        }
    }
}
