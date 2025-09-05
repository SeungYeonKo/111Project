using UnityEngine;

public class EnemyCombat : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Transform attackPoint;
    [SerializeField] private Transform target;              
    [SerializeField] private ProjectileSpawner spawner;     

    [Header("Enemy Projectile Prefabs")]
    [SerializeField] private Projectile laserPrefab;       
    [SerializeField] private Projectile icePrefab;       
    [SerializeField] private Projectile multiPrefab;   

    [Header("Common")]
    [SerializeField] private float detectRange = 12f;       
    [SerializeField] private float aimLeadFactor = 0f;      
    [SerializeField] private float baseProjectileSpeed = 12f;

    [Header("Attack Weights")]
    [SerializeField, Range(0.1f, 10f)] private float laserWeight = 1f;   
    [SerializeField, Range(0.1f, 10f)] private float iceWeight = 1f;      
    [SerializeField, Range(0.1f, 10f)] private float multiWeight = 0.3f;  

    [Header("Laser Arrow (직선)")]
    [SerializeField] private float cdLaser = 3f;
    [SerializeField] private float laserDamage = 8f;
    [SerializeField] private float laserSpeed = 20f;        
    [SerializeField] private bool laserPiercing = false;

    [Header("Ice Arrow (빙결)")]
    [SerializeField] private float cdIce = 4f;
    [SerializeField] private float iceDamage = 5f;
    [SerializeField] private float iceFreezeDuration = 3f;

    [Header("Multi Arrow (다중)")]
    [SerializeField] private float cdMulti = 4f;
    [SerializeField] private float multiDamage = 6f;
    [SerializeField] private int multiCount = 5;
    [SerializeField] private float multiSpreadDeg = 12f;

    [Header("Fire Direction")]
    [SerializeField] private bool forceShootLeft = true;    // 항상 왼쪽으로

    // 쿨다운 타이머
    private float tLaser, tIce, tMulti;

    private void Awake()
    {
        if (!attackPoint) attackPoint = transform;
    }

    private void Update()
    {
        Tick(ref tLaser);
        Tick(ref tIce);
        Tick(ref tMulti);

        if (!target || !spawner) return;

        Vector2 toTarget = (Vector2)(target.position - attackPoint.position);
        if (toTarget.sqrMagnitude > detectRange * detectRange) return;

        bool rLaser = Ready(tLaser), rIce = Ready(tIce), rMulti = Ready(tMulti);
        if (!(rLaser || rIce || rMulti)) return;

        int choice = PickWeighted(rLaser, rIce, rMulti);
        switch (choice)
        {
            case 0: FireLaser(); tLaser = cdLaser; break;
            case 1: FireIce(); tIce = cdIce; break;
            case 2: FireMulti(); tMulti = cdMulti; break;
        }
    }

    private void Tick(ref float t)
    {
        if (t > 0f) t -= Time.deltaTime;
        if (t < 0f) t = 0f;
    }

    private bool Ready(float t) => t <= 0f;

    private int PickWeighted(bool laserReady, bool iceReady, bool multiReady)
    {
        float totalWeight = 0f;
        if (laserReady) totalWeight += laserWeight;
        if (iceReady) totalWeight += iceWeight;
        if (multiReady) totalWeight += multiWeight;

        if (totalWeight <= 0f) return 0; 

        float randomValue = Random.Range(0f, totalWeight);
        float currentWeight = 0f;

        if (laserReady)
        {
            currentWeight += laserWeight;
            if (randomValue <= currentWeight) return 0; // Laser
        }

        if (iceReady)
        {
            currentWeight += iceWeight;
            if (randomValue <= currentWeight) return 1; // Ice
        }

        return 2; 
    }

    private Vector2 GetAimDir(float speed)
    {
        Vector2 dir = (Vector2)(target.position - attackPoint.position);

        if (aimLeadFactor > 0f && target.TryGetComponent<Rigidbody2D>(out var trb))
        {
#if UNITY_6000_0_OR_NEWER
            Vector2 tv = trb.linearVelocity;
#else
            Vector2 tv = trb.velocity;
#endif
            float t = dir.magnitude / Mathf.Max(2f, speed);
            dir += tv * (t * aimLeadFactor);
        }

        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
        return dir.normalized;
    }

    private Vector2 EnforceHorizontal(Vector2 dir, int desiredSign)
    {
        if (dir.sqrMagnitude < 0.0001f) return new Vector2(desiredSign, 0f);
        if (Mathf.Sign(dir.x) != desiredSign) dir.x = -dir.x;
        return dir.normalized;
    }

    // ===== 발사=====
    private void FireLaser()
    {
        if (!spawner || !laserPrefab) return;

        Vector2 dir = forceShootLeft ? Vector2.left : Vector2.right;
        Vector2 pos = (Vector2)attackPoint.position + dir * 0.25f;

        spawner.SpawnArrowWithPrefab(
            laserPrefab,
            pos, dir,
            laserSpeed, laserDamage,
            piercing: laserPiercing,
            explosive: false,
            ignoreRoot: transform.root,
            freezeOnHit: false,
            freezeDuration: 0f
        );
    }

    private void FireIce()
    {
        if (!icePrefab) return;

        Vector2 dir = GetAimDir(baseProjectileSpeed);
        if (forceShootLeft) dir = EnforceHorizontal(dir, -1);

        Vector2 pos = (Vector2)attackPoint.position + dir * 0.25f;

        spawner.SpawnArrowWithPrefab(
            icePrefab,
            pos, dir,
            baseProjectileSpeed, iceDamage,
            piercing: false,
            explosive: false,
            ignoreRoot: transform.root,
            freezeOnHit: true,
            freezeDuration: iceFreezeDuration
        );
    }

    private void FireMulti()
    {
        if (!multiPrefab) return;

        Vector2 baseDir = GetAimDir(baseProjectileSpeed);
        if (forceShootLeft) baseDir = EnforceHorizontal(baseDir, -1);

        Vector2 pos = (Vector2)attackPoint.position;

        spawner.SpawnMultiWithPrefab(
            multiPrefab,
            pos, baseDir,
            baseProjectileSpeed, multiDamage,
            count: Mathf.Max(3, multiCount),
            spreadDeg: multiSpreadDeg,
            piercing: false,
            ignoreRoot: transform.root,
            freezeOnHit: false,
            freezeDuration: 0f
        );
    }
}