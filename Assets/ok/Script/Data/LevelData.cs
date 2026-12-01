using System.Collections.Generic;
using UnityEngine;

public enum LevelType { Normal, Elite, Boss }

public enum DeckRule
{
    PlayerDeck,   // bộ bài người chơi xây ở DeckBuilder (không có thì bộ mặc định của Hero)
    FixedDeck     // bộ bài cố định do màn quy định
}

[System.Serializable]
public class StartingStatus
{
    public StatusEffectType type = StatusEffectType.ARMOR;
    [Min(1)] public int stacks = 1;
}

// Dữ liệu MỘT màn chơi. Tạo bằng Tools > Level Designer (hoặc Create > Data > Level).
// Số thứ tự màn = vị trí trong LevelDatabase (1, 2, 3...).
// Chưa làm: phần thưởng, nhạc nền, ảnh nền, điều kiện thắng đặc biệt (hiện luôn là "tiêu diệt hết địch").
[CreateAssetMenu(menuName = "Data/Level")]
public class LevelData : ScriptableObject
{
    [SerializeField] private string levelName;
    [SerializeField, TextArea(1, 3)] private string description;
    [SerializeField] private LevelType levelType = LevelType.Normal;

    [Header("Hero")]
    [Tooltip("Để trống = dùng Hero đã gắn trong MatchSetupSystem")]
    [SerializeField] private HeroData heroOverride;
    [Tooltip("Mana mỗi lượt (hồi đầy ở đầu mỗi lượt)")]
    [SerializeField, Min(0)] private int startingMana = 3;
    [Tooltip("Số lá rút đầu trận và mỗi lượt")]
    [SerializeField, Range(1, 10)] private int handSize = 5;
    [Tooltip("Perk Hero nhận thêm ở màn này")]
    [SerializeField] private List<PerkData> heroPerks = new();
    [Tooltip("Trạng thái có sẵn đầu trận (vd: giáp)")]
    [SerializeField] private List<StartingStatus> heroStartingStatus = new();

    [Header("Bộ bài")]
    [SerializeField] private DeckRule deck = DeckRule.PlayerDeck;
    [SerializeField] private List<CardData> fixedDeck = new();

    [Header("Kẻ địch (theo thứ tự trái -> phải)")]
    [SerializeField] private List<EnemySpawnConfig> enemies = new();

    public string DisplayName => string.IsNullOrWhiteSpace(levelName) ? name : levelName;
    public string Description => description;
    public LevelType Type => levelType;
    public HeroData HeroOverride => heroOverride;
    public int StartingMana => startingMana;
    public int HandSize => handSize;
    public List<PerkData> HeroPerks => heroPerks ?? (heroPerks = new List<PerkData>());
    public List<StartingStatus> HeroStartingStatus => heroStartingStatus ?? (heroStartingStatus = new List<StartingStatus>());
    public DeckRule Deck => deck;
    public List<CardData> FixedDeck => fixedDeck ?? (fixedDeck = new List<CardData>());
    public List<EnemySpawnConfig> Enemies => enemies ?? (enemies = new List<EnemySpawnConfig>());

    public int TotalEnemyHealth()
    {
        int sum = 0;
        foreach (EnemySpawnConfig e in Enemies)
            if (e != null && e.Enemy != null) sum += e.ResolveHealth();
        return sum;
    }
}
