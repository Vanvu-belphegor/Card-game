using System;
using System.Collections.Generic;
using UnityEngine;

// Kích hoạt khi CHỦ perk (Hero hoặc Enemy) GÂY sát thương cho ai đó.
// Chống vòng lặp: mặc định BỎ QUA sát thương do chính Perk gây ra (Source = Perk),
// nên Perk "gây sát thương khi gây sát thương" không còn tự kích hoạt lại chính nó.
public class OnOwnerDealDamageCondition : PerkCondition
{
    [Tooltip("Chỉ kích hoạt khi sát thương gốc từ mức này trở lên (0 = mọi đòn)")]
    [SerializeField] private int minDamage = 0;

    [Tooltip("Chỉ tính các nguồn này (để trống = mọi nguồn)")]
    [SerializeField] private List<DamageSource> allowedSources = new();

    [Tooltip("Chỉ tính các loại sát thương này (để trống = mọi loại)")]
    [SerializeField] private List<DamageType> allowedTypes = new();

    [Tooltip("Bỏ qua sát thương do Perk gây ra, tránh Perk tự kích hoạt vòng lặp. Nên để bật.")]
    [SerializeField] private bool ignorePerkDamage = true;

    public OnOwnerDealDamageCondition()
    {
        reactionTiming = ReactionTiming.POST;
    }

    public override bool SubConditionIsMet(GameAction gameAction)
    {
        if (!(gameAction is DealDamageGA damage) || damage.Amount < minDamage) return false;

        DamageContext ctx = damage.Context ?? DamageContext.Default;
        if (ignorePerkDamage && ctx.Source == DamageSource.Perk) return false;
        if (allowedSources != null && allowedSources.Count > 0 && !allowedSources.Contains(ctx.Source)) return false;
        if (allowedTypes != null && allowedTypes.Count > 0 && !allowedTypes.Contains(ctx.Type)) return false;
        return true;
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
