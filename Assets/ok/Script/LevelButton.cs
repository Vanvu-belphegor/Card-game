using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Một ô màn chơi: số màn, ổ khóa, 3 ngôi sao. Do LevelSelectUI điều khiển.
[RequireComponent(typeof(Button))]
public class LevelButton : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text numberText;
    [SerializeField] private GameObject lockOverlay;
    [SerializeField] private Image[] stars;
    [SerializeField] private Color starFilled = new Color(1f, 0.82f, 0.2f, 1f);
    [SerializeField] private Color starEmpty = new Color(1f, 1f, 1f, 0.25f);

    public int Level { get; private set; }

    public void Setup(int level, Action<int> onPressed)
    {
        Level = level;
        if (button == null) button = GetComponent<Button>();
        if (numberText != null) numberText.text = level.ToString();

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onPressed?.Invoke(Level));
        Refresh();
    }

    public void Refresh()
    {
        bool unlocked = LevelProgress.IsUnlocked(Level);
        int got = LevelProgress.GetStars(Level);

        if (button != null) button.interactable = unlocked;
        if (lockOverlay != null) lockOverlay.SetActive(!unlocked);

        if (stars == null) return;
        for (int i = 0; i < stars.Length; i++)
        {
            if (stars[i] == null) continue;
            stars[i].gameObject.SetActive(unlocked);      // màn khóa thì ẩn sao (giống EP40)
            stars[i].color = i < got ? starFilled : starEmpty;
        }
    }
}
