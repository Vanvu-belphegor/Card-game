// Luật "lá này có được chơi lúc này không". Một chỗ duy nhất, CardView hỏi ở đây.
// Chưa tính mana (ManaSystem lo) và chưa tính lượt (Interactions lo).
public static class PlayRules
{
    public static bool CanPlay(Card card)
    {
        if (card == null) return false;
        HeroView hero = HeroSystem.Instance != null ? HeroSystem.Instance.HeroView : null;
        if (hero == null) return true;

        // Câm lặng: không chơi được lá Tấn công. (Choáng không cần kiểm tra ở đây: lượt bị bỏ tự động.)
        if (hero.IsSilenced && card.Type == CardType.Attack) return false;
        return true;
    }
}
