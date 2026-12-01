using UnityEngine;

/// <summary>
/// Subterranean / Ground Burrowing Worm Enemy (Worm.Enemy).
/// Uses custom hand-crafted sprites (WormEnemy_Idle, WormEnemy_Chase).
/// Features surface slithering, lunge biting, contact damage, and ground hugging physics.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[AddComponentMenu("PacketCourier/Enemies/Enemy Worm")]
public class Enemy_Worm : MonoBehaviour, IEnemyDamageable
{
    [Header("Patrol & Combat")]
    public Vector2 pointA = new Vector2(-3.5f, 0f);
    public Vector2 pointB = new Vector2(3.5f, 0f);
    public float patrolSpeed = 1.8f;
    public float chaseSpeed = 4.6f;
    public float detectionRadius = 10f;
    public float chaseRadius = 15f;
    public int hitPoints = 3;
    public float damageAmount = 20f;
    public float damageCooldown = 0.85f;
    public bool stationary = false;

    [Header("Visual & Animation")]
    public Sprite customSprite;
    public SpriteAnimationProfile customProfile;
    public ModularSpriteAnimator customSpriteAnimator;

    public enum State { Idle, Patrol, Chase, Windup, Attack, Recovery, Stunned, Dead }
    public State currentState = State.Patrol;

    public Transform HitTransform => transform;
    public bool IsDead => currentState == State.Dead;

    private Rigidbody2D body;
    private SpriteRenderer sprite;
    private Vector2 home;
    private PlayerHealth player;
    private float direction = 1f;
    private float lockedDirection = 1f;
    private float timer;
    private bool hit;
    private Color baseColor = Color.white;
    private TextMesh warning;
    private bool returning;
    private float lostSight;
    private float _flashTimer;
    private float _contactDamageTimer;
    private float _turnCooldown;
    private int _maxHitPoints;
    private Vector3 _baseScale = Vector3.one;
    private Vector2 _squash = Vector2.one;
    private SpriteRenderer _biteTelegraph;
    private static Sprite _telegraphSprite;

    private static Sprite[] SliceFrames(Sprite[] source, int start, int count)
    {
        if (source == null || source.Length == 0 || count <= 0) return new Sprite[0];
        int s = Mathf.Clamp(start, 0, source.Length - 1);
        int len = Mathf.Min(count, source.Length - s);
        var arr = new Sprite[len];
        for (int i = 0; i < len; i++) arr[i] = source[s + i];
        return arr;
    }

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

    private float ResolveHalfHeight()
    {
        float scaleY = Mathf.Max(0.1f, Mathf.Abs(_baseScale.y > 0.05f ? _baseScale.y : transform.localScale.y));
        if (sprite != null && sprite.sprite != null)
        {
            return (sprite.sprite.rect.height / (2f * sprite.sprite.pixelsPerUnit)) * scaleY;
        }
        var col = GetComponent<Collider2D>();
        if (col != null) return Mathf.Max(0.35f, col.bounds.extents.y);
        return 0.5f * scaleY;
    }

    private float? FindGroundSurfaceY()
    {
        float halfHeight = ResolveHalfHeight();
        Vector2 footOrigin = body.position + Vector2.up * 0.4f;
        float castDist = Mathf.Max(1.8f, halfHeight + 1.5f);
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
            var idleSprites = Resources.LoadAll<Sprite>("EnemySprites/Worm.Enemy/WormEnemy_Idle");
            if (idleSprites != null && idleSprites.Length > 0)
                sprite.sprite = idleSprites[0];
            else if (sprite.sprite == null)
                sprite.sprite = Resources.Load<Sprite>("GeneratedArt/enemy");

            if (sprite.sortingOrder < 8) sprite.sortingOrder = 10;
            baseColor = sprite.color.a < 0.2f ? Color.white : sprite.color;
            sprite.color = baseColor;
        }

        var marker = new GameObject("Worm Warning");
        marker.transform.SetParent(transform, false);
        marker.transform.localPosition = new Vector3(0, 0.95f, 0);
        warning = marker.AddComponent<TextMesh>();
        warning.text = "!";
        warning.fontSize = 40;
        warning.characterSize = 0.07f;
        warning.anchor = TextAnchor.MiddleCenter;
        warning.color = new Color(1f, 0.4f, 0.2f, 1f);
        marker.GetComponent<MeshRenderer>().sortingOrder = 20;
        marker.SetActive(false);

        var telegraphGo = new GameObject("BiteTelegraph");
        telegraphGo.transform.SetParent(transform, false);
        telegraphGo.transform.localPosition = new Vector3(0.85f, 0.05f, 0f);
        _biteTelegraph = telegraphGo.AddComponent<SpriteRenderer>();
        _biteTelegraph.sprite = GetTelegraphSprite();
        _biteTelegraph.sortingOrder = 12;
        _biteTelegraph.color = new Color(1f, 0.35f, 0.15f, 0.55f);
        telegraphGo.SetActive(false);
        DynamicContactShadow.Attach(gameObject, new Vector2(1.0f, 0.22f), 5.5f, 0.42f, 0.25f);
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
            : Resources.Load<SpriteAnimationProfile>("CustomAnimations/Enemy_Worm");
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
            var idleFrames = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Worm.Enemy/WormEnemy_Idle");
            var chaseFrames = ModularSpriteAnimator.LoadSpritesSorted("EnemySprites/Worm.Enemy/WormEnemy_Chase");

            if (idleFrames != null && idleFrames.Length > 0)
            {
                customSpriteAnimator.defaultSprite = idleFrames[0];
                customSpriteAnimator.invertFacing = true; // WormEnemy pixel-art head faces LEFT by default
                customSpriteAnimator.AddState("Idle", idleFrames, 6f, true);
                customSpriteAnimator.AddState("Walk", (chaseFrames != null && chaseFrames.Length > 0) ? chaseFrames : idleFrames, 10f, true);
                if (chaseFrames != null && chaseFrames.Length > 0)
                {
                    customSpriteAnimator.AddState("Chase", chaseFrames, 14f, true);
                    customSpriteAnimator.AddState("Windup", SliceFrames(chaseFrames, 0, 3), 10f, false);
                    customSpriteAnimator.AddState("Attack", SliceFrames(chaseFrames, 0, 7), 16f, false);
                }
                customSpriteAnimator.AddState("Hurt", idleFrames, 12f, false);
                customSpriteAnimator.AddState("Death", idleFrames, 6f, false);
                customSpriteAnimator.visualScaleMultiplier = 1.45f;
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
                customSpriteAnimator.PlaySmart(stationary ? "Idle" : "Walk", 1, "Idle", "Walk");
            }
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
            if (_biteTelegraph != null) _biteTelegraph.gameObject.SetActive(false);
            if (timer <= 0) { currentState = State.Recovery; timer = 0.14f; }
            return;
        }

        if (!player) player = PlayerHealth.Instance;
        if (!player) player = FindAnyObjectByType<PlayerHealth>();
        if (!player || player.isDead)
        {
            body.linearVelocity = Vector2.zero;
            if (_biteTelegraph != null) _biteTelegraph.gameObject.SetActive(false);
            return;
        }

        // Smooth velocity-based vertical ground hugging (NEVER assign body.position directly on Kinematic body!)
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

        Vector2 eyePos = (Vector2)transform.position + Vector2.up * (halfHeight + 0.15f);
        Vector2 targetPos = (Vector2)player.transform.position + Vector2.up * 0.5f;
        Vector2 delta = targetPos - eyePos;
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

        if (safe && (currentState == State.Windup || currentState == State.Attack)) { currentState = State.Patrol; hit = false; }
        if (currentState == State.Windup && timer <= 0) { currentState = State.Attack; timer = 0.22f; hit = false; }
        else if (currentState == State.Attack)
        {
            if (!hit && delta.x * lockedDirection >= -0.35f && Mathf.Abs(delta.x) < 1.9f && Mathf.Abs(delta.y) < 1.45f)
            {
                hit = true;
                var combat = player.GetComponent<PlayerCombat>();
                if (combat != null && combat.IsParrying)
                {
                    combat.OnParrySuccess(damageAmount, PlayerHealth.DamageType.TTLDamage);
                    currentState = State.Stunned;
                    timer = 0.7f;
                    body.linearVelocity = new Vector2(-lockedDirection * 3.8f, 1.4f);
                    warning.gameObject.SetActive(false);
                    if (_biteTelegraph != null) _biteTelegraph.gameObject.SetActive(false);
                    return;
                }
                else if (!player.IsInvulnerable)
                {
                    player.TakeDamage(damageAmount, PlayerHealth.DamageType.TTLDamage);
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
            bool pursuing = !returning && (visible || (currentState == State.Chase && lostSight < 0.85f));
            bool newlyAggroed = pursuing && currentState != State.Chase;
            currentState = pursuing ? State.Chase : State.Patrol;
            if (newlyAggroed) _squash = new Vector2(0.84f, 1.22f);

            if (visible && !returning && Mathf.Abs(delta.x) <= 1.85f && Mathf.Abs(delta.y) < 1.45f)
            {
                currentState = State.Windup;
                lockedDirection = delta.x >= 0f ? 1f : -1f;
                direction = lockedDirection;
                timer = 0.34f;
                JuiceManager.SpawnHitSlashCross(eyePos + new Vector2(lockedDirection * 0.2f, 0.1f), 25f, new Color(1f, 0.55f, 0.2f, 1f), 0.90f);
            }
        }

        float groundCheckDist = Mathf.Max(1.8f, halfHeight + 1.5f);
        float velocity = 0f;
        if (currentState == State.Attack && !stationary)
        {
            float lungeDir = lockedDirection == 0f ? direction : lockedDirection;
            bool canLunge = !IsWallAhead(lungeDir) && HasGroundAt(body.position + new Vector2(lungeDir * 0.55f, 0.3f), groundCheckDist);
            if (canLunge) velocity = lungeDir * 3.6f;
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
            bool groundAhead = HasGroundAt(body.position + new Vector2(direction * 0.55f, 0.3f), groundCheckDist)
                || HasGroundAt(body.position + new Vector2(direction * 0.32f, 0.3f), groundCheckDist);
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
                    bool groundBack = HasGroundAt(body.position + new Vector2(direction * 0.55f, 0.3f), groundCheckDist)
                        || HasGroundAt(body.position + new Vector2(direction * 0.32f, 0.3f), groundCheckDist);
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
            else // Chase: stop at ledges while keeping aggro so Worm still bites when player nears!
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
        if (_biteTelegraph != null)
        {
            _biteTelegraph.gameObject.SetActive(showTelegraph);
            if (showTelegraph)
            {
                float dir = lockedDirection == 0f ? direction : lockedDirection;
                _biteTelegraph.transform.localPosition = new Vector3(dir * 0.9f, 0.05f, 0f);
                _biteTelegraph.transform.localScale = new Vector3(1.4f, currentState == State.Attack ? 0.4f : 0.16f, 1f);
                _biteTelegraph.color = currentState == State.Attack
                    ? new Color(1f, 0.25f, 0.15f, 0.85f)
                    : new Color(1f, 0.75f, 0.15f, 0.55f);
            }
        }

        if (sprite)
        {
            bool flip = direction < 0;
            if (customSpriteAnimator != null && customSpriteAnimator.invertFacing) flip = !flip;
            sprite.flipX = flip;

            if (_flashTimer > 0f) sprite.color = Color.white;
            else if (currentState == State.Windup) sprite.color = Color.Lerp(baseColor, new Color(1f, 0.7f, 0.4f, 1f), 0.6f);
            else if (currentState == State.Attack) sprite.color = Color.Lerp(baseColor, new Color(1f, 0.3f, 0.2f, 1f), 0.7f);
            else sprite.color = baseColor;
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

            string fallback = currentState == State.Windup ? "Attack"
                : (currentState == State.Chase ? "Walk" : "Idle");
            string targetPlay = customSpriteAnimator.HasValidState(preferred) ? preferred
                : (customSpriteAnimator.HasValidState(fallback) ? fallback : "Idle");

            if (!customSpriteAnimator.IsCurrentState(targetPlay))
            {
                customSpriteAnimator.PlaySmart(preferred, 1, fallback, "Chase", "Walk", "Idle");
            }
            customSpriteAnimator.SetFacing(direction);
        }

        Vector2 targetSquash = currentState == State.Windup
            ? new Vector2(0.85f, 1.2f)
            : (currentState == State.Attack ? new Vector2(1.25f, 0.85f) : Vector2.one);
        _squash = Vector2.Lerp(_squash, targetSquash, 16f * Time.fixedDeltaTime);
        transform.localScale = new Vector3(_baseScale.x * _squash.x, _baseScale.y * _squash.y, _baseScale.z);
    }

    public void TakeHit(int damage)
    {
        if (damage <= 0 || currentState == State.Dead) return;
        if (_maxHitPoints < hitPoints) _maxHitPoints = hitPoints;
        hitPoints = Mathf.Max(0, hitPoints - damage);
        _flashTimer = 0.085f;
        _squash = new Vector2(1.3f, 0.75f);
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
        if (_biteTelegraph != null) _biteTelegraph.gameObject.SetActive(false);

        if (hitPoints == 0)
        {
            currentState = State.Dead;
            if (customSpriteAnimator != null && customSpriteAnimator.HasAnyCustomArt())
                customSpriteAnimator.PlaySmart("Death", 1, "Hurt", "Idle");
            if (GameManager.Instance != null)
                OptionalQuestService.ReportKill(GameManager.Instance.currentWorldIndex, "enemy:worm", gameObject.GetHashCode().ToString());
            foreach (var collider in GetComponentsInChildren<Collider2D>()) collider.enabled = false;
            JuiceManager.Hitstop(0.055f);
            JuiceManager.SpawnDataDissolve(transform.position, 12, new Color(0.9f, 0.45f, 0.2f, 1f));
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
                timer = 0.7f;
                _contactDamageTimer = damageCooldown;
                float parryDir = Mathf.Sign(transform.position.x - p.transform.position.x);
                if (parryDir == 0f) parryDir = -direction;
                body.linearVelocity = new Vector2(parryDir * 3.5f, 1.2f);
                if (warning != null) warning.gameObject.SetActive(false);
                if (_biteTelegraph != null) _biteTelegraph.gameObject.SetActive(false);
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
