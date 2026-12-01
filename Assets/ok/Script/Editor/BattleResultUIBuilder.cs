#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Tools > Battle Result > Tạo Victory-Defeat UI
// Mở scene trận đấu (có GameFlowSystem) rồi chạy: tự dựng bảng Thắng/Thua, thêm BattleResultUI + LevelNav,
// nối sẵn các nút (Màn tiếp / Chơi lại / Chọn màn / Menu). Chạy lại được: hỏi trước khi thay bảng cũ.
public class BattleResultUIBuilder : EditorWindow
{
    private const string RootName = "BattleResultUI";
    private const string StarPath = "Assets/ok/Sprites/Star.png";   // do LevelSelectBuilder tạo

    private TMP_FontAsset font;

    [MenuItem("Tools/Battle Result/Tạo Victory-Defeat UI")]
    public static void Open()
    {
        var w = GetWindow<BattleResultUIBuilder>("Battle Result UI Builder");
        w.minSize = new Vector2(440, 250);
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Tạo giao diện kết thúc trận", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);
        font = (TMP_FontAsset)EditorGUILayout.ObjectField(
            new GUIContent("Font (tùy chọn)", "Để trống = font TMP mặc định. Chọn font có đủ dấu tiếng Việt."),
            font, typeof(TMP_FontAsset), false);

        EditorGUILayout.Space(6);
        EditorGUILayout.HelpBox(
            "Hãy MỞ scene trận đấu (\"0 (1)\") trước. Công cụ sẽ thêm vào scene đang mở:\n" +
            "  • Canvas riêng (sortingOrder 100) chứa bảng Thắng/Thua\n" +
            "  • Object \"" + RootName + "\" gắn BattleResultUI + LevelNav\n" +
            "Bảng tự hiện khi GameFlowSystem báo Victory/Defeat, không cần nối UnityEvent.",
            MessageType.Info);

        if (GUILayout.Button("Dựng vào scene đang mở", GUILayout.Height(34))) Build();
    }

    private void Build()
    {
        if (FindObjectOfType<GameFlowSystem>() == null)
        {
            EditorUtility.DisplayDialog("Thiếu GameFlowSystem", "Scene đang mở không có GameFlowSystem. Hãy mở scene trận đấu.", "OK");
            return;
        }

        GameObject old = GameObject.Find(RootName);
        if (old != null)
        {
            if (!EditorUtility.DisplayDialog("Thay bảng cũ?", "Đã có \"" + RootName + "\" trong scene. Xóa và tạo lại?", "Tạo lại", "Hủy")) return;
            DestroyImmediate(old);
        }

        Sprite starSprite = AssetDatabase.LoadAssetAtPath<Sprite>(StarPath);
        if (starSprite == null)
        {
            starSprite = UiSprite("UI/Skin/Knob.psd");
            Debug.LogWarning("[BattleResultUI] Chưa có " + StarPath + " nên tạm dùng hình tròn. Chạy Tools > Level Select > Tạo Scene LevelSelect một lần để có ngôi sao.");
        }

        if (FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        // Object gốc luôn bật: chứa script + canvas
        var root = new GameObject(RootName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // ── Panel (ẩn/hiện) ──
        RectTransform panel = NewRect("Panel", root.transform);
        Stretch(panel);
        var dim = panel.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.7f);              // chặn bấm xuyên xuống bàn chơi
        var group = panel.gameObject.AddComponent<CanvasGroup>();

        RectTransform win = NewRect("Window", panel);
        win.anchorMin = win.anchorMax = win.pivot = new Vector2(0.5f, 0.5f);
        win.sizeDelta = new Vector2(860f, 760f);
        var winImg = win.gameObject.AddComponent<Image>();
        winImg.sprite = UiSprite("UI/Skin/UISprite.psd");
        winImg.type = Image.Type.Sliced;
        winImg.color = new Color(0.10f, 0.12f, 0.18f, 0.98f);
        var v = win.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(48, 48, 36, 36);
        v.spacing = 16f;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        TextMeshProUGUI stage = NewText("StageText", win, "MÀN 01 — HOÀN THÀNH", 34, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.7f), FontStyles.Normal);
        SetLayout(stage.gameObject, -1, 44);
        TextMeshProUGUI title = NewText("TitleText", win, "CHIẾN THẮNG", 88, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
        SetLayout(title.gameObject, -1, 112);

        // Hàng sao
        RectTransform starRow = NewRect("Stars", win);
        var h = starRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 24f;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = h.childControlHeight = false;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        SetLayout(starRow.gameObject, -1, 130);
        var stars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            RectTransform s = NewRect("Star" + (i + 1), starRow);
            s.sizeDelta = new Vector2(120f, 120f);
            stars[i] = s.gameObject.AddComponent<Image>();
            stars[i].sprite = starSprite;
            stars[i].raycastTarget = false;
        }

        TextMeshProUGUI record = NewText("NewRecordText", win, "Kỷ lục mới!", 34, TextAlignmentOptions.Center, new Color(0.5f, 1f, 0.6f), FontStyles.Bold);
        SetLayout(record.gameObject, -1, 44);
        TextMeshProUGUI health = NewText("HealthText", win, "Máu còn lại:  80%", 40, TextAlignmentOptions.Center, Color.white, FontStyles.Normal);
        SetLayout(health.gameObject, -1, 54);
        TextMeshProUGUI turns = NewText("TurnsText", win, "Số lượt đã chơi:  5", 40, TextAlignmentOptions.Center, Color.white, FontStyles.Normal);
        SetLayout(turns.gameObject, -1, 54);

        // Hàng nút
        RectTransform btnRow = NewRect("Buttons", win);
        var bh = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        bh.spacing = 20f;
        bh.childControlWidth = bh.childControlHeight = true;
        bh.childForceExpandWidth = bh.childForceExpandHeight = true;
        SetLayout(btnRow.gameObject, -1, 88);
        Button next = NewButton("NextButton", btnRow, "Màn tiếp");
        Button retry = NewButton("RetryButton", btnRow, "Chơi lại");
        Button select = NewButton("LevelSelectButton", btnRow, "Chọn màn");

        Button menu = NewButton("MenuButton", win, "Về menu chính");
        SetLayout(menu.gameObject, -1, 72);

        // ── Script ──
        var ui = root.AddComponent<BattleResultUI>();
        var nav = root.AddComponent<LevelNav>();

        var so = new SerializedObject(ui);
        so.FindProperty("panel").objectReferenceValue = panel.gameObject;
        so.FindProperty("panelGroup").objectReferenceValue = group;
        so.FindProperty("window").objectReferenceValue = win;
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("stageText").objectReferenceValue = stage;
        so.FindProperty("healthText").objectReferenceValue = health;
        so.FindProperty("turnsText").objectReferenceValue = turns;
        so.FindProperty("newRecordText").objectReferenceValue = record;
        so.FindProperty("nextButton").objectReferenceValue = next;
        so.FindProperty("levelNav").objectReferenceValue = nav;
        SerializedProperty arr = so.FindProperty("starImages");
        arr.arraySize = 3;
        for (int i = 0; i < 3; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = stars[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(next.onClick, ui.NextLevel);
        UnityEventTools.AddPersistentListener(retry.onClick, ui.Retry);
        UnityEventTools.AddPersistentListener(select.onClick, ui.LevelSelect);
        UnityEventTools.AddPersistentListener(menu.onClick, ui.MainMenu);

        panel.gameObject.SetActive(false);

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = root;
        EditorUtility.DisplayDialog("Xong",
            "Đã dựng \"" + RootName + "\" và lưu scene.\n\nThử: Play, giết hết địch (Victory) hoặc để Hero chết (Defeat).\n" +
            "Muốn xem bảng trong Editor: chọn Panel trong Hierarchy và bật lên.", "OK");
    }

    // ── Hàm dựng UI nhỏ (cùng kiểu MainMenuBuilder) ──────────────────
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
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static void SetLayout(GameObject go, float prefW, float prefH)
    {
        var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
        if (prefW >= 0) le.preferredWidth = prefW;
        if (prefH >= 0) le.preferredHeight = prefH;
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
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var cb = btn.colors;
        cb.normalColor = new Color(0.14f, 0.16f, 0.24f, 0.95f);
        cb.highlightedColor = new Color(0.28f, 0.36f, 0.60f, 1f);
        cb.selectedColor = cb.normalColor;
        cb.pressedColor = new Color(0.10f, 0.12f, 0.20f, 1f);
        cb.fadeDuration = 0.08f;
        btn.colors = cb;

        TextMeshProUGUI txt = NewText("Label", rt, label, 38, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
        Stretch(txt.rectTransform);
        rt.gameObject.AddComponent<UIButtonFeel>();
        return btn;
    }

    private static Sprite UiSprite(string path) => AssetDatabase.GetBuiltinExtraResource<Sprite>(path);
}
#endif
