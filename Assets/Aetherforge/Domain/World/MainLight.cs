namespace Aetherforge.Domain.World
{
    public enum MainLightSource { Sun, Moon }

    /// <summary>
    /// Which directional light is the main one, casting the shadows (phase 1.6G). Only one at a time: the sun by day,
    /// the moon by night, handed over below the horizon with a margin so that a sun lingering at dusk never makes the
    /// main light flicker between the two.
    /// </summary>
    public static class MainLight
    {
        public const float ToMoonBelow = -4f, ToSunAbove = -1.5f;

        public static MainLightSource Choose(float sunElevation, MainLightSource current)
        {
            if (current == MainLightSource.Sun) return sunElevation < ToMoonBelow ? MainLightSource.Moon : MainLightSource.Sun;
            return sunElevation > ToSunAbove ? MainLightSource.Sun : MainLightSource.Moon;
        }
    }
}
