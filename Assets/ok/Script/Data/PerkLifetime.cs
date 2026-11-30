using System;
using UnityEngine;

// Perk tồn tại bao lâu.
public enum PerkDurationType
{
    Permanent,      // Tồn tại suốt trận đấu
    Turns,          // Tồn tại N lượt của CHỦ perk (Hero: lượt người chơi, Enemy: lượt địch)
    Rounds,         // Tồn tại N vòng đấu (một vòng = lượt người chơi + lượt địch)
    UntilTurnEnd,   // Hết hạn vào cuối lượt hiện tại của chủ perk
    UntilTriggered, // Biến mất sau khi kích hoạt lần đầu
    UntilRemoved    // Tồn tại đến khi bị loại bỏ (hoặc chủ perk chết)
}

// Perk được kích hoạt bao nhiêu lần. Hoàn toàn độc lập với PerkDurationType.
public enum PerkActivationLimitType
{
    Unlimited,     // Không giới hạn
    Once,          // Chỉ một lần
    OncePerTurn,   // Một lần mỗi lượt (lượt người chơi và lượt địch tính riêng)
    OncePerRound,  // Một lần mỗi vòng
    MaxTriggers,   // Tối đa N lần
    Cooldown       // Sau khi kích hoạt phải chờ N vòng mới kích hoạt lại
}

// Dữ liệu cấu hình (nằm trong PerkData, KHÔNG thay đổi lúc chơi; số lượt còn lại lưu ở instance Perk).
[Serializable]
public class PerkDuration
{
    [SerializeField] private PerkDurationType type = PerkDurationType.Permanent;
    [Min(1)] [SerializeField] private int value = 1;

    public PerkDurationType Type => type;
    public int Value => Mathf.Max(1, value);

    public PerkDuration() { }
    public PerkDuration(PerkDurationType durationType, int amount = 1)
    {
        type = durationType;
        value = amount;
    }

    public bool UsesValue => type == PerkDurationType.Turns || type == PerkDurationType.Rounds;
    public bool IsFinite => type != PerkDurationType.Permanent && type != PerkDurationType.UntilRemoved;
}

[Serializable]
public class PerkActivationLimit
{
    [SerializeField] private PerkActivationLimitType type = PerkActivationLimitType.Unlimited;
    [Min(1)] [SerializeField] private int value = 1;

    public PerkActivationLimitType Type => type;
    public int Value => Mathf.Max(1, value);

    public PerkActivationLimit() { }
    public PerkActivationLimit(PerkActivationLimitType limitType, int amount = 1)
    {
        type = limitType;
        value = amount;
    }

    public bool UsesValue => type == PerkActivationLimitType.MaxTriggers || type == PerkActivationLimitType.Cooldown;
}
