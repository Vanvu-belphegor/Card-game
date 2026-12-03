using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Data/Enemy")]
public class EnemyData : ScriptableObject, ICombatantVisual
{
    [field: SerializeField] public Sprite Image { get; private set; }
    [field: SerializeField] public int Health { get; private set; }
    [field: SerializeField] public int AttackPower { get; private set; }
    [field: SerializeField, Min(0), Tooltip("Chiều cao hiển thị (Unity units) của nhân vật. 0 = giữ Scale hiện tại trên prefab.")] public float VisualHeight { get; private set; }
    [field: SerializeField, Tooltip("Độ lệch chân so với pivot (units, trước khi scale). Dùng nút Đo chân trong Tools/Canh nhân vật.")] public float VisualFootY { get; private set; }

    [field: SerializeField, InspectorName("Hồ sơ hoạt ảnh"), Tooltip("Bộ hoạt ảnh riêng của nhân vật. Để trống để dùng cách hiển thị cũ.")] public CombatantAnimationProfile AnimationProfile { get; private set; }

    [field: SerializeField, InspectorName("Danh sách chiêu")] public List<MoveSlot> Moves { get; private set; } = new();
    [field: SerializeField, InspectorName("Kiểu chọn chiêu")] public EnemyPattern Pattern { get; private set; }
    [field: SerializeField, InspectorName("Chiêu mở màn")] public EnemyMoveData OpeningMove { get; private set; }
    [field: SerializeField, Min(1), InspectorName("Giới hạn lặp liên tiếp")] public int MaxRepeat { get; private set; } = 2;

    [Tooltip("Perk Enemy có từ đầu trận")]
    [field: SerializeField] public List<PerkData> Perks { get; private set; } = new();
}
