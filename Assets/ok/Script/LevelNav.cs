using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

// Gắn vào bảng Thắng / Thua trong scene trận đấu, rồi kéo các hàm này vào OnClick của Button:
//   OpenLevelSelect() : nút "Chọn màn"
//   PlayNextLevel()   : nút "Màn tiếp" (chỉ chạy khi đã vào trận từ LevelSelect và còn màn kế tiếp)
// Nút "Chơi lại" và "Về menu" vẫn dùng GameFlowSystem.RestartBattle / GoToMainMenu như cũ.
public class LevelNav : MonoBehaviour
{
    [SerializeField] private string levelSelectSceneName = "LevelSelect";

    public bool HasNextLevel =>
        LevelSession.CurrentLevel > 0 && LevelSession.CurrentLevel < LevelSession.LevelCount;

    public void OpenLevelSelect()
    {
        LeaveBattle();
        SceneManager.LoadScene(levelSelectSceneName);
    }

    public void PlayNextLevel()
    {
        if (!HasNextLevel) { OpenLevelSelect(); return; }

        int next = LevelSession.CurrentLevel + 1;
        if (!LevelProgress.IsUnlocked(next)) { OpenLevelSelect(); return; }

        LevelSession.CurrentLevel = next;
        LeaveBattle();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);   // nạp lại scene trận cho màn mới
    }

    // Giống GameFlowSystem.PrepareToLeaveScene (hàm đó private nên làm lại ở đây)
    private static void LeaveBattle()
    {
        Time.timeScale = 1f;
        DOTween.KillAll();
        if (ActionSystem.Instance != null) ActionSystem.Instance.StopAllCoroutines();
        ActionSystem.ResetStaticState();
        CardSelectionSystem.ResetState();
    }
}
