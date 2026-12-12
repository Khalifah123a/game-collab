using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Hand-Inked Cyberpunk Workshop UI ("TOKO UPGRADE // U-74") unified with the
/// CARRY IT OUT visual identity: Dialog_Box outer frame, overlapping Info_2 ribbon,
/// animated Chibi courier card, edge-only UIWaterWaveEffect borders, slanted
/// jagged Shop_Card / Shop_Card_Hover modules, and stark-white hover inversion.
/// Preserves all public methods, ShopCatalog integration & GameManagerShopWallet.
/// </summary>
public class ShopUI : MonoBehaviour
{
    public static ShopUI Instance { get; private set; }
    public bool IsOpen => _isOpen;
    public static bool IsShopOpen => Instance != null && Instance._isOpen;

    private static readonly Color ColInkDark = new Color32(0, 22, 34, 255);
    private static readonly Color ColDarkTeal = new Color32(0, 47, 64, 255);
    private static readonly Color ColElectricCyan = new Color32(0, 217, 255, 255);
    private static readonly Color ColCrimsonPink = new Color32(255, 0, 66, 255);
    private static readonly Color ColNeonMint = new Color32(54, 245, 155, 255);

    private class ShopCardEntry
    {
        public int Index;
        public RectTransform Rt;
        public Image BgImg;
        public Text TitleTxt;
        public Text CategoryTxt;
        public Text DescTxt;
        public Text StatTxt;
        public Text LevelTxt;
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

    // Live Telemetry text fields
    private Text _telemTierText;
    private Text _telemDmgText;
    private Text _telemSpdText;
    private Text _telemRunText;
    private Text _telemClingText;

    private readonly List<Button> _buttons = new List<Button>();
    private readonly List<ShopCardEntry> _cards = new List<ShopCardEntry>();
    private int _selectedIndex;

    // Cached UI_UX Sprites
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

    private readonly GameManagerShopWallet _wallet = new GameManagerShopWallet();
    private Coroutine _animCoroutine;

    private static readonly string[] ShopTitles = {
        "WALL CLING BOOSTER",
        "WEAPON DAMAGE MODULE",
        "WEAPON TIER UPGRADE",
        "BLADE REACH EXTENDER",
        "ATTACK SPEED ACTUATOR",
        "OVERCLOCK RUN SERVOS"
    };

    private static readonly string[] ShopCategories = {
        "MOBILITAS // DINDING",
        "ARMAMENT // DAYA SERANG",
        "SENJATA // NEON BLADE",
        "ARMAMENT // JANGKAUAN",
        "ACTUATOR // KECEPATAN",
        "SERVO // KECEPATAN LARI"
    };

    private static readonly Color[] ShopColors = {
        new Color32(54, 245, 155, 255),  // 0: Mint
        new Color32(255, 154, 46, 255),  // 1: Amber
        new Color32(0, 217, 255, 255),   // 2: Cyan
        new Color32(54, 245, 155, 255),  // 3: Mint
        new Color32(255, 154, 46, 255),  // 4: Amber
        new Color32(0, 217, 255, 255)    // 5: Cyan
    };

    public static ShopUI Ensure()
    {
        if (Instance != null) return Instance;
        return new GameObject("Shop_Canvas").AddComponent<ShopUI>();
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
        _selectedIndex = 0;
        gameObject.SetActive(true);
        Freeze();
        Refresh();
        SelectCard(0, playSound: false);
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

    public void SwitchToOverclockTerminal()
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
        OverclockUI.Ensure().Open(savedOwner);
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
        float duration = 0.20f;
        float elapsed = 0f;
        _canvasGroup.alpha = 0f;
        _panelRt.localScale = new Vector3(0.92f, 0.92f, 1f);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float s = 1f + c3 * Mathf.Pow(t - 1f, 3) + c1 * Mathf.Pow(t - 1f, 2);
            _canvasGroup.alpha = Mathf.Clamp01(t * 1.5f);
            _panelRt.localScale = new Vector3(Mathf.LerpUnclamped(0.92f, 1f, s), Mathf.LerpUnclamped(0.92f, 1f, s), 1f);
            yield return null;
        }

        _canvasGroup.alpha = 1f;
        _panelRt.localScale = Vector3.one;
        _animCoroutine = null;
    }

    private IEnumerator AnimateClose()
    {
        float duration = 0.12f;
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
        if (index < 0 || index >= ShopCatalog.Entries.Length) return;
        SelectCard(index, playSound: false);
        var entry = ShopCatalog.Entries[index];
        var result = ShopRules.Buy(_wallet, entry);

        if (result == PurchaseResult.Success)
        {
            AudioManager.PlayUIClick();
            AudioManager.Play("sfx_collect", 0.9f, 1.2f);
            FindAnyObjectByType<PlayerController>()?.RefreshUpgradedStats();
            Refresh();
        }
        else if (result == PurchaseResult.InsufficientFunds)
        {
            AudioManager.PlayUIClick();
            StartCoroutine(FlashBalanceRed());
        }
    }

    private IEnumerator FlashBalanceRed()
    {
        if (_balanceText == null) yield break;
        _balanceText.color = ColCrimsonPink;
        yield return new WaitForSecondsRealtime(0.28f);
        if (_balanceText != null) _balanceText.color = ColDarkTeal;
    }

    public void SelectCard(int index, bool playSound)
    {
        if (_cards.Count == 0) return;
        int clamped = Mathf.Clamp(index, 0, _cards.Count - 1);
        bool changed = _selectedIndex != clamped;
        _selectedIndex = clamped;

        if (playSound && changed && Application.isPlaying)
        {
            AudioManager.PlayUIClick();
        }

        ApplyAllCardVisuals();
    }

    private void ApplyAllCardVisuals()
    {
        for (int i = 0; i < _cards.Count; i++)
        {
            var c = _cards[i];
            if (c == null || c.BgImg == null) continue;
            bool selected = (i == _selectedIndex);

            c.BgImg.sprite = selected ? (_sprCardHover ?? _sprCardNormal) : _sprCardNormal;
            if (c.TitleTxt != null) c.TitleTxt.color = selected ? ColInkDark : Color.white;
            if (c.CategoryTxt != null) c.CategoryTxt.color = selected ? ColCrimsonPink : new Color(0.55f, 0.72f, 0.85f, 0.9f);
            if (c.DescTxt != null) c.DescTxt.color = selected ? new Color32(25, 42, 62, 255) : new Color(0.75f, 0.85f, 0.95f, 0.95f);
            if (c.StatTxt != null) c.StatTxt.color = selected ? ColInkDark : c.ThemeColor;
            if (c.LevelTxt != null)
            {
                c.LevelTxt.color = c.Maxed
                    ? (selected ? ColDarkTeal : ColElectricCyan)
                    : (selected ? ColCrimsonPink : (c.Afford ? ColNeonMint : new Color(0.65f, 0.74f, 0.85f, 0.9f)));
            }
            if (c.Wave != null)
            {
                if (selected) c.Wave.SetWaveIntensity(4.5f, 2.5f, 4.6f);
                else c.Wave.SetWaveIntensity(2.0f, 1.2f, 2.4f);
            }
        }
    }

    public void Refresh()
    {
        var gm = GameManager.Instance;
        int balance = gm != null ? gm.AvailableDataBits : 500;
        if (_balanceText != null)
            _balanceText.text = $"{balance:N0} DB";

        int wpnLv = _wallet.GetLevel(2);
        int wpnDmg = _wallet.GetLevel(1);
        int atkSpd = _wallet.GetLevel(4);
        int runSpd = _wallet.GetLevel(5);
        int cling = _wallet.GetLevel(0);

        if (_telemTierText != null) _telemTierText.text = $"SENJATA:   MK-{(wpnLv + 1)}";
        if (_telemDmgText != null) _telemDmgText.text = $"DAMAGE:    +{(wpnDmg + 1)} DMG";
        if (_telemSpdText != null) _telemSpdText.text = $"SERANG:    {(100 + atkSpd * 10)}%";
        if (_telemRunText != null) _telemRunText.text = $"LARI:      {(6.00f + runSpd * 0.25f):F2} m/s";
        if (_telemClingText != null) _telemClingText.text = $"PANJAT:    {(0.50f + cling * 0.15f):F2} dtk";

        for (int i = 0; i < ShopCatalog.Entries.Length && i < _cards.Count; i++)
        {
            var entry = ShopCatalog.Entries[i];
            var card = _cards[i];
            int level = _wallet.GetLevel(i);
            int max = _wallet.GetMaxLevel(i);
            int cost = ShopRules.NextCost(_wallet, entry);
            card.Maxed = level >= max;
            card.Afford = !card.Maxed && _wallet.CanAfford(cost);

            if (card.TitleTxt != null)
                card.TitleTxt.text = i < ShopTitles.Length ? ShopTitles[i] : entry.Label.ToUpperInvariant();

            if (card.LevelTxt != null)
            {
                string pips = BuildPips(level, max);
                card.LevelTxt.text = card.Maxed
                    ? $"TIER {level}/{max}  {pips}  [MAX]"
                    : $"TIER {level}/{max}  {pips}";
            }

            if (card.DescTxt != null)
                card.DescTxt.text = entry.Effect;

            if (card.StatTxt != null)
                card.StatTxt.text = GetStatDeltaPreview(i, level, max);

            if (card.PriceBadgeImg != null)
            {
                card.PriceBadgeImg.sprite = card.Maxed
                    ? (_sprPriceMaxed ?? card.PriceBadgeImg.sprite)
                    : (card.Afford ? (_sprPriceAfford ?? card.PriceBadgeImg.sprite) : (_sprPriceLocked ?? card.PriceBadgeImg.sprite));
            }

            if (card.PriceTxt != null)
            {
                if (card.Maxed)
                {
                    card.PriceTxt.text = "MAX";
                    card.PriceTxt.color = ColElectricCyan;
                }
                else
                {
                    card.PriceTxt.text = $"{cost} DB";
                    card.PriceTxt.color = card.Afford ? ColInkDark : ColCrimsonPink;
                }
            }

            if (card.ActionTxt != null)
            {
                if (card.Maxed)
                {
                    card.ActionTxt.text = "PENUH";
                    card.ActionTxt.color = Color.white;
                }
                else if (card.Afford)
                {
                    card.ActionTxt.text = "BELI >>";
                    card.ActionTxt.color = ColDarkTeal;
                }
                else
                {
                    card.ActionTxt.text = "KURANG";
                    card.ActionTxt.color = new Color(1f, 0.72f, 0.78f, 1f);
                }
            }
        }

        ApplyAllCardVisuals();
    }

    private static string GetStatDeltaPreview(int index, int level, int max)
    {
        switch (index)
        {
            case 0:
                float curCling = 0.50f + level * 0.15f;
                float nxtCling = 0.50f + Mathf.Min(max, level + 1) * 0.15f;
                return $"HOLD: {curCling:F2}s -> {nxtCling:F2}s (+0.15s)";
            case 1:
                int curDmg = level + 1;
                int nxtDmg = Mathf.Min(max, level + 1) + 1;
                return $"DMG: {curDmg} -> {nxtDmg} (+1 Melee)";
            case 2:
                return $"TIER: MK-{level + 1} -> MK-{Mathf.Min(max, level + 1) + 1} (Neon Blade)";
            case 3:
                float curReach = 1.00f + level * 0.25f;
                float nxtReach = 1.00f + Mathf.Min(max, level + 1) * 0.25f;
                return $"REACH: {curReach:F2}x -> {nxtReach:F2}x";
            case 4:
                int curSpd = 100 + level * 10;
                int nxtSpd = 100 + Mathf.Min(max, level + 1) * 10;
                return $"SWING: {curSpd}% -> {nxtSpd}% (+10%)";
            case 5:
                float curRun = 6.00f + level * 0.25f;
                float nxtRun = 6.00f + Mathf.Min(max, level + 1) * 0.25f;
                return $"SPEED: {curRun:F2} -> {nxtRun:F2} m/s";
            default:
                return "UPGRADE READY";
        }
    }

    private static string BuildPips(int current, int max)
    {
        var sb = new System.Text.StringBuilder("[");
        for (int i = 0; i < max; i++)
        {
            sb.Append(i < current ? "■" : "□");
        }
        sb.Append("]");
        return sb.ToString();
    }

    private void Update()
    {
        if (!_isOpen) return;

        float dt = Time.unscaledDeltaTime;

        if (_discRt != null)
        {
            _discRt.Rotate(0f, 0f, -10f * dt);
        }

        // Smooth scale feedback on selected card
        for (int i = 0; i < _cards.Count; i++)
        {
            var c = _cards[i];
            if (c == null || c.Rt == null) continue;
            float target = (i == _selectedIndex) ? 1.022f : 1.0f;
            c.CurrentScale = Mathf.Lerp(c.CurrentScale, target, 18f * dt);
            c.Rt.localScale = new Vector3(c.CurrentScale, c.CurrentScale, 1f);
        }

        var input = InputManager.Instance;
        if (input != null)
        {
            input.ConsumeInteract();
            input.ConsumeAttack();
        }

        // Numeric shortcuts [1-6]
        for (int i = 0; i < ShopCatalog.Entries.Length && i < 6; i++)
        {
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
            {
                TryBuy(i);
                return;
            }
        }

        // Grid keyboard navigation [W/A/S/D / Arrows] + [Enter/Space]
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
            SwitchToOverclockTerminal();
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
        var dimmerImg = CreateRectPanel(transform, "Dimmer", Vector2.zero, Vector2.one, new Color(0.02f, 0.04f, 0.08f, 0.86f));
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

        // 2. Main Hand-Inked Panel (1540 x 860, Dialog_Box jagged cyan frame — NO RectMask2D)
        var panelGo = new GameObject("ShopPanel", typeof(RectTransform), typeof(Image));
        panelGo.transform.SetParent(transform, false);
        _panelRt = panelGo.GetComponent<RectTransform>();
        _panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        _panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        _panelRt.sizeDelta = new Vector2(1540f, 860f);
        _panelRt.anchoredPosition = Vector2.zero;

        var panelImg = panelGo.GetComponent<Image>();
        panelImg.sprite = _sprDialogBox
                          ?? PixelUIKit.GetSteppedSprite("shop_box_fb", 64, 64, new Color32(12, 16, 22, 248), ColElectricCyan, Color.black, 4, 12);
        panelImg.preserveAspect = false;
        panelImg.color = Color.white;
        panelImg.raycastTarget = true;
        AttachEdgeWave(panelGo, ampY: 2.2f, ampX: 1.4f, topStart: 0.91f, botEnd: 0.09f, sideW: 0.035f, phase: 0.2f);

        // 3. Overlapping Top-Left Jagged Info_2 Header Ribbon
        var hdrRibbon = CreateSpriteImage(
            panelGo.transform,
            "ShopHeader_Info_2",
            _sprInfo2,
            new Vector2(0.025f, 0.935f),
            new Vector2(0.420f, 1.050f),
            Color.white);
        hdrRibbon.preserveAspect = false;
        if (_sprInfo2 == null) hdrRibbon.color = Color.white;
        AttachEdgeWave(hdrRibbon.gameObject, ampY: 2.2f, ampX: 1.4f, topStart: 0.78f, botEnd: 0.22f, sideW: 0.05f, phase: 1.1f);

        var hdrIcon = CreateSpriteImage(hdrRibbon.transform, "HdrIcon", PixelUIKit.GetIcon("keys"), new Vector2(0.095f, 0.30f), new Vector2(0.165f, 0.76f), ColInkDark);
        hdrIcon.preserveAspect = true;
        PixelUIKit.CreatePixelLabel(
            hdrRibbon.transform,
            "HdrTitle",
            "TOKO UPGRADE // U-74",
            new Vector2(0.180f, 0.24f),
            new Vector2(0.900f, 0.84f),
            24,
            ColInkDark,
            TextAnchor.MiddleLeft,
            false);

        // 4. Top-Right Jagged Action Buttons (Chip Skill [TAB] & Tutup [ESC])
        BuildFigmaHeaderButton(
            panelGo.transform,
            "BtnChipSkill",
            _sprBtn1,
            _sprBtn1Hover,
            "bolt",
            "CHIP SKILL [TAB]",
            isDanger: false,
            new Vector2(0.565f, 0.905f),
            new Vector2(0.775f, 0.985f),
            SwitchToOverclockTerminal);

        BuildFigmaHeaderButton(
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

        // 5. Left Sidebar: Workshop Card + Telemetry + Info_2 Wallet
        BuildSidebar(panelGo.transform);

        // 6. Right 2x3 Hand-Inked Module Grid
        BuildUpgradeGrid(panelGo.transform);

        // 7. Bottom Footer Bar
        BuildFooter(panelGo.transform);
    }

    private static void BuildFigmaHeaderButton(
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
            new Vector2(0.210f, 0.260f),
            new Vector2(0.895f, 0.800f),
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
        // Top Workshop Card (Info_1 with animated Chibi sprite)
        var workshopCard = CreateSpriteImage(
            parent,
            "Sidebar_Workshop_Info_1",
            _sprInfo1,
            new Vector2(0.032f, 0.610f),
            new Vector2(0.285f, 0.885f),
            Color.white);
        workshopCard.preserveAspect = false;
        if (_sprInfo1 == null) workshopCard.color = ColDarkTeal;
        AttachEdgeWave(workshopCard.gameObject, ampY: 2.2f, ampX: 1.3f, topStart: 0.78f, botEnd: 0.22f, sideW: 0.05f, phase: 0.8f);

        Sprite c1 = Resources.Load<Sprite>("UI_UX/Loading/Chibi_Loading_1");
        Sprite c2 = Resources.Load<Sprite>("UI_UX/Loading/Chibi_Loading_2");
        var chibiImg = CreateSpriteImage(
            workshopCard.transform,
            "ChibiVendorSprite",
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
            anim.framesPerSecond = 4f;
        }

        PixelUIKit.CreatePixelLabel(
            workshopCard.transform,
            "VenTitle",
            "MEKANIK U-74",
            new Vector2(0.43f, 0.62f),
            new Vector2(0.92f, 0.84f),
            17,
            Color.white,
            TextAnchor.MiddleLeft,
            false);

        PixelUIKit.CreatePixelLabel(
            workshopCard.transform,
            "VenSub",
            "SAFE ZONE WORKSHOP",
            new Vector2(0.43f, 0.46f),
            new Vector2(0.92f, 0.62f),
            12,
            ColElectricCyan,
            TextAnchor.MiddleLeft,
            true);

        PixelUIKit.CreatePixelLabel(
            workshopCard.transform,
            "VenNote",
            "Pasang modul hardware sebelum misi berikutnya.",
            new Vector2(0.10f, 0.14f),
            new Vector2(0.90f, 0.40f),
            13,
            new Color(0.84f, 0.94f, 1f, 0.95f),
            TextAnchor.MiddleLeft,
            true);

        // Mid Chassis Telemetry Plate
        var telemBox = CreateRectPanel(
            parent,
            "Sidebar_Telemetry",
            new Vector2(0.036f, 0.255f),
            new Vector2(0.281f, 0.585f),
            new Color32(8, 18, 30, 240));
        telemBox.raycastTarget = false;
        CreateRectPanel(telemBox.transform, "LeftSlash", Vector2.zero, new Vector2(0.022f, 1f), ColElectricCyan).raycastTarget = false;
        CreateRectPanel(telemBox.transform, "TopLine", new Vector2(0.022f, 0.97f), Vector2.one, new Color(0f, 0.85f, 1f, 0.45f)).raycastTarget = false;

        PixelUIKit.CreatePixelLabel(
            telemBox.transform,
            "TelemHdr",
            "STATUS KURIR K-01",
            new Vector2(0.07f, 0.81f),
            new Vector2(0.95f, 0.95f),
            15,
            ColElectricCyan,
            TextAnchor.MiddleLeft,
            true);

        _telemTierText = PixelUIKit.CreatePixelLabel(telemBox.transform, "TelemTier", "SENJATA:   MK-1", new Vector2(0.07f, 0.65f), new Vector2(0.95f, 0.80f), 15, Color.white, TextAnchor.MiddleLeft, true);
        _telemDmgText = PixelUIKit.CreatePixelLabel(telemBox.transform, "TelemDmg", "DAMAGE:    +1 DMG", new Vector2(0.07f, 0.50f), new Vector2(0.95f, 0.65f), 15, Color.white, TextAnchor.MiddleLeft, true);
        _telemSpdText = PixelUIKit.CreatePixelLabel(telemBox.transform, "TelemSpd", "SERANG:    100%", new Vector2(0.07f, 0.35f), new Vector2(0.95f, 0.50f), 15, Color.white, TextAnchor.MiddleLeft, true);
        _telemRunText = PixelUIKit.CreatePixelLabel(telemBox.transform, "TelemRun", "LARI:      6.00 m/s", new Vector2(0.07f, 0.20f), new Vector2(0.95f, 0.35f), 15, Color.white, TextAnchor.MiddleLeft, true);
        _telemClingText = PixelUIKit.CreatePixelLabel(telemBox.transform, "TelemCling", "PANJAT:    0.50 dtk", new Vector2(0.07f, 0.05f), new Vector2(0.95f, 0.20f), 15, Color.white, TextAnchor.MiddleLeft, true);

        // Bottom DataBits Wallet Ribbon (Info_2)
        var walletCard = CreateSpriteImage(
            parent,
            "Sidebar_Wallet_Info_2",
            _sprInfo2,
            new Vector2(0.032f, 0.095f),
            new Vector2(0.285f, 0.235f),
            Color.white);
        walletCard.preserveAspect = false;
        if (_sprInfo2 == null) walletCard.color = Color.white;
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
            "500 DB",
            new Vector2(0.11f, 0.22f),
            new Vector2(0.89f, 0.56f),
            24,
            ColDarkTeal,
            TextAnchor.MiddleLeft,
            false);
    }

    private void BuildUpgradeGrid(Transform parent)
    {
        float[] yBots = { 0.630f, 0.365f, 0.100f };
        float[] yTops = { 0.875f, 0.610f, 0.345f };

        int total = ShopCatalog.Entries.Length;
        for (int i = 0; i < total; i++)
        {
            int col = i % 2;
            int row = i / 2;
            float xMin = col == 0 ? 0.305f : 0.642f;
            float xMax = col == 0 ? 0.625f : 0.968f;
            BuildShopCard(parent, i, new Vector2(xMin, yBots[row]), new Vector2(xMax, yTops[row]));
        }
    }

    private void BuildShopCard(Transform parent, int index, Vector2 aMin, Vector2 aMax)
    {
        var entry = ShopCatalog.Entries[index];
        var cardGo = new GameObject("ShopCard_" + index, typeof(RectTransform), typeof(Image), typeof(Button));
        cardGo.transform.SetParent(parent, false);
        var cardRt = cardGo.GetComponent<RectTransform>();
        cardRt.anchorMin = aMin;
        cardRt.anchorMax = aMax;
        cardRt.offsetMin = Vector2.zero;
        cardRt.offsetMax = Vector2.zero;

        var bgImg = cardGo.GetComponent<Image>();
        bgImg.sprite = _sprCardNormal
                       ?? PixelUIKit.GetSteppedSprite("shop_card_fb_" + index, 48, 48, new Color32(10, 22, 34, 245), ColElectricCyan, Color.black, 3);
        bgImg.preserveAspect = false;
        bgImg.color = Color.white;
        bgImg.raycastTarget = true;

        var wave = cardGo.AddComponent<UIWaterWaveEffect>();
        wave.edgeOnly = true;
        wave.segmentsX = 24;
        wave.segmentsY = 8;
        wave.amplitudeY = 2.0f;
        wave.amplitudeX = 1.2f;
        wave.frequencyX = 14f;
        wave.frequencyY = 6.5f;
        wave.waveSpeed = 2.4f;
        wave.phaseOffset = index * 0.8f;
        wave.topEdgeStart = 0.80f;
        wave.bottomEdgeEnd = 0.20f;
        wave.sideEdgeWidth = 0.05f;

        var btn = cardGo.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = bgImg;
        int captured = index;
        btn.onClick.AddListener(() => TryBuy(captured));
        _buttons.Add(btn);

        Color themeColor = index < ShopColors.Length ? ShopColors[index] : ColNeonMint;

        // Keycap [1..6] inside top-left safe interior
        var keycapImg = CreateRectPanel(cardGo.transform, "Keycap", new Vector2(0.055f, 0.68f), new Vector2(0.135f, 0.88f), ColDarkTeal);
        keycapImg.raycastTarget = false;
        PixelUIKit.CreatePixelLabel(keycapImg.transform, "KeyText", (index + 1).ToString(), Vector2.zero, Vector2.one, 15, themeColor, TextAnchor.MiddleCenter, true);

        string titleStr = index < ShopTitles.Length ? ShopTitles[index] : entry.Label.ToUpperInvariant();
        var titleTxt = PixelUIKit.CreatePixelLabel(cardGo.transform, "Title", titleStr, new Vector2(0.155f, 0.65f), new Vector2(0.685f, 0.89f), 19, Color.white, TextAnchor.MiddleLeft, false);

        string catStr = index < ShopCategories.Length ? ShopCategories[index] : "HARDWARE TUNING";
        var catTxt = PixelUIKit.CreatePixelLabel(cardGo.transform, "Category", catStr, new Vector2(0.155f, 0.51f), new Vector2(0.685f, 0.65f), 12, new Color(0.55f, 0.72f, 0.85f, 0.9f), TextAnchor.MiddleLeft, true);

        var descTxt = PixelUIKit.CreatePixelLabel(cardGo.transform, "Desc", entry.Effect, new Vector2(0.055f, 0.36f), new Vector2(0.685f, 0.52f), 13, new Color(0.75f, 0.85f, 0.95f, 0.95f), TextAnchor.MiddleLeft, true);

        var statTxt = PixelUIKit.CreatePixelLabel(cardGo.transform, "StatDelta", GetStatDeltaPreview(index, 0, _wallet.GetMaxLevel(index)), new Vector2(0.055f, 0.20f), new Vector2(0.685f, 0.36f), 13, themeColor, TextAnchor.MiddleLeft, true);

        var levelTxt = PixelUIKit.CreatePixelLabel(cardGo.transform, "LevelPips", $"TIER 0/{_wallet.GetMaxLevel(index)}  [□□]", new Vector2(0.055f, 0.08f), new Vector2(0.685f, 0.21f), 14, themeColor, TextAnchor.MiddleLeft, true);

        // Right Slanted Jagged Price Chip (Shop_PriceTag_*)
        var priceImg = CreateSpriteImage(
            cardGo.transform,
            "PriceBadge",
            _sprPriceAfford,
            new Vector2(0.698f, 0.16f),
            new Vector2(0.952f, 0.84f),
            Color.white);
        priceImg.preserveAspect = false;
        priceImg.raycastTarget = true;
        var priceBtn = priceImg.gameObject.AddComponent<Button>();
        priceBtn.transition = Selectable.Transition.None;
        priceBtn.targetGraphic = priceImg;
        priceBtn.onClick.AddListener(() => TryBuy(captured));

        var priceTxt = PixelUIKit.CreatePixelLabel(priceImg.transform, "PriceText", "0 DB", new Vector2(0.08f, 0.38f), new Vector2(0.92f, 0.86f), 20, ColInkDark, TextAnchor.MiddleCenter, false);
        var actionTxt = PixelUIKit.CreatePixelLabel(priceImg.transform, "ActionLabel", "BELI >>", new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.38f), 12, ColDarkTeal, TextAnchor.MiddleCenter, true);

        var trigger = cardGo.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => SelectCard(captured, playSound: true));
        trigger.triggers.Add(enter);

        _cards.Add(new ShopCardEntry
        {
            Index = index,
            Rt = cardRt,
            BgImg = bgImg,
            TitleTxt = titleTxt,
            CategoryTxt = catTxt,
            DescTxt = descTxt,
            StatTxt = statTxt,
            LevelTxt = levelTxt,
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
            "ShopFooter",
            _sprFooter,
            new Vector2(0.025f, 0.020f),
            new Vector2(0.975f, 0.072f),
            Color.white);
        footerImg.preserveAspect = false;
        if (_sprFooter == null) footerImg.color = new Color32(14, 14, 14, 240);

        PixelUIKit.CreatePixelLabel(
            footerImg.transform,
            "FooterLeft",
            "CARRY IT OUT  //  WORKSHOP",
            new Vector2(0.015f, 0.12f),
            new Vector2(0.32f, 0.90f),
            14,
            Color.white,
            TextAnchor.MiddleLeft,
            false);

        _footerHint = PixelUIKit.CreatePixelLabel(
            footerImg.transform,
            "FooterHint",
            "[1-6 / KLIK] BELI  •  [WASD] PILIH  •  [TAB] CHIP SKILL  •  [ESC] TUTUP",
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

    private sealed class GameManagerShopWallet : IUpgradeWallet
    {
        private static readonly int[] MaxLevels = { 2, 5, 2, 3, 3, 3 };
        private static readonly int[][] Costs = {
            new[] { 100, 250 },
            new[] { 150, 300, 500, 750, 1000 },
            new[] { 200, 450 },
            new[] { 120, 250, 450 },
            new[] { 150, 300, 500 },
            new[] { 150, 300, 500 }
        };

        public int GetLevel(int upgradeIndex)
        {
            var gm = GameManager.Instance;
            if (gm == null || upgradeIndex < 0 || upgradeIndex >= ShopCatalog.Entries.Length) return 0;
            if (upgradeIndex == 0) return gm.GetUpgradeLevel(GameManager.UpgradeType.WallClingTime);
            return gm.shopLevels[upgradeIndex];
        }

        public int GetMaxLevel(int upgradeIndex)
        {
            if (upgradeIndex < 0 || upgradeIndex >= MaxLevels.Length) return 1;
            return MaxLevels[upgradeIndex];
        }

        public int GetCost(int upgradeIndex, int nextLevel)
        {
            if (upgradeIndex < 0 || upgradeIndex >= Costs.Length) return 9999;
            var list = Costs[upgradeIndex];
            int idx = nextLevel - 1;
            if (idx >= 0 && idx < list.Length) return list[idx];
            return 9999;
        }

        public bool CanAfford(int amount)
        {
            var gm = GameManager.Instance;
            return gm != null && gm.AvailableDataBits >= amount;
        }

        public PurchaseResult Buy(int upgradeIndex)
        {
            if (upgradeIndex < 0 || upgradeIndex >= ShopCatalog.Entries.Length) return PurchaseResult.InsufficientFunds;
            var gm = GameManager.Instance;
            if (gm == null) return PurchaseResult.InsufficientFunds;

            int currentLevel = GetLevel(upgradeIndex);
            if (currentLevel >= GetMaxLevel(upgradeIndex)) return PurchaseResult.MaxLevel;

            int cost = GetCost(upgradeIndex, currentLevel + 1);
            if (!gm.SpendDataBits(cost)) return PurchaseResult.InsufficientFunds;

            if (upgradeIndex == 0)
            {
                gm.upgradeLevels[(int)GameManager.UpgradeType.WallClingTime]++;
            }
            else
            {
                gm.shopLevels[upgradeIndex]++;
            }
            return PurchaseResult.Success;
        }

        public bool TrySpend(int amount)
        {
            var gm = GameManager.Instance;
            return gm != null && gm.SpendDataBits(amount);
        }
    }
}
