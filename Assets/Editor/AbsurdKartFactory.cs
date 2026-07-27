#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace RaceGame.EditorTools
{
    /// <summary>
    /// Builds the 12 characters' vehicles out of Unity primitives — deliberately absurd,
    /// toy-box designs (a duckling, a hot dog, a bathtub...) in loud saturated colors,
    /// every one wearing googly eyes. No imported models: primitives keep the silhouettes
    /// chunky and readable at gameplay distance, which is exactly the kid-friendly look.
    ///
    /// Contract with <see cref="RaceGame.CarVisual"/>: decorative geometry goes under the
    /// body transform (so it leans/flips/spins), wheel pivots go under the kart root
    /// (returned via steered/rolling so they steer and roll). Physics colliders live on
    /// the kart root and are untouched here — every kart shares the same hitbox.
    /// </summary>
    public static class AbsurdKartFactory
    {
        /// <summary>Vehicle display names, indexed like <see cref="RaceGame.KartCharacter.Roster"/>.</summary>
        public static readonly string[] KartNames =
        {
            "Quack Attack",     // Pip     — a giant rubber duckling
            "Bottle Rocket",    // Zip     — a cartoon rocket on wheels
            "Veggie Rocket",    // Sprout  — a monster carrot
            "Sugar Rush",       // Coco    — a frosted cupcake
            "Wiener Wagon",     // Dash    — a hot dog in a bun
            "Star Skimmer",     // Nova    — a shooting star on a sled
            "Saucer Section",   // Echo    — a flying saucer
            "Chomp Champ",      // Rex     — a round little dinosaur
            "Tub Thumper",      // Tank    — a bathtub, shower and all
            "Double Patty",     // Bruno   — a stacked cheeseburger
            "Road Flattener",   // Goliath — a steamroller
            "Block Party",      // Brick   — stacked toy bricks
        };

        /// <summary>Build the themed vehicle for a roster index. Body art is parented to
        /// <paramref name="body"/>, wheels to <paramref name="root"/>.</summary>
        public static void Build(int rosterIndex, Transform body, Transform root,
                                 out Transform[] steered, out Transform[] rolling)
        {
            switch (((rosterIndex % 12) + 12) % 12)
            {
                case 0: BuildDuckling(body); StandardWheels(root, Orange, out steered, out rolling); break;
                case 1: BuildRocket(body); StandardWheels(root, Red, out steered, out rolling); break;
                case 2: BuildCarrot(body); StandardWheels(root, LeafGreen, out steered, out rolling); break;
                case 3: BuildCupcake(body); StandardWheels(root, Pink, out steered, out rolling); break;
                case 4: BuildHotDog(body); StandardWheels(root, Mustard, out steered, out rolling); break;
                case 5: BuildShootingStar(body); StandardWheels(root, Gold, out steered, out rolling); break;
                case 6: BuildUfo(body); StandardWheels(root, UfoGreen, out steered, out rolling); break;
                case 7: BuildDino(body); StandardWheels(root, Gold, out steered, out rolling); break;
                case 8: BuildBathtub(body); StandardWheels(root, SkyBlue, out steered, out rolling); break;
                case 9: BuildBurger(body); StandardWheels(root, Cheese, out steered, out rolling); break;
                case 10: BuildSteamroller(body, root, out steered, out rolling); break;
                default: BuildToyBlocks(body); StandardWheels(root, BlockBlue, out steered, out rolling); break;
            }
        }

        // ------------------------------------------------------------- palette

        static readonly Color Orange = new(1f, 0.5f, 0.12f);
        static readonly Color Red = new(0.9f, 0.2f, 0.15f);
        static readonly Color LeafGreen = new(0.35f, 0.75f, 0.25f);
        static readonly Color Pink = new(1f, 0.55f, 0.75f);
        static readonly Color Mustard = new(1f, 0.8f, 0.15f);
        static readonly Color Gold = new(1f, 0.78f, 0.18f);
        static readonly Color UfoGreen = new(0.55f, 0.95f, 0.6f);
        static readonly Color SkyBlue = new(0.4f, 0.7f, 0.95f);
        static readonly Color Cheese = new(1f, 0.8f, 0.25f);
        static readonly Color BlockBlue = new(0.25f, 0.5f, 0.95f);
        static readonly Color White = new(0.96f, 0.96f, 0.98f);
        static readonly Color Black = new(0.08f, 0.08f, 0.09f);

        // ------------------------------------------------------------- designs

        static void BuildDuckling(Transform b)
        {
            Color duck = new(1f, 0.85f, 0.25f);
            S(b, "Body", new(0f, 0.45f, -0.15f), new(1.5f, 1.05f, 1.9f), duck);
            S(b, "Tail", new(0f, 0.82f, -1.15f), new(0.55f, 0.5f, 0.65f), duck);
            S(b, "Head", new(0f, 1.15f, 0.75f), new(0.9f, 0.9f, 0.9f), duck);
            S(b, "Beak", new(0f, 1.02f, 1.28f), new(0.46f, 0.2f, 0.55f), Orange);
            S(b, "WingL", new(-0.78f, 0.55f, -0.2f), new(0.28f, 0.55f, 0.85f), duck, new(0f, 0f, 18f));
            S(b, "WingR", new(0.78f, 0.55f, -0.2f), new(0.28f, 0.55f, 0.85f), duck, new(0f, 0f, -18f));
            Eyes(b, new(0f, 1.36f, 1.05f), 0.5f, 0.3f);
        }

        static void BuildRocket(Transform b)
        {
            Color blue = new(0.28f, 0.6f, 1f);
            P(PrimitiveType.Capsule, b, "Fuselage", new(0f, 0.55f, 0f), new(1.1f, 1.5f, 1.1f), blue, new(90f, 0f, 0f));
            P(PrimitiveType.Cylinder, b, "RingFront", new(0f, 0.55f, 0.65f), new(1.14f, 0.05f, 1.14f), White, new(90f, 0f, 0f));
            P(PrimitiveType.Cylinder, b, "RingRear", new(0f, 0.55f, -0.55f), new(1.14f, 0.05f, 1.14f), White, new(90f, 0f, 0f));
            C(b, "FinL", new(-0.62f, 0.5f, -1.15f), new(0.1f, 0.75f, 0.55f), White, new(0f, 0f, 40f));
            C(b, "FinR", new(0.62f, 0.5f, -1.15f), new(0.1f, 0.75f, 0.55f), White, new(0f, 0f, -40f));
            C(b, "FinTop", new(0f, 1.1f, -1.15f), new(0.1f, 0.75f, 0.55f), White);
            S(b, "Porthole", new(0f, 1.02f, 0.5f), new(0.42f, 0.42f, 0.42f), White);
            C(b, "FlameBig", new(0f, 0.55f, -1.85f), new(0.42f, 0.42f, 0.42f), Orange, new(45f, 0f, 45f));
            C(b, "FlameSmall", new(0f, 0.55f, -2.12f), new(0.24f, 0.24f, 0.24f), Mustard, new(45f, 0f, 45f));
            Eyes(b, new(0f, 0.78f, 1.42f), 0.42f, 0.26f);
        }

        static void BuildCarrot(Transform b)
        {
            Color carrot = new(1f, 0.55f, 0.15f);
            S(b, "Body", new(0f, 0.5f, -0.1f), new(1.35f, 0.95f, 2.5f), carrot);
            S(b, "Tip", new(0f, 0.42f, 1.35f), new(0.6f, 0.45f, 0.95f), carrot);
            S(b, "LeafMid", new(0f, 1.25f, -0.95f), new(0.3f, 1.0f, 0.3f), LeafGreen, new(-15f, 0f, 0f));
            S(b, "LeafL", new(-0.3f, 1.15f, -1.0f), new(0.26f, 0.8f, 0.26f), LeafGreen, new(-15f, 0f, 25f));
            S(b, "LeafR", new(0.3f, 1.15f, -1.0f), new(0.26f, 0.8f, 0.26f), LeafGreen, new(-15f, 0f, -25f));
            Eyes(b, new(0f, 0.82f, 1.1f), 0.5f, 0.28f);
        }

        static void BuildCupcake(Transform b)
        {
            Color cup = new(0.5f, 0.32f, 0.2f);
            Color frosting = new(1f, 0.62f, 0.8f);
            P(PrimitiveType.Cylinder, b, "Cup", new(0f, 0.32f, 0f), new(1.55f, 0.32f, 1.55f), cup);
            S(b, "Frost1", new(0f, 0.78f, 0f), new(1.6f, 0.6f, 1.6f), frosting);
            S(b, "Frost2", new(0f, 1.1f, 0f), new(1.15f, 0.5f, 1.15f), frosting);
            S(b, "Frost3", new(0f, 1.36f, 0f), new(0.68f, 0.42f, 0.68f), frosting);
            S(b, "Cherry", new(0f, 1.66f, 0f), new(0.34f, 0.34f, 0.34f), Red);
            C(b, "Stem", new(0.05f, 1.85f, 0f), new(0.05f, 0.18f, 0.05f), cup, new(0f, 0f, 20f));
            Color[] sprinkleCols = { Mustard, SkyBlue, LeafGreen, Red, White };
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f + 0.4f;
                float r = 0.55f + (i % 3) * 0.18f;
                Vector3 pos = new(Mathf.Cos(a) * r, 1.02f + (i % 2) * 0.22f, Mathf.Sin(a) * r);
                P(PrimitiveType.Capsule, b, "Sprinkle", pos, new(0.07f, 0.09f, 0.07f),
                  sprinkleCols[i % sprinkleCols.Length], new(Random.Range(0f, 90f), Random.Range(0f, 360f), 0f));
            }
            Eyes(b, new(0f, 0.5f, 0.72f), 0.44f, 0.26f);
        }

        static void BuildHotDog(Transform b)
        {
            Color bun = new(0.9f, 0.68f, 0.42f);
            Color sausage = new(0.75f, 0.28f, 0.16f);
            P(PrimitiveType.Capsule, b, "BunL", new(-0.44f, 0.42f, 0f), new(0.75f, 1.25f, 0.85f), bun, new(90f, 0f, 0f));
            P(PrimitiveType.Capsule, b, "BunR", new(0.44f, 0.42f, 0f), new(0.75f, 1.25f, 0.85f), bun, new(90f, 0f, 0f));
            P(PrimitiveType.Capsule, b, "Sausage", new(0f, 0.78f, 0.1f), new(0.62f, 1.55f, 0.62f), sausage, new(90f, 0f, 0f));
            for (int i = 0; i < 4; i++)
            {
                float z = 0.9f - i * 0.6f;
                C(b, "Mustard", new((i % 2 == 0 ? 1f : -1f) * 0.12f, 1.08f, z),
                  new(0.42f, 0.07f, 0.3f), Mustard, new(0f, i % 2 == 0 ? 28f : -28f, 0f));
            }
            Eyes(b, new(0f, 0.92f, 1.45f), 0.4f, 0.26f);
        }

        static void BuildShootingStar(Transform b)
        {
            Color sled = new(0.45f, 0.3f, 0.72f);
            C(b, "Sled", new(0f, 0.22f, 0f), new(1.35f, 0.26f, 2.35f), sled);
            C(b, "StarNS", new(0f, 0.72f, 0f), new(0.55f, 0.32f, 2.05f), Gold);
            C(b, "StarEW", new(0f, 0.72f, 0f), new(2.05f, 0.32f, 0.55f), Gold);
            C(b, "StarDiag1", new(0f, 0.72f, 0f), new(0.45f, 0.3f, 1.5f), Gold, new(0f, 45f, 0f));
            C(b, "StarDiag2", new(0f, 0.72f, 0f), new(0.45f, 0.3f, 1.5f), Gold, new(0f, -45f, 0f));
            S(b, "Core", new(0f, 0.95f, 0f), new(0.62f, 0.45f, 0.62f), White);
            C(b, "Trail1", new(0f, 0.6f, -1.55f), new(0.34f, 0.34f, 0.34f), Gold, new(45f, 0f, 45f));
            C(b, "Trail2", new(0f, 0.5f, -1.95f), new(0.24f, 0.24f, 0.24f), Gold, new(45f, 0f, 45f));
            C(b, "Trail3", new(0f, 0.42f, -2.25f), new(0.16f, 0.16f, 0.16f), White, new(45f, 0f, 45f));
            Eyes(b, new(0f, 1.05f, 0.42f), 0.36f, 0.24f);
        }

        static void BuildUfo(Transform b)
        {
            Color hull = new(0.6f, 0.5f, 0.85f);
            S(b, "Saucer", new(0f, 0.55f, 0f), new(2.3f, 0.5f, 2.3f), hull);
            S(b, "Dome", new(0f, 0.95f, 0f), new(1.0f, 0.8f, 1.0f), UfoGreen);
            Color[] lights = { Mustard, SkyBlue, Red };
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                S(b, "RimLight", new(Mathf.Cos(a) * 1.0f, 0.62f, Mathf.Sin(a) * 1.0f),
                  new(0.2f, 0.2f, 0.2f), lights[i % lights.Length]);
            }
            P(PrimitiveType.Cylinder, b, "Antenna", new(0f, 1.75f, 0f), new(0.05f, 0.28f, 0.05f), White);
            S(b, "AntennaBulb", new(0f, 2.08f, 0f), new(0.18f, 0.18f, 0.18f), Red);
            Eyes(b, new(0f, 1.05f, 0.62f), 0.4f, 0.26f);
        }

        static void BuildDino(Transform b)
        {
            Color dino = new(0.4f, 0.78f, 0.32f);
            Color belly = new(0.75f, 0.95f, 0.55f);
            S(b, "Body", new(0f, 0.5f, -0.1f), new(1.45f, 1.05f, 1.85f), dino);
            S(b, "Belly", new(0f, 0.42f, 0.35f), new(1.15f, 0.8f, 1.3f), belly);
            S(b, "Head", new(0f, 1.28f, 0.75f), new(0.95f, 0.85f, 1.0f), dino);
            C(b, "Snout", new(0f, 1.08f, 1.3f), new(0.55f, 0.32f, 0.55f), dino);
            for (int i = 0; i < 3; i++)
                C(b, "Tooth", new(-0.16f + i * 0.16f, 0.92f, 1.5f), new(0.09f, 0.09f, 0.09f), White, new(45f, 0f, 45f));
            C(b, "SpikeHead", new(0f, 1.78f, 0.6f), new(0.3f, 0.3f, 0.3f), Gold, new(45f, 0f, 45f));
            C(b, "Spike1", new(0f, 1.18f, -0.45f), new(0.42f, 0.42f, 0.42f), Gold, new(45f, 0f, 45f));
            C(b, "Spike2", new(0f, 1.0f, -0.9f), new(0.34f, 0.34f, 0.34f), Gold, new(45f, 0f, 45f));
            S(b, "Tail", new(0f, 0.55f, -1.45f), new(0.55f, 0.48f, 1.05f), dino);
            Eyes(b, new(0f, 1.48f, 1.12f), 0.52f, 0.3f);
        }

        static void BuildBathtub(Transform b)
        {
            Color porcelain = White;
            Color water = new(0.35f, 0.72f, 0.95f);
            C(b, "TubFloor", new(0f, 0.3f, 0f), new(1.5f, 0.28f, 2.6f), porcelain);
            C(b, "WallL", new(-0.72f, 0.62f, 0f), new(0.16f, 0.6f, 2.6f), porcelain);
            C(b, "WallR", new(0.72f, 0.62f, 0f), new(0.16f, 0.6f, 2.6f), porcelain);
            C(b, "WallF", new(0f, 0.62f, 1.24f), new(1.5f, 0.6f, 0.16f), porcelain);
            C(b, "WallB", new(0f, 0.62f, -1.24f), new(1.5f, 0.6f, 0.16f), porcelain);
            P(PrimitiveType.Capsule, b, "LipL", new(-0.72f, 0.94f, 0f), new(0.22f, 1.3f, 0.22f), porcelain, new(90f, 0f, 0f));
            P(PrimitiveType.Capsule, b, "LipR", new(0.72f, 0.94f, 0f), new(0.22f, 1.3f, 0.22f), porcelain, new(90f, 0f, 0f));
            P(PrimitiveType.Capsule, b, "LipF", new(0f, 0.94f, 1.24f), new(0.22f, 0.72f, 0.22f), porcelain, new(0f, 0f, 90f));
            P(PrimitiveType.Capsule, b, "LipB", new(0f, 0.94f, -1.24f), new(0.22f, 0.72f, 0.22f), porcelain, new(0f, 0f, 90f));
            C(b, "Water", new(0f, 0.8f, 0f), new(1.3f, 0.08f, 2.35f), water);
            for (int i = 0; i < 5; i++)
                S(b, "Foam", new(Mathf.Sin(i * 2.4f) * 0.45f, 0.9f, -0.9f + i * 0.45f),
                  new(0.28f, 0.22f, 0.28f), porcelain);
            P(PrimitiveType.Cylinder, b, "ShowerPole", new(0f, 1.5f, -1.1f), new(0.08f, 0.62f, 0.08f), new(0.6f, 0.6f, 0.65f));
            S(b, "ShowerHead", new(0f, 2.12f, -0.88f), new(0.34f, 0.16f, 0.34f), new(0.6f, 0.6f, 0.65f), new(-35f, 0f, 0f));
            S(b, "DuckBody", new(0f, 1.12f, 1.28f), new(0.3f, 0.24f, 0.34f), new(1f, 0.85f, 0.25f));
            S(b, "DuckHead", new(0f, 1.3f, 1.38f), new(0.18f, 0.18f, 0.18f), new(1f, 0.85f, 0.25f));
            S(b, "DuckBeak", new(0f, 1.28f, 1.49f), new(0.1f, 0.05f, 0.12f), Orange);
            Eyes(b, new(0f, 0.78f, 1.36f), 0.44f, 0.26f);
        }

        static void BuildBurger(Transform b)
        {
            Color bun = new(0.88f, 0.62f, 0.32f);
            Color patty = new(0.42f, 0.26f, 0.16f);
            Color lettuce = new(0.55f, 0.85f, 0.3f);
            Color tomato = new(0.88f, 0.25f, 0.2f);
            P(PrimitiveType.Cylinder, b, "BunBottom", new(0f, 0.3f, 0f), new(1.62f, 0.2f, 1.62f), bun);
            P(PrimitiveType.Cylinder, b, "Patty", new(0f, 0.52f, 0f), new(1.68f, 0.13f, 1.68f), patty);
            C(b, "Cheese", new(0f, 0.64f, 0f), new(1.55f, 0.06f, 1.55f), Cheese, new(0f, 45f, 0f));
            P(PrimitiveType.Cylinder, b, "Lettuce", new(0f, 0.72f, 0f), new(1.72f, 0.06f, 1.72f), lettuce);
            P(PrimitiveType.Cylinder, b, "Tomato", new(0f, 0.8f, 0f), new(1.5f, 0.07f, 1.5f), tomato);
            S(b, "BunTop", new(0f, 0.95f, 0f), new(1.66f, 0.9f, 1.66f), bun);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f + 0.2f;
                float r = 0.28f + (i % 3) * 0.22f;
                S(b, "Sesame", new(Mathf.Cos(a) * r, 1.34f - r * 0.28f, Mathf.Sin(a) * r),
                  new(0.09f, 0.05f, 0.12f), White);
            }
            Eyes(b, new(0f, 1.02f, 1.18f), 0.46f, 0.28f);
        }

        static void BuildSteamroller(Transform b, Transform root, out Transform[] steered, out Transform[] rolling)
        {
            Color cab = new(0.35f, 0.62f, 0.35f);
            Color steel = new(0.55f, 0.55f, 0.6f);
            Color smoke = new(0.85f, 0.85f, 0.88f);
            C(b, "Hood", new(0f, 0.68f, 0.35f), new(1.2f, 0.42f, 0.9f), cab);
            C(b, "Cab", new(0f, 0.95f, -0.55f), new(1.3f, 0.9f, 1.35f), cab);
            C(b, "Roof", new(0f, 1.52f, -0.55f), new(1.45f, 0.12f, 1.55f), Mustard);
            C(b, "FenderL", new(-0.68f, 0.95f, 1.15f), new(0.14f, 0.14f, 1.2f), cab);
            C(b, "FenderR", new(0.68f, 0.95f, 1.15f), new(0.14f, 0.14f, 1.2f), cab);
            C(b, "FenderTop", new(0f, 1.0f, 1.15f), new(1.35f, 0.1f, 1.2f), cab);
            P(PrimitiveType.Cylinder, b, "Stack", new(0.38f, 1.25f, 0.45f), new(0.16f, 0.32f, 0.16f), steel);
            S(b, "Puff1", new(0.38f, 1.72f, 0.42f), new(0.26f, 0.26f, 0.26f), smoke);
            S(b, "Puff2", new(0.45f, 1.98f, 0.32f), new(0.34f, 0.34f, 0.34f), smoke);
            S(b, "Puff3", new(0.55f, 2.28f, 0.2f), new(0.42f, 0.42f, 0.42f), smoke);
            Eyes(b, new(0f, 1.18f, 0.16f), 0.5f, 0.28f);

            // Front drum replaces both front wheels: one wide steered+rolling cylinder.
            var drumPivot = new GameObject("DrumPivot").transform;
            drumPivot.SetParent(root, false);
            drumPivot.localPosition = new Vector3(0f, 0.08f, 1.15f);
            var drum = P(PrimitiveType.Cylinder, drumPivot, "Drum", Vector3.zero, new(1.0f, 0.6f, 1.0f), steel);
            var hub = P(PrimitiveType.Cylinder, drumPivot, "DrumHub", Vector3.zero, new(0.5f, 0.62f, 0.5f), cab);

            var rollingList = new List<Transform> { drum.transform, hub.transform };
            Wheel(root, "WheelRL", new(-0.84f, -0.04f, -1.15f), cab, rollingList); // rear wheels don't steer
            Wheel(root, "WheelRR", new(0.84f, -0.04f, -1.15f), cab, rollingList);
            steered = new[] { drumPivot };
            rolling = rollingList.ToArray();
        }

        static void BuildToyBlocks(Transform b)
        {
            Color red = new(0.9f, 0.25f, 0.2f);
            Color blue = BlockBlue;
            Color yellow = Mustard;
            Block(b, new(0f, 0.4f, 0f), new(1.5f, 0.5f, 2.4f), red, 2, 3, 0f);
            Block(b, new(0f, 0.88f, -0.45f), new(1.35f, 0.45f, 1.25f), blue, 2, 2, 8f);
            Block(b, new(0.12f, 1.3f, -0.5f), new(0.75f, 0.4f, 0.75f), yellow, 1, 1, -14f);
            Eyes(b, new(0f, 0.55f, 1.22f), 0.5f, 0.28f);
        }

        static void Block(Transform b, Vector3 pos, Vector3 size, Color color, int studsX, int studsZ, float yaw)
        {
            var block = new GameObject("Block").transform;
            block.SetParent(b, false);
            block.localPosition = pos;
            block.localRotation = Quaternion.Euler(0f, yaw, 0f);
            C(block, "Slab", Vector3.zero, size, color);
            Color studColor = Color.Lerp(color, Color.white, 0.25f);
            for (int x = 0; x < studsX; x++)
                for (int z = 0; z < studsZ; z++)
                {
                    Vector3 p = new(
                        (x - (studsX - 1) * 0.5f) * (size.x / Mathf.Max(1, studsX)),
                        size.y * 0.5f + 0.045f,
                        (z - (studsZ - 1) * 0.5f) * (size.z / Mathf.Max(1, studsZ)));
                    P(PrimitiveType.Cylinder, block, "Stud", p, new(0.24f, 0.05f, 0.24f), studColor);
                }
        }

        // ------------------------------------------------------------- shared parts

        /// <summary>Googly eyes: white balls with black pupils looking down the +Z nose.
        /// The single strongest "this is a friendly toy" signal on every design.</summary>
        static void Eyes(Transform b, Vector3 center, float apart, float size)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 p = center + new Vector3(i * apart * 0.5f, 0f, 0f);
                S(b, "Eye", p, Vector3.one * size, White);
                S(b, "Pupil", p + new Vector3(0f, 0.02f, size * 0.33f), Vector3.one * size * 0.5f, Black);
            }
        }

        static void StandardWheels(Transform root, Color hubColor, out Transform[] steered, out Transform[] rolling)
        {
            var rollingList = new List<Transform>();
            var fl = Wheel(root, "WheelFL", new(-0.84f, -0.04f, 1.15f), hubColor, rollingList);
            var fr = Wheel(root, "WheelFR", new(0.84f, -0.04f, 1.15f), hubColor, rollingList);
            Wheel(root, "WheelRL", new(-0.84f, -0.04f, -1.15f), hubColor, rollingList);
            Wheel(root, "WheelRR", new(0.84f, -0.04f, -1.15f), hubColor, rollingList);
            steered = new[] { fl, fr };
            rolling = rollingList.ToArray();
        }

        /// <summary>One chunky cartoon wheel: fat dark tire + oversized colored hub, both
        /// registered as rolling so the hub visibly spins with the tire.</summary>
        static Transform Wheel(Transform root, string name, Vector3 pos, Color hubColor, List<Transform> rolling)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(root, false);
            pivot.localPosition = pos;
            var tire = P(PrimitiveType.Cylinder, pivot, "Tire", Vector3.zero, new(0.74f, 0.2f, 0.74f), new(0.12f, 0.12f, 0.13f));
            var hub = P(PrimitiveType.Cylinder, pivot, "Hub", Vector3.zero, new(0.42f, 0.21f, 0.42f), hubColor);
            rolling.Add(tire.transform);
            rolling.Add(hub.transform);
            return pivot;
        }

        // ------------------------------------------------------------- primitives

        static readonly Dictionary<Color, Material> _mats = new();

        /// <summary>Cached flat-color lit material (shared by the scene builder too, so the
        /// whole map draws from one small toy-box palette instead of hundreds of instances).</summary>
        public static Material Mat(Color c)
        {
            if (_mats.TryGetValue(c, out var m) && m != null) return m;
            var shader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
            m = shader != null ? new Material(shader) { color = c, name = $"Toy_{ColorUtility.ToHtmlStringRGB(c)}" } : null;
            if (m != null && m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.35f);
            _mats[c] = m;
            return m;
        }

        public static GameObject P(PrimitiveType type, Transform parent, string name,
                                   Vector3 pos, Vector3 scale, Color color, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            var m = Mat(color);
            if (r != null && m != null) r.sharedMaterial = m;
            return go;
        }

        static GameObject S(Transform p, string n, Vector3 pos, Vector3 s, Color c, Vector3 e = default)
            => P(PrimitiveType.Sphere, p, n, pos, s, c, e);

        static GameObject C(Transform p, string n, Vector3 pos, Vector3 s, Color c, Vector3 e = default)
            => P(PrimitiveType.Cube, p, n, pos, s, c, e);
    }
}
#endif
