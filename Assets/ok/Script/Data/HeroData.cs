using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Hero")]
public class HeroData : ScriptableObject
{
    [field: SerializeField] public Sprite Image { get; private set; }
    [field: SerializeField] public int Health { get; private set; }
    [field: SerializeField] public List<CardData> Deck { get; private set; }
    [field: SerializeField, InspectorName("Hồ sơ hoạt ảnh"), Tooltip("Bộ hoạt ảnh riêng của nhân vật. Để trống để dùng cách hiển thị cũ.")] public CombatantAnimationProfile AnimationProfile { get; private set; }

    [Tooltip("Perk Hero có từ đầu trận")]
    [field: SerializeField] public List<PerkData> Perks { get; private set; } = new();
}
