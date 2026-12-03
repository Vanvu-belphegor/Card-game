using System.Collections.Generic;
using UnityEngine;

public class DrawCardsEffect : Effect
{
    // Thao tác trên bộ bài/tay của người chơi: địch không dùng được
    public override EffectUsers Users => EffectUsers.Hero;

    [SerializeField] private int drawAmount;
    public override GameAction GetGameAction(List<CombatantView> targets, CombatantView caster)
    {
        return GetGameAction(targets, caster, EffectContext.Empty);
    }
    public override GameAction GetGameAction(List<CombatantView> targets, CombatantView caster, EffectContext context)
    {
        return new DrawCardsGA(context.Calc(StatKey.DrawCount, drawAmount));
    }

    public override bool TryGetStat(out StatKey key, out int baseValue)
    {
        key = StatKey.DrawCount;
        baseValue = drawAmount;
        return true;
    }
}
