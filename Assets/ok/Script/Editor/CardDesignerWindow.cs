#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Tools > Card Designer
// Cửa sổ dành cho người thiết kế: chọn ảnh, effect, nhãn, hoạt ảnh của Hero, xem trước rồi bấm "Đồng ý" để tạo CardData.
// Có 2 chế độ: "Tạo lá mới" và "Sửa lá có sẵn" (sửa trên một BẢN SAO, chỉ ghi vào asset khi bấm Lưu).
// Chỉ chạy trong Unity Editor (không vào bản build).
// Lưu ý: cần đã cài gói hoạt ảnh (CardData.AnimationOverride).
public class CardDesignerWindow : EditorWindow
{
    private const string DefaultFolder = "Assets/ok/Data/Cards";
    private const string ControllerPref = "CardDesigner.ControllerGuid";
    private const string HeroPref = "CardDesigner.HeroGuid";
    private const string AutoLabel = "(Tự động theo Type/Tag)";

    // KHÔNG dùng HideAndDontSave: cờ đó gồm NotEditable nên mọi ô trong Inspector bị khóa xám.
    private const HideFlags DraftFlags = HideFlags.DontSaveInEditor | HideFlags.DontUnloadUnusedAsset;

    private enum Mode { Create, Edit }
    private Mode mode = Mode.Create;
    private CardData editTarget;     // asset gốc đang sửa (chỉ ghi khi bấm Lưu)
    private string originalName;
    private bool nameChanged;

    // ── Dữ liệu đang soạn ────────────────────────────────────────────
    private CardData draft;
    private SerializedObject so;
    private SerializedProperty pDesc, pMana, pImage, pType, pAnim, pManual, pOther, pManualTags, pExcludedTags;

    private string cardName = "";
    private string folder = DefaultFolder;
    private bool addToDeck;
    private int deckCopies = 1;
    private HeroData hero;
    private AnimatorController controller;
    private string[] stateNames = new string[0];
    private readonly List<CardTag> allTags = new();

    private Vector2 leftScroll, rightScroll;
    private string statusMessage;
    private Object statusObject;

    // ── Xem trước hoạt ảnh ───────────────────────────────────────────
    private string previewState;
    private AnimationClip previewClip;
    private readonly List<(float time, Sprite sprite)> frames = new();
    private float clock;
    private bool playing = true;
    private double lastTick;

    private GUIStyle richStyle;

    [MenuItem("Tools/Card Designer")]
    public static void Open()
    {
        var w = GetWindow<CardDesignerWindow>("Card Designer");
        w.minSize = new Vector2(860, 620);
    }

    // ── Vòng đời ─────────────────────────────────────────────────────
    private void OnEnable()
    {
        controller = LoadByGuidPref<AnimatorController>(ControllerPref) ?? FindDefaultController();
        hero = LoadByGuidPref<HeroData>(HeroPref) ?? FindFirstAsset<HeroData>();
        RefreshStates();
        RefreshTags();
        NewDraft();
        lastTick = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
    }

    private void OnDisable()
    {
        EditorApplication.update -= Tick;
        DiscardDraft();
    }

    private void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        float dt = (float)(now - lastTick);
        lastTick = now;
        if (!playing || previewClip == null || frames.Count == 0) return;
        clock += dt;
        float len = Mathf.Max(0.05f, previewClip.length);
        if (clock > len) clock %= len;
        Repaint();
    }

    // ── Bản nháp ─────────────────────────────────────────────────────
    private void NewDraft()
    {
        DiscardDraft();
        draft = CreateInstance<CardData>();
        draft.hideFlags = DraftFlags; // tránh bị dọn bộ nhớ khi đang soạn nhưng vẫn sửa được
        so = new SerializedObject(draft);
        BindProps();

        if (pMana != null) pMana.intValue = 1;
        if (pType != null) pType.enumValueIndex = (int)CardType.Attack;
        if (pManual != null) pManual.isExpanded = true;
        if (pOther != null) pOther.isExpanded = true;
        so.ApplyModifiedProperties();

        previewState = null;
        cardName = "";
    }

    private void BindProps()
    {
        pDesc = Prop("Description");
        pMana = Prop("Mana");
        pImage = Prop("Image");
        pType = Prop("Type");
        pAnim = Prop("AnimationOverride");
        pManual = Prop("ManualTargetEffect");
        pOther = Prop("OtherEffects");
        pManualTags = Prop("ManualTags");
        pExcludedTags = Prop("ExcludedTags");
    }

    // Nạp một lá có sẵn vào form bằng một BẢN SAO. Asset gốc không đổi cho tới khi bấm Lưu.
    private void LoadForEdit(CardData target)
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
        if (pManual != null) pManual.isExpanded = true;
        if (pOther != null) pOther.isExpanded = true;

        cardName = target.name;
        previewState = null;
    }

    private static string AssetFolderOf(Object asset)
    {
        string path = AssetDatabase.GetAssetPath(asset);
        return Path.GetDirectoryName(path).Replace('\\', '/');
    }

    private void DiscardDraft()
    {
        if (draft != null && !AssetDatabase.Contains(draft)) DestroyImmediate(draft);
        draft = null;
        so = null;
    }

    private SerializedProperty Prop(string name) => so.FindProperty($"<{name}>k__BackingField");

    // ── Giao diện ────────────────────────────────────────────────────
    private void OnGUI()
    {
        if (richStyle == null)
        {
            richStyle = new GUIStyle(EditorStyles.wordWrappedLabel) { richText = true };
        }
        if (mode == Mode.Create && (draft == null || so == null)) NewDraft();

        DrawHeader();
        if (draft == null || so == null)
        {
            EditorGUILayout.HelpBox("Chọn một lá bài ở ô phía trên để sửa.", MessageType.Info);
            return;
        }

        if (pDesc == null || pMana == null || pImage == null || pType == null || pAnim == null ||
            pManual == null || pOther == null || pManualTags == null || pExcludedTags == null)
        {
            EditorGUILayout.HelpBox(
                "Không tìm thấy một số field của CardData (có thể chưa copy gói hoạt ảnh có AnimationOverride, " +
                "hoặc CardData đã đổi tên field).", MessageType.Error);
            if (GUILayout.Button("Thử lại")) NewDraft();
            return;
        }

        so.Update();

        EditorGUILayout.BeginHorizontal();

        // ── Cột trái: form ──
        EditorGUILayout.BeginVertical();
        leftScroll = EditorGUILayout.BeginScrollView(leftScroll);
        DrawInfoSection();
        DrawEffectSection();
        DrawTagSection();
        DrawAnimationSection();
        DrawSaveSection();
        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();

        so.ApplyModifiedProperties();

        // ── Cột phải: xem trước + kiểm tra + nút tạo ──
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
        int m = GUILayout.Toolbar((int)mode, new[] { "Tạo lá mới", "Sửa lá có sẵn" }, GUILayout.Height(24));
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
            var picked = (CardData)EditorGUILayout.ObjectField("Lá bài cần sửa", editTarget, typeof(CardData), false);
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
        EditorGUILayout.LabelField("1. Thông tin lá bài", EditorStyles.boldLabel);
        cardName = EditorGUILayout.TextField(mode == Mode.Edit ? "Tên (đổi tên = đổi tên file)" : "Tên (cũng là tên file)", cardName);
        EditorGUILayout.PropertyField(pImage, new GUIContent("Ảnh"));
        EditorGUILayout.PropertyField(pMana, new GUIContent("Mana"));
        EditorGUILayout.PropertyField(pType, new GUIContent("Loại (Type)"));
        EditorGUILayout.PropertyField(pDesc, new GUIContent("Mô tả"));
        EditorGUILayout.HelpBox(
            "Gõ ví dụ \"Gây 5 sát thương\": số khớp với số của hiệu ứng sẽ tự cập nhật theo buff. " +
            "Hoặc bấm \"Tạo mô tả tự động\" ở mục 2 để máy viết sẵn giúp bạn.", MessageType.None);
        EditorGUILayout.Space(8);
    }

    private void DrawEffectSection()
    {
        EditorGUILayout.LabelField("2. Hiệu ứng của lá", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Mỗi khối là MỘT hiệu ứng: chọn \"Nhắm vào\" ai, rồi chọn \"Làm gì\".\n" +
            "\"Người chơi kéo bài vào địch\" = lá có mũi tên để chọn mục tiêu (chỉ dùng được cho 1 hiệu ứng).",
            MessageType.Info);

        EffectListUI.Draw(so, pManual, pOther, Repaint);

        EditorGUILayout.Space(2);
        if (GUILayout.Button("Tạo mô tả tự động từ các hiệu ứng (có thể sửa lại ở mục 1)"))
        {
            so.ApplyModifiedProperties(); // để draft cập nhật rồi mới đọc
            string suggestion = EffectListUI.SuggestDescription(draft);
            if (!string.IsNullOrEmpty(suggestion))
            {
                pDesc.stringValue = suggestion;
                so.ApplyModifiedProperties();
                GUI.FocusControl(null);
            }
        }
        EditorGUILayout.Space(8);
    }

    private bool showTags;

    private void DrawTagSection()
    {
        int handCount = pManualTags.arraySize + pExcludedTags.arraySize;
        string title = "3. Nhãn (Tag) - tự động theo hiệu ứng";
        if (handCount > 0) title += $"   (đang chỉnh tay: {handCount})";

        var foldStyle = new GUIStyle(EditorStyles.foldout) { fontStyle = FontStyle.Bold };
        showTags = EditorGUILayout.Foldout(showTags, title, true, foldStyle);

        EditorGUILayout.LabelField("Nhãn của lá: " + SafeFinalTags(), EditorStyles.wordWrappedMiniLabel);

        if (showTags)
        {
            if (allTags.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    "Chưa có asset CardTag nào. Chạy Tools > Card Tags > Create Default Tags And Rules.", MessageType.Warning);
            }
            else
            {
                EditorGUILayout.HelpBox(
                    "Nhãn đã được thêm TỰ ĐỘNG theo loại hiệu ứng (bảng TagRules), thường không cần làm gì ở đây.\n" +
                    "Chỉ chọn \"Thêm\" khi muốn gắn thêm một nhãn, hoặc \"Bỏ\" khi muốn bỏ một nhãn tự động.",
                    MessageType.None);

                HashSet<CardTag> final = SafeFinalSet();
                string[] states = { "Tự động", "Thêm", "Bỏ" };
                Color old = GUI.color;
                foreach (CardTag tag in allTags)
                {
                    if (tag == null) continue;
                    EditorGUILayout.BeginHorizontal();
                    GUI.color = tag.Color;
                    GUILayout.Label(tag.name + (final.Contains(tag) ? "   (đang có)" : ""), GUILayout.Width(180));
                    GUI.color = old;

                    int state = ArrayHas(pManualTags, tag) ? 1 : ArrayHas(pExcludedTags, tag) ? 2 : 0;
                    int next = EditorGUILayout.Popup(state, states, GUILayout.Width(90));
                    if (next != state)
                    {
                        ArraySet(pManualTags, tag, next == 1);
                        ArraySet(pExcludedTags, tag, next == 2);
                    }
                    EditorGUILayout.EndHorizontal();
                }
                GUI.color = old;
            }
        }
        EditorGUILayout.Space(8);
    }

    private void DrawAnimationSection()
    {
        EditorGUILayout.LabelField("4. Hoạt ảnh của Hero khi dùng lá này", EditorStyles.boldLabel);

        EditorGUI.BeginChangeCheck();
        controller = (AnimatorController)EditorGUILayout.ObjectField(
            "Animator của Hero", controller, typeof(AnimatorController), false);
        if (EditorGUI.EndChangeCheck())
        {
            SaveGuidPref(ControllerPref, controller);
            RefreshStates();
            previewState = null;
        }

        if (stateNames.Length > 0)
        {
            var options = new List<string> { AutoLabel };
            options.AddRange(stateNames);

            string cur = pAnim.stringValue;
            int idx = string.IsNullOrEmpty(cur) ? 0 : System.Array.IndexOf(stateNames, cur) + 1;
            if (idx == 0 && !string.IsNullOrEmpty(cur))
            {
                options.Add("(không có) " + cur);
                idx = options.Count - 1;
            }

            int picked = EditorGUILayout.Popup("Hoạt ảnh", idx, options.ToArray());
            if (picked != idx)
            {
                if (picked == 0) pAnim.stringValue = "";
                else if (picked <= stateNames.Length) pAnim.stringValue = stateNames[picked - 1];
            }
        }
        else
        {
            pAnim.stringValue = EditorGUILayout.TextField("Tên state", pAnim.stringValue);
        }

        EditorGUILayout.HelpBox(
            "Để \"Tự động\": Hero tự chọn theo nhãn rồi theo Type (cấu hình ở component CombatantAnimation). " +
            "Chọn một state cụ thể thì lá này luôn dùng hoạt ảnh đó.", MessageType.None);
        EditorGUILayout.Space(8);
    }

    private void DrawSaveSection()
    {
        if (mode == Mode.Edit)
        {
            if (GUILayout.Button("Làm mới danh sách Tag / State")) { RefreshTags(); RefreshStates(); }
            EditorGUILayout.Space(8);
            return;
        }

        EditorGUILayout.LabelField("5. Nơi lưu", EditorStyles.boldLabel);
        folder = EditorGUILayout.TextField("Thư mục", folder);

        EditorGUI.BeginChangeCheck();
        hero = (HeroData)EditorGUILayout.ObjectField("Hero", hero, typeof(HeroData), false);
        if (EditorGUI.EndChangeCheck()) SaveGuidPref(HeroPref, hero);

        addToDeck = EditorGUILayout.Toggle("Thêm vào Deck của Hero", addToDeck);
        if (addToDeck) deckCopies = EditorGUILayout.IntSlider("Số bản trong Deck", deckCopies, 1, 10);

        if (GUILayout.Button("Làm mới danh sách Tag / State")) { RefreshTags(); RefreshStates(); }
        EditorGUILayout.Space(8);
    }

    // ── Cột phải ─────────────────────────────────────────────────────
    private void DrawPreviewPanel()
    {
        EditorGUILayout.LabelField("Xem trước", EditorStyles.boldLabel);

        // Lá bài
        Rect box = GUILayoutUtility.GetRect(290, 340, GUILayout.ExpandWidth(false));
        GUI.Box(box, GUIContent.none);

        string title = string.IsNullOrWhiteSpace(cardName) ? "(chưa đặt tên)" : cardName.Trim();
        GUI.Label(new Rect(box.x + 10, box.y + 8, box.width - 60, 22), title, EditorStyles.boldLabel);
        GUI.Label(new Rect(box.xMax - 50, box.y + 8, 40, 22), draft.Mana.ToString(), EditorStyles.boldLabel);

        Rect img = new Rect(box.x + 10, box.y + 34, box.width - 20, 140);
        EditorGUI.DrawRect(img, new Color(0.12f, 0.12f, 0.12f));
        if (draft.Image != null) DrawSprite(img, draft.Image);

        GUI.Label(new Rect(box.x + 10, box.y + 178, box.width - 20, 18), draft.Type.ToString(), EditorStyles.miniLabel);
        GUI.Label(new Rect(box.x + 10, box.y + 198, box.width - 20, box.height - 206), BuildDescription(), richStyle);

        // Nhãn cuối cùng
        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("Nhãn cuối cùng của lá", EditorStyles.miniBoldLabel);
        EditorGUILayout.LabelField(SafeFinalTags(), EditorStyles.wordWrappedLabel);

        // Hoạt ảnh
        EditorGUILayout.Space(6);
        DrawAnimationPreview();

        // Kiểm tra
        EditorGUILayout.Space(6);
        List<(MessageType type, string text)> messages = Validate();
        bool hasError = messages.Any(m => m.type == MessageType.Error);
        foreach (var m in messages) EditorGUILayout.HelpBox(m.text, m.type);
        DrawMissingRuleButtons();

        // Nút tạo
        EditorGUILayout.Space(6);
        bool isEdit = mode == Mode.Edit;
        using (new EditorGUI.DisabledScope(hasError))
        {
            if (GUILayout.Button(isEdit ? "✔ Lưu thay đổi" : "✔ Đồng ý & tạo lá bài", GUILayout.Height(34)))
            {
                if (isEdit ? TrySaveEdit() : TryCreate()) GUIUtility.ExitGUI();
            }
        }
        if (isEdit)
        {
            using (new EditorGUI.DisabledScope(hasError || !nameChanged))
            {
                if (GUILayout.Button("Lưu thành lá MỚI (đổi tên trước)"))
                {
                    if (TrySaveAsNew()) GUIUtility.ExitGUI();
                }
            }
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

    private void DrawAnimationPreview()
    {
        EditorGUILayout.LabelField("Xem thử hoạt ảnh", EditorStyles.miniBoldLabel);

        string state = ResolvePreviewState();
        if (state != previewState) LoadPreview(state);

        bool isAuto = string.IsNullOrEmpty(draft.AnimationOverride);
        string label = string.IsNullOrEmpty(state) ? "(Type None: không chạy hoạt ảnh)" : state;
        if (isAuto && !string.IsNullOrEmpty(state)) label += "  (mặc định theo Type, thực tế có thể khác nếu Hero có Tag States)";
        EditorGUILayout.LabelField(label, EditorStyles.wordWrappedMiniLabel);

        Rect r = GUILayoutUtility.GetRect(150, 150, GUILayout.ExpandWidth(false));
        EditorGUI.DrawRect(r, new Color(0.12f, 0.12f, 0.12f));
        Sprite frame = CurrentFrame();
        if (frame != null) DrawSprite(r, frame);
        else GUI.Label(r, previewClip == null ? "(không có clip để xem)" : "(clip không có sprite)", EditorStyles.centeredGreyMiniLabel);

        playing = GUILayout.Toggle(playing, playing ? "▶ Đang chạy" : "⏸ Tạm dừng", "Button", GUILayout.Width(110));
    }

    // ── Xem trước: hỗ trợ ────────────────────────────────────────────
    private string ResolvePreviewState()
    {
        if (!string.IsNullOrEmpty(draft.AnimationOverride)) return draft.AnimationOverride;
        switch (draft.Type)
        {
            case CardType.Attack: return "attack";
            case CardType.Skill: return "buff1";
            case CardType.Power: return "buff2";
            default: return null;
        }
    }

    private void LoadPreview(string state)
    {
        previewState = state;
        previewClip = null;
        frames.Clear();
        clock = 0f;
        if (controller == null || string.IsNullOrEmpty(state)) return;

        foreach (AnimatorControllerLayer layer in controller.layers)
            foreach (ChildAnimatorState cs in layer.stateMachine.states)
                if (cs.state.name == state && previewClip == null)
                    previewClip = cs.state.motion as AnimationClip;

        if (previewClip == null) return;

        foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(previewClip))
        {
            if (binding.type != typeof(SpriteRenderer) || binding.propertyName != "m_Sprite") continue;
            foreach (ObjectReferenceKeyframe key in AnimationUtility.GetObjectReferenceCurve(previewClip, binding))
                frames.Add((key.time, key.value as Sprite));
            break;
        }
    }

    private Sprite CurrentFrame()
    {
        if (frames.Count == 0) return null;
        Sprite result = frames[0].sprite;
        foreach (var f in frames)
        {
            if (f.time <= clock) result = f.sprite;
            else break;
        }
        return result;
    }

    private static void DrawSprite(Rect area, Sprite sprite)
    {
        if (sprite == null || sprite.texture == null) return;
        Texture2D tex = sprite.texture;
        Rect tr = sprite.textureRect;
        Rect uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);

        float aspect = tr.width / Mathf.Max(1f, tr.height);
        Rect fit = area;
        if (aspect > area.width / area.height)
        {
            fit.height = area.width / aspect;
            fit.y += (area.height - fit.height) * 0.5f;
        }
        else
        {
            fit.width = area.height * aspect;
            fit.x += (area.width - fit.width) * 0.5f;
        }
        GUI.DrawTextureWithTexCoords(fit, tex, uv);
    }

    private string BuildDescription()
    {
        try
        {
            Card card = new Card(draft);
            string text = CardDescription.Build(card, null);
            return string.IsNullOrWhiteSpace(text) ? "(chưa có mô tả)" : text;
        }
        catch (System.Exception)
        {
            return "(chưa dựng được mô tả: kiểm tra lại effect)";
        }
    }

    private HashSet<CardTag> SafeFinalSet()
    {
        try { return TagRules.ResolveTags(draft); }
        catch (System.Exception) { return new HashSet<CardTag>(); }
    }

    private string SafeFinalTags()
    {
        try { return CardDataEditor.Join(TagRules.ResolveTags(draft)); }
        catch (System.Exception) { return "(chưa tính được)"; }
    }

    // ── Kiểm tra hợp lệ ──────────────────────────────────────────────
    private List<(MessageType type, string text)> Validate()
    {
        var list = new List<(MessageType, string)>();
        string n = (cardName ?? "").Trim();

        if (n.Length == 0) list.Add((MessageType.Error, "Chưa đặt tên lá bài."));
        else if (n.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            list.Add((MessageType.Error, "Tên có ký tự không hợp lệ cho tên file."));

        nameChanged = mode == Mode.Edit && n != originalName;
        if (mode == Mode.Create)
        {
            if (!AssetDatabase.IsValidFolder(folder))
                list.Add((MessageType.Error, $"Thư mục '{folder}' chưa tồn tại."));
            else if (n.Length > 0 && !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID($"{folder}/{n}.asset")))
                list.Add((MessageType.Error, $"Đã có asset '{n}.asset' trong thư mục này. Hãy đổi tên."));
        }
        else if (editTarget != null && nameChanged && n.Length > 0 &&
                 !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID($"{AssetFolderOf(editTarget)}/{n}.asset")))
        {
            list.Add((MessageType.Error, $"Đã có asset '{n}.asset' cùng thư mục. Hãy đổi tên khác."));
        }

        if (draft.Mana < 0) list.Add((MessageType.Error, "Mana không được âm."));
        if (draft.Image == null) list.Add((MessageType.Warning, "Chưa chọn ảnh."));
        if (draft.Type == CardType.None) list.Add((MessageType.Warning, "Loại (Type) đang là None."));
        if (string.IsNullOrWhiteSpace(draft.Description)) list.Add((MessageType.Warning, "Chưa có mô tả."));

        // Effect
        bool hasAnyEffect = draft.ManualTargetEffect != null;
        int manualOffset = draft.ManualTargetEffect != null ? 1 : 0; // hiệu ứng kéo vào địch luôn là số 1
        if (draft.OtherEffects != null)
        {
            for (int i = 0; i < draft.OtherEffects.Count; i++)
            {
                AutoTargetEffect e = draft.OtherEffects[i];
                if (e == null || (e.Effect == null && e.TargetMode == null))
                {
                    list.Add((MessageType.Error, $"Hiệu ứng {i + 1 + manualOffset} đang trống (bấm Xóa hoặc chọn \"Nhắm vào\" + \"Làm gì\")."));
                    continue;
                }
                if (e.Effect == null) list.Add((MessageType.Error, $"Hiệu ứng {i + 1 + manualOffset} chưa chọn \"Làm gì\"."));
                else if (e.TargetMode == null) list.Add((MessageType.Error, $"Hiệu ứng {i + 1 + manualOffset} chưa chọn \"Nhắm vào\"."));
                else hasAnyEffect = true;
            }
        }
        if (!hasAnyEffect) list.Add((MessageType.Error, "Lá bài chưa có effect nào."));
        if (draft.ManualTargetEffect != null)
            list.Add((MessageType.Info, "Lá này có hiệu ứng \"Người chơi kéo bài vào địch\": người chơi phải kéo bài vào địch."));

        // TagRules
        TagRules rules = TagRules.Active;
        if (rules != null)
        {
            foreach (Effect effect in AllEffects())
                if (!rules.TryGetTags(effect.TagKey, out _))
                    list.Add((MessageType.Warning, $"Effect '{effect.TagKey}' chưa có luật trong TagRules (lá vẫn tạo được)."));
        }

        // Hoạt ảnh
        string anim = draft.AnimationOverride;
        if (!string.IsNullOrEmpty(anim) && stateNames.Length > 0 && System.Array.IndexOf(stateNames, anim) < 0)
            list.Add((MessageType.Error, $"Animator không có state '{anim}'."));

        if (mode == Mode.Create && addToDeck && hero == null) list.Add((MessageType.Warning, "Đã bật thêm vào Deck nhưng chưa chọn Hero."));

        return list;
    }

    // Effect chưa có luật trong TagRules: bấm một nút để thêm luật rỗng ("cố ý không có nhãn") cho hết cảnh báo.
    private void DrawMissingRuleButtons()
    {
        TagRules rules = TagRules.Active;
        if (rules == null) return;
        foreach (string key in AllEffects().Select(e => e.TagKey).Distinct().ToList())
        {
            if (rules.TryGetTags(key, out _)) continue;
            if (GUILayout.Button($"Thêm luật không nhãn cho '{key}' (hết cảnh báo)"))
            {
                AddEmptyRule(rules, key);
                GUIUtility.ExitGUI();
            }
        }
    }

    private static void AddEmptyRule(TagRules rules, string key)
    {
        var tso = new SerializedObject(rules);
        SerializedProperty arr = tso.FindProperty("rules");
        int n = arr.arraySize;
        arr.InsertArrayElementAtIndex(n);
        SerializedProperty el = arr.GetArrayElementAtIndex(n);
        el.FindPropertyRelative("key").stringValue = key;
        el.FindPropertyRelative("tags").arraySize = 0;
        tso.ApplyModifiedProperties();
        EditorUtility.SetDirty(rules);
        AssetDatabase.SaveAssets();
    }

    private IEnumerable<Effect> AllEffects()
    {
        if (draft.ManualTargetEffect != null) yield return draft.ManualTargetEffect;
        if (draft.OtherEffects == null) yield break;
        foreach (AutoTargetEffect e in draft.OtherEffects)
            if (e != null && e.Effect != null) yield return e.Effect;
    }

    // ── Tạo asset ────────────────────────────────────────────────────
    private bool TryCreate()
    {
        string n = cardName.Trim();
        string path = $"{folder}/{n}.asset";

        string summary = $"Tạo lá bài '{n}' tại:\n{path}";
        if (addToDeck && hero != null) summary += $"\n\nVà thêm {deckCopies} bản vào Deck của '{hero.name}'.";
        if (!EditorUtility.DisplayDialog("Tạo lá bài", summary, "Tạo", "Hủy")) return false;

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(draft);
        draft.hideFlags = HideFlags.None;

        CardData created = draft;
        AssetDatabase.CreateAsset(created, path);
        AssetDatabase.SaveAssets();

        string message = $"Đã tạo: {path}";
        if (addToDeck && hero != null)
        {
            AddToDeck(created);
            message += $"\nĐã thêm {deckCopies} bản vào Deck của {hero.name}.";
        }

        // Bản nháp đã trở thành asset: bỏ tham chiếu (không Destroy) rồi tạo bản nháp mới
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
        string n = cardName.Trim();
        string path = AssetDatabase.GetAssetPath(editTarget);

        string summary = $"Lưu thay đổi vào:\n{path}";
        if (n != originalName) summary += $"\n\nVà đổi tên thành '{n}'.";
        if (!EditorUtility.DisplayDialog("Lưu thay đổi", summary, "Lưu", "Hủy")) return false;

        so.ApplyModifiedProperties();
        draft.hideFlags = HideFlags.None; // CopySerialized có thể chép cả cờ ẩn, nên đưa về bình thường trước

        Undo.RecordObject(editTarget, "Card Designer: sửa lá bài");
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

        CardData saved = editTarget;
        LoadForEdit(saved); // nạp lại bản sao mới từ asset vừa lưu để sửa tiếp
        statusMessage = message;
        statusObject = saved;
        return true;
    }

    private bool TrySaveAsNew()
    {
        if (editTarget == null) return false;
        string n = cardName.Trim();
        string path = $"{AssetFolderOf(editTarget)}/{n}.asset";

        string summary = $"Tạo lá MỚI '{n}' tại:\n{path}\n\nLá '{originalName}' được giữ nguyên.";
        if (!EditorUtility.DisplayDialog("Lưu thành lá mới", summary, "Tạo", "Hủy")) return false;

        so.ApplyModifiedProperties();
        draft.hideFlags = HideFlags.None;

        CardData created = draft;
        AssetDatabase.CreateAsset(created, path);
        AssetDatabase.SaveAssets();
        draft = null;
        so = null;

        LoadForEdit(created); // chuyển sang sửa lá vừa tạo
        statusMessage = $"Đã tạo lá mới: {path}";
        statusObject = created;
        Selection.activeObject = created;
        EditorGUIUtility.PingObject(created);
        return true;
    }

    private void AddToDeck(CardData card)
    {
        var hso = new SerializedObject(hero);
        SerializedProperty deck = hso.FindProperty("<Deck>k__BackingField");
        if (deck == null)
        {
            Debug.LogWarning("[CardDesigner] Không tìm thấy field Deck của HeroData.");
            return;
        }
        for (int i = 0; i < deckCopies; i++)
        {
            deck.arraySize++;
            deck.GetArrayElementAtIndex(deck.arraySize - 1).objectReferenceValue = card;
        }
        hso.ApplyModifiedProperties();
        EditorUtility.SetDirty(hero);
        AssetDatabase.SaveAssets();
    }

    // ── Tiện ích ─────────────────────────────────────────────────────
    private void RefreshStates()
    {
        var names = new List<string>();
        if (controller != null)
        {
            foreach (AnimatorControllerLayer layer in controller.layers)
                foreach (ChildAnimatorState cs in layer.stateMachine.states)
                    if (!names.Contains(cs.state.name)) names.Add(cs.state.name);
        }
        stateNames = names.ToArray();
    }

    private void RefreshTags()
    {
        allTags.Clear();
        foreach (string guid in AssetDatabase.FindAssets("t:CardTag"))
        {
            var tag = AssetDatabase.LoadAssetAtPath<CardTag>(AssetDatabase.GUIDToAssetPath(guid));
            if (tag != null) allTags.Add(tag);
        }
        allTags.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
    }

    private static AnimatorController FindDefaultController()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:AnimatorController Player"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == "Player")
                return AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        }
        return null;
    }

    private static T FindFirstAsset<T>() where T : Object
    {
        string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
        return guids.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0]));
    }

    private static T LoadByGuidPref<T>(string key) where T : Object
    {
        string guid = EditorPrefs.GetString(key, "");
        if (string.IsNullOrEmpty(guid)) return null;
        string path = AssetDatabase.GUIDToAssetPath(guid);
        return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<T>(path);
    }

    private static void SaveGuidPref(string key, Object asset)
    {
        if (asset == null) { EditorPrefs.DeleteKey(key); return; }
        EditorPrefs.SetString(key, AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset)));
    }

    private static bool ArrayHas(SerializedProperty array, Object obj)
    {
        for (int i = 0; i < array.arraySize; i++)
            if (array.GetArrayElementAtIndex(i).objectReferenceValue == obj) return true;
        return false;
    }

    private static void ArraySet(SerializedProperty array, Object obj, bool on)
    {
        if (on)
        {
            if (ArrayHas(array, obj)) return;
            array.arraySize++;
            array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = obj;
            return;
        }
        for (int i = array.arraySize - 1; i >= 0; i--)
        {
            SerializedProperty element = array.GetArrayElementAtIndex(i);
            if (element.objectReferenceValue != obj) continue;
            element.objectReferenceValue = null; // xóa mục tham chiếu object phải gán null trước rồi mới Delete
            array.DeleteArrayElementAtIndex(i);
        }
    }
}
#endif
