using UnityEngine;

public class GameManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject gameOverUI;   // 게임오버 창
    [SerializeField] private GameObject gameClearUI;  // 게임클리어 창

    [Header("Refs")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private EnemyHealth enemyHealth;

    private void Awake()
    {
        if (gameOverUI) gameOverUI.SetActive(false);
        if (gameClearUI) gameClearUI.SetActive(false);
    }

    private void Start()
    {
        if (playerHealth != null)
            playerHealth.OnDied += ShowGameOver;

        if (enemyHealth != null)
            enemyHealth.OnDied += ShowGameClear;
    }

    private void OnDestroy()
    {
        if (playerHealth != null)
            playerHealth.OnDied -= ShowGameOver;

        if (enemyHealth != null)
            enemyHealth.OnDied -= ShowGameClear;
    }

    private void ShowGameOver()
    {
        if (gameOverUI) gameOverUI.SetActive(true);
        Time.timeScale = 0f; // 게임 멈춤
    }

    private void ShowGameClear()
    {
        if (gameClearUI) gameClearUI.SetActive(true);
        Time.timeScale = 0f; // 게임 멈춤
    }
}
