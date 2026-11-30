using System;

// Kích hoạt khi Hero RÚT bài (mỗi lần rút, gồm cả lần rút đầu lượt).
// Cẩn thận: hiệu ứng "Rút bài" sẽ tự kích hoạt lại chính nó (vòng lặp vô hạn).
public class OnOwnerDrawCardsCondition : PerkCondition
{
    public OnOwnerDrawCardsCondition()
    {
        reactionTiming = ReactionTiming.POST;
    }

    public override bool SubConditionIsMet(GameAction gameAction) => gameAction is DrawCardsGA draw && draw.Amount > 0;

    public override bool OwnerMatches(GameAction gameAction, CombatantView owner) => PerkTriggerUtil.IsHero(owner);

    public override void SubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.SubscribeReaction<DrawCardsGA>(reaction, reactionTiming);
    }

    public override void UnsubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.UnsubscribeReaction<DrawCardsGA>(reaction, reactionTiming);
    }
}
