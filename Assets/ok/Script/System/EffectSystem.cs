using System.Collections;
using UnityEngine;

public class EffectSystem : MonoBehaviour
{
    void OnEnable()
    {
        ActionSystem.AttachPerformer<PerformEffectGA>(PerformEffectPerformer);
    }
    void OnDisable()
    {
        ActionSystem.DetachPerformer<PerformEffectGA>();
    }
    // Performers
    private IEnumerator PerformEffectPerformer(PerformEffectGA performEffectGA)
    {
        Effect effect = performEffectGA.Effect;
        if (effect == null) yield break;

        // Trước đây luôn là Hero. Giờ lấy đúng người tung hiệu ứng (địch dùng chiêu thì Strength/Weak của địch mới được tính)
        CombatantView caster = performEffectGA.Caster != null ? performEffectGA.Caster : HeroSystem.Instance.HeroView;
        EffectUsers who = caster is EnemyView ? EffectUsers.Enemy : EffectUsers.Hero;
        if ((effect.Users & who) == 0)
        {
            Debug.LogWarning($"[Effect] {effect.GetType().Name} không dùng được cho {who}, bỏ qua.");
            yield break;
        }

        GameAction effectAction = effect.GetGameAction(performEffectGA.Targets, caster, performEffectGA.Context);
        if (effectAction != null) ActionSystem.Instance.AddReaction(effectAction);
        yield return null;
    }
}
