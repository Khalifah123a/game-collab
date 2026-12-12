using UnityEngine;

/// <summary>
/// Hand-Inked Tactical Directional Arrow &amp; Objective Beacon for the Mandatory Package Quest:
/// - 3-Layer Orbiting Pointer around Player: Core double-chevron (Objective_Arrow_Core),
///   consistent down-right ink/crimson drop shadow (Objective_Arrow_Shadow), and pulsing
///   radar echo ring (Objective_Arrow_Echo) + shadowed distance tag.
/// - Floating Jagged Beacon above target NPC / ServerB_Goal (Objective_BeaconPlate +
///   downward animated chevron + Objective_DiamondPip target lock).
/// Preserves EnsureForStage(), ScanTargets(), and all 3 quest phase transitions.
/// </summary>
public class PackageQuestArrowGuide : MonoBehaviour
{
    public static PackageQuestArrowGuide Instance { get; private set; }

    private static readonly Color ColPickupCyan = new Color32(0, 217, 255, 255);
    private static readonly Color ColPickupGold = new Color32(120, 245, 255, 255);
    private static readonly Color ColDeliverMint = new Color32(54, 245, 155, 255);
    private static readonly Color ColPortalGold = new Color32(255, 217, 66, 255);

    private PlayerController _player;
    private LevelManager _levelManager;
    private PackageGiverNPC _giverNpc;
    private PackageReceiverNPC _receiverNpc;
    private ServerB_Goal _goalPortal;

    // 3-Layer Orbiting Pointer around Player
    private Transform _orbitPivot;
    private SpriteRenderer _arrowCoreSr;
    private Transform _orbitShadowPivot;
    private SpriteRenderer _arrowShadowSr;
    private Transform _orbitEchoPivot;
    private SpriteRenderer _arrowEchoSr;

    private Transform _orbitLabelTransform;
    private TextMesh _orbitLabelText;
    private TextMesh _orbitLabelShadowText;

    // Floating World Beacon above Target NPC / Portal
    private Transform _npcBeaconRoot;
    private SpriteRenderer _npcBeaconPlateSr;
    private SpriteRenderer _npcBeaconArrowSr;
    private SpriteRenderer _npcBeaconArrowShadowSr;
    private SpriteRenderer _npcBeaconPipSr;
    private TextMesh _npcBeaconText;
    private TextMesh _npcBeaconShadowText;

    private float _rescanTimer;
    private float _currentAngleDeg;
    private bool _hasAngleInit;
    private PackageState _lastState = (PackageState)(-1);

    private static Sprite _sprArrowCore;
    private static Sprite _sprArrowShadow;
    private static Sprite _sprArrowEcho;
    private static Sprite _sprBeaconPlate;
    private static Sprite _sprDiamondPip;

    public static PackageQuestArrowGuide EnsureForStage(LevelManager lm = null)
    {
        if (Instance != null)
        {
            Instance._levelManager = lm != null ? lm : FindAnyObjectByType<LevelManager>();
            Instance.ScanTargets();
            return Instance;
        }

        var go = new GameObject("PackageQuestArrowGuide");
        Instance = go.AddComponent<PackageQuestArrowGuide>();
        Instance._levelManager = lm != null ? lm : FindAnyObjectByType<LevelManager>();
        Instance.ScanTargets();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        LoadSprites();
        BuildVisualHierarchy();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private static void LoadSprites()
    {
        if (_sprArrowCore == null) _sprArrowCore = Resources.Load<Sprite>("UI_UX/HUD/Objective_Arrow_Core") ?? GetFallbackChevronSprite();
        if (_sprArrowShadow == null) _sprArrowShadow = Resources.Load<Sprite>("UI_UX/HUD/Objective_Arrow_Shadow") ?? _sprArrowCore;
        if (_sprArrowEcho == null) _sprArrowEcho = Resources.Load<Sprite>("UI_UX/HUD/Objective_Arrow_Echo") ?? _sprArrowCore;
        if (_sprBeaconPlate == null) _sprBeaconPlate = Resources.Load<Sprite>("UI_UX/HUD/Objective_BeaconPlate") ?? GetFallbackPlateSprite();
        if (_sprDiamondPip == null) _sprDiamondPip = Resources.Load<Sprite>("UI_UX/HUD/Objective_DiamondPip") ?? _sprArrowCore;
    }

    private void BuildVisualHierarchy()
    {
        Font dispFont = PixelUIKit.GetDisplayFont();
        Material fontMat = dispFont != null ? dispFont.material : null;

        // 1A. Orbiting Ink/Crimson Drop Shadow (kept at world-down-right offset)
        var shadowGo = new GameObject("PlayerOrbitShadow");
        shadowGo.transform.SetParent(transform, false);
        _orbitShadowPivot = shadowGo.transform;
        _arrowShadowSr = CreateWorldSprite(shadowGo.transform, "ArrowShadow", _sprArrowShadow, 45, Color.white);

        // 1B. Expanding Radar Echo Chevron
        var echoGo = new GameObject("PlayerOrbitEcho");
        echoGo.transform.SetParent(transform, false);
        _orbitEchoPivot = echoGo.transform;
        _arrowEchoSr = CreateWorldSprite(echoGo.transform, "ArrowEcho", _sprArrowEcho, 46, ColPickupCyan);

        // 1C. Primary Double-Chevron Core
        var orbitGo = new GameObject("PlayerOrbitArrow");
        orbitGo.transform.SetParent(transform, false);
        _orbitPivot = orbitGo.transform;
        _arrowCoreSr = CreateWorldSprite(orbitGo.transform, "ArrowCore", _sprArrowCore, 47, ColPickupCyan);

        // 1D. Shadowed Distance Label
        var lblRoot = new GameObject("OrbitLabelRoot");
        lblRoot.transform.SetParent(transform, false);
        _orbitLabelTransform = lblRoot.transform;

        _orbitLabelShadowText = CreateWorldText(lblRoot.transform, "OrbitLabelShadow", dispFont, fontMat, 44, 0.046f, 47, new Color(0f, 0f, 0f, 0.92f));
        _orbitLabelShadowText.transform.localPosition = new Vector3(0.032f, -0.032f, 0f);
        _orbitLabelText = CreateWorldText(lblRoot.transform, "OrbitLabel", dispFont, fontMat, 44, 0.046f, 48, ColPickupCyan);

        // 2. Floating Hand-Inked World Beacon above Target NPC / Goal Portal
        var beaconGo = new GameObject("NPCObjectiveBeacon");
        beaconGo.transform.SetParent(transform, false);
        _npcBeaconRoot = beaconGo.transform;

        _npcBeaconPlateSr = CreateWorldSprite(_npcBeaconRoot, "BeaconPlate", _sprBeaconPlate, 44, ColPickupCyan);
        _npcBeaconPlateSr.transform.localPosition = new Vector3(0f, 0.62f, 0f);
        _npcBeaconPlateSr.transform.localScale = new Vector3(0.78f, 0.78f, 1f);

        _npcBeaconShadowText = CreateWorldText(_npcBeaconRoot, "BeaconTextShadow", dispFont, fontMat, 48, 0.050f, 45, new Color(0f, 0f, 0f, 0.92f));
        _npcBeaconShadowText.transform.localPosition = new Vector3(0.032f, 0.62f - 0.032f, 0f);
        _npcBeaconText = CreateWorldText(_npcBeaconRoot, "BeaconText", dispFont, fontMat, 48, 0.050f, 46, Color.white);
        _npcBeaconText.transform.localPosition = new Vector3(0f, 0.64f, 0f);

        _npcBeaconArrowShadowSr = CreateWorldSprite(_npcBeaconRoot, "BeaconDownShadow", _sprArrowShadow, 45, Color.white);
        _npcBeaconArrowShadowSr.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);

        _npcBeaconArrowSr = CreateWorldSprite(_npcBeaconRoot, "BeaconDownArrow", _sprArrowCore, 46, ColPickupCyan);
        _npcBeaconArrowSr.transform.localPosition = new Vector3(0f, 0.06f, 0f);
        _npcBeaconArrowSr.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);

        _npcBeaconPipSr = CreateWorldSprite(_npcBeaconRoot, "BeaconDiamondPip", _sprDiamondPip, 47, ColPickupCyan);
        _npcBeaconPipSr.transform.localPosition = new Vector3(0f, -0.34f, 0f);
        _npcBeaconPipSr.transform.localScale = Vector3.one * 0.48f;
    }

    public void ScanTargets()
    {
        if (_player == null) _player = FindAnyObjectByType<PlayerController>();
        if (_levelManager == null) _levelManager = FindAnyObjectByType<LevelManager>();
        if (_giverNpc == null) _giverNpc = FindAnyObjectByType<PackageGiverNPC>();
        if (_receiverNpc == null) _receiverNpc = FindAnyObjectByType<PackageReceiverNPC>();
        if (_goalPortal == null) _goalPortal = FindAnyObjectByType<ServerB_Goal>();
    }

    private void LateUpdate()
    {
        _rescanTimer -= Time.unscaledDeltaTime;
        if (_rescanTimer <= 0f || _player == null)
        {
            _rescanTimer = 0.8f;
            ScanTargets();
        }

        bool hideForModal = CyberOpeningAndTutorialUI.IsPrologueOpen ||
                            ShopUI.IsShopOpen ||
                            OverclockUI.IsOverclockOpen ||
                            PauseMenuUI.IsPaused;

        if (_player == null || hideForModal)
        {
            SetGuidesVisible(false, false);
            return;
        }

        var gm = GameManager.Instance;
        int worldIdx = gm != null ? gm.currentWorldIndex : (_levelManager != null ? _levelManager.worldIndex : 0);
        PackageState pkgState = (gm != null && gm.packageStates != null && worldIdx >= 0 && worldIdx < gm.packageStates.Length)
            ? gm.packageStates[worldIdx]
            : PackageState.Offered;

        if (_lastState != pkgState)
        {
            _lastState = pkgState;
        }

        float t = Time.unscaledTime;
        float dt = Mathf.Max(0.001f, Time.unscaledDeltaTime);
        Vector3 playerPos = _player.transform.position + new Vector3(0f, 0.55f, 0f);

        // PHASE 1: Before Pickup -> Prominent Cyan Pulse Pointer to PackageGiverNPC
        if (pkgState < PackageState.Active)
        {
            if (_giverNpc == null)
            {
                SetGuidesVisible(false, false);
                return;
            }

            Color col = Color.Lerp(ColPickupCyan, ColPickupGold, 0.5f + 0.5f * Mathf.Sin(t * 6.5f));
            UpdateGuideForTarget(
                playerPos,
                _giverNpc.transform.position + new Vector3(0f, 1.0f, 0f),
                _giverNpc.transform.position + new Vector3(0f, 2.58f, 0f),
                orbitThresholdDist: 1.65f,
                orbitRadius: 1.56f,
                arrowScale: 0.68f,
                beaconThresholdDist: 9999f,
                arrowLabelFmt: "AMBIL PAKET [E] • {0}m",
                beaconLabel: "AMBIL PAKET [E]",
                downArrowBaseScale: 0.44f,
                accentColor: col,
                t,
                dt);
            return;
        }

        // PHASE 2: Active Delivery -> Sleek Neon-Mint Tactical Pointer to Receiver / ServerB_Goal
        if (pkgState == PackageState.Active)
        {
            Transform destTr = _receiverNpc != null
                ? _receiverNpc.transform
                : (_goalPortal != null ? _goalPortal.transform : null);

            if (destTr == null)
            {
                SetGuidesVisible(false, false);
                return;
            }

            string targetName = _receiverNpc != null ? "PENERIMA" : "SERVER B";
            string beaconTxt = _receiverNpc != null ? "SERAHKAN [E]" : "STAGE BERIKUTNYA";

            UpdateGuideForTarget(
                playerPos,
                destTr.position + new Vector3(0f, 1.1f, 0f),
                destTr.position + new Vector3(0f, 2.75f, 0f),
                orbitThresholdDist: 1.80f,
                orbitRadius: 1.38f,
                arrowScale: 0.56f,
                beaconThresholdDist: 36f,
                arrowLabelFmt: targetName + " • {0}m",
                beaconLabel: beaconTxt,
                downArrowBaseScale: 0.42f,
                accentColor: ColDeliverMint,
                t,
                dt);
            return;
        }

        // PHASE 3: Delivered -> Gold Portal Pointer to ServerB_Goal
        if (_goalPortal != null)
        {
            UpdateGuideForTarget(
                playerPos,
                _goalPortal.transform.position + new Vector3(0f, 1.0f, 0f),
                _goalPortal.transform.position + new Vector3(0f, 2.52f, 0f),
                orbitThresholdDist: 1.50f,
                orbitRadius: 1.24f,
                arrowScale: 0.46f,
                beaconThresholdDist: 26f,
                arrowLabelFmt: "PORTAL • {0}m",
                beaconLabel: "PORTAL STAGE",
                downArrowBaseScale: 0.36f,
                accentColor: ColPortalGold,
                t,
                dt);
        }
        else
        {
            SetGuidesVisible(false, false);
        }
    }

    private void UpdateGuideForTarget(
        Vector3 playerPos,
        Vector3 targetCenterPos,
        Vector3 beaconAnchorPos,
        float orbitThresholdDist,
        float orbitRadius,
        float arrowScale,
        float beaconThresholdDist,
        string arrowLabelFmt,
        string beaconLabel,
        float downArrowBaseScale,
        Color accentColor,
        float t,
        float dt)
    {
        Vector2 delta = (Vector2)(targetCenterPos - playerPos);
        float dist = delta.magnitude;
        Vector2 dir = dist > 0.01f ? (delta / dist) : Vector2.right;

        // Orbiting 3-layer pointer around Player
        bool showOrbit = dist > orbitThresholdDist;
        SetOrbitVisible(showOrbit);

        if (showOrbit)
        {
            float targetAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            _currentAngleDeg = _hasAngleInit
                ? Mathf.LerpAngle(_currentAngleDeg, targetAngle, Mathf.Clamp01(18f * dt))
                : targetAngle;
            _hasAngleInit = true;

            float thrust = 0.09f * Mathf.Sin(t * 7.5f);
            Vector3 arrowPos = playerPos + (Vector3)(dir * (orbitRadius + thrust));
            Quaternion rot = Quaternion.Euler(0f, 0f, _currentAngleDeg);

            _orbitPivot.position = arrowPos;
            _orbitPivot.rotation = rot;
            _orbitPivot.localScale = Vector3.one * arrowScale;
            _arrowCoreSr.color = accentColor;

            // Consistent down-right comic drop shadow
            _orbitShadowPivot.position = arrowPos + new Vector3(0.055f, -0.065f, 0f);
            _orbitShadowPivot.rotation = rot;
            _orbitShadowPivot.localScale = Vector3.one * arrowScale;

            // Expanding peripheral radar echo chevron
            float echoPhase = Mathf.Repeat(t / 1.10f, 1f);
            _orbitEchoPivot.position = arrowPos + (Vector3)(dir * (echoPhase * 0.28f));
            _orbitEchoPivot.rotation = rot;
            _orbitEchoPivot.localScale = Vector3.one * (arrowScale * Mathf.Lerp(0.88f, 1.44f, echoPhase));
            Color echoCol = accentColor;
            echoCol.a = (1f - echoPhase) * 0.68f;
            _arrowEchoSr.color = echoCol;

            string lbl = string.Format(arrowLabelFmt, Mathf.RoundToInt(dist));
            _orbitLabelTransform.position = arrowPos + new Vector3(0f, 0.50f, 0f);
            _orbitLabelText.text = lbl;
            _orbitLabelText.color = accentColor;
            _orbitLabelShadowText.text = lbl;
        }

        // Floating Hand-Inked World Beacon above Target NPC / Portal
        bool showBeacon = !DialogUI.IsOpen && dist < beaconThresholdDist;
        if (_npcBeaconRoot != null && _npcBeaconRoot.gameObject.activeSelf != showBeacon)
        {
            _npcBeaconRoot.gameObject.SetActive(showBeacon);
        }

        if (showBeacon)
        {
            float bob = Mathf.Sin(t * 7.0f) * 0.16f;
            _npcBeaconRoot.position = beaconAnchorPos + new Vector3(0f, bob, 0f);
            _npcBeaconPlateSr.color = accentColor;
            _npcBeaconText.text = beaconLabel;
            _npcBeaconText.color = Color.white;
            _npcBeaconShadowText.text = beaconLabel;

            float arrowPulse = downArrowBaseScale * (1f + 0.12f * Mathf.Sin(t * 8.5f));
            Vector3 downPos = new Vector3(0f, 0.06f - 0.05f * Mathf.Sin(t * 8.5f), 0f);
            _npcBeaconArrowSr.transform.localPosition = downPos;
            _npcBeaconArrowSr.transform.localScale = Vector3.one * arrowPulse;
            _npcBeaconArrowSr.color = accentColor;

            _npcBeaconArrowShadowSr.transform.localPosition = downPos + new Vector3(0.045f, -0.055f, 0f);
            _npcBeaconArrowShadowSr.transform.localScale = Vector3.one * arrowPulse;

            _npcBeaconPipSr.transform.localScale = Vector3.one * (0.46f + 0.08f * Mathf.Sin(t * 9.0f));
            _npcBeaconPipSr.color = accentColor;
        }
    }

    private void SetOrbitVisible(bool visible)
    {
        if (_orbitPivot != null && _orbitPivot.gameObject.activeSelf != visible)
            _orbitPivot.gameObject.SetActive(visible);
        if (_orbitShadowPivot != null && _orbitShadowPivot.gameObject.activeSelf != visible)
            _orbitShadowPivot.gameObject.SetActive(visible);
        if (_orbitEchoPivot != null && _orbitEchoPivot.gameObject.activeSelf != visible)
            _orbitEchoPivot.gameObject.SetActive(visible);
        if (_orbitLabelTransform != null && _orbitLabelTransform.gameObject.activeSelf != visible)
            _orbitLabelTransform.gameObject.SetActive(visible);
    }

    private void SetGuidesVisible(bool orbit, bool beacon)
    {
        SetOrbitVisible(orbit);
        if (_npcBeaconRoot != null && _npcBeaconRoot.gameObject.activeSelf != beacon)
            _npcBeaconRoot.gameObject.SetActive(beacon);
    }

    private static SpriteRenderer CreateWorldSprite(Transform parent, string name, Sprite sprite, int sortingOrder, Color tint)
    {
        var go = new GameObject(name, typeof(SpriteRenderer));
        go.transform.SetParent(parent, false);
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        sr.color = tint;
        return sr;
    }

    private static TextMesh CreateWorldText(Transform parent, string name, Font font, Material fontMat, int fontSize, float charSize, int sortingOrder, Color color)
    {
        var go = new GameObject(name, typeof(TextMesh));
        go.transform.SetParent(parent, false);
        var tm = go.GetComponent<TextMesh>();
        tm.font = font;
        tm.fontSize = fontSize;
        tm.characterSize = charSize;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            if (fontMat != null) mr.sharedMaterial = fontMat;
            mr.sortingOrder = sortingOrder;
        }
        return tm;
    }

    // Fallback procedural sprites if Resources/UI_UX/HUD/* is ever missing
    private static Sprite GetFallbackChevronSprite()
    {
        const int w = 32;
        const int h = 28;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        float midY = (h - 1) * 0.5f;
        for (int y = 0; y < h; y++)
        {
            float dy = Mathf.Abs(y - midY);
            for (int x = 0; x < w; x++)
            {
                int tipX = w - 2 - Mathf.RoundToInt(dy * 1.15f);
                int tailX = 10 - Mathf.RoundToInt(dy * 0.85f);
                bool inHead = x <= tipX && x >= tailX;
                bool inStem = dy <= 3.2f && x >= 2 && x <= tailX + 2;
                tex.SetPixel(x, y, (inHead || inStem) ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 40f);
    }

    private static Sprite GetFallbackPlateSprite()
    {
        const int w = 140;
        const int h = 28;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        for (int y = 0; y < h; y++)
        {
            int slant = (h - 1 - y) / 3;
            for (int x = 0; x < w; x++)
            {
                if (x < slant || x >= w - slant) { tex.SetPixel(x, y, Color.clear); continue; }
                bool border = (y < 2 || y >= h - 2 || x < slant + 2 || x >= w - slant - 2);
                tex.SetPixel(x, y, border ? Color.white : new Color(0.03f, 0.10f, 0.16f, 0.94f));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 42f);
    }
}
