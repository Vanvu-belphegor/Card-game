using UnityEngine;

// Dùng chung cho runtime và cửa sổ Editor để hai bên tính ra cùng một kết quả.
public static class CombatantVisualMath
{
    // Frame Idle là chuẩn cho mọi tính toán; không có hồ sơ thì dùng sprite gốc.
    public static Sprite ReferenceSprite(CombatantAnimationProfile profile, Sprite fallback)
    {
        if (profile != null && profile.TryGet(CombatantAnimationNames.Idle, out var idle)) return idle.Frames[0];
        return fallback;
    }

    // Trả về 0 nếu chưa đặt chiều cao, nghĩa là giữ nguyên Scale trên prefab.
    public static float ScaleFor(float targetHeight, Sprite reference)
    {
        if (targetHeight <= 0f || reference == null) return 0f;
        float h = reference.bounds.size.y;
        return h <= 0.0001f ? 0f : targetHeight / h;
    }
}

// Dữ liệu nhân vật cung cấp chiều cao và độ lệch chân. Cho phép đọc lại khi đang Play.
public interface ICombatantVisual
{
    float VisualHeight { get; }
    float VisualFootY { get; }
}
