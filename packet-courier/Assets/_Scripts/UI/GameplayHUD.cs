using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hand-Inked Comic-Cyberpunk Action-Platformer HUD ("CARRY IT OUT" Identity).
/// Integrates the artist's Heart + Health_Bar + 12 slanted Health_Cell_Mid/End segments
/// (with Drain Ghost lag & heartbeat pulse), hand-inked HUD_QuestCard, HUD_RouteBar,
/// HUD_BossBar, HUD_ChronoPlate, HUD_PursePlate, 3 jagged HUD_Socket ability slots,
/// and readable Bottom-Right HUD_StatusStrip — scaled cleanly for 1920x1080.
/// </summary>
public class GameplayHUD : MonoBehaviour
{
    private const int TtlCellCount = 12;
    private const float RouteTrackPixelWidth = 446f;
    private const float VitalsBaseX = 28f;
    private const float VitalsBaseY = -20f;

    private static readonly Color ColElectricCyan = new Color32(0, 217, 255, 255);
    private static readonly Color ColCrimsonPink = new Color32(255, 0, 66, 255);
    private static readonly Color ColNeonMint = new Color32(54, 245, 155, 255);
    private static readonly Color ColAmber = new Color32(255, 170, 29, 255);
    private static readonly Color ColGold = new Color32(250, 204, 21, 255);
    private static readonly Color ColGhostGold = new Color32(255, 232, 132, 255);
    private static readonly Color ColCellEmpty = new Color32(12, 26, 38, 235);

    private Canvas _canvas;
    private CanvasScaler _scaler;
    private RectTransform _uiRoot;
    private Rect _lastSafeArea;

    // --- Zone 1: Top-Left Artist Heart + Health Bar Vitals Rig & Quest Card ---
    private RectTransform _vitalsRigRt;
    private RectTransform _heartRt;
    private Image _heartImg;
    private Image _healthBarImg;
    private readonly Image[] _ttlCells = new Image[TtlCellCount];
    private Text _ttlTagLabel;
    private Text _ttlNumShadow;
    private Text _ttlNumMain;
    private Text _ttlUnitLabel;

    private readonly Image[] _dashPipFills = new Image[3];
    private Text _staminaTagLabel;

    private Text _integrityPctText;
    private Image _gradeStampImg;
    private Text _gradeStampText;
    private GameObject _modeChipGo;
    private Text _modeChipText;
    private Text _modeHintText;
    private Image _questTrackerPlateImg;
    private Image _questLeftBarImg;
    private Text _questHeaderText;
    private Text _questPrimaryText;
    private Text _questOptionalText;

    // Cached sprites
    private Sprite _sprHealthBar, _sprHeart, _sprCellMid, _sprCellEnd;
    private Sprite _sprQuestCard, _sprChronoPlate, _sprPursePlate, _sprRouteBar, _sprBossBar;
    private Sprite _sprSockIdle, _sprSockReady, _sprSockWarn, _sprStatusStrip;
    private Sprite _dashPipReadySpr, _dashPipChargeSpr;
    private Sprite _gradeSSpr, _gradeASpr, _gradeBSpr, _gradeCSpr;

    // --- Drain Ghost State ---
    private float _lastTtl = -1f;
    private float _ghostTtl = -1f;
    private float _ghostHoldTimer;

    // --- Zone 2: Top-Center Route Track & Boss Bar ---
    private RectTransform _routeFillRt;
    private RectTransform _courierSliderRt;
    private GameObject _quizPipGo;
    private RectTransform _quizPipRt;
    private Text _quizPipText;
    private GameObject _secretPipGo;
    private RectTransform _secretPipRt;
    private Text _secretPipText;
    private GameObject _tcpPipGo;
    private RectTransform _tcpPipRt;
    private Text _tcpPipText;
    private Text _destTagText;
    private Image _destTagImg;
    private Image _destChevronImg;

    private RectTransform _bossContainer;
    private RectTransform _bossFillRt;
    private RectTransform _bossGhostRt;
    private Text _bossTitleText;
    private float _bossGhostPct = 1f;

    // --- Zone 3: Top-Right Chrono Plate & DataBits Purse ---
    private Text _sectorStampText;
    private Text _chronoMainText;
    private Text _chronoMillisText;
    private Text _purseTotalText;
    private Text _purseDeltaText;
    private Text _splitNoticeText;
    private int _lastTotalBits = -1;
    private int _accumulatedBitDelta;
    private float _bitDeltaTimer;
    private float _splitNoticeTimer;

    // --- Zone 4: Bottom-Left 3 Hand-Inked Ability Sockets ---
    private Image _sock1FrameImg, _sock1IconImg;
    private RectTransform _sock1VeilRt, _sock1SweepLineRt;
    private Text _sock1TimerText, _sock1KeyText;

    private Image _sock2FrameImg, _sock2IconImg;
    private RectTransform _sock2VeilRt, _sock2SweepLineRt;
    private Text _sock2TimerText, _sock2KeyText;

    private Image _sock3FrameImg, _sock3IconImg;
    private Text _sock3KeyText;

    // --- Zone 5: Bottom-Right Zone Status Strip & Pause Banner ---
    private Text _pauseBannerText;
    private Text _zoneStatusText;

    // --- Cached World References ---
    private PlayerHealth _health;
    private PlayerStamina _stamina;
    private PlayerController _player;
    private PlayerCombat _combat;
    private PlayerMode _playerMode;

    private ServerB_Goal _cachedGoal;
    private Checkpoint_TCP[] _checkpoints;
    private SoftwareQuizBoard[] _quizBoards;
    private SecretMemoryCore[] _secretCores;
    private HiddenHermitNPC _cachedHermit;
    private float _routeStartX;
    private float _routeEndX = 120f;
    private bool _routeOriginCaptured;
    private float _scanTimer;

    private void Start()
    {
        RebuildUI();
        ScanStageLandmarks(forceOriginCapture: true);
    }

    public void RebuildUI()
    {
        EnsureCanvas();
        BuildCachedSprites();
        CleanupExistingRoots();

        _uiRoot = CreateRect("TacticalHUD_v2_Root", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        _lastSafeArea = Rect.zero;
        ApplySafeArea();

        BuildPeripheralVignettes(_uiRoot);
        BuildTopLeftVitalsRig(_uiRoot);
        BuildTopCenterRouteTrack(_uiRoot);
        BuildTopRightChronoPurse(_uiRoot);
        BuildBottomLeftSkillSockets(_uiRoot);
        BuildBottomRightSystemHint(_uiRoot);

        // Preserve NetworkRadarHUD integration contract cleanly without duplicating clutter over Top-Right ChronoPlate
        var radar = NetworkRadarHUD.Attach(_uiRoot);
        if (radar != null) radar.gameObject.SetActive(false);

        Canvas.ForceUpdateCanvases();
    }

    private void CleanupExistingRoots()
    {
        _uiRoot = null;
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var childGo = transform.GetChild(i).gameObject;
            if (Application.isPlaying)
            {
                childGo.SetActive(false);
                Destroy(childGo);
            }
            else
            {
                DestroyImmediate(childGo);
            }
        }
    }

    private void ApplySafeArea()
    {
        if (_uiRoot == null) return;
        Rect sa = Screen.safeArea;
        if (sa == _lastSafeArea || Screen.width <= 0 || Screen.height <= 0) return;
        _lastSafeArea = sa;

        Vector2 aMin = sa.position;
        Vector2 aMax = sa.position + sa.size;
        aMin.x = Mathf.Clamp01(aMin.x / Screen.width);
        aMin.y = Mathf.Clamp01(aMin.y / Screen.height);
        aMax.x = Mathf.Clamp01(aMax.x / Screen.width);
        aMax.y = Mathf.Clamp01(aMax.y / Screen.height);

        _uiRoot.anchorMin = aMin;
        _uiRoot.anchorMax = aMax;
        _uiRoot.offsetMin = Vector2.zero;
        _uiRoot.offsetMax = Vector2.zero;
    }

    private void EnsureCanvas()
    {
        var rootRt = GetComponent<RectTransform>();
        if (rootRt == null) rootRt = gameObject.AddComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;
        rootRt.pivot = new Vector2(0.5f, 0.5f);

        _canvas = GetComponent<Canvas>();
        if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.pixelPerfect = true;
        _canvas.sortingOrder = 20;

        _scaler = GetComponent<CanvasScaler>();
        if (_scaler == null) _scaler = gameObject.AddComponent<CanvasScaler>();
        _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        _scaler.referenceResolution = new Vector2(1920f, 1080f);
        _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        if (GetComponent<GraphicRaycaster>() == null)
            gameObject.AddComponent<GraphicRaycaster>();
    }

    private void BuildCachedSprites()
    {
        _sprHealthBar = Resources.Load<Sprite>("UI_UX/Health/Health_Bar");
        _sprHeart = Resources.Load<Sprite>("UI_UX/Health/Heart");
        _sprCellMid = Resources.Load<Sprite>("UI_UX/Health/Health_Cell_Mid");
        _sprCellEnd = Resources.Load<Sprite>("UI_UX/Health/Health_Cell_End");

        _sprQuestCard = Resources.Load<Sprite>("UI_UX/HUD/HUD_QuestCard");
        _sprChronoPlate = Resources.Load<Sprite>("UI_UX/HUD/HUD_ChronoPlate");
        _sprPursePlate = Resources.Load<Sprite>("UI_UX/HUD/HUD_PursePlate");
        _sprRouteBar = Resources.Load<Sprite>("UI_UX/HUD/HUD_RouteBar");
        _sprBossBar = Resources.Load<Sprite>("UI_UX/HUD/HUD_BossBar");
        _sprSockIdle = Resources.Load<Sprite>("UI_UX/HUD/HUD_Socket");
        _sprSockReady = Resources.Load<Sprite>("UI_UX/HUD/HUD_Socket_Ready");
        _sprSockWarn = Resources.Load<Sprite>("UI_UX/HUD/HUD_Socket_Warn");
        _sprStatusStrip = Resources.Load<Sprite>("UI_UX/HUD/HUD_StatusStrip");

        // Procedural fallbacks for headless environments or missing files
        if (_sprCellMid == null)
        {
            Vector2[] cellPoly = { new Vector2(5, 0), new Vector2(23, 0), new Vector2(18, 18), new Vector2(0, 18) };
            _sprCellMid = TacticalHUDGraphics.GetPolygonSprite("hud_cell_white_fb", 23, 18, cellPoly, Color.white, default, 0);
        }
        if (_sprCellEnd == null)
            _sprCellEnd = _sprCellMid;

        // Skewed Dash Capacitor Pips
        Vector2[] dashPipPoly = { new Vector2(5, 0), new Vector2(62, 0), new Vector2(57, 13), new Vector2(0, 13) };
        _dashPipReadySpr = TacticalHUDGraphics.GetPolygonSprite("hud_dash_ready_lg", 62, 13, dashPipPoly,
            ColElectricCyan, default, 0, new Color32(224, 250, 255, 255), 3);
        _dashPipChargeSpr = TacticalHUDGraphics.GetPolygonSprite("hud_dash_charge_lg", 62, 13, dashPipPoly,
            TacticalHUDGraphics.ColDashRecharging, default, 0);

        // Grade Micro Stamps
        Vector2[] gradePoly =
        {
            new Vector2(6, 0), new Vector2(74, 0), new Vector2(80, 6),
            new Vector2(80, 26), new Vector2(6, 26), new Vector2(0, 20), new Vector2(0, 6)
        };
        _gradeSSpr = TacticalHUDGraphics.GetPolygonSprite("hud_grade_s_lg", 80, 26, gradePoly,
            new Color32(46, 33, 5, 250), ColGold, 2);
        _gradeASpr = TacticalHUDGraphics.GetPolygonSprite("hud_grade_a_lg", 80, 26, gradePoly,
            new Color32(7, 26, 43, 250), ColElectricCyan, 2);
        _gradeBSpr = TacticalHUDGraphics.GetPolygonSprite("hud_grade_b_lg", 80, 26, gradePoly,
            new Color32(31, 21, 5, 250), ColAmber, 2);
        _gradeCSpr = TacticalHUDGraphics.GetPolygonSprite("hud_grade_c_lg", 80, 26, gradePoly,
            new Color32(36, 7, 17, 250), ColCrimsonPink, 2);
    }

    // =========================================================================
    // SUBTLE TOP/BOTTOM EDGE VIGNETTE FOR READABILITY
    // =========================================================================
    private static void BuildPeripheralVignettes(RectTransform root)
    {
        float[] alphas = { 0.34f, 0.16f };
        for (int i = 0; i < alphas.Length; i++)
        {
            var topBand = CreateRect($"TopVignette_{i}", root, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -(i + 1) * 30f), new Vector2(0f, -i * 30f));
            AddSolidImage(topBand, new Color(0.01f, 0.02f, 0.04f, alphas[i]));

            var botBand = CreateRect($"BotVignette_{i}", root, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0f, i * 26f), new Vector2(0f, (i + 1) * 26f));
            AddSolidImage(botBand, new Color(0.01f, 0.02f, 0.04f, alphas[i] * 0.8f));
        }
    }

    // =========================================================================
    // ZONE 1: TOP-LEFT ARTIST HEART + HEALTH BAR + STAMINA + QUEST CARD
    // =========================================================================
    private void BuildTopLeftVitalsRig(RectTransform root)
    {
        _vitalsRigRt = CreateAnchoredBox("HUD_TopLeft_VitalsRig", root,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(VitalsBaseX, VitalsBaseY), new Vector2(540f, 290f));

        // 1. Frameless Bold TTL Telemetry Row Above Health_Bar (keeps "TTL" prefix for GameplayValidation)
        _ttlTagLabel = PlaceText("TTL_LabelTag", _vitalsRigRt, "TTL",
            new Vector2(110f, -6f), new Vector2(56f, 24f), 16, ColNeonMint, TextAnchor.MiddleLeft, mono: false, addShadow: true);
        _ttlNumShadow = PlaceText("TTL_NumberShadow", _vitalsRigRt, "100",
            new Vector2(158f, 2f), new Vector2(105f, 40f), 36, new Color32(0, 0, 0, 255), TextAnchor.MiddleLeft, mono: false);
        _ttlNumMain = PlaceText("TTL_NumberMain", _vitalsRigRt, "100",
            new Vector2(155f, 4f), new Vector2(105f, 40f), 36, Color.white, TextAnchor.MiddleLeft, mono: false);
        _ttlUnitLabel = PlaceText("TTL_MaxUnit", _vitalsRigRt, "/100s",
            new Vector2(252f, -6f), new Vector2(200f, 24f), 17, new Color32(180, 210, 232, 255), TextAnchor.MiddleLeft, mono: true, addShadow: true);

        // 2. Artist's Health_Bar Frame (456 x 80 -> exact 0.5x of 912x160)
        Sprite barFallback = _sprHealthBar ?? TacticalHUDGraphics.GetPolygonSprite("hud_hb_fb", 456, 80,
            new[] { new Vector2(0, 0), new Vector2(456, 0), new Vector2(396, 80), new Vector2(0, 80) },
            new Color32(6, 14, 22, 242), ColElectricCyan, 3);
        _healthBarImg = PlaceSprite("Health_BarFrame", _vitalsRigRt, new Vector2(36f, -34f), new Vector2(456f, 80f), barFallback);

        // 3. 12 Slanted Jagged Cells Locked Inside Health_Bar's Cavity (Cells 0..10 Mid, Cell 11 Right-Beveled End)
        for (int i = 0; i < TtlCellCount; i++)
        {
            bool isLast = i == TtlCellCount - 1;
            float cx = isLast ? 396f : (104f + i * 26.5f);
            float cw = isLast ? 48f : 23f;
            _ttlCells[i] = PlaceSprite($"TTL_Cell_{i + 1}", _vitalsRigRt,
                new Vector2(cx, -50f), new Vector2(cw, 46f), isLast ? _sprCellEnd : _sprCellMid);
            _ttlCells[i].color = ColCrimsonPink;
        }

        // 4. Artist's Heart Overlapping Left Edge of Health_Bar
        Sprite heartSpr = _sprHeart ?? TacticalHUDGraphics.GetTTLEmblemCrest();
        _heartImg = PlaceSprite("Health_HeartCrest", _vitalsRigRt, new Vector2(0f, -34f), new Vector2(100f, 78f), heartSpr);
        _heartRt = _heartImg.rectTransform;
        _heartRt.pivot = new Vector2(0.5f, 0.5f);
        // Re-center anchoredPosition after pivot shift from top-left so center matches (50, -73)
        _heartRt.anchoredPosition = new Vector2(50f, -73f);

        // 5. Stamina Dash Rail + Stamina Tag + Packet Integrity Badge
        Vector2[] dashPipPoly = { new Vector2(5, 0), new Vector2(62, 0), new Vector2(57, 13), new Vector2(0, 13) };
        Sprite dashPipTroughSpr = TacticalHUDGraphics.GetPolygonSprite("hud_dash_trough_lg", 62, 13, dashPipPoly,
            new Color32(6, 20, 32, 240), new Color32(0, 120, 160, 255), 1);

        for (int i = 0; i < 3; i++)
        {
            float dx = 94f + i * 66f;
            PlaceSprite($"DashPipTrough_{i + 1}", _vitalsRigRt, new Vector2(dx, -120f), new Vector2(62f, 13f), dashPipTroughSpr);
            var fillImg = PlaceSprite($"DashPipFill_{i + 1}", _vitalsRigRt, new Vector2(dx, -120f), new Vector2(62f, 13f), _dashPipReadySpr);
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 1f;
            _dashPipFills[i] = fillImg;
        }

        // Starts with "STAMINA" to satisfy GameplayValidation.CheckRuntimeHUD()
        _staminaTagLabel = PlaceText("Stamina_MicroTag", _vitalsRigRt, "STAMINA 100%",
            new Vector2(298f, -118f), new Vector2(150f, 18f), 13, new Color32(125, 226, 255, 255), TextAnchor.MiddleLeft, mono: false, addShadow: true);

        // Integrity Seal + Grade Stamp + Optional Mode Chip Row
        Sprite shieldSpr = TacticalHUDGraphics.LoadSprite("GeneratedArt/packet_integrity_icon") ?? PixelUIKit.GetIcon("shield");
        PlaceSprite("Integrity_ShieldIcon", _vitalsRigRt, new Vector2(18f, -144f), new Vector2(22f, 22f), shieldSpr);

        _integrityPctText = PlaceText("Integrity_PctText", _vitalsRigRt, "100%",
            new Vector2(46f, -143f), new Vector2(64f, 24f), 15, Color.white, TextAnchor.MiddleLeft, mono: false, addShadow: true);

        _gradeStampImg = PlaceSprite("Integrity_GradeStamp", _vitalsRigRt, new Vector2(114f, -142f), new Vector2(80f, 26f), _gradeSSpr);
        _gradeStampText = PlaceText("Integrity_GradeText", _vitalsRigRt, "S-RANK",
            new Vector2(118f, -142f), new Vector2(72f, 26f), 12, ColGold, TextAnchor.MiddleCenter, mono: false, addShadow: true, bounded: true);

        var modeChipBg = CreateTopLeftBox("Mode_MicroChip", _vitalsRigRt, new Vector2(204f, -142f), new Vector2(142f, 26f));
        AddSolidImage(modeChipBg, new Color32(6, 22, 34, 236));
        _modeChipGo = modeChipBg.gameObject;
        _modeChipText = PlaceText("Mode_MicroChipText", modeChipBg, "PLN · P80",
            new Vector2(6f, 0f), new Vector2(130f, 26f), 12, ColElectricCyan, TextAnchor.MiddleCenter, mono: true, bounded: true);
        _modeHintText = PlaceText("Mode_MicroChipHint", _vitalsRigRt, "[TAB] MODE | [Q/E] PORT",
            new Vector2(354f, -145f), new Vector2(170f, 20f), 11, new Color32(140, 205, 245, 225), TextAnchor.MiddleLeft, mono: true, addShadow: true);

        // 6. Hand-Inked HUD_QuestCard (492 x 116)
        Sprite questFallback = _sprQuestCard ?? TacticalHUDGraphics.GetPolygonSprite("hud_quest_card_fb", 492, 116,
            new[] { new Vector2(8, 0), new Vector2(484, 0), new Vector2(492, 8), new Vector2(492, 116), new Vector2(0, 116) },
            new Color32(4, 18, 28, 242), ColElectricCyan, 2);
        _questTrackerPlateImg = PlaceSprite("Quest_TrackerPlate", _vitalsRigRt, new Vector2(14f, -174f), new Vector2(492f, 116f), questFallback);

        var leftBarRt = CreateTopLeftBox("Quest_LeftAccentBar", _vitalsRigRt, new Vector2(22f, -184f), new Vector2(6f, 92f));
        _questLeftBarImg = AddSolidImage(leftBarRt, ColElectricCyan);

        _questHeaderText = PlaceText("Quest_HeaderTag", _vitalsRigRt, "MISI UTAMA",
            new Vector2(38f, -183f), new Vector2(416f, 22f), 14, ColElectricCyan, TextAnchor.MiddleLeft, mono: false, addShadow: true, bounded: true);

        _questPrimaryText = PlaceText("Quest_PrimaryObjective", _vitalsRigRt, "Ambil paket di NPC Kurir [E]",
            new Vector2(38f, -207f), new Vector2(416f, 32f), 18, Color.white, TextAnchor.MiddleLeft, mono: false, addShadow: true, bounded: true);

        _questOptionalText = PlaceText("Quest_OptionalObjective", _vitalsRigRt, "Bonus: Bicara ke NPC Bounty di Safe Zone",
            new Vector2(38f, -242f), new Vector2(412f, 26f), 13, ColGold, TextAnchor.MiddleLeft, mono: true, addShadow: true, bounded: true);
    }

    // =========================================================================
    // ZONE 2: TOP-CENTER ROUTE TRACK & BOSS BAR (HUD_RouteBar & HUD_BossBar)
    // =========================================================================
    private void BuildTopCenterRouteTrack(RectTransform root)
    {
        var routeRt = CreateAnchoredBox("HUD_TopCenter_RouteTrack", root,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(680f, 64f));

        Sprite routeFrameSpr = _sprRouteBar ?? TacticalHUDGraphics.GetPolygonSprite("hud_route_bar_fb", 680, 56,
            new[] { new Vector2(8, 0), new Vector2(672, 0), new Vector2(680, 8), new Vector2(680, 56), new Vector2(0, 56) },
            new Color32(4, 18, 28, 238), ColElectricCyan, 2);
        PlaceSprite("Route_JaggedFrame", routeRt, Vector2.zero, new Vector2(680f, 56f), routeFrameSpr);

        // Origin Node [A]
        PlaceText("Route_OriginLabelA", routeRt, "A", new Vector2(16f, -12f), new Vector2(28f, 28f),
            16, ColElectricCyan, TextAnchor.MiddleCenter, mono: false, addShadow: true);

        // Track Trough & Fill
        var troughInnerRt = CreateTopLeftBox("Route_TrackTrough", routeRt, new Vector2(48f, -22f), new Vector2(RouteTrackPixelWidth, 10f));
        AddSolidImage(troughInnerRt, new Color32(10, 26, 40, 240));

        _routeFillRt = CreateTopLeftBox("Route_TraversedFill", routeRt, new Vector2(48f, -23f), new Vector2(120f, 8f));
        AddSolidImage(_routeFillRt, ColNeonMint);

        // Waypoint Pip 1: CS Quiz Board
        Vector2[] diamondPipPoly = { new Vector2(6, 0), new Vector2(12, 6), new Vector2(6, 12), new Vector2(0, 6) };
        Sprite quizPipSpr = TacticalHUDGraphics.GetPolygonSprite("hud_pip_quiz_lg", 12, 12, diamondPipPoly, TacticalHUDGraphics.ColVioletQuiz, default, 0);
        _quizPipRt = CreateTopLeftBox("Route_PipQuiz", routeRt, new Vector2(150f, -21f), new Vector2(12f, 12f));
        _quizPipGo = _quizPipRt.gameObject;
        var qImg = _quizPipGo.AddComponent<Image>();
        qImg.sprite = quizPipSpr;
        qImg.raycastTarget = false;
        _quizPipText = PlaceText("Route_LabelQuiz", _quizPipRt, "? 18m",
            new Vector2(-34f, -18f), new Vector2(80f, 18f), 12, new Color32(232, 162, 255, 255), TextAnchor.MiddleCenter, mono: true, addShadow: true);

        // Waypoint Pip 2: Secret Memory Core
        Sprite secretPipSpr = TacticalHUDGraphics.GetCirclePipSprite("hud_pip_secret_lg", 12, ColGold);
        _secretPipRt = CreateTopLeftBox("Route_PipSecret", routeRt, new Vector2(240f, -21f), new Vector2(12f, 12f));
        _secretPipGo = _secretPipRt.gameObject;
        var sImg = _secretPipGo.AddComponent<Image>();
        sImg.sprite = secretPipSpr;
        sImg.raycastTarget = false;
        _secretPipText = PlaceText("Route_LabelSecret", _secretPipRt, "14m^",
            new Vector2(-34f, -18f), new Vector2(80f, 18f), 12, ColGold, TextAnchor.MiddleCenter, mono: true, addShadow: true);

        // Waypoint Pip 3: Next TCP Checkpoint
        Vector2[] triPipPoly = { new Vector2(6, 0), new Vector2(12, 11), new Vector2(0, 11) };
        Sprite tcpPipSpr = TacticalHUDGraphics.GetPolygonSprite("hud_pip_tcp_lg", 12, 11, triPipPoly, ColElectricCyan, default, 0);
        _tcpPipRt = CreateTopLeftBox("Route_PipTCP", routeRt, new Vector2(320f, -21f), new Vector2(12f, 11f));
        _tcpPipGo = _tcpPipRt.gameObject;
        var tImg = _tcpPipGo.AddComponent<Image>();
        tImg.sprite = tcpPipSpr;
        tImg.raycastTarget = false;
        _tcpPipText = PlaceText("Route_LabelTCP", _tcpPipRt, "SYNC 28m",
            new Vector2(-42f, -18f), new Vector2(96f, 18f), 12, ColElectricCyan, TextAnchor.MiddleCenter, mono: true, addShadow: true);

        // Live Sliding Courier Marker (Chibi head or crisp diamond crest)
        Sprite sliderSpr = Resources.Load<Sprite>("UI_UX/Loading/Chibi_Loading_1") ?? TacticalHUDGraphics.GetTTLEmblemCrest();
        var sliderImg = PlaceSprite("Route_CourierSlider", routeRt, new Vector2(160f, -10f), new Vector2(36f, 32f), sliderSpr);
        sliderImg.preserveAspect = true;
        _courierSliderRt = sliderImg.rectTransform;

        // Destination Server B Extraction Tag
        _destTagText = PlaceText("Route_DestServerBText", routeRt, "SRV-B 115m",
            new Vector2(506f, -14f), new Vector2(138f, 26f), 13, ColNeonMint, TextAnchor.MiddleRight, mono: false, addShadow: true, bounded: true);

        Vector2[] chevPoly = { new Vector2(0, 0), new Vector2(9, 6), new Vector2(0, 12) };
        Sprite chevSpr = TacticalHUDGraphics.GetPolygonSprite("hud_route_chev_lg", 9, 12, chevPoly, ColNeonMint, default, 0);
        _destChevronImg = PlaceSprite("Route_DestChevron", routeRt, new Vector2(652f, -21f), new Vector2(9f, 12f), chevSpr);

        // Boss Health Bar (HUD_BossBar, only active during Boss fights)
        _bossContainer = CreateAnchoredBox("HUD_BossBarContainer", root,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(740f, 70f));

        Sprite bossFrameSpr = _sprBossBar ?? TacticalHUDGraphics.GetPolygonSprite("hud_boss_fb", 740, 56,
            new[] { new Vector2(10, 0), new Vector2(730, 0), new Vector2(740, 10), new Vector2(730, 56), new Vector2(0, 56) },
            new Color32(24, 6, 14, 244), ColCrimsonPink, 3);
        PlaceSprite("Boss_BarHousing", _bossContainer, new Vector2(0f, -14f), new Vector2(740f, 56f), bossFrameSpr);

        _bossGhostRt = CreateTopLeftBox("Boss_BarGhostFill", _bossContainer, new Vector2(28f, -38f), new Vector2(684f, 18f));
        AddSolidImage(_bossGhostRt, ColGhostGold);

        _bossFillRt = CreateTopLeftBox("Boss_BarMainFill", _bossContainer, new Vector2(28f, -38f), new Vector2(684f, 18f));
        AddSolidImage(_bossFillRt, ColCrimsonPink);

        _bossTitleText = PlaceText("Boss_TitleLabel", _bossContainer, "ROOTKIT CORE",
            new Vector2(30f, -15f), new Vector2(680f, 24f), 16, Color.white, TextAnchor.MiddleCenter, mono: false, addShadow: true, bounded: true);
        _bossContainer.gameObject.SetActive(false);
    }

    // =========================================================================
    // ZONE 3: TOP-RIGHT SPEEDRUN CHRONO PLATE & DATABITS PURSE
    // =========================================================================
    private void BuildTopRightChronoPurse(RectTransform root)
    {
        var trRt = CreateAnchoredBox("HUD_TopRight_ChronoPurse", root,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -18f), new Vector2(340f, 152f));

        Sprite chronoSpr = _sprChronoPlate ?? TacticalHUDGraphics.GetPolygonSprite("hud_chrono_fb", 340, 82,
            new[] { new Vector2(16, 0), new Vector2(340, 0), new Vector2(340, 82), new Vector2(0, 82) },
            new Color32(4, 18, 28, 240), ColElectricCyan, 2);
        PlaceSprite("Chrono_BladePlate", trRt, Vector2.zero, new Vector2(340f, 82f), chronoSpr);

        _sectorStampText = PlaceText("Chrono_SectorStamp", trRt, "W1-1",
            new Vector2(28f, -26f), new Vector2(78f, 26f), 16, ColElectricCyan, TextAnchor.MiddleLeft, mono: false, addShadow: true, bounded: true);
        _chronoMainText = PlaceText("Chrono_MainTime", trRt, "00:00",
            new Vector2(108f, -18f), new Vector2(142f, 40f), 28, Color.white, TextAnchor.MiddleRight, mono: false, addShadow: true, bounded: true);
        _chronoMillisText = PlaceText("Chrono_Millis", trRt, ".00",
            new Vector2(252f, -25f), new Vector2(58f, 28f), 18, ColElectricCyan, TextAnchor.MiddleLeft, mono: false, addShadow: true, bounded: true);

        Sprite purseSpr = _sprPursePlate ?? TacticalHUDGraphics.GetPolygonSprite("hud_purse_fb", 248, 54,
            new[] { new Vector2(10, 0), new Vector2(248, 0), new Vector2(248, 54), new Vector2(0, 54) },
            new Color32(4, 22, 30, 240), ColGold, 2);
        PlaceSprite("Purse_BladePlate", trRt, new Vector2(92f, -84f), new Vector2(248f, 54f), purseSpr);

        Sprite bitSpr = TacticalHUDGraphics.LoadSprite("GeneratedArt/databit") ?? TacticalHUDGraphics.GetTTLEmblemCrest();
        PlaceSprite("Purse_DataBitIcon", trRt, new Vector2(116f, -97f), new Vector2(26f, 26f), bitSpr);

        _purseTotalText = PlaceText("Purse_TotalValue", trRt, "0",
            new Vector2(150f, -96f), new Vector2(160f, 28f), 19, ColGold, TextAnchor.MiddleRight, mono: false, addShadow: true, bounded: true);

        _purseDeltaText = PlaceText("Purse_PickupDelta", trRt, "",
            new Vector2(20f, -96f), new Vector2(90f, 28f), 15, ColNeonMint, TextAnchor.MiddleRight, mono: false, addShadow: true);

        _splitNoticeText = PlaceText("Chrono_SplitDelta", trRt, "",
            new Vector2(80f, -140f), new Vector2(252f, 24f), 13, ColNeonMint, TextAnchor.MiddleRight, mono: true, addShadow: true);
    }

    // =========================================================================
    // ZONE 4: BOTTOM-LEFT 3 HAND-INKED ABILITY SOCKETS
    // =========================================================================
    private void BuildBottomLeftSkillSockets(RectTransform root)
    {
        var blRt = CreateAnchoredBox("HUD_BottomLeft_SkillSockets", root,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 22f), new Vector2(280f, 108f));

        Sprite readySpr = _sprSockReady ?? TacticalHUDGraphics.GetPolygonSprite("hud_sock_r_fb", 78, 78,
            new[] { new Vector2(0, 0), new Vector2(78, 0), new Vector2(78, 78), new Vector2(0, 78) },
            new Color32(4, 24, 36, 244), ColElectricCyan, 2);
        Sprite idleSpr = _sprSockIdle ?? TacticalHUDGraphics.GetPolygonSprite("hud_sock_i_fb", 78, 78,
            new[] { new Vector2(0, 0), new Vector2(78, 0), new Vector2(78, 78), new Vector2(0, 78) },
            new Color32(8, 16, 26, 236), new Color32(60, 88, 110, 255), 2);

        // --- SOCKET 1: VECTOR / PHASE DASH [SHIFT] ---
        _sock1FrameImg = PlaceSprite("Sock1_Frame", blRt, new Vector2(0f, 0f), new Vector2(78f, 78f), readySpr);
        _sock1IconImg = PlaceSprite("Sock1_Icon", blRt, new Vector2(15f, -15f), new Vector2(48f, 48f), TacticalHUDGraphics.GetPhaseDashIcon());

        _sock1VeilRt = CreateTopLeftBox("Sock1_CDVeil", blRt, new Vector2(8f, -8f), new Vector2(62f, 0f));
        AddSolidImage(_sock1VeilRt, new Color32(4, 7, 12, 212));
        _sock1SweepLineRt = CreateTopLeftBox("Sock1_CDSweepLine", blRt, new Vector2(8f, -8f), new Vector2(62f, 3f));
        AddSolidImage(_sock1SweepLineRt, ColAmber);
        _sock1SweepLineRt.gameObject.SetActive(false);

        _sock1TimerText = PlaceText("Sock1_CDTimer", blRt, "",
            new Vector2(0f, -22f), new Vector2(78f, 30f), 17, ColGold, TextAnchor.MiddleCenter, mono: false, addShadow: true);
        BuildKeycapPill(blRt, "Sock1_Keycap", new Vector2(9f, -80f), new Vector2(60f, 22f),
            new Color32(6, 26, 40, 255), ColElectricCyan, "SHIFT", out _sock1KeyText, fontSize: 11);

        // --- SOCKET 2: SECONDARY OVERCLOCK (PARRY [Q] / BLASTER [F]) ---
        _sock2FrameImg = PlaceSprite("Sock2_Frame", blRt, new Vector2(92f, 0f), new Vector2(78f, 78f), idleSpr);
        Sprite parrySpr = TacticalHUDGraphics.LoadSprite("GeneratedArt/shield_parry") ?? PixelUIKit.GetIcon("shield");
        _sock2IconImg = PlaceSprite("Sock2_Icon", blRt, new Vector2(107f, -15f), new Vector2(48f, 48f), parrySpr);

        _sock2VeilRt = CreateTopLeftBox("Sock2_CDVeil", blRt, new Vector2(100f, -8f), new Vector2(62f, 0f));
        AddSolidImage(_sock2VeilRt, new Color32(4, 7, 12, 212));
        _sock2SweepLineRt = CreateTopLeftBox("Sock2_CDSweepLine", blRt, new Vector2(100f, -8f), new Vector2(62f, 3f));
        AddSolidImage(_sock2SweepLineRt, ColAmber);
        _sock2SweepLineRt.gameObject.SetActive(false);

        _sock2TimerText = PlaceText("Sock2_CDTimer", blRt, "",
            new Vector2(92f, -22f), new Vector2(78f, 30f), 17, ColGold, TextAnchor.MiddleCenter, mono: false, addShadow: true);
        BuildKeycapPill(blRt, "Sock2_Keycap", new Vector2(111f, -80f), new Vector2(40f, 22f),
            new Color32(28, 22, 8, 255), ColAmber, "Q", out _sock2KeyText, fontSize: 12);

        // --- SOCKET 3: PASSIVE RELIC [AUTO] ---
        _sock3FrameImg = PlaceSprite("Sock3_Frame", blRt, new Vector2(184f, -7f), new Vector2(64f, 64f), idleSpr);
        _sock3IconImg = PlaceSprite("Sock3_Icon", blRt, new Vector2(195f, -18f), new Vector2(42f, 42f), TacticalHUDGraphics.GetEmergencyBufferIcon());
        BuildKeycapPill(blRt, "Sock3_Keycap", new Vector2(190f, -80f), new Vector2(52f, 20f),
            new Color32(36, 12, 50, 255), TacticalHUDGraphics.ColMagenta, "AUTO", out _sock3KeyText, fontSize: 10);
    }

    private static void BuildKeycapPill(
        RectTransform parent,
        string name,
        Vector2 pos,
        Vector2 size,
        Color32 fill,
        Color32 border,
        string label,
        out Text keyText,
        int fontSize = 11)
    {
        var lipRt = CreateTopLeftBox(name + "_Lip", parent, pos + new Vector2(2f, -2f), size);
        AddSolidImage(lipRt, Color.black);

        var borderRt = CreateTopLeftBox(name + "_Border", parent, pos, size);
        AddSolidImage(borderRt, border);

        var capRt = CreateTopLeftBox(name + "_Cap", parent, pos + new Vector2(2f, -2f), size - new Vector2(4f, 4f));
        AddSolidImage(capRt, fill);

        keyText = PlaceText(name + "_Text", borderRt, label, new Vector2(3f, 0f), size - new Vector2(6f, 0f),
            fontSize, Color.white, TextAnchor.MiddleCenter, mono: false, bounded: true);
    }

    // =========================================================================
    // ZONE 5: BOTTOM-RIGHT HIGH-CONTRAST STATUS STRIP & PAUSE BANNER
    // =========================================================================
    private void BuildBottomRightSystemHint(RectTransform root)
    {
        var brRt = CreateAnchoredBox("HUD_BottomRight_StatusBox", root,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 18f), new Vector2(476f, 64f));

        Sprite stripSpr = _sprStatusStrip ?? TacticalHUDGraphics.GetPolygonSprite("hud_status_fb", 476, 64,
            new[] { new Vector2(10, 0), new Vector2(476, 0), new Vector2(476, 64), new Vector2(0, 64) },
            new Color32(4, 18, 28, 236), ColElectricCyan, 2);
        PlaceSprite("StatusStrip_Plate", brRt, Vector2.zero, new Vector2(476f, 64f), stripSpr);

        _zoneStatusText = PlaceText("ZoneStatusText", brRt, "Safe Zone • TTL Aman",
            new Vector2(26f, -6f), new Vector2(416f, 24f), 14, ColNeonMint, TextAnchor.MiddleRight, mono: true, addShadow: true, bounded: true);

        PlaceText("SystemHintText", brRt, "[F1] Latihan   [TAB] Hub   [ESC] Pause",
            new Vector2(26f, -31f), new Vector2(416f, 22f), 13, new Color32(226, 242, 252, 245), TextAnchor.MiddleRight, mono: true, addShadow: true, bounded: true);

        var pauseRt = CreateAnchoredBox("HUD_CenterPauseLabel", root,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, 68f));
        _pauseBannerText = PlaceText("PauseText", pauseRt, "",
            Vector2.zero, new Vector2(420f, 68f), 36, ColElectricCyan, TextAnchor.MiddleCenter, mono: false, addShadow: true);
    }

    // =========================================================================
    // LIVE PER-FRAME TELEMETRY & ANIMATION LOOP
    // =========================================================================
    private void Update()
    {
        if (_uiRoot == null) return;
        ApplySafeArea();

        if (_health == null) _health = FindAnyObjectByType<PlayerHealth>();
        if (_player == null) _player = FindAnyObjectByType<PlayerController>();
        if (_stamina == null && _player != null) _stamina = _player.GetComponent<PlayerStamina>();
        if (_combat == null && _player != null) _combat = _player.GetComponent<PlayerCombat>();
        if (_playerMode == null && _player != null) _playerMode = _player.GetComponent<PlayerMode>();

        if (_health == null || _player == null || _stamina == null) return;

        _scanTimer += Time.unscaledDeltaTime;
        if (_scanTimer >= 1.5f)
        {
            _scanTimer = 0f;
            ScanStageLandmarks(forceOriginCapture: false);
        }

        var gm = GameManager.Instance;

        UpdateTopLeftVitals(gm);
        UpdateRouteTrackAndWaypoints();
        UpdateBossBar();
        UpdateTopRightChronoAndPurse(gm);
        UpdateBottomLeftSockets();

        if (_zoneStatusText != null)
        {
            bool inSafe = SafeZone.IsPlayerSafe;
            int wIdx = gm != null ? gm.currentWorldIndex : 0;
            bool hasPkg = gm != null && gm.packageStates != null &&
                          wIdx >= 0 && wIdx < gm.packageStates.Length &&
                          gm.packageStates[wIdx] >= PackageState.Active;
            if (inSafe)
            {
                _zoneStatusText.text = hasPkg
                    ? "Safe Zone • TTL Aman • Paket siap"
                    : "Safe Zone • TTL Aman • Ambil paket [E]";
                _zoneStatusText.color = ColNeonMint;
            }
            else
            {
                _zoneStatusText.text = hasPkg
                    ? "Zona Luar • TTL Berjalan • Antar ke Server B"
                    : "Zona Luar • TTL Berjalan • Belum bawa paket";
                _zoneStatusText.color = _health.ttlCurrent <= _health.ttlMax * 0.35f
                    ? ColAmber
                    : ColElectricCyan;
            }
        }

        if (Input.GetKeyDown(KeyCode.F1) && !PauseMenuUI.IsPaused && !DialogUI.IsOpen)
        {
            CyberOpeningAndTutorialUI.StartSequence(includeOpeningPrologue: false);
        }

        if (_pauseBannerText != null)
        {
            _pauseBannerText.text = (gm != null && gm.state == GameManager.GameState.Paused) ? "PAUSED" : "";
        }
    }

    private void UpdateTopLeftVitals(GameManager gm)
    {
        float maxTtl = Mathf.Max(1f, _health.ttlMax);
        float curTtl = Mathf.Clamp(_health.ttlCurrent, 0f, maxTtl);
        float ttlFrac = Mathf.Clamp01(curTtl / maxTtl);

        // Drain Ghost Lag calculation (0.45s hold on sharp impact loss, smooth catch-up)
        if (_lastTtl < 0f || curTtl > _ghostTtl)
        {
            _ghostTtl = curTtl;
            _ghostHoldTimer = 0f;
        }
        else if (_lastTtl - curTtl > 1.25f)
        {
            _ghostHoldTimer = 0.45f;
        }
        _lastTtl = curTtl;

        if (_ghostHoldTimer > 0f)
        {
            _ghostHoldTimer -= Time.deltaTime;
        }
        else if (_ghostTtl > curTtl)
        {
            _ghostTtl = Mathf.MoveTowards(_ghostTtl, curTtl, maxTtl * 0.28f * Time.deltaTime);
        }

        int activeCells = curTtl <= 0.01f ? 0 : Mathf.Clamp(Mathf.CeilToInt(ttlFrac * TtlCellCount), 1, TtlCellCount);
        int ghostCells = Mathf.Clamp(Mathf.CeilToInt(Mathf.Clamp01(_ghostTtl / maxTtl) * TtlCellCount), activeCells, TtlCellCount);

        bool isCrit = ttlFrac <= 0.20f;
        bool isWarn = !isCrit && ttlFrac <= 0.50f;

        // Subtle Heartbeat Pulse on Artist's Heart + Critical Glitch Shake
        if (_heartRt != null)
        {
            float beatFreq = isCrit ? 9.5f : (isWarn ? 4.5f : 2.2f);
            float beatAmt = isCrit ? 0.11f : 0.05f;
            float pulse = 1f + beatAmt * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * beatFreq)), 4f);
            _heartRt.localScale = new Vector3(pulse, pulse, 1f);
        }

        Color activeCellCol;
        if (isCrit)
        {
            float strobe = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 12.5f);
            activeCellCol = Color.Lerp(ColCrimsonPink, new Color32(255, 210, 222, 255), strobe * 0.55f);
            if (_healthBarImg != null) _healthBarImg.color = Color.Lerp(Color.white, new Color32(255, 130, 160, 255), strobe);
            _ttlTagLabel.color = ColCrimsonPink;
            _ttlNumMain.color = activeCellCol;

            float glitchX = Mathf.Sin(Time.unscaledTime * 42f) > 0.82f ? 3f : 0f;
            _vitalsRigRt.anchoredPosition = new Vector2(VitalsBaseX + glitchX, VitalsBaseY);
        }
        else if (isWarn)
        {
            activeCellCol = ColAmber;
            if (_healthBarImg != null) _healthBarImg.color = Color.white;
            _ttlTagLabel.color = ColAmber;
            _ttlNumMain.color = new Color32(254, 240, 138, 255);
            _vitalsRigRt.anchoredPosition = new Vector2(VitalsBaseX, VitalsBaseY);
        }
        else
        {
            // Optimal: vivid hot crimson Health_1/Health_2 artist palette!
            activeCellCol = ColCrimsonPink;
            if (_healthBarImg != null) _healthBarImg.color = Color.white;
            _ttlTagLabel.color = SafeZone.IsPlayerSafe ? ColNeonMint : ColElectricCyan;
            _ttlNumMain.color = Color.white;
            _vitalsRigRt.anchoredPosition = new Vector2(VitalsBaseX, VitalsBaseY);
        }

        // 12 Slanted Jagged Cells inside Health_Bar
        for (int i = 0; i < TtlCellCount; i++)
        {
            if (i < activeCells)
                _ttlCells[i].color = activeCellCol;
            else if (i < ghostCells)
                _ttlCells[i].color = ColGhostGold;
            else
                _ttlCells[i].color = ColCellEmpty;
        }

        // Numeric Readout ("TTL" stays untouched on _ttlTagLabel)
        string numStr = Mathf.CeilToInt(curTtl).ToString(CultureInfo.InvariantCulture);
        _ttlNumShadow.text = numStr;
        _ttlNumMain.text = numStr;
        _ttlUnitLabel.text = SafeZone.IsPlayerSafe
            ? $"/{Mathf.CeilToInt(maxTtl)}s · SAFE"
            : $"/{Mathf.CeilToInt(maxTtl)}s";
        _ttlUnitLabel.color = SafeZone.IsPlayerSafe
            ? (Color)ColNeonMint
            : new Color32(180, 210, 232, 255);

        // 3-Pip Stamina / Vector Dash Capacitors
        float stamFrac = Mathf.Clamp01(_stamina.Current / Mathf.Max(1f, _stamina.Capacity));
        for (int i = 0; i < 3; i++)
        {
            float pipFrac = Mathf.Clamp01((stamFrac - i / 3f) * 3f);
            _dashPipFills[i].fillAmount = pipFrac;
            _dashPipFills[i].sprite = pipFrac >= 0.99f ? _dashPipReadySpr : _dashPipChargeSpr;
        }
        _staminaTagLabel.text = $"STAMINA {Mathf.RoundToInt(stamFrac * 100f)}%";
        _staminaTagLabel.color = (_player.isClinging || _stamina.isClinging)
            ? (Color)ColAmber
            : new Color32(125, 226, 255, 255);

        // Packet Integrity Seal & Grade Stamp
        var quests = QuestService.Instance;
        var pim = PacketIntegrityManager.Instance;
        int worldIdx = gm != null ? gm.currentWorldIndex : 0;

        if (quests != null && pim != null)
        {
            PackageState pkgState = quests.GetPackageState(worldIdx);
            if (pkgState == PackageState.Active)
            {
                int pct = Mathf.CeilToInt(pim.currentIntegrity);
                DeliveryGrade grade = PacketIntegrityManager.CalculateGrade(pim.currentIntegrity);
                _integrityPctText.text = $"{pct}%";
                ApplyGradeVisual(grade);
            }
            else if (quests.IsPackageDelivered(worldIdx))
            {
                _integrityPctText.text = "SENT";
                _gradeStampImg.sprite = _gradeSSpr;
                _gradeStampText.text = "DONE";
                _gradeStampText.color = ColNeonMint;
            }
            else
            {
                _integrityPctText.text = "SEAL";
                _gradeStampImg.sprite = _gradeASpr;
                _gradeStampText.text = "PICKUP";
                _gradeStampText.color = ColElectricCyan;
            }
        }

        // Mode / Side-Quest Micro-Chip
        var opt = OptionalQuestService.Get(worldIdx, 0);
        if (opt != null && !opt.Claimed && opt.CanClaim)
        {
            if (!_modeChipGo.activeSelf) _modeChipGo.SetActive(true);
            _modeChipText.text = $"+{opt.BonusBits} CLAIM!";
            _modeChipText.color = ColGold;
        }
        else if (opt != null && !opt.Claimed && opt.Progress > 0)
        {
            if (!_modeChipGo.activeSelf) _modeChipGo.SetActive(true);
            _modeChipText.text = $"QST · {opt.Progress}/{opt.Required}";
            _modeChipText.color = ColElectricCyan;
        }
        else if (gm != null && gm.currentWorldIndex > 0 && _playerMode != null)
        {
            if (!_modeChipGo.activeSelf) _modeChipGo.SetActive(true);
            if (_modeHintText != null && !_modeHintText.gameObject.activeSelf) _modeHintText.gameObject.SetActive(true);
            _modeChipText.text = _playerMode.isEncrypted
                ? $"ENC · P{_playerMode.currentPort}"
                : $"PLN · P{_playerMode.currentPort}";
            _modeChipText.color = _playerMode.isEncrypted ? ColNeonMint : ColElectricCyan;
        }
        else
        {
            if (_modeChipGo != null && _modeChipGo.activeSelf) _modeChipGo.SetActive(false);
            if (_modeHintText != null && _modeHintText.gameObject.activeSelf) _modeHintText.gameObject.SetActive(false);
        }

        // Mandatory & Optional Quest Tracker Card update
        if (_questHeaderText != null && _questPrimaryText != null && _questOptionalText != null)
        {
            PackageState pkgState = PackageState.None;
            if (quests != null)
                pkgState = quests.GetPackageState(worldIdx);
            else if (gm != null && gm.packageStates != null && worldIdx >= 0 && worldIdx < gm.packageStates.Length)
                pkgState = gm.packageStates[worldIdx];

            if (pkgState >= PackageState.Delivered)
            {
                _questHeaderText.text = "MISI UTAMA • SELESAI";
                _questHeaderText.color = ColNeonMint;
                _questPrimaryText.text = "Paket terkirim — Masuk Portal Server B";
                _questPrimaryText.color = ColNeonMint;
                if (_questLeftBarImg != null) _questLeftBarImg.color = ColNeonMint;
            }
            else if (pkgState == PackageState.Active)
            {
                _questHeaderText.text = "MISI UTAMA • 2/2";
                _questHeaderText.color = ColElectricCyan;
                _questPrimaryText.text = "Antar paket ke Penerima [E]";
                _questPrimaryText.color = Color.white;
                if (_questLeftBarImg != null) _questLeftBarImg.color = ColElectricCyan;
            }
            else
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
                Color warnCol = Color.Lerp(ColElectricCyan, ColGold, pulse);
                _questHeaderText.text = "MISI UTAMA • 1/2";
                _questHeaderText.color = warnCol;
                _questPrimaryText.text = "Ambil paket di NPC Kurir [E]";
                _questPrimaryText.color = Color.white;
                if (_questLeftBarImg != null) _questLeftBarImg.color = ColCrimsonPink;
            }

            if (opt != null)
            {
                if (opt.Claimed)
                {
                    _questOptionalText.text = $"Bonus selesai: {opt.ProgressLabel}";
                    _questOptionalText.color = ColNeonMint;
                }
                else if (opt.CanClaim)
                {
                    _questOptionalText.text = $"Klaim bonus (+{opt.BonusBits} DB): {opt.Label}";
                    _questOptionalText.color = ColGold;
                }
                else
                {
                    _questOptionalText.text = $"Bonus: {opt.ProgressLabel} (+{opt.BonusBits} DB)";
                    _questOptionalText.color = ColGold;
                }
            }
            else
            {
                _questOptionalText.text = "Bonus: Bicara ke NPC Bounty di Safe Zone";
                _questOptionalText.color = new Color32(180, 224, 250, 240);
            }
        }
    }

    private void ApplyGradeVisual(DeliveryGrade grade)
    {
        switch (grade)
        {
            case DeliveryGrade.S:
                _gradeStampImg.sprite = _gradeSSpr;
                _gradeStampText.text = "S-RANK";
                _gradeStampText.color = ColGold;
                break;
            case DeliveryGrade.A:
                _gradeStampImg.sprite = _gradeASpr;
                _gradeStampText.text = "A-RANK";
                _gradeStampText.color = ColElectricCyan;
                break;
            case DeliveryGrade.B:
                _gradeStampImg.sprite = _gradeBSpr;
                _gradeStampText.text = "B-RANK";
                _gradeStampText.color = ColAmber;
                break;
            default:
                _gradeStampImg.sprite = _gradeCSpr;
                _gradeStampText.text = "C-RANK";
                _gradeStampText.color = ColCrimsonPink;
                break;
        }
    }

    private void ScanStageLandmarks(bool forceOriginCapture)
    {
        _cachedGoal = FindAnyObjectByType<ServerB_Goal>();
        _checkpoints = FindObjectsByType<Checkpoint_TCP>();
        _quizBoards = FindObjectsByType<SoftwareQuizBoard>();
        _secretCores = FindObjectsByType<SecretMemoryCore>();
        _cachedHermit = FindAnyObjectByType<HiddenHermitNPC>();

        if (_player == null) _player = FindAnyObjectByType<PlayerController>();

        if (!_routeOriginCaptured || forceOriginCapture)
        {
            var safeZones = FindObjectsByType<SafeZone>();
            float minSafeX = float.MaxValue;
            foreach (var sz in safeZones)
            {
                if (sz != null && sz.transform.position.x < minSafeX)
                    minSafeX = sz.transform.position.x;
            }

            if (minSafeX < float.MaxValue)
                _routeStartX = minSafeX;
            else if (_player != null)
                _routeStartX = _player.transform.position.x;

            _routeOriginCaptured = true;
        }

        if (_cachedGoal != null)
        {
            _routeEndX = Mathf.Max(_routeStartX + 20f, _cachedGoal.transform.position.x);
        }
    }

    private void UpdateRouteTrackAndWaypoints()
    {
        Vector2 pPos = _player.transform.position;
        float span = Mathf.Max(20f, _routeEndX - _routeStartX);
        float routeFrac = Mathf.Clamp01((pPos.x - _routeStartX) / span);

        _routeFillRt.sizeDelta = new Vector2(Mathf.Max(4f, RouteTrackPixelWidth * routeFrac), 8f);
        float sliderCenterX = 48f + RouteTrackPixelWidth * routeFrac;
        _courierSliderRt.anchoredPosition = new Vector2(sliderCenterX - 18f, -10f);

        // 1) Nearest Unsolved Quiz Board Pip
        SoftwareQuizBoard nearestQuiz = null;
        float nearestQuizDist = float.MaxValue;
        if (_quizBoards != null)
        {
            for (int i = 0; i < _quizBoards.Length; i++)
            {
                var qb = _quizBoards[i];
                if (qb == null || !qb.gameObject.activeInHierarchy || qb.isSolved) continue;
                float d = Vector2.Distance(pPos, qb.transform.position);
                if (d < nearestQuizDist)
                {
                    nearestQuizDist = d;
                    nearestQuiz = qb;
                }
            }
        }

        if (nearestQuiz != null && nearestQuizDist <= 95f)
        {
            if (!_quizPipGo.activeSelf) _quizPipGo.SetActive(true);
            float qFrac = Mathf.Clamp01((nearestQuiz.transform.position.x - _routeStartX) / span);
            _quizPipRt.anchoredPosition = new Vector2(48f + RouteTrackPixelWidth * qFrac - 6f, -21f);
            _quizPipText.text = $"? {Mathf.RoundToInt(nearestQuizDist)}m";
        }
        else if (_quizPipGo.activeSelf)
        {
            _quizPipGo.SetActive(false);
        }

        // 2) Secret Memory Core / Hermit Sonar Pip
        Transform secretTarget = null;
        float secretDist = float.MaxValue;
        if (_secretCores != null)
        {
            for (int i = 0; i < _secretCores.Length; i++)
            {
                var sc = _secretCores[i];
                if (sc == null || !sc.gameObject.activeInHierarchy) continue;
                float d = Vector2.Distance(pPos, sc.transform.position);
                if (d < secretDist)
                {
                    secretDist = d;
                    secretTarget = sc.transform;
                }
            }
        }
        if (secretTarget == null && _cachedHermit != null && _cachedHermit.gameObject.activeInHierarchy)
        {
            float d = Vector2.Distance(pPos, _cachedHermit.transform.position);
            if (d < secretDist)
            {
                secretDist = d;
                secretTarget = _cachedHermit.transform;
            }
        }

        if (secretTarget != null && secretDist <= 52f)
        {
            if (!_secretPipGo.activeSelf) _secretPipGo.SetActive(true);
            float sFrac = Mathf.Clamp01((secretTarget.position.x - _routeStartX) / span);
            _secretPipRt.anchoredPosition = new Vector2(48f + RouteTrackPixelWidth * sFrac - 6f, -21f);
            float dy = secretTarget.position.y - pPos.y;
            string vCue = dy > 2.5f ? "▲" : (dy < -2.5f ? "▼" : "");
            _secretPipText.text = $"{Mathf.RoundToInt(secretDist)}m{vCue}";
        }
        else if (_secretPipGo.activeSelf)
        {
            _secretPipGo.SetActive(false);
        }

        // 3) Next Unactivated TCP Checkpoint Pip
        Checkpoint_TCP nextCp = null;
        float minCpDist = float.MaxValue;
        if (_checkpoints != null)
        {
            for (int i = 0; i < _checkpoints.Length; i++)
            {
                var cp = _checkpoints[i];
                if (cp == null || !cp.gameObject.activeInHierarchy || cp.isActivated) continue;
                float dx = cp.transform.position.x - pPos.x;
                if (dx >= -4f)
                {
                    float d = Vector2.Distance(pPos, cp.transform.position);
                    if (d < minCpDist)
                    {
                        minCpDist = d;
                        nextCp = cp;
                    }
                }
            }
        }

        if (nextCp != null)
        {
            if (!_tcpPipGo.activeSelf) _tcpPipGo.SetActive(true);
            float cFrac = Mathf.Clamp01((nextCp.transform.position.x - _routeStartX) / span);
            _tcpPipRt.anchoredPosition = new Vector2(48f + RouteTrackPixelWidth * cFrac - 6f, -21f);
            _tcpPipText.text = $"SYNC {Mathf.RoundToInt(minCpDist)}m";
        }
        else if (_tcpPipGo.activeSelf)
        {
            _tcpPipGo.SetActive(false);
        }

        // 4) Destination Server B Extraction Tag
        if (_cachedGoal != null)
        {
            float goalDist = Vector2.Distance(pPos, _cachedGoal.transform.position);
            if (_cachedGoal.GateLocked)
            {
                _destTagText.text = $"LOCKED {Mathf.RoundToInt(goalDist)}m";
                _destTagText.color = ColAmber;
                _destChevronImg.color = ColAmber;
            }
            else if (goalDist <= 8f)
            {
                _destTagText.text = "EXIT OPEN";
                _destTagText.color = ColNeonMint;
                _destChevronImg.color = ColNeonMint;
            }
            else
            {
                _destTagText.text = $"SRV-B {Mathf.RoundToInt(goalDist)}m";
                _destTagText.color = ColNeonMint;
                _destChevronImg.color = ColNeonMint;
            }
        }
        else
        {
            _destTagText.text = "SECTOR";
        }
    }

    private void UpdateBossBar()
    {
        var boss = BossTracker.ActiveBoss;
        if (boss != null && !boss.IsDead)
        {
            if (!_bossContainer.gameObject.activeSelf)
            {
                _bossContainer.gameObject.SetActive(true);
                _bossGhostPct = boss.HealthPercent;
            }
            float pct = Mathf.Clamp01(boss.HealthPercent);
            if (pct > _bossGhostPct) _bossGhostPct = pct;
            else _bossGhostPct = Mathf.MoveTowards(_bossGhostPct, pct, 0.35f * Time.deltaTime);

            string title = $"{boss.BossName}  [{boss.HitPoints}/{boss.MaxHitPoints}]";
            var fillImg = _bossFillRt != null ? _bossFillRt.GetComponent<Image>() : null;
            if (boss is Boss_Grounded gb)
            {
                int rem = Mathf.Clamp(gb.TotalPhases - gb.CurrentPhase + 1, 1, gb.TotalPhases);
                string pips = new string('◆', rem) + new string('◇', Mathf.Max(0, gb.TotalPhases - rem));
                title = $"{gb.BossName}  {pips}  [{gb.HitPoints}/{gb.MaxHitPoints}]";
                if (fillImg != null)
                {
                    fillImg.color = gb.CurrentPhase == 1
                        ? ColElectricCyan
                        : (gb.CurrentPhase == 2 ? ColAmber : ColCrimsonPink);
                }
            }
            else if (fillImg != null)
            {
                fillImg.color = ColCrimsonPink;
            }

            _bossTitleText.text = title;
            _bossFillRt.sizeDelta = new Vector2(684f * pct, 18f);
            _bossGhostRt.sizeDelta = new Vector2(684f * Mathf.Max(pct, _bossGhostPct), 18f);
        }
        else if (Boss_Rootkit.Instance != null && !Boss_Rootkit.Instance.IsDead)
        {
            var rk = Boss_Rootkit.Instance;
            if (!_bossContainer.gameObject.activeSelf)
            {
                _bossContainer.gameObject.SetActive(true);
                _bossGhostPct = rk.HealthPercent;
            }
            float pct = Mathf.Clamp01(rk.HealthPercent);
            _bossGhostPct = Mathf.MoveTowards(_bossGhostPct, pct, 0.35f * Time.deltaTime);
            _bossTitleText.text = $"{rk.bossName}  [{rk.hitPoints}/{rk.maxHitPoints}]";
            _bossFillRt.sizeDelta = new Vector2(684f * pct, 18f);
            _bossGhostRt.sizeDelta = new Vector2(684f * Mathf.Max(pct, _bossGhostPct), 18f);
        }
        else if (_bossContainer.gameObject.activeSelf)
        {
            _bossContainer.gameObject.SetActive(false);
        }
    }

    private void UpdateTopRightChronoAndPurse(GameManager gm)
    {
        int wIdx = gm != null ? gm.currentWorldIndex : 0;
        int sIdx = gm != null ? gm.currentSegmentIndex : 0;
        _sectorStampText.text = TutorialWorldBuilder.IsTutorialWorldActive
            ? "W0-1"
            : $"W{wIdx + 1}-{sIdx + 1}";

        float runSec = gm != null ? gm.runTime : Time.timeSinceLevelLoad;
        int mins = Mathf.FloorToInt(runSec / 60f);
        int secs = Mathf.FloorToInt(runSec % 60f);
        int centis = Mathf.FloorToInt((runSec * 100f) % 100f);
        _chronoMainText.text = $"{mins:00}:{secs:00}";
        _chronoMillisText.text = $".{centis:00}";

        int totalBits = gm != null ? (gm.totalDataBits + gm.dataBitsCollectedThisRun) : 0;
        if (_lastTotalBits < 0)
        {
            _lastTotalBits = totalBits;
        }
        else if (totalBits > _lastTotalBits)
        {
            _accumulatedBitDelta += (totalBits - _lastTotalBits);
            _bitDeltaTimer = 2.2f;
            _lastTotalBits = totalBits;
        }
        else if (totalBits < _lastTotalBits)
        {
            _lastTotalBits = totalBits;
        }

        _purseTotalText.text = totalBits.ToString("N0", CultureInfo.InvariantCulture);

        if (_bitDeltaTimer > 0f)
        {
            _bitDeltaTimer -= Time.unscaledDeltaTime;
            float alpha = Mathf.Clamp01(_bitDeltaTimer / 0.5f);
            _purseDeltaText.text = $"+{_accumulatedBitDelta}";
            Color c = ColNeonMint;
            c.a = alpha;
            _purseDeltaText.color = c;
            if (_bitDeltaTimer <= 0f) _accumulatedBitDelta = 0;
        }
        else if (!string.IsNullOrEmpty(_purseDeltaText.text))
        {
            _purseDeltaText.text = "";
        }

        if (_splitNoticeTimer > 0f)
        {
            _splitNoticeTimer -= Time.unscaledDeltaTime;
            if (_splitNoticeTimer <= 0f) _splitNoticeText.text = "";
        }
    }

    public void ShowSplitDelta(string checkpointLabel, float deltaSeconds)
    {
        if (_splitNoticeText == null) return;
        _splitNoticeTimer = 3.2f;
        if (deltaSeconds <= 0f)
        {
            _splitNoticeText.text = $"{checkpointLabel} {deltaSeconds:F2}s";
            _splitNoticeText.color = ColNeonMint;
        }
        else
        {
            _splitNoticeText.text = $"{checkpointLabel} +{deltaSeconds:F2}s";
            _splitNoticeText.color = ColCrimsonPink;
        }
    }

    private void UpdateBottomLeftSockets()
    {
        Sprite readySpr = _sprSockReady;
        Sprite warnSpr = _sprSockWarn ?? _sprSockIdle;
        Sprite idleSpr = _sprSockIdle ?? _sprSockReady;

        // --- SOCKET 1: VECTOR / PHASE DASH [SHIFT] ---
        float dashCd = Mathf.Max(0f, _player.dashCooldownTimer);
        float dashCost = 25f * OverclockManager.StaminaCostMult;
        bool hasPhase = OverclockManager.HasPhaseDash;
        bool stamLow = _stamina.Current < dashCost;

        if (dashCd > 0.02f)
        {
            _sock1FrameImg.sprite = warnSpr;
            _sock1FrameImg.color = Color.white;
            _sock1IconImg.color = new Color(1f, 1f, 1f, 0.38f);
            float cdFrac = Mathf.Clamp01(dashCd / 0.65f);
            float veilH = 62f * cdFrac;
            _sock1VeilRt.sizeDelta = new Vector2(62f, veilH);
            _sock1SweepLineRt.gameObject.SetActive(true);
            _sock1SweepLineRt.anchoredPosition = new Vector2(8f, -8f - veilH);
            _sock1TimerText.text = dashCd.ToString("0.0", CultureInfo.InvariantCulture);
        }
        else if (stamLow || _player.airDashesLeft == 0)
        {
            _sock1FrameImg.sprite = idleSpr;
            _sock1FrameImg.color = Color.white;
            _sock1IconImg.color = new Color(1f, 1f, 1f, 0.30f);
            _sock1VeilRt.sizeDelta = new Vector2(62f, 0f);
            _sock1SweepLineRt.gameObject.SetActive(false);
            _sock1TimerText.text = "";
        }
        else
        {
            _sock1FrameImg.sprite = readySpr;
            _sock1FrameImg.color = hasPhase ? new Color32(236, 175, 255, 255) : Color.white;
            _sock1IconImg.color = Color.white;
            _sock1VeilRt.sizeDelta = new Vector2(62f, 0f);
            _sock1SweepLineRt.gameObject.SetActive(false);
            _sock1TimerText.text = "";
        }

        // --- SOCKET 2: SECONDARY OVERCLOCK (NANO PARRY [Q] OR CYBER BLASTER [F]) ---
        bool hasParry = OverclockManager.HasParry;
        bool hasBlaster = OverclockManager.HasBlaster;

        if (hasParry)
        {
            Sprite parrySpr = TacticalHUDGraphics.LoadSprite("GeneratedArt/shield_parry") ?? PixelUIKit.GetIcon("shield");
            _sock2IconImg.sprite = parrySpr;
            _sock2KeyText.text = "Q";

            if (_combat != null && _combat.IsParrying)
            {
                _sock2FrameImg.sprite = readySpr;
                _sock2FrameImg.color = ColNeonMint;
                _sock2IconImg.color = Color.white;
                _sock2VeilRt.sizeDelta = new Vector2(62f, 0f);
                _sock2SweepLineRt.gameObject.SetActive(false);
                _sock2TimerText.text = "ON";
                _sock2TimerText.color = ColNeonMint;
            }
            else
            {
                _sock2FrameImg.sprite = readySpr;
                _sock2FrameImg.color = Color.white;
                _sock2IconImg.color = Color.white;
                _sock2VeilRt.sizeDelta = new Vector2(62f, 0f);
                _sock2SweepLineRt.gameObject.SetActive(false);
                _sock2TimerText.text = "";
            }
        }
        else if (hasBlaster)
        {
            _sock2IconImg.sprite = PixelUIKit.GetIcon("bolt");
            _sock2KeyText.text = "F";
            float shootCd = _combat != null ? _combat.ShootCooldownRemaining : 0f;
            if (shootCd > 0.01f)
            {
                _sock2FrameImg.sprite = warnSpr;
                _sock2FrameImg.color = Color.white;
                _sock2IconImg.color = new Color(1f, 1f, 1f, 0.38f);
                float veilH = 62f * Mathf.Clamp01(shootCd / PlayerCombat.ShootCooldownDuration);
                _sock2VeilRt.sizeDelta = new Vector2(62f, veilH);
                _sock2SweepLineRt.gameObject.SetActive(true);
                _sock2SweepLineRt.anchoredPosition = new Vector2(100f, -8f - veilH);
                _sock2TimerText.text = shootCd.ToString("0.0", CultureInfo.InvariantCulture);
                _sock2TimerText.color = ColGold;
            }
            else
            {
                _sock2FrameImg.sprite = readySpr;
                _sock2FrameImg.color = Color.white;
                _sock2IconImg.color = Color.white;
                _sock2VeilRt.sizeDelta = new Vector2(62f, 0f);
                _sock2SweepLineRt.gameObject.SetActive(false);
                _sock2TimerText.text = "";
            }
        }
        else
        {
            _sock2FrameImg.sprite = idleSpr;
            _sock2FrameImg.color = Color.white;
            _sock2IconImg.color = new Color(1f, 1f, 1f, 0.22f);
            _sock2VeilRt.sizeDelta = new Vector2(62f, 0f);
            _sock2SweepLineRt.gameObject.SetActive(false);
            _sock2TimerText.text = "";
            _sock2KeyText.text = "Q";
        }

        // --- SOCKET 3: PASSIVE RELIC ---
        bool hasPassive = OverclockManager.IsBufferAvailableThisSegment ||
                          OverclockManager.MagnetLevel > 0 ||
                          OverclockManager.BatteryLevel > 0 ||
                          OverclockManager.HasTripleJump;
        _sock3FrameImg.sprite = hasPassive ? readySpr : idleSpr;
        _sock3FrameImg.color = hasPassive ? new Color32(236, 175, 255, 255) : Color.white;
        _sock3IconImg.color = hasPassive ? Color.white : new Color(1f, 1f, 1f, 0.24f);
        _sock3KeyText.color = hasPassive
            ? new Color32(240, 171, 252, 255)
            : new Color32(148, 163, 184, 255);
    }

    // =========================================================================
    // LOW-LEVEL UI BUILDERS
    // =========================================================================
    private static RectTransform CreateRect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = oMin;
        rt.offsetMax = oMax;
        return rt;
    }

    private static RectTransform CreateAnchoredBox(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    private static RectTransform CreateTopLeftBox(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        return CreateAnchoredBox(name, parent, Vector2.up, Vector2.up, pos, size);
    }

    private static Image AddSolidImage(RectTransform rt, Color color)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = TacticalHUDGraphics.GetWhitePixel();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static Image PlaceSprite(string name, Transform parent, Vector2 pos, Vector2 size, Sprite sprite)
    {
        var rt = CreateTopLeftBox(name, parent, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite != null ? sprite : TacticalHUDGraphics.GetWhitePixel();
        img.color = Color.white;
        img.raycastTarget = false;
        return img;
    }

    private static Text PlaceText(
        string name,
        Transform parent,
        string content,
        Vector2 pos,
        Vector2 size,
        int fontSize,
        Color color,
        TextAnchor align,
        bool mono,
        bool addShadow = false,
        bool bounded = false)
    {
        var rt = CreateTopLeftBox(name, parent, pos, size);
        var txt = rt.gameObject.AddComponent<Text>();
        txt.text = content;
        txt.font = mono ? PixelUIKit.GetMonoFont() : PixelUIKit.GetDisplayFont();
        txt.fontSize = fontSize;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = align;
        txt.color = color;
        txt.raycastTarget = false;
        if (bounded)
        {
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = Mathf.Max(8, fontSize - 6);
            txt.resizeTextMaxSize = fontSize;
        }
        else
        {
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
        }
        if (addShadow)
        {
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.92f);
            sh.effectDistance = new Vector2(2f, -2f);
        }
        return txt;
    }
}
