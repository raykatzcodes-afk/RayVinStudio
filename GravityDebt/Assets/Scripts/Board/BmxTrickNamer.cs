namespace GravityDebt.Board
{
    /// <summary>Maps the shared trick inputs onto an original BMX vocabulary.</summary>
    public static class BmxTrickNamer
    {
        public static string Translate(string skateboardName)
        {
            if (string.IsNullOrEmpty(skateboardName)) return skateboardName;
            return skateboardName
                .Replace("Frontside Shove-it", "Opposite Barspin")
                .Replace("Varial Kickflip", "Tailwhip to Barspin")
                .Replace("Varial Heelflip", "Opposite Tailwhip to Barspin")
                .Replace("Kickflip", "Tailwhip")
                .Replace("Heelflip", "Opposite Tailwhip")
                .Replace("Shove-it", "Barspin")
                .Replace("Indy Grab", "No Hander")
                .Replace("Melon Grab", "X-up")
                .Replace("Nose Grab", "Superman")
                .Replace("Tail Grab", "Toboggan")
                .Replace("Boardslide", "Peg Slide")
                .Replace("Nosegrind", "Nose Manual")
                .Replace("5-0", "5-0 Grind")
                .Replace("50-50", "Double Peg Grind")
                .Replace("Ollie", "Bunny Hop");
        }
    }
}
