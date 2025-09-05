// Assets/02. Scripts/UI/GameplayUI.cs
using UnityEngine;
using UnityEngine.UI;
using TMPro; // ★ TMP 사용

public class GameplayUI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private PlayerCombat combat;
    [SerializeField] private EnemyHealth enemy;
    [SerializeField] private PlayerHealth player;

    [System.Serializable]
    public class SkillWidgets
    {
        public Button button;
        public Image cooldownFill;
        public TMP_Text cooldownText; // ★ TMP로 교체
    }

    [Header("Skill 2 / 3 / 4 UI")]
    public SkillWidgets skill2;
    public SkillWidgets skill3;
    public SkillWidgets skill4;

    [Header("Enemy HP UI")]
    [SerializeField] private Slider enemyHpSlider;
    [SerializeField] private TMP_Text enemyHpText; // ★ TMP로 교체
    [SerializeField, Range(0.01f, 10f)] private float enemyHpLerpSpeed = 6f;

    [Header("Player HP UI")]
    [SerializeField] private Slider playerHpSlider;
    [SerializeField] private TMP_Text playerHpText; // ★ TMP로 교체
    [SerializeField, Range(0.01f, 10f)] private float playerHpLerpSpeed = 8f;

    private float enemyHpDisplay;
    private float enemyHpTarget;

    private float playerHpDisplay;
    private float playerHpTarget;

    private void Awake()
    {
        if (skill2?.button) skill2.button.onClick.AddListener(() => combat.UseSkill(2));
        if (skill3?.button) skill3.button.onClick.AddListener(() => combat.UseSkill(3));
        if (skill4?.button) skill4.button.onClick.AddListener(() => combat.UseSkill(4));

        ResetUI(skill2);  ResetUI(skill3); ResetUI(skill4);
    }
    private void Start()
    {
        // Enemy HP 초기화(씬 초기 표시)
        if (enemy)
        {
            enemyHpTarget = enemyHpDisplay = enemy.MaxHp;
            if (enemyHpSlider)
            {
                enemyHpSlider.minValue = 0f;
                enemyHpSlider.maxValue = enemy.MaxHp;
                enemyHpSlider.value = enemyHpDisplay;
            }
            UpdateEnemyHpText(enemyHpDisplay, enemy.MaxHp);
        }

        // Player HP 초기화(씬 초기 표시)
        if (player)
        {
            // 초기에는 "현재값" 기준이 더 정확
            playerHpTarget = playerHpDisplay = player.CurrentHp;
            if (playerHpSlider)
            {
                playerHpSlider.minValue = 0f;
                playerHpSlider.maxValue = player.MaxHp;
                playerHpSlider.value = playerHpDisplay;
            }
            UpdatePlayerHpText(playerHpDisplay, player.MaxHp);
        }
    }

    private void OnEnable()
    {
        // Combat 이벤트 구독
        if (combat != null)
        {
            combat.OnSkillStarted += HandleStarted;
            combat.OnSkillCooldownTick += HandleTick;
            combat.OnSkillReady += HandleReady;
            combat.OnSkillRejected += HandleRejected;
        }

        // Enemy HP 이벤트 구독 + 즉시 동기화
        if (enemy != null)
        {
            enemy.OnHpChanged += OnEnemyHpChanged;
            enemy.OnDied += OnEnemyDied;

            OnEnemyHpChanged(enemy.CurrentHp, enemy.MaxHp);
        }

        // Player HP 이벤트 구독 + 즉시 동기화
        if (player != null)
        {
            player.OnHpChanged += OnPlayerHpChanged;
            player.OnDied += OnPlayerDied;

            OnPlayerHpChanged(player.CurrentHp, player.MaxHp);
        }
    }


    private void OnDisable()
    {
        if (combat != null)
        {
            combat.OnSkillStarted -= HandleStarted;
            combat.OnSkillCooldownTick -= HandleTick;
            combat.OnSkillReady -= HandleReady;
            combat.OnSkillRejected -= HandleRejected;
        }

        if (enemy != null)
        {
            enemy.OnHpChanged -= OnEnemyHpChanged;
            enemy.OnDied -= OnEnemyDied;
        }

        if (player != null)
        {
            player.OnHpChanged -= OnPlayerHpChanged;
            player.OnDied -= OnPlayerDied;
        }
    }

    private void Update()
    {
        // Enemy HP 보간
        if (enemy && enemyHpSlider)
        {
            enemyHpDisplay = Mathf.MoveTowards(
                enemyHpDisplay,
                enemyHpTarget,
                enemyHpLerpSpeed * Time.deltaTime * Mathf.Max(1f, enemy.MaxHp * 0.01f)
            );
            enemyHpSlider.value = enemyHpDisplay;
            UpdateEnemyHpText(enemyHpDisplay, enemy.MaxHp);
        }

        // Player HP 보간
        if (player && playerHpSlider)
        {
            playerHpDisplay = Mathf.MoveTowards(
                playerHpDisplay,
                playerHpTarget,
                playerHpLerpSpeed * Time.deltaTime * Mathf.Max(1f, player.MaxHp * 0.01f)
            );
            playerHpSlider.value = playerHpDisplay;
            UpdatePlayerHpText(playerHpDisplay, player.MaxHp);
        }
    }

    // ===== Enemy HP =====
    private void OnEnemyHpChanged(float current, float max)
    {
        enemyHpTarget = current;
        if (enemyHpSlider && !Mathf.Approximately(enemyHpSlider.maxValue, max))
            enemyHpSlider.maxValue = max;
    }

    private void OnEnemyDied()
    {
        enemyHpTarget = 0f;
        // TODO: 승리 UI
    }

    private void UpdateEnemyHpText(float current, float max)
    {
        if (enemyHpText) enemyHpText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
    }

    // ===== Player HP =====
    private void OnPlayerHpChanged(float current, float max)
    {
        playerHpTarget = current;
        if (playerHpSlider && !Mathf.Approximately(playerHpSlider.maxValue, max))
            playerHpSlider.maxValue = max;
    }

    private void OnPlayerDied()
    {
        playerHpTarget = 0f;
        // TODO: 게임오버 UI
    }

    private void UpdatePlayerHpText(float current, float max)
    {
        if (playerHpText) playerHpText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
    }

    // ===== Skill UI =====
    private void HandleStarted(int idx, float cd)
    {
        var w = GetWidgets(idx);
        SetInteractable(w, false);
        SetFill(w, 1f);
        SetTime(w, Mathf.CeilToInt(cd));
    }

    private void HandleTick(int idx, float remain, float ratio)
    {
        var w = GetWidgets(idx);
        SetFill(w, ratio);
        SetTime(w, Mathf.CeilToInt(Mathf.Max(0f, remain)));
    }

    private void HandleReady(int idx)
    {
        var w = GetWidgets(idx);
        SetFill(w, 0f);
        SetTime(w, 0);
        SetInteractable(w, true);
    }

    private void HandleRejected(string reason) { /* TODO */ }

    // ===== 유틸 =====
    private SkillWidgets GetWidgets(int idx)
    {
        switch (idx)
        {
            case 2: return skill2;
            case 3: return skill3;
            case 4: return skill4;
            default: return skill2;
        }
    }

    private void ResetUI(SkillWidgets w)
    {
        if (w == null) return;
        SetFill(w, 0f);
        SetTime(w, 0);
        SetInteractable(w, true);
    }

    private void SetFill(SkillWidgets w, float ratio)
    {
        if (w?.cooldownFill) w.cooldownFill.fillAmount = ratio;
    }

    private void SetTime(SkillWidgets w, int seconds)
    {
        if (w?.cooldownText) w.cooldownText.text = seconds > 0 ? seconds.ToString() : "";
    }

    private void SetInteractable(SkillWidgets w, bool on)
    {
        if (w?.button) w.button.interactable = on;
    }
}
