using System;
using UnityEngine;

public enum TurnPhase
{
    Player,
    Enemy
}

// Theo dõi vòng đấu / lượt để Perk quản lý thời hạn và giới hạn kích hoạt, và để BattleResult biết số lượt đã chơi.
// Mốc thời gian vẫn dựa trên các GameAction sẵn có:
//   BattleStartGA       : bắt đầu trận (Round = 1, lượt người chơi)
//   PRE  EnemyTurnGA    : hết lượt người chơi, sang lượt địch
//   POST EnemyTurnGA    : hết lượt địch = hết vòng, sang lượt người chơi mới
// Component này được PerkSystem tự thêm vào, không cần chỉnh scene.
public class TurnSystem : MonoBehaviour
{
    public static TurnSystem Instance { get; private set; }

    private int round = 1;
    private TurnPhase phase = TurnPhase.Player;

    // true từ lúc POST EnemyTurnGA đến hết chuỗi hành động đó: Round đã tăng nhưng lượt người chơi mới CHƯA bắt đầu thật
    private bool roundAdvancedInThisChain;

    public static int Round => Instance != null ? Instance.round : 1;
    public static TurnPhase Phase => Instance != null ? Instance.phase : TurnPhase.Player;

    // Khóa duy nhất cho từng lượt (lượt người chơi và lượt địch khác nhau). Dùng cho "một lần mỗi lượt".
    public static int TurnKey => Round * 2 + (Phase == TurnPhase.Enemy ? 1 : 0);

    // Số lượt người chơi đã chơi (đúng cả khi trận kết thúc ngay trong chuỗi cuối lượt địch, vd địch chết vì Burn)
    public static int TurnsPlayed
    {
        get
        {
            if (Instance == null) return 1;
            return Mathf.Max(1, Instance.round - (Instance.roundAdvancedInThisChain ? 1 : 0));
        }
    }

    // Bắn trong lúc chuỗi hành động đang chạy. PerkSystem chỉ đánh dấu, việc hết hạn thực sự được hoãn đến khi cả chuỗi hành động kết thúc.
    public static event Action PlayerTurnEnded;
    public static event Action EnemyTurnEnded;
    public static event Action RoundEnded;

    private void OnEnable()
    {
        Instance = this;
        ActionSystem.SubscribeReaction<BattleStartGA>(OnBattleStart, ReactionTiming.PRE);
        ActionSystem.SubscribeReaction<EnemyTurnGA>(OnEnemyTurnPre, ReactionTiming.PRE);
        ActionSystem.SubscribeReaction<EnemyTurnGA>(OnEnemyTurnPost, ReactionTiming.POST);
    }

    private void OnDisable()
    {
        ActionSystem.UnsubscribeReaction<BattleStartGA>(OnBattleStart, ReactionTiming.PRE);
        ActionSystem.UnsubscribeReaction<EnemyTurnGA>(OnEnemyTurnPre, ReactionTiming.PRE);
        ActionSystem.UnsubscribeReaction<EnemyTurnGA>(OnEnemyTurnPost, ReactionTiming.POST);
        if (Instance == this) Instance = null;
    }

    private void LateUpdate()
    {
        // Mọi xử lý kết thúc chuỗi chạy cùng frame với lúc chuỗi xong, nên tới LateUpdate là cờ hết tác dụng
        if (roundAdvancedInThisChain && ActionSystem.Instance != null && !ActionSystem.Instance.IsPerforming)
            roundAdvancedInThisChain = false;
    }

    private void OnBattleStart(BattleStartGA ga)
    {
        round = 1;
        phase = TurnPhase.Player;
        roundAdvancedInThisChain = false;
    }

    private void OnEnemyTurnPre(EnemyTurnGA ga)
    {
        PlayerTurnEnded?.Invoke();
        phase = TurnPhase.Enemy;
    }

    private void OnEnemyTurnPost(EnemyTurnGA ga)
    {
        EnemyTurnEnded?.Invoke();
        RoundEnded?.Invoke();
        round++;
        phase = TurnPhase.Player;
        roundAdvancedInThisChain = true;
    }
}
