using System.Collections.Generic;

// Hồi máu cho các mục tiêu. Không vượt quá máu tối đa, không hồi cho người đã chết.
public class HealGA : GameAction
{
    public int Amount { get; private set; }
    // true: Amount là % máu tối đa của TỪNG mục tiêu (vd 20 = hồi 20% máu tối đa)
    public bool PercentOfMax { get; private set; }
    public List<CombatantView> Targets { get; private set; }
    public CombatantView Caster { get; private set; }

    // Lượng máu thực sự đã hồi (DamageSystem điền khi chạy xong, dùng được ở POST reaction)
    public int TotalHealed { get; set; }

    public HealGA(int amount, List<CombatantView> targets, CombatantView caster = null, bool percentOfMax = false)
    {
        Amount = amount;
        Targets = targets == null ? new List<CombatantView>() : new List<CombatantView>(targets);
        Caster = caster;
        PercentOfMax = percentOfMax;
    }
}
