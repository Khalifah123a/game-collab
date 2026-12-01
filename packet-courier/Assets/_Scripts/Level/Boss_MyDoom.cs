using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Virus Boss: MyDoom.EXE (Apparition Virus).
/// Implements IBossController with custom hand-crafted 2-phase sprite animations:
/// Phase 1 (12-7 HP): Stalk walk, combo slashes, dash thrust, and packet projectiles.
/// Phase Transition (6 HP): Invulnerable roar/metamorphosis with digital shockwaves.
/// Phase 2 (6-0 HP): Frenzy cyclone spins, enraged lunge, and shockwave ground slams.
/// Auto-loads custom sprite sequences from Resources/EnemySprites/Boss.Enemy/.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
[AddComponentMenu("PacketCourier/Enemies/Boss MyDoom")]
public class Boss_MyDoom : MonoBehaviour, IBossController
{
    public static Boss_MyDoom Instance { get; private set; }

    [Header("Identity & Stats")]
    public string bossName = "MYDOOM.EXE // APPARITION VIRUS";
    public int maxHitPoints = 12;
    public int hitPoints = 12;
    public float patrolSpeed = 2.4f;
    public float chaseSpeed = 4.2f;
    public float frenzySpeed = 6.0f;
    public float detectionRadius = 16f;
    public float meleeAttackRange = 3.0f;
    public float bodyContactDamage = 22f;
    public float meleeSlashDamage = 26f;
    public float projectileDamage = 18f;
    public int rewardBits = 500;

    [Header("Arena Bounds")]
    public float arenaMinX = -20f;
    public float arenaMaxX = 20f;
    public bool autoDetectArena = true;

    [Header("Modular Visuals")]
    public Sprite customSprite;
    public SpriteAnimationProfile customProfile;
    public ModularSpriteAnimator customSpriteAnimator;

    public enum BossState
    {
        Dormant,
        Stalk,
        Windup,
        AttackSlash,
        AttackDoubleStrike,
        AttackDash,
        AttackProjectiles,
        PhaseTransition,
        AttackCyclone,
        AttackGroundSlam,
        Recovery,
        Stunned,
        Dead
    }

    [Header("Current State")]
    public BossState currentState = BossState.Dormant;
    public int currentPhase = 1;

    public string BossName => $"{bossName} [PHASE {currentPhase}/2]";
    public int HitPoints => hitPoints;
    public int MaxHitPoints => maxHitPoints;
    public float HealthPercent => maxHitPoints > 0 ? Mathf.Clamp01((float)hitPoints / maxHitPoints) : 0f;
    public Transform HitTransform => transform;
    public bool IsDead => currentState == BossState.Dead;

    private Rigidbody2D _rb;
    private BoxCollider2D _collider;
    private SpriteRenderer _renderer;
    private PlayerHealth _player;
    private Vector2 _home;
    private float _facing = -1f;
    private float _stateTimer;
    private float _invulnTimer;
    private float _attackCooldown = 1.5f;
    private float _damageCooldown;
    private Color _baseColor = Color.white;
    private Vector3 _baseScale = Vector3.one;
    private bool _hasTransitioned;
    private SpriteRenderer _telegraphRenderer;
    private TextMesh _warningText;

    private static Sprite _telegraphSprite;
    private static Sprite _shockwaveSprite;

    private static Sprite GetTelegraphSprite()
    {
        if (_telegraphSprite == null)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            _telegraphSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        }
        return _telegraphSprite;
    }

    private void Awake()
    {
        Instance = this;
        BossTracker.Register(this);

        _home = transform.position;
        if (autoDetectArena)
        {
            arenaMinX = _home.x - 18f;
            arenaMaxX = _home.x + 18f;
        }

        _rb = GetComponent<Rigidbody2D>();
        _rb.bodyType = RigidbodyType2D.Kinematic;
        _rb.gravityScale = 0;
        _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        _rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        _collider = GetComponent<BoxCollider2D>();
        if (_collider != null)
        {
            _collider.isTrigger = true;
            if (_collider.size == Vector2.one)
            {
                _collider.size = new Vector2(1.4f, 1.8f);
                _collider.offset = Vector2.zero;
            }
        }

        _renderer = GetComponent<SpriteRenderer>();
        if (_renderer == null) _renderer = gameObject.AddComponent<SpriteRenderer>();
        if (_renderer.sortingOrder < 10) _renderer.sortingOrder = 12;

        _baseColor = _renderer.color.a < 0.2f ? Color.white : _renderer.color;
        _renderer.color = _baseColor;

        _baseScale = transform.localScale;
        if (_baseScale.sqrMagnitude < 0.1f) _baseScale = Vector3.one;

        SetupTelegraphAndWarning();
    }

    private void SetupTelegraphAndWarning()
    {
        var marker = new GameObject("BossWarningBadge");
        marker.transform.SetParent(transform, false);
        marker.transform.localPosition = new Vector3(0, 2.7f, 0);
        _warningText = marker.AddComponent<TextMesh>();
        _warningText.text = "!! WARNING !!";
        _warningText.fontSize = 32;
        _warningText.characterSize = 0.08f;
        _warningText.anchor = TextAnchor.MiddleCenter;
        _warningText.color = new Color(1f, 0.2f, 0.2f, 1f);
        marker.GetComponent<MeshRenderer>().sortingOrder = 25;
        marker.SetActive(false);

        var telegraphGo = new GameObject("BossTelegraph");
        telegraphGo.transform.SetParent(transform, false);
        telegraphGo.transform.localPosition = new Vector3(1.2f, 1.0f, 0f);
        _telegraphRenderer = telegraphGo.AddComponent<SpriteRenderer>();
        _telegraphRenderer.sprite = GetTelegraphSprite();
        _telegraphRenderer.sortingOrder = 14;
        _telegraphRenderer.color = new Color(1f, 0.15f, 0.15f, 0.6f);
        telegraphGo.SetActive(false);
    }

    private void Start()
    {
        ApplyCustomArtSetup();
        SnapToGroundSurface();
        currentState = BossState.Stalk;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        BossTracker.Unregister(this);
    }

    public void ApplyCustomArtSetup()
    {
        if (customSpriteAnimator == null) customSpriteAnimator = GetComponent<ModularSpriteAnimator>();
        if (customSpriteAnimator == null) customSpriteAnimator = gameObject.AddComponent<ModularSpriteAnimator>();

        if (customSpriteAnimator != null && !customSpriteAnimator.HasAnyCustomArt())
        {
            var p1Idle = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomBossP1Idle");
            var p1Walk = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomBossP1_Walk");
            var p1Atk1 = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomBossP1_Attack1");
            var p1Atk2 = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomBossP1_Attack2");
            var p1Atk3 = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomBossP1_Attack3");
            var p1Proj1 = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomBossP1_Projectiles1");
            var pTrans = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/PhaseTransition");
            var p2Atk4 = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomBossP2_Attack4");
            var fpAnim1 = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomFP_Anim1");
            var fpAnim2 = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Boss.Enemy/MyDoomFP_Anim2");

            if (p1Idle != null && p1Idle.Length > 0)
            {
                customSpriteAnimator.defaultSprite = p1Idle[0];
                customSpriteAnimator.AddState("Idle", p1Idle, 6f, true);
                customSpriteAnimator.AddState("Walk", (p1Walk != null && p1Walk.Length > 0) ? p1Walk : p1Idle, 8f, true);
                if (p1Atk1 != null && p1Atk1.Length > 0) customSpriteAnimator.AddState("Attack1", p1Atk1, 10f, false);
                if (p1Atk2 != null && p1Atk2.Length > 0) customSpriteAnimator.AddState("Attack2", p1Atk2, 12f, false);
                if (p1Atk3 != null && p1Atk3.Length > 0) customSpriteAnimator.AddState("Attack3", p1Atk3, 8f, false);
                if (p1Proj1 != null && p1Proj1.Length > 0) customSpriteAnimator.AddState("Projectiles", p1Proj1, 10f, false);
                if (pTrans != null && pTrans.Length > 0) customSpriteAnimator.AddState("PhaseTransition", pTrans, 6f, false);
                if (p2Atk4 != null && p2Atk4.Length > 0) customSpriteAnimator.AddState("Attack4", p2Atk4, 12f, false);
                if (fpAnim1 != null && fpAnim1.Length > 0) customSpriteAnimator.AddState("Slam", fpAnim1, 10f, false);
                if (fpAnim2 != null && fpAnim2.Length > 0) customSpriteAnimator.AddState("Shockwave", fpAnim2, 8f, false);

                customSpriteAnimator.AddState("Hurt", p1Idle, 10f, false);
                customSpriteAnimator.AddState("Death", pTrans != null && pTrans.Length > 0 ? pTrans : p1Idle, 6f, false);
                customSpriteAnimator.visualScaleMultiplier = 1.5f;
            }
        }

        if (customSpriteAnimator != null && _renderer != null)
        {
            customSpriteAnimator.targetRenderer = _renderer;
            customSpriteAnimator.EnsureRenderer();
            if (customSpriteAnimator.HasAnyCustomArt())
            {
                float mult = Mathf.Clamp(customSpriteAnimator.visualScaleMultiplier, 0.5f, 3f);
                _baseScale = new Vector3(Mathf.Abs(_baseScale.x) * mult, Mathf.Abs(_baseScale.y) * mult, _baseScale.z);
                transform.localScale = _baseScale;
                customSpriteAnimator.PlaySmart("Idle", 1, "Idle", "Walk");
            }
        }
    }

    public void SnapToGroundSurface()
    {
        Vector2 origin = (Vector2)transform.position + Vector2.up * 2f;
        RaycastHit2D bestHit = default;
        float bestDist = float.MaxValue;
        foreach (var hit in Physics2D.RaycastAll(origin, Vector2.down, 8.0f))
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            if (hit.collider.gameObject == gameObject) continue;
            if (hit.collider.transform.IsChildOf(transform)) continue;
            if (hit.normal.y < 0.5f) continue;
            if (hit.distance < bestDist)
            {
                bestDist = hit.distance;
                bestHit = hit;
            }
        }

        if (bestHit.collider != null)
        {
            float halfHeight = 1.2f;
            if (_renderer != null && _renderer.sprite != null)
            {
                halfHeight = -_renderer.sprite.bounds.min.y * Mathf.Max(0.25f, Mathf.Abs(_baseScale.y));
            }
            float targetY = bestHit.point.y + Mathf.Max(0f, halfHeight);
            transform.position = new Vector3(transform.position.x, targetY, transform.position.z);
            _home = new Vector2(_home.x, targetY);
            if (_rb != null) _rb.position = new Vector2(_rb.position.x, targetY);
        }
    }

    private void Update()
    {
        if (IsDead) return;

        if (_invulnTimer > 0f)
        {
            _invulnTimer -= Time.deltaTime;
            if (_renderer != null)
            {
                _renderer.color = Color.Lerp(Color.red, Color.white, Mathf.PingPong(Time.time * 24f, 1f));
            }
        }
        else if (_renderer != null)
        {
            _renderer.color = currentPhase == 2 ? new Color(1f, 0.45f, 0.45f, 1f) : _baseColor;
        }

        if (_damageCooldown > 0f) _damageCooldown -= Time.deltaTime;

        if (!_player) _player = PlayerHealth.Instance;
        if (!_player) _player = FindAnyObjectByType<PlayerHealth>();
        if (!_player || _player.isDead)
        {
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
            return;
        }

        _stateTimer -= Time.deltaTime;

        switch (currentState)
        {
            case BossState.Stalk:
                UpdateStalk();
                break;
            case BossState.Windup:
                UpdateWindup();
                break;
            case BossState.AttackSlash:
            case BossState.AttackDoubleStrike:
            case BossState.AttackDash:
            case BossState.AttackProjectiles:
            case BossState.AttackCyclone:
            case BossState.AttackGroundSlam:
                // Actions handled inside coroutines
                break;
            case BossState.Recovery:
                if (_stateTimer <= 0f)
                {
                    currentState = BossState.Stalk;
                    _attackCooldown = currentPhase == 2 ? 0.8f : 1.4f;
                }
                break;
            case BossState.PhaseTransition:
                // Handled in coroutine
                break;
        }

        UpdateFacing();
    }

    private void UpdateStalk()
    {
        Vector2 playerPos = _player.transform.position;
        float distToPlayer = Vector2.Distance(transform.position, playerPos);
        float speed = currentPhase == 2 ? frenzySpeed : chaseSpeed;

        _attackCooldown -= Time.deltaTime;

        if (distToPlayer <= meleeAttackRange && _attackCooldown <= 0f)
        {
            StartAttackSequence();
            return;
        }

        // Stalk towards player within arena bounds
        float targetX = Mathf.Clamp(playerPos.x, arenaMinX, arenaMaxX);
        float dx = targetX - transform.position.x;
        float dirX = Mathf.Abs(dx) > 0.15f ? Mathf.Sign(dx) : 0f;
        _rb.linearVelocity = new Vector2(dirX * speed, 0f);

        if (customSpriteAnimator != null)
        {
            string moveAnim = Mathf.Abs(dirX) > 0.05f ? "Walk" : "Idle";
            if (!customSpriteAnimator.IsCurrentState(moveAnim))
            {
                customSpriteAnimator.PlaySmart(moveAnim, currentPhase, "Walk", "Idle");
            }
        }

        if (distToPlayer > meleeAttackRange && distToPlayer <= detectionRadius && _attackCooldown <= 0f)
        {
            // At medium range, choose projectile barrage or dash attack
            StartAttackSequence();
        }
    }

    private void StartAttackSequence()
    {
        _rb.linearVelocity = Vector2.zero;
        currentState = BossState.Windup;
        _stateTimer = currentPhase == 2 ? 0.35f : 0.6f;

        if (_warningText != null) _warningText.gameObject.SetActive(true);
        if (_telegraphRenderer != null) _telegraphRenderer.gameObject.SetActive(true);

        float dist = Vector2.Distance(transform.position, _player.transform.position);

        if (currentPhase == 1)
        {
            if (dist <= meleeAttackRange)
            {
                int r = Random.Range(0, 2);
                StartCoroutine(r == 0 ? AttackSlashRoutine() : AttackDoubleStrikeRoutine());
            }
            else
            {
                int r = Random.Range(0, 2);
                StartCoroutine(r == 0 ? AttackDashRoutine() : AttackProjectilesRoutine());
            }
        }
        else // Phase 2 Frenzy
        {
            int r = Random.Range(0, 3);
            if (r == 0) StartCoroutine(AttackCycloneRoutine());
            else if (r == 1) StartCoroutine(AttackGroundSlamRoutine());
            else StartCoroutine(AttackDashRoutine());
        }
    }

    private void UpdateWindup()
    {
        _rb.linearVelocity = Vector2.zero;
        if (_stateTimer <= 0f)
        {
            if (_warningText != null) _warningText.gameObject.SetActive(false);
            if (_telegraphRenderer != null) _telegraphRenderer.gameObject.SetActive(false);
        }
    }

    private IEnumerator AttackSlashRoutine()
    {
        yield return new WaitForSeconds(_stateTimer);
        currentState = BossState.AttackSlash;
        if (customSpriteAnimator != null) customSpriteAnimator.Play("Attack1", true);

        // Lunge forward slightly
        float dir = Mathf.Sign(_player.transform.position.x - transform.position.x);
        _rb.linearVelocity = new Vector2(dir * 5f, 0f);

        yield return new WaitForSeconds(0.2f);
        PerformMeleeHit(meleeSlashDamage, 2.5f);

        yield return new WaitForSeconds(0.3f);
        _rb.linearVelocity = Vector2.zero;
        currentState = BossState.Recovery;
        _stateTimer = 0.5f;
    }

    private IEnumerator AttackDoubleStrikeRoutine()
    {
        yield return new WaitForSeconds(_stateTimer);
        currentState = BossState.AttackDoubleStrike;
        if (customSpriteAnimator != null) customSpriteAnimator.Play("Attack2", true);

        float dir = Mathf.Sign(_player.transform.position.x - transform.position.x);
        _rb.linearVelocity = new Vector2(dir * 6f, 0f);

        yield return new WaitForSeconds(0.25f);
        PerformMeleeHit(meleeSlashDamage, 2.5f);

        yield return new WaitForSeconds(0.25f);
        PerformMeleeHit(meleeSlashDamage * 1.2f, 2.8f);

        yield return new WaitForSeconds(0.3f);
        _rb.linearVelocity = Vector2.zero;
        currentState = BossState.Recovery;
        _stateTimer = 0.6f;
    }

    private IEnumerator AttackDashRoutine()
    {
        yield return new WaitForSeconds(_stateTimer);
        currentState = BossState.AttackDash;
        if (customSpriteAnimator != null) customSpriteAnimator.Play("Attack3", true);

        float dir = Mathf.Sign(_player.transform.position.x - transform.position.x);
        float dashSpeed = currentPhase == 2 ? 14f : 10f;
        _rb.linearVelocity = new Vector2(dir * dashSpeed, 0f);

        float elapsed = 0f;
        while (elapsed < 0.6f)
        {
            PerformMeleeHit(bodyContactDamage, 2.2f);
            elapsed += Time.deltaTime;
            yield return null;
        }

        _rb.linearVelocity = Vector2.zero;
        currentState = BossState.Recovery;
        _stateTimer = currentPhase == 2 ? 0.4f : 0.8f;
    }

    private IEnumerator AttackProjectilesRoutine()
    {
        yield return new WaitForSeconds(_stateTimer);
        currentState = BossState.AttackProjectiles;
        if (customSpriteAnimator != null) customSpriteAnimator.Play("Projectiles", true);

        int count = currentPhase == 2 ? 5 : 3;
        for (int i = 0; i < count; i++)
        {
            FireVirusProjectile();
            yield return new WaitForSeconds(0.2f);
        }

        currentState = BossState.Recovery;
        _stateTimer = 0.7f;
    }

    private IEnumerator AttackCycloneRoutine()
    {
        yield return new WaitForSeconds(_stateTimer);
        currentState = BossState.AttackCyclone;
        if (customSpriteAnimator != null) customSpriteAnimator.Play("Attack4", true);

        float dir = Mathf.Sign(_player.transform.position.x - transform.position.x);
        _rb.linearVelocity = new Vector2(dir * 9f, 0f);

        float elapsed = 0f;
        while (elapsed < 0.8f)
        {
            PerformMeleeHit(meleeSlashDamage * 1.3f, 3.2f);
            elapsed += Time.deltaTime;
            yield return null;
        }

        _rb.linearVelocity = Vector2.zero;
        currentState = BossState.Recovery;
        _stateTimer = 0.5f;
    }

    private IEnumerator AttackGroundSlamRoutine()
    {
        yield return new WaitForSeconds(_stateTimer);
        currentState = BossState.AttackGroundSlam;
        if (customSpriteAnimator != null) customSpriteAnimator.Play("Slam", true);

        // Leap into the air
        float targetX = Mathf.Clamp(_player.transform.position.x, arenaMinX, arenaMaxX);
        float startY = transform.position.y;
        _rb.linearVelocity = new Vector2((targetX - transform.position.x) * 3f, 10f);

        yield return new WaitForSeconds(0.45f);

        // Slam down fast
        _rb.linearVelocity = new Vector2(0f, -24f);

        float slamTime = 0f;
        while (transform.position.y > startY + 0.1f && slamTime < 1.0f)
        {
            slamTime += Time.deltaTime;
            yield return null;
        }

        SnapToGroundSurface();
        _rb.linearVelocity = Vector2.zero;

        // Spawn Shockwaves left and right
        SpawnShockwave(-1);
        SpawnShockwave(1);

        PerformMeleeHit(meleeSlashDamage * 1.5f, 3.5f);

        yield return new WaitForSeconds(0.5f);
        currentState = BossState.Recovery;
        _stateTimer = 0.6f;
    }

    private void FireVirusProjectile()
    {
        if (_player == null) return;

        Vector2 origin = (Vector2)transform.position + Vector2.up * 1.4f;
        Vector2 target = (Vector2)_player.transform.position + Vector2.up * 0.6f;
        Vector2 dir = (target - origin).normalized;

        var bullet = new GameObject("MyDoom_VirusPacket");
        bullet.transform.position = origin;

        var sr = bullet.AddComponent<SpriteRenderer>();
        var projSprites = Resources.LoadAll<Sprite>("EnemySprites/Boss.Enemy/MyDoomBossP1_Projectiles1");
        if (projSprites != null && projSprites.Length > 0)
            sr.sprite = projSprites[0];
        else
            sr.sprite = GetTelegraphSprite();

        sr.color = currentPhase == 2 ? new Color(1f, 0.1f, 0.2f) : new Color(0.2f, 0.9f, 0.4f);
        sr.sortingOrder = 24;
        bullet.transform.localScale = Vector3.one * 1.4f;

        var col = bullet.AddComponent<CircleCollider2D>();
        col.radius = 0.4f;
        col.isTrigger = true;

        var rb = bullet.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.linearVelocity = dir * (currentPhase == 2 ? 11f : 8f);

        bullet.AddComponent<BossBulletHit>().damage = projectileDamage;
        Destroy(bullet, 4.5f);
    }

    private void SpawnShockwave(int direction)
    {
        var wave = new GameObject("MyDoom_Shockwave");
        wave.transform.position = (Vector2)transform.position + new Vector2(direction * 1.0f, 0.2f);

        var sr = wave.AddComponent<SpriteRenderer>();
        var fpAnim2 = Resources.LoadAll<Sprite>("EnemySprites/Boss.Enemy/MyDoomFP_Anim2");
        if (fpAnim2 != null && fpAnim2.Length > 0)
            sr.sprite = fpAnim2[0];
        else
            sr.sprite = GetTelegraphSprite();

        sr.color = new Color(1f, 0.2f, 0.2f, 0.9f);
        sr.sortingOrder = 22;
        wave.transform.localScale = new Vector3(direction * 1.6f, 1.6f, 1f);

        var col = wave.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1.5f, 0.8f);
        col.isTrigger = true;

        var rb = wave.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.linearVelocity = new Vector2(direction * 9.5f, 0f);

        wave.AddComponent<BossBulletHit>().damage = projectileDamage;
        Destroy(wave, 3f);
    }

    private void PerformMeleeHit(float damage, float range)
    {
        if (SafeZone.IsPlayerSafe) return;
        if (_player == null) return;

        float dist = Vector2.Distance(transform.position, _player.transform.position);
        if (dist <= range && !_player.IsInvulnerable)
        {
            _player.TakeDamage(damage, PlayerHealth.DamageType.TTLDamage);
            var pc = _player.GetComponent<PlayerController>();
            if (pc != null) pc.Knockback(new Vector2(_facing * 8f, 4f));
        }
    }

    private void UpdateFacing()
    {
        if (_player != null && currentState != BossState.Dead && currentState != BossState.PhaseTransition)
        {
            float targetFacing = Mathf.Sign(_player.transform.position.x - transform.position.x);
            if (targetFacing != 0f && targetFacing != _facing)
            {
                _facing = targetFacing;
                transform.localScale = new Vector3(Mathf.Abs(_baseScale.x) * _facing, _baseScale.y, _baseScale.z);
            }
        }
    }

    public void TakeHit(int damage)
    {
        TakeDamage(damage);
    }

    public void TakeDamage(int damage)
    {
        if (IsDead || currentState == BossState.PhaseTransition || _invulnTimer > 0f) return;

        hitPoints -= damage;
        _invulnTimer = 0.4f;

        if (_renderer != null)
        {
            _renderer.color = Color.red;
            HitFlashHelper.TriggerWhiteFlash(this, _renderer, 0.065f);
        }

        JuiceManager.Shake(0.35f);

        if (hitPoints <= maxHitPoints / 2 && !_hasTransitioned)
        {
            JuiceManager.SlowMo(0.28f, 0.32f);
            JuiceManager.ZoomPunch(-0.50f);
            JuiceManager.SpawnHitRing(transform.position, new Color(1f, 0.2f, 0.3f, 0.95f), 0.5f, 4.4f, 0.35f);
            StartCoroutine(PhaseTransitionRoutine());
            return;
        }

        if (hitPoints <= 0)
        {
            StartCoroutine(DeathRoutine());
        }
    }

    private IEnumerator PhaseTransitionRoutine()
    {
        _hasTransitioned = true;
        currentPhase = 2;
        currentState = BossState.PhaseTransition;
        _rb.linearVelocity = Vector2.zero;
        _invulnTimer = 2.0f;

        if (_warningText != null)
        {
            _warningText.gameObject.SetActive(true);
            _warningText.text = "PHASE 2: ENRAGED!";
        }

        if (customSpriteAnimator != null)
        {
            customSpriteAnimator.Play("PhaseTransition", true);
        }

        JuiceManager.Shake(0.6f);
        yield return new WaitForSeconds(1.8f);

        if (_warningText != null) _warningText.gameObject.SetActive(false);
        currentState = BossState.Stalk;
        _attackCooldown = 0.5f;
    }

    private IEnumerator DeathRoutine()
    {
        currentState = BossState.Dead;
        _rb.linearVelocity = Vector2.zero;
        if (_collider != null) _collider.enabled = false;

        if (customSpriteAnimator != null)
        {
            customSpriteAnimator.Play("Death", true);
        }

        JuiceManager.Shake(0.7f);

        if (rewardBits > 0 && GameManager.Instance != null)
        {
            GameManager.Instance.AddDataBits(rewardBits);
        }

        yield return new WaitForSeconds(1.5f);

        BossTracker.Unregister(this);
        Destroy(gameObject);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        HandlePlayerContact(other);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandlePlayerContact(other);
    }

    private void HandlePlayerContact(Collider2D other)
    {
        if (IsDead || currentState == BossState.PhaseTransition) return;
        if (SafeZone.IsPlayerSafe) return;
        if (_damageCooldown > 0f) return;

        var player = other.GetComponentInParent<PlayerHealth>();
        if (player != null && !player.IsInvulnerable)
        {
            _damageCooldown = 0.8f;
            player.TakeDamage(bodyContactDamage, PlayerHealth.DamageType.TTLDamage);
            float knockDir = Mathf.Sign(player.transform.position.x - transform.position.x);
            if (knockDir == 0) knockDir = 1f;
            var pc = player.GetComponent<PlayerController>();
            if (pc != null) pc.Knockback(new Vector2(knockDir * 9f, 4f));
        }
    }
}
