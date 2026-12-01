using UnityEngine;

// Nhớ "đang chơi màn nào" khi chuyển từ scene LevelSelect sang scene trận đấu.
// Muốn mỗi màn có địch / bộ bài riêng: trong scene trận đấu đọc LevelSession.CurrentLevel (1, 2, 3...).
public static class LevelSession
{
    public static int CurrentLevel { get; set; }   // 0 = không đi qua LevelSelect (chơi thẳng scene trận)
    public static int LevelCount { get; set; }
    public static int LastStars { get; set; }      // số sao của trận vừa thắng

    // Dữ liệu của màn đang chơi (null nếu chơi thẳng scene trận, chưa có LevelDatabase, hoặc màn chưa có dữ liệu)
    public static LevelData CurrentData
    {
        get
        {
            if (CurrentLevel <= 0) return null;
            LevelDatabase db = LevelDatabase.Load();
            return db != null ? db.Get(CurrentLevel) : null;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnStart()
    {
        CurrentLevel = 0;
        LevelCount = 0;
        LastStars = 0;
    }
}
