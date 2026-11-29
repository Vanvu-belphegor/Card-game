using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DamageSystem : MonoBehaviour
{
    void OnEnable()
    {
        ActionSystem.AttachPerformer<DealDamageGA>(DealDamagePerformer);
    }
    void OnDisable()
    {
        ActionSystem.DetachPerformer<DealDamageGA>();
    }

    [SerializeField] private GameObject damageVFX;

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

    private IEnumerator DealDamagePerformer(DealDamageGA dealDamageGA)
    {
        foreach (var target in dealDamageGA.Targets)
        {
            // Bỏ qua mục tiêu đã bị Destroy hoặc đã chết (địch chết còn đứng trên bàn tới cuối lượt)
            if (target == null || target.IsDead) continue;

            int finalDamage = CalculateDamage(dealDamageGA.Amount, dealDamageGA.Caster, target, !dealDamageGA.IncludesStrength);
            target.Damage(finalDamage);

            GameObject vfx = Instantiate(damageVFX, target.transform.position, Quaternion.identity);
            Destroy(vfx, 2f);
            yield return new WaitForSeconds(0.15f);

            // Chết: CombatantView.Died -> EnemySystem tạo KillEnemyGA (một đường duy nhất).
            // Thắng/thua do GameFlowSystem chốt khi cả chuỗi hành động kết thúc.
        }
    }
}
