using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Gắn vào một Button: bấm thì mờ dần rồi chuyển sang scene khác (dùng cho nút "Xây bộ bài" ở MainMenu).
// Tự nối onClick lúc chạy nên không cần kéo thả sự kiện.
[RequireComponent(typeof(Button))]
public class SceneLoadButton : MonoBehaviour
{
    [Tooltip("Tên scene cần mở. Scene này PHẢI nằm trong File > Build Settings.")]
    [SerializeField] private string sceneName = "DeckBuilder";
    [Tooltip("CanvasGroup để mờ dần khi chuyển scene (có thể để trống)")]
    [SerializeField] private CanvasGroup fadeGroup;
    [SerializeField] private float fadeTime = 0.35f;

    private bool loading;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(Load);
    }

    public void Load()
    {
        if (loading) return;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"[SceneLoadButton] Không tải được scene '{sceneName}'. " +
                           "Hãy thêm scene vào File > Build Settings (Tools > Deck Builder làm việc này giúp bạn).");
            return;
        }

        loading = true;
        if (fadeGroup != null)
        {
            fadeGroup.interactable = false;
            fadeGroup.DOFade(0f, fadeTime).SetUpdate(true).OnComplete(Go);
        }
        else Go();
    }

    private void Go()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}
