using System;

// Kích hoạt một lần khi trận đấu bắt đầu (sau khi Hero, Enemy, Deck và bài đầu trận đã sẵn sàng).
// Chỉ perk có mặt từ đầu trận (perk của Hero/Enemy trong dữ liệu) mới nhận được sự kiện này.
[FixedTiming("Chạy ngay SAU khi trận đấu bắt đầu")]
public class OnBattleStartCondition : PerkCondition
{
    public override bool SubConditionIsMet(GameAction gameAction) => gameAction is BattleStartGA;

    public override void SubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.SubscribeReaction<BattleStartGA>(reaction, ReactionTiming.POST);
    }

    public override void UnsubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.UnsubscribeReaction<BattleStartGA>(reaction, ReactionTiming.POST);
    }
}
