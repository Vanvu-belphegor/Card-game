using System.Collections.Generic;
using UnityEngine;

// Thêm một perk cho các mục tiêu (Hero và/hoặc Enemy). Mỗi mục tiêu nhận một perk riêng, thuộc về chính nó.
public class AddPerkEffect : Effect
{
    [SerializeField] private PerkData perkData;

    [Tooltip("Tắt: mục tiêu đã có perk này rồi thì không nhận thêm (chỉ làm mới thời hạn). Bật: nhận thêm bản nữa (kích hoạt nhiều lần)")]
    [SerializeField] private bool allowDuplicate = false;

    [Tooltip("Bật: bỏ qua thời hạn trong PerkData, dùng thời hạn bên dưới (ví dụ cùng một perk, lá này cho 3 lượt, lá kia cho 1 vòng)")]
    [SerializeField] private bool overrideDuration = false;
    [SerializeField] private PerkDuration duration = new PerkDuration(PerkDurationType.Turns, 3);

    public override GameAction GetGameAction(List<CombatantView> targets, CombatantView caster)
    {
        return new AddPerkGA(perkData, targets, allowDuplicate, overrideDuration ? duration : null);
    }
}
