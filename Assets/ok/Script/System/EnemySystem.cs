using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemySystem : Singleton<EnemySystem>
{
    [SerializeField] private EnemyBoardView enemyBoardView;
    // Tất cả địch còn trên bàn (kể cả địch đã chết nhưng chưa được dọn cuối lượt)
    public List<EnemyView> Enemies => enemyBoardView.EnemyViews;

    // Chỉ địch còn sống: dùng cho chọn mục tiêu, lượt địch và điều kiện thắng
    public List<EnemyView> AliveEnemies
    {
        get
        {
            List<EnemyView> alive = new();
            foreach (EnemyView enemy in enemyBoardView.EnemyViews)
                if (enemy != null && !enemy.IsDead) alive.Add(enemy);
            return alive;
        }
    }

    // Địch đã chết nhưng chưa được dọn khỏi bàn (GameFlowSystem dọn nốt ở giai đoạn Finishing trước khi hiện Victory)
    public List<EnemyView> DeadEnemies
    {
        get
        {
            List<EnemyView> dead = new();
            foreach (EnemyView enemy in enemyBoardView.EnemyViews)
                if (enemy != null && enemy.IsDead) dead.Add(enemy);
            return dead;
        }
    }

    void OnEnable()
    {
        ActionSystem.AttachPerformer<EnemyTurnGA>(EnemyTurnPerformer);
        ActionSystem.AttachPerformer<EnemyActionGA>(EnemyActionPerformer);
        ActionSystem.AttachPerformer<AttackHeroGA>(AttackHeroPerformer);
        ActionSystem.AttachPerformer<KillEnemyGA>(KillEnemyPerformer);
        // Địch chết chỉ bị đánh dấu IsDead, tới cuối lượt mới dọn khỏi bàn:
        //  - PRE  EnemyTurnGA  = cuối lượt người chơi (dọn địch chết do bài)
        //  - POST EnemyTurnGA  = cuối lượt địch (dọn địch chết do Burn/Poison...)
        ActionSystem.SubscribeReaction<EnemyTurnGA>(SweepDeadEnemies, ReactionTiming.PRE);
        ActionSystem.SubscribeReaction<EnemyTurnGA>(SweepDeadEnemies, ReactionTiming.POST);
    }
    void OnDisable()
    {
        ActionSystem.DetachPerformer<EnemyTurnGA>();
        ActionSystem.DetachPerformer<EnemyActionGA>();
        ActionSystem.DetachPerformer<AttackHeroGA>();
        ActionSystem.DetachPerformer<KillEnemyGA>();
        ActionSystem.UnsubscribeReaction<EnemyTurnGA>(SweepDeadEnemies, ReactionTiming.PRE);
        ActionSystem.UnsubscribeReaction<EnemyTurnGA>(SweepDeadEnemies, ReactionTiming.POST);
    }
    public void Setup(List<EnemyData> enemyDatas)
    {
        foreach (var enemyData in enemyDatas)
        {
            enemyBoardView.AddEnemy(enemyData);
        }
    }

    // Dựng địch theo cấu hình của màn (LevelData.Enemies)
    public void Setup(List<EnemySpawnConfig> spawnConfigs)
    {
        foreach (var config in spawnConfigs)
        {
            enemyBoardView.AddEnemy(config);
        }
    }

    // Dọn các địch đã chết (IsDead) khỏi bàn. Gọi ở cuối lượt, không dọn ngay giữa chuỗi hành động
    // để tránh đích bị xóa giữa chừng (vd: đang đánh nhiều lần, thêm status, perk...).
    private void SweepDeadEnemies(EnemyTurnGA enemyTurnGA)
    {
        foreach (EnemyView enemy in new List<EnemyView>(enemyBoardView.EnemyViews))
            if (enemy != null && enemy.IsDead)
                ActionSystem.Instance.AddReaction(new KillEnemyGA(enemy));
    }

    // Performers
    private IEnumerator EnemyTurnPerformer(EnemyTurnGA enemyTurnGA)
    {
        foreach (var enemy in AliveEnemies)
        {
            ActionSystem.Instance.AddReaction(new EnemyActionGA(enemy));
        }

        // Poison của Hero tick sau khi các địch đã hành động
        CombatantView hero = HeroSystem.Instance.HeroView;
        int heroPoison = hero.GetStatusEffectStacks(StatusEffectType.POISON);
        if (heroPoison > 0)
            ActionSystem.Instance.AddReaction(new ApplyPoisonGA(heroPoison, hero));

        // Cuối vòng: giảm Weak/Vulnerable của tất cả
        foreach (var enemy in AliveEnemies)
            ActionSystem.Instance.AddReaction(new DecayStatusEffectsGA(enemy));
        ActionSystem.Instance.AddReaction(new DecayStatusEffectsGA(hero));

        yield return null;
    }

    // Hành động của 1 địch: Burn -> Poison -> Tấn công (là con của EnemyActionGA)
    private IEnumerator EnemyActionPerformer(EnemyActionGA enemyActionGA)
    {
        EnemyView enemy = enemyActionGA.Enemy;
        if (enemy == null || enemy.IsDead) yield break;
        // Hero đã chết giữa lượt địch: các địch còn lại không hành động nữa
        if (HeroSystem.Instance.HeroView.IsDead) yield break;

        int burnStacks = enemy.GetStatusEffectStacks(StatusEffectType.BURN);
        if (burnStacks > 0)
            ActionSystem.Instance.AddReaction(new ApplyBurnGA(burnStacks, enemy));

        int poisonStacks = enemy.GetStatusEffectStacks(StatusEffectType.POISON);
        if (poisonStacks > 0)
            ActionSystem.Instance.AddReaction(new ApplyPoisonGA(poisonStacks, enemy));

        ActionSystem.Instance.AddReaction(new AttackHeroGA(enemy));
        yield return new WaitForSeconds(1f);
    }

    private IEnumerator AttackHeroPerformer(AttackHeroGA attackHeroGA)
    {
        EnemyView attacker = attackHeroGA.Attacker;
        // Địch đã chết vì Burn/Poison thì không được đánh nữa
        if (attacker == null || attacker.IsDead || attacker.CurrentHealth <= 0 || HeroSystem.Instance.HeroView.IsDead) yield break;

        Tween tween = attacker.transform.DOMoveX(attacker.transform.position.x - 1f, 0.15f);
        yield return tween.WaitForCompletion();
        attacker.transform.DOMoveX(attacker.transform.position.x + 1f, 0.25f);
        DealDamageGA dealDamageGA = new(attacker.AttackPower, new() { HeroSystem.Instance.HeroView }, attackHeroGA.Caster, DamageContext.EnemyAttack);
        ActionSystem.Instance.AddReaction(dealDamageGA);
    }
    private IEnumerator KillEnemyPerformer(KillEnemyGA killEnemyGA)
    {
        // Tránh kill 2 lần cùng một địch (vd: Poison và Burn cùng giết)
        if (killEnemyGA.EnemyView == null || !enemyBoardView.EnemyViews.Contains(killEnemyGA.EnemyView)) yield break;
        PerkSystem.Instance.RemovePerksOf(killEnemyGA.EnemyView); // gỡ perk của địch đã chết
        yield return enemyBoardView.RemoveEnemy(killEnemyGA.EnemyView);
    }
}
