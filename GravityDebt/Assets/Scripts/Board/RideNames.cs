using GravityDebt.Core;

namespace GravityDebt.Board
{
    /// <summary>What BMX and Moonboard riders call each trick. For the screen only: scoring always goes by the skate name.</summary>
    public static class RideNames
    {
        // Longer names first, so that none is caught by a shorter one inside it.
        static readonly string[,] Bmx =
        {
            { "Double Kickflip", "Double Tailwhip" }, { "Double Heelflip", "Opposite Double Tailwhip" },
            { "Varial Kickflip", "Tailwhip Barspin" }, { "Varial Heelflip", "Opposite Tailwhip Barspin" },
            { "Inward Heelflip", "Opposite Tailwhip Reverse Barspin" }, { "360 Heelflip", "Opposite Tailwhip Double Barspin" },
            { "360 Flip", "Tailwhip Double Barspin" }, { "Hardflip", "Tailwhip Reverse Barspin" },
            { "Kickflip", "Tailwhip" }, { "Heelflip", "Opposite Tailwhip" }, { "Impossible", "Bike Flip" },
            { "Frontside 360 Shove-it", "Opposite Double Barspin" }, { "Frontside Shove-it", "Opposite Barspin" }, { "Shove-it", "Barspin" },
            { "Indy Grab", "No Hander" }, { "Melon Grab", "X-up" }, { "Nose Grab", "Superman" }, { "Tail Grab", "Toboggan" },
            { "Mute Grab", "One Hander" }, { "Stalefish Grab", "Tabletop" },
            { "Boardslide", "Sprocket Slide" }, { "Lipslide", "Reverse Sprocket Slide" }, { "Noseslide", "Front Tyre Slide" },
            { "Tailslide", "Back Tyre Slide" }, { "Nosegrind", "Front Peg Grind" }, { "50-50", "Double Peg Grind" }, { "5-0", "Back Peg Grind" },
            { "Nollie", "Nose Hop" }, { "Ollie", "Bunny Hop" }
        };

        static readonly string[,] Moon =
        {
            { "Double Kickflip", "Double Moon Flip" }, { "Double Heelflip", "Reverse Double Moon Flip" },
            { "Varial Kickflip", "Crescent Chain" }, { "Varial Heelflip", "Reverse Crescent Chain" },
            { "Inward Heelflip", "Inner Crescent" }, { "360 Heelflip", "Reverse Eclipse" }, { "360 Flip", "Eclipse" }, { "Hardflip", "Hard Crescent" },
            { "Kickflip", "Moon Flip" }, { "Heelflip", "Reverse Moon Flip" }, { "Impossible", "Full Moon" },
            { "Frontside 360 Shove-it", "Double Counter-Orbit" }, { "Frontside Shove-it", "Counter-Orbit" }, { "Shove-it", "Orbit Spin" },
            { "Indy Grab", "Flux Grab" }, { "Melon Grab", "Comet Grab" }, { "Nose Grab", "Nose Drift" }, { "Tail Grab", "Tail Drift" },
            { "Mute Grab", "Quiet Grab" }, { "Stalefish Grab", "Dark Side Grab" },
            { "Boardslide", "Rail Orbit" }, { "Lipslide", "Far Orbit" }, { "Noseslide", "Nose Orbit" }, { "Tailslide", "Tail Orbit" },
            { "Nosegrind", "Nose Glide" }, { "50-50", "Twin Rail Glide" }, { "5-0", "Tail Glide" },
            { "Nollie", "Nose Lift" }, { "Ollie", "Lift-Off" }
        };

        public static string Show(string name, RiderClass rider)
        {
            if (string.IsNullOrEmpty(name) || rider == RiderClass.Skater) return name;
            string[,] words = rider == RiderClass.BMX ? Bmx : Moon;
            // Marks first and words after, so that a new name is never translated again.
            for (int i = 0; i < words.GetLength(0); i++) name = name.Replace(words[i, 0], ((char)(0xE000 + i)).ToString());
            for (int i = 0; i < words.GetLength(0); i++) name = name.Replace(((char)(0xE000 + i)).ToString(), words[i, 1]);
            return name;
        }
    }
}
