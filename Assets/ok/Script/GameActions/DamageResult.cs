// Kết quả THỰC TẾ của một lần gây sát thương lên một mục tiêu.
// Nhờ đó Perk phân biệt được "thực sự mất máu" với "đánh nhưng bị giáp chặn hết".
public class DamageResult
{
    public CombatantView Target { get; set; }

    // Lượng sát thương sau khi tính Strength/Weak/Vulnerable (trước khi trừ giáp)
    public int Amount { get; set; }

    // Lượng bị Armor hấp thụ
    public int Absorbed { get; set; }

    // Lượng HP thực sự mất
    public int HealthLost { get; set; }

    // Đòn này làm mục tiêu chết
    public bool Killed { get; set; }

    public DamageContext Context { get; set; }

    public bool FullyBlocked => Amount > 0 && HealthLost == 0;
    public bool CausedHealthLoss => HealthLost > 0;
}
