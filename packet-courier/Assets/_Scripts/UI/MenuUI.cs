using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Cohesive Cyber-Network &amp; Server City Main Menu, Level Select &amp; Settings UI for Packet Courier ("CARRY IT OUT").
/// Features:
/// 1. Illustrated 16:9 anime-cyberpunk key art (CyberBG_MainMenuArt &amp; CyberBG_LevelSelectArt) with
///    3-plane mouse-reactive parallax, diagonal speed-streaks, embers, and holographic scan-sweep.
/// 2. Edge-only liquid border waves on jagged Figma buttons, info cards &amp; footer top edge (interior &amp; text stay crisp).
/// 3. 4-layer separated "CARRY IT OUT" title logo animating ONLY the painted cyan &amp; crimson glitch smears + corner shards.
/// 4. Kinetic button entrance stagger, tracking selection energy slash, courier telemetry HUD &amp; live bandwidth spectrum.
/// 5. Full-screen digital glitch transition between Main Menu, Level Select &amp; Settings.
/// </summary>
[ExecuteAlways]
public class MenuUI : MonoBehaviour
{
    private class FigmaButtonItem
    {
        public int Index;
        public RectTransform RootRt;
        public Image BgImage;
        public Sprite NormalSprite;
        public Sprite HoverSprite;
        public Image BoxIconImg;
        public Text TitleShadowText;
        public Text TitleText;
        public UIWaterWaveEffect BgWave;
        public Vector2 BaseAnchorMin;
        public Vector2 BaseAnchorMax;
        public float BaseSlopeDeg;
        public float CurrentSlide;
        public float CurrentScale = 1f;
        public bool IsDanger;
        public bool HoverBoxOnLeft;
        public string Description;
        public Action OnActivate;
    }

    private class LevelEntry
    {
        public int WorldIndex; // -1 = Tutorial, 0..4 = Worlds 1..5, 99 = Boss Rush
        public string ShortLabel;
        public string RibbonTitle;
        public string StatsLine;
        public string Description;
        public bool Unlocked;
        public bool IsBoss;
        public Action LaunchAction;
    }

    private class SpeedStreakItem
    {
        public RectTransform Rt;
        public Image Img;
        public Vector2 StartAnchor;
        public Vector2 EndAnchor;
        public float Progress;
        public float Speed;
        public float Length;
        public float Thickness;
        public float BaseAlpha;
        public float Phase;
        public bool IsEmber;
    }

    // Cyber-Network + Figma Accent Palette
    private static readonly Color ColCyberBgDeep = new Color32(12, 23, 40, 255);      // #0C1728
    private static readonly Color ColElectricCyan = new Color32(0, 217, 255, 255);    // #00D9FF
    private static readonly Color ColCrimsonPink = new Color32(255, 0, 66, 255);      // #FF0042
    private static readonly Color ColAmberFlame = new Color32(255, 154, 46, 255);     // #FF9A2E
    private static readonly Color ColDarkTeal = new Color32(0, 47, 64, 255);          // #002F40
    private static readonly Color ColInkDark = new Color32(0, 22, 34, 255);           // #001622
    private static readonly Color ColStarkWhite = Color.white;
    private static readonly Color ColNeonMint = new Color32(54, 245, 155, 255);       // #36F59B

    private Canvas _canvas;
    private GameObject _mainPanel;
    private GameObject _worldSelectPanel;
    private GameObject _settingsPanel;

    private int _selectedMainIndex;
    private int _selectedLevelIndex;
    private int _levelScrollOffset;
    private float _discSpinBoost;

    // Illustrated Key Art, 3-Plane Mouse Parallax & Kinetic FX
    private Image _bgKeyArtImg;
    private RectTransform _bgKeyArtRt;
    private RectTransform _parallaxMidRt;
    private RectTransform _scanSweepRt;
    private Vector2 _parallaxNorm;
    private readonly List<SpeedStreakItem> _speedStreaks = new List<SpeedStreakItem>();

    // Main Menu Kinetic Group, Selection Slash & Live HUD
    private RectTransform _mainButtonsGroupRt;
    private RectTransform _mainSelectionBeamRt;
    private Image _mainSelectionBeamImg;
    private readonly Image[] _spectrumBars = new Image[18];
    private float _mainEntranceTimer = 1f;
    private float _courierAnimTimer;
    private int _courierAnimFrame;

    // Level Select Live Reticle Core
    private Image _lsCourierImg;
    private Text _lsCoreCodeText;

    // Separated 4-Layer Title Logo Glitch & Corner Shards
    private RectTransform _mainTitleRt;
    private RectTransform _mainShardsRt;
    private UIGlitchSliceEffect _mainCyanGlitch;
    private UIGlitchSliceEffect _mainCrimsonGlitch;
    private RectTransform _lsShardsRt;
    private UIGlitchSliceEffect _lsCyanGlitch;
    private UIGlitchSliceEffect _lsCrimsonGlitch;

    private RectTransform _discRt;
    private RectTransform _settingsDiscRt;
    private Image _lightningImg;
    private float _lightningTimer = 2.8f;
    private int _lightningFrame = -1;
    private float _lightningFrameTimer;

    // Full-Screen Glitch Menu Transition
    private GameObject _glitchOverlayGo;
    private Image _glitchFlashImg;
    private Image[] _glitchBars;
    private Coroutine _transitionRoutine;

    // Footer Dynamic Labels
    private Text _footerModeTagText;
    private Text _footerHintText;

    // Main Menu & Level Select Collections
    private readonly List<FigmaButtonItem> _mainButtons = new List<FigmaButtonItem>();
    private readonly List<FigmaButtonItem> _levelSlotButtons = new List<FigmaButtonItem>();
    private readonly List<LevelEntry> _levelEntries = new List<LevelEntry>();

    // Level Select UI References
    private Text _lsRibbonTitleText;
    private Text _lsStatsText;
    private Text _lsDescText;
    private Text _lsActionText;
    private Button _lsScrollUpBtn;
    private Button _lsScrollDownBtn;
    private Text _lsScrollCounterText;
    private FigmaButtonItem _lsBackButton;

    // Settings UI References
    private FigmaButtonItem _settingsTouchBtn;
    private FigmaButtonItem _settingsRumbleBtn;
    private FigmaButtonItem _settingsBackBtn;

    // Loaded Sprites (Resources/UI_UX/MainMenu/ & PlayerSprites/)
    private static Sprite _sprMainMenuArt;
    private static Sprite _sprLevelSelectArt;
    private static Sprite _sprEdgeVignette;
    private static Sprite[] _sprCourierRun;
    private static Sprite _sprTitleLogo;
    private static Sprite _sprTitleBase;
    private static Sprite _sprTitleGlitchCyan;
    private static Sprite _sprTitleGlitchCrimson;
    private static Sprite _sprTitleShards;
    private static Sprite _sprCyberBgSpace;
    private static Sprite _sprCyberBgSkyline;
    private static Sprite _sprBtn1;
    private static Sprite _sprBtn1Hover;
    private static Sprite _sprBtn2;
    private static Sprite _sprBtn2Hover;
    private static Sprite _sprBtn3;
    private static Sprite _sprBtn3Hover;
    private static Sprite _sprFooter;
    private static Sprite _sprInfo1;
    private static Sprite _sprInfo2;
    private static Sprite _sprSpinningDisc;
    private static Sprite[] _sprLightning;
    private static Sprite _sprDiamondPacket;
    private static Sprite _fallbackCyanSpr;
    private static Sprite _fallbackCrimsonSpr;
    private static Sprite _fallbackWhiteSpr;

    private void Awake()
    {
        RebuildUI();
    }

    private void OnEnable()
    {
        if (_canvas == null)
            RebuildUI();
    }

    private void OnDisable()
    {
        _transitionRoutine = null;
        if (!Application.isPlaying)
        {
            DestroyDirectCanvasOnly();
        }
    }

    private void OnDestroy()
    {
        _transitionRoutine = null;
        DestroyDirectCanvasOnly();
    }

    private void Start()
    {
        if (Application.isPlaying)
        {
            EnsureEventSystem();
            AudioManager.PlayStageOpeningBGM(AudioManager.BGMTrack.Menu, 0.65f);
        }
    }

    /// <summary>
    /// Safely destroys only the direct _canvas reference without calling GameObject.Find,
    /// avoiding Unity's 'go.IsActive()' assertion during OnDisable / OnDestroy.
    /// </summary>
    private void DestroyDirectCanvasOnly()
    {
        if (_canvas != null)
        {
            var go = _canvas.gameObject;
            _canvas = null;
            if (go != null)
            {
                if (Application.isPlaying) Destroy(go);
                else DestroyImmediate(go);
            }
        }
    }

    private void CleanupStaleCanvasesForRebuild()
    {
        if (_transitionRoutine != null)
        {
            StopCoroutine(_transitionRoutine);
            _transitionRoutine = null;
        }
        DestroyDirectCanvasOnly();

        var allCanvases = FindObjectsByType<Canvas>();
        for (int i = 0; i < allCanvases.Length; i++)
        {
            var c = allCanvases[i];
            if (c != null && c.gameObject != null && c.gameObject.name == "Menu_Canvas")
            {
                if (Application.isPlaying)
                {
                    c.gameObject.name = "Menu_Canvas_Destroyed";
                    Destroy(c.gameObject);
                }
                else
                {
                    DestroyImmediate(c.gameObject);
                }
            }
        }
    }

    public void RebuildUI()
    {
        CleanupStaleCanvasesForRebuild();
        _mainButtons.Clear();
        _levelSlotButtons.Clear();
        _levelEntries.Clear();
        _speedStreaks.Clear();
        Array.Clear(_spectrumBars, 0, _spectrumBars.Length);

        LoadMenuSprites();
        EnsureActiveCamera();
        _canvas = CreateCanvas();

        BuildCyberNetworkBackdrop(_canvas.transform);
        BuildMainMenu();
        BuildWorldSelectPanel();
        BuildSettingsPanel();
        BuildSharedFooter(_canvas.transform);
        BuildGlitchTransitionOverlay(_canvas.transform);

        ShowMainPanel(playSound: false);
        SelectMainButton(0, playSound: false, instant: true);
        _mainEntranceTimer = Application.isPlaying ? 0f : 1f;
        MarkDontSaveRecursively(_canvas.gameObject);
    }

    private void Update()
    {
        if (!Application.isPlaying) return;

        AnimateScene();

        if (_worldSelectPanel != null && _worldSelectPanel.activeSelf)
        {
            HandleLevelSelectInput();
            return;
        }

        if (_settingsPanel != null && _settingsPanel.activeSelf)
        {
            HandleSettingsInput();
            return;
        }

        HandleMainMenuInput();
    }

    private void HandleMainMenuInput()
    {
        if (_mainButtons.Count > 0)
        {
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            {
                SelectMainButton((_selectedMainIndex + 1) % _mainButtons.Count, playSound: true);
            }
            else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            {
                SelectMainButton((_selectedMainIndex - 1 + _mainButtons.Count) % _mainButtons.Count, playSound: true);
            }
        }

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
        {
            if (_selectedMainIndex >= 0 && _selectedMainIndex < _mainButtons.Count)
            {
                AudioManager.PlayUIClick();
                _mainButtons[_selectedMainIndex].OnActivate?.Invoke();
            }
        }
        else if (Input.GetKeyDown(KeyCode.T))
        {
            AudioManager.PlayUIClick();
            LaunchTutorialOnboarding();
        }
        else if (Input.GetKeyDown(KeyCode.Tab))
        {
            AudioManager.PlayUIClick();
            OpenWorldSelect();
        }
        else if (Input.GetKeyDown(KeyCode.C))
        {
            AudioManager.PlayUIClick();
            OpenSettings();
        }
    }

    private void HandleLevelSelectInput()
    {
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace))
        {
            AudioManager.PlayUIClick();
            ClosePanels();
            return;
        }

        if (_levelEntries.Count > 0)
        {
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            {
                SelectLevel((_selectedLevelIndex + 1) % _levelEntries.Count, playSound: true);
            }
            else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            {
                SelectLevel((_selectedLevelIndex - 1 + _levelEntries.Count) % _levelEntries.Count, playSound: true);
            }
            else if (Input.mouseScrollDelta.y > 0.1f)
            {
                ScrollLevelWindow(-1);
            }
            else if (Input.mouseScrollDelta.y < -0.1f)
            {
                ScrollLevelWindow(1);
            }
        }

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
        {
            ActivateSelectedLevel();
        }
    }

    private void HandleSettingsInput()
    {
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace))
        {
            AudioManager.PlayUIClick();
            ClosePanels();
        }
    }

    // =========================================================================
    // ANIMATION LOOP (3-PLANE PARALLAX, KINETIC ENTRANCE & LIVE HUD FX)
    // =========================================================================
    private void AnimateScene()
    {
        float t = Time.unscaledTime;
        float dt = Time.unscaledDeltaTime;
        bool isMainActive = (_mainPanel != null && _mainPanel.activeSelf);
        bool isWorldActive = (_worldSelectPanel != null && _worldSelectPanel.activeSelf);
        bool isSettingsActive = (_settingsPanel != null && _settingsPanel.activeSelf);

        // 1. Mouse-Reactive 3-Plane Parallax + Subtle Ambient Breathing
        Vector2 rawMouse = Vector2.zero;
        if (Screen.width > 0 && Screen.height > 0)
        {
            rawMouse.x = Mathf.Clamp((Input.mousePosition.x / Screen.width) * 2f - 1f, -1f, 1f);
            rawMouse.y = Mathf.Clamp((Input.mousePosition.y / Screen.height) * 2f - 1f, -1f, 1f);
        }
        Vector2 targetNorm = rawMouse + new Vector2(Mathf.Sin(t * 0.55f) * 0.16f, Mathf.Cos(t * 0.42f) * 0.12f);
        _parallaxNorm = Vector2.Lerp(_parallaxNorm, targetNorm, Mathf.Clamp01(5.5f * dt));

        if (_bgKeyArtRt != null)
        {
            _bgKeyArtRt.anchoredPosition = new Vector2(-_parallaxNorm.x * 26f, -_parallaxNorm.y * 14f);
        }
        if (_parallaxMidRt != null)
        {
            _parallaxMidRt.anchoredPosition = new Vector2(-_parallaxNorm.x * 42f, -_parallaxNorm.y * 22f);
        }
        if (_mainButtonsGroupRt != null && isMainActive)
        {
            _mainButtonsGroupRt.anchoredPosition = new Vector2(_parallaxNorm.x * 9f, _parallaxNorm.y * 4f);
        }

        // 2. Diagonal Speed-Streaks & Glowing Embers along Hero Trajectory
        for (int i = 0; i < _speedStreaks.Count; i++)
        {
            var st = _speedStreaks[i];
            if (st == null || st.Rt == null) continue;

            st.Progress += st.Speed * dt;
            if (st.Progress > 1f) st.Progress -= 1f;

            Vector2 pos = Vector2.Lerp(st.StartAnchor, st.EndAnchor, st.Progress);
            if (st.IsEmber)
            {
                float halfW = st.Length * 0.5f;
                float halfH = st.Thickness * 0.5f;
                st.Rt.anchorMin = new Vector2(pos.x - halfW, pos.y - halfH);
                st.Rt.anchorMax = new Vector2(pos.x + halfW, pos.y + halfH);
            }
            else
            {
                st.Rt.anchorMin = new Vector2(pos.x - st.Length * 0.5f, pos.y - st.Thickness * 0.5f);
                st.Rt.anchorMax = new Vector2(pos.x + st.Length * 0.5f, pos.y + st.Thickness * 0.5f);
            }

            if (st.Img != null)
            {
                float edgeFade = Mathf.Sin(st.Progress * Mathf.PI);
                float pulse = 0.78f + 0.22f * Mathf.Sin(t * 6.5f + st.Phase);
                Color c = st.Img.color;
                c.a = st.BaseAlpha * edgeFade * pulse;
                st.Img.color = c;
            }
        }

        // 3. Holographic Vertical Scan-Sweep across Midground
        if (_scanSweepRt != null)
        {
            float sweep = Mathf.Repeat(t / 5.5f, 1f);
            float y = Mathf.Lerp(0.03f, 1.01f, sweep);
            _scanSweepRt.anchorMin = new Vector2(0f, y);
            _scanSweepRt.anchorMax = new Vector2(1f, y + 0.007f);
        }

        // 4. Animated Pixel Courier Sprite Frame (Level Select Reticle)
        if (_sprCourierRun != null && _sprCourierRun.Length > 0)
        {
            _courierAnimTimer += dt;
            if (_courierAnimTimer >= 1f / 9.5f)
            {
                _courierAnimTimer = 0f;
                _courierAnimFrame = (_courierAnimFrame + 1) % _sprCourierRun.Length;
                Sprite spr = _sprCourierRun[_courierAnimFrame];
                if (spr != null && _lsCourierImg != null)
                {
                    _lsCourierImg.sprite = spr;
                }
            }
        }

        // 5. Live 18-Bar Audio / Bandwidth Spectrum Equalizer (Bottom-Left)
        for (int i = 0; i < _spectrumBars.Length; i++)
        {
            var bar = _spectrumBars[i];
            if (bar == null) continue;
            float norm = 0.14f
                + 0.44f * (0.5f + 0.5f * Mathf.Sin(t * 6.2f + i * 0.58f))
                + 0.30f * (0.5f + 0.5f * Mathf.Cos(t * 9.8f - i * 0.92f))
                + 0.12f * (0.5f + 0.5f * Mathf.Sin(t * 14.5f + i * 1.4f));
            norm = Mathf.Clamp(norm, 0.12f, 1.0f);
            bar.rectTransform.localScale = new Vector3(1f, norm, 1f);
            bar.color = norm > 0.78f
                ? new Color(1f, 0f, 0.26f, 0.92f)
                : new Color(0f, 0.85f, 1f, 0.58f + norm * 0.36f);
        }

        // 6. Independent Float & Scale Breath on Title Logo + Corner Shards
        if (_mainTitleRt != null && isMainActive)
        {
            _mainTitleRt.anchoredPosition = new Vector2(_parallaxNorm.x * 7f, _parallaxNorm.y * 4f + Mathf.Sin(t * 1.8f) * 3.5f);
        }
        if (_mainShardsRt != null && isMainActive)
        {
            _mainShardsRt.anchoredPosition = new Vector2(Mathf.Cos(t * 1.6f) * 2.5f, Mathf.Sin(t * 2.2f) * 5.0f);
            float s = 1.01f + Mathf.Sin(t * 2.0f) * 0.01f;
            _mainShardsRt.localScale = new Vector3(s, s, 1f);
        }
        if (_lsShardsRt != null && isWorldActive)
        {
            _lsShardsRt.anchoredPosition = new Vector2(Mathf.Cos(t * 1.6f) * 2.0f, Mathf.Sin(t * 2.2f) * 4.0f);
            float s = 1.01f + Mathf.Sin(t * 2.0f) * 0.01f;
            _lsShardsRt.localScale = new Vector3(s, s, 1f);
        }

        // 7. Kinetic Entrance Stagger + Smooth Hover Slide & Selection Energy Slash on Main Buttons
        if (isMainActive && _mainEntranceTimer < 1f)
        {
            _mainEntranceTimer = Mathf.Min(1f, _mainEntranceTimer + dt / 0.55f);
        }
        for (int i = 0; i < _mainButtons.Count; i++)
        {
            float entranceOffX = 0f;
            if (_mainEntranceTimer < 1f)
            {
                float u = Mathf.Clamp01((_mainEntranceTimer - i * 0.12f) / 0.55f);
                const float c1 = 1.70158f;
                const float c3 = c1 + 1f;
                float um1 = u - 1f;
                float eased = 1f + c3 * um1 * um1 * um1 + c1 * um1 * um1;
                entranceOffX = (1f - eased) * 0.18f;
            }
            AnimateFigmaButton(_mainButtons[i], i == _selectedMainIndex, slideDelta: -0.014f, hoverScale: 1.045f, dt, entranceOffX);
        }

        if (_mainSelectionBeamRt != null && isMainActive && _selectedMainIndex >= 0 && _selectedMainIndex < _mainButtons.Count)
        {
            var sel = _mainButtons[_selectedMainIndex];
            float targetY = (sel.BaseAnchorMin.y + sel.BaseAnchorMax.y) * 0.5f;
            float curY = (_mainSelectionBeamRt.anchorMin.y + _mainSelectionBeamRt.anchorMax.y) * 0.5f;
            float nextY = Mathf.Lerp(curY, targetY, Mathf.Clamp01(16f * dt));
            _mainSelectionBeamRt.anchorMin = new Vector2(0.605f, nextY - 0.058f);
            _mainSelectionBeamRt.anchorMax = new Vector2(1.020f, nextY + 0.058f);

            if (_mainSelectionBeamImg != null)
            {
                Color targetCol = sel.IsDanger
                    ? new Color(1f, 0f, 0.26f, 0.24f)
                    : new Color(0f, 0.85f, 1f, 0.22f);
                _mainSelectionBeamImg.color = Color.Lerp(_mainSelectionBeamImg.color, targetCol, Mathf.Clamp01(14f * dt));
            }
        }

        // 8. Smooth slide & scale on Level Select 4 visible slots
        int visibleIdx = _selectedLevelIndex - _levelScrollOffset;
        for (int i = 0; i < _levelSlotButtons.Count; i++)
        {
            AnimateFigmaButton(_levelSlotButtons[i], i == visibleIdx, slideDelta: 0.012f, hoverScale: 1.035f, dt, 0f);
        }

        // 9. Rotate Level Select & Settings Spinning Discs
        if (_discSpinBoost > 0f)
            _discSpinBoost = Mathf.Max(0f, _discSpinBoost - 180f * dt);

        float discRate = -12f - _discSpinBoost;
        if (_discRt != null && isWorldActive)
            _discRt.Rotate(0f, 0f, discRate * dt);
        if (_settingsDiscRt != null && isSettingsActive)
            _settingsDiscRt.Rotate(0f, 0f, -8f * dt);

        // 10. Intermittent Ambient Lightning FX (Lightning_1..8) over MyDoom Rift
        UpdateAmbientLightning(dt);
    }

    private static void AnimateFigmaButton(FigmaButtonItem b, bool selected, float slideDelta, float hoverScale, float dt, float entranceOffsetX = 0f)
    {
        if (b == null || b.RootRt == null) return;
        float targetSlide = selected ? slideDelta : 0f;
        float targetScale = selected ? hoverScale : 1.0f;

        b.CurrentSlide = Mathf.Lerp(b.CurrentSlide, targetSlide, 18f * dt);
        b.CurrentScale = Mathf.Lerp(b.CurrentScale, targetScale, 18f * dt);

        float shiftX = b.CurrentSlide + entranceOffsetX;
        b.RootRt.anchorMin = b.BaseAnchorMin + new Vector2(shiftX, 0f);
        b.RootRt.anchorMax = b.BaseAnchorMax + new Vector2(shiftX, 0f);
        b.RootRt.localScale = new Vector3(b.CurrentScale, b.CurrentScale, 1f);
    }

    private void TriggerLogoSurges(float duration = 0.24f, float intensity = 1.35f)
    {
        if (_mainCyanGlitch != null) _mainCyanGlitch.TriggerBurst(duration, intensity);
        if (_mainCrimsonGlitch != null) _mainCrimsonGlitch.TriggerBurst(duration, intensity);
        if (_lsCyanGlitch != null) _lsCyanGlitch.TriggerBurst(duration, intensity);
        if (_lsCrimsonGlitch != null) _lsCrimsonGlitch.TriggerBurst(duration, intensity);
    }

    private void TriggerLightningBurst()
    {
        if (_sprLightning == null || _sprLightning.Length == 0 || _lightningImg == null) return;
        _lightningFrame = 0;
        _lightningFrameTimer = 0f;
        _lightningImg.sprite = _sprLightning[0];
        _lightningImg.color = new Color(1f, 1f, 1f, 0.45f);
    }

    private void UpdateAmbientLightning(float dt)
    {
        if (_lightningImg == null || _sprLightning == null || _sprLightning.Length == 0) return;

        if (_lightningFrame >= 0)
        {
            _lightningFrameTimer += dt;
            if (_lightningFrameTimer >= 1f / 14f)
            {
                _lightningFrameTimer = 0f;
                _lightningFrame++;
                if (_lightningFrame >= _sprLightning.Length)
                {
                    _lightningFrame = -1;
                    _lightningImg.color = new Color(1f, 1f, 1f, 0f);
                }
                else
                {
                    _lightningImg.sprite = _sprLightning[_lightningFrame];
                }
            }
        }
        else
        {
            _lightningTimer -= dt;
            if (_lightningTimer <= 0f)
            {
                _lightningTimer = UnityEngine.Random.Range(4.0f, 7.5f);
                TriggerLightningBurst();
            }
        }
    }

    // =========================================================================
    // 1. ILLUSTRATED CYBER KEY ART STAGE + 3-PLANE PARALLAX & SPEED-STREAKS
    // =========================================================================
    private void BuildCyberNetworkBackdrop(Transform root)
    {
        // Layer 0: Illustrated 16:9 Key Art with overscan (-0.035..1.035) for smooth parallax travel
        _bgKeyArtImg = CreateSpriteImage(
            root,
            "CyberBG_KeyArt",
            _sprMainMenuArt ?? _sprCyberBgSpace,
            new Vector2(-0.035f, -0.035f),
            new Vector2(1.035f, 1.035f),
            Color.white);
        _bgKeyArtImg.preserveAspect = false;
        _bgKeyArtRt = _bgKeyArtImg.rectTransform;
        if (_bgKeyArtImg.sprite == null) _bgKeyArtImg.color = ColCyberBgDeep;

        // Layer 1: Soft Perimeter Vignette (preserves full center hero luminance while boosting left/bottom readability)
        var vignetteImg = CreateSpriteImage(root, "CyberBG_EdgeVignette", _sprEdgeVignette, Vector2.zero, Vector2.one, Color.white);
        vignetteImg.preserveAspect = false;
        vignetteImg.raycastTarget = false;

        // Layer 2: Midground Parallax Container (24 diagonal speed-streaks & embers + scan sweep)
        var midGo = new GameObject("CyberBG_ParallaxMid", typeof(RectTransform));
        midGo.transform.SetParent(root, false);
        _parallaxMidRt = midGo.GetComponent<RectTransform>();
        _parallaxMidRt.anchorMin = new Vector2(-0.04f, -0.04f);
        _parallaxMidRt.anchorMax = new Vector2(1.04f, 1.04f);
        _parallaxMidRt.offsetMin = Vector2.zero;
        _parallaxMidRt.offsetMax = Vector2.zero;

        Color[] streakPalette =
        {
            ColElectricCyan,
            ColStarkWhite,
            ColElectricCyan,
            ColCrimsonPink
        };
        Vector2 dashDir = new Vector2(1.0f, 0.445f).normalized; // +24 deg matching Courier trajectory

        for (int i = 0; i < 24; i++)
        {
            bool isEmber = (i % 3 == 2);
            Color baseCol = streakPalette[i % streakPalette.Length];
            float yBand = 0.08f + ((i * 0.137f) % 0.84f);
            float xOffset = ((i * 0.193f) % 0.65f) - 0.15f;
            Vector2 start = new Vector2(-0.14f + xOffset * 0.25f, yBand - 0.16f);
            Vector2 end = start + dashDir * 1.48f;

            if (isEmber)
            {
                float sz = 0.0085f + (i % 4) * 0.0028f;
                var emberImg = CreateSpriteImage(
                    _parallaxMidRt,
                    $"Cyber_Ember_{i}",
                    _sprDiamondPacket,
                    Vector2.zero,
                    new Vector2(sz, sz * (16f / 9f)),
                    baseCol);
                emberImg.preserveAspect = true;
                emberImg.raycastTarget = false;
                _speedStreaks.Add(new SpeedStreakItem
                {
                    Rt = emberImg.rectTransform,
                    Img = emberImg,
                    StartAnchor = start,
                    EndAnchor = end,
                    Progress = (i * 0.17f) % 1f,
                    Speed = 0.12f + (i % 5) * 0.032f,
                    Length = sz,
                    Thickness = sz * (16f / 9f),
                    BaseAlpha = 0.55f,
                    Phase = i * 0.7f,
                    IsEmber = true
                });
            }
            else
            {
                float len = 0.065f + (i % 4) * 0.025f;
                float thick = 0.0018f + (i % 2) * 0.0012f;
                var streakImg = CreateRectPanel(
                    _parallaxMidRt,
                    $"Cyber_SpeedStreak_{i}",
                    Vector2.zero,
                    new Vector2(len, thick),
                    baseCol);
                streakImg.raycastTarget = false;
                streakImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 24f);
                _speedStreaks.Add(new SpeedStreakItem
                {
                    Rt = streakImg.rectTransform,
                    Img = streakImg,
                    StartAnchor = start,
                    EndAnchor = end,
                    Progress = (i * 0.29f) % 1f,
                    Speed = 0.26f + (i % 4) * 0.075f,
                    Length = len,
                    Thickness = thick,
                    BaseAlpha = 0.26f + (i % 3) * 0.07f,
                    Phase = i * 1.1f,
                    IsEmber = false
                });
            }
        }

        // Translucent holographic scan-sweep bar
        var sweepImg = CreateRectPanel(
            _parallaxMidRt,
            "Cyber_ScanSweep",
            new Vector2(0f, 0.20f),
            new Vector2(1f, 0.207f),
            new Color(0f, 0.85f, 1f, 0.14f));
        sweepImg.raycastTarget = false;
        _scanSweepRt = sweepImg.rectTransform;

        // Layer 3: Ambient 8-Frame Lightning Overlay positioned over upper-center crimson sky rift
        var fxGo = new GameObject("AmbientLightning_FX", typeof(RectTransform), typeof(Image));
        fxGo.transform.SetParent(root, false);
        var fxRt = fxGo.GetComponent<RectTransform>();
        fxRt.anchorMin = new Vector2(0.35f, 0.45f);
        fxRt.anchorMax = new Vector2(0.66f, 1.00f);
        fxRt.offsetMin = Vector2.zero;
        fxRt.offsetMax = Vector2.zero;

        _lightningImg = fxGo.GetComponent<Image>();
        if (_sprLightning != null && _sprLightning.Length > 0)
            _lightningImg.sprite = _sprLightning[0];
        _lightningImg.preserveAspect = true;
        _lightningImg.color = new Color(1f, 1f, 1f, 0f);
        _lightningImg.raycastTarget = false;
    }

    // =========================================================================
    // FOOTER (WITH EDGE-ONLY TOP RIPPLE) & GLITCH TRANSITION OVERLAY
    // =========================================================================
    private void BuildSharedFooter(Transform root)
    {
        var footerImg = CreateSpriteImage(
            root,
            "Figma_FooterBar",
            _sprFooter,
            new Vector2(0f, 0f),
            new Vector2(1f, 0.046f),
            Color.white);
        footerImg.preserveAspect = false;
        footerImg.raycastTarget = false;

        if (_sprFooter == null)
        {
            footerImg.color = new Color32(14, 14, 14, 255);
            CreateRectPanel(footerImg.transform, "FooterRedFallback", Vector2.zero, new Vector2(0.35f, 1f), ColCrimsonPink).raycastTarget = false;
        }

        // Only wave the jagged TOP border of Footer (bottomEdgeEnd = 0.0f keeps y=0 flush!)
        var footerWave = footerImg.gameObject.AddComponent<UIWaterWaveEffect>();
        footerWave.edgeOnly = true;
        footerWave.segmentsX = 28;
        footerWave.segmentsY = 4;
        footerWave.topEdgeStart = 0.65f;
        footerWave.bottomEdgeEnd = 0.0f;
        footerWave.sideEdgeWidth = 0.0f;
        footerWave.amplitudeY = 2.6f;
        footerWave.amplitudeX = 0f;
        footerWave.frequencyX = 16f;
        footerWave.waveSpeed = 2.2f;

        _footerModeTagText = PixelUIKit.CreatePixelLabel(
            footerImg.transform,
            "FooterModeTag",
            "CARRY IT OUT  //  MAIN MENU",
            new Vector2(0.014f, 0.14f),
            new Vector2(0.315f, 0.90f),
            14,
            ColStarkWhite,
            TextAnchor.MiddleLeft,
            false);

        _footerHintText = PixelUIKit.CreatePixelLabel(
            footerImg.transform,
            "FooterHintText",
            "[W/S] PILIH   •   [ENTER] KONFIRMASI   •   [T] TUTORIAL   •   [ESC] KELUAR",
            new Vector2(0.365f, 0.08f),
            new Vector2(0.985f, 0.84f),
            13,
            ColStarkWhite,
            TextAnchor.MiddleRight,
            true);
    }

    private void BuildGlitchTransitionOverlay(Transform root)
    {
        _glitchOverlayGo = new GameObject("GlitchTransition_Overlay", typeof(RectTransform));
        _glitchOverlayGo.transform.SetParent(root, false);
        var rt = _glitchOverlayGo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        _glitchFlashImg = CreateRectPanel(_glitchOverlayGo.transform, "GlitchFlash", Vector2.zero, Vector2.one, new Color(0f, 0.85f, 1f, 0f));
        _glitchFlashImg.raycastTarget = false;

        _glitchBars = new Image[14];
        for (int i = 0; i < _glitchBars.Length; i++)
        {
            var bar = CreateRectPanel(_glitchOverlayGo.transform, $"GlitchTearBar_{i}", Vector2.zero, new Vector2(1f, 0.03f), ColElectricCyan);
            bar.raycastTarget = false;
            bar.gameObject.SetActive(false);
            _glitchBars[i] = bar;
        }

        _glitchOverlayGo.SetActive(false);
    }

    private void StartMenuTransition(Action onMidpointSwap)
    {
        if (!Application.isPlaying || _glitchOverlayGo == null)
        {
            onMidpointSwap?.Invoke();
            return;
        }

        if (_transitionRoutine != null)
        {
            StopCoroutine(_transitionRoutine);
            _transitionRoutine = null;
            ResetPanelOffsets();
        }
        _transitionRoutine = StartCoroutine(GlitchTransitionRoutine(onMidpointSwap));
    }

    private void ResetPanelOffsets()
    {
        if (_mainPanel != null) _mainPanel.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
        if (_worldSelectPanel != null) _worldSelectPanel.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
        if (_settingsPanel != null) _settingsPanel.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
    }

    private IEnumerator GlitchTransitionRoutine(Action onMidpointSwap)
    {
        _glitchOverlayGo.SetActive(true);
        _glitchOverlayGo.transform.SetAsLastSibling();

        AudioManager.PlayUIOpen();
        TriggerLightningBurst();
        TriggerLogoSurges(0.24f, 1.5f);

        RectTransform outgoingRt = GetActivePanelRt();
        const float totalDur = 0.28f;
        const float midpoint = 0.12f;
        float elapsed = 0f;
        float stepTimer = 99f;
        bool swapped = false;

        Color[] glitchPalette =
        {
            ColElectricCyan,
            ColCrimsonPink,
            ColStarkWhite,
            Color.black
        };

        while (elapsed < totalDur)
        {
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            stepTimer += dt;

            if (!swapped && elapsed >= midpoint)
            {
                swapped = true;
                if (outgoingRt != null) outgoingRt.anchoredPosition = Vector2.zero;
                onMidpointSwap?.Invoke();
                TriggerLogoSurges(0.22f, 1.35f);
            }

            float flashFrac = elapsed < midpoint
                ? elapsed / midpoint
                : 1f - Mathf.Clamp01((elapsed - midpoint) / (totalDur - midpoint));
            _glitchFlashImg.color = new Color(0.10f, 0.90f, 1f, flashFrac * 0.42f);

            if (stepTimer >= 0.036f)
            {
                stepTimer = 0f;
                float norm = elapsed / totalDur;
                int activeCount = elapsed < midpoint
                    ? UnityEngine.Random.Range(7, 13)
                    : Mathf.Max(2, Mathf.RoundToInt((1f - (elapsed - midpoint) / (totalDur - midpoint)) * 11f));

                for (int i = 0; i < _glitchBars.Length; i++)
                {
                    var bar = _glitchBars[i];
                    if (i < activeCount)
                    {
                        bar.gameObject.SetActive(true);
                        float y0 = UnityEngine.Random.Range(0.02f, 0.94f);
                        float h = UnityEngine.Random.Range(0.008f, 0.048f);
                        float x0 = UnityEngine.Random.value < 0.35f ? 0f : UnityEngine.Random.Range(0.02f, 0.45f);
                        float w = UnityEngine.Random.Range(0.25f, 0.98f - x0);

                        var brt = bar.rectTransform;
                        brt.anchorMin = new Vector2(x0, y0);
                        brt.anchorMax = new Vector2(Mathf.Min(1f, x0 + w), Mathf.Min(1f, y0 + h));

                        Color col = glitchPalette[UnityEngine.Random.Range(0, glitchPalette.Length)];
                        col.a = UnityEngine.Random.Range(0.45f, 0.88f) * (1f - norm * 0.35f);
                        bar.color = col;
                    }
                    else
                    {
                        bar.gameObject.SetActive(false);
                    }
                }

                if (!swapped && outgoingRt != null)
                {
                    outgoingRt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-20f, 20f), UnityEngine.Random.Range(-4f, 4f));
                }
            }

            if (swapped)
            {
                RectTransform incomingRt = GetActivePanelRt();
                if (incomingRt != null)
                {
                    float settle = Mathf.Clamp01((elapsed - midpoint) / (totalDur - midpoint));
                    float easeOut = 1f - (1f - settle) * (1f - settle);
                    incomingRt.anchoredPosition = new Vector2(Mathf.Lerp(18f, 0f, easeOut), 0f);
                }
            }

            yield return null;
        }

        if (!swapped)
        {
            onMidpointSwap?.Invoke();
        }

        ResetPanelOffsets();
        for (int i = 0; i < _glitchBars.Length; i++)
            _glitchBars[i].gameObject.SetActive(false);
        _glitchFlashImg.color = new Color(0f, 0.85f, 1f, 0f);
        _glitchOverlayGo.SetActive(false);
        _transitionRoutine = null;
    }

    private RectTransform GetActivePanelRt()
    {
        if (_worldSelectPanel != null && _worldSelectPanel.activeSelf) return _worldSelectPanel.GetComponent<RectTransform>();
        if (_settingsPanel != null && _settingsPanel.activeSelf) return _settingsPanel.GetComponent<RectTransform>();
        if (_mainPanel != null && _mainPanel.activeSelf) return _mainPanel.GetComponent<RectTransform>();
        return null;
    }

    // =========================================================================
    // PANEL 1: MAIN MENU (HERO-FRAMING LOGO + KINETIC FIGMA BUTTONS + HUD)
    // =========================================================================
    private void BuildMainMenu()
    {
        _mainPanel = new GameObject("Main_Panel", typeof(RectTransform));
        _mainPanel.transform.SetParent(_canvas.transform, false);
        var rt = _mainPanel.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        // Bottom-Left Live 18-Bar Audio / Bandwidth Spectrum Equalizer
        var specRoot = new GameObject("Main_SpectrumHUD", typeof(RectTransform));
        specRoot.transform.SetParent(_mainPanel.transform, false);
        var specRt = specRoot.GetComponent<RectTransform>();
        specRt.anchorMin = new Vector2(0.026f, 0.068f);
        specRt.anchorMax = new Vector2(0.315f, 0.160f);
        specRt.offsetMin = Vector2.zero;
        specRt.offsetMax = Vector2.zero;

        PixelUIKit.CreatePixelLabel(
            specRoot.transform,
            "SpecHeader",
            "NET_SIGNAL // 1280 MBPS",
            new Vector2(0f, 0.72f),
            new Vector2(1f, 1.0f),
            11,
            ColElectricCyan,
            TextAnchor.MiddleLeft,
            true);

        float barSpan = 1f / _spectrumBars.Length;
        for (int i = 0; i < _spectrumBars.Length; i++)
        {
            float x0 = i * barSpan + 0.008f;
            float x1 = (i + 1) * barSpan - 0.008f;
            var bar = CreateRectPanel(
                specRoot.transform,
                $"SpectrumBar_{i}",
                new Vector2(x0, 0f),
                new Vector2(x1, 0.66f),
                ColElectricCyan);
            bar.raycastTarget = false;
            bar.rectTransform.pivot = new Vector2(0.5f, 0f);
            bar.rectTransform.localScale = new Vector3(1f, 0.35f + ((i * 3) % 5) * 0.12f, 1f);
            _spectrumBars[i] = bar;
        }

        // Separated 4-Layer Glitch Logo sized cleanly over the dark inked left skyscrapers
        BuildGlitchTitleLogo(
            _mainPanel.transform,
            "TitleScreen_CIO",
            new Vector2(0.022f, 0.280f),
            new Vector2(0.455f, 0.845f),
            out _mainTitleRt,
            out _mainShardsRt,
            out _mainCyanGlitch,
            out _mainCrimsonGlitch);

        // Foreground Parallax Container holding Selection Energy Slash + 3 Jagged Figma Buttons
        var btnGroupGo = new GameObject("Main_ButtonsGroup", typeof(RectTransform));
        btnGroupGo.transform.SetParent(_mainPanel.transform, false);
        _mainButtonsGroupRt = btnGroupGo.GetComponent<RectTransform>();
        _mainButtonsGroupRt.anchorMin = Vector2.zero;
        _mainButtonsGroupRt.anchorMax = Vector2.one;
        _mainButtonsGroupRt.offsetMin = Vector2.zero;
        _mainButtonsGroupRt.offsetMax = Vector2.zero;

        _mainSelectionBeamImg = CreateRectPanel(
            _mainButtonsGroupRt,
            "Main_SelectionBeam",
            new Vector2(0.605f, 0.587f),
            new Vector2(1.020f, 0.703f),
            new Color(0f, 0.85f, 1f, 0.22f));
        _mainSelectionBeamImg.raycastTarget = false;
        _mainSelectionBeamRt = _mainSelectionBeamImg.rectTransform;
        _mainSelectionBeamRt.localRotation = Quaternion.Euler(0f, 0f, -2.5f);

        AddFigmaButton(
            _mainButtonsGroupRt,
            _mainButtons,
            index: 0,
            name: "FigmaBtn_Play",
            normalSprite: _sprBtn1 ?? _fallbackCyanSpr,
            hoverSprite: _sprBtn1Hover ?? _fallbackWhiteSpr,
            iconName: "play",
            label: "PLAY",
            fontSize: 38,
            slopeDeg: 0.6f,
            boxOnLeft: true,
            isDanger: false,
            aMin: new Vector2(0.640f, 0.570f),
            aMax: new Vector2(0.958f, 0.720f),
            description: "Pilih World 0–5, Tutorial, atau Boss Rush.",
            onHover: idx => SelectMainButton(idx, playSound: true),
            onClick: OpenWorldSelect);

        AddFigmaButton(
            _mainButtonsGroupRt,
            _mainButtons,
            index: 1,
            name: "FigmaBtn_Settings",
            normalSprite: _sprBtn2 ?? _fallbackCyanSpr,
            hoverSprite: _sprBtn2Hover ?? _fallbackWhiteSpr,
            iconName: "keys",
            label: "SETTINGS",
            fontSize: 34,
            slopeDeg: -0.4f,
            boxOnLeft: false,
            isDanger: false,
            aMin: new Vector2(0.640f, 0.405f),
            aMax: new Vector2(0.958f, 0.555f),
            description: "Lihat kontrol keyboard, tombol sentuh, dan getar gamepad.",
            onHover: idx => SelectMainButton(idx, playSound: true),
            onClick: OpenSettings);

        AddFigmaButton(
            _mainButtonsGroupRt,
            _mainButtons,
            index: 2,
            name: "FigmaBtn_Exit",
            normalSprite: _sprBtn3 ?? _fallbackCrimsonSpr,
            hoverSprite: _sprBtn3Hover ?? _fallbackWhiteSpr,
            iconName: "power",
            label: "EXIT",
            fontSize: 38,
            slopeDeg: 0.6f,
            boxOnLeft: true,
            isDanger: true,
            aMin: new Vector2(0.640f, 0.240f),
            aMax: new Vector2(0.958f, 0.390f),
            description: "Keluar dari permainan.",
            onHover: idx => SelectMainButton(idx, playSound: true),
            onClick: () => Application.Quit());
    }

    private void BuildGlitchTitleLogo(
        Transform parent,
        string namePrefix,
        Vector2 aMin,
        Vector2 aMax,
        out RectTransform containerRt,
        out RectTransform shardsRt,
        out UIGlitchSliceEffect cyanGlitch,
        out UIGlitchSliceEffect crimsonGlitch)
    {
        var holder = new GameObject(namePrefix + "_GlitchGroup", typeof(RectTransform));
        holder.transform.SetParent(parent, false);
        containerRt = holder.GetComponent<RectTransform>();
        containerRt.anchorMin = aMin;
        containerRt.anchorMax = aMax;
        containerRt.offsetMin = Vector2.zero;
        containerRt.offsetMax = Vector2.zero;

        bool hasSeparated = _sprTitleBase != null && _sprTitleGlitchCyan != null && _sprTitleGlitchCrimson != null && _sprTitleShards != null;

        if (hasSeparated)
        {
            // 1. Painted Crimson Glitch Layer (behind, animates leftward)
            var crimsonImg = CreateSpriteImage(holder.transform, namePrefix + "_GlitchCrimson", _sprTitleGlitchCrimson, Vector2.zero, Vector2.one, Color.white);
            crimsonImg.preserveAspect = true;

            // 2. Painted Cyan Glitch Layer (behind base letters, animates rightward)
            var cyanImg = CreateSpriteImage(holder.transform, namePrefix + "_GlitchCyan", _sprTitleGlitchCyan, Vector2.zero, Vector2.one, Color.white);
            cyanImg.preserveAspect = true;

            // 3. Rock-Solid White+Black "CARRY IT OUT" Base Lettering
            var baseImg = CreateSpriteImage(holder.transform, namePrefix + "_Base", _sprTitleBase, Vector2.zero, Vector2.one, Color.white);
            baseImg.preserveAspect = true;

            // 4. Independent Floating Corner Shards Layer
            var shardsImg = CreateSpriteImage(holder.transform, namePrefix + "_Shards", _sprTitleShards, Vector2.zero, Vector2.one, Color.white);
            shardsImg.preserveAspect = true;
            shardsRt = shardsImg.rectTransform;

            crimsonGlitch = crimsonImg.gameObject.AddComponent<UIGlitchSliceEffect>();
            crimsonGlitch.continuousShimmer = true;
            crimsonGlitch.horizontalBias = -1f;
            crimsonGlitch.sliceCount = 14;
            crimsonGlitch.maxHorizontalTear = 22f;
            crimsonGlitch.targetBaseRt = baseImg.rectTransform;

            cyanGlitch = cyanImg.gameObject.AddComponent<UIGlitchSliceEffect>();
            cyanGlitch.continuousShimmer = true;
            cyanGlitch.horizontalBias = 1f;
            cyanGlitch.sliceCount = 14;
            cyanGlitch.maxHorizontalTear = 24f;
        }
        else
        {
            shardsRt = null;
            crimsonGlitch = null;
            var mainImg = CreateSpriteImage(holder.transform, namePrefix, _sprTitleLogo, Vector2.zero, Vector2.one, Color.white);
            mainImg.preserveAspect = true;
            if (_sprTitleLogo == null)
            {
                mainImg.color = Color.clear;
                PixelUIKit.CreatePixelLabel(mainImg.transform, "FallbackTitle", "CARRY IT\nOUT", Vector2.zero, Vector2.one, 64, ColStarkWhite, TextAnchor.MiddleCenter, false);
            }
            cyanGlitch = mainImg.gameObject.AddComponent<UIGlitchSliceEffect>();
            cyanGlitch.continuousShimmer = false;
            cyanGlitch.targetLogoRt = mainImg.rectTransform;
        }
    }

    private FigmaButtonItem AddFigmaButton(
        Transform parent,
        List<FigmaButtonItem> list,
        int index,
        string name,
        Sprite normalSprite,
        Sprite hoverSprite,
        string iconName,
        string label,
        int fontSize,
        float slopeDeg,
        bool boxOnLeft,
        bool isDanger,
        Vector2 aMin,
        Vector2 aMax,
        string description,
        Action<int> onHover,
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
        img.sprite = normalSprite;
        img.preserveAspect = false;
        img.raycastTarget = true;
        img.color = Color.white;

        // Edge-Only Liquid Wave attached ONLY to BgImage (interior, hatched box & text stay 100% steady)
        var bgWave = go.AddComponent<UIWaterWaveEffect>();
        bgWave.edgeOnly = true;
        bgWave.segmentsX = 28;
        bgWave.segmentsY = 8;
        bgWave.frequencyX = 13.5f;
        bgWave.frequencyY = 7.0f;
        bgWave.topEdgeStart = 0.74f;
        bgWave.bottomEdgeEnd = 0.28f;
        bgWave.sideEdgeWidth = 0.06f;
        bgWave.amplitudeY = 4.2f;
        bgWave.amplitudeX = 2.2f;
        bgWave.waveSpeed = 3.2f;
        bgWave.phaseOffset = index * 1.15f;

        Vector2 iconMin = boxOnLeft ? new Vector2(0.068f, 0.390f) : new Vector2(0.785f, 0.475f);
        Vector2 iconMax = boxOnLeft ? new Vector2(0.148f, 0.650f) : new Vector2(0.865f, 0.730f);
        var iconImg = CreateSpriteImage(go.transform, "BoxIcon", PixelUIKit.GetIcon(iconName), iconMin, iconMax, ColStarkWhite);
        iconImg.preserveAspect = true;

        Vector2 lblMin = boxOnLeft ? new Vector2(0.210f, 0.260f) : new Vector2(0.085f, 0.320f);
        Vector2 lblMax = boxOnLeft ? new Vector2(0.895f, 0.800f) : new Vector2(0.730f, 0.840f);

        var shadowTxt = PixelUIKit.CreatePixelLabel(
            go.transform,
            "LabelShadow",
            label,
            lblMin + new Vector2(0.004f, -0.022f),
            lblMax + new Vector2(0.004f, -0.022f),
            fontSize,
            new Color(0f, 0f, 0f, 0.32f),
            TextAnchor.MiddleCenter,
            false);
        shadowTxt.rectTransform.localRotation = Quaternion.Euler(0f, 0f, slopeDeg);

        var titleTxt = PixelUIKit.CreatePixelLabel(
            go.transform,
            "Label",
            label,
            lblMin,
            lblMax,
            fontSize,
            isDanger ? ColStarkWhite : ColInkDark,
            TextAnchor.MiddleCenter,
            false);
        titleTxt.rectTransform.localRotation = Quaternion.Euler(0f, 0f, slopeDeg);

        var item = new FigmaButtonItem
        {
            Index = index,
            RootRt = rt,
            BgImage = img,
            NormalSprite = normalSprite,
            HoverSprite = hoverSprite,
            BoxIconImg = iconImg,
            TitleShadowText = shadowTxt,
            TitleText = titleTxt,
            BgWave = bgWave,
            BaseAnchorMin = aMin,
            BaseAnchorMax = aMax,
            BaseSlopeDeg = slopeDeg,
            IsDanger = isDanger,
            HoverBoxOnLeft = boxOnLeft,
            Description = description,
            OnActivate = onClick
        };

        if (list != null) list.Add(item);

        var btn = go.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = img;
        int captured = index;
        btn.onClick.AddListener(() =>
        {
            if (Application.isPlaying) AudioManager.PlayUIClick();
            onClick?.Invoke();
        });

        var trigger = go.AddComponent<EventTrigger>();
        var enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enterEntry.callback.AddListener(_ => onHover?.Invoke(captured));
        trigger.triggers.Add(enterEntry);

        var exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exitEntry.callback.AddListener(_ =>
        {
            if (list == null) ApplyFigmaButtonVisual(item, selected: false, instant: false);
        });
        trigger.triggers.Add(exitEntry);

        ApplyFigmaButtonVisual(item, selected: false, instant: true);
        return item;
    }

    private void SelectMainButton(int index, bool playSound, bool instant = false)
    {
        if (_mainButtons.Count == 0) return;
        int clamped = Mathf.Clamp(index, 0, _mainButtons.Count - 1);
        bool changed = _selectedMainIndex != clamped;
        _selectedMainIndex = clamped;

        if (playSound && changed && Application.isPlaying)
        {
            AudioManager.PlayUIClick();
            TriggerLightningBurst();
            TriggerLogoSurges(0.18f, 1.15f);
        }

        if (_footerHintText != null && (_mainPanel == null || _mainPanel.activeSelf))
        {
            _footerHintText.text = $"{_mainButtons[_selectedMainIndex].Description}   |   [W/S] PILIH   [ENTER] MASUK";
        }

        for (int i = 0; i < _mainButtons.Count; i++)
        {
            ApplyFigmaButtonVisual(_mainButtons[i], i == _selectedMainIndex, instant);
        }
    }

    private static void ApplyFigmaButtonVisual(FigmaButtonItem b, bool selected, bool instant)
    {
        if (b == null || b.BgImage == null) return;

        if (selected)
        {
            b.BgImage.sprite = b.HoverSprite != null ? b.HoverSprite : b.NormalSprite;
            b.TitleText.color = Color.black;
            b.TitleShadowText.color = b.IsDanger
                ? new Color(0f, 0.85f, 1f, 0.32f)
                : new Color(1f, 0f, 0.26f, 0.28f);
            if (b.BoxIconImg != null)
            {
                b.BoxIconImg.color = b.IsDanger ? ColInkDark : ColStarkWhite;
            }
            if (b.BgWave != null) b.BgWave.SetWaveIntensity(7.2f, 4.0f, 5.8f);
        }
        else
        {
            b.BgImage.sprite = b.NormalSprite;
            b.TitleText.color = b.IsDanger ? ColStarkWhite : ColInkDark;
            b.TitleShadowText.color = b.IsDanger
                ? new Color(0f, 0f, 0f, 0.45f)
                : new Color(1f, 1f, 1f, 0.25f);
            if (b.BoxIconImg != null)
            {
                b.BoxIconImg.color = ColStarkWhite;
            }
            if (b.BgWave != null) b.BgWave.SetWaveIntensity(4.2f, 2.2f, 3.2f);
        }

        if (instant && b.RootRt != null)
        {
            b.CurrentSlide = 0f;
            b.CurrentScale = 1f;
            b.RootRt.anchorMin = b.BaseAnchorMin;
            b.RootRt.anchorMax = b.BaseAnchorMax;
            b.RootRt.localScale = Vector3.one;
        }
    }

    // =========================================================================
    // PANEL 2: LEVEL SELECT (FIGMA "Level Select Recreation")
    // =========================================================================
    private void BuildWorldSelectPanel()
    {
        _worldSelectPanel = new GameObject("WorldSelect_Panel", typeof(RectTransform));
        _worldSelectPanel.transform.SetParent(_canvas.transform, false);
        var rt = _worldSelectPanel.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var discImg = CreateSpriteImage(
            _worldSelectPanel.transform,
            "Spinning_Disc",
            _sprSpinningDisc ?? GetFallbackRingSprite(),
            new Vector2(0.400f, 0.045f),
            new Vector2(0.990f, 0.985f),
            new Color(0.55f, 0.88f, 1f, 0.42f));
        discImg.preserveAspect = true;
        _discRt = discImg.rectTransform;

        // Live Reticle Core inside Spinning_Disc center (animated Courier + live sector code)
        Sprite coreBadgeSpr = PixelUIKit.GetSteppedSprite(
            "ls_core_badge",
            64,
            64,
            new Color32(0, 47, 64, 210),
            ColElectricCyan,
            Color.black,
            3,
            8);
        var coreBadge = CreateSpriteImage(
            _worldSelectPanel.transform,
            "LS_DiscCoreBadge",
            coreBadgeSpr,
            new Vector2(0.625f, 0.445f),
            new Vector2(0.765f, 0.635f),
            Color.white);
        coreBadge.type = Image.Type.Sliced;
        coreBadge.raycastTarget = false;

        Sprite initialCourier = (_sprCourierRun != null && _sprCourierRun.Length > 0) ? _sprCourierRun[0] : null;
        _lsCourierImg = CreateSpriteImage(
            coreBadge.transform,
            "DiscCourierSprite",
            initialCourier,
            new Vector2(0.18f, 0.30f),
            new Vector2(0.82f, 0.90f),
            Color.white);
        _lsCourierImg.preserveAspect = true;
        if (initialCourier == null) _lsCourierImg.color = Color.clear;

        _lsCoreCodeText = PixelUIKit.CreatePixelLabel(
            coreBadge.transform,
            "DiscSectorCode",
            "SEC-00",
            new Vector2(0.08f, 0.06f),
            new Vector2(0.92f, 0.28f),
            14,
            ColElectricCyan,
            TextAnchor.MiddleCenter,
            true);

        BuildGlitchTitleLogo(
            _worldSelectPanel.transform,
            "LS_TitleScreen_CIO",
            new Vector2(0.030f, 0.610f),
            new Vector2(0.425f, 0.960f),
            out _,
            out _lsShardsRt,
            out _lsCyanGlitch,
            out _lsCrimsonGlitch);

        _lsBackButton = AddFigmaButton(
            _worldSelectPanel.transform,
            null,
            index: 99,
            name: "LS_BtnBack",
            normalSprite: _sprBtn3 ?? _fallbackCrimsonSpr,
            hoverSprite: _sprBtn3Hover ?? _fallbackWhiteSpr,
            iconName: "back",
            label: "BACK",
            fontSize: 22,
            slopeDeg: 0.6f,
            boxOnLeft: true,
            isDanger: true,
            aMin: new Vector2(0.810f, 0.878f),
            aMax: new Vector2(0.968f, 0.958f),
            description: "Kembali ke Main Menu.",
            onHover: _ => ApplyFigmaButtonVisual(_lsBackButton, selected: true, instant: false),
            onClick: ClosePanels);

        PopulateLevelCatalog();

        Vector2[] slotMins =
        {
            new Vector2(0.042f, 0.470f),
            new Vector2(0.042f, 0.340f),
            new Vector2(0.042f, 0.210f),
            new Vector2(0.042f, 0.080f)
        };
        Vector2[] slotMaxs =
        {
            new Vector2(0.372f, 0.592f),
            new Vector2(0.372f, 0.462f),
            new Vector2(0.372f, 0.332f),
            new Vector2(0.372f, 0.202f)
        };

        for (int s = 0; s < 4; s++)
        {
            bool leftBox = (s % 2 == 0);
            int slotIndex = s;
            AddFigmaButton(
                _worldSelectPanel.transform,
                _levelSlotButtons,
                index: s,
                name: $"LS_Slot_{s}",
                normalSprite: (leftBox ? _sprBtn1 : _sprBtn2) ?? _fallbackCyanSpr,
                hoverSprite: (leftBox ? _sprBtn1Hover : _sprBtn2Hover) ?? _fallbackWhiteSpr,
                iconName: "route",
                label: $"STAGE {s + 1}",
                fontSize: 22,
                slopeDeg: leftBox ? 0.6f : -0.4f,
                boxOnLeft: leftBox,
                isDanger: false,
                aMin: slotMins[s],
                aMax: slotMaxs[s],
                description: "",
                onHover: _ => SelectLevel(_levelScrollOffset + slotIndex, playSound: true),
                onClick: () => ActivateLevel(_levelScrollOffset + slotIndex));
        }

        Sprite scrollChipSpr = PixelUIKit.GetSteppedSprite(
            "ls_scroll_btn", 48, 48,
            new Color32(0, 47, 64, 240),
            new Color32(0, 217, 255, 255),
            Color.black, 3, 8);

        var upBtnImg = CreateSpriteImage(_worldSelectPanel.transform, "LS_ScrollUp", scrollChipSpr, new Vector2(0.382f, 0.495f), new Vector2(0.414f, 0.555f), Color.white);
        upBtnImg.type = Image.Type.Sliced;
        upBtnImg.raycastTarget = true;
        _lsScrollUpBtn = upBtnImg.gameObject.AddComponent<Button>();
        _lsScrollUpBtn.onClick.AddListener(() => ScrollLevelWindow(-1));
        PixelUIKit.CreatePixelLabel(upBtnImg.transform, "Lbl", "^", Vector2.zero, Vector2.one, 20, ColElectricCyan, TextAnchor.MiddleCenter, false);

        _lsScrollCounterText = PixelUIKit.CreatePixelLabel(
            _worldSelectPanel.transform,
            "LS_ScrollCount",
            "1/7",
            new Vector2(0.376f, 0.305f),
            new Vector2(0.420f, 0.365f),
            13,
            ColStarkWhite,
            TextAnchor.MiddleCenter,
            true);

        var dnBtnImg = CreateSpriteImage(_worldSelectPanel.transform, "LS_ScrollDown", scrollChipSpr, new Vector2(0.382f, 0.115f), new Vector2(0.414f, 0.175f), Color.white);
        dnBtnImg.type = Image.Type.Sliced;
        dnBtnImg.raycastTarget = true;
        _lsScrollDownBtn = dnBtnImg.gameObject.AddComponent<Button>();
        _lsScrollDownBtn.onClick.AddListener(() => ScrollLevelWindow(1));
        PixelUIKit.CreatePixelLabel(dnBtnImg.transform, "Lbl", "v", Vector2.zero, Vector2.one, 20, ColElectricCyan, TextAnchor.MiddleCenter, false);

        var info1Img = CreateSpriteImage(
            _worldSelectPanel.transform,
            "LS_Info_1_Card",
            _sprInfo1,
            new Vector2(0.470f, 0.085f),
            new Vector2(0.955f, 0.345f),
            Color.white);
        info1Img.preserveAspect = false;
        info1Img.raycastTarget = true;
        if (_sprInfo1 == null) info1Img.color = ColDarkTeal;
        AttachCardEdgeWave(info1Img.gameObject, phaseOffset: 0.4f);

        var infoBtn = info1Img.gameObject.AddComponent<Button>();
        infoBtn.transition = Selectable.Transition.None;
        infoBtn.targetGraphic = info1Img;
        infoBtn.onClick.AddListener(ActivateSelectedLevel);

        _lsStatsText = PixelUIKit.CreatePixelLabel(
            info1Img.transform,
            "InfoStats",
            "3 STAGE  •  TTL 120s",
            new Vector2(0.100f, 0.56f),
            new Vector2(0.900f, 0.75f),
            17,
            ColElectricCyan,
            TextAnchor.MiddleLeft,
            true);

        _lsDescText = PixelUIKit.CreatePixelLabel(
            info1Img.transform,
            "InfoDesc",
            "",
            new Vector2(0.100f, 0.30f),
            new Vector2(0.900f, 0.55f),
            16,
            ColStarkWhite,
            TextAnchor.MiddleLeft,
            false);

        _lsActionText = PixelUIKit.CreatePixelLabel(
            info1Img.transform,
            "InfoAction",
            "[ENTER / KLIK] MULAI MISI >>",
            new Vector2(0.100f, 0.14f),
            new Vector2(0.900f, 0.29f),
            14,
            ColNeonMint,
            TextAnchor.MiddleRight,
            true);

        var info2Img = CreateSpriteImage(
            _worldSelectPanel.transform,
            "LS_Info_2_Ribbon",
            _sprInfo2,
            new Vector2(0.560f, 0.295f),
            new Vector2(0.865f, 0.382f),
            Color.white);
        info2Img.preserveAspect = false;
        if (_sprInfo2 == null) info2Img.color = ColStarkWhite;
        AttachCardEdgeWave(info2Img.gameObject, phaseOffset: 1.8f);

        _lsRibbonTitleText = PixelUIKit.CreatePixelLabel(
            info2Img.transform,
            "RibbonTitle",
            "WORLD 00 // TUTORIAL",
            new Vector2(0.115f, 0.250f),
            new Vector2(0.885f, 0.840f),
            22,
            ColInkDark,
            TextAnchor.MiddleCenter,
            false);

        int defaultIdx = 0;
        if (TutorialWorldBuilder.HasGraduatedTutorialWorld)
        {
            for (int i = _levelEntries.Count - 2; i >= 1; i--)
            {
                if (_levelEntries[i].Unlocked) { defaultIdx = i; break; }
            }
        }
        SelectLevel(defaultIdx, playSound: false, instant: true);

        _worldSelectPanel.SetActive(false);
    }

    private void PopulateLevelCatalog()
    {
        _levelEntries.Clear();
        var gm = Application.isPlaying ? GameManager.Ensure() : GameManager.Instance;

        _levelEntries.Add(new LevelEntry
        {
            WorldIndex = -1,
            ShortLabel = "00  TUTORIAL",
            RibbonTitle = "WORLD 00 // TUTORIAL",
            StatsLine = "4 ZONA LATIHAN  •  TANPA BATAS TTL",
            Description = "Pelajari lompat ganda, dash, wall cling, dan pengiriman paket.",
            Unlocked = true,
            IsBoss = false,
            LaunchAction = LaunchTutorialOnboarding
        });

        string[] worldBriefs =
        {
            "Rute awal kurir paket melintasi port localhost dan firewall ringan.",
            "Jaringan padat dengan musuh udara, laser gate, dan arus data.",
            "Sektor berkecepatan tinggi dengan platform bergerak & turreted firewall.",
            "Koridor sistem korup penuh celah gravitasi dan worm sub-terrain.",
            "Benteng inti MyDoom.EXE! Hadapi pertarungan boss 2 fase terakhir."
        };

        for (int w = 0; w < WorldRules.Count; w++)
        {
            int capturedWorld = w;
            bool unlocked = IsWorldUnlocked(gm, w);
            string wTitle = WorldRules.Title(w).ToUpperInvariant();
            int segs = WorldRules.Segments(w);
            float ttl = WorldRules.TTL(w);
            bool isBoss = (w == 4);

            string shortName = unlocked ? $"0{w + 1}  {wTitle}" : $"0{w + 1}  [LOCKED]";
            string brief = w < worldBriefs.Length ? worldBriefs[w] : $"Selesaikan {segs} stage dalam batas TTL {ttl:0}s.";

            _levelEntries.Add(new LevelEntry
            {
                WorldIndex = w,
                ShortLabel = shortName,
                RibbonTitle = $"WORLD 0{w + 1} // {wTitle}",
                StatsLine = $"{segs} STAGE  •  TTL {ttl:0} DETIK" + (isBoss ? "  •  BOSS SECTOR" : ""),
                Description = brief,
                Unlocked = unlocked,
                IsBoss = isBoss,
                LaunchAction = () =>
                {
                    if (!unlocked) return;
                    TutorialWorldBuilder.IsTutorialWorldActive = false;
                    TutorialWorldBuilder.HasGraduatedTutorialWorld = true;
                    CyberOpeningAndTutorialUI.HasCompletedOnboardingThisSession = true;
                    GameManager.Ensure().StartRun(capturedWorld);
                }
            });
        }

        _levelEntries.Add(new LevelEntry
        {
            WorldIndex = 99,
            ShortLabel = "BOSS RUSH",
            RibbonTitle = "MODE // BOSS RUSH",
            StatsLine = "3 BOSS BERTURUT-TURUT  •  SKOR EKSTREM",
            Description = "Tantang seluruh bos dalam satu arena estafet tanpa ampun.",
            Unlocked = true,
            IsBoss = true,
            LaunchAction = () => BossRushManager.StartBossRush()
        });
    }

    private void ScrollLevelWindow(int delta)
    {
        if (_levelEntries.Count <= 4) return;
        int maxOff = _levelEntries.Count - 4;
        int nextOff = Mathf.Clamp(_levelScrollOffset + delta, 0, maxOff);
        if (nextOff != _levelScrollOffset)
        {
            _levelScrollOffset = nextOff;
            int nextSel = Mathf.Clamp(_selectedLevelIndex, _levelScrollOffset, _levelScrollOffset + 3);
            SelectLevel(nextSel, playSound: true);
        }
    }

    private void SelectLevel(int index, bool playSound, bool instant = false)
    {
        if (_levelEntries.Count == 0) return;
        int clamped = Mathf.Clamp(index, 0, _levelEntries.Count - 1);
        bool changed = _selectedLevelIndex != clamped;
        _selectedLevelIndex = clamped;

        if (_selectedLevelIndex < _levelScrollOffset)
            _levelScrollOffset = _selectedLevelIndex;
        else if (_selectedLevelIndex > _levelScrollOffset + 3)
            _levelScrollOffset = _selectedLevelIndex - 3;

        int maxOff = Mathf.Max(0, _levelEntries.Count - 4);
        _levelScrollOffset = Mathf.Clamp(_levelScrollOffset, 0, maxOff);

        if (playSound && changed && Application.isPlaying)
        {
            AudioManager.PlayUIClick();
            _discSpinBoost = 110f;
            TriggerLightningBurst();
            TriggerLogoSurges(0.18f, 1.15f);
        }

        RefreshLevelSlots(instant);
        RefreshLevelInfoCards();
    }

    private void RefreshLevelSlots(bool instant)
    {
        for (int s = 0; s < _levelSlotButtons.Count; s++)
        {
            int entryIdx = _levelScrollOffset + s;
            var slot = _levelSlotButtons[s];
            if (entryIdx < 0 || entryIdx >= _levelEntries.Count)
            {
                slot.RootRt.gameObject.SetActive(false);
                continue;
            }

            slot.RootRt.gameObject.SetActive(true);
            var entry = _levelEntries[entryIdx];
            slot.TitleText.text = entry.ShortLabel;
            slot.TitleShadowText.text = entry.ShortLabel;

            if (slot.BoxIconImg != null)
            {
                string iconKey = !entry.Unlocked ? "lock" : (entry.IsBoss ? "skull" : (entry.WorldIndex < 0 ? "terminal" : "route"));
                slot.BoxIconImg.sprite = PixelUIKit.GetIcon(iconKey);
            }

            bool isSelected = (entryIdx == _selectedLevelIndex);
            ApplyFigmaButtonVisual(slot, isSelected, instant);
            slot.BgImage.color = (!entry.Unlocked && !isSelected)
                ? new Color(0.75f, 0.78f, 0.82f, 0.85f)
                : Color.white;
        }

        if (_lsScrollCounterText != null)
        {
            _lsScrollCounterText.text = $"{_selectedLevelIndex + 1}/{_levelEntries.Count}";
        }
        if (_lsScrollUpBtn != null) _lsScrollUpBtn.interactable = _levelScrollOffset > 0;
        if (_lsScrollDownBtn != null) _lsScrollDownBtn.interactable = _levelScrollOffset < Mathf.Max(0, _levelEntries.Count - 4);
    }

    private void RefreshLevelInfoCards()
    {
        if (_selectedLevelIndex < 0 || _selectedLevelIndex >= _levelEntries.Count) return;
        var entry = _levelEntries[_selectedLevelIndex];

        if (_lsRibbonTitleText != null)
            _lsRibbonTitleText.text = entry.RibbonTitle;

        if (_lsStatsText != null)
        {
            var gm = Application.isPlaying ? GameManager.Instance : null;
            int bits = gm != null ? gm.totalDataBits : 500;
            _lsStatsText.text = $"{entry.StatsLine}   •   {bits:N0} DB";
            _lsStatsText.color = entry.IsBoss ? ColCrimsonPink : ColElectricCyan;
        }

        if (_lsDescText != null)
            _lsDescText.text = entry.Description;

        if (_lsActionText != null)
        {
            if (entry.Unlocked)
            {
                _lsActionText.text = "[ENTER / KLIK] MULAI MISI >>";
                _lsActionText.color = ColNeonMint;
            }
            else
            {
                _lsActionText.text = "[TERKUNCI — SELESAIKAN WORLD SEBELUMNYA]";
                _lsActionText.color = ColCrimsonPink;
            }
        }

        if (_lsCoreCodeText != null)
        {
            string code = entry.WorldIndex < 0 ? "SEC-00"
                : (entry.WorldIndex == 99 ? "BOSS" : $"SEC-0{entry.WorldIndex + 1}");
            _lsCoreCodeText.text = entry.Unlocked ? code : "LOCKED";
            _lsCoreCodeText.color = !entry.Unlocked ? ColCrimsonPink : (entry.IsBoss ? ColAmberFlame : ColElectricCyan);
        }
    }

    private void ActivateSelectedLevel()
    {
        ActivateLevel(_selectedLevelIndex);
    }

    private void ActivateLevel(int index)
    {
        if (index < 0 || index >= _levelEntries.Count) return;
        var entry = _levelEntries[index];
        if (!entry.Unlocked)
        {
            SelectLevel(index, playSound: true);
            return;
        }
        entry.LaunchAction?.Invoke();
    }

    // =========================================================================
    // PANEL 3: SETTINGS & CONTROLS (FIGMA-MATCHED CARD + EDGE-WAVE BUTTONS)
    // =========================================================================
    private void BuildSettingsPanel()
    {
        _settingsPanel = new GameObject("Settings_Panel", typeof(RectTransform));
        _settingsPanel.transform.SetParent(_canvas.transform, false);
        var rt = _settingsPanel.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var bgDisc = CreateSpriteImage(
            _settingsPanel.transform,
            "Settings_DiscBackdrop",
            _sprSpinningDisc ?? GetFallbackRingSprite(),
            new Vector2(0.18f, 0.08f),
            new Vector2(0.82f, 0.94f),
            new Color(0.55f, 0.88f, 1f, 0.24f));
        bgDisc.preserveAspect = true;
        _settingsDiscRt = bgDisc.rectTransform;

        var infoCard = CreateSpriteImage(
            _settingsPanel.transform,
            "Settings_InfoCard",
            _sprInfo1,
            new Vector2(0.14f, 0.35f),
            new Vector2(0.86f, 0.80f),
            Color.white);
        infoCard.preserveAspect = false;
        if (_sprInfo1 == null) infoCard.color = ColDarkTeal;
        AttachCardEdgeWave(infoCard.gameObject, phaseOffset: 0.7f);

        string controlsText =
            "GERAK:        [A / D] atau Panah Kiri / Kanan\n" +
            "LOMPAT:       [Space] (Tekan 2x untuk Double Jump)\n" +
            "DASH:         [Left Shift] (Kebal sesaat saat melesat)\n" +
            "WALL CLING:   Tahan arah ke dinding saat di udara\n" +
            "SERANG/PARRY: [Klik Kiri / J] Tebas  •  [Q / Klik Kanan] Parry\n" +
            "INTERAKSI:    [E] NPC & Paket  •  [F1] Ulang Tutorial";

        var bodyTxt = PixelUIKit.CreatePixelLabel(
            infoCard.transform,
            "ControlsBody",
            controlsText,
            new Vector2(0.105f, 0.15f),
            new Vector2(0.895f, 0.76f),
            18,
            ColStarkWhite,
            TextAnchor.MiddleLeft,
            true);
        bodyTxt.lineSpacing = 1.28f;

        var hdrRibbon = CreateSpriteImage(
            _settingsPanel.transform,
            "Settings_HeaderRibbon",
            _sprInfo2,
            new Vector2(0.31f, 0.745f),
            new Vector2(0.69f, 0.845f),
            Color.white);
        hdrRibbon.preserveAspect = false;
        if (_sprInfo2 == null) hdrRibbon.color = ColStarkWhite;
        AttachCardEdgeWave(hdrRibbon.gameObject, phaseOffset: 2.1f);

        PixelUIKit.CreatePixelLabel(
            hdrRibbon.transform,
            "RibbonTitle",
            "SETTINGS & CONTROLS",
            new Vector2(0.115f, 0.250f),
            new Vector2(0.885f, 0.840f),
            23,
            ColInkDark,
            TextAnchor.MiddleCenter,
            false);

        _settingsTouchBtn = AddFigmaButton(
            _settingsPanel.transform,
            null,
            index: 0,
            name: "Settings_BtnTouch",
            normalSprite: _sprBtn1 ?? _fallbackCyanSpr,
            hoverSprite: _sprBtn1Hover ?? _fallbackWhiteSpr,
            iconName: "keys",
            label: TouchToggleLabel(),
            fontSize: 22,
            slopeDeg: 0.6f,
            boxOnLeft: true,
            isDanger: false,
            aMin: new Vector2(0.16f, 0.205f),
            aMax: new Vector2(0.49f, 0.320f),
            description: "Aktifkan atau matikan tombol kontrol layar sentuh.",
            onHover: _ => ApplyFigmaButtonVisual(_settingsTouchBtn, selected: true, instant: false),
            onClick: () =>
            {
                TouchControlsUI.IsTouchEnabled = !TouchControlsUI.IsTouchEnabled;
                string txt = TouchToggleLabel();
                _settingsTouchBtn.TitleText.text = txt;
                _settingsTouchBtn.TitleShadowText.text = txt;
            });

        _settingsRumbleBtn = AddFigmaButton(
            _settingsPanel.transform,
            null,
            index: 1,
            name: "Settings_BtnRumble",
            normalSprite: _sprBtn2 ?? _fallbackCyanSpr,
            hoverSprite: _sprBtn2Hover ?? _fallbackWhiteSpr,
            iconName: "bolt",
            label: RumbleToggleLabel(),
            fontSize: 22,
            slopeDeg: -0.4f,
            boxOnLeft: false,
            isDanger: false,
            aMin: new Vector2(0.51f, 0.205f),
            aMax: new Vector2(0.84f, 0.320f),
            description: "Aktifkan atau matikan getaran controller.",
            onHover: _ => ApplyFigmaButtonVisual(_settingsRumbleBtn, selected: true, instant: false),
            onClick: () =>
            {
                GamepadControllerSupport.EnableVibration = !GamepadControllerSupport.EnableVibration;
                string txt = RumbleToggleLabel();
                _settingsRumbleBtn.TitleText.text = txt;
                _settingsRumbleBtn.TitleShadowText.text = txt;
            });

        _settingsBackBtn = AddFigmaButton(
            _settingsPanel.transform,
            null,
            index: 2,
            name: "Settings_BtnBack",
            normalSprite: _sprBtn3 ?? _fallbackCrimsonSpr,
            hoverSprite: _sprBtn3Hover ?? _fallbackWhiteSpr,
            iconName: "back",
            label: "BACK [ESC]",
            fontSize: 24,
            slopeDeg: 0.6f,
            boxOnLeft: true,
            isDanger: true,
            aMin: new Vector2(0.35f, 0.075f),
            aMax: new Vector2(0.65f, 0.185f),
            description: "Simpan & kembali ke Main Menu.",
            onHover: _ => ApplyFigmaButtonVisual(_settingsBackBtn, selected: true, instant: false),
            onClick: ClosePanels);

        _settingsPanel.SetActive(false);
    }

    private static void AttachCardEdgeWave(GameObject go, float phaseOffset)
    {
        var wave = go.AddComponent<UIWaterWaveEffect>();
        wave.edgeOnly = true;
        wave.segmentsX = 28;
        wave.segmentsY = 8;
        wave.amplitudeY = 2.8f;
        wave.amplitudeX = 1.6f;
        wave.frequencyX = 14f;
        wave.frequencyY = 6.5f;
        wave.waveSpeed = 2.2f;
        wave.phaseOffset = phaseOffset;
        wave.topEdgeStart = 0.78f;
        wave.bottomEdgeEnd = 0.22f;
        wave.sideEdgeWidth = 0.05f;
    }

    private static string TouchToggleLabel() => "TOUCH: " + (TouchControlsUI.IsTouchEnabled ? "ON" : "OFF");
    private static string RumbleToggleLabel() => "RUMBLE: " + (GamepadControllerSupport.EnableVibration ? "ON" : "OFF");

    // =========================================================================
    // NAVIGATION & LAUNCH ACTIONS (WITH GLITCH TRANSITIONS)
    // =========================================================================
    private void ShowMainPanel(bool playSound)
    {
        if (_mainPanel) _mainPanel.SetActive(true);
        if (_worldSelectPanel) _worldSelectPanel.SetActive(false);
        if (_settingsPanel) _settingsPanel.SetActive(false);

        if (_bgKeyArtImg != null)
        {
            _bgKeyArtImg.sprite = _sprMainMenuArt ?? _sprCyberBgSpace;
            _bgKeyArtImg.color = _bgKeyArtImg.sprite != null ? Color.white : ColCyberBgDeep;
        }
        _mainEntranceTimer = Application.isPlaying ? 0f : 1f;

        if (_footerModeTagText != null) _footerModeTagText.text = "CARRY IT OUT  //  MAIN MENU";
        if (_footerHintText != null && _selectedMainIndex >= 0 && _selectedMainIndex < _mainButtons.Count)
        {
            _footerHintText.text = $"{_mainButtons[_selectedMainIndex].Description}   |   [W/S] PILIH   [ENTER] MASUK";
        }
        if (playSound) TriggerLightningBurst();
    }

    private void OpenWorldSelect()
    {
        StartMenuTransition(() =>
        {
            if (_bgKeyArtImg != null)
            {
                _bgKeyArtImg.sprite = _sprLevelSelectArt ?? _sprMainMenuArt ?? _sprCyberBgSpace;
                _bgKeyArtImg.color = _bgKeyArtImg.sprite != null ? Color.white : ColCyberBgDeep;
            }

            PopulateLevelCatalog();
            RefreshLevelSlots(instant: true);
            RefreshLevelInfoCards();

            if (_mainPanel) _mainPanel.SetActive(false);
            if (_worldSelectPanel) _worldSelectPanel.SetActive(true);
            if (_settingsPanel) _settingsPanel.SetActive(false);

            if (_footerModeTagText != null) _footerModeTagText.text = "CARRY IT OUT  //  LEVEL SELECT";
            if (_footerHintText != null) _footerHintText.text = "[W/S] PILIH WORLD   •   [ENTER] MULAI MISI   •   [ESC] KEMBALI";
            _discSpinBoost = 140f;
        });
    }

    private void OpenSettings()
    {
        StartMenuTransition(() =>
        {
            if (_bgKeyArtImg != null)
            {
                _bgKeyArtImg.sprite = _sprLevelSelectArt ?? _sprMainMenuArt ?? _sprCyberBgSpace;
                _bgKeyArtImg.color = _bgKeyArtImg.sprite != null ? Color.white : ColCyberBgDeep;
            }

            if (_mainPanel) _mainPanel.SetActive(false);
            if (_worldSelectPanel) _worldSelectPanel.SetActive(false);
            if (_settingsPanel) _settingsPanel.SetActive(true);

            if (_footerModeTagText != null) _footerModeTagText.text = "CARRY IT OUT  //  SETTINGS";
            if (_footerHintText != null) _footerHintText.text = "[KLIK] UBAH PENGATURAN   •   [ESC] KEMBALI KE MAIN MENU";
        });
    }

    private void ClosePanels()
    {
        StartMenuTransition(() => ShowMainPanel(playSound: true));
    }

    private void LaunchTutorialOnboarding()
    {
        TutorialWorldBuilder.LaunchTutorialWorld();
    }

    private static bool IsWorldUnlocked(GameManager gm, int world)
    {
        if (gm == null) return world == 0;
        bool unlockedFlag = gm.worldsUnlocked != null && world < gm.worldsUnlocked.Length && gm.worldsUnlocked[world];
        if (!unlockedFlag && world == 0) unlockedFlag = true;
        return unlockedFlag && (!Application.isPlaying || GameManager.WorldAvailable(world));
    }

    // =========================================================================
    // SPRITE LOADING & FALLBACKS
    // =========================================================================
    private static void LoadMenuSprites()
    {
        if (_sprMainMenuArt == null) _sprMainMenuArt = Resources.Load<Sprite>("UI_UX/MainMenu/CyberBG_MainMenuArt");
        if (_sprLevelSelectArt == null) _sprLevelSelectArt = Resources.Load<Sprite>("UI_UX/MainMenu/CyberBG_LevelSelectArt");
        if (_sprEdgeVignette == null) _sprEdgeVignette = BuildEdgeVignetteSprite();

        if (_sprCourierRun == null)
        {
            Sprite fallbackIdle = Resources.Load<Sprite>("PlayerSprites/idle1");
            _sprCourierRun = new Sprite[4];
            for (int i = 0; i < 4; i++)
            {
                _sprCourierRun[i] = Resources.Load<Sprite>($"PlayerSprites/run{i + 1}") ?? fallbackIdle;
            }
        }

        if (_sprTitleLogo == null) _sprTitleLogo = Resources.Load<Sprite>("UI_UX/MainMenu/TitleScreen_CIO");
        if (_sprTitleBase == null) _sprTitleBase = Resources.Load<Sprite>("UI_UX/MainMenu/TitleCIO_Base");
        if (_sprTitleGlitchCyan == null) _sprTitleGlitchCyan = Resources.Load<Sprite>("UI_UX/MainMenu/TitleCIO_GlitchCyan");
        if (_sprTitleGlitchCrimson == null) _sprTitleGlitchCrimson = Resources.Load<Sprite>("UI_UX/MainMenu/TitleCIO_GlitchCrimson");
        if (_sprTitleShards == null) _sprTitleShards = Resources.Load<Sprite>("UI_UX/MainMenu/TitleCIO_Shards");
        if (_sprCyberBgSpace == null) _sprCyberBgSpace = Resources.Load<Sprite>("UI_UX/MainMenu/CyberBG_NetworkSpace");
        if (_sprCyberBgSkyline == null) _sprCyberBgSkyline = Resources.Load<Sprite>("UI_UX/MainMenu/CyberBG_ServerSkyline");

        if (_sprBtn1 == null) _sprBtn1 = Resources.Load<Sprite>("UI_UX/MainMenu/Button_1");
        if (_sprBtn1Hover == null) _sprBtn1Hover = Resources.Load<Sprite>("UI_UX/MainMenu/Button_1_Hover");
        if (_sprBtn2 == null) _sprBtn2 = Resources.Load<Sprite>("UI_UX/MainMenu/Button_2");
        if (_sprBtn2Hover == null) _sprBtn2Hover = Resources.Load<Sprite>("UI_UX/MainMenu/Button_2_Hover");
        if (_sprBtn3 == null) _sprBtn3 = Resources.Load<Sprite>("UI_UX/MainMenu/Button_3");
        if (_sprBtn3Hover == null) _sprBtn3Hover = Resources.Load<Sprite>("UI_UX/MainMenu/Button_3_Hover");
        if (_sprFooter == null) _sprFooter = Resources.Load<Sprite>("UI_UX/MainMenu/Footer");
        if (_sprInfo1 == null) _sprInfo1 = Resources.Load<Sprite>("UI_UX/MainMenu/Info_1");
        if (_sprInfo2 == null) _sprInfo2 = Resources.Load<Sprite>("UI_UX/MainMenu/Info_2");
        if (_sprSpinningDisc == null) _sprSpinningDisc = Resources.Load<Sprite>("UI_UX/MainMenu/Spinning_Disc");

        if (_sprLightning == null)
        {
            _sprLightning = new Sprite[8];
            for (int i = 0; i < 8; i++)
            {
                _sprLightning[i] = Resources.Load<Sprite>($"UI_UX/MainMenu/Lightning_{i + 1}");
            }
        }

        if (_sprDiamondPacket == null) _sprDiamondPacket = BuildDiamondPacketSprite();

        if (_fallbackCyanSpr == null)
            _fallbackCyanSpr = PixelUIKit.GetSteppedSprite("fb_cyan", 64, 32, new Color32(0, 217, 255, 255), Color.black, Color.black, 3, 8);
        if (_fallbackCrimsonSpr == null)
            _fallbackCrimsonSpr = PixelUIKit.GetSteppedSprite("fb_red", 64, 32, new Color32(255, 0, 66, 255), Color.black, Color.black, 3, 8);
        if (_fallbackWhiteSpr == null)
            _fallbackWhiteSpr = PixelUIKit.GetSteppedSprite("fb_white", 64, 32, new Color32(255, 255, 255, 255), Color.black, Color.black, 3, 8);
    }

    private static Sprite BuildEdgeVignetteSprite()
    {
        const int w = 128;
        const int h = 72;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color[w * h];
        Color tint = new Color32(8, 16, 34, 255);
        for (int y = 0; y < h; y++)
        {
            float ty = y / (float)(h - 1);
            float botAlpha = ty < 0.14f ? Mathf.SmoothStep(0.22f, 0f, ty / 0.14f) : 0f;
            float topAlpha = ty > 0.90f ? Mathf.SmoothStep(0f, 0.14f, (ty - 0.90f) / 0.10f) : 0f;
            for (int x = 0; x < w; x++)
            {
                float tx = x / (float)(w - 1);
                float leftAlpha = tx < 0.34f ? Mathf.SmoothStep(0.24f, 0f, tx / 0.34f) : 0f;
                float a = Mathf.Clamp(Mathf.Max(leftAlpha, Mathf.Max(botAlpha, topAlpha)), 0f, 0.26f);
                pixels[y * w + x] = new Color(tint.r, tint.g, tint.b, a);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite BuildDiamondPacketSprite()
    {
        const int size = 16;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        float half = (size - 1) * 0.5f;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = (Mathf.Abs(x - half) + Mathf.Abs(y - half)) / half;
                if (d > 1.0f)
                {
                    pixels[y * size + x] = Color.clear;
                }
                else
                {
                    float core = d < 0.38f ? 1f : Mathf.Clamp01(1f - d);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, 0.35f + core * 0.65f);
                }
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
    }

    private void EnsureActiveCamera()
    {
        Camera targetCam = Camera.main;
        if (targetCam == null) targetCam = FindAnyObjectByType<Camera>();
        if (targetCam == null)
        {
            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = ColCyberBgDeep;
            camObj.transform.position = new Vector3(0, 0, -10);
            targetCam = cam;
        }
        else
        {
            targetCam.clearFlags = CameraClearFlags.SolidColor;
            targetCam.backgroundColor = ColCyberBgDeep;
        }

        if (FindAnyObjectByType<AudioListener>() == null && targetCam != null)
        {
            if (targetCam.GetComponent<AudioListener>() == null)
                targetCam.gameObject.AddComponent<AudioListener>();
        }
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        go.hideFlags = HideFlags.DontSave;
    }

    private static Canvas CreateCanvas()
    {
        var go = new GameObject("Menu_Canvas");
        go.hideFlags = HideFlags.DontSave;
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static void MarkDontSaveRecursively(GameObject go)
    {
        if (go == null) return;
        go.hideFlags = HideFlags.DontSave;
        var components = go.GetComponents<Component>();
        for (int i = 0; i < components.Length; i++)
        {
            if (components[i] != null) components[i].hideFlags = HideFlags.DontSave;
        }
        for (int i = 0; i < go.transform.childCount; i++)
        {
            MarkDontSaveRecursively(go.transform.GetChild(i).gameObject);
        }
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

    private static Sprite GetFallbackRingSprite()
    {
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                bool ring = Mathf.Abs(r - 0.90f) < 0.03f || Mathf.Abs(r - 0.62f) < 0.02f || Mathf.Abs(r - 0.25f) < 0.025f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, ring ? 1f : 0f));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
    }
}
