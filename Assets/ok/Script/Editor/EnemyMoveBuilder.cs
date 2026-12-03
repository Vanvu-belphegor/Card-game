#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Soạn chiêu và vòng lặp trên bản nháp; chỉ ghi asset khi người dùng xác nhận.
public class EnemyMoveBuilder : EditorWindow
{
    private const string Folder = "Assets/ok/Data/EnemyMoves";
    private EnemyData enemy;
    private EnemyMoveData editTarget, draft;
    private SerializedObject draftSO;
    private readonly List<MoveSlot> plan = new();
    private EnemyPattern pattern;
    private EnemyMoveData opening;
    private int maxRepeat = 2, tab;
    private Vector2 scroll;
    private string fileName = "NewMove";
    private string notice;
    private bool planDirty;
    private CardData sourceCard;
    private int sourceEffectIndex;
    private MoveTarget sourceTarget = MoveTarget.Self;
    private bool copyDamageAmount = true;

    [MenuItem("Tools/Chiêu địch/Trình tạo chiêu và ý định")]
    public static void Open()
    {
        var w = GetWindow<EnemyMoveBuilder>("Chiêu và ý định");
        w.minSize = new Vector2(520, 440);
    }
    private void OnEnable() { NewDraft(); }
    private void OnDisable() { if (draft != null && !AssetDatabase.Contains(draft)) DestroyImmediate(draft); }
    private void NewDraft(EnemyMoveData source = null)
    {
        if (draft != null && !AssetDatabase.Contains(draft)) DestroyImmediate(draft);
        editTarget = source;
        draft = source != null ? Instantiate(source) : CreateInstance<EnemyMoveData>();
        draft.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontUnloadUnusedAsset;
        if (source == null) { draft.Hits = 1; draft.DamageMultiplier = 1f; draft.EffectsFirst = true; }
        draftSO = new SerializedObject(draft);
        fileName = source != null ? source.name : "NewMove";
    }
    private void LoadEnemy(EnemyData value)
    {
        enemy = value; plan.Clear(); planDirty = false;
        if (enemy == null) { pattern = EnemyPattern.Sequence; opening = null; maxRepeat = 2; return; }
        pattern = enemy.Pattern; opening = enemy.OpeningMove; maxRepeat = Mathf.Max(1, enemy.MaxRepeat);
        if (enemy.Moves != null)
            foreach (var slot in enemy.Moves)
                if (slot != null) plan.Add(new MoveSlot { Move = slot.Move, Weight = slot.Weight });
    }
    private void OnGUI()
    {
        if (draft == null || draftSO == null) NewDraft();
        EditorGUILayout.LabelField("Trình tạo chiêu và ý định địch", EditorStyles.boldLabel);
        var next = (EnemyData)EditorGUILayout.ObjectField("Địch (EnemyData)", enemy, typeof(EnemyData), false);
        if (next != enemy && (!planDirty || EditorUtility.DisplayDialog("Bỏ bản nháp?", "Danh sách chiêu chưa lưu sẽ bị bỏ.", "Bỏ", "Quay lại"))) LoadEnemy(next);
        tab = GUILayout.Toolbar(tab, new[] { "Soạn chiêu", "Vòng chiêu", "Kiểm tra" });
        scroll = EditorGUILayout.BeginScrollView(scroll);
        if (tab == 0) DrawMove();
        else if (tab == 1) DrawPlan();
        else DrawValidation();
        EditorGUILayout.EndScrollView();
        if (!string.IsNullOrEmpty(notice)) EditorGUILayout.HelpBox(notice, MessageType.Info);
    }
    private void DrawMove()
    {
        var selected = (EnemyMoveData)EditorGUILayout.ObjectField("Chiêu có sẵn", editTarget, typeof(EnemyMoveData), false);
        if (selected != editTarget && EditorUtility.DisplayDialog("Nạp chiêu?", "Bản nháp đang soạn sẽ bị thay thế.", "Nạp", "Hủy")) NewDraft(selected);
        if (GUILayout.Button("Tạo bản nháp mới") && EditorUtility.DisplayDialog("Bản nháp mới", "Bỏ nội dung đang soạn?", "Tạo", "Hủy")) NewDraft();
        EditorGUILayout.Space();
        draftSO.Update();
        if (editTarget == null) fileName = EditorGUILayout.TextField("Tên file asset", fileName);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("1. Thông tin chiêu", EditorStyles.boldLabel);
            DrawField("DisplayName", "Tên hiển thị");
            DrawField("Icon", "Biểu tượng");
            DrawField("IntentType", "Loại ý định");
            DrawAnimationName();
        }
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("2. Đòn đánh", EditorStyles.boldLabel);
            DrawField("Hits", "Số nhát đánh");
            if (draftSO.FindProperty("Hits").intValue > 0)
            {
                DrawField("DamageMultiplier", "Hệ số sát thương");
                if (enemy != null)
                {
                    int baseDamage = EnemyMoveData.BaseDamage(enemy.AttackPower, draftSO.FindProperty("DamageMultiplier").floatValue);
                    EditorGUILayout.LabelField("Sát thương gốc mỗi nhát", baseDamage.ToString());
                }
                DrawField("LifestealPercent", "Hút máu (% máu làm mất)");
                DrawField("EffectsFirst", "Hiệu ứng trước đòn đánh");
            }
            else EditorGUILayout.HelpBox("Chiêu chỉ dùng hiệu ứng, không đánh.", MessageType.None);
        }
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox)) DrawEffects();
        draftSO.ApplyModifiedProperties();
        EditorGUILayout.HelpBox("Hiệu ứng chạy qua CÙNG hệ thống với lá bài (PerformEffectGA), người tung là chính con địch này nên Sức mạnh/Yếu của nó được tính. Đòn đánh chính nên dùng \"Số nhát\" để giữ AttackHeroGA và Perk phản đòn; \"Gây sát thương\" trong hiệu ứng dùng cho sát thương phụ cố định. Đặt số nhát = 0 nếu chỉ dùng hiệu ứng.", MessageType.Info);
        var errors = MoveErrors(draft);
        foreach (string e in errors) EditorGUILayout.HelpBox(e, MessageType.Error);
        if (draft.EffectsFirst && draft.HitCount > 0 && draft.Steps != null && draft.Steps.Count > 0)
            EditorGUILayout.HelpBox("Số ý định dựa trên trạng thái hiện tại. Buff/debuff trước đòn có thể làm sát thương thực tế thay đổi.", MessageType.Warning);
        using (new EditorGUI.DisabledScope(errors.Count > 0))
            if (GUILayout.Button(editTarget == null ? "Tạo asset chiêu" : "Lưu thay đổi chiêu", GUILayout.Height(30))) SaveMove();
        using (new EditorGUI.DisabledScope(editTarget == null || enemy == null))
            if (GUILayout.Button("Thêm chiêu đã lưu vào bản nháp vòng chiêu"))
            { plan.Add(new MoveSlot { Move = editTarget, Weight = 1 }); planDirty = true; tab = 1; }
    }
    private void DrawField(string name, string label)
    {
        var property = draftSO.FindProperty(name);
        EditorGUILayout.PropertyField(property, new GUIContent(label, property.tooltip), true);
    }
    private void DrawAnimationName()
    {
        var p = draftSO.FindProperty("AnimationName");
        var profile = enemy != null ? enemy.AnimationProfile : null;
        if (profile == null || profile.Entries == null) { EditorGUILayout.PropertyField(p, new GUIContent("Tên hoạt ảnh (tùy chọn)")); return; }
        var names = profile.Entries.Where(e => e != null && !string.IsNullOrWhiteSpace(e.Name)).Select(e => e.Name).Distinct().ToList();
        names.Insert(0, "");
        if (!names.Contains(p.stringValue)) names.Add(p.stringValue);
        var labels = names.Select(n => n == "" ? "Tự động (Attack/Skill)" : n).ToArray();
        int idx = Mathf.Max(0, names.IndexOf(p.stringValue));
        p.stringValue = names[EditorGUILayout.Popup("Hoạt ảnh", idx, labels)];
    }
    // Dùng chung hệ thống Effect với lá bài: effect nào khai báo dùng được cho Enemy thì chiêu địch dùng được.
    private static bool IsSupported(Effect effect) => effect != null && (effect.Users & EffectUsers.Enemy) != 0;

    // DealDamage/Lifesteal nhắm Hero; Choáng/Câm lặng/Yếu... lên Hero thì người soạn tự đổi ô "Nhắm vào"
    private static MoveTarget DefaultTargetFor(Effect effect) => effect is DealDamageEffect ? MoveTarget.Hero : MoveTarget.Self;

    private void ShowEffectMenu(int stepIndex, Type current, Rect rect)
    {
        var menu = new GenericMenu();
        foreach (var c in EffectListUI.ChoicesFor(EffectUsers.Enemy))
        {
            Type t = c.Type;
            menu.AddItem(new GUIContent(c.Path), t == current, () =>
            {
                draftSO.Update();
                var effect = draftSO.FindProperty("Steps").GetArrayElementAtIndex(stepIndex).FindPropertyRelative("Effect");
                effect.managedReferenceValue = EffectListUI.Create(t);
                draftSO.ApplyModifiedProperties();
                Repaint();
            });
        }
        menu.DropDown(rect);
    }

    private void ShowAddMenu(Rect rect)
    {
        var menu = new GenericMenu();
        foreach (var c in EffectListUI.ChoicesFor(EffectUsers.Enemy))
        {
            Type t = c.Type;
            menu.AddItem(new GUIContent(c.Path), false, () =>
            {
                draftSO.Update();
                Effect effect = EffectListUI.Create(t);
                AppendEffect(draftSO.FindProperty("Steps"), DefaultTargetFor(effect), effect);
                draftSO.ApplyModifiedProperties();
                Repaint();
            });
        }
        menu.DropDown(rect);
    }

    private void DrawEffects()
    {
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("3. Các hiệu ứng của chiêu", EditorStyles.boldLabel);
        var steps = draftSO.FindProperty("Steps");
        if (steps.arraySize == 0)
            EditorGUILayout.HelpBox("Chưa có hiệu ứng. Bấm \"+ Thêm hiệu ứng\": danh sách giống hệt lá bài, chỉ ẩn các hiệu ứng riêng của Hero (rút bài, tìm bài...).", MessageType.Info);
        int remove = -1, moveFrom = -1, moveTo = -1;
        for (int i = 0; i < steps.arraySize; i++)
        {
            var step = steps.GetArrayElementAtIndex(i);
            var effect = step.FindPropertyRelative("Effect");
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField("Hiệu ứng " + (i + 1), EditorStyles.boldLabel);
                    using (new EditorGUI.DisabledScope(i == 0))
                        if (GUILayout.Button("↑", GUILayout.Width(27))) { moveFrom = i; moveTo = i - 1; }
                    using (new EditorGUI.DisabledScope(i == steps.arraySize - 1))
                        if (GUILayout.Button("↓", GUILayout.Width(27))) { moveFrom = i; moveTo = i + 1; }
                    if (GUILayout.Button("Xóa", GUILayout.Width(48))) remove = i;
                }
                var target = step.FindPropertyRelative("Target");
                target.intValue = EditorGUILayout.Popup("Nhắm vào", Mathf.Clamp(target.intValue, 0, 2), new[] { "Người chơi (Hero)", "Bản thân (Self)", "Cả đội địch (AllAllies)" });
                var current = effect.managedReferenceValue as Effect;
                Rect pick = EditorGUILayout.GetControlRect();
                pick = EditorGUI.PrefixLabel(pick, new GUIContent("Làm gì"));
                if (GUI.Button(pick, EffectListUI.LabelOf(current?.GetType()), EditorStyles.popup)) ShowEffectMenu(i, current?.GetType(), pick);
                if (current != null && !IsSupported(current)) EditorGUILayout.HelpBox("Effect này chỉ dành cho lá bài của Hero (vd: rút bài), địch không dùng được. Hãy chọn loại khác.", MessageType.Warning);
                else if (current != null) EffectListUI.DrawFields(effect);
            }
        }
        if (remove >= 0) { steps.DeleteArrayElementAtIndex(remove); draftSO.ApplyModifiedProperties(); GUIUtility.ExitGUI(); }
        if (moveFrom >= 0) { steps.MoveArrayElement(moveFrom, moveTo); draftSO.ApplyModifiedProperties(); GUIUtility.ExitGUI(); }
        Rect addRect = EditorGUILayout.GetControlRect(false, 26);
        if (GUI.Button(addRect, "+ Thêm hiệu ứng  ▾")) ShowAddMenu(addRect);
        DrawCopyFromCard(steps);
    }

    private static void AppendEffect(SerializedProperty steps, MoveTarget target, Effect effect)
    {
        int index = steps.arraySize;
        steps.arraySize++;
        var step = steps.GetArrayElementAtIndex(index);
        step.FindPropertyRelative("Target").intValue = (int)target;
        step.FindPropertyRelative("Effect").managedReferenceValue = effect;
    }

    // Tùy chọn sao chép cả thông số Effect đã cấu hình trong CardData, không sửa lá bài nguồn.
    private void DrawCopyFromCard(SerializedProperty steps)
    {
        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("4. Nhập từ lá bài có sẵn (tùy chọn)", EditorStyles.boldLabel);
        var picked = (CardData)EditorGUILayout.ObjectField("Lá bài nguồn", sourceCard, typeof(CardData), false);
        if (picked != sourceCard) { sourceCard = picked; sourceEffectIndex = 0; }
        if (sourceCard == null) return;
        DrawCopyDamage(sourceCard);
        var options = CompatibleEffects(sourceCard);
        if (options.Count == 0)
        {
            EditorGUILayout.LabelField("Lá bài không có hiệu ứng nào địch dùng được để sao chép.", EditorStyles.wordWrappedMiniLabel);
            return;
        }
        sourceEffectIndex = EditorGUILayout.Popup("Hiệu ứng nguồn", Mathf.Clamp(sourceEffectIndex, 0, options.Count - 1), options.Select(x => x.label).ToArray());
        sourceTarget = (MoveTarget)EditorGUILayout.Popup("Mục tiêu mới", (int)sourceTarget, new[] { "Người chơi (Hero)", "Bản thân (Self)", "Cả đội địch (AllAllies)" });
        if (!GUILayout.Button("Sao chép hiệu ứng vào chiêu")) return;
        // Instantiate tạo bản sao độc lập của dữ liệu SerializeReference; không chia sẻ managed reference với asset nguồn.
        var copy = Instantiate(sourceCard);
        try
        {
            var copied = CompatibleEffects(copy);
            if (sourceEffectIndex < copied.Count)
            {
                AppendEffect(steps, sourceTarget, copied[sourceEffectIndex].effect);
                draftSO.ApplyModifiedProperties();
            }
        }
        finally { DestroyImmediate(copy); }
        GUIUtility.ExitGUI();
    }

    private void DrawCopyDamage(CardData card)
    {
        var damage = new List<DealDamageEffect>();
        if (card.ManualTargetEffect is DealDamageEffect manual) damage.Add(manual);
        if (card.OtherEffects != null)
            foreach (var step in card.OtherEffects)
                if (step?.Effect is DealDamageEffect hit) damage.Add(hit);
        if (damage.Count == 0) return;
        var amounts = new List<int>();
        foreach (var hit in damage)
            if (hit.TryGetStat(out _, out int amount)) amounts.Add(amount);
        EditorGUILayout.HelpBox($"Lá bài có {damage.Count} hiệu ứng gây sát thương. Có thể chuyển thành {damage.Count} nhát đánh vào Hero. Không sao chép loại sát thương/TargetMode của lá bài, vì Enemy dùng AttackHeroGA.", MessageType.Info);
        bool uniform = amounts.Count == damage.Count && amounts.All(a => a == amounts[0]) && amounts[0] >= 0;
        bool canConvert = uniform && enemy != null && enemy.AttackPower > 0;
        if (canConvert)
            copyDamageAmount = EditorGUILayout.ToggleLeft($"Đặt hệ số để đạt {amounts[0]} sát thương gốc/nhát với ATK hiện tại ({enemy.AttackPower})", copyDamageAmount);
        else EditorGUILayout.LabelField("Chỉ nhập số nhát; chọn Enemy có ATK > 0 và các nhát cùng sát thương để quy đổi hệ số.", EditorStyles.wordWrappedMiniLabel);
        if (GUILayout.Button("Nhập số nhát đánh từ lá bài", GUILayout.Height(26)))
        {
            if (!EditorUtility.DisplayDialog("Nhập đòn đánh", "Thay số nhát của bản nháp? Đòn đánh sẽ nhắm Hero và dùng công thức sát thương của Enemy.", "Nhập", "Hủy")) return;
            draftSO.FindProperty("Hits").intValue = damage.Count;
            if (canConvert && copyDamageAmount)
                draftSO.FindProperty("DamageMultiplier").floatValue = (float)amounts[0] / enemy.AttackPower;
            draftSO.FindProperty("IntentType").intValue = (int)EnemyIntentType.Attack;
            draftSO.ApplyModifiedProperties();
            GUIUtility.ExitGUI();
        }
    }

    private static List<(string label, Effect effect)> CompatibleEffects(CardData card)
    {
        var list = new List<(string, Effect)>();
        if (IsSupported(card.ManualTargetEffect)) list.Add(("Mục tiêu tay: " + card.ManualTargetEffect.TagKey, card.ManualTargetEffect));
        if (card.OtherEffects != null)
            for (int i = 0; i < card.OtherEffects.Count; i++)
            {
                var effect = card.OtherEffects[i]?.Effect;
                if (IsSupported(effect)) list.Add(($"Hiệu ứng {i + 1}: {effect.TagKey}", effect));
            }
        return list;
    }

    private static List<string> MoveErrors(EnemyMoveData m)
    {
        var errors = new List<string>();
        if (m == null) { errors.Add("Chưa chọn chiêu."); return errors; }
        if (m.Hits < 0) errors.Add("Số nhát không được âm.");
        if (m.DamageMultiplier < 0 || float.IsNaN(m.DamageMultiplier) || float.IsInfinity(m.DamageMultiplier)) errors.Add("Hệ số sát thương phải là số hữu hạn không âm.");
        if (m.Steps != null)
            for (int i = 0; i < m.Steps.Count; i++)
            {
                var step = m.Steps[i];
                if (step == null || step.Effect == null) errors.Add($"Bước {i + 1}: thiếu hiệu ứng.");
                else if (step.Effect is SummonEffect summon && (summon.Spawn == null || summon.Spawn.Enemy == null)) errors.Add($"Bước {i + 1}: Triệu hồi chưa chọn EnemyData.");
                else if (!IsSupported(step.Effect)) errors.Add($"Bước {i + 1}: {step.Effect.GetType().Name} chỉ dành cho Hero, địch không dùng được.");
            }
        return errors;
    }
    private static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/ok/Data", "EnemyMoves");
    }
    private void SaveMove()
    {
        if (MoveErrors(draft).Count > 0) return;
        if (editTarget != null)
        {
            if (!EditorUtility.DisplayDialog("Cập nhật chiêu", "Ghi đè nội dung chiêu đã chọn? Mọi EnemyData đang dùng chiêu này sẽ cùng thay đổi.", "Cập nhật", "Hủy")) return;
            Undo.RecordObject(editTarget, "Sửa chiêu địch");
            string oldName = editTarget.name;
            var flags = draft.hideFlags; draft.hideFlags = HideFlags.None;
            EditorUtility.CopySerialized(draft, editTarget); draft.hideFlags = flags;
            editTarget.name = oldName; EditorUtility.SetDirty(editTarget);
        }
        else
        {
            string n = (fileName ?? "").Trim();
            if (n.Length == 0 || n.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || n.Contains("/") || n.Contains("\\")) { notice = "Tên file không hợp lệ."; return; }
            EnsureFolder(); string path = AssetDatabase.GenerateUniqueAssetPath($"{Folder}/{n}.asset");
            if (!EditorUtility.DisplayDialog("Tạo chiêu", "Tạo asset mới tại " + path + "?", "Tạo", "Hủy")) return;
            editTarget = Instantiate(draft); editTarget.hideFlags = HideFlags.None;
            AssetDatabase.CreateAsset(editTarget, path);
        }
        AssetDatabase.SaveAssets(); notice = "Đã lưu " + AssetDatabase.GetAssetPath(editTarget);
        Selection.activeObject = editTarget;
        NewDraft(editTarget);
    }
    private void DrawPlan()
    {
        if (enemy == null) { EditorGUILayout.HelpBox("Chọn EnemyData ở phía trên.", MessageType.Info); return; }
        EditorGUILayout.HelpBox("Danh sách rỗng và không có chiêu mở màn = đánh thường kiểu cũ. Trọng số chỉ dùng khi chọn ngẫu nhiên.", MessageType.Info);
        EditorGUI.BeginChangeCheck();
        pattern = (EnemyPattern)EditorGUILayout.EnumPopup("Kiểu vòng chiêu", pattern);
        opening = (EnemyMoveData)EditorGUILayout.ObjectField("Chiêu mở màn", opening, typeof(EnemyMoveData), false);
        if (pattern == EnemyPattern.WeightedRandom) maxRepeat = Mathf.Max(1, EditorGUILayout.IntField("Lặp liên tiếp tối đa", maxRepeat));
        for (int i = 0; i < plan.Count; i++)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label($"{i + 1}.", GUILayout.Width(25));
                    plan[i].Move = (EnemyMoveData)EditorGUILayout.ObjectField(plan[i].Move, typeof(EnemyMoveData), false);
                    if (GUILayout.Button("↑", GUILayout.Width(28)) && i > 0) { (plan[i-1], plan[i]) = (plan[i], plan[i-1]); planDirty = true; }
                    if (GUILayout.Button("↓", GUILayout.Width(28)) && i + 1 < plan.Count) { (plan[i+1], plan[i]) = (plan[i], plan[i+1]); planDirty = true; }
                    if (GUILayout.Button("X", GUILayout.Width(28))) { plan.RemoveAt(i); planDirty = true; i--; continue; }
                }
                if (pattern == EnemyPattern.WeightedRandom) plan[i].Weight = Mathf.Max(1, EditorGUILayout.IntField("Trọng số", plan[i].Weight));
                var m = plan[i].Move;
                if (m != null) EditorGUILayout.LabelField($"{m.Label} | {m.HitCount} nhát | ×{m.Multiplier:0.##}", EditorStyles.miniLabel);
            }
        }
        if (EditorGUI.EndChangeCheck()) planDirty = true;
        if (GUILayout.Button("Thêm ô chiêu")) { plan.Add(new MoveSlot()); planDirty = true; }
        if (GUILayout.Button("Nạp lại danh sách từ EnemyData") && EditorUtility.DisplayDialog("Nạp lại", "Bỏ bản nháp chưa lưu?", "Nạp", "Hủy")) LoadEnemy(enemy);
        bool valid = plan.All(s => s.Move != null && MoveErrors(s.Move).Count == 0) && (opening == null || MoveErrors(opening).Count == 0);
        if (!valid) EditorGUILayout.HelpBox("Có ô trống hoặc chiêu không hợp lệ. Sửa trước khi lưu.", MessageType.Error);
        using (new EditorGUI.DisabledScope(!valid))
            if (GUILayout.Button("Lưu vòng chiêu vào EnemyData", GUILayout.Height(34))) SavePlan();
    }
    private void SavePlan()
    {
        if (!EditorUtility.DisplayDialog("Lưu vòng chiêu", "Cập nhật riêng các trường chiêu của " + enemy.name + "? Không sửa HP, Perk hoặc hoạt ảnh.", "Lưu", "Hủy")) return;
        Undo.RecordObject(enemy, "Lưu vòng chiêu");
        var so = new SerializedObject(enemy);
        var list = so.FindProperty("<Moves>k__BackingField");
        list.arraySize = plan.Count;
        for (int i = 0; i < plan.Count; i++)
        {
            var item = list.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("Move").objectReferenceValue = plan[i].Move;
            item.FindPropertyRelative("Weight").intValue = Mathf.Max(1, plan[i].Weight);
        }
        so.FindProperty("<Pattern>k__BackingField").intValue = (int)pattern;
        so.FindProperty("<OpeningMove>k__BackingField").objectReferenceValue = opening;
        so.FindProperty("<MaxRepeat>k__BackingField").intValue = maxRepeat;
        so.ApplyModifiedProperties(); EditorUtility.SetDirty(enemy); AssetDatabase.SaveAssets(); planDirty = false;
        notice = "Đã lưu vòng chiêu cho " + enemy.name;
    }
    private void DrawValidation()
    {
        EditorGUILayout.LabelField("Kiểm tra chiêu đang soạn", EditorStyles.boldLabel);
        foreach (var e in MoveErrors(draft)) EditorGUILayout.HelpBox(e, MessageType.Error);
        if (MoveErrors(draft).Count == 0) EditorGUILayout.HelpBox("Bản nháp không có lỗi cấu trúc cơ bản.", MessageType.Info);
        if (enemy == null) return;
        EditorGUILayout.LabelField("Kiểm tra vòng chiêu (bản nháp)", EditorStyles.boldLabel);
        var moves = plan.Select(s => s.Move).ToList(); if (opening != null) moves.Insert(0, opening);
        if (moves.Count == 0) EditorGUILayout.HelpBox("Địch dùng đòn đánh mặc định.", MessageType.Info);
        if (pattern == EnemyPattern.WeightedRandom && plan.Where(s => s.Move != null).Select(s => s.Move).Distinct().Count() < 2)
            EditorGUILayout.HelpBox("Chỉ có tối đa một chiêu khác nhau: không thể giới hạn lặp khi không có lựa chọn thay thế.", MessageType.Warning);
        foreach (var m in moves.Distinct())
        {
            foreach (var e in MoveErrors(m)) EditorGUILayout.HelpBox((m != null ? m.Label + ": " : "") + e, MessageType.Error);
            if (m == null) continue;
            if (m.Icon == null) EditorGUILayout.HelpBox(m.Label + ": chưa có icon, dùng chữ dự phòng.", MessageType.Warning);
            if (enemy.AnimationProfile != null && !enemy.AnimationProfile.TryGet(m.ResolvedAnimation, out _))
                EditorGUILayout.HelpBox(m.Label + ": không có hoạt ảnh " + m.ResolvedAnimation + " (game vẫn chạy).", MessageType.Warning);
        }
        EditorGUILayout.HelpBox("Giáp giữ nguyên luật hiện tại: không tự hết cuối lượt. Tích lực là chiêu không đánh; đặt đòn mạnh sau nó trong Sequence.", MessageType.Info);
    }
}
#endif
