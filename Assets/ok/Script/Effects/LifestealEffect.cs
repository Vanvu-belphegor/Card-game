using System.Collections.Generic;
using UnityEngine;

// Gây sát thương VÀ hồi máu cho người gây theo % máu thực sự làm mục tiêu mất.
// Kế thừa DealDamageEffect nên có đủ Lượng sát thương, Loại sát thương, Strength/Weak/Vulnerable như đòn thường.
public class LifestealEffect : DealDamageEffect
{
    [Tooltip("Hồi lại bao nhiêu % lượng máu thực sự làm mục tiêu mất (giáp chặn thì không hút). 100 = hút toàn bộ")]
    [SerializeField, Min(0)] private int lifestealPercent = 50;

    public int LifestealPercent => lifestealPercent;

    public override GameAction GetGameAction(List<CombatantView> targets, CombatantView caster, EffectContext context)
    {
        GameAction action = base.GetGameAction(targets, caster, context);
        if (action is DealDamageGA damage) damage.LifestealPercent = lifestealPercent;
        return action;
    }

    // Dùng chung luật nhãn với DealDamageEffect (lá hút máu vẫn là lá "Damage")
    public override string TagKey => "DealDamageEffect";
}
