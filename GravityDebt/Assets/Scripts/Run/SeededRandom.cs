namespace GravityDebt.Run
{
    /// <summary>SplitMix64. System.Random's sequence is not promised to stay the same between runtimes.</summary>
    internal sealed class SeededRandom
    {
        ulong state;

        public SeededRandom(int seed, int stream)
        {
            state = unchecked(((ulong)(uint)seed << 32) | (uint)stream);
            NextBits();
        }

        ulong NextBits()
        {
            unchecked
            {
                state += 0x9E3779B97F4A7C15UL;
                ulong z = state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        public int Next(int exclusiveMax) => (int)(NextBits() % (ulong)exclusiveMax);

        /// <summary>0 inclusive to 1 exclusive.</summary>
        public float NextFloat() => (NextBits() >> 40) / 16777216f;
    }
}
