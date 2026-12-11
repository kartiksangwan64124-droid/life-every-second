using System;

namespace LifeEverySecond.Simulation.Core
{
    /// <summary>
    /// Seeded XorShift32 PRNG whose state can be saved and restored deterministically.
    /// </summary>
    public sealed class DeterministicRng
    {
        private uint _state;

        public uint State
        {
            get { return _state; }
        }

        public DeterministicRng(int seed)
        {
            _state = seed == 0 ? 2463534242u : unchecked((uint)seed);
            if (_state == 0) _state = 2463534242u;
        }

        public DeterministicRng(uint rawState)
        {
            _state = rawState == 0 ? 2463534242u : rawState;
        }

        public uint NextUInt()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x == 0 ? 2463534242u : x;
            return _state;
        }

        public float NextFloat()
        {
            return (NextUInt() & 0x00FFFFFFu) / 16777216.0f;
        }

        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            uint span = (uint)(maxExclusive - minInclusive);
            return minInclusive + (int)(NextUInt() % span);
        }

        public float RangeFloat(float minInclusive, float maxInclusive)
        {
            return minInclusive + (maxInclusive - minInclusive) * NextFloat();
        }

        public bool Chance(float probability01)
        {
            if (probability01 <= 0f) return false;
            if (probability01 >= 1f) return true;
            return NextFloat() < probability01;
        }
    }
}
