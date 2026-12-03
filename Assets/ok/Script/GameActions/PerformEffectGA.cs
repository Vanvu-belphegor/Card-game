using System.Collections.Generic;
using UnityEngine;

public class PerformEffectGA : GameAction
{
    public Effect Effect { get; set; }
    public List<CombatantView> Targets { get; set; }
    public EffectContext Context { get; private set; }

    // Ai tung ra hiệu ứng. null = Hero (lá bài, như trước đây). Địch dùng chiêu thì truyền chính EnemyView đó.
    public CombatantView Caster { get; private set; }

    public PerformEffectGA(Effect effect, List<CombatantView> targets, EffectContext context = null, CombatantView caster = null)
    {
        Effect = effect;
        Targets = targets == null ? null : new(targets);
        Context = context ?? EffectContext.Empty;
        Caster = caster;
    }
}
