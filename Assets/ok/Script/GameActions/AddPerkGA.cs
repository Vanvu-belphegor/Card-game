using System.Collections.Generic;

public class AddPerkGA : GameAction
{
    public PerkData PerkData { get; private set; }
    public List<CombatantView> Targets { get; private set; }
    public bool AllowDuplicate { get; private set; }

    // null = dùng thời hạn trong PerkData. Có giá trị = lá bài/effect quyết định thời hạn (ví dụ "phản đòn 3 lượt").
    public PerkDuration DurationOverride { get; private set; }

    public AddPerkGA(PerkData perkData, List<CombatantView> targets, bool allowDuplicate, PerkDuration durationOverride = null)
    {
        PerkData = perkData;
        Targets = targets;
        AllowDuplicate = allowDuplicate;
        DurationOverride = durationOverride;
    }
}
