using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

namespace MossyCavern
{
    /// <summary>
    /// Reemplaza y reorganiza el HUD de MossyCavern en tiempo de ejecución.
    /// Layout final (sin solapamientos):
    ///
    ///  [Alma] [M][M][M][M][M]   01 · CUEVA ENTRADA  ·  Objetivo >
    ///  [Dash|Salto píldoras]                              [Minimapa]
    ///                                                   00%  00:00
    ///
    ///  (área de juego completamente despejada)
    ///
    ///  [E/Y  Interactuar]  (solo cuando hay interactuable cerca, centrado)
    ///                               [F1 · Controles]  (esquina inf. derecha)
    /// </summary>
    public class CavernHUDController : MonoBehaviour
    {
        // ── Referencias a componentes del jugador ─────────────────────────
        private CavernHealth    health;
        private CavernCombat    combat;
        private CavernPlayerController playerCtrl;
        private CavernAbilitySystem abilities;
        private CavernWorldManager world;

        // ── Banner de bloqueo y toast de habilidad ─────────────────────────
        private GameObject blockedBannerRoot;
        private TMP_Text blockedBannerText;
        private GameObject abilityToastRoot;
        private TMP_Text abilityToastTitle;
        private TMP_Text abilityToastDetail;
        private float abilityToastUntil;
        private Image fadeOverlay;

        // ── Máscaras de vida ───────────────────────────────────────────────
        private readonly List<Image> maskIcons   = new List<Image>();
        private readonly List<Vector3> maskScaleAnim = new List<Vector3>();
        private Sprite maskFullSprite;
        private Sprite maskEmptySprite;
        private int    lastHealth = -1;

        // ── Alma / Focus ───────────────────────────────────────────────────
        private Image  soulFill;
        private Image  soulRing;
        private Image  soulReadyGlow;
        private Sprite circleSprite;
        private Sprite ringSprite;

        // ── Píldoras de habilidades ────────────────────────────────────────
        private Image  dashBar;
        private Image  jumpLight;

        // ── Prompt contextual (fondo en el centro inferior) ───────────────
        private GameObject interactPromptRoot;
        private TMP_Text   interactPromptText;

        // ── Panel de ayuda de controles (esquina inf. derecha) ────────────
        private GameObject controlsPanel;
        private bool       controlsVisible;

        // ── Canvas propio ─────────────────────────────────────────────────
        private Canvas     hudCanvas;

        // ── Constantes de layout (a 1600×900, misma resolución que el HUD original) ──
        private const float REF_W  = 1600f;
        private const float REF_H  = 900f;
        // Fila superior izquierda: empezamos en y = -20
        private const float TOP_Y  = -20f;
        // Columna izquierda: margen de 24px
        private const float LEFT_X = 24f;

        // ══════════════════════════════════════════════════════════════════
        private void Start()
        {
            var session = FindAnyObjectByType<CavernGameSession>();
            if (session == null || session.player == null) return;

            health    = session.player.GetComponent<CavernHealth>();
            combat    = session.player.GetComponent<CavernCombat>();
            playerCtrl = session.player;
            abilities  = session.player.GetComponent<CavernAbilitySystem>();
            world      = session.world != null ? session.world : FindAnyObjectByType<CavernWorldManager>();

            BuildSprites();
            BuildCanvas();
            SuppressLegacyHUDElements();

            if (health != null) { health.Damaged += OnDamaged; health.Healed += OnHealed; }
            if (combat != null) combat.SoulChanged += OnSoulChanged;
            if (abilities != null) abilities.AbilityUnlocked += OnAbilityUnlocked;
        }

        private void OnDestroy()
        {
            if (health  != null) { health.Damaged -= OnDamaged; health.Healed -= OnHealed; }
            if (combat  != null) combat.SoulChanged -= OnSoulChanged;
            if (abilities != null) abilities.AbilityUnlocked -= OnAbilityUnlocked;
        }

        // ══════════════════════════════════════════════════════════════════
        private void Update()
        {
            RefreshMasks();
            if (combat != null) RefreshSoul(combat.Soul, combat.maxSoul);
            RefreshAbilityPills();
            RefreshInteractPrompt();
            RefreshBlockedBanner();
            RefreshAbilityToast();

            // F1 → panel de controles
            var kb = Keyboard.current;
            if (kb != null && kb.f1Key.wasPressedThisFrame) ToggleControls();
        }

        // ══════════════════════════════════════════════════════════════════
        // ── Supresión del HUD legacy ──────────────────────────────────────
        // ══════════════════════════════════════════════════════════════════
        private void SuppressLegacyHUDElements()
        {
            // Header: transparentar el fondo opaco y ocultar redundancias.
            HideOrClear("Cavern HUD/Header accent");
            SetImageAlpha("Cavern HUD/Header", 0f);

            // Ocultar textos que reemplazamos con el nuevo HUD:
            HideText("Cavern HUD/Header/Player health");   // "VITALIDAD 5/5"
            HideText("Cavern HUD/Header/Ability status");  // "DASH LISTO / SALTO AEREO LISTO"

            // Mover Objective y Progress al centro superior (sin fondo) ─ solo los reposicionamos.
            RepositionLabel("Cavern HUD/Header/Objective",
                anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f),
                pivot: new Vector2(0.5f, 1f),
                pos: new Vector2(0f, -18f), size: new Vector2(760f, 32f), fontSize: 17f);
            RepositionLabel("Cavern HUD/Header/Progress",
                anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f),
                pivot: new Vector2(0.5f, 1f),
                pos: new Vector2(0f, -52f), size: new Vector2(400f, 24f), fontSize: 14f,
                color: new Color(0.55f, 0.68f, 0.68f, 0.75f));

            // Chapter / Title / Subtitle: compactar arriba-izquierda sin solapar las máscaras.
            // El Alma ocupa x=[24,98], Máscaras x=[108, ~320] → Chapter arranca en x=330.
            RepositionLabel("Cavern HUD/Header/Chapter",
                anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f),
                pivot: new Vector2(0f, 1f),
                pos: new Vector2(330f, -22f), size: new Vector2(360f, 20f), fontSize: 12f,
                color: new Color(0.42f, 0.85f, 0.73f, 0.8f));
            RepositionLabel("Cavern HUD/Header/Title",
                anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f),
                pivot: new Vector2(0f, 1f),
                pos: new Vector2(330f, -42f), size: new Vector2(360f, 28f), fontSize: 22f,
                color: new Color(0.88f, 0.94f, 0.90f, 0.72f));
            RepositionLabel("Cavern HUD/Header/Subtitle",
                anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f),
                pivot: new Vector2(0f, 1f),
                pos: new Vector2(330f, -72f), size: new Vector2(360f, 18f), fontSize: 11f,
                color: new Color(0.56f, 0.68f, 0.65f, 0.65f));

            // Barra inferior: ocultarla por completo.
            SetImageAlpha("Cavern HUD/Controls", 0f);
            HideText("Cavern HUD/Controls/Keys");
            HideText("Cavern HUD/Controls/Hint");
            HideText("Cavern HUD/Controls/Combat controls");
            // Mover el texto de interacción a nuestro nuevo prompt en centro inferior.
            HideText("Cavern HUD/Controls/Interaction prompt");
        }

        // ══════════════════════════════════════════════════════════════════
        // ── Construcción del nuevo canvas propio ──────────────────────────
        // ══════════════════════════════════════════════════════════════════
        private void BuildCanvas()
        {
            var go = new GameObject("CavernHUD_Polish");
            go.transform.SetParent(transform, false);
            hudCanvas = go.AddComponent<Canvas>();
            hudCanvas.renderMode  = RenderMode.ScreenSpaceOverlay;
            hudCanvas.sortingOrder = 42;             // sobre Cavern HUD (default 0), bajo MapUI (50)
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode       = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(REF_W, REF_H);
            scaler.matchWidthOrHeight  = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            var root = go.transform;

            BuildSoulVessel(root);
            BuildMaskRow(root);
            BuildAbilityPills(root);
            BuildInteractPrompt(root);
            BuildControlsHelp(root);
            BuildBlockedBanner(root);
            BuildAbilityToast(root);
            BuildFadeOverlay(root);
        }

        // ── Contenedor de Alma (74×74, ancla top-left, x=24, y=-20) ──────
        private void BuildSoulVessel(Transform root)
        {
            // Fondo ornamental octagonal
            var bg = MakeImage(root, "SoulVessel_Bg",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(LEFT_X, TOP_Y), new Vector2(74f, 74f));
            bg.color   = new Color(0.07f, 0.09f, 0.13f, 0.88f);
            bg.sprite  = circleSprite;

            // Texto "H" pequeño: recordatorio de Focus
            var hintGo = new GameObject("SoulHint");
            hintGo.transform.SetParent(bg.transform, false);
            var hintTmp = hintGo.AddComponent<TextMeshProUGUI>();
            hintTmp.text      = "H";
            hintTmp.fontSize  = 10f;
            hintTmp.alignment = TextAlignmentOptions.Center;
            hintTmp.color     = new Color(0.5f, 0.65f, 0.7f, 0.55f);
            var hr = hintGo.GetComponent<RectTransform>();
            hr.anchorMin = new Vector2(0f, 0f);
            hr.anchorMax = new Vector2(1f, 0f);
            hr.pivot     = new Vector2(0.5f, 0f);
            hr.anchoredPosition = new Vector2(0f, 4f);
            hr.sizeDelta = new Vector2(0f, 14f);

            // Relleno líquido
            var fillGo = MakeImage(bg.transform, "SoulFill",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            fillGo.rectTransform.offsetMin = new Vector2(7f, 18f);
            fillGo.rectTransform.offsetMax = new Vector2(-7f, -7f);
            fillGo.sprite     = circleSprite;
            fillGo.type       = Image.Type.Filled;
            fillGo.fillMethod = Image.FillMethod.Vertical;
            fillGo.fillOrigin = 0;
            fillGo.color      = new Color(0.65f, 0.88f, 1f, 0.9f);
            soulFill = fillGo;

            // Halo "listo para curar"
            var glowGo = MakeImage(bg.transform, "SoulReadyGlow",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            glowGo.rectTransform.offsetMin = new Vector2(-6f, -6f);
            glowGo.rectTransform.offsetMax = new Vector2(6f, 6f);
            glowGo.sprite = ringSprite;
            glowGo.color  = new Color(0.4f, 1f, 0.82f, 0f);   // empieza invisible
            soulReadyGlow = glowGo;

            // Anillo de progreso Focus
            var ringGo = MakeImage(bg.transform, "FocusRing",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            ringGo.rectTransform.offsetMin = new Vector2(-4f, -4f);
            ringGo.rectTransform.offsetMax = new Vector2(4f, 4f);
            ringGo.sprite     = ringSprite;
            ringGo.type       = Image.Type.Filled;
            ringGo.fillMethod = Image.FillMethod.Radial360;
            ringGo.fillAmount = 0f;
            ringGo.color      = new Color(0.35f, 1f, 0.78f, 0.95f);
            soulRing = ringGo;
        }

        // ── Fila de máscaras (empieza en x=108, y=-28, espaciado=38px) ───
        private void BuildMaskRow(Transform root)
        {
            int maxMasks = health != null ? health.maxHealth : 5;
            maskIcons.Clear();
            maskScaleAnim.Clear();
            for (int i = 0; i < maxMasks; i++)
            {
                var img = MakeImage(root, "Mask_" + i,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(108f + i * 38f, TOP_Y - 10f), new Vector2(32f, 40f));
                img.sprite = maskFullSprite;
                maskIcons.Add(img);
                maskScaleAnim.Add(Vector3.one);
            }
            lastHealth = health != null ? health.Current : maxMasks;
        }

        // ── Píldoras de habilidades (debajo de las máscaras, x=108, y=-72) ─
        private void BuildAbilityPills(Transform root)
        {
            // Dash (rectángulo con barra de recarga)
            var dashBg = MakeImage(root, "DashPill_Bg",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(108f, TOP_Y - 56f), new Vector2(80f, 14f));
            dashBg.color = new Color(0.1f, 0.12f, 0.16f, 0.78f);

            dashBar = MakeImage(dashBg.transform, "DashBar",
                Vector2.zero, Vector2.one, new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero);
            dashBar.rectTransform.anchorMax    = new Vector2(1f, 1f);
            dashBar.rectTransform.offsetMin    = new Vector2(2f, 2f);
            dashBar.rectTransform.offsetMax    = new Vector2(-2f, -2f);
            dashBar.type       = Image.Type.Filled;
            dashBar.fillMethod = Image.FillMethod.Horizontal;
            dashBar.fillAmount = 1f;
            dashBar.color      = new Color(0.45f, 0.85f, 1f, 0.9f);

            var dashLabel = MakeLabel(dashBg.transform, "DashLabel", "DASH",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, 8f, new Color(0.75f, 0.9f, 0.95f, 0.8f));

            // Salto aéreo (punto de luz encendido/apagado)
            var jumpBg = MakeImage(root, "JumpPill_Bg",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(196f, TOP_Y - 56f), new Vector2(72f, 14f));
            jumpBg.color = new Color(0.1f, 0.12f, 0.16f, 0.78f);

            jumpLight = MakeImage(jumpBg.transform, "JumpLight",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(10f, 10f));
            jumpLight.sprite = circleSprite;
            jumpLight.color  = new Color(0.9f, 0.95f, 0.5f, 0.9f);

            MakeLabel(jumpBg.transform, "JumpLabel", "SALTO",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, 8f, new Color(0.75f, 0.88f, 0.72f, 0.8f));
        }

        // ── Prompt contextual centrado abajo ──────────────────────────────
        private void BuildInteractPrompt(Transform root)
        {
            interactPromptRoot = new GameObject("InteractPrompt");
            interactPromptRoot.transform.SetParent(root, false);
            var bg = interactPromptRoot.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.07f, 0.09f, 0.82f);
            var rect = interactPromptRoot.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot     = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 24f);
            rect.sizeDelta = new Vector2(480f, 36f);

            interactPromptText = MakeLabel(interactPromptRoot.transform, "PromptText",
                "", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                new Vector2(12f, 0f), Vector2.zero, 16f, new Color(0.78f, 0.96f, 0.88f)).GetComponent<TMP_Text>();

            interactPromptRoot.SetActive(false);
        }

        // ── Panel de controles (F1, esquina inferior derecha) ─────────────
        private void BuildControlsHelp(Transform root)
        {
            // Botón de hint siempre visible
            var hintGo = MakeImage(root, "ControlsHint_Bg",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-16f, 16f), new Vector2(140f, 26f));
            hintGo.color = new Color(0.04f, 0.06f, 0.08f, 0.70f);
            MakeLabel(hintGo.transform, "ControlsHintText", "[F1]  CONTROLES",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                new Vector2(8f, 0f), new Vector2(-8f, 0f), 11f, new Color(0.6f, 0.72f, 0.7f, 0.8f));

            // Panel completo (inicialmente oculto)
            controlsPanel = new GameObject("ControlsPanel");
            controlsPanel.transform.SetParent(root, false);
            var panelBg = controlsPanel.AddComponent<Image>();
            panelBg.color = new Color(0.03f, 0.055f, 0.07f, 0.96f);
            var pr = controlsPanel.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(1f, 0f);
            pr.anchorMax = new Vector2(1f, 0f);
            pr.pivot     = new Vector2(1f, 0f);
            pr.anchoredPosition = new Vector2(-16f, 46f);
            pr.sizeDelta = new Vector2(430f, 230f);

            string[] lines = {
                "A / D  ·  MOVER",
                "ESPACIO / W  ·  SALTAR  (doble en aire)",
                "SHIFT / K  ·  DASH",
                "J / X  ·  SLASH  (↑ / ↓ en aire = pogo)",
                "RMB / Q  ·  APUNTAR   LMB / F  ·  LANZAR",
                "H / LB  ·  FOCUS  (cura 1 máscara)",
                "E / Y  ·  INTERACTUAR",
                "TAB / M  ·  MAPA     R  ·  REINICIAR",
            };
            for (int i = 0; i < lines.Length; i++)
            {
                MakeLabel(controlsPanel.transform, "Line_" + i, lines[i],
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                    new Vector2(16f, -16f - i * 25f), new Vector2(-16f, -16f - i * 25f + 22f),
                    13f, new Color(0.75f, 0.88f, 0.84f, 0.9f));
            }
            controlsPanel.SetActive(false);
        }

        // ══════════════════════════════════════════════════════════════════
        // ── Refresh en Update ─────────────────────────────────────────────
        // ══════════════════════════════════════════════════════════════════
        private void RefreshMasks()
        {
            if (health == null) return;
            int cur = health.Current;
            for (int i = 0; i < maskIcons.Count; i++)
            {
                bool filled = i < cur;
                maskIcons[i].sprite = filled ? maskFullSprite : maskEmptySprite;

                // Pulso rojo al tener solo 1 máscara
                Color tint = filled
                    ? (cur == 1
                        ? Color.Lerp(Color.white, new Color(1f, 0.42f, 0.38f), Mathf.PingPong(Time.time * 4.5f, 1f))
                        : Color.white)
                    : new Color(0.22f, 0.25f, 0.30f, 0.55f);
                maskIcons[i].color = tint;

                // Animación de escala: rebote al ganar/perder una máscara
                Vector3 target = Vector3.one;
                if (maskScaleAnim.Count > i)
                {
                    maskScaleAnim[i] = Vector3.Lerp(maskScaleAnim[i], target, Time.deltaTime * 12f);
                    maskIcons[i].transform.localScale = maskScaleAnim[i];
                }
            }
        }

        private void RefreshSoul(int current, int max)
        {
            if (soulFill == null) return;
            soulFill.fillAmount = max > 0 ? (float)current / max : 0f;
            bool canHeal = combat != null && current >= combat.focusCost;
            soulFill.color = canHeal
                ? new Color(0.78f, 0.96f, 1f, 1f)
                : new Color(0.42f, 0.62f, 0.78f, 0.72f);

            if (soulReadyGlow != null)
            {
                float targetA = canHeal ? (0.3f + 0.3f * Mathf.Sin(Time.time * 4f)) : 0f;
                var c = soulReadyGlow.color;
                c.a = Mathf.MoveTowards(c.a, targetA, Time.deltaTime * 3f);
                soulReadyGlow.color = c;
            }
            if (soulRing != null && combat != null)
                soulRing.fillAmount = combat.FocusProgress;
        }

        private void RefreshAbilityPills()
        {
            if (playerCtrl == null) return;
            if (dashBar != null)
            {
                float ready = playerCtrl.DashCooldownRemaining;
                float total = playerCtrl.dashCooldown;
                dashBar.fillAmount = total > 0f ? 1f - Mathf.Clamp01(ready / total) : 1f;
                dashBar.color = ready <= 0f
                    ? new Color(0.45f, 0.85f, 1f, 0.9f)
                    : new Color(0.3f, 0.45f, 0.6f, 0.65f);
            }
            if (jumpLight != null)
            {
                bool available = playerCtrl.AirJumpsRemaining > 0;
                jumpLight.color = available
                    ? new Color(0.9f, 0.95f, 0.5f, 0.95f)
                    : new Color(0.3f, 0.32f, 0.28f, 0.45f);
            }
        }

        private void RefreshInteractPrompt()
        {
            if (interactPromptRoot == null || combat == null) return;
            var nearby = combat.NearbyInteraction;
            bool show  = nearby != null;
            if (interactPromptRoot.activeSelf != show) interactPromptRoot.SetActive(show);
            if (show && interactPromptText != null)
                interactPromptText.text = nearby.Prompt;
        }

        // ══════════════════════════════════════════════════════════════════
        // ── Event callbacks ───────────────────────────────────────────────
        // ══════════════════════════════════════════════════════════════════
        private void OnDamaged(CavernHealth _) => AnimateMaskBounce(0.72f);
        private void OnHealed(CavernHealth _)  => AnimateMaskBounce(1.25f);
        private void OnSoulChanged(int c, int m) => RefreshSoul(c, m);

        private void AnimateMaskBounce(float scale)
        {
            int cur = health != null ? health.Current : 0;
            // Animar la máscara afectada (última llena al dañar, primera vacía al curar)
            int idx = Mathf.Clamp(cur, 0, maskScaleAnim.Count - 1);
            if (maskScaleAnim.Count > idx)
                maskScaleAnim[idx] = Vector3.one * scale;
        }

        private void ToggleControls()
        {
            controlsVisible = !controlsVisible;
            if (controlsPanel != null) controlsPanel.SetActive(controlsVisible);
        }

        // ══════════════════════════════════════════════════════════════════
        // ── Helpers para suprimir el HUD legacy ───────────────────────────
        // ══════════════════════════════════════════════════════════════════
        private static void HideOrClear(string path)
        {
            var go = GameObject.Find(path);
            if (go != null) go.SetActive(false);
        }

        private static void SetImageAlpha(string path, float alpha)
        {
            var go = GameObject.Find(path);
            if (go == null) return;
            var img = go.GetComponent<Image>();
            if (img == null) return;
            var c = img.color; c.a = alpha; img.color = c;
        }

        private static void HideText(string path)
        {
            var go = GameObject.Find(path);
            if (go == null) return;
            var t = go.GetComponent<TMP_Text>();
            if (t != null) { t.enabled = false; return; }
            var t2 = go.GetComponent<Text>();
            if (t2 != null) t2.enabled = false;
        }

        private static void RepositionLabel(string path,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 pos, Vector2 size, float fontSize,
            Color? color = null)
        {
            var go = GameObject.Find(path);
            if (go == null) return;
            var rect = go.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin      = anchorMin;
                rect.anchorMax      = anchorMax;
                rect.pivot          = pivot;
                rect.anchoredPosition = pos;
                rect.sizeDelta      = size;
            }
            var tmp = go.GetComponent<TMP_Text>();
            if (tmp != null)
            {
                tmp.fontSize = fontSize;
                if (color.HasValue) tmp.color = color.Value;
            }
        }

        // ══════════════════════════════════════════════════════════════════
        // ── Factories de UI ───────────────────────────────────────────────
        // ══════════════════════════════════════════════════════════════════
        private static Image MakeImage(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go   = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img  = go.AddComponent<Image>();
            img.raycastTarget = false;
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin       = anchorMin;
            rect.anchorMax       = anchorMax;
            rect.pivot           = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta       = sizeDelta;
            return img;
        }

        private static GameObject MakeLabel(Transform parent, string name, string text,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 offsetMin, Vector2 offsetMax,
            float fontSize, Color color)
        {
            var go   = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tmp  = go.AddComponent<TextMeshProUGUI>();
            tmp.text            = text;
            tmp.fontSize        = fontSize;
            tmp.color           = color;
            tmp.alignment       = TextAlignmentOptions.MidlineLeft;
            tmp.raycastTarget   = false;
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin      = anchorMin;
            rect.anchorMax      = anchorMax;
            rect.pivot          = pivot;
            rect.offsetMin      = offsetMin;
            rect.offsetMax      = offsetMax;
            return go;
        }

        // ══════════════════════════════════════════════════════════════════
        // ── Generación procedural de sprites ──────────────────────────────
        // ══════════════════════════════════════════════════════════════════
        private void BuildBlockedBanner(Transform root)
        {
            var bg = MakeImage(root, "BlockedBanner",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 88f), new Vector2(620f, 40f));
            bg.color = new Color(0.18f, 0.04f, 0.06f, 0.90f);
            blockedBannerRoot = bg.gameObject;
            blockedBannerText = MakeLabel(blockedBannerRoot.transform, "Text",
                "", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, 16f, new Color(1f, 0.78f, 0.45f)).GetComponent<TMP_Text>();
            blockedBannerRoot.SetActive(false);
        }

        private void BuildAbilityToast(Transform root)
        {
            var bg = MakeImage(root, "AbilityToast",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -96f), new Vector2(540f, 68f));
            bg.color = new Color(0.04f, 0.09f, 0.14f, 0.94f);
            abilityToastRoot = bg.gameObject;

            abilityToastTitle = MakeLabel(abilityToastRoot.transform, "Title",
                "HABILIDAD DESBLOQUEADA", new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, 17f, new Color(1f, 0.88f, 0.42f)).GetComponent<TMP_Text>();

            abilityToastDetail = MakeLabel(abilityToastRoot.transform, "Detail",
                "", new Vector2(0f, 0f), new Vector2(1f, 0.52f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, 13f, new Color(0.78f, 0.95f, 0.92f)).GetComponent<TMP_Text>();

            abilityToastRoot.SetActive(false);
        }

        private void BuildFadeOverlay(Transform root)
        {
            var go = new GameObject("ScreenFade");
            go.transform.SetParent(root, false);
            fadeOverlay = go.AddComponent<Image>();
            fadeOverlay.color = new Color(0f, 0f, 0f, 0f);
            fadeOverlay.raycastTarget = false;
            var r = fadeOverlay.rectTransform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        }

        private void RefreshBlockedBanner()
        {
            if (blockedBannerRoot == null) return;
            if (world == null) world = FindAnyObjectByType<CavernWorldManager>();
            string hint = world != null ? world.BlockedHint : null;
            bool show = !string.IsNullOrEmpty(hint);
            if (blockedBannerRoot.activeSelf != show) blockedBannerRoot.SetActive(show);
            if (show && blockedBannerText != null) blockedBannerText.text = hint;
        }

        private void RefreshAbilityToast()
        {
            if (abilityToastRoot == null) return;
            if (abilityToastRoot.activeSelf && Time.unscaledTime > abilityToastUntil)
                abilityToastRoot.SetActive(false);
        }

        private void OnAbilityUnlocked(CavernAbility ability)
        {
            if (abilityToastRoot == null) return;
            abilityToastTitle.text = "HABILIDAD DESBLOQUEADA  ·  " + CavernAbilitySystem.GetDisplayName(ability);
            abilityToastDetail.text = CavernAbilitySystem.GetControlHint(ability);
            abilityToastUntil = Time.unscaledTime + 4.2f;
            abilityToastRoot.SetActive(true);
        }

        public System.Collections.IEnumerator FadeScreen(float targetAlpha, float duration)
        {
            if (fadeOverlay == null) yield break;
            float start = fadeOverlay.color.a;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float a = Mathf.Lerp(start, targetAlpha, duration > 0f ? Mathf.Clamp01(t / duration) : 1f);
                fadeOverlay.color = new Color(0f, 0f, 0f, a);
                yield return null;
            }
            fadeOverlay.color = new Color(0f, 0f, 0f, targetAlpha);
        }

        private void BuildSprites()
        {
            maskFullSprite  = CreateMaskSprite(true);
            maskEmptySprite = CreateMaskSprite(false);
            circleSprite    = CreateCircleSprite();
            ringSprite      = CreateRingSprite();
        }

        /// <summary>Silueta estilo "casco de caballero" con dos puntos-ojos oscuros.</summary>
        private static Sprite CreateMaskSprite(bool filled)
        {
            const int W = 36, H = 44;
            var tex    = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color[W * H];
            for (int y = 0; y < H; y++)
            {
                float ny = (y + 0.5f) / H * 2f - 1f;        // [-1, 1]
                for (int x = 0; x < W; x++)
                {
                    float nx = (x + 0.5f) / W * 2f - 1f;    // [-1, 1]
                    // Cuerpo del casco: elipse principal
                    float body = nx * nx / (0.78f * 0.78f) + (ny + 0.05f) * (ny + 0.05f) / (0.90f * 0.90f);
                    // Cuernos/aletas laterales arriba
                    float hornL = (nx + 0.6f) * (nx + 0.6f) / (0.22f * 0.22f) + (ny - 0.75f) * (ny - 0.75f) / (0.3f * 0.3f);
                    float hornR = (nx - 0.6f) * (nx - 0.6f) / (0.22f * 0.22f) + (ny - 0.75f) * (ny - 0.75f) / (0.3f * 0.3f);
                    bool inShell = body < 1f || hornL < 1f || hornR < 1f;
                    // Ojos: dos óvalos oscuros
                    float eyeL  = (nx + 0.28f) * (nx + 0.28f) / (0.15f * 0.15f) + (ny - 0.15f) * (ny - 0.15f) / (0.18f * 0.18f);
                    float eyeR  = (nx - 0.28f) * (nx - 0.28f) / (0.15f * 0.15f) + (ny - 0.15f) * (ny - 0.15f) / (0.18f * 0.18f);
                    bool isEye  = (eyeL < 1f || eyeR < 1f) && body < 1f;
                    // Contorno interior (brillo en filled)
                    float rim   = nx * nx / (0.72f * 0.72f) + (ny + 0.05f) * (ny + 0.05f) / (0.84f * 0.84f);
                    bool isRim  = body < 1f && rim > 0.88f;

                    Color c = Color.clear;
                    if (inShell)
                    {
                        if (isEye)
                            c = new Color(0.05f, 0.06f, 0.08f, filled ? 0.95f : 0.6f);
                        else if (filled && isRim)
                            c = new Color(0.98f, 0.99f, 0.95f, 0.55f); // brillo de borde
                        else
                            c = filled
                                ? new Color(0.93f, 0.95f, 0.90f, 1.00f)   // llena: marfil
                                : new Color(0.20f, 0.22f, 0.26f, 0.72f);  // vacía: gris oscuro
                    }
                    pixels[y * W + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 36f);
        }

        /// <summary>Círculo suave con borde difuminado.</summary>
        private static Sprite CreateCircleSprite()
        {
            const int S = 64;
            var tex    = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color[S * S];
            for (int y = 0; y < S; y++)
            {
                float ny = (y + 0.5f) / S * 2f - 1f;
                for (int x = 0; x < S; x++)
                {
                    float nx = (x + 0.5f) / S * 2f - 1f;
                    float d  = Mathf.Sqrt(nx * nx + ny * ny);
                    float a  = Mathf.Clamp01((0.95f - d) * 8f);
                    pixels[y * S + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), (float)S);
        }

        /// <summary>Anillo delgado para el halo de Alma y el anillo de Focus.</summary>
        private static Sprite CreateRingSprite()
        {
            const int S   = 64;
            const float IR = 0.72f; // radio interior
            var tex    = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color[S * S];
            for (int y = 0; y < S; y++)
            {
                float ny = (y + 0.5f) / S * 2f - 1f;
                for (int x = 0; x < S; x++)
                {
                    float nx = (x + 0.5f) / S * 2f - 1f;
                    float d  = Mathf.Sqrt(nx * nx + ny * ny);
                    float a  = Mathf.Clamp01((0.98f - d) * 14f) * Mathf.Clamp01((d - IR) * 14f);
                    pixels[y * S + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), (float)S);
        }
    }
}
