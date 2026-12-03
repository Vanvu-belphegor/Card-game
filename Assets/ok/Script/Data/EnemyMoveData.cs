using System;
using System.Collections.Generic;
using SerializeReferenceEditor;
using UnityEngine;

public enum EnemyIntentType
{
    [InspectorName("Tấn công")] Attack = 0, [InspectorName("Phòng thủ")] Defend = 1,
    [InspectorName("Tăng sức mạnh")] Buff = 2, [InspectorName("Gây bất lợi")] Debuff = 3,
    [InspectorName("Tích lực")] Charge = 4, [InspectorName("Đặc biệt")] Special = 5
}
public enum MoveTarget
{
    [InspectorName("Người chơi (Hero)")] Hero = 0, [InspectorName("Bản thân (Self)")] Self = 1,
    [InspectorName("Cả đội địch (AllAllies)")] AllAllies = 2
}
public enum EnemyPattern
{
    [InspectorName("Tuần tự")] Sequence = 0, [InspectorName("Ngẫu nhiên theo trọng số")] WeightedRandom = 1
}

[Serializable] public class MoveStep
{
    [InspectorName("Mục tiêu")] public MoveTarget Target;
    [SerializeReference, SR, InspectorName("Hiệu ứng")] public Effect Effect;
}
[Serializable] public class MoveSlot
{
    [InspectorName("Chiêu")] public EnemyMoveData Move;
    [Min(1), InspectorName("Trọng số")] public int Weight = 1;
}

[CreateAssetMenu(menuName = "Data/Enemy Move")]
public class EnemyMoveData : ScriptableObject
{
    [InspectorName("Tên hiển thị")] public string DisplayName;
    [InspectorName("Biểu tượng")] public Sprite Icon;
    [InspectorName("Loại ý định")] public EnemyIntentType IntentType;
    [Min(0), InspectorName("Số nhát đánh")] public int Hits = 1;
    [Min(0), InspectorName("Hệ số sát thương")] public float DamageMultiplier = 1f;
    [Min(0), InspectorName("Hút máu (%)"), Tooltip("Hồi lại % lượng máu thực sự làm Hero mất ở mỗi nhát đánh (giáp chặn thì không hút). 0 = không hút")] public int LifestealPercent;
    [InspectorName("Các bước hiệu ứng")] public List<MoveStep> Steps = new();
    [InspectorName("Tên hoạt ảnh"), Tooltip("Để trống: Attack nếu có đánh, Skill nếu không đánh. Tên phải khớp hồ sơ hoạt ảnh.")] public string AnimationName;
    [InspectorName("Hiệu ứng trước đòn đánh")] public bool EffectsFirst = true;
    public string Label => string.IsNullOrWhiteSpace(DisplayName) ? name : DisplayName;
    public int HitCount => Mathf.Max(0, Hits);
    public float Multiplier => SafeMultiplier(DamageMultiplier);
    private static float SafeMultiplier(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 1f : Mathf.Max(0f, value);
    public static int BaseDamage(int attackPower, float multiplier) => Mathf.RoundToInt(attackPower * SafeMultiplier(multiplier));
    public string ResolvedAnimation => string.IsNullOrWhiteSpace(AnimationName) ? (HitCount > 0 ? "Attack" : "Skill") : AnimationName.Trim();
}
