using UnityEngine;

[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public class Potion : MonoBehaviour
{
    [Header("Potion Settings")]
    [SerializeField] private float healAmount = 100f;
    [SerializeField] private float fallSpeed = 2f;
    [SerializeField] private float destroyYPosition = -10f;

    [Header("FX & SFX")]
    [SerializeField] private string healEffectKey = "HealEffect"; // EffectManager에서 등록한 키
    [SerializeField] private float effectDuration = 1.5f;
    [SerializeField] private AudioClip collectSfx;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.9f;

    // pooling callback
    public System.Action<Potion> OnPotionDestroyed;

    private Rigidbody2D rb;
    private Collider2D col;
    private AudioSource audioSource;
    private bool isCollected = false;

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
        audioSource = GetComponent<AudioSource>();

        // Rigidbody2D 기본 세팅
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        // 트리거 히트박스
        col.isTrigger = true;
    }

    private void OnEnable()
    {
        // 풀에서 나올 때 항상 초기화
        isCollected = false;
        if (col != null) col.enabled = true;
        SetVel(Vector2.down * fallSpeed);
    }

    private void Update()
    {
        // 화면 아래로 떨어지면 풀에 반환(비활성화)
        if (transform.position.y < destroyYPosition)
        {
            DestroyPotion();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isCollected) return;

        // 플레이어 탐색(자식 히트박스 대응)
        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
        if (playerHealth != null && !playerHealth.IsDead)
        {
            CollectPotion(playerHealth, other.ClosestPoint(transform.position));
        }
    }

    private void CollectPotion(PlayerHealth playerHealth, Vector2 contactPoint)
    {
        if (isCollected) return;
        isCollected = true;

        // 더블 트리거 방지
        if (col != null) col.enabled = false;

        // 회복
        playerHealth.Heal(healAmount);

        // 이펙트(EffectManager와 연동)
        if (!string.IsNullOrEmpty(healEffectKey))
        {
            // 플레이어 중심에서 재생(연출 선호에 따라 contactPoint로 바꿔도 됨)
            Vector3 fxPos = playerHealth.transform.position;
            if (EffectManager.Instance != null)
                EffectManager.Instance.PlayEffect(healEffectKey, playerHealth.transform, effectDuration);

            else
                Debug.LogWarning("[Potion] EffectManager.Instance not found. Heal effect skipped.");
        }

        // 사운드
        if (collectSfx != null)
        {
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f; // 2D
            audioSource.PlayOneShot(collectSfx, sfxVolume);
        }

        Debug.Log($"포션 획득! +{healAmount} HP  ({playerHealth.CurrentHp}/{playerHealth.MaxHp})");

        // 이펙트 짧은 연출 여유 후 반환
        Invoke(nameof(DestroyPotion), 0.1f);
    }

    private void DestroyPotion()
    {
        // 풀링 시스템에 알림(반환 훅)
        OnPotionDestroyed?.Invoke(this);

        // 오브젝트 비활성화(풀에 귀환)
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 스포너가 호출하는 초기화 루틴(풀 재활용 시 위치/콜백 갱신)
    /// </summary>
    public void Initialize(Vector3 spawnPosition, System.Action<Potion> onDestroyed)
    {
        transform.position = spawnPosition;
        OnPotionDestroyed = onDestroyed;
        isCollected = false;
        if (col != null) col.enabled = true;
        SetVel(Vector2.down * fallSpeed);
    }

    // 디버그용 기즈모
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, 0.5f);

        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, Vector3.down * 2f);
    }

#if UNITY_EDITOR
    [ContextMenu("TEST: Force Collect")]
    private void TestCollect()
    {
        var player = FindObjectOfType<PlayerHealth>();
        if (player != null)
        {
            CollectPotion(player, player.transform.position);
        }
        else
        {
            Debug.LogWarning("PlayerHealth를 찾을 수 없습니다!");
        }
    }
#endif
}
