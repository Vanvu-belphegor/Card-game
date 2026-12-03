public class AttackHeroGA : GameAction, IHaveCaster
{
    public EnemyView Attacker { get; private set; }
    public CombatantView Caster { get; private set; }
    public float DamageMultiplier { get; private set; }
    public string AnimationName { get; private set; }
    public int LifestealPercent { get; private set; }
    public AttackHeroGA(EnemyView attacker, float damageMultiplier = 1f, string animationName = null, int lifestealPercent = 0)
    {
        LifestealPercent = lifestealPercent;
        Attacker = attacker;
        Caster = Attacker;
        DamageMultiplier = damageMultiplier;
        AnimationName = animationName;
    }
}
