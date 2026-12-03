using System.Collections.Generic;
using UnityEngine;

public class DealDamageEffect : Effect
{
    [SerializeField] private int damageAmount;
    [Tooltip("Loại sát thương: Physical/Magical nhận Strength-Weak-Vulnerable; True bỏ qua giáp và mọi hệ số")]
    [SerializeField] private DamageType damageType = DamageType.Physical;
    public override GameAction GetGameAction(List<CombatantView> targets, CombatantView caster)
    {
        return GetGameAction(targets, caster, EffectContext.Empty);
    }
    public override GameAction GetGameAction(List<CombatantView> targets, CombatantView caster, EffectContext context)
    {
        // (Base + Strength) x hệ số nhân: Strength là Flat nên được cộng trước khi nhân
        EffectContext full = context.With(StatSources.FromCaster(caster));
        int amount = full.Calc(StatKey.Damage, damageAmount);
        // Địch dùng chiêu gây sát thương: nguồn là EnemyAttack (để Perk lọc theo nguồn hiểu đúng), không phải Card
        DamageSource source = caster is EnemyView ? DamageSource.EnemyAttack : DamageSource.Card;
        return new DealDamageGA(amount, targets, caster, DamageContext.FromSourceAndType(source, damageType)) { IncludesStrength = true };
    }

    public override bool TryGetStat(out StatKey key, out int baseValue)
    {
        key = StatKey.Damage;
        baseValue = damageAmount;
        return true;
    }
}
