using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MossyCavern.Editor
{
    public static class CavernWorldBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/MossyCavernWorld.unity";
        private const string Root = CavernLevelBuilder.Root;
        private static Material material;
        private static Material effects;
        private static Sprite white;
        private static Sprite glow;
        private static Sprite ring;
        private static TMP_FontAsset font;

        public static object Build()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                throw new InvalidOperationException("World scene exists; refusing to overwrite user work.");
            var level = GameObject.Find("MOSSY_CAVERN");
            var session = UnityEngine.Object.FindAnyObjectByType<CavernGameSession>();
            if (level == null || session == null || session.player.GetComponent<CavernCombat>() == null)
                throw new InvalidOperationException("Open the advanced MossyCavernPlayable scene first.");
            var scene = SceneManager.GetActiveScene();
            string original = scene.path;
            // Save to a NEW path before altering the hierarchy; original scene is untouched.
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("Could not save new world scene.");
            material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/CavernSpriteUnlit.mat");
            effects = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/RunicEffects.mat");
            white = Generated("White"); glow = Generated("Glow"); ring = Generated("PortalRing");
            font = session.objectiveText.font;
            var previous = new GameObject("_SingleLevel_Preserved").transform;
            var shared = new[] { session.player.transform, session.followCamera.transform,
                session.transform, session.introDirector.transform, GameObject.Find("Directional Light").transform,
                GameObject.Find("Cavern HUD").transform };
            var originalChildren = Enumerable.Range(0, level.transform.childCount).Select(i => level.transform.GetChild(i)).ToArray();
            foreach (var child in originalChildren)
                if (child != previous && !shared.Contains(child)) child.SetParent(previous, true);
            previous.gameObject.SetActive(false);

            var entrance = Zone("Level_01_Entrance", "Cueva Entrada", level.transform, new Vector2(6f, 25f), new Vector2(0f, 30f));
            var depths = Zone("Level_02_DeepCavern", "Profundidades Humedas", level.transform, new Vector2(54f, 77f), new Vector2(50f, 81f));
            Background(entrance.transform, 15f, false);
            Background(depths.transform, 65f, true);
            entrance.checkpoint = Point("Entrance checkpoint", entrance.transform, new Vector2(0.8f, 0.82f));
            depths.checkpoint = Point("DeepCavern checkpoint", depths.transform, new Vector2(51f, 0.82f));

            var terrain = Group("Terrain", entrance.transform);
            Platform("Tutorial moss bank", terrain, new Vector2(14.5f, 0f), 33f, true);
            Platform("Upper patrol A", terrain, new Vector2(6f, 2.2f), 4.8f);
            Platform("Upper patrol B", terrain, new Vector2(13f, 3.5f), 4.8f);
            Platform("Exit upper gallery", terrain, new Vector2(25.5f, 4.2f), 10.6f);
            Wall("Entrance west wall", terrain, -2.6f);
            Wall("Entrance east wall", terrain, 31.5f);
            Solid("Exit gallery roof", terrain, new Vector2(25f, 9.8f), new Vector2(12f, 0.6f), false);
            var routes = Group("Waypoint Routes", entrance.transform);
            Slime("Entrance Slime A", entrance.transform, Path("Patrol A-B / upper west", routes, true,
                new Vector2(4.3f, 2.59f), new Vector2(7.6f, 2.59f)), 0.85f);
            Slime("Entrance Slime B", entrance.transform, Path("Patrol A-B / upper east", routes, true,
                new Vector2(11.3f, 3.89f), new Vector2(14.7f, 3.89f)), 1.05f);
            var elevator = Platform("Vertical waypoint elevator", terrain, new Vector2(18.7f, 0.3f), 2.6f);
            Follower(elevator, Path("Elevator / Low-High", routes, true, new Vector2(18.7f, 0.3f), new Vector2(18.7f, 4.2f)), 1.6f);
            Guide("Elevator guide", routes, new Vector2(18.7f, 0.3f), new Vector2(18.7f, 4.2f));
            Sign("Movement tutorial", entrance.transform, "A / D   MOVER\nESPACIO x2   DOBLE SALTO", new Vector2(2.2f, 3.1f), 5.5f);
            Sign("Elevator tutorial", entrance.transform, "ASCENSOR\nESPERA Y SUBE", new Vector2(18.7f, 6.8f), 4f);

            var puzzle = Group("Predictive Projectile Puzzle", entrance.transform);
            var doorObject = new GameObject("Mossy_Door", typeof(MossyDoor));
            doorObject.transform.SetParent(puzzle, false);
            var door = doorObject.GetComponent<MossyDoor>();
            var barrier = Solid("Organic barrier", doorObject.transform, new Vector2(27.5f, 6.9f), new Vector2(0.85f, 5.4f), false);
            door.organicBarrier = barrier;
            Visual("Organic moss seal", barrier.transform, Env("Mossy - TileSet", 1), Vector2.zero, new Vector2(1.1f, 5.6f), 16, new Color(0.55f, 0.95f, 0.65f));
            for (int i = 0; i < 5; i++) Visual("Seal glyph " + i, barrier.transform, glow,
                new Vector2(0f, -1.8f + i * 0.9f), Vector2.one * 0.4f, 18, new Color(0.45f, 1f, 0.65f));
            var cover = Solid("Ballistic cover / direct shot blocked", puzzle, new Vector2(23.6f, 5.45f), new Vector2(0.7f, 2.5f), true);
            cover.GetComponentInChildren<SpriteRenderer>().color = new Color(0.65f, 0.8f, 0.7f);
            var target = new GameObject("Elevated projectile-only target", typeof(CircleCollider2D), typeof(CavernProjectileSwitch));
            target.transform.SetParent(puzzle, false);
            target.transform.position = new Vector3(25.8f, 7f);
            target.layer = 16;
            target.GetComponent<CircleCollider2D>().radius = 0.38f;
            target.GetComponent<CircleCollider2D>().isTrigger = true;
            var receiver = target.GetComponent<CavernProjectileSwitch>();
            receiver.door = door;
            receiver.rune = Visual("Target ring", target.transform, ring, Vector2.zero, Vector2.one * 0.95f, 26, new Color(1f, 0.72f, 0.2f));
            Visual("Target glow", target.transform, glow, Vector2.zero, Vector2.one * 1.3f, 24, new Color(1f, 0.7f, 0.15f, 0.5f));
            Point("Ballistic firing position", puzzle, new Vector2(21.5f, 4.92f));
            Visual("Firing pad", puzzle, glow, new Vector2(21.5f, 4.24f), new Vector2(1.6f, 0.18f), 20, new Color(1f, 0.75f, 0.3f));
            Sign("Ballistic instructions", entrance.transform, "RMB / Q   APUNTAR   +   LMB / F   LANZAR\nARCO ALTO SOBRE LA COBERTURA", new Vector2(23.4f, 8.75f), 8f);

            var deepTerrain = Group("Terrain", depths.transform);
            Platform("Deep entrance refuge", deepTerrain, new Vector2(51f, 0f), 8f, true);
            Platform("Deep central refuge", deepTerrain, new Vector2(64f, 2.8f), 3.3f);
            Platform("Deep exit bank", deepTerrain, new Vector2(78f, 0.7f), 10f, true);
            Wall("Deep west wall", deepTerrain, 46.2f);
            Wall("Deep east wall", deepTerrain, 84f);
            var deepRoutes = Group("Waypoint Routes", depths.transform);
            var ferryA = Platform("Floating ferry / L circuit", deepTerrain, new Vector2(55.8f, 1.2f), 3f);
            Follower(ferryA, Path("Ferry A / continuous L loop", deepRoutes, false,
                new Vector2(55.8f, 1.2f), new Vector2(60f, 1.2f), new Vector2(60f, 3.5f), new Vector2(55.8f, 3.5f)), 1.7f);
            Guide("Ferry A guide", deepRoutes, new Vector2(55.8f, 1.2f), new Vector2(60f, 1.2f), new Vector2(60f, 3.5f), new Vector2(55.8f, 3.5f), new Vector2(55.8f, 1.2f));
            var ferryB = Platform("Floating ferry / diagonal circuit", deepTerrain, new Vector2(66.2f, 2.3f), 3f);
            Follower(ferryB, Path("Ferry B / continuous diagonal loop", deepRoutes, false,
                new Vector2(66.2f, 2.3f), new Vector2(69.5f, 4.1f), new Vector2(72f, 2f), new Vector2(69.3f, 1.1f)), 1.9f);
            Guide("Ferry B guide", deepRoutes, new Vector2(66.2f, 2.3f), new Vector2(69.5f, 4.1f), new Vector2(72f, 2f), new Vector2(69.3f, 1.1f), new Vector2(66.2f, 2.3f));
            Slime("Deep Slime / central refuge", depths.transform, Path("Central refuge patrol", deepRoutes, true,
                new Vector2(63.1f, 3.19f), new Vector2(64.9f, 3.19f)), 0.65f);
            Slime("Deep Slime / exit bank", depths.transform, Path("Deep exit patrol", deepRoutes, true,
                new Vector2(76f, 1.09f), new Vector2(79.5f, 1.09f)), 1.4f);
            var acid = Hazard("Acid lake", depths.transform, new Vector2(64f, -0.8f), new Vector2(18f, 1.6f));
            Visual("Acid surface", acid.transform, white, Vector2.zero, new Vector2(18f, 1.2f), 6, new Color(0.15f, 0.8f, 0.48f, 0.65f));
            for (int i = 0; i < 6; i++) Visual("Submerged thorns " + i, acid.transform, Env("Mossy - Decorations&Hazards", 3),
                new Vector2(-7.5f + i * 3f, 0f), new Vector2(3f, 1.3f), 8, new Color(0.6f, 0.9f, 0.5f));
            Hazard("Entrance fall recovery", entrance.transform, new Vector2(14f, -4.2f), new Vector2(38f, 1f)).GetComponent<CavernZone>().isFallRecovery = true;
            Hazard("Deep fall recovery", depths.transform, new Vector2(65f, -4.2f), new Vector2(40f, 1f)).GetComponent<CavernZone>().isFallRecovery = true;
            Sign("Deep tutorial", depths.transform, "PROFUNDIDADES HUMEDAS\nFERRIS EN CIRCUITO  /  ACIDO BAJO TUS PIES", new Vector2(53f, 5.5f), 9f);
            PortalArt("Deep final threshold", depths.transform, new Vector2(81f, 2.1f), new Color(0.35f, 1f, 0.85f));
            var goal = Hazard("Deep final goal", depths.transform, new Vector2(81f, 1.8f), new Vector2(1.2f, 2.3f));
            goal.layer = 0; goal.GetComponent<CavernZone>().isGoal = true;

            var manager = new GameObject("Cavern World Manager", typeof(CavernWorldManager)).GetComponent<CavernWorldManager>();
            manager.transform.SetParent(level.transform, false);
            manager.session = session;
            manager.zones = new[] { entrance, depths };
            manager.entranceSwitch = receiver;
            manager.chapterText = GameObject.Find("Cavern HUD/Header/Chapter").GetComponent<TMP_Text>();
            manager.subtitleText = GameObject.Find("Cavern HUD/Header/Subtitle").GetComponent<TMP_Text>();
            manager.subtitleText.text = "CUEVA ENTRADA";
            session.world = manager;
            session.spawnPoint = entrance.checkpoint;
            session.followCamera.minX = 6f; session.followCamera.maxX = 25f;
            session.followCamera.minY = 2.8f; session.followCamera.maxY = 6.2f;
            session.followCamera.introFocus = new Vector2(22f, 6.2f);
            session.followCamera.transform.position = new Vector3(6f, 2.8f, -10f);
            session.player.transform.position = entrance.checkpoint.position;
            session.player.GetComponent<Rigidbody2D>().position = entrance.checkpoint.position;
            var combat = session.player.GetComponent<CavernCombat>();
            combat.predictor.worldRoot = level.transform;
            combat.predictor.Hide();
            PrefabUtility.RecordPrefabInstancePropertyModifications(combat.predictor);
            PrefabUtility.RecordPrefabInstancePropertyModifications(session.player.transform);
            GameObject.Find("Cavern HUD/Controls/Hint").GetComponent<TMP_Text>().text = "DIANA = PUERTA";
            return FinishConnections(original);
        }

        public static object FinishConnections(string original = CavernLevelBuilder.ScenePath)
        {
            if (Application.isPlaying || SceneManager.GetActiveScene().path != ScenePath)
                throw new InvalidOperationException("Open the generated world scene outside Play Mode.");
            var manager = UnityEngine.Object.FindAnyObjectByType<CavernWorldManager>();
            if (manager == null || UnityEngine.Object.FindObjectsByType<SceneTransitionTrigger>().Length != 0)
                throw new InvalidOperationException("Expected the unconnected, freshly generated world.");
            var session = manager.session;
            var entrance = manager.zones[0]; var depths = manager.zones[1];
            var receiver = manager.entranceSwitch;
            var scene = SceneManager.GetActiveScene();
            material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/CavernSpriteUnlit.mat");
            white = Generated("White"); glow = Generated("Glow"); ring = Generated("PortalRing");
            font = session.objectiveText.font;
            session.completionPanel.transform.Find("Replay").GetComponent<TMP_Text>().text = "Has cruzado ambas zonas.\nPulsa R para reiniciar la expedicion.";
            var prefab = TransitionPrefab();
            var arrivalDeep = Point("Arrival from Entrance", depths.transform, new Vector2(51f, 0.82f));
            var arrivalEntrance = Point("Arrival from DeepCavern", entrance.transform, new Vector2(28f, 4.92f));
            Transition(prefab, "Entrance to DeepCavern", entrance.transform, new Vector2(29.7f, 5.35f), manager, 0, 1, arrivalDeep, receiver);
            Transition(prefab, "DeepCavern to Entrance", depths.transform, new Vector2(48.8f, 1.2f), manager, 1, 0, arrivalEntrance, null);
            Sign("Entrance portal label", entrance.transform, "02  >  PROFUNDIDADES", new Vector2(29f, 7.25f), 4f);
            Sign("Return portal label", depths.transform, "<  01  ENTRADA", new Vector2(49f, 3.4f), 4f);
            receiver.ResetState();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = entrance.gameObject;
            return new { scene = ScenePath, originalPreserved = original, zones = 2, slimes = 4, elevator = 1, loopFerries = 2,
                transitionPrefab = AssetDatabase.GetAssetPath(prefab), projectileOnlyPuzzle = receiver.name };
        }

        private static CavernLevelZone Zone(string name, string title, Transform parent, Vector2 camera, Vector2 progress)
        {
            var go = new GameObject(name, typeof(CavernLevelZone));
            go.transform.SetParent(parent, false);
            var zone = go.GetComponent<CavernLevelZone>();
            zone.displayName = title; zone.cameraX = camera; zone.progressX = progress;
            return zone;
        }

        private static Transform Group(string name, Transform parent)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); return go.transform;
        }

        private static Transform Point(string name, Transform parent, Vector2 position)
        {
            var point = Group(name, parent); point.position = position; return point;
        }

        private static GameObject Platform(string name, Transform parent, Vector2 position, float width, bool bank = false)
        {
            var go = new GameObject(name, typeof(BoxCollider2D));
            go.transform.SetParent(parent, false); go.transform.position = position; go.layer = 20;
            var collider = go.GetComponent<BoxCollider2D>();
            float depth = bank ? 3.5f : 0.45f;
            collider.size = new Vector2(width, depth); collider.offset = Vector2.down * depth / 2f;
            Visual("Moss surface", go.transform, Env("Mossy - FloatingPlatforms", bank ? 9 : 2),
                new Vector2(0f, bank ? -0.62f : -0.33f), new Vector2(width + 0.12f, bank ? 1.5f : 0.95f), 0, Color.white);
            if (bank) Visual("Deep stone", go.transform, white, new Vector2(0f, -3f), new Vector2(width, 4f), -1, new Color(0.007f, 0.018f, 0.025f));
            return go;
        }

        private static GameObject Solid(string name, Transform parent, Vector2 position, Vector2 size, bool rock)
        {
            var go = new GameObject(name, typeof(BoxCollider2D));
            go.transform.SetParent(parent, false); go.transform.position = position; go.layer = 20;
            go.GetComponent<BoxCollider2D>().size = size;
            if (rock)
            {
                Visual("Rock cover", go.transform, Env("Mossy - Decorations&Hazards", 2), Vector2.zero, size, 8, Color.white);
            }
            else Visual("Moss stone", go.transform, Env("Mossy - FloatingPlatforms", 9), Vector2.zero, size, 8, new Color(0.3f, 0.45f, 0.4f));
            return go;
        }

        private static void Wall(string name, Transform parent, float x)
        {
            var wall = Solid(name, parent, new Vector2(x, 4f), new Vector2(1.3f, 14f), false);
            Visual("Vertical moss", wall.transform, Env("Mossy - TileSet", 1), Vector2.zero, new Vector2(1.7f, 14f), 10, Color.white);
        }

        private static WaypointPath Path(string name, Transform parent, bool pingPong, params Vector2[] points)
        {
            var go = new GameObject(name, typeof(WaypointPath)); go.transform.SetParent(parent, false);
            var path = go.GetComponent<WaypointPath>(); path.pingPong = pingPong;
            path.points = points.Select((p, i) => Point(points.Length == 2 ? (i == 0 ? "Waypoint A" : "Waypoint B") : "Waypoint " + i, go.transform, p)).ToArray();
            return path;
        }

        private static void Follower(GameObject platform, WaypointPath path, float speed)
        {
            var body = platform.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic;
            var follower = platform.AddComponent<WaypointFollower>();
            follower.path = path; follower.speed = speed; follower.carryRiders = true; follower.ResetState();
        }

        private static void Slime(string name, Transform parent, WaypointPath path, float speed)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/PF_EnemySlime.prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent); go.name = name;
            var follower = go.GetComponent<WaypointFollower>(); follower.path = path; follower.speed = speed; follower.ResetState();
            PrefabUtility.RecordPrefabInstancePropertyModifications(follower);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        }

        private static GameObject Hazard(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(BoxCollider2D), typeof(CavernZone));
            go.transform.SetParent(parent, false); go.transform.position = position; go.layer = 21;
            var collider = go.GetComponent<BoxCollider2D>(); collider.size = size; collider.isTrigger = true;
            return go;
        }

        private static GameObject TransitionPrefab()
        {
            string path = Root + "/Prefabs/SceneTransitionTrigger.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var go = new GameObject("SceneTransitionTrigger", typeof(BoxCollider2D), typeof(SceneTransitionTrigger));
            go.GetComponent<BoxCollider2D>().isTrigger = true;
            go.GetComponent<BoxCollider2D>().size = new Vector2(1f, 2.3f);
            PortalArt("Zone portal", go.transform, Vector2.zero, new Color(0.4f, 0.8f, 1f));
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static void Transition(GameObject prefab, string name, Transform parent, Vector2 position, CavernWorldManager manager,
            int source, int destination, Transform arrival, CavernProjectileSwitch required)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name; go.transform.position = position;
            var portal = go.GetComponent<SceneTransitionTrigger>();
            portal.world = manager; portal.sourceZone = source; portal.destinationZone = destination;
            portal.arrivalPoint = arrival; portal.requiredSwitch = required;
            PrefabUtility.RecordPrefabInstancePropertyModifications(portal);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        }

        private static void PortalArt(string name, Transform parent, Vector2 localPosition, Color color)
        {
            Visual(name + " halo", parent, glow, localPosition, new Vector2(3f, 4f), -5, new Color(color.r, color.g, color.b, 0.45f));
            Visual(name + " ring", parent, ring, localPosition, new Vector2(1.4f, 2.6f), 15, color);
        }

        private static void Background(Transform parent, float center, bool deep)
        {
            var background = Group("Mossy Environment", parent);
            Visual("Cavern backdrop", background, Generated("CaveGradient"), new Vector2(center, 4f), new Vector2(40f, 24f), -100,
                deep ? new Color(0.45f, 0.75f, 1f) : Color.white);
            for (int i = 0; i < 8; i++)
            {
                float x = center - 18f + i * 5f;
                Visual("Distant pillar " + i, background, Env("Mossy - BackgroundDecoration", i % 2), new Vector2(x, 4f), new Vector2(3f, 14f), -60,
                    deep ? new Color(0.08f, 0.25f, 0.36f) : new Color(0.14f, 0.3f, 0.27f));
                Visual("Hanging fern " + i, background, Env("Mossy - Hanging Plants", i % 5), new Vector2(x, 9f), new Vector2(1f, 3.6f), 3,
                    deep ? new Color(0.55f, 0.85f, 1f) : Color.white);
                Visual("Mist shaft " + i, background, glow, new Vector2(x + 1f, 5f), new Vector2(3f, 12f), -45,
                    deep ? new Color(0.15f, 0.7f, 1f, 0.18f) : new Color(0.2f, 0.7f, 0.4f, 0.13f));
            }
            var random = new System.Random(deep ? 71 : 42);
            for (int i = 0; i < 35; i++) Visual("Luminous spore " + i, background, glow,
                new Vector2(center - 17f + (float)random.NextDouble() * 34f, 1f + (float)random.NextDouble() * 8f),
                Vector2.one * (0.08f + (float)random.NextDouble() * 0.1f), -20,
                deep ? new Color(0.2f, 0.85f, 1f, 0.8f) : new Color(0.55f, 1f, 0.6f, 0.8f));
        }

        private static void Guide(string name, Transform parent, params Vector2[] points)
        {
            var go = new GameObject(name, typeof(LineRenderer)); go.transform.SetParent(parent, false);
            var line = go.GetComponent<LineRenderer>(); line.sharedMaterial = effects;
            line.widthMultiplier = 0.025f; line.startColor = line.endColor = new Color(0.3f, 0.8f, 0.9f, 0.3f);
            line.positionCount = points.Length; line.sortingOrder = -4;
            line.SetPositions(points.Select(p => new Vector3(p.x, p.y, 0f)).ToArray());
        }

        private static void Sign(string name, Transform parent, string content, Vector2 position, float width)
        {
            var go = new GameObject(name, typeof(TextMeshPro)); go.transform.SetParent(parent, false); go.transform.position = position;
            var text = go.GetComponent<TextMeshPro>(); text.font = font; text.text = content;
            text.fontSize = 2.6f; text.color = new Color(0.7f, 0.92f, 0.82f);
            text.alignment = TextAlignmentOptions.Center; text.rectTransform.sizeDelta = new Vector2(width, 1.1f);
            text.GetComponent<MeshRenderer>().sortingOrder = 45;
        }

        private static SpriteRenderer Visual(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 size, int order, Color color)
        {
            var go = new GameObject(name, typeof(SpriteRenderer)); go.transform.SetParent(parent, false); go.transform.localPosition = position;
            go.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1f);
            var sr = go.GetComponent<SpriteRenderer>(); sr.sprite = sprite; sr.sharedMaterial = material;
            sr.sortingOrder = order; sr.color = color; return sr;
        }

        private static Sprite Generated(string name) => AssetDatabase.LoadAllAssetsAtPath(Root + "/Art/Generated/" + name + ".asset").OfType<Sprite>().First();
        private static Sprite Env(string atlas, int index) => AssetDatabase.LoadAllAssetsAtPath(Root + "/Art/Environment/" + atlas + ".png")
            .OfType<Sprite>().First(s => s.name == atlas + "_" + index);
    }
}
