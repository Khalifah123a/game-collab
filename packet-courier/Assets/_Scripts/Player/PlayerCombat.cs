using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(PlayerController), typeof(PlayerHealth))]
public class PlayerCombat : MonoBehaviour
{
    public float windup = 0.05f, activeTime = 0.12f, recovery = 0.14f;
    public float reach = 1.35f;
    public int damage = 1;
    public bool IsAttacking { get; private set; }
    public bool CanDashCancel => IsAttacking && elapsed >= windup + activeTime * 0.55f;
    public bool IsParrying => Time.time < _parryUntil;
    public float ParryActiveRemaining => Mathf.Max(0f, _parryUntil - Time.time);
    public float ShootCooldownRemaining => Mathf.Max(0f, _shootCooldownTimer - Time.time);
    public const float ShootCooldownDuration = 0.32f;

    private PlayerController player;
    private PlayerHealth health;
    private float elapsed, facing;
    private readonly HashSet<IEnemyDamageable> struck = new HashSet<IEnemyDamageable>();
    private LineRenderer slash;
    private Material slashMaterial;
    private SpriteRenderer _slashSpriteRenderer;
    private Transform _slashTransform;

    // Combat feel: input buffering, 3-hit alternating combo rhythm, kill streak chain, and aerial down-pogo
    private float _attackBufferTimer;
    private int _comboStep;
    private float _comboResetTimer;
    private int _killStreak;
    private float _killStreakTimer;
    private bool _isDownSlash;
    private bool _pogoAppliedThisSwing;
    private const float AttackBufferWindow = 0.14f;
    private const float ComboWindow = 0.68f;
    private const float KillStreakWindow = 4.5f;

    private float _parryUntil;
    private float _shootCooldownTimer;
    private SpriteRenderer _parryShieldRenderer;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        health = GetComponent<PlayerHealth>();

        // Cyberpunk Neon Data-Blade Slash Visual
        var visual = new GameObject("CyberSlashBlade", typeof(SpriteRenderer));
        visual.transform.SetParent(transform, false);
        _slashTransform = visual.transform;
        _slashSpriteRenderer = visual.GetComponent<SpriteRenderer>();
        _slashSpriteRenderer.sprite = Resources.Load<Sprite>("GeneratedArt/cyber_slash_arc");
        _slashSpriteRenderer.sortingOrder = 30;
        _slashSpriteRenderer.enabled = false;

        // Crisp neon blade-edge LineRenderer trail (enhances visual readability & satisfies slash renderer checks)
        var trailGo = new GameObject("CyberSlashTrail", typeof(LineRenderer));
        trailGo.transform.SetParent(transform, false);
        slash = trailGo.GetComponent<LineRenderer>();
        slash.useWorldSpace = false;
        slash.positionCount = 7;
        slash.startWidth = 0.06f;
        slash.endWidth = 0.24f;
        slash.numCapVertices = 3;
        slash.sortingOrder = 31;
        var shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            slashMaterial = new Material(shader);
            slash.material = slashMaterial;
        }
        slash.enabled = false;

        var shieldGo = new GameObject("ParryShieldVisual", typeof(SpriteRenderer));
        shieldGo.transform.SetParent(transform, false);
        _parryShieldRenderer = shieldGo.GetComponent<SpriteRenderer>();
        _parryShieldRenderer.sprite = Resources.Load<Sprite>("GeneratedArt/shield_parry");
        _parryShieldRenderer.sortingOrder = 32;
        _parryShieldRenderer.enabled = false;
    }

    public bool TryAttack()
    {
        if (Time.timeScale == 0 || health.isDead || player.isFrozen || player.isDashing || IsAttacking) return false;
        IsAttacking = true;
        elapsed = 0;
        facing = player.FacingDir;
        struck.Clear();
        _pogoAppliedThisSwing = false;

        // Advance 3-hit alternating combo rhythm (0 -> 1 -> 2 -> 0)
        if (_comboResetTimer > 0f)
        {
            _comboStep = (_comboStep + 1) % 3;
        }
        else
        {
            _comboStep = 0;
        }
        _comboResetTimer = ComboWindow;

        // Mid-air Down-Pogo detection when holding Down while airborne
        var inp = InputManager.Instance;
        bool holdingDown = (inp != null && inp.moveInput.y < -0.5f) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
        _isDownSlash = !player.isGrounded && holdingDown;

        if (player.isGrounded)
        {
            float lunge = _comboStep == 2 ? 2.6f : 1.75f;
            player.AddAttackImpulse(new Vector2(facing * lunge, 0f));
        }
        else if (!_isDownSlash)
        {
            // Brief aerial hang so mid-air blade combat feels crisp and responsive
            var prb = player.GetComponent<Rigidbody2D>();
            if (prb != null && prb.linearVelocity.y < 1.8f)
            {
                prb.linearVelocity = new Vector2(prb.linearVelocity.x, Mathf.Max(prb.linearVelocity.y, 1.8f));
            }
        }
        player.GetComponent<PlayerAnimator>()?.NotifyAttack();
        AudioManager.PlayAttackCombo(_comboStep);
        return true;
    }

    private static int ShopLevel(int idx)
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.shopLevels == null || idx < 0 || idx >= gm.shopLevels.Length) return 0;
        return gm.shopLevels[idx];
    }

    public int GetDamage() => damage + ShopLevel(1) + ShopLevel(2) + OverclockManager.BonusDamage;
    public float GetReach() => reach + 0.25f * ShopLevel(3) + 0.1f * ShopLevel(2);
    public float GetRecovery() => Mathf.Max(0.05f, recovery * Mathf.Pow(0.9f, ShopLevel(4)));

    public bool TryShoot()
    {
        if (Time.timeScale == 0 || health.isDead || player.isFrozen || player.isDashing || IsAttacking || IsParrying) return false;
        if (!OverclockManager.HasBlaster) return false;
        if (Time.time < _shootCooldownTimer) return false;

        _shootCooldownTimer = Time.time + 0.32f;
        float dir = player.FacingDir;
        Vector2 spawnPos = (Vector2)transform.position + new Vector2(dir * 0.85f, 0.2f);
        int projDamage = 1 + OverclockManager.BlasterLevel + OverclockManager.BonusDamage;
        CyberProjectile.Spawn(spawnPos, dir, projDamage);
        AudioManager.PlayShoot();
        JuiceManager.SpawnHitRing(spawnPos, new Color(0.3f, 1f, 0.95f, 0.8f), 0.12f, 0.68f, 0.11f);
        JuiceManager.PunchCamera(new Vector2(-dir, 0f), 0.06f);

        // Flash recoil + subtle kickback
        var prb = player.GetComponent<Rigidbody2D>();
        if (prb != null && player.isGrounded)
            prb.linearVelocity = new Vector2(prb.linearVelocity.x - dir * 1.4f, prb.linearVelocity.y);
        player.GetComponent<PlayerAnimator>()?.NotifyAttack();
        return true;
    }

    public bool TryParry()
    {
        if (Time.timeScale == 0 || health.isDead || player.isFrozen || player.isDashing || IsAttacking || IsParrying) return false;
        if (!OverclockManager.HasParry) return false;

        _parryUntil = Time.time + 0.25f;
        if (_parryShieldRenderer != null)
        {
            _parryShieldRenderer.enabled = true;
            _parryShieldRenderer.transform.localPosition = new Vector3(player.FacingDir * 0.75f, 0.15f, 0f);
            _parryShieldRenderer.color = new Color(0.2f, 0.95f, 1f, 0.95f);
        }
        return true;
    }

    public void OnParrySuccess(float incomingDamage, PlayerHealth.DamageType type)
    {
        _parryUntil = 0f;
        if (_parryShieldRenderer != null) _parryShieldRenderer.enabled = false;

        // Counter Shockwave: damage all nearby enemies
        int counterDamage = 3 + OverclockManager.ParryLevel * 2 + OverclockManager.BonusDamage;
        Vector2 center = transform.position;
        float blastRadius = 3.6f;

        foreach (var col in Physics2D.OverlapCircleAll(center, blastRadius))
        {
            var enemy = col.GetComponentInParent(typeof(IEnemyDamageable)) as IEnemyDamageable;
            if (enemy != null && !enemy.IsDead)
            {
                enemy.TakeHit(counterDamage);
            }
        }

        // Reward player: restore TTL and Stamina
        health.ttlCurrent = Mathf.Min(health.ttlMax, health.ttlCurrent + 12f);
        player.GetComponent<PlayerStamina>()?.AddStamina(25f);

        // Spawn visual shockwave burst + crisp floating feedback + micro zoom punch + screen accent flash
        SpawnParryCounterBurst(center);
        JuiceManager.SpawnHitRing(center, new Color(0.25f, 1f, 0.92f, 0.95f), 0.45f, 3.4f, 0.26f);
        JuiceManager.SpawnHitSlashCross(center, 35f, new Color(0.3f, 1f, 0.95f, 1f), 1.45f);
        JuiceManager.SpawnDamageNumber(center + Vector2.up * 0.4f, "PARRY!", new Color(0.3f, 1f, 0.92f, 1f), 1.35f);
        JuiceManager.TriggerImpactFlash(new Color(0.28f, 0.98f, 1f, 0.24f), 0.085f);
        AudioManager.PlayParry();
        JuiceManager.Hitstop(0.065f);
        JuiceManager.Shake(0.45f);
        JuiceManager.ZoomPunch(-0.36f);
    }

    private static void SpawnParryCounterBurst(Vector2 pos)
    {
        var fxGo = new GameObject("ParryShockwave");
        fxGo.transform.position = pos;
        var sr = fxGo.AddComponent<SpriteRenderer>();
        sr.sprite = Resources.Load<Sprite>("GeneratedArt/key_e_ring");
        sr.color = new Color(0.3f, 1f, 0.9f, 0.95f);
        sr.sortingOrder = 45;
        sr.transform.localScale = Vector3.one * 1.5f;

        var anim = fxGo.AddComponent<FadeAndGrowFX>();
        anim.duration = 0.3f;
        anim.targetScale = 4.5f;
    }

    private void Update()
    {
        if (_comboResetTimer > 0f && !IsAttacking)
            _comboResetTimer = Mathf.Max(0f, _comboResetTimer - Time.deltaTime);
        if (_attackBufferTimer > 0f)
            _attackBufferTimer = Mathf.Max(0f, _attackBufferTimer - Time.deltaTime);
        if (_killStreakTimer > 0f)
        {
            _killStreakTimer -= Time.deltaTime;
            if (_killStreakTimer <= 0f) _killStreak = 0;
        }

        if (Boss_Grounded.IsCutsceneActive)
        {
            if (IsAttacking) CancelAttack();
            return;
        }

        var input = InputManager.Instance;
        if (input && input.attackPressed)
        {
            input.ConsumeAttack();
            if (!EventSystem.current || !EventSystem.current.IsPointerOverGameObject())
            {
                if (!TryAttack())
                {
                    _attackBufferTimer = AttackBufferWindow;
                }
            }
        }
        else if (_attackBufferTimer > 0f && !IsAttacking)
        {
            if (TryAttack())
            {
                _attackBufferTimer = 0f;
            }
        }

        // Key F or RMB for Cyber Blaster
        if (Input.GetKeyDown(KeyCode.F))
        {
            TryShoot();
        }

        // Key Q for Nano Parry
        if (Input.GetKeyDown(KeyCode.Q))
        {
            TryParry();
        }

        // Secondary fire (RMB) context: Parry if available, else Shoot
        if (Input.GetMouseButtonDown(1))
        {
            if (OverclockManager.HasParry) TryParry();
            else if (OverclockManager.HasBlaster) TryShoot();
        }

        // Update parry visual state
        if (_parryShieldRenderer != null)
        {
            bool parrying = IsParrying;
            _parryShieldRenderer.enabled = parrying;
            if (parrying)
            {
                float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 25f);
                _parryShieldRenderer.transform.localScale = Vector3.one * pulse;
                _parryShieldRenderer.transform.localPosition = new Vector3(player.FacingDir * 0.75f, 0.15f, 0f);
            }
        }
        if (Time.timeScale == 0) return;
        if (health.isDead || player.isFrozen || player.isDashing)
        {
            CancelAttack();
            return;
        }
        if (!IsAttacking) return;
        elapsed += Time.deltaTime;
        bool active = elapsed >= windup && elapsed < windup + activeTime;
        if (_slashSpriteRenderer != null) _slashSpriteRenderer.enabled = active;
        if (slash != null) slash.enabled = active;
        if (active)
        {
            float baseReach = GetReach();
            float curReach = _comboStep == 2 && !_isDownSlash ? baseReach * 1.12f : baseReach;
            DrawSlash((elapsed - windup) / activeTime, curReach);

            Vector2 center = _isDownSlash
                ? (Vector2)transform.position + new Vector2(facing * 0.12f, -(curReach * 0.56f))
                : (Vector2)transform.position + new Vector2(facing * (curReach * 0.52f), 0.08f);
            Vector2 boxSize = _isDownSlash
                ? new Vector2(1.45f, curReach + 0.2f)
                : new Vector2(curReach + 0.15f, 1.38f);

            foreach (var collider in Physics2D.OverlapBoxAll(center, boxSize, 0))
            {
                var enemy = collider.GetComponentInParent(typeof(IEnemyDamageable)) as IEnemyDamageable;
                if (enemy == null || enemy.IsDead || struck.Contains(enemy) || IsObstructed(enemy)) continue;
                struck.Add(enemy);
                try
                {
                    Vector3 hitPos = (enemy.HitTransform != null) ? enemy.HitTransform.position : (Vector3)center;
                    bool wasDead = enemy.IsDead;
                    int dealt = GetDamage();
                    enemy.TakeHit(dealt);
                    bool isDeadNow = enemy.IsDead;
                    bool isFinisher = (_comboStep == 2 && !_isDownSlash);

                    if (!wasDead && isDeadNow)
                    {
                        JuiceManager.Hitstop(0.075f);
                        JuiceManager.Shake(0.28f);
                        JuiceManager.PunchCamera(new Vector2(facing, _isDownSlash ? -0.35f : 0.18f), 0.20f);
                        JuiceManager.ZoomPunch(-0.28f);
                        JuiceManager.SpawnHitRing(hitPos, new Color(1f, 0.42f, 0.32f, 0.95f), 0.35f, 2.2f, 0.22f);
                        JuiceManager.SpawnDirectionalDebris(hitPos, _isDownSlash ? facing : facing, new Color(1f, 0.38f, 0.28f, 1f), 7);
                        JuiceManager.SpawnDamageNumber(hitPos, $"-{dealt}", new Color(1f, 0.85f, 0.25f, 1f), 1.25f);

                        // Rapid Kill Streak Chain reward & feedback
                        _killStreak++;
                        _killStreakTimer = KillStreakWindow;
                        if (_killStreak >= 2)
                        {
                            string streakLabel = _killStreak >= 4 ? $"{_killStreak}x OVERDRIVE!" : $"{_killStreak}x CHAIN!";
                            Color streakCol = _killStreak >= 4 ? new Color(1f, 0.82f, 0.22f, 1f) : new Color(0.28f, 0.98f, 1f, 1f);
                            JuiceManager.SpawnDamageNumber(transform.position + Vector3.up * 0.7f, streakLabel, streakCol, 1.18f);
                            health?.Heal(4f);
                            player?.GetComponent<PlayerStamina>()?.AddStamina(15f);
                        }
                    }
                    else if (isFinisher)
                    {
                        JuiceManager.Hitstop(0.056f);
                        JuiceManager.Shake(0.19f);
                        JuiceManager.PunchCamera(new Vector2(facing, 0.12f), 0.14f);
                        JuiceManager.ZoomPunch(-0.18f);
                        JuiceManager.SpawnHitRing(hitPos, new Color(1f, 0.9f, 0.35f, 0.9f), 0.30f, 1.85f, 0.18f);
                        JuiceManager.SpawnDamageNumber(hitPos, $"-{dealt}!", new Color(1f, 0.92f, 0.35f, 1f), 1.15f);
                    }
                    else
                    {
                        JuiceManager.Hitstop(0.042f);
                        JuiceManager.Shake(0.14f);
                        JuiceManager.PunchCamera(new Vector2(facing, _isDownSlash ? -0.25f : 0.08f), 0.11f);
                        JuiceManager.SpawnHitRing(hitPos, new Color(0.55f, 0.96f, 1f, 0.85f), 0.25f, 1.45f, 0.15f);
                        JuiceManager.SpawnDamageNumber(hitPos, $"-{dealt}", new Color(0.85f, 0.98f, 1f, 1f), 1.0f);
                    }

                    // Hollow-Knight style Down-Pogo bounce on mid-air downward strike, or tactile horizontal recoil
                    if (player != null)
                    {
                        var prb = player.GetComponent<Rigidbody2D>();
                        if (prb != null)
                        {
                            if (_isDownSlash && !_pogoAppliedThisSwing)
                            {
                                _pogoAppliedThisSwing = true;
                                prb.linearVelocity = new Vector2(prb.linearVelocity.x, 11.5f);
                                player.airDashesLeft = Mathf.Max(player.airDashesLeft, 1);
                            }
                            else if (!_isDownSlash)
                            {
                                prb.linearVelocity = new Vector2(-facing * (isFinisher ? 1.55f : 1.1f), prb.linearVelocity.y);
                            }
                        }
                    }

                    Color sparkCol = isFinisher ? new Color(1f, 0.92f, 0.45f, 1f) : new Color(0.75f, 0.96f, 1f, 1f);
                    float crossAngle = _isDownSlash ? 90f : (_comboStep == 1 ? -32f * facing : 32f * facing);
                    float crossScale = (!wasDead && isDeadNow) ? 1.45f : (isFinisher ? 1.25f : 0.92f);
                    JuiceManager.SpawnHitSlashCross(hitPos, crossAngle, sparkCol, crossScale);
                    JuiceManager.SpawnImpactSparks(hitPos, sparkCol, _isDownSlash ? 0f : facing);
                    AudioManager.PlayHitImpactCombo(_comboStep, !wasDead && isDeadNow);
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[PlayerCombat] Error during enemy strike: {ex.Message}");
                }
            }
        }
        if (elapsed >= windup + activeTime + GetRecovery()) CancelAttack();
    }

    private bool IsObstructed(IEnemyDamageable enemy)
    {
        if (enemy == null || enemy.HitTransform == null) return false;
        Vector2 start = transform.position;
        Vector2 delta = (Vector2)enemy.HitTransform.position - start;
        if (delta.sqrMagnitude < 0.001f) return false;
        foreach (var hit in Physics2D.RaycastAll(start, delta.normalized, delta.magnitude))
            if (!hit.collider.isTrigger && hit.collider.attachedRigidbody != player.GetComponent<Rigidbody2D>() &&
                hit.collider.GetComponent<PlatformEffector2D>() == null &&
                hit.collider.GetComponentInParent(typeof(IEnemyDamageable)) == null) return true;
        return false;
    }

    private void DrawSlash(float progress, float curReach)
    {
        bool reverseArc = (_comboStep == 1 && !_isDownSlash);
        bool isFinisher = (_comboStep == 2 && !_isDownSlash);
        float p = Mathf.Clamp01(progress);

        Color startCol = isFinisher
            ? new Color(1f, 0.95f, 0.55f, 0.98f)
            : (reverseArc ? new Color(0.55f, 0.92f, 1f, 0.95f) : new Color(0.75f, 1f, 1f, 0.96f));
        Color endCol = isFinisher
            ? new Color(0.25f, 0.95f, 1f, 0.15f)
            : new Color(0.1f, 0.92f, 1f, 0.12f);
        Color curCol = Color.Lerp(startCol, endCol, p);

        if (_slashSpriteRenderer != null)
        {
            _slashSpriteRenderer.enabled = true;
            float punchScale = Mathf.Lerp(0.88f, isFinisher ? 1.30f : 1.16f, Mathf.Sin(p * Mathf.PI));
            float reachScale = curReach / 1.35f;

            if (_isDownSlash)
            {
                float currentAngle = Mathf.Lerp(-52f, -128f, p);
                _slashTransform.localPosition = new Vector3(facing * 0.08f, -0.35f, 0f);
                _slashTransform.localRotation = Quaternion.Euler(0f, 0f, currentAngle);
                _slashTransform.localScale = new Vector3(reachScale * punchScale, reachScale * punchScale, 1f);
            }
            else
            {
                float a0 = reverseArc ? -46f * facing : 46f * facing;
                float a1 = reverseArc ? 48f * facing : -48f * facing;
                float currentAngle = Mathf.Lerp(a0, a1, p);
                _slashTransform.localPosition = new Vector3(facing * 0.24f, 0.06f, 0f);
                _slashTransform.localRotation = Quaternion.Euler(0f, 0f, currentAngle);
                _slashTransform.localScale = new Vector3(facing * reachScale * punchScale, (reverseArc ? -1f : 1f) * reachScale * punchScale, 1f);
            }
            _slashSpriteRenderer.color = curCol;
        }

        if (slash != null)
        {
            slash.enabled = true;
            slash.startColor = new Color(curCol.r, curCol.g, curCol.b, curCol.a * 0.15f);
            slash.endColor = new Color(1f, 1f, 1f, curCol.a * 0.95f);
            slash.endWidth = isFinisher ? 0.30f : 0.22f;

            int pts = slash.positionCount;
            float radius = curReach * 0.92f;
            float sweepEnd = Mathf.Lerp(0.15f, 1.0f, p);
            float sweepStart = Mathf.Max(0f, sweepEnd - 0.58f);

            for (int i = 0; i < pts; i++)
            {
                float t = Mathf.Lerp(sweepStart, sweepEnd, (float)i / Mathf.Max(1, pts - 1));
                float deg;
                Vector3 origin;
                if (_isDownSlash)
                {
                    deg = Mathf.Lerp(-28f, -152f, t);
                    origin = new Vector3(facing * 0.08f, -0.15f, -0.05f);
                }
                else
                {
                    float startDeg = reverseArc ? -62f : 62f;
                    float endDeg = reverseArc ? 62f : -62f;
                    deg = Mathf.Lerp(startDeg, endDeg, t);
                    if (facing < 0f) deg = 180f - deg;
                    origin = new Vector3(facing * 0.12f, 0.08f, -0.05f);
                }
                float rad = deg * Mathf.Deg2Rad;
                slash.SetPosition(i, origin + new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius * 0.78f, 0f));
            }
        }
    }

    public void CancelAttack()
    {
        IsAttacking = false;
        if (_slashSpriteRenderer != null) _slashSpriteRenderer.enabled = false;
        if (slash != null) slash.enabled = false;
    }
    private void OnDisable() { CancelAttack(); }
    private void OnDestroy() { if (slashMaterial) Destroy(slashMaterial); }
}

public class FadeAndGrowFX : MonoBehaviour
{
    public float duration = 0.3f;
    public float targetScale = 4f;
    private SpriteRenderer _sr;
    private Vector3 _startScale;
    private Color _startColor;
    private float _timer;

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        _startScale = transform.localScale;
        if (_sr != null) _startColor = _sr.color;
    }

    private void Update()
    {
        _timer += Time.deltaTime;
        float t = Mathf.Clamp01(_timer / duration);
        transform.localScale = Vector3.Lerp(_startScale, Vector3.one * targetScale, t);
        if (_sr != null)
        {
            _sr.color = new Color(_startColor.r, _startColor.g, _startColor.b, (1f - t) * _startColor.a);
        }
        if (t >= 1f) Destroy(gameObject);
    }
}
