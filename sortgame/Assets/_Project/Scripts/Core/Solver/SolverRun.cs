using System;
using System.Collections.Generic;
using Hourglass.Core.Board;

namespace Hourglass.Core.Solver
{
    /// <summary>
    /// One breadth-first search that can be advanced a few states at a time, so a caller on the main thread (WebGL
    /// has no other) can spread a long search over frames. BFS, so the first solution found is a shortest one; the
    /// search works on packed glass codes in flat arrays, so expanding a state allocates nothing.
    /// </summary>
    public sealed class SolverRun
    {
        private const int MaxExpectedNodes = 1 << 20;

        private readonly SolverNodes _nodes;
        private readonly int _glasses;
        private readonly int _capacity;
        private readonly int _maxNodes;
        private readonly bool _slideUnder;
        private readonly uint[] _current;
        private readonly uint[] _next;
        private readonly byte[] _cells = new byte[SandBoard.MaxCapacity]; // scratch for settling, owned by this run
        private int _head;

        /// <param name="slideUnder">False = classic rules: a pour must land on top of a matching colour.</param>
        public SolverRun(SandBoard start, int flipsAvailable, int maxNodes, bool slideUnder)
        {
            if (maxNodes < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxNodes));
            }

            _glasses = start.GlassCount;
            _capacity = start.Capacity;
            _maxNodes = maxNodes;
            _slideUnder = slideUnder;
            _current = new uint[_glasses];
            _next = new uint[_glasses];
            if (start.IsSolved())
            {
                Result = new SolveResult(true, 0, Array.Empty<Move>(), 0, false);
                return;
            }

            _nodes = new SolverNodes(_glasses, Math.Min(maxNodes, MaxExpectedNodes));
            for (int g = 0; g < _glasses; g++)
            {
                _current[g] = start.EncodeGlass(g);
            }

            _nodes.TryAdd(_current, flipsAvailable, -1, 0);
        }

        public bool IsDone => Result != null;

        /// <summary>The outcome, once <see cref="IsDone"/>; null before.</summary>
        public SolveResult Result { get; private set; }

        /// <summary>Expands up to <paramref name="maxExpansions"/> states; returns <see cref="IsDone"/>.</summary>
        public bool Step(int maxExpansions)
        {
            for (int i = 0; i < maxExpansions && !IsDone; i++)
            {
                ExpandNext();
            }

            return IsDone;
        }

        private void ExpandNext()
        {
            if (_head >= _nodes.Count)
            {
                Result = new SolveResult(false, -1, Array.Empty<Move>(), _head, false); // every state seen: unsolvable
                return;
            }

            if (_nodes.Count >= _maxNodes)
            {
                Result = new SolveResult(false, -1, Array.Empty<Move>(), _head, true);
                return;
            }

            _nodes.CopyCodes(_head, _current);
            int flipsLeft = _nodes.FlipsLeft(_head);
            for (int from = 0; from < _glasses && !IsDone; from++)
            {
                ExpandFrom(from, flipsLeft);
            }

            _head++;
        }

        /// <summary>Every pour out of one glass, then its flip; stops at the first solved state.</summary>
        private void ExpandFrom(int from, int flipsLeft)
        {
            for (int to = 0; to < _glasses; to++)
            {
                if (PackedRules.CanPour(_current, from, to, _capacity, _slideUnder))
                {
                    Array.Copy(_current, _next, _glasses);
                    PackedRules.Pour(_next, from, to, _capacity, _cells);
                    if (TryChild(flipsLeft, PackedRules.PackMove(MoveKind.Pour, from, to)))
                    {
                        return;
                    }
                }
            }

            if (flipsLeft > 0 && PackedRules.CanFlip(_current[from], _cells))
            {
                Array.Copy(_current, _next, _glasses);
                _next[from] = PackedRules.Flip(_next[from], _cells);
                TryChild(flipsLeft - 1, PackedRules.PackMove(MoveKind.Flip, from, from));
            }
        }

        /// <summary>Adds the state in <c>_next</c>; true (and the result set) when it is new and solved.</summary>
        private bool TryChild(int flipsLeft, int move)
        {
            int added = _nodes.TryAdd(_next, flipsLeft, _head, move);
            if (added < 0 || !PackedRules.IsSolved(_next, _capacity))
            {
                return false;
            }

            var path = new List<Move>();
            for (int node = added; _nodes.Parent(node) >= 0; node = _nodes.Parent(node))
            {
                path.Add(PackedRules.UnpackMove(_nodes.Move(node)));
            }

            path.Reverse();
            Result = new SolveResult(true, path.Count, path, _head + 1, false);
            return true;
        }
    }
}
