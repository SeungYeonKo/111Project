using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[DisallowMultipleComponent]
public class EffectManager : MonoBehaviour
{
    [System.Serializable]
    public class EffectPool
    {
        public string key;
        public GameObject prefab;
        public int initialSize = 5;

        [HideInInspector] public Queue<GameObject> pool;
    }

    [Header("Effect Pools")]
    [SerializeField] private List<EffectPool> effectPools;

    private static EffectManager instance;
    public static EffectManager Instance
    {
        get
        {
            if (instance == null)
                instance = FindObjectOfType<EffectManager>();
            return instance;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        InitializePools();
    }

    private void InitializePools()
    {
        foreach (var ep in effectPools)
        {
            ep.pool = new Queue<GameObject>();
            for (int i = 0; i < Mathf.Max(1, ep.initialSize); i++)
            {
                var obj = Instantiate(ep.prefab, transform);
                obj.SetActive(false);
                ep.pool.Enqueue(obj);
            }
        }
    }

    private EffectPool GetPool(string key)
    {
        var pool = effectPools.Find(ep => ep.key == key);
        if (pool == null)
        {
            Debug.LogWarning($"[EffectManager] Effect key '{key}' not found.");
        }
        return pool;
    }

    private GameObject GetFromPool(EffectPool pool)
    {
        if (pool.pool.Count > 0)
            return pool.pool.Dequeue();

        var obj = Instantiate(pool.prefab, transform);
        obj.SetActive(false);
        return obj;
    }

    private IEnumerator DeactivateAfter(GameObject obj, EffectPool pool, float time)
    {
        yield return new WaitForSeconds(time);

        obj.SetActive(false);
        obj.transform.SetParent(transform, false);
        pool.pool.Enqueue(obj);
    }


    public void PlayEffect(string key, Vector3 position, float duration = 1.5f)
    {
        var pool = GetPool(key);
        if (pool == null) return;

        var effectObj = GetFromPool(pool);
        effectObj.transform.SetParent(transform, false);
        effectObj.transform.position = position;
        effectObj.SetActive(true);

        StartCoroutine(DeactivateAfter(effectObj, pool, duration));
    }


    public void PlayEffect(string key, Transform parent, float duration = 1.5f)
    {
        var pool = GetPool(key);
        if (pool == null) return;

        var effectObj = GetFromPool(pool);
        effectObj.transform.SetParent(parent, false); 
        effectObj.transform.localPosition = Vector3.zero;
        effectObj.SetActive(true);

        StartCoroutine(DeactivateAfter(effectObj, pool, duration));
    }

    public void PlayEffect(string key, Transform parent, Vector3 localOffset, float duration = 1.5f)
    {
        var pool = GetPool(key);
        if (pool == null) return;

        var effectObj = GetFromPool(pool);
        effectObj.transform.SetParent(parent, false);
        effectObj.transform.localPosition = localOffset;
        effectObj.SetActive(true);

        StartCoroutine(DeactivateAfter(effectObj, pool, duration));
    }
}