namespace DTTR.Game
{
    /// <summary>
    /// Small deterministic RNG (xorshift32). Same seed gives the same sequence on every
    /// device and Unity version, which the daily challenge relies on.
    /// </summary>
    public sealed class XorShiftRandom
    {
        uint _state;

        public XorShiftRandom(uint seed) { Reset(seed); }

        public void Reset(uint seed)
        {
            _state = Scramble(seed);
            if (_state == 0) _state = 0x9E3779B9u;
        }

        public uint NextUInt()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        /// <summary>Uniform float in [0, 1).</summary>
        public float NextFloat() => (NextUInt() >> 8) * (1f / 16777216f);

        /// <summary>Uniform float in [min, max).</summary>
        public float Range(float min, float max) => min + (max - min) * NextFloat();

        /// <summary>Seed for a calendar day, from yyyyMMdd.</summary>
        public static uint SeedForDate(int year, int month, int day) =>
            (uint)(year * 10000 + month * 100 + day);

        // Spreads nearby seeds (e.g. consecutive dates) far apart.
        static uint Scramble(uint z)
        {
            z += 0x9E3779B9u;
            z = (z ^ (z >> 16)) * 0x85EBCA6Bu;
            z = (z ^ (z >> 13)) * 0xC2B2AE35u;
            return z ^ (z >> 16);
        }
    }
}
