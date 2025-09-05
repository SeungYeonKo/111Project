using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public class EnemyController : MonoBehaviour
{
    [Header("Move Settings")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private bool flipSpriteByDirection = true;

    [Header("AI Timer Settings (초)")]
    [SerializeField] private Vector2 idleTimeRange = new Vector2(0.8f, 2.0f);
    [SerializeField] private Vector2 moveTimeRange = new Vector2(1.2f, 3.0f);

    [Header("Layers / Tags")]
    [SerializeField] private string wallLayerName = "Wall";

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer sprite;

    [Header("Hit Flash")]
    [SerializeField] private Color hitColor = Color.red;        // 피격 시 색상
    [SerializeField] private float hitFlashDuration = 0.5f;     // 유지 시간

    [Header("Death Settings")]
    [SerializeField] private bool useTriggerToDie = true;
    [SerializeField] private string dieTriggerName = "Die";
    [SerializeField] private string dieStateName = "Die";
    [SerializeField, Range(0.1f, 2f)] private float animatorSpeedOnDie = 1f;
    [SerializeField] private bool lockAnimatorParametersOnDie = true;

    [SerializeField] private bool disableCollidersOnDie = true;
    [SerializeField] private bool freezeRigidbodyOnDie = true;
    [SerializeField] private bool destroyAfterDie = false;
    [SerializeField] private float destroyDelay = 2f;

    private Rigidbody2D rb;
    private Collider2D[] colliders;
    private int dir = 1;
    private float stateEndTime = 0f;
    private bool inputEnabled = true;
    private bool deadVisualLocked = false;

    private enum AIState { Idle, Move, Attack, Dead }
    private AIState state = AIState.Idle;

    private Color baseColor;
    private Coroutine flashCo;

#if UNITY_6000_0_OR_NEWER
    private static Vector2 GetVel(Rigidbody2D r) => r.linearVelocity;
    private static void SetVel(Rigidbody2D r, Vector2 v) => r.linearVelocity = v;
#else
    private static Vector2 GetVel(Rigidbody2D r) => r.velocity;
    private static void SetVel(Rigidbody2D r, Vector2 v) => r.velocity = v;
#endif

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        colliders = GetComponentsInChildren<Collider2D>(includeInactive: true);
        if (!animator) animator = GetComponentInChildren<Animator>();
        if (!sprite) sprite = GetComponentInChildren<SpriteRenderer>();

        if (sprite) baseColor = sprite.color;

        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        SetState(AIState.Idle, RandomIdleDuration());
    }

    private void Update()
    {
        if (deadVisualLocked) return;
        if (!inputEnabled || state == AIState.Dead) return;

        if (Time.time >= stateEndTime)
        {
            if (state == AIState.Idle)
            {
                dir = Random.value < 0.5f ? -1 : 1;
                SetState(AIState.Move, RandomMoveDuration());
            }
            else if (state == AIState.Move)
            {
                SetState(AIState.Idle, RandomIdleDuration());
            }
        }

        var v = GetVel(rb);
        switch (state)
        {
            case AIState.Idle: v.x = 0f; SetVel(rb, v); break;
            case AIState.Move: v.x = dir * moveSpeed; SetVel(rb, v); break;
            case AIState.Attack: v.x = 0f; SetVel(rb, v); break;
        }

        if (animator) animator.SetFloat("SpeedX", Mathf.Abs(v.x));

        if (flipSpriteByDirection && sprite)
        {
            if (!Mathf.Approximately(v.x, 0f))
                sprite.flipX = v.x < 0f;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer(wallLayerName))
        {
            FlipDirection();
            transform.position += new Vector3(dir * 0.02f, 0f, 0f);
        }
    }

    private void SetState(AIState next, float duration)
    {
        state = next;
        stateEndTime = Time.time + Mathf.Max(0.01f, duration);
    }

    private float RandomIdleDuration() => Random.Range(idleTimeRange.x, idleTimeRange.y);
    private float RandomMoveDuration() => Random.Range(moveTimeRange.x, moveTimeRange.y);

    private void FlipDirection()
    {
        dir *= -1;
        if (state == AIState.Move)
        {
            var v = GetVel(rb);
            v.x = dir * moveSpeed;
            SetVel(rb, v);
        }
    }

    // ===== 외부에서 호출: 피격 효과 =====
    public void OnDamaged()
    {
        if (flashCo != null) StopCoroutine(flashCo);
        flashCo = StartCoroutine(CoFlash());
    }

    private IEnumerator CoFlash()
    {
        if (sprite) sprite.color = hitColor;
        yield return new WaitForSeconds(hitFlashDuration);
        if (sprite) sprite.color = baseColor;
        flashCo = null;
    }

    // ===== 죽음 처리 =====
    public void Die()
    {
        if (state == AIState.Dead) return;

        inputEnabled = false;
        SetState(AIState.Dead, 999f);

        SetVel(rb, Vector2.zero);
        if (freezeRigidbodyOnDie) rb.simulated = false;

        if (disableCollidersOnDie && colliders != null)
        {
            foreach (var c in colliders) if (c) c.enabled = false;
        }

        if (animator)
        {
            animator.speed = animatorSpeedOnDie;
            if (useTriggerToDie)
            {
                if (!string.IsNullOrEmpty(dieTriggerName))
                {
                    animator.ResetTrigger(dieTriggerName);
                    animator.SetTrigger(dieTriggerName);
                }
            }
            else
            {
                if (!string.IsNullOrEmpty(dieStateName))
                {
                    animator.CrossFadeInFixedTime(dieStateName, 0.05f, 0, 0f);
                }
            }
        }

        if (lockAnimatorParametersOnDie) deadVisualLocked = true;
        if (destroyAfterDie) Destroy(gameObject, destroyDelay);
    }

    public void OnDeathAnimationComplete()
    {
        gameObject.SetActive(false);
    }
}
