using System;
using UnityEngine;

// Nguồn tạo ra sát thương (ai/cái gì gây ra).
public enum DamageSource
{
    Card,          // Lá bài
    EnemyAttack,   // Địch tấn công
    Perk,          // Nội tại
    StatusEffect,  // Trạng thái (Burn, Poison...)
    Environment    // Môi trường
}

// Tính chất của sát thương. Độc lập với DamageSource:
// cùng một loại có thể đến từ nhiều nguồn (Fireball = Card + Magical, Perk phép = Perk + Magical).
public enum DamageType
{
    Physical,  // Vật lý
    Magical,   // Phép thuật
    Burn,      // Thiêu đốt
    Poison,    // Độc
    True       // Sát thương chuẩn
}

// Thông tin phân loại + quy tắc xử lý riêng của từng nguồn sát thương.
// Giữ quy tắc cũ: Poison bỏ qua Armor, Burn không bỏ qua Armor,
// và Strength/Weak/Vulnerable CHỈ áp dụng cho đòn đánh thường (không áp cho Burn/Poison/True).
[Serializable]
public class DamageContext
{
    public DamageSource Source { get; set; } = DamageSource.Card;
    public DamageType Type { get; set; } = DamageType.Physical;

    // true: sát thương không bị Armor hấp thụ
    public bool IgnoreArmor { get; set; }

    // true: áp dụng Strength -> Weak -> Vulnerable (xem DamageSystem.CalculateDamage)
    public bool ApplyModifiers { get; set; } = true;

    public DamageContext() { }

    public DamageContext(DamageSource source, DamageType type, bool ignoreArmor, bool applyModifiers)
    {
        Source = source;
        Type = type;
        IgnoreArmor = ignoreArmor;
        ApplyModifiers = applyModifiers;
    }

    // Mặc định cho code cũ chưa khai báo gì: coi như đòn đánh thường từ lá bài (hành vi y như trước)
    public static DamageContext Default => new DamageContext(DamageSource.Card, DamageType.Physical, false, true);

    public static DamageContext ForCard(DamageType type) => FromSourceAndType(DamageSource.Card, type);

    public static DamageContext EnemyAttack =>
        new DamageContext(DamageSource.EnemyAttack, DamageType.Physical, false, true);

    public static DamageContext Burn =>
        new DamageContext(DamageSource.StatusEffect, DamageType.Burn, false, false);

    public static DamageContext Poison =>
        new DamageContext(DamageSource.StatusEffect, DamageType.Poison, true, false);

    // Quy tắc theo Type: True và Poison bỏ qua giáp; chỉ Physical/Magical mới nhận Strength/Weak/Vulnerable
    public static DamageContext FromSourceAndType(DamageSource source, DamageType type)
    {
        bool ignoreArmor = type == DamageType.True || type == DamageType.Poison;
        bool applyModifiers = type == DamageType.Physical || type == DamageType.Magical;
        return new DamageContext(source, type, ignoreArmor, applyModifiers);
    }

    public DamageContext WithSource(DamageSource source)
    {
        Source = source;
        return this;
    }
}
