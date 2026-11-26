using System;
using System.Linq;
using NUnit.Framework;

namespace LokumJam.Core.Tests
{
    public class ShapeTests
    {
        [Test]
        public void Parse_ReadsFilledCellsAndSize()
        {
            var shape = Shape.Parse(
                "X.",
                "XX");

            Assert.That(shape.Width, Is.EqualTo(2));
            Assert.That(shape.Height, Is.EqualTo(2));
            Assert.That(shape.Cells, Is.EquivalentTo(new[] { new Cell(0, 0), new Cell(0, 1), new Cell(1, 1) }));
        }

        [Test]
        public void Parse_TrimsEmptyBorderSoShapeStartsAtOrigin()
        {
            var shape = Shape.Parse(
                "...",
                ".XX",
                "...");

            Assert.That(shape.Cells, Is.EquivalentTo(new[] { new Cell(0, 0), new Cell(1, 0) }));
            Assert.That(shape.Width, Is.EqualTo(2));
            Assert.That(shape.Height, Is.EqualTo(1));
        }

        [Test]
        public void Parse_EmptyShape_Throws()
        {
            Assert.Throws<ArgumentException>(() => Shape.Parse("..", ".."));
        }

        [Test]
        public void Constructor_DuplicateCells_Throws()
        {
            Assert.Throws<ArgumentException>(() => new Shape(new[] { new Cell(0, 0), new Cell(0, 0) }));
        }

        [Test]
        public void CommonShapes_HaveExpectedCellCounts()
        {
            Assert.That(Shapes.Single.Cells.Count, Is.EqualTo(1));
            Assert.That(Shapes.Horizontal(3).Cells.Count, Is.EqualTo(3));
            Assert.That(Shapes.Vertical(3).Height, Is.EqualTo(3));
            Assert.That(Shapes.Square2.Cells.Count, Is.EqualTo(4));
            Assert.That(Shapes.L.Cells.Count, Is.EqualTo(4));
            Assert.That(Shapes.T.Cells.Count(), Is.EqualTo(4));
        }
    }
}
