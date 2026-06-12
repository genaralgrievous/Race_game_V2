using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// Translates the controller's drift/mini-turbo events into the colored-spark
    /// feedback the player reads to time their release (Blue -> Orange -> Purple).
    /// Everything here is optional and defensive: with nothing wired it simply logs,
    /// so the physics can be felt before any art exists.
    /// </summary>
    public class KartSparks : MonoBehaviour
    {
        [Tooltip("Optional spark emitters (e.g. one per rear wheel).")]
        public ParticleSystem[] sparkEmitters;

        [Tooltip("Optional light that tints to the current charge color.")]
        public Light chargeLight;

        [Tooltip("Log tier changes to the Console (handy before VFX exist).")]
        public bool debugLog = true;

        KartController _kart;

        void Awake() => _kart = GetComponent<KartController>();

        void OnEnable()
        {
            if (_kart == null) _kart = GetComponent<KartController>();
            if (_kart == null) return;
            _kart.OnDriftTierChanged += HandleTier;
            _kart.OnMiniTurbo += HandleMiniTurbo;
            _kart.OnDriftStateChanged += HandleDriftState;
        }

        void OnDisable()
        {
            if (_kart == null) return;
            _kart.OnDriftTierChanged -= HandleTier;
            _kart.OnMiniTurbo -= HandleMiniTurbo;
            _kart.OnDriftStateChanged -= HandleDriftState;
        }

        void HandleDriftState(bool drifting)
        {
            if (!drifting) SetEmission(false, Color.white);
        }

        void HandleTier(int tier)
        {
            Color c = ColorForTier(tier);
            SetEmission(tier > 0, c);
            if (chargeLight != null)
            {
                chargeLight.enabled = tier > 0;
                chargeLight.color = c;
            }
            if (debugLog && tier > 0 && _kart.stats != null)
                Debug.Log($"[Drift] charge tier {tier} ({_kart.stats.miniTurboTiers[tier - 1].name})", this);
        }

        void HandleMiniTurbo(int tier)
        {
            if (debugLog) Debug.Log($"[Drift] MINI-TURBO fired at tier {tier}!", this);
            foreach (var ps in NonNull(sparkEmitters))
                ps.Emit(40); // a burst on release
        }

        void SetEmission(bool on, Color c)
        {
            foreach (var ps in NonNull(sparkEmitters))
            {
                var main = ps.main;
                main.startColor = c;
                var em = ps.emission;
                em.enabled = on;
                if (on && !ps.isPlaying) ps.Play();
                else if (!on && ps.isPlaying) ps.Stop();
            }
        }

        Color ColorForTier(int tier)
        {
            if (_kart != null && _kart.stats != null && tier > 0 && tier <= _kart.stats.miniTurboTiers.Length)
                return _kart.stats.miniTurboTiers[tier - 1].sparkColor;
            return Color.white;
        }

        static System.Collections.Generic.IEnumerable<ParticleSystem> NonNull(ParticleSystem[] arr)
        {
            if (arr == null) yield break;
            foreach (var ps in arr) if (ps != null) yield return ps;
        }
    }
}
