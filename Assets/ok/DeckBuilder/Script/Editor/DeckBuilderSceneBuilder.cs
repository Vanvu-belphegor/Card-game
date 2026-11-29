#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tools > Deck Builder > Mở cửa sổ
//   1) Cập nhật danh sách bài : quét mọi CardData, tạo/cập nhật Assets/Resources/DeckCollection.asset
//   2) Tạo Scene DeckBuilder  : dựng Assets/Scenes/DeckBuilder.unity, nối sẵn mọi nút, thêm vào Build Settings
//   3) Thêm nút vào MainMenu  : nhân bản nút "Bắt đầu" thành nút "Xây bộ bài" bấm để mở scene DeckBuilder
// Chạy lại được nhiều lần. Có nút "Làm tất cả" để chạy cả 3 bước.
public class DeckBuilderSceneBuilder : EditorWindow
{
    private const string ScenePath = "Assets/Scenes/DeckBuilder.unity";
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    private const string CollectionFolder = "Assets/Resources";
    private const string CollectionPath = "Assets/Resources/DeckCollection.asset";
    private const string DefaultHeroPath = "Assets/ok/Data/Heros/Hero.asset";
    private const string DefaultBackgroundPath = "Assets/ok/Sprites/Background.png";
    private const string MenuButtonName = "DeckBuilderButton";
    private const string DeckSceneName = "DeckBuilder";

    private HeroData hero;
    private Sprite background;
    private TMP_FontAsset font;

    [MenuItem("Tools/Deck Builder/Mở cửa sổ")]
    public static void Open()
    {
        var w = GetWindow<DeckBuilderSceneBuilder>("Deck Builder");
        w.minSize = new Vector2(460, 420);
    }

    [MenuItem("Tools/Deck Builder/Cập nhật danh sách bài")]
    private static void MenuUpdateCollection() => UpdateCollection(true);

    [MenuItem("Tools/Deck Builder/Thêm nút vào MainMenu")]
    private static void MenuAddButton() => AddMenuButton();

    private void OnEnable()
    {
        if (hero == null) hero = AssetDatabase.LoadAssetAtPath<HeroData>(DefaultHeroPath);
        if (hero == null)
        {
            string[] guids = AssetDatabase.FindAssets("t:HeroData");
            if (guids.Length > 0) hero = AssetDatabase.LoadAssetAtPath<HeroData>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
        if (background == null) background = AssetDatabase.LoadAssetAtPath<Sprite>(DefaultBackgroundPath);
        if (font == null) font = DetectMenuFont();
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Màn hình xây bộ bài", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        hero = (HeroData)EditorGUILayout.ObjectField(
            new GUIContent("Hero mặc định", "Bộ bài mặc định của Hero này được nạp khi người chơi chưa lưu bộ bài / bấm nút Mặc định"),
            hero, typeof(HeroData), false);
        background = (Sprite)EditorGUILayout.ObjectField("Ảnh nền", background, typeof(Sprite), false);
        font = (TMP_FontAsset)EditorGUILayout.ObjectField(
            new GUIContent("Font (tùy chọn)", "Tự lấy từ MainMenu nếu có. Để trống = font TMP mặc định. Cần font có dấu tiếng Việt."),
            font, typeof(TMP_FontAsset), false);

        EditorGUILayout.Space(6);
        EditorGUILayout.HelpBox(
            "Thứ tự: (1) cập nhật danh sách bài  →  (2) tạo scene  →  (3) thêm nút vào MainMenu.\n" +
            "Thêm lá bài mới sau này chỉ cần chạy lại bước (1).", MessageType.Info);

        if (GUILayout.Button("1) Cập nhật danh sách bài", GUILayout.Height(30))) UpdateCollection(true);
        using (new EditorGUI.DisabledScope(hero == null))
        {
            if (GUILayout.Button("2) Tạo Scene DeckBuilder", GUILayout.Height(30))) BuildScene();
        }
        if (GUILayout.Button("3) Thêm nút 'Xây bộ bài' vào MainMenu", GUILayout.Height(30))) AddMenuButton();

        EditorGUILayout.Space(8);
        using (new EditorGUI.DisabledScope(hero == null))
        {
            if (GUILayout.Button("Làm tất cả (1 → 2 → 3)", GUILayout.Height(38)))
            {
                if (BuildScene()) AddMenuButton();
            }
        }
        if (hero == null) EditorGUILayout.HelpBox("Hãy chọn Hero (HeroData) để lấy bộ bài mặc định.", MessageType.Warning);
    }

    // ═════════════════════════════════════════════════════════════════
    // 1) DeckCollection
    // ═════════════════════════════════════════════════════════════════
    public static DeckCollection UpdateCollection(bool showDialog)
    {
        // Lá ở thư mục nông hơn được ưu tiên: bản gốc thắng bản sao trong "New Folder"
        List<string> paths = AssetDatabase.FindAssets("t:CardData")
            .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
            .Where(p => p.StartsWith("Assets/"))
            .OrderBy(p => p.Count(ch => ch == '/'))
            .ThenBy(p => p, System.StringComparer.Ordinal)
            .ToList();

        List<CardData> cards = new();
        List<string> skipped = new();
        HashSet<string> seen = new();
        foreach (string p in paths)
        {
            CardData c = AssetDatabase.LoadAssetAtPath<CardData>(p);
            if (c == null) continue;
            if (seen.Add(c.name)) cards.Add(c);
            else skipped.Add(p);
        }

        if (!AssetDatabase.IsValidFolder(CollectionFolder)) AssetDatabase.CreateFolder("Assets", "Resources");

        DeckCollection collection = AssetDatabase.LoadAssetAtPath<DeckCollection>(CollectionPath);
        if (collection == null)
        {
            collection = ScriptableObject.CreateInstance<DeckCollection>();
            AssetDatabase.CreateAsset(collection, CollectionPath);
        }

        var so = new SerializedObject(collection);
        SerializedProperty list = so.FindProperty("cards");
        list.arraySize = cards.Count;
        for (int i = 0; i < cards.Count; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(collection);
        AssetDatabase.SaveAssets();

        string message = $"DeckCollection: {cards.Count} lá bài.";
        if (skipped.Count > 0)
            message += $"\nBỏ qua {skipped.Count} lá trùng TÊN (giữ bản ở thư mục nông hơn):\n  " + string.Join("\n  ", skipped);
        Debug.Log("[DeckBuilder] " + message, collection);
        if (showDialog) EditorUtility.DisplayDialog("Đã cập nhật danh sách bài", message + "\n\nLuật bộ bài (tối thiểu/tối đa/số bản) chỉnh ở " + CollectionPath, "OK");
        return collection;
    }

    // ═════════════════════════════════════════════════════════════════
    // 2) Scene DeckBuilder
    // ═════════════════════════════════════════════════════════════════
    private bool BuildScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        if (File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog("Ghi đè DeckBuilder?", ScenePath + " đã tồn tại. Tạo lại và ghi đè?", "Ghi đè", "Hủy"))
            return false;

        DeckCollection collection = UpdateCollection(false);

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

        var mgr = new GameObject("DeckBuilderManager");
        var ui = mgr.AddComponent<DeckBuilderUI>();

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
        shade.color = new Color(0f, 0f, 0f, 0.55f);
        shade.raycastTarget = false;

        // ── Thanh trên: nút Quay lại + tiêu đề ──
        RectTransform topBar = NewRect("TopBar", canvasTf);
        Place(topBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -110f), new Vector2(0f, 0f));

        Button back = NewButton("BackButton", topBar, "Quay lại", 34);
        Place((RectTransform)back.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, -35f), new Vector2(300f, 35f));

        TextMeshProUGUI title = NewText("Title", topBar, "XÂY BỘ BÀI", 64, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
        Stretch(title.rectTransform);

        // ── Bảng trái: bộ sưu tập ──
        RectTransform left = NewPanel("CollectionPanel", canvasTf);
        Place(left, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(40f, 40f), new Vector2(1340f, -130f));

        RectTransform manaRow = NewRect("ManaFilter", left);
        Place(manaRow, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -66f), new Vector2(-16f, -10f));
        ConfigureRow(manaRow);
        NewRowLabel(manaRow, "Mana");
        string[] manaLabels = { "Tất cả", "0", "1", "2", "3", "4", "5+" };
        var manaButtons = new List<Button>();
        for (int i = 0; i < manaLabels.Length; i++)
        {
            Button b = NewButton("Mana_" + manaLabels[i], manaRow, manaLabels[i], 28);
            SetLayout(b.gameObject, i == 0 ? 120 : 76, 48);
            UnityEventTools.AddIntPersistentListener(b.onClick, ui.SetManaFilter, DeckBuilderUI.ManaFilterValues[i]);
            manaButtons.Add(b);
        }

        RectTransform typeRow = NewRect("TypeFilter", left);
        Place(typeRow, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -130f), new Vector2(-16f, -74f));
        ConfigureRow(typeRow);
        NewRowLabel(typeRow, "Loại");
        string[] typeLabels = { "Tất cả", "Tấn công", "Kỹ năng", "Năng lực", "Khác" };
        float[] typeWidths = { 120, 160, 150, 150, 100 };
        var typeButtons = new List<Button>();
        for (int i = 0; i < typeLabels.Length; i++)
        {
            Button b = NewButton("Type_" + typeLabels[i], typeRow, typeLabels[i], 28);
            SetLayout(b.gameObject, typeWidths[i], 48);
            UnityEventTools.AddIntPersistentListener(b.onClick, ui.SetTypeFilter, DeckBuilderUI.TypeFilterValues[i]);
            typeButtons.Add(b);
        }

        // Lưới 4 cột x 2 hàng = 8 lá/trang (như bản tham khảo)
        RectTransform grid = NewRect("CardGrid", left);
        Place(grid, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -836f), new Vector2(-16f, -140f));
        var glg = grid.gameObject.AddComponent<GridLayoutGroup>();
        glg.cellSize = new Vector2(300f, 340f);
        glg.spacing = new Vector2(16f, 16f);
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = 4;
        glg.childAlignment = TextAnchor.UpperCenter;

        RectTransform pager = NewRect("Pager", left);
        Place(pager, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 6f), new Vector2(0f, 70f));
        var pagerLayout = pager.gameObject.AddComponent<HorizontalLayoutGroup>();
        pagerLayout.spacing = 20f;
        pagerLayout.childAlignment = TextAnchor.MiddleCenter;
        pagerLayout.childControlWidth = pagerLayout.childControlHeight = true;
        pagerLayout.childForceExpandWidth = pagerLayout.childForceExpandHeight = false;

        Button prev = NewButton("PrevButton", pager, "<", 34);
        SetLayout(prev.gameObject, 90, 56);
        TextMeshProUGUI pageText = NewText("PageText", pager, "1/1", 34, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
        SetLayout(pageText.gameObject, 160, 56);
        Button next = NewButton("NextButton", pager, ">", 34);
        SetLayout(next.gameObject, 90, 56);

        // ── Bảng phải: bộ bài ──
        RectTransform right = NewPanel("DeckPanel", canvasTf);
        Place(right, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-540f, 40f), new Vector2(-40f, -130f));

        TextMeshProUGUI header = NewText("DeckHeader", right, "Bộ bài", 34, TextAlignmentOptions.Left, Color.white, FontStyles.Bold);
        Place(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -80f), new Vector2(-20f, -14f));
        header.enableAutoSizing = true;
        header.fontSizeMin = 20f;
        header.fontSizeMax = 34f;

        TextMeshProUGUI status = NewText("StatusText", right, "", 24, TextAlignmentOptions.TopLeft, Color.white, FontStyles.Normal);
        Place(status.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -176f), new Vector2(-20f, -86f));
        status.enableWordWrapping = true;
        status.enableAutoSizing = true;
        status.fontSizeMin = 16f;
        status.fontSizeMax = 24f;

        // Danh sách cuộn
        RectTransform scrollRt = NewRect("DeckScroll", right);
        Place(scrollRt, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(16f, 156f), new Vector2(-16f, -184f));
        var scrollBg = scrollRt.gameObject.AddComponent<Image>();
        scrollBg.color = new Color(0f, 0f, 0f, 0.28f);          // cũng là Graphic để ScrollRect nhận kéo/cuộn chuột
        var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();

        RectTransform viewport = NewRect("Viewport", scrollRt);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();

        RectTransform content = NewRect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        var contentLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        contentLayout.padding = new RectOffset(8, 8, 8, 8);
        contentLayout.spacing = 6f;
        contentLayout.childControlWidth = contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        // Nút dưới cùng của bảng phải
        Button save = NewButton("SaveButton", right, "Lưu bộ bài", 36);
        Place((RectTransform)save.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(16f, 80f), new Vector2(-16f, 144f));
        Tint(save, new Color(0.16f, 0.40f, 0.26f, 0.97f), new Color(0.24f, 0.56f, 0.36f, 1f));

        RectTransform lowRow = NewRect("LowRow", right);
        Place(lowRow, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(16f, 16f), new Vector2(-16f, 72f));
        var lowLayout = lowRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        lowLayout.spacing = 12f;
        lowLayout.childControlWidth = lowLayout.childControlHeight = true;
        lowLayout.childForceExpandWidth = lowLayout.childForceExpandHeight = true;
        Button useDefault = NewButton("DefaultButton", lowRow, "Mặc định", 30);
        Button clear = NewButton("ClearButton", lowRow, "Xóa hết", 30);

        // ── Mẫu ô lá bài (ẩn, nhân bản lúc chạy) ──
        DeckCardTile tile = BuildTileTemplate(canvasTf);

        // ── Mẫu dòng trong bộ bài (ẩn) ──
        DeckRowUI row = BuildRowTemplate(right);

        // ── Nối sự kiện nút ──
        UnityEventTools.AddPersistentListener(back.onClick, ui.Back);
        UnityEventTools.AddPersistentListener(prev.onClick, ui.PrevPage);
        UnityEventTools.AddPersistentListener(next.onClick, ui.NextPage);
        UnityEventTools.AddPersistentListener(save.onClick, ui.Save);
        UnityEventTools.AddPersistentListener(useDefault.onClick, ui.UseDefaultDeck);
        UnityEventTools.AddPersistentListener(clear.onClick, ui.ClearDeck);

        // ── Nối tham chiếu vào DeckBuilderUI ──
        var so = new SerializedObject(ui);
        so.FindProperty("collection").objectReferenceValue = collection;
        so.FindProperty("heroData").objectReferenceValue = hero;
        so.FindProperty("menuSceneName").stringValue = "MainMenu";
        so.FindProperty("tileTemplate").objectReferenceValue = tile;
        so.FindProperty("gridRoot").objectReferenceValue = grid;
        so.FindProperty("cardsPerPage").intValue = 8;
        so.FindProperty("pageText").objectReferenceValue = pageText;
        SetArray(so.FindProperty("manaButtons"), manaButtons);
        SetArray(so.FindProperty("typeButtons"), typeButtons);
        so.FindProperty("rowTemplate").objectReferenceValue = row;
        so.FindProperty("rowRoot").objectReferenceValue = content;
        so.FindProperty("deckHeaderText").objectReferenceValue = header;
        so.FindProperty("statusText").objectReferenceValue = status;
        so.FindProperty("rootGroup").objectReferenceValue = canvasGo.GetComponent<CanvasGroup>();
        so.ApplyModifiedPropertiesWithoutUndo();

        // ── Lưu scene + Build Settings ──
        EditorSceneManager.SaveScene(scene, ScenePath);
        RegisterBuildScene(ScenePath);
        if (File.Exists(MainMenuPath)) RegisterBuildScene(MainMenuPath);   // để nút Quay lại hoạt động
        AssetDatabase.Refresh();

        Selection.activeGameObject = mgr;
        EditorUtility.DisplayDialog("Xong",
            "Đã tạo " + ScenePath + " và thêm vào Build Settings.\n\n" +
            "Bấm Play ở scene này để thử ngay.\n" +
            "Muốn nút trong MainMenu: Tools > Deck Builder > Thêm nút vào MainMenu.", "OK");
        return true;
    }

    private DeckCardTile BuildTileTemplate(Transform canvasTf)
    {
        RectTransform rt = NewRect("CardTileTemplate", canvasTf);
        rt.sizeDelta = new Vector2(300f, 340f);

        var bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = UiSprite("UI/Skin/UISprite.psd");
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.20f, 0.22f, 0.28f, 0.97f);

        var group = rt.gameObject.AddComponent<CanvasGroup>();

        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        var cb = button.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
        cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        cb.fadeDuration = 0.08f;
        button.colors = cb;
        rt.gameObject.AddComponent<UIButtonFeel>();

        // Ảnh lá bài
        RectTransform artBackRt = NewRect("ArtBack", rt);
        Place(artBackRt, new Vector2(0.08f, 0.46f), new Vector2(0.92f, 0.84f), Vector2.zero, Vector2.zero);
        var artBack = artBackRt.gameObject.AddComponent<Image>();
        artBack.color = new Color(0f, 0f, 0f, 0.28f);
        artBack.raycastTarget = false;

        RectTransform artRt = NewRect("Art", rt);
        Place(artRt, new Vector2(0.1f, 0.47f), new Vector2(0.9f, 0.83f), Vector2.zero, Vector2.zero);
        var art = artRt.gameObject.AddComponent<Image>();
        art.preserveAspect = true;
        art.raycastTarget = false;

        // Mana (vòng tròn góc trái trên)
        RectTransform manaRt = NewRect("ManaBadge", rt);
        manaRt.anchorMin = manaRt.anchorMax = new Vector2(0f, 1f);
        manaRt.pivot = new Vector2(0f, 1f);
        manaRt.anchoredPosition = new Vector2(8f, -8f);
        manaRt.sizeDelta = new Vector2(58f, 58f);
        var manaImg = manaRt.gameObject.AddComponent<Image>();
        manaImg.sprite = UiSprite("UI/Skin/Knob.psd");
        manaImg.color = new Color(0.18f, 0.35f, 0.78f, 1f);
        manaImg.raycastTarget = false;
        TextMeshProUGUI manaText = NewText("ManaText", manaRt, "0", 34, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
        Stretch(manaText.rectTransform);

        TextMeshProUGUI nameText = NewText("Name", rt, "Tên lá", 28, TextAlignmentOptions.Left, Color.white, FontStyles.Bold);
        Place(nameText.rectTransform, new Vector2(0.25f, 0.86f), new Vector2(0.97f, 0.99f), Vector2.zero, Vector2.zero);
        nameText.enableAutoSizing = true;
        nameText.fontSizeMin = 16f;
        nameText.fontSizeMax = 28f;
        nameText.overflowMode = TextOverflowModes.Ellipsis;

        TextMeshProUGUI typeText = NewText("Type", rt, "Loại", 22, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.65f), FontStyles.Italic);
        Place(typeText.rectTransform, new Vector2(0.05f, 0.385f), new Vector2(0.95f, 0.455f), Vector2.zero, Vector2.zero);

        TextMeshProUGUI descText = NewText("Description", rt, "", 22, TextAlignmentOptions.Top, Color.white, FontStyles.Normal);
        Place(descText.rectTransform, new Vector2(0.06f, 0.11f), new Vector2(0.94f, 0.38f), Vector2.zero, Vector2.zero);
        descText.enableWordWrapping = true;
        descText.enableAutoSizing = true;
        descText.fontSizeMin = 13f;
        descText.fontSizeMax = 22f;

        TextMeshProUGUI countText = NewText("Count", rt, "Trong bộ: 0/3", 24, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
        Place(countText.rectTransform, new Vector2(0.05f, 0.01f), new Vector2(0.95f, 0.10f), Vector2.zero, Vector2.zero);

        var tile = rt.gameObject.AddComponent<DeckCardTile>();
        var so = new SerializedObject(tile);
        so.FindProperty("button").objectReferenceValue = button;
        so.FindProperty("background").objectReferenceValue = bg;
        so.FindProperty("art").objectReferenceValue = art;
        so.FindProperty("nameText").objectReferenceValue = nameText;
        so.FindProperty("manaText").objectReferenceValue = manaText;
        so.FindProperty("typeText").objectReferenceValue = typeText;
        so.FindProperty("descriptionText").objectReferenceValue = descText;
        so.FindProperty("countText").objectReferenceValue = countText;
        so.FindProperty("group").objectReferenceValue = group;
        so.ApplyModifiedPropertiesWithoutUndo();

        rt.gameObject.SetActive(false);
        return tile;
    }

    private DeckRowUI BuildRowTemplate(Transform parent)
    {
        RectTransform rt = NewRect("RowTemplate", parent);
        rt.sizeDelta = new Vector2(440f, 52f);

        var bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = UiSprite("UI/Skin/UISprite.psd");
        bg.type = Image.Type.Sliced;
        bg.color = Color.white;

        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        var cb = button.colors;
        cb.normalColor = new Color(0.14f, 0.16f, 0.24f, 0.95f);
        cb.highlightedColor = new Color(0.55f, 0.24f, 0.24f, 1f);   // rê chuột = đỏ nhẹ, báo hiệu "bấm để bỏ"
        cb.selectedColor = cb.normalColor;
        cb.pressedColor = new Color(0.40f, 0.16f, 0.16f, 1f);
        cb.fadeDuration = 0.08f;
        button.colors = cb;

        SetLayout(rt.gameObject, -1, 52);

        TextMeshProUGUI mana = NewText("Mana", rt, "0", 32, TextAlignmentOptions.Center, new Color(0.55f, 0.75f, 1f, 1f), FontStyles.Bold);
        Place(mana.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(8f, 4f), new Vector2(56f, -4f));

        TextMeshProUGUI nameText = NewText("Name", rt, "Tên lá", 30, TextAlignmentOptions.Left, Color.white, FontStyles.Normal);
        Place(nameText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(64f, 0f), new Vector2(-76f, 0f));
        nameText.enableAutoSizing = true;
        nameText.fontSizeMin = 18f;
        nameText.fontSizeMax = 30f;
        nameText.overflowMode = TextOverflowModes.Ellipsis;

        TextMeshProUGUI count = NewText("Count", rt, "x1", 32, TextAlignmentOptions.Right, new Color(1f, 0.84f, 0.29f, 1f), FontStyles.Bold);
        Place(count.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-72f, 0f), new Vector2(-12f, 0f));

        var row = rt.gameObject.AddComponent<DeckRowUI>();
        var so = new SerializedObject(row);
        so.FindProperty("button").objectReferenceValue = button;
        so.FindProperty("manaText").objectReferenceValue = mana;
        so.FindProperty("nameText").objectReferenceValue = nameText;
        so.FindProperty("countText").objectReferenceValue = count;
        so.ApplyModifiedPropertiesWithoutUndo();

        rt.gameObject.SetActive(false);
        return row;
    }

    // ═════════════════════════════════════════════════════════════════
    // 3) Nút "Xây bộ bài" trong MainMenu
    // ═════════════════════════════════════════════════════════════════
    public static void AddMenuButton()
    {
        if (!File.Exists(MainMenuPath))
        {
            EditorUtility.DisplayDialog("Chưa có MainMenu",
                MainMenuPath + " chưa tồn tại.\nHãy chạy Tools > Main Menu > Tạo Scene MainMenu trước.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Scene scene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);

        Button newGame = FindButton(scene, "NewGameButton");
        if (newGame == null)
        {
            EditorUtility.DisplayDialog("Không thấy nút mẫu",
                "Không tìm thấy nút 'NewGameButton' trong MainMenu để nhân bản.\n" +
                "Bạn có thể tự thêm Button, gắn component SceneLoadButton (sceneName = DeckBuilder).", "OK");
            return;
        }

        Transform panel = newGame.transform.parent;
        Button deckButton = FindButton(scene, MenuButtonName);
        bool created = false;

        if (deckButton == null)
        {
            GameObject clone = UnityEngine.Object.Instantiate(newGame.gameObject, panel);
            clone.name = MenuButtonName;
            clone.transform.SetSiblingIndex(newGame.transform.GetSiblingIndex() + 1);
            deckButton = clone.GetComponent<Button>();

            // Bản nhân bản mang theo sự kiện "Bắt đầu": xóa đi
            for (int i = deckButton.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                UnityEventTools.RemovePersistentListener(deckButton.onClick, i);

            TextMeshProUGUI label = clone.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = "Xây bộ bài";
            created = true;
        }

        SceneLoadButton loader = deckButton.GetComponent<SceneLoadButton>();
        if (loader == null) loader = deckButton.gameObject.AddComponent<SceneLoadButton>();
        var so = new SerializedObject(loader);
        so.FindProperty("sceneName").stringValue = DeckSceneName;
        so.FindProperty("fadeGroup").objectReferenceValue = deckButton.GetComponentInParent<CanvasGroup>();
        so.ApplyModifiedPropertiesWithoutUndo();

        // Thêm nút thì cột nút phải cao thêm để các nút giữ nguyên chiều cao
        if (created)
        {
            var panelRt = (RectTransform)panel;
            int count = 0;
            foreach (Transform child in panel)
                if (child.GetComponent<Button>() != null) count++;
            int oldCount = Mathf.Max(1, count - 1);

            var vlg = panel.GetComponent<VerticalLayoutGroup>();
            float spacing = vlg != null ? vlg.spacing : 18f;
            float each = (panelRt.sizeDelta.y - (oldCount - 1) * spacing) / oldCount;
            panelRt.sizeDelta = new Vector2(panelRt.sizeDelta.x, count * each + (count - 1) * spacing);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (File.Exists(ScenePath)) RegisterBuildScene(ScenePath);

        Selection.activeGameObject = deckButton.gameObject;
        string note = File.Exists(ScenePath)
            ? ""
            : "\n\nLưu ý: chưa có scene DeckBuilder. Hãy chạy 'Tạo Scene DeckBuilder' để nút hoạt động.";
        EditorUtility.DisplayDialog("Xong",
            (created ? "Đã thêm nút 'Xây bộ bài' vào MainMenu." : "Nút 'Xây bộ bài' đã có sẵn, đã cập nhật lại liên kết.") + note, "OK");
    }

    private static Button FindButton(Scene scene, string buttonName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Button b in root.GetComponentsInChildren<Button>(true))
                if (b.name == buttonName) return b;
        return null;
    }

    // ═════════════════════════════════════════════════════════════════
    // Hàm phụ
    // ═════════════════════════════════════════════════════════════════
    private static void RegisterBuildScene(string path)
    {
        List<EditorBuildSettingsScene> list = EditorBuildSettings.scenes.ToList();
        int index = list.FindIndex(s => s.path == path);
        if (index >= 0) list[index] = new EditorBuildSettingsScene(path, true);
        else list.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    private static TMP_FontAsset DetectMenuFont()
    {
        if (!File.Exists(MainMenuPath)) return null;
        foreach (string dep in AssetDatabase.GetDependencies(MainMenuPath, true))
        {
            if (dep.Contains("LiberationSans")) continue;   // font mặc định, không có dấu tiếng Việt
            var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(dep);
            if (f != null) return f;
        }
        return null;
    }

    private static void SetArray(SerializedProperty array, List<Button> items)
    {
        array.arraySize = items.Count;
        for (int i = 0; i < items.Count; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static RectTransform NewPanel(string name, Transform parent)
    {
        RectTransform rt = NewRect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = UiSprite("UI/Skin/UISprite.psd");
        img.type = Image.Type.Sliced;
        img.color = new Color(0.06f, 0.07f, 0.10f, 0.78f);
        return rt;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // Đặt neo + lề trong một lệnh (offsetMin/offsetMax tính từ điểm neo)
    private static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }

    private static void SetLayout(GameObject go, float prefW, float prefH)
    {
        var le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        if (prefW >= 0) le.preferredWidth = prefW;
        if (prefH >= 0) le.preferredHeight = prefH;
    }

    private static void ConfigureRow(RectTransform row)
    {
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 10f;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = true;
    }

    private void NewRowLabel(Transform row, string text)
    {
        TextMeshProUGUI t = NewText("Label", row, text, 30, TextAlignmentOptions.Left, new Color(1f, 1f, 1f, 0.8f), FontStyles.Bold);
        SetLayout(t.gameObject, 100, -1);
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

    private Button NewButton(string name, Transform parent, string label, float fontSize)
    {
        RectTransform rt = NewRect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = UiSprite("UI/Skin/UISprite.psd");
        img.type = Image.Type.Sliced;
        img.color = Color.white;

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        Tint(btn, new Color(0.14f, 0.16f, 0.24f, 0.95f), new Color(0.28f, 0.36f, 0.60f, 1f));

        TextMeshProUGUI txt = NewText("Label", rt, label, fontSize, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
        Stretch(txt.rectTransform);

        rt.gameObject.AddComponent<UIButtonFeel>();
        return btn;
    }

    private static void Tint(Button btn, Color normal, Color highlighted)
    {
        var cb = btn.colors;
        cb.normalColor = normal;
        cb.highlightedColor = highlighted;
        cb.selectedColor = normal;
        cb.pressedColor = new Color(normal.r * 0.7f, normal.g * 0.7f, normal.b * 0.7f, 1f);
        cb.disabledColor = new Color(normal.r, normal.g, normal.b, 0.45f);
        cb.fadeDuration = 0.08f;
        btn.colors = cb;
    }

    private static Sprite UiSprite(string path) => AssetDatabase.GetBuiltinExtraResource<Sprite>(path);
}
#endif
