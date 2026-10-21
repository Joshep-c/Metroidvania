using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MossyCavern.Editor
{
    public static class CavernAdvancedSetup
    {
        private const string Root = CavernLevelBuilder.Root;
        private static Transform advanced;
        private static Material spriteMaterial;
        private static Material effectsMaterial;
        private static Sprite white;
        private static Sprite glow;

        public static object Install()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            var level = GameObject.Find("MOSSY_CAVERN");
            if (level == null) throw new InvalidOperationException("Open MossyCavernPlayable first.");
            if (GameObject.Find("Advanced Gameplay") != null) throw new InvalidOperationException("Advanced gameplay is already installed; preserving the current scene.");
            Folder("Assets/_Project/Scenes/Backups");
            string backup = "Assets/_Project/Scenes/Backups/MossyCavern_BeforeAbilities.unity";
            var scene = SceneManager.GetActiveScene();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) EditorSceneManager.SaveScene(scene, backup, true);
            Folder(Root + "/Art/Slimes/Green");
            Folder(Root + "/Art/Slimes/Orange");
            spriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/CavernSpriteUnlit.mat");
            effectsMaterial = new Material(Shader.Find("Sprites/Default")) { name = "Runic effects" };
            AssetDatabase.CreateAsset(effectsMaterial, Root + "/Materials/RunicEffects.mat");
            white = Generated("White");
            glow = Generated("Glow");
            var green = CopySlimeFrames("SlimeGreen", "Green");
            var orange = CopySlimeFrames("SlimeOrange", "Orange");
            advanced = new GameObject("Advanced Gameplay").transform;
            advanced.SetParent(level.transform);

            var routes = new GameObject("Waypoint Routes").transform;
            routes.SetParent(advanced);
            MovingPlatform("Step 02 - above thorns", Path("Floating bridge path", routes, new Vector2(8.1f, 2.45f), new Vector2(10f, 2.75f)), 0.7f);
            MovingPlatform("Last stepping stone", Path("Final ferry path", routes, new Vector2(17.6f, 1.5f), new Vector2(20.8f, 1.95f)), 1.1f);
            Slime("EnemySlime - West", green, Path("West patrol", routes, new Vector2(3.8f, 0.39f), new Vector2(6.2f, 0.39f)), 0.8f);
            Slime("EnemySlime - Central", orange, Path("Central patrol", routes, new Vector2(11.8f, 0.39f), new Vector2(14.5f, 0.39f)), 1.05f);
            Slime("EnemySlime - Exit", green, Path("Exit patrol", routes, new Vector2(26f, 1.09f), new Vector2(28.7f, 1.09f)), 1.15f);
            Rock("Breakable moss stone 01", new Vector2(16f, 0.45f));
            Rock("Breakable moss stone 02", new Vector2(24.3f, 1.15f));
            var barrier = new GameObject("Runic barrier", typeof(BoxCollider2D));
            barrier.transform.SetParent(advanced);
            barrier.transform.position = new Vector3(25.3f, 2.2f);
            barrier.layer = 20;
            barrier.GetComponent<BoxCollider2D>().size = new Vector2(0.55f, 3f);
            Visual("Sealed vine", barrier.transform, Env(21), Vector2.zero, new Vector2(0.7f, 3.2f), 15, new Color(0.7f, 0.85f, 0.9f));
            for (int i = 0; i < 4; i++) Visual("Barrier glyph", barrier.transform, glow,
                new Vector2(0f, -0.9f + i * 0.6f), Vector2.one * 0.35f, 17, new Color(0.4f, 0.9f, 1f));
            var rune = new GameObject("Rune switch - E to open", typeof(CavernInteractable));
            rune.transform.SetParent(advanced);
            rune.transform.position = new Vector3(23f, 1.45f);
            Visual("Rune pedestal", rune.transform, Env(2), new Vector2(0f, -0.32f), new Vector2(0.6f, 0.9f), 10, Color.white);
            var runeVisual = Visual("Rune glow", rune.transform, Generated("PortalRing"), Vector2.up * 0.2f, Vector2.one * 0.7f, 18, new Color(1f, 0.65f, 0.2f));
            var interactable = rune.GetComponent<CavernInteractable>();
            interactable.barrier = barrier;
            interactable.rune = runeVisual;

            var player = GameObject.Find("BlueWizard Player").GetComponent<CavernPlayerController>();
            var health = player.gameObject.AddComponent<CavernHealth>();
            health.maxHealth = 5;
            health.visual = player.visual;
            health.hitInvulnerability = 0.85f;
            player.groundMask = (1 << 20) | (1 << 16);
            var dash = new GameObject("Dash trail", typeof(TrailRenderer));
            dash.transform.SetParent(player.transform, false);
            var dashTrail = dash.GetComponent<TrailRenderer>();
            ConfigureTrail(dashTrail, 0.16f, 0.75f, new Color(0.3f, 0.85f, 1f, 0.8f));
            player.dashTrail = dashTrail;
            var combat = player.gameObject.AddComponent<CavernCombat>();
            var predictionObject = new GameObject("Physics trajectory", typeof(LineRenderer), typeof(CavernTrajectoryPredictor));
            predictionObject.transform.SetParent(player.transform, false);
            var predictor = predictionObject.GetComponent<CavernTrajectoryPredictor>();
            predictor.line = predictionObject.GetComponent<LineRenderer>();
            ConfigureLine(predictor.line, 0.045f, 38, new Color(1f, 0.86f, 0.4f));
            predictor.line.useWorldSpace = true;
            predictor.collisionMask = (1 << 20) | (1 << 9) | (1 << 16);
            predictor.impactMarker = Visual("Predicted impact", player.transform, Generated("PortalRing"), Vector2.zero,
                Vector2.one * 0.35f, 39, new Color(1f, 0.8f, 0.3f)).transform;
            predictor.Hide();
            var hitboxObject = new GameObject("Temporary melee hitbox", typeof(BoxCollider2D));
            hitboxObject.layer = 2;
            hitboxObject.transform.SetParent(player.transform, false);
            var hitbox = hitboxObject.GetComponent<BoxCollider2D>();
            hitbox.isTrigger = true;
            hitbox.size = new Vector2(1.25f, 1.4f);
            hitbox.enabled = false;
            var slashObject = new GameObject("Melee arc", typeof(LineRenderer));
            slashObject.transform.SetParent(player.transform, false);
            var slash = slashObject.GetComponent<LineRenderer>();
            ConfigureLine(slash, 0.14f, 35, new Color(0.65f, 1f, 0.9f));
            slash.positionCount = 15;
            slash.useWorldSpace = false;
            slash.enabled = false;
            combat.predictor = predictor;
            combat.meleeHitbox = hitbox;
            combat.slashVisual = slash;
            combat.meleeMask = (1 << 9) | (1 << 16);
            combat.projectilePrefab = ProjectilePrefab(predictor.collisionMask);
            PrefabUtility.SaveAsPrefabAssetAndConnect(player.gameObject, Root + "/Prefabs/PF_CavernPlayerAdvanced.prefab", InteractionMode.AutomatedAction);
            predictor.worldRoot = level.transform;
            PrefabUtility.RecordPrefabInstancePropertyModifications(predictor);
            GameObject.Find("Fall recovery").GetComponent<CavernZone>().isFallRecovery = true;
            UpdateHUD(GameObject.Find("Cavern Game Session").GetComponent<CavernGameSession>());
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = player.gameObject;
            return new { scene = scene.path, backup, slimes = 3, movingPlatforms = 2, waypointPaths = 5, breakables = 2, runeSwitches = 1,
                projectile = AssetDatabase.GetAssetPath(combat.projectilePrefab), health = health.maxHealth };
        }

        private static Sprite[] CopySlimeFrames(string sourceFolder, string destinationFolder)
        {
            return AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/ThirdParty/Slimes/" + sourceFolder })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, StringComparer.Ordinal).Select(source => {
                    string destination = Root + "/Art/Slimes/" + destinationFolder + "/" + System.IO.Path.GetFileName(source);
                    if (AssetDatabase.LoadAssetAtPath<Texture2D>(destination) == null) AssetDatabase.CopyAsset(source, destination);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
                    importer.spritePixelsPerUnit = 512f;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.mipmapEnabled = false;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.SaveAndReimport();
                    return AssetDatabase.LoadAllAssetsAtPath(destination).OfType<Sprite>().First();
                }).ToArray();
        }

        private static WaypointPath Path(string name, Transform parent, params Vector2[] points)
        {
            var go = new GameObject(name, typeof(WaypointPath));
            go.transform.SetParent(parent);
            var path = go.GetComponent<WaypointPath>();
            path.points = points.Select((position, i) => {
                var point = new GameObject("Waypoint " + i).transform;
                point.SetParent(go.transform);
                point.position = position;
                return point;
            }).ToArray();
            return path;
        }

        private static void MovingPlatform(string name, WaypointPath path, float speed)
        {
            var platform = GameObject.Find(name);
            var follower = platform.AddComponent<WaypointFollower>();
            follower.path = path;
            follower.speed = speed;
            follower.carryRiders = true;
            platform.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            follower.ResetState();
            var guide = new GameObject(name + " route guide", typeof(LineRenderer));
            guide.transform.SetParent(advanced);
            var line = guide.GetComponent<LineRenderer>();
            ConfigureLine(line, 0.022f, -3, new Color(0.2f, 0.8f, 0.65f, 0.35f));
            line.useWorldSpace = true;
            line.positionCount = path.points.Length;
            line.SetPositions(path.points.Select(p => p.position).ToArray());
        }

        private static void Slime(string name, Sprite[] frames, WaypointPath path, float speed)
        {
            var go = new GameObject(name, typeof(Rigidbody2D), typeof(CapsuleCollider2D), typeof(WaypointFollower), typeof(CavernHealth));
            go.transform.SetParent(advanced);
            go.layer = 9;
            go.tag = "Enemy";
            var visual = Visual("Animated slime", go.transform, frames[0], Vector2.zero, new Vector2(1.18f, 0.72f), 20, Color.white);
            var collider = go.GetComponent<CapsuleCollider2D>();
            collider.direction = CapsuleDirection2D.Horizontal;
            collider.size = new Vector2(1.04f, 0.68f);
            collider.isTrigger = true;
            var follower = go.GetComponent<WaypointFollower>();
            follower.path = path;
            follower.speed = speed;
            follower.facingSprite = visual;
            go.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            follower.ResetState();
            var health = go.GetComponent<CavernHealth>();
            health.maxHealth = 3;
            health.hitInvulnerability = 0.18f;
            health.visual = visual;
            var slime = go.AddComponent<EnemySlime>();
            slime.frames = frames;
            slime.visual = visual;
            Visual("Health background", go.transform, white, new Vector2(0f, 0.7f), new Vector2(1f, 0.08f), 30, new Color(0.03f, 0.05f, 0.06f));
            var fill = new GameObject("Health fill").transform;
            fill.SetParent(go.transform, false);
            fill.localPosition = new Vector3(-0.48f, 0.7f);
            Visual("Health", fill, white, new Vector2(0.48f, 0f), new Vector2(0.96f, 0.05f), 31, new Color(0.5f, 0.95f, 0.35f));
            slime.healthBar = fill;
            if (name.EndsWith("West")) PrefabUtility.SaveAsPrefabAsset(go, Root + "/Prefabs/PF_EnemySlime.prefab");
        }

        private static void Rock(string name, Vector2 position)
        {
            var go = new GameObject(name, typeof(BoxCollider2D), typeof(CavernHealth), typeof(CavernBreakable));
            go.transform.SetParent(advanced);
            go.transform.position = position;
            go.layer = 16;
            go.GetComponent<BoxCollider2D>().size = new Vector2(0.85f, 0.9f);
            var sr = Visual("Cracked moss rock", go.transform, Env(2), Vector2.zero, new Vector2(0.95f, 1f), 10, new Color(0.8f, 0.9f, 0.95f));
            var health = go.GetComponent<CavernHealth>();
            health.maxHealth = 2;
            health.hitInvulnerability = 0.12f;
            health.visual = sr;
        }

        private static CavernProjectile ProjectilePrefab(LayerMask mask)
        {
            var go = new GameObject("Cavern orb", typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(CavernProjectile));
            go.layer = 19;
            var body = go.GetComponent<Rigidbody2D>();
            body.mass = 0.25f;
            body.gravityScale = 1.4f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = go.GetComponent<CircleCollider2D>();
            collider.radius = 0.12f;
            collider.isTrigger = true;
            var projectile = go.GetComponent<CavernProjectile>();
            projectile.collisionMask = mask;
            Visual("Orb glow", go.transform, glow, Vector2.zero, Vector2.one * 0.6f, 36, new Color(1f, 0.8f, 0.25f));
            Visual("Orb core", go.transform, Generated("PortalRing"), Vector2.zero, Vector2.one * 0.24f, 37, Color.white);
            ConfigureTrail(go.AddComponent<TrailRenderer>(), 0.18f, 0.18f, new Color(1f, 0.8f, 0.3f));
            go.GetComponent<TrailRenderer>().emitting = true;
            var asset = PrefabUtility.SaveAsPrefabAsset(go, Root + "/Prefabs/PF_CavernOrb.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return asset.GetComponent<CavernProjectile>();
        }

        private static void UpdateHUD(CavernGameSession session)
        {
            var header = GameObject.Find("Cavern HUD/Header").transform;
            var footer = GameObject.Find("Cavern HUD/Controls").GetComponent<RectTransform>();
            footer.offsetMax = new Vector2(0f, 100f);
            GameObject.Find("Cavern HUD/Controls/Keys").GetComponent<TMP_Text>().text = "A/D  MOVER   |   ESPACIO  DOBLE SALTO   |   SHIFT  DASH   |   J  MELEE";
            GameObject.Find("Cavern HUD/Controls/Hint").GetComponent<TMP_Text>().text = "ESPINAS = DANO";
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            session.healthText = Text(header, "Player health", "VITALIDAD  5 / 5", new Vector2(580f, -32f), new Vector2(400f, 30f), 18, font);
            session.abilityText = Text(header, "Ability status", "DASH LISTO  /  SALTO AEREO LISTO", new Vector2(580f, -68f), new Vector2(400f, 24f), 12, font);
            Text(footer, "Combat controls", "RMB/Q  APUNTAR   |   LMB/F  LANZAR   |   E  ACTIVAR SELLO   |   R  REINICIAR", new Vector2(40f, -59f), new Vector2(1150f, 26f), 15, font);
            session.interactionText = Text(footer, "Interaction prompt", "", new Vector2(1210f, -55f), new Vector2(350f, 30f), 16, font);
        }

        private static TMP_Text Text(Transform parent, string name, string content, Vector2 position, Vector2 size, float fontSize, TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = font; text.text = content; text.fontSize = fontSize;
            text.color = new Color(0.65f, 0.9f, 0.85f); text.raycastTarget = false;
            return text;
        }

        private static SpriteRenderer Visual(string name, Transform parent, Sprite sprite, Vector2 localPosition, Vector2 size, int order, Color color)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1f);
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite; renderer.sharedMaterial = spriteMaterial; renderer.sortingOrder = order; renderer.color = color;
            return renderer;
        }

        private static void ConfigureLine(LineRenderer line, float width, int order, Color color)
        {
            line.sharedMaterial = effectsMaterial;
            line.widthMultiplier = width;
            line.startColor = line.endColor = color;
            line.numCapVertices = 4;
            line.numCornerVertices = 4;
            line.sortingOrder = order;
        }

        private static void ConfigureTrail(TrailRenderer trail, float time, float width, Color color)
        {
            trail.sharedMaterial = effectsMaterial;
            trail.time = time;
            trail.startWidth = width;
            trail.endWidth = 0f;
            trail.startColor = color;
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
            trail.minVertexDistance = 0.05f;
            trail.sortingOrder = 25;
            trail.emitting = false;
        }

        private static Sprite Env(int index) => AssetDatabase.LoadAllAssetsAtPath(Root + "/Art/Environment/Mossy - Decorations&Hazards.png")
            .OfType<Sprite>().First(s => s.name == "Mossy - Decorations&Hazards_" + index);
        private static Sprite Generated(string name) => AssetDatabase.LoadAllAssetsAtPath(Root + "/Art/Generated/" + name + ".asset").OfType<Sprite>().First();
        private static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
