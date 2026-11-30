using System;
using System.Collections.Generic;
using UnityEngine;

// Kích hoạt khi Hero CHƠI một lá bài. Dùng bộ lọc để chọn loại lá:
//   không lọc = mọi lá, Type = Attack = "khi chơi bài tấn công", hoặc lọc theo nhãn / lá cụ thể.
// Chỉ dành cho perk của Hero (Enemy không chơi bài).
public class OnOwnerPlayCardCondition : PerkCondition
{
    [Tooltip("Chỉ tính các lá khớp bộ lọc (để trống = mọi lá)")]
    [SerializeField] private CardFilter filter = new CardFilter();

    public OnOwnerPlayCardCondition()
    {
        reactionTiming = ReactionTiming.POST;
    }

    public OnOwnerPlayCardCondition(CardType type, ReactionTiming timing = ReactionTiming.POST)
    {
        filter = new CardFilter(type, new List<CardTag>(), new List<CardTag>(), new List<CardTag>());
        reactionTiming = timing;
    }

    public override bool SubConditionIsMet(GameAction gameAction)
    {
        return gameAction is PlayCardGA play && (filter == null || filter.Matches(play.Card));
    }

    public override bool OwnerMatches(GameAction gameAction, CombatantView owner) => PerkTriggerUtil.IsHero(owner);

    public override void SubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.SubscribeReaction<PlayCardGA>(reaction, reactionTiming);
    }

    public override void UnsubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.UnsubscribeReaction<PlayCardGA>(reaction, reactionTiming);
    }
}
