using System;
using System.Collections.Generic;

namespace Hourglass.Core.Board
{
    /// <summary>
    /// The puzzle state: a row of glasses, each a stack of units (colour ids, bottom to top). Colour 0 means "no
    /// sand". Every glass has the same capacity. Units can be sand or liquid (<see cref="Materials"/>); a glass is
    /// always settled by density, which for sand-only glasses is simply the order the sand landed in.
    /// Mutable on purpose: the solver and the session clone it explicitly when they need a snapshot.
    /// </summary>
    public sealed class SandBoard
    {
        public const int MaxCapacity = 6;
        public const int MaxColor = 15;
        public const int NoColor = 0;

        private readonly List<byte[]> _layers;
        private readonly List<int> _counts;
        private readonly List<bool> _flippable;

        public int Capacity { get; }
        public int GlassCount => _layers.Count;

        public SandBoard(int capacity)
        {
            if (capacity < 1 || capacity > MaxCapacity)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), $"Capacity must be 1..{MaxCapacity}.");
            }

            Capacity = capacity;
            _layers = new List<byte[]>();
            _counts = new List<int>();
            _flippable = new List<bool>();
        }

        /// <summary>Adds a glass filled bottom to top with <paramref name="colors"/>.</summary>
        public void AddGlass(IReadOnlyList<int> colors, bool flippable = true)
        {
            if (colors.Count > Capacity)
            {
                throw new ArgumentException($"A glass holds at most {Capacity} units.", nameof(colors));
            }

            var cells = new byte[Capacity];
            for (int i = 0; i < colors.Count; i++)
            {
                int color = colors[i];
                if (color <= NoColor || color > MaxColor)
                {
                    throw new ArgumentOutOfRangeException(nameof(colors), $"Colour ids must be 1..{MaxColor}.");
                }

                cells[i] = (byte)color;
            }

            Materials.Settle(cells, colors.Count);
            _layers.Add(cells);
            _counts.Add(colors.Count);
            _flippable.Add(flippable);
        }

        public void AddEmptyGlass(bool flippable = true) => AddGlass(Array.Empty<int>(), flippable);

        public int CountAt(int glass) => _counts[glass];

        public int ColorAt(int glass, int level) => level < _counts[glass] ? _layers[glass][level] : NoColor;

        public bool IsFlippable(int glass) => _flippable[glass];

        public bool IsEmpty(int glass) => _counts[glass] == 0;

        public bool IsFull(int glass) => _counts[glass] == Capacity;

        public int TopColor(int glass) => _counts[glass] == 0 ? NoColor : _layers[glass][_counts[glass] - 1];

        /// <summary>Number of same-coloured units on top of the glass.</summary>
        public int TopRunLength(int glass)
        {
            int count = _counts[glass];
            if (count == 0)
            {
                return 0;
            }

            byte[] cells = _layers[glass];
            byte top = cells[count - 1];
            int run = 1;
            for (int i = count - 2; i >= 0 && cells[i] == top; i--)
            {
                run++;
            }

            return run;
        }

        /// <summary>True when the glass holds a single colour (or nothing).</summary>
        public bool IsUniform(int glass) => TopRunLength(glass) == _counts[glass];

        /// <summary>A finished glass: full of one colour.</summary>
        public bool IsComplete(int glass) => IsFull(glass) && IsUniform(glass);

        /// <summary>Solved when every glass is either empty or complete.</summary>
        public bool IsSolved()
        {
            for (int g = 0; g < _layers.Count; g++)
            {
                if (!IsEmpty(g) && !IsComplete(g))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Where a unit of <paramref name="color"/> would come to rest in <paramref name="glass"/> (spec 08).</summary>
        public int LandingIndex(int glass, int color) => Materials.LandingIndex(_layers[glass], _counts[glass], color);

        public bool CanPour(int from, int to)
        {
            if (from == to || from < 0 || to < 0 || from >= GlassCount || to >= GlassCount)
            {
                return false;
            }

            if (IsEmpty(from) || IsFull(to))
            {
                return false;
            }

            // A finished glass is locked in: pouring it out never advances the puzzle, and allowing it would let
            // wet/dry flag shuffles count as "legal moves" that hide a real dead end.
            if (IsComplete(from))
            {
                return false;
            }

            // The run must come to rest on the floor or on its own colour. On sand-only boards that is the top
            // of the target (the classic rule); a heavier liquid can slide under lighter ones to reach its colour.
            int color = TopColor(from);
            int landing = Materials.LandingIndex(_layers[to], _counts[to], color);
            return landing == 0 || _layers[to][landing - 1] == color;
        }

        /// <summary>How many units a pour would move: the top run, limited by free space.</summary>
        public int PourAmount(int from, int to) =>
            CanPour(from, to) ? Math.Min(TopRunLength(from), Capacity - _counts[to]) : 0;

        /// <summary>Pours and returns the number of units moved (0 when the pour is illegal).</summary>
        public int Pour(int from, int to)
        {
            int amount = PourAmount(from, to);
            if (amount == 0)
            {
                return 0;
            }

            byte color = (byte)TopColor(from);
            byte[] target = _layers[to];
            for (int i = 0; i < amount; i++)
            {
                target[_counts[to] + i] = color;
            }

            _counts[to] += amount;
            Materials.Settle(target, _counts[to]);
            for (int i = 0; i < amount; i++)
            {
                _layers[from][_counts[from] - 1 - i] = NoColor;
            }

            _counts[from] -= amount;
            return amount;
        }

        /// <summary>
        /// A flip is legal when it changes the glass: flippable, and the turned-over glass, once settled, differs
        /// (a palindrome of sand never changes; liquids float back up, so only the sand below them can).
        /// </summary>
        public bool CanFlip(int glass)
        {
            if (glass < 0 || glass >= GlassCount || !_flippable[glass] || _counts[glass] < 2)
            {
                return false;
            }

            byte[] cells = _layers[glass];
            int count = _counts[glass];
            var turned = new byte[count];
            for (int i = 0; i < count; i++)
            {
                turned[i] = cells[count - 1 - i];
            }

            Materials.Settle(turned, count);
            for (int i = 0; i < count; i++)
            {
                if (turned[i] != cells[i])
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Turns the glass over: the sand order reverses, liquids float back up by density.</summary>
        public bool Flip(int glass)
        {
            if (!CanFlip(glass))
            {
                return false;
            }

            Array.Reverse(_layers[glass], 0, _counts[glass]);
            Materials.Settle(_layers[glass], _counts[glass]);
            return true;
        }

        public bool CanApply(Move move) =>
            move.Kind == MoveKind.Pour ? CanPour(move.From, move.To) : CanFlip(move.From);

        /// <summary>Applies a move and returns whether it changed the board.</summary>
        public bool Apply(Move move) =>
            move.Kind == MoveKind.Pour ? Pour(move.From, move.To) > 0 : Flip(move.From);

        public SandBoard Clone()
        {
            var copy = new SandBoard(Capacity);
            for (int g = 0; g < _layers.Count; g++)
            {
                copy._layers.Add((byte[])_layers[g].Clone());
                copy._counts.Add(_counts[g]);
                copy._flippable.Add(_flippable[g]);
            }

            return copy;
        }

        /// <summary>Colour ids of a glass, bottom to top.</summary>
        public int[] GetColors(int glass)
        {
            var result = new int[_counts[glass]];
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = _layers[glass][i];
            }

            return result;
        }

        /// <summary>
        /// Packs one glass into 32 bits: 4 bits per unit (up to 6 units), 3 bits count, 1 bit flippable.
        /// Used by the solver to hash states.
        /// </summary>
        public uint EncodeGlass(int glass)
        {
            uint code = 0;
            byte[] cells = _layers[glass];
            for (int i = 0; i < Capacity; i++)
            {
                code |= (uint)cells[i] << (4 * i);
            }

            code |= (uint)_counts[glass] << 24;
            if (_flippable[glass])
            {
                code |= 1u << 27;
            }

            return code;
        }

        /// <summary>Distinct colours present on the board, each with its unit count.</summary>
        public Dictionary<int, int> CountColors()
        {
            var counts = new Dictionary<int, int>();
            for (int g = 0; g < _layers.Count; g++)
            {
                for (int i = 0; i < _counts[g]; i++)
                {
                    int color = _layers[g][i];
                    counts.TryGetValue(color, out int n);
                    counts[color] = n + 1;
                }
            }

            return counts;
        }

        /// <summary>Every legal move. Flips are offered only when <paramref name="allowFlips"/> is true.</summary>
        public List<Move> LegalMoves(bool allowFlips)
        {
            var moves = new List<Move>();
            for (int from = 0; from < GlassCount; from++)
            {
                for (int to = 0; to < GlassCount; to++)
                {
                    if (CanPour(from, to))
                    {
                        moves.Add(Move.Pour(from, to));
                    }
                }

                if (allowFlips && CanFlip(from))
                {
                    moves.Add(Move.Flip(from));
                }
            }

            return moves;
        }
    }
}
