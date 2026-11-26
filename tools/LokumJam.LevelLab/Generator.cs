using System;
using System.Collections.Generic;
using System.Linq;
using LokumJam.Core;
using LokumJam.Core.Data;

namespace LokumJam.LevelLab
{
    /// <summary>
    /// Rastgele bölüm adayı üretir; çözücüyle süzer. Amaç tasarımcıya ham malzeme vermek:
    /// adaylar elle seçilip düzenlenir, olduğu gibi oyuna konmaz.
    /// </summary>
    sealed class Generator
    {
        public int Width = 6, Height = 6;
        public int Blocks = 5;
        public int Walls;
        public int Colors = 5;
        public string[] ShapePool = { "X", "XX", "X/X", "XXX", "X/X/X", "XX/XX", "X./X./XX", "XXX/.X." };

        readonly Random _random;

        public Generator(int seed) { _random = new Random(seed); }

        public LevelData TryCreate(string id)
        {
            var data = new LevelData { id = id, name = id, width = Width, height = Height };
            var colors = Enum.GetValues(typeof(BlockColor)).Cast<BlockColor>().Take(Colors).OrderBy(_ => _random.Next()).ToList();

            for (int i = 0; i < Walls; i++)
                LevelEditing.ToggleWall(data, new Cell(_random.Next(Width), _random.Next(Height)));

            for (int i = 0, attempts = 0; i < Blocks && attempts < 200; attempts++)
            {
                var shape = Shape.Parse(ShapePool[_random.Next(ShapePool.Length)].Split('/'));
                var at = new Cell(_random.Next(Width - shape.Width + 1), _random.Next(Height - shape.Height + 1));
                var color = colors[i % colors.Count];
                if (LevelEditing.AddBlock(data, shape.Cells.Select(c => c + at), color) < 0) continue;
                i++;
            }
            if (data.blocks.Count < Blocks) return null;

            // Her renk için tek kapı; o renkteki en geniş bloğa sığacak kadar uzun.
            foreach (var group in data.blocks.GroupBy(b => b.color))
            {
                var color = LevelConverter.ParseColor(group.Key);
                bool placed = false;
                for (int attempt = 0; attempt < 30 && !placed; attempt++)
                {
                    var side = (Side)_random.Next(4);
                    bool horizontalEdge = side == Side.Top || side == Side.Bottom;
                    int need = group.Max(b => horizontalEdge ? b.shape[0].Length : b.shape.Count);
                    int edge = LevelEditing.EdgeLength(data, side);
                    int length = Math.Min(edge, need + (_random.Next(3) == 0 ? 1 : 0));
                    int start = _random.Next(edge - length + 1);
                    if (Enumerable.Range(start, length).Any(i => LevelEditing.GateAt(data, side, i) != null)) continue;
                    placed = LevelEditing.SetGate(data, side, start, start + length - 1, color);
                }
                if (!placed) return null;
            }
            return data;
        }
    }
}
