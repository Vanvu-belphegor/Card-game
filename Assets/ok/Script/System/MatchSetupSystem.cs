using System.Collections.Generic;
using UnityEngine;

// Dựng trận đấu. Nếu vào từ LevelSelect và màn đó có LevelData (trong LevelDatabase) thì dùng dữ liệu của màn;
// không thì dùng các ô cố định trong Inspector như trước (chơi thẳng scene trận vẫn chạy bình thường).
public class MatchSetupSystem : MonoBehaviour
{
    [SerializeField] private HeroData heroData;
    [Tooltip("Cũ: nên dùng danh sách Perks trong HeroData")]
    [SerializeField] private PerkData perkData;
    [SerializeField] private List<EnemyData> enemyDatas;

    private void Start()
    {
        LevelData level = LevelSession.CurrentData;
        if (LevelSession.CurrentLevel > 0 && level == null)
            Debug.LogWarning($"[MatchSetup] Màn {LevelSession.CurrentLevel} chưa có LevelData, dùng cấu hình mặc định trong Inspector.");

        HeroData hero = level != null && level.HeroOverride != null ? level.HeroOverride : heroData;

        HeroSystem.Instance.Setup(hero);
        HeroSystem.Instance.HandSize = level != null ? level.HandSize : 5;
        if (level != null) ManaSystem.Instance.SetMaxMana(level.StartingMana);

        EnemySystem.Instance.Setup(ResolveEnemies(level));

        // Bộ bài: Deck cố định của màn, hoặc bộ bài người chơi đã xây ở DeckBuilder (không có thì dùng bộ mặc định của Hero)
        List<CardData> deck = level != null && level.Deck == DeckRule.FixedDeck && level.FixedDeck.Count > 0
            ? level.FixedDeck
            : DeckStorage.ResolveDeck(hero.Deck);
        CardSystem.Instance.Setup(deck);

        // Perk đầu trận của Hero: HeroData + perk thêm của màn + ô perkData cũ (không thêm trùng)
        HashSet<PerkData> added = new();
        AddHeroPerks(hero.Perks, added);
        if (level != null) AddHeroPerks(level.HeroPerks, added);
        if (perkData != null && added.Add(perkData)) PerkSystem.Instance.AddPerk(new Perk(perkData));

        // Trạng thái có sẵn đầu trận của Hero (vd: 5 giáp)
        if (level != null)
            foreach (StartingStatus s in level.HeroStartingStatus)
                if (s.stacks > 0) HeroSystem.Instance.HeroView.AddStatusEffect(s.type, s.stacks);

        if (GameFlowSystem.Instance != null) GameFlowSystem.Instance.BeginMatch();

        // Bắt đầu trận: rút bài đầu trận chạy TRƯỚC, sau đó mới tới perk "đầu trận" / "đầu lượt" (POST BattleStartGA)
        BattleStartGA battleStartGA = new();
        battleStartGA.PerformReactions.Add(new DrawCardsGA(HeroSystem.Instance.HandSize));
        ActionSystem.Instance.Perform(battleStartGA);
    }

    private List<EnemySpawnConfig> ResolveEnemies(LevelData level)
    {
        if (level != null && level.Enemies.Count > 0) return level.Enemies;

        List<EnemySpawnConfig> fallback = new();
        foreach (EnemyData e in enemyDatas)
            if (e != null) fallback.Add(new EnemySpawnConfig(e));
        return fallback;
    }

    private static void AddHeroPerks(List<PerkData> perks, HashSet<PerkData> added)
    {
        if (perks == null) return;
        foreach (PerkData p in perks)
            if (p != null && added.Add(p)) PerkSystem.Instance.AddPerk(new Perk(p));
    }
}
