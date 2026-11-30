using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Edge-only liquid water-wave mesh deformer for jagged Unity uGUI button &amp; panel borders.
/// Subdivides standard 4-vertex Image quads into a 28x8 grid and smoothly masks wave displacement
/// strictly to the outer perimeter (top, bottom, left, right borders) while keeping the interior
/// fill, hatched box, and text 100% undistorted and steady.
/// </summary>
public class UIWaterWaveEffect : BaseMeshEffect
{
    public int segmentsX = 28;
    public int segmentsY = 8;
    public float amplitudeY = 4.2f;
    public float amplitudeX = 2.2f;
    public float frequencyX = 13.5f;
    public float frequencyY = 7.0f;
    public float waveSpeed = 3.2f;
    public float phaseOffset = 0f;
    public bool edgeOnly = true;
    [Range(0f, 1f)] public float topEdgeStart = 0.74f;
    [Range(0f, 1f)] public float bottomEdgeEnd = 0.28f;
    [Range(0f, 0.5f)] public float sideEdgeWidth = 0.06f;
    public bool enableInEditMode = false;

    private float _phase;
    private float _targetAmpY;
    private float _targetAmpX;
    private float _targetSpeed;
    private float _currentAmpY;
    private float _currentAmpX;
    private float _currentSpeed;

    protected override void OnEnable()
    {
        base.OnEnable();
        _currentAmpY = _targetAmpY = amplitudeY;
        _currentAmpX = _targetAmpX = amplitudeX;
        _currentSpeed = _targetSpeed = waveSpeed;
    }

    public void SetWaveIntensity(float ampY, float ampX, float speed)
    {
        _targetAmpY = ampY;
        _targetAmpX = ampX;
        _targetSpeed = speed;
    }

    private void Update()
    {
        if (!Application.isPlaying && !enableInEditMode) return;

        float dt = Time.unscaledDeltaTime;
        float lerpRate = Mathf.Clamp01(10f * dt);
        _currentAmpY = Mathf.Lerp(_currentAmpY, _targetAmpY, lerpRate);
        _currentAmpX = Mathf.Lerp(_currentAmpX, _targetAmpX, lerpRate);
        _currentSpeed = Mathf.Lerp(_currentSpeed, _targetSpeed, lerpRate);

        _phase += dt * _currentSpeed;
        if (_phase > 628.3185f) _phase -= 628.3185f;

        if (graphic != null)
        {
            graphic.SetVerticesDirty();
        }
    }

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || (!Application.isPlaying && !enableInEditMode) || vh.currentVertCount == 0)
            return;

        if (vh.currentVertCount == 4)
        {
            UIVertex v0 = default; vh.PopulateUIVertex(ref v0, 0); // Bottom-Left
            UIVertex v1 = default; vh.PopulateUIVertex(ref v1, 1); // Top-Left
            UIVertex v2 = default; vh.PopulateUIVertex(ref v2, 2); // Top-Right
            UIVertex v3 = default; vh.PopulateUIVertex(ref v3, 3); // Bottom-Right

            int sx = Mathf.Clamp(segmentsX, 4, 36);
            int sy = Mathf.Clamp(segmentsY, 2, 12);

            vh.Clear();

            for (int iy = 0; iy <= sy; iy++)
            {
                float v = iy / (float)sy;
                for (int ix = 0; ix <= sx; ix++)
                {
                    float u = ix / (float)sx;
                    UIVertex vert = BilerpVertex(v0, v1, v2, v3, u, v);

                    if (edgeOnly)
                    {
                        float topMask = topEdgeStart < 0.99f ? SmoothStep(topEdgeStart, 0.92f, v) : 0f;
                        float botMask = bottomEdgeEnd > 0.01f ? SmoothStep(bottomEdgeEnd, 0.10f, v) : 0f;
                        float leftMask = sideEdgeWidth > 0.001f ? SmoothStep(sideEdgeWidth, 0.0f, u) : 0f;
                        float rightMask = sideEdgeWidth > 0.001f ? SmoothStep(1f - sideEdgeWidth, 1.0f, u) : 0f;

                        if (topMask > 0f)
                        {
                            float topWave = Mathf.Sin(u * frequencyX - _phase + phaseOffset)
                                          + Mathf.Sin(u * frequencyX * 2.15f + _phase * 1.35f + phaseOffset) * 0.42f;
                            vert.position.y += topWave * _currentAmpY * topMask;
                        }
                        if (botMask > 0f)
                        {
                            float botWave = Mathf.Sin(u * frequencyX * 1.12f + _phase * 0.92f + 1.9f + phaseOffset)
                                          + Mathf.Sin(u * frequencyX * 2.30f - _phase * 1.25f + phaseOffset) * 0.40f;
                            vert.position.y += botWave * _currentAmpY * botMask;
                        }
                        if (leftMask > 0f)
                        {
                            vert.position.x += Mathf.Sin(v * frequencyY - _phase * 1.1f + phaseOffset) * _currentAmpX * leftMask;
                        }
                        if (rightMask > 0f)
                        {
                            vert.position.x += Mathf.Sin(v * frequencyY + _phase * 1.05f + 2.2f + phaseOffset) * _currentAmpX * rightMask;
                        }
                    }
                    else
                    {
                        float w1 = Mathf.Sin(u * frequencyX - _phase + phaseOffset);
                        float w2 = Mathf.Sin(u * frequencyX * 1.85f + _phase * 0.72f + v * 2.1f + phaseOffset) * 0.35f;
                        vert.position.y += (w1 + w2) * _currentAmpY;
                        vert.position.x += Mathf.Cos(v * frequencyY - _phase * 0.85f + u * 2.4f + phaseOffset) * _currentAmpX;
                    }

                    vh.AddVert(vert);
                }
            }

            int stride = sx + 1;
            for (int iy = 0; iy < sy; iy++)
            {
                for (int ix = 0; ix < sx; ix++)
                {
                    int i0 = iy * stride + ix;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    vh.AddTriangle(i0, i2, i3);
                    vh.AddTriangle(i0, i3, i1);
                }
            }
        }
    }

    private static float SmoothStep(float edge0, float edge1, float x)
    {
        float denom = edge1 - edge0;
        if (Mathf.Abs(denom) < 0.0001f) return 0f;
        float t = Mathf.Clamp01((x - edge0) / denom);
        return t * t * (3f - 2f * t);
    }

    private static UIVertex BilerpVertex(UIVertex bl, UIVertex tl, UIVertex tr, UIVertex br, float u, float v)
    {
        UIVertex res = bl;
        Vector3 botPos = Vector3.LerpUnclamped(bl.position, br.position, u);
        Vector3 topPos = Vector3.LerpUnclamped(tl.position, tr.position, u);
        res.position = Vector3.LerpUnclamped(botPos, topPos, v);

        Vector4 botUv = Vector4.LerpUnclamped(bl.uv0, br.uv0, u);
        Vector4 topUv = Vector4.LerpUnclamped(tl.uv0, tr.uv0, u);
        res.uv0 = Vector4.LerpUnclamped(botUv, topUv, v);

        Color32 botCol = Color32.LerpUnclamped(bl.color, br.color, u);
        Color32 topCol = Color32.LerpUnclamped(tl.color, tr.color, u);
        res.color = Color32.LerpUnclamped(botCol, topCol, v);

        Vector3 botNrm = Vector3.LerpUnclamped(bl.normal, br.normal, u);
        Vector3 topNrm = Vector3.LerpUnclamped(tl.normal, tr.normal, u);
        res.normal = Vector3.LerpUnclamped(botNrm, topNrm, v);

        Vector4 botTan = Vector4.LerpUnclamped(bl.tangent, br.tangent, u);
        Vector4 topTan = Vector4.LerpUnclamped(tl.tangent, tr.tangent, u);
        res.tangent = Vector4.LerpUnclamped(botTan, topTan, v);

        return res;
    }
}
