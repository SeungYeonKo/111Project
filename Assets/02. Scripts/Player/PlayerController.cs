using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public class PlayerController : MonoBehaviour, IFreezable
{
    [Header("Move")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float leftWorldX = -8f;
    [SerializeField] private float rightWorldX = 8f;

    [Header("Wall Detection")]
    [SerializeField] private float wallCheckDistance = 0.6f;
    [SerializeField] private LayerMask wallLayer;

    [Header("Refs (옵션)")]
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer sprite;

    [Header("Combat Link")]
    [SerializeField] private PlayerCombat combat;
    [SerializeField] private string attackTriggerName = "Attack";

    [Header("Visual Effects")]
    [SerializeField] private Color frozenColor = Color.blue; // 얼었을 때 색상
    [SerializeField] private Color hitColor = Color.red; // 피격 시 색상
    [SerializeField] private float hitEffectDuration = 0.5f; // 피격 효과 지속 시간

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

    private bool leftHeld = false;
    private bool rightHeld = false;
    private float moveAxis = 0f;
    private bool inputEnabled = true;

    private enum State { Idle, Moving, Attacking, Dead }
    private State state = State.Idle;

    private Coroutine freezeCo;
    private Coroutine hitEffectCo; // 피격 효과 코루틴 추가
    private bool deadVisualLocked = false;
    private Color originalColor; // 원래 색상 저장

#if UNITY_6000_0_OR_NEWER
    private Vector2 GetVel() => rb.linearVelocity;
    private void SetVel(Vector2 v) => rb.linearVelocity = v;
#else
    private Vector2 GetVel() => rb.velocity;
    private void SetVel(Vector2 v) => rb.velocity = v;
#endif

    private static readonly int HashSpeedX = Animator.StringToHash("SpeedX");

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        colliders = GetComponentsInChildren<Collider2D>(includeInactive: true);
        if (!animator) animator = GetComponentInChildren<Animator>();
        if (!sprite) sprite = GetComponentInChildren<SpriteRenderer>();

        // 원래 색상 저장
        if (sprite) originalColor = sprite.color;

        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    private void OnEnable()
    {
        if (combat != null)
            combat.OnSkillStarted += HandleSkillStarted;
    }

    private void OnDisable()
    {
        if (combat != null)
            combat.OnSkillStarted -= HandleSkillStarted;
    }

    private void Update()
    {
        if (state == State.Dead) return;

        float uiAxis = (leftHeld == rightHeld) ? 0f : (rightHeld ? 1f : -1f);
        SetMoveAxis(uiAxis);
    }

    private void FixedUpdate()
    {
        if (state == State.Dead) return;

        float blockedAxis = moveAxis;
        if (IsHittingWall(blockedAxis)) blockedAxis = 0f;

        Vector2 v = GetVel();
        v.x = blockedAxis * moveSpeed;
        SetVel(v);

        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x, leftWorldX, rightWorldX);
        transform.position = p;

        if (!deadVisualLocked && animator)
            animator.SetFloat(HashSpeedX, Mathf.Abs(GetVel().x));
    }

    // ===== 입력 이벤트 =====
    public void OnLeftDown() { if (!inputEnabled || state == State.Dead) return; leftHeld = true; }
    public void OnLeftUp() { leftHeld = false; }
    public void OnRightDown() { if (!inputEnabled || state == State.Dead) return; rightHeld = true; }
    public void OnRightUp() { rightHeld = false; }

    public void SetInputEnabled(bool enabled)
    {
        if (state == State.Dead) return;
        inputEnabled = enabled;
        if (!enabled)
        {
            leftHeld = rightHeld = false;
            SetMoveAxis(0f);
            Vector2 v = GetVel(); v.x = 0f; SetVel(v);
        }
    }

    private void SetMoveAxis(float axis)
    {
        if (!inputEnabled || state == State.Dead) axis = 0f;
        if (Mathf.Approximately(moveAxis, axis)) return;

        moveAxis = Mathf.Clamp(axis, -1f, 1f);

        if (sprite && Mathf.Abs(moveAxis) > 0.01f)
            sprite.flipX = moveAxis < 0f;

        bool moving = Mathf.Abs(moveAxis) > 0.01f;
        state = moving ? State.Moving : State.Idle;

        if (!deadVisualLocked && animator)
            animator.SetBool("Idle", !moving);
    }

    private bool IsHittingWall(float axis)
    {
        if (Mathf.Abs(axis) < 0.01f) return false;

        Vector2 origin = transform.position;
        Vector2 dir = new Vector2(Mathf.Sign(axis), 0f);
        RaycastHit2D hit = Physics2D.Raycast(origin, dir, wallCheckDistance, wallLayer);
        return hit.collider != null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.blue;
        float dir = Mathf.Approximately(moveAxis, 0f) ? 1f : Mathf.Sign(moveAxis);
        Vector3 ray = Vector3.right * dir * wallCheckDistance;
        Gizmos.DrawRay(transform.position, ray);

        Gizmos.color = Color.yellow;
        Vector3 y0 = new Vector3(0, -1f, 0);
        Vector3 y1 = new Vector3(0, +1f, 0);
        Gizmos.DrawLine(new Vector3(leftWorldX, transform.position.y, 0) + y0,
                        new Vector3(leftWorldX, transform.position.y, 0) + y1);
        Gizmos.DrawLine(new Vector3(rightWorldX, transform.position.y, 0) + y0,
                        new Vector3(rightWorldX, transform.position.y, 0) + y1);
    }

    private void HandleSkillStarted(int skillIndex, float cooldown)
    {
        if (state == State.Dead) return;
        if (!animator || string.IsNullOrEmpty(attackTriggerName)) return;

        animator.ResetTrigger(attackTriggerName);
        animator.SetTrigger(attackTriggerName);
    }

    // ===== IFreezable =====
    public bool IsFrozen => freezeCo != null;

    public void ApplyFreeze(float duration)
    {
        if (state == State.Dead) return;
        PopupUI.Instance?.Show(transform, "몸이 얼었다!!", 1.2f);
        if (freezeCo != null) StopCoroutine(freezeCo);
        freezeCo = StartCoroutine(CoFreeze(duration));
    }

    private IEnumerator CoFreeze(float duration)
    {
        bool prev = inputEnabled;
        SetInputEnabled(false);
        SetVel(Vector2.zero);

        // 피격 효과가 실행 중이라면 중단
        if (hitEffectCo != null)
        {
            StopCoroutine(hitEffectCo);
            hitEffectCo = null;
        }

        // 색상을 파란색으로 변경
        if (sprite) sprite.color = frozenColor;

        Debug.Log($"플레이어가 {duration}초 동안 얼었습니다!");

        yield return new WaitForSeconds(Mathf.Max(0f, duration));

        // 원래 색상으로 복구
        if (sprite) sprite.color = originalColor;

        // 입력 복구 (항상 true로 설정)
        SetInputEnabled(true);
        freezeCo = null;

        Debug.Log("플레이어가 해동되었습니다! 이동과 공격이 가능합니다.");
    }

    // (옵션) 외부에서 즉시 해제하고 싶을 때 쓸 수 있는 유틸
    public void ClearFreezeImmediate()
    {
        if (freezeCo != null)
        {
            StopCoroutine(freezeCo);
            freezeCo = null;
        }

        // 원래 색상으로 복구
        if (sprite) sprite.color = originalColor;

        SetInputEnabled(true);
        Vector2 v = GetVel(); v.x = 0f; SetVel(v);
    }

    // ===== 피격 효과 (레이저화살, 다중화살용) =====
    /// <summary>
    /// 레이저화살이나 다중화살에 피격되었을 때 호출
    /// </summary>
    public void ApplyHitEffect()
    {
        Debug.Log("ApplyHitEffect() 호출됨!"); // 메서드 호출 확인용 로그

        if (state == State.Dead)
        {
            Debug.Log("플레이어가 죽은 상태여서 피격 효과 무시");
            return;
        }

        // 이미 얼어있는 상태라면 피격 효과를 적용하지 않음
        if (IsFrozen)
        {
            Debug.Log("플레이어가 얼어있어서 피격 효과 무시");
            return;
        }

        Debug.Log("피격 효과 코루틴 시작!");

        if (hitEffectCo != null) StopCoroutine(hitEffectCo);
        hitEffectCo = StartCoroutine(CoHitEffect());
    }

    private IEnumerator CoHitEffect()
    {
        Debug.Log("CoHitEffect 코루틴 시작!");

        // 색상을 빨간색으로 변경
        if (sprite)
        {
            sprite.color = hitColor;
            Debug.Log("색상을 빨간색으로 변경!");
        }
        else
        {
            Debug.Log("sprite가 null입니다!");
        }

        Debug.Log($"빨간색 효과 시작 - {hitEffectDuration}초 대기");

        yield return new WaitForSeconds(hitEffectDuration);

        Debug.Log("대기 시간 완료, 색상 복구 중...");

        // 원래 색상으로 복구 (얼어있지 않을 때만)
        if (sprite && !IsFrozen)
        {
            sprite.color = originalColor;
            Debug.Log("원래 색상으로 복구 완료");
        }
        else if (IsFrozen)
        {
            Debug.Log("얼어있어서 색상 복구 안함");
        }

        hitEffectCo = null;
        Debug.Log("피격 효과 종료");
    }

    /// <summary>
    /// 피격 효과를 즉시 중단
    /// </summary>
    public void ClearHitEffectImmediate()
    {
        if (hitEffectCo != null)
        {
            StopCoroutine(hitEffectCo);
            hitEffectCo = null;
        }

        // 얼어있지 않다면 원래 색상으로 복구
        if (sprite && !IsFrozen)
            sprite.color = originalColor;
    }


    // ===== 공개: 죽음 처리 =====
    public void Die()
    {
        if (state == State.Dead) return;
        state = State.Dead;
        inputEnabled = false;
        leftHeld = rightHeld = false;

        SetVel(Vector2.zero);
        if (freezeRigidbodyOnDie) rb.simulated = false;

        if (disableCollidersOnDie && colliders != null)
            foreach (var c in colliders) if (c) c.enabled = false;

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
                    animator.CrossFadeInFixedTime(dieStateName, 0.05f, 0, 0f);
            }
        }

        if (lockAnimatorParametersOnDie) deadVisualLocked = true;
        if (destroyAfterDie) Destroy(gameObject, destroyDelay);
    }
}