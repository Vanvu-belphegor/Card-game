using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public enum GameState { Playing, Paused, Victory, Defeat }

public class GameFlowSystem : Singleton<GameFlowSystem>
{
    [Header("Nối với giao diện / Feel (vd: kéo MMF_Player > PlayFeedbacks vào đây)")]
    [SerializeField] private UnityEvent onVictory;
    [SerializeField] private UnityEvent onDefeat;
    [SerializeField] private UnityEvent onPause;
    [SerializeField] private UnityEvent onResume;
    [Header("Kết thúc trận")]
    [SerializeField] private float finishingDelay = 0.6f;
    [Header("Điều khiển")]
    [SerializeField] private bool escapeTogglesPause = true;
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    public GameState State { get; private set; } = GameState.Playing;
    public bool IsFinishing { get; private set; }
    public bool IsPlaying => State == GameState.Playing && !IsFinishing;
    public bool IsOver => State == GameState.Victory || State == GameState.Defeat;
    public event Action<GameState> StateChanged;
    public BattleResult LastResult { get; private set; }
    public event Action<BattleResult> BattleFinished;
    private bool matchStarted;
    private void OnEnable() => ActionSystem.RootPerformFinished += Evaluate;
    private void OnDisable() => ActionSystem.RootPerformFinished -= Evaluate;
    public void BeginMatch()
    {
        matchStarted = true; IsFinishing = false; LastResult = null;
        State = GameState.Playing; Time.timeScale = 1f;
    }
    private void Update() { if (escapeTogglesPause && Input.GetKeyDown(KeyCode.Escape)) TogglePause(); }
    private void Evaluate()
    {
        if (!matchStarted || IsOver || IsFinishing) return;
        bool victory = EnemySystem.Instance != null && EnemySystem.Instance.AliveEnemies.Count == 0;
        bool defeat = HeroSystem.Instance != null && HeroSystem.Instance.HeroView != null && HeroSystem.Instance.HeroView.IsDead;
        if (victory) BeginFinish(GameState.Victory);
        else if (defeat) BeginFinish(GameState.Defeat);
    }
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
            IsVictory = victory, LevelId = level,
            Stars = victory ? LevelProgress.StarsFromHealth(health, maxHealth) : 0,
            PreviousBestStars = level > 0 ? LevelProgress.GetStars(level) : 0,
            HeroHealth = health, HeroMaxHealth = maxHealth, TurnsPlayed = TurnSystem.TurnsPlayed
        };
    }
    private IEnumerator FinishRoutine(GameState result, BattleResult battleResult)
    {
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
        HeroView hero = HeroSystem.Instance != null ? HeroSystem.Instance.HeroView : null;
        // Wait for remaining death time, in parallel with the existing minimum finish delay.
        float elapsed = 0;
        float minimum = Mathf.Max(0, finishingDelay);
        float limit = Mathf.Max(minimum, hero != null && hero.Anim != null ? hero.Anim.DeathDuration + 1f : 0);
        while (elapsed < limit && (elapsed < minimum || (hero != null && hero.IsDead && hero.Anim != null && !hero.Anim.IsDeathFinished)))
        { yield return null; elapsed += Time.deltaTime; }
        if (result == GameState.Victory && hero != null && !hero.IsDead && hero.Anim != null) hero.Anim.PlayVictory();
        Finish(result, battleResult);
    }
    private void Finish(GameState result, BattleResult battleResult)
    {
        LastResult = battleResult;
        LevelSession.LastStars = battleResult.Stars;
        State = result; IsFinishing = false;
        BattleFinished?.Invoke(battleResult);
        if (result == GameState.Victory) onVictory?.Invoke(); else onDefeat?.Invoke();
        StateChanged?.Invoke(State);
    }
    public bool CanPause => IsPlaying
        && !(Interactions.Instance != null && Interactions.Instance.PlayerIsDragging)
        && !(ManualTargetSystem.Instance != null && ManualTargetSystem.Instance.IsTargeting)
        && !CardSelectionSystem.IsSelecting;
    public void Pause()
    {
        if (!CanPause) return;
        State = GameState.Paused; Time.timeScale = 0f; onPause?.Invoke(); StateChanged?.Invoke(State);
    }
    public void Resume()
    {
        if (State != GameState.Paused) return;
        State = GameState.Playing; Time.timeScale = 1f; onResume?.Invoke(); StateChanged?.Invoke(State);
    }
    public void TogglePause() { if (State == GameState.Paused) Resume(); else Pause(); }
    public void RestartBattle() { PrepareToLeaveScene(); SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    public void GoToMainMenu() { PrepareToLeaveScene(); SceneManager.LoadScene(mainMenuSceneName); }
    private static void PrepareToLeaveScene()
    {
        Time.timeScale = 1f; DOTween.KillAll();
        if (ActionSystem.Instance != null) ActionSystem.Instance.StopAllCoroutines();
        ActionSystem.ResetStaticState(); CardSelectionSystem.ResetState();
    }
}
