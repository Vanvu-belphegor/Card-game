using System.Collections.Generic;
using UnityEngine;

public class MatchSetupSystem : MonoBehaviour
{
    [SerializeField] private HeroData heroData;
    [Tooltip("Cũ: nên dùng danh sách Perks trong HeroData")]
    [SerializeField] private PerkData perkData;
    [SerializeField] private List<EnemyData> enemyDatas;

    /// <summary>
    /// Setup các giá trị ban đầu cho các hệ thống khi bắt đầu trận đấu,
    /// bao gồm thiết lập Hero, Enemy, Card và Perk. Sau đó thực hiện hành
    /// động rút 5 lá bài từ bộ bài của Hero.
    /// </summary>
    private void Start()
    {
        HeroSystem.Instance.Setup(heroData);
        EnemySystem.Instance.Setup(enemyDatas);
        // Bộ bài người chơi đã xây ở scene DeckBuilder (nếu có), không thì dùng bộ bài mặc định của Hero
        CardSystem.Instance.Setup(DeckStorage.ResolveDeck(heroData.Deck));
        // Perk đầu trận của Hero: danh sách trong HeroData. Ô perkData cũ vẫn dùng được (không thêm trùng).
        if (heroData.Perks != null)
            foreach (PerkData p in heroData.Perks)
                if (p != null) PerkSystem.Instance.AddPerk(new Perk(p));
        if (perkData != null && (heroData.Perks == null || !heroData.Perks.Contains(perkData)))
            PerkSystem.Instance.AddPerk(new Perk(perkData));
        if (GameFlowSystem.Instance != null) GameFlowSystem.Instance.BeginMatch();

        // Bắt đầu trận: rút bài đầu trận chạy TRƯỚC, sau đó mới tới perk "đầu trận" / "đầu lượt" (POST BattleStartGA)
        BattleStartGA battleStartGA = new();
        battleStartGA.PerformReactions.Add(new DrawCardsGA(5));
        ActionSystem.Instance.Perform(battleStartGA);

    }



}