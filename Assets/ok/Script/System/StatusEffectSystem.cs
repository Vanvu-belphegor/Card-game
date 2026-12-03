using System.Collections;
using UnityEngine;

public class StatusEffectSystem : MonoBehaviour
{
    // An toàn chống "choáng vô hạn": Hero bị choáng liên tiếp quá số lượt này thì được xóa choáng để chơi lại.
    private const int MaxConsecutiveHeroStunTurns = 2;
    private int heroStunTurnsInRow;

    private void OnEnable()
    {
        ActionSystem.AttachPerformer<AddStatusEffectGA>(AddStatusEffectPerformer);
        ActionSystem.AttachPerformer<DecayStatusEffectsGA>(DecayStatusEffectsPerformer);
        ActionSystem.SubscribeReaction<EnemyTurnGA>(OnPlayerTurnEnding, ReactionTiming.PRE);
        ActionSystem.SubscribeReaction<EnemyTurnGA>(OnEnemyTurnEnded, ReactionTiming.POST);
    }
    private void OnDisable()
    {
        ActionSystem.DetachPerformer<AddStatusEffectGA>();
        ActionSystem.DetachPerformer<DecayStatusEffectsGA>();
        ActionSystem.UnsubscribeReaction<EnemyTurnGA>(OnPlayerTurnEnding, ReactionTiming.PRE);
        ActionSystem.UnsubscribeReaction<EnemyTurnGA>(OnEnemyTurnEnded, ReactionTiming.POST);
    }

    private IEnumerator AddStatusEffectPerformer(AddStatusEffectGA addStatusEffectGA)
    {
        foreach (var target in addStatusEffectGA.Targets)
        {
            if (target == null || target.IsDead) continue; // không thêm status cho mục tiêu đã chết
            target.AddStatusEffect(addStatusEffectGA.StatusEffectType, addStatusEffectGA.StackCount);
            yield return null; // ADD VFX for adding status effects
        }
    }

    private IEnumerator DecayStatusEffectsPerformer(DecayStatusEffectsGA decayGA)
    {
        CombatantView target = decayGA.Target;
        if (target == null) yield break;

        if (target.GetStatusEffectStacks(StatusEffectType.WEAK) > 0)
            target.RemoveStatusEffect(StatusEffectType.WEAK, 1);
        if (target.GetStatusEffectStacks(StatusEffectType.VULNERABLE) > 0)
            target.RemoveStatusEffect(StatusEffectType.VULNERABLE, 1);

        // Choáng/Câm lặng của ĐỊCH giảm ở cuối lượt địch (sau khi chính nó đã bị bỏ lượt / bị hủy đòn).
        // Của HERO giảm ở cuối lượt người chơi (xem OnPlayerTurnEnding) nên không giảm ở đây.
        if (target is EnemyView) DecayTurnStatuses(target);

        yield return null;
    }

    private static void DecayTurnStatuses(CombatantView target)
    {
        if (target.GetStatusEffectStacks(StatusEffectType.STUN) > 0)
            target.RemoveStatusEffect(StatusEffectType.STUN, 1);
        if (target.GetStatusEffectStacks(StatusEffectType.SILENCE) > 0)
            target.RemoveStatusEffect(StatusEffectType.SILENCE, 1);
    }

    // Hết lượt của Hero (kể cả lượt bị bỏ vì choáng): Choáng/Câm lặng của Hero giảm 1
    private void OnPlayerTurnEnding(EnemyTurnGA ga)
    {
        HeroView hero = HeroSystem.Instance != null ? HeroSystem.Instance.HeroView : null;
        if (hero != null) DecayTurnStatuses(hero);
    }

    // Hết lượt địch, sắp sang lượt Hero: nếu Hero đang choáng thì mất trọn lượt = chạy ngay một lượt địch nữa
    private void OnEnemyTurnEnded(EnemyTurnGA ga)
    {
        HeroView hero = HeroSystem.Instance != null ? HeroSystem.Instance.HeroView : null;
        if (hero == null || hero.IsDead) return;
        if (EnemySystem.Instance == null || EnemySystem.Instance.AliveEnemies.Count == 0) return; // đã thắng

        if (!hero.IsStunned) { heroStunTurnsInRow = 0; return; }
        if (heroStunTurnsInRow >= MaxConsecutiveHeroStunTurns)
        {
            hero.RemoveStatusEffect(StatusEffectType.STUN, hero.GetStatusEffectStacks(StatusEffectType.STUN));
            heroStunTurnsInRow = 0;
            return;
        }
        heroStunTurnsInRow++;
        ActionSystem.Instance.AddReaction(new EnemyTurnGA());
    }
}
