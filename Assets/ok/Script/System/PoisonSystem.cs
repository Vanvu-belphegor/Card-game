using System.Collections;
using UnityEngine;

public class PoisonSystem : MonoBehaviour
{
    [SerializeField] private GameObject poisonVFX;

    private void OnEnable()
    {
        ActionSystem.AttachPerformer<ApplyPoisonGA>(ApplyPoisonPerformer);
    }
    private void OnDisable()
    {
        ActionSystem.DetachPerformer<ApplyPoisonGA>();
    }

    private IEnumerator ApplyPoisonPerformer(ApplyPoisonGA applyPoisonGA)
    {
        CombatantView target = applyPoisonGA.Target;
        if (target == null) yield break;

        if (poisonVFX != null)
        {
            GameObject vfx = Instantiate(poisonVFX, target.transform.position, Quaternion.identity);
            Destroy(vfx, 2f); // tránh rò rỉ object
        }

        // Sát thương đi qua DealDamageGA chung (Source = StatusEffect, Type = Poison).
        // Poison bỏ qua Armor và không nhận Strength/Weak/Vulnerable (như trước).
        ActionSystem.Instance.AddReaction(new DealDamageGA(
            applyPoisonGA.PoisonDamage, new() { target }, null, DamageContext.Poison));

        target.RemoveStatusEffect(StatusEffectType.POISON, 1);
        yield return new WaitForSeconds(0.5f);

        // Chết (nếu có) do CombatantView.Died xử lý chung cho mọi nguồn sát thương, kể cả Burn.
    }
}
