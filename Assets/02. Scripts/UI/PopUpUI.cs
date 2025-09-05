using UnityEngine;
using UnityEngine.UI;

public class PopupUI : MonoBehaviour
{
    public static PopupUI Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private Text text;                         // 표시할 텍스트
    [SerializeField] private Vector2 screenOffset = new Vector2(80f, 60f);

    private Transform followTarget;
    private float remain;
    private Camera cam;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (text) text.gameObject.SetActive(false);            // 시작 시 숨김
        cam = Camera.main;
    }

    /// <summary>
    /// target 옆에 message를 seconds 동안 표시
    /// </summary>
    public void Show(Transform target, string message, float seconds)
    {
        followTarget = target;

        if (text)
        {
            text.text = message;
            text.gameObject.SetActive(true);
        }

        remain = Mathf.Max(0.1f, seconds);
        UpdatePositionImmediate();
    }

    public void Hide()
    {
        remain = 0f;
        followTarget = null;

        if (text) text.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (followTarget != null)
            UpdatePositionImmediate();

        if (remain > 0f)
        {
            remain -= Time.unscaledDeltaTime; // 일시정지에도 유지
            if (remain <= 0f) Hide();
        }
    }

    private void UpdatePositionImmediate()
    {
        if (!text || !followTarget) return;

        // World -> Screen
        Vector3 screen = (cam ? cam.WorldToScreenPoint(followTarget.position) : followTarget.position);
        text.transform.position = screen + (Vector3)screenOffset;
    }
}
