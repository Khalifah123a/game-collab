using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Enemy_Patrol : MonoBehaviour, IEnemyDamageable
{
    public Vector2 pointA = new Vector2(-2, 0), pointB = new Vector2(2, 0);
    public float patrolSpeed = 2, detectionRadius = 10, chaseSpeed = 4.5f;
    public float chaseRadius = 16;
    public int hitPoints = 2;
    public float damageAmount = 15, damageCooldown = 0.8f, damageTriggerRadius = 1.5f;
    public bool stationary;
    [Header("Custom Sprite & Animasi (Opsional — Drag Asset Sendiri)")]
    [Tooltip("Opsional: Drag 1 sprite custom langsung ke sini.")]
    public Sprite customSprite;
    [Tooltip("Opsional: Drag SpriteAnimationProfile ke sini (otomatis memuat Resources/CustomAnimations/Enemy_Patrol jika ada isinya).")]
    public SpriteAnimationProfile customProfile;
    [Tooltip("Optional ModularSpriteAnimator component for custom friend sprites.")]
    public ModularSpriteAnimator customSpriteAnimator;
    public enum State { Patrol, Chase, Windup, Attack, Recovery, Stunned, Dead }
    public State currentState;
    public Transform HitTransform => transform;
    public bool IsDead => currentState == State.Dead;
    private Rigidbody2D body;
    private SpriteRenderer sprite;
    private Vector2 home;
    private PlayerHealth player;
    private float direction = 1, lockedDirection, timer;
    private bool hit;
    private Color baseColor;
    private TextMesh warning;
    private bool returning;
    private float lostSight;
    private float _flashTimer;
    private float _contactDamageTimer;
    private float _turnCooldown;
    private int _maxHitPoints;
    private Vector3 _baseScale = Vector3.one;
    private Vector2 _squash = Vector2.one;
    private SpriteRenderer _slashTelegraph;
    private bool _parryGlintFired;
    private float _attackLungeSpeed;
    private float _afterimageTimer;

    private static Sprite[] SliceFrames(Sprite[] source, int start, int count)
    {
        if (source == null || source.Length == 0 || count <= 0) return new Sprite[0];
        int s = Mathf.Clamp(start, 0, source.Length - 1);
        int len = Mathf.Min(count, source.Length - s);
        var arr = new Sprite[len];
        for (int i = 0; i < len; i++) arr[i] = source[s + i];
        return arr;
    }

    private float ResolveHalfHeight()
    {
        float scaleY = Mathf.Max(0.1f, Mathf.Abs(_baseScale.y > 0.05f ? _baseScale.y : transform.localScale.y));
        if (sprite != null && sprite.sprite != null)
        {
            return (sprite.sprite.rect.height / (2f * sprite.sprite.pixelsPerUnit)) * scaleY;
        }
        var col = GetComponent<Collider2D>();
        if (col != null) return Mathf.Max(0.35f, col.bounds.extents.y);
        return 0.6f * scaleY;
    }

    private float? FindGroundSurfaceY()
    {
        float halfHeight = ResolveHalfHeight();
        Vector2 footOrigin = body.position + Vector2.up * 0.4f;
        float castDist = Mathf.Max(1.6f, halfHeight + 1.4f);
        RaycastHit2D bestHit = default;
        float bestDist = float.MaxValue;
        foreach (var groundHit in Physics2D.RaycastAll(footOrigin, Vector2.down, castDist))
        {
            if (groundHit.collider != null && !groundHit.collider.isTrigger && groundHit.collider.gameObject != gameObject
                && !groundHit.collider.transform.IsChildOf(transform)
                && groundHit.collider.GetComponentInParent<PlayerController>() == null
                && groundHit.collider.GetComponentInParent<IEnemyDamageable>() == null
                && groundHit.normal.y > 0.5f && groundHit.distance < bestDist)
            {
                bestDist = groundHit.distance;
                bestHit = groundHit;
            }
        }
        return bestHit.collider != null ? bestHit.point.y : (float?)null;
    }

    private void Awake()
    {
        home = transform.position;
        _baseScale = transform.localScale;
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        foreach (var collider in GetComponentsInChildren<Collider2D>()) collider.isTrigger = true;
        sprite = GetComponent<SpriteRenderer>();
        if (sprite == null) sprite = gameObject.AddComponent<SpriteRenderer>();
        if (customSpriteAnimator == null) customSpriteAnimator = GetComponent<ModularSpriteAnimator>();
        if (customSpriteAnimator != null && sprite != null)
        {
            customSpriteAnimator.targetRenderer = sprite;
            customSpriteAnimator.EnsureRenderer();
        }
        if (sprite != null)
        {
            if (sprite.sprite == null || sprite.sprite.name.Contains("Box") || sprite.sprite.name.Equals("enemy", System.StringComparison.OrdinalIgnoreCase))
            {
                var groundSprites = Resources.LoadAll<Sprite>("EnemySprites/Ground.Enemy/GroundEnemy_Idle");
                if (groundSprites != null && groundSprites.Length > 0)
                    sprite.sprite = groundSprites[0];
                else
                    sprite.sprite = Resources.Load<Sprite>("GeneratedArt/enemy");
            }
            if (sprite.sortingOrder < 8) sprite.sortingOrder = 10;
            baseColor = sprite.color.a < 0.2f ? Color.white : sprite.color;
            sprite.color = baseColor;
        }
        var marker = new GameObject("Attack warning");
        marker.transform.SetParent(transform, false); marker.transform.localPosition = new Vector3(0, 1, 0);
        warning = marker.AddComponent<TextMesh>(); warning.text = "!"; warning.fontSize = 40; warning.characterSize = 0.07f;
        warning.anchor = TextAnchor.MiddleCenter; warning.color = Color.yellow;
        marker.GetComponent<MeshRenderer>().sortingOrder = 20; marker.SetActive(false);

        var telegraphGo = new GameObject("SlashTelegraph");
        telegraphGo.transform.SetParent(transform, false);
        telegraphGo.transform.localPosition = new Vector3(0.85f, 0.05f, 0f);
        _slashTelegraph = telegraphGo.AddComponent<SpriteRenderer>();
        _slashTelegraph.sprite = CombatAttackFeel.GetJaggedHazardSprite();
        _slashTelegraph.sortingOrder = 12;
        _slashTelegraph.color = new Color(1f, 0.85f, 0.15f, 0.65f);
        telegraphGo.SetActive(false);
        DynamicContactShadow.Attach(gameObject, new Vector2(0.95f, 0.22f), 5.5f, 0.40f, 0.25f);
    }

    public void SetHome(Vector2 newHome)
    {
        home = newHome;
    }

    public void SnapToGroundSurface()
    {
        float halfHeight = ResolveHalfHeight();
        Vector2 origin = (Vector2)transform.position + Vector2.up * 1.5f;
        RaycastHit2D bestHit = default;
        float bestDist = float.MaxValue;
        foreach (var groundHit in Physics2D.RaycastAll(origin, Vector2.down, 6.0f))
        {
            if (groundHit.collider == null || groundHit.collider.isTrigger) continue;
            if (groundHit.collider.gameObject == gameObject) continue;
            if (groundHit.collider.transform.IsChildOf(transform)) continue;
            if (groundHit.collider.GetComponentInParent<PlayerController>() != null) continue;
            if (groundHit.collider.GetComponentInParent<IEnemyDamageable>() != null) continue;
            if (groundHit.normal.y < 0.5f) continue;
            if (groundHit.distance < bestDist)
            {
                bestDist = groundHit.distance;
                bestHit = groundHit;
            }
        }

        if (bestHit.collider != null)
        {
            float targetY = bestHit.point.y + halfHeight;
            transform.position = new Vector3(transform.position.x, targetY, transform.position.z);
            home = new Vector2(home.x, targetY);
            if (body != null) body.position = new Vector2(body.position.x, targetY);
        }
    }

    private void Start()
    {
        if (home == Vector2.zero && (Vector2)transform.position != Vector2.zero)
        {
            home = transform.position;
        }
        if (Mathf.Abs(pointA.x - pointB.x) < 0.5f)
        {
            pointA = new Vector2(-3.5f, 0f);
            pointB = new Vector2(3.5f, 0f);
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
            if (sprite.sprite == null || sprite.sprite.name.Contains("Box") || sprite.sprite.name.Equals("enemy", System.StringComparison.OrdinalIgnoreCase))
            {
                var groundSprites = Resources.LoadAll<Sprite>("EnemySprites/Ground.Enemy/GroundEnemy_Idle");
                if (groundSprites != null && groundSprites.Length > 0)
                    sprite.sprite = groundSprites[0];
                else
                    sprite.sprite = Resources.Load<Sprite>("GeneratedArt/enemy");
            }
            if (sprite.sortingOrder < 8) sprite.sortingOrder = 10;
            if (baseColor.a < 0.2f) baseColor = Color.white;
            sprite.color = baseColor;
        }
        if (transform.localScale.sqrMagnitude < 0.1f) transform.localScale = Vector3.one;
        _baseScale = transform.localScale;

        ApplyCustomArtSetup();
        SnapToGroundSurface();
    }

    private void ApplyCustomArtSetup()
    {
        if (customSpriteAnimator == null) customSpriteAnimator = GetComponent<ModularSpriteAnimator>();

        SpriteAnimationProfile resolved = (customProfile != null && customProfile.HasAnyCustomArt())
            ? customProfile
            : Resources.Load<SpriteAnimationProfile>("CustomAnimations/Enemy_Patrol");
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
            var idleFrames = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Ground.Enemy/GroundEnemy_Idle");
            var chaseFrames = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Ground.Enemy/GroundEnemy_Chase");
            var attackFrames = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Ground.Enemy/GroundEnemy_Attack");

            if (idleFrames != null && idleFrames.Length > 0)
            {
                customSpriteAnimator.defaultSprite = idleFrames[0];
                customSpriteAnimator.invertFacing = true; // GroundEnemy pixel-art faces LEFT by default
                customSpriteAnimator.AddState("Idle", idleFrames, 7f, true);
                customSpriteAnimator.AddState("Walk", (chaseFrames != null && chaseFrames.Length > 0) ? chaseFrames : idleFrames, 9f, true);
                if (chaseFrames != null && chaseFrames.Length > 0)
                    customSpriteAnimator.AddState("Chase", chaseFrames, 13f, true);
                if (attackFrames != null && attackFrames.Length > 0)
                {
                    customSpriteAnimator.AddState("Windup", SliceFrames(attackFrames, 0, 2), 8f, false);
                    customSpriteAnimator.AddState("Attack", attackFrames, 13f, false);
                }
                customSpriteAnimator.AddState("Hurt", idleFrames, 12f, false);
                customSpriteAnimator.AddState("Death", idleFrames, 8f, false);
                customSpriteAnimator.visualScaleMultiplier = 1.6f;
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
                _baseScale = new Vector3(_baseScale.x * mult, _baseScale.y * mult, _baseScale.z);
                transform.localScale = _baseScale;
                if (!customSpriteAnimator.PlaySmart(stationary ? "Idle" : "Walk", 1, "Idle", "Walk"))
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

    private bool HasGroundAt(Vector2 checkOrigin, float checkDist)
    {
        foreach (var groundHit in Physics2D.RaycastAll(checkOrigin, Vector2.down, checkDist))
        {
            if (groundHit.collider != null && !groundHit.collider.isTrigger
                && groundHit.collider.gameObject != gameObject
                && !groundHit.collider.transform.IsChildOf(transform)
                && groundHit.collider.GetComponentInParent<PlayerController>() == null
                && groundHit.collider.GetComponentInParent<IEnemyDamageable>() == null
                && groundHit.normal.y > 0.5f)
            {
                return true;
            }
        }
        return false;
    }

    private bool IsWallAhead(float dir)
    {
        foreach (var wall in Physics2D.RaycastAll(body.position + Vector2.up * 0.25f, Vector2.right * dir, 0.72f))
        {
            if (wall.collider != null && !wall.collider.isTrigger
                && wall.collider.gameObject != gameObject
                && !wall.collider.transform.IsChildOf(transform)
                && wall.collider.GetComponentInParent<PlayerController>() == null
                && wall.collider.GetComponentInParent<IEnemyDamageable>() == null
                && wall.collider.GetComponent<PlatformEffector2D>() == null
                && Mathf.Abs(wall.normal.x) > 0.65f)
            {
                return true;
            }
        }
        return false;
    }

    private void FixedUpdate()
    {
        if (currentState == State.Dead) return;
        _flashTimer -= Time.fixedDeltaTime;
        _contactDamageTimer -= Time.fixedDeltaTime;
        if (_turnCooldown > 0f) _turnCooldown -= Time.fixedDeltaTime;
        if (body != null && body.bodyType != RigidbodyType2D.Kinematic)
        {
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
        }
        float halfHeight = ResolveHalfHeight();
        float? groundY = FindGroundSurfaceY();

        if (currentState == State.Stunned)
        {
            timer -= Time.fixedDeltaTime;
            float vx = Mathf.MoveTowards(body.linearVelocity.x, 0f, 18f * Time.fixedDeltaTime);
            float vy = body.linearVelocity.y - 22f * Time.fixedDeltaTime;
            if (groundY.HasValue)
            {
                float targetY = groundY.Value + halfHeight;
                if (body.position.y <= targetY + 0.04f && vy <= 0f)
                {
                    vy = Mathf.Clamp((targetY - body.position.y) * 18f, -10f, 10f);
                }
            }
            body.linearVelocity = new Vector2(vx, vy);
            if (_slashTelegraph != null) _slashTelegraph.gameObject.SetActive(false);
            if (timer <= 0) { currentState = State.Recovery; timer = 0.14f; }
            return;
        }
        if (!player) player = PlayerHealth.Instance;
        if (!player) player = FindAnyObjectByType<PlayerHealth>();
        if (!player || player.isDead)
        {
            body.linearVelocity = Vector2.zero;
            if (_slashTelegraph != null) _slashTelegraph.gameObject.SetActive(false);
            return;
        }

        // Smooth velocity-based vertical ground hugging (NEVER assign body.position directly, which cancels kinematic linearVelocity!)
        float groundFollowVy = 0f;
        if (groundY.HasValue)
        {
            float targetY = groundY.Value + halfHeight;
            float yErr = targetY - body.position.y;
            if (Mathf.Abs(yErr) > 0.01f)
            {
                groundFollowVy = Mathf.Clamp(yErr * 16f, -12f, 12f);
            }
        }

        Vector2 eyePos = (Vector2)transform.position + Vector2.up * (halfHeight + 0.2f);
        Vector2 playerCenter = (Vector2)player.transform.position + Vector2.up * 0.5f;
        Vector2 delta = playerCenter - eyePos;
        timer -= Time.fixedDeltaTime;
        bool safe = SafeZone.IsPlayerSafe;
        bool visible = !safe && delta.magnitude < detectionRadius && Mathf.Abs(delta.y) < 4.5f;
        if (visible)
        {
            foreach (var wall in Physics2D.RaycastAll(eyePos, delta.normalized, delta.magnitude))
            {
                if (wall.collider != null && !wall.collider.isTrigger && wall.collider.gameObject != gameObject
                    && !wall.collider.transform.IsChildOf(transform)
                    && wall.collider.GetComponentInParent<PlayerController>() == null
                    && wall.collider.GetComponentInParent<IEnemyDamageable>() == null
                    && wall.collider.GetComponent<PlatformEffector2D>() == null)
                {
                    visible = false;
                    break;
                }
            }
        }
        // Safe Zone drops the telegraph mid-swing as well as blocking a fresh one.
        if (safe && (currentState == State.Windup || currentState == State.Attack)) { currentState = State.Patrol; hit = false; _parryGlintFired = false; }
        if (currentState == State.Windup)
        {
            if (!_parryGlintFired && timer <= 0.13f)
            {
                _parryGlintFired = true;
                CombatAttackFeel.SpawnParryGlint(eyePos + new Vector2(lockedDirection * 0.40f, 0.25f), new Color(1f, 0.88f, 0.22f, 1f), 1.15f);
            }
            if (timer <= 0f)
            {
                currentState = State.Attack;
                timer = 0.20f;
                hit = false;
                _attackLungeSpeed = 6.8f;
                _afterimageTimer = 0f;
                CombatAttackFeel.SpawnSlashWave(eyePos + new Vector2(lockedDirection * 0.85f, 0.05f), lockedDirection, new Color(1f, 0.22f, 0.32f, 0.95f), 1.15f, isBite: false);
                JuiceManager.SpawnDustPuff(transform.position + new Vector3(-lockedDirection * 0.3f, 0.08f, 0f));
                AudioManager.Play("sfx_attack", 0.65f, 0.88f);
            }
        }
        else if (currentState == State.Attack)
        {
            _afterimageTimer -= Time.fixedDeltaTime;
            if (_afterimageTimer <= 0f)
            {
                _afterimageTimer = 0.06f;
                CombatAttackFeel.SpawnAfterimage(sprite, new Color(1f, 0.28f, 0.38f, 0.45f), 0.14f);
            }
            if (!hit && delta.x * lockedDirection >= -0.35f && Mathf.Abs(delta.x) < 1.85f && Mathf.Abs(delta.y) < 1.3f)
            {
                hit = true;
                var combat = player.GetComponent<PlayerCombat>();
                if (combat != null && combat.IsParrying)
                {
                    combat.OnParrySuccess(damageAmount, PlayerHealth.DamageType.TTLDamage);
                    CombatAttackFeel.SpawnParryGlint(eyePos + new Vector2(lockedDirection * 0.4f, 0.15f), new Color(0f, 0.94f, 1f, 1f), 1.45f, playSound: false);
                    JuiceManager.SpawnHitRing(eyePos, new Color(0f, 0.94f, 1f, 0.9f), 0.25f, 1.5f, 0.20f);
                    JuiceManager.Shake(0.28f);
                    currentState = State.Stunned;
                    timer = 0.65f;
                    body.linearVelocity = new Vector2(-lockedDirection * 3.8f, 1.4f);
                    warning.gameObject.SetActive(false);
                    if (_slashTelegraph != null) _slashTelegraph.gameObject.SetActive(false);
                    return;
                }
                else if (!player.IsInvulnerable)
                {
                    player.TakeDamage(damageAmount, PlayerHealth.DamageType.TTLDamage);
                    JuiceManager.Hitstop(0.035f);
                    JuiceManager.Shake(0.20f);
                    JuiceManager.SpawnImpactSparks(playerCenter, new Color(1f, 0.28f, 0.38f, 1f), lockedDirection);
                    _squash = new Vector2(0.84f, 1.18f);
                    var pc = player.GetComponent<PlayerController>();
                    if (pc != null) pc.Knockback(new Vector2(lockedDirection, 0));
                }
            }
            if (timer <= 0) { currentState = State.Recovery; timer = damageCooldown; }
        }
        else if (currentState == State.Recovery && timer <= 0) currentState = State.Patrol;
        if (currentState == State.Patrol || currentState == State.Chase)
        {
            lostSight = visible ? 0 : lostSight + Time.fixedDeltaTime;
            if (safe) returning = true;
            if (Mathf.Abs(body.position.x - home.x) >= chaseRadius) returning = true;
            if (returning && Mathf.Abs(body.position.x - home.x) < 1.0f) returning = false;
            if (!safe && visible && Mathf.Abs(body.position.x - home.x) < chaseRadius * 0.85f) returning = false;
            bool pursuing = !returning && (visible || (currentState == State.Chase && lostSight < 0.75f));
            bool newlyAggroed = pursuing && currentState != State.Chase;
            currentState = pursuing ? State.Chase : State.Patrol;
            if (newlyAggroed) _squash = new Vector2(0.84f, 1.22f);
            if (visible && !returning && Mathf.Abs(delta.x) <= 1.75f && Mathf.Abs(delta.y) < 1.3f)
            {
                currentState = State.Windup;
                lockedDirection = delta.x >= 0f ? 1f : -1f;
                direction = lockedDirection;
                timer = 0.36f;
                _parryGlintFired = false;
                JuiceManager.SpawnHitSlashCross(eyePos + new Vector2(lockedDirection * 0.2f, 0.1f), 25f, new Color(1f, 0.85f, 0.25f, 1f), 0.85f);
                AudioManager.Play("sfx_attack", 0.30f, 0.66f);
            }
        }

        float groundCheckDist = Mathf.Max(1.8f, halfHeight + 1.5f);
        float velocity = 0f;
        if (currentState == State.Windup && !stationary)
        {
            float backDir = -(lockedDirection == 0f ? direction : lockedDirection);
            bool canCoilBack = !IsWallAhead(backDir) && HasGroundAt(body.position + new Vector2(backDir * 0.45f, 0.25f), groundCheckDist);
            if (canCoilBack && timer > 0.14f) velocity = backDir * 0.75f;
        }
        else if (currentState == State.Attack && !stationary)
        {
            float lungeDir = lockedDirection == 0f ? direction : lockedDirection;
            bool canLunge = !IsWallAhead(lungeDir) && HasGroundAt(body.position + new Vector2(lungeDir * 0.55f, 0.25f), groundCheckDist);
            _attackLungeSpeed = Mathf.MoveTowards(_attackLungeSpeed, 0f, 34f * Time.fixedDeltaTime);
            if (canLunge) velocity = lungeDir * Mathf.Max(1.2f, _attackLungeSpeed);
        }
        else if (currentState == State.Patrol || currentState == State.Chase)
        {
            float x = body.position.x;
            if (currentState == State.Chase)
            {
                if (Mathf.Abs(delta.x) > 0.12f) direction = delta.x > 0f ? 1f : -1f;
            }
            else if (returning)
            {
                direction = (home.x - x) >= 0f ? 1f : -1f;
            }
            else if (_turnCooldown <= 0f)
            {
                if (x <= home.x + pointA.x) { direction = 1f; _turnCooldown = 0.15f; }
                else if (x >= home.x + pointB.x) { direction = -1f; _turnCooldown = 0.15f; }
            }

            bool inside = Mathf.Abs(x + direction * 0.3f - home.x) <= chaseRadius + 0.5f;
            bool groundAhead = HasGroundAt(body.position + new Vector2(direction * 0.55f, 0.25f), groundCheckDist)
                || HasGroundAt(body.position + new Vector2(direction * 0.32f, 0.25f), groundCheckDist);
            bool blocked = IsWallAhead(direction);

            if (currentState == State.Patrol)
            {
                if (blocked || !groundAhead)
                {
                    if (_turnCooldown <= 0f)
                    {
                        direction = -direction;
                        _turnCooldown = 0.22f;
                    }
                    bool groundBack = HasGroundAt(body.position + new Vector2(direction * 0.55f, 0.25f), groundCheckDist)
                        || HasGroundAt(body.position + new Vector2(direction * 0.32f, 0.25f), groundCheckDist);
                    if (!stationary && groundBack && !IsWallAhead(direction))
                    {
                        velocity = direction * patrolSpeed;
                    }
                }
                else if (inside && !stationary)
                {
                    velocity = direction * patrolSpeed;
                }
            }
            else // Chase: keep facing player at ledges without losing aggro or bouncing back into returning!
            {
                if (inside && groundAhead && !blocked && !stationary)
                {
                    velocity = direction * chaseSpeed;
                }
            }
        }
        body.linearVelocity = new Vector2(velocity, groundFollowVy);
        bool showTelegraph = currentState == State.Windup || currentState == State.Attack;
        warning.gameObject.SetActive(showTelegraph);
        if (_slashTelegraph != null)
        {
            _slashTelegraph.gameObject.SetActive(showTelegraph);
            if (showTelegraph)
            {
                float dir = lockedDirection == 0f ? direction : lockedDirection;
                _slashTelegraph.transform.localPosition = new Vector3(dir * 0.9f, 0.05f, 0f);
                _slashTelegraph.transform.localScale = new Vector3(1.35f, currentState == State.Attack ? 0.36f : 0.14f, 1f);
                _slashTelegraph.color = currentState == State.Attack
                    ? new Color(1f, 0.22f, 0.18f, 0.85f)
                    : new Color(1f, 0.88f, 0.18f, 0.45f + 0.25f * Mathf.PingPong(Time.time * 8f, 1f));
            }
        }
        if (sprite)
        {
            bool flip = direction < 0;
            if (customSpriteAnimator != null && customSpriteAnimator.invertFacing) flip = !flip;
            sprite.flipX = flip;
            if (_flashTimer > 0f)
            {
                sprite.color = Color.white;
            }
            else if (currentState == State.Windup)
            {
                // Subtle warm telegraph coil instead of garish solid yellow tint
                sprite.color = Color.Lerp(baseColor, new Color(1f, 0.85f, 0.55f, 1f), 0.55f);
            }
            else if (currentState == State.Attack)
            {
                sprite.color = Color.Lerp(baseColor, new Color(1f, 0.45f, 0.40f, 1f), 0.55f);
            }
            else
            {
                sprite.color = baseColor;
            }
        }

        if (customSpriteAnimator != null && customSpriteAnimator.HasAnyCustomArt())
        {
            bool isMoving = Mathf.Abs(velocity) > 0.1f;
            string preferred = currentState == State.Dead ? "Death"
                : currentState == State.Stunned ? "Hurt"
                : currentState == State.Windup ? "Windup"
                : currentState == State.Attack ? "Attack"
                : currentState == State.Chase ? (isMoving ? "Chase" : "Idle")
                : currentState == State.Patrol ? (isMoving ? "Walk" : "Idle")
                : "Idle";

            string fallback = currentState == State.Chase ? "Walk"
                : currentState == State.Windup ? "Attack"
                : "Idle";

            string targetPlay = customSpriteAnimator.HasValidState(preferred) ? preferred
                : (customSpriteAnimator.HasValidState(fallback) ? fallback : "Idle");

            if (!customSpriteAnimator.IsCurrentState(targetPlay))
            {
                customSpriteAnimator.PlaySmart(preferred, 1, fallback, "Idle", "Walk");
            }
            customSpriteAnimator.SetFacing(direction);
        }

        Vector2 targetSquash = currentState == State.Windup
            ? new Vector2(0.80f, 1.24f)
            : (currentState == State.Attack ? new Vector2(1.28f, 0.80f) : Vector2.one);
        _squash = Vector2.Lerp(_squash, targetSquash, 16f * Time.fixedDeltaTime);
        transform.localScale = new Vector3(_baseScale.x * _squash.x, _baseScale.y * _squash.y, _baseScale.z);
    }

    public void TakeHit(int damage)
    {
        if (damage <= 0 || currentState == State.Dead) return;
        if (_maxHitPoints < hitPoints) _maxHitPoints = hitPoints;
        hitPoints = Mathf.Max(0, hitPoints - damage);
        _flashTimer = 0.085f;
        _squash = new Vector2(1.24f, 0.78f);
        if (sprite)
        {
            sprite.color = Color.white;
            HitFlashHelper.TriggerWhiteFlash(this, sprite, 0.065f);
        }
        EnemyMiniHealthBar.ShowOrUpdate(transform, hitPoints, Mathf.Max(1, _maxHitPoints), ResolveHalfHeight() + 0.45f);

        float knockbackDir = 1f;
        if (player != null) knockbackDir = Mathf.Sign(transform.position.x - player.transform.position.x);
        else if (PlayerHealth.Instance != null) knockbackDir = Mathf.Sign(transform.position.x - PlayerHealth.Instance.transform.position.x);
        if (knockbackDir == 0f) knockbackDir = -direction;

        body.linearVelocity = new Vector2(knockbackDir * 4.5f, 1.8f);
        warning.gameObject.SetActive(false);
        if (_slashTelegraph != null) _slashTelegraph.gameObject.SetActive(false);

        if (hitPoints == 0)
        {
            currentState = State.Dead;
            if (customSpriteAnimator != null && customSpriteAnimator.HasAnyCustomArt())
                customSpriteAnimator.PlaySmart("Death", 1, "Hurt", "Idle");
            if (GameManager.Instance != null)
                OptionalQuestService.ReportKill(GameManager.Instance.currentWorldIndex, "enemy:patrol", gameObject.GetHashCode().ToString());
            foreach (var collider in GetComponentsInChildren<Collider2D>()) collider.enabled = false;
            JuiceManager.Hitstop(0.055f);
            JuiceManager.SpawnDataDissolve(transform.position, 12, new Color(1f, 0.42f, 0.30f, 1f));
            AudioManager.PlayEnemyDissolve();
            if (sprite) { sprite.color = new Color(1, 1, 1, 0.4f); transform.localScale *= 0.6f; }
            Destroy(gameObject, 0.15f);
        }
        else
        {
            currentState = State.Stunned;
            timer = 0.22f;
            if (customSpriteAnimator != null && customSpriteAnimator.HasAnyCustomArt())
                customSpriteAnimator.PlaySmart("Hurt", 1, "Idle");
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandlePlayerContact(other);
        if (other.GetComponent<SafeZone>() != null || other.GetComponent<WorldDoor>() != null)
        {
            direction = -direction;
            currentState = State.Patrol;
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        HandlePlayerContact(other);
    }

    private void HandlePlayerContact(Collider2D other)
    {
        if (currentState == State.Dead || currentState == State.Stunned || SafeZone.IsPlayerSafe || _contactDamageTimer > 0f) return;
        var p = other.GetComponentInParent<PlayerHealth>();
        if (p != null && !p.isDead)
        {
            var combat = p.GetComponent<PlayerCombat>();
            if (combat != null && combat.IsParrying)
            {
                combat.OnParrySuccess(damageAmount, PlayerHealth.DamageType.TTLDamage);
                currentState = State.Stunned;
                timer = 0.65f;
                _contactDamageTimer = damageCooldown;
                float parryDir = Mathf.Sign(transform.position.x - p.transform.position.x);
                if (parryDir == 0f) parryDir = -direction;
                body.linearVelocity = new Vector2(parryDir * 3.5f, 1.2f);
                if (warning != null) warning.gameObject.SetActive(false);
                if (_slashTelegraph != null) _slashTelegraph.gameObject.SetActive(false);
                return;
            }
            if (!p.IsInvulnerable)
            {
                _contactDamageTimer = Mathf.Max(0.45f, damageCooldown);
                p.TakeDamage(damageAmount, PlayerHealth.DamageType.TTLDamage);
                var pc = p.GetComponent<PlayerController>();
                if (pc != null)
                {
                    float pushDir = Mathf.Sign(p.transform.position.x - transform.position.x);
                    if (pushDir == 0f) pushDir = direction;
                    pc.Knockback(new Vector2(pushDir, 0));
                }
            }
        }
    }
}
