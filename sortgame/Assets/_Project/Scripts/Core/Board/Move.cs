namespace Hourglass.Core.Board
{
    /// <summary>The two verbs of the game.</summary>
    public enum MoveKind
    {
        Pour = 0,
        Flip = 1
    }

    /// <summary>
    /// One player action. A pour moves the top run of one colour from <see cref="From"/> to <see cref="To"/>;
    /// a flip turns glass <see cref="From"/> upside down (<see cref="To"/> is unused and equals <see cref="From"/>).
    /// </summary>
    public readonly struct Move : System.IEquatable<Move>
    {
        public MoveKind Kind { get; }
        public int From { get; }
        public int To { get; }

        private Move(MoveKind kind, int from, int to)
        {
            Kind = kind;
            From = from;
            To = to;
        }

        public static Move Pour(int from, int to) => new Move(MoveKind.Pour, from, to);

        public static Move Flip(int glass) => new Move(MoveKind.Flip, glass, glass);

        public bool Equals(Move other) => Kind == other.Kind && From == other.From && To == other.To;

        public override bool Equals(object obj) => obj is Move other && Equals(other);

        public override int GetHashCode() => ((int)Kind * 397) ^ (From * 31) ^ To;

        public override string ToString() => Kind == MoveKind.Pour ? $"Pour {From}->{To}" : $"Flip {From}";
    }
}
