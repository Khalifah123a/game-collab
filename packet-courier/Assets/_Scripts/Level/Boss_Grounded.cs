using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grounded 3-Phase Boss Controller ("walk on terrain like the player").
/// Uses real Dynamic Rigidbody2D gravity + solid terrain collider with a cleanly decoupled
/// VisualRoot (SpriteRenderer + optional Animator) so custom friend artwork can drop in without
/// changing gameplay hitboxes, grounded physics, or phase AI.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class Boss_Grounded : MonoBehaviour, IBossController
{
    public enum BossState
    {
        Dormant,
        Intro,
        Stalk,
        WindupCleave,
        AttackCleave,
        AttackSpikes,
        AttackHomingBarrage,
        WindupDash,
        AttackDash,
        P2MorphIn,
        P2DashWindup,
        P2DashActive,
        P2DashAfter,
        P2MorphOut,
        JumpUp,
        SlamFall,
        SlamRecover,
        PhaseShift,
        Phase3Cutscene,
        Stunned,
        Exhausted,
        Dead
    }

    public static bool IsCutsceneActive { get; private set; }

    [Header("Identity & Stats")]
    public string bossName = "SENTINEL_01 // CORE WARDEN";
    public int maxHitPoints = 24;
    public int totalPhases = 3;
    [Tooltip("When true, depleting HP to 0 triggers the next phase and refills the HP bar until the final phase is beaten.")]
    public bool refillHealthEachPhase = true;
    public int rewardBits = 250;
    public string rewardLedgerId = "boss:grounded:kill";
    public string unlockAchievementId = "";
    public float visualScale = 1.0f;
    public float cleaveDamage = 22f;
    public float dashDamage = 24f;
    public float slamDamage = 26f;

    [Header("Health Pack Drops")]
    [Tooltip("Number of landed hits on the boss required to drop a glowing +50 HP Cyber Medkit.")]
    public int hitsPerHealthPack = 10;
    public float healthPackHealAmount = 50f;

    [Header("Modular Visuals (Swap-Ready for Friend Assets)")]
    [Tooltip("Opsional: Drag 1 sprite diam custom langsung ke sini (Bottom-Center pivot disarankan).")]
    public Sprite customIdleSprite;
    [Tooltip("Opsional: Drag asset SpriteAnimationProfile ke sini (atau isi file di Resources/CustomAnimations/).")]
    public SpriteAnimationProfile customProfile;
    [Tooltip("Opsional: Path Resource profile otomatis (contoh: CustomAnimations/Boss_World5_Final).")]
    public string customProfileResourcePath = "";
    [Tooltip("Optional Animator Controller supporting Speed, IsGrounded, Phase, Wake, Windup, Slash, Dash, JumpSlam, PhaseShift, Hurt, Die, Exhausted.")]
    public RuntimeAnimatorController customAnimator;
    [Tooltip("Optional ModularSpriteAnimator component for frame-by-frame custom friend sprites.")]
    public ModularSpriteAnimator customSpriteAnimator;
    public Transform visualRoot;
    public SpriteRenderer bodyRenderer;
    public Animator bodyAnimator;

    [Header("Arena & Engagement")]
    public bool requireArenaTrigger = true;
    public float autoAggroRange = 13f;

    public string BossName => $"{bossName}  [FASE {_phase}/{Mathf.Max(1, totalPhases)}]";
    public int HitPoints => _hitPoints;
    public int MaxHitPoints => maxHitPoints;
    public float HealthPercent
    {
        get
        {
            if (_state == BossState.PhaseShift && refillHealthEachPhase)
                return Mathf.Clamp01(_phaseRefillProgress);
            return maxHitPoints > 0 ? Mathf.Clamp01((float)_hitPoints / maxHitPoints) : 0f;
        }
    }
    public Transform HitTransform => _chestAnchor != null ? _chestAnchor : transform;
    public bool IsDead => _state == BossState.Dead;
    public int CurrentPhase => _phase;
    public int TotalPhases => Mathf.Max(1, totalPhases);
    public BossState CurrentState => _state;

    private Rigidbody2D _rb;
    private BoxCollider2D _solidCollider;
    private BoxCollider2D _hurtboxCollider;
    private Transform _chestAnchor;
    private SpriteRenderer _auraRenderer;
    private SpriteRenderer _telegraphRenderer;
    private SpriteRenderer _slashArcRenderer;
    private TextMesh _warningBadge;

    private BossState _state = BossState.Dormant;
    private int _hitPoints;
    private int _phase = 1;
    private float _phaseRefillProgress = 1f;
    private float _phaseShiftDuration = 1.15f;
    private int _facing = -1; // -1 facing player on left at spawn
    private float _stateTimer;
    private float _attackCooldown = 0.6f;
    private float _flashTimer;
    private float _footstepTimer;
    private float _ignoreRefreshTimer;
    private float _afterimageTimer;
    private float _emberTimer;
    private bool _isGrounded;
    private bool _wasGrounded;
    private bool _swingHitApplied;
    private bool _parryGlintFired;
    private bool _pendingComboSlash;
    private int _slamChainCounter;
    private int _attackPatternIndex;
    private int _p2NormalAttackCount;
    private int _p2DashesRemaining;
    private int _p2DashIndex;
    private float _homingFireTimer;
    private int _homingShotIndex;
    private int _hitsTowardHealthPack;
    private bool _artInitialized;
    private bool _spikesWave2Fired;
    private bool _inClashPose;
    private bool _cutsceneDrivingPosition;
    private BossFinalClashUI _clashUI;
    private GameObject _cutsceneBeaconGo;
    private GameObject _cutsceneClashCoreGo;
    private readonly List<GameObject> _cutsceneTempObjects = new List<GameObject>();
    private Coroutine _introCutsceneRoutine;
    private Coroutine _phase3CutsceneRoutine;
    private float _dashDir = -1f;
    private Vector2 _squashScale = Vector2.one;

    private bool _hasArenaBounds;
    private float _arenaMinX;
    private float _arenaMaxX;
    private float _arenaFloorY;
    private Action _onDefeatedCallback;

    private PlayerHealth _playerHealth;
    private PlayerController _playerController;
    private PlayerCombat _playerCombat;

    private HashSet<string> _animParams;
    private Color _phaseTint = new Color(0.15f, 0.92f, 1f, 1f);
    private Color _baseArmorTint = Color.white;

    private static Sprite _cachedPixelSprite;
    private static Sprite _cachedSentinelSprite;
    private static Sprite _cachedSlashArcSprite;
    private static Sprite _cachedRingSprite;
    private static Sprite _cachedExplosionDiscSprite;
    private static Sprite[] _cachedMyDoomPillarFrames;
    private static Sprite _cachedMyDoomOrbSprite;
    private bool _usingMyDoomSprites;

    private void Awake()
    {
        _hitPoints = Mathf.Max(1, maxHitPoints);

        _rb = GetComponent<Rigidbody2D>();
        _rb.bodyType = RigidbodyType2D.Dynamic;
        _rb.gravityScale = 3.0f;
        _rb.mass = 4.0f;
        _rb.linearDamping = 0.5f;
        _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        _rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        _solidCollider = GetComponent<BoxCollider2D>();
        _solidCollider.isTrigger = false;
        _solidCollider.size = new Vector2(0.94f, 1.84f);
        _solidCollider.edgeRadius = 0.08f; // Smooth beveled corners so Box2D never snags on multi-tile ground seams!
        _solidCollider.offset = new Vector2(0f, 1.0f); // bottom touches transform.position.y
        var frictionless = new PhysicsMaterial2D("BossGroundedGlide") { friction = 0f, bounciness = 0f };
        _solidCollider.sharedMaterial = frictionless;
        _rb.sharedMaterial = frictionless;

        BuildVisualAndHurtboxHierarchy();
        RefreshColliderIgnores();
        DynamicContactShadow.Attach(gameObject, new Vector2(1.75f, 0.34f), 9.0f, 0.50f, 0.35f);
    }

    private void Start()
    {
        EnsureArtInitialized();
        // Guard against clobbering phase checkpoint state if BossArenaController.Engage() already woke the boss this frame
        if (_state == BossState.Dormant)
        {
            _hitPoints = Mathf.Max(1, maxHitPoints);
            _phase = 1;
            _phaseRefillProgress = 1f;
            SnapFeetToGround();
            ApplyPhaseVisuals(1);
            SetTelegraph(false, Vector2.zero, Vector2.one, Color.clear);
            if (_slashArcRenderer != null) _slashArcRenderer.enabled = false;
        }
    }

    private void EnsureArtInitialized()
    {
        if (_artInitialized) return;
        _artInitialized = true;
        ApplyCustomArtSetup();
    }

    private SpriteAnimationProfile ResolveCustomProfile()
    {
        if (customProfile != null && customProfile.HasAnyCustomArt()) return customProfile;
        if (!string.IsNullOrEmpty(customProfileResourcePath))
        {
            var explicitProf = Resources.Load<SpriteAnimationProfile>(customProfileResourcePath);
            if (explicitProf != null && explicitProf.HasAnyCustomArt()) return explicitProf;
        }

        string lowerName = ((gameObject != null ? gameObject.name : "") + " " + (bossName ?? "")).ToLowerInvariant();
        string autoKey = null;
        if (lowerName.Contains("censor")) autoKey = "CustomAnimations/Boss_World2_Censor";
        else if (lowerName.Contains("solaris")) autoKey = "CustomAnimations/Boss_World4_Solaris";
        else if (lowerName.Contains("final") || lowerName.Contains("rootkit") || lowerName.Contains("akhir")) autoKey = "CustomAnimations/Boss_World5_Final";
        else if (lowerName.Contains("sentinel")) autoKey = "CustomAnimations/Boss_World1_Sentinel";

        if (!string.IsNullOrEmpty(autoKey))
        {
            var matched = Resources.Load<SpriteAnimationProfile>(autoKey);
            if (matched != null && matched.HasAnyCustomArt()) return matched;
        }

        var fallback = Resources.Load<SpriteAnimationProfile>("CustomAnimations/Boss_Default");
        if (fallback != null && fallback.HasAnyCustomArt()) return fallback;
        return null;
    }

    private void ApplyCustomArtSetup()
    {
        if (bodyRenderer == null && visualRoot != null)
            bodyRenderer = visualRoot.GetComponent<SpriteRenderer>();

        if (customSpriteAnimator == null)
        {
            customSpriteAnimator = GetComponent<ModularSpriteAnimator>();
            if (customSpriteAnimator == null && visualRoot != null)
                customSpriteAnimator = visualRoot.GetComponent<ModularSpriteAnimator>();
        }

        SpriteAnimationProfile resolvedProfile = ResolveCustomProfile();
        bool inlineAnimatorHasArt = customSpriteAnimator != null && customSpriteAnimator.HasAnyCustomArt();

        if (resolvedProfile != null)
        {
            if (customSpriteAnimator == null)
            {
                customSpriteAnimator = gameObject.AddComponent<ModularSpriteAnimator>();
            }
            customSpriteAnimator.targetRenderer = bodyRenderer;
            customSpriteAnimator.useExternalFacing = true;
            customSpriteAnimator.ApplyProfile(resolvedProfile, overwriteExisting: !inlineAnimatorHasArt);
        }

        // Auto-load Timothy's hand-crafted 3-Phase MyDoom Boss sprite sheets from Resources/EnemySprites/Boss.Enemy/
        if (customSpriteAnimator == null)
        {
            customSpriteAnimator = gameObject.AddComponent<ModularSpriteAnimator>();
        }
        if (customSpriteAnimator != null && !customSpriteAnimator.HasAnyCustomArt() && customIdleSprite == null)
        {
            LoadBuiltInMyDoomSprites(customSpriteAnimator);
        }

        if (customSpriteAnimator != null && bodyRenderer != null)
        {
            customSpriteAnimator.targetRenderer = bodyRenderer;
            customSpriteAnimator.useExternalFacing = true;
            customSpriteAnimator.EnsureRenderer();
            if (customIdleSprite != null && customSpriteAnimator.defaultSprite == null)
                customSpriteAnimator.defaultSprite = customIdleSprite;

            if (customSpriteAnimator.HasAnyCustomArt())
            {
                if (!customSpriteAnimator.PlaySmart("Idle", _phase))
                {
                    Sprite fb = customSpriteAnimator.GetFallbackSprite();
                    if (fb != null) bodyRenderer.sprite = fb;
                }
                bodyRenderer.flipX = customSpriteAnimator.invertFacing;
            }
        }
        else if (customIdleSprite != null && bodyRenderer != null)
        {
            bodyRenderer.sprite = customIdleSprite;
        }
    }

    private static Sprite[] SliceFrames(Sprite[] source, int start, int count)
    {
        if (source == null || source.Length == 0 || count <= 0) return new Sprite[0];
        int s = Mathf.Clamp(start, 0, source.Length - 1);
        int len = Mathf.Min(count, source.Length - s);
        var arr = new Sprite[len];
        for (int i = 0; i < len; i++) arr[i] = source[s + i];
        return arr;
    }

    private static Sprite[] ReverseFrames(Sprite[] source)
    {
        if (source == null || source.Length == 0) return new Sprite[0];
        var arr = new Sprite[source.Length];
        for (int i = 0; i < source.Length; i++) arr[i] = source[source.Length - 1 - i];
        return arr;
    }

    private void LoadBuiltInMyDoomSprites(ModularSpriteAnimator anim)
    {
        var p1Idle = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomBossP1Idle");
        var p1Walk = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomBossP1_Walk");
        var p1Atk1 = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomBossP1_Attack1");
        var p1Atk2 = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomBossP1_Attack2");
        var p1Atk3 = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomBossP1_Attack3");
        var pTrans = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/PhaseTransition");
        var p2Atk4 = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomBossP2_Attack4");
        var fpAnim1 = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomFP_Anim1");
        var fpAnim2 = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomFP_Anim2");

        if (p1Idle == null || p1Idle.Length == 0) return;

        _usingMyDoomSprites = true;
        anim.defaultSprite = p1Idle[0];
        anim.visualScaleMultiplier = 1.35f;
        anim.useExternalFacing = true;
        anim.applyStateTint = false;

        // Phase 1 & Phase 2 Normal Armored Form
        anim.AddState("Idle", p1Idle, 7f, true);
        anim.AddState("Walk", (p1Walk != null && p1Walk.Length > 0) ? p1Walk : p1Idle, 9f, true);
        if (p1Atk1 != null && p1Atk1.Length > 0)
        {
            anim.AddState("Windup", SliceFrames(p1Atk1, 0, 2), 8f, false);
            anim.AddState("Slash", p1Atk1, 13f, false);
            anim.AddState("Attack", p1Atk1, 13f, false);
        }
        if (p1Atk2 != null && p1Atk2.Length > 0)
        {
            // Bottom Spike Eruption animation (MDBP1_Attack2, 7 frames)
            anim.AddState("SpikeCast", p1Atk2, 10f, false);
            anim.AddState("Dash", p1Atk2, 14f, false);
        }
        if (p1Atk3 != null && p1Atk3.Length > 0)
        {
            // Looped Homing Missile Barrage casting animation (MDBP1_Attack3, 2 frames looped)
            anim.AddState("HomingCast", p1Atk3, 7f, true);
            anim.AddState("Jump", p1Atk3, 8f, false);
            anim.AddState("Slam", p1Atk3, 9f, false);
            anim.AddState("JumpSlam", p1Atk3, 9f, false);
        }

        // Phase Transition / Dash Form Morph In & Out (PhaseTransition, 6 frames)
        if (pTrans != null && pTrans.Length > 0)
        {
            anim.AddState("PhaseShift", pTrans, 10f, false);
            anim.AddState("MorphBack", ReverseFrames(pTrans), 10f, false);
            anim.AddState("Death", pTrans, 7f, false);
        }
        else
        {
            anim.AddState("Death", p1Idle, 7f, false);
        }

        // Phase 2 Special Dash Form (MDBP2_Attack4: frames 0..3 = dash form, LAST frame 4 = after-dash pose!)
        if (p2Atk4 != null && p2Atk4.Length > 0)
        {
            int dashCount = Mathf.Max(1, p2Atk4.Length - 1);
            anim.AddState("P2Dash", SliceFrames(p2Atk4, 0, dashCount), 14f, true);
            anim.AddState("P2AfterDash", SliceFrames(p2Atk4, p2Atk4.Length - 1, 1), 10f, false);
        }

        // Phase 3 Cutscene & Final Clash (MDFP_Anim1: full scream + LAST TWO sprites looped; MDFP_Anim2: LAST sprite facing down for clash!)
        if (fpAnim1 != null && fpAnim1.Length > 0)
        {
            anim.AddState("FP_ScreamIntro", fpAnim1, 9f, false);
            int loopStart = Mathf.Max(0, fpAnim1.Length - 2);
            anim.AddState("FP_ScreamLoop", SliceFrames(fpAnim1, loopStart, fpAnim1.Length - loopStart), 10f, true);
            anim.AddState("Idle_P3", fpAnim1, 9f, true);
        }
        if (fpAnim2 != null && fpAnim2.Length > 0)
        {
            anim.AddState("FP_Clash", SliceFrames(fpAnim2, fpAnim2.Length - 1, 1), 10f, false);
        }

        anim.AddState("Hurt", SliceFrames(p1Idle, 0, 1), 10f, false);
        anim.AddState("Exhausted", SliceFrames(p1Idle, 0, 2), 5f, true);
    }

    private string GetBossCheckpointKey()
    {
        return string.IsNullOrEmpty(rewardLedgerId) ? $"boss:{bossName}" : rewardLedgerId;
    }

    private Vector3 GetArenaSafeRespawnPos()
    {
        if (_hasArenaBounds)
            return new Vector3(_arenaMinX + 2.6f, _arenaFloorY + 0.6f, 0f);
        if (_playerController != null)
            return _playerController.transform.position;
        return transform.position + Vector3.left * 4.5f;
    }

    private void SaveBossPhaseCheckpoint(int phase, bool showBanner)
    {
        var gm = GameManager.Ensure();
        if (gm == null) return;
        float fullTTL = _playerHealth != null ? _playerHealth.ttlMax : 999f;
        gm.SaveBossPhaseCheckpoint(GetBossCheckpointKey(), phase, GetArenaSafeRespawnPos(), fullTTL);
        if (showBanner)
        {
            JuiceManager.SpawnDamageNumber(
                HitTransform.position + Vector3.up * 1.65f,
                $"PHASE {phase} CHECKPOINT",
                new Color(0.28f, 1f, 0.92f, 1f),
                1.18f);
        }
    }

    public void EngageArena(float arenaMinX, float arenaMaxX, float floorY, Action onDefeated = null)
    {
        EnsureArtInitialized();
        _hasArenaBounds = true;
        _arenaMinX = Mathf.Min(arenaMinX, arenaMaxX);
        _arenaMaxX = Mathf.Max(arenaMinX, arenaMaxX);
        _arenaFloorY = floorY;
        _onDefeatedCallback = onDefeated;

        if (_state == BossState.Dead) return;
        if (_state == BossState.Dormant)
        {
            SnapFeetToGround();
            BossTracker.Register(this);
            CachePlayerRefs();

            // Check if player died earlier in this boss fight and is respawning at the start of the phase they died at!
            var gm = GameManager.Instance;
            bool isPhaseRetry = gm != null
                && gm.hasBossPhaseCheckpoint
                && gm.bossCheckpointId == GetBossCheckpointKey()
                && gm.bossCheckpointPhase >= 1;

            if (isPhaseRetry)
            {
                int resumePhase = Mathf.Clamp(gm.bossCheckpointPhase, 1, Mathf.Max(1, totalPhases));
                _phase = resumePhase;
                _hitPoints = Mathf.Max(1, maxHitPoints);
                _phaseRefillProgress = 1f;
                _hitsTowardHealthPack = 0;
                ApplyPhaseVisuals(resumePhase);
                SaveBossPhaseCheckpoint(resumePhase, showBanner: false);

                if (resumePhase >= 3)
                {
                    if (_phase3CutsceneRoutine != null) StopCoroutine(_phase3CutsceneRoutine);
                    _phase3CutsceneRoutine = StartCoroutine(Phase3CutsceneAndClashRoutine(skipLongIntro: true));
                }
                else
                {
                    EnterIntro(isRetry: true);
                }
            }
            else
            {
                // First time entering the boss arena: lock Phase 1 checkpoint & launch dramatic arena entry cutscene!
                _phase = 1;
                _hitPoints = Mathf.Max(1, maxHitPoints);
                _phaseRefillProgress = 1f;
                _hitsTowardHealthPack = 0;
                ApplyPhaseVisuals(1);
                SaveBossPhaseCheckpoint(1, showBanner: false);

                if (_introCutsceneRoutine != null) StopCoroutine(_introCutsceneRoutine);
                _introCutsceneRoutine = StartCoroutine(ArenaIntroCutsceneRoutine());
            }
        }
    }

    public void ResetForRetry(Vector3 spawnPos)
    {
        StopAllCoroutines();
        CleanupPhase3Cutscene();
        BossFloorSpike.ClearAll();
        BossHomingMissile.ClearAll();
        BossHealthPack.ClearAll();
        _hitPoints = Mathf.Max(1, maxHitPoints);
        _phase = 1;
        _hitsTowardHealthPack = 0;
        _state = BossState.Dormant;
        _attackPatternIndex = 0;
        _p2NormalAttackCount = 0;
        _p2DashesRemaining = 0;
        _p2DashIndex = 0;
        _slamChainCounter = 0;
        _pendingComboSlash = false;
        _swingHitApplied = false;
        _inClashPose = false;
        _cutsceneDrivingPosition = false;
        transform.position = spawnPos;
        if (_rb != null)
        {
            _rb.simulated = true;
            _rb.gravityScale = 3.0f;
            _rb.linearVelocity = Vector2.zero;
        }
        if (_solidCollider != null) _solidCollider.enabled = true;
        if (_hurtboxCollider != null) _hurtboxCollider.enabled = true;
        if (bodyRenderer != null) bodyRenderer.enabled = true;
        SnapFeetToGround();
        ApplyPhaseVisuals(1);
        SetTelegraph(false, Vector2.zero, Vector2.one, Color.clear);
        if (_slashArcRenderer != null) _slashArcRenderer.enabled = false;
        if (_warningBadge != null) _warningBadge.gameObject.SetActive(false);
        BossTracker.ClearIfSame(this);
    }

    private void CleanupPhase3Cutscene()
    {
        IsCutsceneActive = false;
        _inClashPose = false;
        _cutsceneDrivingPosition = false;
        _introCutsceneRoutine = null;
        _phase3CutsceneRoutine = null;
        if (bodyRenderer != null) bodyRenderer.flipY = false;
        var cam = FindAnyObjectByType<CameraFollow>();
        if (cam != null) cam.ClearCinematicFocus();
        if (_clashUI != null)
        {
            Destroy(_clashUI.gameObject);
            _clashUI = null;
        }
        if (_cutsceneBeaconGo != null)
        {
            Destroy(_cutsceneBeaconGo);
            _cutsceneBeaconGo = null;
        }
        if (_cutsceneClashCoreGo != null)
        {
            Destroy(_cutsceneClashCoreGo);
            _cutsceneClashCoreGo = null;
        }
        for (int i = _cutsceneTempObjects.Count - 1; i >= 0; i--)
        {
            if (_cutsceneTempObjects[i] != null) Destroy(_cutsceneTempObjects[i]);
        }
        _cutsceneTempObjects.Clear();
        if (_playerController != null)
        {
            _playerController.isFrozen = false;
            var pa = _playerController.GetComponent<PlayerAnimator>();
            if (pa != null) pa.ClearCutsceneOverride();
        }
        AudioManager.SetBGMOverdrive(false, 1.0f, 0.45f);
    }

    private IEnumerator ArenaIntroCutsceneRoutine()
    {
        _state = BossState.Intro;
        _stateTimer = 99f; // Driven cleanly by this coroutine
        IsCutsceneActive = true;
        CachePlayerRefs();
        FacePlayer();

        var cam = FindAnyObjectByType<CameraFollow>();
        Rigidbody2D playerRb = _playerController != null ? _playerController.GetComponent<Rigidbody2D>() : null;
        PlayerAnimator playerAnim = _playerController != null ? _playerController.GetComponent<PlayerAnimator>() : null;
        if (_playerController != null)
        {
            _playerController.isFrozen = true;
            if (playerRb != null) playerRb.linearVelocity = Vector2.zero;
            if (playerAnim != null) playerAnim.SetCutsceneOverride("Idle", 1f);
        }

        // Dynamic moving black cinematic bars (zero text in bars, full brightness!)
        if (_clashUI != null) Destroy(_clashUI.gameObject);
        _clashUI = BossFinalClashUI.Create(showGaugeImmediately: false, totalRounds: 3);
        _clashUI.SetLetterboxMotion(baseHeightPx: 108f, breathAmpPx: 6f, breathFreq: 3.2f, continuousTiltAmpDeg: 0.45f);
        _clashUI.PulseLetterbox(28f, -1.6f);

        // BEAT 1 (0.60s): Focus briefly on courier as the entrance laser gate slams shut!
        Vector3 playerFocus = _playerController != null
            ? _playerController.transform.position + Vector3.up * 0.9f
            : new Vector3(_arenaMinX + 2.6f, _arenaFloorY + 1.4f, 0f);
        if (cam != null) cam.SetCinematicFocus(playerFocus, 4.35f);
        JuiceManager.Shake(0.24f);

        float t1 = 0f;
        while (t1 < 0.60f)
        {
            if (_playerHealth == null || _playerHealth.isDead)
            {
                CleanupPhase3Cutscene();
                yield break;
            }
            t1 += Time.deltaTime;
            if (playerRb != null) playerRb.linearVelocity = Vector2.zero;
            yield return null;
        }

        // BEAT 2 (1.35s): Dramatic camera sweep & zoom punch straight onto MyDoom awakening!
        Vector3 bossFocus = transform.position + Vector3.up * 1.45f;
        if (cam != null) cam.SetCinematicFocus(bossFocus, 3.55f);
        if (_clashUI != null)
        {
            _clashUI.SetLetterboxMotion(baseHeightPx: 126f, breathAmpPx: 10f, breathFreq: 8.5f, continuousTiltAmpDeg: 1.0f);
            _clashUI.PulseLetterbox(30f, 2.2f);
            _clashUI.SetSpeedLines(0.52f, new Color(1f, 0.20f, 0.40f, 1f));
        }

        _squashScale = new Vector2(1.26f, 0.78f);
        TriggerAnim("Wake");
        if (customSpriteAnimator != null && customSpriteAnimator.HasValidState("HomingCast"))
            customSpriteAnimator.Play("HomingCast", forceRestart: true);

        JuiceManager.Shake(0.58f);
        JuiceManager.ZoomPunch(-0.36f);
        JuiceManager.TriggerImpactFlash(new Color(1f, 0.20f, 0.40f, 0.28f), 0.12f);
        JuiceManager.SpawnHitRing(HitTransform.position, new Color(1f, 0.20f, 0.40f, 0.95f), 0.45f, 5.2f, 0.40f);
        JuiceManager.SpawnHitRing(HitTransform.position, Color.white, 0.25f, 3.2f, 0.26f);
        JuiceManager.SpawnDamageNumber(HitTransform.position + Vector3.up * 1.45f, bossName, new Color(1f, 0.24f, 0.44f, 1f), 1.42f);
        AudioManager.Play("sfx_explosion", 0.76f, 0.68f);
        AudioManager.Play("sfx_powerup", 0.88f, 1.04f);

        float t2 = 0f;
        float introEmberTimer = 0f;
        float introRumbleTimer = 0f;
        while (t2 < 1.35f)
        {
            if (_playerHealth == null || _playerHealth.isDead)
            {
                CleanupPhase3Cutscene();
                yield break;
            }
            t2 += Time.deltaTime;
            if (playerRb != null) playerRb.linearVelocity = Vector2.zero;

            introEmberTimer -= Time.deltaTime;
            if (introEmberTimer <= 0f)
            {
                introEmberTimer = 0.08f;
                Vector3 embPos = transform.position + new Vector3(UnityEngine.Random.Range(-1.3f, 1.3f), UnityEngine.Random.Range(0.2f, 2.2f), 0f);
                JuiceManager.SpawnRisingEmber(embPos, new Color(1f, 0.20f, 0.42f, 1f));
            }
            introRumbleTimer -= Time.deltaTime;
            if (introRumbleTimer <= 0f)
            {
                introRumbleTimer = 0.14f;
                JuiceManager.Shake(0.16f);
            }
            yield return null;
        }

        // BEAT 3 (0.60s): Pull back to full wide arena framing & sweep cinema bars smoothly open -> FIGHT!
        if (cam != null) cam.ClearCinematicFocus();
        if (_clashUI != null)
        {
            _clashUI.SetLetterboxMotion(0f, 0f, 2f, 0f);
            _clashUI.SetSpeedLines(0f);
        }
        if (customSpriteAnimator != null && customSpriteAnimator.HasValidState("Idle"))
            customSpriteAnimator.Play("Idle", forceRestart: true);

        float t3 = 0f;
        while (t3 < 0.60f)
        {
            if (_playerHealth == null || _playerHealth.isDead)
            {
                CleanupPhase3Cutscene();
                yield break;
            }
            t3 += Time.deltaTime;
            if (playerRb != null) playerRb.linearVelocity = Vector2.zero;
            yield return null;
        }

        CleanupPhase3Cutscene();
        _state = BossState.Stalk;
        _attackCooldown = 0.45f;
    }

    private void BuildVisualAndHurtboxHierarchy()
    {
        if (transform.Find("ChestAnchor") == null)
        {
            var chestGo = new GameObject("ChestAnchor");
            chestGo.transform.SetParent(transform, false);
            chestGo.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            _chestAnchor = chestGo.transform;
        }
        else
        {
            _chestAnchor = transform.Find("ChestAnchor");
        }

        if (transform.Find("Hurtbox") == null)
        {
            var hurtGo = new GameObject("Hurtbox");
            hurtGo.transform.SetParent(transform, false);
            _hurtboxCollider = hurtGo.AddComponent<BoxCollider2D>();
            _hurtboxCollider.isTrigger = true;
            _hurtboxCollider.size = new Vector2(1.45f, 2.25f);
            _hurtboxCollider.offset = new Vector2(0f, 1.125f);
        }
        else
        {
            _hurtboxCollider = transform.Find("Hurtbox").GetComponent<BoxCollider2D>();
        }

        if (visualRoot == null)
        {
            var existingVis = transform.Find("VisualRoot");
            if (existingVis != null) visualRoot = existingVis;
            else
            {
                var visGo = new GameObject("VisualRoot");
                visGo.transform.SetParent(transform, false);
                visGo.transform.localPosition = Vector3.zero;
                visualRoot = visGo.transform;
            }
        }

        bodyRenderer = visualRoot.GetComponent<SpriteRenderer>();
        if (bodyRenderer == null) bodyRenderer = visualRoot.gameObject.AddComponent<SpriteRenderer>();
        bodyRenderer.sprite = customIdleSprite != null ? customIdleSprite : GetProceduralSentinelSprite();
        bodyRenderer.sortingOrder = 12;

        if (customSpriteAnimator == null)
        {
            customSpriteAnimator = GetComponent<ModularSpriteAnimator>();
            if (customSpriteAnimator == null && visualRoot != null)
                customSpriteAnimator = visualRoot.GetComponent<ModularSpriteAnimator>();
        }
        if (customSpriteAnimator != null && bodyRenderer != null)
        {
            customSpriteAnimator.targetRenderer = bodyRenderer;
            customSpriteAnimator.useExternalFacing = true;
            customSpriteAnimator.EnsureRenderer();
        }

        if (customAnimator != null)
        {
            bodyAnimator = visualRoot.GetComponent<Animator>();
            if (bodyAnimator == null) bodyAnimator = visualRoot.gameObject.AddComponent<Animator>();
            bodyAnimator.runtimeAnimatorController = customAnimator;
            CacheAnimatorParams();
        }

        // Ground phase aura indicator around boots
        var auraGo = new GameObject("PhaseAuraRing");
        auraGo.transform.SetParent(visualRoot, false);
        auraGo.transform.localPosition = new Vector3(0f, 0.14f, 0f);
        auraGo.transform.localScale = new Vector3(1.85f, 0.42f, 1f);
        _auraRenderer = auraGo.AddComponent<SpriteRenderer>();
        _auraRenderer.sprite = GetRingSprite();
        _auraRenderer.sortingOrder = 9;
        _auraRenderer.color = new Color(_phaseTint.r, _phaseTint.g, _phaseTint.b, 0.55f);

        // Floor / attack zone jagged comic hazard telegraph bar
        var telGo = new GameObject("AttackTelegraph");
        telGo.transform.SetParent(transform, false);
        _telegraphRenderer = telGo.AddComponent<SpriteRenderer>();
        _telegraphRenderer.sprite = CombatAttackFeel.GetJaggedHazardSprite();
        _telegraphRenderer.sortingOrder = 10;
        telGo.SetActive(false);

        // Crescent slash arc FX
        var slashGo = new GameObject("SlashArcFX");
        slashGo.transform.SetParent(visualRoot, false);
        slashGo.transform.localPosition = new Vector3(1.1f, 1.15f, 0f);
        _slashArcRenderer = slashGo.AddComponent<SpriteRenderer>();
        _slashArcRenderer.sprite = GetSlashArcSprite();
        _slashArcRenderer.sortingOrder = 15;
        _slashArcRenderer.enabled = false;

        // Crisp overhead warning sign
        var warnGo = new GameObject("BossWarningBadge");
        warnGo.transform.SetParent(transform, false);
        warnGo.transform.localPosition = new Vector3(0f, 2.75f, 0f);
        _warningBadge = warnGo.AddComponent<TextMesh>();
        _warningBadge.text = "!";
        _warningBadge.fontSize = 42;
        _warningBadge.characterSize = 0.085f;
        _warningBadge.anchor = TextAnchor.MiddleCenter;
        _warningBadge.alignment = TextAlignment.Center;
        _warningBadge.color = new Color(1f, 0.85f, 0.2f, 1f);
        var warnMr = warnGo.GetComponent<MeshRenderer>();
        if (warnMr != null) warnMr.sortingOrder = 22;
        warnGo.SetActive(false);
    }

    private void CacheAnimatorParams()
    {
        _animParams = new HashSet<string>();
        if (bodyAnimator == null || bodyAnimator.runtimeAnimatorController == null) return;
        foreach (var p in bodyAnimator.parameters)
        {
            _animParams.Add(p.name);
        }
    }

    private void SetAnimFloat(string param, float val)
    {
        if (bodyAnimator != null && _animParams != null && _animParams.Contains(param))
            bodyAnimator.SetFloat(param, val);
    }

    private void SetAnimBool(string param, bool val)
    {
        if (bodyAnimator != null && _animParams != null && _animParams.Contains(param))
            bodyAnimator.SetBool(param, val);
    }

    private void SetAnimInt(string param, int val)
    {
        if (bodyAnimator != null && _animParams != null && _animParams.Contains(param))
            bodyAnimator.SetInteger(param, val);
    }

    private void TriggerAnim(string param)
    {
        if (bodyAnimator != null && _animParams != null && _animParams.Contains(param))
            bodyAnimator.SetTrigger(param);

        if (customSpriteAnimator != null && customSpriteAnimator.HasAnyCustomArt())
        {
            if (param == "Wake") customSpriteAnimator.PlaySmart("Idle", _phase);
            else if (param == "Windup") customSpriteAnimator.PlaySmart("Windup", _phase, "Slash", "Attack");
            else if (param == "Slash") customSpriteAnimator.PlaySmart("Slash", _phase, "Attack");
            else if (param == "Dash") customSpriteAnimator.PlaySmart("Dash", _phase, "Walk", "Attack");
            else if (param == "JumpSlam") customSpriteAnimator.PlaySmart("Jump", _phase, "JumpSlam", "Slam", "Attack");
            else if (param == "Hurt" || param == "Exhausted") customSpriteAnimator.PlaySmart(param, _phase, "Hurt", "Idle");
            else if (param == "PhaseShift") customSpriteAnimator.PlaySmart("PhaseShift", _phase, "Special", "Attack", "Slash");
            else if (param == "Die") customSpriteAnimator.PlaySmart("Death", _phase, "Die", "Hurt");
            else customSpriteAnimator.PlaySmart(param, _phase, "Idle");
        }
    }

    private void RefreshColliderIgnores()
    {
        if (_solidCollider == null) return;

        var pc = FindAnyObjectByType<PlayerController>();
        if (pc != null)
        {
            _playerController = pc;
            _playerCombat = pc.GetComponent<PlayerCombat>();
            foreach (var col in pc.GetComponentsInChildren<Collider2D>(true))
            {
                if (col != null && !col.isTrigger) Physics2D.IgnoreCollision(_solidCollider, col, true);
            }
        }

        foreach (var effector in FindObjectsByType<PlatformEffector2D>())
        {
            if (effector == null) continue;
            var col = effector.GetComponent<Collider2D>();
            if (col != null) Physics2D.IgnoreCollision(_solidCollider, col, true);
        }

        foreach (var patrol in FindObjectsByType<Enemy_Patrol>())
        {
            if (patrol == null) continue;
            var col = patrol.GetComponent<Collider2D>();
            if (col != null && !col.isTrigger) Physics2D.IgnoreCollision(_solidCollider, col, true);
        }
    }

    public void SnapFeetToGround()
    {
        Vector2 origin = (Vector2)transform.position + Vector2.up * 2.5f;
        float bestDist = float.MaxValue;
        float? bestY = null;

        foreach (var hit in Physics2D.RaycastAll(origin, Vector2.down, 12f))
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            if (hit.collider.gameObject == gameObject || hit.collider.transform.IsChildOf(transform)) continue;
            if (hit.collider.GetComponent<PlatformEffector2D>() != null) continue;
            if (hit.collider.GetComponentInParent<PlayerController>() != null) continue;
            if (hit.normal.y < 0.55f) continue;

            if (hit.distance < bestDist)
            {
                bestDist = hit.distance;
                bestY = hit.point.y;
            }
        }

        if (bestY.HasValue)
        {
            transform.position = new Vector3(transform.position.x, bestY.Value + 0.01f, transform.position.z);
            if (_rb != null) _rb.position = transform.position;
        }
    }

    private void CachePlayerRefs()
    {
        if (_playerHealth == null) _playerHealth = PlayerHealth.Instance;
        if (_playerHealth == null) _playerHealth = FindAnyObjectByType<PlayerHealth>();
        if (_playerHealth != null && _playerController == null)
        {
            _playerController = _playerHealth.GetComponent<PlayerController>();
            _playerCombat = _playerHealth.GetComponent<PlayerCombat>();
        }
    }

    private bool CheckGrounded()
    {
        Vector2 center = _rb != null ? _rb.position : (Vector2)transform.position;
        float[] offsets = { -0.45f, 0f, 0.45f };
        for (int i = 0; i < offsets.Length; i++)
        {
            Vector2 origin = new Vector2(center.x + offsets[i], center.y + 0.25f);
            foreach (var hit in Physics2D.RaycastAll(origin, Vector2.down, 0.60f))
            {
                if (hit.collider == null || hit.collider.isTrigger) continue;
                if (hit.collider.gameObject == gameObject || hit.collider.transform.IsChildOf(transform)) continue;
                if (hit.collider.GetComponent<PlatformEffector2D>() != null) continue;
                if (hit.collider.GetComponentInParent<PlayerController>() != null) continue;
                if (hit.normal.y > 0.55f) return true;
            }
        }
        // Arena floor surface fallback so minor physics contact jitter never blocks movement
        if (_hasArenaBounds && center.y <= _arenaFloorY + 0.35f && (_rb == null || _rb.linearVelocity.y <= 0.6f))
        {
            return true;
        }
        return false;
    }

    private void FixedUpdate()
    {
        if (_state == BossState.Dead) return;

        CachePlayerRefs();

        _ignoreRefreshTimer -= Time.fixedDeltaTime;
        if (_ignoreRefreshTimer <= 0f)
        {
            _ignoreRefreshTimer = 1.5f;
            RefreshColliderIgnores();
        }

        _wasGrounded = _isGrounded;
        _isGrounded = CheckGrounded();

        _flashTimer -= Time.fixedDeltaTime;
        _attackCooldown = Mathf.Max(0f, _attackCooldown - Time.fixedDeltaTime);
        _stateTimer -= Time.fixedDeltaTime;

        if (_state == BossState.Phase3Cutscene)
        {
            if (_playerHealth == null || _playerHealth.isDead)
            {
                if (_phase3CutsceneRoutine != null) StopCoroutine(_phase3CutsceneRoutine);
                CleanupPhase3Cutscene();
            }
            UpdateVisualsAndAnimator();
            return;
        }

        if (_playerHealth == null || _playerHealth.isDead || SafeZone.IsPlayerSafe)
        {
            if (_state != BossState.Dormant)
            {
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                SetTelegraph(false, Vector2.zero, Vector2.one, Color.clear);
                if (_slashArcRenderer != null) _slashArcRenderer.enabled = false;
                if (_warningBadge != null) _warningBadge.gameObject.SetActive(false);
            }
            ClampInsideArena();
            UpdateVisualsAndAnimator();
            return;
        }

        if (_state == BossState.Dormant)
        {
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            float distToPlayer = Vector2.Distance(_playerHealth.transform.position, transform.position);
            bool shouldAutoWake = (!requireArenaTrigger || !_hasArenaBounds) && distToPlayer <= autoAggroRange;
            if (shouldAutoWake)
            {
                BossTracker.Register(this);
                EnterIntro();
            }
            ClampInsideArena();
            UpdateVisualsAndAnimator();
            return;
        }

        switch (_state)
        {
            case BossState.Intro:
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                FacePlayer();
                if (_introCutsceneRoutine == null && _stateTimer <= 0f)
                {
                    if (_warningBadge != null) _warningBadge.gameObject.SetActive(false);
                    _state = BossState.Stalk;
                    _attackCooldown = 0.45f;
                }
                break;

            case BossState.PhaseShift:
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                _phaseRefillProgress = Mathf.Clamp01(1f - (_stateTimer / Mathf.Max(0.1f, _phaseShiftDuration)));
                if (_stateTimer <= 0f)
                {
                    _phaseRefillProgress = 1f;
                    if (_warningBadge != null) _warningBadge.gameObject.SetActive(false);
                    _state = BossState.Stalk;
                    _attackCooldown = 0.35f;
                }
                break;

            case BossState.Stunned:
            case BossState.Exhausted:
                _rb.linearVelocity = new Vector2(Mathf.MoveTowards(_rb.linearVelocity.x, 0f, 18f * Time.fixedDeltaTime), _rb.linearVelocity.y);
                if (_stateTimer <= 0f)
                {
                    _state = BossState.Stalk;
                    _attackCooldown = 0.45f;
                }
                break;

            case BossState.Stalk:
                UpdateStalk();
                break;

            case BossState.WindupCleave:
                _rb.linearVelocity = new Vector2(Mathf.MoveTowards(_rb.linearVelocity.x, 0f, 24f * Time.fixedDeltaTime), _rb.linearVelocity.y);
                if (!_parryGlintFired && _stateTimer <= 0.14f)
                {
                    _parryGlintFired = true;
                    CombatAttackFeel.SpawnParryGlint(HitTransform.position + new Vector3(_facing * 0.55f, 0.35f, 0f), new Color(1f, 0.88f, 0.25f, 1f), 1.35f);
                }
                if (_stateTimer <= 0f) EnterAttackCleave();
                break;

            case BossState.AttackCleave:
                UpdateAttackCleave();
                break;

            case BossState.AttackSpikes:
                UpdateAttackSpikes();
                break;

            case BossState.AttackHomingBarrage:
                UpdateAttackHomingBarrage();
                break;

            case BossState.WindupDash:
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                if (!_parryGlintFired && _stateTimer <= 0.14f)
                {
                    _parryGlintFired = true;
                    CombatAttackFeel.SpawnParryGlint(HitTransform.position + new Vector3(_facing * 0.55f, 0.35f, 0f), new Color(1f, 0.88f, 0.25f, 1f), 1.35f);
                }
                if (_stateTimer <= 0f) EnterAttackDash();
                break;

            case BossState.AttackDash:
                UpdateAttackDash();
                break;

            case BossState.P2MorphIn:
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                if (_stateTimer <= 0f) EnterP2DashWindup();
                break;

            case BossState.P2DashWindup:
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                if (!_parryGlintFired && _stateTimer <= 0.14f)
                {
                    _parryGlintFired = true;
                    CombatAttackFeel.SpawnParryGlint(HitTransform.position + new Vector3(_facing * 0.55f, 0.35f, 0f), new Color(1f, 0.88f, 0.25f, 1f), 1.35f);
                }
                if (_stateTimer <= 0f) EnterP2DashActive();
                break;

            case BossState.P2DashActive:
                UpdateP2DashActive();
                break;

            case BossState.P2DashAfter:
                _rb.linearVelocity = new Vector2(Mathf.MoveTowards(_rb.linearVelocity.x, 0f, 28f * Time.fixedDeltaTime), _rb.linearVelocity.y);
                if (_stateTimer <= 0f)
                {
                    if (_p2DashesRemaining > 0) EnterP2DashWindup();
                    else EnterP2MorphOut();
                }
                break;

            case BossState.P2MorphOut:
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                if (_stateTimer <= 0f)
                {
                    if (_warningBadge != null) _warningBadge.gameObject.SetActive(false);
                    _p2NormalAttackCount = 0;
                    _state = BossState.Stalk;
                    _attackCooldown = 0.65f;
                }
                break;

            case BossState.JumpUp:
                UpdateJumpUp();
                break;

            case BossState.SlamFall:
                UpdateSlamFall();
                break;

            case BossState.SlamRecover:
                _rb.linearVelocity = new Vector2(Mathf.MoveTowards(_rb.linearVelocity.x, 0f, 28f * Time.fixedDeltaTime), _rb.linearVelocity.y);
                if (_stateTimer <= 0f)
                {
                    _state = BossState.Stalk;
                    _attackCooldown = 0.55f;
                }
                break;
        }

        if (_state == BossState.AttackDash || _state == BossState.P2DashActive || _state == BossState.SlamFall)
        {
            _afterimageTimer -= Time.fixedDeltaTime;
            if (_afterimageTimer <= 0f && bodyRenderer != null)
            {
                _afterimageTimer = _state == BossState.P2DashActive ? 0.035f : 0.045f;
                Color ghostTint = (_phase >= 3 || _state == BossState.P2DashActive)
                    ? new Color(1f, 0.16f, 0.42f, 0.58f)
                    : new Color(1f, 0.25f, 0.28f, 0.48f);
                SpriteAfterimageGhost.Spawn(bodyRenderer, ghostTint, 0.22f, -1);
            }
        }
        else
        {
            _afterimageTimer = 0f;
        }

        if (_phase >= 2 && _state != BossState.Dormant && _state != BossState.Dead)
        {
            _emberTimer -= Time.fixedDeltaTime;
            if (_emberTimer <= 0f)
            {
                _emberTimer = _phase >= 3 ? 0.11f : 0.22f;
                JuiceManager.SpawnRisingEmber(transform.position, _phaseTint);
            }
        }

        ClampInsideArena();
        UpdateVisualsAndAnimator();
    }

    private void EnterIntro(bool isRetry = false)
    {
        _state = BossState.Intro;
        _stateTimer = isRetry ? 0.58f : 0.72f;
        FacePlayer();
        _squashScale = new Vector2(1.22f, 0.82f);
        TriggerAnim("Wake");
        JuiceManager.Shake(0.32f);
        JuiceManager.SpawnImpactSparks(HitTransform.position, _phaseTint, 0f);
        if (isRetry)
        {
            JuiceManager.SpawnHitRing(HitTransform.position, _phaseTint, 0.35f, 3.2f, 0.28f);
            JuiceManager.SpawnDamageNumber(HitTransform.position + Vector3.up * 1.25f, $"PHASE {_phase} // RETRY", _phaseTint, 1.32f);
        }
        if (_warningBadge != null)
        {
            _warningBadge.text = isRetry ? $"FASE {_phase}" : "ACTIVE";
            _warningBadge.color = _phaseTint;
            _warningBadge.gameObject.SetActive(true);
        }
    }

    private void OnNormalPhase1AttackCompleted(float cooldown = 0.65f)
    {
        SetTelegraph(false, Vector2.zero, Vector2.one, Color.clear);
        if (_slashArcRenderer != null) _slashArcRenderer.enabled = false;
        if (_warningBadge != null) _warningBadge.gameObject.SetActive(false);

        if (_phase == 2)
        {
            _p2NormalAttackCount++;
            if (_p2NormalAttackCount >= 3)
            {
                _p2NormalAttackCount = 0;
                EnterP2MorphIn();
                return;
            }
        }

        _state = BossState.Stalk;
        _attackCooldown = _phase >= 2 ? Mathf.Max(0.42f, cooldown * 0.85f) : cooldown;
    }

    private void UpdateStalk()
    {
        FacePlayer();
        Vector2 delta = (Vector2)_playerHealth.transform.position - (Vector2)transform.position;
        float absDx = Mathf.Abs(delta.x);
        float absDy = Mathf.Abs(delta.y);

        float walkSpeed = _phase == 1 ? 4.2f : 5.1f;
        float desiredVx = absDx > 1.65f ? Mathf.Sign(delta.x) * walkSpeed : 0f;
        _rb.linearVelocity = new Vector2(desiredVx, _rb.linearVelocity.y);

        if (!_isGrounded)
        {
            return;
        }

        if (Mathf.Abs(desiredVx) > 0.2f)
        {
            _footstepTimer -= Time.fixedDeltaTime;
            if (_footstepTimer <= 0f)
            {
                _footstepTimer = _phase >= 2 ? 0.26f : 0.34f;
                AudioManager.PlayFootstep(_phase >= 2);
                JuiceManager.SpawnDustPuff(transform.position + new Vector3(-_facing * 0.35f, 0.05f, 0f));
            }
        }

        if (_attackCooldown > 0f) return;

        // Phase 2 triggers the special Morph -> 2-4 Accelerating Dash sequence after 3 normal Phase 1 attacks
        if (_phase == 2 && _p2NormalAttackCount >= 3)
        {
            _p2NormalAttackCount = 0;
            EnterP2MorphIn();
            return;
        }

        // Phase 1 & Phase 2 Normal Attack Rotation: Cleave (Attack1), Bottom Spikes (Attack2+Proj1), Homing Barrage (Attack3+Proj2)
        int slot = _attackPatternIndex % 3;
        _attackPatternIndex++;

        if (slot == 0)
        {
            if (absDx <= 3.6f && absDy <= 2.4f) EnterWindupCleave();
            else EnterAttackSpikes();
        }
        else if (slot == 1)
        {
            EnterAttackSpikes();
        }
        else
        {
            EnterAttackHomingBarrage();
        }
    }

    private void EnterWindupCleave()
    {
        FacePlayer();
        _state = BossState.WindupCleave;
        _stateTimer = _phase == 1 ? 0.38f : 0.32f;
        _swingHitApplied = false;
        _parryGlintFired = false;
        _squashScale = new Vector2(0.84f, 1.18f);
        TriggerAnim("Windup");
        AudioManager.Play("sfx_attack", 0.36f, 0.62f);

        if (_warningBadge != null)
        {
            _warningBadge.text = "!";
            _warningBadge.color = new Color(1f, 0.85f, 0.15f, 1f);
            _warningBadge.gameObject.SetActive(true);
        }

        SetTelegraph(
            true,
            new Vector2(_facing * 1.45f, 1.05f),
            new Vector2(2.6f, 1.85f),
            new Color(1f, 0.72f, 0.12f, 0.32f));
    }

    private void EnterAttackCleave()
    {
        _state = BossState.AttackCleave;
        _stateTimer = _usingMyDoomSprites ? 0.36f : 0.17f;
        _swingHitApplied = false;
        _rb.linearVelocity = new Vector2(_facing * 7.4f, _rb.linearVelocity.y);
        _squashScale = new Vector2(1.24f, 0.86f);
        TriggerAnim("Slash");
        AudioManager.Play("sfx_slash", 0.9f, _phase >= 2 ? 1.06f : 0.95f);
        CombatAttackFeel.SpawnSlashWave(HitTransform.position + new Vector3(_facing * 1.15f, 0.1f, 0f), _facing, new Color(1f, 0.35f, 0.18f, 0.95f), 1.65f, isBite: false);
        JuiceManager.PunchCamera(new Vector2(_facing, 0f), 0.16f);
        JuiceManager.SpawnDustPuff(transform.position + new Vector3(-_facing * 0.45f, 0.08f, 0f));

        SetTelegraph(
            true,
            new Vector2(_facing * 1.45f, 1.05f),
            new Vector2(2.6f, 1.85f),
            new Color(1f, 0.18f, 0.25f, 0.42f));

        if (_slashArcRenderer != null && !_usingMyDoomSprites)
        {
            _slashArcRenderer.enabled = true;
            _slashArcRenderer.color = new Color(1f, 0.55f, 0.15f, 0.95f);
        }
    }

    private void UpdateAttackCleave()
    {
        _rb.linearVelocity = new Vector2(Mathf.MoveTowards(_rb.linearVelocity.x, 0f, 18f * Time.fixedDeltaTime), _rb.linearVelocity.y);

        if (!_swingHitApplied)
        {
            Vector2 hitCenter = (Vector2)transform.position + new Vector2(_facing * 1.55f, 1.05f);
            Vector2 hitSize = new Vector2(2.75f, 1.9f);
            if (TryStrikePlayerInBox(hitCenter, hitSize, cleaveDamage, _facing, parryable: true))
            {
                _swingHitApplied = true;
                if (_state == BossState.Stunned) return;
            }
        }

        if (_stateTimer <= 0f)
        {
            OnNormalPhase1AttackCompleted(0.62f);
        }
    }

    // -------------------------------------------------------------------------
    // Phase 1/2 Attack 2: Bottom Spike Eruption (MDBP1_Attack2 + Projectiles1)
    // -------------------------------------------------------------------------
    private void EnterAttackSpikes()
    {
        FacePlayer();
        _state = BossState.AttackSpikes;
        _stateTimer = _phase >= 2 ? 1.15f : 0.95f;
        _spikesWave2Fired = false;
        _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
        _squashScale = new Vector2(1.22f, 0.82f);

        if (customSpriteAnimator != null && customSpriteAnimator.HasValidState("SpikeCast"))
            customSpriteAnimator.Play("SpikeCast", forceRestart: true);
        else
            TriggerAnim("Slash");

        if (_warningBadge != null)
        {
            _warningBadge.text = "SPIKES!";
            _warningBadge.color = new Color(1f, 0.30f, 0.22f, 1f);
            _warningBadge.gameObject.SetActive(true);
        }

        AudioManager.Play("sfx_attack", 0.9f, 0.72f);
        JuiceManager.Shake(0.22f);
        CombatAttackFeel.SpawnUnblockableFlash(HitTransform.position + Vector3.up * 0.65f, 1.45f);
        SpawnFloorSpikeWave(count: _phase >= 2 ? 4 : 3, offsetShift: 0f);
    }

    private void UpdateAttackSpikes()
    {
        _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);

        if (_phase >= 2 && !_spikesWave2Fired && _stateTimer <= 0.55f)
        {
            _spikesWave2Fired = true;
            SpawnFloorSpikeWave(count: 3, offsetShift: 1.35f);
        }

        if (_stateTimer <= 0f)
        {
            OnNormalPhase1AttackCompleted(0.68f);
        }
    }

    private void SpawnFloorSpikeWave(int count, float offsetShift)
    {
        if (_cachedMyDoomPillarFrames == null)
            _cachedMyDoomPillarFrames = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomBossP1_Projectiles1");

        float floorY = _hasArenaBounds ? _arenaFloorY : transform.position.y;
        float minX = _hasArenaBounds ? _arenaMinX + 1.2f : transform.position.x - 12f;
        float maxX = _hasArenaBounds ? _arenaMaxX - 1.2f : transform.position.x + 12f;
        float centerX = _playerHealth != null ? _playerHealth.transform.position.x : (transform.position.x + _facing * 4f);
        float spacing = 2.65f;

        for (int i = 0; i < count; i++)
        {
            float rel = (i - (count - 1) * 0.5f) * spacing + offsetShift;
            float spawnX = Mathf.Clamp(centerX + rel, minX, maxX);
            BossFloorSpike.Spawn(
                spawnX,
                floorY,
                _cachedMyDoomPillarFrames,
                damage: 20f,
                telegraphDuration: _phase >= 2 ? 0.48f : 0.56f,
                activeDuration: 0.44f);
        }
    }

    // -------------------------------------------------------------------------
    // Phase 1/2 Attack 3: 2s Rapid Homing Missile Salvo (3-4/sec, MDBP1_Attack3 looped + Projectiles2)
    // -------------------------------------------------------------------------
    private void EnterAttackHomingBarrage()
    {
        FacePlayer();
        _state = BossState.AttackHomingBarrage;
        _stateTimer = 2.0f; // Compact, intense 2-second rapid missile salvo!
        _homingFireTimer = 0.08f;
        _homingShotIndex = 0;
        _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
        _squashScale = new Vector2(0.88f, 1.15f);

        if (customSpriteAnimator != null && customSpriteAnimator.HasValidState("HomingCast"))
            customSpriteAnimator.Play("HomingCast", forceRestart: true);
        else
            TriggerAnim("JumpSlam");

        if (_warningBadge != null)
        {
            _warningBadge.text = "LOCK-ON!";
            _warningBadge.color = new Color(1f, 0.25f, 0.45f, 1f);
            _warningBadge.gameObject.SetActive(true);
        }

        AudioManager.Play("sfx_powerup", 0.78f, 1.15f);
        JuiceManager.SpawnHitRing(HitTransform.position, new Color(1f, 0.22f, 0.38f, 0.85f), 0.35f, 2.4f, 0.25f);
    }

    private void UpdateAttackHomingBarrage()
    {
        FacePlayer();
        _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);

        // Keep MDBP1_Attack3 looped continuously during the 2s rapid salvo
        if (customSpriteAnimator != null && customSpriteAnimator.HasValidState("HomingCast") && !customSpriteAnimator.IsPlayingState("HomingCast"))
        {
            customSpriteAnimator.Play("HomingCast");
        }

        _homingFireTimer -= Time.fixedDeltaTime;
        if (_homingFireTimer <= 0f)
        {
            // 3.45 bullets/sec in Phase 1 (7 missiles in 2s), 4.0 bullets/sec in Phase 2 (8 missiles in 2s)
            _homingFireTimer = _phase >= 2 ? 0.25f : 0.29f;
            LaunchHomingMissile();
        }

        if (_stateTimer <= 0f)
        {
            OnNormalPhase1AttackCompleted(0.80f);
        }
    }

    private void LaunchHomingMissile()
    {
        if (_cachedMyDoomOrbSprite == null)
        {
            var orbFrames = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomBossP1_Projectiles2");
            if (orbFrames != null && orbFrames.Length > 0) _cachedMyDoomOrbSprite = orbFrames[0];
        }

        // Fan launch heights & upward arcs across the rapid 3-4/sec salvo so missiles spread dramatically
        float[] fanY = { 0.28f, 0.72f, 1.05f, 0.50f };
        float arcY = fanY[_homingShotIndex % fanY.Length] + UnityEngine.Random.Range(-0.10f, 0.10f);
        float spawnOffY = 1.45f + (_homingShotIndex % 3) * 0.22f;
        _homingShotIndex++;

        Vector2 spawnPos = (Vector2)transform.position + new Vector2(_facing * 0.78f, spawnOffY);
        Vector2 launchDir = new Vector2(_facing * 0.88f, Mathf.Clamp(arcY, 0.16f, 1.15f)).normalized;
        float speed = _phase >= 2 ? 15.5f : 13.2f;
        float turnDeg = _phase >= 2 ? 660f : 540f;
        Transform targetTransform = _playerHealth != null ? _playerHealth.transform : (_playerController != null ? _playerController.transform : null);

        BossHomingMissile.Spawn(
            spawnPos,
            launchDir,
            _cachedMyDoomOrbSprite != null ? _cachedMyDoomOrbSprite : GetPixelSprite(),
            speed,
            turnDeg,
            damage: 16f,
            target: targetTransform);

        JuiceManager.SpawnHitSlashCross(spawnPos, 15f, new Color(1f, 0.28f, 0.42f, 1f), 0.75f);
        AudioManager.Play("sfx_shoot", 0.72f, UnityEngine.Random.Range(0.80f, 0.98f));
    }

    // -------------------------------------------------------------------------
    // Phase 2 Special: Morph In -> 2-4 Accelerating Dashes (MDBP2_Attack4) -> Morph Out
    // -------------------------------------------------------------------------
    private void EnterP2MorphIn()
    {
        FacePlayer();
        _state = BossState.P2MorphIn;
        _stateTimer = 0.60f;
        _p2DashesRemaining = UnityEngine.Random.Range(2, 5); // 2 to 4 dashes!
        _p2DashIndex = 0;
        _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
        _squashScale = new Vector2(1.32f, 0.76f);

        if (customSpriteAnimator != null && customSpriteAnimator.HasValidState("PhaseShift"))
            customSpriteAnimator.Play("PhaseShift", forceRestart: true);

        if (_warningBadge != null)
        {
            _warningBadge.text = "MORPH >>";
            _warningBadge.color = new Color(1f, 0.2f, 0.35f, 1f);
            _warningBadge.gameObject.SetActive(true);
        }

        JuiceManager.Shake(0.35f);
        JuiceManager.ZoomPunch(-0.26f);
        JuiceManager.SpawnHitRing(HitTransform.position, new Color(1f, 0.2f, 0.38f, 0.95f), 0.4f, 3.2f, 0.28f);
        AudioManager.Play("sfx_powerup", 0.9f, 1.25f);
    }

    private void EnterP2DashWindup()
    {
        FacePlayer();
        _dashDir = _facing;
        _state = BossState.P2DashWindup;
        // Each successive dash gets tighter windup!
        _stateTimer = Mathf.Max(0.18f, 0.38f - _p2DashIndex * 0.065f);
        _swingHitApplied = false;
        _parryGlintFired = false;
        _squashScale = new Vector2(1.18f, 0.80f);
        AudioManager.Play("sfx_attack", 0.35f, 1.25f + _p2DashIndex * 0.08f);

        if (customSpriteAnimator != null && customSpriteAnimator.HasValidState("P2Dash"))
            customSpriteAnimator.Play("P2Dash", forceRestart: true);

        if (_warningBadge != null)
        {
            _warningBadge.text = $"DASH x{_p2DashIndex + 1} >>";
            _warningBadge.color = new Color(1f, 0.28f, 0.22f, 1f);
            _warningBadge.gameObject.SetActive(true);
        }

        SetTelegraph(
            true,
            new Vector2(_dashDir * 4.0f, 0.45f),
            new Vector2(8.0f, 0.44f),
            new Color(1f, 0.16f, 0.28f, 0.60f));
    }

    private void EnterP2DashActive()
    {
        _state = BossState.P2DashActive;
        _stateTimer = Mathf.Max(0.20f, 0.30f - _p2DashIndex * 0.025f);
        _swingHitApplied = false;
        _squashScale = new Vector2(1.36f, 0.74f);

        if (customSpriteAnimator != null && customSpriteAnimator.HasValidState("P2Dash"))
            customSpriteAnimator.Play("P2Dash");

        JuiceManager.Shake(0.22f);
        JuiceManager.SpawnDashBurst(HitTransform.position, new Vector2(_dashDir, 0f), new Color(1f, 0.2f, 0.35f, 0.95f));
        AudioManager.Play("sfx_dash", 0.95f, 0.82f + _p2DashIndex * 0.10f);
        SetTelegraph(false, Vector2.zero, Vector2.one, Color.clear);
    }

    private void UpdateP2DashActive()
    {
        // Accelerating speed on every consecutive dash (16.5 -> 20.5 -> 24.5 -> 28.5)!
        float dashSpeed = 16.5f + _p2DashIndex * 4.0f;
        _rb.linearVelocity = new Vector2(_dashDir * dashSpeed, _rb.linearVelocity.y);

        if (!_swingHitApplied)
        {
            Vector2 hitCenter = (Vector2)transform.position + new Vector2(_dashDir * 0.55f, 1.0f);
            Vector2 hitSize = new Vector2(2.0f, 1.9f);
            if (TryStrikePlayerInBox(hitCenter, hitSize, dashDamage, _dashDir, parryable: true))
            {
                _swingHitApplied = true;
                if (_state == BossState.Stunned)
                {
                    _p2DashesRemaining = 0;
                    return;
                }
            }
        }

        if (_hasArenaBounds && ((_dashDir < 0 && transform.position.x <= _arenaMinX + 1.05f) ||
                                (_dashDir > 0 && transform.position.x >= _arenaMaxX - 1.05f)))
        {
            if (!_swingHitApplied && (_p2DashesRemaining <= 1 || _p2DashIndex >= 1))
            {
                EnterWallCrashStun(-_dashDir);
                return;
            }
            _stateTimer = 0f;
        }

        if (_stateTimer <= 0f)
        {
            EnterP2DashAfter();
        }
    }

    private void EnterP2DashAfter()
    {
        _p2DashesRemaining = Mathf.Max(0, _p2DashesRemaining - 1);
        _p2DashIndex++;
        _state = BossState.P2DashAfter;
        _stateTimer = _p2DashesRemaining > 0 ? 0.26f : 0.45f;
        _rb.linearVelocity = new Vector2(_dashDir * 4.5f, _rb.linearVelocity.y);
        _squashScale = new Vector2(0.84f, 1.18f);

        // Hold LAST sprite of MyDoomBossP2_Attack4 as the crisp after-dash recovery pose!
        if (customSpriteAnimator != null && customSpriteAnimator.HasValidState("P2AfterDash"))
            customSpriteAnimator.Play("P2AfterDash", forceRestart: true);

        JuiceManager.SpawnDustPuff(transform.position + new Vector3(_dashDir * 0.4f, 0.1f, 0f));
        AudioManager.PlayLand();
    }

    private void EnterP2MorphOut()
    {
        _state = BossState.P2MorphOut;
        _stateTimer = 0.58f;
        _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
        _squashScale = new Vector2(1.25f, 0.80f);

        if (customSpriteAnimator != null && customSpriteAnimator.HasValidState("MorphBack"))
            customSpriteAnimator.Play("MorphBack", forceRestart: true);
        else if (customSpriteAnimator != null && customSpriteAnimator.HasValidState("PhaseShift"))
            customSpriteAnimator.Play("PhaseShift", forceRestart: true);

        if (_warningBadge != null)
        {
            _warningBadge.text = "REVERT";
            _warningBadge.color = new Color(1f, 0.65f, 0.25f, 1f);
            _warningBadge.gameObject.SetActive(true);
        }

        JuiceManager.SpawnHitRing(HitTransform.position, new Color(1f, 0.55f, 0.2f, 0.85f), 0.35f, 2.5f, 0.25f);
        AudioManager.Play("sfx_powerup", 0.78f, 0.82f);
    }

    private void EnterWindupDash()
    {
        FacePlayer();
        _dashDir = _facing;
        _state = BossState.WindupDash;
        _stateTimer = _phase == 1 ? 0.48f : (_phase == 2 ? 0.38f : 0.30f);
        _swingHitApplied = false;
        _parryGlintFired = false;
        _squashScale = new Vector2(1.2f, 0.78f);
        TriggerAnim("Windup");
        AudioManager.Play("sfx_attack", 0.38f, 0.75f);

        if (_warningBadge != null)
        {
            _warningBadge.text = ">>";
            _warningBadge.color = new Color(1f, 0.35f, 0.2f, 1f);
            _warningBadge.gameObject.SetActive(true);
        }

        // Crisp red danger beam along floor lane
        SetTelegraph(
            true,
            new Vector2(_dashDir * 3.2f, 0.32f),
            new Vector2(6.4f, 0.38f),
            new Color(1f, 0.22f, 0.28f, 0.55f));
    }

    private void EnterAttackDash()
    {
        _state = BossState.AttackDash;
        _stateTimer = _phase >= 3 ? 0.24f : 0.28f;
        _swingHitApplied = false;
        _squashScale = new Vector2(1.32f, 0.78f);
        TriggerAnim("Dash");
        JuiceManager.Shake(0.18f);
        JuiceManager.SpawnDustPuff(transform.position + new Vector3(-_dashDir * 0.5f, 0.1f, 0f));
        AudioManager.Play("sfx_dash", 0.85f, 0.85f);
        SetTelegraph(false, Vector2.zero, Vector2.one, Color.clear);
        if (_warningBadge != null) _warningBadge.gameObject.SetActive(false);
    }

    private void UpdateAttackDash()
    {
        float dashSpeed = _phase == 1 ? 16.5f : (_phase == 2 ? 19.5f : 22.0f);
        _rb.linearVelocity = new Vector2(_dashDir * dashSpeed, _rb.linearVelocity.y);

        if (!_swingHitApplied)
        {
            Vector2 hitCenter = (Vector2)transform.position + new Vector2(_dashDir * 0.45f, 1.0f);
            Vector2 hitSize = new Vector2(1.85f, 1.85f);
            if (TryStrikePlayerInBox(hitCenter, hitSize, dashDamage, _dashDir, parryable: true))
            {
                _swingHitApplied = true;
                if (_state == BossState.Stunned) return;
            }
        }

        // Stop early if hitting arena wall (wall-crash stun if player dodged the dash!)
        if (_hasArenaBounds && ((_dashDir < 0 && transform.position.x <= _arenaMinX + 1.05f) ||
                                (_dashDir > 0 && transform.position.x >= _arenaMaxX - 1.05f)))
        {
            if (!_swingHitApplied)
            {
                EnterWallCrashStun(-_dashDir);
                return;
            }
            _stateTimer = 0f;
        }

        if (_stateTimer <= 0f)
        {
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            if (_pendingComboSlash && _playerHealth != null && Vector2.Distance(_playerHealth.transform.position, transform.position) <= 4.4f)
            {
                _pendingComboSlash = false;
                EnterWindupCleave();
                return;
            }
            _pendingComboSlash = false;
            _state = BossState.Stalk;
            _attackCooldown = _phase >= 3 ? 0.35f : 0.65f;
        }
    }

    private void EnterJumpSlam()
    {
        FacePlayer();
        _state = BossState.JumpUp;
        _stateTimer = 0.28f;
        _swingHitApplied = false;

        float dx = _playerHealth != null ? _playerHealth.transform.position.x - transform.position.x : _facing * 4f;
        float targetVx = Mathf.Clamp(dx * 1.45f, -9.5f, 9.5f);
        _rb.linearVelocity = new Vector2(targetVx, 14.5f);
        _squashScale = new Vector2(0.76f, 1.28f);
        TriggerAnim("JumpSlam");
        JuiceManager.SpawnDustPuff(transform.position + Vector3.up * 0.1f);
        CombatAttackFeel.SpawnGroundCrack(transform.position + Vector3.up * 0.05f, new Color(1f, 0.45f, 0.15f, 0.9f), 1.6f, 0.42f);
        CombatAttackFeel.SpawnUnblockableFlash(HitTransform.position + Vector3.up * 0.65f, 1.45f);
        AudioManager.PlayLand();

        if (_warningBadge != null)
        {
            _warningBadge.text = "SLAM";
            _warningBadge.color = new Color(1f, 0.45f, 0.15f, 1f);
            _warningBadge.gameObject.SetActive(true);
        }
    }

    private void UpdateJumpUp()
    {
        if (_stateTimer <= 0f || _rb.linearVelocity.y <= 0.5f)
        {
            _state = BossState.SlamFall;
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x * 0.35f, -22.5f);
            _stateTimer = 1.0f; // failsafe max air fall time
        }
    }

    private void UpdateSlamFall()
    {
        if (_rb.linearVelocity.y > -20f)
        {
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x * 0.9f, -22.5f);
        }

        if ((_isGrounded && !_wasGrounded) || (_isGrounded && _stateTimer < 0.85f) || _stateTimer <= 0f)
        {
            OnSlamImpact();
        }
    }

    private void OnSlamImpact()
    {
        _state = BossState.SlamRecover;
        _stateTimer = _phase >= 3 ? 0.34f : 0.48f;
        _rb.linearVelocity = Vector2.zero;
        _squashScale = new Vector2(1.38f, 0.68f);
        if (_warningBadge != null) _warningBadge.gameObject.SetActive(false);

        JuiceManager.Shake(0.52f);
        JuiceManager.Hitstop(0.045f);
        JuiceManager.ZoomPunch(-0.22f);
        AudioManager.PlayLand();
        AudioManager.Play("sfx_explosion", 0.65f, 0.9f);
        JuiceManager.SpawnLandPlume(transform.position + Vector3.up * 0.4f, 1.45f, _phaseTint);
        JuiceManager.SpawnHitRing(transform.position + Vector3.up * 0.18f, _phaseTint, 0.50f, 3.6f, 0.26f);

        // Direct slam impact box
        TryStrikePlayerInBox((Vector2)transform.position + new Vector2(0f, 0.95f), new Vector2(3.6f, 2.0f), slamDamage, _facing, parryable: false);

        // Spawn left & right ground-hugging Shockwaves across the arena floor
        float waveSpeed = _phase >= 3 ? 8.8f : 7.2f;
        float minBound = _hasArenaBounds ? _arenaMinX + 0.5f : transform.position.x - 14f;
        float maxBound = _hasArenaBounds ? _arenaMaxX - 0.5f : transform.position.x + 14f;
        SpawnGroundShockwave(-1f, waveSpeed, minBound, maxBound);
        SpawnGroundShockwave(1f, waveSpeed, minBound, maxBound);

        // Phase 3 adds angled twin cyber bolts overhead so ledges stay exciting
        if (_phase >= 3)
        {
            SpawnPhaseBolt(new Vector2(-1f, 0.25f).normalized * 9.5f);
            SpawnPhaseBolt(new Vector2(1f, 0.25f).normalized * 9.5f);
        }
    }

    private void SpawnGroundShockwave(float dir, float speed, float minX, float maxX)
    {
        if (_cachedMyDoomPillarFrames == null)
            _cachedMyDoomPillarFrames = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomBossP1_Projectiles1");

        bool hasPillarArt = _cachedMyDoomPillarFrames != null && _cachedMyDoomPillarFrames.Length > 0;
        var go = new GameObject($"BossShockwave_{(dir < 0 ? "L" : "R")}");
        go.transform.position = new Vector3(transform.position.x + dir * 0.9f, transform.position.y + (hasPillarArt ? 0.65f : 0.42f), 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = hasPillarArt ? _cachedMyDoomPillarFrames[0] : GetPixelSprite();
        sr.sortingOrder = 14;
        Color waveTint = hasPillarArt ? Color.white : (_phase >= 3 ? new Color(1f, 0.2f, 0.5f, 0.95f) : new Color(1f, 0.65f, 0.1f, 0.95f));
        sr.color = waveTint;
        go.transform.localScale = hasPillarArt ? new Vector3(1.55f, 1.55f, 1f) : new Vector3(0.85f, 0.85f, 1f);

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = hasPillarArt ? new Vector2(0.75f, 1.0f) : new Vector2(1f, 1f);

        var wave = go.AddComponent<BossGroundShockwave>();
        wave.Initialize(dir, speed, 18f, minX, maxX, waveTint, hasPillarArt ? _cachedMyDoomPillarFrames : null);
    }

    private void SpawnPhaseBolt(Vector2 velocity)
    {
        if (_cachedMyDoomOrbSprite == null)
        {
            var orbFrames = Resources.LoadAll<Sprite>("EnemySprites/Boss.Enemy/MyDoomBossP1_Projectiles2");
            if (orbFrames != null && orbFrames.Length > 0) _cachedMyDoomOrbSprite = orbFrames[0];
        }

        bool hasOrbArt = _cachedMyDoomOrbSprite != null;
        var go = new GameObject("BossPhaseBolt");
        go.transform.position = (Vector2)transform.position + new Vector2(0f, 1.3f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = hasOrbArt ? _cachedMyDoomOrbSprite : GetRingSprite();
        sr.sortingOrder = 14;
        sr.color = hasOrbArt ? Color.white : new Color(1f, 0.25f, 0.6f, 0.95f);
        go.transform.localScale = hasOrbArt ? new Vector3(1.35f, 1.35f, 1f) : new Vector3(0.55f, 0.55f, 1f);

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.42f;

        var bolt = go.AddComponent<BossPhaseBolt>();
        bolt.Initialize(velocity, 16f, alignToVelocity: hasOrbArt);
    }

    private void EnterExhausted(float duration)
    {
        _state = BossState.Exhausted;
        _stateTimer = duration;
        SetTelegraph(false, Vector2.zero, Vector2.one, Color.clear);
        if (_slashArcRenderer != null) _slashArcRenderer.enabled = false;
        TriggerAnim("Exhausted");
        if (_warningBadge != null)
        {
            _warningBadge.text = "...";
            _warningBadge.color = new Color(0.55f, 0.85f, 1f, 0.9f);
            _warningBadge.gameObject.SetActive(true);
        }
    }

    private bool TryStrikePlayerInBox(Vector2 center, Vector2 size, float damage, float pushDir, bool parryable)
    {
        if (_playerHealth == null || _playerHealth.isDead || SafeZone.IsPlayerSafe) return false;

        foreach (var hit in Physics2D.OverlapBoxAll(center, size, 0f))
        {
            if (hit == null) continue;
            if (hit.GetComponentInParent<PlayerHealth>() != _playerHealth) continue;

            if (parryable && _playerCombat != null && _playerCombat.IsParrying)
            {
                _playerCombat.OnParrySuccess(damage, PlayerHealth.DamageType.TTLDamage);
                EnterParryStun(-pushDir);
                return true;
            }

            if (!_playerHealth.IsInvulnerable)
            {
                _playerHealth.TakeDamage(damage, PlayerHealth.DamageType.TTLDamage);
                if (_playerController != null)
                {
                    _playerController.Knockback(new Vector2(Mathf.Sign(pushDir == 0f ? _facing : pushDir), 0f));
                }
                return true;
            }
        }
        return false;
    }

    private void EnterParryStun(float knockDir)
    {
        _state = BossState.Stunned;
        _stateTimer = 1.05f;
        _pendingComboSlash = false;
        _p2DashesRemaining = 0;
        _rb.linearVelocity = new Vector2(knockDir * 5.8f, 2.8f);
        _squashScale = new Vector2(0.76f, 1.30f);
        SetTelegraph(false, Vector2.zero, Vector2.one, Color.clear);
        if (_slashArcRenderer != null) _slashArcRenderer.enabled = false;
        TriggerAnim("Hurt");

        Color cyan = new Color(0f, 0.95f, 1f, 1f);
        JuiceManager.Hitstop(0.095f);
        JuiceManager.ZoomPunch(-0.30f);
        JuiceManager.Shake(0.38f);
        CombatAttackFeel.SpawnParryGlint(HitTransform.position, cyan, 1.65f, playSound: false);
        JuiceManager.SpawnHitRing(HitTransform.position, cyan, 0.4f, 3.2f, 0.25f);
        JuiceManager.SpawnDamageNumber(HitTransform.position + Vector3.up * 1.05f, "PARRY BREAK!", cyan, 1.32f);

        if (_warningBadge != null)
        {
            _warningBadge.text = "STUN";
            _warningBadge.color = new Color(0.25f, 1f, 0.85f, 1f);
            _warningBadge.gameObject.SetActive(true);
        }
        TakeHit(1);
    }

    private void EnterWallCrashStun(float bounceDir)
    {
        _state = BossState.Stunned;
        _stateTimer = 1.05f;
        _pendingComboSlash = false;
        _p2DashesRemaining = 0;
        _rb.linearVelocity = new Vector2(bounceDir * 5.2f, 2.8f);
        _squashScale = new Vector2(0.72f, 1.34f);
        SetTelegraph(false, Vector2.zero, Vector2.one, Color.clear);
        if (_slashArcRenderer != null) _slashArcRenderer.enabled = false;
        TriggerAnim("Hurt");

        Vector3 impactPos = HitTransform.position + new Vector3(-bounceDir * 0.55f, 0.2f, 0f);
        Color amber = new Color(1f, 0.78f, 0.18f, 1f);
        JuiceManager.Hitstop(0.06f);
        JuiceManager.ZoomPunch(-0.24f);
        JuiceManager.Shake(0.48f);
        JuiceManager.SpawnWallSparks(impactPos, -Mathf.RoundToInt(Mathf.Sign(bounceDir)));
        JuiceManager.SpawnDirectionalDebris(impactPos, bounceDir, amber, 8);
        AudioManager.Play("sfx_explosion", 0.72f, 0.76f);
        JuiceManager.SpawnDamageNumber(HitTransform.position + Vector3.up * 1.05f, "WALL CRASH!", amber, 1.32f);

        if (_warningBadge != null)
        {
            _warningBadge.text = "STUN!";
            _warningBadge.color = amber;
            _warningBadge.gameObject.SetActive(true);
        }
    }

    public void TakeHit(int damage)
    {
        if (damage <= 0 || _state == BossState.Dead) return;

        // If player lands a first strike on an unengaged Boss (e.g. without Arena trigger), wake it immediately!
        if (_state == BossState.Dormant)
        {
            BossTracker.Register(this);
            EnterIntro();
            return;
        }
        if (_state == BossState.Intro) return;

        // Armor invulnerability during brief phase transition roar & Phase 3 cinematic clash
        if (_state == BossState.PhaseShift || _state == BossState.Phase3Cutscene)
        {
            JuiceManager.SpawnImpactSparks(HitTransform.position, Color.white, 0f);
            return;
        }

        _hitPoints = Mathf.Max(0, _hitPoints - damage);
        _flashTimer = 0.095f;
        if (bodyRenderer != null)
        {
            bodyRenderer.color = Color.white;
            HitFlashHelper.TriggerWhiteFlash(this, bodyRenderer, 0.065f);
        }
        _squashScale = new Vector2(1.18f, 0.86f);
        if (_state == BossState.Stalk || _state == BossState.Stunned || _state == BossState.Exhausted)
        {
            TriggerAnim("Hurt");
        }

        // Drop a +50 HP Cyber Medkit every 10 landed hits on the boss (during Phase 1 & Phase 2 combat)
        if ((_hitPoints > 0 || (refillHealthEachPhase && _phase < 2)) && hitsPerHealthPack > 0)
        {
            _hitsTowardHealthPack++;
            if (_hitsTowardHealthPack >= hitsPerHealthPack)
            {
                _hitsTowardHealthPack = 0;
                SpawnBossHealthPack();
            }
        }

        if (_hitPoints <= 0)
        {
            if (refillHealthEachPhase && _phase < Mathf.Max(1, totalPhases))
            {
                // HP bar depleted -> evolve into next phase and refill HP bar for the new phase!
                StartPhaseShift(_phase + 1, refillHealth: true);
                return;
            }

            StartCoroutine(DefeatRoutine());
            return;
        }

        if (!refillHealthEachPhase)
        {
            int targetPhase = ComputeTargetPhase();
            if (targetPhase > _phase)
            {
                StartPhaseShift(targetPhase, refillHealth: false);
            }
        }
    }

    private void SpawnBossHealthPack()
    {
        float floorY = _hasArenaBounds ? _arenaFloorY : transform.position.y;
        float spawnDir = -_facing;
        if (_hasArenaBounds)
        {
            float midX = (_arenaMinX + _arenaMaxX) * 0.5f;
            // Bias drop toward the center/open side of the arena so it never lands trapped in a corner
            spawnDir = transform.position.x > midX ? -1f : 1f;
        }
        Vector2 origin = (Vector2)HitTransform.position + Vector2.up * 0.35f;
        Vector2 launchVel = new Vector2(spawnDir * UnityEngine.Random.Range(3.6f, 5.2f), 7.6f);

        BossHealthPack.Spawn(
            origin,
            launchVel,
            floorY,
            healthPackHealAmount,
            _hasArenaBounds,
            _arenaMinX,
            _arenaMaxX);

        JuiceManager.SpawnHitRing(origin, new Color(0.22f, 1f, 0.58f, 0.92f), 0.25f, 2.2f, 0.26f);
        JuiceManager.SpawnDamageNumber((Vector3)origin + Vector3.up * 0.75f, "+ MEDKIT!", new Color(0.25f, 1f, 0.62f, 1f), 1.15f);
        AudioManager.Play("sfx_powerup", 0.75f, 1.38f);
    }

    private int ComputeTargetPhase()
    {
        float pct = HealthPercent;
        if (pct > 0.667f) return 1;
        if (pct > 0.334f) return 2;
        return 3;
    }

    private void StartPhaseShift(int newPhase, bool refillHealth = false)
    {
        _phase = newPhase;
        SaveBossPhaseCheckpoint(_phase, showBanner: true);

        // Phase 3 replaces the regular fight with the full Final Form Cutscene & Button-Mash Clash!
        if (_phase >= 3)
        {
            if (_phase3CutsceneRoutine != null) StopCoroutine(_phase3CutsceneRoutine);
            _phase3CutsceneRoutine = StartCoroutine(Phase3CutsceneAndClashRoutine(skipLongIntro: false));
            return;
        }

        _p2NormalAttackCount = 0;
        _p2DashesRemaining = 0;
        _p2DashIndex = 0;
        _state = BossState.PhaseShift;
        _phaseShiftDuration = refillHealth ? 1.15f : 0.88f;
        _stateTimer = _phaseShiftDuration;
        if (refillHealth)
        {
            _hitPoints = Mathf.Max(1, maxHitPoints);
            _phaseRefillProgress = 0f;
        }
        else
        {
            _phaseRefillProgress = 1f;
        }

        _pendingComboSlash = false;
        SetTelegraph(false, Vector2.zero, Vector2.one, Color.clear);
        if (_slashArcRenderer != null) _slashArcRenderer.enabled = false;

        ApplyPhaseVisuals(_phase);
        TriggerAnim("PhaseShift");
        _squashScale = new Vector2(1.38f, 0.72f);

        // Phase Shift Cinematics: dramatic slow-motion pulse + zoom-in + twin shockwave rings + phase banner
        JuiceManager.SlowMo(0.28f, 0.34f);
        JuiceManager.ZoomPunch(-0.55f);
        JuiceManager.Shake(0.62f);
        JuiceManager.TriggerImpactFlash(new Color(_phaseTint.r, _phaseTint.g, _phaseTint.b, 0.26f), 0.11f);
        JuiceManager.SpawnDataDissolve(HitTransform.position, 18, _phaseTint);
        JuiceManager.SpawnHitRing(HitTransform.position, _phaseTint, 0.55f, 4.8f, 0.38f);
        JuiceManager.SpawnHitRing(HitTransform.position, Color.white, 0.35f, 3.1f, 0.26f);
        string phaseBanner = $"PHASE {_phase} // OVERCLOCK";
        JuiceManager.SpawnDamageNumber(HitTransform.position + Vector3.up * 0.9f, phaseBanner, _phaseTint, 1.38f);
        AudioManager.Play("sfx_powerup", 0.95f, 0.95f);
        AudioManager.Play("sfx_explosion", 0.55f, 0.85f);

        if (_warningBadge != null)
        {
            _warningBadge.text = "FASE 2 / 3 !!";
            _warningBadge.color = _phaseTint;
            _warningBadge.gameObject.SetActive(true);
        }

        // Gentle radial pushback if player is hugging body (no unfair damage)
        if (_playerController != null && Vector2.Distance(_playerController.transform.position, transform.position) < 3.0f)
        {
            float pushDir = Mathf.Sign(_playerController.transform.position.x - transform.position.x);
            if (pushDir == 0f) pushDir = -_facing;
            _playerController.Knockback(new Vector2(pushDir, 0f));
        }

        // Phase eruption spawns twin ground shockwaves so the phase transition feels dramatic
        float minBound = _hasArenaBounds ? _arenaMinX + 0.5f : transform.position.x - 14f;
        float maxBound = _hasArenaBounds ? _arenaMaxX - 0.5f : transform.position.x + 14f;
        SpawnGroundShockwave(-1f, 6.8f, minBound, maxBound);
        SpawnGroundShockwave(1f, 6.8f, minBound, maxBound);
    }

    // -------------------------------------------------------------------------
    // Phase 3 Finale: Metamorphosis -> 3-4s Eldritch Scream -> 3s Sky Ascent
    // (Intense Music Transition) -> Sky-Dive Button-Mash Clash (MDFP_Anim2 last sprite)
    // -------------------------------------------------------------------------
    private IEnumerator Phase3CutsceneAndClashRoutine(bool skipLongIntro = false)
    {
        _state = BossState.Phase3Cutscene;
        IsCutsceneActive = true;
        _cutsceneDrivingPosition = true;
        _inClashPose = false;
        if (bodyRenderer != null) bodyRenderer.flipY = false;
        _hitPoints = Mathf.Max(1, maxHitPoints);
        _phaseRefillProgress = 1f;

        // Clear lingering projectiles & pickups so the cinematic plays cleanly
        BossFloorSpike.ClearAll();
        BossHomingMissile.ClearAll();
        BossHealthPack.ClearAll();
        SetTelegraph(false, Vector2.zero, Vector2.one, Color.clear);
        if (_slashArcRenderer != null) _slashArcRenderer.enabled = false;
        if (_warningBadge != null) _warningBadge.gameObject.SetActive(false);
        ApplyPhaseVisuals(3);

        // Lock boss physics for choreographed cutscene flight
        if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.gravityScale = 0f;
        }
        if (_solidCollider != null) _solidCollider.enabled = false;

        CachePlayerRefs();
        var cam = FindAnyObjectByType<CameraFollow>();
        float floorY = _hasArenaBounds ? _arenaFloorY : transform.position.y;
        float arenaMidX = _hasArenaBounds ? (_arenaMinX + _arenaMaxX) * 0.5f : transform.position.x;

        // Hold player smoothly in cinematic frame
        Rigidbody2D playerRb = _playerController != null ? _playerController.GetComponent<Rigidbody2D>() : null;
        PlayerAnimator playerAnim = _playerController != null ? _playerController.GetComponent<PlayerAnimator>() : null;
        if (_playerController != null)
        {
            _playerController.isFrozen = true;
            if (playerRb != null) playerRb.linearVelocity = Vector2.zero;
            if (playerAnim != null) playerAnim.SetCutsceneOverride("Idle", 1f);
        }

        // Launch widescreen cinema overlay immediately (dynamic moving black bars, ZERO text in bars, ZERO brightness dimming!)
        const int totalClashRounds = 3;
        if (_clashUI != null) Destroy(_clashUI.gameObject);
        _clashUI = BossFinalClashUI.Create(showGaugeImmediately: false, totalRounds: totalClashRounds);
        _clashUI.SetLetterboxMotion(baseHeightPx: 108f, breathAmpPx: 6f, breathFreq: 3.4f, continuousTiltAmpDeg: 0.45f);
        _clashUI.PulseLetterbox(28f, 1.8f);
        _clashUI.SetSpeedLines(0.24f, new Color(1f, 0.18f, 0.40f, 1f));

        // Frame player slightly left of center & boss slightly right of center on the ground
        Vector3 playerAnchor = new Vector3(arenaMidX - 2.6f, floorY + 0.55f, 0f);
        Vector3 bossGroundAnchor = new Vector3(arenaMidX + 2.2f, floorY + 0.05f, 0f);
        Vector3 clashPlayerPos = new Vector3(arenaMidX, floorY + 0.55f, 0f);
        _facing = -1;

        if (!skipLongIntro)
        {
        // === STAGE 1: METAMORPHOSIS INTO FINAL FORM (PhaseTransition) ===
        if (customSpriteAnimator != null && customSpriteAnimator.HasValidState("PhaseShift"))
            customSpriteAnimator.Play("PhaseShift", forceRestart: true);

        if (cam != null)
            cam.SetCinematicFocus(Vector3.Lerp(playerAnchor, bossGroundAnchor, 0.62f) + Vector3.up * 1.35f, 4.15f);

        JuiceManager.SlowMo(0.28f, 0.38f);
        JuiceManager.ZoomPunch(-0.55f);
        JuiceManager.Shake(0.75f);
        JuiceManager.TriggerImpactFlash(new Color(1f, 0.16f, 0.38f, 0.36f), 0.16f);
        JuiceManager.SpawnHitRing(HitTransform.position, new Color(1f, 0.18f, 0.45f, 0.95f), 0.5f, 5.8f, 0.46f);
        JuiceManager.SpawnHitRing(HitTransform.position, Color.white, 0.3f, 3.6f, 0.28f);
        JuiceManager.SpawnDamageNumber(HitTransform.position + Vector3.up * 1.15f, "FINAL FORM // MYDOOM.EXE", new Color(1f, 0.2f, 0.42f, 1f), 1.48f);
        AudioManager.Play("sfx_powerup", 1.0f, 1.18f);
        AudioManager.Play("sfx_explosion", 0.72f, 0.78f);

        float morphT = 0f;
        const float morphDur = 0.88f;
        float morphEmberTimer = 0f;
        float morphShakeTimer = 0f;
        Vector3 bossStartPos = transform.position;
        Vector3 playerStartPos = _playerController != null ? _playerController.transform.position : playerAnchor;
        while (morphT < morphDur)
        {
            morphT += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(morphT / morphDur);
            float easeK = k * k * (3f - 2f * k);
            transform.position = Vector3.Lerp(bossStartPos, bossGroundAnchor, easeK);
            if (_playerController != null)
            {
                _playerController.transform.position = Vector3.Lerp(playerStartPos, playerAnchor, easeK);
                if (playerRb != null) playerRb.linearVelocity = Vector2.zero;
            }
            morphEmberTimer -= Time.unscaledDeltaTime;
            if (morphEmberTimer <= 0f)
            {
                morphEmberTimer = 0.08f;
                Vector3 orbitOffset = new Vector3(UnityEngine.Random.Range(-1.4f, 1.4f), UnityEngine.Random.Range(0.2f, 2.2f), 0f);
                JuiceManager.SpawnRisingEmber(transform.position + orbitOffset, new Color(1f, 0.18f, 0.42f, 1f));
            }
            morphShakeTimer -= Time.unscaledDeltaTime;
            if (morphShakeTimer <= 0f)
            {
                morphShakeTimer = 0.14f;
                JuiceManager.Shake(0.16f);
            }
            yield return null;
        }
        transform.position = bossGroundAnchor;
        if (_playerController != null) _playerController.transform.position = playerAnchor;

        // === STAGE 2: ELDRITCH SCREAM (MDFP_Anim1 full -> last 2 sprites looped for ~3.75s total) ===
        if (customSpriteAnimator != null && customSpriteAnimator.HasValidState("FP_ScreamIntro"))
            customSpriteAnimator.Play("FP_ScreamIntro", forceRestart: true);

        // Tight cinematic close-up straight onto MyDoom's roaring maw + throbbing dynamic bars!
        if (cam != null)
            cam.SetCinematicFocus(bossGroundAnchor + Vector3.up * 1.45f, 3.35f);
        if (_clashUI != null)
        {
            _clashUI.SetLetterboxMotion(baseHeightPx: 120f, breathAmpPx: 14f, breathFreq: 9.0f, continuousTiltAmpDeg: 1.15f);
            _clashUI.PulseLetterbox(32f, -2.2f);
            _clashUI.SetSpeedLines(0.58f, new Color(1f, 0.18f, 0.40f, 1f));
        }

        AudioManager.Play("sfx_explosion", 0.88f, 0.52f);
        JuiceManager.Shake(0.68f);
        JuiceManager.ZoomPunch(-0.35f);
        JuiceManager.TriggerImpactFlash(new Color(1f, 0.12f, 0.32f, 0.28f), 0.12f);
        yield return new WaitForSeconds(0.55f);

        // Loop LAST TWO sprites of MDFP_Anim1 for 3.2 seconds (total scream = 3.75s)
        if (customSpriteAnimator != null && customSpriteAnimator.HasValidState("FP_ScreamLoop"))
            customSpriteAnimator.Play("FP_ScreamLoop", forceRestart: true);

        float screamElapsed = 0f;
        const float screamLoopDuration = 3.20f;
        float ringPulseTimer = 0f;
        float screamRumbleTimer = 0f;
        int screamPulseIdx = 0;
        while (screamElapsed < screamLoopDuration)
        {
            if (_playerHealth == null || _playerHealth.isDead)
            {
                CleanupPhase3Cutscene();
                yield break;
            }
            screamElapsed += Time.deltaTime;
            ringPulseTimer -= Time.deltaTime;
            screamRumbleTimer -= Time.deltaTime;
            _squashScale = new Vector2(1.0f + 0.09f * Mathf.Sin(Time.time * 34f), 1.0f + 0.09f * Mathf.Cos(Time.time * 34f));

            // Courier braces against the roaring sonic shockwave
            if (_playerController != null)
            {
                float windJitter = Mathf.Sin(Time.time * 42f) * 0.045f;
                _playerController.transform.position = playerAnchor + new Vector3(windJitter, 0f, 0f);
            }

            if (screamRumbleTimer <= 0f)
            {
                screamRumbleTimer = 0.09f;
                JuiceManager.Shake(0.18f);
            }

            if (ringPulseTimer <= 0f)
            {
                ringPulseTimer = 0.34f;
                screamPulseIdx++;
                JuiceManager.Shake(0.46f);
                if (_clashUI != null)
                    _clashUI.PulseLetterbox(24f, screamPulseIdx % 2 == 0 ? 1.85f : -1.85f);
                JuiceManager.SpawnHitRing(HitTransform.position, new Color(1f, 0.16f, 0.38f, 0.92f), 0.55f, 6.0f, 0.36f);
                if (screamPulseIdx % 2 == 0)
                {
                    JuiceManager.SpawnHitRing(HitTransform.position, Color.white, 0.35f, 3.8f, 0.24f);
                    JuiceManager.SpawnDirectionalDebris(HitTransform.position, -1f, new Color(1f, 0.18f, 0.42f, 1f), 5);
                }
                JuiceManager.SpawnRisingEmber(transform.position + new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), 0.4f, 0f), new Color(1f, 0.2f, 0.45f, 1f));
                AudioManager.Play("sfx_hurt", 0.58f, UnityEngine.Random.Range(0.44f, 0.56f));
            }
            yield return null;
        }

        // === STAGE 3: SKY ASCENT (3.0 SECONDS) + INTENSE MUSIC TRANSITION ===
        AudioManager.SetBGMOverdrive(true, 1.25f, 2.2f);
        AudioManager.Play("sfx_dash", 1.0f, 0.62f);
        AudioManager.Play("sfx_explosion", 0.65f, 0.95f);
        JuiceManager.Shake(0.58f);
        JuiceManager.ZoomPunch(0.45f);
        JuiceManager.SpawnLandPlume(transform.position + Vector3.up * 0.4f, 1.9f, new Color(1f, 0.22f, 0.42f, 0.92f));
        JuiceManager.SpawnHitRing(transform.position + Vector3.up * 0.5f, new Color(1f, 0.24f, 0.44f, 0.9f), 0.4f, 4.8f, 0.32f);

        if (_clashUI != null)
        {
            // Bars sweep wider during sky ascent for massive vertical headroom, then tighten as orbital dive approaches!
            _clashUI.SetLetterboxMotion(baseHeightPx: 74f, breathAmpPx: 8f, breathFreq: 4.5f, continuousTiltAmpDeg: 0.4f);
            _clashUI.PulseLetterbox(-24f, 1.4f);
            _clashUI.SetSpeedLines(0.38f, new Color(1f, 0.22f, 0.40f, 1f));
        }

        // Move courier to arena center ready for the sky-dive clash
        Vector3 skyPos = new Vector3(arenaMidX, floorY + 16.5f, 0f);
        Vector3 liftStart = transform.position;
        Vector3 pLiftStart = _playerController != null ? _playerController.transform.position : clashPlayerPos;

        // Spawn vertical crimson impact warning beacon during the 3-second ascent wait
        _cutsceneBeaconGo = new GameObject("FinalClashImpactBeacon");
        _cutsceneBeaconGo.transform.position = new Vector3(arenaMidX, floorY + 6.0f, 0f);
        _cutsceneBeaconGo.transform.localScale = new Vector3(2.4f, 14.0f, 1f);
        var beaconSr = _cutsceneBeaconGo.AddComponent<SpriteRenderer>();
        beaconSr.sprite = GetPixelSprite();
        beaconSr.color = new Color(1f, 0.12f, 0.28f, 0.20f);
        beaconSr.sortingOrder = 8;

        float skyElapsed = 0f;
        const float skyDuration = 3.0f;
        float ghostTimer = 0f;
        float skyRainTimer = 0f;
        float skyShakeTimer = 0f;
        while (skyElapsed < skyDuration)
        {
            if (_playerHealth == null || _playerHealth.isDead)
            {
                CleanupPhase3Cutscene();
                yield break;
            }
            skyElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(skyElapsed / skyDuration);

            // Rocket upward in the first 0.75s, then hover ominously off-screen while music builds!
            float riseT = Mathf.Clamp01(skyElapsed / 0.75f);
            float easeRise = riseT * riseT;
            transform.position = Vector3.Lerp(liftStart, skyPos, easeRise);

            // Dynamic camera & letterbox choreography: wide open sky tracking -> tightening focus onto lone courier!
            if (cam != null)
            {
                if (skyElapsed < 0.90f)
                {
                    float trackT = Mathf.Clamp01(skyElapsed / 0.90f);
                    Vector3 skyFocus = Vector3.Lerp(bossGroundAnchor + Vector3.up * 1.6f, new Vector3(arenaMidX, floorY + 6.4f, 0f), trackT);
                    cam.SetCinematicFocus(skyFocus, Mathf.Lerp(3.5f, 5.9f, trackT));
                }
                else
                {
                    cam.SetCinematicFocus(clashPlayerPos + Vector3.up * 2.25f, Mathf.Lerp(6.2f, 5.3f, t));
                }
            }
            if (_clashUI != null && skyElapsed >= 0.95f)
            {
                float tightenT = Mathf.Clamp01((skyElapsed - 0.95f) / (skyDuration - 0.95f));
                _clashUI.SetLetterboxMotion(Mathf.Lerp(74f, 124f, tightenT), Mathf.Lerp(8f, 16f, tightenT), Mathf.Lerp(4.5f, 11f, tightenT), Mathf.Lerp(0.4f, 1.2f, tightenT));
            }

            if (riseT < 1f)
            {
                ghostTimer -= Time.deltaTime;
                if (ghostTimer <= 0f && bodyRenderer != null)
                {
                    ghostTimer = 0.04f;
                    SpriteAfterimageGhost.Spawn(bodyRenderer, new Color(1f, 0.16f, 0.42f, 0.70f), 0.28f, -1);
                }
            }

            // Corrupted crimson energy rain & pressure particles as MyDoom builds dive momentum overhead
            skyRainTimer -= Time.deltaTime;
            if (skyRainTimer <= 0f)
            {
                skyRainTimer = Mathf.Lerp(0.14f, 0.055f, t);
                Vector3 rainPos = new Vector3(arenaMidX + UnityEngine.Random.Range(-6.5f, 6.5f), floorY + UnityEngine.Random.Range(4.5f, 8.2f), 0f);
                JuiceManager.SpawnImpactSparks(rainPos, new Color(1f, 0.18f, 0.36f, 0.92f), 0f);
            }

            if (_playerController != null)
            {
                _playerController.transform.position = Vector3.Lerp(pLiftStart, clashPlayerPos, Mathf.Clamp01(skyElapsed / 0.85f));
                if (playerRb != null) playerRb.linearVelocity = Vector2.zero;
                if (playerAnim != null) playerAnim.SetCutsceneOverride("Idle", 1f);
            }

            if (beaconSr != null && _cutsceneBeaconGo != null)
            {
                float pulse = 0.12f + 0.34f * Mathf.Abs(Mathf.Sin(Time.time * Mathf.Lerp(8f, 26f, t)));
                beaconSr.color = new Color(1f, 0.12f, 0.28f, pulse);
                _cutsceneBeaconGo.transform.localScale = new Vector3(Mathf.Lerp(2.8f, 0.75f, t), 14.0f, 1f);
            }
            skyShakeTimer -= Time.deltaTime;
            if (skyElapsed > 1.35f && skyShakeTimer <= 0f)
            {
                skyShakeTimer = Mathf.Lerp(0.14f, 0.06f, t);
                JuiceManager.Shake(Mathf.Lerp(0.12f, 0.26f, t));
            }
            yield return null;
        }

        if (_cutsceneBeaconGo != null)
        {
            Destroy(_cutsceneBeaconGo);
            _cutsceneBeaconGo = null;
        }
        }
        else
        {
            // Fast Phase 3 checkpoint retry: skip long metamorphosis/scream, snap courier to center & launch straight into Final Clash!
            AudioManager.SetBGMOverdrive(true, 1.25f, 0.55f);
            if (_playerController != null)
            {
                _playerController.transform.position = clashPlayerPos;
                if (playerRb != null) playerRb.linearVelocity = Vector2.zero;
                if (playerAnim != null) playerAnim.SetCutsceneOverride("Idle", 1f);
            }
            if (cam != null) cam.SetCinematicFocus(clashPlayerPos + Vector3.up * 2.1f, 5.2f);
            if (_clashUI != null)
            {
                _clashUI.SetLetterboxMotion(baseHeightPx: 120f, breathAmpPx: 12f, breathFreq: 10f, continuousTiltAmpDeg: 1.0f);
                _clashUI.PulseLetterbox(30f, -2.0f);
                _clashUI.SetSpeedLines(0.55f, new Color(1f, 0.20f, 0.38f, 1f));
            }
            JuiceManager.SpawnDamageNumber(clashPlayerPos + Vector3.up * 1.6f, "PHASE 3 // FINAL CLASH RETRY", new Color(1f, 0.24f, 0.44f, 1f), 1.35f);
            JuiceManager.Shake(0.35f);
            AudioManager.Play("sfx_explosion", 0.65f, 0.72f);

            float quickWait = 0f;
            while (quickWait < 0.75f)
            {
                if (_playerHealth == null || _playerHealth.isDead)
                {
                    CleanupPhase3Cutscene();
                    yield break;
                }
                quickWait += Time.deltaTime;
                if (playerRb != null) playerRb.linearVelocity = Vector2.zero;
                yield return null;
            }
        }

        // === STAGE 4: MULTI-ROUND SKY-DIVE DESCENT & HARDER BUTTON-MASH CLASH GAUNTLET (3 ROUNDS!) ===
        // Switch to MDFP_Anim2 LAST sprite flipped vertically (flipY = true) so the jagged mouth is at the BOTTOM biting straight down!
        _inClashPose = true;
        if (bodyRenderer != null) bodyRenderer.flipY = true;
        if (customSpriteAnimator != null && customSpriteAnimator.HasValidState("FP_Clash"))
            customSpriteAnimator.Play("FP_Clash", forceRestart: true);

        int roundsWon = 0;
        while (roundsWon < totalClashRounds)
        {
            if (_playerHealth == null || _playerHealth.isDead)
            {
                CleanupPhase3Cutscene();
                yield break;
            }

            int currentRound1Based = roundsWon + 1;
            float roundFactor = roundsWon / (float)Mathf.Max(1, totalClashRounds - 1); // 0.0, 0.5, 1.0

            // Plunge straight down jaws-first from the sky onto the courier's raised cyber-blade (faster every round!)
            Vector3 diveStart = new Vector3(arenaMidX, floorY + 14.5f, 0f);
            Vector3 clashMeetPos = new Vector3(arenaMidX, floorY + 2.48f, 0f);
            transform.position = diveStart;
            AudioManager.Play("sfx_dash", 1.0f, 0.55f + roundsWon * 0.10f);
            if (_clashUI != null)
            {
                _clashUI.SetSpeedLines(0.92f, new Color(1f, 0.18f, 0.36f, 1f));
                _clashUI.PulseLetterbox(22f, roundsWon % 2 == 0 ? -1.8f : 1.8f);
            }

            float diveT = 0f;
            float diveDur = Mathf.Lerp(0.36f, 0.25f, roundFactor);
            while (diveT < diveDur)
            {
                diveT += Time.deltaTime;
                float k = Mathf.Clamp01(diveT / diveDur);
                transform.position = Vector3.Lerp(diveStart, clashMeetPos, k * k);
                if (cam != null)
                    cam.SetCinematicFocus(Vector3.Lerp(clashPlayerPos + Vector3.up * 3.0f, clashPlayerPos + Vector3.up * 1.45f, k), Mathf.Lerp(5.3f, 4.05f, k));
                if (bodyRenderer != null)
                    SpriteAfterimageGhost.Spawn(bodyRenderer, new Color(1f, 0.15f, 0.38f, 0.65f), 0.20f, -1);
                yield return null;
            }
            transform.position = clashMeetPos;

            // Impact lock + heavy slam shake + cinematic bar squeeze!
            if (playerAnim != null) playerAnim.SetCutsceneOverride("AttackAir", 1f);
            JuiceManager.Hitstop(0.09f);
            JuiceManager.Shake(0.82f + roundsWon * 0.08f);
            JuiceManager.ZoomPunch(-0.54f);
            JuiceManager.TriggerImpactFlash(new Color(1f, 0.96f, 0.88f, 0.40f), 0.12f);
            JuiceManager.SpawnHitRing(clashPlayerPos + Vector3.up * 0.95f, Color.white, 0.45f, 5.2f, 0.34f);
            JuiceManager.SpawnHitRing(clashPlayerPos + Vector3.up * 0.95f, new Color(0.28f, 0.98f, 1f, 1f), 0.30f, 3.8f, 0.26f);
            JuiceManager.SpawnHitSlashCross(clashPlayerPos + Vector3.up * 0.95f, 0f, new Color(0.35f, 0.98f, 1f, 1f), 1.90f);
            AudioManager.PlayParry();
            AudioManager.Play("sfx_explosion", 0.70f, 0.82f + roundsWon * 0.08f);

            if (_clashUI == null) _clashUI = BossFinalClashUI.Create(showGaugeImmediately: true, totalRounds: totalClashRounds);
            _clashUI.SetClashGaugeVisible(true);
            _clashUI.SetRound(currentRound1Based, totalClashRounds, roundsWon);
            _clashUI.SetHeadline(
                currentRound1Based >= totalClashRounds
                    ? "[ FINAL CLASH!! MASH FAST TO SHATTER MYDOOM! ]"
                    : "[ MASH ATTACK / CLICK / SPACE TO OVERPOWER! ]",
                Color.white);
            _clashUI.SetLetterboxMotion(baseHeightPx: 128f + roundsWon * 6f, breathAmpPx: 12f + roundsWon * 4f, breathFreq: 10f + roundsWon * 3f, continuousTiltAmpDeg: 0.9f + roundsWon * 0.35f);
            _clashUI.PulseLetterbox(36f, roundsWon % 2 == 0 ? 2.6f : -2.6f);
            _clashUI.SetSpeedLines(0.86f + roundsWon * 0.06f, new Color(1f, 0.20f, 0.38f, 1f));

            // Spawn blazing energy clash core between boss's downward mouth and courier's raised cyber-blade
            if (_cutsceneClashCoreGo != null) Destroy(_cutsceneClashCoreGo);
            _cutsceneClashCoreGo = new GameObject("FinalClashEnergyCore");
            _cutsceneClashCoreGo.transform.position = clashPlayerPos + Vector3.up * 1.02f;
            var coreRingSr = _cutsceneClashCoreGo.AddComponent<SpriteRenderer>();
            coreRingSr.sprite = GetRingSprite();
            coreRingSr.color = new Color(0.30f, 0.98f, 1f, 0.90f);
            coreRingSr.sortingOrder = 26;

            var coreInnerGo = new GameObject("InnerFlare");
            coreInnerGo.transform.SetParent(_cutsceneClashCoreGo.transform, false);
            coreInnerGo.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            var coreInnerSr = coreInnerGo.AddComponent<SpriteRenderer>();
            coreInnerSr.sprite = GetRingSprite();
            coreInnerSr.color = Color.white;
            coreInnerSr.sortingOrder = 27;

            // Harder escalating clash tuning across all 3 rounds + boss surge jolts in Rounds 2 & 3!
            float progress = Mathf.Lerp(0.30f, 0.24f, roundFactor);
            float basePressure = Mathf.Lerp(0.232f, 0.308f, roundFactor);
            float mashGain = Mathf.Lerp(0.062f, 0.055f, roundFactor);
            float clashTime = 0f;
            float clashSparkTimer = 0f;
            float clashRumbleTimer = 0f;
            float bossSurgeTimer = roundsWon >= 1 ? 1.55f : 99f;
            float coreMashPulse = 0f;
            int mashCount = 0;

            while (progress > 0f && progress < 1f)
            {
                if (_playerHealth == null || _playerHealth.isDead)
                {
                    CleanupPhase3Cutscene();
                    yield break;
                }

                float dt = Time.unscaledDeltaTime;
                clashTime += dt;

                // Boss presses down aggressively with escalating tension each second & each round!
                float bossPressure = basePressure + Mathf.Min(0.10f, clashTime * (0.013f + roundsWon * 0.0025f));
                progress -= bossPressure * dt;

                // Periodic furious downward boss surge in Rounds 2 & 3 to test mash stamina!
                if (roundsWon >= 1)
                {
                    bossSurgeTimer -= dt;
                    if (bossSurgeTimer <= 0f)
                    {
                        bossSurgeTimer = Mathf.Lerp(1.65f, 1.35f, roundFactor);
                        progress -= 0.042f + roundsWon * 0.008f;
                        _squashScale = new Vector2(0.86f, 1.22f);
                        JuiceManager.Shake(0.36f);
                        if (_clashUI != null)
                            _clashUI.PulseLetterbox(22f, roundsWon % 2 == 0 ? -2.1f : 2.1f);
                        JuiceManager.SpawnHitRing(clashPlayerPos + Vector3.up * 1.05f, new Color(1f, 0.16f, 0.34f, 0.92f), 0.35f, 3.2f, 0.22f);
                        AudioManager.Play("sfx_hurt", 0.55f, 0.65f);
                    }
                }

                // Detect ANY attack / jump / mouse click / action button mash!
                var inp = InputManager.Instance;
                bool mashed = Input.GetMouseButtonDown(0)
                    || Input.GetKeyDown(KeyCode.Space)
                    || Input.GetKeyDown(KeyCode.J)
                    || Input.GetKeyDown(KeyCode.Z)
                    || Input.GetKeyDown(KeyCode.X)
                    || Input.GetKeyDown(KeyCode.K)
                    || Input.GetKeyDown(KeyCode.Return);
                if (inp != null)
                {
                    if (inp.attackPressed) { inp.ConsumeAttack(); mashed = true; }
                    if (inp.jumpPressed) { inp.ConsumeJump(); mashed = true; }
                }

                if (mashed)
                {
                    mashCount++;
                    progress += mashGain;
                    coreMashPulse = 1f;
                    _squashScale = new Vector2(1.18f, 0.84f);
                    HitFlashHelper.TriggerWhiteFlash(this, bodyRenderer, 0.05f);
                    JuiceManager.Shake(0.22f + roundsWon * 0.03f);
                    JuiceManager.ZoomPunch(-0.13f);
                    if (_clashUI != null)
                        _clashUI.PulseLetterbox(15f, mashCount % 2 == 0 ? 1.45f : -1.45f);
                    Vector3 sparkPoint = clashPlayerPos + Vector3.up * 1.02f;
                    JuiceManager.SpawnHitSlashCross(sparkPoint, UnityEngine.Random.Range(-45f, 45f), new Color(0.35f, 0.98f, 1f, 1f), 1.25f);
                    JuiceManager.SpawnImpactSparks(sparkPoint, new Color(0.45f, 0.98f, 1f, 1f), 0f);
                    AudioManager.PlayHitImpactCombo(mashCount % 3, false);
                }

                progress = Mathf.Clamp01(progress);
                coreMashPulse = Mathf.MoveTowards(coreMashPulse, 0f, 6.5f * dt);

                // Boss physically pushed HIGHER as courier overpowers, pressed LOWER as boss dominates!
                float targetBossY = Mathf.Lerp(floorY + 1.55f, floorY + 3.85f, progress);
                float jitterX = UnityEngine.Random.Range(-0.11f, 0.11f);
                transform.position = new Vector3(arenaMidX + jitterX, targetBossY, 0f);
                if (_playerController != null)
                {
                    _playerController.transform.position = clashPlayerPos + new Vector3(UnityEngine.Random.Range(-0.05f, 0.05f), 0f, 0f);
                    if (playerRb != null) playerRb.linearVelocity = Vector2.zero;
                }

                // Animate blazing clash core between blade & jaws, shifting Crimson -> Cyan as player gains ground!
                if (_cutsceneClashCoreGo != null)
                {
                    float coreY = Mathf.Lerp(clashPlayerPos.y + 0.72f, clashPlayerPos.y + 1.38f, progress);
                    _cutsceneClashCoreGo.transform.position = new Vector3(arenaMidX + UnityEngine.Random.Range(-0.05f, 0.05f), coreY, 0f);
                    float coreScale = 0.85f + 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 26f)) + 0.45f * coreMashPulse;
                    _cutsceneClashCoreGo.transform.localScale = new Vector3(coreScale, coreScale, 1f);
                    if (coreRingSr != null)
                        coreRingSr.color = Color.Lerp(new Color(1f, 0.18f, 0.36f, 0.92f), new Color(0.24f, 0.98f, 1f, 0.96f), progress);
                }

                // Camera dynamically tightens & cinematic bars squeeze inward at peak clash tension!
                float climaxIntensity = Mathf.Abs(progress - 0.5f) * 2f;
                if (cam != null)
                {
                    float dynOrtho = Mathf.Lerp(4.10f, 3.48f, climaxIntensity);
                    cam.SetCinematicFocus(clashPlayerPos + Vector3.up * Mathf.Lerp(1.25f, 1.65f, progress), dynOrtho);
                }
                if (_clashUI != null)
                {
                    float barBase = Mathf.Lerp(122f, 152f, climaxIntensity) + roundsWon * 5f;
                    _clashUI.SetLetterboxMotion(barBase, 12f + climaxIntensity * 8f, 11f + roundsWon * 3f, 0.85f + climaxIntensity * 0.85f);
                }

                // Continuous live camera tremor throughout the blade-vs-fangs struggle!
                clashRumbleTimer -= dt;
                if (clashRumbleTimer <= 0f)
                {
                    clashRumbleTimer = 0.065f;
                    float tensionShake = Mathf.Lerp(0.14f, 0.28f, climaxIntensity) + roundsWon * 0.035f;
                    JuiceManager.Shake(tensionShake);
                }

                clashSparkTimer -= dt;
                if (clashSparkTimer <= 0f)
                {
                    clashSparkTimer = 0.070f;
                    Vector3 sparkPoint = clashPlayerPos + Vector3.up * 1.02f;
                    JuiceManager.SpawnImpactSparks(sparkPoint, new Color(1f, 0.25f, 0.42f, 1f), 0f);
                    JuiceManager.SpawnImpactSparks(sparkPoint, new Color(0.25f, 0.98f, 1f, 1f), 0f);
                }

                if (_clashUI != null) _clashUI.SetProgress(progress, mashed);

                // Mirror multi-round clash progress smoothly onto boss HP bar across all 3 rounds!
                float totalRemainingFrac = ((totalClashRounds - roundsWon) - progress) / totalClashRounds;
                _hitPoints = Mathf.Max(1, Mathf.CeilToInt(Mathf.Clamp01(totalRemainingFrac) * maxHitPoints));

                yield return null;
            }

            if (_cutsceneClashCoreGo != null)
            {
                Destroy(_cutsceneClashCoreGo);
                _cutsceneClashCoreGo = null;
            }

            if (progress >= 1f)
            {
                roundsWon++;
                if (_clashUI != null)
                {
                    _clashUI.SetProgress(1f, true);
                    _clashUI.SetRound(Mathf.Min(roundsWon + 1, totalClashRounds), totalClashRounds, roundsWon);
                }

                // Intermediate round won (Round 1 or Round 2): violently repel MyDoom skyward for an even fiercer re-dive!
                if (roundsWon < totalClashRounds)
                {
                    if (_clashUI != null)
                    {
                        _clashUI.SetHeadline($"CLASH {roundsWon} BROKEN!! MYDOOM REBOUNDS!", new Color(0.28f, 1f, 0.94f, 1f));
                        _clashUI.PulseLetterbox(40f, roundsWon % 2 == 0 ? 3.0f : -3.0f);
                        _clashUI.SetLetterboxMotion(84f, 10f, 7f, 0.6f);
                    }

                    JuiceManager.SlowMo(0.22f, 0.22f);
                    JuiceManager.Shake(0.84f);
                    JuiceManager.ZoomPunch(-0.56f);
                    JuiceManager.TriggerImpactFlash(new Color(0.32f, 1f, 0.96f, 0.42f), 0.14f);
                    JuiceManager.SpawnHitRing(HitTransform.position, new Color(0.25f, 1f, 0.95f, 1f), 0.45f, 5.4f, 0.34f);
                    JuiceManager.SpawnHitSlashCross(HitTransform.position, roundsWon % 2 == 0 ? -38f : 38f, new Color(0.32f, 1f, 0.96f, 1f), 2.0f);
                    JuiceManager.SpawnDirectionalDebris(HitTransform.position, 1f, new Color(1f, 0.2f, 0.42f, 1f), 7);
                    JuiceManager.SpawnDirectionalDebris(HitTransform.position, -1f, new Color(0.25f, 0.98f, 1f, 1f), 7);
                    AudioManager.PlayParry();
                    AudioManager.Play("sfx_explosion", 0.85f, 0.88f + roundsWon * 0.12f);

                    // Launch boss violently skyward with cyan/crimson afterimages before rebounding back down!
                    Vector3 repelStart = transform.position;
                    Vector3 repelPeak = new Vector3(arenaMidX, floorY + 15.0f, 0f);
                    float repelT = 0f;
                    const float repelDur = 0.38f;
                    float repelGhostTimer = 0f;
                    while (repelT < repelDur)
                    {
                        repelT += Time.unscaledDeltaTime;
                        float rk = Mathf.Clamp01(repelT / repelDur);
                        float easeOut = 1f - (1f - rk) * (1f - rk);
                        transform.position = Vector3.Lerp(repelStart, repelPeak, easeOut);
                        if (cam != null)
                            cam.SetCinematicFocus(clashPlayerPos + Vector3.up * Mathf.Lerp(1.6f, 3.2f, easeOut), Mathf.Lerp(3.7f, 5.4f, easeOut));
                        repelGhostTimer -= Time.unscaledDeltaTime;
                        if (repelGhostTimer <= 0f && bodyRenderer != null)
                        {
                            repelGhostTimer = 0.04f;
                            SpriteAfterimageGhost.Spawn(bodyRenderer, new Color(0.25f, 0.98f, 1f, 0.65f), 0.20f, -1);
                        }
                        yield return null;
                    }

                    // Brief tense pause in the sky before the next faster dive!
                    if (_clashUI != null)
                    {
                        _clashUI.SetClashGaugeVisible(false);
                        _clashUI.SetLetterboxMotion(126f, 16f, 14f, 1.3f);
                    }
                    float hoverWait = 0f;
                    while (hoverWait < 0.34f)
                    {
                        hoverWait += Time.unscaledDeltaTime;
                        if (UnityEngine.Random.value < 0.35f) JuiceManager.Shake(0.20f);
                        yield return null;
                    }
                }
            }
            else
            {
                // Player overpowered by boss: heavy knockback blow, then retry this round if courier survived!
                if (_clashUI != null)
                {
                    _clashUI.SetHeadline("OVERWHELMED!! BRACE FOR IMPACT!", new Color(1f, 0.22f, 0.28f, 1f));
                    _clashUI.PulseLetterbox(42f, -3.2f);
                }
                JuiceManager.Shake(0.78f);
                JuiceManager.TriggerDamageGlitch(0.22f);
                if (_playerHealth != null)
                    _playerHealth.TakeDamage(42f, PlayerHealth.DamageType.TTLDamage);
                if (_playerHealth == null || _playerHealth.isDead)
                {
                    CleanupPhase3Cutscene();
                    yield break;
                }
                yield return new WaitForSeconds(0.85f);
                if (_clashUI != null) _clashUI.SetHeadline("[ MASH ATTACK / CLICK / SPACE TO OVERPOWER! ]", Color.white);
            }
        }

        // === STAGE 5: BIG CATACLYSMIC SUPERNOVA EXPLOSION CUTSCENE ===
        _hitPoints = 0;
        if (_clashUI != null)
        {
            _clashUI.SetProgress(1f, true);
            _clashUI.SetRound(totalClashRounds, totalClashRounds, totalClashRounds);
            _clashUI.SetHeadline("SYSTEM PURGED // OVERWRITE SHATTERED!", new Color(0.25f, 1f, 0.92f, 1f));
            _clashUI.SetLetterboxMotion(baseHeightPx: 146f, breathAmpPx: 10f, breathFreq: 16f, continuousTiltAmpDeg: 1.5f);
            _clashUI.PulseLetterbox(44f, 3.2f);
            _clashUI.SetSpeedLines(1.0f, new Color(0.22f, 0.98f, 1f, 1f));
        }

        // BEAT 1: 3 Chained Slow-Mo Shatter Slashes across MyDoom!
        Vector3 nukeOrigin = new Vector3(arenaMidX, floorY + 3.2f, 0f);
        if (cam != null) cam.SetCinematicFocus(nukeOrigin, 3.45f);
        JuiceManager.SlowMo(0.15f, 0.52f);
        JuiceManager.ZoomPunch(-0.75f);

        float[] strikeAngles = { -36f, 42f, 4f };
        Vector3[] strikeOffsets = { new Vector3(-0.38f, -0.22f, 0f), new Vector3(0.38f, 0.25f, 0f), Vector3.zero };
        for (int s = 0; s < 3; s++)
        {
            Vector3 strikePos = transform.position + strikeOffsets[s];
            HitFlashHelper.TriggerWhiteFlash(this, bodyRenderer, 0.09f);
            JuiceManager.Shake(0.75f + s * 0.14f);
            if (_clashUI != null)
                _clashUI.PulseLetterbox(32f, s % 2 == 0 ? -2.8f : 2.8f);
            JuiceManager.TriggerImpactFlash(s == 2 ? new Color(0.75f, 1f, 1f, 0.58f) : new Color(0.30f, 1f, 0.96f, 0.36f), s == 2 ? 0.20f : 0.10f);
            JuiceManager.SpawnHitSlashCross(strikePos, strikeAngles[s], new Color(0.32f, 1f, 0.96f, 1f), 2.1f + s * 0.4f);
            JuiceManager.SpawnHitRing(strikePos, s == 2 ? Color.white : new Color(0.25f, 1f, 0.95f, 1f), 0.45f, 4.8f + s * 1.2f, 0.36f);
            JuiceManager.SpawnDirectionalDebris(strikePos, s % 2 == 0 ? 1f : -1f, s == 2 ? new Color(0.25f, 0.98f, 1f, 1f) : new Color(1f, 0.2f, 0.42f, 1f), 10);
            AudioManager.PlayParry();
            AudioManager.Play("sfx_explosion", 0.85f + s * 0.1f, 0.72f + s * 0.16f);

            float wait = 0f;
            while (wait < 0.13f)
            {
                wait += Time.unscaledDeltaTime;
                transform.position = Vector3.Lerp(transform.position, nukeOrigin, 10f * Time.unscaledDeltaTime)
                    + new Vector3(UnityEngine.Random.Range(-0.10f, 0.10f), UnityEngine.Random.Range(-0.06f, 0.06f), 0f);
                yield return null;
            }
        }

        // Hide clash gauge so the entire viewport is pure unobstructed explosion cinema!
        if (_clashUI != null)
        {
            _clashUI.SetClashGaugeVisible(false);
            _clashUI.SetLetterboxMotion(baseHeightPx: 158f, breathAmpPx: 8f, breathFreq: 20f, continuousTiltAmpDeg: 1.8f);
            _clashUI.SetSpeedLines(0.95f, Color.white);
        }

        // BEAT 2: Critical Core Meltdown — 6 destabilization light fissures + swelling & imploding Singularity Orb!
        transform.position = nukeOrigin;
        var fissureRays = new List<Transform>();
        var fissureSrs = new List<SpriteRenderer>();
        for (int i = 0; i < 6; i++)
        {
            var rayGo = new GameObject($"MeltdownFissure_{i}");
            _cutsceneTempObjects.Add(rayGo);
            rayGo.transform.position = nukeOrigin;
            rayGo.transform.rotation = Quaternion.Euler(0f, 0f, i * 30f + UnityEngine.Random.Range(-8f, 8f));
            rayGo.transform.localScale = new Vector3(0.06f, 0.4f, 1f);
            var rsr = rayGo.AddComponent<SpriteRenderer>();
            rsr.sprite = GetPixelSprite();
            rsr.color = i % 2 == 0 ? new Color(0.42f, 1f, 1f, 0.92f) : new Color(1f, 0.96f, 0.72f, 0.92f);
            rsr.sortingOrder = 29;
            fissureRays.Add(rayGo.transform);
            fissureSrs.Add(rsr);
        }

        var coreOrbGo = new GameObject("SupernovaSingularityCore");
        _cutsceneTempObjects.Add(coreOrbGo);
        coreOrbGo.transform.position = nukeOrigin;
        coreOrbGo.transform.localScale = Vector3.one * 0.25f;
        var coreOrbSr = coreOrbGo.AddComponent<SpriteRenderer>();
        coreOrbSr.sprite = GetExplosionDiscSprite();
        coreOrbSr.color = Color.white;
        coreOrbSr.sortingOrder = 30;

        AudioManager.Play("sfx_powerup", 1.0f, 1.35f);
        float meltdownT = 0f;
        const float meltdownDur = 0.86f;
        float popTimer = 0f;
        while (meltdownT < meltdownDur)
        {
            meltdownT += Time.unscaledDeltaTime;
            float mk = Mathf.Clamp01(meltdownT / meltdownDur);

            // Boss shivers uncontrollably & flashes incandescent white as energy builds
            float shakeMag = Mathf.Lerp(0.08f, 0.26f, mk);
            transform.position = nukeOrigin + new Vector3(UnityEngine.Random.Range(-shakeMag, shakeMag), UnityEngine.Random.Range(-shakeMag, shakeMag), 0f);
            if (bodyRenderer != null)
                bodyRenderer.color = (Mathf.FloorToInt(meltdownT * 28f) % 2 == 0) ? Color.white : new Color(0.35f, 1f, 1f, 1f);

            // Pull camera slightly wider to frame the full supernova!
            if (cam != null)
                cam.SetCinematicFocus(nukeOrigin, Mathf.Lerp(3.55f, 4.75f, mk));

            // Fissure rays shoot rapidly outward across the whole arena!
            for (int i = 0; i < fissureRays.Count; i++)
            {
                if (fissureRays[i] == null) continue;
                float rayLen = Mathf.Lerp(0.5f, 22f, mk * mk);
                float rayW = Mathf.Lerp(0.05f, 0.42f, mk);
                fissureRays[i].localScale = new Vector3(rayW, rayLen, 1f);
                fissureRays[i].Rotate(0f, 0f, (i % 2 == 0 ? 1f : -1f) * 35f * Time.unscaledDeltaTime);
            }

            // Singularity core swells wildly then IMPLODES right before zero-hour!
            if (coreOrbGo != null)
            {
                float orbScale = mk < 0.80f
                    ? Mathf.Lerp(0.25f, 3.8f, mk / 0.80f)
                    : Mathf.Lerp(3.8f, 0.18f, (mk - 0.80f) / 0.20f);
                coreOrbGo.transform.localScale = Vector3.one * orbScale;
            }

            popTimer -= Time.unscaledDeltaTime;
            if (popTimer <= 0f)
            {
                popTimer = Mathf.Lerp(0.14f, 0.06f, mk);
                Vector3 popPos = nukeOrigin + (Vector3)(UnityEngine.Random.insideUnitCircle * 1.4f);
                JuiceManager.Shake(Mathf.Lerp(0.24f, 0.56f, mk));
                JuiceManager.SpawnHitRing(popPos, mk > 0.5f ? Color.white : new Color(1f, 0.28f, 0.45f, 1f), 0.2f, 2.2f, 0.18f);
                JuiceManager.SpawnImpactSparks(popPos, new Color(0.45f, 1f, 1f, 1f), 0f);
                AudioManager.Play("sfx_explosion", 0.55f, Mathf.Lerp(0.75f, 1.45f, mk));
            }
            yield return null;
        }

        // Tiny dead-still 0.08s silence pinch right before the cataclysmic detonation!
        float pinchWait = 0f;
        while (pinchWait < 0.08f)
        {
            pinchWait += Time.unscaledDeltaTime;
            yield return null;
        }

        // BEAT 3: CATACLYSMIC SUPERNOVA DETONATION!
        if (bodyRenderer != null) bodyRenderer.enabled = false;
        for (int i = 0; i < fissureRays.Count; i++)
        {
            if (fissureRays[i] != null) Destroy(fissureRays[i].gameObject);
        }
        if (coreOrbGo != null) Destroy(coreOrbGo);

        if (cam != null) cam.SetCinematicFocus(new Vector3(arenaMidX, floorY + 2.8f, 0f), 6.85f);
        if (_clashUI != null)
        {
            // Letterbox blasts recoil-open from the shockwave!
            _clashUI.PulseLetterbox(-68f, 3.8f);
            _clashUI.SetLetterboxMotion(baseHeightPx: 92f, breathAmpPx: 14f, breathFreq: 14f, continuousTiltAmpDeg: 1.4f);
            _clashUI.SetSpeedLines(1.0f, new Color(1f, 0.94f, 0.65f, 1f));
        }

        JuiceManager.Shake(1.40f);
        JuiceManager.ZoomPunch(-1.05f);
        JuiceManager.TriggerImpactFlash(new Color(1f, 0.98f, 0.92f, 0.90f), 0.36f);
        AudioManager.Play("sfx_explosion", 1.0f, 0.48f);
        AudioManager.Play("sfx_explosion", 1.0f, 0.76f);
        AudioManager.PlayParry();

        // 3 colossal staggered concentric shockwaves + massive debris eruption!
        JuiceManager.SpawnHitRing(nukeOrigin, Color.white, 0.8f, 16.5f, 0.68f);
        JuiceManager.SpawnHitRing(nukeOrigin, new Color(0.28f, 0.98f, 1f, 1f), 0.6f, 13.0f, 0.56f);
        JuiceManager.SpawnHitRing(nukeOrigin, new Color(1f, 0.42f, 0.22f, 1f), 0.5f, 10.5f, 0.48f);
        JuiceManager.SpawnDirectionalDebris(nukeOrigin, 1f, new Color(1f, 0.48f, 0.18f, 1f), 16);
        JuiceManager.SpawnDirectionalDebris(nukeOrigin, -1f, new Color(0.25f, 0.98f, 1f, 1f), 16);
        JuiceManager.SpawnDirectionalDebris(nukeOrigin, 1f, new Color(1f, 0.18f, 0.42f, 1f), 14);

        // Multi-Layer Giant Animated Fireball / Plasma / Crimson Supernova Dome!
        var outerDomeGo = new GameObject("SupernovaOuterDome");
        _cutsceneTempObjects.Add(outerDomeGo);
        outerDomeGo.transform.position = nukeOrigin;
        var outerDomeSr = outerDomeGo.AddComponent<SpriteRenderer>();
        outerDomeSr.sprite = GetExplosionDiscSprite();
        outerDomeSr.color = new Color(1f, 0.24f, 0.28f, 0.90f);
        outerDomeSr.sortingOrder = 28;

        var midDomeGo = new GameObject("SupernovaMidDome");
        _cutsceneTempObjects.Add(midDomeGo);
        midDomeGo.transform.position = nukeOrigin;
        var midDomeSr = midDomeGo.AddComponent<SpriteRenderer>();
        midDomeSr.sprite = GetExplosionDiscSprite();
        midDomeSr.color = new Color(1f, 0.82f, 0.25f, 0.94f);
        midDomeSr.sortingOrder = 29;

        var innerDomeGo = new GameObject("SupernovaInnerCore");
        _cutsceneTempObjects.Add(innerDomeGo);
        innerDomeGo.transform.position = nukeOrigin;
        var innerDomeSr = innerDomeGo.AddComponent<SpriteRenderer>();
        innerDomeSr.sprite = GetExplosionDiscSprite();
        innerDomeSr.color = Color.white;
        innerDomeSr.sortingOrder = 30;

        // 8 giant spinning blast rays radiating across the viewport!
        var blastRays = new List<Transform>();
        var blastRaySrs = new List<SpriteRenderer>();
        for (int i = 0; i < 8; i++)
        {
            var brGo = new GameObject($"SupernovaBlastRay_{i}");
            _cutsceneTempObjects.Add(brGo);
            brGo.transform.position = nukeOrigin;
            brGo.transform.rotation = Quaternion.Euler(0f, 0f, i * 22.5f);
            var brSr = brGo.AddComponent<SpriteRenderer>();
            brSr.sprite = GetPixelSprite();
            brSr.color = i % 2 == 0 ? new Color(1f, 0.96f, 0.80f, 0.88f) : new Color(0.32f, 1f, 1f, 0.82f);
            brSr.sortingOrder = 29;
            blastRays.Add(brGo.transform);
            blastRaySrs.Add(brSr);
        }

        float nukeElapsed = 0f;
        const float nukeDuration = 1.38f;
        float secondaryBlastTimer = 0.14f;
        int secondaryBlastCount = 0;
        while (nukeElapsed < nukeDuration)
        {
            nukeElapsed += Time.unscaledDeltaTime;
            float nk = Mathf.Clamp01(nukeElapsed / nukeDuration);
            float easeOut = 1f - Mathf.Pow(1f - nk, 3f);

            // Expand domes massively then smoothly evaporate into bright cyan/amber glow!
            float fade = nk < 0.35f ? 1f : Mathf.Clamp01(1f - (nk - 0.35f) / 0.65f);
            if (outerDomeGo != null)
            {
                outerDomeGo.transform.localScale = Vector3.one * Mathf.Lerp(1.5f, 19.5f, easeOut);
                outerDomeSr.color = new Color(1f, Mathf.Lerp(0.24f, 0.12f, nk), 0.28f, fade * 0.85f);
            }
            if (midDomeGo != null)
            {
                midDomeGo.transform.localScale = Vector3.one * Mathf.Lerp(1.2f, 14.5f, easeOut);
                midDomeSr.color = Color.Lerp(new Color(1f, 0.86f, 0.32f, fade * 0.95f), new Color(0.28f, 0.98f, 1f, fade * 0.92f), nk);
            }
            if (innerDomeGo != null)
            {
                innerDomeGo.transform.localScale = Vector3.one * Mathf.Lerp(0.9f, 10.0f, easeOut);
                innerDomeSr.color = new Color(1f, 1f, 1f, Mathf.Pow(fade, 1.35f));
            }

            for (int i = 0; i < blastRays.Count; i++)
            {
                if (blastRays[i] == null) continue;
                float rLen = Mathf.Lerp(4f, 28f, easeOut);
                float rWid = Mathf.Lerp(1.35f, 0.04f, nk);
                blastRays[i].localScale = new Vector3(rWid, rLen, 1f);
                blastRays[i].Rotate(0f, 0f, 28f * Time.unscaledDeltaTime);
                Color rc = blastRaySrs[i].color;
                rc.a = fade * 0.82f;
                blastRaySrs[i].color = rc;
            }

            // 6 staggered chain-reaction secondary fireball bursts erupting across the blast zone!
            secondaryBlastTimer -= Time.unscaledDeltaTime;
            if (secondaryBlastTimer <= 0f && secondaryBlastCount < 6)
            {
                secondaryBlastTimer = 0.14f;
                secondaryBlastCount++;
                Vector3 secPos = nukeOrigin + new Vector3(UnityEngine.Random.Range(-4.2f, 4.2f), UnityEngine.Random.Range(-1.8f, 3.2f), 0f);
                Color secCol = secondaryBlastCount % 2 == 0
                    ? new Color(0.28f, 0.98f, 1f, 1f)
                    : new Color(1f, 0.52f, 0.18f, 1f);
                JuiceManager.Shake(Mathf.Lerp(0.75f, 0.28f, secondaryBlastCount / 6f));
                JuiceManager.SpawnHitRing(secPos, secCol, 0.45f, UnityEngine.Random.Range(4.8f, 7.8f), 0.42f);
                JuiceManager.SpawnHitSlashCross(secPos, UnityEngine.Random.Range(-50f, 50f), Color.white, 1.65f);
                JuiceManager.SpawnDirectionalDebris(secPos, secondaryBlastCount % 2 == 0 ? 1f : -1f, secCol, 6);
                AudioManager.Play("sfx_explosion", Mathf.Lerp(0.92f, 0.55f, secondaryBlastCount / 6f), UnityEngine.Random.Range(0.55f, 0.95f));
                if (_clashUI != null)
                    _clashUI.PulseLetterbox(18f, secondaryBlastCount % 2 == 0 ? 1.8f : -1.8f);
            }
            yield return null;
        }

        // BEAT 4: Heroic Aftermath Hold — letterbox sweeps open & camera frames the victorious courier!
        if (cam != null) cam.SetCinematicFocus(clashPlayerPos + Vector3.up * 1.15f, 4.75f);
        if (playerAnim != null) playerAnim.SetCutsceneOverride("Idle", 1f);
        if (_clashUI != null)
        {
            _clashUI.SetLetterboxMotion(0f, 0f, 2f, 0f);
            _clashUI.SetSpeedLines(0f);
        }

        float aftermathT = 0f;
        float emberFloatTimer = 0f;
        while (aftermathT < 0.65f)
        {
            aftermathT += Time.unscaledDeltaTime;
            emberFloatTimer -= Time.unscaledDeltaTime;
            if (emberFloatTimer <= 0f)
            {
                emberFloatTimer = 0.09f;
                Vector3 driftPos = new Vector3(arenaMidX + UnityEngine.Random.Range(-5.5f, 5.5f), floorY + UnityEngine.Random.Range(0.5f, 4.5f), 0f);
                JuiceManager.SpawnRisingEmber(driftPos, UnityEngine.Random.value < 0.5f ? new Color(0.28f, 0.98f, 1f, 0.9f) : new Color(1f, 0.55f, 0.22f, 0.9f));
            }
            yield return null;
        }

        CleanupPhase3Cutscene();
        StartCoroutine(DefeatRoutine());
    }

    private void ApplyPhaseVisuals(int phase)
    {
        if (phase == 1)
        {
            _phaseTint = new Color(0.15f, 0.92f, 1f, 1f);
            _baseArmorTint = Color.white;
        }
        else if (phase == 2)
        {
            _phaseTint = new Color(1f, 0.65f, 0.12f, 1f);
            _baseArmorTint = new Color(1f, 0.88f, 0.72f, 1f);
        }
        else
        {
            _phaseTint = new Color(1f, 0.18f, 0.48f, 1f);
            _baseArmorTint = new Color(1f, 0.68f, 0.78f, 1f);
        }

        if (_auraRenderer != null)
        {
            _auraRenderer.color = new Color(_phaseTint.r, _phaseTint.g, _phaseTint.b, 0.6f);
        }
        SetAnimInt("Phase", phase);
    }

    private IEnumerator DefeatRoutine()
    {
        _state = BossState.Dead;
        _rb.linearVelocity = Vector2.zero;
        _rb.simulated = false;
        if (_solidCollider != null) _solidCollider.enabled = false;
        if (_hurtboxCollider != null) _hurtboxCollider.enabled = false;
        SetTelegraph(false, Vector2.zero, Vector2.one, Color.clear);
        if (_slashArcRenderer != null) _slashArcRenderer.enabled = false;
        if (_warningBadge != null) _warningBadge.gameObject.SetActive(false);

        TriggerAnim("Die");
        BossTracker.Unregister(this);
        BossHealthPack.ClearAll();
        GameManager.Instance?.ClearBossPhaseCheckpoint();

        if (rewardBits > 0)
        {
            var gm = GameManager.Ensure();
            if (gm != null)
            {
                string key = string.IsNullOrEmpty(rewardLedgerId) ? $"boss:{bossName}:kill" : rewardLedgerId;
                gm.ledger.Collect(key, rewardBits);
                gm.dataBitsCollectedThisRun = gm.ledger.Bits;
            }
        }
        if (!string.IsNullOrEmpty(unlockAchievementId))
        {
            AchievementManager.Unlock(unlockAchievementId);
        }

        JuiceManager.Hitstop(0.14f);
        JuiceManager.SlowMo(0.25f, 0.40f);
        JuiceManager.ZoomPunch(-0.42f);
        JuiceManager.Shake(0.75f);
        JuiceManager.TriggerImpactFlash(new Color(1f, 0.18f, 0.38f, 0.42f), 0.16f);
        JuiceManager.SpawnHitRing(HitTransform.position, _phaseTint, 0.45f, 5.2f, 0.36f);
        JuiceManager.SpawnHitRing(HitTransform.position, Color.white, 0.25f, 3.4f, 0.24f);
        JuiceManager.SpawnDataDissolve(HitTransform.position, 28, _phaseTint);
        JuiceManager.SpawnDamageNumber(HitTransform.position + Vector3.up * 1.15f, "SYSTEM PURGED!", _phaseTint, 1.45f);
        AudioManager.PlayEnemyDissolve();
        AudioManager.Play("sfx_explosion", 0.82f, 0.78f);

        _onDefeatedCallback?.Invoke();

        float elapsed = 0f;
        const float duration = 0.65f;
        float baseScale = Mathf.Max(0.5f, visualScale);
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            if (bodyRenderer != null)
            {
                Color c = _phaseTint;
                c.a = Mathf.Lerp(1f, 0f, t);
                bodyRenderer.color = c;
            }
            if (visualRoot != null)
            {
                float s = Mathf.Lerp(baseScale, baseScale * 0.55f, t);
                visualRoot.localScale = new Vector3(_facing * s, s, 1f);
            }
            yield return null;
        }

        Destroy(gameObject);
    }

    private void FacePlayer()
    {
        if (_playerHealth == null) return;
        float dx = _playerHealth.transform.position.x - transform.position.x;
        if (Mathf.Abs(dx) > 0.15f)
        {
            _facing = dx >= 0f ? 1 : -1;
        }
    }

    private void ClampInsideArena()
    {
        if (!_hasArenaBounds) return;
        float minX = _arenaMinX + 0.95f;
        float maxX = _arenaMaxX - 0.95f;
        if (minX > maxX) return;

        Vector3 pos = transform.position;
        if (pos.x < minX)
        {
            pos.x = minX;
            transform.position = pos;
            if (_rb != null && _rb.linearVelocity.x < 0f)
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
        }
        else if (pos.x > maxX)
        {
            pos.x = maxX;
            transform.position = pos;
            if (_rb != null && _rb.linearVelocity.x > 0f)
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
        }

        // Floor safety clamp so physics tunneling never pushes boss under floor
        if (pos.y < _arenaFloorY - 0.15f)
        {
            pos.y = _arenaFloorY;
            transform.position = pos;
            if (_rb != null && _rb.linearVelocity.y < 0f)
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, 0f);
        }
    }

    private void SetTelegraph(bool active, Vector2 localPos, Vector2 size, Color color)
    {
        if (_telegraphRenderer == null) return;
        _telegraphRenderer.gameObject.SetActive(active);
        if (!active) return;
        _telegraphRenderer.transform.localPosition = localPos;
        // GetJaggedHazardSprite() has world aspect 1.0 x 0.25 -> scale Y by 4x to match exact target height
        _telegraphRenderer.transform.localScale = new Vector3(size.x, size.y * 4f, 1f);
        _telegraphRenderer.color = color;
    }

    private void UpdateVisualsAndAnimator()
    {
        _squashScale = Vector2.Lerp(_squashScale, Vector2.one, 12f * Time.fixedDeltaTime);

        bool hasCustomArt = customSpriteAnimator != null && customSpriteAnimator.HasAnyCustomArt();
        float customScaleMult = hasCustomArt ? Mathf.Clamp(customSpriteAnimator.visualScaleMultiplier, 0.25f, 4f) : 1f;

        if (visualRoot != null)
        {
            float baseScale = Mathf.Max(0.5f, visualScale) * customScaleMult;
            if (_inClashPose) baseScale *= 1.35f; // Towering final clash presence
            float breathe = _state == BossState.Stalk && Mathf.Abs(_rb.linearVelocity.x) < 0.2f
                ? 1f + 0.03f * Mathf.Sin(Time.time * 4f)
                : 1f;
            float scaleXSign = _inClashPose ? 1f : _facing;
            visualRoot.localScale = new Vector3(scaleXSign * _squashScale.x * baseScale, _squashScale.y * breathe * baseScale, 1f);
            visualRoot.localRotation = Quaternion.identity;

            // Auto-align bottom of Center-pivoted custom sprites flush with arena floor (centered during aerial clash!)
            if (hasCustomArt && bodyRenderer != null && bodyRenderer.sprite != null)
            {
                if (_inClashPose)
                {
                    visualRoot.localPosition = Vector3.zero;
                }
                else
                {
                    float bottomLocalY = -bodyRenderer.sprite.bounds.min.y * baseScale * _squashScale.y;
                    float extraY = customSpriteAnimator != null ? customSpriteAnimator.visualOffset.y : 0f;
                    visualRoot.localPosition = new Vector3(0f, Mathf.Max(0f, bottomLocalY) + extraY, 0f);
                }
            }
        }

        if (bodyRenderer != null)
        {
            if (_flashTimer > 0f) bodyRenderer.color = Color.white;
            else if (_state == BossState.PhaseShift) bodyRenderer.color = hasCustomArt ? Color.white : _phaseTint;
            else if (_state == BossState.Exhausted) bodyRenderer.color = new Color(0.65f, 0.78f, 0.95f, 1f);
            else bodyRenderer.color = hasCustomArt ? Color.white : _baseArmorTint;

            // VisualRoot.localScale.x already mirrors facing:
            // - Phase 1 Attack1 cleave art faces opposite direction -> invert flipX during WindupCleave/AttackCleave!
            // - Phase 3 eldritch scream art (MDFP_Anim1) faces LEFT -> invert flipX during Phase 3 scream!
            // - Phase 3 clash sprite (MDFP_Anim2 last frame) has its jagged mouth at the TOP natively -> flipY = true puts mouth at the BOTTOM facing down into the clash!
            if (hasCustomArt)
            {
                bool flip = customSpriteAnimator.invertFacing;
                if (_usingMyDoomSprites)
                {
                    if (_state == BossState.WindupCleave || _state == BossState.AttackCleave)
                        flip = !flip;
                    else if (_phase >= 3 && !_inClashPose)
                        flip = !flip;
                }
                bodyRenderer.flipX = flip;
                bodyRenderer.flipY = _inClashPose;
            }
            else
            {
                bodyRenderer.flipY = false;
            }
        }

        if (_auraRenderer != null)
        {
            _auraRenderer.enabled = !_cutsceneDrivingPosition;
            float pulse = 0.9f + 0.14f * Mathf.Sin(Time.time * (_phase >= 3 ? 11f : 5f));
            _auraRenderer.transform.localScale = new Vector3(1.85f * pulse, 0.42f * pulse, 1f);
        }

        SetAnimFloat("Speed", _rb != null ? Mathf.Abs(_rb.linearVelocity.x) : 0f);
        SetAnimBool("IsGrounded", _isGrounded);
        SetAnimInt("Phase", _phase);

        if (hasCustomArt)
        {
            customSpriteAnimator.useExternalFacing = true;
            if (_state == BossState.Stalk)
            {
                bool isWalking = _rb != null && Mathf.Abs(_rb.linearVelocity.x) > 0.15f;
                string preferred = isWalking ? "Walk" : "Idle";
                string expected = (_phase > 1 && customSpriteAnimator.HasValidState($"{preferred}_P{_phase}"))
                    ? $"{preferred}_P{_phase}"
                    : preferred;
                if (!customSpriteAnimator.IsCurrentState(expected))
                {
                    customSpriteAnimator.PlaySmart(preferred, _phase, "Idle", "Walk");
                }
            }
            else if (_state == BossState.SlamFall)
            {
                string expectedSlam = (_phase > 1 && customSpriteAnimator.HasValidState($"Slam_P{_phase}"))
                    ? $"Slam_P{_phase}"
                    : "Slam";
                if (!customSpriteAnimator.IsCurrentState(expectedSlam))
                {
                    customSpriteAnimator.PlaySmart("Slam", _phase, "JumpSlam", "Attack");
                }
            }
        }
    }

    private void OnDestroy()
    {
        CleanupPhase3Cutscene();
        BossFloorSpike.ClearAll();
        BossHomingMissile.ClearAll();
        BossHealthPack.ClearAll();
        BossTracker.ClearIfSame(this);
    }

    // -------------------------------------------------------------------------
    // Procedural Pixel Art Builders (Placeholder until friend provides sprite)
    // -------------------------------------------------------------------------
    private static Sprite GetPixelSprite()
    {
        if (_cachedPixelSprite == null)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            _cachedPixelSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        }
        return _cachedPixelSprite;
    }

    private static Sprite GetRingSprite()
    {
        if (_cachedRingSprite == null)
        {
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = (r <= 1f && r >= 0.55f) ? 1f : (r < 0.55f ? 0.25f : 0f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _cachedRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        }
        return _cachedRingSprite;
    }

    private static Sprite GetExplosionDiscSprite()
    {
        if (_cachedExplosionDiscSprite == null)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = r >= 1f ? 0f : Mathf.Pow(1f - r, 0.45f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _cachedExplosionDiscSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        }
        return _cachedExplosionDiscSprite;
    }

    private static Sprite GetSlashArcSprite()
    {
        if (_cachedSlashArcSprite == null)
        {
            const int w = 40;
            const int h = 48;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float arcCenter = 0.72f - 0.55f * (ny * ny);
                    float dist = Mathf.Abs(nx - arcCenter);
                    float a = (nx <= arcCenter + 0.12f && dist < 0.22f) ? Mathf.Clamp01(1f - dist / 0.22f) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _cachedSlashArcSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.2f, 0.5f), 20f);
        }
        return _cachedSlashArcSprite;
    }

    private static Sprite GetProceduralSentinelSprite()
    {
        if (_cachedSentinelSprite != null) return _cachedSentinelSprite;

        const int w = 48;
        const int h = 56;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color clear = new Color(0f, 0f, 0f, 0f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, clear);

        Color outline = new Color(0.06f, 0.08f, 0.14f, 1f);
        Color steelDark = new Color(0.18f, 0.23f, 0.34f, 1f);
        Color steelMid = new Color(0.32f, 0.40f, 0.55f, 1f);
        Color steelHi = new Color(0.56f, 0.68f, 0.86f, 1f);
        Color glowCyan = new Color(0.25f, 0.96f, 1f, 1f);
        Color bladeGlow = new Color(1f, 0.32f, 0.38f, 1f);

        void FillRect(int x0, int y0, int rw, int rh, Color c)
        {
            for (int y = y0; y < y0 + rh; y++)
                for (int x = x0; x < x0 + rw; x++)
                    if (x >= 0 && x < w && y >= 0 && y < h)
                        tex.SetPixel(x, y, c);
        }

        // Boots touching y = 0 (Bottom-Center pivot!)
        FillRect(12, 0, 8, 12, outline);
        FillRect(13, 1, 6, 10, steelDark);
        FillRect(13, 8, 6, 3, steelMid);

        FillRect(24, 0, 8, 12, outline);
        FillRect(25, 1, 6, 10, steelDark);
        FillRect(25, 8, 6, 3, steelMid);

        // Armored Waist & Torso
        FillRect(11, 12, 22, 6, outline);
        FillRect(12, 13, 20, 4, steelDark);
        FillRect(9, 18, 26, 20, outline);
        FillRect(10, 19, 24, 18, steelMid);
        FillRect(12, 34, 20, 3, steelHi);

        // Chest Reactor Core
        FillRect(19, 24, 6, 7, outline);
        FillRect(20, 25, 4, 5, glowCyan);

        // Heavy Shoulder Pauldrons
        FillRect(6, 28, 8, 11, outline);
        FillRect(7, 29, 6, 9, steelHi);
        FillRect(30, 27, 9, 12, outline);
        FillRect(31, 28, 7, 10, steelHi);

        // Cyber Helmet + Glowing Visor facing +X
        FillRect(14, 38, 16, 14, outline);
        FillRect(15, 39, 14, 12, steelMid);
        FillRect(17, 52, 10, 3, steelHi);
        FillRect(21, 43, 8, 4, outline);
        FillRect(22, 44, 7, 2, glowCyan);

        // Right Sword Arm & Energy Blade
        FillRect(34, 17, 5, 12, outline);
        FillRect(35, 18, 3, 10, steelDark);
        FillRect(37, 12, 9, 26, outline);
        FillRect(38, 14, 7, 22, bladeGlow);
        FillRect(40, 16, 3, 18, Color.white);

        tex.Apply();
        _cachedSentinelSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 24f);
        return _cachedSentinelSprite;
    }
}

/// <summary>
/// Ground-hugging shockwave pulse launched by Boss_Grounded Jump Slam.
/// Slides across terrain and dissipates cleanly at arena boundaries.
/// </summary>
public class BossGroundShockwave : MonoBehaviour
{
    private float _dir;
    private float _speed;
    private float _damage;
    private float _minX;
    private float _maxX;
    private float _lifetime = 2.2f;
    private bool _hitPlayer;
    private Sprite[] _animFrames;
    private SpriteRenderer _sr;
    private float _animTimer;

    public void Initialize(float dir, float speed, float damage, float minX, float maxX, Color tint, Sprite[] animFrames = null)
    {
        _dir = Mathf.Sign(dir);
        _speed = speed;
        _damage = damage;
        _minX = minX;
        _maxX = maxX;
        _animFrames = animFrames;
        _sr = GetComponent<SpriteRenderer>();
        if (_sr != null)
        {
            _sr.color = tint;
            if (_animFrames != null && _animFrames.Length > 0) _sr.sprite = _animFrames[0];
        }
    }

    private void Update()
    {
        _lifetime -= Time.deltaTime;
        transform.position += new Vector3(_dir * _speed * Time.deltaTime, 0f, 0f);

        if (_animFrames != null && _animFrames.Length > 0 && _sr != null)
        {
            _animTimer += Time.deltaTime * 12f;
            int idx = Mathf.FloorToInt(_animTimer) % _animFrames.Length;
            if (_animFrames[idx] != null) _sr.sprite = _animFrames[idx];
            _sr.flipX = _dir < 0f;
        }
        else
        {
            transform.localScale = new Vector3(0.85f, 0.72f + 0.18f * Mathf.Sin(Time.time * 28f), 1f);
        }

        if (_lifetime <= 0f || transform.position.x <= _minX || transform.position.x >= _maxX)
        {
            JuiceManager.SpawnImpactSparks(transform.position, new Color(1f, 0.25f, 0.35f, 1f), -_dir);
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_hitPlayer || other == null) return;
        var ph = other.GetComponentInParent<PlayerHealth>();
        if (ph == null || ph.isDead || SafeZone.IsPlayerSafe) return;

        var pc = ph.GetComponent<PlayerCombat>();
        if (pc != null && pc.IsParrying)
        {
            _hitPlayer = true;
            pc.OnParrySuccess(_damage, PlayerHealth.DamageType.TTLDamage);
            Destroy(gameObject);
            return;
        }

        if (!ph.IsInvulnerable)
        {
            _hitPlayer = true;
            ph.TakeDamage(_damage, PlayerHealth.DamageType.TTLDamage);
            var ctrl = ph.GetComponent<PlayerController>();
            if (ctrl != null) ctrl.Knockback(new Vector2(_dir, 0f));
            Destroy(gameObject);
        }
    }
}

/// <summary>
/// Cyber bolt spawned by Phase 3 Boss_Grounded Jump Slam.
/// </summary>
public class BossPhaseBolt : MonoBehaviour
{
    private Vector2 _velocity;
    private float _damage;
    private float _lifetime = 2.5f;
    private bool _alignToVelocity;

    public void Initialize(Vector2 velocity, float damage, bool alignToVelocity = false)
    {
        _velocity = velocity;
        _damage = damage;
        _alignToVelocity = alignToVelocity;
        if (_alignToVelocity && _velocity.sqrMagnitude > 0.01f)
        {
            float angle = Mathf.Atan2(_velocity.y, _velocity.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private void Update()
    {
        _lifetime -= Time.deltaTime;
        transform.position += (Vector3)(_velocity * Time.deltaTime);
        if (!_alignToVelocity)
        {
            transform.Rotate(0f, 0f, 360f * Time.deltaTime);
        }
        if (_lifetime <= 0f) Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null) return;
        var ph = other.GetComponentInParent<PlayerHealth>();
        if (ph != null && !ph.isDead && !SafeZone.IsPlayerSafe)
        {
            var pc = ph.GetComponent<PlayerCombat>();
            if (pc != null && pc.IsParrying)
            {
                pc.OnParrySuccess(_damage, PlayerHealth.DamageType.TTLDamage);
                Destroy(gameObject);
                return;
            }
            if (!ph.IsInvulnerable)
            {
                ph.TakeDamage(_damage, PlayerHealth.DamageType.TTLDamage);
                Destroy(gameObject);
            }
            return;
        }

        if (!other.isTrigger && other.GetComponentInParent<Boss_Grounded>() == null &&
            other.GetComponent<PlatformEffector2D>() == null)
        {
            JuiceManager.SpawnImpactSparks(transform.position, new Color(1f, 0.2f, 0.5f, 1f), 0f);
            Destroy(gameObject);
        }
    }
}
