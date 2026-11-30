using System;
using Hourglass.Core.Board;

namespace Hourglass.Core.Solver
{
    /// <summary>
    /// The board rules on glasses packed into 32-bit codes (<see cref="SandBoard.EncodeGlass"/>), for the solver: the
    /// same rules as <see cref="SandBoard"/> (CanPour, Pour, CanFlip, Flip, IsSolved) without allocating. The shipped
    /// levels' stored minimums, the replay tests and <c>PackedRulesTests</c> keep the two in step.
    /// </summary>
    internal static class PackedRules
    {
        private const uint CountMask = 0x7u << 24;
        private const uint FlipBit = 1u << 27;
        private const uint CellsMask = 0xFFFFFFu;

        public static int Count(uint code) => (int)((code >> 24) & 0x7);

        public static bool IsSolved(uint[] codes, int capacity)
        {
            foreach (uint code in codes)
            {
                if (Count(code) != 0 && !IsComplete(code, capacity))
                {
                    return false;
                }
            }

            return true;
        }

        public static bool CanPour(uint[] codes, int from, int to, int capacity, bool slideUnder)
        {
            if (from == to)
            {
                return false;
            }

            uint source = codes[from];
            uint target = codes[to];
            int targetCount = Count(target);
            if (Count(source) == 0 || targetCount == capacity || IsComplete(source, capacity))
            {
                return false;
            }

            int color = Top(source);
            if (!slideUnder)
            {
                return targetCount == 0 || Top(target) == color;
            }

            // Same landing rule as SandBoard.CanPour: rest on the floor or on the run's own colour.
            int density = Materials.Density(color);
            int landing = 0;
            while (landing < targetCount && Materials.Density(ColorAt(target, landing)) >= density)
            {
                landing++;
            }

            return landing == 0 || ColorAt(target, landing - 1) == color;
        }

        public static void Pour(uint[] codes, int from, int to, int capacity, byte[] cells)
        {
            uint source = codes[from];
            uint target = codes[to];
            int sourceCount = Count(source);
            int targetCount = Count(target);
            int amount = Math.Min(TopRun(source), capacity - targetCount);
            uint color = (uint)Top(source);

            for (int i = 0; i < amount; i++)
            {
                source &= ~(0xFu << (4 * (sourceCount - 1 - i)));
                target |= color << (4 * (targetCount + i));
            }

            codes[from] = (source & ~CountMask) | ((uint)(sourceCount - amount) << 24);
            codes[to] = Settle((target & ~CountMask) | ((uint)(targetCount + amount) << 24), cells);
        }

        public static bool CanFlip(uint code, byte[] cells) => (code & FlipBit) != 0 && Count(code) >= 2 && Flip(code, cells) != code;

        public static uint Flip(uint code, byte[] cells)
        {
            int count = Count(code);
            uint flipped = code & ~CellsMask;
            for (int i = 0; i < count; i++)
            {
                flipped |= (uint)ColorAt(code, i) << (4 * (count - 1 - i));
            }

            return Settle(flipped, cells); // liquids float back up
        }

        public static int PackMove(MoveKind kind, int from, int to) => ((int)kind << 16) | (from << 8) | to;

        public static Move UnpackMove(int packed)
        {
            var kind = (MoveKind)(packed >> 16);
            int from = (packed >> 8) & 0xFF;
            int to = packed & 0xFF;
            return kind == MoveKind.Pour ? Move.Pour(from, to) : Move.Flip(from);
        }

        private static int ColorAt(uint code, int level) => (int)((code >> (4 * level)) & 0xF);

        private static int Top(uint code)
        {
            int count = Count(code);
            return count == 0 ? SandBoard.NoColor : ColorAt(code, count - 1);
        }

        private static int TopRun(uint code)
        {
            int count = Count(code);
            if (count == 0)
            {
                return 0;
            }

            int top = ColorAt(code, count - 1);
            int run = 1;
            for (int i = count - 2; i >= 0 && ColorAt(code, i) == top; i--)
            {
                run++;
            }

            return run;
        }

        private static bool IsComplete(uint code, int capacity) => Count(code) == capacity && TopRun(code) == capacity;

        private static bool HasLiquid(uint code)
        {
            int count = Count(code);
            for (int i = 0; i < count; i++)
            {
                if (Materials.IsLiquid(ColorAt(code, i)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Settles a packed glass by density (see <see cref="Materials.Settle"/>); sand-only glasses are untouched.</summary>
        private static uint Settle(uint code, byte[] cells)
        {
            if (!HasLiquid(code))
            {
                return code;
            }

            int count = Count(code);
            for (int i = 0; i < count; i++)
            {
                cells[i] = (byte)ColorAt(code, i);
            }

            Materials.Settle(cells, count);
            uint settled = code & ~CellsMask;
            for (int i = 0; i < count; i++)
            {
                settled |= (uint)cells[i] << (4 * i);
            }

            return settled;
        }
    }
}
