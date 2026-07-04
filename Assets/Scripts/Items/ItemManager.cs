using System.Collections.Generic;
using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// Spawns item objects/projectiles and shares the references they need (the track
    /// spline for homing shells, the racer list for hit tests). Projectiles are built from
    /// primitives at runtime so the prototype needs no prefab wiring.
    /// </summary>
    public class ItemManager : MonoBehaviour
    {
        public static ItemManager Instance { get; private set; }

        public TrackPath path;
        public RaceManager race;

        [Header("Tuning")]
        public float hitDuration = 1.4f;
        public float bananaHitRadius = 1.7f;
        public float shellSpeed = 34f;
        public float shellHitRadius = 1.8f;
        public float shellLife = 8f;

        [Header("Power-up tuning")]
        public float starDuration = 6f;
        public float shrinkDuration = 5f;
        public float spinyShellSpeed = 48f;   // blue shell flies fast toward the leader
        public float spinyShellHitRadius = 3f; // explosion radius at the leader

        List<KartController> _karts;
        public IReadOnlyList<KartController> Karts =>
            _karts ??= new List<KartController>(Object.FindObjectsByType<KartController>(FindObjectsSortMode.None));

        void Awake() => Instance = this;

        public void SpawnBanana(KartController owner)
        {
            Vector3 pos = owner.transform.position - owner.transform.forward * 2.4f + Vector3.up * 0.3f;
            var go = Visual("Banana", PrimitiveType.Sphere, ItemType.Banana.Color(), 0.7f);
            go.transform.position = pos;
            go.AddComponent<Banana>().Init(owner, this);
        }

        public void SpawnGreenShell(KartController owner)
        {
            var go = Visual("GreenShell", PrimitiveType.Sphere, ItemType.GreenShell.Color(), 0.7f);
            go.transform.position = owner.transform.position + owner.transform.forward * 2.4f + Vector3.up * 0.4f;
            go.AddComponent<GreenShell>().Init(owner, this, owner.transform.forward);
        }

        public void SpawnRedShell(KartController owner)
        {
            var go = Visual("RedShell", PrimitiveType.Sphere, ItemType.RedShell.Color(), 0.7f);
            go.transform.position = owner.transform.position + owner.transform.forward * 2.4f + Vector3.up * 0.4f;
            go.AddComponent<RedShell>().Init(owner, this);
        }

        public void SpawnSpinyShell(KartController owner)
        {
            var go = Visual("SpinyShell", PrimitiveType.Sphere, ItemType.SpinyShell.Color(), 0.85f);
            go.transform.position = owner.transform.position + Vector3.up * 2.5f;
            go.AddComponent<SpinyShell>().Init(owner, this);
        }

        /// <summary>Lightning bolt: shrink + slow every rival at once. Stars are immune.</summary>
        public void TriggerLightning(KartController owner)
        {
            foreach (var k in Karts)
                if (k != null && k != owner) k.ApplyShrink(shrinkDuration);
        }

        /// <summary>Current race leader (position 1), the Blue Shell's target.</summary>
        public KartController Leader()
        {
            KartController best = null; int bestPos = int.MaxValue;
            foreach (var k in Karts)
            {
                if (k == null) continue;
                var r = k.GetComponent<Racer>();
                if (r == null) continue;
                if (r.position < bestPos) { bestPos = r.position; best = k; }
            }
            return best;
        }

        /// <summary>Nearest non-owner kart within radius, or null.</summary>
        public KartController FirstKartWithin(Vector3 pos, float radius, KartController ignore)
        {
            float best = radius * radius; KartController hit = null;
            foreach (var k in Karts)
            {
                if (k == null || k == ignore) continue;
                float d = (k.transform.position - pos).sqrMagnitude;
                if (d <= best) { best = d; hit = k; }
            }
            return hit;
        }

        /// <summary>The racer one place ahead of <paramref name="owner"/>, for red-shell targeting.</summary>
        public KartController KartAheadOf(KartController owner)
        {
            if (race == null) return null;
            var ownerRacer = owner.GetComponent<Racer>();
            if (ownerRacer == null) return null;
            KartController best = null; int bestPos = int.MaxValue;
            foreach (var k in Karts)
            {
                if (k == owner) continue;
                var r = k.GetComponent<Racer>();
                if (r == null || r.position >= ownerRacer.position) continue;
                if (r.position < bestPos) { bestPos = r.position; best = k; }
            }
            return best;
        }

        static GameObject Visual(string name, PrimitiveType prim, Color color, float scale)
        {
            var go = GameObject.CreatePrimitive(prim);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col); // hit tests are distance-based, no physics collider
            go.name = name;
            go.transform.localScale = Vector3.one * scale;
            var shader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null)
            {
                var r = go.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = new Material(shader) { color = color };
            }
            return go;
        }
    }
}
