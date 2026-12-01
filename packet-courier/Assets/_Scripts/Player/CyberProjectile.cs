using UnityEngine;

/// <summary>
/// High-speed photon data projectile fired by courier Cyber Blaster.
/// Damages enemies (patrol, flying, boss) upon impact.
/// </summary>
[RequireComponent(typeof(CircleCollider2D), typeof(Rigidbody2D))]
public class CyberProjectile : MonoBehaviour
{
    public float speed = 24f;
    public int damage = 2;
    public float lifetime = 2.0f;
    public float facing = 1f;

    private Rigidbody2D _rb;
    private SpriteRenderer _renderer;
    private TrailRenderer _trail;
    private float _spawnTime;
    private static Material _cachedTrailMat;

    private static Material GetTrailMaterial()
    {
        if (_cachedTrailMat != null) return _cachedTrailMat;
        var sh = Shader.Find("Sprites/Default");
        if (sh != null) _cachedTrailMat = new Material(sh) { name = "CyberProjectileTrailMat" };
        return _cachedTrailMat;
    }

    public static CyberProjectile Spawn(Vector2 position, float direction, int hitDamage)
    {
        var go = new GameObject("CyberProjectile", typeof(CircleCollider2D), typeof(Rigidbody2D), typeof(SpriteRenderer), typeof(CyberProjectile));
        go.transform.position = position;
        var p = go.GetComponent<CyberProjectile>();
        p.facing = Mathf.Sign(direction);
        p.damage = hitDamage;
        return p;
    }

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _rb.gravityScale = 0f;
        _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var col = GetComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.25f;

        _renderer = GetComponent<SpriteRenderer>();
        _renderer.sprite = Resources.Load<Sprite>("GeneratedArt/projectile_databased");
        _renderer.sortingOrder = 35;

        // Crisp neon photon energy trail
        _trail = gameObject.AddComponent<TrailRenderer>();
        _trail.time = 0.085f;
        _trail.startWidth = 0.24f;
        _trail.endWidth = 0.02f;
        _trail.numCapVertices = 2;
        _trail.sortingOrder = 34;
        var mat = GetTrailMaterial();
        if (mat != null) _trail.sharedMaterial = mat;
        _trail.startColor = new Color(0.25f, 1f, 0.92f, 0.92f);
        _trail.endColor = new Color(0.9f, 0.25f, 1f, 0f);

        _spawnTime = Time.time;
    }

    private void Start()
    {
        _rb.linearVelocity = new Vector2(facing * speed, 0f);
        transform.localScale = new Vector3(facing, 1f, 1f);
        JuiceManager.SpawnHitSlashCross(transform.position, 0f, new Color(0.35f, 1f, 0.95f, 0.95f), 0.65f);
    }

    private void Update()
    {
        if (Time.time - _spawnTime >= lifetime)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null) return;
        if (other.GetComponentInParent<PlayerController>() != null) return; // Don't hit self
        if (other.isTrigger && other.GetComponentInParent(typeof(IEnemyDamageable)) == null) return; // Skip safe triggers

        var enemy = other.GetComponentInParent(typeof(IEnemyDamageable)) as IEnemyDamageable;
        if (enemy != null && !enemy.IsDead)
        {
            bool wasDead = enemy.IsDead;
            enemy.TakeHit(damage);
            bool killed = !wasDead && enemy.IsDead;
            JuiceManager.Hitstop(killed ? 0.055f : 0.032f);
            JuiceManager.Shake(killed ? 0.22f : 0.13f);
            JuiceManager.SpawnImpactSparks(transform.position, new Color(0.25f, 1f, 0.9f, 1f), facing);
            JuiceManager.SpawnHitRing(transform.position, new Color(0.25f, 1f, 0.92f, 0.9f), 0.22f, killed ? 1.85f : 1.25f, 0.16f);
            JuiceManager.SpawnHitSlashCross(transform.position, 22f, new Color(0.5f, 1f, 0.95f, 1f), 0.85f);
            JuiceManager.SpawnDamageNumber(transform.position, $"-{damage}", new Color(0.35f, 1f, 0.92f, 1f), killed ? 1.15f : 0.95f);
            if (killed) JuiceManager.SpawnDirectionalDebris(transform.position, facing, new Color(0.25f, 0.95f, 1f, 1f), 6);
            AudioManager.PlayHitImpactCombo(1, killed);
            SpawnHitSparks(transform.position);
            Destroy(gameObject);
            return;
        }

        // Hit solid terrain / ground — ricochet sparks bounce back
        if (!other.isTrigger)
        {
            JuiceManager.SpawnImpactSparks(transform.position, new Color(0.35f, 0.95f, 1f, 0.9f), -facing);
            JuiceManager.SpawnHitRing(transform.position, new Color(0.3f, 0.95f, 1f, 0.65f), 0.14f, 0.75f, 0.12f);
            SpawnHitSparks(transform.position);
            Destroy(gameObject);
        }
    }

    private static void SpawnHitSparks(Vector2 pos)
    {
        var fxGo = new GameObject("BlasterHitSparks");
        fxGo.transform.position = pos;
        var lr = fxGo.AddComponent<LineRenderer>();
        lr.positionCount = 4;
        lr.startWidth = 0.12f;
        lr.endWidth = 0.02f;
        var mat = GetTrailMaterial();
        if (mat != null) lr.sharedMaterial = mat;
        lr.startColor = new Color(0.2f, 1f, 0.9f, 1f);
        lr.endColor = new Color(1f, 0.3f, 0.9f, 0f);
        lr.sortingOrder = 40;
        lr.SetPosition(0, pos);
        lr.SetPosition(1, pos + new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.1f, 0.4f)));
        lr.SetPosition(2, pos + new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(-0.3f, 0.3f)));
        lr.SetPosition(3, pos);
        Destroy(fxGo, 0.18f);
    }
}
