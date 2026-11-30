using System.Collections.Generic;
using System.Runtime.CompilerServices;

// Chống vòng lặp giữa các Perk: nhớ hành động nào do Perk nào sinh ra (và chuỗi Perk dẫn tới nó).
// - Một Perk không được kích hoạt bởi hành động mà chính nó (trực tiếp hoặc gián tiếp qua Perk khác) đã tạo ra.
// - Chuỗi quá dài (MaxDepth) bị cắt để không treo game.
// Không phụ thuộc vào Duration: Perk vĩnh viễn vẫn được bảo vệ.
public static class PerkChainTracker
{
    public const int MaxDepth = 8;

    private static readonly ConditionalWeakTable<GameAction, List<Perk>> chains = new();

    public static bool Allows(GameAction trigger, Perk perk)
    {
        if (trigger == null || !chains.TryGetValue(trigger, out List<Perk> chain)) return true;
        return chain.Count < MaxDepth && !chain.Contains(perk);
    }

    public static void Register(GameAction produced, GameAction trigger, Perk perk)
    {
        if (produced == null) return;
        var chain = new List<Perk>();
        if (trigger != null && chains.TryGetValue(trigger, out List<Perk> previous)) chain.AddRange(previous);
        chain.Add(perk);
        chains.Remove(produced);
        chains.Add(produced, chain);
    }
}
