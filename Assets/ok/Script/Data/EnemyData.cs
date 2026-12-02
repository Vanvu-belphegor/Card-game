using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Enemy")]
public class EnemyData : ScriptableObject
{
    [field: SerializeField] public Sprite Image { get; private set; }
    [field: SerializeField] public int Health { get; private set; }
    [field: SerializeField] public int AttackPower { get; private set; }
    [field: SerializeField, InspectorName("Hồ sơ hoạt ảnh"), Tooltip("Bộ hoạt ảnh riêng của nhân vật. Để trống để dùng cách hiển thị cũ.")] public CombatantAnimationProfile AnimationProfile { get; private set; }

    [field: SerializeField, InspectorName("Danh sách chiêu")] public List<MoveSlot> Moves { get; private set; } = new();
    [field: SerializeField, InspectorName("Kiểu chọn chiêu")] public EnemyPattern Pattern { get; private set; }
    [field: SerializeField, InspectorName("Chiêu mở màn")] public EnemyMoveData OpeningMove { get; private set; }
    [field: SerializeField, Min(1), InspectorName("Giới hạn lặp liên tiếp")] public int MaxRepeat { get; private set; } = 2;

    [Tooltip("Perk Enemy có từ đầu trận")]
    [field: SerializeField] public List<PerkData> Perks { get; private set; } = new();
}
