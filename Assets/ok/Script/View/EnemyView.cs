using TMPro;
using UnityEngine;

public class EnemyView : CombatantView
{
    [SerializeField] private TMP_Text attackText;
    [SerializeField, InspectorName("Hiển thị ý định")] private EnemyIntentView intentView;
    public EnemyBrain Brain { get; private set; }
    public int AttackPower { get; set; }
    public void Setup(EnemyData enemyData) => Setup(new EnemySpawnConfig(enemyData));
    public void Setup(EnemySpawnConfig config)
    {
        EnemyData enemyData = config.Enemy;
        AttackPower = config.ResolveAttack();
        UpdateAttackText();
        SetupBase(config.ResolveHealth(), enemyData.Image);
        SetupAnimation(enemyData.AnimationProfile);
        if (Brain != null) { Brain.IntentChanged -= RefreshIntent; Brain.Dispose(); }
        Brain = new EnemyBrain(enemyData);
        if (intentView == null) intentView = GetComponentInChildren<EnemyIntentView>(true);
        if (intentView == null) intentView = EnemyIntentView.Create(this, IntentAnchorLocal, CharacterRenderer, attackText);
        if (intentView != null) { intentView.Hide(); if (attackText != null) attackText.enabled = false; }
        Brain.IntentChanged += RefreshIntent;
        // Died phát một lần; chỉ đăng ký cho chính view, không đăng ký RootPerformFinished ở đây.
        Died -= HandleDied;
        Died += HandleDied;
        if (config.StartingArmor > 0) AddStatusEffect(StatusEffectType.ARMOR, config.StartingArmor);
        if (PerkSystem.Instance == null) return;
        if (enemyData.Perks != null)
            foreach (PerkData perkData in enemyData.Perks)
                if (perkData != null) PerkSystem.Instance.AddPerk(new Perk(perkData, this));
        foreach (PerkData perkData in config.ExtraPerks)
            if (perkData != null) PerkSystem.Instance.AddPerk(new Perk(perkData, this));
    }
    public void RefreshIntent()
    {
        if (intentView == null) return;
        if (IsDead || Brain == null || !Brain.HasPlan) { intentView.Hide(); return; }
        var move = Brain.CurrentMove;
        var hero = HeroSystem.Instance != null ? HeroSystem.Instance.HeroView : null;
        if (move == null || hero == null || hero.IsDead) { intentView.Hide(); return; }
        if (IsStunned) { intentView.ShowStatus("STUN", new Color(1f, 0.9f, 0.35f)); return; }
        if (IsSilenced && move.HitCount > 0) { intentView.ShowStatus("SILENT", new Color(0.75f, 0.6f, 1f)); return; }
        int damage = DamageSystem.CalculateDamage(EnemyMoveData.BaseDamage(AttackPower, move.Multiplier), this, hero, true);
        intentView.Show(move, damage);
    }
    private void HandleDied(CombatantView who) { if (who == this && intentView != null) intentView.Hide(); }
    private void OnDestroy()
    {
        Died -= HandleDied;
        if (Brain != null) { Brain.IntentChanged -= RefreshIntent; Brain.Dispose(); Brain = null; }
    }
    private void UpdateAttackText() { if (attackText != null) attackText.text = "ATK: " + AttackPower; }
}
