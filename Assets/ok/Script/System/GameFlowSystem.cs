using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public enum GameState
{
    Playing,
    Paused,
    Victory,
    Defeat
}

// Vòng đời trận: Playing <-> Paused, rồi Victory hoặc Defeat (kết thúc, chỉ thoát bằng Restart/Menu).
// Chỉ lo LOGIC. Giao diện và Feel nối qua các UnityEvent bên dưới (hoặc event StateChanged trong code).
//
// Quy tắc kết thúc (đánh giá MỘT LẦN khi chuỗi hành động gốc kết thúc, không giữa chừng):
//   - Hết địch còn sống             -> Victory
//   - Hero chết (còn địch)          -> Defeat
//   - Cả hai cùng xảy ra            -> Victory (Victory ưu tiên)
public class GameFlowSystem : Singleton<GameFlowSystem>
{
    [Header("Nối với giao diện / Feel (vd: kéo MMF_Player > PlayFeedbacks vào đây)")]
    [SerializeField] private UnityEvent onVictory;
    [SerializeField] private UnityEvent onDefeat;
    [SerializeField] private UnityEvent onPause;
    [SerializeField] private UnityEvent onResume;

    [Header("Điều khiển")]
    [SerializeField] private bool escapeTogglesPause = true;
    [Tooltip("Tên scene Main Menu (phải được thêm vào Build Settings)")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    public GameState State { get; private set; } = GameState.Playing;
    public bool IsPlaying => State == GameState.Playing;
    public bool IsOver => State == GameState.Victory || State == GameState.Defeat;
    public event Action<GameState> StateChanged;

    private bool matchStarted;

    private void OnEnable() => ActionSystem.RootPerformFinished += Evaluate;
    private void OnDisable() => ActionSystem.RootPerformFinished -= Evaluate;

    // MatchSetupSystem gọi khi đã dựng xong trận (trước lần rút bài đầu tiên)
    public void BeginMatch()
    {
        matchStarted = true;
        State = GameState.Playing;
        Time.timeScale = 1f;
    }

    private void Update()
    {
        if (escapeTogglesPause && Input.GetKeyDown(KeyCode.Escape)) TogglePause();
    }

    // ── Thắng / thua ─────────────────────────────────────────────────
    private void Evaluate()
    {
        if (!matchStarted || IsOver) return;

        // Địch chết còn đứng trên bàn tới cuối lượt, nên đếm địch CÒN SỐNG
        bool victory = EnemySystem.Instance != null && EnemySystem.Instance.AliveEnemies.Count == 0;
        bool defeat = HeroSystem.Instance != null
                      && HeroSystem.Instance.HeroView != null
                      && HeroSystem.Instance.HeroView.IsDead;

        if (victory) Finish(GameState.Victory);       // Victory ưu tiên
        else if (defeat) Finish(GameState.Defeat);
    }

    private void Finish(GameState result)
    {
        State = result;
        if (result == GameState.Victory) onVictory?.Invoke();
        else onDefeat?.Invoke();
        StateChanged?.Invoke(State);
    }

    // ── Tạm dừng ─────────────────────────────────────────────────────
    // Không cho pause khi đang kéo bài / ngắm mục tiêu / chọn bài (các thao tác đó cần được kết thúc trước).
    public bool CanPause =>
        IsPlaying
        && !(Interactions.Instance != null && Interactions.Instance.PlayerIsDragging)
        && !(ManualTargetSystem.Instance != null && ManualTargetSystem.Instance.IsTargeting)
        && !CardSelectionSystem.IsSelecting;

    public void Pause()
    {
        if (!CanPause) return;
        State = GameState.Paused;
        Time.timeScale = 0f;
        onPause?.Invoke();
        StateChanged?.Invoke(State);
    }

    public void Resume()
    {
        if (State != GameState.Paused) return;
        State = GameState.Playing;
        Time.timeScale = 1f;
        onResume?.Invoke();
        StateChanged?.Invoke(State);
    }

    public void TogglePause()
    {
        if (State == GameState.Paused) Resume();
        else Pause();
    }

    // ── Chơi lại / về menu (gắn vào OnClick của Button) ──────────────
    public void RestartBattle()
    {
        PrepareToLeaveScene();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMainMenu()
    {
        PrepareToLeaveScene();
        SceneManager.LoadScene(mainMenuSceneName);
    }

    // Thứ tự quan trọng: dừng mọi thứ đang chạy TRƯỚC khi xóa trạng thái tĩnh và tải scene.
    // (ResetStaticState phải gọi ở đây, TRƯỚC LoadScene; gọi sau khi scene mới chạy OnEnable sẽ xóa mất đăng ký của nó.)
    private static void PrepareToLeaveScene()
    {
        Time.timeScale = 1f;
        DOTween.KillAll();
        if (ActionSystem.Instance != null) ActionSystem.Instance.StopAllCoroutines();
        ActionSystem.ResetStaticState();
        CardSelectionSystem.ResetState();
    }
}
