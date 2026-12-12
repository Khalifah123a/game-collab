using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bottom-erupting arena floor spike using MyDoomBossP1_Projectiles1 (4 frames).
/// Displays a pulsing crimson ground telegraph, erupts upward through all 4 frames,
/// deals contact damage while extended, and retracts cleanly into the floor.
/// </summary>
public class BossFloorSpike : MonoBehaviour
{
    public static readonly List<BossFloorSpike> ActiveSpikes = new List<BossFloorSpike>();

    private Sprite[] _frames;
    private float _damage;
    private float _telegraphDuration;
    private float _activeDuration;
    private float _timer;
    private int _stage; // 0 = telegraph, 1 = erupting/active, 2 = retracting
    private bool _hitPlayer;
    private float _floorY;

    private SpriteRenderer _spikeSr;
    private SpriteRenderer _warnSr;
    private SpriteRenderer _beamSr;
    private BoxCollider2D _col;
    private float _rumbleTimer;

    private static Sprite _pixelSprite;
    private static Sprite GetPixelSprite()
    {
        if (_pixelSprite != null) return _pixelSprite;
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        tex.Apply();
        _pixelSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        return _pixelSprite;
    }

    public static void ClearAll()
    {
        for (int i = ActiveSpikes.Count - 1; i >= 0; i--)
        {
            if (ActiveSpikes[i] != null) Destroy(ActiveSpikes[i].gameObject);
        }
        ActiveSpikes.Clear();
    }

    public static BossFloorSpike Spawn(float x, float floorY, Sprite[] frames, float damage = 20f, float telegraphDuration = 0.55f, float activeDuration = 0.42f)
    {
        var go = new GameObject("BossFloorSpike");
        go.transform.position = new Vector3(x, floorY, 0f);
        var spike = go.AddComponent<BossFloorSpike>();
        spike.Initialize(floorY, frames, damage, telegraphDuration, activeDuration);
        return spike;
    }

    private void OnEnable()
    {
        if (!ActiveSpikes.Contains(this)) ActiveSpikes.Add(this);
    }

    private void OnDisable()
    {
        ActiveSpikes.Remove(this);
    }

    private void Initialize(float floorY, Sprite[] frames, float damage, float telegraphDuration, float activeDuration)
    {
        _floorY = floorY;
        _frames = frames;
        _damage = damage;
        _telegraphDuration = Mathf.Max(0.25f, telegraphDuration);
        _activeDuration = Mathf.Max(0.22f, activeDuration);
        _timer = _telegraphDuration;
        _stage = 0;

        // Jagged floor warning strip + vertical crimson laser warning pillar
        var warnGo = new GameObject("SpikeWarning");
        warnGo.transform.SetParent(transform, false);
        warnGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
        warnGo.transform.localScale = new Vector3(1.25f, 0.85f, 1f);
        _warnSr = warnGo.AddComponent<SpriteRenderer>();
        _warnSr.sprite = CombatAttackFeel.GetJaggedHazardSprite();
        _warnSr.color = new Color(1f, 0.16f, 0.25f, 0.78f);
        _warnSr.sortingOrder = 13;

        var beamGo = new GameObject("SpikeWarningBeam");
        beamGo.transform.SetParent(transform, false);
        beamGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        beamGo.transform.localScale = new Vector3(0.24f, 2.5f, 1f);
        _beamSr = beamGo.AddComponent<SpriteRenderer>();
        _beamSr.sprite = GetPixelSprite();
        _beamSr.color = new Color(1f, 0.08f, 0.28f, 0.28f);
        _beamSr.sortingOrder = 12;

        CombatAttackFeel.SpawnGroundCrack(new Vector3(transform.position.x, _floorY + 0.06f, 0f), new Color(1f, 0.18f, 0.35f, 0.9f), 1.15f, _telegraphDuration + 0.1f);

        // Spike sprite renderer (hidden until eruption)
        var spGo = new GameObject("SpikeVisual");
        spGo.transform.SetParent(transform, false);
        spGo.transform.localScale = new Vector3(2.55f, 2.55f, 1f);
        _spikeSr = spGo.AddComponent<SpriteRenderer>();
        if (_frames != null && _frames.Length > 0) _spikeSr.sprite = _frames[0];
        else _spikeSr.sprite = GetPixelSprite();
        _spikeSr.color = Color.white;
        _spikeSr.sortingOrder = 15;
        _spikeSr.enabled = false;

        // Trigger hurtbox (only active during eruption)
        _col = gameObject.AddComponent<BoxCollider2D>();
        _col.isTrigger = true;
        _col.size = new Vector2(0.75f, 2.05f);
        _col.offset = new Vector2(0f, 1.02f);
        _col.enabled = false;
    }

    private void Update()
    {
        _timer -= Time.deltaTime;

        if (_stage == 0) // Warning telegraph on arena floor
        {
            float p = 1f - Mathf.Clamp01(_timer / _telegraphDuration);
            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 28f);
            if (_warnSr != null)
            {
                _warnSr.color = Color.Lerp(new Color(1f, 0.20f, 0.28f, 0.65f), new Color(1f, 0.92f, 0.35f, 0.98f), p * pulse);
                _warnSr.transform.localScale = new Vector3(Mathf.Lerp(1.30f, 0.95f, p), Mathf.Lerp(0.75f, 1.15f, p), 1f);
            }
            if (_beamSr != null)
            {
                _beamSr.color = new Color(1f, 0.10f, 0.30f, Mathf.Lerp(0.18f, 0.52f, p) * pulse);
                _beamSr.transform.localScale = new Vector3(Mathf.Lerp(0.42f, 0.12f, p), 2.5f, 1f);
            }
            _rumbleTimer -= Time.deltaTime;
            if (_rumbleTimer <= 0f)
            {
                _rumbleTimer = 0.14f;
                JuiceManager.SpawnRisingEmber(new Vector3(transform.position.x + Random.Range(-0.35f, 0.35f), _floorY + 0.1f, 0f), new Color(1f, 0.22f, 0.35f, 0.9f));
            }
            if (_timer <= 0f)
            {
                EnterEruption();
            }
        }
        else if (_stage == 1) // Erupting upward through frames 0 -> 1 -> 2 -> 3
        {
            float p = 1f - Mathf.Clamp01(_timer / _activeDuration);
            UpdateSpikeVisual(p, retracting: false);

            if (_timer <= 0f)
            {
                _stage = 2;
                _timer = 0.18f;
                if (_col != null) _col.enabled = false;
            }
        }
        else // Retracting cleanly back underground
        {
            float p = 1f - Mathf.Clamp01(_timer / 0.18f);
            UpdateSpikeVisual(1f - p, retracting: true);
            if (_timer <= 0f)
            {
                Destroy(gameObject);
            }
        }
    }

    private void EnterEruption()
    {
        _stage = 1;
        _timer = _activeDuration;
        if (_warnSr != null) _warnSr.enabled = false;
        if (_beamSr != null) _beamSr.enabled = false;
        if (_spikeSr != null) _spikeSr.enabled = true;
        if (_col != null) _col.enabled = true;

        JuiceManager.Shake(0.16f);
        JuiceManager.SpawnDustPuff(new Vector3(transform.position.x, _floorY + 0.42f, 0f));
        JuiceManager.SpawnImpactSparks(new Vector3(transform.position.x, _floorY + 0.25f, 0f), new Color(1f, 0.22f, 0.35f, 1f), 0f);
        AudioManager.Play("sfx_land", 0.65f, Random.Range(1.25f, 1.48f));
        UpdateSpikeVisual(0f, retracting: false);
    }

    private void UpdateSpikeVisual(float progress, bool retracting)
    {
        if (_spikeSr == null) return;
        float clamped = Mathf.Clamp01(progress);

        if (_frames != null && _frames.Length > 0)
        {
            int idx = Mathf.Clamp(Mathf.FloorToInt(clamped * _frames.Length), 0, _frames.Length - 1);
            if (_frames[idx] != null) _spikeSr.sprite = _frames[idx];
            float yScale = retracting ? Mathf.Lerp(0.4f, 2.55f, clamped) : Mathf.Lerp(1.65f, 2.75f, Mathf.Min(1f, clamped * 1.8f));
            _spikeSr.transform.localScale = new Vector3(2.45f, yScale, 1f);
            float bottomOffset = _spikeSr.sprite != null ? -_spikeSr.sprite.bounds.min.y * yScale : 0.7f;
            _spikeSr.transform.localPosition = new Vector3(0f, Mathf.Max(0f, bottomOffset), 0f);
        }
        else
        {
            float h = Mathf.Lerp(0.3f, 2.1f, clamped);
            _spikeSr.transform.localScale = new Vector3(0.65f, h, 1f);
            _spikeSr.transform.localPosition = new Vector3(0f, h * 0.5f, 0f);
        }
    }

    private void OnTriggerEnter2D(Collider2D other) { TryDamagePlayer(other); }
    private void OnTriggerStay2D(Collider2D other) { TryDamagePlayer(other); }

    private void TryDamagePlayer(Collider2D other)
    {
        if (_hitPlayer || _stage != 1 || other == null || SafeZone.IsPlayerSafe) return;
        var ph = other.GetComponentInParent<PlayerHealth>();
        if (ph == null || ph.isDead) return;

        var combat = ph.GetComponent<PlayerCombat>();
        if (combat != null && combat.IsParrying)
        {
            _hitPlayer = true;
            combat.OnParrySuccess(_damage, PlayerHealth.DamageType.TTLDamage);
            if (_col != null) _col.enabled = false;
            return;
        }

        if (!ph.IsInvulnerable)
        {
            _hitPlayer = true;
            ph.TakeDamage(_damage, PlayerHealth.DamageType.TTLDamage);
            var pc = ph.GetComponent<PlayerController>();
            if (pc != null)
            {
                float pushDir = Mathf.Sign(ph.transform.position.x - transform.position.x);
                if (pushDir == 0f) pushDir = -1f;
                pc.Knockback(new Vector2(pushDir, 0.45f));
            }
        }
    }
}

/// <summary>
/// Homing crimson plasma missile launched during MyDoom Boss Phase 1/2 Homing Barrage
/// using MyDoomBossP1_Projectiles2. Steers smoothly with capped turn rate and can be dodged,
/// Nano-Parried, or sliced out of mid-air!
/// </summary>
public class BossHomingMissile : MonoBehaviour, IEnemyDamageable
{
    public static readonly List<BossHomingMissile> ActiveMissiles = new List<BossHomingMissile>();

    private Vector2 _velocity;
    private float _cruiseSpeed = 13.5f;
    private float _currentSpeed = 5.5f;
    private float _turnRateDeg = 540f;
    private float _damage = 16f;
    private float _lifetime = 4.2f;
    private float _homingDelay = 0.05f;
    private float _age;
    private float _sparkTimer;
    private bool _dead;
    private bool _reflected;
    private Transform _target;
    private Transform _bossTarget;
    private SpriteRenderer _sr;
    private TrailRenderer _trail;

    private static Material _cachedTrailMat;
    private static Material GetTrailMaterial()
    {
        if (_cachedTrailMat != null) return _cachedTrailMat;
        var sh = Shader.Find("Sprites/Default");
        if (sh != null) _cachedTrailMat = new Material(sh) { name = "BossHomingTrailMat" };
        return _cachedTrailMat;
    }

    public Transform HitTransform => transform;
    public bool IsDead => _dead;

    public static void ClearAll()
    {
        for (int i = ActiveMissiles.Count - 1; i >= 0; i--)
        {
            if (ActiveMissiles[i] != null) Destroy(ActiveMissiles[i].gameObject);
        }
        ActiveMissiles.Clear();
    }

    public static BossHomingMissile Spawn(Vector2 origin, Vector2 initialDir, Sprite sprite, float speed, float turnRateDeg, float damage, Transform target = null)
    {
        var go = new GameObject("BossHomingMissile");
        go.transform.position = origin;
        var m = go.AddComponent<BossHomingMissile>();
        m.Initialize(initialDir, sprite, speed, turnRateDeg, damage, target);
        return m;
    }

    private void OnEnable()
    {
        if (!ActiveMissiles.Contains(this)) ActiveMissiles.Add(this);
    }

    private void OnDisable()
    {
        ActiveMissiles.Remove(this);
    }

    private void Initialize(Vector2 initialDir, Sprite sprite, float speed, float turnRateDeg, float damage, Transform target)
    {
        _cruiseSpeed = Mathf.Max(4f, speed);
        // Launch at moderate pop-out speed so the initial fan spread is crisp, then whip around & accelerate straight onto the player!
        _currentSpeed = _cruiseSpeed * 0.44f;
        _turnRateDeg = Mathf.Max(360f, turnRateDeg);
        _damage = damage;
        _target = target;
        Vector2 dir = initialDir.sqrMagnitude > 0.01f ? initialDir.normalized : Vector2.left;
        _velocity = dir * _currentSpeed;

        _sr = gameObject.AddComponent<SpriteRenderer>();
        _sr.sprite = sprite;
        _sr.color = Color.white;
        _sr.sortingOrder = 16;
        transform.localScale = new Vector3(0.95f, 0.95f, 1f);

        var col = gameObject.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.34f;

        var rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        var tr = gameObject.AddComponent<TrailRenderer>();
        _trail = tr;
        tr.time = 0.22f;
        tr.startWidth = 0.30f;
        tr.endWidth = 0.02f;
        tr.sortingOrder = 15;
        var mat = GetTrailMaterial();
        if (mat != null) tr.sharedMaterial = mat;
        tr.startColor = new Color(1f, 0.22f, 0.38f, 0.94f);
        tr.endColor = new Color(1f, 0.1f, 0.2f, 0f);

        AlignToVelocity();
    }

    private void Update()
    {
        if (_dead) return;
        float dt = Time.deltaTime;
        _age += dt;
        _lifetime -= dt;
        if (_lifetime <= 0f)
        {
            Explode(false);
            return;
        }

        if (_target == null)
        {
            if (PlayerHealth.Instance != null)
            {
                _target = PlayerHealth.Instance.transform;
            }
            else
            {
                var pc = FindAnyObjectByType<PlayerController>();
                if (pc != null) _target = pc.transform;
            }
        }

        if (_reflected)
        {
            Transform steerTarget = _bossTarget;
            if (steerTarget == null && BossTracker.ActiveBoss != null && !BossTracker.ActiveBoss.IsDead)
                steerTarget = BossTracker.ActiveBoss.HitTransform;

            if (steerTarget != null)
            {
                Vector2 toBoss = (Vector2)steerTarget.position - (Vector2)transform.position;
                if (toBoss.sqrMagnitude > 0.02f)
                {
                    float curAngle = Mathf.Atan2(_velocity.y, _velocity.x) * Mathf.Rad2Deg;
                    float wantAngle = Mathf.Atan2(toBoss.y, toBoss.x) * Mathf.Rad2Deg;
                    float nextAngle = Mathf.MoveTowardsAngle(curAngle, wantAngle, 920f * dt);
                    float rad = nextAngle * Mathf.Deg2Rad;
                    _currentSpeed = Mathf.Max(_cruiseSpeed * 1.55f, _currentSpeed);
                    _velocity = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * _currentSpeed;
                }
            }
        }
        else if (_homingDelay > 0f)
        {
            _homingDelay -= dt;
        }
        else if (_target != null && !SafeZone.IsPlayerSafe)
        {
            Vector2 toPlayer = ((Vector2)_target.position + Vector2.up * 0.45f) - (Vector2)transform.position;
            if (toPlayer.sqrMagnitude > 0.02f)
            {
                float curAngle = Mathf.Atan2(_velocity.y, _velocity.x) * Mathf.Rad2Deg;
                float wantAngle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
                float angleDiff = Mathf.Abs(Mathf.DeltaAngle(curAngle, wantAngle));

                // Corner slightly tighter when making a sharp turn, then boost full-throttle straight into the player!
                float targetSpd = angleDiff > 50f ? _cruiseSpeed * 0.68f : _cruiseSpeed;
                _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpd, _cruiseSpeed * 2.8f * dt);

                float effectiveTurnRate = angleDiff > 35f ? _turnRateDeg * 1.25f : _turnRateDeg;
                float nextAngle = Mathf.MoveTowardsAngle(curAngle, wantAngle, effectiveTurnRate * dt);
                float rad = nextAngle * Mathf.Deg2Rad;
                _velocity = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * _currentSpeed;
            }
        }
        else
        {
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, _cruiseSpeed, _cruiseSpeed * 2.2f * dt);
            if (_velocity.sqrMagnitude > 0.001f)
                _velocity = _velocity.normalized * _currentSpeed;
        }

        transform.position += (Vector3)(_velocity * dt);
        AlignToVelocity();

        _sparkTimer -= dt;
        if (_sparkTimer <= 0f)
        {
            _sparkTimer = 0.09f;
            Color emberCol = _reflected ? new Color(0f, 0.92f, 1f, 0.92f) : new Color(1f, 0.24f, 0.38f, 0.85f);
            JuiceManager.SpawnRisingEmber(transform.position, emberCol);
        }
    }

    private void AlignToVelocity()
    {
        if (_velocity.sqrMagnitude < 0.001f) return;
        // MyDoomBossP1_Projectiles2 has its sharp pointed nose on the LEFT (-X), so add 180 deg to point tip directly at target!
        float angle = Mathf.Atan2(_velocity.y, _velocity.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle + 180f);
    }

    public void TakeHit(int damage)
    {
        if (_dead || damage <= 0 || _reflected) return;
        // Player slashes homing missile -> Deflect back into the Boss!
        DeflectToBoss();
    }

    private void DeflectToBoss()
    {
        if (_reflected || _dead) return;

        Transform bossTf = null;
        if (BossTracker.ActiveBoss != null && !BossTracker.ActiveBoss.IsDead)
            bossTf = BossTracker.ActiveBoss.HitTransform;
        if (bossTf == null)
        {
            var grounded = FindAnyObjectByType<Boss_Grounded>();
            if (grounded != null && !grounded.IsDead) bossTf = grounded.HitTransform;
        }

        if (bossTf == null)
        {
            JuiceManager.SpawnHitRing(transform.position, new Color(0.35f, 0.98f, 1f, 0.9f), 0.2f, 1.35f, 0.16f);
            Explode(slicedByPlayer: true);
            return;
        }

        _reflected = true;
        _bossTarget = bossTf;
        _lifetime = 2.8f;
        _age = 0f;
        _currentSpeed = Mathf.Max(16f, _cruiseSpeed * 1.55f);

        Vector2 dirToBoss = ((Vector2)bossTf.position - (Vector2)transform.position);
        if (dirToBoss.sqrMagnitude < 0.01f) dirToBoss = -_velocity;
        _velocity = dirToBoss.normalized * _currentSpeed;
        AlignToVelocity();

        Color cyan = new Color(0f, 0.92f, 1f, 1f);
        if (_sr != null) _sr.color = cyan;
        if (_trail != null)
        {
            _trail.startColor = new Color(0f, 0.94f, 1f, 0.96f);
            _trail.endColor = new Color(0.25f, 1f, 1f, 0f);
        }

        JuiceManager.Hitstop(0.045f);
        JuiceManager.ZoomPunch(-0.14f);
        JuiceManager.Shake(0.20f);
        CombatAttackFeel.SpawnParryGlint(transform.position, cyan, 1.35f, playSound: false);
        AudioManager.PlayParry();
        JuiceManager.SpawnHitRing(transform.position, cyan, 0.25f, 1.85f, 0.20f);
        JuiceManager.SpawnDamageNumber(transform.position + Vector3.up * 0.45f, "DEFLECT!", cyan, 1.15f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_dead || other == null) return;
        if (other.GetComponentInParent<BossHomingMissile>() != null) return;
        if (other.GetComponentInParent<BossFloorSpike>() != null) return;

        var boss = other.GetComponentInParent<Boss_Grounded>();
        if (boss != null)
        {
            if (!_reflected) return;
            if (!boss.IsDead)
            {
                boss.TakeHit(2);
                Color cyan = new Color(0f, 0.94f, 1f, 1f);
                JuiceManager.Hitstop(0.055f);
                JuiceManager.Shake(0.32f);
                JuiceManager.SpawnHitRing(transform.position, cyan, 0.35f, 2.5f, 0.22f);
                JuiceManager.SpawnDamageNumber(transform.position + Vector3.up * 0.65f, "COUNTER x2!", cyan, 1.28f);
                Explode(slicedByPlayer: true);
            }
            return;
        }

        if (_reflected)
        {
            // Reflected missile passes cleanly over the player and only pops on solid walls or the boss
            if (_age > 0.16f && !other.isTrigger && other.GetComponentInParent<PlayerController>() == null && other.GetComponent<PlatformEffector2D>() == null)
            {
                Explode(slicedByPlayer: true);
            }
            return;
        }

        var ph = other.GetComponentInParent<PlayerHealth>();
        if (ph != null && !ph.isDead && !SafeZone.IsPlayerSafe)
        {
            var combat = ph.GetComponent<PlayerCombat>();
            if (combat != null && combat.IsParrying)
            {
                combat.OnParrySuccess(_damage, PlayerHealth.DamageType.TTLDamage);
                DeflectToBoss();
                return;
            }
            if (!ph.IsInvulnerable)
            {
                ph.TakeDamage(_damage, PlayerHealth.DamageType.TTLDamage);
                var pc = ph.GetComponent<PlayerController>();
                if (pc != null) pc.Knockback(new Vector2(Mathf.Sign(_velocity.x), 0.25f));
            }
            Explode(slicedByPlayer: false);
            return;
        }

        // Brief spawn grace window so fanning missiles never prematurely pop against nearby arena ledges
        if (_age > 0.16f && !other.isTrigger && other.GetComponent<PlatformEffector2D>() == null)
        {
            Explode(slicedByPlayer: false);
        }
    }

    private void Explode(bool slicedByPlayer)
    {
        if (_dead) return;
        _dead = true;
        Color col = slicedByPlayer ? new Color(0.28f, 0.98f, 1f, 1f) : new Color(1f, 0.22f, 0.35f, 1f);
        JuiceManager.SpawnImpactSparks(transform.position, col, 0f);
        JuiceManager.SpawnHitRing(transform.position, col, 0.18f, 1.15f, 0.15f);
        AudioManager.Play("sfx_hurt", 0.55f, slicedByPlayer ? 1.45f : 0.85f);
        Destroy(gameObject);
    }
}

/// <summary>
/// Full Cinematic Phase 3 Director & Interactive Multi-Round Button-Mash Clash Overlay:
/// - Spring-animated, breathing, impact-reactive widescreen cinema letterbox bars (zero text in bars, zero brightness dimming!)
/// - Dynamic anime edge speed-lines radiating around the viewport during scream/dive/clash
/// - High-contrast tug-of-war Clash Gauge with multi-round progress pips revealed at blade impact
/// </summary>
public class BossFinalClashUI : MonoBehaviour
{
    private Canvas _canvas;
    private RectTransform _topBarRt;
    private RectTransform _botBarRt;
    private Image _speedLinesImg;

    private GameObject _gaugeHolderGo;
    private RectTransform _playerFillRt;
    private RectTransform _dividerRt;
    private Text _promptText;
    private Text _subText;
    private Image _barFrameImg;
    private readonly List<Image> _roundPipImgs = new List<Image>();

    private float _letterboxTarget = 104f;
    private float _letterboxCurrent = 0f;
    private float _letterboxVel = 0f;
    private float _barBreathAmp = 4f;
    private float _barBreathFreq = 2.6f;
    private float _barTiltCurrent = 0f;
    private float _barTiltVel = 0f;
    private float _barContinuousTiltAmp = 0f;

    private float _speedLinesTarget = 0f;
    private Color _speedLinesColor = new Color(1f, 0.25f, 0.42f, 1f);
    private float _pulseFlash;
    private float _barWidth = 760f;
    private int _totalRounds = 3;

    private static Sprite _speedLinesSprite;

    private static Sprite GetSpeedLinesSprite()
    {
        if (_speedLinesSprite != null) return _speedLinesSprite;
        const int w = 256;
        const int h = 144;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        float cx = (w - 1) * 0.5f;
        float cy = (h - 1) * 0.5f;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float nx = (x - cx) / cx;
                float ny = (y - cy) / cy;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                float angle = Mathf.Atan2(ny, nx);
                // Crisp high-frequency radial anime speed lines concentrated at outer border
                float ray = Mathf.Pow(Mathf.Abs(Mathf.Sin(angle * 28f)), 14f)
                          + 0.7f * Mathf.Pow(Mathf.Abs(Mathf.Sin(angle * 43f + 0.8f)), 18f);
                float edgeMask = Mathf.Clamp01((dist - 0.54f) / 0.52f);
                float alpha = Mathf.Clamp01(ray * edgeMask * edgeMask);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        _speedLinesSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        return _speedLinesSprite;
    }

    public static BossFinalClashUI Create(bool showGaugeImmediately = false, int totalRounds = 3)
    {
        var go = new GameObject("BossFinalClashUI");
        var ui = go.AddComponent<BossFinalClashUI>();
        ui._totalRounds = Mathf.Max(1, totalRounds);
        ui.Build(showGaugeImmediately);
        return ui;
    }

    private void Build(bool showGaugeImmediately)
    {
        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 600;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        // 1. Radial Anime Edge Speed-Lines (pure vivid edge streaks, zero brightness dimming!)
        var speedGo = new GameObject("AnimeSpeedLines");
        speedGo.transform.SetParent(transform, false);
        var srtLines = speedGo.AddComponent<RectTransform>();
        srtLines.anchorMin = Vector2.zero;
        srtLines.anchorMax = Vector2.one;
        srtLines.offsetMin = Vector2.zero;
        srtLines.offsetMax = Vector2.zero;
        _speedLinesImg = speedGo.AddComponent<Image>();
        _speedLinesImg.sprite = GetSpeedLinesSprite();
        _speedLinesImg.color = new Color(1f, 0.25f, 0.42f, 0f);
        _speedLinesImg.raycastTarget = false;

        // 2. Dynamic Moving Widescreen Cinema Letterbox Bars (overscanned width + vertical bleed so dramatic tilts never expose corners, ZERO text!)
        _topBarRt = CreateBar("LetterboxTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 36f), new Vector2(360f, 0f), new Color(0.01f, 0.01f, 0.02f, 1f));
        _botBarRt = CreateBar("LetterboxBot", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -36f), new Vector2(360f, 0f), new Color(0.01f, 0.01f, 0.02f, 1f));

        // 3. Main Tug-of-War Clash Bar Container (lower-center cleanly above bottom letterbox)
        _gaugeHolderGo = new GameObject("ClashGaugeHolder");
        _gaugeHolderGo.transform.SetParent(transform, false);
        var hrt = _gaugeHolderGo.AddComponent<RectTransform>();
        hrt.anchorMin = new Vector2(0.5f, 0.23f);
        hrt.anchorMax = new Vector2(0.5f, 0.23f);
        hrt.anchoredPosition = Vector2.zero;
        hrt.sizeDelta = new Vector2(_barWidth + 12f, 44f);
        _barFrameImg = _gaugeHolderGo.AddComponent<Image>();
        _barFrameImg.color = new Color(0.95f, 0.95f, 0.98f, 0.95f);

        // Crimson Enemy Background Fill
        var crimsonBg = new GameObject("EnemyPressureFill");
        crimsonBg.transform.SetParent(_gaugeHolderGo.transform, false);
        var crt = crimsonBg.AddComponent<RectTransform>();
        crt.anchorMin = Vector2.zero;
        crt.anchorMax = Vector2.one;
        crt.offsetMin = new Vector2(5f, 5f);
        crt.offsetMax = new Vector2(-5f, -5f);
        var cImg = crimsonBg.AddComponent<Image>();
        cImg.color = new Color(0.86f, 0.10f, 0.24f, 1f);

        // Cyan Player Push Fill (anchored left)
        var playerFill = new GameObject("PlayerPushFill");
        playerFill.transform.SetParent(crimsonBg.transform, false);
        _playerFillRt = playerFill.AddComponent<RectTransform>();
        _playerFillRt.anchorMin = new Vector2(0f, 0f);
        _playerFillRt.anchorMax = new Vector2(0f, 1f);
        _playerFillRt.pivot = new Vector2(0f, 0.5f);
        _playerFillRt.anchoredPosition = Vector2.zero;
        _playerFillRt.sizeDelta = new Vector2(_barWidth * 0.34f, 0f);
        var pImg = playerFill.AddComponent<Image>();
        pImg.color = new Color(0.12f, 0.95f, 1f, 1f);

        // White clash center divider spark
        var div = new GameObject("ClashDivider");
        div.transform.SetParent(crimsonBg.transform, false);
        _dividerRt = div.AddComponent<RectTransform>();
        _dividerRt.anchorMin = new Vector2(0f, 0.5f);
        _dividerRt.anchorMax = new Vector2(0f, 0.5f);
        _dividerRt.anchoredPosition = new Vector2(_barWidth * 0.34f, 0f);
        _dividerRt.sizeDelta = new Vector2(12f, 56f);
        var dImg = div.AddComponent<Image>();
        dImg.color = Color.white;

        // Big bold tactical mash headline
        var promptGo = new GameObject("MashPrompt");
        promptGo.transform.SetParent(_gaugeHolderGo.transform, false);
        var prt = promptGo.AddComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.5f, 1f);
        prt.anchorMax = new Vector2(0.5f, 1f);
        prt.anchoredPosition = new Vector2(0f, 56f);
        prt.sizeDelta = new Vector2(1040f, 58f);
        _promptText = promptGo.AddComponent<Text>();
        _promptText.font = font;
        _promptText.fontSize = 38;
        _promptText.fontStyle = FontStyle.Bold;
        _promptText.alignment = TextAnchor.MiddleCenter;
        _promptText.color = Color.white;
        _promptText.text = "[ MASH ATTACK / CLICK / SPACE TO OVERPOWER! ]";
        var outline = promptGo.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.95f);
        outline.effectDistance = new Vector2(2.5f, -2.5f);

        // Multi-round clash pip indicators directly above the bar
        _roundPipImgs.Clear();
        float pipW = 54f;
        float pipGap = 14f;
        float totalPipW = _totalRounds * pipW + (_totalRounds - 1) * pipGap;
        float startX = -totalPipW * 0.5f + pipW * 0.5f;
        for (int i = 0; i < _totalRounds; i++)
        {
            var pipBorder = new GameObject($"ClashRoundPip_{i}");
            pipBorder.transform.SetParent(_gaugeHolderGo.transform, false);
            var pbRt = pipBorder.AddComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0.5f, 1f);
            pbRt.anchorMax = new Vector2(0.5f, 1f);
            pbRt.anchoredPosition = new Vector2(startX + i * (pipW + pipGap), 16f);
            pbRt.sizeDelta = new Vector2(pipW, 12f);
            var pbImg = pipBorder.AddComponent<Image>();
            pbImg.color = new Color(0.08f, 0.08f, 0.12f, 0.92f);

            var pipFill = new GameObject("Fill");
            pipFill.transform.SetParent(pipBorder.transform, false);
            var pfRt = pipFill.AddComponent<RectTransform>();
            pfRt.anchorMin = Vector2.zero;
            pfRt.anchorMax = Vector2.one;
            pfRt.offsetMin = new Vector2(2f, 2f);
            pfRt.offsetMax = new Vector2(-2f, -2f);
            var pfImg = pipFill.AddComponent<Image>();
            pfImg.color = new Color(0.32f, 0.34f, 0.42f, 0.85f);
            _roundPipImgs.Add(pfImg);
        }

        // Round counter beneath clash bar (never inside black letterbox bars)
        var subGo = new GameObject("ClashSubLabel");
        subGo.transform.SetParent(_gaugeHolderGo.transform, false);
        var srt = subGo.AddComponent<RectTransform>();
        srt.anchorMin = new Vector2(0.5f, 0f);
        srt.anchorMax = new Vector2(0.5f, 0f);
        srt.anchoredPosition = new Vector2(0f, -26f);
        srt.sizeDelta = new Vector2(820f, 34f);
        _subText = subGo.AddComponent<Text>();
        _subText.font = font;
        _subText.fontSize = 22;
        _subText.fontStyle = FontStyle.Bold;
        _subText.alignment = TextAnchor.MiddleCenter;
        _subText.color = new Color(0.92f, 0.98f, 1f, 0.96f);
        _subText.text = $"CLASH 1 / {_totalRounds}";
        var subOutline = subGo.AddComponent<Outline>();
        subOutline.effectColor = new Color(0f, 0f, 0f, 0.95f);
        subOutline.effectDistance = new Vector2(2f, -2f);

        _gaugeHolderGo.SetActive(showGaugeImmediately);
    }

    private RectTransform CreateBar(string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Color col)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = col;
        img.raycastTarget = false;
        return rt;
    }

    private void Update()
    {
        float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);

        // Spring-damped cinematic letterbox motion with rhythmic dramatic breathing & tilt kicks!
        float breathOffset = _letterboxTarget > 1f
            ? Mathf.Sin(Time.unscaledTime * _barBreathFreq) * _barBreathAmp
            : 0f;
        float desiredHeight = Mathf.Max(0f, _letterboxTarget + breathOffset);
        float springStiffness = 115f;
        float springDamping = 14.5f;
        _letterboxVel += (desiredHeight - _letterboxCurrent) * springStiffness * dt;
        _letterboxVel *= Mathf.Exp(-springDamping * dt);
        _letterboxCurrent = Mathf.Max(0f, _letterboxCurrent + _letterboxVel * dt);

        float swayTilt = _letterboxTarget > 1f && _barContinuousTiltAmp > 0.01f
            ? Mathf.Sin(Time.unscaledTime * (_barBreathFreq * 0.85f)) * _barContinuousTiltAmp
            : 0f;
        _barTiltVel += (swayTilt - _barTiltCurrent) * 125f * dt;
        _barTiltVel *= Mathf.Exp(-13.5f * dt);
        _barTiltCurrent = Mathf.Clamp(_barTiltCurrent + _barTiltVel * dt, -4.5f, 4.5f);

        // Add +36px bleed offset when visible so bars tuck cleanly past rotated edges, collapse to 0 when fully open
        float bleed = _letterboxCurrent > 1f ? 36f : 0f;
        float renderH = _letterboxCurrent + bleed;
        if (_topBarRt != null)
        {
            _topBarRt.sizeDelta = new Vector2(360f, renderH);
            _topBarRt.localRotation = Quaternion.Euler(0f, 0f, _barTiltCurrent);
        }
        if (_botBarRt != null)
        {
            _botBarRt.sizeDelta = new Vector2(360f, renderH);
            _botBarRt.localRotation = Quaternion.Euler(0f, 0f, _barTiltCurrent);
        }

        if (_speedLinesImg != null)
        {
            float flicker = _speedLinesTarget > 0.01f ? (0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 38f)) : 0f;
            float targetA = _speedLinesTarget * flicker;
            Color sc = _speedLinesColor;
            sc.a = Mathf.Lerp(_speedLinesImg.color.a, targetA, 12f * dt);
            _speedLinesImg.color = sc;
            if (_speedLinesTarget > 0.05f)
            {
                float s = 1.03f + 0.04f * Mathf.Sin(Time.unscaledTime * 46f);
                _speedLinesImg.rectTransform.localScale = new Vector3((Mathf.FloorToInt(Time.unscaledTime * 24f) % 2 == 0 ? 1f : -1f) * s, s, 1f);
            }
        }
    }

    public void SetLetterboxHeight(float heightPx) => _letterboxTarget = Mathf.Clamp(heightPx, 0f, 185f);

    public void SetLetterboxMotion(float baseHeightPx, float breathAmpPx, float breathFreq, float continuousTiltAmpDeg = 0f)
    {
        _letterboxTarget = Mathf.Clamp(baseHeightPx, 0f, 185f);
        _barBreathAmp = Mathf.Max(0f, breathAmpPx);
        _barBreathFreq = Mathf.Max(0.5f, breathFreq);
        _barContinuousTiltAmp = Mathf.Clamp(continuousTiltAmpDeg, 0f, 3.0f);
    }

    public void PulseLetterbox(float heightKickPx, float tiltImpulseDeg = 0f)
    {
        _letterboxVel += heightKickPx * 11f;
        _barTiltVel += tiltImpulseDeg * 14f;
    }

    public void SetSpeedLines(float intensity, Color? color = null)
    {
        _speedLinesTarget = Mathf.Clamp01(intensity);
        if (color.HasValue) _speedLinesColor = color.Value;
    }

    public void SetClashGaugeVisible(bool visible)
    {
        if (_gaugeHolderGo != null) _gaugeHolderGo.SetActive(visible);
    }

    public void SetRound(int currentRound1Based, int totalRounds, int roundsWon)
    {
        _totalRounds = Mathf.Max(1, totalRounds);
        if (_subText != null)
        {
            if (roundsWon >= _totalRounds)
                _subText.text = "ALL CLASHES SHATTERED!";
            else if (currentRound1Based >= _totalRounds)
                _subText.text = $"FINAL CLASH  {currentRound1Based} / {_totalRounds}";
            else
                _subText.text = $"CLASH  {currentRound1Based} / {_totalRounds}";
        }

        for (int i = 0; i < _roundPipImgs.Count; i++)
        {
            if (_roundPipImgs[i] == null) continue;
            if (i < roundsWon)
                _roundPipImgs[i].color = new Color(0.18f, 0.98f, 1f, 1f); // Won = glowing cyan
            else if (i == currentRound1Based - 1)
                _roundPipImgs[i].color = new Color(1f, 0.85f, 0.25f, 1f); // Active = bright gold
            else
                _roundPipImgs[i].color = new Color(0.35f, 0.14f, 0.20f, 0.88f); // Remaining = crimson dim
        }
    }

    public void SetProgress(float progress, bool mashedThisFrame)
    {
        float p = Mathf.Clamp01(progress);
        float w = (_barWidth - 10f) * p;
        if (_playerFillRt != null) _playerFillRt.sizeDelta = new Vector2(w, 0f);
        if (_dividerRt != null) _dividerRt.anchoredPosition = new Vector2(w, 0f);

        if (mashedThisFrame) _pulseFlash = 1f;
        _pulseFlash = Mathf.MoveTowards(_pulseFlash, 0f, 6.5f * Time.unscaledDeltaTime);

        // Shift anime speed-line tint dynamically from Crimson -> Cyan as player overpowers!
        _speedLinesColor = Color.Lerp(new Color(1f, 0.2f, 0.38f, 1f), new Color(0.22f, 0.98f, 1f, 1f), p);

        if (_promptText != null)
        {
            float scale = 1f + 0.08f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 14f)) + 0.12f * _pulseFlash;
            _promptText.transform.localScale = new Vector3(scale, scale, 1f);
            _promptText.color = Color.Lerp(new Color(0.85f, 0.98f, 1f, 1f), new Color(1f, 0.94f, 0.32f, 1f), _pulseFlash);
        }
        if (_barFrameImg != null)
        {
            _barFrameImg.color = Color.Lerp(new Color(0.95f, 0.95f, 0.98f, 0.95f), new Color(0.25f, 1f, 0.95f, 1f), _pulseFlash);
        }
    }

    public void SetHeadline(string headline, Color color)
    {
        if (_promptText != null)
        {
            _promptText.text = headline;
            _promptText.color = color;
        }
    }
}

/// <summary>
/// Glowing Cyber Medkit dropped by the Boss every N landed hits (default: 10 hits -> heals +50 HP).
/// Pops out in a bouncy arc onto the arena floor, clamps cleanly inside arena bounds,
/// pulses with an emerald beacon halo, and magnetically pulls into the player when nearby.
/// </summary>
public class BossHealthPack : MonoBehaviour
{
    public static readonly List<BossHealthPack> ActivePacks = new List<BossHealthPack>();

    private float _healAmount = 50f;
    private float _floorY;
    private float _minX;
    private float _maxX;
    private bool _hasBounds;
    private Vector2 _velocity;
    private bool _landed;
    private int _bounces;
    private float _age;
    private float _lifetime = 20f;
    private float _sparkTimer;
    private bool _collected;

    private SpriteRenderer _sr;
    private Transform _glowTr;
    private SpriteRenderer _glowSr;

    private static Sprite _cachedMedkitSprite;
    private static Sprite _cachedHaloSprite;

    public static void ClearAll()
    {
        for (int i = ActivePacks.Count - 1; i >= 0; i--)
        {
            if (ActivePacks[i] != null) Destroy(ActivePacks[i].gameObject);
        }
        ActivePacks.Clear();
    }

    public static BossHealthPack Spawn(
        Vector2 origin,
        Vector2 launchVelocity,
        float floorY,
        float healAmount = 50f,
        bool hasArenaBounds = false,
        float arenaMinX = 0f,
        float arenaMaxX = 0f)
    {
        var go = new GameObject("BossHealthPack");
        go.transform.position = origin;
        var pack = go.AddComponent<BossHealthPack>();
        pack.Initialize(launchVelocity, floorY, healAmount, hasArenaBounds, arenaMinX, arenaMaxX);
        return pack;
    }

    private void OnEnable()
    {
        if (!ActivePacks.Contains(this)) ActivePacks.Add(this);
    }

    private void OnDisable()
    {
        ActivePacks.Remove(this);
    }

    private void Initialize(Vector2 launchVel, float floorY, float healAmount, bool hasBounds, float minX, float maxX)
    {
        _velocity = launchVel;
        _floorY = floorY;
        _healAmount = Mathf.Max(1f, healAmount);
        _hasBounds = hasBounds;
        _minX = Mathf.Min(minX, maxX) + 1.4f;
        _maxX = Mathf.Max(minX, maxX) - 1.4f;

        _sr = gameObject.AddComponent<SpriteRenderer>();
        _sr.sprite = GetMedkitSprite();
        _sr.color = Color.white;
        _sr.sortingOrder = 18;
        transform.localScale = new Vector3(1.15f, 1.15f, 1f);

        var glowGo = new GameObject("MedkitHalo");
        glowGo.transform.SetParent(transform, false);
        _glowTr = glowGo.transform;
        _glowSr = glowGo.AddComponent<SpriteRenderer>();
        _glowSr.sprite = GetHaloSprite();
        _glowSr.color = new Color(0.18f, 1f, 0.56f, 0.42f);
        _glowSr.sortingOrder = 17;

        var col = gameObject.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.85f;
    }

    private void Update()
    {
        if (_collected) return;

        float dt = Time.deltaTime;
        _age += dt;
        if (_age >= _lifetime)
        {
            Destroy(gameObject);
            return;
        }

        float restY = _floorY + 0.58f;
        if (!_landed)
        {
            _velocity.y -= 21f * dt;
            Vector3 pos = transform.position + (Vector3)(_velocity * dt);
            if (_hasBounds && _minX <= _maxX)
            {
                if (pos.x < _minX) { pos.x = _minX; _velocity.x = Mathf.Abs(_velocity.x) * 0.5f; }
                else if (pos.x > _maxX) { pos.x = _maxX; _velocity.x = -Mathf.Abs(_velocity.x) * 0.5f; }
            }

            if (pos.y <= restY && _velocity.y < 0f)
            {
                pos.y = restY;
                if (_bounces == 0)
                {
                    _bounces++;
                    _velocity.y = Mathf.Abs(_velocity.y) * 0.36f;
                    _velocity.x *= 0.55f;
                }
                else
                {
                    _landed = true;
                    _velocity = Vector2.zero;
                }
            }
            transform.position = pos;
        }
        else
        {
            // Gentle inviting hover bob on the arena floor
            float bob = Mathf.Sin(_age * 5.2f) * 0.10f;
            transform.position = new Vector3(transform.position.x, restY + bob, 0f);
        }

        // Soft magnetic pull + guaranteed pickup proximity check (even mid-dash!)
        var ph = PlayerHealth.Instance;
        if (ph == null) ph = FindAnyObjectByType<PlayerHealth>();
        if (ph != null && !ph.isDead && _age > 0.22f)
        {
            Vector2 pCenter = (Vector2)ph.transform.position + Vector2.up * 0.45f;
            Vector2 toPlayer = pCenter - (Vector2)transform.position;
            float dist = toPlayer.magnitude;
            if (dist <= 1.05f)
            {
                Collect(ph);
                return;
            }
            if (dist <= 2.8f)
            {
                _landed = false;
                transform.position = Vector3.MoveTowards(transform.position, pCenter, 10.5f * dt);
            }
        }

        // Pulsing emerald halo & soft despawn blink in the final 3 seconds
        float pulse = 1.25f + 0.28f * Mathf.Sin(_age * 7.5f);
        if (_glowTr != null) _glowTr.localScale = new Vector3(pulse, pulse, 1f);
        if (_glowSr != null) _glowSr.color = new Color(0.18f, 1f, 0.56f, 0.28f + 0.20f * Mathf.Abs(Mathf.Sin(_age * 7.5f)));

        if (_sr != null && _age > _lifetime - 3.0f)
        {
            bool vis = Mathf.FloorToInt(_age * 10f) % 2 == 0;
            _sr.enabled = vis;
            if (_glowSr != null) _glowSr.enabled = vis;
        }

        _sparkTimer -= dt;
        if (_sparkTimer <= 0f)
        {
            _sparkTimer = 0.26f;
            JuiceManager.SpawnRisingEmber(transform.position + new Vector3(UnityEngine.Random.Range(-0.25f, 0.25f), 0f, 0f), new Color(0.22f, 1f, 0.58f, 0.9f));
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_collected || _age <= 0.16f || other == null) return;
        var ph = other.GetComponentInParent<PlayerHealth>();
        if (ph != null && !ph.isDead)
        {
            Collect(ph);
        }
    }

    private void Collect(PlayerHealth ph)
    {
        if (_collected || ph == null || ph.isDead) return;
        _collected = true;

        ph.Heal(_healAmount);
        JuiceManager.SpawnHitRing(transform.position, new Color(0.22f, 1f, 0.62f, 0.95f), 0.30f, 2.35f, 0.28f);
        JuiceManager.SpawnImpactSparks(transform.position, new Color(0.28f, 1f, 0.65f, 1f), 0f);
        JuiceManager.SpawnDamageNumber(transform.position + Vector3.up * 0.55f, $"MEDKIT +{Mathf.RoundToInt(_healAmount)} HP", new Color(0.25f, 1f, 0.62f, 1f), 1.15f);
        AudioManager.Play("sfx_powerup", 0.95f, 1.32f);
        Destroy(gameObject);
    }

    private static Sprite GetMedkitSprite()
    {
        if (_cachedMedkitSprite != null) return _cachedMedkitSprite;

        const int s = 20;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color clear = new Color(0f, 0f, 0f, 0f);
        Color rim = new Color(0.95f, 1f, 0.97f, 1f);
        Color body = new Color(0.08f, 0.14f, 0.16f, 1f);
        Color cross = new Color(0.18f, 1f, 0.54f, 1f);
        Color crossHi = new Color(0.68f, 1f, 0.84f, 1f);

        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                bool inBox = x >= 2 && x <= 17 && y >= 3 && y <= 16;
                bool inHandle = x >= 7 && x <= 12 && y >= 17 && y <= 18;
                if (!inBox && !inHandle)
                {
                    tex.SetPixel(x, y, clear);
                    continue;
                }
                if (inHandle)
                {
                    bool handleHole = x >= 8 && x <= 11 && y == 17;
                    tex.SetPixel(x, y, handleHole ? clear : rim);
                    continue;
                }
                bool isBorder = x == 2 || x == 17 || y == 3 || y == 16;
                if (isBorder)
                {
                    tex.SetPixel(x, y, rim);
                    continue;
                }
                bool inVertBar = x >= 8 && x <= 11 && y >= 6 && y <= 13;
                bool inHorzBar = x >= 6 && x <= 13 && y >= 8 && y <= 11;
                if (inVertBar || inHorzBar)
                {
                    bool highlight = (x == 9 && y >= 10) || (y == 10 && x <= 10);
                    tex.SetPixel(x, y, highlight ? crossHi : cross);
                }
                else
                {
                    tex.SetPixel(x, y, body);
                }
            }
        }
        tex.Apply();
        _cachedMedkitSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 22f);
        return _cachedMedkitSprite;
    }

    private static Sprite GetHaloSprite()
    {
        if (_cachedHaloSprite != null) return _cachedHaloSprite;

        const int s = 32;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float half = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = r >= 1f ? 0f : Mathf.Pow(1f - r, 1.6f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        _cachedHaloSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 22f);
        return _cachedHaloSprite;
    }
}
