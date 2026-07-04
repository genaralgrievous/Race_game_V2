#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RaceGame.EditorTools
{
    /// <summary>
    /// Builds the full circuit race scene: a spline shaped like the Circuit de
    /// Barcelona-Catalunya, a procedural road with curbs + guard-rails + grass run-off,
    /// CC0 car models for the player and 5 AI (Quaternius "LowPoly Cars", falling back to
    /// the Kenney kit, then primitives), road obstacles (cones, tire stacks, boxes, oil
    /// slicks), item boxes + the position-weighted item system, and lap/position tracking.
    /// Run via "RaceGame ▸ Build Circuit Race Scene".
    /// </summary>
    public static class CircuitSceneBuilder
    {
        const string StatsDir = "Assets/Settings";
        const string StatsPath = StatsDir + "/DefaultKartStats.asset";
        const string ScenePath = "Assets/Scenes/CircuitRace.unity";
        const string RealCarDir = "Assets/Models/RealisticCars";
        const string KenneyCarDir = "Assets/Models/Cars";
        const string PropDir = "Assets/Models/Props";

        const float RoadTop = 0.06f;
        const float RoadWidth = 13f;
        const int CarCount = 12;

        /// <summary>One racer's vehicle: Quaternius model + its palette texture + a yaw fix
        /// for sources whose forward axis is -Z, plus the Kenney fallback model.</summary>
        struct CarDef
        {
            public string model, texture, kenney;
            public float yaw;
            public CarDef(string m, string t, float y, string k) { model = m; texture = t; yaw = y; kenney = k; }
        }

        static readonly CarDef[] CarDefs =
        {
            new CarDef("RaceCar",        "RaceCarTexture", 180f, "race"),   // player
            new CarDef("BasicCar",       "CarTexture",     0f,   "sedan"),
            new CarDef("CopCar",         "CopTexture",     0f,   "police"),
            new CarDef("Taxi",           "TaxiTexture",    0f,   "taxi"),
            new CarDef("SimpleCarHigh",  "CarTexture",     0f,   "suv"),
            new CarDef("SimpleCarShort", "CarTexture",     0f,   "van"),
        };

        [MenuItem("RaceGame/Build Circuit Race Scene")]
        public static void Build()
        {
            AssetDatabase.Refresh();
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
            CreateRoadObstacles(path);
            CreateJumpPads(path);

            KartController playerKart = null;
            KartItemHolder playerItems = null;
            KartCharacter playerCharacter = null;
            // Player (i=0) gets a Medium for a neutral baseline feel; all 12 get a unique character.
            int[] charOrder = { 4, 0, 1, 2, 3, 5, 6, 7, 8, 9, 10, 11 };
            for (int i = 0; i < CarCount; i++)
            {
                bool isPlayer = i == 0;
                GameObject car = BuildCar(CarDefs[i % CarDefs.Length], isPlayer, FallbackColor(i), stats);

                var character = car.AddComponent<KartCharacter>();
                character.SetFrom(KartCharacter.Roster[charOrder[i % charOrder.Length]]);
                car.name = isPlayer ? $"You — {character.displayName}" : $"CPU {i} — {character.displayName}";
                var racer = car.GetComponent<Racer>();
                racer.racerName = character.displayName;
                racer.isPlayer = isPlayer;

                int row = i / 2, lane = i % 2;
                float ti = Mathf.Max(0.005f, 0.085f - row * 0.013f);
                Vector3 p = path.SamplePosition(ti);
                Vector3 right = path.SampleRight(ti);
                Vector3 tan = path.SampleTangent(ti);
                Vector3 gridPos = p + right * ((lane == 0 ? -1f : 1f) * 2.6f);
                gridPos.y = RoadTop + 0.4f;
                car.transform.SetPositionAndRotation(gridPos, Quaternion.LookRotation(tan, Vector3.up));

                car.AddComponent<LakituRescue>().path = path;

                if (isPlayer)
                {
                    car.AddComponent<PlayerKartInput>();
                    playerKart = car.GetComponent<KartController>();
                    playerItems = car.GetComponent<KartItemHolder>();
                    playerCharacter = character;
                    CreateCamera(car.transform);
                }
                else
                {
                    var ai = car.AddComponent<AIKartInput>();
                    ai.path = path;
                    ai.lineOffset = (lane == 0 ? -1f : 1f) * Random.Range(1.5f, 3.5f);
                    // Difficulty spread: a couple of leisurely beginners, several mid, a few aggressive experts.
                    ai.skill = Mathf.Clamp01(0.45f + i * 0.05f + Random.Range(-0.05f, 0.05f));
                }
            }

            var hud = rm.gameObject.AddComponent<RaceHud>();
            hud.race = rm;
            hud.playerKart = playerKart;
            hud.playerItems = playerItems;
            hud.playerCharacter = playerCharacter;

            EnsureFolder("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("<b>Circuit Race Scene built.</b> Press Play. 12 racers (weight classes), 3 laps. " +
                      "Items now include Star/Lightning/Blue Shell; yellow jump pads launch tricks; " +
                      "cones, tire stacks, boxes and oil slicks litter the road!");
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

        static void CreateJumpPads(TrackPath path)
        {
            // On the straightest stretch (the start/finish straight), clear of item-box rows.
            foreach (float t in new[] { 0.91f, 0.96f })
            {
                Vector3 pos = path.SamplePosition(t);
                Vector3 tan = path.SampleTangent(t);
                var pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pad.name = "JumpPad";
                pad.transform.position = new Vector3(pos.x, RoadTop + 0.04f, pos.z);
                pad.transform.rotation = Quaternion.LookRotation(tan, Vector3.up);
                pad.transform.localScale = new Vector3(7f, 0.06f, 2.5f);
                Colorize(pad, new Color(1f, 0.8f, 0.15f)); // bright ramp chevrons
                var col = pad.GetComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(1f, 42f, 1f); // tall trigger so the hovering kart overlaps it
                pad.AddComponent<JumpPad>();
            }
        }

        // ---------------------------------------------------------------- road obstacles

        static Transform _obstacleRoot;

        static void CreateRoadObstacles(TrackPath path)
        {
            _obstacleRoot = new GameObject("Obstacles").transform;

            // (t values chosen away from item-box rows at .16/.42/.66/.88 and the start grid)
            SpawnConeRow(path, 0.10f, -2.5f, 3);
            SpawnTireStack(path, 0.225f, 3.0f);
            SpawnBoxProp(path, 0.31f, -1.5f);
            SpawnCone(path, 0.31f, 2.2f);
            SpawnOilSlick(path, 0.375f, 0f);
            SpawnConeRow(path, 0.52f, 1.5f, 3);
            SpawnOilSlick(path, 0.585f, -2.5f);
            SpawnTireStack(path, 0.72f, -3.0f);
            SpawnBoxProp(path, 0.74f, 2.5f);
            SpawnConeRow(path, 0.80f, 0f, 2);
            SpawnBoxProp(path, 0.935f, -2.0f);
            SpawnOilSlick(path, 0.96f, 2.0f);
        }

        static Vector3 RoadPoint(TrackPath path, float t, float lateral)
        {
            Vector3 p = path.SamplePosition(t) + path.SampleRight(t) * lateral;
            p.y = RoadTop;
            return p;
        }

        static void SpawnConeRow(TrackPath path, float t, float lateral, int count)
        {
            Vector3 right = path.SampleRight(t);
            for (int i = 0; i < count; i++)
                SpawnCone(path, t + i * 0.004f, lateral + (i % 2 == 0 ? 0.6f : -0.6f));
        }

        static void SpawnCone(TrackPath path, float t, float lateral)
        {
            GameObject go = InstantiateProp("cone", 0.75f, new Color(1f, 0.45f, 0.1f)) ?? FallbackProp(PrimitiveType.Cylinder,
                new Vector3(0.4f, 0.38f, 0.4f), new Color(1f, 0.45f, 0.1f), "Cone");
            go.transform.position = RoadPoint(path, t, lateral) + Vector3.up * 0.05f;
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            MakeKnockable(go, mass: 1.5f, new Vector3(0.45f, 0.7f, 0.45f), 0.35f);
        }

        static void SpawnBoxProp(TrackPath path, float t, float lateral)
        {
            GameObject go = InstantiateProp("box", 0.9f, new Color(0.72f, 0.52f, 0.28f)) ?? FallbackProp(PrimitiveType.Cube,
                Vector3.one * 0.85f, new Color(0.7f, 0.5f, 0.25f), "Box");
            go.transform.position = RoadPoint(path, t, lateral) + Vector3.up * 0.05f;
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            MakeKnockable(go, mass: 6f, new Vector3(0.85f, 0.85f, 0.85f), 0.45f);
        }

        static void SpawnTireStack(TrackPath path, float t, float lateral)
        {
            var stack = new GameObject("TireStack");
            stack.transform.SetParent(_obstacleRoot, false);
            stack.transform.position = RoadPoint(path, t, lateral);

            float tireHeight = 0.28f;
            for (int i = 0; i < 3; i++)
            {
                GameObject tire = InstantiateProp("debris-tire", 0.9f, new Color(0.09f, 0.09f, 0.1f), stack.transform)
                    ?? FallbackProp(PrimitiveType.Cylinder, new Vector3(0.85f, 0.14f, 0.85f),
                                    new Color(0.08f, 0.08f, 0.08f), "Tire", stack.transform);
                tire.transform.localPosition = new Vector3(0f, 0.02f + i * tireHeight, 0f);
                tire.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            }

            // Static obstacle: bumping it is a real wall-style hit (momentum scrub).
            var col = stack.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.55f, 0f);
            col.radius = 0.5f;
            col.height = 1.1f;
        }

        static void SpawnOilSlick(TrackPath path, float t, float lateral)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = "OilSlick";
            go.transform.SetParent(_obstacleRoot, false);
            go.transform.position = RoadPoint(path, t, lateral) + Vector3.up * 0.015f;
            go.transform.localScale = new Vector3(3.2f, 0.012f, 3.2f);
            var r = go.GetComponent<Renderer>();
            if (r != null)
            {
                var m = NewUnlitMaterial(new Color(0.05f, 0.05f, 0.08f));
                if (m != null) r.sharedMaterial = m;
            }
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(1f, 30f, 1f); // local: scaled by transform => ~3.2 x 0.4 x 3.2
            go.AddComponent<OilSlick>();
        }

        static void MakeKnockable(GameObject go, float mass, Vector3 colliderSize, float colliderCenterY)
        {
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.linearDamping = 0.3f;
            rb.angularDamping = 0.6f;
            var col = go.AddComponent<BoxCollider>();
            col.size = colliderSize;
            col.center = new Vector3(0f, colliderCenterY, 0f);
            go.AddComponent<KnockableProp>();
        }

        /// <summary>Instantiate a Kenney prop OBJ scaled to the given height with a plain
        /// color (the shared atlas mis-textures some props), or null if missing.</summary>
        static GameObject InstantiateProp(string name, float targetHeight, Color color, Transform parentOverride = null)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropDir}/{name}.obj");
            if (asset == null) return null;
            var inst = (GameObject)Object.Instantiate(asset);
            inst.name = name;
            inst.transform.SetParent(parentOverride != null ? parentOverride : _obstacleRoot, false);
            StripColliders(inst);
            var mat = NewMaterial(color);
            if (mat != null)
                foreach (var r in inst.GetComponentsInChildren<Renderer>())
                    r.sharedMaterial = mat;

            Bounds b = CombinedBounds(inst);
            float scale = targetHeight / Mathf.Max(0.01f, b.size.y);
            inst.transform.localScale = Vector3.one * scale;
            return inst;
        }

        static GameObject FallbackProp(PrimitiveType prim, Vector3 scale, Color color, string name, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(prim);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent != null ? parent : _obstacleRoot, false);
            go.transform.localScale = scale;
            Colorize(go, color);
            return go;
        }

        // ---------------------------------------------------------------- cars

        static GameObject BuildCar(CarDef def, bool isPlayer, Color fallback, KartStats stats)
        {
            var root = new GameObject(isPlayer ? "You" : $"CPU ({def.model})");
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

            GameObject model = TryInstantiateCarModel(def, bodyGO.transform);
            if (model == null)
            {
                // Final fallback: primitive car rig with spinning/steering wheels.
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

        static GameObject TryInstantiateCarModel(CarDef def, Transform parent)
        {
            // Preferred: Quaternius model with its own palette texture.
            GameObject inst = InstantiateCarObj($"{RealCarDir}/{def.model}.obj",
                                                $"{RealCarDir}/Textures/{def.texture}.png", def.yaw, parent);
            if (inst != null) return inst;

            // Fallback: Kenney kit model with the shared atlas.
            return InstantiateCarObj($"{KenneyCarDir}/{def.kenney}.obj",
                                     $"{KenneyCarDir}/Textures/colormap.png", 0f, parent);
        }

        static GameObject InstantiateCarObj(string assetPath, string texturePath, float yaw, Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (asset == null) return null;

            var inst = (GameObject)Object.Instantiate(asset);
            inst.name = "Model_" + System.IO.Path.GetFileNameWithoutExtension(assetPath);
            StripColliders(inst);
            OverrideMaterials(inst, texturePath);

            // Normalize to a consistent car length and sit it on the kart's wheel line.
            Bounds b = CombinedBounds(inst);
            float scale = 3.0f / Mathf.Max(0.01f, b.size.z);
            inst.transform.SetParent(parent, false);
            inst.transform.localScale = Vector3.one * scale;
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 centered = new Vector3(-b.center.x, -b.min.y, -b.center.z) * scale;
            if (Mathf.Abs(yaw) > 90f) { centered.x = -centered.x; centered.z = -centered.z; }
            inst.transform.localPosition = new Vector3(centered.x, -0.34f + centered.y, centered.z);
            return inst;
        }

        static void StripColliders(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(c);
        }

        static Bounds CombinedBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static readonly System.Collections.Generic.Dictionary<string, Material> _texMaterials = new();

        /// <summary>Assign a shared lit material using the given texture to every renderer.
        /// Guarantees correct texturing regardless of how the OBJ importer resolved MTLs.</summary>
        static void OverrideMaterials(GameObject go, string texturePath)
        {
            if (!_texMaterials.TryGetValue(texturePath, out var mat) || mat == null)
            {
                var sh = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) return;
                mat = new Material(sh) { name = "Auto_" + System.IO.Path.GetFileNameWithoutExtension(texturePath) };
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                if (tex != null) mat.mainTexture = tex;
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.2f);
                _texMaterials[texturePath] = mat;
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.sharedMaterial = mat;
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
            if (m != null) m.color = c;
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
