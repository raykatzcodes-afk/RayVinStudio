namespace GravityDebt.World
{
    public static class DistrictNames
    {
        static readonly string[] Moods =
        { "Loose", "Owed", "Lapsed", "Tilted", "Unmoored", "Hollow", "Borrowed", "Slack", "Overdue", "Drifting", "Unpaid", "Leaning" };
        static readonly string[] Parts =
        { "Cornice", "Gable", "Tithe", "Plumbline", "Lantern", "Mortar", "Keystone", "Parapet", "Buttress", "Ballast", "Tallow", "Lintel" };
        static readonly string[] Places =
        { "Row", "Steps", "Quarter", "Terrace", "Reach", "Yard", "Shelf", "Narrows", "Rise", "Court" };

        public static string Make(System.Random rng) =>
            Moods[rng.Next(Moods.Length)] + " " + Parts[rng.Next(Parts.Length)] + " " + Places[rng.Next(Places.Length)];
    }
}
