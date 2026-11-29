using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Điều khiển Scene MainMenu: Bắt đầu / Tiếp tục (chưa làm) / Cài đặt / Thoát.
// Thường không cần tự gắn: Tools > Main Menu > Tạo Scene MainMenu sẽ dựng sẵn và nối mọi nút.
public class MainMenuUI : MonoBehaviour
{
    private const string VolumeKey = "Menu.Volume";

    [Header("Scene")]
    [Tooltip("Tên scene trận đấu. Scene này PHẢI nằm trong File > Build Settings.")]
    [SerializeField] private string battleSceneName = "Battle";

    [Header("Giao diện")]
    [Tooltip("CanvasGroup của cả menu, dùng để mờ dần khi vào/ra")]
    [SerializeField] private CanvasGroup rootGroup;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private Button continueButton;
    [SerializeField] private float fadeTime = 0.35f;

    private bool loading;

    // Áp âm lượng đã lưu ngay khi game mở (kể cả khi không qua scene MainMenu)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySavedVolume()
    {
        AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
    }

    private void Start()
    {
        Time.timeScale = 1f;

        float volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
        AudioListener.volume = volume;
        if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(volume);
        if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
        if (settingsPanel != null) settingsPanel.SetActive(false);

        // Chưa có hệ thống lưu game
        if (continueButton != null) continueButton.interactable = false;

        if (rootGroup != null)
        {
            rootGroup.alpha = 0f;
            rootGroup.DOFade(1f, fadeTime).SetUpdate(true);
        }
    }

    private void Update()
    {
        if (settingsPanel != null && settingsPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape))
            CloseSettings();
    }

    // ── Gắn vào OnClick của Button ───────────────────────────────────
    public void NewGame()
    {
        if (loading) return;
        if (!Application.CanStreamedLevelBeLoaded(battleSceneName))
        {
            Debug.LogError($"[MainMenu] Không tải được scene '{battleSceneName}'. " +
                           "Hãy thêm scene trận đấu vào File > Build Settings và kiểm tra lại tên.");
            return;
        }

        loading = true;
        if (rootGroup != null)
        {
            rootGroup.interactable = false;
            rootGroup.DOFade(0f, fadeTime).SetUpdate(true).OnComplete(LoadBattle);
        }
        else LoadBattle();
    }

    private void LoadBattle()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(battleSceneName);
    }

    public void OpenSettings()
    {
        if (settingsPanel == null) return;
        settingsPanel.SetActive(true);
        Transform t = settingsPanel.transform;
        t.DOKill();
        t.localScale = Vector3.one * 0.92f;
        t.DOScale(1f, 0.18f).SetEase(Ease.OutBack).SetUpdate(true);
    }

    public void CloseSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void OnVolumeChanged(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(VolumeKey, value);
    }

    public void OnFullscreenChanged(bool on)
    {
        Screen.fullScreen = on;
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
