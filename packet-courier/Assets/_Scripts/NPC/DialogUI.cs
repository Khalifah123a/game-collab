using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Hand-Drawn Cyberpunk Dialogue UI showcasing UI_UX/Dialogue/Dialog_Box,
/// overlapping jagged Info_2 speaker nameplate, framed speaker portrait,
/// and hand-drawn Dialog_Choice / Dialog_Choice_Hover choice cards.
/// Preserves all public members &amp; callbacks for NPC_Base, quests, and tests.
/// </summary>
[DefaultExecutionOrder(200)]
public class DialogUI : MonoBehaviour
{
    public static DialogUI Instance { get; private set; }

    /// <summary>Static guard so only one interaction is ever active at a time.</summary>
    public static bool IsOpen => Instance != null && Instance._isOpen;

    private static readonly Color ColInkDark = new Color32(0, 22, 34, 255);
    private static readonly Color ColElectricCyan = new Color32(0, 217, 255, 255);
    private static readonly Color ColNeonMint = new Color32(54, 245, 155, 255);

    [Header("Style")]
    public int speakerFontSize = 24;
    public int bodyFontSize = 22;
    public int choiceFontSize = 19;
    [Range(1, 6)] public int maxChoices = 4;

    public int ChoiceCount => _isOpen ? _choiceCount : 0;
    public string SpeakerText => _speaker != null ? _speaker.text : string.Empty;
    public string BodyText => _body != null ? _body.text : string.Empty;
    public object Owner => _owner;

    private readonly List<Button> _buttons = new List<Button>();
    private readonly List<Text> _buttonLabels = new List<Text>();
    private readonly List<Image> _buttonImgs = new List<Image>();

    private RectTransform _panel;
    private CanvasGroup _panelCanvasGroup;
    private Image _portraitImg;
    private Text _speaker;
    private Text _body;
    private Text _statusTag;
    private Text _dismissHint;

    private Sprite _sprChoiceNormal;
    private Sprite _sprChoiceHover;

    private bool _isOpen;
    private int _choiceCount;
    private int _selected = -1;
    private Action<int> _onChoose;
    private object _owner;
    private PlayerController _held;
    private float _openAnimElapsed = 1f;

    public static DialogUI Ensure()
    {
        if (Instance != null) return Instance;
        return new GameObject("Dialog_Canvas").AddComponent<DialogUI>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildCanvas();
        _panel.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Opens the panel. Returns false when another dialog already holds the screen.</summary>
    public bool Show(string speaker, string[] lines, string[] labels, Action<int> onChoice, object owner = null)
    {
        if (IsOpen) return false;
        _onChoose = onChoice;
        _owner = owner;
        _selected = -1;
        _speaker.text = string.IsNullOrEmpty(speaker) ? "UNKNOWN SOURCE" : speaker.ToUpperInvariant();
        _body.text = string.Join("\n", lines ?? new string[0]);
        _choiceCount = Mathf.Min(labels != null ? labels.Length : 0, maxChoices);

        for (int i = 0; i < _choiceCount; i++)
            _buttonLabels[i].text = $"{i + 1}.  {labels[i]}";

        if (_portraitImg != null)
        {
            string up = _speaker.text;
            bool isTerm = up.Contains("TERMINAL") || up.Contains("BOARD") || up.Contains("QUIZ") || up.Contains("SYSTEM");
            bool isCourier = up.Contains("COURIER") || up.Contains("KURIR");
            Sprite courierSpr = Resources.Load<Sprite>("UI_UX/Loading/Chibi_Loading_1");

            if (isTerm)
                _portraitImg.sprite = PixelUIKit.GetIcon("terminal");
            else if (isCourier && courierSpr != null)
                _portraitImg.sprite = courierSpr;
            else
                _portraitImg.sprite = CyberOpeningAndTutorialUI.GetOperatorPortraitSprite();
        }

        if (_dismissHint != null)
        {
            _dismissHint.gameObject.SetActive(_choiceCount == 0);
        }

        LayoutChoices();
        _panel.gameObject.SetActive(true);
        _openAnimElapsed = 0f;
        if (_panelCanvasGroup != null) _panelCanvasGroup.alpha = 0f;
        _panel.anchoredPosition = new Vector2(0f, -28f);

        _isOpen = true;
        Freeze();
        AudioManager.PlayNPCTalk();
        AudioManager.SetMuffled(true);
        return true;
    }

    public void Close()
    {
        if (!_isOpen) return;
        _isOpen = false;
        _choiceCount = 0;
        _selected = -1;
        _onChoose = null;
        _owner = null;
        _panel.gameObject.SetActive(false);
        Release();
        AudioManager.SetMuffled(false);
    }

    public void CloseIfOwner(object owner)
    {
        if (_isOpen && _owner == owner) Close();
    }

    public string ChoiceLabel(int index) => index >= 0 && index < _choiceCount ? _buttonLabels[index].text : string.Empty;

    /// <summary>Highlights a choice without committing it (keyboard navigation).</summary>
    public void SelectChoice(int index)
    {
        if (!_isOpen || index < 0 || index >= _choiceCount) return;
        _selected = index;
        for (int i = 0; i < _buttons.Count; i++) TintChoice(i, i == index);
    }

    /// <summary>Submit/Enter: commits the highlighted choice, or dismisses a choice-less line.</summary>
    public void CommitSelected()
    {
        if (!_isOpen) return;
        if (_choiceCount == 0) { Close(); return; }
        Choose(_selected >= 0 ? _selected : 0);
    }

    /// <summary>Commits a choice by index. Shared by the keyboard and the choice buttons.</summary>
    public void Choose(int index)
    {
        if (!_isOpen || index < 0) return;
        AudioManager.PlayUIClick();
        var callback = _onChoose;
        Close();
        callback?.Invoke(index);
    }

    /// <summary>Mouse / touch entry point: routes through the real Button so uGUI handles the pointer.</summary>
    public void ClickChoice(int index)
    {
        if (!_isOpen || index < 0 || index >= _choiceCount) return;
        _buttons[index].onClick.Invoke();
    }

    private void Update()
    {
        if (!_isOpen) return;

        // Smooth 0.16s slide-up + fade-in reveal on open
        if (_openAnimElapsed < 0.16f && _panel != null)
        {
            _openAnimElapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(_openAnimElapsed / 0.16f);
            float easeOut = 1f - (1f - u) * (1f - u);
            if (_panelCanvasGroup != null) _panelCanvasGroup.alpha = easeOut;
            _panel.anchoredPosition = new Vector2(0f, Mathf.Lerp(-28f, 0f, easeOut));
        }
        else if (_panel != null)
        {
            if (_panelCanvasGroup != null) _panelCanvasGroup.alpha = 1f;
            _panel.anchoredPosition = Vector2.zero;
        }

        // Gentle pulse on dismiss hint when there are no choices
        if (_dismissHint != null && _dismissHint.gameObject.activeSelf)
        {
            Color hc = _dismissHint.color;
            hc.a = 0.60f + 0.40f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.2f));
            _dismissHint.color = hc;
        }

        var input = InputManager.Instance;
        if (input != null)
        {
            input.ConsumeInteract();
            input.ConsumeAttack();
        }
        for (int i = 0; i < _choiceCount && i < 9; i++)
        {
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
            {
                SelectChoice(i);
                Choose(i);
                return;
            }
        }
        if (_choiceCount > 0)
        {
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            {
                SelectChoice((_selected + 1) % _choiceCount);
                AudioManager.PlayUIClick();
            }
            else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            {
                SelectChoice(_selected <= 0 ? _choiceCount - 1 : _selected - 1);
                AudioManager.PlayUIClick();
            }
        }
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
        {
            CommitSelected();
        }
    }

    private void Freeze()
    {
        _held = FindAnyObjectByType<PlayerController>();
        if (_held != null)
        {
            _held.isFrozen = true;
            var body = _held.GetComponent<Rigidbody2D>();
            if (body != null) body.linearVelocity = Vector2.zero;
        }
        InputManager.Instance?.ConsumeAttack();
    }

    private void Release()
    {
        if (_held != null) _held.isFrozen = false;
        _held = null;
        InputManager.Instance?.ConsumeAttack();
    }

    private void LayoutChoices()
    {
        if (_body != null)
        {
            var bodyRt = _body.GetComponent<RectTransform>();
            if (bodyRt != null)
            {
                bodyRt.anchorMin = new Vector2(0.195f, _choiceCount > 0 ? 0.48f : 0.20f);
                bodyRt.anchorMax = new Vector2(0.955f, 0.82f);
                bodyRt.offsetMin = Vector2.zero;
                bodyRt.offsetMax = Vector2.zero;
            }
        }

        int count = Mathf.Max(1, _choiceCount);
        float slot = 1f / count;
        for (int i = 0; i < _buttons.Count; i++)
        {
            var rt = _buttons[i].GetComponent<RectTransform>();
            float yTop = 1f - i * slot;
            float yBot = 1f - (i + 1) * slot;

            rt.anchorMin = new Vector2(0f, yBot);
            rt.anchorMax = new Vector2(1f, yTop);
            rt.offsetMin = new Vector2(0f, 3f);
            rt.offsetMax = new Vector2(0f, -3f);

            _buttons[i].gameObject.SetActive(i < _choiceCount);
            TintChoice(i, i == _selected);
        }
    }

    private void TintChoice(int index, bool selected)
    {
        if (index < 0 || index >= _buttonImgs.Count) return;
        var img = _buttonImgs[index];
        if (img == null) return;

        if (selected)
        {
            img.sprite = _sprChoiceHover
                         ?? PixelUIKit.GetSteppedSprite("btn_dlg_h_fb", 48, 32, Color.white, ColElectricCyan, PixelUIKit.Crimson, 2);
            if (index < _buttonLabels.Count && _buttonLabels[index] != null)
                _buttonLabels[index].color = ColInkDark;
        }
        else
        {
            img.sprite = _sprChoiceNormal
                         ?? PixelUIKit.GetSteppedSprite("btn_dlg_n_fb", 48, 32, new Color32(12, 20, 32, 242), ColElectricCyan, Color.black, 2);
            if (index < _buttonLabels.Count && _buttonLabels[index] != null)
                _buttonLabels[index].color = Color.white;
        }
    }

    private void BuildCanvas()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();
        EnsureEventSystem();

        // Load UI_UX/Dialogue & MainMenu Info_2 assets
        var sprDialogBox = Resources.Load<Sprite>("UI_UX/Dialogue/Dialog_Box");
        var sprInfo2 = Resources.Load<Sprite>("UI_UX/MainMenu/Info_2");
        _sprChoiceNormal = Resources.Load<Sprite>("UI_UX/Dialogue/Dialog_Choice");
        _sprChoiceHover = Resources.Load<Sprite>("UI_UX/Dialogue/Dialog_Choice_Hover");

        // Lower-third Dialogue Panel WITHOUT RectMask2D so wavy cyan borders & overlapping ribbon stay unclipped
        _panel = Stretch("DialogPanel", transform, new Vector2(0.075f, 0.032f), new Vector2(0.925f, 0.425f));
        _panelCanvasGroup = _panel.gameObject.AddComponent<CanvasGroup>();

        var boxImg = Stretch("DialogBoxFrame", _panel, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
        boxImg.sprite = sprDialogBox
                        ?? PixelUIKit.GetSteppedSprite("dlg_box_fb", 64, 64, new Color32(14, 16, 20, 244), ColElectricCyan, Color.black, 4, 12);
        boxImg.preserveAspect = false;
        boxImg.color = Color.white;
        boxImg.raycastTarget = true;

        var boxWave = boxImg.gameObject.AddComponent<UIWaterWaveEffect>();
        boxWave.edgeOnly = true;
        boxWave.segmentsX = 28;
        boxWave.segmentsY = 8;
        boxWave.amplitudeY = 2.4f;
        boxWave.amplitudeX = 1.6f;
        boxWave.frequencyX = 14f;
        boxWave.frequencyY = 6.5f;
        boxWave.waveSpeed = 2.4f;
        boxWave.phaseOffset = 0.5f;
        boxWave.topEdgeStart = 0.90f;
        boxWave.bottomEdgeEnd = 0.10f;
        boxWave.sideEdgeWidth = 0.04f;

        // Top-Right Status Tag inside Dialog_Box
        _statusTag = Label("StatusTag", _panel, new Vector2(0.62f, 0.84f), new Vector2(0.955f, 0.94f), 14, TextAnchor.MiddleRight, true);
        _statusTag.text = "// COMMS LINK [ACTIVE]";
        _statusTag.color = ColElectricCyan;

        // Framed Speaker Portrait on Left Interior
        var portBox = Stretch("PortraitFrame", _panel, new Vector2(0.038f, 0.12f), new Vector2(0.175f, 0.82f));
        PixelUIKit.CreateSteppedPanel(
            portBox,
            "PortraitBg",
            Vector2.zero,
            Vector2.one,
            new Color32(0, 42, 58, 250),
            ColElectricCyan,
            new Color32(0, 14, 22, 255),
            3);
        var portAccent = Stretch("PortraitBottomAccent", portBox, new Vector2(0.06f, 0.03f), new Vector2(0.94f, 0.065f)).gameObject.AddComponent<Image>();
        portAccent.color = ColElectricCyan;
        portAccent.raycastTarget = false;

        var portArt = Stretch("PortraitArt", portBox, new Vector2(0.08f, 0.10f), new Vector2(0.92f, 0.92f));
        _portraitImg = portArt.gameObject.AddComponent<Image>();
        _portraitImg.sprite = CyberOpeningAndTutorialUI.GetOperatorPortraitSprite();
        _portraitImg.preserveAspect = true;
        _portraitImg.raycastTarget = false;

        // Dialogue Body inside safe interior
        _body = Label("Body", _panel, new Vector2(0.195f, 0.48f), new Vector2(0.955f, 0.82f), bodyFontSize, TextAnchor.UpperLeft, true);
        _body.color = Color.white;
        _body.lineSpacing = 1.20f;

        _dismissHint = Label("DismissHint", _panel, new Vector2(0.55f, 0.07f), new Vector2(0.955f, 0.19f), 16, TextAnchor.MiddleRight, true);
        _dismissHint.text = "[SPACE / ENTER] LANJUT >>";
        _dismissHint.color = ColNeonMint;
        _dismissHint.gameObject.SetActive(false);

        // Choices Container aligned right of Portrait
        var choices = Stretch("Choices", _panel, new Vector2(0.195f, 0.08f), new Vector2(0.955f, 0.44f));
        for (int i = 0; i < maxChoices; i++)
        {
            _buttons.Add(BuildChoiceButton(i, choices));
        }

        // Overlapping Jagged Speaker Nameplate Ribbon (Info_2) placed LAST so it overlaps cleanly above Dialog_Box!
        var ribbonRt = Stretch("SpeakerRibbon_Info_2", _panel, new Vector2(0.025f, 0.890f), new Vector2(0.435f, 1.075f));
        var ribbonImg = ribbonRt.gameObject.AddComponent<Image>();
        ribbonImg.sprite = sprInfo2
                           ?? PixelUIKit.GetSteppedSprite("dlg_ribbon_fb", 64, 32, Color.white, ColElectricCyan, Color.black, 3, 8);
        ribbonImg.preserveAspect = false;
        ribbonImg.color = Color.white;
        ribbonImg.raycastTarget = false;

        var ribWave = ribbonImg.gameObject.AddComponent<UIWaterWaveEffect>();
        ribWave.edgeOnly = true;
        ribWave.segmentsX = 24;
        ribWave.segmentsY = 6;
        ribWave.amplitudeY = 2.2f;
        ribWave.amplitudeX = 1.4f;
        ribWave.frequencyX = 13f;
        ribWave.frequencyY = 6f;
        ribWave.waveSpeed = 2.4f;
        ribWave.phaseOffset = 1.6f;
        ribWave.topEdgeStart = 0.78f;
        ribWave.bottomEdgeEnd = 0.22f;
        ribWave.sideEdgeWidth = 0.05f;

        var iconImg = Stretch("SpeakerIcon", ribbonRt, new Vector2(0.100f, 0.30f), new Vector2(0.175f, 0.78f)).gameObject.AddComponent<Image>();
        iconImg.sprite = PixelUIKit.GetIcon("terminal");
        iconImg.color = ColInkDark;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        _speaker = Label("Speaker", ribbonRt, new Vector2(0.195f, 0.24f), new Vector2(0.895f, 0.84f), speakerFontSize, TextAnchor.MiddleLeft, false);
        _speaker.fontStyle = FontStyle.Bold;
        _speaker.color = ColInkDark;
    }

    private Button BuildChoiceButton(int index, Transform parent)
    {
        var rt = Stretch("Choice_" + (index + 1), parent, Vector2.zero, Vector2.one);
        var image = rt.gameObject.AddComponent<Image>();
        image.sprite = _sprChoiceNormal
                       ?? PixelUIKit.GetSteppedSprite("btn_dlg_n_fb", 48, 32, new Color32(12, 20, 32, 242), ColElectricCyan, Color.black, 2);
        image.preserveAspect = false;
        image.color = Color.white;
        _buttonImgs.Add(image);

        var button = rt.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = image;
        int captured = index;
        button.onClick.AddListener(() => Choose(captured));

        var label = Label("Label", rt, new Vector2(0.045f, 0.14f), new Vector2(0.955f, 0.86f), choiceFontSize, TextAnchor.MiddleLeft, true);
        label.color = Color.white;
        _buttonLabels.Add(label);

        var trigger = rt.gameObject.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => SelectChoice(captured));
        trigger.triggers.Add(enter);

        return button;
    }

    private static RectTransform Stretch(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return rt;
    }

    private static Text Label(string name, Transform parent, Vector2 min, Vector2 max, int fontSize, TextAnchor anchor, bool mono)
    {
        var text = Stretch(name, parent, min, max).gameObject.AddComponent<Text>();
        text.font = mono ? PixelUIKit.GetMonoFont() : PixelUIKit.GetDisplayFont();
        text.fontSize = fontSize;
        text.alignment = anchor;
        text.color = Color.white;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Max(10, fontSize - 6);
        text.resizeTextMaxSize = fontSize;
        return text;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        go.hideFlags = HideFlags.DontSave;
    }
}
