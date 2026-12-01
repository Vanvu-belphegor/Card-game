using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bảng Thắng / Thua. Tự lắng nghe GameFlowSystem.StateChanged và đọc GameFlowSystem.LastResult
// (BattleResult đã dựng xong và tiến độ đã lưu TRƯỚC khi sự kiện này bắn), nên không cần nối UnityEvent onVictory/onDefeat.
// Gắn vào một object LUÔN BẬT (không phải chính cái panel), panel con sẽ được ẩn/hiện.
// Dùng BattleResultUIBuilder (Tools > Battle Result) để dựng và nối sẵn.
public class BattleResultUI : MonoBehaviour
{
    [Header("Khung")]
    [SerializeField] private GameObject panel;
    [SerializeField] private CanvasGroup panelGroup;
    [SerializeField] private RectTransform window;

    [Header("Nội dung")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text stageText;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text turnsText;
    [SerializeField] private TMP_Text newRecordText;
    [SerializeField] private Image[] starImages;

    [Header("Nút")]
    [SerializeField] private Button nextButton;
    [SerializeField] private LevelNav levelNav;

    [Header("Màu")]
    [SerializeField] private Color victoryColor = new Color(1f, 0.85f, 0.25f);
    [SerializeField] private Color defeatColor = new Color(0.9f, 0.3f, 0.3f);
    [SerializeField] private Color starOnColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color starOffColor = new Color(1f, 1f, 1f, 0.18f);

    private bool subscribed;

    private void Start()
    {
        if (panel != null) panel.SetActive(false);
        if (GameFlowSystem.Instance != null)
        {
            GameFlowSystem.Instance.StateChanged += OnStateChanged;
            subscribed = true;
        }
    }

    private void OnDestroy()
    {
        if (subscribed && GameFlowSystem.Instance != null)
            GameFlowSystem.Instance.StateChanged -= OnStateChanged;
        if (window != null) window.DOKill();
        if (panelGroup != null) panelGroup.DOKill();
    }

    private void OnStateChanged(GameState state)
    {
        if (state != GameState.Victory && state != GameState.Defeat) return;
        BattleResult result = GameFlowSystem.Instance.LastResult;
        if (result != null) Show(result);
    }

    private void Show(BattleResult r)
    {
        titleText.text = r.IsVictory ? "CHIẾN THẮNG" : "THẤT BẠI";
        titleText.color = r.IsVictory ? victoryColor : defeatColor;

        if (stageText != null)
        {
            stageText.gameObject.SetActive(r.LevelId > 0);
            string levelName = LevelSession.CurrentData != null ? LevelSession.CurrentData.DisplayName : "";
            string stage = r.LevelId > 0 ? $"MÀN {r.LevelId:00}" : "";
            if (!string.IsNullOrEmpty(levelName)) stage += $" — {levelName}";
            stageText.text = r.IsVictory ? stage + " — HOÀN THÀNH" : stage;
        }
        if (healthText != null) healthText.text = $"Máu còn lại:  {Mathf.RoundToInt(r.HealthPercent * 100f)}%";
        if (turnsText != null) turnsText.text = $"Số lượt đã chơi:  {r.TurnsPlayed}";
        if (newRecordText != null)
        {
            newRecordText.gameObject.SetActive(r.IsNewBestStars);
            newRecordText.text = "Kỷ lục mới!";
        }
        if (nextButton != null)
            nextButton.gameObject.SetActive(r.CanPlayNextLevel && levelNav != null && levelNav.HasNextLevel);

        panel.SetActive(true);
        PlayIntro(r);
    }

    private void PlayIntro(BattleResult r)
    {
        // Mọi tween chạy bằng unscaled time để vẫn mượt nếu timeScale bị đổi
        panelGroup.alpha = 0f;
        panelGroup.DOFade(1f, 0.25f).SetUpdate(true);
        window.localScale = Vector3.one * 0.85f;
        window.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetUpdate(true);

        for (int i = 0; i < starImages.Length; i++)
        {
            Image star = starImages[i];
            star.gameObject.SetActive(r.IsVictory);
            star.color = starOffColor;
            star.transform.localScale = Vector3.one;
            star.transform.DOKill();

            if (!r.IsVictory || i >= r.Stars) continue;
            Image captured = star;
            DOVirtual.DelayedCall(0.5f + 0.3f * i, () =>
            {
                if (captured == null) return;
                captured.color = starOnColor;
                captured.transform.localScale = Vector3.one * 1.6f;
                captured.transform.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true);
            }).SetUpdate(true);
        }
    }

    // ── Gắn vào OnClick của Button ───────────────────────────────────
    public void Retry() => GameFlowSystem.Instance.RestartBattle();
    public void LevelSelect() { if (levelNav != null) levelNav.OpenLevelSelect(); else GameFlowSystem.Instance.GoToMainMenu(); }
    public void NextLevel() { if (levelNav != null) levelNav.PlayNextLevel(); }
    public void MainMenu() => GameFlowSystem.Instance.GoToMainMenu();
}
