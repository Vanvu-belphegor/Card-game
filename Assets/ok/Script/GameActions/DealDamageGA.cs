using System.Collections.Generic;
using UnityEngine;

public class DealDamageGA : GameAction, IHaveCaster
{
    public int Amount { get; set; }
    public List<CombatantView> Targets { get; set; }
    public CombatantView Caster { get; private set; }

    // true khi Amount đã gồm Strength (tính ở Effect: cộng trước rồi mới nhân).
    // DamageSystem sẽ không cộng Strength lần nữa. Địch đánh Hero để false nên vẫn cộng như cũ.
    public bool IncludesStrength { get; set; }

    // Hút máu: % lượng máu THỰC SỰ mất của mục tiêu (không tính phần giáp chặn) được hồi lại cho người gây sát thương. 0 = không hút.
    public int LifestealPercent { get; set; }

    // Nguồn + loại + quy tắc xử lý của sát thương này. Mặc định = đòn đánh thường từ lá bài (như trước đây).
    public DamageContext Context { get; set; } = DamageContext.Default;

    // Kết quả thực tế cho từng mục tiêu, được DamageSystem điền khi chạy xong (dùng được ở POST reaction).
    public List<DamageResult> Results { get; } = new();

    public DealDamageGA(int amount, List<CombatantView> targets, CombatantView caster)
    {
        Amount = amount;
        Targets = new(targets);
        Caster = caster;
    }

    public DealDamageGA(int amount, List<CombatantView> targets, CombatantView caster, DamageContext context)
        : this(amount, targets, caster)
    {
        Context = context ?? DamageContext.Default;
    }

    public DamageResult GetResultFor(CombatantView target)
    {
        foreach (var r in Results)
            if (r.Target == target) return r;
        return null;
    }
}
