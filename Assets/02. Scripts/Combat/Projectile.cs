using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Projectile : MonoBehaviour
{
    [Header("Ballistic")]
    [SerializeField] private float defaultSpeed = 14f;
    [SerializeField] private float gravityScale = 1.4f;
    [SerializeField] private float defaultLifeTime = 6f;

    [Header("Aiming")]
    [SerializeField] private bool useAimClamp = true;
    [SerializeField, Range(0f, 89f)] private float minUpDeg = 10f;
    [SerializeField, Range(10f, 89f)] private float maxAimDeg = 85f;

    [Header("Gameplay Flags")]
    [SerializeField] private bool defaultPiercing = false;
    [SerializeField] private bool defaultExplosive = false;
    [SerializeField] private float explosionRadius = 2.2f;
    [SerializeField] private bool defaultFreezeOnHit = false;
    [SerializeField] private float defaultFreezeDuration = 1.5f;

    [Header("Masks")]
    [SerializeField] private LayerMask enemyMask;
    [SerializeField] private LayerMask groundMask;

    private Rigidbody2D rb;
    private Collider2D col;

    private float lifeRemain;
    private float damage;
    private bool piercing;
    private bool explosive;
    private bool freezeOnHit;
    private float freezeDuration;

    private ProjectileSpawner owner;
    private Transform ignoreRoot;

#if UNITY_6000_0_OR_NEWER
    private Vector2 GetVel() => rb.linearVelocity;
    private void SetVel(Vector2 v) => rb.linearVelocity = v;
#else
    private Vector2 GetVel() => rb.velocity;
    private void SetVel(Vector2 v) => rb.velocity = v;
#endif

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = gravityScale;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.freezeRotation = true;

        col.isTrigger = true;
    }

    public void Init(
        Vector2 pos, Vector2 dir, float speed, float damage,
        bool piercing, bool explosive, ProjectileSpawner owner,
        Transform ignoreRoot = null,
        bool freezeOnHit = false, float freezeDuration = 0f)
    {
        transform.position = pos;

        Vector2 ndir = (dir.sqrMagnitude < 0.0001f) ? Vector2.right : dir.normalized;

        if (useAimClamp)
        {
            float rawDeg = Mathf.Atan2(ndir.y, ndir.x) * Mathf.Rad2Deg;
            float absHorizDeg = Mathf.Abs(rawDeg);
            float clampedUp = Mathf.Clamp(Mathf.Max(absHorizDeg, minUpDeg), 0f, maxAimDeg);
            float finalDeg = (ndir.x >= 0f) ? clampedUp : 180f - clampedUp;
            float rad = finalDeg * Mathf.Deg2Rad;
            ndir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            transform.rotation = Quaternion.Euler(0, 0, finalDeg);
        }
        else
        {
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(ndir.y, ndir.x) * Mathf.Rad2Deg);
        }

        SetVel(ndir * (speed > 0 ? speed : defaultSpeed));
        rb.gravityScale = gravityScale;

        this.damage = damage > 0 ? damage : 1f;
        this.piercing = piercing || defaultPiercing;
        this.explosive = explosive || defaultExplosive;
        this.freezeOnHit = freezeOnHit || defaultFreezeOnHit;
        this.freezeDuration = freezeOnHit
                                ? (freezeDuration > 0f ? freezeDuration : defaultFreezeDuration)
                                : 0f;

        this.owner = owner;
        this.ignoreRoot = ignoreRoot;

        lifeRemain = defaultLifeTime;
    }

    public void ResetState()
    {
        SetVel(Vector2.zero);
        owner = null;
        ignoreRoot = null;
        freezeOnHit = false;
        freezeDuration = 0f;
    }

    private void Update()
    {
        lifeRemain -= Time.deltaTime;
        if (lifeRemain <= 0f)
        {
            owner?.Release(this);
            return;
        }

        Vector2 v = GetVel();
        if (v.sqrMagnitude > 0.01f)
        {
            float z = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, z);
        }

        float rayLen = Mathf.Max(0.1f, v.magnitude * Time.deltaTime * 1.2f);
        Vector2 from = transform.position;
        Vector2 fdir = v.sqrMagnitude > 0.0001f ? v.normalized : Vector2.down;

        var hit = Physics2D.Raycast(from, fdir, rayLen, groundMask);
        if (hit.collider != null)
        {
            if (explosive) Explode(hit.point);
            else owner?.Release(this);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (ignoreRoot && other.transform.IsChildOf(ignoreRoot)) return;
        if (((1 << other.gameObject.layer) & enemyMask) == 0) return;

        var damageable = other.GetComponentInParent<IDamageable>();
        if (damageable != null)
        {
            Vector2 v = GetVel();
            Vector2 hitDir = v.sqrMagnitude > 0.001f ? v.normalized : Vector2.right;
            Vector2 hitPoint = other.ClosestPoint(transform.position);
            damageable.TakeDamage(damage, hitPoint, hitDir);
        }

        if (freezeOnHit)
        {
            var freezable = other.GetComponentInParent<IFreezable>();
            if (freezable != null)
                freezable.ApplyFreeze(Mathf.Max(0f, freezeDuration));
        }

        if (explosive)
        {
            Explode(transform.position);
            return;
        }

        if (!piercing) owner?.Release(this);
    }

    private void Explode(Vector2 center)
    {
        var hits = Physics2D.OverlapCircleAll(center, explosionRadius, enemyMask);
        foreach (var h in hits)
        {
            if (ignoreRoot && h.transform.IsChildOf(ignoreRoot)) continue;

            var damageable = h.GetComponentInParent<IDamageable>();
            if (damageable != null)
                damageable.TakeDamage(damage * 2f, center, Vector2.zero);

            if (freezeOnHit)
            {
                var freezable = h.GetComponentInParent<IFreezable>();
                if (freezable != null)
                    freezable.ApplyFreeze(Mathf.Max(0f, freezeDuration));
            }
        }
        owner?.Release(this);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (defaultExplosive)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, explosionRadius);
        }
    }
#endif
}