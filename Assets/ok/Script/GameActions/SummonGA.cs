using System.Collections.Generic;

// Triệu hồi thêm địch vào bàn. Hết ô trống thì không triệu hồi thêm (không báo lỗi).
public class SummonGA : GameAction, IHaveCaster
{
    public EnemySpawnConfig Config { get; private set; }
    public int Count { get; private set; }
    public CombatantView Caster { get; private set; }

    // Những địch thực sự đã được triệu hồi (điền khi chạy xong)
    public List<EnemyView> Summoned { get; } = new();

    public SummonGA(EnemySpawnConfig config, int count, CombatantView caster)
    {
        Config = config;
        Count = count;
        Caster = caster;
    }
}
