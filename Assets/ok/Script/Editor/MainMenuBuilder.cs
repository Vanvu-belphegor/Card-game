#if UNITY_EDITOR
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Tools > Main Menu > Tạo Scene MainMenu
// Tự dựng scene Assets/Scenes/MainMenu.unity (nền, tên game, 4 nút, bảng Cài đặt), nối sẵn mọi nút
// vào MainMenuUI, rồi đăng ký Build Settings: MainMenu = 0, scene trận đấu = 1.
// Chạy lại được: sẽ hỏi trước khi ghi đè scene MainMenu cũ.
public class MainMenuBuilder : EditorWindow
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string DefaultBattlePath = "Assets/ok/0 (1).unity";
    private const string DefaultBackgroundPath = "Assets/ok/Sprites/Background.png";

    private SceneAsset battleScene;
    private Sprite background;
    private TMP_FontAsset font;
    private string gameTitle = "CARD GAME";

    [MenuItem("Tools/Main Menu/Tạo Scene MainMenu")]
    public static void Open()
    {
        var w = GetWindow<MainMenuBuilder>("Main Menu Builder");
        w.minSize = new Vector2(440, 330);
    }

    private void OnEnable()
    {
        if (battleScene == null) battleScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(DefaultBattlePath);
        if (background == null) background = AssetDatabase.LoadAssetAtPath<Sprite>(DefaultBackgroundPath);
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Tạo màn hình khởi đầu", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        battleScene = (SceneAsset)EditorGUILayout.ObjectField(
            new GUIContent("Scene trận đấu", "Scene chứa GameFlowSystem (hiện tại là \"0 (1)\")"),
            battleScene, typeof(SceneAsset), false);
        gameTitle = EditorGUILayout.TextField("Tên game", gameTitle);
        background = (Sprite)EditorGUILayout.ObjectField("Ảnh nền", background, typeof(Sprite), false);
        font = (TMP_FontAsset)EditorGUILayout.ObjectField(
            new GUIContent("Font (tùy chọn)", "Để trống = font TMP mặc định. Chọn font có đủ dấu tiếng Việt."),
            font, typeof(TMP_FontAsset), false);

        EditorGUILayout.Space(6);
        EditorGUILayout.HelpBox(
            "Sẽ tạo " + ScenePath + " và cập nhật File > Build Settings:\n" +
            "  0 = MainMenu,  1 = scene trận đấu.\n" +
            "Nếu scene đang mở có thay đổi chưa lưu, Unity sẽ hỏi lưu trước.",
            MessageType.Info);

        using (new EditorGUI.DisabledScope(battleScene == null))
        {
            if (GUILayout.Button("Tạo Scene MainMenu", GUILayout.Height(34))) Build();
        }
        if (battleScene == null)
            EditorGUILayout.HelpBox("Hãy chọn scene trận đấu.", MessageType.Warning);
    }

    // ═════════════════════════════════════════════════════════════════
    private void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog("Ghi đè MainMenu?", ScenePath + " đã tồn tại. Tạo lại và ghi đè?", "Ghi đè", "Hủy"))
            return;

        string battlePath = AssetDatabase.GetAssetPath(battleScene);
        string battleName = Path.GetFileNameWithoutExtension(battlePath);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ── Camera + EventSystem (dự án dùng Input Manager cũ nên dùng StandaloneInputModule) ──
        var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.06f, 0.07f, 0.10f);
        cam.orthographic = true;

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        // ── Canvas 1920x1080 ──
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        Transform canvasTf = canvasGo.transform;

        // ── Nền ──
        RectTransform bgRt = NewRect("Background", canvasTf);
        Stretch(bgRt);
        var bg = bgRt.gameObject.AddComponent<Image>();
        bg.sprite = background;
        bg.color = background != null ? Color.white : new Color(0.10f, 0.12f, 0.18f);
        bg.raycastTarget = false;

        RectTransform shadeRt = NewRect("Shade", canvasTf);
        Stretch(shadeRt);
        var shade = shadeRt.gameObject.AddComponent<Image>();
        shade.color = new Color(0f, 0f, 0f, 0.35f);   // làm tối nền cho chữ dễ đọc
        shade.raycastTarget = false;

        // ── Tên game ──
        TextMeshProUGUI title = NewText("GameTitle", canvasTf, gameTitle, 110, TextAlignmentOptions.Left, Color.white, FontStyles.Bold);
        title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        title.rectTransform.pivot = new Vector2(0f, 0.5f);
        title.rectTransform.anchoredPosition = new Vector2(160f, 290f);
        title.rectTransform.sizeDelta = new Vector2(1100f, 160f);

        // ── Các nút ──
        RectTransform menu = NewRect("MenuPanel", canvasTf);
        menu.anchorMin = menu.anchorMax = new Vector2(0f, 0.5f);
        menu.pivot = new Vector2(0f, 0.5f);
        menu.anchoredPosition = new Vector2(160f, -70f);
        menu.sizeDelta = new Vector2(480f, 4 * 84f + 3 * 18f);
        var vlg = menu.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 18f;
        vlg.childControlWidth = vlg.childControlHeight = true;
        vlg.childForceExpandWidth = vlg.childForceExpandHeight = true;

        Button newGame = NewButton("NewGameButton", menu, "Bắt đầu");
        Button cont = NewButton("ContinueButton", menu, "Tiếp tục (sắp có)");
        Button settings = NewButton("SettingsButton", menu, "Cài đặt");
        Button exit = NewButton("ExitButton", menu, "Thoát");
        cont.interactable = false;
        cont.GetComponentInChildren<TextMeshProUGUI>().color = new Color(1f, 1f, 1f, 0.45f);

        // ── Bảng Cài đặt ──
        RectTransform overlay = NewRect("SettingsPanel", canvasTf);
        Stretch(overlay);
        var dim = overlay.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.65f);      // vẫn nhận chuột để chặn bấm xuyên xuống menu

        RectTransform win = NewRect("Window", overlay);
        win.anchorMin = win.anchorMax = new Vector2(0.5f, 0.5f);
        win.pivot = new Vector2(0.5f, 0.5f);
        win.sizeDelta = new Vector2(720f, 470f);
        var winImg = win.gameObject.AddComponent<Image>();
        winImg.sprite = UiSprite("UI/Skin/UISprite.psd");
        winImg.type = Image.Type.Sliced;
        winImg.color = new Color(0.10f, 0.12f, 0.18f, 0.98f);
        var wv = win.gameObject.AddComponent<VerticalLayoutGroup>();
        wv.padding = new RectOffset(48, 48, 36, 36);
        wv.spacing = 28f;
        wv.childControlWidth = wv.childControlHeight = true;
        wv.childForceExpandWidth = true;
        wv.childForceExpandHeight = false;

        TextMeshProUGUI winTitle = NewText("Title", win, "Cài đặt", 56, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
        SetLayout(winTitle.gameObject, -1, 76);

        // Hàng âm lượng
        RectTransform volRow = NewRect("VolumeRow", win);
        var vh = volRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        vh.spacing = 24f;
        vh.childControlWidth = vh.childControlHeight = true;
        vh.childForceExpandWidth = false;
        vh.childForceExpandHeight = true;
        SetLayout(volRow.gameObject, -1, 54);
        TextMeshProUGUI volLabel = NewText("Label", volRow, "Âm lượng", 36, TextAlignmentOptions.Left, Color.white, FontStyles.Normal);
        SetLayout(volLabel.gameObject, 220, -1);

        GameObject sliderGo = DefaultControls.CreateSlider(UiResources());
        sliderGo.name = "VolumeSlider";
        sliderGo.transform.SetParent(volRow, false);
        var slider = sliderGo.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        SetLayout(sliderGo, -1, 40, 1);

        // Toàn màn hình
        GameObject toggleGo = DefaultControls.CreateToggle(UiResources());
        toggleGo.name = "FullscreenToggle";
        toggleGo.transform.SetParent(win, false);
        var toggle = toggleGo.GetComponent<Toggle>();
        toggle.isOn = true;
        SetLayout(toggleGo, -1, 54);

        var bgRect = (RectTransform)toggleGo.transform.Find("Background");
        bgRect.sizeDelta = new Vector2(40f, 40f);
        bgRect.anchoredPosition = new Vector2(20f, -27f);
        Transform label = toggleGo.transform.Find("Label");
        Object.DestroyImmediate(label.GetComponent<Text>());           // bỏ Text cũ, dùng TMP để có tiếng Việt
        var toggleText = label.gameObject.AddComponent<TextMeshProUGUI>();
        ApplyFont(toggleText);
        toggleText.text = "Toàn màn hình";
        toggleText.fontSize = 36;
        toggleText.color = Color.white;
        toggleText.alignment = TextAlignmentOptions.Left;
        var labelRt = (RectTransform)label;
        labelRt.offsetMin = new Vector2(64f, 0f);
        labelRt.offsetMax = new Vector2(0f, 0f);

        Button close = NewButton("CloseSettingsButton", win, "Đóng");
        SetLayout(close.gameObject, -1, 76);

        overlay.gameObject.SetActive(false);

        // ── MainMenuManager: nối tất cả lại ──
        var mgr = new GameObject("MainMenuManager");
        var ui = mgr.AddComponent<MainMenuUI>();

        var so = new SerializedObject(ui);
        so.FindProperty("battleSceneName").stringValue = battleName;
        so.FindProperty("rootGroup").objectReferenceValue = canvasGo.GetComponent<CanvasGroup>();
        so.FindProperty("settingsPanel").objectReferenceValue = overlay.gameObject;
        so.FindProperty("volumeSlider").objectReferenceValue = slider;
        so.FindProperty("fullscreenToggle").objectReferenceValue = toggle;
        so.FindProperty("continueButton").objectReferenceValue = cont;
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(newGame.onClick, ui.NewGame);
        UnityEventTools.AddPersistentListener(settings.onClick, ui.OpenSettings);
        UnityEventTools.AddPersistentListener(exit.onClick, ui.ExitGame);
        UnityEventTools.AddPersistentListener(close.onClick, ui.CloseSettings);
        UnityEventTools.AddPersistentListener(slider.onValueChanged, ui.OnVolumeChanged);
        UnityEventTools.AddPersistentListener(toggle.onValueChanged, ui.OnFullscreenChanged);

        // ── Lưu scene + Build Settings ──
        EditorSceneManager.SaveScene(scene, ScenePath);
        RegisterBuildScenes(battlePath);
        AssetDatabase.Refresh();

        Selection.activeGameObject = mgr;
        EditorUtility.DisplayDialog("Xong",
            "Đã tạo " + ScenePath + "\n\nBuild Settings:\n  0 = MainMenu\n  1 = " + battleName +
            "\n\nBấm Play để thử. Muốn đổi ảnh nền thì chọn Background trong Hierarchy và thay Source Image.", "OK");
    }

    private static void RegisterBuildScenes(string battlePath)
    {
        var list = EditorBuildSettings.scenes
            .Where(s => s.path != ScenePath && s.path != battlePath)
            .ToList();
        list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        list.Insert(1, new EditorBuildSettingsScene(battlePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    // ── Hàm dựng UI nhỏ ──────────────────────────────────────────────
    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void SetLayout(GameObject go, float prefW, float prefH, float flexW = -1)
    {
        var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
        if (prefW >= 0) le.preferredWidth = prefW;
        if (prefH >= 0) le.preferredHeight = prefH;
        if (flexW >= 0) le.flexibleWidth = flexW;
    }

    private void ApplyFont(TextMeshProUGUI t)
    {
        if (font != null) t.font = font;
    }

    private TextMeshProUGUI NewText(string name, Transform parent, string text, float size,
        TextAlignmentOptions align, Color color, FontStyles style)
    {
        RectTransform rt = NewRect(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        ApplyFont(t);
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.fontStyle = style;
        t.raycastTarget = false;
        t.enableWordWrapping = false;
        return t;
    }

    private Button NewButton(string name, Transform parent, string label)
    {
        RectTransform rt = NewRect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = UiSprite("UI/Skin/UISprite.psd");
        img.type = Image.Type.Sliced;
        img.color = Color.white;

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var cb = btn.colors;
        cb.normalColor = new Color(0.14f, 0.16f, 0.24f, 0.95f);
        cb.highlightedColor = new Color(0.28f, 0.36f, 0.60f, 1f);
        cb.selectedColor = cb.normalColor;
        cb.pressedColor = new Color(0.10f, 0.12f, 0.20f, 1f);
        cb.disabledColor = new Color(0.14f, 0.16f, 0.24f, 0.45f);
        cb.fadeDuration = 0.08f;
        btn.colors = cb;

        TextMeshProUGUI txt = NewText("Label", rt, label, 40, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
        Stretch(txt.rectTransform);

        rt.gameObject.AddComponent<UIButtonFeel>();
        return btn;
    }

    private static Sprite UiSprite(string path) => AssetDatabase.GetBuiltinExtraResource<Sprite>(path);

    private static DefaultControls.Resources UiResources()
    {
        return new DefaultControls.Resources
        {
            standard = UiSprite("UI/Skin/UISprite.psd"),
            background = UiSprite("UI/Skin/Background.psd"),
            inputField = UiSprite("UI/Skin/InputFieldBackground.psd"),
            knob = UiSprite("UI/Skin/Knob.psd"),
            checkmark = UiSprite("UI/Skin/Checkmark.psd"),
            dropdown = UiSprite("UI/Skin/DropdownArrow.psd"),
            mask = UiSprite("UI/Skin/UIMask.psd")
        };
    }
}
#endif
