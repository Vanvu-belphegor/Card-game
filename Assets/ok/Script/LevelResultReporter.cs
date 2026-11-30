using UnityEngine;
using UnityEngine.SceneManagement;

// Lưu số sao khi THẮNG trận, dựa trên BattleResult do GameFlowSystem dựng (không tự tính lại theo sự kiện riêng).
// KHÔNG cần gắn vào đâu: tự xuất hiện khi scene trận đấu được tải từ LevelSelect (LevelSession.CurrentLevel > 0)
// và scene đó có GameFlowSystem. Chơi thẳng scene trận (không qua LevelSelect) thì không làm gì cả.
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
        if (GameFlowSystem.Instance != null) GameFlowSystem.Instance.BattleFinished += OnBattleFinished;
    }

    private void OnDisable()
    {
        if (GameFlowSystem.Instance != null) GameFlowSystem.Instance.BattleFinished -= OnBattleFinished;
    }

    // BattleFinished bắn TRƯỚC onVictory/StateChanged nên tiến độ đã được lưu khi giao diện kết quả mở ra
    private void OnBattleFinished(BattleResult result)
    {
        if (!result.IsVictory || result.LevelId <= 0) return;

        LevelProgress.SaveStars(result.LevelId, result.Stars);
        Debug.Log($"[Level] Thắng màn {result.LevelId} - {result.Stars} sao" +
                  (result.IsNewBestStars ? " (kỷ lục mới)" : ""));
    }
}
