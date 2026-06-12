using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// Marker on any ground collider that should behave as off-road (grass/sand/mud).
    /// The kart's ground probe looks for this and clamps top speed accordingly — unless a
    /// boost is active, which already overrides the surface clamp.
    /// </summary>
    public class OffRoadSurface : MonoBehaviour
    {
        [Tooltip("Top-speed multiplier on this surface. Negative = use KartStats.defaultOffRoadMultiplier.")]
        public float multiplier = -1f;

        public float GetMultiplier(KartStats stats)
        {
            if (multiplier >= 0f) return Mathf.Clamp01(multiplier);
            return stats != null ? stats.defaultOffRoadMultiplier : 0.45f;
        }
    }
}
