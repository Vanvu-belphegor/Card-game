using TMPro;
using UnityEngine;

// Có thể gán prefab con thủ công hoặc để EnemyView tạo giao diện mặc định lúc chạy.
public class EnemyIntentView : MonoBehaviour
{
    [SerializeField] private SpriteRenderer icon;
    [SerializeField] private TMP_Text amountText;
    private Vector3 iconBaseScale = Vector3.one;
    private bool autoCreated;

    public static EnemyIntentView Create(EnemyView owner, Vector3 localAnchor, SpriteRenderer character, TMP_Text fontSource)
    {
        var root = new GameObject("EnemyIntent");
        root.transform.SetParent(owner.transform, false);
        root.transform.localPosition = localAnchor;
        float unit = 1f / Mathf.Max(0.001f, Mathf.Abs(owner.transform.lossyScale.x));
        root.transform.localScale = Vector3.one * unit;
        var view = root.AddComponent<EnemyIntentView>();
        view.autoCreated = true;
        var iconGo = new GameObject("Icon");
        iconGo.transform.SetParent(root.transform, false);
        iconGo.transform.localPosition = new Vector3(-0.52f, 0, 0);
        view.icon = iconGo.AddComponent<SpriteRenderer>();
        var textGo = new GameObject("Number");
        textGo.transform.SetParent(root.transform, false);
        textGo.transform.localPosition = new Vector3(0.22f, 0, -0.02f);
        var tmp = textGo.AddComponent<TextMeshPro>();
        if (fontSource != null && fontSource.font != null) tmp.font = fontSource.font;
        tmp.fontSize = 3.1f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = false;
        tmp.rectTransform.sizeDelta = new Vector2(3.2f, 0.7f);
        view.amountText = tmp;
        if (character != null)
        {
            view.icon.sortingLayerID = character.sortingLayerID;
            view.icon.sortingOrder = character.sortingOrder + 8;
            var mesh = tmp.GetComponent<MeshRenderer>();
            if (mesh != null) { mesh.sortingLayerID = character.sortingLayerID; mesh.sortingOrder = character.sortingOrder + 9; }
        }
        view.Hide();
        return view;
    }
    private void Awake() { if (icon != null) iconBaseScale = icon.transform.localScale; }
    public void Hide()
    {
        if (icon != null) icon.enabled = false;
        if (amountText != null) amountText.enabled = false;
    }
    // Thay ý định bằng một chữ trạng thái (vd "STUN"): chiêu dự kiến sẽ không được thực hiện
    public void ShowStatus(string code, Color color)
    {
        if (icon != null) icon.enabled = false;
        if (amountText == null) return;
        amountText.text = code;
        amountText.color = color;
        amountText.enabled = true;
        if (autoCreated) amountText.transform.localPosition = new Vector3(0f, 0, -0.02f);
    }
    public void Show(EnemyMoveData move, int perHit)
    {
        if (move == null) { Hide(); return; }
        Color color = IntentColor(move.IntentType);
        bool hasIcon = icon != null && move.Icon != null;
        if (icon != null)
        {
            icon.sprite = move.Icon;
            icon.enabled = hasIcon;
            // Không nhuộm artwork gốc; màu ý định hiển thị ở chữ.
            icon.color = Color.white;
            if (autoCreated && hasIcon)
            {
                float size = Mathf.Max(move.Icon.bounds.size.x, move.Icon.bounds.size.y, 0.001f);
                icon.transform.localScale = iconBaseScale * (0.46f / size);
            }
        }
        if (amountText != null)
        {
            string number = move.HitCount > 1 ? $"{move.HitCount}×{perHit}" : perHit.ToString();
            // Dùng chữ ngắn làm biểu tượng dự phòng: font TMP cũ vẫn đọc được dù thiếu dấu tiếng Việt.
            string code = IntentCode(move.IntentType);
            amountText.text = move.HitCount > 0 ? (hasIcon ? number : code + " " + number) : (hasIcon ? "" : code);
            amountText.color = color;
            amountText.enabled = amountText.text.Length > 0;
            if (autoCreated) amountText.transform.localPosition = new Vector3(hasIcon ? 0.22f : 0f, 0, -0.02f);
            if (autoCreated && hasIcon && move.HitCount == 0) icon.transform.localPosition = Vector3.zero;
            else if (autoCreated) icon.transform.localPosition = new Vector3(-0.52f, 0, 0);
        }
    }
    private static string IntentCode(EnemyIntentType kind) => kind switch
    {
        EnemyIntentType.Attack => "ATK", EnemyIntentType.Defend => "DEF", EnemyIntentType.Buff => "BUFF",
        EnemyIntentType.Debuff => "DEBUFF", EnemyIntentType.Charge => "CHARGE", _ => "SPECIAL"
    };
    private static Color IntentColor(EnemyIntentType kind) => kind switch
    {
        EnemyIntentType.Attack => new Color(1f, 0.52f, 0.48f), EnemyIntentType.Defend => new Color(0.55f, 0.82f, 1f),
        EnemyIntentType.Buff => new Color(0.62f, 1f, 0.55f), EnemyIntentType.Debuff => new Color(0.86f, 0.65f, 1f),
        EnemyIntentType.Charge => new Color(1f, 0.85f, 0.45f), _ => Color.white
    };
}
