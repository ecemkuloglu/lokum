using System.Collections.Generic;
using System.Linq;
using LokumJam.Core.Data;
using NUnit.Framework;

namespace LokumJam.Core.Tests
{
    public class LevelConverterTests
    {
        static LevelData Sample()
        {
            return new LevelData
            {
                id = "test",
                name = "Deneme",
                width = 5,
                height = 4,
                moveLimit = 7,
                walls = { new CellData(4, 3) },
                blocks =
                {
                    new BlockData { id = 1, color = "pink", x = 0, y = 0, shape = { "X.", "XX" } },
                    new BlockData { id = 2, color = "green", x = 3, y = 0, shape = { "X", "X" } },
                },
                gates = { new GateData { side = "top", start = 0, length = 2, color = "pink" } },
            };
        }

        [Test]
        public void ToLevel_ReadsAllFields()
        {
            var level = LevelConverter.ToLevel(Sample());

            Assert.That(level.Width, Is.EqualTo(5));
            Assert.That(level.Height, Is.EqualTo(4));
            Assert.That(level.MoveLimit, Is.EqualTo(7));
            Assert.That(level.Walls, Is.EquivalentTo(new[] { new Cell(4, 3) }));
            Assert.That(level.Blocks[0].Block.Color, Is.EqualTo(BlockColor.Pink));
            Assert.That(level.Blocks[0].Block.Shape.Cells.Count, Is.EqualTo(3));
            Assert.That(level.Blocks[1].Position, Is.EqualTo(new Cell(3, 0)));
            Assert.That(level.Gates[0].Side, Is.EqualTo(Side.Top));
        }

        [Test]
        public void ZeroMoveLimit_MeansUnlimited()
        {
            var data = Sample();
            data.moveLimit = 0;
            Assert.That(LevelConverter.ToLevel(data).MoveLimit, Is.Null);
        }

        [Test]
        public void ShapeWithEmptyBorder_KeepsCellsInPlace()
        {
            // Şeklin ilk sütunu boş: dolu hücre aslında (x+1, y).
            var data = Sample();
            data.blocks[1] = new BlockData { id = 2, color = "green", x = 2, y = 1, shape = { ".X" } };

            Assert.That(LevelConverter.ToLevel(data).Blocks[1].Position, Is.EqualTo(new Cell(3, 1)));
        }

        [Test]
        public void ColorAndSideNames_AreCaseInsensitive()
        {
            var data = Sample();
            data.blocks[0].color = "PINK";
            data.gates[0].side = "Top";
            Assert.DoesNotThrow(() => LevelConverter.ToLevel(data));
        }

        [TestCase("mavi")]
        [TestCase("3")]
        [TestCase("")]
        public void UnknownColor_ThrowsReadableError(string color)
        {
            var data = Sample();
            data.blocks[0].color = color;

            var e = Assert.Throws<LevelFormatException>(() => LevelConverter.ToLevel(data));
            Assert.That(e.Message, Does.Contain("Bölüm test").And.Contain("pink"));
        }

        [Test]
        public void InvalidLevel_WrapsRuleErrorWithLevelId()
        {
            var data = Sample();
            data.blocks[1].x = 0; // pembe ile çakışır

            var e = Assert.Throws<LevelFormatException>(() => LevelConverter.ToLevel(data));
            Assert.That(e.Message, Does.StartWith("Bölüm test:").And.Contain("çakışıyor"));
        }

        [Test]
        public void UnsupportedVersion_Throws()
        {
            var data = Sample();
            data.version = 99;
            Assert.Throws<LevelFormatException>(() => LevelConverter.ToLevel(data));
        }

        [Test]
        public void FromLevel_ThenToLevel_RoundTrips()
        {
            var original = LevelConverter.ToLevel(Sample());
            var copy = LevelConverter.ToLevel(LevelConverter.FromLevel(original, "test", "Deneme"));

            Assert.That(copy.Width, Is.EqualTo(original.Width));
            Assert.That(copy.MoveLimit, Is.EqualTo(original.MoveLimit));
            Assert.That(copy.Walls, Is.EquivalentTo(original.Walls));
            Assert.That(copy.Blocks.Select(b => (b.Block.Id, b.Block.Color, b.Position, b.Block.Shape.ToString())),
                Is.EqualTo(original.Blocks.Select(b => (b.Block.Id, b.Block.Color, b.Position, b.Block.Shape.ToString()))));
            Assert.That(copy.Gates.Select(g => g.ToString()), Is.EqualTo(original.Gates.Select(g => g.ToString())));
        }

        [Test]
        public void Json_RoundTrips()
        {
            var json = LevelJson.Write(Sample());
            var back = LevelJson.Read(json);

            Assert.That(json, Does.Contain("\"color\": \"pink\""));
            Assert.That(LevelJson.Write(back), Is.EqualTo(json));
        }

        [Test]
        public void OverlappingGatesOnSameSide_AreRejected()
        {
            var data = Sample();
            data.gates.Add(new GateData { side = "top", start = 1, length = 2, color = "green" });
            Assert.Throws<LevelFormatException>(() => LevelConverter.ToLevel(data));
        }
    }
}
