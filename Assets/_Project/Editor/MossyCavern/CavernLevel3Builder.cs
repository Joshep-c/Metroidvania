using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MossyCavern.Editor
{
    public static class CavernLevel3Builder
    {
        private const string Root = CavernLevelBuilder.Root;
        private static Material material;
        private static Material effects;
        private static Sprite white;
        private static Sprite glow;
        private static Sprite ring;
        private static TMP_FontAsset font;

        [MenuItem("Mossy Cavern/Add Level 3 - Crystal Ruins")]
        public static void BuildMenu() => Build();

        public static object Build()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");

            var scene = SceneManager.GetActiveScene();
            if (scene.path != CavernWorldBuilder.ScenePath)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(CavernWorldBuilder.ScenePath) == null)
                    throw new InvalidOperationException("MossyCavernWorld.unity does not exist.");
                scene = EditorSceneManager.OpenScene(CavernWorldBuilder.ScenePath, OpenSceneMode.Single);
            }

            var level = GameObject.Find("MOSSY_CAVERN");
            var manager = UnityEngine.Object.FindAnyObjectByType<CavernWorldManager>();
            if (level == null || manager == null || manager.zones == null || manager.zones.Length < 2)
                throw new InvalidOperationException("Expected MossyCavernWorld with Level 1 and Level 2.");

            var session = manager.session;
            var entrance = manager.zones[0];
            var depths = manager.zones[1];

            material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/CavernSpriteUnlit.mat");
            effects = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/RunicEffects.mat");
            white = Generated("White");
            glow = Generated("Glow");
            ring = Generated("PortalRing");
            font = session.objectiveText.font;

            // Clean up previous Level 3 build if re-running
            DestroyIfExists(level.transform.Find("Level_03_CrystalRuins")?.gameObject);
            DestroyIfExists(depths.transform.Find("DeepCavern to CrystalRuins")?.gameObject);
            DestroyIfExists(depths.transform.Find("Arrival from CrystalRuins")?.gameObject);
            DestroyIfExists(depths.transform.Find("Crystal portal label")?.gameObject);
            DestroyIfExists(depths.transform.Find("Deep final goal")?.gameObject);
            DestroyIfExists(depths.transform.Find("Deep final threshold halo")?.gameObject);
            DestroyIfExists(depths.transform.Find("Deep final threshold ring")?.gameObject);

            // Create Zone 2: Level_03_CrystalRuins
            var ruins = Zone("Level_03_CrystalRuins", "Ruinas Cristalizadas", level.transform,
                new Vector2(103f, 125f), new Vector2(2.8f, 9.5f), new Vector2(99f, 129f));
            Background(ruins.transform, 114f);
            ruins.checkpoint = Point("CrystalRuins checkpoint", ruins.transform, new Vector2(99f, 0.82f));

            var terrain = Group("Terrain", ruins.transform);
            var routes = Group("Waypoint Routes", ruins.transform);

            // 1. Entrance bank & Crystal Bench alcove (x: 95.5 - 104.5)
            Platform("Crystal entrance bank", terrain, new Vector2(100f, 0f), 9f, true);
            Wall("Crystal west wall", terrain, 95.5f);
            BuildBench("Crystal Bench", ruins.transform, new Vector2(101.6f, 0.45f));
            Sign("Bench tutorial", ruins.transform, "BANCO CRISTALINO\nE / Y  >  DESCANSAR Y GUARDAR MAPA", new Vector2(101.6f, 2.7f), 6.2f);

            // 2. Crystal chasm with moving ferry & hazard pit (x: 104.5 - 114.5)
            var chasmHazard = Hazard("Crystal pit spikes", ruins.transform, new Vector2(109.5f, -0.8f), new Vector2(10.5f, 1.6f));
            Visual("Crystal acid surface", chasmHazard.transform, white, Vector2.zero, new Vector2(10.5f, 1.2f), 6, new Color(0.32f, 0.25f, 0.78f, 0.65f));
            for (int i = 0; i < 4; i++)
                Visual("Crystal thorns " + i, chasmHazard.transform, Env("Mossy - Decorations&Hazards", 3),
                    new Vector2(-3.9f + i * 2.6f, 0f), new Vector2(2.7f, 1.3f), 8, new Color(0.65f, 0.55f, 1f));

            var crystalFerry = Platform("Crystal ferry", terrain, new Vector2(106.8f, 1.3f), 2.8f);
            var ferryPath = Path("Crystal ferry / Low-Mid", routes, true, new Vector2(106.8f, 1.3f), new Vector2(111.4f, 2.7f));
            Follower(crystalFerry, ferryPath, 1.8f);
            Guide("Crystal ferry guide", routes, new Vector2(106.8f, 1.3f), new Vector2(111.4f, 2.7f));

            Platform("Crystal mid ledge", terrain, new Vector2(114.6f, 2.5f), 4.6f);
            Slime("Crystal Slime A", ruins.transform, Path("Crystal mid patrol", routes, true,
                new Vector2(113.0f, 2.89f), new Vector2(116.1f, 2.89f)), 1.25f);

            // 3. Vertical Wall-Jump Chimney (x: 117.0 - 121.2, y: 2.5 - 8.5)
            var leftWall = Solid("Chimney west wall", terrain, new Vector2(117.0f, 7.2f), new Vector2(0.95f, 6.8f), false);
            leftWall.GetComponentInChildren<SpriteRenderer>().color = new Color(0.35f, 0.45f, 0.78f);
            var rightWall = Solid("Chimney east wall", terrain, new Vector2(121.2f, 5.2f), new Vector2(0.95f, 9.6f), false);
            rightWall.GetComponentInChildren<SpriteRenderer>().color = new Color(0.35f, 0.45f, 0.78f);
            Sign("Wall jump tutorial", ruins.transform, "SALTO DE PARED\nDESLIZA Y SALTA ENTRE MUROS", new Vector2(119.1f, 5.2f), 5.6f);

            // 4. Upper Crystal Bridge, Breakable Crystal Wall & Final Guardian (x: 121.2 - 134.2)
            Platform("Upper crystal gallery", terrain, new Vector2(123.6f, 8.2f), 5.4f);
            BreakableCrystal("Breakable crystal barrier", ruins.transform, new Vector2(122.4f, 9.0f));
            Sign("Breakable tutorial", ruins.transform, "J / X  >  ROMPER CRISTAL", new Vector2(123.8f, 10.6f), 5.0f);

            Platform("Descending crystal ledge", terrain, new Vector2(127.6f, 5.8f), 4.0f);
            Slime("Crystal Slime B", ruins.transform, Path("Crystal upper patrol", routes, true,
                new Vector2(126.1f, 6.19f), new Vector2(129.1f, 6.19f)), 1.6f);

            Platform("Crystal exit bank", terrain, new Vector2(130.8f, 4.0f), 6.2f, true);
            Wall("Crystal east wall", terrain, 134.4f);
            Solid("Crystal gallery roof", terrain, new Vector2(124f, 12.6f), new Vector2(22f, 0.6f), false);

            // Fall recovery & Final Goal
            Hazard("Crystal fall recovery", ruins.transform, new Vector2(115f, -4.2f), new Vector2(44f, 1f))
                .GetComponent<CavernZone>().isFallRecovery = true;

            PortalArt("Crystal final threshold", ruins.transform, new Vector2(131.6f, 5.3f), new Color(0.72f, 0.55f, 1f));
            var goal = Hazard("Crystal final goal", ruins.transform, new Vector2(131.6f, 5.1f), new Vector2(1.3f, 2.5f));
            goal.layer = 0;
            goal.GetComponent<CavernZone>().isGoal = true;
            Sign("Final goal label", ruins.transform, "UMBRAL FINAL", new Vector2(131.6f, 7.2f), 4.5f);

            // Connect Zone 1 (DeepCavern) <-> Zone 2 (CrystalRuins)
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/SceneTransitionTrigger.prefab");
            var arrivalRuins = Point("Arrival from DeepCavern", ruins.transform, new Vector2(99f, 0.82f));
            var arrivalDeepFromRuins = Point("Arrival from CrystalRuins", depths.transform, new Vector2(79.2f, 1.52f));

            Transition(prefab, "DeepCavern to CrystalRuins", depths.transform, new Vector2(81.5f, 1.85f),
                manager, 1, 2, arrivalRuins, null);
            Sign("Crystal portal label", depths.transform, "03  >  RUINAS CRISTALIZADAS", new Vector2(81f, 3.8f), 5.2f);

            Transition(prefab, "CrystalRuins to DeepCavern", ruins.transform, new Vector2(96.8f, 1.2f),
                manager, 2, 1, arrivalDeepFromRuins, null);
            Sign("Return to Deep label", ruins.transform, "<  02  PROFUNDIDADES", new Vector2(97.2f, 3.4f), 4.8f);

            // Register 3 zones in CavernWorldManager
            manager.zones = new[] { entrance, depths, ruins };
            EditorUtility.SetDirty(manager);

            if (session.completionPanel != null)
            {
                var replay = session.completionPanel.transform.Find("Replay")?.GetComponent<TMP_Text>();
                if (replay != null)
                {
                    replay.text = "Has conquistado las tres zonas.\nPulsa R para reiniciar la expedicion.";
                    EditorUtility.SetDirty(replay);
                }
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = ruins.gameObject;

            return new
            {
                scene = scene.path,
                zones = manager.zones.Length,
                newZone = ruins.name,
                slimes = 2,
                ferries = 1,
                benches = 1,
                breakables = 1
            };
        }

        private static void DestroyIfExists(GameObject go)
        {
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
        }

        private static CavernLevelZone Zone(string name, string title, Transform parent, Vector2 cameraX, Vector2 cameraY, Vector2 progress)
        {
            var go = new GameObject(name, typeof(CavernLevelZone));
            go.transform.SetParent(parent, false);
            var zone = go.GetComponent<CavernLevelZone>();
            zone.displayName = title;
            zone.cameraX = cameraX;
            zone.cameraY = cameraY;
            zone.progressX = progress;
            return zone;
        }

        private static Transform Group(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static Transform Point(string name, Transform parent, Vector2 position)
        {
            var point = Group(name, parent);
            point.position = position;
            return point;
        }

        private static GameObject Platform(string name, Transform parent, Vector2 position, float width, bool bank = false)
        {
            var go = new GameObject(name, typeof(BoxCollider2D));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.layer = 20;
            var collider = go.GetComponent<BoxCollider2D>();
            float depth = bank ? 3.5f : 0.45f;
            collider.size = new Vector2(width, depth);
            collider.offset = Vector2.down * depth / 2f;
            Visual("Crystal surface", go.transform, Env("Mossy - FloatingPlatforms", bank ? 9 : 2),
                new Vector2(0f, bank ? -0.62f : -0.33f), new Vector2(width + 0.12f, bank ? 1.5f : 0.95f), 0,
                new Color(0.68f, 0.72f, 1f));
            if (bank)
                Visual("Deep crystal stone", go.transform, white, new Vector2(0f, -3f), new Vector2(width, 4f), -1,
                    new Color(0.025f, 0.018f, 0.055f));
            return go;
        }

        private static GameObject Solid(string name, Transform parent, Vector2 position, Vector2 size, bool rock)
        {
            var go = new GameObject(name, typeof(BoxCollider2D));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.layer = 20;
            go.GetComponent<BoxCollider2D>().size = size;
            if (rock)
                Visual("Rock cover", go.transform, Env("Mossy - Decorations&Hazards", 2), Vector2.zero, size, 8, new Color(0.7f, 0.75f, 1f));
            else
                Visual("Crystal stone", go.transform, Env("Mossy - FloatingPlatforms", 9), Vector2.zero, size, 8, new Color(0.35f, 0.42f, 0.72f));
            return go;
        }

        private static void Wall(string name, Transform parent, float x)
        {
            var wall = Solid(name, parent, new Vector2(x, 6f), new Vector2(1.3f, 16f), false);
            Visual("Vertical crystal moss", wall.transform, Env("Mossy - TileSet", 1), Vector2.zero, new Vector2(1.7f, 16f), 10,
                new Color(0.65f, 0.7f, 1f));
        }

        private static void BuildBench(string name, Transform parent, Vector2 position)
        {
            var go = new GameObject(name, typeof(BoxCollider2D), typeof(CavernBench));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var col = go.GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.8f, 1.5f);

            var bench = go.GetComponent<CavernBench>();
            bench.benchName = "Banco Cristalino";
            Visual("Bench base", go.transform, Env("Mossy - Decorations&Hazards", 2), new Vector2(0f, -0.15f),
                new Vector2(1.4f, 0.65f), 8, new Color(0.75f, 0.85f, 1f));
            bench.rune = Visual("Bench rune", go.transform, glow, new Vector2(0f, 0.35f),
                new Vector2(1.1f, 1.1f), 14, new Color(0.6f, 0.9f, 1f));
        }

        private static void BreakableCrystal(string name, Transform parent, Vector2 position)
        {
            var go = new GameObject(name, typeof(BoxCollider2D), typeof(CavernHealth), typeof(CavernBreakable));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.layer = 16;
            go.GetComponent<BoxCollider2D>().size = new Vector2(0.9f, 1.5f);
            var sr = Visual("Crystal cluster", go.transform, Env("Mossy - Decorations&Hazards", 2), Vector2.zero,
                new Vector2(1.05f, 1.6f), 12, new Color(0.72f, 0.65f, 1f));
            var health = go.GetComponent<CavernHealth>();
            health.maxHealth = 2;
            health.hitInvulnerability = 0.12f;
            health.visual = sr;
        }

        private static WaypointPath Path(string name, Transform parent, bool pingPong, params Vector2[] points)
        {
            var go = new GameObject(name, typeof(WaypointPath));
            go.transform.SetParent(parent, false);
            var path = go.GetComponent<WaypointPath>();
            path.pingPong = pingPong;
            path.points = points.Select((p, i) =>
                Point(points.Length == 2 ? (i == 0 ? "Waypoint A" : "Waypoint B") : "Waypoint " + i, go.transform, p)).ToArray();
            return path;
        }

        private static void Follower(GameObject platform, WaypointPath path, float speed)
        {
            var body = platform.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            var follower = platform.AddComponent<WaypointFollower>();
            follower.path = path;
            follower.speed = speed;
            follower.carryRiders = true;
            follower.ResetState();
        }

        private static void Slime(string name, Transform parent, WaypointPath path, float speed)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/PF_EnemySlime.prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            var follower = go.GetComponent<WaypointFollower>();
            follower.path = path;
            follower.speed = speed;
            follower.ResetState();
            PrefabUtility.RecordPrefabInstancePropertyModifications(follower);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        }

        private static GameObject Hazard(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(BoxCollider2D), typeof(CavernZone));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.layer = 21;
            var collider = go.GetComponent<BoxCollider2D>();
            collider.size = size;
            collider.isTrigger = true;
            return go;
        }

        private static void Transition(GameObject prefab, string name, Transform parent, Vector2 position, CavernWorldManager manager,
            int source, int destination, Transform arrival, CavernProjectileSwitch required)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.position = position;
            var portal = go.GetComponent<SceneTransitionTrigger>();
            portal.world = manager;
            portal.sourceZone = source;
            portal.destinationZone = destination;
            portal.arrivalPoint = arrival;
            portal.requiredSwitch = required;
            PrefabUtility.RecordPrefabInstancePropertyModifications(portal);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        }

        private static void PortalArt(string name, Transform parent, Vector2 localPosition, Color color)
        {
            Visual(name + " halo", parent, glow, localPosition, new Vector2(3f, 4f), -5, new Color(color.r, color.g, color.b, 0.45f));
            Visual(name + " ring", parent, ring, localPosition, new Vector2(1.4f, 2.6f), 15, color);
        }

        private static void Background(Transform parent, float center)
        {
            var background = Group("Crystal Environment", parent);
            Visual("Crystal backdrop", background, Generated("CaveGradient"), new Vector2(center, 6f), new Vector2(44f, 28f), -100,
                new Color(0.45f, 0.42f, 0.85f));
            for (int i = 0; i < 9; i++)
            {
                float x = center - 20f + i * 5f;
                Visual("Distant pillar " + i, background, Env("Mossy - BackgroundDecoration", i % 2), new Vector2(x, 5.5f), new Vector2(3f, 16f), -60,
                    new Color(0.16f, 0.14f, 0.36f));
                Visual("Hanging crystal fern " + i, background, Env("Mossy - Hanging Plants", i % 5), new Vector2(x, 11.5f), new Vector2(1f, 3.8f), 3,
                    new Color(0.65f, 0.7f, 1f));
                Visual("Crystal mist shaft " + i, background, glow, new Vector2(x + 1f, 6f), new Vector2(3.2f, 14f), -45,
                    new Color(0.45f, 0.4f, 0.95f, 0.16f));
            }
            var random = new System.Random(103);
            for (int i = 0; i < 42; i++)
                Visual("Crystal spore " + i, background, glow,
                    new Vector2(center - 19f + (float)random.NextDouble() * 38f, 1f + (float)random.NextDouble() * 10f),
                    Vector2.one * (0.08f + (float)random.NextDouble() * 0.11f), -20,
                    new Color(0.65f, 0.62f, 1f, 0.82f));
        }

        private static void Guide(string name, Transform parent, params Vector2[] points)
        {
            var go = new GameObject(name, typeof(LineRenderer));
            go.transform.SetParent(parent, false);
            var line = go.GetComponent<LineRenderer>();
            line.sharedMaterial = effects;
            line.widthMultiplier = 0.025f;
            line.startColor = line.endColor = new Color(0.62f, 0.55f, 1f, 0.35f);
            line.positionCount = points.Length;
            line.sortingOrder = -4;
            line.SetPositions(points.Select(p => new Vector3(p.x, p.y, 0f)).ToArray());
        }

        private static void Sign(string name, Transform parent, string content, Vector2 position, float width)
        {
            var go = new GameObject(name, typeof(TextMeshPro));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var text = go.GetComponent<TextMeshPro>();
            text.font = font;
            text.text = content;
            text.fontSize = 2.6f;
            text.color = new Color(0.78f, 0.84f, 1f);
            text.alignment = TextAlignmentOptions.Center;
            text.rectTransform.sizeDelta = new Vector2(width, 1.1f);
            text.GetComponent<MeshRenderer>().sortingOrder = 45;
        }

        private static SpriteRenderer Visual(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 size, int order, Color color)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1f);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = material;
            sr.sortingOrder = order;
            sr.color = color;
            return sr;
        }

        private static Sprite Generated(string name) => AssetDatabase.LoadAllAssetsAtPath(Root + "/Art/Generated/" + name + ".asset").OfType<Sprite>().First();
        private static Sprite Env(string atlas, int index) => AssetDatabase.LoadAllAssetsAtPath(Root + "/Art/Environment/" + atlas + ".png")
            .OfType<Sprite>().First(s => s.name == atlas + "_" + index);
    }
}
