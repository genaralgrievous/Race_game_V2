#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace RaceGame.EditorTools
{
    /// <summary>
    /// Builds THE game map (the one and only): a Barcelona-Catalunya-shaped circuit packed
    /// with content — 12 absurd toy-box karts from <see cref="AbsurdKartFactory"/> (duckling,
    /// hot dog, bathtub...), oncoming civilian traffic that stuns karts on contact, cartoon
    /// trees (a few leaning right into the racing line), striped crash-through barricades,
    /// cones / tire stacks / crates / oil slicks, item boxes, jump pads, a balloon start
    /// arch and crowded grandstands. Run via "RaceGame ▸ Build Circuit Race Scene".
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

        /// <summary>Bright party palette shared by balloons, crowds and confetti-ish decor.</summary>
        static readonly Color[] Festive =
        {
            new(0.95f, 0.3f, 0.25f), new(1f, 0.8f, 0.15f), new(0.35f, 0.65f, 0.95f),
            new(0.4f, 0.8f, 0.35f), new(1f, 0.55f, 0.75f), new(1f, 0.55f, 0.15f),
        };

        /// <summary>One civilian traffic vehicle: Quaternius model + palette texture, with a
        /// Kenney-kit fallback. These are the "boring normal cars" the absurd karts dodge.</summary>
        struct TrafficDef
        {
            public string model, texture, kenney;
            public TrafficDef(string m, string t, string k) { model = m; texture = t; kenney = k; }
        }

        static readonly TrafficDef[] TrafficDefs =
        {
            new TrafficDef("BasicCar",       "CarTexture",  "sedan"),
            new TrafficDef("Taxi",           "TaxiTexture", "taxi"),
            new TrafficDef("CopCar",         "CopTexture",  "police"),
            new TrafficDef("SimpleCarHigh",  "CarTexture",  "suv"),
            new TrafficDef("SimpleCarShort", "CarTexture",  "van"),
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
            CreateStartArch(path);

            var im = new GameObject("ItemManager").AddComponent<ItemManager>();
            im.path = path;
            var rm = new GameObject("RaceManager").AddComponent<RaceManager>();
            rm.path = path;
            rm.totalLaps = 3;
            im.race = rm;

            CreateItemBoxes(path);
            CreateRoadObstacles(path);
            CreateJumpPads(path);
            CreateTraffic(path);
            CreateTrees(path);
            CreateGrandstands(path);

            KartController playerKart = null;
            KartItemHolder playerItems = null;
            KartCharacter playerCharacter = null;
            // Player (i=0) gets a Medium for a neutral baseline feel; all 12 get a unique
            // character, and every character gets their own absurd signature vehicle.
            int[] charOrder = { 4, 0, 1, 2, 3, 5, 6, 7, 8, 9, 10, 11 };
            for (int i = 0; i < CarCount; i++)
            {
                bool isPlayer = i == 0;
                int charIdx = charOrder[i % charOrder.Length];
                GameObject car = BuildCar(charIdx, stats);

                var character = car.GetComponent<KartCharacter>();
                string kartName = AbsurdKartFactory.KartNames[charIdx % AbsurdKartFactory.KartNames.Length];
                car.name = isPlayer
                    ? $"You — {character.displayName} · {kartName}"
                    : $"CPU {i} — {character.displayName} · {kartName}";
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
            Debug.Log("<b>Circuit Race Scene built.</b> Press Play. 12 racers in absurd toy karts " +
                      "(hot dog, bathtub, UFO...), oncoming traffic that stuns on impact, trees and " +
                      "striped barricades on the road, jump pads, item boxes, balloons and grandstands!");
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
            tm.roadMaterial = NewMaterial(new Color(0.2f, 0.2f, 0.24f));
            tm.Rebuild();

            var curbsGO = NewChild("Curbs", root.transform);
            var curbs = curbsGO.AddComponent<TrackCurbs>();
            // Unlit so the double-sided strips show their color (lit shading cancels on
            // the duplicated front/back faces and renders black).
            curbs.width = RoadWidth; curbs.curbMaterial = NewUnlitMaterial(new Color(0.9f, 0.25f, 0.25f));
            curbs.Rebuild();

            var barrierGO = NewChild("Barrier", root.transform);
            var barrier = barrierGO.AddComponent<TrackBarrier>();
            barrier.width = RoadWidth; barrier.runoff = 4f; barrier.wallHeight = 1.2f;
            barrier.wallMaterial = NewUnlitMaterial(new Color(0.85f, 0.86f, 0.92f));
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

        /// <summary>Balloon arch over the start/finish line — pure celebration, no colliders.</summary>
        static void CreateStartArch(TrackPath path)
        {
            var root = new GameObject("StartArch").transform;
            Vector3 c = path.SamplePosition(0f);
            Vector3 right = path.SampleRight(0f);
            float poleX = RoadWidth * 0.5f + 1.6f;

            for (int s = -1; s <= 1; s += 2)
            {
                var pole = AbsurdKartFactory.P(PrimitiveType.Cylinder, root, "Pole",
                    Vector3.zero, new Vector3(0.2f, 2.1f, 0.2f), new Color(0.92f, 0.92f, 0.95f));
                pole.transform.position = new Vector3(c.x, 2.1f, c.z) + right * (s * poleX);
            }

            for (int i = 0; i <= 12; i++)
            {
                float a = i / 12f * Mathf.PI;
                Vector3 offset = right * (Mathf.Cos(a) * poleX) + Vector3.up * (4.2f + Mathf.Sin(a) * 2.4f);
                var balloon = AbsurdKartFactory.P(PrimitiveType.Sphere, root, "Balloon",
                    Vector3.zero, new Vector3(0.85f, 1.0f, 0.85f), Festive[i % Festive.Length]);
                balloon.transform.position = new Vector3(c.x, 0f, c.z) + offset;
            }
        }

        static void CreateItemBoxes(TrackPath path)
        {
            float[] ts = { 0.16f, 0.42f, 0.66f, 0.88f };
            // Lanes sit clear of the oncoming-traffic corridor (|lateral| ~2.6-3.6) so the
            // floating boxes never visually clip through a passing car roof.
            float[] lanes = { -4.8f, 0f, 4.8f };
            foreach (float t in ts)
            {
                Vector3 pos = path.SamplePosition(t);
                Vector3 right = path.SampleRight(t);
                foreach (float lane in lanes)
                {
                    var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    box.name = "ItemBox";
                    box.transform.position = new Vector3(pos.x, RoadTop + 1.0f, pos.z) + right * lane;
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

        // ---------------------------------------------------------------- traffic

        /// <summary>Oncoming civilian cars looping the circuit the wrong way. Hitting one
        /// stuns the kart for a few seconds (see <see cref="TrafficCar"/>). Spawn parameters
        /// keep them away from the start grid for the opening seconds of the race.</summary>
        static void CreateTraffic(TrackPath path)
        {
            var root = new GameObject("Traffic").transform;
            (float t, float lane, float speed)[] slots =
            {
                (0.15f, -3.0f, 11f),
                (0.30f,  3.1f, 12f),
                (0.46f, -2.7f, 11.5f),
                (0.60f,  3.3f, 10.5f),
                (0.74f, -3.2f, 12f),
                (0.88f,  2.7f, 11f),
            };

            for (int i = 0; i < slots.Length; i++)
            {
                TrafficDef def = TrafficDefs[i % TrafficDefs.Length];
                var go = new GameObject($"Traffic — {def.model}");
                go.transform.SetParent(root, false);

                var rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.mass = 500f; // heavy enough that the kart-side collision scrub treats it as a wall

                var col = go.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.58f, 0f);
                col.size = new Vector3(2.0f, 1.1f, 3.7f);

                var tc = go.AddComponent<TrafficCar>();
                tc.path = path;
                tc.t = slots[i].t;
                tc.lateralOffset = slots[i].lane;
                tc.speed = slots[i].speed;
                tc.swayAmplitude = 0.35f;
                tc.rideY = RoadTop;

                GameObject visual = InstantiateCarObj($"{RealCarDir}/{def.model}.obj",
                    $"{RealCarDir}/Textures/{def.texture}.png", 0f, go.transform, 3.6f, 0f)
                    ?? InstantiateCarObj($"{KenneyCarDir}/{def.kenney}.obj",
                    $"{KenneyCarDir}/Textures/colormap.png", 0f, go.transform, 3.6f, 0f);
                if (visual == null) BuildFallbackTrafficVisual(go.transform, FallbackColor(i));

                // Place it on its lane now so the saved scene already looks alive.
                Vector3 pos = path.SamplePosition(tc.t) + path.SampleRight(tc.t) * tc.lateralOffset;
                pos.y = RoadTop;
                go.transform.SetPositionAndRotation(pos,
                    Quaternion.LookRotation(-path.SampleTangent(tc.t), Vector3.up));
            }
        }

        static void BuildFallbackTrafficVisual(Transform parent, Color color)
        {
            MakeBox("Chassis", parent, new Vector3(0f, 0.45f, 0f), new Vector3(1.8f, 0.55f, 3.4f), color);
            MakeBox("Cabin", parent, new Vector3(0f, 0.95f, -0.2f), new Vector3(1.5f, 0.5f, 1.6f), Darken(color));
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    AbsurdKartFactory.P(PrimitiveType.Cylinder, parent, "Wheel",
                        new Vector3(sx * 0.85f, 0.32f, sz * 1.15f), new Vector3(0.64f, 0.18f, 0.64f),
                        new Color(0.08f, 0.08f, 0.08f), new Vector3(0f, 0f, 90f));
        }

        // ---------------------------------------------------------------- road obstacles

        static Transform _obstacleRoot;

        static void CreateRoadObstacles(TrackPath path)
        {
            _obstacleRoot = new GameObject("Obstacles").transform;

            // t values chosen away from item-box rows (.16/.42/.66/.88), the jump pads
            // (.91/.96 + landing zones) and the start grid (t < .10). Tire stacks and
            // road-edge trees hug |lateral| ~4.7+ so oncoming traffic never clips them.
            SpawnConeRow(path, 0.10f, -2.5f, 3);
            SpawnBarricade(path, 0.13f, 3.0f);
            SpawnTireStack(path, 0.225f, 4.7f);
            SpawnTireStack(path, 0.245f, -4.7f);
            SpawnBarricade(path, 0.275f, -2.8f);
            SpawnRoadEdgeTree(path, 0.29f, -4.9f);
            SpawnBoxProp(path, 0.31f, -1.5f);
            SpawnCone(path, 0.31f, 2.2f);
            SpawnOilSlick(path, 0.375f, 0f);
            SpawnRoadEdgeTree(path, 0.47f, 4.9f);
            SpawnBarricade(path, 0.49f, -2.6f);
            SpawnConeRow(path, 0.52f, 1.5f, 3);
            SpawnOilSlick(path, 0.585f, -2.5f);
            SpawnBarricade(path, 0.62f, 3.2f);
            SpawnTireStack(path, 0.72f, -4.8f);
            SpawnBoxProp(path, 0.74f, 2.5f);
            SpawnBarricade(path, 0.77f, 0f); // dead center — pick a side!
            SpawnConeRow(path, 0.80f, 0f, 2);
            SpawnRoadEdgeTree(path, 0.855f, -4.7f);
            SpawnBoxProp(path, 0.865f, -2.6f);
            SpawnOilSlick(path, 0.945f, 2.0f);
        }

        static Vector3 RoadPoint(TrackPath path, float t, float lateral)
        {
            Vector3 p = path.SamplePosition(t) + path.SampleRight(t) * lateral;
            p.y = RoadTop;
            return p;
        }

        static void SpawnConeRow(TrackPath path, float t, float lateral, int count)
        {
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

        /// <summary>Striped construction barricade blocking part of the road. Heavy enough
        /// that crashing through costs speed (the kart's scrub ignores only light props),
        /// but it still tumbles away satisfyingly.</summary>
        static void SpawnBarricade(TrackPath path, float t, float lateral)
        {
            var go = new GameObject("Barricade");
            go.transform.SetParent(_obstacleRoot, false);
            go.transform.position = RoadPoint(path, t, lateral) + Vector3.up * 0.05f;
            // Long axis across the road (local X = road right), with a lazy misalignment.
            go.transform.rotation = Quaternion.LookRotation(path.SampleTangent(t), Vector3.up)
                                    * Quaternion.Euler(0f, Random.Range(-9f, 9f), 0f);

            Color red = new(0.9f, 0.2f, 0.15f);
            Color white = new(0.95f, 0.95f, 0.95f);
            var t_ = go.transform;
            AbsurdKartFactory.P(PrimitiveType.Cube, t_, "LegL", new Vector3(-0.85f, 0.42f, 0f), new Vector3(0.14f, 0.85f, 0.34f), white);
            AbsurdKartFactory.P(PrimitiveType.Cube, t_, "LegR", new Vector3(0.85f, 0.42f, 0f), new Vector3(0.14f, 0.85f, 0.34f), white);
            AbsurdKartFactory.P(PrimitiveType.Cube, t_, "PlankLow", new Vector3(0f, 0.45f, 0f), new Vector3(1.9f, 0.12f, 0.1f), white);
            for (int i = 0; i < 4; i++)
                AbsurdKartFactory.P(PrimitiveType.Cube, t_, "Stripe",
                    new Vector3(-0.7125f + i * 0.475f, 0.78f, 0f), new Vector3(0.46f, 0.3f, 0.12f),
                    i % 2 == 0 ? red : white);
            AbsurdKartFactory.P(PrimitiveType.Sphere, t_, "Beacon", new Vector3(-0.85f, 0.95f, 0f),
                Vector3.one * 0.18f, new Color(1f, 0.55f, 0.1f));

            MakeKnockable(go, mass: 25f, new Vector3(1.95f, 0.95f, 0.4f), 0.5f);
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

        // ---------------------------------------------------------------- trees

        static Transform _treeRoot;

        // Lazy so road-edge trees (spawned with the obstacles, before CreateTrees runs)
        // land under the same parent; Unity's null-compare also heals the stale static
        // when the builder is re-run after a previous scene was closed.
        static Transform TreeRoot => _treeRoot != null ? _treeRoot : (_treeRoot = new GameObject("Trees").transform);

        /// <summary>Cartoon trees: a ring along the run-off strips plus scattered in/outfield
        /// clusters. Every trunk is a solid collider, so clipping one is a real crash.</summary>
        static void CreateTrees(TrackPath path)
        {
            // Run-off ring: between the road edge (6.5) and the barrier wall (10.5).
            for (int i = 0; i < 24; i++)
            {
                float t = i / 24f + Random.Range(-0.008f, 0.008f);
                float side = i % 2 == 0 ? 1f : -1f;
                float lateral = side * (RoadWidth * 0.5f + 2.0f + Random.Range(-0.4f, 0.6f));
                Vector3 pos = RoadPoint(path, t, lateral);
                pos.y = 0f;
                if (!FarFromRoad(path, pos, 7.8f)) continue; // another loop segment too close
                SpawnTree(pos, Random.Range(0.85f, 1.2f), TreeStyleFor(i));
            }

            // In/outfield scatter, guarded so no tree lands on a distant part of the ribbon.
            for (int i = 0; i < 34; i++)
            {
                float t = Random.value;
                float side = Random.value < 0.5f ? -1f : 1f;
                float lateral = side * Random.Range(14f, 30f);
                Vector3 pos = RoadPoint(path, t, lateral);
                pos.y = 0f;
                if (!FarFromRoad(path, pos, 12.5f)) continue;
                SpawnTree(pos, Random.Range(0.9f, 1.6f), TreeStyleFor(i + 7));
            }
        }

        static int TreeStyleFor(int i) => i % 7 == 3 ? 1 : (i % 5 == 2 ? 2 : 0);

        /// <summary>A tree leaning right into the racing line — squeeze past or eat trunk.</summary>
        static void SpawnRoadEdgeTree(TrackPath path, float t, float lateral)
        {
            Vector3 pos = RoadPoint(path, t, lateral);
            pos.y = RoadTop;
            SpawnTree(pos, 1.1f, 0);
        }

        static void SpawnTree(Vector3 pos, float s, int style)
        {
            var tree = new GameObject("Tree");
            tree.transform.SetParent(TreeRoot, false);
            tree.transform.position = pos;
            tree.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            Color trunkCol = new(0.5f, 0.33f, 0.2f);
            var tr = tree.transform;
            AbsurdKartFactory.P(PrimitiveType.Cylinder, tr, "Trunk",
                new Vector3(0f, 0.8f * s, 0f), new Vector3(0.26f * s, 0.8f * s, 0.26f * s), trunkCol);

            switch (style)
            {
                case 1: // candy-floss pink
                    Canopy(tr, s, new Color(1f, 0.6f, 0.78f), new Color(1f, 0.72f, 0.85f));
                    break;
                case 2: // tall lime
                    AbsurdKartFactory.P(PrimitiveType.Sphere, tr, "Leaf1",
                        new Vector3(0f, 1.9f * s, 0f), new Vector3(1.2f, 1.3f, 1.2f) * s, new Color(0.55f, 0.85f, 0.3f));
                    AbsurdKartFactory.P(PrimitiveType.Sphere, tr, "Leaf2",
                        new Vector3(0f, 2.7f * s, 0f), new Vector3(0.8f, 0.9f, 0.8f) * s, new Color(0.62f, 0.9f, 0.35f));
                    break;
                default: // classic round green
                    Canopy(tr, s, new Color(0.3f, 0.68f, 0.28f), new Color(0.38f, 0.78f, 0.32f));
                    break;
            }

            var col = tree.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.1f * s, 0f);
            col.radius = 0.32f * s;
            col.height = 2.4f * s;
        }

        static void Canopy(Transform tr, float s, Color a, Color b)
        {
            AbsurdKartFactory.P(PrimitiveType.Sphere, tr, "Leaf1",
                new Vector3(0f, 1.9f * s, 0f), new Vector3(1.5f, 1.35f, 1.5f) * s, a);
            AbsurdKartFactory.P(PrimitiveType.Sphere, tr, "Leaf2",
                new Vector3(0.5f * s, 1.6f * s, 0.15f * s), Vector3.one * 1.05f * s, b);
            AbsurdKartFactory.P(PrimitiveType.Sphere, tr, "Leaf3",
                new Vector3(-0.45f * s, 1.68f * s, -0.2f * s), Vector3.one * 0.95f * s, b);
        }

        /// <summary>True if <paramref name="pos"/> is at least <paramref name="minDist"/> from
        /// the nearest point of the track centerline — the guard that keeps random scenery
        /// off EVERY loop of the ribbon, not just the segment it was spawned beside.</summary>
        static bool FarFromRoad(TrackPath path, Vector3 pos, float minDist)
        {
            float t = path.NearestT(pos);
            Vector3 p = path.SamplePosition(t);
            p.y = pos.y;
            return (p - pos).sqrMagnitude >= minDist * minDist;
        }

        // ---------------------------------------------------------------- grandstands

        static void CreateGrandstands(TrackPath path)
        {
            TrySpawnStand(path, 0.03f, -14.5f);
            TrySpawnStand(path, 0.50f, 14.5f);
            TrySpawnStand(path, 0.665f, -14.5f);
        }

        static void TrySpawnStand(TrackPath path, float t, float lateral)
        {
            Vector3 pos = RoadPoint(path, t, lateral);
            pos.y = 0f;
            if (!FarFromRoad(path, pos, 12f)) return; // would collide with another loop segment

            var stand = new GameObject("Grandstand");
            stand.transform.position = pos;
            // Face the track: local +Z looks back toward the road.
            Vector3 toTrack = -path.SampleRight(t) * Mathf.Sign(lateral);
            stand.transform.rotation = Quaternion.LookRotation(toTrack, Vector3.up);
            var tr = stand.transform;

            Color steel = new(0.55f, 0.6f, 0.7f);
            for (int row = 0; row < 3; row++)
                AbsurdKartFactory.P(PrimitiveType.Cube, tr, "Step",
                    new Vector3(0f, 0.25f * (row + 1), -1.3f * row),
                    new Vector3(9f, 0.5f * (row + 1), 1.3f), steel);

            for (int i = 0; i < 22; i++)
            {
                int row = i % 3;
                AbsurdKartFactory.P(PrimitiveType.Sphere, tr, "Fan",
                    new Vector3(Random.Range(-4.2f, 4.2f), 0.5f * (row + 1) + 0.24f, -1.3f * row + Random.Range(-0.25f, 0.25f)),
                    Vector3.one * 0.45f, Festive[Random.Range(0, Festive.Length)]);
            }

            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = 0; sz <= 1; sz++)
                    AbsurdKartFactory.P(PrimitiveType.Cylinder, tr, "Post",
                        new Vector3(sx * 4.5f, 1.55f, 0.5f - sz * 3.6f), new Vector3(0.15f, 1.55f, 0.15f), steel);
            AbsurdKartFactory.P(PrimitiveType.Cube, tr, "Roof",
                new Vector3(0f, 3.2f, -1.3f), new Vector3(9.6f, 0.15f, 4.6f), new Color(0.9f, 0.3f, 0.28f));

            var col = stand.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.1f, -1.3f);
            col.size = new Vector3(9.2f, 2.2f, 4.2f);
        }

        // ---------------------------------------------------------------- cars

        /// <summary>One racer: physics root + the character's absurd signature vehicle from
        /// <see cref="AbsurdKartFactory"/>. Every kart shares the same hitbox; the character
        /// (weight class) differentiates the feel, the vehicle differentiates the look.</summary>
        static GameObject BuildCar(int rosterIdx, KartStats stats)
        {
            var root = new GameObject("Kart");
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

            AbsurdKartFactory.Build(rosterIdx, bodyGO.transform, root.transform,
                                    out Transform[] steered, out Transform[] rolling);
            vis.steeredWheels = steered;
            vis.rollingWheels = rolling;

            var character = root.AddComponent<KartCharacter>();
            character.SetFrom(KartCharacter.Roster[rosterIdx % KartCharacter.Roster.Length]);

            root.AddComponent<Racer>().racerName = character.displayName;
            root.AddComponent<KartItemHolder>();
            return root;
        }

        static GameObject InstantiateCarObj(string assetPath, string texturePath, float yaw,
                                            Transform parent, float targetLength, float yOffset)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (asset == null) return null;

            var inst = (GameObject)Object.Instantiate(asset);
            inst.name = "Model_" + System.IO.Path.GetFileNameWithoutExtension(assetPath);
            StripColliders(inst);
            OverrideMaterials(inst, texturePath);

            // Normalize to a consistent car length and sit it on the ground line.
            Bounds b = CombinedBounds(inst);
            float scale = targetLength / Mathf.Max(0.01f, b.size.z);
            inst.transform.SetParent(parent, false);
            inst.transform.localScale = Vector3.one * scale;
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 centered = new Vector3(-b.center.x, -b.min.y, -b.center.z) * scale;
            if (Mathf.Abs(yaw) > 90f) { centered.x = -centered.x; centered.z = -centered.z; }
            inst.transform.localPosition = new Vector3(centered.x, yOffset + centered.y, centered.z);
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

            // Bright flat ambient keeps the toy palette punchy even in shadow.
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.66f);
        }

        static void CreateGrass()
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Plane);
            g.name = "Grass";
            g.transform.localScale = new Vector3(60f, 1f, 42f);
            Colorize(g, new Color(0.3f, 0.62f, 0.25f));
            g.AddComponent<OffRoadSurface>();
        }

        static void CreateCamera(Transform target)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.5f, 0.72f, 0.92f);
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

        static Material NewMaterial(Color c) => AbsurdKartFactory.Mat(c);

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
