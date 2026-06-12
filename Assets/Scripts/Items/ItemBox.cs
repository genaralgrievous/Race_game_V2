using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// A floating, rotating pickup. Driving through it starts the item roulette on the
    /// kart's holder (if it has a free slot), then the box vanishes and respawns.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ItemBox : MonoBehaviour
    {
        public float respawnSeconds = 4f;
        public float spinSpeed = 90f;

        Collider _col;
        Renderer _ren;
        float _cooldown;

        void Awake()
        {
            _col = GetComponent<Collider>();
            _col.isTrigger = true;
            _ren = GetComponentInChildren<Renderer>();
        }

        void Update()
        {
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
            transform.position += Vector3.up * Mathf.Sin(Time.time * 2f) * 0.002f; // gentle bob
            if (_cooldown > 0f)
            {
                _cooldown -= Time.deltaTime;
                if (_cooldown <= 0f) Show(true);
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (_cooldown > 0f) return;
            var holder = other.GetComponentInParent<KartItemHolder>();
            if (holder != null && holder.CanReceive)
            {
                holder.RollItem();
                _cooldown = respawnSeconds;
                Show(false);
            }
        }

        void Show(bool on)
        {
            if (_ren != null) _ren.enabled = on;
            _col.enabled = on;
        }
    }
}
