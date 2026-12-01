using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Điều khiển scene LevelSelect: danh sách màn, bấm nút là vào trận, nút Quay lại về MainMenu.
// Thường không cần tự gắn: Tools > Level Select > Tạo Scene LevelSelect sẽ dựng sẵn và nối mọi thứ.
public class LevelSelectUI : MonoBehaviour
{
    [Header("Scene")]
    [Tooltip("Scene trận đấu. Scene này PHẢI nằm trong File > Build Settings.")]
    [SerializeField] private string battleSceneName = "0 (1)";
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Giao diện")]
    [SerializeField] private CanvasGroup rootGroup;
    [SerializeField] private LevelButton[] levelButtons;
    [SerializeField] private TMP_Text totalStarsText;
    [SerializeField] private float fadeTime = 0.35f;

    private bool loading;
    private int activeCount;

    private void Start()
    {
        Time.timeScale = 1f;
        LevelSession.CurrentLevel = 0;
        int total = levelButtons != null ? levelButtons.Length : 0;
        // Có LevelDatabase: chỉ hiện đúng số màn đã thiết kế (nút thừa bị ẩn)
        LevelDatabase db = LevelDatabase.Load();
        activeCount = db != null && db.Count > 0 ? Mathf.Min(db.Count, total) : total;
        LevelSession.LevelCount = activeCount;

        if (levelButtons != null)
            for (int i = 0; i < levelButtons.Length; i++)
            {
                if (levelButtons[i] == null) continue;
                levelButtons[i].gameObject.SetActive(i < activeCount);
                if (i < activeCount) levelButtons[i].Setup(i + 1, OnLevelPressed);
            }
        RefreshTotalStars();

        if (rootGroup != null)
        {
            rootGroup.alpha = 0f;
            rootGroup.DOFade(1f, fadeTime).SetUpdate(true);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) BackToMenu();
    }

    private void RefreshTotalStars()
    {
        if (totalStarsText == null) return;
        int count = activeCount;
        totalStarsText.text = "Sao: " + LevelProgress.TotalStars(count) + "/" + count * LevelProgress.MaxStars;
    }

    // ── Bấm vào một màn ──────────────────────────────────────────────
    private void OnLevelPressed(int level)
    {
        if (loading || !LevelProgress.IsUnlocked(level)) return;
        if (!Application.CanStreamedLevelBeLoaded(battleSceneName))
        {
            Debug.LogError($"[LevelSelect] Không tải được scene '{battleSceneName}'. " +
                           "Hãy thêm scene trận đấu vào File > Build Settings và kiểm tra lại tên.");
            return;
        }

        LevelSession.CurrentLevel = level;
        FadeAndLoad(battleSceneName);
    }

    // Gắn vào OnClick của nút Quay lại
    public void BackToMenu()
    {
        if (loading) return;
        if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogError($"[LevelSelect] Không tải được scene '{mainMenuSceneName}'.");
            return;
        }
        FadeAndLoad(mainMenuSceneName);
    }

    private void FadeAndLoad(string sceneName)
    {
        loading = true;
        if (rootGroup != null)
        {
            rootGroup.interactable = false;
            rootGroup.DOFade(0f, fadeTime).SetUpdate(true).OnComplete(() => Go(sceneName));
        }
        else Go(sceneName);
    }

    private static void Go(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    // ── Tiện ích test: chuột phải vào component trong Inspector ──────
    [ContextMenu("Xóa tiến độ")]
    private void ResetProgress()
    {
        LevelProgress.ResetAll();
        foreach (LevelButton b in levelButtons) if (b != null) b.Refresh();
        RefreshTotalStars();
    }

    [ContextMenu("Mở khóa tất cả (test)")]
    private void UnlockAll()
    {
        for (int i = 1; i <= levelButtons.Length; i++) LevelProgress.SaveStars(i, LevelProgress.MaxStars);
        foreach (LevelButton b in levelButtons) if (b != null) b.Refresh();
        RefreshTotalStars();
    }
}
