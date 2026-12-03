using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemySystem : Singleton<EnemySystem>
{
    [SerializeField] private EnemyBoardView enemyBoardView;
    [SerializeField, InspectorName("Ghi log kế hoạch chiêu")] private bool logMoves;
    private bool refreshPending;
    public List<EnemyView> Enemies => enemyBoardView.EnemyViews;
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
        ActionSystem.AttachPerformer<EnemyMoveGA>(EnemyMovePerformer);
        ActionSystem.AttachPerformer<EnemyMovePartGA>(EnemyMovePartPerformer);
        ActionSystem.AttachPerformer<SummonGA>(SummonPerformer);
        ActionSystem.SubscribeReaction<BattleStartGA>(PlanOpening, ReactionTiming.POST);
        ActionSystem.SubscribeReaction<EnemyTurnGA>(PlanNextTurn, ReactionTiming.POST);
        ActionSystem.RootPerformFinished += RefreshIntents;
        ActionSystem.AttachPerformer<KillEnemyGA>(KillEnemyPerformer);
        ActionSystem.SubscribeReaction<EnemyTurnGA>(SweepDeadEnemies, ReactionTiming.PRE);
        ActionSystem.SubscribeReaction<EnemyTurnGA>(SweepDeadEnemies, ReactionTiming.POST);
    }
    void OnDisable()
    {
        ActionSystem.DetachPerformer<EnemyTurnGA>();
        ActionSystem.DetachPerformer<EnemyActionGA>();
        ActionSystem.DetachPerformer<AttackHeroGA>();
        ActionSystem.DetachPerformer<EnemyMoveGA>();
        ActionSystem.DetachPerformer<EnemyMovePartGA>();
        ActionSystem.DetachPerformer<SummonGA>();
        ActionSystem.UnsubscribeReaction<BattleStartGA>(PlanOpening, ReactionTiming.POST);
        ActionSystem.UnsubscribeReaction<EnemyTurnGA>(PlanNextTurn, ReactionTiming.POST);
        ActionSystem.RootPerformFinished -= RefreshIntents;
        refreshPending = false;
        ActionSystem.DetachPerformer<KillEnemyGA>();
        ActionSystem.UnsubscribeReaction<EnemyTurnGA>(SweepDeadEnemies, ReactionTiming.PRE);
        ActionSystem.UnsubscribeReaction<EnemyTurnGA>(SweepDeadEnemies, ReactionTiming.POST);
    }
    public void Setup(List<EnemyData> enemyDatas)
    {
        foreach (var enemyData in enemyDatas) enemyBoardView.AddEnemy(enemyData);
    }
    public void Setup(List<EnemySpawnConfig> spawnConfigs)
    {
        foreach (var config in spawnConfigs) enemyBoardView.AddEnemy(config);
    }
    private void SweepDeadEnemies(EnemyTurnGA enemyTurnGA)
    {
        foreach (EnemyView enemy in new List<EnemyView>(enemyBoardView.EnemyViews))
            if (enemy != null && enemy.IsDead) ActionSystem.Instance.AddReaction(new KillEnemyGA(enemy));
    }
    private IEnumerator EnemyTurnPerformer(EnemyTurnGA enemyTurnGA)
    {
        foreach (var enemy in AliveEnemies) ActionSystem.Instance.AddReaction(new EnemyActionGA(enemy));
        CombatantView hero = HeroSystem.Instance.HeroView;
        int heroPoison = hero.GetStatusEffectStacks(StatusEffectType.POISON);
        if (heroPoison > 0) ActionSystem.Instance.AddReaction(new ApplyPoisonGA(heroPoison, hero));
        foreach (var enemy in AliveEnemies) ActionSystem.Instance.AddReaction(new DecayStatusEffectsGA(enemy));
        ActionSystem.Instance.AddReaction(new DecayStatusEffectsGA(hero));
        yield return null;
    }
    private IEnumerator EnemyActionPerformer(EnemyActionGA enemyActionGA)
    {
        EnemyView enemy = enemyActionGA.Enemy;
        if (!CanAct(enemy)) yield break;
        int burnStacks = enemy.GetStatusEffectStacks(StatusEffectType.BURN);
        if (burnStacks > 0) ActionSystem.Instance.AddReaction(new ApplyBurnGA(burnStacks, enemy));
        int poisonStacks = enemy.GetStatusEffectStacks(StatusEffectType.POISON);
        if (poisonStacks > 0) ActionSystem.Instance.AddReaction(new ApplyPoisonGA(poisonStacks, enemy));
        // Choáng: vẫn chịu Cháy/Độc ở trên nhưng mất trọn hành động. Giữ lại chiêu dự kiến để lượt sau dùng.
        if (enemy.IsStunned)
        {
            if (logMoves) Debug.Log($"[Chiêu địch] {enemy.name}: bị choáng, bỏ lượt", enemy);
            enemy.Brain?.Postpone();
        }
        else ActionSystem.Instance.AddReaction(new EnemyMoveGA(enemy));
        yield return new WaitForSeconds(1f);
    }
    private static bool CanAct(EnemyView enemy)
    {
        var hero = HeroSystem.Instance != null ? HeroSystem.Instance.HeroView : null;
        return enemy != null && !enemy.IsDead && enemy.CurrentHealth > 0 && hero != null && !hero.IsDead;
    }
    private void PlanOpening(BattleStartGA ga) { PlanAll(); }
    private void PlanNextTurn(EnemyTurnGA ga) { PlanAll(); }
    private void PlanAll()
    {
        foreach (var enemy in AliveEnemies)
        {
            if (!CanAct(enemy) || enemy.Brain == null) continue;
            enemy.Brain.PlanNext();
            if (logMoves) Debug.Log($"[Chiêu địch] {enemy.name}: dự kiến {enemy.Brain.CurrentMove.Label}", enemy);
        }
    }
    private void RefreshIntents()
    {
        foreach (var enemy in Enemies) if (enemy != null) enemy.RefreshIntent();
        refreshPending = true;
    }
    private void LateUpdate()
    {
        // Làm mới lần cuối sau mọi subscriber RootPerformFinished (vd Perk hết hạn).
        if (!refreshPending) return;
        refreshPending = false;
        foreach (var enemy in Enemies) if (enemy != null) enemy.RefreshIntent();
    }
    private IEnumerator EnemyMovePerformer(EnemyMoveGA ga)
    {
        EnemyView enemy = ga.Enemy;
        if (!CanAct(enemy)) yield break;
        EnemyMoveData move = enemy.Brain?.CurrentMove ?? enemy.Brain?.Fallback;
        if (move == null)
        {
            ActionSystem.Instance.AddReaction(new AttackHeroGA(enemy));
            yield break;
        }
        // Câm lặng: chiêu có đòn đánh bị hủy cả chiêu. Chiêu không đánh (phòng thủ, buff, triệu hồi...) vẫn dùng được.
        if (enemy.IsSilenced && move.HitCount > 0)
        {
            if (logMoves) Debug.Log($"[Chiêu địch] {enemy.name}: bị câm lặng, hủy {move.Label}", enemy);
            yield break;
        }
        if (logMoves) Debug.Log($"[Chiêu địch] {enemy.name}: thực hiện {move.Label}", enemy);
        // Chiêu không đánh chỉ phát hoạt ảnh một lần, trước khi chạy hiệu ứng.
        if (move.HitCount == 0 && enemy.Anim != null && enemy.Anim.UsesProfile)
            yield return enemy.Anim.PlayMove(move.ResolvedAnimation);
        if (!CanAct(enemy)) yield break;
        if (move.EffectsFirst) QueueSteps(enemy, move);
        for (int i = 0; i < move.HitCount; i++)
            ActionSystem.Instance.AddReaction(new EnemyMovePartGA(enemy, move, true));
        if (!move.EffectsFirst) QueueSteps(enemy, move);
    }
    private static void QueueSteps(EnemyView enemy, EnemyMoveData move)
    {
        if (move.Steps == null) return;
        foreach (var step in move.Steps)
            if (step != null && step.Effect != null)
                ActionSystem.Instance.AddReaction(new EnemyMovePartGA(enemy, move, false, step));
    }
    private IEnumerator EnemyMovePartPerformer(EnemyMovePartGA ga)
    {
        var enemy = ga.Enemy;
        if (!CanAct(enemy)) yield break;
        if (ga.IsHit)
        {
            // Chỉ tạo AttackHeroGA khi nhát này còn hợp lệ: PRE/POST perk cũ vẫn chạy đúng từng nhát.
            ActionSystem.Instance.AddReaction(new AttackHeroGA(enemy, ga.Move.Multiplier, ga.Move.ResolvedAnimation, ga.Move.LifestealPercent));
            yield break;
        }
        var step = ga.Step;
        if (step == null || step.Effect == null) yield break;
        // Cùng một đường chạy với lá bài: PerformEffectGA -> EffectSystem -> GameAction của Effect.
        // Khác nhau duy nhất là người tung (caster = địch này) và cách chọn mục tiêu (theo góc nhìn của địch).
        if ((step.Effect.Users & EffectUsers.Enemy) == 0)
        {
            Debug.LogWarning($"[Chiêu địch] Effect {step.Effect.GetType().Name} chỉ dành cho Hero, bỏ qua.", ga.Move);
            yield break;
        }
        List<CombatantView> targets = ResolveStepTargets(step.Target, enemy);
        if (targets.Count == 0) yield break;
        ActionSystem.Instance.AddReaction(new PerformEffectGA(step.Effect, targets, EffectContext.Empty, enemy));
    }
    // Mục tiêu theo góc nhìn của địch: "Hero" = người chơi, "Self" = chính nó, "AllAllies" = cả đội địch còn sống.
    private static List<CombatantView> ResolveStepTargets(MoveTarget target, EnemyView enemy)
    {
        List<CombatantView> targets = new();
        switch (target)
        {
            case MoveTarget.Hero:
                if (HeroSystem.Instance != null && HeroSystem.Instance.HeroView != null) targets.Add(HeroSystem.Instance.HeroView);
                break;
            case MoveTarget.Self:
                targets.Add(enemy);
                break;
            case MoveTarget.AllAllies:
                foreach (var ally in Instance.AliveEnemies) targets.Add(ally);
                break;
        }
        return targets;
    }
    private IEnumerator SummonPerformer(SummonGA ga)
    {
        if (ga.Config == null || ga.Config.Enemy == null) yield break;
        EnemyView summoner = ga.Caster as EnemyView;
        if (summoner != null && !CanAct(summoner)) yield break;
        for (int i = 0; i < ga.Count; i++)
        {
            if (!enemyBoardView.HasFreeSlot)
            {
                if (logMoves) Debug.Log("[Chiêu địch] Triệu hồi: hết ô trống", this);
                break;
            }
            EnemyView view = enemyBoardView.AddEnemy(ga.Config);
            if (view == null) break;
            ga.Summoned.Add(view);
            // Lượt địch: PlanNextTurn (POST) sẽ lên kế hoạch cho cả địch mới. Ngoài lượt địch thì tự lên kế hoạch ngay.
            if (TurnSystem.Phase == TurnPhase.Player && view.Brain != null) view.Brain.PlanNext();
            Vector3 scale = view.transform.localScale;
            view.transform.localScale = Vector3.zero;
            Tween tween = view.transform.DOScale(scale, 0.25f);
            yield return tween.WaitForCompletion();
        }
    }
    private IEnumerator AttackHeroPerformer(AttackHeroGA attackHeroGA)
    {
        EnemyView attacker = attackHeroGA.Attacker;
        if (!CanAct(attacker)) yield break;
        if (attacker.Anim != null && attacker.Anim.UsesProfile)
        {
            if (string.IsNullOrWhiteSpace(attackHeroGA.AnimationName)) yield return attacker.Anim.PlayAttack();
            else yield return attacker.Anim.PlayMove(attackHeroGA.AnimationName);
        }
        else
        {
            // Original lunge for enemies without a profile.
            Tween tween = attacker.transform.DOMoveX(attacker.transform.position.x - 1f, 0.15f);
            yield return tween.WaitForCompletion();
            if (attacker == null) yield break;
            attacker.transform.DOMoveX(attacker.transform.position.x + 1f, 0.25f);
        }
        if (!CanAct(attacker)) yield break;
        DealDamageGA dealDamageGA = new(EnemyMoveData.BaseDamage(attacker.AttackPower, attackHeroGA.DamageMultiplier), new() { HeroSystem.Instance.HeroView }, attackHeroGA.Caster, DamageContext.EnemyAttack);
        dealDamageGA.LifestealPercent = attackHeroGA.LifestealPercent;
        ActionSystem.Instance.AddReaction(dealDamageGA);
    }
    private IEnumerator KillEnemyPerformer(KillEnemyGA killEnemyGA)
    {
        EnemyView enemy = killEnemyGA.EnemyView;
        if (enemy == null || !enemyBoardView.EnemyViews.Contains(enemy)) yield break;
        if (enemy.Anim != null) yield return enemy.Anim.WaitForDeath();
        if (enemy == null || !enemyBoardView.EnemyViews.Contains(enemy)) yield break;
        PerkSystem.Instance.RemovePerksOf(enemy);
        yield return enemyBoardView.RemoveEnemy(enemy);
    }
}
