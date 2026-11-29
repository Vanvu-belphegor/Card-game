using System.Collections.Generic;
using UnityEngine;

public class AllEnemiesTM : TargetMode
{
    public override List<CombatantView> GetTargets()
    {
        // Chỉ địch còn sống (địch chết chưa dọn thì bỏ qua)
        return new List<CombatantView>(EnemySystem.Instance.AliveEnemies);
    }
}