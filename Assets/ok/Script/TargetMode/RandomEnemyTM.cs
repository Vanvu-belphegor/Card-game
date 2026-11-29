using System.Collections.Generic;
using UnityEngine;

public class RandomEnemyTM : TargetMode
{
    public override List<CombatantView> GetTargets()
    {
        // Chỉ chọn trong địch còn sống; không còn ai thì trả danh sách rỗng (không báo lỗi)
        List<EnemyView> alive = EnemySystem.Instance.AliveEnemies;
        if (alive.Count == 0) return new List<CombatantView>();
        return new() { alive[Random.Range(0, alive.Count)] };
    }
}
