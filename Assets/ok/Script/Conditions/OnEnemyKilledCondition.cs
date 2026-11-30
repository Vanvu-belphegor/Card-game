using System;

// Kích hoạt khi Hero HẠ một kẻ địch (KillEnemyGA). Dành cho perk của Hero.
public class OnEnemyKilledCondition : PerkCondition
{
    public OnEnemyKilledCondition()
    {
        reactionTiming = ReactionTiming.POST;
    }

    public override bool SubConditionIsMet(GameAction gameAction) => gameAction is KillEnemyGA;

    public override bool OwnerMatches(GameAction gameAction, CombatantView owner) => PerkTriggerUtil.IsHero(owner);

    public override void SubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.SubscribeReaction<KillEnemyGA>(reaction, reactionTiming);
    }

    public override void UnsubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.UnsubscribeReaction<KillEnemyGA>(reaction, reactionTiming);
    }
}
