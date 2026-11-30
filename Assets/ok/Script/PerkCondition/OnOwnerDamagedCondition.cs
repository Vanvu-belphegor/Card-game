using System;
using System.Collections.Generic;
using UnityEngine;

// Kích hoạt khi Enemy sở hữu perk này BỊ gây sát thương.
// Có thể lọc theo nguồn/loại sát thương, và (khi chạy ở POST) chỉ tính khi thực sự mất máu.
public class OnOwnerDamagedCondition : PerkCondition
{
    [Tooltip("Chỉ tính các nguồn này (để trống = mọi nguồn)")]
    [SerializeField] private List<DamageSource> allowedSources = new();

    [Tooltip("Chỉ tính các loại sát thương này (để trống = mọi loại)")]
    [SerializeField] private List<DamageType> allowedTypes = new();

    [Tooltip("Chỉ kích hoạt khi chủ perk thực sự MẤT MÁU (không tính đòn bị giáp chặn hết). Cần timing POST.")]
    [SerializeField] private bool onlyWhenHealthLost = false;

    public override bool SubConditionIsMet(GameAction gameAction)
    {
        if (!(gameAction is DealDamageGA damage)) return false;

        DamageContext ctx = damage.Context ?? DamageContext.Default;
        if (allowedSources != null && allowedSources.Count > 0 && !allowedSources.Contains(ctx.Source)) return false;
        if (allowedTypes != null && allowedTypes.Count > 0 && !allowedTypes.Contains(ctx.Type)) return false;
        return true;
    }

    public override bool OwnerMatches(GameAction gameAction, CombatantView owner)
    {
        if (!(gameAction is DealDamageGA damage) || owner == null || damage.Targets == null) return false;
        if (!damage.Targets.Contains(owner)) return false;

        if (onlyWhenHealthLost)
        {
            // Kết quả thực tế chỉ có sau khi DamageSystem chạy (POST)
            DamageResult result = damage.GetResultFor(owner);
            return result != null && result.HealthLost > 0;
        }
        return true;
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
