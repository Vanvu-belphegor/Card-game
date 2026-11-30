using UnityEngine;
using UnityEngine.SceneManagement;

// Tự động ghi số sao khi THẮNG trận. KHÔNG cần gắn vào đâu: tự xuất hiện khi scene trận đấu được tải
// từ LevelSelect (LevelSession.CurrentLevel > 0) và scene đó có GameFlowSystem.
// Chơi thẳng scene trận (không qua LevelSelect) thì không làm gì cả.
public class LevelResultReporter : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;   // tránh đăng ký trùng
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryCreate();                                  // scene đầu tiên
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => TryCreate();

    private static void TryCreate()
    {
        if (LevelSession.CurrentLevel <= 0) return;
        if (GameFlowSystem.Instance == null) return;
        if (FindObjectOfType<LevelResultReporter>() != null) return;
        new GameObject("LevelResultReporter").AddComponent<LevelResultReporter>();
    }

    private void OnEnable()
    {
        if (GameFlowSystem.Instance != null) GameFlowSystem.Instance.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        if (GameFlowSystem.Instance != null) GameFlowSystem.Instance.StateChanged -= OnStateChanged;
    }

    private void OnStateChanged(GameState state)
    {
        if (state != GameState.Victory || LevelSession.CurrentLevel <= 0) return;

        int stars = 1;
        HeroView hero = HeroSystem.Instance != null ? HeroSystem.Instance.HeroView : null;
        if (hero != null) stars = LevelProgress.StarsFromHealth(hero.CurrentHealth, hero.MaxHealth);

        LevelSession.LastStars = stars;
        LevelProgress.SaveStars(LevelSession.CurrentLevel, stars);
        Debug.Log($"[Level] Thắng màn {LevelSession.CurrentLevel} - {stars} sao");
    }
}
