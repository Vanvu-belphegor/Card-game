using TMPro;
using UnityEngine;

public class EnemyView : CombatantView
{
    [SerializeField] private TMP_Text attackText;
    public int AttackPower { get; set; }
    // Dùng giá trị gốc của EnemyData (không override)
    public void Setup(EnemyData enemyData) => Setup(new EnemySpawnConfig(enemyData));

    // Dùng cấu hình riêng của màn (override máu / sát thương, giáp đầu trận, perk thêm). EnemyData gốc không bị sửa.
    public void Setup(EnemySpawnConfig config)
    {
        EnemyData enemyData = config.Enemy;
        AttackPower = config.ResolveAttack();
        UpdateAttackText();
        SetupBase(config.ResolveHealth(), enemyData.Image);

        if (config.StartingArmor > 0) AddStatusEffect(StatusEffectType.ARMOR, config.StartingArmor);

        if (PerkSystem.Instance == null) return;
        // Perk khởi đầu của Enemy này + perk thêm theo màn
        if (enemyData.Perks != null)
            foreach (PerkData perkData in enemyData.Perks)
                if (perkData != null) PerkSystem.Instance.AddPerk(new Perk(perkData, this));
        foreach (PerkData perkData in config.ExtraPerks)
            if (perkData != null) PerkSystem.Instance.AddPerk(new Perk(perkData, this));
    }
    private void UpdateAttackText()
    {
        attackText.text = "ATK: " + AttackPower;
    }
}