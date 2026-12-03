using System.Collections.Generic;
using UnityEngine;

// Địch triệu hồi thêm địch. Chỉ dành cho chiêu địch. Hết ô trống thì triệu hồi được ít hơn, hoặc không có gì.
public class SummonEffect : Effect
{
    public override EffectUsers Users => EffectUsers.Enemy;

    [Tooltip("Địch được triệu hồi. Có thể ghi đè máu, sát thương, giáp, perk riêng như khi cấu hình trong màn chơi")]
    [SerializeField] private EnemySpawnConfig spawn = new EnemySpawnConfig();

    [Tooltip("Số địch triệu hồi mỗi lần dùng chiêu")]
    [SerializeField, Min(1)] private int count = 1;

    public EnemySpawnConfig Spawn => spawn;
    public int Count => Mathf.Max(1, count);

    // Mục tiêu bị bỏ qua: triệu hồi không nhắm vào ai
    public override GameAction GetGameAction(List<CombatantView> targets, CombatantView caster)
    {
        return new SummonGA(spawn, Count, caster);
    }
}
