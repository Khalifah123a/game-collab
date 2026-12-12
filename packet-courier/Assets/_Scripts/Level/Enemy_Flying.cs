using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class Enemy_Flying : MonoBehaviour, IEnemyDamageable
{
    public float patrolRadius = 2f;
    public float patrolSpeed = 1.4f;
    public float detectionRadius = 12f;
    public float chaseRadius = 14f;
    public float chaseSpeed = 5.2f;
    public float attackRange = 3f;
    public float windupTime = 0.45f;
    public float diveSpeed = 10f;
    public float diveDuration = 0.26f;
    public float recoveryTime = 0.9f;
    public int hitPoints = 2;
    public float damageAmount = 12f;

    [Header("Custom Sprite & Animasi (Opsional — Drag Asset Sendiri)")]
    [Tooltip("Opsional: Drag 1 sprite custom langsung ke sini.")]
    public Sprite customSprite;
    [Tooltip("Opsional: Drag SpriteAnimationProfile ke sini (otomatis memuat Resources/CustomAnimations/Enemy_Flying jika ada isinya).")]
    public SpriteAnimationProfile customProfile;
    [Tooltip("Optional ModularSpriteAnimator component for custom friend sprites.")]
    public ModularSpriteAnimator customSpriteAnimator;

    public enum State { Patrol, Chase, Windup, Attack, Recovery, Stunned, Return, Dead }
    public State currentState;
    public Transform HitTransform => transform;
    public bool IsDead => currentState == State.Dead;

    private Rigidbody2D body;
    private SpriteRenderer sprite;
    private TextMesh warning;
    private PlayerHealth player;
    private Vector2 home;
    private Vector2 patrolTarget;
    private Vector2 diveVelocity;
    private float timer;
    private bool damagedThisDive;
    private Color baseColor;
    private float _flashTimer;
    private float _contactDamageTimer;
    private int _maxHitPoints;
    private Vector3 _baseScale = Vector3.one;
    private Vector2 _squash = Vector2.one;
    private SpriteRenderer _diveLaser;
    private bool _parryGlintFired;
    private float _afterimageTimer;
    private Vector2 _lockedTargetPos;

    private static Sprite[] SliceFrames(Sprite[] source, int start, int count)
    {
        if (source == null || source.Length == 0 || count <= 0) return new Sprite[0];
        int s = Mathf.Clamp(start, 0, source.Length - 1);
        int len = Mathf.Min(count, source.Length - s);
        var arr = new Sprite[len];
        for (int i = 0; i < len; i++) arr[i] = source[s + i];
        return arr;
    }

    private void Awake()
    {
        home = transform.position;
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        foreach (var collider in GetComponentsInChildren<Collider2D>()) collider.isTrigger = true;
        sprite = GetComponent<SpriteRenderer>();
        if (sprite == null) sprite = gameObject.AddComponent<SpriteRenderer>();
        if (sprite != null)
        {
            if (sprite.sprite == null || sprite.sprite.name.Contains("Box") || sprite.sprite.name.Contains("enemy_flying"))
            {
                var airSprites = Resources.LoadAll<Sprite>("EnemySprites/Air.Enemy/AirEnemy_Idle");
                if (airSprites != null && airSprites.Length > 0)
                    sprite.sprite = airSprites[0];
                else
                    sprite.sprite = Resources.Load<Sprite>("GeneratedArt/enemy_flying");
            }
            if (sprite.sortingOrder < 8) sprite.sortingOrder = 10;
            baseColor = sprite.color.a < 0.2f ? Color.white : sprite.color;
            sprite.color = baseColor;
        }
        patrolTarget = home + Vector2.right * patrolRadius;

        var marker = new GameObject("Dive warning");
        marker.transform.SetParent(transform, false);
        marker.transform.localPosition = Vector3.up * 0.65f;
        warning = marker.AddComponent<TextMesh>();
        warning.text = "!";
        warning.fontSize = 40;
        warning.characterSize = 0.07f;
        warning.anchor = TextAnchor.MiddleCenter;
        warning.color = Color.yellow;
        marker.GetComponent<MeshRenderer>().sortingOrder = 20;
        marker.SetActive(false);

        var laserGo = new GameObject("DiveLaserTelegraph");
        laserGo.transform.SetParent(transform, false);
        _diveLaser = laserGo.AddComponent<SpriteRenderer>();
        _diveLaser.sprite = CombatAttackFeel.GetJaggedHazardSprite();
        _diveLaser.sortingOrder = 11;
        _diveLaser.color = new Color(1f, 0.85f, 0.2f, 0.55f);
        laserGo.SetActive(false);

        DynamicContactShadow.Attach(gameObject, new Vector2(0.75f, 0.18f), 11.0f, 0.36f, 0.1f);
    }

    public void SetHome(Vector2 newHome)
    {
        home = newHome;
        patrolTarget = home + Vector2.right * patrolRadius;
    }

    private void Start()
    {
        if (home == Vector2.zero && (Vector2)transform.position != Vector2.zero)
        {
            SetHome(transform.position);
        }
        if (body != null)
        {
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
        }
        foreach (var c in GetComponentsInChildren<Collider2D>()) c.isTrigger = true;
        if (sprite == null) sprite = GetComponent<SpriteRenderer>();
        if (sprite == null) sprite = gameObject.AddComponent<SpriteRenderer>();
        if (sprite != null)
        {
            if (sprite.sprite == null || sprite.sprite.name.Contains("Box") || sprite.sprite.name.Contains("enemy_flying"))
            {
                var airSprites = Resources.LoadAll<Sprite>("EnemySprites/Air.Enemy/AirEnemy_Idle");
                if (airSprites != null && airSprites.Length > 0)
                    sprite.sprite = airSprites[0];
                else
                    sprite.sprite = Resources.Load<Sprite>("GeneratedArt/enemy_flying");
            }
            if (sprite.sortingOrder < 8) sprite.sortingOrder = 10;
            if (baseColor.a < 0.2f) baseColor = Color.white;
            sprite.color = baseColor;
        }
        if (transform.localScale.sqrMagnitude < 0.1f) transform.localScale = Vector3.one;
        ApplyCustomArtSetup();
        _baseScale = transform.localScale;
    }

    private void ApplyCustomArtSetup()
    {
        if (customSpriteAnimator == null) customSpriteAnimator = GetComponent<ModularSpriteAnimator>();

        SpriteAnimationProfile resolved = (customProfile != null && customProfile.HasAnyCustomArt())
            ? customProfile
            : Resources.Load<SpriteAnimationProfile>("CustomAnimations/Enemy_Flying");
        if (resolved != null && !resolved.HasAnyCustomArt()) resolved = null;

        bool inlineHasArt = customSpriteAnimator != null && customSpriteAnimator.HasAnyCustomArt();
        if (resolved != null)
        {
            if (customSpriteAnimator == null) customSpriteAnimator = gameObject.AddComponent<ModularSpriteAnimator>();
            customSpriteAnimator.targetRenderer = sprite;
            customSpriteAnimator.ApplyProfile(resolved, overwriteExisting: !inlineHasArt);
        }

        if (customSpriteAnimator == null) customSpriteAnimator = gameObject.AddComponent<ModularSpriteAnimator>();
        if (customSpriteAnimator != null && !customSpriteAnimator.HasAnyCustomArt())
        {
            var idleFrames = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Air.Enemy/AirEnemy_Idle");
            var chaseFrames = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Air.Enemy/AirEnemy_Chase");
            var attackFrames = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Air.Enemy/AirEnemy_Attack");

            if (idleFrames != null && idleFrames.Length > 0)
            {
                customSpriteAnimator.defaultSprite = idleFrames[0];
                customSpriteAnimator.invertFacing = true; // AirEnemy pixel-art dive faces LEFT by default
                customSpriteAnimator.AddState("Idle", idleFrames, 6f, true);
                customSpriteAnimator.AddState("Fly", (chaseFrames != null && chaseFrames.Length > 0) ? chaseFrames : idleFrames, 8f, true);
                customSpriteAnimator.AddState("Walk", idleFrames, 6f, true);
                if (chaseFrames != null && chaseFrames.Length > 0)
                    customSpriteAnimator.AddState("Chase", chaseFrames, 12f, true);
                if (attackFrames != null && attackFrames.Length > 0)
                {
                    customSpriteAnimator.AddState("Windup", SliceFrames(attackFrames, 0, 2), 8f, false);
                    customSpriteAnimator.AddState("Attack", attackFrames, 12f, false);
                }
                customSpriteAnimator.AddState("Hurt", idleFrames, 12f, false);
                customSpriteAnimator.AddState("Death", idleFrames, 8f, false);
                customSpriteAnimator.visualScaleMultiplier = 1.35f;
            }
        }

        if (customSpriteAnimator != null && sprite != null)
        {
            customSpriteAnimator.targetRenderer = sprite;
            customSpriteAnimator.EnsureRenderer();
            if (customSprite != null && customSpriteAnimator.defaultSprite == null)
                customSpriteAnimator.defaultSprite = customSprite;

            if (customSpriteAnimator.HasAnyCustomArt())
            {
                float mult = Mathf.Clamp(customSpriteAnimator.visualScaleMultiplier, 0.25f, 4f);
                transform.localScale = new Vector3(transform.localScale.x * mult, transform.localScale.y * mult, transform.localScale.z);
                if (!customSpriteAnimator.PlaySmart("Fly", 1, "Walk", "Idle"))
                {
                    Sprite fb = customSpriteAnimator.GetFallbackSprite();
                    if (fb != null) sprite.sprite = fb;
                }
            }
        }
        else if (customSprite != null && sprite != null)
        {
            sprite.sprite = customSprite;
        }
    }

    private void FixedUpdate()
    {
        if (IsDead || Time.timeScale == 0) return;
        if (body != null && body.bodyType != RigidbodyType2D.Kinematic)
        {
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
        }
        if (!player) player = PlayerHealth.Instance;
        if (!player) player = FindAnyObjectByType<PlayerHealth>();
        if (!player || player.isDead) { body.linearVelocity = Vector2.zero; return; }

        float step = Time.fixedDeltaTime;
        _contactDamageTimer -= step;
        Vector2 playerPosition = player.transform.position;
        Vector2 delta = playerPosition - body.position;
        bool safe = SafeZone.IsPlayerSafe;
        bool visible = !safe && delta.sqrMagnitude <= detectionRadius * detectionRadius && HasLineOfSight(playerPosition);
        bool beyondLeash = ((Vector2)body.position - home).sqrMagnitude > chaseRadius * chaseRadius;
        timer -= step;
        _flashTimer -= step;

        // Safe Zone cancels a committed dive so the courier cannot be hit mid-air.
        if (safe && (currentState == State.Windup || currentState == State.Attack))
        {
            damagedThisDive = true;
            currentState = State.Patrol;
            body.linearVelocity = Vector2.zero;
        }

        switch (currentState)
        {
            case State.Stunned:
                body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, Vector2.zero, 16f * step);
                if (timer <= 0) BeginRecovery();
                break;
            case State.Windup:
                body.linearVelocity = Vector2.zero;
                _lockedTargetPos = playerPosition;
                if (!_parryGlintFired && timer <= 0.14f)
                {
                    _parryGlintFired = true;
                    CombatAttackFeel.SpawnParryGlint(transform.position + Vector3.up * 0.25f, new Color(1f, 0.88f, 0.22f, 1f), 1.15f);
                }
                if (timer <= 0) BeginDive(playerPosition);
                break;
            case State.Attack:
                body.linearVelocity = diveVelocity;
                _afterimageTimer -= step;
                if (_afterimageTimer <= 0f)
                {
                    _afterimageTimer = 0.055f;
                    CombatAttackFeel.SpawnAfterimage(sprite, new Color(1f, 0.28f, 0.38f, 0.45f), 0.14f);
                }
                TryDamageDuringDive();
                if (HitsTerrain(diveVelocity.normalized, Mathf.Max(0.2f, diveVelocity.magnitude * step)))
                {
                    JuiceManager.SpawnImpactSparks(transform.position + (Vector3)diveVelocity.normalized * 0.35f, new Color(1f, 0.55f, 0.25f, 1f), 0f);
                    JuiceManager.SpawnDustPuff(transform.position);
                    AudioManager.PlayLand();
                    _squash = new Vector2(1.36f, 0.68f);
                    BeginRecovery();
                }
                else if (timer <= 0)
                {
                    BeginRecovery();
                }
                break;
            case State.Recovery:
                body.linearVelocity = Vector2.zero;
                if (timer <= 0) currentState = beyondLeash ? State.Return : State.Patrol;
                break;
            case State.Return:
                MoveTowards(home, chaseSpeed, step);
                if (((Vector2)body.position - home).sqrMagnitude < 0.15f) currentState = State.Patrol;
                break;
            default:
                if (beyondLeash) { currentState = State.Return; break; }
                if (visible)
                {
                    currentState = State.Chase;
                    MoveTowards(playerPosition, chaseSpeed, step);
                    if (delta.sqrMagnitude <= attackRange * attackRange) BeginWindup();
                }
                else
                {
                    currentState = State.Patrol;
                    Patrol(step);
                }
                break;
        }

        if (warning) warning.gameObject.SetActive(currentState == State.Windup);
        if (_diveLaser != null)
        {
            bool showLaser = currentState == State.Windup;
            _diveLaser.gameObject.SetActive(showLaser);
            if (showLaser)
            {
                Vector2 aimDelta = _lockedTargetPos - body.position;
                float len = Mathf.Clamp(aimDelta.magnitude, 1.4f, 6.5f);
                Vector2 dir = aimDelta.sqrMagnitude > 0.01f ? aimDelta.normalized : Vector2.down;
                float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                _diveLaser.transform.localPosition = dir * (len * 0.5f / Mathf.Max(0.2f, _baseScale.x));
                _diveLaser.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
                float laserWidth = Mathf.Lerp(0.18f, 0.07f, 1f - Mathf.Clamp01(timer / Mathf.Max(0.05f, windupTime)));
                _diveLaser.transform.localScale = new Vector3(len / Mathf.Max(0.2f, _baseScale.x), laserWidth, 1f);
                _diveLaser.color = timer <= 0.14f
                    ? new Color(1f, 0.16f, 0.28f, 0.88f)
                    : new Color(1f, 0.82f, 0.20f, 0.48f + 0.22f * Mathf.PingPong(Time.time * 10f, 1f));
            }
        }
        bool hasCustomArt = customSpriteAnimator != null && customSpriteAnimator.HasAnyCustomArt();
        if (sprite)
        {
            if (body.linearVelocity.x != 0)
            {
                bool flip = body.linearVelocity.x < 0;
                if (customSpriteAnimator != null && customSpriteAnimator.invertFacing) flip = !flip;
                sprite.flipX = flip;
            }
            if (_flashTimer > 0f)
            {
                sprite.color = Color.white;
            }
            else if (currentState == State.Windup)
            {
                sprite.color = hasCustomArt ? Color.Lerp(baseColor, new Color(1f, 0.85f, 0.55f, 1f), 0.50f) : Color.yellow;
            }
            else if (currentState == State.Attack)
            {
                sprite.color = hasCustomArt ? Color.Lerp(baseColor, new Color(1f, 0.45f, 0.40f, 1f), 0.50f) : Color.red;
            }
            else
            {
                sprite.color = baseColor;
            }
        }

        if (hasCustomArt)
        {
            string preferred = currentState == State.Dead ? "Death"
                : currentState == State.Stunned ? "Hurt"
                : currentState == State.Windup ? "Windup"
                : currentState == State.Attack ? "Attack"
                : currentState == State.Chase ? "Chase"
                : currentState == State.Recovery ? "Idle"
                : (customSpriteAnimator.HasValidState("Fly") ? "Fly" : "Walk");

            string fallback = currentState == State.Windup ? "Attack" : "Walk";
            string targetPlay = customSpriteAnimator.HasValidState(preferred) ? preferred
                : (customSpriteAnimator.HasValidState(fallback) ? fallback : "Idle");

            if (!customSpriteAnimator.IsCurrentState(targetPlay))
            {
                customSpriteAnimator.PlaySmart(preferred, 1, fallback, "Idle", "Walk");
            }
            if (Mathf.Abs(body.linearVelocity.x) > 0.05f)
            {
                customSpriteAnimator.SetFacing(body.linearVelocity.x);
            }
            else if (player != null && (currentState == State.Windup || currentState == State.Attack))
            {
                float dx = player.transform.position.x - body.position.x;
                if (Mathf.Abs(dx) > 0.05f) customSpriteAnimator.SetFacing(dx);
            }
        }

        Vector2 targetSquash = currentState == State.Windup
            ? new Vector2(0.84f, 1.22f)
            : (currentState == State.Attack ? new Vector2(1.26f, 0.80f) : Vector2.one);
        _squash = Vector2.Lerp(_squash, targetSquash, 16f * step);
        transform.localScale = new Vector3(_baseScale.x * _squash.x, _baseScale.y * _squash.y, _baseScale.z);
    }

    private void Patrol(float step)
    {
        if (((Vector2)body.position - patrolTarget).sqrMagnitude < 0.08f)
            patrolTarget = patrolTarget.x > home.x ? home - Vector2.right * patrolRadius : home + Vector2.right * patrolRadius;
        MoveTowards(patrolTarget, patrolSpeed, step);
    }

    private void MoveTowards(Vector2 target, float speed, float step)
    {
        Vector2 direction = target - body.position;
        if (direction.sqrMagnitude < 0.001f) { body.linearVelocity = Vector2.zero; return; }
        Vector2 velocity = direction.normalized * speed;
        if (HitsTerrain(velocity.normalized, Mathf.Max(0.18f, speed * step)))
        {
            body.linearVelocity = Vector2.zero;
            if (currentState == State.Chase) currentState = State.Return;
            else if (currentState == State.Patrol)
            {
                patrolTarget = patrolTarget.x > home.x ? home - Vector2.right * patrolRadius : home + Vector2.right * patrolRadius;
            }
            return;
        }
        body.linearVelocity = velocity;
    }

    private bool HasLineOfSight(Vector2 target)
    {
        Vector2 start = body.position;
        Vector2 delta = target - start;
        if (delta.sqrMagnitude < 0.01f) return true;
        foreach (var hit in Physics2D.RaycastAll(start, delta.normalized, delta.magnitude))
            if (!hit.collider.isTrigger && hit.collider.attachedRigidbody != body && !hit.collider.GetComponent<PlayerController>()) return false;
        return true;
    }

    private bool HitsTerrain(Vector2 direction, float distance)
    {
        if (direction.sqrMagnitude < 0.001f) return false;
        foreach (var hit in Physics2D.RaycastAll(body.position, direction, distance))
            if (!hit.collider.isTrigger && hit.collider.attachedRigidbody != body && !hit.collider.GetComponent<PlayerController>()) return true;
        return false;
    }

    private void BeginWindup()
    {
        currentState = State.Windup;
        timer = windupTime;
        _parryGlintFired = false;
        _lockedTargetPos = player != null ? (Vector2)player.transform.position : body.position + Vector2.down;
        body.linearVelocity = Vector2.zero;
        JuiceManager.SpawnHitSlashCross(transform.position + Vector3.up * 0.1f, 45f, new Color(1f, 0.78f, 0.22f, 1f), 0.85f);
        AudioManager.Play("sfx_attack", 0.28f, 1.45f);
    }

    private void BeginDive(Vector2 target)
    {
        Vector2 direction = target - body.position;
        if (direction.sqrMagnitude < 0.01f) direction = Vector2.down;
        diveVelocity = direction.normalized * diveSpeed;
        currentState = State.Attack;
        timer = diveDuration;
        damagedThisDive = false;
        _afterimageTimer = 0f;
        AudioManager.Play("sfx_dash", 0.65f, 1.35f);
        JuiceManager.SpawnHitRing(transform.position, new Color(1f, 0.35f, 0.28f, 0.85f), 0.25f, 1.45f, 0.18f);
    }

    private void TryDamageDuringDive()
    {
        if (damagedThisDive || !player || player.IsInvulnerable || SafeZone.IsPlayerSafe) return;
        if (((Vector2)player.transform.position - body.position).sqrMagnitude > 1.15f * 1.15f) return;
        var combat = player.GetComponent<PlayerCombat>();
        if (combat != null && combat.IsParrying)
        {
            damagedThisDive = true;
            combat.OnParrySuccess(damageAmount, PlayerHealth.DamageType.TTLDamage);
            CombatAttackFeel.SpawnParryGlint(transform.position, new Color(0f, 0.94f, 1f, 1f), 1.4f, playSound: false);
            JuiceManager.SpawnHitRing(transform.position, new Color(0f, 0.94f, 1f, 0.9f), 0.25f, 1.6f, 0.22f);
            JuiceManager.Shake(0.28f);
            currentState = State.Stunned;
            timer = 0.6f;
            body.linearVelocity = -diveVelocity.normalized * 4.5f;
            return;
        }
        damagedThisDive = true;
        player.TakeDamage(damageAmount, PlayerHealth.DamageType.TTLDamage);
        JuiceManager.Hitstop(0.035f);
        JuiceManager.Shake(0.22f);
        JuiceManager.SpawnImpactSparks(player.transform.position, new Color(1f, 0.28f, 0.38f, 1f), Mathf.Sign(diveVelocity.x));
        _squash = new Vector2(0.84f, 1.22f);
        var controller = player.GetComponent<PlayerController>();
        if (controller) controller.Knockback(diveVelocity.normalized);
    }

    private void BeginRecovery()
    {
        currentState = State.Recovery;
        timer = recoveryTime;
        body.linearVelocity = Vector2.zero;
    }

    public void TakeHit(int damage)
    {
        if (damage <= 0 || IsDead) return;
        if (_maxHitPoints < hitPoints) _maxHitPoints = hitPoints;
        hitPoints = Mathf.Max(0, hitPoints - damage);
        _flashTimer = 0.09f;
        if (sprite)
        {
            sprite.color = Color.white;
            HitFlashHelper.TriggerWhiteFlash(this, sprite, 0.065f);
        }
        EnemyMiniHealthBar.ShowOrUpdate(transform, hitPoints, Mathf.Max(1, _maxHitPoints), 0.92f);

        float knockbackDir = 1f;
        if (player != null) knockbackDir = Mathf.Sign(transform.position.x - player.transform.position.x);
        else if (PlayerHealth.Instance != null) knockbackDir = Mathf.Sign(transform.position.x - PlayerHealth.Instance.transform.position.x);
        if (knockbackDir == 0f) knockbackDir = 1f;

        body.linearVelocity = new Vector2(knockbackDir * 4.2f, 1.8f);

        if (hitPoints == 0)
        {
            currentState = State.Dead;
            if (GameManager.Instance != null)
                OptionalQuestService.ReportKill(GameManager.Instance.currentWorldIndex, "enemy:flying", gameObject.GetHashCode().ToString());
            foreach (var collider in GetComponents<Collider2D>()) collider.enabled = false;
            JuiceManager.Hitstop(0.045f);
            JuiceManager.SpawnDataDissolve(transform.position, 14, new Color(0.2f, 0.9f, 1f, 1f));
            AudioManager.PlayEnemyDissolve();
            if (sprite) { sprite.color = new Color(1, 1, 1, 0.4f); transform.localScale *= 0.65f; }
            Destroy(gameObject, 0.15f);
            return;
        }
        currentState = State.Stunned;
        timer = 0.2f;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandlePlayerContact(other);
        if (other.GetComponent<SafeZone>() != null || other.GetComponent<WorldDoor>() != null)
        {
            currentState = State.Return;
            body.linearVelocity = -body.linearVelocity;
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        HandlePlayerContact(other);
    }

    private void HandlePlayerContact(Collider2D other)
    {
        if (IsDead || SafeZone.IsPlayerSafe || _contactDamageTimer > 0f
            || currentState == State.Stunned || currentState == State.Recovery || currentState == State.Attack)
            return;
        var p = other.GetComponentInParent<PlayerHealth>();
        if (p != null && !p.isDead)
        {
            var combat = p.GetComponent<PlayerCombat>();
            if (combat != null && combat.IsParrying)
            {
                combat.OnParrySuccess(damageAmount, PlayerHealth.DamageType.TTLDamage);
                currentState = State.Stunned;
                timer = 0.6f;
                _contactDamageTimer = 0.7f;
                float parryDir = Mathf.Sign(transform.position.x - p.transform.position.x);
                if (parryDir == 0f) parryDir = 1f;
                body.linearVelocity = new Vector2(parryDir * 3.5f, 1.5f);
                return;
            }
            if (!p.IsInvulnerable)
            {
                _contactDamageTimer = 0.75f;
                p.TakeDamage(damageAmount, PlayerHealth.DamageType.TTLDamage);
                var pc = p.GetComponent<PlayerController>();
                if (pc != null)
                {
                    float pushDir = Mathf.Sign(p.transform.position.x - transform.position.x);
                    if (pushDir == 0f) pushDir = 1f;
                    pc.Knockback(new Vector2(pushDir, 0));
                }
            }
        }
    }
}
