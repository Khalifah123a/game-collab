using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(1.8f, 1.2f, -10);
    public float smoothSpeed = 5f;

    [Header("Zoom")]
    public bool enableZoom = true;
    public float orthoSize = 4.5f;
    public float minZoom = 3f;
    public float maxZoom = 12f;
    public float zoomSpeed = 2f;

    private Camera cam;
    private PlayerController player;
    private Vector3 followVelocity;
    private Vector3 _basePosition;
    private bool _basePosInitialized;
    private float lookAhead, lookVelocity;
    private float _verticalLookAhead, _verticalLookVel;
    private float _downHoldTimer;

    private bool _arenaLocked;
    private float _arenaMinX;
    private float _arenaMaxX;
    private float _arenaFocusY;
    private float _arenaOrthoSize = 6.2f;

    private bool _cinematicOverride;
    private Vector3 _cinematicTarget;
    private float _cinematicOrtho = 4.2f;

    public bool IsArenaLocked => _arenaLocked;

    public void SetCinematicFocus(Vector3 worldFocus, float targetOrthoSize)
    {
        _cinematicOverride = true;
        _cinematicTarget = new Vector3(worldFocus.x, worldFocus.y, offset.z);
        _cinematicOrtho = Mathf.Clamp(targetOrthoSize, minZoom * 0.9f, maxZoom);
    }

    public void ClearCinematicFocus()
    {
        _cinematicOverride = false;
    }

    public void SetArenaBounds(float minX, float maxX, float focusY, float orthoSize = 6.2f)
    {
        _arenaLocked = true;
        _arenaMinX = Mathf.Min(minX, maxX);
        _arenaMaxX = Mathf.Max(minX, maxX);
        _arenaFocusY = focusY;
        _arenaOrthoSize = Mathf.Clamp(orthoSize, minZoom, maxZoom);
    }

    public void ClearArenaBounds()
    {
        _arenaLocked = false;
    }

    private void Start()
    {
        cam = GetComponent<Camera>();
        if (cam) cam.orthographicSize = orthoSize;
        if (GetComponent<AudioListener>() == null && FindAnyObjectByType<AudioListener>() == null)
        {
            gameObject.AddComponent<AudioListener>();
        }
        if (!target) target = FindAnyObjectByType<PlayerController>()?.transform;
        if (target)
        {
            player = target.GetComponent<PlayerController>();
            lookAhead = offset.x * (player ? player.FacingDir : 1);
            _basePosition = target.position + new Vector3(lookAhead, offset.y, offset.z);
            _basePosInitialized = true;
            transform.position = _basePosition;
        }
    }

    private void LateUpdate()
    {
        bool hitstopping = JuiceManager.Instance != null && JuiceManager.Instance.IsHitstopping;
        if (Time.timeScale == 0 && !hitstopping) return;

        if (hitstopping)
        {
            // Keep crisp micro-vibration & zoom punch alive during hitstop freeze-frames without drifting base camera position
            if (_basePosInitialized)
            {
                Vector3 hitShake = JuiceManager.Instance.CurrentShakeOffset;
                transform.position = _basePosition + hitShake;
            }
            if (cam != null)
            {
                float activeOrtho = _cinematicOverride ? _cinematicOrtho : (_arenaLocked ? _arenaOrthoSize : orthoSize);
                float targetHitOrtho = activeOrtho + JuiceManager.Instance.CurrentZoomOffset;
                cam.orthographicSize = Mathf.Clamp(targetHitOrtho, minZoom * 0.85f, maxZoom * 1.5f);
            }
            return;
        }

        if (target == null)
        {
            player = FindAnyObjectByType<PlayerController>();
            if (player) target = player.transform;
            else return;
        }

        if (!player) player = target.GetComponent<PlayerController>();
        if (!_basePosInitialized)
        {
            _basePosition = transform.position;
            _basePosInitialized = true;
        }

        float desiredOrtho = _cinematicOverride ? _cinematicOrtho : (_arenaLocked ? _arenaOrthoSize : orthoSize);
        if (cam)
        {
            if (!_arenaLocked && !_cinematicOverride && enableZoom && Input.mouseScrollDelta.y != 0f)
            {
                orthoSize = Mathf.Clamp(orthoSize - Input.mouseScrollDelta.y * zoomSpeed, minZoom, maxZoom);
                desiredOrtho = orthoSize;
            }
            float standardAspect = 16f / 9f;
            if (cam.aspect > 0.1f && cam.aspect < standardAspect)
            {
                // Preserve horizontal field-of-view when tiled in split-screen or narrow window
                desiredOrtho *= (standardAspect / cam.aspect);
                desiredOrtho = Mathf.Clamp(desiredOrtho, minZoom, maxZoom * 1.5f);
            }
            float zoomPunch = JuiceManager.Instance != null ? JuiceManager.Instance.CurrentZoomOffset : 0f;
            float zoomLerp = _cinematicOverride ? 5.5f : smoothSpeed;
            float baseOrtho = Mathf.Lerp(cam.orthographicSize - zoomPunch, desiredOrtho, zoomLerp * Time.unscaledDeltaTime);
            cam.orthographicSize = Mathf.Clamp(baseOrtho + zoomPunch, minZoom * 0.85f, maxZoom * 1.5f);
        }

        Vector3 desiredPos;
        if (_cinematicOverride)
        {
            desiredPos = _cinematicTarget;
        }
        else if (_arenaLocked && cam != null)
        {
            float halfViewW = cam.orthographicSize * Mathf.Max(0.5f, cam.aspect);
            float arenaCenterX = (_arenaMinX + _arenaMaxX) * 0.5f;
            float targetX = Mathf.Lerp(target.position.x, arenaCenterX, 0.35f);
            float arenaSpan = (_arenaMaxX - _arenaMinX) * 0.5f;
            if (arenaSpan <= halfViewW + 0.5f)
            {
                targetX = arenaCenterX;
            }
            else
            {
                float clampMin = _arenaMinX + halfViewW - 1.5f;
                float clampMax = _arenaMaxX - halfViewW + 1.5f;
                if (clampMin <= clampMax) targetX = Mathf.Clamp(targetX, clampMin, clampMax);
                else targetX = arenaCenterX;
            }
            float targetY = Mathf.Lerp(target.position.y + offset.y * 0.6f, _arenaFocusY + 2.2f, 0.5f);
            desiredPos = new Vector3(targetX, targetY, offset.z);
        }
        else
        {
            lookAhead = Mathf.SmoothDamp(lookAhead, offset.x * (player ? player.FacingDir : 1), ref lookVelocity, 0.25f);

            // Vertical look-ahead: peek down smoothly when fast-falling or holding Down on a ledge
            float desiredVertLook = 0f;
            if (player != null)
            {
                var prb = player.GetComponent<Rigidbody2D>();
                bool fastFalling = !player.isGrounded && prb != null && prb.linearVelocity.y < -8.5f;
                bool holdingDownIdle = player.isGrounded && (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
                    && prb != null && Mathf.Abs(prb.linearVelocity.x) < 0.35f;
                if (holdingDownIdle) _downHoldTimer += Time.deltaTime;
                else _downHoldTimer = 0f;

                if (fastFalling) desiredVertLook = -0.95f;
                else if (_downHoldTimer >= 0.32f) desiredVertLook = -1.15f;
            }
            _verticalLookAhead = Mathf.SmoothDamp(_verticalLookAhead, desiredVertLook, ref _verticalLookVel, 0.22f);

            desiredPos = target.position + new Vector3(lookAhead, offset.y + _verticalLookAhead, offset.z);
        }

        float posSmooth = _cinematicOverride ? 0.18f : 0.12f;
        float posDt = _cinematicOverride ? Time.unscaledDeltaTime : Time.deltaTime;
        _basePosition = Vector3.SmoothDamp(_basePosition, desiredPos, ref followVelocity, posSmooth, Mathf.Infinity, posDt);
        Vector3 shake = JuiceManager.Instance != null ? JuiceManager.Instance.CurrentShakeOffset : Vector3.zero;
        transform.position = _basePosition + shake;
    }
}
