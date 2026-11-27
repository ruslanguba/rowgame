using System;
using System.Collections.Generic;
using Hourglass.Core.Board;

namespace Hourglass.Core.Solver
{
    /// <summary>Outcome of a solver run.</summary>
    public sealed class SolveResult
    {
        public bool IsSolvable { get; }

        /// <summary>Minimum number of moves (pours + flips) to solve; -1 when unsolvable or the budget ran out.</summary>
        public int MinMoves { get; }

        public IReadOnlyList<Move> Moves { get; }

        public int ExpandedNodes { get; }

        /// <summary>True when the search stopped at the node budget, so "unsolvable" is not proven.</summary>
        public bool HitNodeLimit { get; }

        public SolveResult(bool isSolvable, int minMoves, IReadOnlyList<Move> moves, int expandedNodes, bool hitNodeLimit)
        {
            IsSolvable = isSolvable;
            MinMoves = minMoves;
            Moves = moves;
            ExpandedNodes = expandedNodes;
            HitNodeLimit = hitNodeLimit;
        }
    }

    /// <summary>
    /// Breadth-first search over board states, so the first solution found is a shortest one. States are glasses
    /// packed into 32-bit codes (<see cref="SandBoard.EncodeGlass"/>); the search works on the codes directly,
    /// with flat arrays and an exact open-addressing visited set, so expanding a state allocates nothing.
    /// Two states are equal when they hold the same multiset of glasses and the same flips left: the order of
    /// the glasses does not matter for solvability.
    /// The rules here mirror <see cref="SandBoard"/> (CanPour, Pour, CanFlip, Flip, IsSolved); the shipped
    /// levels' stored minimums and the replay tests keep the two in step.
    /// </summary>
    public sealed class SandSolver
    {
        public const int DefaultMaxNodes = 400_000;

        private const uint CountMask = 0x7u << 24;
        private const uint FlipBit = 1u << 27;

        private readonly int _maxNodes;
        private readonly bool _slideUnder;

        /// <param name="allowSlideUnder">
        /// False = classic rules: a pour must land on top of a matching colour, liquids never slide under lighter
        /// ones. The generator solves both ways to find levels that need the slide-under move.
        /// </param>
        public SandSolver(int maxNodes = DefaultMaxNodes, bool allowSlideUnder = true)
        {
            _slideUnder = allowSlideUnder;
            if (maxNodes < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxNodes));
            }

            _maxNodes = maxNodes;
        }

        public SolveResult Solve(SandBoard start, int flipsAvailable)
        {
            if (start.IsSolved())
            {
                return new SolveResult(true, 0, Array.Empty<Move>(), 0, false);
            }

            int glasses = start.GlassCount;
            int capacity = start.Capacity;
            var search = new Search(glasses, capacity, Math.Min(_maxNodes, 1 << 20));
            var codes = new uint[glasses];
            for (int g = 0; g < glasses; g++)
            {
                codes[g] = start.EncodeGlass(g);
            }

            search.TryAdd(codes, flipsAvailable, -1, 0);
            var current = new uint[glasses];
            var next = new uint[glasses];
            var cells = new byte[SandBoard.MaxCapacity]; // scratch for settling, owned by this search
            int head = 0;

            while (head < search.Count)
            {
                if (search.Count >= _maxNodes)
                {
                    return new SolveResult(false, -1, Array.Empty<Move>(), head, true);
                }

                search.CopyCodes(head, current);
                int flipsLeft = search.FlipsLeft(head);

                for (int from = 0; from < glasses; from++)
                {
                    for (int to = 0; to < glasses; to++)
                    {
                        if (!CanPour(current, from, to, capacity, _slideUnder))
                        {
                            continue;
                        }

                        Array.Copy(current, next, glasses);
                        Pour(next, from, to, capacity, cells);
                        int added = search.TryAdd(next, flipsLeft, head, PackMove(MoveKind.Pour, from, to));
                        if (added >= 0 && IsSolved(next, capacity))
                        {
                            return Solved(search, added, head);
                        }
                    }

                    if (flipsLeft > 0 && CanFlip(current[from], cells))
                    {
                        Array.Copy(current, next, glasses);
                        next[from] = Flip(next[from], cells);
                        int added = search.TryAdd(next, flipsLeft - 1, head, PackMove(MoveKind.Flip, from, from));
                        if (added >= 0 && IsSolved(next, capacity))
                        {
                            return Solved(search, added, head);
                        }
                    }
                }

                head++;
            }

            return new SolveResult(false, -1, Array.Empty<Move>(), head, false);
        }

        private static SolveResult Solved(Search search, int node, int head)
        {
            var path = new List<Move>();
            for (int i = node; search.Parent(i) >= 0; i = search.Parent(i))
            {
                path.Add(UnpackMove(search.Move(i)));
            }

            path.Reverse();
            return new SolveResult(true, path.Count, path, head + 1, false);
        }

        // ------------------------------------------------------------------ rules on packed glasses

        private static int Count(uint code) => (int)((code >> 24) & 0x7);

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

        private static bool IsSolved(uint[] codes, int capacity)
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

        internal static bool CanPour(uint[] codes, int from, int to, int capacity, bool slideUnder)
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
            uint settled = code & ~0xFFFFFFu;
            for (int i = 0; i < count; i++)
            {
                settled |= (uint)cells[i] << (4 * i);
            }

            return settled;
        }

        internal static void Pour(uint[] codes, int from, int to, int capacity, byte[] cells)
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

        internal static bool CanFlip(uint code, byte[] cells) => (code & FlipBit) != 0 && Count(code) >= 2 && Flip(code, cells) != code;

        internal static uint Flip(uint code, byte[] cells)
        {
            int count = Count(code);
            uint flipped = code & ~0xFFFFFFu;
            for (int i = 0; i < count; i++)
            {
                flipped |= (uint)ColorAt(code, i) << (4 * (count - 1 - i));
            }

            return Settle(flipped, cells); // liquids float back up
        }

        private static int PackMove(MoveKind kind, int from, int to) => ((int)kind << 16) | (from << 8) | to;

        private static Move UnpackMove(int packed)
        {
            var kind = (MoveKind)(packed >> 16);
            int from = (packed >> 8) & 0xFF;
            int to = packed & 0xFF;
            return kind == MoveKind.Pour ? Move.Pour(from, to) : Move.Flip(from);
        }

        // ------------------------------------------------------------------ node storage + visited set

        /// <summary>
        /// Every discovered state, in BFS order: its glasses, flips left, parent and the move that led to it. The
        /// visited set is an open-addressing table of node indices, compared on the sorted glasses (exact).
        /// </summary>
        private sealed class Search
        {
            private readonly int _glasses;
            private uint[] _codes;
            private uint[] _sorted;
            private int[] _parent;
            private int[] _move;
            private byte[] _flips;
            private int[] _table;
            private int _tableMask;
            private readonly uint[] _scratch;

            public int Count { get; private set; }

            public Search(int glasses, int capacity, int expectedNodes)
            {
                _glasses = glasses;
                // Small start, doubling on demand: tutorial hands and hints solve tiny boards every turn, and the
                // WebGL heap never shrinks.
                int initial = Math.Max(1024, Math.Min(expectedNodes, 4096));
                _codes = new uint[initial * glasses];
                _sorted = new uint[initial * glasses];
                _parent = new int[initial];
                _move = new int[initial];
                _flips = new byte[initial];
                int tableSize = 1;
                while (tableSize < initial * 2)
                {
                    tableSize <<= 1;
                }

                _table = new int[tableSize];
                Fill(_table, -1);
                _tableMask = tableSize - 1;
                _scratch = new uint[glasses];
            }

            public int FlipsLeft(int node) => _flips[node];

            public int Parent(int node) => _parent[node];

            public int Move(int node) => _move[node];

            public void CopyCodes(int node, uint[] destination) => Array.Copy(_codes, node * _glasses, destination, 0, _glasses);

            /// <summary>Adds the state unless it was seen before; returns its node index, or -1 for a repeat.</summary>
            public int TryAdd(uint[] codes, int flipsLeft, int parent, int move)
            {
                Array.Copy(codes, _scratch, _glasses);
                Array.Sort(_scratch);
                int hash = Hash(_scratch, flipsLeft);
                int slot = hash & _tableMask;
                while (_table[slot] >= 0)
                {
                    if (SameState(_table[slot], flipsLeft))
                    {
                        return -1;
                    }

                    slot = (slot + 1) & _tableMask;
                }

                if (Count == _parent.Length)
                {
                    Grow();
                    return TryAdd(codes, flipsLeft, parent, move); // the table was rebuilt, find the slot again
                }

                int node = Count++;
                Array.Copy(codes, 0, _codes, node * _glasses, _glasses);
                Array.Copy(_scratch, 0, _sorted, node * _glasses, _glasses);
                _parent[node] = parent;
                _move[node] = move;
                _flips[node] = (byte)flipsLeft;
                _table[slot] = node;
                return node;
            }

            private bool SameState(int node, int flipsLeft)
            {
                if (_flips[node] != flipsLeft)
                {
                    return false;
                }

                int offset = node * _glasses;
                for (int i = 0; i < _glasses; i++)
                {
                    if (_sorted[offset + i] != _scratch[i])
                    {
                        return false;
                    }
                }

                return true;
            }

            private static int Hash(uint[] sorted, int flipsLeft)
            {
                unchecked
                {
                    uint h = 2166136261u ^ (uint)flipsLeft;
                    foreach (uint code in sorted)
                    {
                        h = (h ^ code) * 16777619u;
                        h ^= h >> 15;
                    }

                    h *= 0x2C1B3C6Du;
                    h ^= h >> 12;
                    return (int)(h & 0x7FFFFFFF);
                }
            }

            private void Grow()
            {
                int capacity = _parent.Length * 2;
                Array.Resize(ref _codes, capacity * _glasses);
                Array.Resize(ref _sorted, capacity * _glasses);
                Array.Resize(ref _parent, capacity);
                Array.Resize(ref _move, capacity);
                Array.Resize(ref _flips, capacity);

                int tableSize = _table.Length;
                while (tableSize < capacity * 2)
                {
                    tableSize <<= 1; // stays a power of two, so the mask works
                }

                _table = new int[tableSize];
                Fill(_table, -1);
                _tableMask = _table.Length - 1;
                var key = new uint[_glasses];
                for (int node = 0; node < Count; node++)
                {
                    Array.Copy(_sorted, node * _glasses, key, 0, _glasses);
                    int slot = Hash(key, _flips[node]) & _tableMask;
                    while (_table[slot] >= 0)
                    {
                        slot = (slot + 1) & _tableMask;
                    }

                    _table[slot] = node;
                }
            }

            private static void Fill(int[] array, int value)
            {
                for (int i = 0; i < array.Length; i++)
                {
                    array[i] = value;
                }
            }
        }
    }
}
