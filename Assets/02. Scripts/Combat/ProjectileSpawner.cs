// Assets/02.Scripts/Projectile/ProjectileSpawner.cs
using System.Collections.Generic;
using UnityEngine;

public class ProjectileSpawner : MonoBehaviour
{
    [Header("Player Arrow Prefab")]
    [SerializeField] private Projectile playerArrowPrefab;   // PlayerCombat 전용

    [Header("Enemy Arrow Prefabs")]
    [SerializeField] private Projectile enemyLaserPrefab;    // 선택: Enemy에서 직접 넘기지 않고 여기서도 참조 가능
    [SerializeField] private Projectile enemyIcePrefab;
    [SerializeField] private Projectile enemyMultiPrefab;

    [Header("Pooling")]
    [SerializeField] private bool usePooling = true;
    [SerializeField, Min(0)] private int prewarmPlayer = 8;
    [SerializeField, Min(0)] private int prewarmLaser = 6;
    [SerializeField, Min(0)] private int prewarmIce = 6;
    [SerializeField, Min(0)] private int prewarmMulti = 8;
    [SerializeField] private Transform poolRoot; // 비우면 자동 생성

    // prefab별 풀
    private readonly Dictionary<Projectile, Queue<Projectile>> pools = new();
    // 인스턴스 → 원본 prefab 역추적
    private readonly Dictionary<Projectile, Projectile> instanceToPrefab = new();

    private void Awake()
    {
        if (!poolRoot)
        {
            var go = new GameObject("[ProjectilePools]");
            go.transform.SetParent(transform, false);
            poolRoot = go.transform;
        }

        if (!usePooling) return;

        // 필요한 프리팹만 예열
        Prewarm(playerArrowPrefab, prewarmPlayer);
        Prewarm(enemyLaserPrefab, prewarmLaser);
        Prewarm(enemyIcePrefab, prewarmIce);
        Prewarm(enemyMultiPrefab, prewarmMulti);
    }

    private void Prewarm(Projectile prefab, int count)
    {
        if (!prefab || count <= 0) return;
        var q = GetPool(prefab);
        for (int i = 0; i < count; i++)
        {
            var p = Instantiate(prefab, poolRoot);
            p.gameObject.SetActive(false);
            instanceToPrefab[p] = prefab;
            q.Enqueue(p);
        }
    }

    private Queue<Projectile> GetPool(Projectile prefab)
    {
        if (!pools.TryGetValue(prefab, out var q))
        {
            q = new Queue<Projectile>(Mathf.Max(4, prewarmPlayer));
            pools[prefab] = q;
        }
        return q;
    }

    private Projectile Get(Projectile prefab)
    {
        if (!prefab)
        {
            Debug.LogError("[ProjectileSpawner] 요청한 prefab이 없습니다.");
            return null;
        }

        if (!usePooling)
        {
            var fresh = Instantiate(prefab);
            instanceToPrefab[fresh] = prefab;
            return fresh;
        }

        var q = GetPool(prefab);
        Projectile p = q.Count > 0 ? q.Dequeue() : Instantiate(prefab);
        instanceToPrefab[p] = prefab;

        p.transform.SetParent(null, false);
        p.gameObject.SetActive(true);
        p.ResetState(); // 안전
        return p;
    }

    public void Release(Projectile p)
    {
        if (!p) return;

        p.ResetState();
        p.gameObject.SetActive(false);
        p.transform.SetParent(poolRoot, false);

        if (!usePooling)
        {
            Destroy(p.gameObject);
            return;
        }

        if (!instanceToPrefab.TryGetValue(p, out var prefab) || !prefab)
        {
            Destroy(p.gameObject);
            return;
        }

        GetPool(prefab).Enqueue(p);
    }

    // PlayerCombat
    public Projectile SpawnArrow(
        Vector2 pos, Vector2 dir,
        float speed, float damage,
        bool piercing, bool explosive,
        Transform ignoreRoot,
        bool freezeOnHit = false, float freezeDuration = 0f)
    {
        if (!playerArrowPrefab)
        {
            Debug.LogError("[ProjectileSpawner] playerArrowPrefab이 비어있습니다.");
            return null;
        }

        var p = Get(playerArrowPrefab);
        p.Init(pos, dir, speed, damage,
               piercing, explosive, this,
               ignoreRoot, freezeOnHit, freezeDuration);
        return p;
    }

    // EnemyCombat
    public Projectile SpawnArrowWithPrefab(
        Projectile prefab,
        Vector2 pos, Vector2 dir,
        float speed, float damage,
        bool piercing, bool explosive,
        Transform ignoreRoot,
        bool freezeOnHit = false, float freezeDuration = 0f)
    {
        var p = Get(prefab);
        if (!p) return null;

        p.Init(pos, dir, speed, damage,
               piercing, explosive, this,
               ignoreRoot, freezeOnHit, freezeDuration);
        return p;
    }

    public void SpawnMultiWithPrefab(
        Projectile prefab,
        Vector2 pos, Vector2 baseDir,
        float speed, float damage,
        int count, float spreadDeg,
        bool piercing,
        Transform ignoreRoot,
        bool freezeOnHit, float freezeDuration)
    {
        if (!prefab)
        {
            Debug.LogError("[ProjectileSpawner] prefab이 비었습니다. (SpawnMultiWithPrefab)");
            return;
        }

        count = Mathf.Max(1, count);
        for (int i = 0; i < count; i++)
        {
            float t = (count == 1) ? 0.5f : (i / (count - 1f));
            float z = Mathf.Lerp(-spreadDeg, spreadDeg, t);
            Vector2 dir = (Quaternion.Euler(0, 0, z) * baseDir).normalized;

            var p = Get(prefab);
            if (!p) continue;

            p.Init(pos, dir, speed, damage,
                   piercing, false, this,
                   ignoreRoot, freezeOnHit, freezeDuration);
        }
    }
}