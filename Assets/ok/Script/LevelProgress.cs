using UnityEngine;

// Lưu tiến độ các màn chơi bằng PlayerPrefs (giống EP40: mỗi màn một key chứa số sao 0-3).
// Quy tắc mở khóa: màn 1 luôn mở; màn N mở khi màn N-1 đã được ít nhất 1 sao.
public static class LevelProgress
{
    public const int MaxStars = 3;
    private const string KeyPrefix = "Level.Stars.";

    // Tỉ lệ máu Hero còn lại khi thắng -> số sao. Sửa tại đây nếu muốn khó/dễ hơn.
    private const float ThreeStarHealth = 0.70f;
    private const float TwoStarHealth = 0.40f;

    public static int GetStars(int level) => PlayerPrefs.GetInt(KeyPrefix + level, 0);

    public static bool IsUnlocked(int level) => level <= 1 || GetStars(level - 1) > 0;

    // Chỉ ghi khi tốt hơn kỷ lục cũ.
    public static void SaveStars(int level, int stars)
    {
        stars = Mathf.Clamp(stars, 0, MaxStars);
        if (stars <= GetStars(level)) return;
        PlayerPrefs.SetInt(KeyPrefix + level, stars);
        PlayerPrefs.Save();
    }

    public static int StarsFromHealth(int currentHealth, int maxHealth)
    {
        if (maxHealth <= 0) return 1;
        float ratio = (float)currentHealth / maxHealth;
        if (ratio >= ThreeStarHealth) return 3;
        if (ratio >= TwoStarHealth) return 2;
        return 1;   // thắng là luôn có ít nhất 1 sao (để mở màn kế tiếp)
    }

    public static int TotalStars(int levelCount)
    {
        int sum = 0;
        for (int i = 1; i <= levelCount; i++) sum += GetStars(i);
        return sum;
    }

    public static void ResetAll(int levelCount = 100)
    {
        for (int i = 1; i <= levelCount; i++) PlayerPrefs.DeleteKey(KeyPrefix + i);
        PlayerPrefs.Save();
    }
}
