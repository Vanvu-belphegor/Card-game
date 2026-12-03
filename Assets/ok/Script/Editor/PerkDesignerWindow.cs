#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Tools > Perk Designer
// Giống Card Designer nhưng cho Perk: chọn ảnh, "Khi nào kích hoạt", "Làm gì", "Tác động lên ai",
// xem trước câu mô tả, rồi bấm "Đồng ý" để tạo PerkData. Có 2 chế độ: "Tạo perk mới" và "Sửa perk có sẵn"
// (sửa trên một BẢN SAO, chỉ ghi vào asset khi bấm Lưu).
// Loại điều kiện / hiệu ứng / mục tiêu mới viết thêm trong code sẽ tự xuất hiện ở mục "Khác".
public class PerkDesignerWindow : EditorWindow
{
    private const string DefaultFolder = "Assets/ok/Data/Perks";
    private const string HeroPref = "PerkDesigner.HeroGuid";
    private const string ReactionField = "reactionTiming";
    private const string EffectField = "<Effect>k__BackingField";
    private const string TargetField = "<TargetMode>k__BackingField";

    // KHÔNG dùng HideAndDontSave: cờ đó gồm NotEditable nên mọi ô trong Inspector bị khóa xám.
    private const HideFlags DraftFlags = HideFlags.DontSaveInEditor | HideFlags.DontUnloadUnusedAsset;

    private enum Mode { Create, Edit }
    private Mode mode = Mode.Create;
    private PerkData editTarget;
    private string originalName;

    private PerkData draft;
    private SerializedObject so;
    private SerializedProperty pImage, pCondition, pAuto, pUseAuto, pUseCaster, pUseOwner, pDuration, pLimit;

    private string perkName = "";
    private string folder = DefaultFolder;
    private HeroData hero;
    private bool addToHero;

    private Vector2 leftScroll, rightScroll;
    private string statusMessage;
    private UnityEngine.Object statusObject;

    // ═════════════════════════════════════════════════════════════════
    //  BẢNG TÊN TIẾNG VIỆT
    // ═════════════════════════════════════════════════════════════════
    private class Preset
    {
        public string Path;
        public Func<PerkCondition> Make;
        public ReactionTiming Timing;
    }

    // Menu "Khi nào kích hoạt": mỗi mục dựng sẵn một điều kiện đã cấu hình. Chỉnh thêm ở các ô bên dưới.
    private static List<Preset> Presets() => new List<Preset>
    {
        P("Chơi bài/Chơi bất kỳ lá bài",       () => new OnOwnerPlayCardCondition(CardType.None)),
        P("Chơi bài/Chơi lá TẤN CÔNG",          () => new OnOwnerPlayCardCondition(CardType.Attack)),
        P("Chơi bài/Chơi lá KỸ NĂNG",           () => new OnOwnerPlayCardCondition(CardType.Skill)),
        P("Chơi bài/Chơi lá NĂNG LỰC",          () => new OnOwnerPlayCardCondition(CardType.Power)),
        P("Chơi bài/Rút bài",                   () => new OnOwnerDrawCardsCondition()),
        P("Sát thương/Khi GÂY sát thương",      () => new OnOwnerDealDamageCondition()),
        P("Sát thương/Khi BỊ gây sát thương",   () => new OnOwnerDamagedCondition()),
        P("Sát thương/Khi CHẶN (giáp đỡ đòn)",  () => new OnOwnerBlockCondition(false), ReactionTiming.PRE),
        P("Sát thương/Khi chặn HẾT sát thương", () => new OnOwnerBlockCondition(true), ReactionTiming.PRE),
        P("Trạng thái/Khi nhận Giáp",           () => new OnOwnerGainStatusCondition(StatusEffectType.ARMOR)),
        P("Trạng thái/Khi nhận Sức mạnh",       () => new OnOwnerGainStatusCondition(StatusEffectType.STRENGTH)),
        P("Trạng thái/Khi nhận trạng thái khác", () => new OnOwnerGainStatusCondition(StatusEffectType.BURN)),
        P("Lượt/Đầu lượt người chơi",           () => new OnTurnCondition(PerkTurnPhase.StartOfPlayerTurn)),
        P("Lượt/Cuối lượt người chơi",          () => new OnTurnCondition(PerkTurnPhase.EndOfPlayerTurn)),
        P("Kẻ địch/Khi hạ một kẻ địch",         () => new OnEnemyKilledCondition()),
        P("Kẻ địch/Khi có Enemy tấn công Hero", () => new OnEnemyAttackCondition()),
        P("Kẻ địch/Khi CHÍNH Enemy sở hữu tấn công", () => new OnOwnerAttackCondition()),
    };

    private static Preset P(string path, Func<PerkCondition> make, ReactionTiming timing = ReactionTiming.POST)
        => new Preset { Path = path, Make = make, Timing = timing };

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
        ("HeroTM",         "Hero"),
        ("NoTM",           "Không cần mục tiêu (rút bài, tìm bài...)"),
    };

    private static readonly Dictionary<string, (string label, string tip)> FieldNames = new()
    {
        ["filter"]             = ("Bộ lọc lá bài", "Chọn loại lá / nhãn. Để trống = mọi lá"),
        ["minDamage"]          = ("Sát thương gốc tối thiểu", "0 = mọi đòn"),
        ["onlyWhenFullyBlocked"] = ("Chỉ khi chặn HẾT đòn", "Bật: giáp phải hấp thụ toàn bộ. Tắt: giáp đỡ một phần cũng tính"),
        ["status"]             = ("Loại trạng thái", ""),
        ["phase"]              = ("Thời điểm trong lượt", ""),
        ["damageAmount"]       = ("Lượng sát thương", "Sát thương gốc (chưa tính Sức mạnh, buff...)"),
        ["drawAmount"]         = ("Số lá rút", ""),
        ["statusEffectType"]   = ("Loại trạng thái", ""),
        ["stackCount"]         = ("Số stack", ""),
        ["perkData"]           = ("Perk", ""),
        ["allowDuplicate"]     = ("Cho phép nhận trùng", ""),
        ["mode"]               = ("Cách chọn", ""),
        ["maxCards"]           = ("Số lá tối đa (0 = tất cả)", ""),
        ["factor"]             = ("Hệ số nhân", ""),
        ["zones"]              = ("Tìm ở đâu", ""),
        ["type"]               = ("Loại lá", "Không lọc = bỏ qua điều kiện này"),
        ["anyOf"]              = ("Có ÍT NHẤT MỘT nhãn", ""),
        ["allOf"]              = ("Có TẤT CẢ các nhãn", ""),
        ["noneOf"]             = ("KHÔNG được có nhãn", ""),
        ["cards"]              = ("Chỉ các lá cụ thể", ""),
    };

    private static readonly Dictionary<string, string> StatusVi = new()
    {
        ["ARMOR"] = "giáp", ["BURN"] = "cháy", ["POISON"] = "độc", ["STRENGTH"] = "sức mạnh",
        ["WEAK"] = "yếu", ["VULNERABLE"] = "dễ tổn thương",
    };

    // ═════════════════════════════════════════════════════════════════
    //  VÒNG ĐỜI
    // ═════════════════════════════════════════════════════════════════
    [MenuItem("Tools/Perk Designer")]
    public static void Open()
    {
        var w = GetWindow<PerkDesignerWindow>("Perk Designer");
        w.minSize = new Vector2(820, 560);
    }

    private void OnEnable()
    {
        hero = LoadGuidPref<HeroData>(HeroPref) ?? FindFirst<HeroData>();
        NewDraft();
    }

    private void OnDisable() => DiscardDraft();

    private void NewDraft()
    {
        DiscardDraft();
        draft = CreateInstance<PerkData>();
        draft.hideFlags = DraftFlags;
        so = new SerializedObject(draft);
        BindProps();

        // Mặc định hợp lý: perk tác động lên chủ perk, chưa chọn điều kiện / hiệu ứng
        pUseAuto.boolValue = false;
        pUseOwner.boolValue = true;
        pUseCaster.boolValue = false;
        pAuto.managedReferenceValue = new AutoTargetEffect();
        so.ApplyModifiedProperties();
        perkName = "";
    }

    private void LoadForEdit(PerkData target)
    {
        DiscardDraft();
        editTarget = target;
        if (target == null) return;

        originalName = target.name;
        draft = Instantiate(target);
        draft.name = target.name;
        draft.hideFlags = DraftFlags;
        so = new SerializedObject(draft);
        BindProps();
        if (!HasValue(pAuto))
        {
            pAuto.managedReferenceValue = new AutoTargetEffect();
            so.ApplyModifiedProperties();
        }
        perkName = target.name;
    }

    private void DiscardDraft()
    {
        if (draft != null && !AssetDatabase.Contains(draft)) DestroyImmediate(draft);
        draft = null;
        so = null;
    }

    private void BindProps()
    {
        pImage = Prop("Image");
        pCondition = Prop("PerkCondition");
        pAuto = Prop("AutoTargetEffect");
        pUseAuto = Prop("UseAutoTarget");
        pUseCaster = Prop("UseActionCasterAsTarget");
        pUseOwner = Prop("UseOwnerAsTarget");
        pDuration = Prop("Duration");
        pLimit = Prop("ActivationLimit");
    }

    private SerializedProperty Prop(string name) => so.FindProperty($"<{name}>k__BackingField");

    // ═════════════════════════════════════════════════════════════════
    //  GIAO DIỆN
    // ═════════════════════════════════════════════════════════════════
    private void OnGUI()
    {
        if (mode == Mode.Create && (draft == null || so == null)) NewDraft();

        DrawHeader();
        if (draft == null || so == null)
        {
            EditorGUILayout.HelpBox("Chọn một perk ở ô phía trên để sửa.", MessageType.Info);
            return;
        }
        if (pImage == null || pCondition == null || pAuto == null || pUseAuto == null || pUseCaster == null || pUseOwner == null || pDuration == null || pLimit == null)
        {
            EditorGUILayout.HelpBox("Không tìm thấy một số field của PerkData (có thể đã đổi tên field).", MessageType.Error);
            if (GUILayout.Button("Thử lại")) NewDraft();
            return;
        }

        so.Update();
        EditorGUILayout.BeginHorizontal();

        EditorGUILayout.BeginVertical();
        leftScroll = EditorGUILayout.BeginScrollView(leftScroll);
        DrawInfoSection();
        DrawConditionSection();
        DrawLifetimeSection();
        DrawEffectSection();
        DrawTargetSection();
        DrawSaveSection();
        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();

        so.ApplyModifiedProperties();

        EditorGUILayout.BeginVertical(GUILayout.Width(310));
        rightScroll = EditorGUILayout.BeginScrollView(rightScroll);
        DrawPreviewPanel();
        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();

        EditorGUILayout.EndHorizontal();
    }

    private void DrawHeader()
    {
        EditorGUI.BeginChangeCheck();
        int m = GUILayout.Toolbar((int)mode, new[] { "Tạo perk mới", "Sửa perk có sẵn" }, GUILayout.Height(24));
        if (EditorGUI.EndChangeCheck() && m != (int)mode)
        {
            mode = (Mode)m;
            statusMessage = null;
            if (mode == Mode.Create) { editTarget = null; NewDraft(); }
            else { DiscardDraft(); editTarget = null; }
            GUIUtility.ExitGUI();
        }

        if (mode == Mode.Edit)
        {
            EditorGUI.BeginChangeCheck();
            var picked = (PerkData)EditorGUILayout.ObjectField("Perk cần sửa", editTarget, typeof(PerkData), false);
            if (EditorGUI.EndChangeCheck() && picked != editTarget)
            {
                statusMessage = null;
                LoadForEdit(picked);
                GUIUtility.ExitGUI();
            }
            if (editTarget != null)
                EditorGUILayout.LabelField("File", AssetDatabase.GetAssetPath(editTarget), EditorStyles.miniLabel);
            EditorGUILayout.HelpBox(
                "Bạn đang sửa trên một bản sao. Asset chỉ bị thay đổi khi bấm \"Lưu thay đổi\" (có thể hoàn tác bằng Ctrl+Z).",
                MessageType.None);
        }
        EditorGUILayout.Space(4);
    }

    private void DrawInfoSection()
    {
        EditorGUILayout.LabelField("1. Thông tin perk", EditorStyles.boldLabel);
        perkName = EditorGUILayout.TextField(mode == Mode.Edit ? "Tên (đổi tên = đổi tên file)" : "Tên (cũng là tên file)", perkName);
        EditorGUILayout.PropertyField(pImage, new GUIContent("Ảnh (icon)", "Icon hiện trên Hero / Enemy khi có perk"));
        EditorGUILayout.Space(8);
    }

    // ── 2. Khi nào kích hoạt ─────────────────────────────────────────
    private void DrawConditionSection()
    {
        EditorGUILayout.LabelField("2. Khi nào kích hoạt?", EditorStyles.boldLabel);

        Type condType = TypeOf(pCondition, typeof(PerkCondition));
        string label = condType == null ? "— chọn thời điểm —" : ConditionLabel(condType);

        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            Rect r = EditorGUILayout.GetControlRect();
            r = EditorGUI.PrefixLabel(r, new GUIContent("Thời điểm kích hoạt"));
            if (EditorGUI.DropdownButton(r, new GUIContent(label), FocusType.Keyboard)) ShowConditionMenu(r);

            if (condType != null)
            {
                EditorGUI.indentLevel++;
                DrawConditionFields(condType);
                EditorGUI.indentLevel--;
            }
        }
        EditorGUILayout.Space(8);
    }

    private void DrawConditionFields(Type condType)
    {
        var fixedAttr = condType.GetCustomAttribute<FixedTimingAttribute>();
        bool any = false;

        SerializedProperty it = pCondition.Copy();
        SerializedProperty end = it.GetEndProperty();
        bool enter = true;
        while (it.NextVisible(enter) && !SerializedProperty.EqualContents(it, end))
        {
            enter = false;
            if (it.name == ReactionField)
            {
                if (fixedAttr != null) continue;
                any = true;
                DrawTimingPopup(it);
                continue;
            }
            any = true;
            EditorGUILayout.PropertyField(it, ContentFor(it), true);
        }

        if (fixedAttr != null)
            EditorGUILayout.LabelField(fixedAttr.Note, EditorStyles.wordWrappedMiniLabel);
        else if (!any)
            EditorGUILayout.LabelField("(Điều kiện này không có thông số)", EditorStyles.miniLabel);
    }

    private static void DrawTimingPopup(SerializedProperty p)
    {
        string[] shown = { "TRƯỚC khi sự kiện xảy ra", "SAU khi sự kiện xảy ra" };
        int idx = Mathf.Clamp(p.enumValueIndex, 0, 1);
        EditorGUI.BeginChangeCheck();
        int ni = EditorGUILayout.Popup(new GUIContent("Chạy perk",
            "TRƯỚC: hiệu ứng perk xảy ra trước sự kiện. SAU: xảy ra sau sự kiện (thường dùng)."), idx, shown);
        if (EditorGUI.EndChangeCheck()) p.enumValueIndex = ni;
    }

    private void ShowConditionMenu(Rect rect)
    {
        var menu = new GenericMenu();
        var usedTypes = new HashSet<Type>();

        foreach (Preset preset in Presets())
        {
            Preset p = preset;
            PerkCondition sample = p.Make();
            usedTypes.Add(sample.GetType());
            menu.AddItem(new GUIContent(p.Path), false, () =>
            {
                so.Update();
                PerkCondition c = p.Make();
                SetTiming(c, p.Timing);
                pCondition.managedReferenceValue = c;
                so.ApplyModifiedProperties();
                Repaint();
            });
        }

        // Loại điều kiện mới viết thêm trong code
        List<Type> others = TypeCache.GetTypesDerivedFrom<PerkCondition>()
            .Where(t => !t.IsAbstract && !usedTypes.Contains(t)).OrderBy(t => t.Name).ToList();
        if (others.Count > 0)
        {
            menu.AddSeparator("");
            foreach (Type t in others)
            {
                Type type = t;
                menu.AddItem(new GUIContent("Khác/" + ObjectNames.NicifyVariableName(type.Name)), false, () =>
                {
                    so.Update();
                    pCondition.managedReferenceValue = Activator.CreateInstance(type);
                    so.ApplyModifiedProperties();
                    Repaint();
                });
            }
        }
        menu.DropDown(rect);
    }

    private static void SetTiming(PerkCondition c, ReactionTiming timing)
    {
        FieldInfo f = typeof(PerkCondition).GetField(ReactionField, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (f != null) f.SetValue(c, timing);
    }

    private static string ConditionLabel(Type t)
    {
        switch (t.Name)
        {
            case "OnOwnerPlayCardCondition":     return "Khi chơi bài";
            case "OnOwnerDrawCardsCondition":    return "Khi rút bài";
            case "OnOwnerDealDamageCondition":   return "Khi gây sát thương";
            case "OnOwnerDamagedCondition":      return "Khi bị gây sát thương";
            case "OnOwnerBlockCondition":        return "Khi chặn (giáp đỡ đòn)";
            case "OnOwnerGainStatusCondition":   return "Khi nhận trạng thái";
            case "OnTurnCondition":              return "Theo lượt";
            case "OnBattleStartCondition":       return "Khi trận đấu bắt đầu";
            case "OnEnemyKilledCondition":       return "Khi hạ một kẻ địch";
            case "OnEnemyAttackCondition":       return "Khi có Enemy tấn công Hero";
            case "OnOwnerAttackCondition":       return "Khi chính Enemy sở hữu tấn công";
            default: return ObjectNames.NicifyVariableName(t.Name);
        }
    }

    // ── Thời hạn tồn tại + Giới hạn kích hoạt ───────────────────────
    private static readonly string[] DurationNames =
    {
        "Vĩnh viễn (suốt trận)", "Trong N lượt", "Trong N vòng đấu",
        "Đến hết lượt này", "Đến khi kích hoạt (một lần)", "Đến khi bị loại bỏ"
    };

    private static readonly string[] LimitNames =
    {
        "Không giới hạn", "Chỉ một lần", "Một lần mỗi lượt",
        "Một lần mỗi vòng", "Tối đa N lần", "Hồi chiêu N vòng"
    };

    private void DrawLifetimeSection()
    {
        EditorGUILayout.LabelField("2b. Tồn tại bao lâu? Kích hoạt mấy lần?", EditorStyles.boldLabel);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            SerializedProperty dType = pDuration.FindPropertyRelative("type");
            SerializedProperty dVal = pDuration.FindPropertyRelative("value");
            if (dType != null && dVal != null)
            {
                dType.enumValueIndex = EditorGUILayout.Popup(new GUIContent("Tồn tại",
                    "Lá bài thêm perk có thể ghi đè thời hạn này (AddPerkEffect)."), dType.enumValueIndex, DurationNames);
                var dt = (PerkDurationType)dType.enumValueIndex;
                if (dt == PerkDurationType.Turns || dt == PerkDurationType.Rounds)
                {
                    EditorGUI.indentLevel++;
                    dVal.intValue = Mathf.Max(1, EditorGUILayout.IntField(dt == PerkDurationType.Turns ? "Số lượt" : "Số vòng", dVal.intValue));
                    EditorGUI.indentLevel--;
                }
            }

            SerializedProperty lType = pLimit.FindPropertyRelative("type");
            SerializedProperty lVal = pLimit.FindPropertyRelative("value");
            if (lType != null && lVal != null)
            {
                lType.enumValueIndex = EditorGUILayout.Popup(new GUIContent("Giới hạn kích hoạt",
                    "Độc lập với thời hạn: perk vĩnh viễn vẫn có thể chỉ kích hoạt một lần mỗi lượt."), lType.enumValueIndex, LimitNames);
                var lt = (PerkActivationLimitType)lType.enumValueIndex;
                if (lt == PerkActivationLimitType.MaxTriggers || lt == PerkActivationLimitType.Cooldown)
                {
                    EditorGUI.indentLevel++;
                    lVal.intValue = Mathf.Max(1, EditorGUILayout.IntField(lt == PerkActivationLimitType.MaxTriggers ? "Số lần tối đa" : "Số vòng chờ", lVal.intValue));
                    EditorGUI.indentLevel--;
                }
            }

            EditorGUILayout.LabelField("\"Lượt\" tính theo chủ perk: Hero = lượt người chơi, Enemy = lượt địch. Perk hết hạn sau khi cả chuỗi hành động của lượt kết thúc.",
                EditorStyles.wordWrappedMiniLabel);
        }
        EditorGUILayout.Space(8);
    }

    // ── 3. Perk làm gì ───────────────────────────────────────────────
    private void DrawEffectSection()
    {
        EditorGUILayout.LabelField("3. Perk làm gì?", EditorStyles.boldLabel);

        SerializedProperty effect = pAuto.FindPropertyRelative(EffectField);
        if (!HasValue(pAuto) || effect == null)
        {
            EditorGUILayout.HelpBox("Perk này chưa có khối hiệu ứng.", MessageType.Warning);
            if (GUILayout.Button("Tạo khối hiệu ứng"))
            {
                pAuto.managedReferenceValue = new AutoTargetEffect();
                so.ApplyModifiedProperties();
                GUIUtility.ExitGUI();
            }
            return;
        }

        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            Type effType = TypeOf(effect, typeof(Effect));
            string effLabel = effType == null ? "— chọn hiệu ứng —" : EffectLabel(effType);
            Rect r = EditorGUILayout.GetControlRect();
            r = EditorGUI.PrefixLabel(r, new GUIContent("Làm gì"));
            if (EditorGUI.DropdownButton(r, new GUIContent(effLabel), FocusType.Keyboard))
                ShowEffectMenu(effect, effType, r);

            EditorGUI.indentLevel++;
            if (HasValue(effect))
            {
                SerializedProperty it = effect.Copy();
                SerializedProperty end = it.GetEndProperty();
                bool enter = true, any = false;
                while (it.NextVisible(enter) && !SerializedProperty.EqualContents(it, end))
                {
                    enter = false;
                    any = true;
                    EditorGUILayout.PropertyField(it, ContentFor(it), true);
                }
                if (!any) EditorGUILayout.LabelField("(Hiệu ứng này không có thông số)", EditorStyles.miniLabel);
            }
            EditorGUI.indentLevel--;
        }
        EditorGUILayout.Space(8);
    }

    private void ShowEffectMenu(SerializedProperty effectProp, Type current, Rect rect)
    {
        var menu = new GenericMenu();
        foreach (var o in EffectOptions())
        {
            Type t = o.Type;
            menu.AddItem(new GUIContent(o.Group + "/" + o.Label), t == current, () =>
            {
                so.Update();
                SerializedProperty eff = pAuto.FindPropertyRelative(EffectField);
                if (eff != null) eff.managedReferenceValue = NewEffect(t);
                so.ApplyModifiedProperties();
                Repaint();
            });
        }
        menu.DropDown(rect);
    }

    // ── 4. Tác động lên ai ───────────────────────────────────────────
    private void DrawTargetSection()
    {
        EditorGUILayout.LabelField("4. Tác động lên ai?", EditorStyles.boldLabel);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.PropertyField(pUseOwner, new GUIContent("Chính chủ perk",
                "Hero nếu là perk của Hero, hoặc chính Enemy sở hữu perk. Dùng cho kiểu \"nhận giáp\", \"hồi sức mạnh\"..."));
            EditorGUILayout.PropertyField(pUseCaster, new GUIContent("Người gây ra sự kiện",
                "Ví dụ khi Enemy tấn công thì phản đòn lại đúng Enemy đó. Chỉ có tác dụng với sự kiện có người gây ra (tấn công, gây sát thương)."));
            EditorGUILayout.PropertyField(pUseAuto, new GUIContent("Theo kiểu mục tiêu có sẵn",
                "Ví dụ: tất cả kẻ địch, một kẻ địch ngẫu nhiên..."));

            if (pUseAuto.boolValue)
            {
                SerializedProperty target = HasValue(pAuto) ? pAuto.FindPropertyRelative(TargetField) : null;
                if (target != null)
                {
                    EditorGUI.indentLevel++;
                    Type tType = TypeOf(target, typeof(TargetMode));
                    string tLabel = tType == null ? "— chọn mục tiêu —" : TargetLabel(tType);
                    Rect r = EditorGUILayout.GetControlRect();
                    r = EditorGUI.PrefixLabel(r, new GUIContent("Nhắm vào"));
                    if (EditorGUI.DropdownButton(r, new GUIContent(tLabel), FocusType.Keyboard))
                        ShowTargetMenu(tType, r);
                    EditorGUI.indentLevel--;
                }
            }
        }
        EditorGUILayout.Space(8);
    }

    private void ShowTargetMenu(Type current, Rect rect)
    {
        var menu = new GenericMenu();
        foreach (var o in TargetOptions())
        {
            Type t = o.Type;
            menu.AddItem(new GUIContent(o.Label), t == current, () =>
            {
                so.Update();
                SerializedProperty tp = pAuto.FindPropertyRelative(TargetField);
                if (tp != null) tp.managedReferenceValue = Activator.CreateInstance(t);
                so.ApplyModifiedProperties();
                Repaint();
            });
        }
        menu.DropDown(rect);
    }

    // ── 5. Nơi lưu ───────────────────────────────────────────────────
    private void DrawSaveSection()
    {
        if (mode == Mode.Edit) return;

        EditorGUILayout.LabelField("5. Nơi lưu", EditorStyles.boldLabel);
        folder = EditorGUILayout.TextField("Thư mục", folder);

        EditorGUI.BeginChangeCheck();
        hero = (HeroData)EditorGUILayout.ObjectField("Hero", hero, typeof(HeroData), false);
        if (EditorGUI.EndChangeCheck()) SaveGuidPref(HeroPref, hero);
        addToHero = EditorGUILayout.Toggle(new GUIContent("Thêm vào perk khởi đầu của Hero",
            "Hero có perk này ngay từ đầu trận (danh sách Perks trong HeroData)"), addToHero);
        EditorGUILayout.Space(8);
    }

    // ═════════════════════════════════════════════════════════════════
    //  CỘT PHẢI: XEM TRƯỚC + KIỂM TRA + NÚT TẠO
    // ═════════════════════════════════════════════════════════════════
    private void DrawPreviewPanel()
    {
        EditorGUILayout.LabelField("Xem trước", EditorStyles.boldLabel);

        Rect box = GUILayoutUtility.GetRect(290, 200, GUILayout.ExpandWidth(false));
        GUI.Box(box, GUIContent.none);
        string title = string.IsNullOrWhiteSpace(perkName) ? "(chưa đặt tên)" : perkName.Trim();
        GUI.Label(new Rect(box.x + 10, box.y + 8, box.width - 20, 22), title, EditorStyles.boldLabel);

        Rect img = new Rect(box.x + 10, box.y + 34, 72, 72);
        EditorGUI.DrawRect(img, new Color(0.12f, 0.12f, 0.12f));
        if (draft.Image != null) DrawSprite(img, draft.Image);

        var wrap = new GUIStyle(EditorStyles.wordWrappedLabel) { richText = true };
        GUI.Label(new Rect(box.x + 92, box.y + 34, box.width - 102, box.height - 40), Describe(), wrap);

        EditorGUILayout.Space(6);
        List<(MessageType type, string text)> messages = Validate();
        bool hasError = messages.Any(m => m.type == MessageType.Error);
        foreach (var m in messages) EditorGUILayout.HelpBox(m.text, m.type);

        EditorGUILayout.Space(6);
        bool isEdit = mode == Mode.Edit;
        using (new EditorGUI.DisabledScope(hasError))
        {
            if (GUILayout.Button(isEdit ? "✔ Lưu thay đổi" : "✔ Đồng ý & tạo perk", GUILayout.Height(34)))
            {
                if (isEdit ? TrySaveEdit() : TryCreate()) GUIUtility.ExitGUI();
            }
        }
        if (isEdit)
        {
            if (GUILayout.Button("Hoàn tác (nạp lại từ file)"))
            {
                statusMessage = null;
                LoadForEdit(editTarget);
                GUIUtility.ExitGUI();
            }
        }
        else if (GUILayout.Button("Làm mới form")) { NewDraft(); statusMessage = null; GUIUtility.ExitGUI(); }

        if (!string.IsNullOrEmpty(statusMessage))
        {
            EditorGUILayout.HelpBox(statusMessage, MessageType.Info);
            if (statusObject != null && GUILayout.Button("Chọn asset vừa tạo"))
            {
                Selection.activeObject = statusObject;
                EditorGUIUtility.PingObject(statusObject);
            }
        }
    }

    private static void DrawSprite(Rect r, Sprite s)
    {
        Texture2D tex = s.texture;
        if (tex == null) return;
        Rect tr = s.textureRect;
        var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
        float aspect = tr.width / Mathf.Max(1f, tr.height);
        Rect fit = r;
        if (aspect > r.width / r.height) { fit.height = r.width / aspect; fit.y += (r.height - fit.height) * 0.5f; }
        else { fit.width = r.height * aspect; fit.x += (r.width - fit.width) * 0.5f; }
        GUI.DrawTextureWithTexCoords(fit, tex, uv);
    }

    // ── Câu mô tả tự sinh ────────────────────────────────────────────
    private string Describe()
    {
        string trigger = TriggerText();
        string effect = EffectText();
        string targets = TargetsText();
        if (string.IsNullOrEmpty(trigger) && string.IsNullOrEmpty(effect)) return "<i>(chưa cấu hình)</i>";

        string t = string.IsNullOrEmpty(trigger) ? "(chưa chọn thời điểm)" : trigger;
        string e = string.IsNullOrEmpty(effect) ? "(chưa chọn hiệu ứng)" : effect;
        return $"<b>{t}</b>, {e}" + (string.IsNullOrEmpty(targets) ? "" : $" {targets}") + "." + LifetimeText();
    }

    private string LifetimeText()
    {
        string text = "";
        PerkDuration d = draft.Duration;
        if (d != null)
        {
            switch (d.Type)
            {
                case PerkDurationType.Turns: text += $" Tồn tại {d.Value} lượt."; break;
                case PerkDurationType.Rounds: text += $" Tồn tại {d.Value} vòng."; break;
                case PerkDurationType.UntilTurnEnd: text += " Hết hạn cuối lượt."; break;
                case PerkDurationType.UntilTriggered: text += " Biến mất sau khi kích hoạt."; break;
            }
        }
        PerkActivationLimit l = draft.ActivationLimit;
        if (l != null)
        {
            switch (l.Type)
            {
                case PerkActivationLimitType.Once: text += " Chỉ kích hoạt một lần."; break;
                case PerkActivationLimitType.OncePerTurn: text += " Tối đa một lần mỗi lượt."; break;
                case PerkActivationLimitType.OncePerRound: text += " Tối đa một lần mỗi vòng."; break;
                case PerkActivationLimitType.MaxTriggers: text += $" Tối đa {l.Value} lần."; break;
                case PerkActivationLimitType.Cooldown: text += $" Hồi chiêu {l.Value} vòng."; break;
            }
        }
        return text;
    }

    private string TriggerText()
    {
        Type t = TypeOf(pCondition, typeof(PerkCondition));
        if (t == null) return "";

        switch (t.Name)
        {
            case "OnOwnerPlayCardCondition":
                SerializedProperty f = pCondition.FindPropertyRelative("filter");
                SerializedProperty ty = f != null ? f.FindPropertyRelative("type") : null;
                CardType ct = ty != null ? (CardType)ty.enumValueIndex : CardType.None;
                string what = ct == CardType.Attack ? "lá Tấn công" : ct == CardType.Skill ? "lá Kỹ năng"
                            : ct == CardType.Power ? "lá Năng lực" : "một lá bài";
                bool hasTags = f != null && (f.FindPropertyRelative("anyOf").arraySize + f.FindPropertyRelative("allOf").arraySize
                                              + f.FindPropertyRelative("noneOf").arraySize + f.FindPropertyRelative("cards").arraySize) > 0;
                return "Khi chơi " + what + (hasTags ? " (có lọc nhãn)" : "");
            case "OnOwnerDrawCardsCondition":  return "Khi rút bài";
            case "OnOwnerDealDamageCondition": return "Khi gây sát thương";
            case "OnOwnerDamagedCondition":    return "Khi bị gây sát thương";
            case "OnOwnerBlockCondition":
                SerializedProperty full = pCondition.FindPropertyRelative("onlyWhenFullyBlocked");
                return full != null && full.boolValue ? "Khi giáp chặn hết một đòn" : "Khi giáp đỡ một đòn";
            case "OnOwnerGainStatusCondition":
                SerializedProperty st = pCondition.FindPropertyRelative("status");
                string sn = st != null ? st.enumNames[Mathf.Clamp(st.enumValueIndex, 0, st.enumNames.Length - 1)] : "";
                return "Khi nhận " + (StatusVi.TryGetValue(sn, out string vi) ? vi : sn.ToLowerInvariant());
            case "OnTurnCondition":
                SerializedProperty ph = pCondition.FindPropertyRelative("phase");
                return ph != null && ph.enumValueIndex == (int)PerkTurnPhase.EndOfPlayerTurn
                    ? "Cuối lượt người chơi" : "Đầu lượt người chơi";
            case "OnBattleStartCondition":    return "Khi trận đấu bắt đầu";
            case "OnEnemyKilledCondition":     return "Khi hạ một kẻ địch";
            case "OnEnemyAttackCondition":     return "Khi có Enemy tấn công Hero";
            case "OnOwnerAttackCondition":     return "Khi Enemy sở hữu tấn công";
            default: return "Khi " + ConditionLabel(t).ToLowerInvariant();
        }
    }

    private string EffectText()
    {
        Effect effect = draft.AutoTargetEffect != null ? draft.AutoTargetEffect.Effect : null;
        if (effect == null) return "";

        if (effect.TryGetStat(out StatKey key, out int value))
        {
            switch (key.Kind)
            {
                case StatKind.Damage: return $"gây {value} sát thương";
                case StatKind.DrawCount: return $"rút {value} lá bài";
                case StatKind.StatusStacks:
                    if (key.Status.HasValue)
                    {
                        string n = StatusVi.TryGetValue(key.Status.Value.ToString(), out string vi) ? vi : key.Status.Value.ToString();
                        return $"thêm {value} {n}";
                    }
                    break;
            }
        }
        switch (effect.GetType().Name)
        {
            case "FindAndDrawCardsEffect":  return "tìm bài và đưa lên tay";
            case "MultiplyCardPowerEffect": return "nhân sức mạnh các lá khác trong tay";
            case "AddPerkEffect":           return "nhận một Perk";
            default: return EffectLabel(effect.GetType()).ToLowerInvariant();
        }
    }

    private string TargetsText()
    {
        var parts = new List<string>();
        if (pUseOwner.boolValue) parts.Add("chủ perk");
        if (pUseCaster.boolValue) parts.Add("người gây ra sự kiện");
        if (pUseAuto.boolValue && draft.AutoTargetEffect != null && draft.AutoTargetEffect.TargetMode != null)
            parts.Add(TargetLabel(draft.AutoTargetEffect.TargetMode.GetType()).ToLowerInvariant());
        return parts.Count == 0 ? "" : "lên " + string.Join(" + ", parts);
    }

    // ── Kiểm tra ─────────────────────────────────────────────────────
    private List<(MessageType type, string text)> Validate()
    {
        var list = new List<(MessageType, string)>();
        string n = perkName == null ? "" : perkName.Trim();

        if (n.Length == 0) list.Add((MessageType.Error, "Hãy đặt tên perk."));
        else if (n.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) list.Add((MessageType.Error, "Tên có ký tự không hợp lệ cho tên file."));
        else if (mode == Mode.Create && File.Exists($"{folder}/{n}.asset"))
            list.Add((MessageType.Error, $"Đã có file {folder}/{n}.asset. Hãy đổi tên."));

        Type condType = TypeOf(pCondition, typeof(PerkCondition));
        if (condType == null) list.Add((MessageType.Error, "Chưa chọn \"Khi nào kích hoạt\"."));

        Effect effect = draft.AutoTargetEffect != null ? draft.AutoTargetEffect.Effect : null;
        if (effect == null) list.Add((MessageType.Error, "Chưa chọn hiệu ứng \"Làm gì\"."));

        bool hasTarget = pUseOwner.boolValue || pUseCaster.boolValue || pUseAuto.boolValue;
        if (pUseAuto.boolValue && (draft.AutoTargetEffect == null || draft.AutoTargetEffect.TargetMode == null))
            list.Add((MessageType.Error, "Đã bật \"Theo kiểu mục tiêu có sẵn\" nhưng chưa chọn \"Nhắm vào\" (sẽ lỗi khi chơi)."));
        if (!hasTarget)
            list.Add((MessageType.Warning, "Chưa chọn tác động lên ai. Chỉ ổn với hiệu ứng không cần mục tiêu (rút bài, tìm bài)."));

        if (draft.Image == null)
            list.Add((MessageType.Warning, "Chưa có ảnh: perk vẫn chạy nhưng không hiện icon."));

        // Cảnh báo vòng lặp vô hạn
        if (condType != null && effect != null)
        {
            string c = condType.Name, e = effect.GetType().Name;
            if (c == "OnOwnerDealDamageCondition" && e == "DealDamageEffect")
                list.Add((MessageType.Warning, "\"Khi gây sát thương\" + \"Gây sát thương\": đòn của perk lại kích hoạt chính perk, dễ lặp vô hạn."));
            if (c == "OnOwnerGainStatusCondition" && e == "AddStatusEffectEffect")
                list.Add((MessageType.Warning, "\"Khi nhận trạng thái\" + \"Thêm trạng thái\": nếu cùng loại và lên chính chủ perk thì lặp vô hạn."));
            if (c == "OnOwnerDrawCardsCondition" && e == "DrawCardsEffect")
                list.Add((MessageType.Warning, "\"Khi rút bài\" + \"Rút bài\": lặp vô hạn."));
            if (c == "OnOwnerDamagedCondition" && e == "DealDamageEffect" && pUseCaster.boolValue == false && pUseOwner.boolValue)
                list.Add((MessageType.Info, "Gây sát thương lên chính chủ perk khi bị đánh: chắc chắn đúng ý bạn?"));
            if ((c == "OnOwnerPlayCardCondition" || c == "OnOwnerDrawCardsCondition" || c == "OnEnemyKilledCondition")
                && hasTarget && !pUseAuto.boolValue && !pUseOwner.boolValue)
                list.Add((MessageType.Info, "Điều kiện này không có \"người gây ra sự kiện\" rõ ràng; nên chọn \"Chính chủ perk\" hoặc mục tiêu có sẵn."));
        }

        return list;
    }

    // ═════════════════════════════════════════════════════════════════
    //  LƯU
    // ═════════════════════════════════════════════════════════════════
    private bool TryCreate()
    {
        string n = perkName.Trim();
        Directory.CreateDirectory(folder);
        string path = $"{folder}/{n}.asset";

        string summary = $"Tạo perk '{n}' tại:\n{path}";
        if (addToHero && hero != null) summary += $"\n\nVà thêm vào perk khởi đầu của '{hero.name}'.";
        if (!EditorUtility.DisplayDialog("Tạo perk", summary, "Tạo", "Hủy")) return false;

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(draft);
        draft.hideFlags = HideFlags.None;

        PerkData created = draft;
        AssetDatabase.CreateAsset(created, path);
        AssetDatabase.SaveAssets();

        string message = $"Đã tạo: {path}";
        if (addToHero && hero != null)
        {
            AddToHero(created);
            message += $"\nĐã thêm vào perk khởi đầu của {hero.name}.";
        }

        draft = null;
        so = null;
        NewDraft();

        statusMessage = message;
        statusObject = created;
        Selection.activeObject = created;
        EditorGUIUtility.PingObject(created);
        return true;
    }

    private bool TrySaveEdit()
    {
        if (editTarget == null) return false;
        string n = perkName.Trim();
        string path = AssetDatabase.GetAssetPath(editTarget);

        string summary = $"Lưu thay đổi vào:\n{path}";
        if (n != originalName) summary += $"\n\nVà đổi tên thành '{n}'.";
        if (!EditorUtility.DisplayDialog("Lưu thay đổi", summary, "Lưu", "Hủy")) return false;

        so.ApplyModifiedProperties();
        draft.hideFlags = HideFlags.None;

        Undo.RecordObject(editTarget, "Perk Designer: sửa perk");
        EditorUtility.CopySerialized(draft, editTarget);
        editTarget.hideFlags = HideFlags.None;
        editTarget.name = originalName;
        EditorUtility.SetDirty(editTarget);
        AssetDatabase.SaveAssets();

        string message = $"Đã lưu: {path}";
        if (n != originalName)
        {
            string error = AssetDatabase.RenameAsset(path, n);
            message += string.IsNullOrEmpty(error) ? $"\nĐã đổi tên thành '{n}'." : $"\nKhông đổi tên được: {error}";
            AssetDatabase.SaveAssets();
        }

        PerkData saved = editTarget;
        LoadForEdit(saved);
        statusMessage = message;
        statusObject = saved;
        return true;
    }

    private void AddToHero(PerkData perk)
    {
        var hso = new SerializedObject(hero);
        SerializedProperty list = hso.FindProperty("<Perks>k__BackingField");
        if (list == null) return;
        for (int i = 0; i < list.arraySize; i++)
            if (list.GetArrayElementAtIndex(i).objectReferenceValue == perk) return;
        list.InsertArrayElementAtIndex(list.arraySize);
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = perk;
        hso.ApplyModifiedProperties();
        EditorUtility.SetDirty(hero);
        AssetDatabase.SaveAssets();
    }

    // ═════════════════════════════════════════════════════════════════
    //  TIỆN ÍCH
    // ═════════════════════════════════════════════════════════════════
    private class EffectOption { public Type Type; public string Group, Label; }
    private class TargetOption { public Type Type; public string Label; }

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

    private static List<TargetOption> TargetOptions()
    {
        var list = new List<TargetOption>();
        List<Type> types = TypeCache.GetTypesDerivedFrom<TargetMode>().Where(t => !t.IsAbstract).ToList();
        foreach (var (name, label) in TargetNames)
        {
            Type t = types.FirstOrDefault(x => x.Name == name);
            if (t == null) continue;
            list.Add(new TargetOption { Type = t, Label = label });
            types.Remove(t);
        }
        foreach (Type t in types.OrderBy(x => x.Name))
            list.Add(new TargetOption { Type = t, Label = ObjectNames.NicifyVariableName(t.Name) });
        return list;
    }

    private static string EffectLabel(Type t)
    {
        EffectOption o = EffectOptions().FirstOrDefault(x => x.Type == t);
        return o != null ? o.Label : ObjectNames.NicifyVariableName(t.Name);
    }

    private static string TargetLabel(Type t)
    {
        TargetOption o = TargetOptions().FirstOrDefault(x => x.Type == t);
        return o != null ? o.Label : ObjectNames.NicifyVariableName(t.Name);
    }

    private static GUIContent ContentFor(SerializedProperty p)
    {
        if (FieldNames.TryGetValue(p.name, out var f)) return new GUIContent(f.label, f.tip);
        return new GUIContent(ObjectNames.NicifyVariableName(p.name));
    }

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

    private static object NewEffect(Type t)
    {
        object o = Activator.CreateInstance(t);
        SetFieldIfZero(o, "damageAmount", 5);
        SetFieldIfZero(o, "drawAmount", 1);
        SetFieldIfZero(o, "stackCount", 1);
        return o;
    }

    private static void SetFieldIfZero(object o, string name, int value)
    {
        for (Type t = o.GetType(); t != null; t = t.BaseType)
        {
            FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (f == null) continue;
            if (f.FieldType == typeof(int) && (int)f.GetValue(o) == 0) f.SetValue(o, value);
            return;
        }
    }

    private static T FindFirst<T>() where T : UnityEngine.Object
    {
        string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
        return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
    }

    private static T LoadGuidPref<T>(string key) where T : UnityEngine.Object
    {
        string guid = EditorPrefs.GetString(key, "");
        if (string.IsNullOrEmpty(guid)) return null;
        string path = AssetDatabase.GUIDToAssetPath(guid);
        return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<T>(path);
    }

    private static void SaveGuidPref(string key, UnityEngine.Object obj)
    {
        string path = obj != null ? AssetDatabase.GetAssetPath(obj) : "";
        EditorPrefs.SetString(key, string.IsNullOrEmpty(path) ? "" : AssetDatabase.AssetPathToGUID(path));
    }
}
#endif
