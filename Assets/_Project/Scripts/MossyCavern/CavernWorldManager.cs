using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MossyCavern
{
    [DefaultExecutionOrder(-100)]
    public class CavernWorldManager : MonoBehaviour
    {
        [Serializable]
        public class ZoneDefinition
        {
            public string sceneName;
            public string displayName;
            public Vector2 cameraX = new Vector2(6f, 25f);
            public Vector2 cameraY = new Vector2(2.8f, 6.2f);
            public Vector2 progressX = new Vector2(0f, 30f);
            public Rect mapBounds = new Rect(0f, -2f, 32f, 12f);
            public Color biomeColor = new Color(0.24f, 0.56f, 0.52f, 0.92f);
            public string objectiveText = "EXPLORA LA ZONA  >";
        }

        public CavernGameSession session;
        public CavernLevelZone[] zones;
        public CavernProjectileSwitch entranceSwitch;
        public TMP_Text chapterText;
        public TMP_Text subtitleText;

        [Header("Additive Scene Streaming")]
        public bool useAdditiveScenes = false;
        public ZoneDefinition[] zoneCatalog;

        public int CurrentZoneIndex { get; private set; }
        public int TransitionCount { get; private set; }
        public bool DeepCavernVisited { get; private set; }
        public bool CrystalRuinsVisited { get; private set; }
        public bool[] VisitedZones { get; private set; }
        public string ActiveSceneName { get; private set; }
        public bool IsTransitioning { get; private set; }
        public string BlockedHint { get; private set; }

        public CavernLevelZone CurrentZone => (zones != null && CurrentZoneIndex >= 0 && CurrentZoneIndex < zones.Length)
            ? zones[CurrentZoneIndex] : null;

        private float nextTransitionAt;
        private SceneTransitionTrigger blockedHintOwner;
        private CavernHUDController hud;

        private void Awake()
        {
            if (session != null) session.world = this;
            int count = useAdditiveScenes && zoneCatalog != null && zoneCatalog.Length > 0
                ? zoneCatalog.Length
                : (zones != null ? zones.Length : 1);
            VisitedZones = new bool[count];
            if (!useAdditiveScenes) ResetRun();
        }

        private void Start()
        {
            hud = FindAnyObjectByType<CavernHUDController>();
            if (useAdditiveScenes)
                StartCoroutine(LoadInitialAdditiveScene());
        }

        private IEnumerator LoadInitialAdditiveScene()
        {
            IsTransitioning = true;
            CurrentZoneIndex = 0;
            TransitionCount = 0;
            DeepCavernVisited = false;
            CrystalRuinsVisited = false;
            if (VisitedZones != null) Array.Clear(VisitedZones, 0, VisitedZones.Length);
            if (VisitedZones != null && VisitedZones.Length > 0) VisitedZones[0] = true;

            yield return UnloadNonCoreScenes();

            if (zoneCatalog != null && zoneCatalog.Length > 0)
            {
                string firstScene = zoneCatalog[0].sceneName;
                yield return LoadSceneAdditiveAndBind(firstScene, null);
                ConfigureZone();
                if (session != null && session.spawnPoint != null && session.player != null)
                {
                    session.player.Teleport(session.spawnPoint.position, true);
                    session.followCamera?.SnapToPlayer();
                }
            }
            IsTransitioning = false;
        }

        public bool TryTransition(SceneTransitionTrigger portal, CavernPlayerController player)
        {
            if (IsTransitioning || portal == null || player == null || session == null || player != session.player
                || !player.CanAct || Time.time < nextTransitionAt || portal.sourceZone != CurrentZoneIndex)
                return false;

            if (portal.IsLockedFor(player, out string reason))
            {
                SetBlockedHint(portal, reason);
                return false;
            }

            if (useAdditiveScenes)
            {
                if (string.IsNullOrEmpty(portal.destinationSceneName) || zoneCatalog == null
                    || portal.destinationZone < 0 || portal.destinationZone >= zoneCatalog.Length)
                    return false;

                nextTransitionAt = Time.time + 0.8f;
                ClearBlockedHint(portal);
                StartCoroutine(TransitionAdditiveCoroutine(portal, player));
                return true;
            }

            if (portal.world != this || portal.arrivalPoint == null
                || zones == null || portal.destinationZone < 0 || portal.destinationZone >= zones.Length)
                return false;

            nextTransitionAt = Time.time + 0.8f;
            ClearBlockedHint(portal);
            CurrentZoneIndex = portal.destinationZone;
            TransitionCount++;
            MarkZoneVisited(CurrentZoneIndex);
            ConfigureZone();
            player.Teleport(portal.arrivalPoint.position, false);
            player.GetComponent<CavernCombat>().predictor.Hide();
            session.followCamera.SnapToPlayer();
            Debug.Log("MOSSY WORLD | " + CurrentZone.displayName + " | salud "
                + player.GetComponent<CavernHealth>().Current + " | transiciones " + TransitionCount);
            return true;
        }

        private IEnumerator TransitionAdditiveCoroutine(SceneTransitionTrigger portal, CavernPlayerController player)
        {
            IsTransitioning = true;
            if (hud == null) hud = FindAnyObjectByType<CavernHUDController>();
            if (hud != null) yield return hud.FadeScreen(1f, 0.16f);

            string previousScene = ActiveSceneName;
            CurrentZoneIndex = portal.destinationZone;
            TransitionCount++;
            MarkZoneVisited(CurrentZoneIndex);

            yield return LoadSceneAdditiveAndBind(portal.destinationSceneName, portal.arrivalPointName);
            ConfigureZone();

            if (!string.IsNullOrEmpty(previousScene) && previousScene != portal.destinationSceneName)
            {
                var prev = SceneManager.GetSceneByName(previousScene);
                if (prev.IsValid() && prev.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(prev);
            }

            foreach (var p in FindObjectsByType<CavernParallax>(FindObjectsSortMode.None))
                p.CaptureOrigin();

            if (hud != null) yield return hud.FadeScreen(0f, 0.18f);
            IsTransitioning = false;
        }

        private IEnumerator LoadSceneAdditiveAndBind(string sceneName, string arrivalPointName)
        {
            var existing = SceneManager.GetSceneByName(sceneName);
            if (!existing.isLoaded)
            {
                var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
                while (op != null && !op.isDone) yield return null;
            }

            ActiveSceneName = sceneName;
            var loadedScene = SceneManager.GetSceneByName(sceneName);
            CavernLevelZone foundZone = null;
            Transform arrival = null;

            if (loadedScene.IsValid() && loadedScene.isLoaded)
            {
                foreach (var root in loadedScene.GetRootGameObjects())
                {
                    if (foundZone == null) foundZone = root.GetComponentInChildren<CavernLevelZone>(true);
                    if (!string.IsNullOrEmpty(arrivalPointName) && arrival == null)
                        arrival = FindTransformByName(root.transform, arrivalPointName);
                }
            }

            if (foundZone != null && zones != null && CurrentZoneIndex < zones.Length)
                zones[CurrentZoneIndex] = foundZone;

            entranceSwitch = FindAnyObjectByType<CavernProjectileSwitch>();

            if (session != null)
            {
                if (foundZone != null && foundZone.checkpoint != null)
                    session.spawnPoint = foundZone.checkpoint;
                Vector3 targetPos = arrival != null ? arrival.position
                    : (foundZone != null && foundZone.checkpoint != null ? foundZone.checkpoint.position : session.player.transform.position);
                session.player.Teleport(targetPos, false);
                session.player.GetComponent<CavernCombat>()?.predictor?.Hide();
                session.player.GetComponent<CavernCombat>()?.RefreshInteractables();
                session.followCamera?.SnapToPlayer();
                session.RefreshResettables();
            }
        }

        private IEnumerator UnloadNonCoreScenes()
        {
            string coreSceneName = gameObject.scene.name;
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var s = SceneManager.GetSceneAt(i);
                if (s.isLoaded && s.name != coreSceneName)
                    yield return SceneManager.UnloadSceneAsync(s);
            }
            ActiveSceneName = null;
        }

        private static Transform FindTransformByName(Transform root, string targetName)
        {
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var res = FindTransformByName(root.GetChild(i), targetName);
                if (res != null) return res;
            }
            return null;
        }

        private void MarkZoneVisited(int idx)
        {
            if (VisitedZones != null && idx >= 0 && idx < VisitedZones.Length) VisitedZones[idx] = true;
            if (idx == 1) DeepCavernVisited = true;
            if (idx == 2) CrystalRuinsVisited = true;
        }

        private void ConfigureZone()
        {
            string displayName = "";
            Vector2 camX = new Vector2(6f, 25f);
            Vector2 camY = new Vector2(2.8f, 6.2f);

            if (useAdditiveScenes && zoneCatalog != null && CurrentZoneIndex >= 0 && CurrentZoneIndex < zoneCatalog.Length)
            {
                var def = zoneCatalog[CurrentZoneIndex];
                displayName = def.displayName;
                camX = def.cameraX;
                camY = def.cameraY;
                var loadedZone = CurrentZone;
                if (loadedZone != null)
                {
                    if (loadedZone.checkpoint != null) session.spawnPoint = loadedZone.checkpoint;
                    camX = loadedZone.cameraX;
                    camY = loadedZone.cameraY;
                }
            }
            else if (CurrentZone != null)
            {
                var zone = CurrentZone;
                session.spawnPoint = zone.checkpoint;
                camX = zone.cameraX;
                camY = zone.cameraY;
                displayName = zone.displayName;
            }

            if (session != null && session.followCamera != null)
            {
                session.followCamera.minX = camX.x;
                session.followCamera.maxX = camX.y;
                session.followCamera.minY = camY.x;
                session.followCamera.maxY = camY.y;
            }

            if (chapterText != null) chapterText.text = "0" + (CurrentZoneIndex + 1) + "  /  EXPLORACION";
            if (subtitleText != null) subtitleText.text = displayName.ToUpperInvariant();
        }

        public string Objective
        {
            get
            {
                if (useAdditiveScenes && zoneCatalog != null && CurrentZoneIndex >= 0 && CurrentZoneIndex < zoneCatalog.Length)
                {
                    if (CurrentZoneIndex == 0 && entranceSwitch != null)
                        return entranceSwitch.Activated ? "SELLO ABIERTO  /  CRUZA EL PORTAL SUPERIOR  >" : "DESPIERTA EL ORBE ARCANO Y ACTIVA LA DIANA  >";
                    return zoneCatalog[CurrentZoneIndex].objectiveText;
                }
                return CurrentZoneIndex == 2 ? "ESCALA EL POZO CRISTALINO AL UMBRAL  >"
                    : CurrentZoneIndex == 1 ? "CRUZA LOS FERRIS HACIA LAS RUINAS  >"
                    : (entranceSwitch != null && entranceSwitch.Activated) ? "SELLO ABIERTO  /  CRUZA EL PORTAL SUPERIOR  >"
                    : "DISPARA EN ARCO A LA DIANA DORADA  >";
            }
        }

        public float Progress
        {
            get
            {
                if (session == null || session.player == null) return 0f;
                if (useAdditiveScenes && zoneCatalog != null && CurrentZoneIndex >= 0 && CurrentZoneIndex < zoneCatalog.Length)
                {
                    var px = zoneCatalog[CurrentZoneIndex].progressX;
                    return Mathf.InverseLerp(px.x, px.y, session.player.transform.position.x);
                }
                if (CurrentZone == null) return 0f;
                return Mathf.InverseLerp(CurrentZone.progressX.x, CurrentZone.progressX.y, session.player.transform.position.x);
            }
        }

        public void SetBlockedHint(SceneTransitionTrigger owner, string message)
        {
            blockedHintOwner = owner;
            BlockedHint = message;
        }

        public void ClearBlockedHint(SceneTransitionTrigger owner)
        {
            if (blockedHintOwner == owner)
            {
                blockedHintOwner = null;
                BlockedHint = null;
            }
        }

        public void ResetRun()
        {
            CurrentZoneIndex = TransitionCount = 0;
            DeepCavernVisited = false;
            CrystalRuinsVisited = false;
            nextTransitionAt = 0f;
            BlockedHint = null;
            blockedHintOwner = null;
            if (VisitedZones != null)
            {
                Array.Clear(VisitedZones, 0, VisitedZones.Length);
                if (VisitedZones.Length > 0) VisitedZones[0] = true;
            }

            if (useAdditiveScenes)
            {
                if (!IsTransitioning) StartCoroutine(LoadInitialAdditiveScene());
                return;
            }
            ConfigureZone();
        }
    }
}
