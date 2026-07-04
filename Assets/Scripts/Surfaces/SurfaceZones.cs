using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// Off-road volume. While a kart's hitbox overlaps this trigger, its top speed is
    /// clamped to a crawl (grass/sand/mud) — unless a boost state is active, which the
    /// controller already lets override the surface clamp. This is a thin seam onto the
    /// future track layer; real tracks will paint this via physics materials instead of
    /// per-patch trigger boxes, but the kart-facing contract is identical.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SurfaceZone : MonoBehaviour
    {
        [Tooltip("Top-speed multiplier while inside (0..1). <0 uses the kart's default off-road value.")]
        [Range(-1f, 1f)] public float speedMultiplier = -1f;

        void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        void OnTriggerEnter(Collider other) => Apply(other, enter: true);
        void OnTriggerExit(Collider other) => Apply(other, enter: false);

        void Apply(Collider other, bool enter)
        {
            var kart = other.GetComponentInParent<KartController>();
            if (kart == null) return;

            if (!enter)
            {
                kart.SetSurfaceMultiplier(1f);
                return;
            }

            float m = speedMultiplier >= 0f
                ? speedMultiplier
                : (kart.stats != null ? kart.stats.defaultOffRoadMultiplier : 0.45f);
            kart.SetSurfaceMultiplier(m);
        }
    }

    /// <summary>
    /// Dash panel. On entry, instantly applies a temporary forward-velocity boost —
    /// the same code path a mushroom or mini-turbo uses.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BoostPad : MonoBehaviour
    {
        public float boostSpeed = 32f;
        public float boostDuration = 1.2f;

        void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            var kart = other.GetComponentInParent<KartController>();
            if (kart != null) kart.ApplyBoost(boostSpeed, boostDuration);
        }
    }

    /// <summary>
    /// Ramp / jump pad. Launches the kart into the air and opens the aerial-trick window —
    /// tap the drift button mid-flight, then a clean landing pays out a speed boost.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class JumpPad : MonoBehaviour
    {
        public float launchForce = 8f;
        [Tooltip("Small forward nudge so you keep pace off the ramp.")]
        public float forwardBoostSpeed = 26f;
        public float forwardBoostDuration = 0.4f;

        void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            var kart = other.GetComponentInParent<KartController>();
            if (kart == null) return;
            kart.Launch(launchForce);
            kart.ApplyBoost(forwardBoostSpeed, forwardBoostDuration);
        }
    }
}
