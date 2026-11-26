using System.Linq;
using LokumJam.Core.Data;
using NUnit.Framework;

namespace LokumJam.Core.Tests
{
    public class LevelEditingTests
    {
        static LevelData Empty(int w = 5, int h = 5) => new LevelData { id = "e", width = w, height = h };

        static Cell C(int x, int y) => new Cell(x, y);

        [Test]
        public void AddBlock_CreatesShapeAtTopLeftOfCells()
        {
            var data = Empty();

            int id = LevelEditing.AddBlock(data, new[] { C(2, 1), C(2, 2), C(3, 2) }, BlockColor.Pink);

            Assert.That(id, Is.EqualTo(1));
            var block = data.blocks.Single();
            Assert.That((block.x, block.y), Is.EqualTo((2, 1)));
            Assert.That(block.shape, Is.EqualTo(new[] { "X.", "XX" }));
            Assert.That(block.color, Is.EqualTo("pink"));
            Assert.That(LevelEditing.CellsOf(block), Is.EquivalentTo(new[] { C(2, 1), C(2, 2), C(3, 2) }));
        }

        [Test]
        public void AddBlock_AssignsNextFreeId()
        {
            var data = Empty();
            LevelEditing.AddBlock(data, new[] { C(0, 0) }, BlockColor.Pink);
            LevelEditing.AddBlock(data, new[] { C(1, 1) }, BlockColor.Pink);

            Assert.That(data.blocks.Select(b => b.id), Is.EqualTo(new[] { 1, 2 }));
        }

        [Test]
        public void AddBlock_RejectsOccupiedWallOutsideOrDisconnectedCells()
        {
            var data = Empty();
            LevelEditing.AddBlock(data, new[] { C(0, 0) }, BlockColor.Pink);
            LevelEditing.ToggleWall(data, C(4, 4));

            Assert.That(LevelEditing.AddBlock(data, new[] { C(0, 0), C(1, 0) }, BlockColor.Green), Is.EqualTo(-1));
            Assert.That(LevelEditing.AddBlock(data, new[] { C(4, 4) }, BlockColor.Green), Is.EqualTo(-1));
            Assert.That(LevelEditing.AddBlock(data, new[] { C(5, 0) }, BlockColor.Green), Is.EqualTo(-1));
            Assert.That(LevelEditing.AddBlock(data, new[] { C(2, 2), C(3, 3) }, BlockColor.Green), Is.EqualTo(-1));
            Assert.That(data.blocks.Count, Is.EqualTo(1));
        }

        [Test]
        public void ToggleWall_AddsAndRemoves_ButNotOnBlocks()
        {
            var data = Empty();
            LevelEditing.AddBlock(data, new[] { C(0, 0) }, BlockColor.Pink);

            Assert.That(LevelEditing.ToggleWall(data, C(1, 1)), Is.True);
            Assert.That(LevelEditing.IsWall(data, C(1, 1)), Is.True);
            LevelEditing.ToggleWall(data, C(1, 1));
            Assert.That(LevelEditing.IsWall(data, C(1, 1)), Is.False);
            Assert.That(LevelEditing.ToggleWall(data, C(0, 0)), Is.False);
        }

        [Test]
        public void RemoveAt_RemovesBlockOrWall()
        {
            var data = Empty();
            LevelEditing.AddBlock(data, new[] { C(0, 0), C(1, 0) }, BlockColor.Pink);
            LevelEditing.ToggleWall(data, C(3, 3));

            Assert.That(LevelEditing.RemoveAt(data, C(1, 0)), Is.True);
            Assert.That(LevelEditing.RemoveAt(data, C(3, 3)), Is.True);
            Assert.That(LevelEditing.RemoveAt(data, C(2, 2)), Is.False);
            Assert.That(data.blocks, Is.Empty);
            Assert.That(data.walls, Is.Empty);
        }

        [Test]
        public void RecolorAt_ChangesBlockColor()
        {
            var data = Empty();
            LevelEditing.AddBlock(data, new[] { C(0, 0) }, BlockColor.Pink);

            Assert.That(LevelEditing.RecolorAt(data, C(0, 0), BlockColor.Purple), Is.True);
            Assert.That(data.blocks[0].color, Is.EqualTo("purple"));
        }

        [Test]
        public void SetGate_NormalizesRangeAndReplacesOverlaps()
        {
            var data = Empty();
            LevelEditing.SetGate(data, Side.Top, 3, 1, BlockColor.Pink);   // ters sürükleme
            LevelEditing.SetGate(data, Side.Left, 0, 0, BlockColor.Green); // başka kenar, kalır
            LevelEditing.SetGate(data, Side.Top, 3, 4, BlockColor.Yellow); // ilk kapıyla çakışır

            Assert.That(data.gates.Count, Is.EqualTo(2));
            var top = data.gates.Single(g => g.side == "top");
            Assert.That((top.start, top.length, top.color), Is.EqualTo((3, 2, "yellow")));
            Assert.DoesNotThrow(() => LevelConverter.ToLevel(data));
        }

        [Test]
        public void SetGate_ClampsToEdge()
        {
            var data = Empty(4, 3);
            LevelEditing.SetGate(data, Side.Right, -2, 10, BlockColor.Pink);

            Assert.That((data.gates[0].start, data.gates[0].length), Is.EqualTo((0, 3)));
        }

        [Test]
        public void RemoveGateAt_RemovesGateCoveringIndex()
        {
            var data = Empty();
            LevelEditing.SetGate(data, Side.Bottom, 1, 3, BlockColor.Pink);

            Assert.That(LevelEditing.RemoveGateAt(data, Side.Bottom, 0), Is.False);
            Assert.That(LevelEditing.RemoveGateAt(data, Side.Bottom, 2), Is.True);
            Assert.That(data.gates, Is.Empty);
        }

        [Test]
        public void Resize_DropsWhatNoLongerFits()
        {
            var data = Empty(6, 6);
            LevelEditing.AddBlock(data, new[] { C(0, 0) }, BlockColor.Pink);
            LevelEditing.AddBlock(data, new[] { C(3, 0), C(4, 0) }, BlockColor.Green);
            LevelEditing.ToggleWall(data, C(5, 5));
            LevelEditing.SetGate(data, Side.Top, 2, 5, BlockColor.Pink);
            LevelEditing.SetGate(data, Side.Right, 0, 1, BlockColor.Green);

            LevelEditing.Resize(data, 4, 4);

            Assert.That(data.blocks.Select(b => b.id), Is.EqualTo(new[] { 1 }));
            Assert.That(data.walls, Is.Empty);
            var top = data.gates.Single(g => g.side == "top");
            Assert.That((top.start, top.length), Is.EqualTo((2, 2)));
            Assert.DoesNotThrow(() => LevelConverter.ToLevel(data));
        }

        [Test]
        public void Resize_ClampsToAllowedSize()
        {
            var data = Empty();
            LevelEditing.Resize(data, 1, 99);
            Assert.That((data.width, data.height), Is.EqualTo((LevelEditing.MinSize, LevelEditing.MaxSize)));
        }

        [Test]
        public void Check_ReportsErrorsAndColorWarnings()
        {
            var data = Empty();
            LevelEditing.AddBlock(data, new[] { C(0, 0), C(1, 0), C(2, 0) }, BlockColor.Pink);
            LevelEditing.AddBlock(data, new[] { C(0, 2) }, BlockColor.Green);
            LevelEditing.SetGate(data, Side.Top, 0, 1, BlockColor.Pink);   // 3 genişlikteki pembe sığmaz
            LevelEditing.SetGate(data, Side.Left, 4, 4, BlockColor.Yellow);

            var report = LevelEditing.Check(data);

            Assert.That(report.IsValid, Is.True);
            Assert.That(report.Warnings, Has.Some.Contains("\"green\" renkli blok var ama aynı renkte kapı yok"));
            Assert.That(report.Warnings, Has.Some.Contains("\"yellow\" renkli kapı"));
            Assert.That(report.Warnings, Has.Some.Contains("Blok 1 (pink)"));

            data.walls.Add(new CellData(0, 0)); // blokla çakışan duvar
            Assert.That(LevelEditing.Check(data).IsValid, Is.False);
        }
    }
}
