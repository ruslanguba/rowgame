using System.Collections.Generic;
using Hourglass.Core.Board;
using Hourglass.Core.Levels;
using NUnit.Framework;

namespace Hourglass.Tests.Core
{
    public sealed class LevelCodecMovesTests
    {
        [Test]
        public void Moves_RoundTrip()
        {
            var moves = new List<Move> { Move.Pour(0, 3), Move.Flip(2), Move.Pour(10, 1) };

            string text = LevelCodec.EncodeMoves(moves);
            List<Move> decoded = LevelCodec.DecodeMoves(text);

            Assert.That(text, Is.EqualTo("0>3 ~2 10>1"));
            Assert.That(decoded, Is.EqualTo(moves));
        }

        [Test]
        public void Moves_EmptyText_DecodesToNoMoves()
        {
            Assert.That(LevelCodec.DecodeMoves(""), Is.Empty);
            Assert.That(LevelCodec.DecodeMoves(null), Is.Empty);
        }

        [Test]
        public void Moves_Malformed_Throws()
        {
            Assert.Throws<System.FormatException>(() => LevelCodec.DecodeMoves("3-4"));
        }
    }
}
