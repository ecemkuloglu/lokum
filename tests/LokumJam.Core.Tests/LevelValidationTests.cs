using System;
using NUnit.Framework;

namespace LokumJam.Core.Tests
{
    public class LevelValidationTests
    {
        static Level Make(
            BlockPlacement[] blocks,
            Gate[] gates = null,
            Cell[] walls = null,
            int width = 4,
            int height = 4,
            int? moveLimit = null)
        {
            return new Level(width, height, walls ?? new Cell[0], blocks, gates ?? new Gate[0], moveLimit);
        }

        [Test]
        public void ValidLevel_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => Make(
                new[] { new BlockPlacement(new Block(1, BlockColor.Pink, Shapes.Single), new Cell(0, 0)) },
                new[] { new Gate(Side.Top, 0, 1, BlockColor.Pink) }));
        }

        [Test]
        public void TooSmallBoard_Throws()
        {
            Assert.Throws<ArgumentException>(() => Make(new BlockPlacement[0], width: 0));
        }

        [Test]
        public void BlockOutsideBoard_Throws()
        {
            Assert.Throws<ArgumentException>(() => Make(
                new[] { new BlockPlacement(new Block(1, BlockColor.Pink, Shapes.Horizontal(2)), new Cell(3, 0)) }));
        }

        [Test]
        public void OverlappingBlocks_Throws()
        {
            Assert.Throws<ArgumentException>(() => Make(new[]
            {
                new BlockPlacement(new Block(1, BlockColor.Pink, Shapes.Horizontal(2)), new Cell(0, 0)),
                new BlockPlacement(new Block(2, BlockColor.Green, Shapes.Single), new Cell(1, 0)),
            }));
        }

        [Test]
        public void BlockOnWall_Throws()
        {
            Assert.Throws<ArgumentException>(() => Make(
                new[] { new BlockPlacement(new Block(1, BlockColor.Pink, Shapes.Single), new Cell(1, 1)) },
                walls: new[] { new Cell(1, 1) }));
        }

        [Test]
        public void DuplicateBlockIds_Throws()
        {
            Assert.Throws<ArgumentException>(() => Make(new[]
            {
                new BlockPlacement(new Block(1, BlockColor.Pink, Shapes.Single), new Cell(0, 0)),
                new BlockPlacement(new Block(1, BlockColor.Green, Shapes.Single), new Cell(2, 2)),
            }));
        }

        [Test]
        public void WallOutsideBoard_Throws()
        {
            Assert.Throws<ArgumentException>(() => Make(new BlockPlacement[0], walls: new[] { new Cell(4, 0) }));
        }

        [TestCase(Side.Top, 3, 2)]
        [TestCase(Side.Left, -1, 1)]
        [TestCase(Side.Bottom, 0, 0)]
        public void GateOutsideEdge_Throws(Side side, int start, int length)
        {
            Assert.Throws<ArgumentException>(() => Make(
                new BlockPlacement[0],
                new[] { new Gate(side, start, length, BlockColor.Pink) }));
        }

        [Test]
        public void NonPositiveMoveLimit_Throws()
        {
            Assert.Throws<ArgumentException>(() => Make(new BlockPlacement[0], moveLimit: 0));
        }
    }
}
