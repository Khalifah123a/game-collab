using UnityEngine;

/// <summary>
/// Shared comic-cyberpunk attack telegraph &amp; impact VFX helpers for enemies and bosses.
/// Generates cached crisp procedural sprites (jagged hazard lanes, 4-point parry glints,
/// unblockable crimson crosses, crescent blade arcs, twin-jaw fang snaps, ground fissures)
/// and lightweight self-cleaning animated VFX objects.
/// </summary>
public static class CombatAttackFeel
{
    private static Sprite _jaggedHazardSprite;
    private static Sprite _slashArcSprite;
    private static Sprite _biteSnapSprite;
    private static Sprite _parryGlintSprite;
    private static Sprite _unblockableCrossSprite;
    private static Sprite _groundCrackSprite;

    public static Sprite GetJaggedHazardSprite()
    {
        if (_jaggedHazardSprite != null) return _jaggedHazardSprite;
        const int w = 64, h = 16;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                // Jagged serrated top/bottom rim + slanted comic hazard chevrons
                bool topBorder = y >= h - 2 - ((x * 3) % 3);
                bool botBorder = y <= 1 + ((x * 5) % 3);
                if (topBorder || botBorder)
                {
                    px[y * w + x] = new Color32(255, 255, 255, 255);
                }
                else
                {
                    int stripe = (x + y * 2) % 16;
                    byte a = stripe < 9 ? (byte)215 : (byte)85;
                    px[y * w + x] = new Color32(255, 255, 255, a);
                }
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        _jaggedHazardSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
        return _jaggedHazardSprite;
    }

    public static Sprite GetSlashArcSprite()
    {
        if (_slashArcSprite != null) return _slashArcSprite;
        const int w = 36, h = 44;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float ny = (y - h * 0.5f) / (h * 0.46f);
            float curveX = 18f + (1f - ny * ny) * 14f;
            float thickness = Mathf.Lerp(1.8f, 6.5f, Mathf.Max(0f, 1f - ny * ny));
            for (int x = 0; x < w; x++)
            {
                float d = curveX - x;
                if (d >= 0f && d <= thickness && Mathf.Abs(ny) <= 1f)
                {
                    bool core = d <= thickness * 0.48f;
                    px[y * w + x] = core ? new Color32(255, 255, 255, 255) : new Color32(235, 245, 255, 200);
                }
                else
                {
                    px[y * w + x] = new Color32(0, 0, 0, 0);
                }
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        _slashArcSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.45f, 0.5f), 28f);
        return _slashArcSprite;
    }

    public static Sprite GetBiteSnapSprite()
    {
        if (_biteSnapSprite != null) return _biteSnapSprite;
        const int w = 36, h = 36;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[w * h];
        // Upper and lower serrated cyber-fang rows snapping shut along center horizontal band
        int[] fangTipsX = { 6, 14, 22, 30 };
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool hit = false;
                // Horizontal shock bar
                if (Mathf.Abs(y - h / 2) <= 1 && x >= 3 && x <= w - 4) hit = true;
                // Fangs pointing toward center y = 18
                for (int f = 0; f < fangTipsX.Length; f++)
                {
                    int dx = Mathf.Abs(x - fangTipsX[f]);
                    int dyTop = y - 20;
                    int dyBot = 16 - y;
                    if (dyTop >= 0 && dyTop <= 12 && dx <= dyTop / 2) hit = true;
                    if (dyBot >= 0 && dyBot <= 12 && dx <= dyBot / 2) hit = true;
                }
                if (hit)
                    px[y * w + x] = new Color32(255, 255, 255, 255);
                else
                    px[y * w + x] = new Color32(0, 0, 0, 0);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        _biteSnapSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 28f);
        return _biteSnapSprite;
    }

    public static Sprite GetParryGlintSprite()
    {
        if (_parryGlintSprite != null) return _parryGlintSprite;
        const int s = 32;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[s * s];
        float c = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float dx = Mathf.Abs(x - c);
                float dy = Mathf.Abs(y - c);
                float hArm = dx / 15f;
                float vArm = dy / 15f;
                bool inStar = (dy <= (1f - hArm) * 3.8f && dx <= 15f)
                           || (dx <= (1f - vArm) * 3.8f && dy <= 15f)
                           || (dx + dy <= 5.2f);
                if (inStar)
                {
                    byte a = (dx + dy <= 3.5f || dy <= 1.2f || dx <= 1.2f) ? (byte)255 : (byte)215;
                    px[y * s + x] = new Color32(255, 255, 255, a);
                }
                else
                {
                    px[y * s + x] = new Color32(0, 0, 0, 0);
                }
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        _parryGlintSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 28f);
        return _parryGlintSprite;
    }

    public static Sprite GetUnblockableCrossSprite()
    {
        if (_unblockableCrossSprite != null) return _unblockableCrossSprite;
        const int s = 32;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[s * s];
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                int d1 = Mathf.Abs(x - y);
                int d2 = Mathf.Abs((s - 1 - x) - y);
                bool arm = (d1 <= 2 || d2 <= 2) && x >= 3 && x <= s - 4 && y >= 3 && y <= s - 4;
                bool glitch = (y == 8 || y == 23) && (x >= 2 && x <= 7 || x >= s - 8 && x <= s - 3);
                px[y * s + x] = (arm || glitch) ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        _unblockableCrossSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 28f);
        return _unblockableCrossSprite;
    }

    public static Sprite GetGroundCrackSprite()
    {
        if (_groundCrackSprite != null) return _groundCrackSprite;
        const int w = 48, h = 14;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float jagged = Mathf.Sin(x * 0.55f) * 2.5f + Mathf.Cos(x * 1.15f) * 1.6f;
                float dist = Mathf.Abs((y - h * 0.45f) - jagged);
                if (dist <= 1.8f && x >= 2 && x <= w - 3)
                    px[y * w + x] = new Color32(255, 255, 255, 245);
                else if (dist <= 3.6f && x >= 4 && x <= w - 5)
                    px[y * w + x] = new Color32(255, 255, 255, 110);
                else
                    px[y * w + x] = new Color32(0, 0, 0, 0);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        _groundCrackSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        return _groundCrackSprite;
    }

    public static void SpawnParryGlint(Vector3 pos, Color? color = null, float scale = 1.15f, bool playSound = true)
    {
        if (playSound)
            AudioManager.Play("sfx_parry", 0.48f, 1.55f);

        Color col = color ?? new Color(1f, 0.90f, 0.25f, 1f);
        var go = new GameObject("ParryGlintVFX");
        go.hideFlags = HideFlags.DontSave;
        go.transform.position = pos + new Vector3(0f, 0f, -0.06f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetParryGlintSprite();
        sr.color = col;
        sr.sortingOrder = 26;

        var mover = go.AddComponent<TransientVfxRunner>();
        mover.Setup(sr, col, Vector2.zero, scale * 0.45f, scale * 1.55f, rotSpeed: 185f, duration: 0.18f);
    }

    public static void SpawnUnblockableFlash(Vector3 pos, float scale = 1.3f, bool playSound = true)
    {
        if (playSound)
            AudioManager.Play("sfx_hurt", 0.50f, 0.58f);

        Color crimson = new Color(1f, 0.05f, 0.26f, 1f);
        var go = new GameObject("UnblockableCrossVFX");
        go.hideFlags = HideFlags.DontSave;
        go.transform.position = pos + new Vector3(0f, 0f, -0.07f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetUnblockableCrossSprite();
        sr.color = crimson;
        sr.sortingOrder = 26;

        var mover = go.AddComponent<TransientVfxRunner>();
        mover.Setup(sr, crimson, Vector2.up * 0.25f, scale * 0.6f, scale * 1.45f, rotSpeed: 0f, duration: 0.26f, pulseFlicker: true);
    }

    public static void SpawnSlashWave(Vector3 pos, float dirX, Color color, float scale = 1.15f, bool isBite = false)
    {
        float sign = dirX >= 0f ? 1f : -1f;
        var go = new GameObject(isBite ? "BiteSnapVFX" : "SlashWaveVFX");
        go.hideFlags = HideFlags.DontSave;
        go.transform.position = pos + new Vector3(0f, 0f, -0.05f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = isBite ? GetBiteSnapSprite() : GetSlashArcSprite();
        sr.color = color;
        sr.sortingOrder = 24;
        sr.flipX = sign < 0f;

        var mover = go.AddComponent<TransientVfxRunner>();
        mover.Setup(sr, color, new Vector2(sign * 3.2f, 0f), scale * 0.85f, scale * 1.32f, rotSpeed: 0f, duration: 0.15f);
    }

    public static void SpawnAfterimage(SpriteRenderer source, Color tint, float lifetime = 0.16f)
    {
        if (source == null || source.sprite == null) return;
        var go = new GameObject("CombatAfterimage");
        go.hideFlags = HideFlags.DontSave;
        go.transform.position = source.transform.position + new Vector3(0f, 0f, 0.02f);
        go.transform.rotation = source.transform.rotation;
        go.transform.localScale = source.transform.lossyScale;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = source.sprite;
        sr.flipX = source.flipX;
        sr.flipY = source.flipY;
        sr.sortingLayerID = source.sortingLayerID;
        sr.sortingOrder = source.sortingOrder - 1;
        sr.color = tint;

        var mover = go.AddComponent<TransientVfxRunner>();
        mover.Setup(sr, tint, Vector2.zero, 1f, 0.94f, rotSpeed: 0f, duration: Mathf.Max(0.06f, lifetime), preserveTransformScale: true);
    }

    public static void SpawnGroundCrack(Vector3 pos, Color color, float width = 1.3f, float duration = 0.35f)
    {
        var go = new GameObject("GroundCrackVFX");
        go.hideFlags = HideFlags.DontSave;
        go.transform.position = pos + new Vector3(0f, 0.08f, -0.02f);
        go.transform.localScale = new Vector3(width, 0.9f, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetGroundCrackSprite();
        sr.color = color;
        sr.sortingOrder = 12;

        var mover = go.AddComponent<TransientVfxRunner>();
        mover.Setup(sr, color, Vector2.zero, 1f, 1.08f, rotSpeed: 0f, duration: Mathf.Max(0.12f, duration), preserveTransformScale: true);
    }

    private sealed class TransientVfxRunner : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private Color _baseColor;
        private Vector2 _vel;
        private float _startScale;
        private float _endScale;
        private float _rotSpeed;
        private float _duration;
        private float _elapsed;
        private bool _pulseFlicker;
        private bool _preserveScale;
        private Vector3 _initialScale;

        public void Setup(
            SpriteRenderer sr,
            Color baseColor,
            Vector2 vel,
            float startScale,
            float endScale,
            float rotSpeed,
            float duration,
            bool pulseFlicker = false,
            bool preserveTransformScale = false)
        {
            _sr = sr;
            _baseColor = baseColor;
            _vel = vel;
            _startScale = startScale;
            _endScale = endScale;
            _rotSpeed = rotSpeed;
            _duration = Mathf.Max(0.04f, duration);
            _pulseFlicker = pulseFlicker;
            _preserveScale = preserveTransformScale;
            _initialScale = transform.localScale;
            if (!preserveTransformScale)
                transform.localScale = Vector3.one * startScale;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / _duration);
            if (_vel.sqrMagnitude > 0.0001f)
            {
                transform.position += (Vector3)(_vel * (1f - t * 0.55f) * dt);
            }
            if (Mathf.Abs(_rotSpeed) > 0.01f)
            {
                transform.Rotate(0f, 0f, _rotSpeed * dt);
            }

            float s = Mathf.Lerp(_startScale, _endScale, t);
            transform.localScale = _preserveScale ? _initialScale * s : Vector3.one * s;

            if (_sr != null)
            {
                float alpha = 1f - t * t;
                if (_pulseFlicker)
                    alpha *= 0.6f + 0.4f * Mathf.Sin(Time.time * 48f);
                Color c = _baseColor;
                c.a = _baseColor.a * alpha;
                _sr.color = c;
            }

            if (_elapsed >= _duration)
            {
                Destroy(gameObject);
            }
        }
    }
}
