using System;
using System.Collections.Generic;
using UnityEngine;

// Cấu hình MỘT địch trong MỘT màn. EnemyData gốc không bao giờ bị sửa:
// chỉ cần một EnemyData "Goblin", màn 1 dùng 30 máu, màn 5 dùng 50 máu + giáp + perk riêng.
[Serializable]
public class EnemySpawnConfig
{
    [SerializeField] private EnemyData enemy;

    [Tooltip("Bật để thay máu gốc của EnemyData")]
    [SerializeField] private bool overrideHealth;
    [SerializeField, Min(1)] private int health = 30;

    [Tooltip("Bật để thay sát thương gốc của EnemyData")]
    [SerializeField] private bool overrideAttack;
    [SerializeField, Min(0)] private int attack = 5;

    [Tooltip("Số giáp có sẵn đầu trận")]
    [SerializeField, Min(0)] private int startingArmor;

    [Tooltip("Perk thêm cho địch này (cộng vào perk mặc định của EnemyData)")]
    [SerializeField] private List<PerkData> extraPerks = new();

    public EnemySpawnConfig() { }
    public EnemySpawnConfig(EnemyData enemy) { this.enemy = enemy; }

    public EnemyData Enemy => enemy;
    public int StartingArmor => startingArmor;
    public List<PerkData> ExtraPerks => extraPerks ?? (extraPerks = new List<PerkData>());

    public int ResolveHealth() => overrideHealth ? Mathf.Max(1, health) : enemy.Health;
    public int ResolveAttack() => overrideAttack ? Mathf.Max(0, attack) : enemy.AttackPower;
}
