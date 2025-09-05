using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[DisallowMultipleComponent]
public class PotionSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    [SerializeField] private GameObject potionPrefab;
    [SerializeField] private float minSpawnTime = 6f;
    [SerializeField] private float maxSpawnTime = 10f;

    [Header("Spawn Area (PlayerController 패턴 참고)")]
    [SerializeField] private float leftBoundX = -8f;
    [SerializeField] private float rightBoundX =-4f;
    [SerializeField] private float spawnY = 6f;

    [Header("Object Pooling")]
    [SerializeField] private int poolSize = 10;

    [Header("Game State (GameplayUI 패턴 참고)")]
    [SerializeField] private bool spawnOnStart = true;
    [SerializeField] private PlayerHealth playerHealth; // 자동 찾기 가능

    // 오브젝트 풀
    private Queue<Potion> potionPool = new Queue<Potion>();
    private List<Potion> activePotions = new List<Potion>();
    
    // 스폰 제어
    private Coroutine spawnCoroutine;
    private bool isSpawning = false;

    private void Awake()
    {
        // PlayerHealth 자동 찾기 (GameplayUI 패턴과 동일)
        if (playerHealth == null)
            playerHealth = FindObjectOfType<PlayerHealth>();

        InitializePool();
    }

    private void Start()
    {
        if (spawnOnStart)
            StartSpawning();
    }

    private void OnEnable()
    {
        // PlayerHealth 이벤트 구독 (GameplayUI 패턴과 동일)
        if (playerHealth != null)
        {
            playerHealth.OnDied += StopSpawning;
        }
    }

    private void OnDisable()
    {
        // 이벤트 구독 해제 (GameplayUI 패턴과 동일)
        if (playerHealth != null)
        {
            playerHealth.OnDied -= StopSpawning;
        }
    }

    private void InitializePool()
    {
        if (potionPrefab == null)
        {
            Debug.LogError("PotionSpawner: potionPrefab이 할당되지 않았습니다!");
            return;
        }

        // 풀 초기화
        potionPool.Clear();
        
        for (int i = 0; i < poolSize; i++)
        {
            GameObject obj = Instantiate(potionPrefab, transform);
            obj.SetActive(false);
            
            Potion potion = obj.GetComponent<Potion>();
            if (potion != null)
            {
                potionPool.Enqueue(potion);
            }
            else
            {
                Debug.LogError($"PotionSpawner: {potionPrefab.name}에 Potion 컴포넌트가 없습니다!");
                Destroy(obj);
            }
        }

        Debug.Log($"PotionSpawner: {potionPool.Count}개의 포션 풀 생성 완료");
    }

    public void StartSpawning()
    {
        if (isSpawning) return;
        
        // 플레이어가 죽어있으면 스폰하지 않음
        if (playerHealth != null && playerHealth.IsDead)
        {
            Debug.Log("PotionSpawner: 플레이어가 죽어있어 스폰을 시작하지 않습니다.");
            return;
        }
        
        isSpawning = true;
        spawnCoroutine = StartCoroutine(SpawnRoutine());
        Debug.Log("PotionSpawner: 포션 스폰 시작");
    }

    public void StopSpawning()
    {
        if (!isSpawning) return;
        
        isSpawning = false;
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }
        Debug.Log("PotionSpawner: 포션 스폰 중지");
    }

    public void PauseSpawning(bool pause)
    {
        if (pause)
            StopSpawning();
        else
            StartSpawning();
    }

    private IEnumerator SpawnRoutine()
    {
        while (isSpawning)
        {
            // 랜덤 대기 시간 (요구사항: 6~10초)
            float waitTime = Random.Range(minSpawnTime, maxSpawnTime);
            yield return new WaitForSeconds(waitTime);

            // 플레이어 상태 체크 (PlayerHealth.IsDead 사용)
            if (playerHealth != null && playerHealth.IsDead)
            {
                StopSpawning();
                break;
            }

            SpawnPotion();
        }
    }

    private void SpawnPotion()
    {
        // 풀에서 비활성화된 포션 가져오기
        Potion potion = GetPooledPotion();
        if (potion == null)
        {
            Debug.LogWarning("PotionSpawner: 사용 가능한 포션이 없습니다!");
            return;
        }

        // 랜덤 X 위치에서 스폰 (PlayerController의 leftWorldX, rightWorldX 참고)
        float randomX = Random.Range(leftBoundX, rightBoundX);
        Vector3 spawnPosition = new Vector3(randomX, spawnY, 0f);

        // 포션 초기화 및 활성화
        potion.Initialize(spawnPosition, OnPotionDestroyed);
        potion.gameObject.SetActive(true);
        
        activePotions.Add(potion);

        Debug.Log($"포션 스폰: {spawnPosition} (활성 포션 수: {activePotions.Count})");
    }

    private Potion GetPooledPotion()
    {
        // 풀에서 사용 가능한 포션 반환
        if (potionPool.Count > 0)
        {
            return potionPool.Dequeue();
        }

        // 풀이 비어있으면 활성 포션 중에서 가장 오래된 것을 재사용
        if (activePotions.Count > 0)
        {
            Potion oldestPotion = activePotions[0];
            OnPotionDestroyed(oldestPotion);
            return oldestPotion;
        }

        return null;
    }

    private void OnPotionDestroyed(Potion potion)
    {
        // 활성 리스트에서 제거하고 풀로 반환
        activePotions.Remove(potion);
        potionPool.Enqueue(potion);
    }

    // 모든 활성 포션 제거 (게임 리셋 등에 사용)
    public void ClearAllPotions()
    {
        // 활성 포션들을 모두 비활성화하고 풀로 반환
        for (int i = activePotions.Count - 1; i >= 0; i--)
        {
            Potion potion = activePotions[i];
            if (potion != null)
            {
                potion.gameObject.SetActive(false);
                OnPotionDestroyed(potion);
            }
        }
        activePotions.Clear();
        Debug.Log("PotionSpawner: 모든 활성 포션 제거 완료");
    }

    // 디버그용 기즈모 (PlayerController 패턴 참고)
    private void OnDrawGizmosSelected()
    {
        // 스폰 영역 표시
        Gizmos.color = Color.green;
        Vector3 leftPoint = new Vector3(leftBoundX, spawnY, 0f);
        Vector3 rightPoint = new Vector3(rightBoundX, spawnY, 0f);
        
        // 경계선 표시
        Vector3 y0 = Vector3.up * 0.5f;
        Vector3 y1 = Vector3.down * 0.5f;
        Gizmos.DrawLine(leftPoint + y0, leftPoint + y1);
        Gizmos.DrawLine(rightPoint + y0, rightPoint + y1);
        Gizmos.DrawLine(leftPoint, rightPoint);

        // 스폰 중심점 표시
        Gizmos.color = Color.yellow;
        Vector3 center = new Vector3((leftBoundX + rightBoundX) * 0.5f, spawnY, 0f);
        Gizmos.DrawWireSphere(center, 0.3f);
    }

#if UNITY_EDITOR
    [ContextMenu("TEST: Spawn Potion")]
    private void TestSpawnPotion()
    {
        if (Application.isPlaying)
        {
            SpawnPotion();
        }
        else
        {
            Debug.Log("테스트는 Play 모드에서만 가능합니다.");
        }
    }

    [ContextMenu("TEST: Clear All Potions")]
    private void TestClearPotions()
    {
        if (Application.isPlaying)
        {
            ClearAllPotions();
        }
    }

    [ContextMenu("TEST: Start Spawning")]
    private void TestStartSpawning()
    {
        if (Application.isPlaying)
        {
            StartSpawning();
        }
    }

    [ContextMenu("TEST: Stop Spawning")]
    private void TestStopSpawning()
    {
        if (Application.isPlaying)
        {
            StopSpawning();
        }
    }
#endif
}