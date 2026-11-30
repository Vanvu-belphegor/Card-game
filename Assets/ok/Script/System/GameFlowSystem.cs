using System;
using System.Collections;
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
// Quy trình kết thúc trận:
//   chuỗi hành động kết thúc -> chốt Thắng/Thua -> Finishing (khóa thao tác, dọn địch, chờ hiệu ứng)
//   -> dựng BattleResult (sao, HP, số lượt) -> lưu tiến độ -> mở Victory/Defeat UI.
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

    [Header("Kết thúc trận")]
    [Tooltip("Thời gian chờ (giây) sau khi dọn địch cuối cùng, để hiệu ứng chết/animation hoàn tất trước khi hiện Victory/Defeat")]
    [SerializeField] private float finishingDelay = 0.6f;

    [Header("Điều khiển")]
    [SerializeField] private bool escapeTogglesPause = true;
    [Tooltip("Tên scene Main Menu (phải được thêm vào Build Settings)")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    public GameState State { get; private set; } = GameState.Playing;
    // Đang trong giai đoạn Finishing: trận đã ngã ngũ nhưng UI kết quả chưa hiện. Mọi thao tác bị khóa.
    public bool IsFinishing { get; private set; }
    public bool IsPlaying => State == GameState.Playing && !IsFinishing;
    public bool IsOver => State == GameState.Victory || State == GameState.Defeat;
    public event Action<GameState> StateChanged;

    // Kết quả hoàn chỉnh của trận, đã sẵn sàng TRƯỚC khi onVictory/onDefeat/StateChanged được gọi.
    public BattleResult LastResult { get; private set; }

    // Bắn đầu tiên khi trận kết thúc (trước các UnityEvent và StateChanged): nơi lưu tiến độ.
    public event Action<BattleResult> BattleFinished;

    private bool matchStarted;

    private void OnEnable() => ActionSystem.RootPerformFinished += Evaluate;
    private void OnDisable() => ActionSystem.RootPerformFinished -= Evaluate;

    // MatchSetupSystem gọi khi đã dựng xong trận (trước lần rút bài đầu tiên)
    public void BeginMatch()
    {
        matchStarted = true;
        IsFinishing = false;
        LastResult = null;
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
        if (!matchStarted || IsOver || IsFinishing) return;

        // Địch chết còn đứng trên bàn tới cuối lượt, nên đếm địch CÒN SỐNG
        bool victory = EnemySystem.Instance != null && EnemySystem.Instance.AliveEnemies.Count == 0;
        bool defeat = HeroSystem.Instance != null
                      && HeroSystem.Instance.HeroView != null
                      && HeroSystem.Instance.HeroView.IsDead;

        if (victory) BeginFinish(GameState.Victory);       // Victory ưu tiên
        else if (defeat) BeginFinish(GameState.Defeat);
    }

    // Chốt kết quả NGAY (HP, số lượt chụp lại đúng lúc này), rồi chạy Finishing trước khi báo cho UI.
    private void BeginFinish(GameState result)
    {
        IsFinishing = true;
        BattleResult battleResult = BuildResult(result == GameState.Victory);
        StartCoroutine(FinishRoutine(result, battleResult));
    }

    private static BattleResult BuildResult(bool victory)
    {
        HeroView hero = HeroSystem.Instance != null ? HeroSystem.Instance.HeroView : null;
        int health = hero != null ? hero.CurrentHealth : 0;
        int maxHealth = hero != null ? hero.MaxHealth : 0;
        int level = LevelSession.CurrentLevel;

        return new BattleResult
        {
            IsVictory = victory,
            LevelId = level,
            Stars = victory ? LevelProgress.StarsFromHealth(health, maxHealth) : 0,
            PreviousBestStars = level > 0 ? LevelProgress.GetStars(level) : 0,
            HeroHealth = health,
            HeroMaxHealth = maxHealth,
            TurnsPlayed = TurnSystem.TurnsPlayed
        };
    }

    private IEnumerator FinishRoutine(GameState result, BattleResult battleResult)
    {
        // Finishing: dọn các địch đã chết nhưng còn đứng trên bàn (bình thường tới cuối lượt mới dọn)
        if (result == GameState.Victory && EnemySystem.Instance != null)
        {
            foreach (EnemyView dead in EnemySystem.Instance.DeadEnemies)
            {
                if (dead == null) continue;
                while (ActionSystem.Instance != null && ActionSystem.Instance.IsPerforming) yield return null;
                if (ActionSystem.Instance == null) yield break;
                ActionSystem.Instance.Perform(new KillEnemyGA(dead));
                while (ActionSystem.Instance != null && ActionSystem.Instance.IsPerforming) yield return null;
            }
        }
        if (finishingDelay > 0f) yield return new WaitForSeconds(finishingDelay);

        Finish(result, battleResult);
    }

    private void Finish(GameState result, BattleResult battleResult)
    {
        // Đặt đủ dữ liệu TRƯỚC khi phát bất kỳ sự kiện nào, để UI không bao giờ đọc phải giá trị cũ
        LastResult = battleResult;
        LevelSession.LastStars = battleResult.Stars;
        State = result;
        IsFinishing = false;

        BattleFinished?.Invoke(battleResult);   // 1. lưu tiến độ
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
