using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Hand-Inked Comic-Cyberpunk Pause Menu ("SYSTEM // GAME DIJEDA") unified with
/// the CARRY IT OUT identity: Dialog_Box outer frame, overlapping Info_2 ribbon,
/// animated Chibi courier card (Info_1), edge-only UIWaterWaveEffect borders,
/// interactive volume progress bars, stark-white Button_1..3 hover inversion,
/// and bounded BestFit text wrapping so zero text ever overflows a box.
/// Preserves all PauseRadarChecks & gameplay pause contracts.
/// </summary>
public class PauseMenuUI : MonoBehaviour
{
    private static GameObject _activeOverlay;
    public static bool IsPaused => _activeOverlay != null;

    private static readonly Color ColInkDark = new Color32(0, 22, 34, 255);
    private static readonly Color ColDarkTeal = new Color32(0, 47, 64, 255);
    private static readonly Color ColElectricCyan = new Color32(0, 217, 255, 255);
    private static readonly Color ColCrimsonPink = new Color32(255, 0, 66, 255);
    private static readonly Color ColNeonMint = new Color32(54, 245, 155, 255);
    private static readonly Color ColGold = new Color32(250, 204, 21, 255);

    public static void TogglePause()
    {
        if (IsPaused) Resume();
        else Show();
    }

    public static void Show()
    {
        if (_activeOverlay != null) return;

        EnsureEventSystem();

        var gm = GameManager.Instance;
        if (gm != null)
        {
            if (gm.state == GameManager.GameState.GameOver) return;
            gm.state = GameManager.GameState.Paused;
        }

        Time.timeScale = 0;
        AudioManager.SetMuffled(true);

        _activeOverlay = new GameObject("PauseOverlay");
        var canvas = _activeOverlay.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 95; // Just beneath death screen and loading screen

        var scaler = _activeOverlay.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        _activeOverlay.AddComponent<GraphicRaycaster>();
        _activeOverlay.AddComponent<PauseMenuController>();
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        if (FindAnyObjectByType<EventSystem>() != null) return;
        var esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<StandaloneInputModule>();
    }

    public static void Resume()
    {
        if (_activeOverlay != null)
        {
            Destroy(_activeOverlay);
            _activeOverlay = null;
        }

        var gm = GameManager.Instance;
        if (gm != null && gm.state == GameManager.GameState.Paused)
        {
            gm.state = GameManager.GameState.Run;
        }

        Time.timeScale = 1;
        AudioManager.SetMuffled(false);
    }

    public static void RetryCheckpoint()
    {
        Resume();
        GameManager.Instance?.RetrySegment();
    }

    public static void RestartSegment()
    {
        var gm = GameManager.Instance;
        if (gm != null)
        {
            gm.hasCheckpoint = false;
        }
        Resume();
        gm?.RetrySegment();
    }

    public static void ReturnToMenu()
    {
        Resume();
        GameManager.Instance?.ReturnToMenu();
    }

    public class PauseMenuController : MonoBehaviour
    {
        private RectTransform _cardRt;
        private RectTransform _discRt;
        private CanvasGroup _canvasGroup;

        private Text _masterVolText;
        private Text _bgmVolText;
        private Text _sfxVolText;
        private RectTransform _masterBarFillRt;
        private RectTransform _bgmBarFillRt;
        private RectTransform _sfxBarFillRt;

        private Image _shakeBtnImg;
        private Text _shakeToggleText;
        private Image _touchBtnImg;
        private Text _touchToggleText;
        private Image _rumbleBtnImg;
        private Text _rumbleToggleText;

        private Text _overclockSummaryText;
        private Text _unitStatsText;
        private Text _sessionBadgeText;

        private void Awake()
        {
            Sprite sprDialogBox = Resources.Load<Sprite>("UI_UX/Dialogue/Dialog_Box");
            Sprite sprInfo1 = Resources.Load<Sprite>("UI_UX/MainMenu/Info_1");
            Sprite sprInfo2 = Resources.Load<Sprite>("UI_UX/MainMenu/Info_2");
            Sprite sprFooter = Resources.Load<Sprite>("UI_UX/MainMenu/Footer");
            Sprite sprDisc = Resources.Load<Sprite>("UI_UX/MainMenu/Spinning_Disc");
            Sprite sprBtn1 = Resources.Load<Sprite>("UI_UX/MainMenu/Button_1");
            Sprite sprBtn1Hover = Resources.Load<Sprite>("UI_UX/MainMenu/Button_1_Hover");
            Sprite sprBtn2 = Resources.Load<Sprite>("UI_UX/MainMenu/Button_2");
            Sprite sprBtn2Hover = Resources.Load<Sprite>("UI_UX/MainMenu/Button_2_Hover");
            Sprite sprBtn3 = Resources.Load<Sprite>("UI_UX/MainMenu/Button_3");
            Sprite sprBtn3Hover = Resources.Load<Sprite>("UI_UX/MainMenu/Button_3_Hover");

            // 1. Dark Backdrop + Click Outside to Resume + Rotating Spinning_Disc watermark
            var shade = CreatePanel(transform, "Shade", Vector2.zero, Vector2.one, new Color(0.015f, 0.035f, 0.07f, 0.85f));
            shade.raycastTarget = true;
            var shadeBtn = shade.gameObject.AddComponent<Button>();
            shadeBtn.transition = Selectable.Transition.None;
            shadeBtn.onClick.AddListener(Resume);

            if (sprDisc != null)
            {
                var discImg = CreateSpritePanel(transform, "BackdropDisc", sprDisc, new Vector2(0.24f, 0.14f), new Vector2(0.76f, 0.86f), new Color(0.45f, 0.90f, 1f, 0.14f));
                discImg.preserveAspect = true;
                _discRt = discImg.rectTransform;
            }

            // 2. Central Hand-Inked Dialog_Box (1340 x 800, NO RectMask2D so edge wave & overlapping Info_2 work)
            var cardGo = new GameObject("PauseCard", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            cardGo.transform.SetParent(transform, false);
            _cardRt = cardGo.GetComponent<RectTransform>();
            _cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            _cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            _cardRt.pivot = new Vector2(0.5f, 0.5f);
            _cardRt.sizeDelta = new Vector2(1340f, 800f);

            var cardImg = cardGo.GetComponent<Image>();
            cardImg.sprite = sprDialogBox
                             ?? PixelUIKit.GetSteppedSprite("pause_box_fb", 64, 64, new Color32(12, 16, 22, 248), ColElectricCyan, Color.black, 4, 12);
            cardImg.preserveAspect = false;
            cardImg.color = Color.white;
            cardImg.raycastTarget = true;
            AttachEdgeWave(cardGo, ampY: 2.2f, ampX: 1.4f, topStart: 0.90f, botEnd: 0.10f, sideW: 0.035f, phase: 0.25f);

            _canvasGroup = cardGo.GetComponent<CanvasGroup>();

            // 3. Overlapping Top-Left Stark-White Info_2 Header Ribbon
            var hdrRibbon = CreateSpritePanel(
                cardGo.transform,
                "PauseHeader_Info_2",
                sprInfo2,
                new Vector2(0.028f, 0.922f),
                new Vector2(0.465f, 1.052f),
                Color.white);
            hdrRibbon.preserveAspect = false;
            AttachEdgeWave(hdrRibbon.gameObject, ampY: 2.0f, ampX: 1.2f, topStart: 0.78f, botEnd: 0.22f, sideW: 0.05f, phase: 1.1f);

            var hdrIcon = CreateSpritePanel(hdrRibbon.transform, "HdrIcon", PixelUIKit.GetIcon("pause"), new Vector2(0.095f, 0.30f), new Vector2(0.165f, 0.74f), ColInkDark);
            hdrIcon.preserveAspect = true;
            CreateBoundedLabel(
                hdrRibbon.transform,
                "PauseHeaderText",
                "SYSTEM // GAME DIJEDA",
                new Vector2(0.180f, 0.22f),
                new Vector2(0.900f, 0.84f),
                24,
                ColInkDark,
                TextAnchor.MiddleLeft,
                mono: false);

            // Top-Right Session Telemetry Pill
            var sessPill = CreatePanel(cardGo.transform, "SessionBadge", new Vector2(0.655f, 0.908f), new Vector2(0.958f, 0.968f), new Color32(6, 20, 32, 245));
            CreatePanel(sessPill.transform, "SessSlash", Vector2.zero, new Vector2(0.020f, 1f), ColElectricCyan);
            CreatePanel(sessPill.transform, "SessTop", new Vector2(0.020f, 0.94f), Vector2.one, new Color(0f, 0.85f, 1f, 0.6f));
            _sessionBadgeText = CreateBoundedLabel(
                sessPill.transform,
                "SessionText",
                BuildSessionSummaryText(),
                new Vector2(0.05f, 0.08f),
                new Vector2(0.95f, 0.92f),
                16,
                ColElectricCyan,
                TextAnchor.MiddleCenter,
                mono: true);

            // 4. LEFT COLUMN (0.042..0.565, 0.245..0.875) — Audio & Control Settings
            var settingsPlate = CreatePanel(cardGo.transform, "SettingsPlate", new Vector2(0.042f, 0.245f), new Vector2(0.565f, 0.875f), new Color32(7, 18, 29, 240));
            CreatePanel(settingsPlate.transform, "LeftCyanBar", Vector2.zero, new Vector2(0.016f, 1f), ColElectricCyan);
            CreatePanel(settingsPlate.transform, "TopRim", new Vector2(0.016f, 0.985f), Vector2.one, new Color(0f, 0.85f, 1f, 0.55f));

            CreateBoundedLabel(
                settingsPlate.transform,
                "SettingsHeader",
                "PENGATURAN AUDIO & KONTROL",
                new Vector2(0.045f, 0.87f),
                new Vector2(0.955f, 0.96f),
                19,
                ColElectricCyan,
                TextAnchor.MiddleLeft,
                mono: false);

            BuildVolumeRow(settingsPlate.transform, "MASTER VOLUME", 0.74f, ref _masterVolText, ref _masterBarFillRt,
                () => AdjustVolume(ref AudioManager.MasterVolume, -0.1f),
                () => AdjustVolume(ref AudioManager.MasterVolume, 0.1f));

            BuildVolumeRow(settingsPlate.transform, "MUSIK (BGM)", 0.57f, ref _bgmVolText, ref _bgmBarFillRt,
                () => AdjustVolume(ref AudioManager.BGMVolume, -0.1f),
                () => AdjustVolume(ref AudioManager.BGMVolume, 0.1f));

            BuildVolumeRow(settingsPlate.transform, "EFEK (SFX)", 0.40f, ref _sfxVolText, ref _sfxBarFillRt,
                () => AdjustVolume(ref AudioManager.SFXVolume, -0.1f),
                () => AdjustVolume(ref AudioManager.SFXVolume, 0.1f));

            // Control Toggles Row inside Settings Plate (clean spacing, guaranteed inside bounds)
            BuildToggleButton(settingsPlate.transform, "ScreenShakeBtn", new Vector2(0.045f, 0.08f), new Vector2(0.340f, 0.24f),
                out _shakeBtnImg, out _shakeToggleText, ToggleShake);
            UpdateShakeText();

            BuildToggleButton(settingsPlate.transform, "TouchToggleBtn", new Vector2(0.360f, 0.08f), new Vector2(0.655f, 0.24f),
                out _touchBtnImg, out _touchToggleText, ToggleTouchControls);
            UpdateTouchText();

            BuildToggleButton(settingsPlate.transform, "GamepadRumbleBtn", new Vector2(0.675f, 0.08f), new Vector2(0.960f, 0.24f),
                out _rumbleBtnImg, out _rumbleToggleText, ToggleRumble);
            UpdateRumbleText();

            // 5. RIGHT COLUMN (0.588..0.958) — Unit K-01 Status Card (Info_1) + Installed Mods
            var unitCard = CreateSpritePanel(
                cardGo.transform,
                "UnitStatus_Info_1",
                sprInfo1,
                new Vector2(0.588f, 0.600f),
                new Vector2(0.958f, 0.875f),
                Color.white);
            if (sprInfo1 == null) unitCard.color = ColDarkTeal;
            unitCard.preserveAspect = false;
            AttachEdgeWave(unitCard.gameObject, ampY: 2.0f, ampX: 1.2f, topStart: 0.78f, botEnd: 0.22f, sideW: 0.05f, phase: 0.8f);

            Sprite c1 = Resources.Load<Sprite>("UI_UX/Loading/Chibi_Loading_1");
            Sprite c2 = Resources.Load<Sprite>("UI_UX/Loading/Chibi_Loading_2");
            var chibiImg = CreateSpritePanel(
                unitCard.transform,
                "ChibiUnitSprite",
                c1 ?? CyberOpeningAndTutorialUI.GetOperatorPortraitSprite(),
                new Vector2(0.09f, 0.28f),
                new Vector2(0.36f, 0.80f),
                Color.white);
            chibiImg.preserveAspect = true;
            if (c1 != null && c2 != null && Application.isPlaying)
            {
                var anim = chibiImg.gameObject.AddComponent<PixelSpriteAnimator>();
                anim.hideFlags = HideFlags.DontSave;
                anim.targetImage = chibiImg;
                anim.frames = new[] { c1, c2 };
                anim.framesPerSecond = 3.5f;
            }

            CreateBoundedLabel(
                unitCard.transform,
                "UnitTitle",
                "UNIT K-01 // PAUSED",
                new Vector2(0.38f, 0.56f),
                new Vector2(0.91f, 0.82f),
                18,
                Color.white,
                TextAnchor.MiddleLeft,
                mono: false);

            _unitStatsText = CreateBoundedLabel(
                unitCard.transform,
                "UnitTelemetry",
                BuildUnitTelemetryText(),
                new Vector2(0.38f, 0.22f),
                new Vector2(0.91f, 0.55f),
                14,
                ColElectricCyan,
                TextAnchor.UpperLeft,
                mono: true);

            // Installed Chip Skills Box
            var modsPlate = CreatePanel(cardGo.transform, "InstalledModsPlate", new Vector2(0.588f, 0.245f), new Vector2(0.958f, 0.578f), new Color32(7, 18, 29, 240));
            CreatePanel(modsPlate.transform, "ModCrimsonBar", Vector2.zero, new Vector2(0.020f, 1f), ColCrimsonPink);
            CreatePanel(modsPlate.transform, "ModTopRim", new Vector2(0.020f, 0.985f), Vector2.one, new Color(1f, 0f, 0.26f, 0.65f));

            CreateBoundedLabel(
                modsPlate.transform,
                "ModsHeader",
                "CHIP SKILL TERPASANG",
                new Vector2(0.06f, 0.78f),
                new Vector2(0.94f, 0.94f),
                17,
                ColGold,
                TextAnchor.MiddleLeft,
                mono: false);

            _overclockSummaryText = CreateBoundedLabel(
                modsPlate.transform,
                "ModsSummary",
                "Memuat status mod...",
                new Vector2(0.06f, 0.08f),
                new Vector2(0.94f, 0.75f),
                14,
                new Color32(216, 242, 255, 255),
                TextAnchor.UpperLeft,
                mono: true,
                minFontSize: 10);
            _overclockSummaryText.lineSpacing = 1.25f;
            RefreshOverclockSummary();

            // 6. BOTTOM NAVIGATION BUTTONS (Button_1, Button_2, Button_3 with stark-white hover inversion)
            BuildHandInkedActionButton(
                cardGo.transform,
                "BtnResume",
                sprBtn1,
                sprBtn1Hover,
                "play",
                "LANJUT [ESC]",
                isDanger: false,
                iconOnRight: false,
                new Vector2(0.042f, 0.095f),
                new Vector2(0.335f, 0.215f),
                Resume);

            BuildHandInkedActionButton(
                cardGo.transform,
                "BtnRetry",
                sprBtn2,
                sprBtn2Hover,
                "retry",
                "ULANG [R]",
                isDanger: false,
                iconOnRight: true,
                new Vector2(0.355f, 0.095f),
                new Vector2(0.645f, 0.215f),
                RetryCheckpoint);

            BuildHandInkedActionButton(
                cardGo.transform,
                "BtnMenu",
                sprBtn3,
                sprBtn3Hover,
                "back",
                "MAIN MENU",
                isDanger: true,
                iconOnRight: false,
                new Vector2(0.665f, 0.095f),
                new Vector2(0.958f, 0.215f),
                ReturnToMenu);

            // 7. FOOTER BAR
            var footerImg = CreateSpritePanel(cardGo.transform, "PauseFooter", sprFooter, new Vector2(0.025f, 0.018f), new Vector2(0.975f, 0.070f), Color.white);
            if (sprFooter == null) footerImg.color = new Color32(14, 14, 14, 240);
            footerImg.preserveAspect = false;

            CreateBoundedLabel(
                footerImg.transform,
                "FooterLeft",
                "CARRY IT OUT  //  PAUSE TERMINAL",
                new Vector2(0.018f, 0.10f),
                new Vector2(0.45f, 0.90f),
                14,
                Color.white,
                TextAnchor.MiddleLeft,
                mono: false);

            CreateBoundedLabel(
                footerImg.transform,
                "FooterRight",
                "[ESC] LANJUT  •  [R] CHECKPOINT  •  [KLIK LUAR] TUTUP",
                new Vector2(0.45f, 0.10f),
                new Vector2(0.985f, 0.88f),
                13,
                Color.white,
                TextAnchor.MiddleRight,
                mono: true);

            RefreshVolumeTexts();
        }

        private string BuildSessionSummaryText()
        {
            var gm = GameManager.Instance;
            int wIdx = gm != null ? gm.currentWorldIndex : 0;
            int sIdx = gm != null ? gm.currentSegmentIndex : 0;
            string sector = TutorialWorldBuilder.IsTutorialWorldActive ? "W0-1" : $"W{wIdx + 1}-{sIdx + 1}";
            float runSec = gm != null ? gm.runTime : Time.timeSinceLevelLoad;
            int mins = Mathf.FloorToInt(runSec / 60f);
            int secs = Mathf.FloorToInt(runSec % 60f);
            return $"SECTOR {sector}  •  {mins:00}:{secs:00}";
        }

        private string BuildUnitTelemetryText()
        {
            var health = PlayerHealth.Instance;
            var gm = GameManager.Instance;
            string ttlStr = health != null
                ? $"TTL: {Mathf.CeilToInt(health.ttlCurrent)}/{Mathf.CeilToInt(health.ttlMax)}s"
                : "TTL: STANDBY";
            int bits = gm != null ? gm.AvailableDataBits : 0;
            return $"{ttlStr}\nDATA BITS: {bits:N0} DB\nSTATUS: TIME FROZEN";
        }

        private void Start()
        {
            StartCoroutine(AnimateOpen());
        }

        private IEnumerator AnimateOpen()
        {
            float duration = 0.18f;
            float elapsed = 0f;
            _canvasGroup.alpha = 0f;
            _cardRt.localScale = new Vector3(0.92f, 0.92f, 1f);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                _canvasGroup.alpha = ease;
                _cardRt.localScale = Vector3.LerpUnclamped(new Vector3(0.92f, 0.92f, 1f), Vector3.one, ease);
                yield return null;
            }

            _canvasGroup.alpha = 1f;
            _cardRt.localScale = Vector3.one;
        }

        private void Update()
        {
            if (_discRt != null)
                _discRt.Rotate(0f, 0f, -12f * Time.unscaledDeltaTime);

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Resume();
            }
            else if (Input.GetKeyDown(KeyCode.R))
            {
                RetryCheckpoint();
            }
        }

        private void BuildVolumeRow(
            Transform parent,
            string label,
            float centerY,
            ref Text valText,
            ref RectTransform barFillRt,
            UnityEngine.Events.UnityAction onMinus,
            UnityEngine.Events.UnityAction onPlus)
        {
            float yMin = centerY - 0.055f;
            float yMax = centerY + 0.055f;

            CreateBoundedLabel(parent, "VolLbl_" + label, label, new Vector2(0.045f, yMin), new Vector2(0.365f, yMax), 16, Color.white, TextAnchor.MiddleLeft, mono: false);

            CreateSmallStepButton(parent, "Minus_" + label, "-", new Vector2(0.380f, yMin), new Vector2(0.458f, yMax), onMinus);

            // Progress bar + numeric %
            var trackImg = CreatePanel(parent, "Track_" + label, new Vector2(0.478f, centerY - 0.020f), new Vector2(0.755f, centerY + 0.020f), new Color32(14, 30, 44, 255));
            var fillImg = CreatePanel(trackImg.transform, "Fill_" + label, Vector2.zero, new Vector2(1f, 1f), ColElectricCyan);
            barFillRt = fillImg.rectTransform;

            valText = CreateBoundedLabel(parent, "Val_" + label, "100%", new Vector2(0.768f, yMin), new Vector2(0.868f, yMax), 15, ColNeonMint, TextAnchor.MiddleRight, mono: true);

            CreateSmallStepButton(parent, "Plus_" + label, "+", new Vector2(0.882f, yMin), new Vector2(0.960f, yMax), onPlus);
        }

        private static void CreateSmallStepButton(Transform parent, string name, string sym, Vector2 aMin, Vector2 aMax, UnityEngine.Events.UnityAction onClick)
        {
            var bg = CreatePanel(parent, name, aMin, aMax, new Color32(14, 36, 54, 255));
            bg.raycastTarget = true;
            CreatePanel(bg.transform, "RimTop", new Vector2(0f, 0.92f), Vector2.one, ColElectricCyan);
            CreatePanel(bg.transform, "RimBot", Vector2.zero, new Vector2(1f, 0.08f), ColElectricCyan);

            var txt = CreateBoundedLabel(bg.transform, "Sym", sym, Vector2.zero, Vector2.one, 20, Color.white, TextAnchor.MiddleCenter, mono: false);
            var btn = bg.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = bg;
            btn.onClick.AddListener(onClick);

            var trig = bg.gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => { bg.color = ColElectricCyan; txt.color = ColInkDark; });
            trig.triggers.Add(enter);
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => { bg.color = new Color32(14, 36, 54, 255); txt.color = Color.white; });
            trig.triggers.Add(exit);
        }

        private static void BuildToggleButton(
            Transform parent,
            string name,
            Vector2 aMin,
            Vector2 aMax,
            out Image bgImg,
            out Text labelTxt,
            UnityEngine.Events.UnityAction onClick)
        {
            bgImg = CreatePanel(parent, name, aMin, aMax, new Color32(10, 32, 48, 255));
            bgImg.raycastTarget = true;
            CreatePanel(bgImg.transform, "TopLine", new Vector2(0f, 0.92f), Vector2.one, ColElectricCyan);
            CreatePanel(bgImg.transform, "LeftBar", Vector2.zero, new Vector2(0.035f, 1f), ColElectricCyan);

            var btn = bgImg.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = bgImg;
            btn.onClick.AddListener(onClick);

            labelTxt = CreateBoundedLabel(bgImg.transform, "Label", "", new Vector2(0.07f, 0.10f), new Vector2(0.95f, 0.90f), 14, Color.white, TextAnchor.MiddleCenter, mono: true);
        }

        private static void BuildHandInkedActionButton(
            Transform parent,
            string name,
            Sprite normalSpr,
            Sprite hoverSpr,
            string iconName,
            string label,
            bool isDanger,
            bool iconOnRight,
            Vector2 aMin,
            Vector2 aMax,
            UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = go.GetComponent<Image>();
            img.sprite = normalSpr ?? PixelUIKit.GetSteppedSprite(name + "_fb", 48, 24, isDanger ? ColCrimsonPink : ColElectricCyan, Color.black, Color.black, 2);
            img.preserveAspect = false;
            img.color = Color.white;
            img.raycastTarget = true;
            AttachEdgeWave(go, ampY: 2.2f, ampX: 1.2f, topStart: 0.74f, botEnd: 0.28f, sideW: 0.06f, phase: isDanger ? 1.8f : 0.6f);

            Vector2 iconMin = iconOnRight ? new Vector2(0.840f, 0.390f) : new Vector2(0.068f, 0.390f);
            Vector2 iconMax = iconOnRight ? new Vector2(0.922f, 0.650f) : new Vector2(0.148f, 0.650f);
            var iconImg = CreateSpritePanel(go.transform, "Icon", PixelUIKit.GetIcon(iconName), iconMin, iconMax, Color.white);
            iconImg.preserveAspect = true;

            Vector2 txtMin = iconOnRight ? new Vector2(0.095f, 0.240f) : new Vector2(0.195f, 0.240f);
            Vector2 txtMax = iconOnRight ? new Vector2(0.790f, 0.800f) : new Vector2(0.905f, 0.800f);
            var lblTxt = CreateBoundedLabel(
                go.transform,
                "Label",
                label,
                txtMin,
                txtMax,
                21,
                isDanger ? Color.white : ColInkDark,
                TextAnchor.MiddleCenter,
                mono: false);

            var btn = go.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            var trigger = go.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ =>
            {
                if (hoverSpr != null) img.sprite = hoverSpr;
                lblTxt.color = Color.black;
                iconImg.color = isDanger ? ColInkDark : Color.white;
            });
            trigger.triggers.Add(enter);

            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ =>
            {
                if (normalSpr != null) img.sprite = normalSpr;
                lblTxt.color = isDanger ? Color.white : ColInkDark;
                iconImg.color = Color.white;
            });
            trigger.triggers.Add(exit);
        }

        private void AdjustVolume(ref float vol, float delta)
        {
            vol = Mathf.Clamp01(vol + delta);
            AudioManager.SetVolumes(AudioManager.MasterVolume, AudioManager.BGMVolume, AudioManager.SFXVolume);
            RefreshVolumeTexts();
            AudioManager.PlayUIClick();
        }

        private void RefreshVolumeTexts()
        {
            if (_masterVolText != null) _masterVolText.text = string.Format("{0}%", Mathf.RoundToInt(AudioManager.MasterVolume * 100f));
            if (_bgmVolText != null) _bgmVolText.text = string.Format("{0}%", Mathf.RoundToInt(AudioManager.BGMVolume * 100f));
            if (_sfxVolText != null) _sfxVolText.text = string.Format("{0}%", Mathf.RoundToInt(AudioManager.SFXVolume * 100f));

            if (_masterBarFillRt != null) _masterBarFillRt.anchorMax = new Vector2(Mathf.Clamp01(AudioManager.MasterVolume), 1f);
            if (_bgmBarFillRt != null) _bgmBarFillRt.anchorMax = new Vector2(Mathf.Clamp01(AudioManager.BGMVolume), 1f);
            if (_sfxBarFillRt != null) _sfxBarFillRt.anchorMax = new Vector2(Mathf.Clamp01(AudioManager.SFXVolume), 1f);
        }

        private void ToggleShake()
        {
            JuiceManager.EnableScreenShake = !JuiceManager.EnableScreenShake;
            UpdateShakeText();
            AudioManager.PlayUIClick();
        }

        private void UpdateShakeText()
        {
            bool on = JuiceManager.EnableScreenShake;
            if (_shakeToggleText != null)
            {
                _shakeToggleText.text = string.Format("SHAKE: {0}", on ? "ON" : "OFF");
                _shakeToggleText.color = on ? ColNeonMint : new Color32(150, 175, 198, 255);
            }
            if (_shakeBtnImg != null)
                _shakeBtnImg.color = on ? new Color32(4, 42, 62, 255) : new Color32(16, 24, 36, 245);
        }

        private void ToggleTouchControls()
        {
            TouchControlsUI.IsTouchEnabled = !TouchControlsUI.IsTouchEnabled;
            UpdateTouchText();
            AudioManager.PlayUIClick();
        }

        private void UpdateTouchText()
        {
            bool on = TouchControlsUI.IsTouchEnabled;
            if (_touchToggleText != null)
            {
                _touchToggleText.text = string.Format("TOUCH: {0}", on ? "ON" : "OFF");
                _touchToggleText.color = on ? ColNeonMint : new Color32(150, 175, 198, 255);
            }
            if (_touchBtnImg != null)
                _touchBtnImg.color = on ? new Color32(4, 42, 62, 255) : new Color32(16, 24, 36, 245);
        }

        private void ToggleRumble()
        {
            GamepadControllerSupport.EnableVibration = !GamepadControllerSupport.EnableVibration;
            UpdateRumbleText();
            AudioManager.PlayUIClick();
        }

        private void UpdateRumbleText()
        {
            bool on = GamepadControllerSupport.EnableVibration;
            if (_rumbleToggleText != null)
            {
                _rumbleToggleText.text = string.Format("RUMBLE: {0}", on ? "ON" : "OFF");
                _rumbleToggleText.color = on ? ColNeonMint : new Color32(150, 175, 198, 255);
            }
            if (_rumbleBtnImg != null)
                _rumbleBtnImg.color = on ? new Color32(4, 42, 62, 255) : new Color32(16, 24, 36, 245);
        }

        private void RefreshOverclockSummary()
        {
            if (_overclockSummaryText == null) return;
            var list = new List<string>();

            if (OverclockManager.HasTripleJump) list.Add("TRIPLE JUMP");
            if (OverclockManager.HasBlaster) list.Add(string.Format("BLASTER LV.{0}", OverclockManager.BlasterLevel));
            if (OverclockManager.HasParry) list.Add(string.Format("PARRY LV.{0}", OverclockManager.ParryLevel));
            if (OverclockManager.BonusDamage > 0) list.Add(string.Format("DMG +{0}", OverclockManager.BonusDamage));
            if (OverclockManager.HasPhaseDash) list.Add("PHASE DASH");
            if (OverclockManager.MagnetLevel > 0) list.Add(string.Format("MAGNET {0}m", OverclockManager.MagnetLevel == 1 ? 6 : 10));
            if (OverclockManager.BatteryLevel > 0) list.Add("TURBO BATTERY");
            if (OverclockManager.HasBufferRevive) list.Add("REVIVAL BUFFER");

            if (list.Count == 0)
            {
                _overclockSummaryText.text = "Belum ada chip terpasang.\nKunjungi Terminal Overclock di Safe Zone untuk membuka skill tambahan.";
            }
            else
            {
                _overclockSummaryText.text = string.Join("  •  ", list.ToArray());
            }
        }

        private static void AttachEdgeWave(GameObject go, float ampY, float ampX, float topStart, float botEnd, float sideW, float phase)
        {
            var wave = go.AddComponent<UIWaterWaveEffect>();
            wave.edgeOnly = true;
            wave.segmentsX = 24;
            wave.segmentsY = 6;
            wave.amplitudeY = ampY;
            wave.amplitudeX = ampX;
            wave.frequencyX = 14f;
            wave.frequencyY = 6.5f;
            wave.waveSpeed = 2.3f;
            wave.phaseOffset = phase;
            wave.topEdgeStart = topStart;
            wave.bottomEdgeEnd = botEnd;
            wave.sideEdgeWidth = sideW;
        }

        private static Image CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Image CreateSpritePanel(Transform parent, string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var img = CreatePanel(parent, name, anchorMin, anchorMax, color);
            img.sprite = sprite;
            return img;
        }

        private static Text CreateBoundedLabel(
            Transform parent,
            string name,
            string text,
            Vector2 anchorMin,
            Vector2 anchorMax,
            int fontSize,
            Color color,
            TextAnchor align,
            bool mono,
            int minFontSize = 8)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var label = go.GetComponent<Text>();
            label.text = text;
            label.font = mono ? PixelUIKit.GetMonoFont() : PixelUIKit.GetDisplayFont();
            label.fontSize = fontSize;
            label.fontStyle = FontStyle.Bold;
            label.alignment = align;
            label.color = color;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = minFontSize;
            label.resizeTextMaxSize = fontSize;
            return label;
        }
    }
}
