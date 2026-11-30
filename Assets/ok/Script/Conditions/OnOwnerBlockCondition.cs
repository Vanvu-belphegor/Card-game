using System;
using UnityEngine;

// Kích hoạt khi CHỦ perk bị đánh trong lúc ĐANG CÓ GIÁP (giáp đỡ đòn).
// Luôn chạy TRƯỚC khi sát thương được tính (lúc đó mới biết còn giáp hay không).
// Bật "chỉ khi chặn hết" để chỉ tính những đòn bị giáp hấp thụ hoàn toàn.
[FixedTiming("Luôn chạy TRƯỚC khi nhận sát thương (để còn thấy được giáp)")]
public class OnOwnerBlockCondition : PerkCondition
{
    [Tooltip("Bật: chỉ khi giáp chặn HẾT đòn (không mất máu). Tắt: chỉ cần có giáp đỡ một phần cũng tính")]
    [SerializeField] private bool onlyWhenFullyBlocked = false;

    public OnOwnerBlockCondition() { }

    public OnOwnerBlockCondition(bool fullyBlocked)
    {
        onlyWhenFullyBlocked = fullyBlocked;
    }

    public override bool SubConditionIsMet(GameAction gameAction)
    {
        return gameAction is DealDamageGA damage && damage.Amount > 0;
    }

    public override bool OwnerMatches(GameAction gameAction, CombatantView owner)
    {
        if (!(gameAction is DealDamageGA damage) || owner == null || owner.IsDead) return false;
        if (damage.Targets == null || !damage.Targets.Contains(owner)) return false;

        int armor = owner.GetStatusEffectStacks(StatusEffectType.ARMOR);
        if (armor <= 0) return false;
        if (!onlyWhenFullyBlocked) return true;

        int finalDamage = DamageSystem.CalculateDamage(damage.Amount, damage.Caster, owner, !damage.IncludesStrength);
        return finalDamage > 0 && armor >= finalDamage;
    }

    public override void SubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.SubscribeReaction<DealDamageGA>(reaction, ReactionTiming.PRE);
    }

    public override void UnsubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.UnsubscribeReaction<DealDamageGA>(reaction, ReactionTiming.PRE);
    }
}
