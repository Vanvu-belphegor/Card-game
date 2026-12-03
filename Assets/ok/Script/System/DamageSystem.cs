using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DamageSystem : MonoBehaviour
{
    void OnEnable()
    {
        ActionSystem.AttachPerformer<DealDamageGA>(DealDamagePerformer);
        ActionSystem.AttachPerformer<HealGA>(HealPerformer);
    }
    void OnDisable()
    {
        ActionSystem.DetachPerformer<DealDamageGA>();
        ActionSystem.DetachPerformer<HealGA>();
    }

    [SerializeField] private GameObject damageVFX;
    [Tooltip("Tùy chọn: hiệu ứng hình ảnh khi hồi máu. Để trống thì không có VFX")]
    [SerializeField] private GameObject healVFX;

    // Công thức sát thương tập trung ở một chỗ: Strength -> Weak -> Vulnerable
    // addStrength = false khi Amount đã gồm Strength (lá bài đã tính (Base + Strength) x hệ số nhân ở Effect).
    public static int CalculateDamage(int baseAmount, CombatantView attacker, CombatantView target, bool addStrength = true)
    {
        float damage = baseAmount;

        if (attacker != null)
        {
            if (addStrength)
                damage += attacker.GetStatusEffectStacks(StatusEffectType.STRENGTH);
            if (attacker.GetStatusEffectStacks(StatusEffectType.WEAK) > 0)
                damage *= 0.75f;
        }
        if (target != null && target.GetStatusEffectStacks(StatusEffectType.VULNERABLE) > 0)
            damage *= 1.5f;

        return Mathf.Max(0, Mathf.FloorToInt(damage));
    }

    // Sát thương cuối cùng (trước giáp) của một GA lên một mục tiêu, theo đúng quy tắc của nguồn.
    // Burn/Poison/True: không áp Strength/Weak/Vulnerable. Dùng chung cho performer và các điều kiện Perk.
    public static int ResolveAmount(DealDamageGA ga, CombatantView target)
    {
        DamageContext ctx = ga.Context ?? DamageContext.Default;
        if (!ctx.ApplyModifiers) return Mathf.Max(0, ga.Amount);
        return CalculateDamage(ga.Amount, ga.Caster, target, !ga.IncludesStrength);
    }

    private IEnumerator DealDamagePerformer(DealDamageGA dealDamageGA)
    {
        DamageContext ctx = dealDamageGA.Context ?? DamageContext.Default;

        foreach (var target in dealDamageGA.Targets)
        {
            // Bỏ qua mục tiêu đã bị Destroy hoặc đã chết (địch chết còn đứng trên bàn tới cuối lượt)
            if (target == null || target.IsDead) continue;

            int finalDamage = ResolveAmount(dealDamageGA, target);
            DamageResult result = target.Damage(finalDamage, ctx.IgnoreArmor);
            result.Context = ctx;
            dealDamageGA.Results.Add(result);

            // Burn/Poison đã có VFX riêng ở BurnSystem/PoisonSystem nên không chồng thêm VFX đòn đánh
            if (damageVFX != null && ctx.Source != DamageSource.StatusEffect)
            {
                GameObject vfx = Instantiate(damageVFX, target.transform.position, Quaternion.identity);
                Destroy(vfx, 2f);
            }
            yield return new WaitForSeconds(0.15f);

            // Chết: CombatantView.Died -> EnemySystem tạo KillEnemyGA (một đường duy nhất).
            // Thắng/thua do GameFlowSystem chốt khi cả chuỗi hành động kết thúc.
        }

        // Hút máu: hồi cho người gây sát thương theo lượng máu thực sự đã làm mất (giáp chặn thì không được hút)
        CombatantView caster = dealDamageGA.Caster;
        if (dealDamageGA.LifestealPercent > 0 && caster != null && !caster.IsDead)
        {
            int lost = 0;
            foreach (DamageResult r in dealDamageGA.Results) lost += r.HealthLost;
            int heal = Mathf.CeilToInt(lost * dealDamageGA.LifestealPercent / 100f);
            if (heal > 0) ActionSystem.Instance.AddReaction(new HealGA(heal, new() { caster }, caster));
        }
    }

    private IEnumerator HealPerformer(HealGA healGA)
    {
        foreach (CombatantView target in healGA.Targets)
        {
            if (target == null || target.IsDead) continue;
            int amount = healGA.PercentOfMax ? Mathf.CeilToInt(target.MaxHealth * healGA.Amount / 100f) : healGA.Amount;
            int healed = target.Heal(amount);
            healGA.TotalHealed += healed;
            if (healed > 0 && healVFX != null)
            {
                GameObject vfx = Instantiate(healVFX, target.transform.position, Quaternion.identity);
                Destroy(vfx, 2f);
            }
            yield return new WaitForSeconds(0.15f);
        }
    }
}
