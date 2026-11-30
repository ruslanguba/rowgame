using System;
using System.Collections.Generic;
using Hourglass.Core.Board;
using Hourglass.Core.Solver;
using NUnit.Framework;

namespace Hourglass.Tests.Core
{
    /// <summary>
    /// The solver keeps its own copy of the rules on packed glass codes. On random settled boards with sand, water
    /// and oil, every pour and flip must agree with <see cref="SandBoard"/>: legality and the resulting glasses.
    /// </summary>
    public sealed class PackedRulesTests
    {
        private static readonly int[] Palette = { 1, 2, 3, Materials.FirstOil, Materials.FirstOil + 1, Materials.FirstWater, Materials.FirstWater + 1 };

        [Test]
        public void PackedRules_AgreeWithSandBoard_OnRandomLiquidBoards()
        {
            var random = new Random(20261127);
            var cells = new byte[SandBoard.MaxCapacity];
            int checkedPours = 0;
            for (int round = 0; round < 400; round++)
            {
                int capacity = random.Next(2, 6);
                var board = new SandBoard(capacity);
                int glasses = random.Next(2, 6);
                for (int g = 0; g < glasses; g++)
                {
                    var colors = new List<int>();
                    int count = random.Next(0, capacity + 1);
                    for (int i = 0; i < count; i++)
                    {
                        colors.Add(Palette[random.Next(Palette.Length)]);
                    }

                    board.AddGlass(colors, random.Next(4) != 0);
                }

                uint[] codes = Encode(board);
                for (int from = 0; from < glasses; from++)
                {
                    for (int to = 0; to < glasses; to++)
                    {
                        bool expected = board.CanPour(from, to);
                        Assert.That(PackedRules.CanPour(codes, from, to, capacity, true), Is.EqualTo(expected),
                            $"CanPour {from}->{to} on round {round}");
                        if (!expected)
                        {
                            continue;
                        }

                        SandBoard after = board.Clone();
                        after.Pour(from, to);
                        var packed = (uint[])codes.Clone();
                        PackedRules.Pour(packed, from, to, capacity, cells);
                        Assert.That(packed, Is.EqualTo(Encode(after)), $"Pour {from}->{to} on round {round}");
                        checkedPours++;
                    }

                    bool canFlip = board.CanFlip(from);
                    Assert.That(PackedRules.CanFlip(codes[from], cells), Is.EqualTo(canFlip), $"CanFlip {from} on round {round}");
                    if (canFlip)
                    {
                        SandBoard flipped = board.Clone();
                        flipped.Flip(from);
                        Assert.That(PackedRules.Flip(codes[from], cells), Is.EqualTo(flipped.EncodeGlass(from)), $"Flip {from} on round {round}");
                    }
                }
            }

            Assert.That(checkedPours, Is.GreaterThan(100), "the random boards should allow plenty of pours");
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
    }
}
