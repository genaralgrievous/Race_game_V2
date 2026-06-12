#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RaceGame.EditorTools
{
    /// <summary>
    /// Builds a complete, playable drift-test scene from scratch with one menu click —
    /// no hand-wiring in the inspector. Run via "RaceGame ▸ Build Drift Test Scene".
    /// Generating the scene in code (instead of shipping a fragile .unity YAML file)
    /// keeps the prototype robust across editor versions.
    /// </summary>
    public static class DriftTestSceneBuilder
    {
        const string StatsDir = "Assets/Settings";
        const string StatsPath = StatsDir + "/DefaultKartStats.asset";
        const string ScenesDir = "Assets/Scenes";
        const string ScenePath = ScenesDir + "/DriftTest.unity";

        [MenuItem("RaceGame/Build Drift Test Scene")]
        public static void Build()
        {
            KartStats stats = LoadOrCreateStats();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateLight();
            CreateGround();
            CreateBoundaryWalls(48f);
            CreateSurfacePatch("Off-Road (Grass)", new Vector3(16, 0.05f, 14), new Vector3(16, 0.1f, 16),
                               new Color(0.25f, 0.55f, 0.2f), isBoost: false);
            CreateSurfacePatch("Boost Pad", new Vector3(-16, 0.05f, 14), new Vector3(5, 0.1f, 8),
                               new Color(0.1f, 0.8f, 0.95f), isBoost: true);

            GameObject kart = CreateKart(stats);
            CreateCamera(kart.transform);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Selection.activeGameObject = kart;
            EditorGUIUtility.PingObject(kart);

            Debug.Log("<b>Drift Test Scene built.</b> Press Play. " +
                      "W=accel, A/D=steer, S=brake, Space=hop (hold + steer to drift), LeftCtrl=item.");
        }

        static KartStats LoadOrCreateStats()
        {
            if (!AssetDatabase.IsValidFolder(StatsDir))
                AssetDatabase.CreateFolder("Assets", "Settings");

            var stats = AssetDatabase.LoadAssetAtPath<KartStats>(StatsPath);
            if (stats == null)
            {
                stats = ScriptableObject.CreateInstance<KartStats>(); // field initializers fill defaults
                AssetDatabase.CreateAsset(stats, StatsPath);
                AssetDatabase.SaveAssets();
            }
            return stats;
        }

        static void CreateLight()
        {
            var go = new GameObject("Directional Light");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        static void CreateGround()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(10f, 1f, 10f); // 100 x 100
            Colorize(ground, new Color(0.32f, 0.34f, 0.38f));
        }

        static void CreateBoundaryWalls(float half)
        {
            float h = 2f, t = 1f, len = half * 2f + t;
            CreateWall("Wall N", new Vector3(0, h * 0.5f, half), new Vector3(len, h, t));
            CreateWall("Wall S", new Vector3(0, h * 0.5f, -half), new Vector3(len, h, t));
            CreateWall("Wall E", new Vector3(half, h * 0.5f, 0), new Vector3(t, h, len));
            CreateWall("Wall W", new Vector3(-half, h * 0.5f, 0), new Vector3(t, h, len));
        }

        static void CreateWall(string name, Vector3 pos, Vector3 scale)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.position = pos;
            wall.transform.localScale = scale;
            Colorize(wall, new Color(0.5f, 0.2f, 0.2f));
        }

        static void CreateSurfacePatch(string name, Vector3 pos, Vector3 scale, Color color, bool isBoost)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            Colorize(go, color);
            go.GetComponent<BoxCollider>().isTrigger = true;
            if (isBoost) go.AddComponent<BoostPad>();
            else go.AddComponent<SurfaceZone>(); // speedMultiplier = -1 => uses kart's default off-road clamp
        }

        static GameObject CreateKart(KartStats stats)
        {
            var kart = GameObject.CreatePrimitive(PrimitiveType.Cube);
            kart.name = "Kart (Player)";
            kart.transform.localScale = new Vector3(1f, 0.5f, 1.6f);
            kart.transform.position = new Vector3(0f, 0.35f, -10f);
            Colorize(kart, new Color(0.9f, 0.75f, 0.1f));

            var rb = kart.AddComponent<Rigidbody>();
            rb.mass = 120f;

            var ctrl = kart.AddComponent<KartController>();
            ctrl.stats = stats;

            kart.AddComponent<PlayerKartInput>();
            kart.AddComponent<KartSparks>();
            kart.AddComponent<KartHud>().kart = ctrl;

            // A small nose so you can read the kart's facing while drifting.
            var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nose.name = "Nose";
            Object.DestroyImmediate(nose.GetComponent<Collider>()); // visual only
            nose.transform.SetParent(kart.transform, false);
            nose.transform.localPosition = new Vector3(0f, 0.25f, 0.55f);
            nose.transform.localScale = new Vector3(0.25f, 0.25f, 0.3f);
            Colorize(nose, Color.black);

            return kart;
        }

        static void CreateCamera(Transform target)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.backgroundColor = new Color(0.16f, 0.18f, 0.22f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            go.AddComponent<AudioListener>();
            go.AddComponent<SimpleFollowCamera>().target = target;
            go.transform.position = new Vector3(0f, 4f, -18f);
        }

        static void Colorize(GameObject go, Color color)
        {
            var renderer = go.GetComponent<Renderer>();
            if (renderer == null) return;
            var shader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return;
            var mat = new Material(shader) { color = color };
            renderer.sharedMaterial = mat;
        }
    }
}
#endif
