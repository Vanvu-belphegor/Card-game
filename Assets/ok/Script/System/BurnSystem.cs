using System.Collections;
using UnityEngine;

public class BurnSystem : MonoBehaviour
{
    [SerializeField] private GameObject burnVFX;
   
    private void OnEnable()
    {
        ActionSystem.AttachPerformer<ApplyBurnGA>(ApplyBurnPerformer);
    }
    private void OnDisable()
    {
        ActionSystem.DetachPerformer<ApplyBurnGA>();
    }
    private IEnumerator ApplyBurnPerformer(ApplyBurnGA applyBurnGA)
    {
        CombatantView target = applyBurnGA.Target;
        if (target == null || target.IsDead) yield break;

        if (burnVFX != null)
        {
            GameObject vfx = Instantiate(burnVFX, target.transform.position, Quaternion.identity);
            Destroy(vfx, 2f);
        }

        // Sát thương đi qua DealDamageGA chung (Source = StatusEffect, Type = Burn) để Perk nhận biết được.
        // Burn không bỏ qua Armor và không nhận Strength/Weak/Vulnerable (như trước).
        ActionSystem.Instance.AddReaction(new DealDamageGA(
            applyBurnGA.BurnDamage, new() { target }, null, DamageContext.Burn));

        target.RemoveStatusEffect(StatusEffectType.BURN, 1);
        yield return new WaitForSeconds(1f);
    }
}