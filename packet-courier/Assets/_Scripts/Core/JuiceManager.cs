using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central manager for Game Feel / Combat Juice (Silksong & Hollow Knight standards).
/// Provides Hitstop (micro freeze frames), Trauma-based Camera Shake, Screen Damage Glitch,
/// and pre-warmed object-pooled 2D VFX particle bursts (sparks, dust puffs, wall cling friction, and data dissolve).
/// </summary>
public class JuiceManager : MonoBehaviour
{
    public static JuiceManager Instance { get; private set; }

    [Header("Hitstop Config")]
    public float defaultHitstopDuration = 0.05f;

    [Header("Screen Shake Config")]
    public float traumaDecay = 2.4f;
    public float maxShakeOffset = 0.24f;
    public float maxShakeAngle = 1.6f;

    public static bool EnableScreenShake = true;

    private float _trauma;
    private Vector3 _punchOffset;
    private float _zoomOffset;
    private Coroutine _hitstopCoroutine;
    private Coroutine _slowMoCoroutine;
    private float _timeScaleBeforeHitstop = 1f;
    private bool _isHitstopping = false;
    private bool _isSlowMo = false;
    private float _hitstopEndTime = 0f;
    private float _slowMoEndTime = 0f;
    private float _perlinSeedX;
    private float _perlinSeedY;

    [Header("Damage Glitch & Low-TTL Screen Feedback")]
    private Canvas _glitchCanvas;
    private UnityEngine.UI.Image _glitchImage;
    private UnityEngine.UI.Image _lowTtlVignette;
    private Coroutine _glitchCoroutine;
    private float _lowTtlIntensity;

    // Fast static object pool for zero GC allocation in particle bursts
    private static readonly Queue<SparkMover> _sparkPool = new Queue<SparkMover>();
    private static Transform _sparkPoolContainer;
    private const int INITIAL_SPARK_POOL_SIZE = 36;

    public float CurrentTrauma => _trauma;
    public bool IsHitstopping => _isHitstopping;
    public Vector3 CurrentPunchOffset => EnableScreenShake ? _punchOffset : Vector3.zero;
    public float CurrentZoomOffset => EnableScreenShake ? _zoomOffset : 0f;

    public Vector3 CurrentShakeOffset
    {
        get
        {
            if (!EnableScreenShake) return Vector3.zero;
            Vector3 total = _punchOffset;
            if (_trauma > 0.001f)
            {
                float shake = _trauma * _trauma; // Quadratic falloff
                float time = Time.unscaledTime * 42f;
                float x = (Mathf.PerlinNoise(_perlinSeedX, time) * 2f - 1f) * maxShakeOffset * shake;
                float y = (Mathf.PerlinNoise(_perlinSeedY, time) * 2f - 1f) * maxShakeOffset * shake;
                total += new Vector3(x, y, 0f);
            }
            return total;
        }
    }

    public static JuiceManager Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("JuiceManager");
        return go.AddComponent<JuiceManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        _perlinSeedX = Random.Range(0f, 100f);
        _perlinSeedY = Random.Range(100f, 200f);

        EnsureSparkPoolPrewarmed();
        EnsureGlitchCanvasCreated();
    }

    private void Update()
    {
        if (_trauma > 0f)
        {
            _trauma = Mathf.Max(0f, _trauma - traumaDecay * Time.unscaledDeltaTime);
        }
        if (_punchOffset.sqrMagnitude > 0.00001f)
        {
            _punchOffset = Vector3.Lerp(_punchOffset, Vector3.zero, 18f * Time.unscaledDeltaTime);
        }
        else
        {
            _punchOffset = Vector3.zero;
        }

        if (Mathf.Abs(_zoomOffset) > 0.0005f)
        {
            _zoomOffset = Mathf.Lerp(_zoomOffset, 0f, 11f * Time.unscaledDeltaTime);
        }
        else
        {
            _zoomOffset = 0f;
        }

        // Low-TTL critical crimson screen-edge heartbeat pulse
        if (_lowTtlVignette != null)
        {
            if (_lowTtlIntensity > 0.01f)
            {
                float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.Lerp(5.5f, 11f, _lowTtlIntensity));
                float a = _lowTtlIntensity * (0.14f + 0.16f * beat);
                _lowTtlVignette.color = new Color(0.95f, 0.08f, 0.16f, a);
            }
            else if (_lowTtlVignette.color.a > 0.001f)
            {
                Color c = _lowTtlVignette.color;
                c.a = Mathf.MoveTowards(c.a, 0f, 1.5f * Time.unscaledDeltaTime);
                _lowTtlVignette.color = c;
            }
        }

        // Safety watchdog: Automatically restore Time.timeScale when hitstop/slowmo duration expires
        if (_isHitstopping)
        {
            if (Time.unscaledTime >= _hitstopEndTime)
            {
                EndHitstop();
            }
        }
        else if (_isSlowMo)
        {
            if (Time.unscaledTime >= _slowMoEndTime)
            {
                EndSlowMo();
            }
        }
        else
        {
            // Failsafe watchdog: If timeScale is 0 but nobody paused the game, restore it immediately!
            var gm = GameManager.Instance;
            bool isPausedOrOver = (gm != null && (gm.state == GameManager.GameState.GameOver || gm.state == GameManager.GameState.Paused)) || PauseMenuUI.IsPaused;
            if (!isPausedOrOver && Time.timeScale == 0f)
            {
                Time.timeScale = _timeScaleBeforeHitstop > 0f ? _timeScaleBeforeHitstop : 1f;
            }
        }
    }

    // -------------------------------------------------------------------------
    // 1. Camera Shake (Trauma Model), Directional Impact Punch & Zoom Punch
    // -------------------------------------------------------------------------
    public static void Shake(float amount)
    {
        var jm = Ensure();
        if (jm != null)
        {
            jm._trauma = Mathf.Clamp01(jm._trauma + amount);
        }
    }

    public static void PunchCamera(Vector2 direction, float strength = 0.14f)
    {
        if (!EnableScreenShake || direction.sqrMagnitude < 0.0001f) return;
        var jm = Ensure();
        if (jm != null)
        {
            Vector2 n = direction.normalized * Mathf.Clamp(strength, 0f, 0.35f);
            jm._punchOffset = new Vector3(n.x, n.y, 0f);
        }
    }

    public static void ZoomPunch(float deltaOrtho = -0.26f)
    {
        if (!EnableScreenShake) return;
        var jm = Ensure();
        if (jm != null)
        {
            jm._zoomOffset = Mathf.Clamp(jm._zoomOffset + deltaOrtho, -0.85f, 0.5f);
        }
    }

    public static void SlowMo(float timeScale = 0.28f, float unscaledDuration = 0.32f)
    {
        var jm = Ensure();
        if (jm != null)
        {
            jm.DoSlowMo(Mathf.Clamp(timeScale, 0.12f, 0.9f), Mathf.Clamp(unscaledDuration, 0.05f, 0.8f));
        }
    }

    public void DoSlowMo(float scale, float unscaledDuration)
    {
        var gm = GameManager.Instance;
        if (gm != null && (gm.state == GameManager.GameState.GameOver || gm.state == GameManager.GameState.Paused)) return;
        if (PauseMenuUI.IsPaused) return;

        if (!_isHitstopping)
        {
            Time.timeScale = scale;
        }
        _isSlowMo = true;
        _slowMoEndTime = Time.unscaledTime + unscaledDuration;
        if (_slowMoCoroutine != null) StopCoroutine(_slowMoCoroutine);
        _slowMoCoroutine = StartCoroutine(SlowMoRoutine(unscaledDuration));
    }

    private IEnumerator SlowMoRoutine(float unscaledDuration)
    {
        yield return new WaitForSecondsRealtime(unscaledDuration);
        EndSlowMo();
    }

    public void EndSlowMo()
    {
        if (!_isSlowMo) return;
        _isSlowMo = false;
        if (_slowMoCoroutine != null)
        {
            StopCoroutine(_slowMoCoroutine);
            _slowMoCoroutine = null;
        }
        var gm = GameManager.Instance;
        bool isPausedOrOver = (gm != null && (gm.state == GameManager.GameState.GameOver || gm.state == GameManager.GameState.Paused)) || PauseMenuUI.IsPaused;
        if (!isPausedOrOver && !_isHitstopping)
        {
            Time.timeScale = 1f;
        }
    }

    public static void UpdateLowTTLHeartbeat(float ttlNormalized)
    {
        var jm = Instance;
        if (jm == null) return;
        if (ttlNormalized < 0.25f && ttlNormalized > 0f)
        {
            jm._lowTtlIntensity = Mathf.Clamp01((0.25f - ttlNormalized) / 0.25f);
        }
        else
        {
            jm._lowTtlIntensity = 0f;
        }
    }

    // -------------------------------------------------------------------------
    // 2. Hitstop (Micro Freeze Frame)
    // -------------------------------------------------------------------------
    public static void Hitstop(float duration = 0.05f)
    {
        var jm = Ensure();
        if (jm != null)
        {
            jm.DoHitstop(duration);
        }
    }

    public void DoHitstop(float duration)
    {
        var gm = GameManager.Instance;
        if (gm != null && (gm.state == GameManager.GameState.GameOver || gm.state == GameManager.GameState.Paused)) return;
        if (PauseMenuUI.IsPaused) return;

        // If not already hitstopping, capture the active timescale (typically 1f)
        if (!_isHitstopping)
        {
            _timeScaleBeforeHitstop = Time.timeScale > 0f ? Time.timeScale : 1f;
            _isHitstopping = true;
            Time.timeScale = 0f;
        }

        _hitstopEndTime = Time.unscaledTime + duration;

        if (_hitstopCoroutine != null)
            StopCoroutine(_hitstopCoroutine);

        _hitstopCoroutine = StartCoroutine(HitstopRoutine(duration));
    }

    private IEnumerator HitstopRoutine(float duration)
    {
        yield return new WaitForSecondsRealtime(duration);
        EndHitstop();
    }

    public void EndHitstop()
    {
        if (!_isHitstopping) return;
        _isHitstopping = false;

        if (_hitstopCoroutine != null)
        {
            StopCoroutine(_hitstopCoroutine);
            _hitstopCoroutine = null;
        }

        var gm = GameManager.Instance;
        bool isPausedOrOver = (gm != null && (gm.state == GameManager.GameState.GameOver || gm.state == GameManager.GameState.Paused)) || PauseMenuUI.IsPaused;
        if (!isPausedOrOver)
        {
            Time.timeScale = _timeScaleBeforeHitstop > 0f ? _timeScaleBeforeHitstop : 1f;
        }
    }

    private void OnDisable()
    {
        EndHitstop();
        EndSlowMo();
    }

    private void OnDestroy()
    {
        EndHitstop();
        EndSlowMo();
    }

    // -------------------------------------------------------------------------
    // 3. Screen Glitch Damage Feedback & Low-TTL Edge Pulse
    // -------------------------------------------------------------------------
    private static Sprite _edgeVignetteSprite;
    private static Sprite GetEdgeVignetteSprite()
    {
        if (_edgeVignetteSprite != null) return _edgeVignetteSprite;
        const int sz = 64;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        float half = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = (x - half) / half;
                float ny = (y - half) / half;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                float a = Mathf.Clamp01((dist - 0.58f) / 0.72f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        }
        tex.Apply();
        _edgeVignetteSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 64f);
        return _edgeVignetteSprite;
    }

    private void EnsureGlitchCanvasCreated()
    {
        if (_glitchCanvas != null) return;

        var canvasGO = new GameObject("DamageGlitchCanvas");
        canvasGO.transform.SetParent(transform);
        _glitchCanvas = canvasGO.AddComponent<Canvas>();
        _glitchCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _glitchCanvas.sortingOrder = 999; // Topmost visual effect

        var scaler = canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var lowGo = new GameObject("LowTTLVignette");
        lowGo.transform.SetParent(canvasGO.transform, false);
        _lowTtlVignette = lowGo.AddComponent<UnityEngine.UI.Image>();
        _lowTtlVignette.sprite = GetEdgeVignetteSprite();
        _lowTtlVignette.color = new Color(0.95f, 0.08f, 0.16f, 0f);
        _lowTtlVignette.raycastTarget = false;
        var lowRt = _lowTtlVignette.rectTransform;
        lowRt.anchorMin = Vector2.zero;
        lowRt.anchorMax = Vector2.one;
        lowRt.offsetMin = Vector2.zero;
        lowRt.offsetMax = Vector2.zero;

        var imgGO = new GameObject("GlitchVignette");
        imgGO.transform.SetParent(canvasGO.transform, false);
        _glitchImage = imgGO.AddComponent<UnityEngine.UI.Image>();
        _glitchImage.color = new Color(1f, 0.1f, 0.2f, 0f);
        _glitchImage.raycastTarget = false;

        var rt = _glitchImage.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public static void TriggerDamageGlitch(float duration = 0.14f, Color? flashColor = null)
    {
        var jm = Ensure();
        if (jm != null)
        {
            jm.DoDamageGlitch(duration, flashColor ?? new Color(1f, 0.12f, 0.25f, 0.38f));
        }
    }

    /// <summary>
    /// Brief crisp screen accent flash (e.g. cyan on Parry, warm gold on Boss Phase Shift).
    /// </summary>
    public static void TriggerImpactFlash(Color flashColor, float duration = 0.08f)
    {
        var jm = Ensure();
        if (jm != null)
        {
            jm.DoDamageGlitch(Mathf.Clamp(duration, 0.04f, 0.22f), flashColor);
        }
    }

    public void DoDamageGlitch(float duration, Color flashColor)
    {
        EnsureGlitchCanvasCreated();
        if (_glitchImage == null) return;

        if (_glitchCoroutine != null) StopCoroutine(_glitchCoroutine);
        _glitchCoroutine = StartCoroutine(DamageGlitchRoutine(duration, flashColor));
    }

    private IEnumerator DamageGlitchRoutine(float duration, Color targetColor)
    {
        _glitchImage.color = targetColor;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / duration;
            Color c = targetColor;
            c.a = Mathf.Lerp(targetColor.a, 0f, t);
            _glitchImage.color = c;
            yield return null;
        }

        _glitchImage.color = new Color(targetColor.r, targetColor.g, targetColor.b, 0f);
        _glitchCoroutine = null;
    }

    // -------------------------------------------------------------------------
    // 4. Object-Pooled 2D VFX Particle Bursts
    // -------------------------------------------------------------------------
    private static void EnsureSparkPoolPrewarmed()
    {
        if (_sparkPoolContainer == null)
        {
            var go = new GameObject("SparkPoolContainer");
            Object.DontDestroyOnLoad(go);
            _sparkPoolContainer = go.transform;
            _sparkPool.Clear();
        }

        while (_sparkPool.Count < INITIAL_SPARK_POOL_SIZE)
        {
            var spark = CreateNewPooledSpark();
            if (spark != null) _sparkPool.Enqueue(spark);
        }
    }

    private static SparkMover CreateNewPooledSpark()
    {
        if (_sparkPoolContainer == null)
        {
            var containerGO = new GameObject("SparkPoolContainer");
            Object.DontDestroyOnLoad(containerGO);
            _sparkPoolContainer = containerGO.transform;
        }

        var go = new GameObject("PooledSpark");
        go.transform.SetParent(_sparkPoolContainer);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetSparkSprite();
        sr.sortingOrder = 50;
        var mover = go.AddComponent<SparkMover>();
        go.SetActive(false);
        return mover;
    }

    public static SparkMover GetPooledSpark()
    {
        EnsureSparkPoolPrewarmed();
        SparkMover mover = null;

        while (_sparkPool.Count > 0)
        {
            var candidate = _sparkPool.Dequeue();
            if (candidate != null && candidate.gameObject != null)
            {
                mover = candidate;
                break;
            }
        }

        if (mover == null)
        {
            mover = CreateNewPooledSpark();
        }

        if (mover != null && mover.gameObject != null)
        {
            mover.gameObject.SetActive(true);
        }
        return mover;
    }

    public static void ReturnSparkToPool(SparkMover mover)
    {
        if (mover == null || mover.gameObject == null) return;
        mover.gameObject.SetActive(false);
        if (_sparkPoolContainer != null) mover.transform.SetParent(_sparkPoolContainer);
        _sparkPool.Enqueue(mover);
    }

    public static void SpawnImpactSparks(Vector3 pos, Color? color = null, float facing = 0f)
    {
        Color c = color ?? new Color(0.85f, 0.98f, 1f, 1f);
        int sparkCount = 5;
        for (int i = 0; i < sparkCount; i++)
        {
            var mover = GetPooledSpark();
            mover.transform.position = pos;
            mover.SetColor(i == 0 ? Color.white : c);
            Vector3 baseScale = new Vector3(Random.Range(0.42f, 0.80f), Random.Range(0.14f, 0.24f), 1f);

            Vector2 vel;
            if (facing != 0f)
            {
                float baseAngle = facing > 0f ? 0f : 180f;
                float angle = (baseAngle + Random.Range(-32f, 32f)) * Mathf.Deg2Rad;
                float speed = Random.Range(6f, 13f);
                vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
            }
            else
            {
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float speed = Random.Range(4.5f, 10f);
                vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
            }
            mover.Activate(vel, Random.Range(0.10f, 0.18f), digitalFlicker: false, alignToVelocity: true, initScale: baseScale);
        }
    }

    public static void SpawnDustPuff(Vector3 pos)
    {
        int dustCount = 3;
        Color dustCol = new Color(0.75f, 0.85f, 0.92f, 0.48f);
        for (int i = 0; i < dustCount; i++)
        {
            var mover = GetPooledSpark();
            float spread = (i - 1) * 0.22f + Random.Range(-0.08f, 0.08f);
            mover.transform.position = pos + new Vector3(spread, -0.44f, 0f);
            mover.SetColor(dustCol);
            Vector3 baseScale = new Vector3(Random.Range(0.30f, 0.48f), Random.Range(0.22f, 0.34f), 1f);

            Vector2 vel = new Vector2(spread * 4.5f + Random.Range(-0.6f, 0.6f), Random.Range(0.35f, 1.15f));
            mover.Activate(vel, 0.16f, digitalFlicker: false, alignToVelocity: false, initScale: baseScale);
        }
    }

    public static void SpawnWallSparks(Vector3 pos, int wallSide)
    {
        Color c = new Color(0.75f, 0.94f, 1f, 0.72f);
        int count = 2;
        for (int i = 0; i < count; i++)
        {
            var mover = GetPooledSpark();
            mover.transform.position = pos + new Vector3(wallSide * 0.08f, Random.Range(-0.08f, 0.08f), 0f);
            mover.SetColor(c);
            Vector3 baseScale = new Vector3(Random.Range(0.28f, 0.45f), 0.14f, 1f);

            // Spray diagonally downward away from the wall
            float angle = (-wallSide * 40f + Random.Range(-18f, 18f) - 90f) * Mathf.Deg2Rad;
            float speed = Random.Range(2.5f, 5.2f);
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
            mover.Activate(vel, Random.Range(0.09f, 0.14f), digitalFlicker: false, alignToVelocity: true, initScale: baseScale);
        }
    }

    public static void SpawnDataDissolve(Vector3 pos, int count = 10, Color? color = null)
    {
        Color c = color ?? new Color(0.25f, 0.96f, 0.78f, 0.95f);
        int clamped = Mathf.Clamp(count, 4, 16);
        for (int i = 0; i < clamped; i++)
        {
            var mover = GetPooledSpark();
            mover.transform.position = pos + new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(-0.22f, 0.22f), 0f);
            mover.SetColor(i % 3 == 0 ? Color.white : c);
            float sz = Random.Range(0.20f, 0.38f);
            Vector3 baseScale = new Vector3(sz, sz, 1f);

            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float speed = Random.Range(3.2f, 7.8f);
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
            mover.Activate(vel, Random.Range(0.16f, 0.28f), digitalFlicker: true, alignToVelocity: false, initScale: baseScale);
        }
    }

    /// <summary>
    /// Launches directional glowing pixel debris chunks along the blade strike vector with gravity arc.
    /// </summary>
    public static void SpawnDirectionalDebris(Vector3 pos, float dirX, Color? color = null, int count = 7)
    {
        Color c = color ?? new Color(1f, 0.36f, 0.28f, 1f);
        float dir = Mathf.Abs(dirX) > 0.05f ? Mathf.Sign(dirX) : 1f;
        int clamped = Mathf.Clamp(count, 3, 12);
        for (int i = 0; i < clamped; i++)
        {
            var mover = GetPooledSpark();
            mover.transform.position = pos + new Vector3(Random.Range(-0.18f, 0.18f), Random.Range(-0.15f, 0.25f), 0f);
            mover.SetColor(i == 0 ? Color.white : Color.Lerp(c, new Color(1f, 0.85f, 0.35f, 1f), Random.value * 0.35f));
            float sz = Random.Range(0.22f, 0.42f);
            Vector3 baseScale = new Vector3(sz, sz * Random.Range(0.75f, 1.25f), 1f);
            Vector2 vel = new Vector2(dir * Random.Range(4.8f, 11.5f), Random.Range(2.4f, 6.8f));
            mover.Activate(vel, Random.Range(0.28f, 0.46f), digitalFlicker: true, alignToVelocity: false, initScale: baseScale, gravity: 18f);
        }
    }

    /// <summary>
    /// Expanding neon impact ring at melee strike / kill / parry impact points.
    /// </summary>
    public static void SpawnHitRing(Vector3 pos, Color? color = null, float startScale = 0.28f, float endScale = 1.65f, float duration = 0.18f)
    {
        var go = new GameObject("HitImpactRing");
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * startScale;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetRingSprite();
        sr.color = color ?? new Color(0.55f, 0.96f, 1f, 0.9f);
        sr.sortingOrder = 52;

        var fx = go.AddComponent<CombatRingFX>();
        fx.duration = Mathf.Max(0.06f, duration);
        fx.startScale = startScale;
        fx.endScale = endScale;
    }

    /// <summary>
    /// Razor-sharp Katana-ZERO style X-slash impact glint at blade strike / telegraph / muzzle flash points.
    /// </summary>
    public static void SpawnHitSlashCross(Vector3 pos, float angleDeg = 28f, Color? color = null, float scale = 1.0f)
    {
        var go = new GameObject("HitSlashCross");
        go.transform.position = pos;
        var fx = go.AddComponent<SlashCrossFX>();
        fx.Initialize(angleDeg, color ?? new Color(0.75f, 0.98f, 1f, 1f), Mathf.Clamp(scale, 0.45f, 2.5f));
    }

    /// <summary>
    /// Crisp directional dash burst ring + speed-line streaks on Dash kickoff.
    /// </summary>
    public static void SpawnDashBurst(Vector3 pos, Vector2 dashDir, Color? color = null)
    {
        Color c = color ?? new Color(0.25f, 0.95f, 1f, 0.9f);
        Vector2 dir = dashDir.sqrMagnitude > 0.01f ? dashDir.normalized : Vector2.right;
        SpawnHitRing(pos, new Color(c.r, c.g, c.b, 0.65f), 0.22f, 1.35f, 0.15f);

        for (int i = 0; i < 6; i++)
        {
            var mover = GetPooledSpark();
            Vector2 perp = new Vector2(-dir.y, dir.x) * Random.Range(-0.38f, 0.38f);
            mover.transform.position = pos + (Vector3)perp;
            mover.SetColor(i == 0 ? Color.white : c);
            Vector3 lineScale = new Vector3(Random.Range(0.75f, 1.45f), Random.Range(0.08f, 0.14f), 1f);
            Vector2 vel = -dir * Random.Range(5.5f, 11.5f) + perp * 1.4f;
            mover.Activate(vel, Random.Range(0.11f, 0.18f), digitalFlicker: false, alignToVelocity: true, initScale: lineScale);
        }
    }

    /// <summary>
    /// Bilateral ground dust plumes spraying left & right on heavy landings or Boss Jump Slam impacts.
    /// </summary>
    public static void SpawnLandPlume(Vector3 pos, float intensity = 1.0f, Color? color = null)
    {
        Color dustCol = color ?? new Color(0.78f, 0.88f, 0.95f, 0.62f);
        int perSide = Mathf.Clamp(Mathf.RoundToInt(3 * intensity), 2, 6);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < perSide; i++)
            {
                var mover = GetPooledSpark();
                mover.transform.position = pos + new Vector3(side * Random.Range(0.10f, 0.45f), -0.35f, 0f);
                mover.SetColor(i == 0 ? Color.Lerp(dustCol, Color.white, 0.35f) : dustCol);
                float sz = Random.Range(0.28f, 0.52f) * Mathf.Clamp(intensity, 0.8f, 1.6f);
                Vector2 vel = new Vector2(side * Random.Range(3.2f, 7.2f) * intensity, Random.Range(0.8f, 2.6f) * intensity);
                mover.Activate(vel, Random.Range(0.18f, 0.30f), digitalFlicker: false, alignToVelocity: false, initScale: new Vector3(sz, sz * 0.72f, 1f), gravity: 7.5f);
            }
        }
    }

    /// <summary>
    /// Rising ambient energy ember / glitch spark for enraged Boss phases.
    /// </summary>
    public static void SpawnRisingEmber(Vector3 pos, Color color)
    {
        var mover = GetPooledSpark();
        mover.transform.position = pos + new Vector3(Random.Range(-0.75f, 0.75f), Random.Range(0.1f, 1.5f), 0f);
        mover.SetColor(Random.value < 0.25f ? Color.white : color);
        float sz = Random.Range(0.14f, 0.28f);
        Vector2 vel = new Vector2(Random.Range(-0.85f, 0.85f), Random.Range(1.8f, 3.8f));
        mover.Activate(vel, Random.Range(0.32f, 0.58f), digitalFlicker: true, alignToVelocity: false, initScale: new Vector3(sz, sz, 1f));
    }

    /// <summary>
    /// Crisp floating combat text popup (damage numbers, CRIT, PARRY, BREAK).
    /// </summary>
    public static void SpawnDamageNumber(Vector3 pos, string text, Color? color = null, float scale = 1.0f)
    {
        if (string.IsNullOrEmpty(text)) return;
        var go = new GameObject("DamagePopup");
        go.transform.position = pos + new Vector3(Random.Range(-0.22f, 0.22f), 0.55f, -0.1f);

        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.fontSize = 44;
        tm.characterSize = 0.068f * Mathf.Clamp(scale, 0.7f, 1.8f);
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontStyle = FontStyle.Bold;
        tm.color = color ?? new Color(1f, 0.95f, 0.4f, 1f);

        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 60;

        var fx = go.AddComponent<DamagePopupFX>();
        fx.velocity = new Vector2(Random.Range(-0.9f, 0.9f), Random.Range(2.4f, 3.2f));
        fx.duration = 0.46f;
    }

    private static Sprite _ringSprite;
    private static Sprite GetRingSprite()
    {
        if (_ringSprite != null) return _ringSprite;
        const int sz = 32;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = (d >= 0.72f && d <= 0.98f) ? 1f : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        _ringSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 24f);
        return _ringSprite;
    }

    private static Sprite _sparkSprite;
    private static Sprite GetSparkSprite()
    {
        if (_sparkSprite != null) return _sparkSprite;

        // Crisp 4x4 point-filtered white pixel square (avoids noisy UI ring sprites on particles)
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        for (int x = 0; x < 4; x++)
            for (int y = 0; y < 4; y++)
                tex.SetPixel(x, y, Color.white);
        tex.Apply();
        _sparkSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 16f);
        return _sparkSprite;
    }
}

/// <summary>
/// Reusable pooled pixel particle mover with directional alignment, smooth shrink, drag, and alpha fade.
/// </summary>
public class SparkMover : MonoBehaviour
{
    public Vector2 velocity;
    public float duration = 0.2f;
    private float _timer;
    private SpriteRenderer _sr;
    private Color _initColor;
    private Vector3 _initScale = Vector3.one;
    private bool _digitalFlicker;
    private bool _alignToVelocity;
    private float _gravity;

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        if (_sr != null) _initColor = _sr.color;
    }

    public void SetColor(Color c)
    {
        _initColor = c;
        if (_sr == null) _sr = GetComponent<SpriteRenderer>();
        if (_sr != null) _sr.color = c;
    }

    public void Activate(Vector2 initVelocity, float lifeDuration, bool digitalFlicker = false, bool alignToVelocity = false, Vector3? initScale = null, float gravity = 0f)
    {
        velocity = initVelocity;
        duration = Mathf.Max(0.04f, lifeDuration);
        _timer = 0f;
        _digitalFlicker = digitalFlicker;
        _alignToVelocity = alignToVelocity;
        _gravity = gravity;
        _initScale = initScale ?? transform.localScale;
        transform.localScale = _initScale;
        if (_alignToVelocity && velocity.sqrMagnitude > 0.01f)
        {
            float angleDeg = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
        }
        else
        {
            transform.localRotation = Quaternion.identity;
        }
        if (_sr == null) _sr = GetComponent<SpriteRenderer>();
        if (_sr != null) _sr.color = _initColor;
    }

    private void Update()
    {
        _timer += Time.unscaledDeltaTime;
        if (_gravity > 0f)
        {
            velocity.y -= _gravity * Time.unscaledDeltaTime;
        }
        transform.position += (Vector3)(velocity * Time.unscaledDeltaTime);
        float drag = _gravity > 0f ? 2.2f : 5.5f;
        velocity.x *= Mathf.Max(0f, 1f - drag * Time.unscaledDeltaTime);
        if (_gravity <= 0f) velocity.y *= Mathf.Max(0f, 1f - drag * Time.unscaledDeltaTime);

        float t = Mathf.Clamp01(_timer / duration);
        transform.localScale = Vector3.Lerp(_initScale, _initScale * 0.25f, t);

        if (_sr != null)
        {
            Color c = _initColor;
            c.a = Mathf.Lerp(_initColor.a, 0f, t * t);

            if (_digitalFlicker && Random.value < 0.18f)
            {
                c.a *= 0.45f;
            }

            _sr.color = c;
        }

        if (_timer >= duration)
        {
            JuiceManager.ReturnSparkToPool(this);
        }
    }
}

public class CombatRingFX : MonoBehaviour
{
    public float duration = 0.18f;
    public float startScale = 0.28f;
    public float endScale = 1.65f;
    private float _timer;
    private SpriteRenderer _sr;
    private Color _initColor;

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        if (_sr != null) _initColor = _sr.color;
    }

    private void Update()
    {
        _timer += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(_timer / Mathf.Max(0.05f, duration));
        float eased = 1f - (1f - t) * (1f - t);
        float s = Mathf.Lerp(startScale, endScale, eased);
        transform.localScale = new Vector3(s, s, 1f);
        if (_sr != null)
        {
            Color c = _initColor;
            c.a = Mathf.Lerp(_initColor.a, 0f, t);
            _sr.color = c;
        }
        if (t >= 1f) Destroy(gameObject);
    }
}

public class DamagePopupFX : MonoBehaviour
{
    public Vector2 velocity = new Vector2(0f, 2.8f);
    public float duration = 0.46f;
    private float _timer;
    private TextMesh _tm;
    private Color _initColor;
    private Vector3 _baseScale;

    private void Awake()
    {
        _tm = GetComponent<TextMesh>();
        if (_tm != null) _initColor = _tm.color;
        _baseScale = transform.localScale;
    }

    private void Update()
    {
        _timer += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(_timer / Mathf.Max(0.05f, duration));
        transform.position += (Vector3)(velocity * Time.unscaledDeltaTime);
        velocity.y -= 4.2f * Time.unscaledDeltaTime;

        float punch = t < 0.2f ? Mathf.Lerp(1.35f, 1.0f, t / 0.2f) : Mathf.Lerp(1.0f, 0.85f, (t - 0.2f) / 0.8f);
        transform.localScale = _baseScale * punch;

        if (_tm != null)
        {
            Color c = _initColor;
            c.a = t < 0.55f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.55f) / 0.45f);
            _tm.color = c;
        }
        if (t >= 1f) Destroy(gameObject);
    }
}

/// <summary>
/// Razor-sharp Katana-ZERO style X-slash impact glint (two crossing neon streaks + hot white core).
/// </summary>
public class SlashCrossFX : MonoBehaviour
{
    private Transform _armA;
    private Transform _armB;
    private SpriteRenderer _srA;
    private SpriteRenderer _srB;
    private Color _color;
    private float _scale;
    private float _timer;
    private const float Duration = 0.13f;

    private static Sprite _streakSprite;
    private static Sprite GetStreakSprite()
    {
        if (_streakSprite != null) return _streakSprite;
        const int w = 32;
        const int h = 8;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        float hx = (w - 1) * 0.5f;
        float hy = (h - 1) * 0.5f;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float nx = Mathf.Abs(x - hx) / hx;
                float ny = Mathf.Abs(y - hy) / hy;
                float diamond = 1f - (nx + ny * 0.9f);
                float a = Mathf.Clamp01(diamond * 1.35f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        }
        tex.Apply();
        _streakSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 20f);
        return _streakSprite;
    }

    public void Initialize(float angleDeg, Color color, float scale)
    {
        _color = color;
        _scale = scale;
        Sprite spr = GetStreakSprite();

        var aGo = new GameObject("SlashStreakA");
        aGo.transform.SetParent(transform, false);
        aGo.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
        _armA = aGo.transform;
        _srA = aGo.AddComponent<SpriteRenderer>();
        _srA.sprite = spr;
        _srA.color = Color.white;
        _srA.sortingOrder = 55;

        var bGo = new GameObject("SlashStreakB");
        bGo.transform.SetParent(transform, false);
        bGo.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg + 82f);
        _armB = bGo.transform;
        _srB = bGo.AddComponent<SpriteRenderer>();
        _srB.sprite = spr;
        _srB.color = color;
        _srB.sortingOrder = 54;

        ApplyFrame(0f);
    }

    private void Update()
    {
        _timer += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(_timer / Duration);
        ApplyFrame(t);
        if (t >= 1f) Destroy(gameObject);
    }

    private void ApplyFrame(float t)
    {
        float len = Mathf.Lerp(0.45f, 1.75f, 1f - (1f - t) * (1f - t)) * _scale;
        float thick = Mathf.Lerp(0.85f, 0.04f, t) * _scale;
        if (_armA != null) _armA.localScale = new Vector3(len * 1.15f, thick, 1f);
        if (_armB != null) _armB.localScale = new Vector3(len * 0.72f, thick * 0.85f, 1f);

        float alpha = 1f - t * t;
        if (_srA != null) _srA.color = Color.Lerp(Color.white, _color, t) * new Color(1f, 1f, 1f, alpha);
        if (_srB != null) _srB.color = new Color(_color.r, _color.g, _color.b, _color.a * alpha * 0.9f);
    }
}
