using System.Collections.Generic;
using UnityEngine;

// Hồi máu cho mục tiêu. Dùng được cho cả lá bài (Hero) lẫn chiêu địch (hồi cho bản thân / cả đội).
public class HealEffect : Effect
{
    [SerializeField] private int healAmount = 5;
    [Tooltip("Bật: Lượng hồi là % máu tối đa của từng mục tiêu (vd 20 = hồi 20% máu tối đa)")]
    [SerializeField] private bool percentOfMaxHealth = false;

    public override GameAction GetGameAction(List<CombatantView> targets, CombatantView caster)
    {
        return GetGameAction(targets, caster, EffectContext.Empty);
    }
    public override GameAction GetGameAction(List<CombatantView> targets, CombatantView caster, EffectContext context)
    {
        // Dạng % không đi qua modifier chỉ số (đã tính theo máu tối đa lúc hồi)
        int amount = percentOfMaxHealth ? healAmount : context.Calc(StatKey.Heal, healAmount);
        return new HealGA(amount, targets, caster, percentOfMaxHealth);
    }

    public override bool TryGetStat(out StatKey key, out int baseValue)
    {
        key = StatKey.Heal;
        baseValue = healAmount;
        return !percentOfMaxHealth;
    }

    public bool PercentOfMaxHealth => percentOfMaxHealth;
    public int HealAmount => healAmount;
}
