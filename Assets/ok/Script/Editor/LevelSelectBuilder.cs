#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Tools > Level Select > Tạo Scene LevelSelect
// Tự dựng scene Assets/Scenes/LevelSelect.unity (nền, tiêu đề, danh sách màn cuộn được, nút Quay lại),
// nối sẵn vào LevelSelectUI, đăng ký Build Settings, và đổi nút "Bắt đầu" ở MainMenu để mở LevelSelect.
// Chạy lại được: sẽ hỏi trước khi ghi đè scene LevelSelect cũ.
public class LevelSelectBuilder : EditorWindow
{
    private const string ScenePath = "Assets/Scenes/LevelSelect.unity";
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    private const string DefaultBattlePath = "Assets/ok/0 (1).unity";
    private const string DefaultBackgroundPath = "Assets/ok/Sprites/Background.png";
    private const string LevelSceneName = "LevelSelect";

    private SceneAsset battleScene;
    private Sprite background;
    private TMP_FontAsset font;
    private int levelCount = 12;
    private int columns = 4;
    private bool linkMainMenu = true;

    [MenuItem("Tools/Level Select/Tạo Scene LevelSelect")]
    public static void Open()
    {
        var w = GetWindow<LevelSelectBuilder>("Level Select Builder");
        w.minSize = new Vector2(460, 420);
    }

    [MenuItem("Tools/Level Select/Xóa tiến độ màn chơi")]
    private static void ResetProgress()
    {
        if (!EditorUtility.DisplayDialog("Xóa tiến độ?", "Xóa toàn bộ sao đã lưu của các màn chơi?", "Xóa", "Hủy")) return;
        LevelProgress.ResetAll();
    }

    private void OnEnable()
    {
        if (battleScene == null) battleScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(DefaultBattlePath);
        if (background == null) background = AssetDatabase.LoadAssetAtPath<Sprite>(DefaultBackgroundPath);
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Tạo màn hình Chọn màn", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        battleScene = (SceneAsset)EditorGUILayout.ObjectField(
            new GUIContent("Scene trận đấu", "Scene sẽ mở khi bấm vào một màn"),
            battleScene, typeof(SceneAsset), false);
        levelCount = Mathf.Clamp(EditorGUILayout.IntField("Số màn", levelCount), 1, 100);
        columns = Mathf.Clamp(EditorGUILayout.IntField("Số cột", columns), 1, 6);
        background = (Sprite)EditorGUILayout.ObjectField("Ảnh nền", background, typeof(Sprite), false);
        font = (TMP_FontAsset)EditorGUILayout.ObjectField(
            new GUIContent("Font (tùy chọn)", "Để trống = font TMP mặc định. Chọn font có đủ dấu tiếng Việt."),
            font, typeof(TMP_FontAsset), false);
        linkMainMenu = EditorGUILayout.ToggleLeft("Nối nút \"Bắt đầu\" của MainMenu sang LevelSelect", linkMainMenu);

        EditorGUILayout.Space(6);
        EditorGUILayout.HelpBox(
            "Sẽ tạo " + ScenePath + " và cập nhật File > Build Settings:\n" +
            "  MainMenu, LevelSelect, scene trận đấu (theo thứ tự này).\n" +
            "Sẽ tự tạo ảnh ngôi sao (Sprites/Star.png) cạnh thư mục Script.\n" +
            "Nếu scene đang mở có thay đổi chưa lưu, Unity sẽ hỏi lưu trước.",
            MessageType.Info);

        using (new EditorGUI.DisabledScope(battleScene == null))
        {
            if (GUILayout.Button("Tạo Scene LevelSelect", GUILayout.Height(34))) Build();
        }
        if (battleScene == null) EditorGUILayout.HelpBox("Hãy chọn scene trận đấu.", MessageType.Warning);
    }

    // ═════════════════════════════════════════════════════════════════
    private void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog("Ghi đè LevelSelect?", ScenePath + " đã tồn tại. Tạo lại và ghi đè?", "Ghi đè", "Hủy"))
            return;

        string battlePath = AssetDatabase.GetAssetPath(battleScene);
        string battleName = Path.GetFileNameWithoutExtension(battlePath);
        Sprite starSprite = GetOrCreateStarSprite();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ── Camera + EventSystem (dự án dùng Input Manager cũ) ──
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
        shade.color = new Color(0f, 0f, 0f, 0.45f);
        shade.raycastTarget = false;

        // ── Tiêu đề + tổng số sao ──
        TextMeshProUGUI title = NewText("Title", canvasTf, "CHỌN MÀN", 96, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
        title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        title.rectTransform.pivot = new Vector2(0.5f, 1f);
        title.rectTransform.anchoredPosition = new Vector2(0f, -40f);
        title.rectTransform.sizeDelta = new Vector2(1000f, 130f);

        TextMeshProUGUI totalStars = NewText("TotalStars", canvasTf, "Sao: 0/0", 48, TextAlignmentOptions.Right,
            new Color(1f, 0.82f, 0.2f), FontStyles.Bold);
        totalStars.rectTransform.anchorMin = totalStars.rectTransform.anchorMax = new Vector2(1f, 1f);
        totalStars.rectTransform.pivot = new Vector2(1f, 1f);
        totalStars.rectTransform.anchoredPosition = new Vector2(-80f, -70f);
        totalStars.rectTransform.sizeDelta = new Vector2(500f, 80f);

        // ── Danh sách màn (ScrollRect) ──
        const float listW = 1500f, listH = 700f, pad = 30f, space = 40f;
        float cellW = Mathf.Min(320f, (listW - pad * 2f - space * (columns - 1)) / columns);
        float cellH = cellW * 0.78f;

        RectTransform list = NewRect("LevelList", canvasTf);
        list.anchorMin = list.anchorMax = new Vector2(0.5f, 0.5f);
        list.pivot = new Vector2(0.5f, 0.5f);
        list.anchoredPosition = new Vector2(0f, -40f);
        list.sizeDelta = new Vector2(listW, listH);

        RectTransform viewport = NewRect("Viewport", list);
        Stretch(viewport);
        var vpImg = viewport.gameObject.AddComponent<Image>();
        vpImg.color = new Color(0f, 0f, 0f, 0f);            // trong suốt nhưng vẫn nhận kéo chuột
        viewport.gameObject.AddComponent<RectMask2D>();

        RectTransform content = NewRect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, 0f);
        var grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.padding = new RectOffset((int)pad, (int)pad, (int)pad, (int)pad);
        grid.cellSize = new Vector2(cellW, cellH);
        grid.spacing = new Vector2(space, space);
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = list.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        var levelButtons = new List<LevelButton>();
        for (int i = 1; i <= levelCount; i++)
            levelButtons.Add(NewLevelButton(i, content, starSprite));

        // ── Nút Quay lại ──
        Button back = NewButton("BackButton", canvasTf, "Quay lại");
        var backRt = (RectTransform)back.transform;
        backRt.anchorMin = backRt.anchorMax = new Vector2(0f, 0f);
        backRt.pivot = new Vector2(0f, 0f);
        backRt.anchoredPosition = new Vector2(80f, 60f);
        backRt.sizeDelta = new Vector2(320f, 84f);

        // ── LevelSelectManager: nối tất cả lại ──
        var mgr = new GameObject("LevelSelectManager");
        var ui = mgr.AddComponent<LevelSelectUI>();

        var so = new SerializedObject(ui);
        so.FindProperty("battleSceneName").stringValue = battleName;
        so.FindProperty("mainMenuSceneName").stringValue = "MainMenu";
        so.FindProperty("rootGroup").objectReferenceValue = canvasGo.GetComponent<CanvasGroup>();
        so.FindProperty("totalStarsText").objectReferenceValue = totalStars;
        SerializedProperty arr = so.FindProperty("levelButtons");
        arr.arraySize = levelButtons.Count;
        for (int i = 0; i < levelButtons.Count; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = levelButtons[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEditor.Events.UnityEventTools.AddPersistentListener(back.onClick, ui.BackToMenu);

        // ── Lưu scene + Build Settings + nối MainMenu ──
        EditorSceneManager.SaveScene(scene, ScenePath);
        RegisterBuildScenes(battlePath);
        AssetDatabase.Refresh();

        string linkNote = "";
        if (linkMainMenu)
        {
            bool ok = LinkMainMenu();
            linkNote = ok ? "\n\nĐã nối nút \"Bắt đầu\" ở MainMenu sang LevelSelect."
                          : "\n\nKHÔNG nối được MainMenu (không thấy scene hoặc MainMenuUI). Tự đổi \"Battle Scene Name\" của MainMenuUI thành LevelSelect.";
        }

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Selection.activeGameObject = GameObject.Find("LevelSelectManager");
        EditorUtility.DisplayDialog("Xong",
            "Đã tạo " + ScenePath + " với " + levelCount + " màn.\n\nBuild Settings:\n  MainMenu\n  LevelSelect\n  " + battleName +
            linkNote + "\n\nBấm Play (từ MainMenu) để thử. Màn 1 luôn mở; thắng một màn thì màn kế tiếp mở khóa.", "OK");
    }

    // ── Một ô màn chơi ───────────────────────────────────────────────
    private LevelButton NewLevelButton(int index, Transform parent, Sprite starSprite)
    {
        Button btn = NewButton("Level_" + index, parent, index.ToString());
        var rt = (RectTransform)btn.transform;

        // Số màn: chiếm phần trên của ô
        TextMeshProUGUI number = btn.GetComponentInChildren<TextMeshProUGUI>();
        number.name = "Number";
        number.fontSize = 100;
        number.rectTransform.anchorMin = new Vector2(0f, 0.32f);
        number.rectTransform.anchorMax = new Vector2(1f, 1f);
        number.rectTransform.offsetMin = number.rectTransform.offsetMax = Vector2.zero;

        // Hàng 3 sao
        RectTransform starRow = NewRect("Stars", rt);
        starRow.anchorMin = new Vector2(0.1f, 0.06f);
        starRow.anchorMax = new Vector2(0.9f, 0.34f);
        starRow.offsetMin = starRow.offsetMax = Vector2.zero;
        var hl = starRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 8f;
        hl.childAlignment = TextAnchor.MiddleCenter;
        hl.childControlWidth = hl.childControlHeight = true;
        hl.childForceExpandWidth = hl.childForceExpandHeight = true;

        var starImgs = new Image[LevelProgress.MaxStars];
        for (int s = 0; s < starImgs.Length; s++)
        {
            RectTransform sRt = NewRect("Star" + (s + 1), starRow);
            var img = sRt.gameObject.AddComponent<Image>();
            img.sprite = starSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            starImgs[s] = img;
        }

        // Lớp khóa
        RectTransform lockRt = NewRect("Lock", rt);
        Stretch(lockRt);
        var lockImg = lockRt.gameObject.AddComponent<Image>();
        lockImg.sprite = UiSprite("UI/Skin/UISprite.psd");
        lockImg.type = Image.Type.Sliced;
        lockImg.color = new Color(0f, 0f, 0f, 0.7f);
        lockImg.raycastTarget = false;
        TextMeshProUGUI lockText = NewText("Label", lockRt, "KHÓA", 44, TextAlignmentOptions.Center,
            new Color(1f, 1f, 1f, 0.8f), FontStyles.Bold);
        Stretch(lockText.rectTransform);

        var lb = btn.gameObject.AddComponent<LevelButton>();
        var so = new SerializedObject(lb);
        so.FindProperty("button").objectReferenceValue = btn;
        so.FindProperty("numberText").objectReferenceValue = number;
        so.FindProperty("lockOverlay").objectReferenceValue = lockRt.gameObject;
        SerializedProperty arr = so.FindProperty("stars");
        arr.arraySize = starImgs.Length;
        for (int s = 0; s < starImgs.Length; s++)
            arr.GetArrayElementAtIndex(s).objectReferenceValue = starImgs[s];
        so.ApplyModifiedPropertiesWithoutUndo();
        return lb;
    }

    // ── Build Settings: MainMenu, LevelSelect, trận đấu, rồi các scene khác ──
    private static void RegisterBuildScenes(string battlePath)
    {
        var rest = EditorBuildSettings.scenes
            .Where(s => s.path != ScenePath && s.path != battlePath && s.path != MainMenuPath)
            .ToList();

        var ordered = new List<EditorBuildSettingsScene>();
        if (File.Exists(MainMenuPath)) ordered.Add(new EditorBuildSettingsScene(MainMenuPath, true));
        ordered.Add(new EditorBuildSettingsScene(ScenePath, true));
        ordered.Add(new EditorBuildSettingsScene(battlePath, true));
        ordered.AddRange(rest);
        EditorBuildSettings.scenes = ordered.ToArray();
    }

    // ── Đổi MainMenuUI.battleSceneName (nút "Bắt đầu") thành LevelSelect ──
    private static bool LinkMainMenu()
    {
        if (!File.Exists(MainMenuPath)) return false;
        var scene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
        var menu = Object.FindObjectOfType<MainMenuUI>();
        if (menu == null) return false;

        var so = new SerializedObject(menu);
        SerializedProperty p = so.FindProperty("battleSceneName");
        if (p == null) return false;
        p.stringValue = LevelSceneName;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return true;
    }

    // ── Ngôi sao: tự vẽ thành PNG cạnh thư mục Script (copy thư mục đi đâu cũng chạy) ──
    private static Sprite GetOrCreateStarSprite()
    {
        string root = "Assets";
        string[] guids = AssetDatabase.FindAssets("LevelSelectBuilder t:MonoScript");
        if (guids.Length > 0)
        {
            string scriptPath = AssetDatabase.GUIDToAssetPath(guids[0]);                 // X/Script/Editor/LevelSelectBuilder.cs
            root = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(scriptPath))).Replace('\\', '/');
        }
        string dir = root + "/Sprites";
        string path = dir + "/Star.png";

        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;

        Directory.CreateDirectory(dir);

        const int size = 128, sub = 4;
        var poly = new Vector2[10];
        float c = size / 2f, outer = size * 0.48f, inner = outer * 0.40f;
        for (int i = 0; i < 10; i++)
        {
            float ang = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float r = i % 2 == 0 ? outer : inner;
            poly[i] = new Vector2(c + Mathf.Cos(ang) * r, c + Mathf.Sin(ang) * r - size * 0.02f);
        }

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int hit = 0;
                for (int sy = 0; sy < sub; sy++)
                    for (int sx = 0; sx < sub; sx++)
                        if (InPolygon(poly, x + (sx + 0.5f) / sub, y + (sy + 0.5f) / sub)) hit++;
                byte a = (byte)Mathf.RoundToInt(255f * hit / (sub * sub));
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static bool InPolygon(Vector2[] poly, float px, float py)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if ((poly[i].y > py) != (poly[j].y > py) &&
                px < (poly[j].x - poly[i].x) * (py - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                inside = !inside;
        }
        return inside;
    }

    // ── Hàm dựng UI nhỏ (cùng kiểu với MainMenuBuilder) ──────────────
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

    private TextMeshProUGUI NewText(string name, Transform parent, string text, float size,
        TextAlignmentOptions align, Color color, FontStyles style)
    {
        RectTransform rt = NewRect(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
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
        cb.disabledColor = new Color(0.14f, 0.16f, 0.24f, 0.55f);
        cb.fadeDuration = 0.08f;
        btn.colors = cb;

        TextMeshProUGUI txt = NewText("Label", rt, label, 40, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
        Stretch(txt.rectTransform);

        rt.gameObject.AddComponent<UIButtonFeel>();
        return btn;
    }

    private static Sprite UiSprite(string path) => AssetDatabase.GetBuiltinExtraResource<Sprite>(path);
}
#endif
