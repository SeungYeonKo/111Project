using UnityEngine;
using System;

[DisallowMultipleComponent]
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("HP Settings")]
    [SerializeField] private float maxHp = 1000f;

    public float MaxHp => maxHp;
    public float CurrentHp { get; private set; }
    public bool IsDead => dead;

    public event Action<float, float> OnHpChanged; 
    public event Action OnDied;

    private bool dead;
    private PlayerController playerController;

    private void Awake()
    {
        if (maxHp < 1f) maxHp = 1f;
        CurrentHp = Mathf.Clamp(CurrentHp <= 0f ? maxHp : CurrentHp, 0f, maxHp);

        playerController = GetComponent<PlayerController>();

        RaiseHpChanged();
    }

    private void Start()
    {
        RaiseHpChanged(); 
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (maxHp < 1f) maxHp = 1f;
        CurrentHp = Mathf.Clamp(CurrentHp, 0f, maxHp);
    }
#endif

    // ===== IDamageable =====
    public void TakeDamage(float amount, Vector2 hitPoint, Vector2 hitDir)
    {
        if (dead) return;

        EffectManager.Instance?.PlayEffect("Hit_Spark", hitPoint, 0.6f);

        amount = Mathf.Max(0f, amount);
        CurrentHp = Mathf.Clamp(CurrentHp - amount, 0f, maxHp);
        RaiseHpChanged();

        if (playerController != null && !playerController.IsFrozen)
        {
            playerController.ApplyHitEffect();
            Debug.Log("플레이어 피격! 빨간색 효과 적용");
        }

        if (CurrentHp <= 0f)
            HandleDeath();
    }

    public void Heal(float amount)
    {
        if (dead) return;
        if (amount <= 0f) return;

        CurrentHp = Mathf.Clamp(CurrentHp + amount, 0f, maxHp);
        RaiseHpChanged();
    }

    public void SetHp(float value)
    {
        if (dead && value <= 0f) return;

        CurrentHp = Mathf.Clamp(value, 0f, maxHp);
        RaiseHpChanged();

        if (CurrentHp <= 0f && !dead)
            HandleDeath();
    }

    private void RaiseHpChanged() => OnHpChanged?.Invoke(CurrentHp, MaxHp);

    private void HandleDeath()
    {
        if (dead) return;
        dead = true;

        if (TryGetComponent<PlayerController>(out var ctrl))
            ctrl.Die(); 

        OnDied?.Invoke();
    }
}