using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// The track's central spline — a closed Catmull-Rom curve through control points.
    /// This is the "spine" the whole game leans on: AI driving lines, race-position /
    /// lap tracking, Lakitu out-of-bounds rescue, and (later) homing-item navigation all
    /// read from here rather than doing expensive pathfinding.
    ///
    /// Parameter <c>t</c> runs 0..1 around the loop, increasing in the driving direction
    /// (control points are stored in race order).
    /// </summary>
    public class TrackPath : MonoBehaviour
    {
        [Tooltip("Control points in LOCAL space, in driving order. Do NOT duplicate the first point; the loop closes automatically.")]
        public Vector3[] points = new Vector3[0];

        public int Count => points != null ? points.Length : 0;
        public bool IsValid => Count >= 4;

        float _cachedLength = -1f;

        Vector3 P(int i)
        {
            int n = points.Length;
            i = ((i % n) + n) % n;                 // wrap (closed loop)
            return transform.TransformPoint(points[i]);
        }

        /// <summary>World-space position at loop parameter t in [0,1).</summary>
        public Vector3 SamplePosition(float t)
        {
            int n = points.Length;
            if (n == 0) return transform.position;
            if (n < 4) return P(Mathf.RoundToInt(Mathf.Repeat(t, 1f) * n));

            float ft = Mathf.Repeat(t, 1f) * n;
            int i = Mathf.FloorToInt(ft);
            float u = ft - i;
            return CatmullRom(P(i - 1), P(i), P(i + 1), P(i + 2), u);
        }

        /// <summary>Normalized world-space forward direction at parameter t.</summary>
        public Vector3 SampleTangent(float t)
        {
            const float d = 0.0008f;
            Vector3 dir = SamplePosition(t + d) - SamplePosition(t - d);
            return dir.sqrMagnitude > 1e-6f ? dir.normalized : transform.forward;
        }

        /// <summary>Right vector (lateral, toward the outside-right of travel) at t.</summary>
        public Vector3 SampleRight(float t) => Vector3.Cross(Vector3.up, SampleTangent(t)).normalized;

        /// <summary>Approximate total length, cached.</summary>
        public float Length(int samples = 600)
        {
            if (_cachedLength > 0f) return _cachedLength;
            if (!IsValid) return 0f;
            float len = 0f;
            Vector3 prev = SamplePosition(0f);
            for (int i = 1; i <= samples; i++)
            {
                Vector3 cur = SamplePosition(i / (float)samples);
                len += Vector3.Distance(prev, cur);
                prev = cur;
            }
            _cachedLength = len;
            return len;
        }

        /// <summary>
        /// Parameter t of the closest point on the spline to a world position.
        /// Coarse scan then a local refine — good enough for position tracking & AI.
        /// </summary>
        public float NearestT(Vector3 world, int coarse = 128)
        {
            if (!IsValid) return 0f;
            float bestT = 0f, bestSqr = float.MaxValue;
            for (int i = 0; i < coarse; i++)
            {
                float t = i / (float)coarse;
                float sqr = (SamplePosition(t) - world).sqrMagnitude;
                if (sqr < bestSqr) { bestSqr = sqr; bestT = t; }
            }
            // Refine around the best coarse sample.
            float step = 1f / coarse;
            for (int r = 0; r < 6; r++)
            {
                step *= 0.5f;
                float a = (SamplePosition(bestT - step) - world).sqrMagnitude;
                float b = (SamplePosition(bestT + step) - world).sqrMagnitude;
                if (a < bestSqr) { bestSqr = a; bestT -= step; }
                else if (b < bestSqr) { bestSqr = b; bestT += step; }
            }
            return Mathf.Repeat(bestT, 1f);
        }

        public void InvalidateLength() => _cachedLength = -1f;

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float u)
        {
            float u2 = u * u, u3 = u2 * u;
            return 0.5f * (
                2f * p1 +
                (-p0 + p2) * u +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * u3);
        }

        void OnDrawGizmos()
        {
            if (!IsValid) return;
            Gizmos.color = Color.yellow;
            Vector3 prev = SamplePosition(0f);
            for (int i = 1; i <= 200; i++)
            {
                Vector3 cur = SamplePosition(i / 200f);
                Gizmos.DrawLine(prev, cur);
                prev = cur;
            }
            Gizmos.color = Color.cyan;
            foreach (var p in points) Gizmos.DrawSphere(transform.TransformPoint(p), 1.5f);
        }
    }
}
