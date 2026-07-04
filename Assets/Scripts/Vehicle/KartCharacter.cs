using UnityEngine;

namespace RaceGame
{
    public enum WeightClass { Light, Medium, Heavy }

    /// <summary>
    /// A racer's character profile. Weight class is the headline stat: it scales top speed,
    /// acceleration, handling, and mass (how much you bulldoze vs. get knocked around in
    /// collisions). On Awake it pushes these onto the <see cref="KartController"/> and the
    /// Rigidbody, so the same physics produces light/medium/heavy feel from data alone.
    ///
    /// Characters here are deliberately ORIGINAL (generic mascots), not reproductions of any
    /// existing game's roster — only the weight-class *system* is modelled. Swap the
    /// <see cref="Roster"/> for your own cast and art.
    /// </summary>
    [RequireComponent(typeof(KartController))]
    public class KartCharacter : MonoBehaviour
    {
        public string displayName = "Racer";
        public WeightClass weight = WeightClass.Medium;
        public Color themeColor = Color.white;

        [Header("Stat multipliers (1 = baseline medium)")]
        public float topSpeedMult = 1f;
        public float accelMult = 1f;
        public float handlingMult = 1f;
        public float mass = 120f;

        void Awake() => Apply();

        public void Apply()
        {
            var ctrl = GetComponent<KartController>();
            if (ctrl != null)
            {
                ctrl.topSpeedMult = topSpeedMult;
                ctrl.accelMult = accelMult;
                ctrl.handlingMult = handlingMult;
            }
            var rb = GetComponent<Rigidbody>();
            if (rb != null) rb.mass = mass;
        }

        public void SetFrom(in Def d)
        {
            displayName = d.name; weight = d.weight; themeColor = d.color;
            topSpeedMult = d.top; accelMult = d.accel; handlingMult = d.handling; mass = d.mass;
            Apply();
        }

        // ----------------------------------------------------------------- roster

        public struct Def
        {
            public string name; public WeightClass weight; public Color color;
            public float top, accel, handling, mass;
            public Def(string n, WeightClass w, Color c, float t, float a, float h, float m)
            { name = n; weight = w; color = c; top = t; accel = a; handling = h; mass = m; }
        }

        static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        /// <summary>12-strong cast across the three weight classes (4 each).
        /// Light: nippy, low top speed, easily shoved. Heavy: fast, sluggish, a bulldozer.</summary>
        public static readonly Def[] Roster =
        {
            // --- Light: top<1, high accel/handling, low mass ---
            new Def("Pip",     WeightClass.Light, C(120, 220, 120), 0.88f, 1.20f, 1.18f,  78f),
            new Def("Zip",     WeightClass.Light, C(120, 200, 245), 0.90f, 1.16f, 1.20f,  82f),
            new Def("Sprout",  WeightClass.Light, C(170, 230, 110), 0.89f, 1.18f, 1.14f,  80f),
            new Def("Coco",    WeightClass.Light, C(245, 170, 200), 0.91f, 1.14f, 1.16f,  84f),

            // --- Medium: balanced baseline ---
            new Def("Dash",    WeightClass.Medium, C(245, 90,  90),  1.00f, 1.00f, 1.00f, 118f),
            new Def("Nova",    WeightClass.Medium, C(255, 200, 70),  1.02f, 0.98f, 1.02f, 120f),
            new Def("Echo",    WeightClass.Medium, C(150, 130, 235), 0.99f, 1.04f, 0.98f, 116f),
            new Def("Rex",     WeightClass.Medium, C(120, 195, 195), 1.03f, 0.97f, 0.99f, 124f),

            // --- Heavy: high top speed, low accel/handling, high mass ---
            new Def("Tank",    WeightClass.Heavy, C(110, 110, 120), 1.13f, 0.82f, 0.86f, 178f),
            new Def("Bruno",   WeightClass.Heavy, C(180, 110, 70),  1.11f, 0.85f, 0.88f, 170f),
            new Def("Goliath", WeightClass.Heavy, C(90,  140, 90),  1.14f, 0.80f, 0.84f, 185f),
            new Def("Brick",   WeightClass.Heavy, C(200, 90,  120), 1.12f, 0.83f, 0.87f, 174f),
        };
    }
}
