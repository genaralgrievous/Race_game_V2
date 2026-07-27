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
        /// Light: nippy, low top speed, easily shoved. Heavy: fast, sluggish, a bulldozer.
        /// Theme colors match each character's absurd signature vehicle (duckling yellow,
        /// rocket blue, carrot orange... see AbsurdKartFactory in the editor tools).</summary>
        public static readonly Def[] Roster =
        {
            // --- Light: top<1, high accel/handling, low mass ---
            new Def("Pip",     WeightClass.Light, C(255, 215, 80),  0.88f, 1.20f, 1.18f,  78f), // duckling
            new Def("Zip",     WeightClass.Light, C(110, 185, 255), 0.90f, 1.16f, 1.20f,  82f), // rocket
            new Def("Sprout",  WeightClass.Light, C(255, 145, 50),  0.89f, 1.18f, 1.14f,  80f), // carrot
            new Def("Coco",    WeightClass.Light, C(255, 150, 205), 0.91f, 1.14f, 1.16f,  84f), // cupcake

            // --- Medium: balanced baseline ---
            new Def("Dash",    WeightClass.Medium, C(200, 70,  45),  1.00f, 1.00f, 1.00f, 118f), // hot dog
            new Def("Nova",    WeightClass.Medium, C(255, 190, 30),  1.02f, 0.98f, 1.02f, 120f), // shooting star
            new Def("Echo",    WeightClass.Medium, C(165, 125, 220), 0.99f, 1.04f, 0.98f, 116f), // UFO
            new Def("Rex",     WeightClass.Medium, C(100, 195, 80),  1.03f, 0.97f, 0.99f, 124f), // dino

            // --- Heavy: high top speed, low accel/handling, high mass ---
            new Def("Tank",    WeightClass.Heavy, C(160, 210, 235), 1.13f, 0.82f, 0.86f, 178f), // bathtub
            new Def("Bruno",   WeightClass.Heavy, C(215, 150, 80),  1.11f, 0.85f, 0.88f, 170f), // burger
            new Def("Goliath", WeightClass.Heavy, C(90,  155, 90),  1.14f, 0.80f, 0.84f, 185f), // steamroller
            new Def("Brick",   WeightClass.Heavy, C(55,  105, 235), 1.12f, 0.83f, 0.87f, 174f), // toy blocks
        };
    }
}
