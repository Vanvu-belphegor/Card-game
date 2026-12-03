using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Tools/Canh nhân vật: xếp tất cả Hero và Enemy cạnh nhau trên một đường đất để so tỉ lệ và độ lệch chân.
public class CombatantCalibrationWindow : EditorWindow
{
    private const string HeightProp = "<VisualHeight>k__BackingField";
    private const string FootProp = "<VisualFootY>k__BackingField";
    private const float PxPerUnit = 60f;
    private const float StageHeight = 340f;
    private const float Column = 150f;
    private const float GroundMargin = 40f;

    private class Entry
    {
        public ScriptableObject Asset;
        public SerializedObject So;
        public Sprite Image;
        public CombatantAnimationProfile Profile;
    }

    private readonly List<Entry> entries = new();
    private Vector2 stageScroll, editScroll;
    private float zoom = 1f;
    private GUIStyle centerLabel;

    [MenuItem("Tools/Canh nhân vật")]
    public static void Open() => GetWindow<CombatantCalibrationWindow>("Canh nhân vật");

    private void OnEnable() => Reload();

    private void Reload()
    {
        entries.Clear();
        AddAssets<HeroData>();
        AddAssets<EnemyData>();
        Repaint();
    }

    private void AddAssets<T>() where T : ScriptableObject
    {
        foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
            if (asset == null) continue;
            var so = new SerializedObject(asset);
            entries.Add(new Entry
            {
                Asset = asset,
                So = so,
                Image = so.FindProperty("<Image>k__BackingField").objectReferenceValue as Sprite,
                Profile = so.FindProperty("<AnimationProfile>k__BackingField").objectReferenceValue as CombatantAnimationProfile
            });
        }
    }

    private void OnGUI()
    {
        centerLabel ??= new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter };
        DrawToolbar();
        if (entries.Count == 0)
        {
            EditorGUILayout.HelpBox("Không tìm thấy HeroData hoặc EnemyData.", MessageType.Info);
            return;
        }
        foreach (var e in entries) e.So.Update();
        DrawStage();
        EditorGUILayout.Space(8);
        DrawEditors();
        foreach (var e in entries) e.So.ApplyModifiedProperties();
    }

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        if (GUILayout.Button("Làm mới", EditorStyles.toolbarButton, GUILayout.Width(80))) Reload();
        GUILayout.Space(10);
        GUILayout.Label("Phóng to", GUILayout.Width(60));
        zoom = GUILayout.HorizontalSlider(zoom, 0.5f, 2f, GUILayout.Width(150));
        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();
    }

    private void DrawStage()
    {
        float width = Mathf.Max(position.width - 20f, entries.Count * Column + 40f);
        stageScroll = EditorGUILayout.BeginScrollView(stageScroll, GUILayout.Height(StageHeight));
        Rect stage = GUILayoutUtility.GetRect(width, StageHeight - 16f);
        EditorGUI.DrawRect(stage, new Color(0.17f, 0.17f, 0.17f));
        float ground = stage.yMax - GroundMargin;
        EditorGUI.DrawRect(new Rect(stage.x, ground, stage.width, 2f), Color.red);
        for (int i = 0; i < entries.Count; i++)
        {
            float cx = stage.x + 20f + Column * i + Column / 2f;
            DrawCharacter(entries[i], cx, ground);
            GUI.Label(new Rect(cx - Column / 2f, ground + 6f, Column, 18f), entries[i].Asset.name, centerLabel);
        }
        EditorGUILayout.EndScrollView();
        EditorGUILayout.HelpBox("Đường đỏ là đất chung. Chân (chấm vàng) của mọi nhân vật phải nằm trên đường này.", MessageType.None);
    }

    private void DrawCharacter(Entry e, float cx, float ground)
    {
        Sprite reference = CombatantVisualMath.ReferenceSprite(e.Profile, e.Image);
        float height = e.So.FindProperty(HeightProp).floatValue;
        float footY = e.So.FindProperty(FootProp).floatValue;
        float s = CombatantVisualMath.ScaleFor(height, reference);
        if (reference == null || s <= 0f)
        {
            GUI.Label(new Rect(cx - Column / 2f, ground - 30f, Column, 18f), "Chưa đặt chiều cao", centerLabel);
            return;
        }

        // Cùng công thức với CombatantView.ApplyVisualHeight.
        float px = PxPerUnit * zoom;
        Bounds b = reference.bounds;
        float bottom = s * (b.min.y - footY);
        float top = s * (b.max.y - footY);
        float w = s * b.size.x * px;
        float h = (top - bottom) * px;
        float centerX = cx + s * b.center.x * px;
        var rect = new Rect(centerX - w / 2f, ground - top * px, w, h);

        Texture2D tex = reference.texture;
        Rect tr = reference.textureRect;
        var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
        GUI.DrawTextureWithTexCoords(rect, tex, uv, true);
        EditorGUI.DrawRect(new Rect(cx - 3f, ground - 3f, 6f, 6f), Color.yellow);
    }

    private void DrawEditors()
    {
        EditorGUILayout.LabelField("Chỉnh từng nhân vật", EditorStyles.boldLabel);
        editScroll = EditorGUILayout.BeginScrollView(editScroll);
        foreach (var e in entries)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField(e.Asset.name, EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(e.So.FindProperty(HeightProp), new GUIContent("Chiều cao (units)"));
                SerializedProperty foot = e.So.FindProperty(FootProp);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PropertyField(foot, new GUIContent("Độ lệch chân (units)"));
                if (GUILayout.Button("Đo chân", GUILayout.Width(80)))
                {
                    float measured = MeasureFootY(CombatantVisualMath.ReferenceSprite(e.Profile, e.Image));
                    if (float.IsNaN(measured)) Debug.LogWarning($"[Canh nhân vật] {e.Asset.name}: không đo được chân, kiểm tra sprite Idle.", e.Asset);
                    else foot.floatValue = measured;
                }
                EditorGUILayout.EndHorizontal();
            }
        }
        EditorGUILayout.EndScrollView();
    }

    // Tìm điểm ảnh có alpha thấp nhất của frame Idle. Đọc qua RenderTexture nên không cần bật Read/Write.
    public static float MeasureFootY(Sprite s)
    {
        if (s == null) return float.NaN;
        Texture2D src = s.texture;
        Rect r = s.textureRect;
        int w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height);
        int x = Mathf.RoundToInt(r.x), y = Mathf.RoundToInt(r.y);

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
