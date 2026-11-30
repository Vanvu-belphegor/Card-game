using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PerkSystem : Singleton<PerkSystem>
{
    [SerializeField] private PerksUI perksUI; // UI perk của Hero
    private readonly List<Perk> perks = new();

    void OnEnable()
    {
        ActionSystem.AttachPerformer<AddPerkGA>(AddPerkPerformer);

        // TurnSystem tự được thêm vào cùng GameObject, không cần chỉnh scene
        if (TurnSystem.Instance == null) gameObject.AddComponent<TurnSystem>();
        TurnSystem.PlayerTurnEnded += OnPlayerTurnEnded;
        TurnSystem.EnemyTurnEnded += OnEnemyTurnEnded;
        TurnSystem.RoundEnded += OnRoundEnded;
        ActionSystem.RootPerformFinished += ExpirePerks;
    }

    void OnDisable()
    {
        ActionSystem.DetachPerformer<AddPerkGA>();
        TurnSystem.PlayerTurnEnded -= OnPlayerTurnEnded;
        TurnSystem.EnemyTurnEnded -= OnEnemyTurnEnded;
        TurnSystem.RoundEnded -= OnRoundEnded;
        ActionSystem.RootPerformFinished -= ExpirePerks;
    }

    // ── Vòng đời: đánh dấu mốc thời gian, hết hạn khi cả chuỗi hành động kết thúc ──
    private void OnPlayerTurnEnded() => MarkTick(PerkTick.PlayerTurnEnd);
    private void OnEnemyTurnEnded() => MarkTick(PerkTick.EnemyTurnEnd);
    private void OnRoundEnded() => MarkTick(PerkTick.RoundEnd);

    private void MarkTick(PerkTick tick)
    {
        foreach (Perk perk in perks.ToArray()) perk.MarkTick(tick);
    }

    // Gỡ các perk đã hết hạn / đã dùng xong. Chạy sau khi chuỗi hành động gốc kết thúc để không sửa danh sách giữa chừng.
    private void ExpirePerks()
    {
        foreach (Perk perk in perks.ToArray())
            if (perk.ApplyPendingTicks()) RemovePerk(perk);
    }

    // Lá bài / effect thêm perk: mỗi mục tiêu nhận một Perk riêng.
    // Mục tiêu là Hero -> perk của Hero (như cũ). Mục tiêu khác -> perk thuộc về Enemy đó.
    private IEnumerator AddPerkPerformer(AddPerkGA ga)
    {
        if (ga.PerkData == null) yield break;
        foreach (CombatantView target in ga.Targets)
        {
            if (target == null || target.CurrentHealth <= 0) continue;
            CombatantView owner = target == HeroSystem.Instance.HeroView ? null : target;
            if (!ga.AllowDuplicate)
            {
                Perk existing = FindPerk(owner, ga.PerkData);
                if (existing != null)
                {
                    // Đã có perk này: làm mới thời hạn thay vì thêm bản thứ hai
                    existing.RefreshDuration(ga.DurationOverride);
                    continue;
                }
            }
            AddPerk(new Perk(ga.PerkData, owner, ga.DurationOverride));
            yield return null;
        }
    }

    private Perk FindPerk(CombatantView owner, PerkData data)
    {
        return perks.Find(p => p.Data == data && p.OwnerView == owner && p.HasOwner == (owner != null));
    }

    public void AddPerk(Perk perk)
    {
        perks.Add(perk);
        if (perk.HasOwner) perk.OwnerView.AddPerkIcon(perk);   // perk của Enemy: icon hiện trên Enemy đó
        else if (perksUI != null) perksUI.AddPerkUI(perk);      // perk của Hero: UI như cũ
        perk.OnAdd();
    }

    public void RemovePerk(Perk perk)
    {
        if (!perks.Remove(perk)) return;
        perk.MarkExpired();
        if (perk.HasOwner) { if (perk.OwnerView != null) perk.OwnerView.RemovePerkIcon(perk); }
        else if (perksUI != null) perksUI.RemovePerkUI(perk);
        perk.OnRemove();
    }

    // Gỡ toàn bộ perk của một Enemy (gọi khi Enemy chết)
    public void RemovePerksOf(CombatantView owner)
    {
        if (owner == null) return;
        foreach (Perk perk in perks.FindAll(p => p.OwnerView == owner))
            RemovePerk(perk);
    }
}
