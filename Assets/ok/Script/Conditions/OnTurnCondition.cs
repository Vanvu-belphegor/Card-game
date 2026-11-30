using System;
using System.Collections.Generic;
using UnityEngine;

public enum PerkTurnPhase
{
    EndOfPlayerTurn = 0,     // cuối lượt người chơi (ngay trước lượt địch, lúc Hero bỏ bài)
    StartOfPlayerTurn = 1    // đầu lượt người chơi (gồm cả lượt đầu tiên của trận, và sau mỗi lượt địch)
}

// Kích hoạt theo lượt. Dùng EnemyTurnGA làm mốc: TRƯỚC nó = cuối lượt người chơi, SAU nó = đầu lượt người chơi.
// "Đầu lượt người chơi" cũng kích hoạt ở lượt đầu tiên của trận (qua BattleStartGA).
[FixedTiming("Thời điểm do ô \"Thời điểm trong lượt\" quyết định")]
public class OnTurnCondition : PerkCondition
{
    [SerializeField] private PerkTurnPhase phase = PerkTurnPhase.StartOfPlayerTurn;

    // Condition được dùng chung giữa nhiều Perk nên lưu handler theo từng reaction để gỡ đăng ký đúng
    [NonSerialized] private Dictionary<Action<GameAction>, Action<BattleStartGA>> battleStartHandlers;

    public OnTurnCondition() { }

    public OnTurnCondition(PerkTurnPhase turnPhase)
    {
        phase = turnPhase;
    }

    private ReactionTiming Timing => phase == PerkTurnPhase.EndOfPlayerTurn ? ReactionTiming.PRE : ReactionTiming.POST;

    public override bool SubConditionIsMet(GameAction gameAction)
    {
        if (gameAction is EnemyTurnGA) return true;
        return phase == PerkTurnPhase.StartOfPlayerTurn && gameAction is BattleStartGA;
    }

    public override void SubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.SubscribeReaction<EnemyTurnGA>(reaction, Timing);

        if (phase != PerkTurnPhase.StartOfPlayerTurn) return;
        battleStartHandlers ??= new();
        if (battleStartHandlers.ContainsKey(reaction)) return;
        Action<BattleStartGA> handler = ga => reaction(ga);
        battleStartHandlers[reaction] = handler;
        ActionSystem.SubscribeReaction<BattleStartGA>(handler, ReactionTiming.POST);
    }

    public override void UnsubscribeCondition(Action<GameAction> reaction)
    {
        ActionSystem.UnsubscribeReaction<EnemyTurnGA>(reaction, Timing);

        if (battleStartHandlers != null && battleStartHandlers.TryGetValue(reaction, out var handler))
        {
            ActionSystem.UnsubscribeReaction<BattleStartGA>(handler, ReactionTiming.POST);
            battleStartHandlers.Remove(reaction);
        }
    }
}
