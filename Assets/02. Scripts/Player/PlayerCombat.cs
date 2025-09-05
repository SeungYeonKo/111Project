using UnityEngine;
using System;

public class PlayerCombat : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Transform attackPoint;
    [SerializeField] private Camera mainCam;               
    [SerializeField] private ProjectileSpawner spawner;    

    [Header("Skill Cooldowns (sec)")]
    [SerializeField] private float cooldownSkill2 = 2f;      // Normal
    [SerializeField] private float cooldownSkill3 = 3f;      // Multi
    [SerializeField] private float cooldownSkill4 = 4f;      // Explosive

    [Header("Skill Params")]
    [SerializeField] private float damageSkill2 = 10f;
    [SerializeField] private float damageSkill3 = 8f;
    [SerializeField] private float damageSkill4 = 15f;
    [SerializeField] private float projectileSpeed = 12f;    //  포물선 크기

    [Header("Ballistic Aiming")]
    [SerializeField, Range(0f, 45f)] private float minUpDeg = 8f; 
    [SerializeField] private float spawnOffset = 0.25f;         
    [Header("MultiShot")]
    [SerializeField] private int multiShotCount = 5;         
    [SerializeField] private float multiShotSpreadDeg = 12f;    

    // 컴포넌트 참조
    private PlayerController playerController;

    // 내부 쿨다운 상태(남은 시간)
    private float cd2, cd3, cd4;

    // 이벤트
    public event Action<int, float> OnSkillStarted;              
    public event Action<int, float, float> OnSkillCooldownTick;     
    public event Action<int> OnSkillReady;                  
    public event Action<string> OnSkillRejected;                

    private void Awake()
    {
        if (!mainCam) mainCam = Camera.main;
        if (!attackPoint) attackPoint = transform; 

        playerController = GetComponent<PlayerController>();
    }

    private void Update()
    {
        TickCooldown(2, ref cd2, cooldownSkill2);
        TickCooldown(3, ref cd3, cooldownSkill3);
        TickCooldown(4, ref cd4, cooldownSkill4);
    }

    private void TickCooldown(int idx, ref float remain, float total)
    {
        if (remain <= 0f) return;

        remain -= Time.deltaTime;
        float r = Mathf.Clamp01(remain / total);
        OnSkillCooldownTick?.Invoke(idx, Mathf.Max(0f, remain), r);

        if (remain <= 0f)
        {
            remain = 0f;
            OnSkillReady?.Invoke(idx);
        }
    }

    public bool CanUse(int index)
    {
        // 얼어있으면 스킬 사용 불가
        if (playerController && playerController.IsFrozen)
            return false;

        float remain = index == 2 ? cd2 : index == 3 ? cd3 : cd4;
        if (remain > 0f) return false;

        return true;
    }

    public void UseSkill(int index)
    {
        if (!(index == 2 || index == 3 || index == 4))
        {
            OnSkillRejected?.Invoke("유효하지 않은 스킬");
            return;
        }

        // 얼어있으면 스킬 사용 차단
        if (playerController && playerController.IsFrozen)
        {
            OnSkillRejected?.Invoke("얼어서 행동할 수 없습니다!");
            return;
        }

        if (!CanUse(index))
        {
            OnSkillRejected?.Invoke("쿨타임 진행 중");
            return;
        }

        Vector2 mouseWorld = mainCam ? (Vector2)mainCam.ScreenToWorldPoint(Input.mousePosition)
                                     : (Vector2)Input.mousePosition;
        Vector2 origin = attackPoint ? (Vector2)attackPoint.position : (Vector2)transform.position;
        Vector2 rawDir = (mouseWorld - origin);
        if (rawDir.sqrMagnitude < 0.0001f) rawDir = Vector2.right;

        switch (index)
        {
            case 2: 
                FireBasic(origin, rawDir);
                cd2 = cooldownSkill2;
                OnSkillStarted?.Invoke(2, cooldownSkill2);
                break;

            case 3: 
                FireMulti(origin, rawDir);
                cd3 = cooldownSkill3;
                OnSkillStarted?.Invoke(3, cooldownSkill3);
                break;

            case 4: 
                FireExplosive(origin, rawDir);
                cd4 = cooldownSkill4;
                OnSkillStarted?.Invoke(4, cooldownSkill4);
                break;
        }
    }

    // ----- 스킬 -----
    private Vector2 ClampAngle(Vector2 raw)
    {
        Vector2 n = raw.sqrMagnitude < 0.0001f ? Vector2.right : raw.normalized;
        float ang = Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg;
        ang = Mathf.Clamp(ang, -65f, 65f); 
        return new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
    }

    private void FireBasic(Vector2 origin, Vector2 dirFromMouse)
    {
        Vector2 dir = ClampAngle(dirFromMouse);
        Vector2 spawnPos = origin + dir * 0.25f;

        spawner.SpawnArrow(
            pos: spawnPos,
            dir: dir,
            speed: projectileSpeed,
            damage: damageSkill2,
            piercing: false,
            explosive: false,
            ignoreRoot: transform.root
        );
    }

    private void FireMulti(Vector2 origin, Vector2 dirFromMouse)
    {
        Vector2 baseDir = ClampAngle(dirFromMouse);
        int count = Mathf.Max(3, multiShotCount);
        float half = (count - 1) * 0.5f;

        for (int i = 0; i < count; i++)
        {
            float offset = (i - half) * multiShotSpreadDeg;
            Vector2 d = (Quaternion.Euler(0, 0, offset) * baseDir).normalized;
            Vector2 spawnPos = origin + d * 0.25f;

            spawner.SpawnArrow(spawnPos, d, projectileSpeed, damageSkill3, false, false, transform.root);
        }
    }

    private void FireExplosive(Vector2 origin, Vector2 dirFromMouse)
    {
        Vector2 dir = ClampAngle(dirFromMouse);
        Vector2 spawnPos = origin + dir * 0.25f;

        spawner.SpawnArrow(spawnPos, dir, projectileSpeed, damageSkill4, false, true, transform.root);
    }
}