#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using N = CombatantAnimationNames;
using P = CombatantAnimationProfile;
using Object = UnityEngine.Object;

public class CombatantAnimationBuilder : EditorWindow
{
    private ScriptableObject character;
    private readonly CombatantSizeTab sizeTab = new();
    private P source, draft;
    private int tab, selected;
    private Vector2 scroll;
    private AnimationClip importClip;
    private bool previewPlaying;
    private double previewStart;
    private int previewFrame;
    private string status;
    private const string Folder = "Assets/ok/Data/AnimationProfiles";
    [MenuItem("Tools/Hoạt ảnh nhân vật/Trình tạo hoạt ảnh")]
    public static void Open()
    {
        var w = GetWindow<CombatantAnimationBuilder>("Trình tạo hoạt ảnh");
        w.minSize = new Vector2(570, 440);
        if (Selection.activeObject is HeroData || Selection.activeObject is EnemyData)
            w.LoadCharacter((ScriptableObject)Selection.activeObject);
    }
    private void OnEnable() { EditorApplication.update += Tick; if (draft == null) NewDraft(null); }
    private void OnDisable() { EditorApplication.update -= Tick; if (draft != null) DestroyImmediate(draft); }
    private void Tick() { if (previewPlaying && tab == 1) Repaint(); }
    private void NewDraft(P profile)
    {
        if (draft != null) DestroyImmediate(draft);
        draft = profile == null ? CreateInstance<P>() : Instantiate(profile);
        draft.hideFlags = HideFlags.HideAndDontSave;
        source = profile; selected = 0; previewFrame = 0; previewPlaying = false;
    }
    private void LoadCharacter(ScriptableObject obj)
    {
        character = obj;
        NewDraft(obj is HeroData h ? h.AnimationProfile : obj is EnemyData e ? e.AnimationProfile : null);
        status = null;
    }
    private void OnGUI()
    {
        if (draft == null) NewDraft(null);
        EditorGUILayout.LabelField("Trình tạo hoạt ảnh nhân vật", EditorStyles.boldLabel);
        tab = GUILayout.Toolbar(tab, new[] { "Thiết lập", "Hoạt ảnh", "Quy tắc", "Kiểm tra", "Kích thước" });
        scroll = EditorGUILayout.BeginScrollView(scroll);
        switch (tab)
        {
            case 0: DrawSetup(); break;
            case 1: DrawAnimations(); break;
            case 2: DrawRules(draft); break;
            case 3: DrawValidation(); break;
            case 4: sizeTab.Draw(character, draft); break;
        }
        EditorGUILayout.EndScrollView();
        if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Info);
        using (new EditorGUI.DisabledScope(character == null || EditorApplication.isPlayingOrWillChangePlaymode))
            if (GUILayout.Button("Tạo / Cập nhật hồ sơ", GUILayout.Height(34))) Save();
    }
    private void DrawSetup()
    {
        EditorGUILayout.HelpBox("Chọn dữ liệu Hero hoặc Enemy. Chỉnh trên bản nháp; chỉ lưu khi bấm Tạo / Cập nhật hồ sơ. Không tạo Animator Controller.", MessageType.Info);
        var h = EditorGUILayout.ObjectField("Dữ liệu Hero", character as HeroData, typeof(HeroData), false) as HeroData;
        var e = EditorGUILayout.ObjectField("Dữ liệu Enemy", character as EnemyData, typeof(EnemyData), false) as EnemyData;
        ScriptableObject next = character;
        if (h != null && h != character) next = h;
        else if (e != null && e != character) next = e;
        else if (character is HeroData && h == null || character is EnemyData && e == null) next = null;
        if (next != character && EditorUtility.DisplayDialog("Đổi nhân vật?", "Bản nháp chưa lưu sẽ bị bỏ.", "Đổi", "Hủy")) LoadCharacter(next);
        using (new EditorGUI.DisabledScope(true)) EditorGUILayout.ObjectField("Hồ sơ hiện tại", source, typeof(P), false);
        if (GUILayout.Button("Thêm các ô chuẩn chưa có"))
            foreach (string n in N.Core) if (!draft.Entries.Any(x => x != null && x.Name == n)) draft.Entries.Add(NewEntry(n));
        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(!(character is HeroData)))
            if (GUILayout.Button("Nhập Hero cũ (6 clip và 3 quy tắc nhãn)")) ImportLegacy();
        EditorGUILayout.HelpBox("Nhập Hero cũ từ các clip Idle, attack, buff1, buff2, hurt, spellAttack. Buff → Skill, Draw → Power, Debuff → SpellAttack. Không sửa Player.controller hay Scene.", MessageType.None);
    }
    private static string DisplayName(string name) => name switch
    {
        N.Idle => "Đứng yên (Idle)", N.Attack => "Tấn công (Attack)",
        N.Skill => "Kỹ năng (Skill)", N.Power => "Sức mạnh (Power)",
        N.Hurt => "Bị thương (Hurt)", N.Death => "Tử vong (Death)",
        N.Victory => "Chiến thắng (Victory)", "SpellAttack" => "Tấn công phép (SpellAttack)",
        null => "(Trống)", _ => name
    };
    private static P.Entry NewEntry(string name) => new P.Entry { Name = name, Fps = 12, Loop = name == N.Idle, HoldLastFrame = name == N.Death || name == N.Victory };
    private void DrawAnimations()
    {
        if (GUILayout.Button("+ Thêm hoạt ảnh")) { draft.Entries.Add(NewEntry("Animation" + (draft.Entries.Count + 1))); selected = draft.Entries.Count - 1; }
        if (draft.Entries.Count == 0) { EditorGUILayout.HelpBox("Thêm ô Idle trước.", MessageType.Info); return; }
        selected = Mathf.Clamp(selected, 0, draft.Entries.Count - 1);
        int next = EditorGUILayout.Popup("Hoạt ảnh", selected, draft.Entries.Select(x => DisplayName(x?.Name)).ToArray());
        if (next != selected) { selected = next; previewFrame = 0; previewPlaying = false; }
        if (draft.Entries[selected] == null) draft.Entries[selected] = NewEntry("Animation");
        P.Entry entry = draft.Entries[selected];
        entry.Name = EditorGUILayout.TextField(new GUIContent("Tên hoạt ảnh (mã)", "Giữ nguyên Idle, Attack, Skill, Power, Hurt, Death, Victory để game tự nhận diện."), entry.Name);
        entry.Fps = EditorGUILayout.FloatField("FPS (khung hình/giây)", entry.Fps);
        entry.Loop = EditorGUILayout.Toggle("Lặp (chỉ Idle)", entry.Loop);
        entry.HoldLastFrame = EditorGUILayout.Toggle("Giữ khung hình cuối", entry.HoldLastFrame);
        entry.HitPoint = EditorGUILayout.Slider(new GUIContent("Mốc thực hiện hiệu ứng", "0.5 = thực hiện hiệu ứng khi chạy được 50% hoạt ảnh."), entry.HitPoint, 0, 1);
        EditorGUILayout.LabelField("Thời lượng", $"{entry.Duration:0.00} s");
        Rect drop = GUILayoutUtility.GetRect(1, 55, GUILayout.ExpandWidth(true));
        GUI.Box(drop, "Kéo sprite hoặc ảnh đã cắt vào đây (thêm theo thứ tự tên)");
        Event ev = Event.current;
        if (drop.Contains(ev.mousePosition) && (ev.type == EventType.DragUpdated || ev.type == EventType.DragPerform))
        {
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (ev.type == EventType.DragPerform) { DragAndDrop.AcceptDrag(); AddSprites(entry, DragAndDrop.objectReferences); }
            ev.Use();
        }
        if (GUILayout.Button("Thêm sprite đang chọn trong Project")) AddSprites(entry, Selection.objects);
        importClip = (AnimationClip)EditorGUILayout.ObjectField("Nhập clip .anim có sẵn", importClip, typeof(AnimationClip), false);
        using (new EditorGUI.DisabledScope(importClip == null))
            if (GUILayout.Button("Thay khung hình từ clip"))
            {
                if (EditorUtility.DisplayDialog("Thay khung hình bản nháp?", "Chỉ thay khung hình trong bản nháp.", "Thay thế", "Hủy"))
                {
                    if (TryImport(importClip, entry, out string error)) status = "Đã nhập " + importClip.name;
                    else status = error;
                }
            }
        entry.Frames ??= Array.Empty<Sprite>();
        for (int i = 0; i < entry.Frames.Length; i++)
        {
            EditorGUILayout.BeginHorizontal();
            entry.Frames[i] = (Sprite)EditorGUILayout.ObjectField((i + 1).ToString(), entry.Frames[i], typeof(Sprite), false);
            using (new EditorGUI.DisabledScope(i == 0)) if (GUILayout.Button("↑", GUILayout.Width(26))) { Swap(entry.Frames, i, i - 1); }
            using (new EditorGUI.DisabledScope(i == entry.Frames.Length - 1)) if (GUILayout.Button("↓", GUILayout.Width(26))) { Swap(entry.Frames, i, i + 1); }
            if (GUILayout.Button("×", GUILayout.Width(26))) { entry.Frames = entry.Frames.Where((_, n) => n != i).ToArray(); EditorGUILayout.EndHorizontal(); break; }
            EditorGUILayout.EndHorizontal();
        }
        if (GUILayout.Button("+ Thêm khung hình trống")) entry.Frames = entry.Frames.Concat(new Sprite[] { null }).ToArray();
        DrawPreview(entry);
        if (GUILayout.Button("Xóa hoạt ảnh này") && EditorUtility.DisplayDialog("Xóa hoạt ảnh?", entry.Name, "Xóa", "Hủy")) { draft.Entries.RemoveAt(selected); selected = 0; }
    }
    private static void Swap<T>(T[] arr, int a, int b) { T x = arr[a]; arr[a] = arr[b]; arr[b] = x; }
    private static void AddSprites(P.Entry e, Object[] objects)
    {
        var list = new List<Sprite>();
        foreach (Object obj in objects)
        {
            if (obj is Sprite s) list.Add(s);
            else if (obj is Texture2D) list.AddRange(AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(obj)).OfType<Sprite>());
        }
        list = list.Distinct().ToList();
        list.Sort((a, b) => EditorUtility.NaturalCompare(a.name, b.name));
        e.Frames = (e.Frames ?? Array.Empty<Sprite>()).Concat(list).ToArray();
    }
    private void DrawPreview(P.Entry e)
    {
        if (e.Frames == null || e.Frames.Length == 0) return;
        if (GUILayout.Button(previewPlaying ? "Tạm dừng xem trước" : "Phát xem trước"))
        { previewPlaying = !previewPlaying; previewStart = EditorApplication.timeSinceStartup - previewFrame / e.SafeFps; }
        if (previewPlaying)
        {
            double t = (EditorApplication.timeSinceStartup - previewStart) * e.SafeFps;
            previewFrame = (int)(Math.Max(0, t) % e.Frames.Length);
        }
        previewFrame = EditorGUILayout.IntSlider("Khung hình", Mathf.Clamp(previewFrame, 0, e.Frames.Length - 1), 0, e.Frames.Length - 1);
        Rect area = GUILayoutUtility.GetRect(180, 180, GUILayout.ExpandWidth(false));
        EditorGUI.DrawRect(area, new Color(.12f, .12f, .12f));
        Sprite s = e.Frames[previewFrame];
        if (s != null)
        {
            Texture preview = AssetPreview.GetAssetPreview(s) ?? AssetPreview.GetMiniThumbnail(s);
            if (preview != null) GUI.DrawTexture(area, preview, ScaleMode.ScaleToFit, true);
            if (AssetPreview.IsLoadingAssetPreview(s.GetInstanceID())) Repaint();
        }
    }
    internal static void DrawRules(P p)
    {
        EditorGUILayout.HelpBox("Ưu tiên lá bài > nhãn > loại bài. Trong cùng nhóm, quy tắc ở trên thắng. Chọn hoạt ảnh từ danh sách.", MessageType.Info);
        if (GUILayout.Button("+ Thêm quy tắc")) p.CardRules.Add(new P.CardRule());
        string[] names = new[] { "(Chưa chọn)" }.Concat(p.Entries.Where(x => x != null && !string.IsNullOrEmpty(x.Name)).Select(x => x.Name).Distinct()).ToArray();
        for (int i = 0; i < p.CardRules.Count; i++)
        {
            if (p.CardRules[i] == null) p.CardRules[i] = new P.CardRule();
            var r = p.CardRules[i];
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                r.Kind = (P.RuleKind)EditorGUILayout.Popup("Kiểu quy tắc", (int)r.Kind, new[] { "Lá bài", "Nhãn", "Loại bài" });
                switch (r.Kind)
                {
                    case P.RuleKind.Card: r.Card = (CardData)EditorGUILayout.ObjectField("Lá bài", r.Card, typeof(CardData), false); break;
                    case P.RuleKind.Tag: r.Tag = (CardTag)EditorGUILayout.ObjectField("Nhãn", r.Tag, typeof(CardTag), false); break;
                    case P.RuleKind.Type: r.Type = (CardType)EditorGUILayout.Popup("Loại bài", (int)r.Type, new[] { "Không", "Tấn công (Attack)", "Kỹ năng (Skill)", "Sức mạnh (Power)" }); break;
                }
                int current = Array.IndexOf(names, r.AnimationName);
                // Preserve an invalid old name until the user explicitly fixes it.
                string[] opts = current < 0 && !string.IsNullOrEmpty(r.AnimationName) ? names.Concat(new[] { "Thiếu: " + r.AnimationName }).ToArray() : names;
                int index = current < 0 ? (opts.Length > names.Length ? opts.Length - 1 : 0) : current;
                int pick = EditorGUILayout.Popup("Hoạt ảnh", index, opts.Select(DisplayName).ToArray());
                if (pick != index) r.AnimationName = pick == 0 ? null : names[pick];
                EditorGUILayout.BeginHorizontal();
                using (new EditorGUI.DisabledScope(i == 0)) if (GUILayout.Button("↑")) { var temp = p.CardRules[i - 1]; p.CardRules[i - 1] = r; p.CardRules[i] = temp; }
                using (new EditorGUI.DisabledScope(i == p.CardRules.Count - 1)) if (GUILayout.Button("↓")) { var temp = p.CardRules[i + 1]; p.CardRules[i + 1] = r; p.CardRules[i] = temp; }
                bool remove = GUILayout.Button("Xóa");
                EditorGUILayout.EndHorizontal();
                if (remove) { p.CardRules.RemoveAt(i); break; }
            }
        }
    }
    private void DrawValidation()
    {
        var issues = Validate(draft);
        if (issues.Count == 0) EditorGUILayout.HelpBox("Không phát hiện lỗi hay cảnh báo.", MessageType.Info);
        foreach (var i in issues) EditorGUILayout.HelpBox(i.text, i.type);
    }
    internal static List<(MessageType type, string text)> Validate(P p)
    {
        var issues = new List<(MessageType, string)>();
        if (!p.TryGet(N.Idle, out var idle)) issues.Add((MessageType.Error, "Bắt buộc có Idle với các khung hình hợp lệ."));
        foreach (string n in new[] { N.Attack, N.Hurt, N.Death }) if (!p.TryGet(n, out _)) issues.Add((MessageType.Warning, "Thiếu " + n));
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var e in p.Entries)
        {
            if (e == null || string.IsNullOrWhiteSpace(e.Name)) { issues.Add((MessageType.Error, "Tên hoạt ảnh bị trống.")); continue; }
            if (!names.Add(e.Name)) issues.Add((MessageType.Error, "Tên bị trùng: " + e.Name));
            if (e.Name == N.Death && e.Loop) issues.Add((MessageType.Error, "Death không được bật lặp."));
            if (e.Name != N.Idle && e.Loop) issues.Add((MessageType.Warning, e.Name + ": chế độ lặp bị bỏ qua khi chơi."));
            if (e.Name == N.Idle && !e.Loop) issues.Add((MessageType.Warning, "Idle chưa bật lặp."));
            if (float.IsNaN(e.Fps) || float.IsInfinity(e.Fps) || e.Fps < 1 || e.Fps > 240) issues.Add((MessageType.Error, e.Name + ": FPS phải từ 1 đến 240."));
            if (float.IsNaN(e.HitPoint) || e.HitPoint < 0 || e.HitPoint > 1) issues.Add((MessageType.Error, e.Name + ": mốc thực hiện hiệu ứng phải từ 0 đến 1."));
            if (e.Frames == null || e.Frames.Length == 0) { if (e.Name != N.Idle) issues.Add((MessageType.Warning, e.Name + ": ô trống sẽ được bỏ qua.")); continue; }
            if (e.Frames.Any(s => s == null)) { issues.Add((MessageType.Error, e.Name + ": có khung hình chưa gán sprite.")); continue; }
            Sprite first = e.Frames[0];
            Sprite reference = idle != null ? idle.Frames[0] : first;
            if (e.Frames.Any(s => (s.rect.size - reference.rect.size).sqrMagnitude > .01f)) issues.Add((MessageType.Warning, e.Name + ": kích thước khung hình khác Idle."));
            if (e.Frames.Any(s => (s.pivot - reference.pivot).sqrMagnitude > .25f)) issues.Add((MessageType.Warning, e.Name + ": điểm neo (Pivot) khác Idle."));
            if (e.Frames.Any(s => Mathf.Abs(s.pixelsPerUnit - reference.pixelsPerUnit) > .01f)) issues.Add((MessageType.Warning, e.Name + ": Pixels Per Unit khác Idle."));
            float[] feet = e.Frames.Select(FootY).ToArray();
            float[] known = feet.Where(v => !float.IsNaN(v)).ToArray();
            if (known.Length > 1 && known.Max() - known.Min() > 2) issues.Add((MessageType.Warning, e.Name + ": điểm ảnh thấp nhất lệch quá 2 px. Kiểm tra vị trí chân (nhảy chủ ý vẫn được)."));
            if (known.Length != feet.Length && feet.Length > 1) issues.Add((MessageType.Info, e.Name + ": chưa kiểm tra hết vị trí chân; cần ảnh bật Read/Write và chưa đóng atlas."));
        }
        foreach (var r in p.CardRules)
        {
            if (r == null || !p.TryGet(r.AnimationName, out _)) { issues.Add((MessageType.Error, "Quy tắc trỏ đến hoạt ảnh thiếu hoặc trống.")); continue; }
            if (r.Kind == P.RuleKind.Card && r.Card == null || r.Kind == P.RuleKind.Tag && r.Tag == null) issues.Add((MessageType.Error, "Quy tắc chưa gán lá bài hoặc nhãn."));
        }
        return issues;
    }
    private static float FootY(Sprite s)
    {
        if (s == null || s.texture == null || !s.texture.isReadable || s.packed) return float.NaN;
        try
        {
            Rect r = s.rect; int x = Mathf.RoundToInt(r.x), y = Mathf.RoundToInt(r.y), w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height);
            Color[] pixels = s.texture.GetPixels(x, y, w, h);
            for (int row = 0; row < h; row++) for (int col = 0; col < w; col++) if (pixels[row * w + col].a > .1f) return row - s.pivot.y;
        }
        catch (Exception) { }
        return float.NaN;
    }
    private static bool TryImport(AnimationClip clip, P.Entry e, out string error)
    {
        error = null;
        if (AnimationUtility.GetCurveBindings(clip).Length > 0) { error = "Clip có đường cong số hoặc Transform. Chỉ nhập clip đổi sprite."; return false; }
        var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
        if (bindings.Length != 1 || bindings[0].type != typeof(SpriteRenderer) || bindings[0].propertyName != "m_Sprite") { error = "Clip phải có đúng một đường cong SpriteRenderer.sprite."; return false; }
        var keys = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
        if (keys == null || keys.Length == 0 || keys.Any(k => !(k.value is Sprite))) { error = "Thiếu keyframe sprite."; return false; }
        float fps = Mathf.Clamp(clip.frameRate, 1, 240);
        // Sample each source tick; repeat sprites to preserve held frames and variable key spacing.
        int count = Mathf.Max(1, Mathf.CeilToInt(clip.length * fps - .0001f));
        if (count > 20000) { error = "Clip quá dài để nhập."; return false; }
        var frames = new Sprite[count]; int index = 0;
        for (int i = 0; i < count; i++)
        {
            while (index + 1 < keys.Length && keys[index + 1].time <= i / fps + .0001f) index++;
            frames[i] = (Sprite)keys[index].value;
        }
        e.Frames = frames; e.Fps = fps; e.Loop = e.Name == N.Idle; e.HoldLastFrame = e.Name == N.Death || e.Name == N.Victory;
        return true;
    }
    private void ImportLegacy()
    {
        if (!EditorUtility.DisplayDialog("Nhập hoạt ảnh Hero cũ?", "Thêm/thay 6 hoạt ảnh trong bản nháp và 3 quy tắc nhãn đã xác nhận. Asset gốc không đổi.", "Nhập", "Hủy")) return;
        var clips = new[] { (N.Idle, "Assets/Animation/Idle.anim"), (N.Attack, "Assets/Sprites/attack.anim"), (N.Skill, "Assets/Sprites/buff1.anim"), (N.Power, "Assets/Sprites/buff2.anim"), (N.Hurt, "Assets/Sprites/hurt.anim"), ("SpellAttack", "Assets/Sprites/spellAttack.anim") };
        var messages = new List<string>();
        foreach (var c in clips)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(c.Item2);
            var entry = NewEntry(c.Item1);
            if (clip == null) { messages.Add("Thiếu " + c.Item2); continue; }
            if (!TryImport(clip, entry, out string error)) { messages.Add(c.Item1 + ": " + error); continue; }
            int i = draft.Entries.FindIndex(x => x != null && x.Name == c.Item1);
            if (i >= 0) draft.Entries[i] = entry; else draft.Entries.Add(entry);
        }
        var mappings = new[] { ("Buff", N.Skill), ("Draw", N.Power), ("Debuff", "SpellAttack") };
        foreach (var m in mappings)
        {
            var tag = AssetDatabase.LoadAssetAtPath<CardTag>("Assets/ok/Data/Tags/" + m.Item1 + ".asset");
            if (tag == null || !draft.TryGet(m.Item2, out _)) { messages.Add("Không thể ánh xạ " + m.Item1); continue; }
            if (!draft.CardRules.Any(r => r != null && r.Kind == P.RuleKind.Tag && r.Tag == tag)) draft.CardRules.Add(new P.CardRule { Kind = P.RuleKind.Tag, Tag = tag, AnimationName = m.Item2 });
            else messages.Add("Giữ quy tắc có sẵn: " + m.Item1);
        }
        status = messages.Count == 0 ? "Đã nhập Hero cũ vào bản nháp. Kiểm tra rồi bấm Tạo / Cập nhật hồ sơ." : string.Join("\n", messages);
        tab = 1;
    }
    private void Save()
    {
        var issues = Validate(draft);
        if (issues.Any(x => x.type == MessageType.Error)) { tab = 3; status = "Hãy sửa lỗi trước khi lưu."; return; }
        if (!EditorUtility.DisplayDialog("Lưu hồ sơ?", (source != null ? "Cập nhật hồ sơ hiện có? Tất cả nhân vật dùng chung hồ sơ sẽ thay đổi." : "Tạo hồ sơ mới?") + "\nGán cho " + character.name + "?", "Lưu", "Hủy")) return;
        if (source == null)
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/ok/Data", "AnimationProfiles");
            string safe = string.Concat(character.name.Select(c => System.IO.Path.GetInvalidFileNameChars().Contains(c) || c == '/' || c == '\\' ? '_' : c));
            string path = AssetDatabase.GenerateUniqueAssetPath(Folder + "/" + safe + "_Animation.asset");
            source = Instantiate(draft); source.hideFlags = HideFlags.None; source.name = safe + "_Animation";
            AssetDatabase.CreateAsset(source, path);
            Undo.RegisterCreatedObjectUndo(source, "Tạo hồ sơ hoạt ảnh");
        }
        else
        {
            Undo.RecordObject(source, "Cập nhật hồ sơ hoạt ảnh");
            string originalName = source.name;
            EditorUtility.CopySerialized(draft, source); source.hideFlags = HideFlags.None; source.name = originalName;
        }
        Undo.RecordObject(character, "Gán hồ sơ hoạt ảnh");
        SerializedObject so = new SerializedObject(character);
        so.FindProperty("<AnimationProfile>k__BackingField").objectReferenceValue = source;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(character); EditorUtility.SetDirty(source); AssetDatabase.SaveAssets();
        status = "Đã lưu: " + AssetDatabase.GetAssetPath(source);
        Selection.activeObject = source;
    }
}

[CustomEditor(typeof(P))]
public class CombatantAnimationProfileEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("Entries"), new GUIContent("Danh sách hoạt ảnh"), true);
        serializedObject.ApplyModifiedProperties();
        var p = (P)target;
        Undo.RecordObject(p, "Sửa quy tắc hoạt ảnh");
        EditorGUI.BeginChangeCheck();
        CombatantAnimationBuilder.DrawRules(p);
        if (EditorGUI.EndChangeCheck()) EditorUtility.SetDirty(p);
        if (GUILayout.Button("Kiểm tra"))
            foreach (var i in CombatantAnimationBuilder.Validate(p)) Debug.Log(i.type + ": " + i.text, p);
    }
}
[CustomPropertyDrawer(typeof(P.Entry))]
public class CombatantAnimationEntryDrawerVI : PropertyDrawer
{
    private static readonly string[] Keys = { "Name", "Frames", "Fps", "Loop", "HoldLastFrame", "HitPoint" };
    private static readonly string[] Labels = { "Tên hoạt ảnh (mã)", "Danh sách khung hình", "FPS (khung hình/giây)", "Lặp", "Giữ khung hình cuối", "Mốc thực hiện hiệu ứng" };
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float height = EditorGUIUtility.singleLineHeight;
        if (!property.isExpanded) return height;
        foreach (string key in Keys)
            height += EditorGUIUtility.standardVerticalSpacing + EditorGUI.GetPropertyHeight(property.FindPropertyRelative(key), true);
        return height;
    }
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);
        var line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        property.isExpanded = EditorGUI.Foldout(line, property.isExpanded, new GUIContent(property.FindPropertyRelative("Name").stringValue), true);
        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            for (int i = 0; i < Keys.Length; i++)
            {
                var field = property.FindPropertyRelative(Keys[i]);
                line.y += line.height + EditorGUIUtility.standardVerticalSpacing;
                line.height = EditorGUI.GetPropertyHeight(field, true);
                EditorGUI.PropertyField(line, field, new GUIContent(Labels[i]), true);
            }
            EditorGUI.indentLevel--;
        }
        EditorGUI.EndProperty();
    }
}
#endif
