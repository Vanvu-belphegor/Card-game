using System;
using UnityEngine;

// Kích hoạt khi CHỦ perk (Hero hoặc Enemy) GÂY sát thương cho ai đó.
// Cẩn thận: nếu hiệu ứng của perk cũng là "Gây sát thương" thì nó tự kích hoạt lại chính nó (vòng lặp vô hạn).
public class OnOwnerDealDamageCondition : PerkCondition
{
    [Tooltip("Chỉ kích hoạt khi sát thương gốc từ mức này trở lên (0 = mọi đòn)")]
    [SerializeField] private int minDamage = 0;

    public OnOwnerDealDamageCondition()
    {
        reactionTiming = ReactionTiming.POST;
    }

    public override bool SubConditionIsMet(GameAction gameAction)
    {
        return gameAction is DealDamageGA damage && damage.Amount >= minDamage;
    }

    public override bool OwnerMatches(GameAction gameAction, CombatantView owner)
    {
        return gameAction is DealDamageGA damage && owner != null && damage.Caster == owner;
    }

    public override void SubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.SubscribeReaction<DealDamageGA>(reaction, reactionTiming);
    }

    public override void UnsubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.UnsubscribeReaction<DealDamageGA>(reaction, reactionTiming);
    }
}
