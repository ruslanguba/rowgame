using Hourglass.Core.Levels;
using Hourglass.Core.Solver;
using NUnit.Framework;

namespace Hourglass.Tests.Core
{
    public sealed class LevelGeneratorTests
    {
        [Test]
        public void TryGenerate_SameSeed_ProducesSameLayout()
        {
            var parameters = new GeneratorParams { Colors = 3, EmptyGlasses = 2, Capacity = 4 };

            LevelSpec a = new LevelGenerator().TryGenerate(parameters, 42, out _);
            LevelSpec b = new LevelGenerator().TryGenerate(parameters, 42, out _);

            Assert.That(LevelCodec.EncodeLayout(a.Glasses, a.Flippable),
                Is.EqualTo(LevelCodec.EncodeLayout(b.Glasses, b.Flippable)));
        }

        [Test]
        public void TryGenerate_Result_IsSolvableInStoredMinMoves()
        {
            var parameters = new GeneratorParams { Colors = 4, EmptyGlasses = 2, Capacity = 4, Slack = 3 };

            LevelSpec level = new LevelGenerator().TryGenerate(parameters, 3, out _);
            SolveResult result = new SandSolver().Solve(level.CreateBoard(), level.Flips);

            Assert.That(result.IsSolvable, Is.True);
            Assert.That(result.MinMoves, Is.EqualTo(level.MinMoves));
            Assert.That(level.MoveLimit, Is.EqualTo(level.MinMoves + 3));
        }

        [Test]
        public void TryGenerate_LockedGlasses_AreMarkedNotFlippable()
        {
            var parameters = new GeneratorParams { Colors = 4, EmptyGlasses = 2, Capacity = 4, LockedGlasses = 2, Flips = 1 };

            LevelSpec level = new LevelGenerator().TryGenerate(parameters, 11, out _);
            int locked = 0;
            foreach (bool flippable in level.Flippable)
            {
                locked += flippable ? 0 : 1;
            }

            Assert.That(locked, Is.EqualTo(2));
        }

        [Test]
        public void Codec_RoundTrip_PreservesLayoutAndLocks()
        {
            const string Layout = "#1A2|21||F";

            LevelSpec level = LevelCodec.Decode(4, Layout, 1, 10, 5);

            Assert.That(LevelCodec.EncodeLayout(level.Glasses, level.Flippable), Is.EqualTo(Layout));
            Assert.That(level.Flippable[0], Is.False);
            Assert.That(level.Glasses[0], Is.EqualTo(new[] { 1, 10, 2 }));
        }
    }
}
