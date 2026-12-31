namespace GravityDebt.Hazards
{
    /// <summary>Small repeatable random source, the same on every machine and Unity version.</summary>
    public struct HazardRandom
    {
        uint state;

        public HazardRandom(int seed)
        {
            uint s = (uint)seed * 2654435761u + 0x9E3779B9u;
            s ^= s >> 15;
            state = s == 0 ? 1u : s;
            NextBits();
        }

        uint NextBits()
        {
            if (state == 0) state = 1;
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state;
        }

        /// <summary>0 up to but not including 1.</summary>
        public float Value() => (NextBits() >> 8) / 16777216f;
        public float Range(float min, float max) => min + (max - min) * Value();
        public int Index(int count) => (int)(Value() * count);
        public float Sign() => Value() < 0.5f ? -1f : 1f;
        public int Seed() => (int)(NextBits() >> 1);

        /// <summary>string.GetHashCode differs between runtimes, so names use this.</summary>
        public static int Hash(string text)
        {
            uint h = 2166136261u;
            if (text != null) foreach (char c in text) h = (h ^ c) * 16777619u;
            return (int)(h >> 1);
        }
    }
}
