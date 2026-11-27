using System;
using System.Collections.Generic;
using System.Text;

namespace Hourglass.Core.Levels
{
    /// <summary>
    /// Compact text form of a level layout, readable in the inspector and in diffs:
    /// glasses separated by '|', units as hex digits bottom to top, a leading '#' marks a non-flippable glass.
    /// Example: <c>1212|2121|#|</c> = two mixed glasses, one empty non-flippable glass, one empty glass.
    /// </summary>
    public static class LevelCodec
    {
        private const char GlassSeparator = '|';
        private const char LockedMark = '#';

        /// <summary>Moves as text: "a>b" pours glass a into b, "~a" flips glass a; separated by spaces.</summary>
        public static string EncodeMoves(IReadOnlyList<Hourglass.Core.Board.Move> moves)
        {
            var text = new StringBuilder();
            foreach (Hourglass.Core.Board.Move move in moves)
            {
                if (text.Length > 0)
                {
                    text.Append(' ');
                }

                text.Append(move.Kind == Hourglass.Core.Board.MoveKind.Flip ? $"~{move.From}" : $"{move.From}>{move.To}");
            }

            return text.ToString();
        }

        public static List<Hourglass.Core.Board.Move> DecodeMoves(string text)
        {
            var moves = new List<Hourglass.Core.Board.Move>();
            if (string.IsNullOrWhiteSpace(text))
            {
                return moves;
            }

            foreach (string part in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (part[0] == '~')
                {
                    moves.Add(Hourglass.Core.Board.Move.Flip(int.Parse(part.Substring(1))));
                    continue;
                }

                int arrow = part.IndexOf('>');
                if (arrow <= 0)
                {
                    throw new FormatException($"Bad move '{part}'.");
                }

                moves.Add(Hourglass.Core.Board.Move.Pour(int.Parse(part.Substring(0, arrow)), int.Parse(part.Substring(arrow + 1))));
            }

            return moves;
        }

        public static string EncodeLayout(IReadOnlyList<int[]> glasses, IReadOnlyList<bool> flippable)
        {
            var text = new StringBuilder();
            for (int g = 0; g < glasses.Count; g++)
            {
                if (g > 0)
                {
                    text.Append(GlassSeparator);
                }

                if (!flippable[g])
                {
                    text.Append(LockedMark);
                }

                foreach (int color in glasses[g])
                {
                    text.Append(color.ToString("X"));
                }
            }

            return text.ToString();
        }

        public static void DecodeLayout(string layout, out List<int[]> glasses, out List<bool> flippable)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            glasses = new List<int[]>();
            flippable = new List<bool>();
            foreach (string part in layout.Split(GlassSeparator))
            {
                bool locked = part.Length > 0 && part[0] == LockedMark;
                string units = locked ? part.Substring(1) : part;
                var colors = new int[units.Length];
                for (int i = 0; i < units.Length; i++)
                {
                    colors[i] = Convert.ToInt32(units[i].ToString(), 16);
                }

                glasses.Add(colors);
                flippable.Add(!locked);
            }
        }

        public static LevelSpec Decode(int capacity, string layout, int flips, int moveLimit, int minMoves)
        {
            DecodeLayout(layout, out List<int[]> glasses, out List<bool> flippable);
            return new LevelSpec(capacity, glasses, flippable, flips, moveLimit, minMoves);
        }
    }
}
