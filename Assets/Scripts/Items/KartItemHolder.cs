using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// One-slot item inventory on each kart. Item boxes call <see cref="RollItem"/> (a brief
    /// position-weighted roulette); the item triggers when the kart's item button is tapped.
    /// Because "use" is read from the kart's input channel, the player and the AI share the
    /// exact same code path — the AI just sets the item button in its <see cref="IKartInput"/>.
    /// </summary>
    [RequireComponent(typeof(KartController))]
    public class KartItemHolder : MonoBehaviour
    {
        public ItemType Current { get; private set; } = ItemType.None;
        public bool IsRolling { get; private set; }
        public bool CanReceive => Current == ItemType.None && !IsRolling;

        [Tooltip("Boost speed/duration for Mushroom.")]
        public float mushroomSpeed = 40f;
        public float mushroomDuration = 1.6f;
        public float rouletteSeconds = 0.6f;

        KartController _kart;
        Racer _racer;
        readonly System.Random _rng = new System.Random(System.Guid.NewGuid().GetHashCode());
        bool _prevUse;
        float _rollTimer;
        ItemType _rollResult;

        void Awake()
        {
            _kart = GetComponent<KartController>();
            _racer = GetComponent<Racer>();
        }

        public void RollItem()
        {
            if (!CanReceive) return;
            int pos = _racer != null ? _racer.position : 1;
            int total = ItemManager.Instance != null && ItemManager.Instance.race != null
                ? ItemManager.Instance.race.Racers.Count : 8;
            _rollResult = ItemRoulette.Roll(pos, total, _rng);
            IsRolling = true;
            _rollTimer = rouletteSeconds;
        }

        void Update()
        {
            if (IsRolling)
            {
                _rollTimer -= Time.deltaTime;
                if (_rollTimer <= 0f) { Current = _rollResult; IsRolling = false; }
            }
        }

        void FixedUpdate()
        {
            bool use = _kart.ItemHeldInput;
            bool pressed = use && !_prevUse;
            _prevUse = use;
            if (pressed && Current != ItemType.None && !_kart.IsStunned) UseCurrent();
        }

        void UseCurrent()
        {
            ItemType t = Current;
            Current = ItemType.None;
            var mgr = ItemManager.Instance;
            switch (t)
            {
                case ItemType.Mushroom: _kart.ApplyBoost(mushroomSpeed, mushroomDuration); break;
                case ItemType.Coin: _kart.ApplyBoost(_kart.Speed + 4f, 0.4f); break; // small nudge
                case ItemType.Banana: mgr?.SpawnBanana(_kart); break;
                case ItemType.GreenShell: mgr?.SpawnGreenShell(_kart); break;
                case ItemType.RedShell: mgr?.SpawnRedShell(_kart); break;
                case ItemType.SpinyShell: mgr?.SpawnSpinyShell(_kart); break;
                case ItemType.Lightning: mgr?.TriggerLightning(_kart); break;
                case ItemType.Star: _kart.ApplyStar(mgr != null ? mgr.starDuration : 6f); break;
            }
        }
    }
}
