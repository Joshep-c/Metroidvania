using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MossyCavern;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace MossyCavern.Editor
{
    // Invoked through Unity MCP. All generated assets are isolated from ThirdParty.
    public static class CavernLevelBuilder
    {
        public const string Root = "Assets/_Project/MossyCavern";
        public const string ScenePath = "Assets/_Project/Scenes/MossyCavernPlayable.unity";
        private static Material spriteMaterial;
        private static TMP_FontAsset font;
        private static Transform level;
        private static Sprite white;
        private static Sprite glow;

        public static object PrepareAssets()
        {
            foreach (string dir in new[] { "Art/Environment", "Art/Player/Idle", "Art/Player/Run", "Art/Player/Jump", "Animations", "Prefabs", "Timeline", "Materials", "Art/Generated" })
                EnsureFolder(Root + "/" + dir);
            var paths = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/ThirdParty/Mossy Assets" }))
            {
                string source = AssetDatabase.GUIDToAssetPath(guid);
                paths.Add(CopyTexture(source, Root + "/Art/Environment/" + Path.GetFileName(source)));
            }
            string playerRoot = "Assets/ThirdParty/BlueWizard Animations/BlueWizard/";
            foreach (var pair in new[] { ("2BlueWizardIdle", "Idle"), ("2BlueWizardWalk", "Run"), ("2BlueWizardJump", "Jump") })
            {
                string sourceFolder = playerRoot + pair.Item1;
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { sourceFolder }))
                {
                    string source = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetDirectoryName(source).Replace('\\', '/') != sourceFolder) continue;
                    paths.Add(CopyTexture(source, Root + "/Art/Player/" + pair.Item2 + "/" + Path.GetFileName(source)));
                }
            }
            AssetDatabase.SaveAssets();
            return new { textures = paths.Count, pixelsPerUnit = 512, filter = "Bilinear", compression = "Uncompressed", sourceAssetsUntouched = true };
        }

        private static string CopyTexture(string source, string destination)
        {
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(destination) == null && !AssetDatabase.CopyAsset(source, destination))
                throw new InvalidOperationException("Cannot copy " + source);
            var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 512f;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.crunchedCompression = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            importer.maxTextureSize = Mathf.NextPowerOfTwo(Mathf.Max(width, height));
            // Clear inherited overrides only on our copies, including the active build target.
            foreach (string platform in new[] { "Standalone", "Android", "iPhone", "WebGL" })
                importer.ClearPlatformTextureSettings(platform);
            importer.SaveAndReimport();
            return destination;
        }

        public static object BuildLevel()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                throw new InvalidOperationException("The playable scene already exists; refusing to overwrite it.");
            var scene = SceneManager.GetActiveScene();
            string originalPath = scene.path;
            // Save-as preserves the original scene file, including any unsaved work in this copy.
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("Scene save failed.");
            var existing = scene.GetRootGameObjects();
            var archive = new GameObject("_Template1_Original_Preserved");
            archive.SetActive(false);
            foreach (var root in existing) root.transform.SetParent(archive.transform, true);

            string spriteShader = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null
                ? "Sprites/Default" : "Universal Render Pipeline/2D/Sprite-Unlit-Default";
            spriteMaterial = new Material(Shader.Find(spriteShader));
            AssetDatabase.CreateAsset(spriteMaterial, Root + "/Materials/CavernSpriteUnlit.mat");
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (font == null) throw new InvalidOperationException("Missing TMP font.");
            level = new GameObject("MOSSY_CAVERN").transform;
            white = MakeTexture("White", 4, (u, v) => Color.white);
            glow = MakeTexture("Glow", 128, (u, v) => new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - new Vector2(u * 2f - 1f, v * 2f - 1f).magnitude), 2f)));
            Sprite ring = MakeTexture("PortalRing", 256, (u, v) => {
                float radius = new Vector2(u * 2f - 1f, v * 2f - 1f).magnitude;
                return new Color(1f, 1f, 1f, Mathf.Exp(-Mathf.Pow((radius - 0.72f) / 0.07f, 2f)));
            });
            Sprite gradient = MakeTexture("CaveGradient", 256, (u, v) => Color.Lerp(new Color(0.025f, 0.11f, 0.14f), new Color(0.015f, 0.035f, 0.075f), v));
            Visual("Cavern backdrop", gradient, new Vector2(14f, 2.8f), new Vector2(44f, 22f), -100);
            BuildBackground();
            var terrain = new GameObject("01_Terrain_and_Platforms").transform;
            terrain.SetParent(level);
            Platform("West moss bank", 2.5f, 0f, 9f, true, terrain);
            Platform("Central moss bank", 15.25f, 0f, 8.5f, true, terrain);
            Platform("Exit moss bank", 26.25f, 0.7f, 7.5f, true, terrain);
            var step = Platform("Step 01", 5.3f, 1.4f, 2.6f, false, terrain);
            PrefabUtility.SaveAsPrefabAssetAndConnect(step, Root + "/Prefabs/PF_MossyPlatform.prefab", InteractionMode.AutomatedAction);
            Platform("Step 02 - above thorns", 9f, 2.45f, 2.4f, false, terrain);
            Platform("High overlook", 13.1f, 3.5f, 3.1f, false, terrain);
            Platform("Last stepping stone", 18.2f, 1.5f, 2.8f, false, terrain);
            Wall("West cave wall", -2.6f, terrain);
            Wall("East cave wall", 30.6f, terrain);
            var roof = Visual("Cave ceiling", Env("Mossy - FloatingPlatforms", 9), new Vector2(14f, 8.6f), new Vector2(35f, 2.2f), 8);
            roof.GetComponent<SpriteRenderer>().flipY = true;
            roof.layer = 20;
            var roofCollider = roof.AddComponent<BoxCollider2D>();
            roofCollider.size = new Vector2(roof.GetComponent<SpriteRenderer>().sprite.bounds.size.x, roof.GetComponent<SpriteRenderer>().sprite.bounds.size.y * 0.6f);

            var hazard = Zone("Thorn bed 01", new Vector2(9f, -0.65f), new Vector2(3.85f, 1.35f), false);
            Visual("Thorn vines", Env("Mossy - Decorations&Hazards", 3), new Vector2(9f, -0.75f), new Vector2(3.7f, 1.5f), 5, hazard.transform);
            PrefabUtility.SaveAsPrefabAssetAndConnect(hazard, Root + "/Prefabs/PF_ThornBed.prefab", InteractionMode.AutomatedAction);
            var hazard2 = Zone("Thorn bed 02", new Vector2(21f, -0.5f), new Vector2(2.9f, 1.2f), false);
            Visual("Thorn vines", Env("Mossy - Decorations&Hazards", 8), new Vector2(21f, -0.65f), new Vector2(2.9f, 1.2f), 5, hazard2.transform);
            Zone("Fall recovery", new Vector2(14f, -4.3f), new Vector2(40f, 1f), false);
            BuildDecoration();

            var spawn = new GameObject("Spawn Point").transform;
            spawn.SetParent(level);
            spawn.position = new Vector3(0.8f, 0.82f, 0f);
            Visual("Spawn glow", glow, new Vector2(0.8f, 0.1f), new Vector2(2.2f, 0.35f), 12).GetComponent<SpriteRenderer>().color = new Color(0.3f, 0.9f, 0.8f, 0.65f);
            var player = BuildPlayer(spawn.position);
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(CavernCameraFollow));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(level);
            cameraObject.transform.position = new Vector3(6f, 2.8f, -10f);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.015f, 0.035f, 0.075f);
            var follow = cameraObject.GetComponent<CavernCameraFollow>();
            follow.target = player.transform;
            var lightObject = new GameObject("Directional Light", typeof(Light));
            lightObject.transform.SetParent(level);
            lightObject.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            lightObject.GetComponent<Light>().type = LightType.Directional;
            lightObject.GetComponent<Light>().intensity = 0.6f;

            Visual("Exit halo", glow, new Vector2(28.2f, 2.2f), new Vector2(5f, 5f), -5).GetComponent<SpriteRenderer>().color = new Color(0.15f, 1f, 0.8f, 0.65f);
            Visual("Exit threshold", ring, new Vector2(28.2f, 2.15f), new Vector2(1.8f, 3.5f), 15).GetComponent<SpriteRenderer>().color = new Color(0.5f, 1f, 0.83f);
            Zone("Goal Zone", new Vector2(28.2f, 1.8f), new Vector2(1.25f, 2.4f), true);
            var director = BuildTimeline();
            var session = new GameObject("Cavern Game Session").AddComponent<CavernGameSession>();
            session.transform.SetParent(level);
            session.player = player;
            session.spawnPoint = spawn;
            session.followCamera = follow;
            session.introDirector = director;
            BuildHUD(session);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = player.gameObject;
            return new { scene = ScenePath, originalScene = originalPath, archivedRoots = existing.Length, platforms = 7, player = player.name, timelineSeconds = director.duration };
        }

        private static void BuildBackground()
        {
            var random = new System.Random(19);
            for (int i = 0; i < 8; i++)
            {
                var column = Visual("Distant moss pillar " + i, Env("Mossy - BackgroundDecoration", i % 2),
                    new Vector2(-3f + i * 5.1f, 3.5f), new Vector2(3f, 10f), -60);
                column.GetComponent<SpriteRenderer>().color = new Color(0.13f, 0.25f, 0.3f, 0.8f);
            }
            for (int i = 0; i < 6; i++)
            {
                var hill = Visual("Receding cave rock " + i, Env("Mossy - MossyHills", 6),
                    new Vector2(i * 6f, 0.7f), new Vector2(8f, 5f), -50);
                hill.GetComponent<SpriteRenderer>().color = new Color(0.23f, 0.4f, 0.42f, 0.8f);
            }
            for (int i = 0; i < 35; i++)
            {
                var mote = Visual("Luminous spore " + i, glow, new Vector2(-1f + (float)random.NextDouble() * 32f,
                    0.8f + (float)random.NextDouble() * 6.5f), Vector2.one * (0.07f + (float)random.NextDouble() * 0.12f), -20);
                mote.GetComponent<SpriteRenderer>().color = new Color(0.45f, 1f, 0.8f, 0.7f);
            }
            for (int i = 0; i < 5; i++)
                Visual("Cavern light shaft " + i, glow, new Vector2(2f + 6f * i, 4.8f), new Vector2(3f, 9f), -45)
                    .GetComponent<SpriteRenderer>().color = new Color(0.25f, 0.65f, 0.7f, 0.13f);
        }

        private static void BuildDecoration()
        {
            for (int i = 0; i < 9; i++)
                Visual("Hanging fern " + i, Env("Mossy - Hanging Plants", i % 5),
                    new Vector2(-0.6f + i * 3.8f, 6.2f + (i % 2) * 0.3f), new Vector2(0.8f, 2.6f + (i % 3) * 0.4f), 4);
            float[] xs = { -0.8f, 3f, 6.2f, 11.8f, 15.2f, 18.9f, 23.4f, 29.5f };
            for (int i = 0; i < xs.Length; i++)
            {
                float floor = xs[i] > 22f ? 0.7f : 0f;
                Visual("Moss sprout " + i, Env("Mossy - Decorations&Hazards", i % 2 == 0 ? 9 : 26),
                    new Vector2(xs[i], floor + 0.26f), new Vector2(0.65f, 0.65f), 6);
            }
            Visual("Ancient stone", Env("Mossy - Decorations&Hazards", 0), new Vector2(3f, 0.45f), new Vector2(1.9f, 1.1f), -1);
            Visual("Overlook stone", Env("Mossy - Decorations&Hazards", 1), new Vector2(13.4f, 3.8f), new Vector2(1.3f, 0.65f), -1);
        }

        private static GameObject Platform(string name, float x, float top, float width, bool floor, Transform parent)
        {
            var root = new GameObject(name);
            root.layer = 20;
            root.transform.SetParent(parent);
            root.transform.position = new Vector3(x, top, 0f);
            var collider = root.AddComponent<BoxCollider2D>();
            float depth = floor ? 3.5f : 0.45f;
            collider.size = new Vector2(width - (floor ? 0f : 0.1f), depth);
            collider.offset = new Vector2(0f, -depth / 2f);
            Visual("Moss surface", Env("Mossy - FloatingPlatforms", floor ? 9 : 2),
                new Vector2(x, top - (floor ? 0.62f : 0.33f)), new Vector2(width + 0.12f, floor ? 1.5f : 0.95f), 0, root.transform);
            if (floor)
                Visual("Deep rock fill", white, new Vector2(x, top - 3.2f), new Vector2(width, 4.4f), -1, root.transform)
                    .GetComponent<SpriteRenderer>().color = new Color(0.007f, 0.013f, 0.013f);
            return root;
        }

        private static void Wall(string name, float x, Transform parent)
        {
            var wall = new GameObject(name);
            wall.layer = 20;
            wall.transform.SetParent(parent);
            wall.transform.position = new Vector3(x, 3f, 0f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(1.5f, 11f);
            Visual("Moss wall", Env("Mossy - TileSet", 1), new Vector2(x, 3f), new Vector2(1.9f, 12f), 9, wall.transform);
        }

        private static GameObject Zone(string name, Vector2 position, Vector2 size, bool goal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(level);
            go.transform.position = position;
            go.layer = goal ? 0 : 21;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
            box.isTrigger = true;
            go.AddComponent<CavernZone>().isGoal = goal;
            return go;
        }

        private static CavernPlayerController BuildPlayer(Vector3 spawn)
        {
            var controller = AnimatorController.CreateAnimatorControllerAtPath(Root + "/Animations/BlueWizard.controller");
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            var machine = controller.layers[0].stateMachine;
            var idle = machine.AddState("Idle", new Vector3(240, 30));
            var run = machine.AddState("Run", new Vector3(490, 30));
            var jump = machine.AddState("Jump", new Vector3(360, 180));
            idle.motion = SpriteClip("Idle", 15, true);
            run.motion = SpriteClip("Run", 24, true);
            jump.motion = SpriteClip("Jump", 12, false);
            machine.defaultState = idle;
            Transition(idle, run, "Speed", AnimatorConditionMode.Greater, 0.1f);
            Transition(run, idle, "Speed", AnimatorConditionMode.Less, 0.1f);
            Transition(idle, jump, "Grounded", AnimatorConditionMode.IfNot, 0f);
            Transition(run, jump, "Grounded", AnimatorConditionMode.IfNot, 0f);
            var landingIdle = Transition(jump, idle, "Grounded", AnimatorConditionMode.If, 0f);
            landingIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            var landingRun = Transition(jump, run, "Grounded", AnimatorConditionMode.If, 0f);
            landingRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

            var go = new GameObject("BlueWizard Player");
            go.tag = "Player";
            go.layer = 13;
            go.transform.SetParent(level);
            go.transform.position = spawn;
            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 2.7f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var collider = go.AddComponent<CapsuleCollider2D>();
            collider.size = new Vector2(0.68f, 1.42f);
            var frictionless = new PhysicsMaterial2D("Cavern player - no friction") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(frictionless, Root + "/Materials/PlayerFrictionless.physicsMaterial2D");
            collider.sharedMaterial = frictionless;
            var visualObject = new GameObject("Visual", typeof(SpriteRenderer), typeof(Animator));
            visualObject.transform.SetParent(go.transform, false);
            visualObject.transform.localScale = Vector3.one * 2.8f;
            var sr = visualObject.GetComponent<SpriteRenderer>();
            sr.sprite = Frames("Idle")[0];
            sr.sharedMaterial = spriteMaterial;
            sr.sortingOrder = 20;
            var animator = visualObject.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            var player = go.AddComponent<CavernPlayerController>();
            player.groundMask = 1 << 20;
            player.animator = animator;
            player.visual = sr;
            PrefabUtility.SaveAsPrefabAssetAndConnect(go, Root + "/Prefabs/PF_CavernPlayer.prefab", InteractionMode.AutomatedAction);
            return player;
        }

        private static AnimatorStateTransition Transition(AnimatorState from, AnimatorState to, string parameter, AnimatorConditionMode mode, float threshold)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0f;
            transition.AddCondition(mode, threshold, parameter);
            return transition;
        }

        private static Sprite[] Frames(string animation)
        {
            return AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Art/Player/" + animation })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, StringComparer.Ordinal)
                .Select(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>().First()).ToArray();
        }

        private static AnimationClip SpriteClip(string name, int fps, bool loop)
        {
            var frames = Frames(name);
            var clip = new AnimationClip { name = name, frameRate = fps };
            var keys = frames.Select((sprite, i) => new ObjectReferenceKeyframe { time = i / (float)fps, value = sprite }).ToList();
            keys.Add(new ObjectReferenceKeyframe { time = frames.Length / (float)fps, value = frames[frames.Length - 1] });
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, Root + "/Animations/" + name + ".anim");
            return clip;
        }

        private static PlayableDirector BuildTimeline()
        {
            var motion = new GameObject("Exit Gate Motion", typeof(Animator));
            motion.transform.SetParent(level, false);
            var gate = new GameObject("Ancient sliding seal");
            gate.transform.SetParent(motion.transform);
            gate.transform.position = new Vector3(26.4f, 2.2f, 0f);
            gate.layer = 20;
            gate.AddComponent<BoxCollider2D>().size = new Vector2(0.72f, 3f);
            Visual("Moss-covered seal", Env("Mossy - Decorations&Hazards", 2), new Vector2(26.4f, 2.2f), new Vector2(0.9f, 3.1f), 10, gate.transform);
            for (int i = 0; i < 3; i++)
                Visual("Seal rune " + i, glow, new Vector2(26.4f, 1.5f + i * 0.65f), new Vector2(0.25f, 0.25f), 11, gate.transform)
                    .GetComponent<SpriteRenderer>().color = new Color(0.4f, 1f, 0.8f);
            var clip = new AnimationClip { name = "Seal rises", frameRate = 60 };
            clip.SetCurve("", typeof(Transform), "m_LocalPosition.x", AnimationCurve.Constant(0f, 3.6f, 0f));
            clip.SetCurve("", typeof(Transform), "m_LocalPosition.z", AnimationCurve.Constant(0f, 3.6f, 0f));
            clip.SetCurve("", typeof(Transform), "m_LocalPosition.y", new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.55f, 0f), new Keyframe(2.8f, 4.4f), new Keyframe(3.6f, 4.4f)));
            AssetDatabase.CreateAsset(clip, Root + "/Timeline/SealRises.anim");
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            AssetDatabase.CreateAsset(timeline, Root + "/Timeline/CavernIntro.playable");
            timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
            timeline.fixedDuration = 3.6;
            var track = timeline.CreateTrack<AnimationTrack>(null, "Open the ancient seal");
            track.trackOffset = TrackOffset.ApplyTransformOffsets;
            var timelineClip = track.CreateClip(clip);
            timelineClip.start = 0;
            timelineClip.duration = 3.6;
            var director = new GameObject("Cave Intro - Timeline", typeof(PlayableDirector)).GetComponent<PlayableDirector>();
            director.transform.SetParent(level);
            director.playableAsset = timeline;
            director.playOnAwake = true;
            director.extrapolationMode = DirectorWrapMode.Hold;
            director.SetGenericBinding(track, motion.GetComponent<Animator>());
            return director;
        }

        private static void BuildHUD(CavernGameSession session)
        {
            var go = new GameObject("Cavern HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(level);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;
            var header = Panel("Header", go.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -116f), Vector2.zero, new Color(0.02f, 0.045f, 0.07f, 0.94f));
            Label(header, "Chapter", "01  /  EXPLORACION", new Vector2(40f, -15f), new Vector2(500f, 22f), 13, new Color(0.42f, 0.85f, 0.73f));
            Label(header, "Title", "MOSSY CAVERN", new Vector2(38f, -38f), new Vector2(600f, 45f), 36, new Color(0.9f, 0.96f, 0.92f));
            Label(header, "Subtitle", "EL UMBRAL VERDE", new Vector2(40f, -87f), new Vector2(500f, 20f), 13, new Color(0.6f, 0.7f, 0.7f));
            session.objectiveText = Label(header, "Objective", "ALCANZA EL UMBRAL DE LUZ  >", new Vector2(-40f, -30f), new Vector2(620f, 30f), 18, new Color(0.62f, 0.93f, 0.76f), true);
            session.progressText = Label(header, "Progress", "00%   /   00:00", new Vector2(-40f, -68f), new Vector2(500f, 24f), 16, new Color(0.6f, 0.7f, 0.72f), true);
            Panel("Header accent", go.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -118f), new Vector2(0f, -116f), new Color(0.3f, 0.7f, 0.6f, 0.65f));
            var footer = Panel("Controls", go.transform, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 66f), new Color(0.02f, 0.045f, 0.07f, 0.92f));
            Label(footer, "Keys", "A / D  o  FLECHAS    MOVER       ESPACIO / W    SALTAR       R    REINICIAR", new Vector2(40f, -23f), new Vector2(1120f, 30f), 16, new Color(0.78f, 0.85f, 0.83f));
            Label(footer, "Hint", "EVITA LAS ESPINAS", new Vector2(-40f, -23f), new Vector2(350f, 30f), 14, new Color(0.63f, 0.77f, 0.62f), true);
            var complete = Panel("Completion", go.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-345f, -130f), new Vector2(345f, 130f), new Color(0.025f, 0.075f, 0.095f, 0.98f));
            Label(complete, "Eyebrow", "CAVERNA SUPERADA", new Vector2(38f, -30f), new Vector2(620f, 26f), 15, new Color(0.4f, 0.85f, 0.68f));
            Label(complete, "Success", "UMBRAL ALCANZADO", new Vector2(35f, -75f), new Vector2(640f, 56f), 36, Color.white);
            Label(complete, "Replay", "La luz te espera al otro lado.\nPulsa R para volver a explorar.", new Vector2(38f, -150f), new Vector2(620f, 74f), 21, new Color(0.68f, 0.8f, 0.78f));
            session.completionPanel = complete.gameObject;
            complete.gameObject.SetActive(false);
        }

        private static RectTransform Panel(string name, Transform parent, Vector2 min, Vector2 max, Vector2 low, Vector2 high, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = low;
            rect.offsetMax = high;
            go.GetComponent<Image>().color = color;
            go.GetComponent<Image>().raycastTarget = false;
            return rect;
        }

        private static TMP_Text Label(Transform parent, string name, string text, Vector2 position, Vector2 size, float fontSize, Color color, bool right = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(right ? 1f : 0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var label = go.GetComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = right ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft;
            label.raycastTarget = false;
            return label;
        }

        private static GameObject Visual(string name, Sprite sprite, Vector2 position, Vector2 size, int order, Transform parent = null)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent != null ? parent : level);
            go.transform.position = new Vector3(position.x, position.y, 0f);
            go.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1f);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = spriteMaterial;
            sr.sortingOrder = order;
            return go;
        }

        private static Sprite Env(string file, int index)
        {
            return AssetDatabase.LoadAllAssetsAtPath(Root + "/Art/Environment/" + file + ".png").OfType<Sprite>().First(s => s.name == file + "_" + index);
        }

        private static Sprite MakeTexture(string name, int size, Func<float, float, Color> pixel)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var colors = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++) colors[y * size + x] = pixel(x / (float)(size - 1), y / (float)(size - 1));
            texture.SetPixels(colors);
            texture.Apply();
            string path = Root + "/Art/Generated/" + name + ".asset";
            AssetDatabase.CreateAsset(texture, path);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
            sprite.name = name;
            AssetDatabase.AddObjectToAsset(sprite, texture);
            return sprite;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
