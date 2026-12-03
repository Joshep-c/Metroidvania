using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MossyCavern
{
    /// <summary>
    /// Canvas in-game del instrumento validado GUESS-18 (Keebler et al., 2020)
    /// para evaluar la experiencia de usuario en Mossy Cavern.
    /// Se abre automáticamente al completar el juego (ReachGoal) o manualmente con F9.
    /// Exporta las respuestas y métricas de sesión a CSV y JSON.
    /// </summary>
    public class CavernGuess18Survey : MonoBehaviour
    {
        private struct GuessItem
        {
            public int number;
            public string subscale;
            public string promptEs;
            public bool reverseScored;

            public GuessItem(int number, string subscale, string promptEs, bool reverseScored = false)
            {
                this.number = number;
                this.subscale = subscale;
                this.promptEs = promptEs;
                this.reverseScored = reverseScored;
            }
        }

        [Serializable]
        private class SurveyExportData
        {
            public string timestamp;
            public string evaluatorId;
            public bool gameCompleted;
            public float playTimeSeconds;
            public int respawnCount;
            public string currentZone;
            public int[] rawResponses;
            public float overallScore;
            public string[] subscaleNames;
            public float[] subscaleScores;
        }

        private static readonly string[] SubscaleOrder =
        {
            "Usabilidad / Jugabilidad",
            "Narrativa",
            "Inmersión / Absorción",
            "Diversión",
            "Libertad Creativa",
            "Estética de Audio",
            "Gratificación Personal",
            "Conectividad Social",
            "Estética Visual"
        };

        private static readonly GuessItem[] Items =
        {
            // 1. Usabilidad / Jugabilidad
            new GuessItem(1,  "Usabilidad / Jugabilidad", "Considero que los controles del juego son claros y directos."),
            new GuessItem(2,  "Usabilidad / Jugabilidad", "Considero que la interfaz del juego (HUD, mapa y menús) es fácil de navegar."),
            // 2. Narrativa
            new GuessItem(3,  "Narrativa",                "Me siento cautivado por la historia y ambientación del juego desde el principio."),
            new GuessItem(4,  "Narrativa",                "Disfruto la fantasía o historia que ofrece el mundo de Mossy Cavern."),
            // 3. Inmersión / Absorción
            new GuessItem(5,  "Inmersión / Absorción",    "Me siento desconectado del mundo exterior mientras juego."),
            new GuessItem(6,  "Inmersión / Absorción",    "No me importa revisar lo que ocurre en el mundo real mientras estoy jugando."),
            // 4. Diversión (ítem 8 invertido)
            new GuessItem(7,  "Diversión",                "Pienso que el juego es divertido."),
            new GuessItem(8,  "Diversión",                "Me siento aburrido mientras juego.  (Ítem inverso)", true),
            // 5. Libertad Creativa
            new GuessItem(9,  "Libertad Creativa",        "Siento que el juego me permite usar mi imaginación al explorar."),
            new GuessItem(10, "Libertad Creativa",        "Me siento creativo mientras juego (al combinar salto, dash, pogo y orbe)."),
            // 6. Estética de Audio
            new GuessItem(11, "Estética de Audio",        "Disfruto los efectos de sonido del juego."),
            new GuessItem(12, "Estética de Audio",        "Siento que el audio del juego (efectos y ambiente) mejora mi experiencia."),
            // 7. Gratificación Personal
            new GuessItem(13, "Gratificación Personal",   "Estoy muy concentrado en mi propio desempeño mientras juego."),
            new GuessItem(14, "Gratificación Personal",   "Quiero hacerlo lo mejor posible durante la partida."),
            // 8. Conectividad Social
            new GuessItem(15, "Conectividad Social",      "Considero que el juego facilita la interacción social entre jugadores."),
            new GuessItem(16, "Conectividad Social",      "Me gustaría jugar o compartir este juego con otros jugadores."),
            // 9. Estética Visual
            new GuessItem(17, "Estética Visual",          "Disfruto los gráficos del juego."),
            new GuessItem(18, "Estética Visual",          "Pienso que el juego es visualmente atractivo.")
        };

        private const int ItemsPerPage = 6;
        private const int TotalPages = 3;

        private CavernGameSession session;
        private Canvas surveyCanvas;
        private GameObject modalRoot;
        private GameObject surveyBody;
        private GameObject summaryBody;

        private TMP_Text pageLabel;
        private TMP_Text validationText;
        private TMP_InputField evaluatorInput;
        private Button prevButton;
        private Button nextButton;
        private Button submitButton;
        private TMP_Text summaryText;
        private TMP_Text savedPathText;

        private readonly GameObject[] rowRoots = new GameObject[ItemsPerPage];
        private readonly TMP_Text[] rowSubscaleLabels = new TMP_Text[ItemsPerPage];
        private readonly TMP_Text[] rowQuestionLabels = new TMP_Text[ItemsPerPage];
        private readonly Button[,] rowButtons = new Button[ItemsPerPage, 7];
        private readonly Image[,] rowButtonImages = new Image[ItemsPerPage, 7];

        private readonly int[] responses = new int[18];
        private int currentPage;
        private bool pendingAutoOpen;
        private float autoOpenAt;
        private float previousTimeScale = 1f;
        private bool previousCursorVisible;
        private CursorLockMode previousCursorLock;

        public bool IsOpen { get; private set; }

        private static readonly Color PanelBg       = new Color(0.05f, 0.08f, 0.12f, 0.96f);
        private static readonly Color CardBg        = new Color(0.09f, 0.13f, 0.19f, 0.95f);
        private static readonly Color AccentCyan    = new Color(0.28f, 0.84f, 0.78f, 1f);
        private static readonly Color BtnDefault    = new Color(0.14f, 0.19f, 0.27f, 1f);
        private static readonly Color BtnSelected   = new Color(0.18f, 0.62f, 0.58f, 1f);
        private static readonly Color TextPrimary   = new Color(0.93f, 0.96f, 0.98f, 1f);
        private static readonly Color TextMuted     = new Color(0.65f, 0.74f, 0.82f, 1f);
        private static readonly Color TextWarning   = new Color(1.00f, 0.56f, 0.36f, 1f);

        private void Awake()
        {
            session = GetComponent<CavernGameSession>();
            BuildCanvas();
            SetOpen(false);
        }

        private void Update()
        {
            if (pendingAutoOpen && !IsOpen && Time.unscaledTime >= autoOpenAt)
            {
                pendingAutoOpen = false;
                OpenSurvey();
            }

            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.f9Key.wasPressedThisFrame)
            {
                if (IsOpen) CloseSurvey();
                else OpenSurvey();
            }
            else if (IsOpen && kb.escapeKey.wasPressedThisFrame)
            {
                CloseSurvey();
            }
        }

        public void NotifyGameCompleted()
        {
            pendingAutoOpen = true;
            autoOpenAt = Time.unscaledTime + 1.5f;
        }

        public void OpenSurvey()
        {
            pendingAutoOpen = false;
            if (IsOpen) return;

            previousTimeScale = Time.timeScale;
            previousCursorVisible = Cursor.visible;
            previousCursorLock = Cursor.lockState;

            Time.timeScale = 0f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            surveyBody.SetActive(true);
            summaryBody.SetActive(false);
            validationText.text = "";
            RefreshPage(0);
            SetOpen(true);
        }

        public void CloseSurvey()
        {
            if (!IsOpen) return;
            SetOpen(false);
            Time.timeScale = previousTimeScale <= 0f ? 1f : previousTimeScale;
            Cursor.visible = previousCursorVisible;
            Cursor.lockState = previousCursorLock;
        }

        private void SetOpen(bool open)
        {
            IsOpen = open;
            if (modalRoot != null) modalRoot.SetActive(open);
        }

        // ── Construcción UI Programática ────────────────────────────────────
        private void BuildCanvas()
        {
            var go = new GameObject("CavernGuess18_Canvas");
            go.transform.SetParent(transform, false);
            surveyCanvas = go.AddComponent<Canvas>();
            surveyCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            surveyCanvas.sortingOrder = 100;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            // Fondo oscuro traslúcido
            modalRoot = new GameObject("SurveyOverlay", typeof(RectTransform), typeof(Image));
            modalRoot.transform.SetParent(go.transform, false);
            Stretch(modalRoot.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            modalRoot.GetComponent<Image>().color = new Color(0.01f, 0.02f, 0.04f, 0.80f);

            // Contenedor principal centrado
            var panel = new GameObject("SurveyPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(modalRoot.transform, false);
            var pr = panel.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(0.5f, 0.5f);
            pr.anchorMax = new Vector2(0.5f, 0.5f);
            pr.pivot = new Vector2(0.5f, 0.5f);
            pr.sizeDelta = new Vector2(1180f, 790f);
            panel.GetComponent<Image>().color = PanelBg;

            // Borde sutil superior
            var topBar = new GameObject("TopAccent", typeof(RectTransform), typeof(Image));
            topBar.transform.SetParent(panel.transform, false);
            var tbr = topBar.GetComponent<RectTransform>();
            tbr.anchorMin = new Vector2(0f, 1f);
            tbr.anchorMax = new Vector2(1f, 1f);
            tbr.pivot = new Vector2(0.5f, 1f);
            tbr.sizeDelta = new Vector2(0f, 5f);
            topBar.GetComponent<Image>().color = AccentCyan;

            // Cabecera
            var title = MakeTMP(panel.transform, "Title",
                "EVALUACIÓN DE EXPERIENCIA DE USUARIO · GUESS-18",
                26f, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Left);
            SetAnchored(title.rectTransform, 0f, 1f, 0f, 1f, new Vector2(36f, -22f), new Vector2(820f, 36f));

            var subtitle = MakeTMP(panel.transform, "Subtitle",
                "Escala Likert: 1 = Totalmente en desacuerdo   |   4 = Neutral   |   7 = Totalmente de acuerdo   (Keebler et al., 2020)",
                15f, FontStyles.Normal, TextMuted, TextAlignmentOptions.Left);
            SetAnchored(subtitle.rectTransform, 0f, 1f, 0f, 1f, new Vector2(36f, -56f), new Vector2(960f, 24f));

            // Botón cerrar (X)
            var closeBtn = MakeButton(panel.transform, "CloseBtn", "Cerrar (Esc)", 14f, new Color(0.28f, 0.14f, 0.16f, 1f), CloseSurvey);
            SetAnchored(closeBtn.GetComponent<RectTransform>(), 1f, 1f, 1f, 1f, new Vector2(-28f, -24f), new Vector2(130f, 36f));

            // Cuerpo del cuestionario
            surveyBody = new GameObject("SurveyBody", typeof(RectTransform));
            surveyBody.transform.SetParent(panel.transform, false);
            Stretch(surveyBody.GetComponent<RectTransform>(), 28f, 24f, 28f, 92f);

            BuildSurveyBody(surveyBody.transform);

            // Cuerpo de resumen final
            summaryBody = new GameObject("SummaryBody", typeof(RectTransform));
            summaryBody.transform.SetParent(panel.transform, false);
            Stretch(summaryBody.GetComponent<RectTransform>(), 36f, 32f, 36f, 96f);
            BuildSummaryBody(summaryBody.transform);
            summaryBody.SetActive(false);
        }

        private void BuildSurveyBody(Transform root)
        {
            // Barra superior: ID Evaluador + Página
            var idLabel = MakeTMP(root, "IdLabel", "Participante / Evaluador:", 15f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Left);
            SetAnchored(idLabel.rectTransform, 0f, 1f, 0f, 1f, new Vector2(8f, -8f), new Vector2(210f, 32f));

            evaluatorInput = MakeInputField(root, "EvaluatorInput", "Jugador_01");
            SetAnchored(evaluatorInput.GetComponent<RectTransform>(), 0f, 1f, 0f, 1f, new Vector2(220f, -6f), new Vector2(230f, 34f));

            pageLabel = MakeTMP(root, "PageLabel", "Página 1 / 3  ·  Ítems 1–6 de 18", 16f, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Right);
            SetAnchored(pageLabel.rectTransform, 1f, 1f, 1f, 1f, new Vector2(-8f, -8f), new Vector2(360f, 32f));

            // 6 filas de preguntas
            float startY = -56f;
            float rowH = 86f;
            float gap = 10f;

            for (int r = 0; r < ItemsPerPage; r++)
            {
                float y = startY - r * (rowH + gap);
                var row = new GameObject("Row_" + r, typeof(RectTransform), typeof(Image));
                row.transform.SetParent(root, false);
                var rr = row.GetComponent<RectTransform>();
                rr.anchorMin = new Vector2(0f, 1f);
                rr.anchorMax = new Vector2(1f, 1f);
                rr.pivot = new Vector2(0.5f, 1f);
                rr.anchoredPosition = new Vector2(0f, y);
                rr.sizeDelta = new Vector2(0f, rowH);
                row.GetComponent<Image>().color = CardBg;
                rowRoots[r] = row;

                var subLbl = MakeTMP(row.transform, "Subscale", "", 13f, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Left);
                SetAnchored(subLbl.rectTransform, 0f, 1f, 0f, 1f, new Vector2(16f, -8f), new Vector2(320f, 20f));
                rowSubscaleLabels[r] = subLbl;

                var qLbl = MakeTMP(row.transform, "Question", "", 16f, FontStyles.Normal, TextPrimary, TextAlignmentOptions.Left);
                qLbl.textWrappingMode = TextWrappingModes.Normal;
                SetAnchored(qLbl.rectTransform, 0f, 1f, 0f, 1f, new Vector2(16f, -30f), new Vector2(690f, 48f));
                rowQuestionLabels[r] = qLbl;

                // 7 botones Likert (1..7)
                int rowIndex = r;
                for (int score = 1; score <= 7; score++)
                {
                    int capturedScore = score;
                    float x = -16f - (7 - score) * 52f;
                    var btn = MakeButton(row.transform, "Likert_" + score, score.ToString(), 17f, BtnDefault,
                        () => OnSelectScore(rowIndex, capturedScore));
                    var br = btn.GetComponent<RectTransform>();
                    SetAnchored(br, 1f, 0.5f, 1f, 0.5f, new Vector2(x, 0f), new Vector2(44f, 44f));

                    rowButtons[r, score - 1] = btn;
                    rowButtonImages[r, score - 1] = btn.GetComponent<Image>();
                }
            }

            // Pie de navegación
            validationText = MakeTMP(root, "Validation", "", 15f, FontStyles.Bold, TextWarning, TextAlignmentOptions.Left);
            SetAnchored(validationText.rectTransform, 0f, 0f, 0f, 0f, new Vector2(8f, 12f), new Vector2(620f, 32f));

            prevButton = MakeButton(root, "PrevBtn", "< Anterior", 16f, BtnDefault, () => RefreshPage(currentPage - 1));
            SetAnchored(prevButton.GetComponent<RectTransform>(), 1f, 0f, 1f, 0f, new Vector2(-340f, 8f), new Vector2(150f, 42f));

            nextButton = MakeButton(root, "NextBtn", "Siguiente >", 16f, new Color(0.14f, 0.42f, 0.48f, 1f), () => RefreshPage(currentPage + 1));
            SetAnchored(nextButton.GetComponent<RectTransform>(), 1f, 0f, 1f, 0f, new Vector2(-176f, 8f), new Vector2(160f, 42f));

            submitButton = MakeButton(root, "SubmitBtn", "Enviar y Guardar", 16f, BtnSelected, OnSubmitSurvey);
            SetAnchored(submitButton.GetComponent<RectTransform>(), 1f, 0f, 1f, 0f, new Vector2(-8f, 8f), new Vector2(168f, 42f));
        }

        private void BuildSummaryBody(Transform root)
        {
            var header = MakeTMP(root, "DoneHeader", "¡Gracias! Resultados GUESS-18 registrados", 24f, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Left);
            SetAnchored(header.rectTransform, 0f, 1f, 0f, 1f, new Vector2(0f, -4f), new Vector2(800f, 36f));

            summaryText = MakeTMP(root, "SummaryText", "", 17f, FontStyles.Normal, TextPrimary, TextAlignmentOptions.TopLeft);
            summaryText.textWrappingMode = TextWrappingModes.Normal;
            SetAnchored(summaryText.rectTransform, 0f, 1f, 0f, 1f, new Vector2(0f, -52f), new Vector2(1100f, 490f));

            savedPathText = MakeTMP(root, "SavedPath", "", 14f, FontStyles.Italic, TextMuted, TextAlignmentOptions.TopLeft);
            savedPathText.textWrappingMode = TextWrappingModes.Normal;
            SetAnchored(savedPathText.rectTransform, 0f, 0f, 0f, 0f, new Vector2(0f, 64f), new Vector2(1100f, 52f));

            var closeBtn = MakeButton(root, "DoneCloseBtn", "Volver al Juego", 16f, BtnSelected, CloseSurvey);
            SetAnchored(closeBtn.GetComponent<RectTransform>(), 1f, 0f, 1f, 0f, new Vector2(0f, 8f), new Vector2(200f, 44f));
        }

        private void RefreshPage(int pageIndex)
        {
            currentPage = Mathf.Clamp(pageIndex, 0, TotalPages - 1);
            int startItem = currentPage * ItemsPerPage;
            int endItem = Mathf.Min(Items.Length, startItem + ItemsPerPage);

            pageLabel.text = $"Página {currentPage + 1} / {TotalPages}  ·  Ítems {startItem + 1}–{endItem} de {Items.Length}";

            for (int r = 0; r < ItemsPerPage; r++)
            {
                int idx = startItem + r;
                bool active = idx < Items.Length;
                rowRoots[r].SetActive(active);
                if (!active) continue;

                var item = Items[idx];
                rowSubscaleLabels[r].text = item.subscale.ToUpperInvariant();
                rowQuestionLabels[r].text = $"{item.number}. {item.promptEs}";

                int currentVal = responses[idx];
                for (int s = 1; s <= 7; s++)
                {
                    rowButtonImages[r, s - 1].color = (currentVal == s) ? BtnSelected : BtnDefault;
                }
            }

            prevButton.interactable = currentPage > 0;
            nextButton.gameObject.SetActive(currentPage < TotalPages - 1);
            submitButton.gameObject.SetActive(currentPage == TotalPages - 1);
        }

        private void OnSelectScore(int rowIndex, int score)
        {
            int idx = currentPage * ItemsPerPage + rowIndex;
            if (idx < 0 || idx >= Items.Length) return;

            responses[idx] = score;
            validationText.text = "";
            for (int s = 1; s <= 7; s++)
            {
                rowButtonImages[rowIndex, s - 1].color = (s == score) ? BtnSelected : BtnDefault;
            }
        }

        private void OnSubmitSurvey()
        {
            int firstMissing = -1;
            int missingCount = 0;
            for (int i = 0; i < responses.Length; i++)
            {
                if (responses[i] < 1 || responses[i] > 7)
                {
                    missingCount++;
                    if (firstMissing < 0) firstMissing = i;
                }
            }

            if (missingCount > 0)
            {
                int targetPage = firstMissing / ItemsPerPage;
                RefreshPage(targetPage);
                validationText.text = $"Faltan {missingCount} pregunta(s) por responder (revisa el ítem {firstMissing + 1}).";
                return;
            }

            // Calcular puntuaciones por subescala (ítem 8 invertido: 8 - valor)
            float[] subScores = new float[SubscaleOrder.Length];
            float totalSum = 0f;

            for (int s = 0; s < SubscaleOrder.Length; s++)
            {
                int i1 = s * 2;
                int i2 = s * 2 + 1;
                float v1 = Items[i1].reverseScored ? (8 - responses[i1]) : responses[i1];
                float v2 = Items[i2].reverseScored ? (8 - responses[i2]) : responses[i2];
                subScores[s] = (v1 + v2) * 0.5f;
                totalSum += subScores[s];
            }
            float overall = totalSum / SubscaleOrder.Length;

            string evalId = string.IsNullOrWhiteSpace(evaluatorInput.text) ? "Anonimo" : evaluatorInput.text.Trim();
            bool completed = session != null && session.Completed;
            float elapsed = session != null ? session.RunElapsedSeconds : Time.time;
            int respawns = session != null ? session.RespawnCount : 0;
            string zone = (session != null && session.world != null && !string.IsNullOrEmpty(session.world.ActiveSceneName))
                ? session.world.ActiveSceneName
                : "MossyCavernCore";

            var export = new SurveyExportData
            {
                timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                evaluatorId = evalId,
                gameCompleted = completed,
                playTimeSeconds = Mathf.Round(elapsed * 10f) / 10f,
                respawnCount = respawns,
                currentZone = zone,
                rawResponses = (int[])responses.Clone(),
                overallScore = Mathf.Round(overall * 100f) / 100f,
                subscaleNames = SubscaleOrder,
                subscaleScores = subScores
            };

            string savedInfo = SaveResults(export);

            var sb = new StringBuilder();
            sb.AppendLine($"<b>Evaluador:</b> {evalId}   |   <b>Estado:</b> {(completed ? "Juego Completado" : "En progreso")}   |   <b>Tiempo:</b> {elapsed:0.0} s   |   <b>Respawns:</b> {respawns}");
            sb.AppendLine($"<b>Puntuación Global GUESS-18:</b>  <color=#47D6C7><b>{overall:0.00} / 7.00</b></color>\n");
            sb.AppendLine("<b>Desglose por subescala (promedio de 2 ítems):</b>");
            for (int s = 0; s < SubscaleOrder.Length; s++)
            {
                sb.AppendLine($"  • {SubscaleOrder[s],-26}  <b>{subScores[s]:0.00} / 7.00</b>");
            }

            summaryText.text = sb.ToString();
            savedPathText.text = savedInfo;

            surveyBody.SetActive(false);
            summaryBody.SetActive(true);
        }

        private static string SaveResults(SurveyExportData data)
        {
            var paths = new List<string>();

            // 1) Carpeta junto al ejecutable (o raíz del proyecto en Editor)
            string appDir = Path.GetDirectoryName(Application.dataPath);
            if (!string.IsNullOrEmpty(appDir))
                paths.Add(Path.Combine(appDir, "Evaluacion_GUESS18"));

            // 2) Respaldo en persistentDataPath
            paths.Add(Path.Combine(Application.persistentDataPath, "Evaluacion_GUESS18"));

            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string safeId = SanitizeFileName(data.evaluatorId);
            string jsonContent = JsonUtility.ToJson(data, true);
            string csvLine = BuildCsvLine(data);

            var written = new List<string>();
            foreach (string dir in paths)
            {
                try
                {
                    Directory.CreateDirectory(dir);
                    string jsonPath = Path.Combine(dir, $"GUESS18_{safeId}_{stamp}.json");
                    File.WriteAllText(jsonPath, jsonContent, Encoding.UTF8);

                    string csvPath = Path.Combine(dir, "GUESS18_MossyCavern_Resultados.csv");
                    if (!File.Exists(csvPath))
                    {
                        File.WriteAllText(csvPath, BuildCsvHeader() + Environment.NewLine, Encoding.UTF8);
                    }
                    File.AppendAllText(csvPath, csvLine + Environment.NewLine, Encoding.UTF8);
                    written.Add(dir);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[GUESS-18] No se pudo guardar en {dir}: {ex.Message}");
                }
            }

            return written.Count > 0
                ? "Archivos CSV y JSON guardados en: " + string.Join("  |  ", written)
                : "No se pudo escribir en disco (revisa permisos de escritura).";
        }

        private static string BuildCsvHeader()
        {
            var cols = new List<string>
            {
                "Timestamp", "Evaluador", "Completado", "TiempoSeg", "Respawns", "Zona", "Global_GUESS18"
            };
            for (int i = 1; i <= 18; i++) cols.Add($"Item_{i}");
            foreach (var sub in SubscaleOrder) cols.Add($"Sub_{sub}");
            return string.Join(",", cols);
        }

        private static string BuildCsvLine(SurveyExportData d)
        {
            var cols = new List<string>
            {
                CsvEscape(d.timestamp),
                CsvEscape(d.evaluatorId),
                d.gameCompleted ? "SI" : "NO",
                d.playTimeSeconds.ToString("0.0", CultureInfo.InvariantCulture),
                d.respawnCount.ToString(CultureInfo.InvariantCulture),
                CsvEscape(d.currentZone),
                d.overallScore.ToString("0.00", CultureInfo.InvariantCulture)
            };
            foreach (int r in d.rawResponses) cols.Add(r.ToString(CultureInfo.InvariantCulture));
            foreach (float s in d.subscaleScores) cols.Add(s.ToString("0.00", CultureInfo.InvariantCulture));
            return string.Join(",", cols);
        }

        private static string CsvEscape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.Contains(",") || s.Contains("\"") || s.Contains("\n"))
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        private static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return string.IsNullOrWhiteSpace(name) ? "Anonimo" : name;
        }

        // ── Helpers UI ─────────────────────────────────────────────────────
        private static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static void SetAnchored(RectTransform rt, float minX, float minY, float pivX, float pivY, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(minX, minY);
            rt.pivot = new Vector2(pivX, pivY);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static TMP_Text MakeTMP(Transform parent, string name, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button MakeButton(Transform parent, string name, string label, float fontSize, Color bgColor, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = bgColor;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            var txt = MakeTMP(go.transform, "Label", label, fontSize, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center);
            Stretch(txt.rectTransform, 4f, 2f, 4f, 2f);
            return btn;
        }

        private static TMP_InputField MakeInputField(Transform parent, string name, string placeholder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = CardBg;

            var textArea = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            textArea.transform.SetParent(go.transform, false);
            Stretch(textArea.GetComponent<RectTransform>(), 8f, 4f, 8f, 4f);

            var ph = MakeTMP(textArea.transform, "Placeholder", placeholder, 15f, FontStyles.Italic, TextMuted, TextAlignmentOptions.Left);
            Stretch(ph.rectTransform, 0f, 0f, 0f, 0f);

            var txt = MakeTMP(textArea.transform, "Text", "", 15f, FontStyles.Normal, TextPrimary, TextAlignmentOptions.Left);
            Stretch(txt.rectTransform, 0f, 0f, 0f, 0f);
            txt.raycastTarget = true;

            var input = go.GetComponent<TMP_InputField>();
            input.textViewport = textArea.GetComponent<RectTransform>();
            input.textComponent = txt;
            input.placeholder = ph;
            input.text = placeholder;
            return input;
        }
    }
}
