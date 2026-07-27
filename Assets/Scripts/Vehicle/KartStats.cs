using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// One mini-turbo charge level. The spec calls for three escalating tiers,
    /// visually Blue -> Orange -> Purple, each charged by holding a drift longer
    /// and paying out a bigger, longer boost.
    /// </summary>
    [System.Serializable]
    public struct MiniTurboTier
    {
        public string name;
        public Color sparkColor;

        [Tooltip("Seconds of continuous drift required to REACH this tier.")]
        public float chargeTime;

        [Tooltip("Speed the kart is boosted to on release (units/sec). Should exceed maxSpeed.")]
        public float boostSpeed;

        [Tooltip("How long the boost lasts (seconds).")]
        public float boostDuration;
    }

    /// <summary>
    /// All tunable kart handling values, in one ScriptableObject so designers can
    /// balance without touching code and so multiple karts can share or diverge from
    /// a baseline. Engine classes (50/100/150/200cc) don't need separate assets — they
    /// scale these at runtime via <see cref="KartController.SpeedClassMultiplier"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "RaceGame/Kart Stats", fileName = "KartStats")]
    public class KartStats : ScriptableObject
    {
        [Header("Speed")]
        public float maxSpeed = 20f;
        [Tooltip("How quickly forward speed rises toward its target (units/sec^2).")]
        public float acceleration = 18f;
        [Tooltip("How quickly forward speed falls under braking (units/sec^2).")]
        public float braking = 28f;
        public float reverseSpeed = 7f;

        [Header("Steering")]
        [Tooltip("Yaw rate at full steer, grounded, not drifting (deg/sec).")]
        public float turnRate = 130f;
        [Tooltip("Cap on how fast the heading can swing while drifting (deg/sec). " +
                 "The drift is now slip-angle controlled; this only limits the correction speed.")]
        public float driftTurnRate = 180f;
        [Tooltip("At max speed, steering authority is multiplied by this (0..1) so the kart isn't twitchy when fast.")]
        [Range(0f, 1f)] public float steerSpeedFalloff = 0.35f;

        [Header("Grip")]
        [Tooltip("Fraction of sideways velocity removed each physics step normally. Higher = stickier.")]
        [Range(0f, 1f)] public float grip = 0.9f;
        [Tooltip("Same, but while drifting. Lower = slides more.")]
        [Range(0f, 1f)] public float driftGrip = 0.45f;

        [Header("Air / Hop")]
        public float hopForce = 5f;
        public float gravity = 26f;

        [Header("Drift")]
        [Tooltip("Minimum |steer| held on landing to actually commit to a drift.")]
        [Range(0f, 1f)] public float minSteerToDrift = 0.25f;
        [Tooltip("How much live steering can tighten/widen an active drift.")]
        [Range(0f, 1f)] public float driftSteerInfluence = 0.6f;

        [Header("Drift slip angle (controlled feel)")]
        [Tooltip("The slip angle (deg between heading and velocity) the drift settles at " +
                 "with neutral steer. Bigger = more sideways. 20-30 is a good arcade range.")]
        [Range(5f, 55f)] public float driftTargetAngle = 26f;
        [Tooltip("How many degrees live steering adds (into the drift) or removes " +
                 "(countersteer) from the target slip angle at full stick.")]
        [Range(0f, 30f)] public float driftSteerAngle = 12f;
        [Tooltip("Hard ceiling on slip angle. The controller never lets the kart exceed this, " +
                 "so it can't spin out no matter how it's tuned.")]
        [Range(10f, 70f)] public float driftMaxAngle = 45f;
        [Tooltip("How quickly the heading converges on the target slip angle (per second). " +
                 "Higher = snappier drift initiation; lower = lazier, floatier entry.")]
        [Range(1f, 20f)] public float driftAngleResponse = 8f;

        [Tooltip("Ordered low->high. Blue, Orange, Purple by default.")]
        public MiniTurboTier[] miniTurboTiers = new[]
        {
            new MiniTurboTier { name = "Blue",   sparkColor = new Color(0.3f, 0.6f, 1f),  chargeTime = 0.6f, boostSpeed = 26f, boostDuration = 0.6f },
            new MiniTurboTier { name = "Orange", sparkColor = new Color(1f, 0.55f, 0.1f), chargeTime = 1.4f, boostSpeed = 30f, boostDuration = 1.0f },
            new MiniTurboTier { name = "Purple", sparkColor = new Color(0.7f, 0.2f, 1f),  chargeTime = 2.4f, boostSpeed = 34f, boostDuration = 1.6f },
        };

        [Header("Surface (track layer hook)")]
        [Tooltip("Default off-road speed clamp applied by SurfaceZone volumes (0..1).")]
        [Range(0f, 1f)] public float defaultOffRoadMultiplier = 0.45f;
    }
}
