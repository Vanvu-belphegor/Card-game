#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// One-time, explicit source upgrade: no asset, scene or prefab is modified.
public static class CombatantAnimationCardDesignerUpgrade
{
    private const string PathInProject = "Assets/ok/Script/Editor/CardDesignerWindow.cs";
    [MenuItem("Tools/Hoạt ảnh nhân vật/Nâng cấp trình thiết kế bài")]
    public static void Upgrade()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists(PathInProject)) { Debug.LogWarning("Không tìm thấy CardDesignerWindow.cs."); return; }
        string original = File.ReadAllText(PathInProject);
        if (original.Contains("// CombatantAnimationProfile preview")) { EditorUtility.DisplayDialog("Card Designer", "Đã nâng cấp trước đó.", "OK"); return; }
        string result = original;
        try
        {
            // Keep all other card designer features. Abort on a changed method layout.
            result = ReplaceOne(result, @"(?m)^    private void DrawAnimationSection\(\)\r?\n    \{[\s\S]*?^    \}",
@"    private void DrawAnimationSection()
    {
        EditorGUILayout.LabelField(""4. Hoạt ảnh"", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(""Hoạt ảnh do Hero AnimationProfile quyết định. Chỉnh trong Tools > Hoạt ảnh nhân vật > Trình tạo hoạt ảnh."", MessageType.Info);
        hero = (HeroData)EditorGUILayout.ObjectField(""Hero để xem trước"", hero, typeof(HeroData), false);
        EditorGUILayout.Space(8);
    }");
            result = ReplaceOne(result, @"(?m)^    private void DrawAnimationPreview\(\)\r?\n    \{[\s\S]*?^    \}",
@"    private void DrawAnimationPreview()
    {
        // CombatantAnimationProfile preview
        EditorGUILayout.LabelField(""Xem thử hoạt ảnh"", EditorStyles.miniBoldLabel);
        if (hero == null || hero.AnimationProfile == null)
        {
            EditorGUILayout.LabelField(""Chọn Hero có AnimationProfile để xem trước."", EditorStyles.wordWrappedMiniLabel);
            return;
        }
        var profile = hero.AnimationProfile;
        string state;
        try { state = profile.ResolveForCard(new Card(draft)); }
        catch (System.Exception) { state = null; }
        EditorGUILayout.LabelField(state ?? ""(Không phát hoạt ảnh)"");
        if (!profile.TryGet(state, out var entry)) return;
        if (state != previewState) { previewState = state; clock = 0; }
        if (playing) clock = (float)(EditorApplication.timeSinceStartup % entry.Duration);
        int index = Mathf.Clamp(Mathf.FloorToInt(clock * entry.SafeFps), 0, entry.Frames.Length - 1);
        Rect r = GUILayoutUtility.GetRect(150, 150, GUILayout.ExpandWidth(false));
        var texture = AssetPreview.GetAssetPreview(entry.Frames[index]) ?? AssetPreview.GetMiniThumbnail(entry.Frames[index]);
        if (texture != null) GUI.DrawTexture(r, texture, ScaleMode.ScaleToFit, true);
        playing = GUILayout.Toggle(playing, playing ? ""Tạm dừng"" : ""Phát"", ""Button"");
        if (playing) Repaint();
    }");
            result = ReplaceOne(result, @"(?m)^    private string ResolvePreviewState\(\)\r?\n    \{[\s\S]*?^    \}",
@"    private string ResolvePreviewState() => hero != null && hero.AnimationProfile != null ? hero.AnimationProfile.ResolveForCard(new Card(draft)) : null;");
            result = ReplaceOne(result, @"(?m)^        string anim = draft\.AnimationOverride;\r?\n        if \(!string\.IsNullOrEmpty\(anim\)[^\r\n]*\r?\n            list\.Add\([^\r\n]*\);", "        // Animation is validated in the Hero profile, not the card.");
            result = result.Replace(", pAnim,", ",").Replace("        pAnim = Prop(\"AnimationOverride\");", "").Replace(" || pAnim == null", "");
            if (result.Contains("draft.AnimationOverride") || Regex.IsMatch(result, @"\bpAnim\b")) throw new InvalidOperationException("Vẫn còn tham chiếu cũ ngoài dự kiến; chưa sửa file.");
        }
        catch (Exception ex) { Debug.LogError("Đã hủy nâng cấp trình thiết kế bài: " + ex.Message); return; }
        if (!EditorUtility.DisplayDialog("Nâng cấp trình thiết kế bài?", "Chỉ sửa CardDesignerWindow.cs. Bản gốc được sao lưu ngoài Assets. Không thay đổi asset CardData hiện có.", "Nâng cấp", "Hủy")) return;
        string backup = "CardDesignerWindow.before-animation-upgrade." + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".cs.bak";
        File.WriteAllText(backup, original, new UTF8Encoding(false));
        File.WriteAllText(PathInProject, result, new UTF8Encoding(false));
        AssetDatabase.Refresh();
        Debug.Log("Đã nâng cấp trình thiết kế bài. Bản sao lưu: " + backup);
    }
    private static string ReplaceOne(string input, string pattern, string replacement)
    {
        var regex = new Regex(pattern);
        if (regex.Matches(input).Count != 1) throw new InvalidOperationException("Phiên bản CardDesignerWindow không khớp: " + pattern);
        return regex.Replace(input, _ => replacement, 1);
    }
}
#endif
