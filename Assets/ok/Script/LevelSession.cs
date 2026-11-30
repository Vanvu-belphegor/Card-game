using UnityEngine;

// Nhớ "đang chơi màn nào" khi chuyển từ scene LevelSelect sang scene trận đấu.
// Muốn mỗi màn có địch / bộ bài riêng: trong scene trận đấu đọc LevelSession.CurrentLevel (1, 2, 3...).
public static class LevelSession
{
    public static int CurrentLevel { get; set; }   // 0 = không đi qua LevelSelect (chơi thẳng scene trận)
    public static int LevelCount { get; set; }
    public static int LastStars { get; set; }      // số sao của trận vừa thắng

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnStart()
    {
        CurrentLevel = 0;
        LevelCount = 0;
        LastStars = 0;
    }
}
