using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Collectible_Snippet : MonoBehaviour
{
    [Header("Config")]
    public float ttlBonus = 15f;

    [Header("Visual")]
    public float pulseSpeed = 3f;
    public float pulseMin = 0.8f;
    public float pulseMax = 1.2f;
    public GameObject pickupEffect;

    private Collider2D _collider;
    private SpriteRenderer _sprite;
    private Vector3 _baseScale;
    private Vector3 _anchorPos;
    private bool _hasAnchor;
    private Transform _playerTf;
    private string Id => "snippet:" + gameObject.name + ":" + _anchorPos.ToString("F3");
    private bool _collected;
    private void Start()
    {
        if (!_hasAnchor) { _anchorPos = transform.position; _hasAnchor = true; }
        if (GameManager.Ensure().ledger.IsCollected(Id)) gameObject.SetActive(false);
    }

    private void Awake()
    {
        _collider = GetComponent<Collider2D>();
        _sprite = GetComponent<SpriteRenderer>();
        if (_sprite != null)
        {
            var s = Resources.Load<Sprite>("GeneratedArt/snippet");
            if (s != null) { _sprite.sprite = s; _sprite.color = Color.white; }
        }
        _baseScale = transform.localScale;
        _anchorPos = transform.position;
        _hasAnchor = true;
    }

    private void Update()
    {
        if (_collected) return;
        if (_playerTf == null && PlayerHealth.Instance != null)
            _playerTf = PlayerHealth.Instance.transform;
        if (_playerTf != null && Time.timeScale > 0f && (_playerTf.position - transform.position).sqrMagnitude <= 2.0f * 2.0f)
        {
            transform.position = Vector3.MoveTowards(transform.position, _playerTf.position, 10.5f * Time.deltaTime);
        }
        float scale = Mathf.Lerp(pulseMin, pulseMax, (Mathf.Sin(Time.time * pulseSpeed) + 1) / 2);
        transform.localScale = _baseScale * scale;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (_collected) return;
        _collected = true;
        GameManager.Ensure().ledger.Collect(Id, 0);

        _collider.enabled = false;
        if (_sprite) _sprite.enabled = false;

        var health = FindAnyObjectByType<PlayerHealth>();
        if (health) health.Heal(ttlBonus);
        AudioManager.PlayCollectChain();
        JuiceManager.SpawnImpactSparks(transform.position, new Color(0.28f, 1f, 0.65f, 1f), 0f);

        if (pickupEffect)
            Instantiate(pickupEffect, transform.position, Quaternion.identity);

        Destroy(gameObject, 0.1f);
    }
}
