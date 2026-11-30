// Kết quả hoàn chỉnh của một trận, được GameFlowSystem dựng MỘT LẦN rồi mới thông báo cho mọi hệ thống
// (lưu sao, Victory/Defeat UI...). UI đọc số liệu từ đây, không tự tính lại và không phụ thuộc thứ tự sự kiện.
public class BattleResult
{
    public bool IsVictory { get; set; }

    // 0 = trận không đi qua LevelSelect (chơi thẳng scene trận)
    public int LevelId { get; set; }

    // 0 khi thua; 1-3 khi thắng
    public int Stars { get; set; }
    public int PreviousBestStars { get; set; }
    public bool IsNewBestStars => IsVictory && Stars > PreviousBestStars;

    public int HeroHealth { get; set; }
    public int HeroMaxHealth { get; set; }
    public float HealthPercent => HeroMaxHealth > 0 ? (float)HeroHealth / HeroMaxHealth : 0f;

    // Số lượt người chơi đã chơi trong trận
    public int TurnsPlayed { get; set; }

    // Có màn kế tiếp để chơi (UI dùng để hiện nút "Màn tiếp"). Thắng màn này thì màn kế tiếp chắc chắn đã mở.
    public bool CanPlayNextLevel => IsVictory && LevelId > 0 && LevelId < LevelSession.LevelCount;
}
