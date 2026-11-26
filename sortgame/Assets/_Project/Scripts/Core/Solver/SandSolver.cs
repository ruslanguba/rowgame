using System;
using System.Collections.Generic;
using Hourglass.Core.Board;

namespace Hourglass.Core.Solver
{
    /// <summary>Outcome of a solver run.</summary>
    public sealed class SolveResult
    {
        public bool IsSolvable { get; }

        /// <summary>Minimum number of moves (pours + flips); -1 when unsolved.</summary>
        public int MinMoves { get; }

        /// <summary>One optimal move sequence; empty when unsolved or already solved.</summary>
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
    /// Breadth-first search over board states. Every move costs 1, so the first solved state reached gives the
    /// minimum move count. States are deduplicated by a canonical key (glass codes sorted + flips left), which
    /// folds away permutations of identical glasses.
    /// </summary>
    public sealed class SandSolver
    {
        public const int DefaultMaxNodes = 400_000;

        private readonly int _maxNodes;

        public SandSolver(int maxNodes = DefaultMaxNodes)
        {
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

            var nodes = new List<Node>(1024) { new Node(Encode(start), flipsAvailable, -1, default) };
            var visited = new HashSet<StateKey> { StateKey.From(nodes[0].Codes, flipsAvailable) };
            int capacity = start.Capacity;
            int head = 0;

            while (head < nodes.Count)
            {
                if (nodes.Count >= _maxNodes)
                {
                    return new SolveResult(false, -1, Array.Empty<Move>(), head, true);
                }

                Node node = nodes[head];
                SandBoard board = Decode(capacity, node.Codes);
                List<Move> moves = board.LegalMoves(node.FlipsLeft > 0);

                for (int i = 0; i < moves.Count; i++)
                {
                    Move move = moves[i];
                    if (move.Kind == MoveKind.Pour && board.IsComplete(move.From))
                    {
                        continue; // emptying a finished glass never helps
                    }

                    SandBoard next = board.Clone();
                    next.Apply(move);
                    int flipsLeft = move.Kind == MoveKind.Flip ? node.FlipsLeft - 1 : node.FlipsLeft;
                    uint[] codes = Encode(next);
                    if (!visited.Add(StateKey.From(codes, flipsLeft)))
                    {
                        continue;
                    }

                    nodes.Add(new Node(codes, flipsLeft, head, move));
                    if (next.IsSolved())
                    {
                        List<Move> path = BuildPath(nodes, nodes.Count - 1);
                        return new SolveResult(true, path.Count, path, head + 1, false);
                    }
                }

                head++;
            }

            return new SolveResult(false, -1, Array.Empty<Move>(), head, false);
        }

        private static List<Move> BuildPath(List<Node> nodes, int index)
        {
            var path = new List<Move>();
            while (nodes[index].Parent >= 0)
            {
                path.Add(nodes[index].Move);
                index = nodes[index].Parent;
            }

            path.Reverse();
            return path;
        }

        private static uint[] Encode(SandBoard board)
        {
            var codes = new uint[board.GlassCount];
            for (int g = 0; g < codes.Length; g++)
            {
                codes[g] = board.EncodeGlass(g);
            }

            return codes;
        }

        private static SandBoard Decode(int capacity, uint[] codes)
        {
            var board = new SandBoard(capacity);
            var colors = new List<int>(capacity);
            foreach (uint code in codes)
            {
                colors.Clear();
                int count = (int)((code >> 24) & 0x7);
                for (int i = 0; i < count; i++)
                {
                    colors.Add((int)((code >> (4 * i)) & 0xF));
                }

                board.AddGlass(colors, (code & (1u << 27)) != 0);
            }

            return board;
        }

        private readonly struct Node
        {
            public uint[] Codes { get; }
            public int FlipsLeft { get; }
            public int Parent { get; }
            public Move Move { get; }

            public Node(uint[] codes, int flipsLeft, int parent, Move move)
            {
                Codes = codes;
                FlipsLeft = flipsLeft;
                Parent = parent;
                Move = move;
            }
        }

        private readonly struct StateKey : IEquatable<StateKey>
        {
            private readonly uint[] _sorted;
            private readonly int _flipsLeft;
            private readonly int _hash;

            private StateKey(uint[] sorted, int flipsLeft)
            {
                _sorted = sorted;
                _flipsLeft = flipsLeft;
                int hash = flipsLeft * 7919;
                unchecked
                {
                    foreach (uint code in sorted)
                    {
                        hash = (hash * 31) ^ (int)code;
                    }
                }

                _hash = hash;
            }

            public static StateKey From(uint[] codes, int flipsLeft)
            {
                var sorted = (uint[])codes.Clone();
                Array.Sort(sorted);
                return new StateKey(sorted, flipsLeft);
            }

            public bool Equals(StateKey other)
            {
                if (_hash != other._hash || _flipsLeft != other._flipsLeft || _sorted.Length != other._sorted.Length)
                {
                    return false;
                }

                for (int i = 0; i < _sorted.Length; i++)
                {
                    if (_sorted[i] != other._sorted[i])
                    {
                        return false;
                    }
                }

                return true;
            }

            public override bool Equals(object obj) => obj is StateKey other && Equals(other);

            public override int GetHashCode() => _hash;
        }
    }
}
