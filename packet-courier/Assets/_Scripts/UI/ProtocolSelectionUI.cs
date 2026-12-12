using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Hand-Inked Network Protocol Modifier Selector unified with the CARRY IT OUT identity:
/// Dialog_Box master frame, overlapping Info_2 jagged header ribbon, rotating Spinning_Disc
/// backdrop, 4 jagged hatched Protocol_Row cards (Normal / Hover / Active), stark-white hover
/// inversion, Footer bar, and smooth unscaled pop-in + W/S / 1-4 / Enter / Mouse navigation.
/// Preserves SelectModifier(), Ensure(), Show(), Hide(), and Time.timeScale behavior.
/// </summary>
public class ProtocolSelectionUI : MonoBehaviour
{
    public static ProtocolSelectionUI Instance { get; private set; }

    private static readonly Color ColInkDark = new Color32(0, 22, 34, 255);
    private static readonly Color ColDarkTeal = new Color32(0, 47, 64, 255);
    private static readonly Color ColElectricCyan = new Color32(0, 217, 255, 255);
    private static readonly Color ColCrimsonPink = new Color32(255, 0, 66, 255);
    private static readonly Color ColNeonMint = new Color32(54, 245, 155, 255);

    private class ProtocolRowEntry
    {
        public int Index;
        public PacketModifierType ModType;
        public RectTransform Rt;
        public Image BgImg;
        public Image KeycapImg;
        public Text KeycapTxt;
        public Text TitleTxt;
        public Text StatsTxt;
        public Text DescTxt;
        public Text ActionTxt;
        public UIWaterWaveEffect Wave;
        public Color AccentColor;
        public Vector2 BaseAnchorMin;
        public Vector2 BaseAnchorMax;
        public float CurrentSlide;
        public float CurrentScale = 1f;
    }

    private Canvas _canvas;
    private CanvasGroup _canvasGroup;
    private RectTransform _panelRt;
    private RectTransform _discRt;
    private Text _statusText;
    private Coroutine _popCoroutine;

    private readonly List<ProtocolRowEntry> _rows = new List<ProtocolRowEntry>();
    private int _focusedIndex;

    private Sprite _sprDialogBox;
    private Sprite _sprInfo2;
    private Sprite _sprFooter;
    private Sprite _sprDisc;
    private Sprite _sprBtn3;
    private Sprite _sprBtn3Hover;
    private Sprite _sprRowNormal;
    private Sprite _sprRowHover;
    private Sprite _sprRowActive;

    public static ProtocolSelectionUI Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("ProtocolSelectionUI");
        return go.AddComponent<ProtocolSelectionUI>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadAssets();
        BuildUI();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void LoadAssets()
    {
        _sprDialogBox = Resources.Load<Sprite>("UI_UX/Dialogue/Dialog_Box");
        _sprInfo2 = Resources.Load<Sprite>("UI_UX/MainMenu/Info_2");
        _sprFooter = Resources.Load<Sprite>("UI_UX/MainMenu/Footer");
        _sprDisc = Resources.Load<Sprite>("UI_UX/MainMenu/Spinning_Disc");
        _sprBtn3 = Resources.Load<Sprite>("UI_UX/MainMenu/Button_3");
        _sprBtn3Hover = Resources.Load<Sprite>("UI_UX/MainMenu/Button_3_Hover");
        _sprRowNormal = Resources.Load<Sprite>("UI_UX/ShopProtocol/Protocol_Row");
        _sprRowHover = Resources.Load<Sprite>("UI_UX/ShopProtocol/Protocol_Row_Hover");
        _sprRowActive = Resources.Load<Sprite>("UI_UX/ShopProtocol/Protocol_Row_Active");
    }

    private void BuildUI()
    {
        EnsureEventSystem();

        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 940;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        // 1. Dark Backdrop Dimmer + Rotating Spinning_Disc Watermark
        var dimmerImg = CreateRectPanel(transform, "Dimmer", Vector2.zero, Vector2.one, new Color(0.02f, 0.04f, 0.08f, 0.86f));
        dimmerImg.raycastTarget = true;
        var dimBtn = dimmerImg.gameObject.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.onClick.AddListener(Hide);

        if (_sprDisc != null)
        {
            var discImg = CreateSpriteImage(transform, "BackdropDisc", _sprDisc, new Vector2(0.24f, 0.14f), new Vector2(0.76f, 0.86f), new Color(0.45f, 0.90f, 1f, 0.14f));
            discImg.preserveAspect = true;
            _discRt = discImg.rectTransform;
        }

        // 2. Central Jagged Hand-Inked Card Panel (1320 x 820, Dialog_Box — NO RectMask2D)
        var panelGo = new GameObject("CardPanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        panelGo.transform.SetParent(transform, false);
        _panelRt = panelGo.GetComponent<RectTransform>();
        _panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        _panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        _panelRt.pivot = new Vector2(0.5f, 0.5f);
        _panelRt.sizeDelta = new Vector2(1320f, 820f);
        _panelRt.anchoredPosition = Vector2.zero;
        _canvasGroup = panelGo.GetComponent<CanvasGroup>();

        var panelImg = panelGo.GetComponent<Image>();
        panelImg.sprite = _sprDialogBox
                          ?? PixelUIKit.GetSteppedSprite("proto_box_fb", 64, 64, new Color32(12, 16, 22, 248), ColElectricCyan, Color.black, 4, 12);
        panelImg.preserveAspect = false;
        panelImg.color = Color.white;
        panelImg.raycastTarget = true;
        AttachEdgeWave(panelGo, ampY: 2.2f, ampX: 1.4f, topStart: 0.91f, botEnd: 0.09f, sideW: 0.035f, phase: 0.4f);

        // 3. Overlapping Top-Left Info_2 Header Ribbon
        var hdrRibbon = CreateSpriteImage(
            panelGo.transform,
            "ProtocolHeader_Info_2",
            _sprInfo2,
            new Vector2(0.030f, 0.935f),
            new Vector2(0.520f, 1.050f),
            Color.white);
        hdrRibbon.preserveAspect = false;
        if (_sprInfo2 == null) hdrRibbon.color = Color.white;
        AttachEdgeWave(hdrRibbon.gameObject, ampY: 2.2f, ampX: 1.4f, topStart: 0.78f, botEnd: 0.22f, sideW: 0.05f, phase: 1.2f);

        var hdrIcon = CreateSpriteImage(hdrRibbon.transform, "HdrIcon", PixelUIKit.GetIcon("route"), new Vector2(0.095f, 0.30f), new Vector2(0.155f, 0.76f), ColInkDark);
        hdrIcon.preserveAspect = true;
        PixelUIKit.CreatePixelLabel(
            hdrRibbon.transform,
            "HdrTitle",
            "NETWORK PROTOCOL // MODIFIERS",
            new Vector2(0.170f, 0.24f),
            new Vector2(0.905f, 0.84f),
            23,
            ColInkDark,
            TextAnchor.MiddleLeft,
            false);

        // 4. Top-Right Jagged Button_3 Close Button
        BuildCloseButton(panelGo.transform, new Vector2(0.775f, 0.905f), new Vector2(0.962f, 0.985f));

        // 5. Subtitle Instruction Line
        PixelUIKit.CreatePixelLabel(
            panelGo.transform,
            "SubInstruction",
            "Pilih protokol transmisi paket untuk ekspedisi ini  •  [1-4 / W/S / KLIK]",
            new Vector2(0.045f, 0.848f),
            new Vector2(0.755f, 0.898f),
            16,
            new Color(0.78f, 0.92f, 1f, 0.95f),
            TextAnchor.MiddleLeft,
            true);

        // 6. 4 Hand-Inked Jagged Protocol Rows
        CreateProtocolRow(
            0,
            PacketModifierType.StandardIPv4,
            "1  TCP",
            "STANDARD TCP/IPv4 [MTU 1500]",
            "SPEED 100%   •   LOMPAT 100%   •   PROTEKSI STANDAR",
            "Format paket seimbang dengan error checksum dasar tanpa penalti atau bonus risiko.",
            new Vector2(0.042f, 0.675f),
            new Vector2(0.958f, 0.830f),
            ColElectricCyan);

        CreateProtocolRow(
            1,
            PacketModifierType.FragileUDP,
            "2  UDP",
            "FAST BITSTREAM [UDP UNRELIABLE]",
            "SPEED +20%   •   TABRAKAN 2X   •   BONUS +60 DB",
            "Transmisi kilat tanpa handshake. Lari lebih cepat, tetapi benturan mengurangi integritas ganda.",
            new Vector2(0.042f, 0.495f),
            new Vector2(0.958f, 0.650f),
            new Color32(255, 198, 64, 255));

        CreateProtocolRow(
            2,
            PacketModifierType.JumboFrame,
            "3  MTU 9K",
            "JUMBO FRAME [ETHERNET MTU 9000]",
            "SPEED 100%   •   LOMPAT -12%   •   BONUS +120 DB",
            "Muatan payload arsip masif memperpendek lompatan, namun memberi kompensasi DataBits besar.",
            new Vector2(0.042f, 0.315f),
            new Vector2(0.958f, 0.470f),
            new Color32(198, 130, 255, 255));

        CreateProtocolRow(
            3,
            PacketModifierType.VolatileICMP,
            "4  ICMP",
            "VOLATILE ECHO [ICMP EXPEDITED]",
            "SPEED +5%   •   BOCOR 0.8%/DTK   •   BONUS +100 DB (S-RANK)",
            "Paket prioritas tinggi yang cepat memudar di luar Safe Zone. Sempurna untuk speedrunner.",
            new Vector2(0.042f, 0.135f),
            new Vector2(0.958f, 0.290f),
            ColCrimsonPink);

        // 7. Bottom Footer Bar
        var footerImg = CreateSpriteImage(
            panelGo.transform,
            "ProtocolFooter",
            _sprFooter,
            new Vector2(0.030f, 0.030f),
            new Vector2(0.970f, 0.092f),
            Color.white);
        footerImg.preserveAspect = false;
        if (_sprFooter == null) footerImg.color = new Color32(14, 14, 14, 240);

        _statusText = PixelUIKit.CreatePixelLabel(
            footerImg.transform,
            "StatusText",
            "AKTIF // IPv4 / TCP",
            new Vector2(0.014f, 0.12f),
            new Vector2(0.325f, 0.90f),
            13,
            Color.white,
            TextAnchor.MiddleLeft,
            false);

        PixelUIKit.CreatePixelLabel(
            footerImg.transform,
            "FooterHint",
            "[W/S] PILIH   •   [ENTER / KLIK] AKTIFKAN   •   [1-4] PINTASAN   •   [ESC] TUTUP",
            new Vector2(0.36f, 0.08f),
            new Vector2(0.985f, 0.86f),
            13,
            Color.white,
            TextAnchor.MiddleRight,
            true);

        _canvas.enabled = false;
    }

    private void BuildCloseButton(Transform parent, Vector2 aMin, Vector2 aMax)
    {
        var go = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = go.GetComponent<Image>();
        img.sprite = _sprBtn3 ?? PixelUIKit.GetSteppedSprite("proto_close_fb", 48, 24, ColCrimsonPink, Color.black, Color.black, 2);
        img.preserveAspect = false;
        img.color = Color.white;
        img.raycastTarget = true;
        AttachEdgeWave(go, ampY: 2.2f, ampX: 1.2f, topStart: 0.74f, botEnd: 0.28f, sideW: 0.06f, phase: 2.0f);

        var iconImg = CreateSpriteImage(go.transform, "Icon", PixelUIKit.GetIcon("back"), new Vector2(0.068f, 0.390f), new Vector2(0.148f, 0.650f), Color.white);
        iconImg.preserveAspect = true;

        var lbl = PixelUIKit.CreatePixelLabel(go.transform, "Label", "TUTUP [ESC]", new Vector2(0.210f, 0.260f), new Vector2(0.895f, 0.800f), 19, Color.white, TextAnchor.MiddleCenter, false);

        var btn = go.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = img;
        btn.onClick.AddListener(Hide);

        var trigger = go.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ =>
        {
            if (_sprBtn3Hover != null) img.sprite = _sprBtn3Hover;
            lbl.color = Color.black;
            iconImg.color = ColInkDark;
        });
        trigger.triggers.Add(enter);

        var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ =>
        {
            if (_sprBtn3 != null) img.sprite = _sprBtn3;
            lbl.color = Color.white;
            iconImg.color = Color.white;
        });
        trigger.triggers.Add(exit);
    }

    private void CreateProtocolRow(
        int index,
        PacketModifierType type,
        string tagText,
        string title,
        string statsLine,
        string desc,
        Vector2 aMin,
        Vector2 aMax,
        Color accentColor)
    {
        var go = new GameObject($"Row_{type}", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(_panelRt, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var bgImg = go.GetComponent<Image>();
        bgImg.sprite = _sprRowNormal ?? PixelUIKit.GetSteppedSprite($"proto_row_fb_{index}", 64, 32, new Color32(11, 20, 32, 245), ColElectricCyan, Color.black, 3);
        bgImg.preserveAspect = false;
        bgImg.color = Color.white;
        bgImg.raycastTarget = true;

        var wave = go.AddComponent<UIWaterWaveEffect>();
        wave.edgeOnly = true;
        wave.segmentsX = 24;
        wave.segmentsY = 6;
        wave.amplitudeY = 2.0f;
        wave.amplitudeX = 1.2f;
        wave.frequencyX = 14f;
        wave.frequencyY = 6f;
        wave.waveSpeed = 2.3f;
        wave.phaseOffset = index * 0.9f;
        wave.topEdgeStart = 0.78f;
        wave.bottomEdgeEnd = 0.22f;
        wave.sideEdgeWidth = 0.04f;

        // Left Keycap Tag Box
        var keyImg = CreateRectPanel(go.transform, "KeyBadge", new Vector2(0.036f, 0.22f), new Vector2(0.130f, 0.78f), ColDarkTeal);
        keyImg.raycastTarget = false;
        var keyTxt = PixelUIKit.CreatePixelLabel(keyImg.transform, "KeyLbl", tagText, Vector2.zero, Vector2.one, 17, accentColor, TextAnchor.MiddleCenter, true);

        // Text Block inside center-left safe area
        var titleTxt = PixelUIKit.CreatePixelLabel(go.transform, "Title", title, new Vector2(0.148f, 0.57f), new Vector2(0.765f, 0.87f), 22, Color.white, TextAnchor.MiddleLeft, false);
        var statsTxt = PixelUIKit.CreatePixelLabel(go.transform, "Stats", statsLine, new Vector2(0.148f, 0.37f), new Vector2(0.765f, 0.58f), 14, accentColor, TextAnchor.MiddleLeft, true);
        var descTxt = PixelUIKit.CreatePixelLabel(go.transform, "Desc", desc, new Vector2(0.148f, 0.13f), new Vector2(0.765f, 0.37f), 14, new Color(0.78f, 0.88f, 0.96f, 0.95f), TextAnchor.MiddleLeft, true);

        // Right Action / Status Label
        var actionTxt = PixelUIKit.CreatePixelLabel(go.transform, "Action", "PILIH >>", new Vector2(0.775f, 0.22f), new Vector2(0.955f, 0.78f), 19, ColElectricCyan, TextAnchor.MiddleCenter, false);

        var btn = go.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = bgImg;
        int capturedIdx = index;
        btn.onClick.AddListener(() => SelectModifier(type));

        var trigger = go.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => FocusRow(capturedIdx, playSound: true));
        trigger.triggers.Add(enter);

        _rows.Add(new ProtocolRowEntry
        {
            Index = index,
            ModType = type,
            Rt = rt,
            BgImg = bgImg,
            KeycapImg = keyImg,
            KeycapTxt = keyTxt,
            TitleTxt = titleTxt,
            StatsTxt = statsTxt,
            DescTxt = descTxt,
            ActionTxt = actionTxt,
            Wave = wave,
            AccentColor = accentColor,
            BaseAnchorMin = aMin,
            BaseAnchorMax = aMax
        });
    }

    private void FocusRow(int index, bool playSound)
    {
        if (_rows.Count == 0) return;
        int clamped = Mathf.Clamp(index, 0, _rows.Count - 1);
        bool changed = _focusedIndex != clamped;
        _focusedIndex = clamped;

        if (playSound && changed && Application.isPlaying)
        {
            AudioManager.PlayUIClick();
        }

        RefreshStatus(instant: false);
    }

    private void SelectModifier(PacketModifierType type)
    {
        var pim = PacketIntegrityManager.Ensure();
        pim.SetModifier(type);
        RefreshStatus(instant: false);
        AudioManager.PlayCollect();
        Hide();
    }

    private void RefreshStatus(bool instant = true)
    {
        var pim = PacketIntegrityManager.Instance;
        PacketModifierType activeType = (pim != null && pim.ActiveModifier != null)
            ? pim.ActiveModifier.type
            : PacketModifierType.StandardIPv4;

        if (_statusText != null)
        {
            string protoName = (pim != null && pim.ActiveModifier != null)
                ? pim.ActiveModifier.protocolName
                : "IPv4 / TCP PROTOCOL";
            _statusText.text = $"AKTIF // {protoName}";
        }

        for (int i = 0; i < _rows.Count; i++)
        {
            var r = _rows[i];
            if (r == null || r.BgImg == null) continue;
            bool isFocused = (i == _focusedIndex);
            bool isActive = (r.ModType == activeType);

            if (isFocused)
            {
                r.BgImg.sprite = _sprRowHover ?? _sprRowNormal;
                if (r.TitleTxt != null) r.TitleTxt.color = ColInkDark;
                if (r.StatsTxt != null) r.StatsTxt.color = ColCrimsonPink;
                if (r.DescTxt != null) r.DescTxt.color = new Color32(25, 42, 62, 255);
                if (r.KeycapImg != null) r.KeycapImg.color = ColCrimsonPink;
                if (r.KeycapTxt != null) r.KeycapTxt.color = Color.white;
                if (r.ActionTxt != null)
                {
                    r.ActionTxt.text = isActive ? "AKTIF [✓]" : "AKTIFKAN >>";
                    r.ActionTxt.color = isActive ? ColDarkTeal : ColCrimsonPink;
                }
                if (r.Wave != null) r.Wave.SetWaveIntensity(4.6f, 2.4f, 4.8f);
            }
            else if (isActive)
            {
                r.BgImg.sprite = _sprRowActive ?? _sprRowNormal;
                if (r.TitleTxt != null) r.TitleTxt.color = ColNeonMint;
                if (r.StatsTxt != null) r.StatsTxt.color = ColElectricCyan;
                if (r.DescTxt != null) r.DescTxt.color = new Color(0.84f, 0.96f, 1f, 0.95f);
                if (r.KeycapImg != null) r.KeycapImg.color = ColNeonMint;
                if (r.KeycapTxt != null) r.KeycapTxt.color = ColInkDark;
                if (r.ActionTxt != null)
                {
                    r.ActionTxt.text = "AKTIF [✓]";
                    r.ActionTxt.color = ColNeonMint;
                }
                if (r.Wave != null) r.Wave.SetWaveIntensity(2.8f, 1.5f, 3.0f);
            }
            else
            {
                r.BgImg.sprite = _sprRowNormal;
                if (r.TitleTxt != null) r.TitleTxt.color = Color.white;
                if (r.StatsTxt != null) r.StatsTxt.color = r.AccentColor;
                if (r.DescTxt != null) r.DescTxt.color = new Color(0.76f, 0.88f, 0.96f, 0.92f);
                if (r.KeycapImg != null) r.KeycapImg.color = ColDarkTeal;
                if (r.KeycapTxt != null) r.KeycapTxt.color = r.AccentColor;
                if (r.ActionTxt != null)
                {
                    r.ActionTxt.text = "PILIH >>";
                    r.ActionTxt.color = ColElectricCyan;
                }
                if (r.Wave != null) r.Wave.SetWaveIntensity(2.0f, 1.2f, 2.3f);
            }

            if (instant && r.Rt != null)
            {
                r.CurrentSlide = isFocused ? -0.008f : 0f;
                r.CurrentScale = isFocused ? 1.018f : 1f;
                r.Rt.anchorMin = r.BaseAnchorMin + new Vector2(r.CurrentSlide, 0f);
                r.Rt.anchorMax = r.BaseAnchorMax + new Vector2(r.CurrentSlide, 0f);
                r.Rt.localScale = new Vector3(r.CurrentScale, r.CurrentScale, 1f);
            }
        }
    }

    public static void Show()
    {
        var ui = Ensure();
        EnsureEventSystem();
        ui._canvas.enabled = true;

        var pim = PacketIntegrityManager.Instance;
        PacketModifierType cur = (pim != null && pim.ActiveModifier != null)
            ? pim.ActiveModifier.type
            : PacketModifierType.StandardIPv4;
        for (int i = 0; i < ui._rows.Count; i++)
        {
            if (ui._rows[i].ModType == cur) { ui._focusedIndex = i; break; }
        }

        ui.RefreshStatus(instant: true);
        if (Application.isPlaying)
        {
            AudioManager.PlayUIOpen();
            if (ui._popCoroutine != null) ui.StopCoroutine(ui._popCoroutine);
            ui._popCoroutine = ui.StartCoroutine(ui.AnimateOpenPopIn());
        }
        Time.timeScale = 0f;
    }

    public static void Hide()
    {
        if (Instance != null)
        {
            if (Instance._popCoroutine != null)
            {
                Instance.StopCoroutine(Instance._popCoroutine);
                Instance._popCoroutine = null;
            }
            Instance._canvas.enabled = false;
            Time.timeScale = 1f;
        }
    }

    private IEnumerator AnimateOpenPopIn()
    {
        if (_panelRt == null || _canvasGroup == null) yield break;
        const float duration = 0.20f;
        float elapsed = 0f;
        _canvasGroup.alpha = 0f;
        _panelRt.localScale = new Vector3(0.88f, 0.88f, 1f);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float s = 1f + c3 * Mathf.Pow(t - 1f, 3) + c1 * Mathf.Pow(t - 1f, 2);
            _canvasGroup.alpha = Mathf.Clamp01(t * 1.6f);
            float sc = Mathf.LerpUnclamped(0.88f, 1f, s);
            _panelRt.localScale = new Vector3(sc, sc, 1f);
            yield return null;
        }

        _canvasGroup.alpha = 1f;
        _panelRt.localScale = Vector3.one;
        _popCoroutine = null;
    }

    private void Update()
    {
        if (_canvas == null || !_canvas.enabled) return;

        float dt = Time.unscaledDeltaTime;

        if (_discRt != null)
        {
            _discRt.Rotate(0f, 0f, -10f * dt);
        }

        for (int i = 0; i < _rows.Count; i++)
        {
            var r = _rows[i];
            if (r == null || r.Rt == null) continue;
            bool isFocused = (i == _focusedIndex);
            r.CurrentSlide = Mathf.Lerp(r.CurrentSlide, isFocused ? -0.008f : 0f, 18f * dt);
            r.CurrentScale = Mathf.Lerp(r.CurrentScale, isFocused ? 1.018f : 1.0f, 18f * dt);
            r.Rt.anchorMin = r.BaseAnchorMin + new Vector2(r.CurrentSlide, 0f);
            r.Rt.anchorMax = r.BaseAnchorMax + new Vector2(r.CurrentSlide, 0f);
            r.Rt.localScale = new Vector3(r.CurrentScale, r.CurrentScale, 1f);
        }

        if (_rows.Count > 0)
        {
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            {
                FocusRow((_focusedIndex + 1) % _rows.Count, playSound: true);
            }
            else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            {
                FocusRow((_focusedIndex - 1 + _rows.Count) % _rows.Count, playSound: true);
            }
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            {
                SelectModifier(_rows[_focusedIndex].ModType);
                return;
            }
        }

        for (int i = 0; i < _rows.Count && i < 4; i++)
        {
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
            {
                SelectModifier(_rows[i].ModType);
                return;
            }
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            AudioManager.PlayUIClick();
            Hide();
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

    private static Image CreateRectPanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    private static Image CreateSpriteImage(Transform parent, string name, Sprite sprite, Vector2 aMin, Vector2 aMax, Color tint)
    {
        var img = CreateRectPanel(parent, name, aMin, aMax, tint);
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        if (FindAnyObjectByType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        go.hideFlags = HideFlags.DontSave;
    }
}
