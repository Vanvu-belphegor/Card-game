using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Một ô lá bài trong lưới "Bộ sưu tập". Chuột trái = thêm 1 lá vào bộ bài, chuột phải = bỏ 1 lá.
// Tự dựng bởi Tools > Deck Builder, thường không cần gắn tay.
public class DeckCardTile : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private Button button;
    [SerializeField] private Image background;
    [SerializeField] private Image art;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text manaText;
    [SerializeField] private TMP_Text typeText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private CanvasGroup group;

    private CardData data;
    private Action<CardData> onAdd;
    private Action<CardData> onRemove;

    private static readonly Color AttackColor = new(0.42f, 0.16f, 0.17f, 0.97f);
    private static readonly Color SkillColor = new(0.16f, 0.27f, 0.47f, 0.97f);
    private static readonly Color PowerColor = new(0.32f, 0.20f, 0.46f, 0.97f);
    private static readonly Color OtherColor = new(0.20f, 0.22f, 0.28f, 0.97f);
    private static readonly Color InDeckColor = new(1f, 0.84f, 0.29f, 1f);
    private static readonly Color NotInDeckColor = new(1f, 1f, 1f, 0.6f);

    private void Awake()
    {
        if (button != null) button.onClick.AddListener(HandleAdd);
    }

    public void Bind(CardData card, string description, int inDeck, int maxCopies, bool canAdd,
        Action<CardData> add, Action<CardData> remove)
    {
        data = card;
        onAdd = add;
        onRemove = remove;

        nameText.text = card.name;
        manaText.text = card.Mana.ToString();
        descriptionText.text = description;

        bool hasArt = card.Image != null;
        art.enabled = hasArt;
        art.sprite = card.Image;

        typeText.text = TypeLabel(card.Type);
        background.color = TypeColor(card.Type);

        countText.text = $"Trong bộ: {inDeck}/{maxCopies}";
        countText.color = inDeck > 0 ? InDeckColor : NotInDeckColor;

        if (group != null) group.alpha = canAdd ? 1f : 0.55f;
    }

    private void HandleAdd()
    {
        if (data != null) onAdd?.Invoke(data);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right && data != null)
            onRemove?.Invoke(data);
    }

    public static string TypeLabel(CardType type) => type switch
    {
        CardType.Attack => "Tấn công",
        CardType.Skill => "Kỹ năng",
        CardType.Power => "Năng lực",
        _ => "Khác"
    };

    private static Color TypeColor(CardType type) => type switch
    {
        CardType.Attack => AttackColor,
        CardType.Skill => SkillColor,
        CardType.Power => PowerColor,
        _ => OtherColor
    };
}
