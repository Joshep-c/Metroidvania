using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MossyCavern.Editor
{
    public static class CavernAdditiveWorldBuilder
    {
        public const string CoreScenePath = "Assets/_Project/Scenes/MossyCavernCore.unity";
        public const string LevelsFolder = "Assets/_Project/Scenes/Levels";
        private const string Root = CavernLevelBuilder.Root;

        private static Material material;
        private static Material effects;
        private static Sprite white;
        private static Sprite glow;
        private static Sprite ring;
        private static TMP_FontAsset font;
        private static GameObject transitionPrefab;
        private static GameObject slimePrefab;

        [MenuItem("Mossy Cavern/Build Additive 5-Level World")]
        public static void BuildMenu() => Build();

        public static object Build()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");

            EnsureFolder("Assets/_Project/Scenes", "Levels");
            LoadSharedAssets();

            // 1. Build Core Scene from MossyCavernWorld (or MossyCavernPlayable)
            string templatePath = AssetDatabase.LoadAssetAtPath<SceneAsset>(CavernWorldBuilder.ScenePath) != null
                ? CavernWorldBuilder.ScenePath
                : CavernLevelBuilder.ScenePath;
            var coreScene = EditorSceneManager.OpenScene(templatePath, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(coreScene, CoreScenePath))
                throw new InvalidOperationException("Could not save Core scene.");

            var session = UnityEngine.Object.FindAnyObjectByType<CavernGameSession>();
            if (session == null || session.player == null)
                throw new InvalidOperationException("Template scene missing CavernGameSession.");

            font = session.objectiveText.font;

            // Clean old monolithic level children under MOSSY_CAVERN
            var levelRoot = GameObject.Find("MOSSY_CAVERN");
            if (levelRoot != null)
            {
                var toDelete = new List<GameObject>();
                for (int i = 0; i < levelRoot.transform.childCount; i++)
                {
                    var child = levelRoot.transform.GetChild(i).gameObject;
                    if (child.name.StartsWith("Level_") || child.name == "_SingleLevel_Preserved")
                        toDelete.Add(child);
                }
                foreach (var go in toDelete) UnityEngine.Object.DestroyImmediate(go);
            }

            // Ensure AbilitySystem on player
            var abilitySystem = session.player.GetComponent<CavernAbilitySystem>();
            if (abilitySystem == null) abilitySystem = session.player.gameObject.AddComponent<CavernAbilitySystem>();
            abilitySystem.startWithAllAbilities = false;

            // Configure WorldManager for Additive 5-Level Streaming
            var manager = UnityEngine.Object.FindAnyObjectByType<CavernWorldManager>();
            if (manager == null)
            {
                var mgrGo = new GameObject("Cavern World Manager", typeof(CavernWorldManager));
                if (levelRoot != null) mgrGo.transform.SetParent(levelRoot.transform, false);
                manager = mgrGo.GetComponent<CavernWorldManager>();
            }
            manager.session = session;
            manager.useAdditiveScenes = true;
            manager.zones = new CavernLevelZone[5];
            manager.chapterText = GameObject.Find("Cavern HUD/Header/Chapter")?.GetComponent<TMP_Text>();
            manager.subtitleText = GameObject.Find("Cavern HUD/Header/Subtitle")?.GetComponent<TMP_Text>();
            manager.zoneCatalog = BuildCatalog();
            session.world = manager;

            if (session.completionPanel != null)
            {
                var replay = session.completionPanel.transform.Find("Replay")?.GetComponent<TMP_Text>();
                if (replay != null) replay.text = "Has conquistado las 5 zonas de Mossy Cavern.\nPulsa R para reiniciar la expedicion.";
            }

            EditorSceneManager.MarkSceneDirty(coreScene);
            EditorSceneManager.SaveScene(coreScene);

            // 2. Build 5 independent additive level scenes
            BuildLevel1();
            BuildLevel2();
            BuildLevel3();
            BuildLevel4();
            BuildLevel5();

            // 3. Register all scenes in EditorBuildSettings (Core first)
            UpdateBuildSettings();

            // 4. Re-open Core scene ready to play
            EditorSceneManager.OpenScene(CoreScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();

            return new { coreScene = CoreScenePath, levels = 5, additiveStreaming = true };
        }

        private static CavernWorldManager.ZoneDefinition[] BuildCatalog() => new[]
        {
            new CavernWorldManager.ZoneDefinition
            {
                sceneName = "Level_01_Entrance",
                displayName = "Cueva Entrada",
                cameraX = new Vector2(6f, 25f),
                cameraY = new Vector2(2.8f, 6.2f),
                progressX = new Vector2(1f, 30f),
                mapBounds = new Rect(-2f, -1f, 35f, 11f),
                biomeColor = new Color(0.24f, 0.58f, 0.44f, 0.92f),
                objectiveText = "DESPIERTA EL ORBE ARCANO Y ACTIVA LA DIANA  >"
            },
            new CavernWorldManager.ZoneDefinition
            {
                sceneName = "Level_02_DeepCavern",
                displayName = "Profundidades Humedas",
                cameraX = new Vector2(7f, 29f),
                cameraY = new Vector2(2.8f, 6.2f),
                progressX = new Vector2(2f, 33.5f),
                mapBounds = new Rect(-1f, -2f, 37f, 11f),
                biomeColor = new Color(0.18f, 0.52f, 0.68f, 0.92f),
                objectiveText = "OBTEN EL SALTO DOBLE SOBRE EL LAGO ACIDO  >"
            },
            new CavernWorldManager.ZoneDefinition
            {
                sceneName = "Level_03_CrystalRuins",
                displayName = "Ruinas Cristalizadas",
                cameraX = new Vector2(7f, 29f),
                cameraY = new Vector2(2.8f, 7.5f),
                progressX = new Vector2(2f, 33.5f),
                mapBounds = new Rect(-1f, -2f, 37f, 12f),
                biomeColor = new Color(0.52f, 0.42f, 0.85f, 0.92f),
                objectiveText = "DESPIERTA EL DASH SOMBRIO Y CRUZA EL ABISMO  >"
            },
            new CavernWorldManager.ZoneDefinition
            {
                sceneName = "Level_04_UmbralSanctum",
                displayName = "Santuario Umbrio",
                cameraX = new Vector2(7f, 29f),
                cameraY = new Vector2(2.8f, 10.2f),
                progressX = new Vector2(2f, 33.5f),
                mapBounds = new Rect(-1f, -2f, 37f, 15f),
                biomeColor = new Color(0.35f, 0.34f, 0.72f, 0.92f),
                objectiveText = "OBTEN LA GARRA DE MANTIS Y ESCALA EL POZO  >"
            },
            new CavernWorldManager.ZoneDefinition
            {
                sceneName = "Level_05_VoidHeart",
                displayName = "Corazon del Vacio",
                cameraX = new Vector2(7f, 30f),
                cameraY = new Vector2(2.8f, 10.5f),
                progressX = new Vector2(2f, 34.5f),
                mapBounds = new Rect(-1f, -2f, 38f, 15f),
                biomeColor = new Color(0.82f, 0.65f, 0.28f, 0.92f),
                objectiveText = "DOMINA LAS CUATRO HABILIDADES HASTA EL UMBRAL  >"
            }
        };

        private static void BuildLevel1()
        {
            var (scene, zone, terrain, routes) = BeginLevelScene("Level_01_Entrance", "Cueva Entrada",
                new Vector2(6f, 25f), new Vector2(2.8f, 6.2f), new Vector2(1f, 30f));
            zone.checkpoint = Point("Checkpoint", zone.transform, new Vector2(1.5f, 0.82f));
            Point("Arrival_East", zone.transform, new Vector2(28.0f, 4.92f));

            ParallaxBackground(zone.transform, 15f, new Color(0.14f, 0.3f, 0.27f), new Color(0.2f, 0.7f, 0.4f, 0.14f), new Color(0.55f, 1f, 0.6f, 0.8f));

            Platform("Entrance moss bank", terrain, new Vector2(15f, 0f), 35f, true, Color.white);
            Platform("Step A", terrain, new Vector2(6.5f, 1.5f), 4.2f, false, Color.white);
            Platform("Shrine pedestal", terrain, new Vector2(12.5f, 2.7f), 5.2f, false, Color.white);
            Platform("Exit upper gallery", terrain, new Vector2(25.5f, 4.2f), 10.6f, false, Color.white);
            Wall("West wall", terrain, -2.2f, Color.white);
            Wall("East wall", terrain, 31.8f, Color.white);
            Solid("Gallery roof", terrain, new Vector2(25f, 9.8f), new Vector2(12f, 0.6f), false, Color.white);

            BuildShrine("Shrine_Projectile", zone.transform, new Vector2(13.0f, 3.15f), CavernAbility.Projectile, "Altar del Orbe Arcano");
            Sign("Shrine hint", zone.transform, "ALTAR DEL ORBE ARCANO\nE / Y  >  DESPERTAR", new Vector2(13.0f, 5.2f), 5.6f);
            Sign("Move hint", zone.transform, "A / D  MOVER  |  ESPACIO  SALTAR  |  J  ATACAR", new Vector2(3.5f, 3.1f), 6.5f);

            var elevator = Platform("Elevator", terrain, new Vector2(18.7f, 0.3f), 2.6f, false, Color.white);
            Follower(elevator, Path("Elevator path", routes, true, new Vector2(18.7f, 0.3f), new Vector2(18.7f, 4.2f)), 1.6f);
            Slime("Entrance Slime", zone.transform, Path("Slime patrol", routes, true, new Vector2(5.0f, 1.89f), new Vector2(8.0f, 1.89f)), 0.9f);

            // Ballistic Puzzle
            var doorObject = new GameObject("Mossy_Door", typeof(MossyDoor));
            doorObject.transform.SetParent(zone.transform, false);
            var door = doorObject.GetComponent<MossyDoor>();
            var barrier = Solid("Organic barrier", doorObject.transform, new Vector2(27.5f, 6.9f), new Vector2(0.85f, 5.4f), false, new Color(0.4f, 0.7f, 0.5f));
            door.organicBarrier = barrier;
            Visual("Seal", barrier.transform, Env("Mossy - TileSet", 1), Vector2.zero, new Vector2(1.1f, 5.6f), 16, new Color(0.55f, 0.95f, 0.65f));
            Solid("Ballistic cover", zone.transform, new Vector2(23.6f, 5.45f), new Vector2(0.7f, 2.5f), true, new Color(0.65f, 0.8f, 0.7f));

            var target = new GameObject("Projectile Target", typeof(CircleCollider2D), typeof(CavernProjectileSwitch));
            target.transform.SetParent(zone.transform, false);
            target.transform.position = new Vector3(25.8f, 7f, 0f);
            target.layer = 16;
            target.GetComponent<CircleCollider2D>().radius = 0.42f;
            target.GetComponent<CircleCollider2D>().isTrigger = true;
            var receiver = target.GetComponent<CavernProjectileSwitch>();
            receiver.door = door;
            receiver.rune = Visual("Target ring", target.transform, ring, Vector2.zero, Vector2.one * 0.95f, 26, new Color(1f, 0.72f, 0.2f));
            Sign("Ballistic hint", zone.transform, "RMB / Q  APUNTAR  +  LMB / F  LANZAR\nARCO SOBRE LA COBERTURA", new Vector2(23.4f, 8.75f), 7.5f);

            Transition("To_Level_02", zone.transform, new Vector2(29.8f, 5.35f), 0, 1, "Level_02_DeepCavern", "Arrival_West", receiver, CavernAbility.None);
            Sign("Portal L2", zone.transform, "02  >  PROFUNDIDADES", new Vector2(29.4f, 7.2f), 4.5f);

            Hazard("Fall recovery", zone.transform, new Vector2(15f, -4.2f), new Vector2(40f, 1f)).GetComponent<CavernZone>().isFallRecovery = true;
            SaveLevelScene(scene);
        }

        private static void BuildLevel2()
        {
            var (scene, zone, terrain, routes) = BeginLevelScene("Level_02_DeepCavern", "Profundidades Humedas",
                new Vector2(7f, 29f), new Vector2(2.8f, 6.2f), new Vector2(2f, 33.5f));
            zone.checkpoint = Point("Checkpoint", zone.transform, new Vector2(2.8f, 0.82f));
            Point("Arrival_West", zone.transform, new Vector2(2.8f, 0.82f));
            Point("Arrival_East", zone.transform, new Vector2(31.2f, 2.32f));

            ParallaxBackground(zone.transform, 18f, new Color(0.08f, 0.25f, 0.36f), new Color(0.15f, 0.7f, 1f, 0.16f), new Color(0.2f, 0.85f, 1f, 0.8f));

            Color deepTint = new Color(0.65f, 0.9f, 1f);
            Platform("West refuge", terrain, new Vector2(4.0f, 0f), 9f, true, deepTint);
            Platform("Central refuge", terrain, new Vector2(17.5f, 2.8f), 4.8f, false, deepTint);
            Platform("East bank", terrain, new Vector2(30.5f, 1.5f), 9.5f, true, deepTint);
            Wall("West wall", terrain, -1.0f, deepTint);
            Wall("East wall", terrain, 35.8f, deepTint);

            var ferryA = Platform("Ferry A", terrain, new Vector2(9.2f, 1.2f), 3.0f, false, deepTint);
            Follower(ferryA, Path("Ferry A loop", routes, false, new Vector2(9.2f, 1.2f), new Vector2(13.4f, 1.2f), new Vector2(13.4f, 3.2f), new Vector2(9.2f, 3.2f)), 1.7f);

            var ferryB = Platform("Ferry B", terrain, new Vector2(21.2f, 2.4f), 3.0f, false, deepTint);
            Follower(ferryB, Path("Ferry B loop", routes, false, new Vector2(21.2f, 2.4f), new Vector2(24.8f, 4.0f), new Vector2(25.2f, 1.9f)), 1.85f);

            BuildShrine("Shrine_DoubleJump", zone.transform, new Vector2(17.5f, 3.25f), CavernAbility.DoubleJump, "Altar de Alas de Polilla");
            Sign("Shrine DJ", zone.transform, "ALTAR: SALTO DOBLE\nE / Y  >  DESPERTAR", new Vector2(17.5f, 5.2f), 5.6f);

            BuildBench("Deep Bench", zone.transform, new Vector2(28.5f, 1.95f));
            Slime("Deep Slime", zone.transform, Path("East patrol", routes, true, new Vector2(29.5f, 1.89f), new Vector2(32.5f, 1.89f)), 1.2f);

            var acid = Hazard("Acid lake", zone.transform, new Vector2(17.5f, -0.8f), new Vector2(18f, 1.6f));
            Visual("Acid surface", acid.transform, white, Vector2.zero, new Vector2(18f, 1.2f), 6, new Color(0.15f, 0.8f, 0.48f, 0.65f));

            Transition("To_Level_01", zone.transform, new Vector2(0.8f, 1.2f), 1, 0, "Level_01_Entrance", "Arrival_East", null, CavernAbility.None);
            Sign("Portal L1", zone.transform, "<  01  ENTRADA", new Vector2(1.4f, 3.3f), 4.2f);

            Transition("To_Level_03", zone.transform, new Vector2(33.6f, 2.6f), 1, 2, "Level_03_CrystalRuins", "Arrival_West", null, CavernAbility.DoubleJump);
            Sign("Portal L3", zone.transform, "03  >  RUINAS CRISTALIZADAS\n(REQUIERE SALTO DOBLE)", new Vector2(32.8f, 4.7f), 5.6f);

            Hazard("Fall recovery", zone.transform, new Vector2(18f, -4.2f), new Vector2(42f, 1f)).GetComponent<CavernZone>().isFallRecovery = true;
            SaveLevelScene(scene);
        }

        private static void BuildLevel3()
        {
            var (scene, zone, terrain, routes) = BeginLevelScene("Level_03_CrystalRuins", "Ruinas Cristalizadas",
                new Vector2(7f, 29f), new Vector2(2.8f, 7.5f), new Vector2(2f, 33.5f));
            zone.checkpoint = Point("Checkpoint", zone.transform, new Vector2(2.8f, 0.82f));
            Point("Arrival_West", zone.transform, new Vector2(2.8f, 0.82f));
            Point("Arrival_East", zone.transform, new Vector2(31.2f, 4.0f));

            ParallaxBackground(zone.transform, 18f, new Color(0.18f, 0.14f, 0.38f), new Color(0.45f, 0.4f, 0.95f, 0.16f), new Color(0.65f, 0.62f, 1f, 0.82f));

            Color crystalTint = new Color(0.68f, 0.72f, 1f);
            Platform("West bank", terrain, new Vector2(4.5f, 0f), 9.5f, true, crystalTint);
            BuildBench("Crystal Bench", zone.transform, new Vector2(5.2f, 0.45f));

            Platform("Crystal step A", terrain, new Vector2(11.0f, 2.2f), 3.6f, false, crystalTint);
            Platform("Crystal shrine ledge", terrain, new Vector2(16.8f, 4.2f), 4.8f, false, crystalTint);
            BuildShrine("Shrine_Dash", zone.transform, new Vector2(17.2f, 4.65f), CavernAbility.Dash, "Altar de Capa Sombria");
            Sign("Shrine Dash", zone.transform, "ALTAR: DASH SOMBRIO\nE / Y  >  DESPERTAR", new Vector2(17.2f, 6.7f), 5.6f);

            // Long horizontal chasm requiring Dash (+ Double Jump)
            Platform("East crystal bank", terrain, new Vector2(30.5f, 3.2f), 9.5f, true, crystalTint);
            BreakableCrystal("Crystal wall", zone.transform, new Vector2(28.2f, 4.0f), crystalTint);
            Slime("Crystal Slime", zone.transform, Path("Crystal patrol", routes, true, new Vector2(29.2f, 3.59f), new Vector2(32.2f, 3.59f)), 1.4f);

            Wall("West wall", terrain, -1.0f, crystalTint);
            Wall("East wall", terrain, 35.8f, crystalTint);
            var pit = Hazard("Crystal thorns", zone.transform, new Vector2(17.5f, -0.8f), new Vector2(17f, 1.6f));
            Visual("Thorns surface", pit.transform, white, Vector2.zero, new Vector2(17f, 1.2f), 6, new Color(0.42f, 0.25f, 0.78f, 0.65f));

            Transition("To_Level_02", zone.transform, new Vector2(0.8f, 1.2f), 2, 1, "Level_02_DeepCavern", "Arrival_East", null, CavernAbility.None);
            Sign("Portal L2", zone.transform, "<  02  PROFUNDIDADES", new Vector2(1.4f, 3.3f), 4.2f);

            Transition("To_Level_04", zone.transform, new Vector2(33.6f, 4.3f), 2, 3, "Level_04_UmbralSanctum", "Arrival_West", null, CavernAbility.Dash);
            Sign("Portal L4", zone.transform, "04  >  SANTUARIO UMBRIO\n(REQUIERE DASH SOMBRIO)", new Vector2(32.6f, 6.5f), 5.8f);

            Hazard("Fall recovery", zone.transform, new Vector2(18f, -4.2f), new Vector2(42f, 1f)).GetComponent<CavernZone>().isFallRecovery = true;
            SaveLevelScene(scene);
        }

        private static void BuildLevel4()
        {
            var (scene, zone, terrain, routes) = BeginLevelScene("Level_04_UmbralSanctum", "Santuario Umbrio",
                new Vector2(7f, 29f), new Vector2(2.8f, 10.2f), new Vector2(2f, 33.5f));
            zone.checkpoint = Point("Checkpoint", zone.transform, new Vector2(2.8f, 0.82f));
            Point("Arrival_West", zone.transform, new Vector2(2.8f, 0.82f));
            Point("Arrival_East", zone.transform, new Vector2(31.2f, 10.0f));

            ParallaxBackground(zone.transform, 18f, new Color(0.14f, 0.12f, 0.28f), new Color(0.35f, 0.3f, 0.85f, 0.16f), new Color(0.55f, 0.55f, 1f, 0.8f));

            Color umbralTint = new Color(0.55f, 0.56f, 0.92f);
            Platform("West sanctum", terrain, new Vector2(4.2f, 0f), 8.5f, true, umbralTint);
            Platform("Central altar island", terrain, new Vector2(17.0f, 0.8f), 5.6f, false, umbralTint);
            BuildShrine("Shrine_WallJump", zone.transform, new Vector2(17.0f, 1.25f), CavernAbility.WallJump, "Altar de Garra de Mantis");
            Sign("Shrine WJ", zone.transform, "ALTAR: GARRA DE MANTIS\nE / Y  >  DESPERTAR", new Vector2(17.0f, 3.3f), 5.6f);

            // Vertical Wall-Jump Chimney (x: 22.0 to 26.2)
            Solid("Chimney west", terrain, new Vector2(22.0f, 6.8f), new Vector2(0.95f, 7.2f), false, umbralTint);
            Solid("Chimney east", terrain, new Vector2(26.2f, 5.2f), new Vector2(0.95f, 9.6f), false, umbralTint);
            Sign("WJ tutorial", zone.transform, "SALTO DE PARED\nDESLIZA Y SALTA ENTRE MUROS", new Vector2(24.1f, 5.5f), 5.5f);

            Platform("Upper sanctum bank", terrain, new Vector2(30.5f, 9.2f), 9.0f, true, umbralTint);
            BuildBench("Umbral Bench", zone.transform, new Vector2(29.0f, 9.65f));
            Slime("Umbral Slime", zone.transform, Path("Umbral patrol", routes, true, new Vector2(15.2f, 1.19f), new Vector2(18.8f, 1.19f)), 1.3f);

            Wall("West wall", terrain, -1.0f, umbralTint);
            Wall("East wall", terrain, 35.8f, umbralTint);
            Solid("Sanctum roof", terrain, new Vector2(18f, 13.8f), new Vector2(38f, 0.6f), false, umbralTint);
            var pit = Hazard("Umbral void pit", zone.transform, new Vector2(14f, -1.0f), new Vector2(24f, 1.6f));
            Visual("Void mist", pit.transform, white, Vector2.zero, new Vector2(24f, 1.2f), 6, new Color(0.25f, 0.16f, 0.55f, 0.65f));

            Transition("To_Level_03", zone.transform, new Vector2(0.8f, 1.2f), 3, 2, "Level_03_CrystalRuins", "Arrival_East", null, CavernAbility.None);
            Sign("Portal L3", zone.transform, "<  03  RUINAS CRISTALIZADAS", new Vector2(1.4f, 3.3f), 4.8f);

            Transition("To_Level_05", zone.transform, new Vector2(33.6f, 10.3f), 3, 4, "Level_05_VoidHeart", "Arrival_West", null, CavernAbility.WallJump);
            Sign("Portal L5", zone.transform, "05  >  CORAZON DEL VACIO\n(REQUIERE GARRA DE MANTIS)", new Vector2(32.5f, 12.2f), 5.8f);

            Hazard("Fall recovery", zone.transform, new Vector2(18f, -4.2f), new Vector2(42f, 1f)).GetComponent<CavernZone>().isFallRecovery = true;
            SaveLevelScene(scene);
        }

        private static void BuildLevel5()
        {
            var (scene, zone, terrain, routes) = BeginLevelScene("Level_05_VoidHeart", "Corazon del Vacio",
                new Vector2(7f, 30f), new Vector2(2.8f, 10.5f), new Vector2(2f, 34.5f));
            zone.checkpoint = Point("Checkpoint", zone.transform, new Vector2(2.8f, 0.82f));
            Point("Arrival_West", zone.transform, new Vector2(2.8f, 0.82f));

            ParallaxBackground(zone.transform, 19f, new Color(0.22f, 0.16f, 0.12f), new Color(0.95f, 0.72f, 0.25f, 0.14f), new Color(1f, 0.85f, 0.45f, 0.85f));

            Color voidTint = new Color(0.92f, 0.82f, 0.62f);
            Platform("Void entrance", terrain, new Vector2(4.0f, 0f), 8.2f, true, voidTint);
            Platform("Wall tower base", terrain, new Vector2(13.5f, 0.8f), 4.0f, false, voidTint);

            // Wall jump tower
            Solid("Tower west", terrain, new Vector2(14.0f, 6.2f), new Vector2(0.95f, 7.0f), false, voidTint);
            Solid("Tower east", terrain, new Vector2(18.0f, 4.8f), new Vector2(0.95f, 8.8f), false, voidTint);

            Platform("High void bridge", terrain, new Vector2(22.5f, 8.2f), 6.2f, false, voidTint);
            Slime("Void Guardian", zone.transform, Path("Guardian patrol", routes, true, new Vector2(20.2f, 8.59f), new Vector2(24.8f, 8.59f)), 1.65f);
            BreakableCrystal("Void seal", zone.transform, new Vector2(26.5f, 9.0f), voidTint);

            Platform("Final sanctuary", terrain, new Vector2(31.8f, 6.5f), 8.5f, true, voidTint);
            BuildBench("Final Bench", zone.transform, new Vector2(29.8f, 6.95f));

            Wall("West wall", terrain, -1.0f, voidTint);
            Wall("East wall", terrain, 36.8f, voidTint);
            Solid("Void roof", terrain, new Vector2(18f, 14.0f), new Vector2(40f, 0.6f), false, voidTint);

            Transition("To_Level_04", zone.transform, new Vector2(0.8f, 1.2f), 4, 3, "Level_04_UmbralSanctum", "Arrival_East", null, CavernAbility.None);
            Sign("Portal L4", zone.transform, "<  04  SANTUARIO UMBRIO", new Vector2(1.4f, 3.3f), 4.6f);

            PortalArt("Final threshold", zone.transform, new Vector2(34.2f, 7.8f), new Color(1f, 0.85f, 0.35f));
            var goal = Hazard("Void final goal", zone.transform, new Vector2(34.2f, 7.6f), new Vector2(1.4f, 2.6f));
            goal.layer = 0;
            goal.GetComponent<CavernZone>().isGoal = true;
            Sign("Goal label", zone.transform, "UMBRAL DEL VACIO\nMETA FINAL", new Vector2(34.2f, 9.8f), 5.0f);

            Hazard("Fall recovery", zone.transform, new Vector2(18f, -4.2f), new Vector2(44f, 1f)).GetComponent<CavernZone>().isFallRecovery = true;
            SaveLevelScene(scene);
        }

        private static (Scene, CavernLevelZone, Transform, Transform) BeginLevelScene(
            string sceneName, string displayName, Vector2 camX, Vector2 camY, Vector2 progressX)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject(sceneName, typeof(CavernLevelZone));
            var zone = root.GetComponent<CavernLevelZone>();
            zone.displayName = displayName;
            zone.cameraX = camX;
            zone.cameraY = camY;
            zone.progressX = progressX;
            var terrain = Group("Terrain", root.transform);
            var routes = Group("Waypoint Routes", root.transform);
            return (scene, zone, terrain, routes);
        }

        private static void SaveLevelScene(Scene scene)
        {
            string path = LevelsFolder + "/" + scene.GetRootGameObjects()[0].name + ".unity";
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
        }

        private static void ParallaxBackground(Transform parent, float center, Color pillarColor, Color mistColor, Color sporeColor)
        {
            var bgRoot = Group("Parallax Background", parent);

            var farLayer = Group("Layer_FarBackdrop", bgRoot);
            farLayer.gameObject.AddComponent<CavernParallax>().parallaxFactor = 0.15f;
            Visual("Cavern backdrop", farLayer, Generated("CaveGradient"), new Vector2(center, 6f), new Vector2(56f, 32f), -100, Color.Lerp(Color.white, pillarColor, 0.55f));

            var midLayer = Group("Layer_Pillars", bgRoot);
            midLayer.gameObject.AddComponent<CavernParallax>().parallaxFactor = 0.35f;

            var mistLayer = Group("Layer_Mist", bgRoot);
            mistLayer.gameObject.AddComponent<CavernParallax>().parallaxFactor = 0.55f;

            var nearLayer = Group("Layer_FernsAndSpores", bgRoot);
            nearLayer.gameObject.AddComponent<CavernParallax>().parallaxFactor = 0.78f;

            for (int i = 0; i < 10; i++)
            {
                float x = center - 22f + i * 5f;
                Visual("Distant pillar " + i, midLayer, Env("Mossy - BackgroundDecoration", i % 2), new Vector2(x, 5.5f), new Vector2(3f, 16f), -60, pillarColor);
                Visual("Mist shaft " + i, mistLayer, glow, new Vector2(x + 1f, 6f), new Vector2(3.2f, 14f), -45, mistColor);
                Visual("Hanging fern " + i, nearLayer, Env("Mossy - Hanging Plants", i % 5), new Vector2(x, 11.2f), new Vector2(1f, 3.8f), 3, Color.Lerp(Color.white, sporeColor, 0.35f));
            }

            var random = new System.Random((int)(center * 17f));
            for (int i = 0; i < 36; i++)
                Visual("Spore " + i, nearLayer, glow,
                    new Vector2(center - 20f + (float)random.NextDouble() * 40f, 1f + (float)random.NextDouble() * 10f),
                    Vector2.one * (0.08f + (float)random.NextDouble() * 0.11f), -20, sporeColor);
        }

        private static void BuildShrine(string name, Transform parent, Vector2 position, CavernAbility ability, string title)
        {
            var go = new GameObject(name, typeof(BoxCollider2D), typeof(CavernAbilityShrine));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var col = go.GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.9f, 1.8f);

            var shrine = go.GetComponent<CavernAbilityShrine>();
            shrine.ability = ability;
            shrine.shrineTitle = title;
            Visual("Shrine pedestal", go.transform, Env("Mossy - Decorations&Hazards", 2), new Vector2(0f, -0.1f), new Vector2(1.2f, 0.9f), 9, new Color(0.85f, 0.9f, 1f));
            shrine.rune = Visual("Shrine aura", go.transform, glow, new Vector2(0f, 0.55f), new Vector2(1.4f, 1.4f), 15, new Color(1f, 0.82f, 0.28f));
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
            bench.benchName = name;
            Visual("Bench base", go.transform, Env("Mossy - Decorations&Hazards", 2), new Vector2(0f, -0.15f), new Vector2(1.4f, 0.65f), 8, new Color(0.75f, 0.85f, 1f));
            bench.rune = Visual("Bench rune", go.transform, glow, new Vector2(0f, 0.35f), new Vector2(1.1f, 1.1f), 14, new Color(0.6f, 0.9f, 1f));
        }

        private static void BreakableCrystal(string name, Transform parent, Vector2 position, Color tint)
        {
            var go = new GameObject(name, typeof(BoxCollider2D), typeof(CavernHealth), typeof(CavernBreakable));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.layer = 16;
            go.GetComponent<BoxCollider2D>().size = new Vector2(0.9f, 1.5f);
            var sr = Visual("Breakable sprite", go.transform, Env("Mossy - Decorations&Hazards", 2), Vector2.zero, new Vector2(1.05f, 1.6f), 12, tint);
            var health = go.GetComponent<CavernHealth>();
            health.maxHealth = 2;
            health.hitInvulnerability = 0.12f;
            health.visual = sr;
        }

        private static void Transition(string name, Transform parent, Vector2 position, int source, int dest,
            string destScene, string arrivalName, CavernProjectileSwitch requiredSwitch, CavernAbility requiredAbility)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(transitionPrefab, parent);
            go.name = name;
            go.transform.position = position;
            var col = go.GetComponent<BoxCollider2D>();
            col.size = new Vector2(1.8f, 2.5f);
            var portal = go.GetComponent<SceneTransitionTrigger>();
            portal.world = null;
            portal.sourceZone = source;
            portal.destinationZone = dest;
            portal.destinationSceneName = destScene;
            portal.arrivalPointName = arrivalName;
            portal.requiredSwitch = requiredSwitch;
            portal.requiredAbility = requiredAbility;
            PrefabUtility.RecordPrefabInstancePropertyModifications(portal);
            PrefabUtility.RecordPrefabInstancePropertyModifications(col);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        }

        private static void UpdateBuildSettings()
        {
            var desired = new List<string>
            {
                CoreScenePath,
                LevelsFolder + "/Level_01_Entrance.unity",
                LevelsFolder + "/Level_02_DeepCavern.unity",
                LevelsFolder + "/Level_03_CrystalRuins.unity",
                LevelsFolder + "/Level_04_UmbralSanctum.unity",
                LevelsFolder + "/Level_05_VoidHeart.unity"
            };
            var existing = EditorBuildSettings.scenes.Select(s => s.path).ToList();
            foreach (var p in existing)
                if (!desired.Contains(p)) desired.Add(p);

            EditorBuildSettings.scenes = desired
                .Where(p => File.Exists(p))
                .Select(p => new EditorBuildSettingsScene(p, true))
                .ToArray();
        }

        private static void LoadSharedAssets()
        {
            material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/CavernSpriteUnlit.mat");
            effects = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/RunicEffects.mat");
            white = Generated("White");
            glow = Generated("Glow");
            ring = Generated("PortalRing");
            transitionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/SceneTransitionTrigger.prefab");
            slimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/PF_EnemySlime.prefab");
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + child))
                AssetDatabase.CreateFolder(parent, child);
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

        private static GameObject Platform(string name, Transform parent, Vector2 position, float width, bool bank, Color tint)
        {
            var go = new GameObject(name, typeof(BoxCollider2D));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.layer = 20;
            var collider = go.GetComponent<BoxCollider2D>();
            float depth = bank ? 3.5f : 0.45f;
            collider.size = new Vector2(width, depth);
            collider.offset = Vector2.down * depth / 2f;
            Visual("Surface", go.transform, Env("Mossy - FloatingPlatforms", bank ? 9 : 2),
                new Vector2(0f, bank ? -0.62f : -0.33f), new Vector2(width + 0.12f, bank ? 1.5f : 0.95f), 0, tint);
            if (bank) Visual("Stone", go.transform, white, new Vector2(0f, -3f), new Vector2(width, 4f), -1, new Color(0.007f, 0.018f, 0.025f));
            return go;
        }

        private static GameObject Solid(string name, Transform parent, Vector2 position, Vector2 size, bool rock, Color tint)
        {
            var go = new GameObject(name, typeof(BoxCollider2D));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.layer = 20;
            go.GetComponent<BoxCollider2D>().size = size;
            Visual(rock ? "Rock" : "Stone", go.transform,
                Env(rock ? "Mossy - Decorations&Hazards" : "Mossy - FloatingPlatforms", rock ? 2 : 9),
                Vector2.zero, size, 8, rock ? tint : tint * 0.45f);
            return go;
        }

        private static void Wall(string name, Transform parent, float x, Color tint)
        {
            var wall = Solid(name, parent, new Vector2(x, 6f), new Vector2(1.3f, 16f), false, tint);
            Visual("Vertical moss", wall.transform, Env("Mossy - TileSet", 1), Vector2.zero, new Vector2(1.7f, 16f), 10, tint);
        }

        private static WaypointPath Path(string name, Transform parent, bool pingPong, params Vector2[] points)
        {
            var go = new GameObject(name, typeof(WaypointPath));
            go.transform.SetParent(parent, false);
            var path = go.GetComponent<WaypointPath>();
            path.pingPong = pingPong;
            path.points = points.Select((p, i) => Point("Waypoint " + i, go.transform, p)).ToArray();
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
            var go = (GameObject)PrefabUtility.InstantiatePrefab(slimePrefab, parent);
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
            var col = go.GetComponent<BoxCollider2D>();
            col.size = size;
            col.isTrigger = true;
            return go;
        }

        private static void PortalArt(string name, Transform parent, Vector2 localPosition, Color color)
        {
            Visual(name + " halo", parent, glow, localPosition, new Vector2(3f, 4f), -5, new Color(color.r, color.g, color.b, 0.45f));
            Visual(name + " ring", parent, ring, localPosition, new Vector2(1.4f, 2.6f), 15, color);
        }

        private static void Sign(string name, Transform parent, string content, Vector2 position, float width)
        {
            var go = new GameObject(name, typeof(TextMeshPro));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var text = go.GetComponent<TextMeshPro>();
            text.font = font;
            text.text = content;
            text.fontSize = 2.4f;
            text.color = new Color(0.75f, 0.92f, 0.88f);
            text.alignment = TextAlignmentOptions.Center;
            text.rectTransform.sizeDelta = new Vector2(width, 1.2f);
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
