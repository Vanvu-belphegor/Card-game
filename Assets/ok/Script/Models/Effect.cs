using System.Collections.Generic;

// Ai được phép dùng một Effect. Mặc định cả hai: cùng một Effect chạy được từ lá bài (Hero) lẫn chiêu địch.
// Chỉ khai báo hẹp lại khi Effect thực sự vô nghĩa với phía kia (vd: rút bài, tìm bài chỉ có nghĩa với Hero).
[System.Flags]
public enum EffectUsers
{
    Hero = 1,
    Enemy = 2,
    Both = Hero | Enemy
}

[System.Serializable]
public abstract class Effect
{
    // Editor dùng để lọc menu; EffectSystem dùng để chặn lúc chạy nếu dữ liệu cũ/sai lọt vào.
    public virtual EffectUsers Users => EffectUsers.Both;

    public abstract GameAction GetGameAction(List<CombatantView> targets, CombatantView caster);

    // Bản có ngữ cảnh chỉ số (modifier). Mặc định BỎ QUA context;
    // effect nào có "chỉ số" (damage, stack, số lá rút...) thì override và gọi ctx.Calc(...).
    public virtual GameAction GetGameAction(List<CombatantView> targets, CombatantView caster, EffectContext context)
    {
        return GetGameAction(targets, caster);
    }

    // Effect có chỉ số thì khai báo (StatKey + giá trị gốc) để mô tả lá bài thay được {damage}, {draw}...
    public virtual bool TryGetStat(out StatKey key, out int baseValue)
    {
        key = default;
        baseValue = 0;
        return false;
    }

    // Khóa để tra bảng TagRules. Mặc định là tên class.
    // Effect có nhiều biến thể (vd status) thì override để phân biệt.
    public virtual string TagKey => GetType().Name;
}
