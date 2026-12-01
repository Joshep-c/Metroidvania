using TMPro;
using UnityEngine;

namespace MossyCavern
{
    [DefaultExecutionOrder(-100)]
    public class CavernWorldManager : MonoBehaviour
    {
        public CavernGameSession session;
        public CavernLevelZone[] zones;
        public CavernProjectileSwitch entranceSwitch;
        public TMP_Text chapterText;
        public TMP_Text subtitleText;
        public int CurrentZoneIndex { get; private set; }
        public int TransitionCount { get; private set; }
        public bool DeepCavernVisited { get; private set; }
        public bool CrystalRuinsVisited { get; private set; }
        public CavernLevelZone CurrentZone => zones[CurrentZoneIndex];
        private float nextTransitionAt;

        private void Awake()
        {
            session.world = this;
            ResetRun();
        }

        public bool TryTransition(SceneTransitionTrigger portal, CavernPlayerController player)
        {
            if (portal == null || portal.world != this || player != session.player || !player.CanAct
                || Time.time < nextTransitionAt || portal.sourceZone != CurrentZoneIndex
                || portal.arrivalPoint == null || portal.destinationZone < 0 || portal.destinationZone >= zones.Length
                || (portal.requiredSwitch != null && !portal.requiredSwitch.Activated)) return false;

            nextTransitionAt = Time.time + 0.8f;
            CurrentZoneIndex = portal.destinationZone;
            TransitionCount++;
            if (CurrentZoneIndex == 1) DeepCavernVisited = true;
            if (CurrentZoneIndex == 2) CrystalRuinsVisited = true;
            ConfigureZone();
            // Same player instance: health, iframes, cooldowns, facing and world flags survive.
            // Only position/velocity are changed; this is not a respawn or Restart().
            player.Teleport(portal.arrivalPoint.position, false);
            player.GetComponent<CavernCombat>().predictor.Hide();
            session.followCamera.SnapToPlayer();
            Debug.Log("MOSSY WORLD | " + CurrentZone.displayName + " | salud "
                + player.GetComponent<CavernHealth>().Current + " | transiciones " + TransitionCount);
            return true;
        }

        private void ConfigureZone()
        {
            var zone = CurrentZone;
            session.spawnPoint = zone.checkpoint;
            session.followCamera.minX = zone.cameraX.x;
            session.followCamera.maxX = zone.cameraX.y;
            session.followCamera.minY = zone.cameraY.x;
            session.followCamera.maxY = zone.cameraY.y;
            if (chapterText != null) chapterText.text = "0" + (CurrentZoneIndex + 1) + "  /  EXPLORACION";
            if (subtitleText != null) subtitleText.text = zone.displayName.ToUpperInvariant();
        }

        public string Objective => CurrentZoneIndex == 2 ? "ESCALA EL POZO CRISTALINO AL UMBRAL  >"
            : CurrentZoneIndex == 1 ? "CRUZA LOS FERRIS HACIA LAS RUINAS  >"
            : entranceSwitch.Activated ? "SELLO ABIERTO  /  CRUZA EL PORTAL SUPERIOR  >"
            : "DISPARA EN ARCO A LA DIANA DORADA  >";

        public float Progress => Mathf.InverseLerp(CurrentZone.progressX.x, CurrentZone.progressX.y, session.player.transform.position.x);

        public void ResetRun()
        {
            CurrentZoneIndex = TransitionCount = 0;
            DeepCavernVisited = false;
            CrystalRuinsVisited = false;
            nextTransitionAt = 0f;
            ConfigureZone();
        }
    }
}
