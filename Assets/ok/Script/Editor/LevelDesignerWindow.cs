#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// Tools > Level Designer
// Tạo / sửa / sắp xếp các màn chơi (LevelData) và lưu vào LevelDatabase. Không cần viết code hay tạo scene mới.
// Trái: danh sách màn (thứ tự = số màn). Phải: chi tiết màn đang chọn.
public class LevelDesignerWindow : EditorWindow
{
    private const string ResourcesDir = "Assets/ok/Resources";
    private const string DatabasePath = ResourcesDir + "/LevelDatabase.asset";
    private const string LevelsDir = "Assets/ok/Data/Levels";

    private LevelDatabase db;
    private SerializedObject dbSo;
    private int selected;
    private Vector2 listScroll, detailScroll;

    [MenuItem("Tools/Level Designer")]
    public static void Open()
    {
        var w = GetWindow<LevelDesignerWindow>("Level Designer");
        w.minSize = new Vector2(760, 520);
    }

    private void OnEnable() => FindDatabase();

    private void FindDatabase()
    {
        db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(DatabasePath);
        if (db == null)
        {
            string[] guids = AssetDatabase.FindAssets("t:LevelDatabase");
            if (guids.Length > 0) db = AssetDatabase.LoadAssetAtPath<LevelDatabase>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
        dbSo = db != null ? new SerializedObject(db) : null;
    }

    private void OnGUI()
    {
        if (db == null)
        {
            EditorGUILayout.Space(20);
            EditorGUILayout.HelpBox("Chưa có LevelDatabase. Bấm nút dưới để tạo (nằm trong " + ResourcesDir + ").", MessageType.Info);
            if (GUILayout.Button("Tạo LevelDatabase", GUILayout.Height(34))) CreateDatabase();
            return;
        }

        dbSo.Update();
        SerializedProperty levels = dbSo.FindProperty("levels");
        selected = Mathf.Clamp(selected, 0, Mathf.Max(0, levels.arraySize - 1));

        string dbPath = AssetDatabase.GetAssetPath(db);
        if (!dbPath.Contains("/Resources/"))
            EditorGUILayout.HelpBox("LevelDatabase phải nằm trong thư mục Resources thì game mới đọc được. Hãy kéo " + dbPath + " vào một thư mục tên Resources.", MessageType.Warning);

        EditorGUILayout.BeginHorizontal();
        DrawList(levels);
        DrawDetail(levels);
        EditorGUILayout.EndHorizontal();

        dbSo.ApplyModifiedProperties();
    }

    // ── Danh sách bên trái ───────────────────────────────────────────
    private void DrawList(SerializedProperty levels)
    {
        EditorGUILayout.BeginVertical(GUILayout.Width(230));
        EditorGUILayout.LabelField("Danh sách màn (" + levels.arraySize + ")", EditorStyles.boldLabel);

        listScroll = EditorGUILayout.BeginScrollView(listScroll, GUILayout.ExpandHeight(true));
        for (int i = 0; i < levels.arraySize; i++)
        {
            var level = levels.GetArrayElementAtIndex(i).objectReferenceValue as LevelData;
            string label = level != null ? $"{i + 1}. {level.DisplayName}" : $"{i + 1}. (thiếu asset)";
            if (level != null && level.Type != LevelType.Normal) label += $"  [{level.Type}]";

            var style = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft };
            GUI.backgroundColor = i == selected ? new Color(0.5f, 0.75f, 1f) : Color.white;
            if (GUILayout.Button(label, style, GUILayout.Height(26))) selected = i;
            GUI.backgroundColor = Color.white;
        }
        EditorGUILayout.EndScrollView();

        if (GUILayout.Button("+ Thêm màn", GUILayout.Height(28))) AddLevel(levels, null);

        using (new EditorGUI.DisabledScope(levels.arraySize == 0))
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Nhân đôi")) DuplicateLevel(levels);
            if (GUILayout.Button("▲") && selected > 0) { levels.MoveArrayElement(selected, selected - 1); selected--; }
            if (GUILayout.Button("▼") && selected < levels.arraySize - 1) { levels.MoveArrayElement(selected, selected + 1); selected++; }
            EditorGUILayout.EndHorizontal();
            if (GUILayout.Button("Xóa màn")) DeleteLevel(levels);
        }
        EditorGUILayout.EndVertical();
    }

    // ── Chi tiết bên phải ────────────────────────────────────────────
    private void DrawDetail(SerializedProperty levels)
    {
        EditorGUILayout.BeginVertical();
        if (levels.arraySize == 0)
        {
            EditorGUILayout.Space(20);
            EditorGUILayout.HelpBox("Chưa có màn nào. Bấm \"+ Thêm màn\".", MessageType.Info);
            EditorGUILayout.EndVertical();
            return;
        }

        var level = levels.GetArrayElementAtIndex(selected).objectReferenceValue as LevelData;
        if (level == null)
        {
            EditorGUILayout.HelpBox("Asset của màn này đã bị xóa. Hãy xóa dòng này khỏi danh sách.", MessageType.Warning);
            EditorGUILayout.EndVertical();
            return;
        }

        var so = new SerializedObject(level);
        so.Update();

        detailScroll = EditorGUILayout.BeginScrollView(detailScroll);
        EditorGUILayout.LabelField($"Màn {selected + 1}", EditorStyles.boldLabel);
        DrawSummary(level);
        EditorGUILayout.Space(4);

        Section("Thông tin màn chơi");
        EditorGUILayout.PropertyField(so.FindProperty("levelName"), new GUIContent("Tên màn"));
        EditorGUILayout.PropertyField(so.FindProperty("levelType"), new GUIContent("Loại màn"));
        EditorGUILayout.PropertyField(so.FindProperty("description"), new GUIContent("Mô tả"));

        Section("Hero");
        EditorGUILayout.PropertyField(so.FindProperty("heroOverride"), new GUIContent("Hero (trống = mặc định)"));
        EditorGUILayout.PropertyField(so.FindProperty("startingMana"), new GUIContent("Mana mỗi lượt"));
        EditorGUILayout.PropertyField(so.FindProperty("handSize"), new GUIContent("Số bài rút / lượt"));
        EditorGUILayout.PropertyField(so.FindProperty("heroPerks"), new GUIContent("Perk Hero thêm"), true);
        EditorGUILayout.PropertyField(so.FindProperty("heroStartingStatus"), new GUIContent("Trạng thái đầu trận"), true);

        Section("Bộ bài");
        SerializedProperty rule = so.FindProperty("deck");
        EditorGUILayout.PropertyField(rule, new GUIContent("Quy tắc bộ bài"));
        if (rule.enumValueIndex == (int)DeckRule.FixedDeck)
            EditorGUILayout.PropertyField(so.FindProperty("fixedDeck"), new GUIContent("Bộ bài cố định"), true);

        Section("Kẻ địch");
        DrawEnemies(so.FindProperty("enemies"));

        EditorGUILayout.EndScrollView();

        if (so.ApplyModifiedProperties()) EditorUtility.SetDirty(level);
        EditorGUILayout.EndVertical();
    }

    private void DrawSummary(LevelData level)
    {
        int enemyCount = 0;
        foreach (EnemySpawnConfig e in level.Enemies) if (e != null && e.Enemy != null) enemyCount++;

        string text = $"{level.DisplayName}\n{level.Type} · {enemyCount} địch · {level.TotalEnemyHealth()} tổng máu địch\n" +
                      $"{level.StartingMana} Mana · rút {level.HandSize} bài · " +
                      (level.Deck == DeckRule.FixedDeck ? $"Bộ bài cố định ({level.FixedDeck.Count} lá)" : "Bộ bài người chơi");
        EditorGUILayout.HelpBox(text, MessageType.None);

        if (enemyCount == 0)
            EditorGUILayout.HelpBox("Màn chưa có địch: game sẽ dùng danh sách địch mặc định trong MatchSetupSystem.", MessageType.Warning);
    }

    private static void DrawEnemies(SerializedProperty list)
    {
        for (int i = 0; i < list.arraySize; i++)
        {
            SerializedProperty e = list.GetArrayElementAtIndex(i);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Địch " + (i + 1), EditorStyles.boldLabel);
            if (GUILayout.Button("Xóa", GUILayout.Width(50))) { list.DeleteArrayElementAtIndex(i); EditorGUILayout.EndHorizontal(); EditorGUILayout.EndVertical(); break; }
            EditorGUILayout.EndHorizontal();

            SerializedProperty enemy = e.FindPropertyRelative("enemy");
            EditorGUILayout.PropertyField(enemy, new GUIContent("EnemyData"));
            var data = enemy.objectReferenceValue as EnemyData;
            if (data == null)
            {
                EditorGUILayout.HelpBox("Chọn EnemyData cho địch này.", MessageType.Warning);
            }
            else
            {
                DrawOverride(e, "overrideHealth", "health", "Máu", data.Health);
                DrawOverride(e, "overrideAttack", "attack", "Sát thương", data.AttackPower);
            }
            EditorGUILayout.PropertyField(e.FindPropertyRelative("startingArmor"), new GUIContent("Giáp đầu trận"));
            EditorGUILayout.PropertyField(e.FindPropertyRelative("extraPerks"), new GUIContent("Perk thêm"), true);
            EditorGUILayout.EndVertical();
        }

        if (GUILayout.Button("+ Thêm địch", GUILayout.Height(26))) list.arraySize++;
    }

    private static void DrawOverride(SerializedProperty e, string toggleName, string valueName, string label, int defaultValue)
    {
        SerializedProperty toggle = e.FindPropertyRelative(toggleName);
        EditorGUILayout.BeginHorizontal();
        toggle.boolValue = EditorGUILayout.ToggleLeft($"Đổi {label.ToLower()} (gốc: {defaultValue})", toggle.boolValue, GUILayout.Width(230));
        using (new EditorGUI.DisabledScope(!toggle.boolValue))
            EditorGUILayout.PropertyField(e.FindPropertyRelative(valueName), GUIContent.none);
        EditorGUILayout.EndHorizontal();
    }

    private static void Section(string title)
    {
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        var r = GUILayoutUtility.GetRect(1, 1, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(r, new Color(0.5f, 0.5f, 0.5f, 0.5f));
    }

    // ── Thao tác danh sách ───────────────────────────────────────────
    private void CreateDatabase()
    {
        if (!AssetDatabase.IsValidFolder(ResourcesDir)) Directory.CreateDirectory(ResourcesDir);
        AssetDatabase.Refresh();
        var asset = CreateInstance<LevelDatabase>();
        AssetDatabase.CreateAsset(asset, DatabasePath);
        AssetDatabase.SaveAssets();
        FindDatabase();
    }

    private void AddLevel(SerializedProperty levels, LevelData source)
    {
        EnsureLevelsDir();
        string path = AssetDatabase.GenerateUniqueAssetPath($"{LevelsDir}/Level_{levels.arraySize + 1:000}.asset");
        LevelData asset;
        if (source != null)
        {
            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source), path);
            asset = AssetDatabase.LoadAssetAtPath<LevelData>(path);
        }
        else
        {
            asset = CreateInstance<LevelData>();
            AssetDatabase.CreateAsset(asset, path);
        }

        int at = source != null ? selected + 1 : levels.arraySize;
        levels.InsertArrayElementAtIndex(Mathf.Min(at, levels.arraySize));
        levels.GetArrayElementAtIndex(at).objectReferenceValue = asset;
        selected = at;
        AssetDatabase.SaveAssets();
    }

    private void DuplicateLevel(SerializedProperty levels)
    {
        var level = levels.GetArrayElementAtIndex(selected).objectReferenceValue as LevelData;
        if (level != null) AddLevel(levels, level);
    }

    private void DeleteLevel(SerializedProperty levels)
    {
        var level = levels.GetArrayElementAtIndex(selected).objectReferenceValue as LevelData;
        string name = level != null ? level.DisplayName : "màn này";
        int choice = EditorUtility.DisplayDialogComplex("Xóa màn",
            $"Xóa \"{name}\" khỏi danh sách?", "Xóa khỏi danh sách", "Hủy", "Xóa cả file asset");
        if (choice == 1) return;

        levels.GetArrayElementAtIndex(selected).objectReferenceValue = null;   // cần gán null trước, nếu không Unity chỉ xóa tham chiếu một nửa
        levels.DeleteArrayElementAtIndex(selected);
        if (choice == 2 && level != null) AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(level));
        selected = Mathf.Max(0, selected - 1);
    }

    private static void EnsureLevelsDir()
    {
        if (AssetDatabase.IsValidFolder(LevelsDir)) return;
        Directory.CreateDirectory(LevelsDir);
        AssetDatabase.Refresh();
    }
}
#endif
