using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace StudioKarya.ARVR
{
    /// <summary>
    /// Membangun dan mengendalikan antarmuka UI/UX bergaya Warm Architectural Studio
    /// (Slate Charcoal + Paper Cream + Terracotta Amber) dengan Rail Objek Kiri,
    /// Kartu Langkah Interaktif di Kanan, Pill Telemetri di Kiri Atas, dan Dock Alat di Bawah.
    /// </summary>
    public class BenchCraftHUDController : MonoBehaviour
    {
        private static Sprite roundedCardSprite;
        private static Sprite pillSprite;

        private Canvas hudCanvas;
        private TextMeshProUGUI txtModeBadge;
        private TextMeshProUGUI txtTrackingStatus;
        private TextMeshProUGUI txtHandTelemetry;
        private UnityEngine.UI.Image dotTracking;

        // Left Object Rail
        private readonly List<UnityEngine.UI.Button> objectButtons = new List<UnityEngine.UI.Button>();
        private readonly List<UnityEngine.UI.Image> objectIndicators = new List<UnityEngine.UI.Image>();

        // Right Interactive Instruction Deck
        private GameObject deckBody;
        private TextMeshProUGUI txtObjCategory;
        private TextMeshProUGUI txtObjTitle;
        private TextMeshProUGUI txtStepCounter;
        private TextMeshProUGUI txtFocusPart;
        private TextMeshProUGUI txtStepHeadline;
        private TextMeshProUGUI txtStepInstruction;
        private TextMeshProUGUI txtToggleDeckLabel;
        private bool isDeckCollapsed = false;

        // Bottom Dock
        private UnityEngine.UI.Button btnToolOrbit;
        private UnityEngine.UI.Button btnToolScale;
        private UnityEngine.UI.Button btnToolExplode;
        private Slider sliderExplode;
        private TextMeshProUGUI txtExplodePct;
        private TextMeshProUGUI txtBtnVR;
        private TextMeshProUGUI txtBtnStereo;
        private TextMeshProUGUI txtBtnAuto;
        private TextMeshProUGUI txtBtnSticky;

        private InstantTargetManager manager;
        private ObjectManipulationController manipulator;
        private HandGestureTracker handTracker;

        private readonly Color colSlateDark = new Color(0.09f, 0.10f, 0.12f, 0.90f);
        private readonly Color colSlateCard = new Color(0.14f, 0.16f, 0.19f, 0.92f);
        private readonly Color colPaperCream = new Color(0.96f, 0.94f, 0.90f, 0.97f);
        private readonly Color colInkDark = new Color(0.11f, 0.13f, 0.16f, 1f);
        private readonly Color colAmber = new Color(0.91f, 0.48f, 0.14f, 1f);
        private readonly Color colEmerald = new Color(0.17f, 0.71f, 0.45f, 1f);
        private readonly Color colMutedText = new Color(0.68f, 0.70f, 0.74f, 1f);

        private void Awake()
        {
            EnsureSprites();
            EnsureEventSystem();
            manager = GetComponent<InstantTargetManager>() ?? gameObject.AddComponent<InstantTargetManager>();
            manipulator = GetComponent<ObjectManipulationController>() ?? gameObject.AddComponent<ObjectManipulationController>();
            handTracker = GetComponent<HandGestureTracker>() ?? gameObject.AddComponent<HandGestureTracker>();

            BuildHUDHierarchy();
        }

        private void Start()
        {
            manager.OnStateRefreshed += RefreshHUD;
            manipulator.OnExplodeChanged += HandleExplodeSynced;
            handTracker.OnPeaceStepTriggered += () => manager.NextStep();
            handTracker.OnFistHoldTriggered += () => manager.ResetAll();

            RefreshHUD();
        }

        private void OnDestroy()
        {
            if (manager != null) manager.OnStateRefreshed -= RefreshHUD;
            if (manipulator != null) manipulator.OnExplodeChanged -= HandleExplodeSynced;
        }

        private void Update()
        {
            UpdateLiveTelemetryText();
        }

        private static void EnsureSprites()
        {
            if (roundedCardSprite == null) roundedCardSprite = CreateRoundedSprite(64, 64, 14);
            if (pillSprite == null) pillSprite = CreateRoundedSprite(64, 64, 30);
        }

        private static Sprite CreateRoundedSprite(int w, int h, int radius)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Max(0, Mathf.Max(radius - x, x - (w - 1 - radius)));
                    int dy = Mathf.Max(0, Mathf.Max(radius - y, y - (h - 1 - radius)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }

        private void BuildHUDHierarchy()
        {
            GameObject existing = GameObject.Find("StudioKarya_HUDCanvas");
            if (existing != null) DestroyImmediate(existing);

            GameObject canvasGO = new GameObject("StudioKarya_HUDCanvas");
            hudCanvas = canvasGO.AddComponent<Canvas>();
            hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hudCanvas.sortingOrder = 20;

            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();

            // 0. Blueprint Hand Tracking Overlay (paling belakang di Canvas agar tidak menutupi tombol)
            GameObject handGO = new GameObject("HandBlueprintOverlay", typeof(RectTransform), typeof(HandTelemetryOverlay));
            handGO.transform.SetParent(canvasGO.transform, false);
            RectTransform hr = handGO.GetComponent<RectTransform>();
            hr.anchorMin = Vector2.zero;
            hr.anchorMax = Vector2.one;
            hr.offsetMin = Vector2.zero;
            hr.offsetMax = Vector2.zero;
            HandTelemetryOverlay overlay = handGO.GetComponent<HandTelemetryOverlay>();
            overlay.raycastTarget = false;
            handTracker.telemetryOverlay = overlay;

            BuildTopLeftTelemetryPill(canvasGO.transform);
            BuildLeftObjectRail(canvasGO.transform);
            BuildRightInstructionDeck(canvasGO.transform);
            BuildBottomActionDock(canvasGO.transform);
        }

        private void BuildTopLeftTelemetryPill(Transform root)
        {
            GameObject pill = CreateCard("TopTelemetryPill", root, roundedCardSprite, colSlateDark,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(720f, 92f));

            // Badge Mode di kiri
            GameObject badgeGO = CreateCard("ModeBadge", pill.transform, pillSprite, colAmber,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(170f, 52f));
            txtModeBadge = CreateLabel(badgeGO.transform, "TxtMode", "AR LAB", 20, FontStyles.Bold, colInkDark, TextAlignmentOptions.Center);

            // Dot status
            GameObject dotGO = CreateCard("StatusDot", pill.transform, pillSprite, colEmerald,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(204f, 14f), new Vector2(14f, 14f));
            dotTracking = dotGO.GetComponent<UnityEngine.UI.Image>();

            // Teks telemetri
            GameObject trackGO = new GameObject("TxtTracking", typeof(RectTransform), typeof(TextMeshProUGUI));
            trackGO.transform.SetParent(pill.transform, false);
            RectTransform tr = trackGO.GetComponent<RectTransform>();
            tr.anchorMin = new Vector2(0f, 0.5f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.offsetMin = new Vector2(228f, 2f);
            tr.offsetMax = new Vector2(-18f, -10f);
            txtTrackingStatus = trackGO.GetComponent<TextMeshProUGUI>();
            txtTrackingStatus.fontSize = 20;
            txtTrackingStatus.fontStyle = FontStyles.Bold;
            txtTrackingStatus.color = colPaperCream;
            txtTrackingStatus.alignment = TextAlignmentOptions.Left;

            GameObject handTxtGO = new GameObject("TxtHandTelemetry", typeof(RectTransform), typeof(TextMeshProUGUI));
            handTxtGO.transform.SetParent(pill.transform, false);
            RectTransform htr = handTxtGO.GetComponent<RectTransform>();
            htr.anchorMin = new Vector2(0f, 0f);
            htr.anchorMax = new Vector2(1f, 0.5f);
            htr.offsetMin = new Vector2(204f, 10f);
            htr.offsetMax = new Vector2(-18f, -2f);
            txtHandTelemetry = handTxtGO.GetComponent<TextMeshProUGUI>();
            txtHandTelemetry.fontSize = 17;
            txtHandTelemetry.color = colMutedText;
            txtHandTelemetry.alignment = TextAlignmentOptions.Left;
        }

        private void BuildLeftObjectRail(Transform root)
        {
            GameObject rail = CreateCard("LeftObjectRail", root, roundedCardSprite, colSlateDark,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, -10f), new Vector2(250f, 470f));

            VerticalLayoutGroup vlg = rail.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 16, 16);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = true;

            objectButtons.Clear();
            objectIndicators.Clear();

            for (int i = 0; i < ObjectCatalogData.Items.Count; i++)
            {
                int idx = i;
                ObjectSpec spec = ObjectCatalogData.Items[i];
                GameObject row = CreateCard("ObjBtn_" + spec.shortCode, rail.transform, roundedCardSprite, colSlateCard,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

                UnityEngine.UI.Button btn = row.AddComponent<UnityEngine.UI.Button>();
                btn.onClick.AddListener(() => manager.SelectObject(idx, keepSticky: true));
                objectButtons.Add(btn);

                // Strip indikator aksen di kiri item
                GameObject strip = CreateCard("AccentStrip", row.transform, pillSprite, spec.accentColor,
                    new Vector2(0f, 0.15f), new Vector2(0f, 0.85f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(8f, 0f));
                objectIndicators.Add(strip.GetComponent<UnityEngine.UI.Image>());

                TextMeshProUGUI lbl = CreateLabel(row.transform, "Label", spec.shortCode + "  " + spec.shortLabel, 20, FontStyles.Bold, colPaperCream, TextAlignmentOptions.Left);
                RectTransform lr = lbl.GetComponent<RectTransform>();
                lr.offsetMin = new Vector2(28f, 4f);
                lr.offsetMax = new Vector2(-10f, -4f);
            }
        }

        private void BuildRightInstructionDeck(Transform root)
        {
            // Kartu kertas krem editorial di kanan layar (kontras dengan tema gelap Kelompok4_ARVR!)
            GameObject deck = CreateCard("RightInstructionDeck", root, roundedCardSprite, colPaperCream,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(460f, 520f));

            // Header bar gelap di puncak kartu
            GameObject hdr = CreateCard("DeckHeader", deck.transform, roundedCardSprite, colInkDark,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(0f, 96f));

            txtObjCategory = CreateLabel(hdr.transform, "TxtCategory", "KATEGORI", 15, FontStyles.Bold, colAmber, TextAlignmentOptions.TopLeft);
            RectTransform cr = txtObjCategory.GetComponent<RectTransform>();
            cr.offsetMin = new Vector2(20f, 46f);
            cr.offsetMax = new Vector2(-96f, -14f);

            txtObjTitle = CreateLabel(hdr.transform, "TxtTitle", "Judul Objek", 23, FontStyles.Bold, colPaperCream, TextAlignmentOptions.BottomLeft);
            RectTransform tr = txtObjTitle.GetComponent<RectTransform>();
            tr.offsetMin = new Vector2(20f, 14f);
            tr.offsetMax = new Vector2(-96f, -38f);

            // Tombol ciutkan/bentangkan kartu
            GameObject togGO = CreateCard("BtnToggleDeck", hdr.transform, pillSprite, new Color(0.24f, 0.27f, 0.31f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(72f, 42f));
            togGO.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() =>
            {
                isDeckCollapsed = !isDeckCollapsed;
                if (deckBody != null) deckBody.SetActive(!isDeckCollapsed);
                RectTransform dr = deck.GetComponent<RectTransform>();
                dr.sizeDelta = isDeckCollapsed ? new Vector2(460f, 96f) : new Vector2(460f, 520f);
                if (txtToggleDeckLabel != null) txtToggleDeckLabel.text = isDeckCollapsed ? "BUKA" : "TUTUP";
            });
            txtToggleDeckLabel = CreateLabel(togGO.transform, "TxtToggle", "TUTUP", 14, FontStyles.Bold, colPaperCream, TextAlignmentOptions.Center);

            // Isi kartu langkah interaktif
            deckBody = new GameObject("DeckBody", typeof(RectTransform));
            deckBody.transform.SetParent(deck.transform, false);
            RectTransform br = deckBody.GetComponent<RectTransform>();
            br.anchorMin = Vector2.zero;
            br.anchorMax = Vector2.one;
            br.offsetMin = new Vector2(20f, 18f);
            br.offsetMax = new Vector2(-20f, -108f);

            // Baris step counter & fokus komponen
            txtStepCounter = CreateLabel(deckBody.transform, "TxtStepCounter", "LANGKAH 1 / 3", 16, FontStyles.Bold, colAmber, TextAlignmentOptions.TopLeft);
            txtStepCounter.GetComponent<RectTransform>().offsetMin = new Vector2(0f, 340f);

            GameObject focusPill = CreateCard("FocusPartPill", deckBody.transform, pillSprite, new Color(0.89f, 0.85f, 0.78f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(0f, 44f));
            txtFocusPart = CreateLabel(focusPill.transform, "TxtFocusPart", "Fokus Komponen", 17, FontStyles.Bold, colInkDark, TextAlignmentOptions.Left);
            txtFocusPart.GetComponent<RectTransform>().offsetMin = new Vector2(16f, 4f);
            txtFocusPart.GetComponent<RectTransform>().offsetMax = new Vector2(-16f, -4f);

            txtStepHeadline = CreateLabel(deckBody.transform, "TxtHeadline", "Judul Langkah", 23, FontStyles.Bold, colInkDark, TextAlignmentOptions.TopLeft);
            RectTransform hlr = txtStepHeadline.GetComponent<RectTransform>();
            hlr.offsetMin = new Vector2(0f, 200f);
            hlr.offsetMax = new Vector2(0f, -96f);

            txtStepInstruction = CreateLabel(deckBody.transform, "TxtBody", "Instruksi detail.", 19, FontStyles.Normal, new Color(0.22f, 0.24f, 0.28f), TextAlignmentOptions.TopLeft);
            RectTransform bodyR = txtStepInstruction.GetComponent<RectTransform>();
            bodyR.offsetMin = new Vector2(0f, 68f);
            bodyR.offsetMax = new Vector2(0f, -162f);

            // Tombol navigasi langkah < Sebelumnya | Berikutnya >
            GameObject prevGO = CreateCard("BtnPrevStep", deckBody.transform, pillSprite, new Color(0.86f, 0.83f, 0.77f),
                new Vector2(0f, 0f), new Vector2(0.48f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(0f, 54f));
            prevGO.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() => manager.PrevStep());
            CreateLabel(prevGO.transform, "TxtPrev", "<  SEBELUMNYA", 17, FontStyles.Bold, colInkDark, TextAlignmentOptions.Center);

            GameObject nextGO = CreateCard("BtnNextStep", deckBody.transform, pillSprite, colAmber,
                new Vector2(0.52f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 54f));
            nextGO.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() => manager.NextStep());
            CreateLabel(nextGO.transform, "TxtNext", "BERIKUTNYA  >", 17, FontStyles.Bold, colInkDark, TextAlignmentOptions.Center);
        }

        private void BuildBottomActionDock(Transform root)
        {
            GameObject dock = CreateCard("BottomActionDock", root, roundedCardSprite, colSlateDark,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(1380f, 108f));

            // Baris Atas Dock: Tool Mode + Slider Bedah 3D + Aksi VR/Stereo/Reset
            HorizontalLayoutGroup hlg = dock.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(18, 18, 16, 16);
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            btnToolOrbit = CreateDockButton(dock.transform, "BtnToolOrbit", "ORBIT", 115f, colAmber, colInkDark, () => SetTool(ManipulationToolMode.Orbit));
            btnToolScale = CreateDockButton(dock.transform, "BtnToolScale", "SKALA", 115f, colSlateCard, colPaperCream, () => SetTool(ManipulationToolMode.Scale));
            btnToolExplode = CreateDockButton(dock.transform, "BtnToolExplode", "BEDAH 3D", 145f, colSlateCard, colPaperCream, () => SetTool(ManipulationToolMode.Explode));

            // Slider interaktif Bedah 3D
            GameObject sliderPanel = CreateCard("ExplodeSliderBox", dock.transform, pillSprite, colSlateCard,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            LayoutElement leSlider = sliderPanel.AddComponent<LayoutElement>();
            leSlider.preferredWidth = 280f;

            txtExplodePct = CreateLabel(sliderPanel.transform, "TxtExplodePct", "BEDAH: 0%", 15, FontStyles.Bold, colAmber, TextAlignmentOptions.TopLeft);
            txtExplodePct.GetComponent<RectTransform>().offsetMin = new Vector2(18f, 36f);

            GameObject slGO = new GameObject("SliderExplode", typeof(RectTransform), typeof(Slider));
            slGO.transform.SetParent(sliderPanel.transform, false);
            RectTransform slr = slGO.GetComponent<RectTransform>();
            slr.anchorMin = new Vector2(0f, 0f);
            slr.anchorMax = new Vector2(1f, 0.5f);
            slr.offsetMin = new Vector2(18f, 10f);
            slr.offsetMax = new Vector2(-18f, -4f);

            GameObject bgTrack = CreateCard("TrackBG", slGO.transform, pillSprite, new Color(0.28f, 0.30f, 0.35f),
                new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            GameObject fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(slGO.transform, false);
            RectTransform far = fillArea.GetComponent<RectTransform>();
            far.anchorMin = new Vector2(0f, 0.3f); far.anchorMax = new Vector2(1f, 0.7f);
            far.offsetMin = Vector2.zero; far.offsetMax = Vector2.zero;

            GameObject fill = CreateCard("Fill", fillArea.transform, pillSprite, colAmber, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            GameObject handleArea = new GameObject("HandleArea", typeof(RectTransform));
            handleArea.transform.SetParent(slGO.transform, false);
            RectTransform har = handleArea.GetComponent<RectTransform>();
            har.anchorMin = Vector2.zero; har.anchorMax = Vector2.one; har.offsetMin = Vector2.zero; har.offsetMax = Vector2.zero;
            GameObject handle = CreateCard("Handle", handleArea.transform, pillSprite, colPaperCream, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 24f));

            sliderExplode = slGO.GetComponent<Slider>();
            sliderExplode.minValue = 0f;
            sliderExplode.maxValue = 1f;
            sliderExplode.fillRect = fill.GetComponent<RectTransform>();
            sliderExplode.handleRect = handle.GetComponent<RectTransform>();
            sliderExplode.targetGraphic = handle.GetComponent<UnityEngine.UI.Image>();
            sliderExplode.onValueChanged.AddListener(v =>
            {
                manipulator.SetExplodeProgress(v, notify: false);
                if (txtExplodePct != null) txtExplodePct.text = $"BEDAH: {Mathf.RoundToInt(v * 100f)}%";
            });

            // Tombol Mode & Aksi
            var bVR = CreateDockButton(dock.transform, "BtnVRStudio", "MODE VR STUDIO", 200f, colEmerald, colInkDark, () => manager.ToggleVRMode());
            txtBtnVR = bVR.GetComponentInChildren<TextMeshProUGUI>();

            var bStereo = CreateDockButton(dock.transform, "BtnStereoVR", "VR 2-LENSA", 150f, colSlateCard, colPaperCream, () => manager.ToggleStereoVR());
            txtBtnStereo = bStereo.GetComponentInChildren<TextMeshProUGUI>();

            var bAuto = CreateDockButton(dock.transform, "BtnAutoSpin", "PUTAR", 110f, colSlateCard, colPaperCream, () =>
            {
                manipulator.autoTurntable = !manipulator.autoTurntable;
                RefreshHUD();
            });
            txtBtnAuto = bAuto.GetComponentInChildren<TextMeshProUGUI>();

            var bSticky = CreateDockButton(dock.transform, "BtnSticky", "KUNCI AR", 125f, colSlateCard, colPaperCream, () => manager.ToggleStickyOrRescan());
            txtBtnSticky = bSticky.GetComponentInChildren<TextMeshProUGUI>();

            CreateDockButton(dock.transform, "BtnReset", "RESET", 105f, new Color(0.55f, 0.22f, 0.22f), colPaperCream, () => manager.ResetAll());
        }

        private void SetTool(ManipulationToolMode mode)
        {
            manipulator.toolMode = mode;
            if (mode == ManipulationToolMode.Explode && manipulator.explodeProgress < 0.05f)
            {
                manipulator.SetExplodeProgress(0.85f);
            }
            RefreshHUD();
        }

        private void HandleExplodeSynced(float val)
        {
            if (sliderExplode != null && Mathf.Abs(sliderExplode.value - val) > 0.01f)
            {
                sliderExplode.SetValueWithoutNotify(val);
            }
            if (txtExplodePct != null)
            {
                txtExplodePct.text = $"BEDAH: {Mathf.RoundToInt(val * 100f)}%";
            }
        }

        private void RefreshHUD()
        {
            ObjectSpec spec = manager.GetActiveSpec();
            InstructionStep step = manager.GetActiveStep();

            if (txtObjCategory != null) txtObjCategory.text = spec.category.ToUpperInvariant();
            if (txtObjTitle != null) txtObjTitle.text = spec.title;

            if (step != null && spec.steps != null)
            {
                if (txtStepCounter != null) txtStepCounter.text = $"LANGKAH {manager.activeStepIndex + 1} / {spec.steps.Length}";
                if (txtFocusPart != null) txtFocusPart.text = "Fokus: " + step.focusPartName;
                if (txtStepHeadline != null) txtStepHeadline.text = step.stepTitle;
                if (txtStepInstruction != null) txtStepInstruction.text = step.instructionText;
            }

            // Highlight tombol objek aktif di rail kiri
            for (int i = 0; i < objectButtons.Count; i++)
            {
                bool active = (i == manager.activeIndex);
                UnityEngine.UI.Image bg = objectButtons[i].GetComponent<UnityEngine.UI.Image>();
                if (bg != null) bg.color = active ? new Color(0.22f, 0.25f, 0.30f, 1f) : colSlateCard;
                if (i < objectIndicators.Count && objectIndicators[i] != null)
                {
                    objectIndicators[i].color = active ? colAmber : ObjectCatalogData.Items[i].accentColor * 0.65f;
                }
            }

            // Highlight Tool Mode di dock bawah
            UpdateToolButtonVisual(btnToolOrbit, manipulator.toolMode == ManipulationToolMode.Orbit);
            UpdateToolButtonVisual(btnToolScale, manipulator.toolMode == ManipulationToolMode.Scale);
            UpdateToolButtonVisual(btnToolExplode, manipulator.toolMode == ManipulationToolMode.Explode);

            if (txtModeBadge != null)
            {
                txtModeBadge.text = manager.IsStereoMode ? "VR 2-LENSA" : (manager.IsVRMode ? "VR STUDIO" : "AR SCANNER");
            }
            if (txtBtnVR != null) txtBtnVR.text = manager.IsVRMode ? "KEMBALI AR" : "MODE VR STUDIO";
            if (txtBtnStereo != null) txtBtnStereo.text = manager.IsStereoMode ? "1 LAYAR" : "VR 2-LENSA";
            if (txtBtnAuto != null) txtBtnAuto.text = manipulator.autoTurntable ? "PUTAR: ON" : "PUTAR";
            if (txtBtnSticky != null) txtBtnSticky.text = manager.isStickyStageLocked ? "TERKUNCI" : "SCAN AR";
        }

        private void UpdateLiveTelemetryText()
        {
            ObjectSpec spec = manager.GetActiveSpec();
            if (txtTrackingStatus != null)
            {
                if (manager.IsVRMode)
                {
                    txtTrackingStatus.text = $"MODE VR: {spec.title}";
                    if (dotTracking != null) dotTracking.color = colAmber;
                }
                else if (manager.isAnyPhysicalTargetTracked)
                {
                    txtTrackingStatus.text = $"KARTU TERDETEKSI: {spec.shortLabel} (AR Aktif)";
                    if (dotTracking != null) dotTracking.color = colEmerald;
                }
                else
                {
                    txtTrackingStatus.text = manager.isStickyStageLocked
                        ? $"PRATINJAU: {spec.shortLabel} (Klik SCAN AR untuk pindai kartu)"
                        : "SIAP SCAN AR: Arahkan kamera ke Kartu KNE-01 s.d. KNE-05";
                    if (dotTracking != null) dotTracking.color = manager.isStickyStageLocked ? colAmber : colMutedText;
                }
            }

            if (txtHandTelemetry != null && handTracker != null)
            {
                if (handTracker.isHandDetected)
                {
                    string poseStr = handTracker.activePose switch
                    {
                        HandPoseType.Pinch => $"PINCH ({Mathf.RoundToInt(handTracker.pinchStrength * 100)}%)",
                        HandPoseType.Peace => "PEACE (Ganti Langkah)",
                        HandPoseType.Fist => "GENGGAM (Tahan Reset)",
                        _ => "OPEN PALM (Putar 3D)"
                    };
                    txtHandTelemetry.text = $"GESTUR AKTIF: {poseStr}  |  Mode: {manipulator.toolMode}";
                    txtHandTelemetry.color = colEmerald;
                }
                else
                {
                    txtHandTelemetry.text = "Angkat tangan ke kamera untuk gestur 3D (atau Alt+Drag)";
                    txtHandTelemetry.color = colMutedText;
                }
            }
        }

        private void UpdateToolButtonVisual(UnityEngine.UI.Button btn, bool active)
        {
            if (btn == null) return;
            UnityEngine.UI.Image img = btn.GetComponent<UnityEngine.UI.Image>();
            TextMeshProUGUI txt = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (img != null) img.color = active ? colAmber : colSlateCard;
            if (txt != null) txt.color = active ? colInkDark : colPaperCream;
        }

        private UnityEngine.UI.Button CreateDockButton(Transform parent, string name, string label, float width, Color bgCol, Color txtCol, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = CreateCard(name, parent, pillSprite, bgCol, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            UnityEngine.UI.Button btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.onClick.AddListener(onClick);
            CreateLabel(go.transform, "Txt", label, 17, FontStyles.Bold, txtCol, TextAlignmentOptions.Center);
            return btn;
        }

        private static GameObject CreateCard(string name, Transform parent, Sprite sprite, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            RectTransform r = go.GetComponent<RectTransform>();
            r.anchorMin = anchorMin;
            r.anchorMax = anchorMax;
            r.pivot = pivot;
            r.anchoredPosition = pos;
            r.sizeDelta = size;

            UnityEngine.UI.Image img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = color;
            return go;
        }

        private static TextMeshProUGUI CreateLabel(Transform parent, string name, string text, float size, FontStyles style, Color col, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform r = go.GetComponent<RectTransform>();
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = col;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }
    }
}
