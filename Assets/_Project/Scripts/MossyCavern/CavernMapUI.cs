using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

namespace MossyCavern
{
    public class CavernMapUI : MonoBehaviour
    {
        private CavernMapSystem mapSystem;
        private Canvas canvas;
        private RawImage minimapImage;
        private RectTransform minimapPlayerDot;
        private GameObject fullMapPanel;
        private readonly List<RawImage> fullMapZoneImages = new List<RawImage>();
        private readonly List<RectTransform> fullMapZoneRects = new List<RectTransform>();
        private RectTransform fullMapPlayerDot;
        private TMP_Text fullMapTitle;
        private readonly List<Texture2D> zoneTextures = new List<Texture2D>();
        private bool fullMapOpen;

        private static readonly Color UnexploredColor = new Color(0.05f, 0.07f, 0.09f, 0.72f);
        private static readonly Color ExploredColor = new Color(0.24f, 0.56f, 0.52f, 0.92f);

        private void Start()
        {
            mapSystem = FindAnyObjectByType<CavernMapSystem>();
            if (mapSystem == null) return;
            mapSystem.MapUpdated += RefreshTextures;
            BuildUI();
            RefreshTextures();
        }

        private void OnDestroy()
        {
            if (mapSystem != null) mapSystem.MapUpdated -= RefreshTextures;
            foreach (var tex in zoneTextures)
                if (tex != null) Destroy(tex);
        }

        private void BuildUI()
        {
            var canvasGo = new GameObject("CavernMapCanvas");
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasGo.AddComponent<GraphicRaycaster>();

            // Minimap container (top-right) — position clears Objective/Progress texts
            // Offset: (-16, -16) from top-right; size 200×100.
            // Progress text from Cavern HUD sits at y≈-52 centre-top; minimap is right-anchored so no overlap.
            var miniPanel = CreatePanel(canvasGo.transform, "MinimapPanel", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-16f, -16f), new Vector2(200f, 100f), new Color(0.03f, 0.05f, 0.07f, 0.82f));
            var miniImgGo = new GameObject("MinimapImage");
            miniImgGo.transform.SetParent(miniPanel.transform, false);
            minimapImage = miniImgGo.AddComponent<RawImage>();
            var miniRect = miniImgGo.GetComponent<RectTransform>();
            miniRect.anchorMin = Vector2.zero;
            miniRect.anchorMax = Vector2.one;
            miniRect.offsetMin = new Vector2(8, 8);
            miniRect.offsetMax = new Vector2(-8, -22);

            var labelGo = new GameObject("MinimapHint");
            labelGo.transform.SetParent(miniPanel.transform, false);
            var hintText = labelGo.AddComponent<TextMeshProUGUI>();
            hintText.text = "MAPA [TAB / M]";
            hintText.fontSize = 12f;
            hintText.alignment = TextAlignmentOptions.TopRight;
            hintText.color = new Color(0.75f, 0.88f, 0.84f, 0.85f);
            var hintRect = labelGo.GetComponent<RectTransform>();
            hintRect.anchorMin = new Vector2(0f, 1f);
            hintRect.anchorMax = new Vector2(1f, 1f);
            hintRect.pivot = new Vector2(1f, 1f);
            hintRect.anchoredPosition = new Vector2(-8f, -4f);
            hintRect.sizeDelta = new Vector2(0f, 18f);

            minimapPlayerDot = CreateDot(miniImgGo.transform, "PlayerDot", 8f, new Color(1f, 0.92f, 0.45f));

            // Full Map Overlay
            fullMapPanel = CreatePanel(canvasGo.transform, "FullMapOverlay", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1100f, 620f), new Color(0.04f, 0.06f, 0.08f, 0.92f));

            var titleGo = new GameObject("MapTitle");
            titleGo.transform.SetParent(fullMapPanel.transform, false);
            fullMapTitle = titleGo.AddComponent<TextMeshProUGUI>();
            fullMapTitle.text = "MAPA DE MOSSY CAVERN  —  [TAB / M para cerrar]";
            fullMapTitle.fontSize = 24f;
            fullMapTitle.alignment = TextAlignmentOptions.Center;
            fullMapTitle.color = new Color(0.88f, 0.95f, 0.92f);
            var titleRect = titleGo.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -16f);
            titleRect.sizeDelta = new Vector2(0f, 36f);

            zoneTextures.Clear();
            fullMapZoneImages.Clear();
            fullMapZoneRects.Clear();

            int count = mapSystem.Zones.Count;
            float spacing = 30f;
            float totalWidth = 980f;
            float zoneWidth = (totalWidth - spacing * Mathf.Max(0, count - 1)) / Mathf.Max(1, count);

            for (int i = 0; i < count; i++)
            {
                var z = mapSystem.Zones[i];
                var tex = new Texture2D(z.cols, z.rows, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                zoneTextures.Add(tex);

                var zGo = new GameObject("ZoneMap_" + i);
                zGo.transform.SetParent(fullMapPanel.transform, false);
                var img = zGo.AddComponent<RawImage>();
                img.texture = tex;
                var r = zGo.GetComponent<RectTransform>();
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                r.pivot = new Vector2(0.5f, 0.5f);
                float xPos = -totalWidth * 0.5f + zoneWidth * 0.5f + i * (zoneWidth + spacing);
                r.anchoredPosition = new Vector2(xPos, -10f);
                r.sizeDelta = new Vector2(zoneWidth, 360f);

                var zLabelGo = new GameObject("ZoneName_" + i);
                zLabelGo.transform.SetParent(zGo.transform, false);
                var zLabel = zLabelGo.AddComponent<TextMeshProUGUI>();
                zLabel.text = "0" + (i + 1) + " - " + z.zoneName.ToUpperInvariant();
                zLabel.fontSize = 13f;
                zLabel.alignment = TextAlignmentOptions.Center;
                zLabel.color = new Color(0.75f, 0.9f, 0.85f);
                var zr = zLabelGo.GetComponent<RectTransform>();
                zr.anchorMin = new Vector2(0f, 1f);
                zr.anchorMax = new Vector2(1f, 1f);
                zr.pivot = new Vector2(0.5f, 0f);
                zr.anchoredPosition = new Vector2(0f, 8f);
                zr.sizeDelta = new Vector2(0f, 26f);

                fullMapZoneImages.Add(img);
                fullMapZoneRects.Add(r);
            }

            fullMapPlayerDot = CreateDot(fullMapPanel.transform, "FullPlayerDot", 14f, new Color(1f, 0.92f, 0.45f));
            fullMapPanel.SetActive(false);
        }

        private void Update()
        {
            if (mapSystem == null || zoneTextures.Count == 0) return;
            var kb = Keyboard.current;
            if (kb != null && (kb.tabKey.wasPressedThisFrame || kb.mKey.wasPressedThisFrame))
            {
                fullMapOpen = !fullMapOpen;
                if (fullMapPanel != null) fullMapPanel.SetActive(fullMapOpen);
            }

            int idx = Mathf.Clamp(mapSystem.CurrentZoneIndex, 0, zoneTextures.Count - 1);
            if (minimapImage != null && idx < zoneTextures.Count)
            {
                minimapImage.texture = zoneTextures[idx];
                UpdateDot(minimapPlayerDot, minimapImage.rectTransform, mapSystem.Zones[idx], mapSystem.PlayerPosition);
            }

            if (fullMapOpen && idx < fullMapZoneRects.Count)
            {
                UpdateDot(fullMapPlayerDot, fullMapZoneRects[idx], mapSystem.Zones[idx], mapSystem.PlayerPosition);
            }
        }

        private void UpdateDot(RectTransform dot, RectTransform targetRect, CavernMapSystem.ZoneMapData zone, Vector2 worldPos)
        {
            if (dot == null || targetRect == null) return;
            float nx = Mathf.InverseLerp(zone.worldBounds.xMin, zone.worldBounds.xMax, worldPos.x);
            float ny = Mathf.InverseLerp(zone.worldBounds.yMin, zone.worldBounds.yMax, worldPos.y);
            dot.SetParent(targetRect, false);
            dot.anchorMin = dot.anchorMax = new Vector2(nx, ny);
            dot.anchoredPosition = Vector2.zero;
            float pulse = 0.85f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
            dot.localScale = Vector3.one * pulse;
        }

        private void RefreshTextures()
        {
            if (mapSystem == null || zoneTextures.Count == 0) return;
            for (int zIdx = 0; zIdx < mapSystem.Zones.Count && zIdx < zoneTextures.Count; zIdx++)
            {
                var z = mapSystem.Zones[zIdx];
                var tex = zoneTextures[zIdx];
                var pixels = new Color[z.cols * z.rows];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = z.discovered[i] ? z.biomeColor : UnexploredColor;
                tex.SetPixels(pixels);
                tex.Apply();
            }
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
            return go;
        }

        private static RectTransform CreateDot(Transform parent, string name, float size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(size, size);
            return rect;
        }
    }
}
