using System.Collections.Generic;
using UnityEngine;

public enum PerkTick
{
    PlayerTurnEnd,
    EnemyTurnEnd,
    RoundEnd
}

// Một perk đang sống trong trận. PerkData là dữ liệu gốc (không bị sửa lúc chơi);
// số lượt còn lại, số lần đã kích hoạt, cooldown... đều lưu ở đây.
public class Perk
{
    public Sprite Image => data.Image;

    // Chủ sở hữu: null = perk của Hero (như trước). Có giá trị = perk của Enemy đó.
    public CombatantView OwnerView => owner;
    public bool HasOwner => hasOwner;
    public PerkData Data => data;

    // Thời hạn đang áp dụng (có thể do lá bài ghi đè, khác với PerkData.Duration)
    public PerkDuration Duration => duration;
    public PerkActivationLimit ActivationLimit => data.ActivationLimit;

    // Số lượt/vòng còn lại (chỉ có nghĩa với Turns, Rounds, UntilTurnEnd)
    public int Remaining => remaining;
    public int TriggerCount => triggerCount;
    public bool IsExpired => expired;

    private readonly PerkData data;
    private readonly PerkCondition condition;
    private readonly AutoTargetEffect effect;
    private readonly CombatantView owner;
    private readonly bool hasOwner;
    private PerkDuration duration;

    // Trạng thái lúc chơi
    private int remaining;
    private int pendingTicks;
    private bool expired;
    private int triggerCount;
    private int lastTriggerTurnKey = int.MinValue;
    private int lastTriggerRound = int.MinValue;
    private int nextAllowedRound = int.MinValue;

    public Perk(PerkData perkData, CombatantView ownerView = null, PerkDuration durationOverride = null)
    {
        data = perkData;
        condition = data.PerkCondition;
        effect = data.AutoTargetEffect;
        owner = ownerView;
        hasOwner = ownerView != null; // lưu riêng vì owner có thể bị Destroy (== null) khi địch chết
        duration = durationOverride ?? data.Duration ?? new PerkDuration();
        ResetRemaining();
    }

    public void OnAdd()
    {
        condition.SubscribeCondition(Reaction);
    }
    public void OnRemove()
    {
        condition.UnsubscribeCondition(Reaction);
    }

    // ── Thời hạn ─────────────────────────────────────────────────────

    private void ResetRemaining()
    {
        pendingTicks = 0;
        switch (duration.Type)
        {
            case PerkDurationType.Turns:
            case PerkDurationType.Rounds:
                remaining = duration.Value;
                break;
            case PerkDurationType.UntilTurnEnd:
                remaining = 1;
                break;
            default:
                remaining = 0;
                break;
        }
    }

    // Thêm lại perk đã có (không cho trùng): làm mới thời hạn thay vì tạo bản thứ hai
    public void RefreshDuration(PerkDuration newDuration = null)
    {
        if (newDuration != null) duration = newDuration;
        expired = false;
        ResetRemaining();
    }

    public void MarkExpired() => expired = true;

    // Một mốc thời gian đã trôi qua. Chỉ GHI NHẬN; hết hạn thực sự do PerkSystem xử lý khi cả chuỗi hành động kết thúc,
    // nên perk vẫn kịp phản ứng ở cuối lượt/cuối vòng trước khi biến mất.
    public void MarkTick(PerkTick tick)
    {
        switch (duration.Type)
        {
            case PerkDurationType.Turns:
            case PerkDurationType.UntilTurnEnd:
                // "Lượt" là lượt của CHỦ perk: Hero = lượt người chơi, Enemy = lượt địch
                if ((tick == PerkTick.PlayerTurnEnd && !hasOwner) || (tick == PerkTick.EnemyTurnEnd && hasOwner))
                    pendingTicks++;
                break;
            case PerkDurationType.Rounds:
                if (tick == PerkTick.RoundEnd) pendingTicks++;
                break;
        }
    }

    // Trừ các mốc đã ghi nhận. Trả về true nếu perk hết hạn (kể cả đã bị đánh dấu hết hạn từ trước).
    public bool ApplyPendingTicks()
    {
        if (pendingTicks > 0)
        {
            remaining -= pendingTicks;
            pendingTicks = 0;
            if (remaining <= 0) expired = true;
        }
        if (hasOwner && (owner == null || owner.IsDead)) expired = true;
        return expired;
    }

    // ── Giới hạn kích hoạt ───────────────────────────────────────────

    private bool CanActivate()
    {
        PerkActivationLimit limit = data.ActivationLimit;
        if (limit == null) return true;

        switch (limit.Type)
        {
            case PerkActivationLimitType.Once:
                return triggerCount == 0;
            case PerkActivationLimitType.OncePerTurn:
                return lastTriggerTurnKey != TurnSystem.TurnKey;
            case PerkActivationLimitType.OncePerRound:
                return lastTriggerRound != TurnSystem.Round;
            case PerkActivationLimitType.MaxTriggers:
                return triggerCount < limit.Value;
            case PerkActivationLimitType.Cooldown:
                return TurnSystem.Round >= nextAllowedRound;
            default:
                return true;
        }
    }

    private void RecordActivation()
    {
        triggerCount++;
        lastTriggerTurnKey = TurnSystem.TurnKey;
        lastTriggerRound = TurnSystem.Round;

        PerkActivationLimit limit = data.ActivationLimit;
        if (limit != null && limit.Type == PerkActivationLimitType.Cooldown)
            nextAllowedRound = TurnSystem.Round + limit.Value + 1; // chờ đủ N vòng rồi mới kích hoạt lại

        if (duration.Type == PerkDurationType.UntilTriggered) expired = true;
    }

    // ── Phản ứng ─────────────────────────────────────────────────────

    private void Reaction(GameAction gameAction)
    {
        if (expired) return;

        // Chủ perk (Enemy) đã chết hoặc đã bị xóa thì perk không còn tác dụng
        if (hasOwner && (owner == null || owner.CurrentHealth <= 0)) return;

        // Người "sở hữu" perk chính là caster của effect (Hero nếu perk không có chủ)
        CombatantView caster = hasOwner ? owner : HeroSystem.Instance.HeroView;

        if (!condition.SubConditionIsMet(gameAction)) return;
        if (!condition.OwnerMatches(gameAction, caster)) return;

        // Chống vòng lặp: không kích hoạt bởi hành động do chính mình (hay chuỗi perk dẫn tới mình) tạo ra
        if (!PerkChainTracker.Allows(gameAction, this)) return;

        // Giới hạn số lần kích hoạt (chỉ tính khi điều kiện đã đúng)
        if (!CanActivate()) return;

        List<CombatantView> targets = new();
        if (data.UseActionCasterAsTarget && gameAction is IHaveCaster haveCaster && haveCaster.Caster != null)
        {
            targets.Add(haveCaster.Caster);
        }
        if (data.UseOwnerAsTarget)
        {
            targets.Add(caster);
        }
        if (data.UseAutoTarget)
        {
            targets.AddRange(effect.TargetMode.GetTargets());
        }
        GameAction perkEffectAction = effect.Effect.GetGameAction(targets, caster);
        // Sát thương do Perk gây ra được đánh dấu nguồn Perk (để lọc và chống tự kích hoạt lại)
        if (perkEffectAction is DealDamageGA perkDamage)
            perkDamage.Context.WithSource(DamageSource.Perk);

        PerkChainTracker.Register(perkEffectAction, gameAction, this);
        RecordActivation();
        ActionSystem.Instance.AddReaction(perkEffectAction);
    }
}
