using System;

// Đánh dấu điều kiện có thời điểm CỐ ĐỊNH (không cho chọn TRƯỚC/SAU trong Perk Designer).
[AttributeUsage(AttributeTargets.Class)]
public class FixedTimingAttribute : Attribute
{
    public string Note { get; }
    public FixedTimingAttribute(string note) { Note = note; }
}

public static class PerkTriggerUtil
{
    // Chủ perk có phải Hero không? (perk không có chủ = perk của Hero, Perk.cs truyền HeroView làm owner)
    public static bool IsHero(CombatantView owner)
    {
        return owner != null && HeroSystem.Instance != null && owner == HeroSystem.Instance.HeroView;
    }
}
