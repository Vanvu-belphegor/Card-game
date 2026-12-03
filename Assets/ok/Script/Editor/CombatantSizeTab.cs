#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using P = CombatantAnimationProfile;
using Object = UnityEngine.Object;

// Tab "Kích thước" trong Trình tạo hoạt ảnh.
// Chỉnh chiều cao và độ lệch chân của bất kỳ Hero/Enemy nào, rồi xem chung với các nhân vật đã chọn.
public class CombatantSizeTab
{
    private const string HeightProp = "<VisualHeight>k__BackingField";
    private const string FootProp = "<VisualFootY>k__BackingField";
    private const string ImageProp = "<Image>k__BackingField";
    private const string ProfileProp = "<AnimationProfile>k__BackingField";
    private const float PxPerUnit = 60f;
    private const float Column = 120f;
    private const float StageHeight = 300f;
    private const float GroundMargin = 40f;

    private class Item
    {
        public ScriptableObject Asset;
        public SerializedObject So;
    }

    private readonly List<Item> items = new();
    private readonly HashSet<Object> shown = new();
    private Vector2 stageScroll;
    private float zoom = 1f;
    private bool showList = true;
    private string message;
    private GUIStyle centerLabel;

    public void Draw(ScriptableObject current, P draft)
    {
        centerLabel ??= new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleCenter };
        if (current == null)
        {
            EditorGUILayout.HelpBox("Chọn Hero hoặc Enemy ở tab Thiết lập trước.", MessageType.Info);
            return;
        }
        if (!items.Any(i => i.Asset == current)) Reload(current);
        foreach (var it in items) it.So.Update();

        DrawCurrent(current, draft);
        EditorGUILayout.Space(6);
        DrawLineup(current, draft);

        foreach (var it in items) it.So.ApplyModifiedProperties();
    }

    private void Reload(ScriptableObject current)
    {
        items.Clear();
        AddAll<HeroData>();
        AddAll<EnemyData>();
        if (current != null && !items.Any(i => i.Asset == current))
            items.Add(new Item { Asset = current, So = new SerializedObject(current) });
        foreach (var it in items) shown.Add(it.Asset);
    }

    private void AddAll<T>() where T : ScriptableObject
    {
        foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
            if (asset != null) items.Add(new Item { Asset = asset, So = new SerializedObject(asset) });
        }
    }

    // Với nhân vật đang chỉnh, dùng bản nháp để thấy thay đổi ngay. Các nhân vật khác dùng hồ sơ đã lưu.
    private static Sprite ReferenceFor(Item it, ScriptableObject current, P draft)
    {
        var image = it.So.FindProperty(ImageProp).objectReferenceValue as Sprite;
        P profile = it.Asset == current && draft != null
            ? draft
            : it.So.FindProperty(ProfileProp).objectReferenceValue as P;
        return CombatantVisualMath.ReferenceSprite(profile, image);
    }

    private void DrawCurrent(ScriptableObject current, P draft)
    {
        Item it = items.First(i => i.Asset == current);
        SerializedObject so = it.So;
        Sprite reference = ReferenceFor(it, current, draft);

        EditorGUILayout.LabelField("Kích thước: " + current.name, EditorStyles.boldLabel);
        if (reference == null)
        {
            EditorGUILayout.HelpBox("Chưa có sprite Idle hoặc sprite gốc.", MessageType.Warning);
            return;
        }

        SerializedProperty hp = so.FindProperty(HeightProp);
        SerializedProperty fp = so.FindProperty(FootProp);
        float native = reference.bounds.size.y;

        hp.floatValue = EditorGUILayout.Slider(
            new GUIContent("Chiều cao (units)", "0 = chưa đặt, game giữ Scale cũ trên prefab."),
            hp.floatValue, 0f, 8f);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button($"Đặt bằng kích thước gốc ({native:0.00})")) hp.floatValue = native;
        if (GUILayout.Button("Đặt về 0", GUILayout.Width(90))) hp.floatValue = 0f;
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.PropertyField(fp, new GUIContent("Độ lệch chân (units)"));
        if (GUILayout.Button("Đo chân", GUILayout.Width(80)))
        {
            float measured = MeasureFootY(reference);
            if (float.IsNaN(measured)) message = "Không đo được chân: sprite Idle không có điểm ảnh nào.";
            else { fp.floatValue = measured; message = null; }
        }
        EditorGUILayout.EndHorizontal();

        if (hp.floatValue <= 0f) EditorGUILayout.HelpBox("Chưa đặt chiều cao: game giữ Scale cũ trên prefab.", MessageType.None);
        if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, MessageType.Warning);

        if (GUILayout.Button("Lưu kích thước vào project")) { so.ApplyModifiedProperties(); AssetDatabase.SaveAssets(); message = "Đã lưu kích thước của " + current.name + "."; }
        EditorGUILayout.HelpBox("Khi đang Play, chỉnh ở đây hoặc trong Inspector thì nhân vật trong game đổi ngay.", MessageType.None);
        if (GUILayout.Button("▶ Bật Play để xem trong game")) EditorApplication.isPlaying = true;
    }

    private void DrawLineup(ScriptableObject current, P draft)
    {
        EditorGUILayout.LabelField("Xem chung", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Chọn tất cả", GUILayout.Width(100))) foreach (var it in items) shown.Add(it.Asset);
        if (GUILayout.Button("Chỉ nhân vật này", GUILayout.Width(120))) { shown.Clear(); shown.Add(current); }
        if (GUILayout.Button("Làm mới danh sách", GUILayout.Width(130))) Reload(current);
        GUILayout.FlexibleSpace();
        zoom = GUILayout.HorizontalSlider(zoom, 0.5f, 2f, GUILayout.Width(120));
        EditorGUILayout.EndHorizontal();

        showList = EditorGUILayout.Foldout(showList, $"Chọn nhân vật để xem chung ({shown.Count} đã chọn)", true);
        if (showList)
        {
            foreach (var it in items)
            {
                bool on = shown.Contains(it.Asset);
                bool next = EditorGUILayout.ToggleLeft(it.Asset.name + (it.Asset is HeroData ? "  [Hero]" : "  [Enemy]"), on);
                if (next != on) { if (next) shown.Add(it.Asset); else shown.Remove(it.Asset); }
            }
        }

        var stageItems = items.Where(it => shown.Contains(it.Asset) || it.Asset == current).ToList();
        if (stageItems.Count == 0) return;

        float width = Mathf.Max(stageItems.Count * Column + 40f, 300f);
        stageScroll = EditorGUILayout.BeginScrollView(stageScroll, GUILayout.Height(StageHeight));
        Rect stage = GUILayoutUtility.GetRect(width, StageHeight - 16f);
        EditorGUI.DrawRect(stage, new Color(0.17f, 0.17f, 0.17f));
        float ground = stage.yMax - GroundMargin;
        EditorGUI.DrawRect(new Rect(stage.x, ground, stage.width, 2f), Color.red);
        for (int i = 0; i < stageItems.Count; i++)
        {
            Item it = stageItems[i];
            float cx = stage.x + 20f + Column * i + Column / 2f;
            DrawCharacter(it, ReferenceFor(it, current, draft), cx, ground);
            GUI.Label(new Rect(cx - Column / 2f, ground + 6f, Column, 18f), it.Asset.name, centerLabel);
        }
        EditorGUILayout.EndScrollView();
        EditorGUILayout.HelpBox("Đường đỏ là đất chung. Chấm vàng là điểm chân. Chân mọi nhân vật phải nằm trên đường đỏ.", MessageType.None);
    }

    // Cùng công thức với CombatantView.ApplyVisualHeight, nên khung xem khớp với game.
    private void DrawCharacter(Item it, Sprite reference, float cx, float ground)
    {
        if (reference == null) return;
        float height = it.So.FindProperty(HeightProp).floatValue;
        float footY = it.So.FindProperty(FootProp).floatValue;
        bool set = height > 0f;
        float s = set ? CombatantVisualMath.ScaleFor(height, reference) : 1f;
        if (s <= 0f) return;
        if (!set) footY = 0f;

        Texture2D tex = reference.texture;
        if (tex == null) return;
        float px = PxPerUnit * zoom;
        Bounds b = reference.bounds;
        float bottom = s * (b.min.y - footY);
        float top = s * (b.max.y - footY);
        float w = s * b.size.x * px;
        float h = (top - bottom) * px;
        float centerX = cx + s * b.center.x * px;
        var rect = new Rect(centerX - w / 2f, ground - top * px, w, h);

        Rect tr = reference.textureRect;
        var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
        GUI.DrawTextureWithTexCoords(rect, tex, uv, true);
        EditorGUI.DrawRect(new Rect(cx - 3f, ground - 3f, 6f, 6f), Color.yellow);
        if (!set) GUI.Label(new Rect(cx - Column / 2f, ground - 24f, Column, 18f), "Chưa đặt", centerLabel);
    }

    // Tìm điểm ảnh thấp nhất có màu của frame Idle. Đọc qua RenderTexture nên không cần bật Read/Write.
    public static float MeasureFootY(Sprite s)
    {
        if (s == null || s.texture == null) return float.NaN;
        Texture2D src = s.texture;
        Rect r = s.textureRect;
        int w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height);
        int x = Mathf.RoundToInt(r.x), y = Mathf.RoundToInt(r.y);
        if (w <= 0 || h <= 0) return float.NaN;

        RenderTexture rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
        RenderTexture prev = RenderTexture.active;
        Graphics.Blit(src, rt);
        RenderTexture.active = rt;
        var read = new Texture2D(w, h, TextureFormat.RGBA32, false);
        read.ReadPixels(new Rect(x, y, w, h), 0, 0);
        read.Apply(false);
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);

        Color[] px = read.GetPixels();
        Object.DestroyImmediate(read);
        for (int row = 0; row < h; row++)
            for (int col = 0; col < w; col++)
                if (px[row * w + col].a > 0.1f) return (row - s.pivot.y) / s.pixelsPerUnit;
        return float.NaN;
    }
}
#endif
