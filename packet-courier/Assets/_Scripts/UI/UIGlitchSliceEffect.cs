using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dual-mode horizontal slice-tear glitch effect for the separated "CARRY IT OUT" logo layers.
/// When continuousShimmer is enabled (used on TitleCIO_GlitchCyan &amp; TitleCIO_GlitchCrimson),
/// the artist's painted glitch smears crackle and jitter continuously along their streak direction
/// while periodically firing high-energy surge bursts without ever obscuring the crisp base letters.
/// </summary>
public class UIGlitchSliceEffect : BaseMeshEffect
{
    public int sliceCount = 14;
    public float maxHorizontalTear = 24f;
    public float minBurstInterval = 1.2f;
    public float maxBurstInterval = 2.6f;

    [Header("Painted Glitch Layer Shimmer")]
    public bool continuousShimmer = false;
    public float horizontalBias = 1f; // +1 for Cyan (rightward), -1 for Crimson (leftward)

    [Header("Optional Sibling / Base References")]
    public RectTransform targetBaseRt;
    public RectTransform cyanGhostRt;
    public Image cyanGhostImg;
    public RectTransform crimsonGhostRt;
    public Image crimsonGhostImg;
    public RectTransform targetLogoRt;

    private float[] _sliceOffsets;
    private float _burstCooldown = 1.1f;
    private float _burstRemaining;
    private float _burstIntensity = 1f;
    private float _stepTimer;
    private bool _anyOffsetActive;
    private RectTransform _selfRt;

    protected override void OnEnable()
    {
        base.OnEnable();
        _selfRt = transform as RectTransform;
    }

    public void TriggerBurst(float duration = 0.24f, float intensity = 1.25f)
    {
        _burstRemaining = Mathf.Max(_burstRemaining, duration);
        _burstIntensity = Mathf.Max(_burstIntensity, intensity);
        _stepTimer = 99f;
    }

    private void Update()
    {
        if (!Application.isPlaying) return;

        int n = Mathf.Clamp(sliceCount, 4, 24);
        if (_sliceOffsets == null || _sliceOffsets.Length != n)
            _sliceOffsets = new float[n];

        float dt = Time.unscaledDeltaTime;

        if (continuousShimmer)
        {
            UpdateContinuousLayerMode(n, dt);
        }
        else
        {
            UpdateLegacySingleLogoMode(n, dt);
        }
    }

    private void UpdateContinuousLayerMode(int n, float dt)
    {
        bool surging = _burstRemaining > 0f;
        if (surging) _burstRemaining -= dt;

        _stepTimer += dt;
        float stepInterval = surging ? 0.042f : 0.058f; // ~17-24 FPS crisp digital shimmer

        if (_stepTimer >= stepInterval)
        {
            _stepTimer = 0f;
            for (int i = 0; i < n; i++) _sliceOffsets[i] = 0f;

            float bias = Mathf.Abs(horizontalBias) > 0.01f ? Mathf.Sign(horizontalBias) : 1f;
            int bands = surging ? Random.Range(4, 7) : Random.Range(2, 4);
            for (int b = 0; b < bands; b++)
            {
                int idx = Random.Range(0, n);
                float mag = surging
                    ? Random.Range(8f, maxHorizontalTear) * _burstIntensity
                    : Random.Range(1.5f, 7.5f);
                // 82% biased along smear direction, 18% sharp micro back-snap for authentic signal tear
                float dir = (Random.value < 0.82f) ? bias : -bias;
                _sliceOffsets[idx] = dir * mag;
            }
            _anyOffsetActive = true;

            if (_selfRt == null) _selfRt = transform as RectTransform;
            if (_selfRt != null)
            {
                float jitterX = surging
                    ? bias * Random.Range(3f, 9f) * _burstIntensity
                    : bias * Random.Range(0f, 3.8f);
                float jitterY = surging ? Random.Range(-2.5f, 2.5f) : Random.Range(-1.0f, 1.0f);
                _selfRt.anchoredPosition = new Vector2(jitterX, jitterY);
            }

            if (graphic != null)
            {
                Color c = graphic.color;
                c.a = surging ? Random.Range(0.78f, 1.0f) : Random.Range(0.86f, 1.0f);
                graphic.color = c;
                graphic.SetVerticesDirty();
            }

            if (targetBaseRt != null)
            {
                if (surging && Random.value < 0.30f)
                    targetBaseRt.anchoredPosition = new Vector2(Random.Range(-2.5f, 2.5f), Random.Range(-1.0f, 1.0f));
                else
                    targetBaseRt.anchoredPosition = Vector2.zero;
            }
        }

        if (!surging)
        {
            _burstIntensity = 1f;
            _burstCooldown -= dt;
            if (_burstCooldown <= 0f)
            {
                _burstCooldown = Random.Range(minBurstInterval, maxBurstInterval);
                TriggerBurst(Random.Range(0.16f, 0.30f), Random.Range(0.95f, 1.35f));
            }
        }
    }

    private void UpdateLegacySingleLogoMode(int n, float dt)
    {
        if (_burstRemaining > 0f)
        {
            _burstRemaining -= dt;
            _stepTimer += dt;
            _anyOffsetActive = true;

            if (_stepTimer >= 0.045f)
            {
                _stepTimer = 0f;
                for (int i = 0; i < n; i++) _sliceOffsets[i] = 0f;

                int bands = Random.Range(2, 5);
                for (int b = 0; b < bands; b++)
                {
                    int idx = Random.Range(0, n);
                    float sign = Random.value < 0.5f ? -1f : 1f;
                    float mag = Random.Range(8f, maxHorizontalTear) * _burstIntensity;
                    _sliceOffsets[idx] = sign * mag;
                }

                if (cyanGhostRt != null)
                    cyanGhostRt.anchoredPosition = new Vector2(Random.Range(-18f, -6f) * _burstIntensity, Random.Range(-4f, 4f));
                if (cyanGhostImg != null)
                    cyanGhostImg.color = new Color(0f, 0.85f, 1f, Random.Range(0.55f, 0.82f));

                if (crimsonGhostRt != null)
                    crimsonGhostRt.anchoredPosition = new Vector2(Random.Range(6f, 18f) * _burstIntensity, Random.Range(-4f, 4f));
                if (crimsonGhostImg != null)
                    crimsonGhostImg.color = new Color(1f, 0f, 0.26f, Random.Range(0.55f, 0.82f));

                if (targetLogoRt != null)
                    targetLogoRt.localScale = Random.value < 0.40f ? new Vector3(1.02f, 0.985f, 1f) : Vector3.one;

                if (graphic != null) graphic.SetVerticesDirty();
            }
        }
        else
        {
            if (_anyOffsetActive)
            {
                for (int i = 0; i < n; i++) _sliceOffsets[i] = 0f;
                _anyOffsetActive = false;
                _burstIntensity = 1f;
                if (targetLogoRt != null) targetLogoRt.localScale = Vector3.one;
                if (graphic != null) graphic.SetVerticesDirty();
            }

            float t = Time.unscaledTime;
            if (cyanGhostRt != null)
                cyanGhostRt.anchoredPosition = new Vector2(-2.5f - Mathf.Sin(t * 4.2f) * 1.5f, 1.0f);
            if (cyanGhostImg != null)
                cyanGhostImg.color = new Color(0f, 0.85f, 1f, 0.22f);

            if (crimsonGhostRt != null)
                crimsonGhostRt.anchoredPosition = new Vector2(2.5f + Mathf.Cos(t * 3.8f) * 1.5f, -1.0f);
            if (crimsonGhostImg != null)
                crimsonGhostImg.color = new Color(1f, 0f, 0.26f, 0.22f);

            _burstCooldown -= dt;
            if (_burstCooldown <= 0f)
            {
                _burstCooldown = Random.Range(minBurstInterval, maxBurstInterval);
                TriggerBurst(Random.Range(0.14f, 0.30f), Random.Range(0.85f, 1.25f));
            }
        }
    }

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || !Application.isPlaying || !_anyOffsetActive || vh.currentVertCount != 4 || _sliceOffsets == null)
            return;

        UIVertex v0 = default; vh.PopulateUIVertex(ref v0, 0); // BL
        UIVertex v1 = default; vh.PopulateUIVertex(ref v1, 1); // TL
        UIVertex v2 = default; vh.PopulateUIVertex(ref v2, 2); // TR
        UIVertex v3 = default; vh.PopulateUIVertex(ref v3, 3); // BR

        int n = _sliceOffsets.Length;
        vh.Clear();

        for (int i = 0; i < n; i++)
        {
            float t0 = i / (float)n;
            float t1 = (i + 1) / (float)n;
            float xOff = _sliceOffsets[i];

            UIVertex bl = LerpEdge(v0, v1, t0);
            UIVertex tl = LerpEdge(v0, v1, t1);
            UIVertex tr = LerpEdge(v3, v2, t1);
            UIVertex br = LerpEdge(v3, v2, t0);

            bl.position.x += xOff;
            tl.position.x += xOff;
            tr.position.x += xOff;
            br.position.x += xOff;

            int baseIdx = vh.currentVertCount;
            vh.AddVert(bl);
            vh.AddVert(tl);
            vh.AddVert(tr);
            vh.AddVert(br);

            vh.AddTriangle(baseIdx, baseIdx + 1, baseIdx + 2);
            vh.AddTriangle(baseIdx, baseIdx + 2, baseIdx + 3);
        }
    }

    private static UIVertex LerpEdge(UIVertex a, UIVertex b, float t)
    {
        UIVertex res = a;
        res.position = Vector3.LerpUnclamped(a.position, b.position, t);
        res.uv0 = Vector4.LerpUnclamped(a.uv0, b.uv0, t);
        res.color = Color32.LerpUnclamped(a.color, b.color, t);
        return res;
    }
}
