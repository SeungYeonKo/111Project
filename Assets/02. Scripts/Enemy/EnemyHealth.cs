using UnityEngine;
using System;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("HP Settings")]
    [SerializeField] private float maxHp = 1000;

    public float MaxHp => maxHp;
    public float CurrentHp { get; private set; }

    public event Action<float, float> OnHpChanged;
    public event Action OnDied;

    private bool dead;

    private void Awake()
    {
        CurrentHp = maxHp;
        RaiseHpChanged();
    }

    // ===== IDamageable 구현 =====
    public void TakeDamage(float amount, Vector2 hitPoint, Vector2 hitDir)
    {
        if (dead) return;

        // 이펙트 실행 (새로 지정한 key 사용)
        EffectManager.Instance?.PlayEffect("Enemy_Hit", hitPoint, 0.7f);

        amount = Mathf.Max(0f, amount);
        CurrentHp = Mathf.Clamp(CurrentHp - amount, 0f, maxHp);
        RaiseHpChanged();

        if (TryGetComponent<EnemyController>(out var ctrl))
            ctrl.OnDamaged();

        if (CurrentHp <= 0f)
        {
            HandleDeath();
        }
    }

    private void RaiseHpChanged() => OnHpChanged?.Invoke(CurrentHp, maxHp);

    private void HandleDeath()
    {
        if (dead) return;
        dead = true;

        if (TryGetComponent<EnemyController>(out var ctrl))
            ctrl.Die();

        OnDied?.Invoke();
    }
}
