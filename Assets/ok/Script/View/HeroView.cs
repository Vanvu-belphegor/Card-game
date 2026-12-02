public class HeroView : CombatantView
{
    public void Setup(HeroData heroData)
    {
        SetupBase(heroData.Health, heroData.Image);
        SetupAnimation(heroData.AnimationProfile);
    }
}
