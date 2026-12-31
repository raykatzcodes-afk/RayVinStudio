namespace GravityDebt.Board
{
    /// <summary>Names the same readable flick/rotation inputs as original moonboard maneuvers.</summary>
    public static class MoonboardTrickNamer
    {
        public static string Translate(string skateboardName)
        {
            if (string.IsNullOrEmpty(skateboardName)) return skateboardName;
            return skateboardName
                .Replace("Frontside Shove-it", "Counter-Orbit")
                .Replace("Varial Kickflip", "Crescent Chain")
                .Replace("Varial Heelflip", "Reverse Crescent Chain")
                .Replace("Kickflip", "Moon Flip")
                .Replace("Heelflip", "Reverse Moon Flip")
                .Replace("Shove-it", "Orbit Spin")
                .Replace("Indy Grab", "Flux Grab")
                .Replace("Melon Grab", "Comet Grab")
                .Replace("Nose Grab", "Nose Drift")
                .Replace("Tail Grab", "Tail Drift")
                .Replace("Boardslide", "Rail Orbit")
                .Replace("Nosegrind", "Nose Glide")
                .Replace("5-0", "Tail Glide")
                .Replace("50-50", "Twin Rail Glide")
                .Replace("Ollie", "Lift-Off");
        }
    }
}
