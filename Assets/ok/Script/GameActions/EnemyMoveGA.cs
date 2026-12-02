public class EnemyMoveGA : GameAction, IHaveCaster
{
    public EnemyView Enemy { get; }
    public CombatantView Caster => Enemy;
    public EnemyMoveGA(EnemyView enemy) { Enemy = enemy; }
}

// Một lớp bọc mỏng để kiểm tra sống/chết TRƯỚC khi tạo AttackHeroGA (PRE perk cũng không được kích hoạt cho nhát đã hủy).
public class EnemyMovePartGA : GameAction, IHaveCaster
{
    public EnemyView Enemy { get; }
    public CombatantView Caster => Enemy;
    public EnemyMoveData Move { get; }
    public MoveStep Step { get; }
    public bool IsHit { get; }
    public EnemyMovePartGA(EnemyView enemy, EnemyMoveData move, bool isHit, MoveStep step = null)
    { Enemy = enemy; Move = move; IsHit = isHit; Step = step; }
}
