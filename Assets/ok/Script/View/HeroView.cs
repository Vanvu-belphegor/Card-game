public class HeroView : CombatantView
{
    public void Setup(HeroData heroData)
    {
        SetupBase(heroData.Health, heroData.Image, heroData, heroData.AnimationProfile);
        SetupAnimation(heroData.AnimationProfile);
    }
}
