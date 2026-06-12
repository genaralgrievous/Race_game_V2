using System.Collections.Generic;
using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// Marker for light physics props scattered on the road (traffic cones, boxes).
    /// They have small-mass Rigidbodies so karts send them flying on contact; the kart's
    /// collision scrub deliberately ignores rigidbodies this light, so plowing through
    /// costs a nudge of momentum, not half your speed — visual chaos, not a wall.
    /// </summary>
    public class KnockableProp : MonoBehaviour { }

    /// <summary>
    /// Flat slick on the road surface: driving over it at speed briefly spins the kart
    /// out (same <see cref="KartController.ApplyHit"/> path as a banana, shorter stun).
    /// A per-kart cooldown stops it re-triggering while the kart slides across.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class OilSlick : MonoBehaviour
    {
        [Tooltip("Below this speed the slick is harmless (you can creep across).")]
        public float minSpeed = 7f;
        public float spinDuration = 0.9f;
        public float perKartCooldown = 2f;

        readonly Dictionary<KartController, float> _lastHit = new();

        void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            var kart = other.GetComponentInParent<KartController>();
            if (kart == null || Mathf.Abs(kart.Speed) < minSpeed) return;
            if (_lastHit.TryGetValue(kart, out float t) && Time.time - t < perKartCooldown) return;
            _lastHit[kart] = Time.time;
            kart.ApplyHit(spinDuration);
        }
    }
}
