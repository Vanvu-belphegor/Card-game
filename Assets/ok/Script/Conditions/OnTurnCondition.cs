using System;
using UnityEngine;

public enum PerkTurnPhase
{
    EndOfPlayerTurn = 0,     // cuối lượt người chơi (ngay trước lượt địch, lúc Hero bỏ bài)
    StartOfPlayerTurn = 1    // đầu lượt người chơi (sau lượt địch, lúc Hero rút bài)
}

// Kích hoạt theo lượt. Dùng EnemyTurnGA làm mốc: TRƯỚC nó = cuối lượt người chơi, SAU nó = đầu lượt người chơi.
// Lưu ý: lượt đầu tiên của trận không có "đầu lượt" (chưa có lượt địch nào trước đó).
[FixedTiming("Thời điểm do ô \"Thời điểm trong lượt\" quyết định")]
public class OnTurnCondition : PerkCondition
{
    [SerializeField] private PerkTurnPhase phase = PerkTurnPhase.StartOfPlayerTurn;

    public OnTurnCondition() { }

    public OnTurnCondition(PerkTurnPhase turnPhase)
    {
        phase = turnPhase;
    }

    private ReactionTiming Timing => phase == PerkTurnPhase.EndOfPlayerTurn ? ReactionTiming.PRE : ReactionTiming.POST;

    public override bool SubConditionIsMet(GameAction gameAction) => gameAction is EnemyTurnGA;

    public override void SubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.SubscribeReaction<EnemyTurnGA>(reaction, Timing);
    }

    public override void UnsubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.UnsubscribeReaction<EnemyTurnGA>(reaction, Timing);
    }
}
