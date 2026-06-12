#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RaceGame.EditorTools
{
    /// <summary>
    /// Builds the full circuit race scene: a spline shaped like the Circuit de
    /// Barcelona-Catalunya, a procedural road with curbs + guard-rails + grass run-off,
    /// real Kenney CC0 car models (with a primitive fallback) for the player and 5 AI,
    /// item boxes + the position-weighted item system, and lap/position tracking.
    /// Run via "RaceGame ▸ Build Circuit Race Scene".
    /// </summary>
    public static class CircuitSceneBuilder
    {
        const string StatsDir = "Assets/Settings";
        const string StatsPath = StatsDir + "/DefaultKartStats.asset";
        const string ScenePath = "Assets/Scenes/CircuitRace.unity";
        const string CarDir = "Assets/Models/Cars";

        const float RoadTop = 0.06f;
        const float RoadWidth = 13f;
        const int CarCount = 6;
        const float ModelYaw = 0f; // if the cars look like they drive backwards, set to 180

        static readonly string[] CarModels = { "race", "sedan", "police", "taxi", "van", "suv" };

        [MenuItem("RaceGame/Build Circuit Race Scene")]
        public static void Build()
        {
            AssetDatabase.Refresh(); // make sure the freshly-added OBJ models are imported
            Random.InitState(12345);
            KartStats stats = LoadOrCreateStats();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateLight();
            CreateGrass();
            TrackPath path = CreateTrack();
            CreateStartStripe(path);

            var im = new GameObject("ItemManager").AddComponent<ItemManager>();
            im.path = path;
            var rm = new GameObject("RaceManager").AddComponent<RaceManager>();
            rm.path = path;
            rm.totalLaps = 3;
            im.race = rm;

            CreateItemBoxes(path);

            KartController playerKart = null;
            KartItemHolder playerItems = null;
            for (int i = 0; i < CarCount; i++)
            {
                bool isPlayer = i == 0;
                GameObject car = BuildCar(CarModels[i % CarModels.Length], FallbackColor(i), stats);

                int row = i / 2, lane = i % 2;
                float ti = Mathf.Max(0.006f, 0.05f - row * 0.014f);
                Vector3 p = path.SamplePosition(ti);
                Vector3 right = path.SampleRight(ti);
                Vector3 tan = path.SampleTangent(ti);
                Vector3 gridPos = p + right * ((lane == 0 ? -1f : 1f) * 2.6f);
                gridPos.y = RoadTop + 0.4f;
                car.transform.SetPositionAndRotation(gridPos, Quaternion.LookRotation(tan, Vector3.up));

                car.GetComponent<Racer>().isPlayer = isPlayer;
                car.AddComponent<LakituRescue>().path = path;

                if (isPlayer)
                {
                    car.AddComponent<PlayerKartInput>();
                    playerKart = car.GetComponent<KartController>();
                    playerItems = car.GetComponent<KartItemHolder>();
                    CreateCamera(car.transform);
                }
                else
                {
                    var ai = car.AddComponent<AIKartInput>();
                    ai.path = path;
                    ai.lineOffset = (lane == 0 ? -1f : 1f) * Random.Range(1.5f, 3.5f);
                    ai.skill = Random.Range(0.82f, 0.97f);
                }
            }

            var hud = rm.gameObject.AddComponent<RaceHud>();
            hud.race = rm;
            hud.playerKart = playerKart;
            hud.playerItems = playerItems;

            EnsureFolder("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("<b>Circuit Race Scene built.</b> Press Play. You're on pole vs 5 AI, 3 laps. " +
                      "Drive through item boxes; LeftCtrl uses your item.");
        }

        // ---------------------------------------------------------------- track

        static TrackPath CreateTrack()
        {
            var root = new GameObject("Track");
            var path = root.AddComponent<TrackPath>();
            path.points = BuildPoints();

            var road = NewChild("Road", root.transform);
            var tm = road.AddComponent<TrackMesh>();
            tm.width = RoadWidth; tm.samplesPerSegment = 14;
            tm.roadMaterial = NewMaterial(new Color(0.17f, 0.17f, 0.2f));
            tm.Rebuild();

            var curbsGO = NewChild("Curbs", root.transform);
            var curbs = curbsGO.AddComponent<TrackCurbs>();
            // Unlit so the double-sided strips show their color (lit shading cancels on
            // the duplicated front/back faces and renders black).
            curbs.width = RoadWidth; curbs.curbMaterial = NewUnlitMaterial(new Color(0.85f, 0.2f, 0.2f));
            curbs.Rebuild();

            var barrierGO = NewChild("Barrier", root.transform);
            var barrier = barrierGO.AddComponent<TrackBarrier>();
            barrier.width = RoadWidth; barrier.runoff = 4f; barrier.wallHeight = 1.2f;
            barrier.wallMaterial = NewUnlitMaterial(new Color(0.82f, 0.82f, 0.88f));
            barrier.Rebuild();

            return path;
        }

        // Circuit de Barcelona-Catalunya, traced from the reference image (x:0=left..1=right,
        // y:0=top..1=bottom), driving order from the start/finish straight, refined final sector.
        static Vector3[] BuildPoints()
        {
            float W = 380f, H = 185f;
            var n = new[]
            {
                new Vector2(0.42f,0.89f), new Vector2(0.16f,0.86f), new Vector2(0.10f,0.66f),
                new Vector2(0.06f,0.34f), new Vector2(0.27f,0.18f), new Vector2(0.17f,0.44f),
                new Vector2(0.27f,0.62f), new Vector2(0.40f,0.70f), new Vector2(0.40f,0.46f),
                new Vector2(0.51f,0.12f), new Vector2(0.60f,0.42f), new Vector2(0.66f,0.78f),
                new Vector2(0.81f,0.42f), new Vector2(0.74f,0.22f), new Vector2(0.92f,0.20f),
                new Vector2(0.90f,0.36f), new Vector2(0.84f,0.52f), new Vector2(0.93f,0.62f),
                new Vector2(0.95f,0.74f), new Vector2(0.92f,0.86f), new Vector2(0.70f,0.89f),
            };
            var pts = new Vector3[n.Length];
            for (int i = 0; i < n.Length; i++)
                pts[i] = new Vector3((n[i].x - 0.5f) * W, 0f, (0.5f - n[i].y) * H);
            return pts;
        }

        static void CreateStartStripe(TrackPath path)
        {
            Vector3 p = path.SamplePosition(0f);
            Vector3 tan = path.SampleTangent(0f);
            var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(stripe.GetComponent<Collider>());
            stripe.name = "Start-Finish Line";
            stripe.transform.position = p + Vector3.up * (RoadTop + 0.02f);
            stripe.transform.rotation = Quaternion.LookRotation(tan, Vector3.up);
            stripe.transform.localScale = new Vector3(RoadWidth, 0.04f, 1.4f);
            Colorize(stripe, Color.white);
        }

        static void CreateItemBoxes(TrackPath path)
        {
            float[] ts = { 0.16f, 0.42f, 0.66f, 0.88f };
            foreach (float t in ts)
            {
                Vector3 pos = path.SamplePosition(t);
                Vector3 right = path.SampleRight(t);
                for (int lane = -1; lane <= 1; lane++)
                {
                    var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    box.name = "ItemBox";
                    box.transform.position = new Vector3(pos.x, RoadTop + 0.9f, pos.z) + right * (lane * 3.2f);
                    box.transform.localScale = Vector3.one * 1.3f;
                    Colorize(box, new Color(0.3f, 0.85f, 1f));
                    box.AddComponent<ItemBox>();
                }
            }
        }

        // ---------------------------------------------------------------- cars

        static GameObject BuildCar(string modelName, Color fallback, KartStats stats)
        {
            var root = new GameObject(modelName == CarModels[0] ? "You" : $"CPU ({modelName})");
            root.AddComponent<Rigidbody>().mass = 120f;

            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.15f, 0f);
            box.size = new Vector3(1.7f, 0.7f, 3.3f);

            var ctrl = root.AddComponent<KartController>();
            ctrl.stats = stats;
            ctrl.SpeedClassMultiplier = 1.3f;

            var vis = root.AddComponent<CarVisual>();
            vis.controller = ctrl;

            var bodyGO = new GameObject("Body");
            bodyGO.transform.SetParent(root.transform, false);
            vis.body = bodyGO.transform;

            GameObject model = TryInstantiateCarModel(modelName, bodyGO.transform);
            if (model == null)
            {
                // Fallback: primitive car rig with spinning/steering wheels.
                MakeBox("Chassis", bodyGO.transform, new Vector3(0f, 0.18f, 0f), new Vector3(1.5f, 0.4f, 3.0f), fallback);
                MakeBox("Cabin", bodyGO.transform, new Vector3(0f, 0.5f, -0.25f), new Vector3(1.15f, 0.42f, 1.5f), Darken(fallback));
                MakeBox("Spoiler", bodyGO.transform, new Vector3(0f, 0.55f, -1.45f), new Vector3(1.5f, 0.08f, 0.4f), Darken(fallback));
                var fl = MakeWheel("WheelFL", root.transform, new Vector3(-0.82f, -0.06f, 1.15f));
                var fr = MakeWheel("WheelFR", root.transform, new Vector3(0.82f, -0.06f, 1.15f));
                var rl = MakeWheel("WheelRL", root.transform, new Vector3(-0.82f, -0.06f, -1.15f));
                var rr = MakeWheel("WheelRR", root.transform, new Vector3(0.82f, -0.06f, -1.15f));
                vis.steeredWheels = new[] { fl.root, fr.root };
                vis.rollingWheels = new[] { fl.cyl, fr.cyl, rl.cyl, rr.cyl };
            }

            root.AddComponent<Racer>().racerName = root.name;
            root.AddComponent<KartItemHolder>();
            return root;
        }

        static GameObject TryInstantiateCarModel(string modelName, Transform parent)
        {
            string path = $"{CarDir}/{modelName}.obj";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) return null;

            var inst = (GameObject)Object.Instantiate(asset);
            inst.name = $"Model_{modelName}";

            var mat = CarAtlasMaterial();
            if (mat != null)
                foreach (var r in inst.GetComponentsInChildren<Renderer>())
                    r.sharedMaterial = mat;

            // Models are Y-up, Z-forward, sitting on Y=0 — scale to a consistent length.
            Bounds b = CombinedBounds(inst);
            float scale = 3.0f / Mathf.Max(0.01f, b.size.z);
            inst.transform.SetParent(parent, false);
            inst.transform.localScale = Vector3.one * scale;
            inst.transform.localRotation = Quaternion.Euler(0f, ModelYaw, 0f);
            inst.transform.localPosition = new Vector3(-b.center.x * scale, -0.34f - b.min.y * scale, -b.center.z * scale);
            return inst;
        }

        static Bounds CombinedBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static Material _atlas;
        static Material CarAtlasMaterial()
        {
            if (_atlas != null) return _atlas;
            var sh = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) return null;
            _atlas = new Material(sh) { name = "KenneyCarAtlas" };
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarDir}/Textures/colormap.png");
            if (tex != null) _atlas.mainTexture = tex;
            if (_atlas.HasProperty("_Glossiness")) _atlas.SetFloat("_Glossiness", 0.15f);
            return _atlas;
        }

        static (Transform root, Transform cyl) MakeWheel(string name, Transform parent, Vector3 localPos)
        {
            var pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = localPos;
            var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(cyl.GetComponent<Collider>());
            cyl.name = "Mesh";
            cyl.transform.SetParent(pivot.transform, false);
            cyl.transform.localScale = new Vector3(0.7f, 0.125f, 0.7f);
            cyl.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Colorize(cyl, new Color(0.06f, 0.06f, 0.06f));
            return (pivot.transform, cyl.transform);
        }

        static GameObject MakeBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            Colorize(go, color);
            return go;
        }

        // ---------------------------------------------------------------- world

        static void CreateLight()
        {
            var go = new GameObject("Directional Light");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            go.transform.rotation = Quaternion.Euler(52f, -40f, 0f);
        }

        static void CreateGrass()
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Plane);
            g.name = "Grass";
            g.transform.localScale = new Vector3(60f, 1f, 42f);
            Colorize(g, new Color(0.22f, 0.45f, 0.2f));
            g.AddComponent<OffRoadSurface>();
        }

        static void CreateCamera(Transform target)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.6f, 0.8f);
            cam.farClipPlane = 1500f;
            go.AddComponent<AudioListener>();
            go.AddComponent<SimpleFollowCamera>().target = target;
            go.transform.position = target.position + new Vector3(0f, 4f, -10f);
        }

        // ---------------------------------------------------------------- helpers

        static GameObject NewChild(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        static KartStats LoadOrCreateStats()
        {
            EnsureFolder(StatsDir);
            var stats = AssetDatabase.LoadAssetAtPath<KartStats>(StatsPath);
            if (stats == null)
            {
                stats = ScriptableObject.CreateInstance<KartStats>();
                AssetDatabase.CreateAsset(stats, StatsPath);
                AssetDatabase.SaveAssets();
            }
            return stats;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        static Material NewMaterial(Color c)
        {
            var shader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
            return shader != null ? new Material(shader) { color = c } : null;
        }

        static Material NewUnlitMaterial(Color c)
        {
            var shader = Shader.Find("Unlit/Color") ?? Shader.Find("Universal Render Pipeline/Unlit")
                         ?? Shader.Find("Standard");
            var m = shader != null ? new Material(shader) : null;
            if (m != null) m.color = c; // Unlit/Color exposes _Color, mapped by Material.color
            return m;
        }

        static void Colorize(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = NewMaterial(color);
        }

        static Color FallbackColor(int i)
        {
            Color[] cols =
            {
                new Color(0.95f,0.85f,0.1f), new Color(0.85f,0.2f,0.2f), new Color(0.2f,0.5f,0.9f),
                new Color(0.3f,0.75f,0.35f), new Color(0.8f,0.4f,0.85f), new Color(0.95f,0.55f,0.1f),
            };
            return cols[i % cols.Length];
        }

        static Color Darken(Color c) => new Color(c.r * 0.4f, c.g * 0.4f, c.b * 0.45f);
    }
}
#endif
