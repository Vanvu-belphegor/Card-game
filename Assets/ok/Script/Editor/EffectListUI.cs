#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Giao diện "Danh sách hiệu ứng" GỘP cho Card Designer.
//
// Trước đây có 2 chỗ: "Manual Target Effect" và "Other Effects" (mỗi dòng gồm Target Mode + Effect).
// Bây giờ chỉ còn MỘT danh sách. Mỗi khối = 1 hiệu ứng, gồm:
//    Nhắm vào : ai bị ảnh hưởng (hoặc "Người chơi kéo bài vào địch")
//    Làm gì   : loại hiệu ứng (chọn theo nhóm)
//    + các thông số hiện sẵn, đặt tên tiếng Việt
//
// DỮ LIỆU KHÔNG ĐỔI: "Người chơi kéo bài vào địch" vẫn được lưu vào CardData.ManualTargetEffect,
// các mục còn lại vẫn vào CardData.OtherEffects. Các lá bài cũ mở lên là dùng được ngay.
//
// Thêm effect/target mode mới trong code: không bắt buộc sửa file này. Loại mới tự xuất hiện
// (nhóm "Khác", tên tự đẹp hóa). Muốn tên tiếng Việt thì thêm một dòng vào EffectNames / TargetNames.
public static class EffectListUI
{
    private const string EffectField = "<Effect>k__BackingField";
    private const string TargetField = "<TargetMode>k__BackingField";
    private const string ManualLabel = "Người chơi kéo bài vào địch";

    // ── Tên tiếng Việt ───────────────────────────────────────────────

    // (tên class, nhóm, tên hiển thị). Thứ tự ở đây = thứ tự trong menu.
    private static readonly (string type, string group, string label)[] EffectNames =
    {
        ("DealDamageEffect",         "Chiến đấu", "Gây sát thương"),
        ("AddStatusEffectEffect",    "Chiến đấu", "Thêm trạng thái (Giáp, Cháy, Độc...)"),
        ("AddPerkEffect",            "Chiến đấu", "Thêm Perk"),
        ("HealEffect",               "Chiến đấu", "Hồi máu"),
        ("LifestealEffect",          "Chiến đấu", "Gây sát thương và hút máu"),
        ("SummonEffect",             "Chiến đấu", "Triệu hồi địch"),
        ("DrawCardsEffect",          "Bài",       "Rút bài"),
        ("FindAndDrawCardsEffect",   "Bài",       "Tìm bài đưa lên tay"),
        ("MultiplyCardPowerEffect",  "Bài",       "Nhân sức mạnh lá khác trong tay"),
    };

    private static readonly (string type, string label)[] TargetNames =
    {
        ("AllEnemiesTM",   "Tất cả kẻ địch"),
        ("RandomEnemyTM",  "Một kẻ địch ngẫu nhiên"),
        ("HeroTM",         "Bản thân (Hero)"),
        ("NoTM",           "Không cần mục tiêu (rút bài, tìm bài...)"),
    };

    // Tên field (trong class Effect/CardFilter) -> (nhãn, gợi ý khi rê chuột)
    private static readonly Dictionary<string, (string label, string tip)> FieldNames = new()
    {
        ["damageAmount"]     = ("Lượng sát thương", "Sát thương gốc (chưa tính Sức mạnh, buff...)"),
        ["drawAmount"]       = ("Số lá rút", ""),
        ["statusEffectType"] = ("Loại trạng thái", ""),
        ["stackCount"]       = ("Số stack", "Số stack gốc của trạng thái"),
        ["perkData"]         = ("Perk", ""),
        ["healAmount"]       = ("Lượng hồi", "Số máu hồi (hoặc % máu tối đa nếu bật ô bên dưới)"),
        ["percentOfMaxHealth"] = ("Hồi theo % máu tối đa", "Bật: Lượng hồi là % máu tối đa của từng mục tiêu"),
        ["lifestealPercent"] = ("Hút máu (%)", "Hồi lại % lượng máu thực sự làm mục tiêu mất (giáp chặn thì không hút)"),
        ["spawn"]            = ("Địch được triệu hồi", "Chọn EnemyData; có thể ghi đè máu, sát thương, giáp, perk riêng"),
        ["count"]            = ("Số lượng", "Số địch triệu hồi mỗi lần"),
        ["damageType"]       = ("Loại sát thương", "Physical/Magical nhận Strength-Weak-Vulnerable; True bỏ qua giáp và mọi hệ số"),
        ["overrideDuration"] = ("Ghi đè thời hạn", "Bật: bỏ qua thời hạn trong PerkData, dùng thời hạn bên dưới"),
        ["duration"]         = ("Thời hạn", ""),
        ["allowDuplicate"]   = ("Cho phép nhận trùng", "Tắt: đã có perk này rồi thì không nhận thêm. Bật: nhận thêm một bản nữa"),
        ["filter"]           = ("Bộ lọc bài (để trống = mọi lá)", "Chỉ những lá khớp bộ lọc mới bị tác động"),
        ["zones"]            = ("Tìm ở đâu", "Tick vùng được phép tìm bài"),
        ["mode"]             = ("Cách chọn", "Ngẫu nhiên: tự bốc. Người chơi chọn: hiện danh sách"),
        ["maxCards"]         = ("Số lá tối đa (0 = tất cả)", ""),
        ["factor"]           = ("Hệ số nhân", ""),
        // bên trong CardFilter
        ["type"]             = ("Loại lá", "Không lọc = bỏ qua điều kiện này"),
        ["anyOf"]            = ("Có ÍT NHẤT MỘT nhãn", "Để trống = bỏ qua"),
        ["allOf"]            = ("Có TẤT CẢ các nhãn", ""),
        ["noneOf"]           = ("KHÔNG được có nhãn", ""),
        ["cards"]            = ("Chỉ các lá cụ thể", "Kéo asset CardData vào. Để trống = bỏ qua"),
    };

    private static readonly Dictionary<string, string> EnumNames = new()
    {
        ["ARMOR"] = "Giáp", ["BURN"] = "Cháy (Burn)", ["POISON"] = "Độc (Poison)", ["STRENGTH"] = "Sức mạnh",
        ["WEAK"] = "Yếu (Weak)", ["VULNERABLE"] = "Dễ tổn thương",
        ["STUN"] = "Choáng (Stun)", ["SILENCE"] = "Câm lặng (Silence)",
        ["Random"] = "Ngẫu nhiên", ["PlayerChoice"] = "Người chơi chọn",
        ["None"] = "Không lọc", ["Attack"] = "Tấn công", ["Skill"] = "Kỹ năng", ["Power"] = "Năng lực",
    };

    private static string StatusVi(StatusEffectType s)
    {
        if (!EnumNames.TryGetValue(s.ToString(), out string v)) return s.ToString();
        int paren = v.IndexOf(" (", StringComparison.Ordinal);
        return paren > 0 ? v.Substring(0, paren) : v;   // "Cháy (Burn)" -> "Cháy"
    }

    // ── Trạng thái dùng chung ────────────────────────────────────────
    private static Action pending;      // việc cần làm SAU khi vẽ xong (thêm/xóa/đổi loại)
    private static Action repaintHook;

    // ═════════════════════════════════════════════════════════════════
    //  VẼ DANH SÁCH
    // ═════════════════════════════════════════════════════════════════
    public static void Draw(SerializedObject so, SerializedProperty pManual, SerializedProperty pOther, Action repaint)
    {
        repaintHook = repaint;
        pending = null;

        bool hasManual = HasValue(pManual);
        int number = 0;
        int count = (hasManual ? 1 : 0) + pOther.arraySize;

        if (count == 0)
            EditorGUILayout.HelpBox("Chưa có hiệu ứng nào. Bấm \"+ Thêm hiệu ứng\" bên dưới.", MessageType.Info);

        if (hasManual)
            DrawRow(++number, true, -1, pManual, null, so, pManual, pOther);

        for (int i = 0; i < pOther.arraySize; i++)
        {
            SerializedProperty el = pOther.GetArrayElementAtIndex(i);
            DrawRow(++number, false, i, el.FindPropertyRelative(EffectField), el.FindPropertyRelative(TargetField),
                so, pManual, pOther);
        }

        if (GUILayout.Button("+ Thêm hiệu ứng  ▾", GUILayout.Height(26)))
            ShowAddMenu(so, pManual, pOther);

        // Chạy việc chờ SAU khi vẽ xong để không làm hỏng layout IMGUI
        if (pending != null)
        {
            Action job = pending;
            pending = null;
            job();
            so.ApplyModifiedProperties();
            GUIUtility.ExitGUI();
        }
    }

    private static void DrawRow(int number, bool manual, int index, SerializedProperty effect, SerializedProperty target,
        SerializedObject so, SerializedProperty pManual, SerializedProperty pOther)
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Hiệu ứng " + number, EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(new GUIContent("Xóa", "Xóa hiệu ứng này"), GUILayout.Width(48)))
                    pending = () => Remove(so, pManual, pOther, manual, index);
            }

            // 1) Nhắm vào ai
            List<TargetOption> options = TargetOptions();
            int cur = manual ? 0 : IndexOfTarget(options, TypeOf(target, typeof(TargetMode)));
            int picked = PopupWithPlaceholder(
                new GUIContent("Nhắm vào", "Ai bị hiệu ứng này tác động"),
                cur, options.Select(o => o.Label).ToList(), "— chọn mục tiêu —");
            if (picked >= 0)
            {
                TargetOption opt = options[picked];
                pending = () => ChangeTarget(so, pManual, pOther, manual, index, opt);
            }

            // 2) Làm gì
            Type effType = TypeOf(effect, typeof(Effect));
            string effLabel = effType == null ? "— chọn hiệu ứng —" : EffectLabel(effType);
            Rect r = EditorGUILayout.GetControlRect();
            r = EditorGUI.PrefixLabel(r, new GUIContent("Làm gì", "Loại hiệu ứng"));
            if (EditorGUI.DropdownButton(r, new GUIContent(effLabel), FocusType.Keyboard))
                ShowEffectMenu(so, pManual, pOther, manual, index, effType, r);

            // 3) Thông số
            EditorGUI.indentLevel++;
            DrawEffectFields(effect);
            EditorGUI.indentLevel--;
        }
    }

    private static void DrawEffectFields(SerializedProperty effect)
    {
        if (!HasValue(effect)) return;

        SerializedProperty it = effect.Copy();
        SerializedProperty end = it.GetEndProperty();
        bool enter = true, any = false;
        while (it.NextVisible(enter) && !SerializedProperty.EqualContents(it, end))
        {
            enter = false;
            any = true;
            DrawField(it);
        }
        if (!any) EditorGUILayout.LabelField("(Hiệu ứng này không có thông số)", EditorStyles.miniLabel);
    }

    private static void DrawField(SerializedProperty p)
    {
        GUIContent content = ContentFor(p);

        if (p.propertyType == SerializedPropertyType.Enum)
        {
            if (p.name == "zones") DrawZones(p, content);
            else DrawEnum(p, content);
            return;
        }

        // CardFilter: vẽ từng ô con với tên tiếng Việt
        if (p.propertyType == SerializedPropertyType.Generic && !p.isArray && p.type == "CardFilter")
        {
            p.isExpanded = EditorGUILayout.Foldout(p.isExpanded, content, true);
            if (p.isExpanded)
            {
                EditorGUI.indentLevel++;
                SerializedProperty it = p.Copy();
                SerializedProperty end = it.GetEndProperty();
                bool enter = true;
                while (it.NextVisible(enter) && !SerializedProperty.EqualContents(it, end))
                {
                    enter = false;
                    DrawField(it);
                }
                EditorGUI.indentLevel--;
            }
            return;
        }

        EditorGUILayout.PropertyField(p, content, true);
    }

    private static GUIContent ContentFor(SerializedProperty p)
    {
        if (FieldNames.TryGetValue(p.name, out var f)) return new GUIContent(f.label, f.tip);
        return new GUIContent(ObjectNames.NicifyVariableName(p.name));
    }

    private static void DrawEnum(SerializedProperty p, GUIContent content)
    {
        string[] names = p.enumNames;
        string[] shown = names.Select(n => EnumNames.TryGetValue(n, out string v) ? v : ObjectNames.NicifyVariableName(n)).ToArray();
        int idx = Mathf.Clamp(p.enumValueIndex, 0, Mathf.Max(0, names.Length - 1));
        EditorGUI.BeginChangeCheck();
        int ni = EditorGUILayout.Popup(content, idx, shown);
        if (EditorGUI.EndChangeCheck()) p.enumValueIndex = ni;
    }

    // CardZoneMask (cờ): hai ô tick thay cho ô thả xuống nhiều lựa chọn
    private static void DrawZones(SerializedProperty p, GUIContent content)
    {
        int v = p.enumValueFlag;
        Rect r = EditorGUILayout.GetControlRect();
        r = EditorGUI.PrefixLabel(r, content);
        float half = r.width * 0.5f;
        bool a = EditorGUI.ToggleLeft(new Rect(r.x, r.y, half, r.height), "Bộ bài", (v & (int)CardZoneMask.DrawPile) != 0);
        bool b = EditorGUI.ToggleLeft(new Rect(r.x + half, r.y, half, r.height), "Bài bỏ", (v & (int)CardZoneMask.DiscardPile) != 0);
        int nv = (a ? (int)CardZoneMask.DrawPile : 0) | (b ? (int)CardZoneMask.DiscardPile : 0);
        if (nv != v) p.enumValueFlag = nv;
    }

    // Ô thả xuống; nếu giá trị hiện tại chưa hợp lệ thì có thêm dòng gợi ý ở đầu.
    // Trả về chỉ số được chọn trong `labels`, hoặc -1 nếu người dùng không đổi.
    private static int PopupWithPlaceholder(GUIContent label, int current, List<string> labels, string placeholder)
    {
        var opts = new List<string>();
        int offset = 0;
        if (current < 0) { opts.Add(placeholder); offset = 1; }
        opts.AddRange(labels);

        int shown = current < 0 ? 0 : current;
        int picked = EditorGUILayout.Popup(label, shown, opts.ToArray());
        if (picked == shown) return -1;
        int real = picked - offset;
        return real >= 0 ? real : -1;
    }

    // ═════════════════════════════════════════════════════════════════
    //  DANH SÁCH LỰA CHỌN
    // ═════════════════════════════════════════════════════════════════
    private class TargetOption
    {
        public string Label;
        public Type Type;   // null = "Người chơi kéo bài vào địch" (Manual Target)
    }

    private static List<TargetOption> TargetOptions()
    {
        var list = new List<TargetOption> { new TargetOption { Label = ManualLabel, Type = null } };
        List<Type> types = TypeCache.GetTypesDerivedFrom<TargetMode>().Where(t => !t.IsAbstract).ToList();

        foreach (var (name, label) in TargetNames)
        {
            Type t = types.FirstOrDefault(x => x.Name == name);
            if (t == null) continue;
            list.Add(new TargetOption { Label = label, Type = t });
            types.Remove(t);
        }
        foreach (Type t in types.OrderBy(x => x.Name))
            list.Add(new TargetOption { Label = ObjectNames.NicifyVariableName(t.Name), Type = t });
        return list;
    }

    private static int IndexOfTarget(List<TargetOption> options, Type type)
    {
        if (type == null) return -1;
        for (int i = 0; i < options.Count; i++)
            if (options[i].Type == type) return i;
        return -1;
    }

    private class EffectOption
    {
        public Type Type;
        public string Group;
        public string Label;
        public string Path => Group + "/" + Label;
    }

    private static List<EffectOption> EffectOptions()
    {
        var list = new List<EffectOption>();
        List<Type> types = TypeCache.GetTypesDerivedFrom<Effect>().Where(t => !t.IsAbstract).ToList();

        foreach (var (name, group, label) in EffectNames)
        {
            Type t = types.FirstOrDefault(x => x.Name == name);
            if (t == null) continue;
            list.Add(new EffectOption { Type = t, Group = group, Label = label });
            types.Remove(t);
        }
        foreach (Type t in types.OrderBy(x => x.Name))
            list.Add(new EffectOption { Type = t, Group = "Khác", Label = ObjectNames.NicifyVariableName(t.Name) });
        return list;
    }

    private static string EffectLabel(Type t)
    {
        EffectOption o = EffectOptions().FirstOrDefault(x => x.Type == t);
        return o != null ? o.Label : ObjectNames.NicifyVariableName(t.Name);
    }

    // ═════════════════════════════════════════════════════════════════
    //  API DÙNG CHUNG (EnemyMoveBuilder và các cửa sổ khác gọi, để mọi nơi cùng một danh sách + cùng cách vẽ)
    // ═════════════════════════════════════════════════════════════════
    public struct EffectChoice
    {
        public Type Type;
        public string Group;
        public string Label;
        public string Path => Group + "/" + Label;
    }

    // Danh sách effect (đã Việt hóa, đã nhóm) mà `users` được phép dùng. Effect mới tự xuất hiện, không cần sửa menu.
    public static List<EffectChoice> ChoicesFor(EffectUsers users)
    {
        var list = new List<EffectChoice>();
        foreach (EffectOption o in EffectOptions())
        {
            try
            {
                var probe = (Effect)Activator.CreateInstance(o.Type);
                if ((probe.Users & users) == 0) continue;
            }
            catch (Exception) { continue; }
            list.Add(new EffectChoice { Type = o.Type, Group = o.Group, Label = o.Label });
        }
        return list;
    }

    public static string LabelOf(Type effectType) => effectType == null ? "— chọn hiệu ứng —" : EffectLabel(effectType);
    public static Effect Create(Type effectType) => (Effect)NewEffect(effectType);
    public static void DrawFields(SerializedProperty effect) => DrawEffectFields(effect);

    // ═════════════════════════════════════════════════════════════════
    //  MENU
    // ═════════════════════════════════════════════════════════════════
    private static void ShowEffectMenu(SerializedObject so, SerializedProperty pManual, SerializedProperty pOther,
        bool manual, int index, Type current, Rect rect)
    {
        var menu = new GenericMenu();
        foreach (EffectChoice o in ChoicesFor(EffectUsers.Hero)) // lá bài: ẩn hiệu ứng chỉ dành cho địch (Triệu hồi)
        {
            Type t = o.Type;
            menu.AddItem(new GUIContent(o.Path), t == current, () =>
            {
                so.Update();
                SerializedProperty eff = EffectProp(pManual, pOther, manual, index);
                if (eff != null) eff.managedReferenceValue = NewEffect(t);
                so.ApplyModifiedProperties();
                repaintHook?.Invoke();
            });
        }
        menu.DropDown(rect);
    }

    // Menu "+ Thêm hiệu ứng": các mẫu dựng sẵn (đã chọn sẵn mục tiêu hợp lý)
    private static void ShowAddMenu(SerializedObject so, SerializedProperty pManual, SerializedProperty pOther)
    {
        var menu = new GenericMenu();
        bool hasManual = HasValue(pManual);

        void Add(string path, Type effect, Type target, Action<object> init)
        {
            if (target == null && hasManual)
            {
                menu.AddDisabledItem(new GUIContent(path + "  (lá đã có hiệu ứng kéo vào địch)"));
                return;
            }
            menu.AddItem(new GUIContent(path), false, () =>
            {
                AddEffect(so, pManual, pOther, effect, target, init);
                repaintHook?.Invoke();
            });
        }

        // Sát thương
        Add("Chiến đấu/Gây sát thương/Người chơi kéo vào địch", typeof(DealDamageEffect), null, o => SetField(o, "damageAmount", 5));
        Add("Chiến đấu/Gây sát thương/Tất cả kẻ địch", typeof(DealDamageEffect), typeof(AllEnemiesTM), o => SetField(o, "damageAmount", 5));
        Add("Chiến đấu/Gây sát thương/Một kẻ địch ngẫu nhiên", typeof(DealDamageEffect), typeof(RandomEnemyTM), o => SetField(o, "damageAmount", 5));

        // Trạng thái có lợi: cho bản thân
        Add("Trạng thái/Giáp (cho bản thân)", typeof(AddStatusEffectEffect), typeof(HeroTM), Status(StatusEffectType.ARMOR));
        Add("Trạng thái/Sức mạnh (cho bản thân)", typeof(AddStatusEffectEffect), typeof(HeroTM), Status(StatusEffectType.STRENGTH));

        // Trạng thái bất lợi: lên địch
        foreach (StatusEffectType s in new[] { StatusEffectType.BURN, StatusEffectType.POISON, StatusEffectType.WEAK, StatusEffectType.VULNERABLE, StatusEffectType.STUN, StatusEffectType.SILENCE })
        {
            string n = StatusVi(s);
            Add($"Trạng thái/{n} (lên địch)/Người chơi kéo vào địch", typeof(AddStatusEffectEffect), null, Status(s));
            Add($"Trạng thái/{n} (lên địch)/Tất cả kẻ địch", typeof(AddStatusEffectEffect), typeof(AllEnemiesTM), Status(s));
        }

        // Hồi máu / hút máu
        Add("Hồi máu/Hồi máu (cho bản thân)", typeof(HealEffect), typeof(HeroTM), null);
        Add("Hồi máu/Hút máu/Người chơi kéo vào địch", typeof(LifestealEffect), null, o => SetField(o, "damageAmount", 5));
        Add("Hồi máu/Hút máu/Một kẻ địch ngẫu nhiên", typeof(LifestealEffect), typeof(RandomEnemyTM), o => SetField(o, "damageAmount", 5));

        Add("Bài/Rút bài", typeof(DrawCardsEffect), typeof(NoTM), o => SetField(o, "drawAmount", 1));
        Add("Bài/Tìm bài đưa lên tay", typeof(FindAndDrawCardsEffect), typeof(NoTM), null);
        Add("Bài/Nhân sức mạnh lá khác trong tay", typeof(MultiplyCardPowerEffect), typeof(NoTM), null);
        Add("Khác/Thêm Perk (cho bản thân)", typeof(AddPerkEffect), typeof(HeroTM), null);

        menu.AddSeparator("");
        Add("Hiệu ứng trống (tự chọn sau)", null, typeof(HeroTM), null);

        menu.ShowAsContext();
    }

    private static Action<object> Status(StatusEffectType type)
    {
        return o => { SetField(o, "statusEffectType", type); SetField(o, "stackCount", 5); };
    }

    // ═════════════════════════════════════════════════════════════════
    //  THAO TÁC DỮ LIỆU
    // ═════════════════════════════════════════════════════════════════
    private static void AddEffect(SerializedObject so, SerializedProperty pManual, SerializedProperty pOther,
        Type effectType, Type targetType, Action<object> init)
    {
        so.Update();
        object effect = effectType == null ? null : NewEffect(effectType);
        if (effect != null) init?.Invoke(effect);

        if (targetType == null)
        {
            pManual.managedReferenceValue = effect;
        }
        else
        {
            int n = pOther.arraySize;
            pOther.InsertArrayElementAtIndex(n);
            SerializedProperty el = pOther.GetArrayElementAtIndex(n);
            el.FindPropertyRelative(TargetField).managedReferenceValue = Activator.CreateInstance(targetType);
            el.FindPropertyRelative(EffectField).managedReferenceValue = effect;
        }
        so.ApplyModifiedProperties();
    }

    private static void Remove(SerializedObject so, SerializedProperty pManual, SerializedProperty pOther, bool manual, int index)
    {
        so.Update();
        if (manual) pManual.managedReferenceValue = null;
        else if (index >= 0 && index < pOther.arraySize) pOther.DeleteArrayElementAtIndex(index);
    }

    private static void ChangeTarget(SerializedObject so, SerializedProperty pManual, SerializedProperty pOther,
        bool manual, int index, TargetOption opt)
    {
        so.Update();

        if (opt.Type == null)
        {
            // Sang "kéo vào địch"
            if (manual) return;
            if (HasValue(pManual))
            {
                EditorUtility.DisplayDialog("Chỉ được một hiệu ứng kéo vào địch",
                    "Lá này đã có một hiệu ứng \"Người chơi kéo bài vào địch\". " +
                    "Hãy đổi hiệu ứng đó sang mục tiêu khác trước, hoặc chọn mục tiêu khác cho hiệu ứng này.", "OK");
                return;
            }
            SerializedProperty el = pOther.GetArrayElementAtIndex(index);
            object effect = Clone(GetInstance(el.FindPropertyRelative(EffectField)));
            pManual.managedReferenceValue = effect;
            pOther.DeleteArrayElementAtIndex(index);
            return;
        }

        if (manual)
        {
            // Từ "kéo vào địch" sang mục tiêu tự động
            object effect = Clone(GetInstance(pManual));
            pManual.managedReferenceValue = null;
            int n = pOther.arraySize;
            pOther.InsertArrayElementAtIndex(n);
            SerializedProperty el = pOther.GetArrayElementAtIndex(n);
            el.FindPropertyRelative(TargetField).managedReferenceValue = Activator.CreateInstance(opt.Type);
            el.FindPropertyRelative(EffectField).managedReferenceValue = effect;
            return;
        }

        SerializedProperty row = pOther.GetArrayElementAtIndex(index);
        row.FindPropertyRelative(TargetField).managedReferenceValue = Activator.CreateInstance(opt.Type);
    }

    private static SerializedProperty EffectProp(SerializedProperty pManual, SerializedProperty pOther, bool manual, int index)
    {
        if (manual) return pManual;
        if (index < 0 || index >= pOther.arraySize) return null;
        return pOther.GetArrayElementAtIndex(index).FindPropertyRelative(EffectField);
    }

    // ── Tiện ích phản chiếu ──────────────────────────────────────────
    private static bool HasValue(SerializedProperty p)
    {
        return p != null && !string.IsNullOrEmpty(p.managedReferenceFullTypename);
    }

    private static Type TypeOf(SerializedProperty p, Type baseType)
    {
        if (!HasValue(p)) return null;
        string full = p.managedReferenceFullTypename;           // "Assembly-CSharp Namespace.ClassName"
        int space = full.IndexOf(' ');
        string name = space >= 0 ? full.Substring(space + 1) : full;
        return TypeCache.GetTypesDerivedFrom(baseType).FirstOrDefault(t => t.FullName == name);
    }

    private static object GetInstance(SerializedProperty p)
    {
        return HasValue(p) ? p.managedReferenceValue : null;
    }

    private static object NewEffect(Type t)
    {
        object o = Activator.CreateInstance(t);
        // Giá trị mặc định dễ thấy thay vì 0 (chỉ đặt khi field có tồn tại)
        SetFieldIfZero(o, "damageAmount", 5);
        SetFieldIfZero(o, "drawAmount", 1);
        SetFieldIfZero(o, "stackCount", 1);
        return o;
    }

    private static FieldInfo FindField(object o, string name)
    {
        for (Type t = o.GetType(); t != null; t = t.BaseType)
        {
            FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (f != null) return f;
        }
        return null;
    }

    private static void SetField(object o, string name, object value)
    {
        FieldInfo f = FindField(o, name);
        if (f != null) f.SetValue(o, value);
    }

    private static void SetFieldIfZero(object o, string name, int value)
    {
        FieldInfo f = FindField(o, name);
        if (f != null && f.FieldType == typeof(int) && (int)f.GetValue(o) == 0) f.SetValue(o, value);
    }

    // Sao chép nông mọi field của một effect sang instance mới cùng loại (dùng khi chuyển giữa 2 ô lưu trữ)
    private static object Clone(object src)
    {
        if (src == null) return null;
        object dst = Activator.CreateInstance(src.GetType());
        for (Type t = src.GetType(); t != null && t != typeof(object); t = t.BaseType)
        {
            foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                f.SetValue(dst, f.GetValue(src));
        }
        return dst;
    }

    // ═════════════════════════════════════════════════════════════════
    //  TỰ SINH MÔ TẢ
    // ═════════════════════════════════════════════════════════════════
    // Dựng câu mô tả tiếng Việt từ các hiệu ứng, ví dụ: "Gây 5 sát thương. Rút 2 lá bài."
    // Chỉ là gợi ý ban đầu: người thiết kế vẫn sửa tay được.
    public static string SuggestDescription(CardData card)
    {
        if (card == null) return "";
        var parts = new List<string>();

        if (card.ManualTargetEffect != null) parts.Add(Sentence(card.ManualTargetEffect, null));
        if (card.OtherEffects != null)
            foreach (AutoTargetEffect o in card.OtherEffects)
                if (o != null && o.Effect != null) parts.Add(Sentence(o.Effect, o.TargetMode));

        parts = parts.Where(s => !string.IsNullOrEmpty(s)).ToList();
        return parts.Count == 0 ? "" : string.Join(". ", parts) + ".";
    }

    private static string Sentence(Effect effect, TargetMode target)
    {
        string suffix = "";
        bool onSelf = target is HeroTM;
        if (target is AllEnemiesTM) suffix = " cho tất cả kẻ địch";
        else if (target is RandomEnemyTM) suffix = " cho một kẻ địch ngẫu nhiên";

        if (effect is LifestealEffect steal && effect.TryGetStat(out _, out int stealDamage))
            return $"Gây {stealDamage} sát thương{suffix} và hồi {steal.LifestealPercent}% lượng máu làm mất";
        if (effect is HealEffect heal && heal.PercentOfMaxHealth)
            return $"Hồi {heal.HealAmount}% máu tối đa";

        if (effect.TryGetStat(out StatKey key, out int value))
        {
            switch (key.Kind)
            {
                case StatKind.Heal:
                    return $"Hồi {value} máu";
                case StatKind.Damage:
                    return $"Gây {value} sát thương{suffix}";
                case StatKind.DrawCount:
                    return $"Rút {value} lá bài";
                case StatKind.StatusStacks:
                    if (key.Status.HasValue)
                    {
                        StatusEffectType s = key.Status.Value;
                        string name = StatusVi(s).ToLowerInvariant();
                        bool good = s == StatusEffectType.ARMOR || s == StatusEffectType.STRENGTH;
                        if (onSelf) return $"Nhận {value} {name}";
                        return (good ? "Cho " : "Gây ") + $"{value} {name}{suffix}";
                    }
                    break;
            }
        }

        switch (effect.GetType().Name)
        {
            case "FindAndDrawCardsEffect": return "Tìm bài và đưa lên tay";
            case "MultiplyCardPowerEffect": return "Nhân sức mạnh các lá khác trong tay";
            case "AddPerkEffect": return "Nhận một Perk";
            case "SummonEffect": return "Triệu hồi địch";
            default: return EffectLabel(effect.GetType());
        }
    }
}
#endif
