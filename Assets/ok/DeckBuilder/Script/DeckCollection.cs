using System.Collections.Generic;
using UnityEngine;

// Danh sách TẤT CẢ lá bài người chơi được chọn khi xây bộ bài + luật bộ bài.
// Chỉ có MỘT asset, đặt tại Assets/Resources/DeckCollection.asset (tên phải đúng "DeckCollection"),
// giống cách TagRules đang làm. Tools > Deck Builder > Cập nhật danh sách bài sẽ tự quét và điền.
[CreateAssetMenu(menuName = "Data/Deck Collection")]
public class DeckCollection : ScriptableObject
{
    [Tooltip("Mọi lá bài có thể bỏ vào bộ bài. Không cần sắp xếp, màn hình tự xếp theo Mana rồi theo tên.")]
    [SerializeField] private List<CardData> cards = new();

    [Header("Luật bộ bài")]
    [Min(1)] [SerializeField] private int minDeckSize = 10;
    [Min(1)] [SerializeField] private int maxDeckSize = 30;
    [Tooltip("Số bản tối đa của MỘT lá trong bộ bài")]
    [Min(1)] [SerializeField] private int maxCopies = 3;

    public IReadOnlyList<CardData> Cards => cards;
    public int MinDeckSize => Mathf.Max(1, minDeckSize);
    public int MaxDeckSize => Mathf.Max(MinDeckSize, maxDeckSize);
    public int MaxCopies => Mathf.Max(1, maxCopies);

    // Tra lá bài theo tên asset (tên là thứ được lưu vào PlayerPrefs)
    public CardData Find(string cardName)
    {
        if (string.IsNullOrEmpty(cardName)) return null;
        foreach (CardData c in cards)
            if (c != null && c.name == cardName) return c;
        return null;
    }

    // ── Truy cập toàn cục (cùng kiểu với TagRules.Active) ────────────
    private static DeckCollection active;
    private static bool warnedMissing;

    public static DeckCollection Active
    {
        get
        {
            if (active == null) active = Resources.Load<DeckCollection>("DeckCollection");
            if (active == null && !warnedMissing)
            {
                warnedMissing = true;
                Debug.LogWarning("[DeckCollection] Không tìm thấy Assets/Resources/DeckCollection.asset. " +
                                 "Chạy menu Tools > Deck Builder > Cập nhật danh sách bài.");
            }
            return active;
        }
    }
}
