using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Một dòng trong danh sách "Bộ bài" bên phải. Bấm vào dòng = bỏ 1 lá đó khỏi bộ bài.
public class DeckRowUI : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text manaText;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text countText;

    private CardData data;
    private Action<CardData> onRemove;

    private void Awake()
    {
        if (button != null) button.onClick.AddListener(() => { if (data != null) onRemove?.Invoke(data); });
    }

    public void Bind(CardData card, int count, Action<CardData> remove)
    {
        data = card;
        onRemove = remove;
        manaText.text = card.Mana.ToString();
        nameText.text = card.name;
        countText.text = "x" + count;
    }
}
