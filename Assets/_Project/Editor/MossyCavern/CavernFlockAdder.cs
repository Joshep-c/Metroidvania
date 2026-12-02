using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MossyCavern.Editor
{
    public static class CavernFlockAdder
    {
        private struct LevelFlockSpec
        {
            public string sceneFile;
            public Vector2 position;
            public Vector2 boundsSize;
            public int count;
            public Color color;
        }

        private static readonly LevelFlockSpec[] Specs =
        {
            new LevelFlockSpec
            {
                sceneFile = "Level_01_Entrance.unity",
                position = new Vector2(10.5f, 3.2f),
                boundsSize = new Vector2(14f, 4.8f),
                count = 14,
                color = new Color(0.58f, 1f, 0.55f, 0.92f)
            },
            new LevelFlockSpec
            {
                sceneFile = "Level_02_DeepCavern.unity",
                position = new Vector2(15.5f, 3.8f),
                boundsSize = new Vector2(14f, 4.8f),
                count = 12,
                color = new Color(0.35f, 0.92f, 1f, 0.92f)
            },
            new LevelFlockSpec
            {
                sceneFile = "Level_03_CrystalRuins.unity",
                position = new Vector2(14.0f, 4.6f),
                boundsSize = new Vector2(14f, 5.2f),
                count = 12,
                color = new Color(0.76f, 0.62f, 1f, 0.92f)
            },
            new LevelFlockSpec
            {
                sceneFile = "Level_04_UmbralSanctum.unity",
                position = new Vector2(16.0f, 4.6f),
                boundsSize = new Vector2(14f, 5.5f),
                count = 12,
                color = new Color(0.56f, 0.66f, 1f, 0.92f)
            },
            new LevelFlockSpec
            {
                sceneFile = "Level_05_VoidHeart.unity",
                position = new Vector2(20.0f, 6.5f),
                boundsSize = new Vector2(14f, 5.5f),
                count = 12,
                color = new Color(1f, 0.85f, 0.38f, 0.92f)
            }
        };

        [MenuItem("Mossy Cavern/Add Ambient Flocking to Existing Levels")]
        public static void AddFlockingToExistingLevels()
        {
            if (Application.isPlaying)
                throw new System.InvalidOperationException("Sal de Play Mode primero.");

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            string originalScenePath = SceneManager.GetActiveScene().path;
            string root = CavernLevelBuilder.Root;
            var material = AssetDatabase.LoadAssetAtPath<Material>(root + "/Materials/CavernSpriteUnlit.mat");
            var glow = AssetDatabase.LoadAllAssetsAtPath(root + "/Art/Generated/Glow.asset").OfType<Sprite>().First();

            int updatedCount = 0;
            foreach (var spec in Specs)
            {
                string scenePath = CavernAdditiveWorldBuilder.LevelsFolder + "/" + spec.sceneFile;
                if (!File.Exists(scenePath)) continue;

                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                var existing = GameObject.Find("AmbientFlock");
                if (existing != null) Object.DestroyImmediate(existing);

                var flockGo = new GameObject("AmbientFlock", typeof(CavernFlockManager));
                var rootObjs = scene.GetRootGameObjects();
                if (rootObjs.Length > 0 && rootObjs[0] != flockGo)
                    flockGo.transform.SetParent(rootObjs[0].transform, false);

                flockGo.transform.position = new Vector3(spec.position.x, spec.position.y, 0f);
                var manager = flockGo.GetComponent<CavernFlockManager>();
                manager.boundsSize = spec.boundsSize;

                var rng = new System.Random(spec.sceneFile.GetHashCode());
                for (int i = 0; i < spec.count; i++)
                {
                    var agentGo = new GameObject("Firefly_" + (i + 1).ToString("00"), typeof(CavernFlockAgent));
                    agentGo.transform.SetParent(flockGo.transform, false);
                    float rx = ((float)rng.NextDouble() - 0.5f) * spec.boundsSize.x * 0.7f;
                    float ry = ((float)rng.NextDouble() - 0.5f) * spec.boundsSize.y * 0.7f;
                    agentGo.transform.localPosition = new Vector3(rx, ry, 0f);

                    var visGo = new GameObject("Glow", typeof(SpriteRenderer));
                    visGo.transform.SetParent(agentGo.transform, false);
                    float size = 0.22f + (float)rng.NextDouble() * 0.14f;
                    visGo.transform.localScale = new Vector3(
                        size / glow.bounds.size.x,
                        size * 0.72f / glow.bounds.size.y,
                        1f);

                    var sr = visGo.GetComponent<SpriteRenderer>();
                    sr.sprite = glow;
                    sr.sharedMaterial = material;
                    sr.sortingOrder = 12;
                    sr.color = spec.color;

                    agentGo.GetComponent<CavernFlockAgent>().visual = sr;
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                updatedCount++;
            }

            if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath))
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);

            Debug.Log($"MOSSY FLOCK | Bandada ambiental (Flocking) agregada a {updatedCount} niveles sin sobrescribir cambios existentes.");
        }
    }
}
