using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reusable combat visual feedback helpers:
/// 1. True pure-white hit-flash shader swap (vivid even on bright sprites).
/// 2. Diegetic world-space enemy mini HP bar with Hades/Dead Cells delayed white damage drain.
/// </summary>
public static class HitFlashHelper
{
    private static Material _whiteFlashMat;
    private static readonly Dictionary<SpriteRenderer, Material> _originalMaterials = new Dictionary<SpriteRenderer, Material>();
    private static readonly Dictionary<SpriteRenderer, Coroutine> _activeFlashes = new Dictionary<SpriteRenderer, Coroutine>();

    private static Material GetWhiteFlashMaterial()
    {
        if (_whiteFlashMat != null) return _whiteFlashMat;
        Shader shader = Shader.Find("GUI/Text Shader");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            _whiteFlashMat = new Material(shader) { name = "HitFlash_PureWhite" };
        }
        return _whiteFlashMat;
    }

    public static void TriggerWhiteFlash(MonoBehaviour host, SpriteRenderer sr, float duration = 0.065f)
    {
        if (host == null || !host.gameObject.activeInHierarchy || sr == null) return;
        Material flashMat = GetWhiteFlashMaterial();
        if (flashMat == null) return;

        if (!_originalMaterials.ContainsKey(sr))
        {
            _originalMaterials[sr] = sr.sharedMaterial;
        }

        if (_activeFlashes.TryGetValue(sr, out var running) && running != null)
        {
            host.StopCoroutine(running);
        }

        _activeFlashes[sr] = host.StartCoroutine(FlashRoutine(sr, flashMat, Mathf.Max(0.03f, duration)));
    }

    private static IEnumerator FlashRoutine(SpriteRenderer sr, Material flashMat, float duration)
    {
        if (sr == null) yield break;
        Color prevColor = sr.color;
        sr.sharedMaterial = flashMat;
        sr.color = Color.white;

        yield return new WaitForSecondsRealtime(duration);

        if (sr != null)
        {
            if (_originalMaterials.TryGetValue(sr, out var origMat) && origMat != null)
            {
                sr.sharedMaterial = origMat;
            }
            sr.color = prevColor;
            _activeFlashes.Remove(sr);
            _originalMaterials.Remove(sr);
        }
    }
}

/// <summary>
/// Sleek world-space mini health bar above damaged enemies with delayed white damage drain.
/// Automatically appears on first hit, stays unflipped regardless of parent localScale, and fades cleanly.
/// </summary>
public class EnemyMiniHealthBar : MonoBehaviour
{
    private Transform _target;
    private float _yOffset;
    private float _targetPct = 1f;
    private float _ghostPct = 1f;
    private float _hideTimer = 4.5f;

    private SpriteRenderer _bgSr;
    private SpriteRenderer _ghostSr;
    private SpriteRenderer _fillSr;
    private Transform _ghostTf;
    private Transform _fillTf;

    private const float BarWidth = 0.96f;
    private const float BarHeight = 0.11f;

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

    public static EnemyMiniHealthBar ShowOrUpdate(Transform enemyRoot, int currentHp, int maxHp, float yOffset = 1.05f)
    {
        if (enemyRoot == null || maxHp <= 0) return null;

        var existing = enemyRoot.GetComponentInChildren<EnemyMiniHealthBar>();
        if (currentHp <= 0)
        {
            if (existing != null) Destroy(existing.gameObject);
            return null;
        }

        if (existing == null)
        {
            var go = new GameObject("EnemyMiniHPBar");
            go.transform.SetParent(enemyRoot, false);
            existing = go.AddComponent<EnemyMiniHealthBar>();
            existing.Initialize(enemyRoot, yOffset, Mathf.Clamp01((float)currentHp / maxHp));
        }
        else
        {
            existing.UpdateHealth(Mathf.Clamp01((float)currentHp / maxHp));
        }
        return existing;
    }

    private void Initialize(Transform target, float yOffset, float initialPct)
    {
        _target = target;
        _yOffset = yOffset;
        _targetPct = initialPct;
        _ghostPct = Mathf.Min(1f, initialPct + 0.35f);
        _hideTimer = 4.5f;

        Sprite px = GetPixelSprite();

        // Dark obsidian border backing
        var bgGo = new GameObject("BG");
        bgGo.transform.SetParent(transform, false);
        bgGo.transform.localScale = new Vector3(BarWidth + 0.08f, BarHeight + 0.06f, 1f);
        _bgSr = bgGo.AddComponent<SpriteRenderer>();
        _bgSr.sprite = px;
        _bgSr.color = new Color(0.06f, 0.07f, 0.11f, 0.88f);
        _bgSr.sortingOrder = 40;

        // Delayed white/gold damage drain bar
        var ghostGo = new GameObject("GhostFill");
        ghostGo.transform.SetParent(transform, false);
        _ghostTf = ghostGo.transform;
        _ghostSr = ghostGo.AddComponent<SpriteRenderer>();
        _ghostSr.sprite = px;
        _ghostSr.color = new Color(1f, 0.94f, 0.72f, 0.95f);
        _ghostSr.sortingOrder = 41;

        // Active crimson health fill
        var fillGo = new GameObject("HPFill");
        fillGo.transform.SetParent(transform, false);
        _fillTf = fillGo.transform;
        _fillSr = fillGo.AddComponent<SpriteRenderer>();
        _fillSr.sprite = px;
        _fillSr.color = new Color(1f, 0.22f, 0.32f, 0.98f);
        _fillSr.sortingOrder = 42;

        ApplyBars(1f);
    }

    public void UpdateHealth(float pct)
    {
        _targetPct = Mathf.Clamp01(pct);
        if (_targetPct > _ghostPct) _ghostPct = _targetPct;
        _hideTimer = 4.5f;
        ApplyBars(1f);
    }

    private void LateUpdate()
    {
        if (_target == null)
        {
            Destroy(gameObject);
            return;
        }

        // Counter-scale against parent localScale & squash so HP bar stays razor-crisp and unflipped
        Vector3 ps = _target.lossyScale;
        float invX = Mathf.Abs(ps.x) > 0.05f ? 1f / ps.x : 1f;
        float invY = Mathf.Abs(ps.y) > 0.05f ? 1f / ps.y : 1f;
        transform.localScale = new Vector3(invX, invY, 1f);
        transform.position = _target.position + new Vector3(0f, _yOffset, -0.05f);

        _ghostPct = Mathf.MoveTowards(_ghostPct, _targetPct, 0.85f * Time.unscaledDeltaTime);
        _hideTimer -= Time.unscaledDeltaTime;

        float alpha = _hideTimer < 0.6f ? Mathf.Clamp01(_hideTimer / 0.6f) : 1f;
        ApplyBars(alpha);

        if (_hideTimer <= 0f)
        {
            Destroy(gameObject);
        }
    }

    private void ApplyBars(float alpha)
    {
        float fillW = BarWidth * _targetPct;
        float ghostW = BarWidth * Mathf.Max(_targetPct, _ghostPct);

        if (_fillTf != null)
        {
            _fillTf.localScale = new Vector3(fillW, BarHeight, 1f);
            _fillTf.localPosition = new Vector3(-BarWidth * 0.5f + fillW * 0.5f, 0f, -0.01f);
        }
        if (_ghostTf != null)
        {
            _ghostTf.localScale = new Vector3(ghostW, BarHeight, 1f);
            _ghostTf.localPosition = new Vector3(-BarWidth * 0.5f + ghostW * 0.5f, 0f, -0.005f);
        }
        if (_bgSr != null) _bgSr.color = new Color(0.06f, 0.07f, 0.11f, 0.88f * alpha);
        if (_ghostSr != null) _ghostSr.color = new Color(1f, 0.94f, 0.72f, 0.95f * alpha);
        if (_fillSr != null) _fillSr.color = new Color(1f, 0.22f, 0.32f, 0.98f * alpha);
    }
}

/// <summary>
/// Dynamic pixel-crisp contact shadow projected onto the solid floor directly beneath a character, enemy, or boss.
/// Shrinks and fades smoothly with height above ground to sharpen platforming landing readability.
/// </summary>
public class DynamicContactShadow : MonoBehaviour
{
    public float maxCastDistance = 6.5f;
    public Vector2 baseScale = new Vector2(0.88f, 0.22f);
    public float maxAlpha = 0.44f;
    public float yOriginOffset = 0.25f;

    private Transform _shadowTf;
    private SpriteRenderer _shadowSr;
    private static Sprite _ovalSprite;

    private static Sprite GetOvalSprite()
    {
        if (_ovalSprite != null) return _ovalSprite;
        const int w = 24;
        const int h = 10;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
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
                float d = nx * nx + ny * ny;
                float a = d <= 0.65f ? 1f : (d <= 1.0f ? 0.55f : 0f);
                tex.SetPixel(x, y, new Color(0f, 0f, 0f, a));
            }
        }
        tex.Apply();
        _ovalSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 20f);
        return _ovalSprite;
    }

    public static DynamicContactShadow Attach(GameObject host, Vector2 scale, float maxDist = 6.5f, float maxAlpha = 0.44f, float originY = 0.25f)
    {
        if (host == null) return null;
        var existing = host.GetComponent<DynamicContactShadow>();
        if (existing != null) return existing;
        var comp = host.AddComponent<DynamicContactShadow>();
        comp.baseScale = scale;
        comp.maxCastDistance = maxDist;
        comp.maxAlpha = maxAlpha;
        comp.yOriginOffset = originY;
        return comp;
    }

    private void Awake()
    {
        var go = new GameObject("ContactShadow");
        go.transform.SetParent(transform, false);
        _shadowTf = go.transform;
        _shadowSr = go.AddComponent<SpriteRenderer>();
        _shadowSr.sprite = GetOvalSprite();
        _shadowSr.color = new Color(0f, 0f, 0f, maxAlpha);
        _shadowSr.sortingOrder = 6;
    }

    private void LateUpdate()
    {
        if (_shadowTf == null || _shadowSr == null) return;

        Vector2 origin = (Vector2)transform.position + Vector2.up * yOriginOffset;
        float bestDist = float.MaxValue;
        float surfaceY = 0f;
        bool found = false;

        foreach (var hit in Physics2D.RaycastAll(origin, Vector2.down, maxCastDistance))
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            if (hit.collider.gameObject == gameObject || hit.collider.transform.IsChildOf(transform)) continue;
            if (hit.collider.GetComponentInParent<PlayerController>() != null) continue;
            if (hit.collider.GetComponentInParent<IEnemyDamageable>() != null) continue;
            if (hit.normal.y < 0.5f) continue;

            if (hit.distance < bestDist)
            {
                bestDist = hit.distance;
                surfaceY = hit.point.y;
                found = true;
            }
        }

        if (!found)
        {
            _shadowSr.enabled = false;
            return;
        }

        _shadowSr.enabled = true;
        float heightAbove = Mathf.Max(0f, transform.position.y - surfaceY);
        float t = Mathf.Clamp01(heightAbove / Mathf.Max(1f, maxCastDistance));
        float scaleMult = Mathf.Lerp(1.0f, 0.38f, t);

        // Counter-scale parent scale/flip so shadow remains flat and aligned with world floor
        Vector3 ps = transform.lossyScale;
        float invX = Mathf.Abs(ps.x) > 0.05f ? 1f / Mathf.Abs(ps.x) : 1f;
        float invY = Mathf.Abs(ps.y) > 0.05f ? 1f / Mathf.Abs(ps.y) : 1f;
        _shadowTf.localScale = new Vector3(baseScale.x * scaleMult * invX, baseScale.y * scaleMult * invY, 1f);
        _shadowTf.rotation = Quaternion.identity;
        _shadowTf.position = new Vector3(transform.position.x, surfaceY + 0.03f, transform.position.z + 0.02f);
        _shadowSr.color = new Color(0.02f, 0.04f, 0.08f, Mathf.Lerp(maxAlpha, 0.08f, t));
    }
}

/// <summary>
/// Lightweight fading sprite after-image ghost (used by Boss dashes/slams and high-speed strikes).
/// </summary>
public class SpriteAfterimageGhost : MonoBehaviour
{
    private SpriteRenderer _sr;
    private Color _startColor;
    private Vector3 _startScale;
    private float _duration;
    private float _timer;

    public static void Spawn(SpriteRenderer source, Color tint, float duration = 0.22f, int sortingOffset = -1)
    {
        if (source == null || source.sprite == null) return;
        var go = new GameObject("AfterimageGhost");
        go.transform.position = source.transform.position;
        go.transform.rotation = source.transform.rotation;
        go.transform.localScale = source.transform.lossyScale;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = source.sprite;
        sr.flipX = source.flipX;
        sr.flipY = source.flipY;
        sr.color = tint;
        sr.sortingLayerID = source.sortingLayerID;
        sr.sortingOrder = source.sortingOrder + sortingOffset;

        var ghost = go.AddComponent<SpriteAfterimageGhost>();
        ghost._sr = sr;
        ghost._startColor = tint;
        ghost._startScale = go.transform.localScale;
        ghost._duration = Mathf.Max(0.06f, duration);
    }

    private void Update()
    {
        _timer += Time.deltaTime;
        float t = Mathf.Clamp01(_timer / _duration);
        transform.localScale = _startScale * Mathf.Lerp(1.0f, 0.92f, t);
        if (_sr != null)
        {
            Color c = _startColor;
            c.a = Mathf.Lerp(_startColor.a, 0f, t * t);
            _sr.color = c;
        }
        if (t >= 1f) Destroy(gameObject);
    }
}
