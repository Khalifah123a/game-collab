using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Hand-Inked Cyberpunk Overclock Terminal UI ("CHIP SKILL // OVERCLOCK") unified with
/// ShopUI & the CARRY IT OUT identity: Dialog_Box outer frame, overlapping Info_2 ribbon,
/// animated Chibi + Chip Inspector sidebar, edge-only UIWaterWaveEffect borders,
/// 2x4 jagged Shop_Card / Shop_Card_Hover modules, and stark-white hover inversion.
/// Preserves all public APIs & GameManagerOverclockWallet.
/// </summary>
public class OverclockUI : MonoBehaviour
{
    public static OverclockUI Instance { get; private set; }
    public bool IsOpen => _isOpen;
    public static bool IsOverclockOpen => Instance != null && Instance._isOpen;

    private static readonly Color ColInkDark = new Color32(0, 22, 34, 255);
    private static readonly Color ColDarkTeal = new Color32(0, 47, 64, 255);
    private static readonly Color ColElectricCyan = new Color32(0, 217, 255, 255);
    private static readonly Color ColCrimsonPink = new Color32(255, 0, 66, 255);
    private static readonly Color ColNeonMint = new Color32(54, 245, 155, 255);
    private static readonly Color ColAmber = new Color32(255, 154, 46, 255);

    private class ChipCardEntry
    {
        public int Index;
        public RectTransform Rt;
        public Image BgImg;
        public Text KeycapTxt;
        public Text CategoryTxt;
        public Text TitleTxt;
        public Text DescTxt;
        public Text LevelTxt;
        public RectTransform BarFillRt;
        public Image BarFillImg;
        public Image PriceBadgeImg;
        public Text PriceTxt;
        public Text ActionTxt;
        public UIWaterWaveEffect Wave;
        public Color ThemeColor;
        public bool Maxed;
        public bool Afford;
        public float CurrentScale = 1f;
    }

    private bool _isOpen;
    private object _owner;
    private PlayerController _held;

    private Canvas _canvas;
    private CanvasGroup _canvasGroup;
    private RectTransform _panelRt;
    private RectTransform _discRt;
    private Text _balanceText;
    private Text _footerHint;

    // Left Sidebar Chip Inspector fields
    private Text _inspCountText;
    private Text _inspCatText;
    private Text _inspTitleText;
    private Text _inspEffectText;
    private Text _inspHintText;
    private Image _inspBarImg;

    private readonly List<Button> _buttons = new List<Button>();
    private readonly List<ChipCardEntry> _cards = new List<ChipCardEntry>();
    private int _selectedIndex;

    // Cached UI_UX Sprites (identical aesthetic family to ShopUI)
    private Sprite _sprDialogBox;
    private Sprite _sprInfo1;
    private Sprite _sprInfo2;
    private Sprite _sprFooter;
    private Sprite _sprSpinningDisc;
    private Sprite _sprBtn1;
    private Sprite _sprBtn1Hover;
    private Sprite _sprBtn3;
    private Sprite _sprBtn3Hover;
    private Sprite _sprCardNormal;
    private Sprite _sprCardHover;
    private Sprite _sprPriceAfford;
    private Sprite _sprPriceLocked;
    private Sprite _sprPriceMaxed;

    private readonly GameManagerOverclockWallet _wallet = new GameManagerOverclockWallet();
    private Coroutine _animCoroutine;

    private static readonly string[] CardCategories = {
        "MOBILITAS // LOMPAT",
        "ARMAMENT // TEMBAK",
        "DEFENSE // PARRY",
        "COMBAT // SERANG",
        "MOBILITAS // DASH",
        "UTILITY // MAGNET",
        "CORE // STAMINA",
        "RESERVE // DARURAT"
    };

    private static readonly Color[] CardColors = {
        new Color32(0, 217, 255, 255),   // 0: Triple Jump (Cyan)
        new Color32(255, 154, 46, 255),  // 1: Cyber Blaster (Amber)
        new Color32(255, 154, 46, 255),  // 2: Nano Parry (Amber)
        new Color32(255, 0, 66, 255),    // 3: Core Damage (Crimson)
        new Color32(0, 217, 255, 255),   // 4: Phase Dash (Cyan)
        new Color32(54, 245, 155, 255),  // 5: Magnetic Pull (Mint)
        new Color32(54, 245, 155, 255),  // 6: Turbo Battery (Mint)
        new Color32(54, 245, 155, 255)   // 7: Emergency Buffer (Mint)
    };

    public static OverclockUI Ensure()
    {
        if (Instance != null) return Instance;
        return new GameObject("Overclock_Canvas").AddComponent<OverclockUI>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        LoadAssets();
        BuildCanvas();
        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void LoadAssets()
    {
        _sprDialogBox = Resources.Load<Sprite>("UI_UX/Dialogue/Dialog_Box");
        _sprInfo1 = Resources.Load<Sprite>("UI_UX/MainMenu/Info_1");
        _sprInfo2 = Resources.Load<Sprite>("UI_UX/MainMenu/Info_2");
        _sprFooter = Resources.Load<Sprite>("UI_UX/MainMenu/Footer");
        _sprSpinningDisc = Resources.Load<Sprite>("UI_UX/MainMenu/Spinning_Disc");
        _sprBtn1 = Resources.Load<Sprite>("UI_UX/MainMenu/Button_1");
        _sprBtn1Hover = Resources.Load<Sprite>("UI_UX/MainMenu/Button_1_Hover");
        _sprBtn3 = Resources.Load<Sprite>("UI_UX/MainMenu/Button_3");
        _sprBtn3Hover = Resources.Load<Sprite>("UI_UX/MainMenu/Button_3_Hover");
        _sprCardNormal = Resources.Load<Sprite>("UI_UX/ShopProtocol/Shop_Card");
        _sprCardHover = Resources.Load<Sprite>("UI_UX/ShopProtocol/Shop_Card_Hover");
        _sprPriceAfford = Resources.Load<Sprite>("UI_UX/ShopProtocol/Shop_PriceTag_Afford");
        _sprPriceLocked = Resources.Load<Sprite>("UI_UX/ShopProtocol/Shop_PriceTag_Locked");
        _sprPriceMaxed = Resources.Load<Sprite>("UI_UX/ShopProtocol/Shop_PriceTag_Maxed");
    }

    public void Open(object owner = null)
    {
        if (_isOpen) return;
        if (DialogUI.IsOpen) return;

        EnsureEventSystem();
        _owner = owner;
        _isOpen = true;
        gameObject.SetActive(true);
        Freeze();
        Refresh();
        SelectCard(_selectedIndex, playSound: false);
        AudioManager.PlayUIOpen();
        AudioManager.SetMuffled(true);

        if (_animCoroutine != null) StopCoroutine(_animCoroutine);
        _animCoroutine = StartCoroutine(AnimateOpen());
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        if (FindAnyObjectByType<EventSystem>() != null) return;
        var esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<StandaloneInputModule>();
    }

    public void SwitchToHardwareShop()
    {
        object savedOwner = _owner;
        if (!_isOpen) return;
        _isOpen = false;
        _owner = null;
        Release();
        if (_animCoroutine != null)
        {
            StopCoroutine(_animCoroutine);
            _animCoroutine = null;
        }
        gameObject.SetActive(false);
        ShopUI.Ensure().Open(savedOwner);
    }

    public void Close()
    {
        if (!_isOpen) return;
        _isOpen = false;
        _owner = null;
        Release();
        AudioManager.SetMuffled(false);

        if (_animCoroutine != null) StopCoroutine(_animCoroutine);
        _animCoroutine = StartCoroutine(AnimateClose());
    }

    public void CloseIfOwner(object owner)
    {
        if (_isOpen && _owner == owner) Close();
    }

    private IEnumerator AnimateOpen()
    {
        float duration = 0.22f;
        float elapsed = 0f;
        _canvasGroup.alpha = 0f;
        _panelRt.localScale = new Vector3(0.94f, 0.94f, 1f);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            _canvasGroup.alpha = ease;
            _panelRt.localScale = Vector3.LerpUnclamped(new Vector3(0.94f, 0.94f, 1f), Vector3.one, ease);
            yield return null;
        }

        _canvasGroup.alpha = 1f;
        _panelRt.localScale = Vector3.one;
        _animCoroutine = null;
    }

    private IEnumerator AnimateClose()
    {
        float duration = 0.14f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            _canvasGroup.alpha = 1f - t;
            _panelRt.localScale = Vector3.Lerp(Vector3.one, new Vector3(0.95f, 0.95f, 1f), t);
            yield return null;
        }

        gameObject.SetActive(false);
        _animCoroutine = null;
    }

    public void TryBuy(int index)
    {
        if (index < 0 || index >= OverclockCatalog.Entries.Length) return;
        SelectCard(index, playSound: false);

        var entry = OverclockCatalog.Entries[index];
        var result = OverclockCatalog.Buy(_wallet, entry);

        if (result == PurchaseResult.Success)
        {
            AudioManager.PlayUIClick();
            AudioManager.Play("sfx_collect", 0.9f, 1.25f);
            FindAnyObjectByType<PlayerController>()?.RefreshUpgradedStats();
            Refresh();
            if (_footerHint != null)
            {
                _footerHint.text = $">> CHIP TERPASANG: {entry.Name.ToUpperInvariant()}";
                _footerHint.color = ColNeonMint;
            }
        }
        else if (result == PurchaseResult.InsufficientFunds)
        {
            AudioManager.PlayUIClick();
            StartCoroutine(FlashBalanceRed());
            if (_footerHint != null)
            {
                _footerHint.text = ">> DATA BITS TIDAK CUKUP UNTUK OVERCLOCK INI";
                _footerHint.color = ColCrimsonPink;
            }
        }
        else if (result == PurchaseResult.MaxLevel && _footerHint != null)
        {
            _footerHint.text = $">> {entry.Name.ToUpperInvariant()} SUDAH LEVEL MAKSIMAL";
            _footerHint.color = ColElectricCyan;
        }
    }

    private IEnumerator FlashBalanceRed()
    {
        if (_balanceText == null) yield break;
        Color orig = ColDarkTeal;
        _balanceText.color = ColCrimsonPink;
        yield return new WaitForSecondsRealtime(0.28f);
        if (_balanceText != null) _balanceText.color = orig;
    }

    public void Refresh()
    {
        var gm = GameManager.Instance;
        int balance = gm != null ? gm.AvailableDataBits : 0;
        if (_balanceText != null)
            _balanceText.text = $"{balance:N0} DB";

        int installedCount = 0;
        for (int i = 0; i < OverclockCatalog.Entries.Length && i < _cards.Count; i++)
        {
            var c = _cards[i];
            var entry = OverclockCatalog.Entries[i];
            int level = _wallet.GetLevel(i);
            int max = entry.MaxLevel;
            if (level > 0) installedCount++;
            int cost = OverclockCatalog.NextCost(_wallet, entry);
            bool maxed = level >= max;
            bool afford = !maxed && _wallet.CanAfford(cost);

            c.Maxed = maxed;
            c.Afford = afford;

            if (c.TitleTxt != null)
                c.TitleTxt.text = entry.Name.ToUpperInvariant();

            if (c.DescTxt != null)
                c.DescTxt.text = $"{entry.Effect} • {entry.ControlsHint}";

            if (c.LevelTxt != null)
            {
                if (maxed)
                    c.LevelTxt.text = $"LV {level}/{max} • MAKS";
                else if (afford)
                    c.LevelTxt.text = level > 0 ? $"LV {level}/{max} • SIAP" : $"LV {level}/{max} • AKTIFKAN";
                else
                    c.LevelTxt.text = $"LV {level}/{max} • BUTUH {cost} DB";
            }

            if (c.BarFillRt != null)
            {
                float frac = max > 0 ? Mathf.Clamp01((float)level / max) : 0f;
                c.BarFillRt.anchorMax = new Vector2(Mathf.Max(0.03f, frac), 1f);
            }

            if (c.PriceBadgeImg != null)
            {
                if (maxed && _sprPriceMaxed != null) c.PriceBadgeImg.sprite = _sprPriceMaxed;
                else if (afford && _sprPriceAfford != null) c.PriceBadgeImg.sprite = _sprPriceAfford;
                else if (_sprPriceLocked != null) c.PriceBadgeImg.sprite = _sprPriceLocked;
                else c.PriceBadgeImg.color = maxed ? ColDarkTeal : (afford ? ColElectricCyan : new Color32(42, 10, 20, 245));
            }

            if (c.PriceTxt != null)
            {
                c.PriceTxt.text = maxed ? "MAX" : $"{cost} DB";
                c.PriceTxt.color = maxed ? ColElectricCyan : (afford ? ColInkDark : Color.white);
            }

            if (c.ActionTxt != null)
            {
                c.ActionTxt.text = maxed ? "AKTIF" : (afford ? "PASANG >>" : "KUNCI");
                c.ActionTxt.color = maxed ? ColNeonMint : (afford ? ColDarkTeal : ColCrimsonPink);
            }

            ApplyCardVisualState(c, i == _selectedIndex);
        }

        if (_inspCountText != null)
            _inspCountText.text = $"CHIP AKTIF: {installedCount}/{OverclockCatalog.Entries.Length}";

        UpdateSelectedInspector(_selectedIndex);
    }

    private void SelectCard(int idx, bool playSound)
    {
        if (_cards.Count == 0) return;
        int clamped = Mathf.Clamp(idx, 0, _cards.Count - 1);
        if (playSound && _selectedIndex != clamped)
            AudioManager.PlayUIClick();
        _selectedIndex = clamped;

        for (int i = 0; i < _cards.Count; i++)
            ApplyCardVisualState(_cards[i], i == _selectedIndex);

        UpdateSelectedInspector(_selectedIndex);
    }

    private void UpdateSelectedInspector(int idx)
    {
        if (idx < 0 || idx >= OverclockCatalog.Entries.Length) return;
        var entry = OverclockCatalog.Entries[idx];
        Color theme = idx < CardColors.Length ? CardColors[idx] : ColElectricCyan;
        int level = _wallet.GetLevel(idx);

        if (_inspCatText != null)
        {
            _inspCatText.text = idx < CardCategories.Length ? CardCategories[idx] : "OVERCLOCK MODULE";
            _inspCatText.color = theme;
        }
        if (_inspTitleText != null)
            _inspTitleText.text = $"{entry.Name.ToUpperInvariant()}  (LV {level}/{entry.MaxLevel})";
        if (_inspEffectText != null)
            _inspEffectText.text = entry.Effect;
        if (_inspHintText != null)
            _inspHintText.text = $"KONTROL: {entry.ControlsHint}";
        if (_inspBarImg != null)
            _inspBarImg.color = theme;
    }

    private void ApplyCardVisualState(ChipCardEntry c, bool selected)
    {
        if (c.BgImg != null)
        {
            if (selected && _sprCardHover != null)
                c.BgImg.sprite = _sprCardHover;
            else if (!selected && _sprCardNormal != null)
                c.BgImg.sprite = _sprCardNormal;
            else
                c.BgImg.color = selected ? new Color32(246, 252, 255, 255) : new Color32(10, 22, 34, 245);
        }

        if (c.Wave != null)
        {
            c.Wave.amplitudeY = selected ? 3.2f : 1.8f;
            c.Wave.amplitudeX = selected ? 1.8f : 1.0f;
        }

        if (c.TitleTxt != null)
            c.TitleTxt.color = selected ? ColInkDark : Color.white;
        if (c.CategoryTxt != null)
            c.CategoryTxt.color = selected ? ColCrimsonPink : c.ThemeColor;
        if (c.DescTxt != null)
            c.DescTxt.color = selected ? ColDarkTeal : new Color(0.76f, 0.88f, 0.96f, 0.95f);
        if (c.LevelTxt != null)
        {
            if (selected)
                c.LevelTxt.color = c.Maxed ? ColDarkTeal : (c.Afford ? ColInkDark : ColCrimsonPink);
            else
                c.LevelTxt.color = c.Maxed ? ColElectricCyan : (c.Afford ? ColNeonMint : ColCrimsonPink);
        }
        if (c.BarFillImg != null)
            c.BarFillImg.color = selected ? ColCrimsonPink : c.ThemeColor;
    }

    private void Update()
    {
        if (!_isOpen) return;

        if (_discRt != null)
            _discRt.Rotate(0f, 0f, -12f * Time.unscaledDeltaTime);

        for (int i = 0; i < _cards.Count; i++)
        {
            var c = _cards[i];
            if (c.Rt == null) continue;
            float target = (i == _selectedIndex) ? 1.028f : 1f;
            c.CurrentScale = Mathf.Lerp(c.CurrentScale, target, Time.unscaledDeltaTime * 16f);
            c.Rt.localScale = new Vector3(c.CurrentScale, c.CurrentScale, 1f);
        }

        var input = InputManager.Instance;
        if (input != null)
        {
            input.ConsumeInteract();
            input.ConsumeAttack();
        }

        // Direct numeric shortcuts [1-8]
        for (int i = 0; i < OverclockCatalog.Entries.Length && i < 8; i++)
        {
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
            {
                TryBuy(i);
                return;
            }
        }

        if (_cards.Count > 0)
        {
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
                SelectCard((_selectedIndex + 1) % _cards.Count, playSound: true);
            else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
                SelectCard((_selectedIndex - 1 + _cards.Count) % _cards.Count, playSound: true);
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
                SelectCard((_selectedIndex + 2) % _cards.Count, playSound: true);
            else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
                SelectCard((_selectedIndex - 2 + _cards.Count) % _cards.Count, playSound: true);
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
                TryBuy(_selectedIndex);
        }

        if (Input.GetKeyDown(KeyCode.Tab))
        {
            AudioManager.PlayUIClick();
            SwitchToHardwareShop();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Alpha0))
        {
            Close();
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

    private void BuildCanvas()
    {
        EnsureEventSystem();
        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 82;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();
        _canvasGroup = gameObject.AddComponent<CanvasGroup>();

        // 1. Dark Backdrop Dimmer + Rotating Spinning_Disc watermark
        var dimmerImg = CreateRectPanel(transform, "Dimmer", Vector2.zero, Vector2.one, new Color(0.015f, 0.035f, 0.075f, 0.86f));
        dimmerImg.raycastTarget = true;
        var dimmerBtn = dimmerImg.gameObject.AddComponent<Button>();
        dimmerBtn.transition = Selectable.Transition.None;
        dimmerBtn.onClick.AddListener(Close);

        if (_sprSpinningDisc != null)
        {
            var discImg = CreateSpriteImage(transform, "BackdropDisc", _sprSpinningDisc, new Vector2(0.24f, 0.14f), new Vector2(0.76f, 0.86f), new Color(0.45f, 0.90f, 1f, 0.14f));
            discImg.preserveAspect = true;
            _discRt = discImg.rectTransform;
        }

        // 2. Main Hand-Inked Panel (1560 x 880, Dialog_Box jagged cyan frame — NO RectMask2D)
        var panelGo = new GameObject("OverclockPanel", typeof(RectTransform), typeof(Image));
        panelGo.transform.SetParent(transform, false);
        _panelRt = panelGo.GetComponent<RectTransform>();
        _panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        _panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        _panelRt.sizeDelta = new Vector2(1560f, 880f);
        _panelRt.anchoredPosition = Vector2.zero;

        var panelImg = panelGo.GetComponent<Image>();
        panelImg.sprite = _sprDialogBox
                          ?? PixelUIKit.GetSteppedSprite("oc_box_fb", 64, 64, new Color32(12, 16, 22, 248), ColElectricCyan, Color.black, 4, 12);
        panelImg.preserveAspect = false;
        panelImg.color = Color.white;
        panelImg.raycastTarget = true;
        AttachEdgeWave(panelGo, ampY: 2.2f, ampX: 1.4f, topStart: 0.91f, botEnd: 0.09f, sideW: 0.035f, phase: 0.3f);

        // 3. Overlapping Top-Left Jagged Info_2 Header Ribbon
        var hdrRibbon = CreateSpriteImage(
            panelGo.transform,
            "OverclockHeader_Info_2",
            _sprInfo2,
            new Vector2(0.025f, 0.935f),
            new Vector2(0.455f, 1.052f),
            Color.white);
        hdrRibbon.preserveAspect = false;
        AttachEdgeWave(hdrRibbon.gameObject, ampY: 2.2f, ampX: 1.4f, topStart: 0.78f, botEnd: 0.22f, sideW: 0.05f, phase: 1.2f);

        var hdrIcon = CreateSpriteImage(hdrRibbon.transform, "HdrIcon", PixelUIKit.GetIcon("bolt"), new Vector2(0.088f, 0.30f), new Vector2(0.155f, 0.76f), ColInkDark);
        hdrIcon.preserveAspect = true;
        PixelUIKit.CreatePixelLabel(
            hdrRibbon.transform,
            "HdrTitle",
            "CHIP SKILL // OVERCLOCK",
            new Vector2(0.170f, 0.24f),
            new Vector2(0.910f, 0.84f),
            24,
            ColInkDark,
            TextAnchor.MiddleLeft,
            false);

        // 4. Top-Right Jagged Action Buttons (Toko Upgrade [TAB] & Tutup [ESC])
        BuildHeaderButton(
            panelGo.transform,
            "BtnShopSwitch",
            _sprBtn1,
            _sprBtn1Hover,
            "keys",
            "TOKO UPGRADE [TAB]",
            isDanger: false,
            new Vector2(0.555f, 0.905f),
            new Vector2(0.775f, 0.985f),
            SwitchToHardwareShop);

        BuildHeaderButton(
            panelGo.transform,
            "BtnClose",
            _sprBtn3,
            _sprBtn3Hover,
            "back",
            "TUTUP [ESC]",
            isDanger: true,
            new Vector2(0.790f, 0.905f),
            new Vector2(0.968f, 0.985f),
            Close);

        // 5. Left Sidebar: Animated Chibi Neural Rig + Chip Inspector + Info_2 Wallet
        BuildSidebar(panelGo.transform);

        // 6. Right 2x4 Hand-Inked Chip Grid
        BuildChipGrid(panelGo.transform);

        // 7. Bottom Footer Bar
        BuildFooter(panelGo.transform);
    }

    private static void BuildHeaderButton(
        Transform parent,
        string name,
        Sprite normalSpr,
        Sprite hoverSpr,
        string iconName,
        string label,
        bool isDanger,
        Vector2 aMin,
        Vector2 aMax,
        Action onClick)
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

        var iconImg = CreateSpriteImage(go.transform, "Icon", PixelUIKit.GetIcon(iconName), new Vector2(0.068f, 0.390f), new Vector2(0.148f, 0.650f), Color.white);
        iconImg.preserveAspect = true;

        var lblTxt = PixelUIKit.CreatePixelLabel(
            go.transform,
            "Label",
            label,
            new Vector2(0.205f, 0.260f),
            new Vector2(0.900f, 0.800f),
            19,
            isDanger ? Color.white : ColInkDark,
            TextAnchor.MiddleCenter,
            false);

        var btn = go.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = img;
        btn.onClick.AddListener(() => onClick?.Invoke());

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

    private void BuildSidebar(Transform parent)
    {
        // Top Overclock Core Rig Card (Info_1 with animated Chibi)
        var coreCard = CreateSpriteImage(
            parent,
            "Sidebar_Core_Info_1",
            _sprInfo1,
            new Vector2(0.032f, 0.615f),
            new Vector2(0.285f, 0.885f),
            Color.white);
        coreCard.preserveAspect = false;
        if (_sprInfo1 == null) coreCard.color = ColDarkTeal;
        AttachEdgeWave(coreCard.gameObject, ampY: 2.2f, ampX: 1.3f, topStart: 0.78f, botEnd: 0.22f, sideW: 0.05f, phase: 0.8f);

        Sprite c1 = Resources.Load<Sprite>("UI_UX/Loading/Chibi_Loading_1");
        Sprite c2 = Resources.Load<Sprite>("UI_UX/Loading/Chibi_Loading_2");
        var chibiImg = CreateSpriteImage(
            coreCard.transform,
            "ChibiCourierSprite",
            c1 ?? CyberOpeningAndTutorialUI.GetOperatorPortraitSprite(),
            new Vector2(0.08f, 0.42f),
            new Vector2(0.42f, 0.86f),
            Color.white);
        chibiImg.preserveAspect = true;
        if (c1 != null && c2 != null && Application.isPlaying)
        {
            var anim = chibiImg.gameObject.AddComponent<PixelSpriteAnimator>();
            anim.hideFlags = HideFlags.DontSave;
            anim.targetImage = chibiImg;
            anim.frames = new[] { c1, c2 };
            anim.framesPerSecond = 4.5f;
        }

        PixelUIKit.CreatePixelLabel(
            coreCard.transform,
            "RigTitle",
            "UNIT K-01 CORE",
            new Vector2(0.43f, 0.62f),
            new Vector2(0.92f, 0.84f),
            17,
            Color.white,
            TextAnchor.MiddleLeft,
            false);

        _inspCountText = PixelUIKit.CreatePixelLabel(
            coreCard.transform,
            "RigCount",
            "CHIP AKTIF: 0/8",
            new Vector2(0.43f, 0.45f),
            new Vector2(0.92f, 0.62f),
            12,
            ColElectricCyan,
            TextAnchor.MiddleLeft,
            true);

        PixelUIKit.CreatePixelLabel(
            coreCard.transform,
            "RigNote",
            "Suntik modul skill untuk membuka gerakan & serangan baru.",
            new Vector2(0.10f, 0.14f),
            new Vector2(0.90f, 0.40f),
            13,
            new Color(0.84f, 0.94f, 1f, 0.95f),
            TextAnchor.MiddleLeft,
            true);

        // Mid Selected Chip Inspector Plate
        var inspBox = CreateRectPanel(
            parent,
            "Sidebar_ChipInspector",
            new Vector2(0.036f, 0.255f),
            new Vector2(0.281f, 0.590f),
            new Color32(8, 18, 30, 240));
        inspBox.raycastTarget = false;
        _inspBarImg = CreateRectPanel(inspBox.transform, "LeftSlash", Vector2.zero, new Vector2(0.024f, 1f), ColElectricCyan);
        _inspBarImg.raycastTarget = false;
        CreateRectPanel(inspBox.transform, "TopLine", new Vector2(0.024f, 0.97f), Vector2.one, new Color(0f, 0.85f, 1f, 0.45f)).raycastTarget = false;

        _inspCatText = PixelUIKit.CreatePixelLabel(inspBox.transform, "InspCat", "MOBILITAS // LOMPAT", new Vector2(0.07f, 0.81f), new Vector2(0.95f, 0.94f), 13, ColElectricCyan, TextAnchor.MiddleLeft, true);
        _inspTitleText = PixelUIKit.CreatePixelLabel(inspBox.transform, "InspTitle", "TRIPLE JUMP (LV 0/1)", new Vector2(0.07f, 0.63f), new Vector2(0.95f, 0.80f), 17, Color.white, TextAnchor.MiddleLeft, false);

        _inspEffectText = PixelUIKit.CreatePixelLabel(inspBox.transform, "InspEffect", "", new Vector2(0.07f, 0.26f), new Vector2(0.94f, 0.61f), 14, new Color(0.84f, 0.94f, 1f, 0.95f), TextAnchor.UpperLeft, true);
        _inspEffectText.horizontalOverflow = HorizontalWrapMode.Wrap;
        _inspEffectText.verticalOverflow = VerticalWrapMode.Truncate;
        _inspEffectText.lineSpacing = 1.2f;

        _inspHintText = PixelUIKit.CreatePixelLabel(inspBox.transform, "InspHint", "KONTROL: -", new Vector2(0.07f, 0.06f), new Vector2(0.94f, 0.24f), 13, ColNeonMint, TextAnchor.MiddleLeft, true);

        // Bottom DataBits Wallet Ribbon (Info_2)
        var walletCard = CreateSpriteImage(
            parent,
            "Sidebar_Wallet_Info_2",
            _sprInfo2,
            new Vector2(0.032f, 0.095f),
            new Vector2(0.285f, 0.235f),
            Color.white);
        walletCard.preserveAspect = false;
        AttachEdgeWave(walletCard.gameObject, ampY: 2.0f, ampX: 1.2f, topStart: 0.78f, botEnd: 0.22f, sideW: 0.05f, phase: 2.3f);

        PixelUIKit.CreatePixelLabel(
            walletCard.transform,
            "BalLabel",
            "SALDO DATA BITS",
            new Vector2(0.11f, 0.56f),
            new Vector2(0.89f, 0.82f),
            13,
            ColInkDark,
            TextAnchor.MiddleLeft,
            true);

        _balanceText = PixelUIKit.CreatePixelLabel(
            walletCard.transform,
            "BalanceValue",
            "0 DB",
            new Vector2(0.11f, 0.22f),
            new Vector2(0.89f, 0.56f),
            24,
            ColDarkTeal,
            TextAnchor.MiddleLeft,
            false);
    }

    private void BuildChipGrid(Transform parent)
    {
        // 4 rows x 2 columns inside right content zone
        float[] yBots = { 0.695f, 0.495f, 0.295f, 0.095f };
        float[] yTops = { 0.880f, 0.680f, 0.480f, 0.280f };

        int total = OverclockCatalog.Entries.Length;
        for (int i = 0; i < total; i++)
        {
            int col = i % 2;
            int row = i / 2;
            if (row >= yBots.Length) break;
            float xMin = col == 0 ? 0.305f : 0.642f;
            float xMax = col == 0 ? 0.628f : 0.968f;
            BuildChipCard(parent, i, new Vector2(xMin, yBots[row]), new Vector2(xMax, yTops[row]));
        }
    }

    private void BuildChipCard(Transform parent, int index, Vector2 aMin, Vector2 aMax)
    {
        var entry = OverclockCatalog.Entries[index];
        var cardGo = new GameObject("ChipCard_" + index, typeof(RectTransform), typeof(Image), typeof(Button));
        cardGo.transform.SetParent(parent, false);
        var cardRt = cardGo.GetComponent<RectTransform>();
        cardRt.anchorMin = aMin;
        cardRt.anchorMax = aMax;
        cardRt.offsetMin = Vector2.zero;
        cardRt.offsetMax = Vector2.zero;

        var bgImg = cardGo.GetComponent<Image>();
        bgImg.sprite = _sprCardNormal
                       ?? PixelUIKit.GetSteppedSprite("oc_card_fb_" + index, 48, 48, new Color32(10, 22, 34, 245), ColElectricCyan, Color.black, 3);
        bgImg.preserveAspect = false;
        bgImg.color = Color.white;
        bgImg.raycastTarget = true;

        var wave = cardGo.AddComponent<UIWaterWaveEffect>();
        wave.edgeOnly = true;
        wave.segmentsX = 24;
        wave.segmentsY = 8;
        wave.amplitudeY = 1.8f;
        wave.amplitudeX = 1.0f;
        wave.frequencyX = 14f;
        wave.frequencyY = 6.5f;
        wave.waveSpeed = 2.4f;
        wave.phaseOffset = index * 0.7f;
        wave.topEdgeStart = 0.80f;
        wave.bottomEdgeEnd = 0.20f;
        wave.sideEdgeWidth = 0.05f;

        var btn = cardGo.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = bgImg;
        int captured = index;
        btn.onClick.AddListener(() => TryBuy(captured));
        _buttons.Add(btn);

        Color themeColor = index < CardColors.Length ? CardColors[index] : ColElectricCyan;

        // Keycap [1..8] inside top-left safe interior
        var keycapImg = CreateRectPanel(cardGo.transform, "Keycap", new Vector2(0.052f, 0.62f), new Vector2(0.130f, 0.87f), ColDarkTeal);
        keycapImg.raycastTarget = false;
        var keyTxt = PixelUIKit.CreatePixelLabel(keycapImg.transform, "KeyText", (index + 1).ToString(), Vector2.zero, Vector2.one, 15, themeColor, TextAnchor.MiddleCenter, true);

        string catStr = index < CardCategories.Length ? CardCategories[index] : "OVERCLOCK CHIP";
        var catTxt = PixelUIKit.CreatePixelLabel(cardGo.transform, "Category", catStr, new Vector2(0.148f, 0.72f), new Vector2(0.680f, 0.89f), 11, themeColor, TextAnchor.MiddleLeft, true);

        var titleTxt = PixelUIKit.CreatePixelLabel(cardGo.transform, "Title", entry.Name.ToUpperInvariant(), new Vector2(0.148f, 0.50f), new Vector2(0.680f, 0.74f), 18, Color.white, TextAnchor.MiddleLeft, false);

        var descTxt = PixelUIKit.CreatePixelLabel(cardGo.transform, "Desc", $"{entry.Effect} • {entry.ControlsHint}", new Vector2(0.052f, 0.30f), new Vector2(0.680f, 0.49f), 12, new Color(0.76f, 0.88f, 0.96f, 0.95f), TextAnchor.MiddleLeft, true);

        // Segmented Progress Track
        var barTrack = CreateRectPanel(cardGo.transform, "LvBarTrack", new Vector2(0.052f, 0.22f), new Vector2(0.660f, 0.28f), new Color32(14, 28, 42, 255));
        barTrack.raycastTarget = false;
        var barFill = CreateRectPanel(barTrack.transform, "LvBarFill", Vector2.zero, new Vector2(0.03f, 1f), themeColor);
        barFill.raycastTarget = false;

        var levelTxt = PixelUIKit.CreatePixelLabel(cardGo.transform, "LevelStatus", "LV 0/1 • AKTIFKAN", new Vector2(0.052f, 0.06f), new Vector2(0.680f, 0.21f), 12, ColNeonMint, TextAnchor.MiddleLeft, true);

        // Right Slanted Jagged Price Chip (Shop_PriceTag_*)
        var priceImg = CreateSpriteImage(
            cardGo.transform,
            "PriceBadge",
            _sprPriceAfford,
            new Vector2(0.695f, 0.14f),
            new Vector2(0.955f, 0.86f),
            Color.white);
        priceImg.preserveAspect = false;
        priceImg.raycastTarget = true;
        var priceBtn = priceImg.gameObject.AddComponent<Button>();
        priceBtn.transition = Selectable.Transition.None;
        priceBtn.targetGraphic = priceImg;
        priceBtn.onClick.AddListener(() => TryBuy(captured));

        var priceTxt = PixelUIKit.CreatePixelLabel(priceImg.transform, "PriceText", "0 DB", new Vector2(0.08f, 0.38f), new Vector2(0.92f, 0.86f), 19, ColInkDark, TextAnchor.MiddleCenter, false);
        var actionTxt = PixelUIKit.CreatePixelLabel(priceImg.transform, "ActionLabel", "PASANG >>", new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.38f), 11, ColDarkTeal, TextAnchor.MiddleCenter, true);

        var trigger = cardGo.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => SelectCard(captured, playSound: true));
        trigger.triggers.Add(enter);

        _cards.Add(new ChipCardEntry
        {
            Index = index,
            Rt = cardRt,
            BgImg = bgImg,
            KeycapTxt = keyTxt,
            CategoryTxt = catTxt,
            TitleTxt = titleTxt,
            DescTxt = descTxt,
            LevelTxt = levelTxt,
            BarFillRt = barFill.rectTransform,
            BarFillImg = barFill,
            PriceBadgeImg = priceImg,
            PriceTxt = priceTxt,
            ActionTxt = actionTxt,
            Wave = wave,
            ThemeColor = themeColor
        });
    }

    private void BuildFooter(Transform parent)
    {
        var footerImg = CreateSpriteImage(
            parent,
            "OverclockFooter",
            _sprFooter,
            new Vector2(0.025f, 0.020f),
            new Vector2(0.975f, 0.072f),
            Color.white);
        footerImg.preserveAspect = false;
        if (_sprFooter == null) footerImg.color = new Color32(14, 14, 14, 240);

        PixelUIKit.CreatePixelLabel(
            footerImg.transform,
            "FooterLeft",
            "CARRY IT OUT  //  OVERCLOCK TERMINAL",
            new Vector2(0.015f, 0.12f),
            new Vector2(0.36f, 0.90f),
            14,
            Color.white,
            TextAnchor.MiddleLeft,
            false);

        _footerHint = PixelUIKit.CreatePixelLabel(
            footerImg.transform,
            "FooterHint",
            "[1-8 / KLIK] PASANG CHIP  •  [WASD] PILIH  •  [TAB] TOKO UPGRADE  •  [ESC] TUTUP",
            new Vector2(0.36f, 0.08f),
            new Vector2(0.985f, 0.86f),
            13,
            Color.white,
            TextAnchor.MiddleRight,
            true);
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

    public int GetLevel(int upgradeIndex) => _wallet.GetLevel(upgradeIndex);
    public int GetMaxLevel(int upgradeIndex) => _wallet.GetMaxLevel(upgradeIndex);
    public int GetCost(int upgradeIndex, int nextLevel) => _wallet.GetCost(upgradeIndex, nextLevel);
    public bool CanAfford(int amount) => _wallet.CanAfford(amount);
    public PurchaseResult Buy(int upgradeIndex) => _wallet.Buy(upgradeIndex);
    public bool TrySpend(int amount) => _wallet.TrySpend(amount);

    private sealed class GameManagerOverclockWallet : IUpgradeWallet
    {
        public int GetLevel(int upgradeIndex)
        {
            if (upgradeIndex < 0 || upgradeIndex >= OverclockCatalog.Entries.Length) return 0;
            return OverclockManager.GetLevel((OverclockId)upgradeIndex);
        }

        public int GetMaxLevel(int upgradeIndex)
        {
            if (upgradeIndex < 0 || upgradeIndex >= OverclockCatalog.Entries.Length) return 1;
            return OverclockCatalog.Entries[upgradeIndex].MaxLevel;
        }

        public int GetCost(int upgradeIndex, int nextLevel)
        {
            if (upgradeIndex < 0 || upgradeIndex >= OverclockCatalog.Entries.Length) return 9999;
            var entry = OverclockCatalog.Entries[upgradeIndex];
            if (nextLevel - 1 < 0 || nextLevel - 1 >= entry.Costs.Length) return 9999;
            return entry.Costs[nextLevel - 1];
        }

        public bool CanAfford(int amount)
        {
            var gm = GameManager.Instance;
            return gm != null && gm.AvailableDataBits >= amount;
        }

        public PurchaseResult Buy(int upgradeIndex)
        {
            if (upgradeIndex < 0 || upgradeIndex >= OverclockCatalog.Entries.Length) return PurchaseResult.InsufficientFunds;
            var entry = OverclockCatalog.Entries[upgradeIndex];
            int currentLevel = GetLevel(upgradeIndex);
            if (currentLevel >= entry.MaxLevel) return PurchaseResult.MaxLevel;

            int cost = GetCost(upgradeIndex, currentLevel + 1);
            var gm = GameManager.Instance;
            if (gm == null || !gm.SpendDataBits(cost)) return PurchaseResult.InsufficientFunds;

            OverclockManager.SetLevel((OverclockId)upgradeIndex, currentLevel + 1);
            return PurchaseResult.Success;
        }

        public bool TrySpend(int amount)
        {
            var gm = GameManager.Instance;
            return gm != null && gm.SpendDataBits(amount);
        }
    }
}
