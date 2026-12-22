using System;
using System.Security.Cryptography;

namespace SlotGame
{
    /// <summary>
    /// Pure game rules with no Unity dependency, so that anyone can test them in isolation.
    /// </summary>
    public static class SlotMath
    {
        public const int Seven = 0, Cherry = 1, Bell = 2, Bar = 3;

        // Every reel uses this strip. A stop position is uniform, so the number of
        // copies of a symbol sets its weight: Cherry 4, Bell 3, BAR 2, Seven 1.
        public static readonly int[] Strip =
        {
            Cherry, Bell, Bar, Cherry, Bell, Seven, Cherry, Bell, Cherry, Bar
        };

        /// <summary>Returns a uniform integer in [0, maxExclusive).</summary>
        public static int RandomIndex(RandomNumberGenerator rng, int maxExclusive)
        {
            if (maxExclusive <= 0) throw new ArgumentOutOfRangeException(nameof(maxExclusive));

            // Rejection sampling: discard the uneven tail to avoid modulo bias.
            uint range = (uint)maxExclusive;
            uint limit = uint.MaxValue - uint.MaxValue % range;
            var bytes = new byte[4];
            uint value;
            do
            {
                rng.GetBytes(bytes);
                value = BitConverter.ToUInt32(bytes, 0);
            } while (value >= limit);

            return (int)(value % range);
        }

        /// <summary>Returns the coins won. A win needs the same symbol on every reel.</summary>
        public static int Payout(int[] symbols, int[] multipliers, int bet)
        {
            for (int i = 1; i < symbols.Length; i++)
                if (symbols[i] != symbols[0]) return 0;

            return bet * multipliers[symbols[0]];
        }
    }
}
