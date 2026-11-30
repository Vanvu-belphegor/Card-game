using System;
using UnityEngine;

// Kích hoạt khi CHỦ perk NHẬN một trạng thái (Giáp, Sức mạnh, Cháy...).
// Cẩn thận: hiệu ứng "Thêm trạng thái" cùng loại lên chính chủ sẽ tự kích hoạt lại (vòng lặp vô hạn).
public class OnOwnerGainStatusCondition : PerkCondition
{
    [SerializeField] private StatusEffectType status = StatusEffectType.ARMOR;

    public OnOwnerGainStatusCondition()
    {
        reactionTiming = ReactionTiming.POST;
    }

    public OnOwnerGainStatusCondition(StatusEffectType type)
    {
        status = type;
        reactionTiming = ReactionTiming.POST;
    }

    public override bool SubConditionIsMet(GameAction gameAction)
    {
        return gameAction is AddStatusEffectGA add && add.StatusEffectType == status && add.StackCount > 0;
    }

    public override bool OwnerMatches(GameAction gameAction, CombatantView owner)
    {
        return gameAction is AddStatusEffectGA add && owner != null && add.Targets != null && add.Targets.Contains(owner);
    }

    public override void SubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.SubscribeReaction<AddStatusEffectGA>(reaction, reactionTiming);
    }

    public override void UnsubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.UnsubscribeReaction<AddStatusEffectGA>(reaction, reactionTiming);
    }
}
