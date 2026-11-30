using UnityEngine;
using System.Collections.Generic;

namespace NeonCoast
{
    /// <summary>
    /// Builds the whole beach district at runtime from Unity primitives.
    /// One district, ~600x600 m: ocean on the west, sand beach, road grid,
    /// 40-60 pastel buildings with neon signs, palms, streetlights and a marina.
    /// Only buildings keep colliders; roads, sand, palms and lights are visual
    /// only so cars and the player never snag on flat decoration.
    /// </summary>
    public static class CityBuilder
    {
        public static float CitySize = 600f;
        public static Vector3 PlayerSpawn = new Vector3(20f, 0.2f, -180f);
        public static Vector3 SafehousePos = new Vector3(50f, 0f, -160f);
        public static Vector3 MarinaPos = new Vector3(-320f, 0.2f, 220f);
        public static Vector3[] CarSpawns;
        public static Vector3[] MissionSpots;
        public static GameObject CityRoot;

        static Dictionary<string, Material> matCache = new Dictionary<string, Material>();

        static Material Mat(Color c, float emission = 0f)
        {
            string key = c.r.ToString("F2") + "," + c.g.ToString("F2") + "," + c.b.ToString("F2") + "," + emission.ToString("F2");
            Material m;
            if (matCache.TryGetValue(key, out m)) return m;
            m = new Material(Shader.Find("Standard"));
            m.color = c;
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emission);
            }
            matCache[key] = m;
            return m;
        }

        static GameObject Box(string name, Vector3 pos, Vector3 size, Color color, float emission, Transform parent, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().material = Mat(color, emission);
            if (!keepCollider) Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        static GameObject Cylinder(string name, Vector3 pos, Vector3 size, Color color, float emission, Transform parent, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().material = Mat(color, emission);
            if (!keepCollider) Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        static GameObject Sphere(string name, Vector3 pos, Vector3 size, Color color, float emission, Transform parent, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().material = Mat(color, emission);
            if (!keepCollider) Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        public static void Build()
        {
            CityRoot = new GameObject("City");
            Transform root = CityRoot.transform;
            System.Random rng = new System.Random(12345);

            // --- Ground, ocean, beach ---
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(root);
            ground.transform.position = new Vector3(0f, 0f, 0f);
            ground.transform.localScale = new Vector3(60f, 1f, 60f); // 600 x 600 m
            ground.GetComponent<Renderer>().material = Mat(new Color(0.32f, 0.33f, 0.34f));

            GameObject ocean = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ocean.name = "Ocean";
            ocean.transform.SetParent(root);
            ocean.transform.position = new Vector3(-400f, -0.3f, 0f);
            ocean.transform.localScale = new Vector3(20f, 1f, 60f);
            ocean.GetComponent<Renderer>().material = Mat(new Color(0.05f, 0.35f, 0.55f));
            Object.Destroy(ocean.GetComponent<Collider>());

            Box("Beach", new Vector3(-280f, 0.02f, 0f), new Vector3(40f, 0.1f, 600f),
                new Color(0.85f, 0.76f, 0.55f), 0f, root, false);

            // --- Road grid (roads at -200, -100, 0, 100, 200) ---
            Color asphalt = new Color(0.13f, 0.13f, 0.15f);
            float[] roads = { -200f, -100f, 0f, 100f, 200f };
            foreach (float r in roads)
            {
                Box("RoadX" + r, new Vector3(r, 0.05f, 0f), new Vector3(12f, 0.1f, 600f), asphalt, 0f, root, false);
                Box("RoadZ" + r, new Vector3(0f, 0.05f, r), new Vector3(600f, 0.1f, 12f), asphalt, 0f, root, false);
                // Centre dashes (visual only)
                for (float d = -280f; d <= 280f; d += 20f)
                {
                    Box("Dash", new Vector3(r, 0.12f, d), new Vector3(0.5f, 0.05f, 6f),
                        new Color(0.9f, 0.75f, 0.2f), 0f, root, false);
                    Box("Dash", new Vector3(d, 0.12f, r), new Vector3(6f, 0.05f, 0.5f),
                        new Color(0.9f, 0.75f, 0.2f), 0f, root, false);
                }
            }

            // --- Sidewalks along each road (visual only) ---
            Color walk = new Color(0.55f, 0.55f, 0.52f);
            foreach (float r in roads)
            {
                Box("Walk", new Vector3(r - 8f, 0.08f, 0f), new Vector3(4f, 0.12f, 600f), walk, 0f, root, false);
                Box("Walk", new Vector3(r + 8f, 0.08f, 0f), new Vector3(4f, 0.12f, 600f), walk, 0f, root, false);
            }

            // --- Buildings: one block grid between roads ---
            Color[] palette = {
                new Color(0.95f, 0.75f, 0.72f), // coral
                new Color(0.62f, 0.85f, 0.83f), // aqua
                new Color(0.96f, 0.90f, 0.78f), // cream
                new Color(0.98f, 0.72f, 0.55f), // peach
                new Color(0.72f, 0.88f, 0.70f), // mint
                new Color(0.85f, 0.70f, 0.88f), // lilac
                new Color(0.92f, 0.92f, 0.88f), // white
                new Color(0.55f, 0.70f, 0.85f), // sky blue
            };
            Color[] neon = {
                new Color(1f, 0.2f, 0.6f),   // hot pink
                new Color(0.1f, 0.9f, 1f),   // cyan
                new Color(1f, 0.6f, 0.1f),   // amber
                new Color(0.4f, 1f, 0.4f),   // green
                new Color(0.8f, 0.3f, 1f),   // purple
            };
            float[] blocks = { -250f, -150f, -50f, 50f, 150f, 250f };
            int buildingCount = 0;
            foreach (float bx in blocks)
            {
                foreach (float bz in blocks)
                {
                    // Leave the safehouse block and the marina corner open.
                    if (Mathf.Abs(bx - 50f) < 1f && Mathf.Abs(bz + 150f) < 1f) continue;
                    if (bx < -200f && bz > 150f) continue;
                    int perBlock = rng.Next(1, 3);
                    for (int i = 0; i < perBlock; i++)
                    {
                        float ox = (float)(rng.NextDouble() * 36.0 - 18.0);
                        float oz = (float)(rng.NextDouble() * 36.0 - 18.0);
                        float w = 14f + (float)rng.NextDouble() * 16f;
                        float h = 8f + (float)rng.NextDouble() * 46f;
                        float d = 14f + (float)rng.NextDouble() * 16f;
                        Vector3 pos = new Vector3(bx + ox, h / 2f, bz + oz);
                        Color c = palette[rng.Next(palette.Length)];
                        Box("Building" + buildingCount, pos, new Vector3(w, h, d), c, 0f, root, true);
                        // Dark window band near the top.
                        Box("Windows" + buildingCount,
                            new Vector3(pos.x, h - 2f, pos.z + d / 2f + 0.1f),
                            new Vector3(w * 0.85f, 2.5f, 0.2f),
                            new Color(0.12f, 0.16f, 0.22f), 0f, root, false);
                        // Neon sign on the front, half the buildings.
                        if (rng.Next(2) == 0)
                        {
                            Color nc = neon[rng.Next(neon.Length)];
                            Box("Neon" + buildingCount,
                                new Vector3(pos.x, Mathf.Min(h - 5f, 6f), pos.z + d / 2f + 0.3f),
                                new Vector3(6f + (float)rng.NextDouble() * 4f, 1.2f, 0.4f),
                                nc, 1.6f, root, false);
                        }
                        buildingCount++;
                    }
                }
            }

            // --- Safehouse (distinct teal building with a green sign) ---
            Box("Safehouse", new Vector3(50f, 7f, -160f), new Vector3(26f, 14f, 20f),
                new Color(0.15f, 0.65f, 0.6f), 0f, root, true);
            Box("SafehouseSign", new Vector3(50f, 12f, -149f), new Vector3(10f, 1.6f, 0.5f),
                new Color(0.2f, 1f, 0.4f), 1.8f, root, false);
            Box("SafehouseRoof", new Vector3(50f, 14.4f, -160f), new Vector3(28f, 0.8f, 22f),
                new Color(0.1f, 0.4f, 0.38f), 0f, root, false);

            // --- Palms along the beach ---
            for (float z = -280f; z <= 280f; z += 40f)
            {
                Vector3 basePos = new Vector3(-266f, 0f, z + (float)rng.NextDouble() * 8f);
                Cylinder("PalmTrunk", new Vector3(basePos.x, 3f, basePos.z),
                    new Vector3(0.7f, 6f, 0.7f), new Color(0.45f, 0.32f, 0.2f), 0f, root, false);
                Sphere("PalmTop", new Vector3(basePos.x, 6.6f, basePos.z),
                    new Vector3(4.5f, 2f, 4.5f), new Color(0.15f, 0.55f, 0.25f), 0f, root, false);
            }

            // --- Streetlights along the main roads ---
            foreach (float r in roads)
            {
                for (float d = -250f; d <= 250f; d += 100f)
                {
                    Cylinder("LampPole", new Vector3(r + 7f, 3f, d),
                        new Vector3(0.4f, 6f, 0.4f), new Color(0.25f, 0.25f, 0.28f), 0f, root, false);
                    Sphere("LampHead", new Vector3(r + 7f, 6.2f, d),
                        new Vector3(1f, 0.7f, 1f), new Color(1f, 0.9f, 0.6f), 1.4f, root, false);
                }
            }

            // --- Marina: dock + one boat in the south-west corner ---
            Box("Dock", new Vector3(-310f, 0.4f, 220f), new Vector3(24f, 0.8f, 8f),
                new Color(0.5f, 0.38f, 0.25f), 0f, root, false);
            Box("DockPier", new Vector3(-322f, 0.4f, 200f), new Vector3(6f, 0.8f, 40f),
                new Color(0.5f, 0.38f, 0.25f), 0f, root, false);

            // --- Spawn points ---
            CarSpawns = new Vector3[]
            {
                new Vector3(28f, 0.2f, -140f),
                new Vector3(-92f, 0.2f, 60f),
                new Vector3(108f, 0.2f, -40f),
                new Vector3(-8f, 0.2f, 180f),
                new Vector3(192f, 0.2f, 120f),
            };
            MissionSpots = new Vector3[]
            {
                new Vector3(-100f, 0f, -200f),  // 1 pickup
                new Vector3(100f, 0f, 100f),    // 2 shootout
                new Vector3(-150f, 0f, 50f),    // 3 store
                new Vector3(200f, 0f, -100f),   // 4 getaway target
                new Vector3(0f, 0f, 200f),      // 5 cab pickup
                new Vector3(-200f, 0f, -100f),  // 5 cab drop-off
                new Vector3(150f, 0f, -200f),   // 6 bank
                new Vector3(-320f, 0f, 220f),   // 7 marina boat
            };
        }
    }
}
