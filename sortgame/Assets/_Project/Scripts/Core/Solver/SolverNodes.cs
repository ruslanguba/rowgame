using System;

namespace Hourglass.Core.Solver
{
    /// <summary>
    /// Every state a search discovered, in BFS order: its glasses, flips left, parent and the move that led to it.
    /// The visited set is an open-addressing table of node indices, compared on the sorted glasses (exact): two
    /// states are the same when they hold the same multiset of glasses and the same flips left.
    /// </summary>
    internal sealed class SolverNodes
    {
        private const int MinCapacity = 1024;
        private const int MaxInitialCapacity = 4096;
        private const uint FnvOffset = 2166136261u;
        private const uint FnvPrime = 16777619u;
        private const uint Finalizer = 0x2C1B3C6Du;

        private readonly int _glasses;
        private readonly uint[] _scratch;
        private uint[] _codes;
        private uint[] _sorted;
        private int[] _parent;
        private int[] _move;
        private byte[] _flips;
        private int[] _table;
        private int _tableMask;

        public SolverNodes(int glasses, int expectedNodes)
        {
            _glasses = glasses;
            // Node arrays start small and double on demand: most hints and the tutorial hand solve small boards, and
            // the WebGL heap never shrinks.
            int initial = Math.Max(MinCapacity, Math.Min(expectedNodes, MaxInitialCapacity));
            _codes = new uint[initial * glasses];
            _sorted = new uint[initial * glasses];
            _parent = new int[initial];
            _move = new int[initial];
            _flips = new byte[initial];
            // The visited table is sized for the whole budget at once (2 MB for a hint, 8 MB at the largest budget),
            // so growing the node arrays never rehashes every node in one go: a hint search spread over frames would
            // stall on that frame.
            _table = NewTable(Math.Max(initial, expectedNodes) * 2);
            _tableMask = _table.Length - 1;
            _scratch = new uint[glasses];
        }

        public int Count { get; private set; }

        public int FlipsLeft(int node) => _flips[node];

        public int Parent(int node) => _parent[node];

        public int Move(int node) => _move[node];

        public void CopyCodes(int node, uint[] destination) => Array.Copy(_codes, node * _glasses, destination, 0, _glasses);

        /// <summary>Adds the state unless it was seen before; returns its node index, or -1 for a repeat.</summary>
        public int TryAdd(uint[] codes, int flipsLeft, int parent, int move)
        {
            Array.Copy(codes, _scratch, _glasses);
            Array.Sort(_scratch);
            int slot = Hash(_scratch, flipsLeft) & _tableMask;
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
                return TryAdd(codes, flipsLeft, parent, move); // the arrays grew (and the table may have been rebuilt)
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
                uint h = FnvOffset ^ (uint)flipsLeft;
                foreach (uint code in sorted)
                {
                    h = (h ^ code) * FnvPrime;
                    h ^= h >> 15;
                }

                h *= Finalizer;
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
            if (capacity * 2 <= _table.Length)
            {
                return; // the table already has room: node indices did not move, nothing to rehash
            }

            _table = NewTable(capacity * 2);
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

        /// <summary>A table of at least <paramref name="minimum"/> empty slots; the size stays a power of two for the mask.</summary>
        private static int[] NewTable(int minimum)
        {
            int size = 1;
            while (size < minimum)
            {
                size <<= 1;
            }

            var table = new int[size];
            for (int i = 0; i < size; i++)
            {
                table[i] = -1;
            }

            return table;
        }
    }
}
