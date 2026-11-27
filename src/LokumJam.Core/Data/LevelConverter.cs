using System;
using System.Collections.Generic;
using System.Linq;

namespace LokumJam.Core.Data
{
    /// <summary>Bölüm dosyası okunamadığında veya kurallara aykırı olduğunda atılır.</summary>
    public sealed class LevelFormatException : Exception
    {
        public LevelFormatException(string message, Exception inner = null) : base(message, inner) { }
    }

    /// <summary><see cref="LevelData"/> (dosya) ile <see cref="Level"/> (oyun) arasında çeviri.</summary>
    public static class LevelConverter
    {
        public static Level ToLevel(LevelData data)
        {
            if (data == null) throw new LevelFormatException("Bölüm verisi boş.");
            string where = string.IsNullOrEmpty(data.id) ? "Bölüm" : $"Bölüm {data.id}";

            if (data.version != LevelData.CurrentVersion)
                throw new LevelFormatException($"{where}: desteklenmeyen sürüm {data.version} (beklenen {LevelData.CurrentVersion}).");
            if (data.moveLimit < 0)
                throw new LevelFormatException($"{where}: hamle sınırı negatif olamaz.");

            try
            {
                var walls = (data.walls ?? new List<CellData>()).Select(c => new Cell(c.x, c.y));
                var blocks = (data.blocks ?? new List<BlockData>()).Select(ToPlacement).ToList();
                var gates = (data.gates ?? new List<GateData>()).Select(ToGate).ToList();
                return new Level(data.width, data.height, walls, blocks, gates, data.moveLimit == 0 ? (int?)null : data.moveLimit);
            }
            catch (LevelFormatException e)
            {
                throw new LevelFormatException($"{where}: {e.Message}", e);
            }
            catch (ArgumentException e)
            {
                throw new LevelFormatException($"{where}: {e.Message}", e);
            }
        }

        public static LevelData FromLevel(Level level, string id, string name)
        {
            return new LevelData
            {
                id = id ?? "",
                name = name ?? "",
                width = level.Width,
                height = level.Height,
                moveLimit = level.MoveLimit ?? 0,
                walls = level.Walls.OrderBy(c => c.Y).ThenBy(c => c.X).Select(c => new CellData(c.X, c.Y)).ToList(),
                blocks = level.Blocks.Select(p => new BlockData
                {
                    id = p.Block.Id,
                    color = ColorName(p.Block.Color),
                    x = p.Position.X,
                    y = p.Position.Y,
                    shape = p.Block.Shape.ToRows().ToList(),
                    key = p.Block.IsKey,
                    kind = p.Block is SimitBlock ? SimitKind : "",
                }).ToList(),
                gates = level.Gates.Select(g => new GateData
                {
                    side = SideName(g.Side),
                    start = g.Start,
                    length = g.Length,
                    color = ColorName(g.Color),
                    locked = g.Locked,
                }).ToList(),
            };
        }

        // --- Adlar ---

        public const string SimitKind = "simit";

        public static string ColorName(BlockColor color) => color.ToString().ToLowerInvariant();

        public static string SideName(Side side) => side.ToString().ToLowerInvariant();

        public static BlockColor ParseColor(string text) => ParseName<BlockColor>(text, "renk");

        public static Side ParseSide(string text) => ParseName<Side>(text, "kenar");

        static T ParseName<T>(string text, string what) where T : struct, Enum
        {
            // Enum.TryParse "3" gibi sayıları da kabul eder; yalnızca adları kabul ediyoruz.
            if (!string.IsNullOrEmpty(text) && char.IsLetter(text[0]) && Enum.TryParse<T>(text, true, out var value))
                return value;
            string valid = string.Join(", ", Enum.GetNames(typeof(T)).Select(n => n.ToLowerInvariant()));
            throw new LevelFormatException($"Bilinmeyen {what} \"{text}\". Geçerli değerler: {valid}.");
        }

        static BlockPlacement ToPlacement(BlockData data)
        {
            if (data.shape == null || data.shape.Count == 0)
                throw new LevelFormatException($"Blok {data.id}: şekil boş.");

            Shape shape;
            try
            {
                shape = Shape.Parse(data.shape.ToArray());
            }
            catch (ArgumentException e)
            {
                throw new LevelFormatException($"Blok {data.id}: {e.Message}", e);
            }

            // Shape.Parse boş kenarları kırpar; dosyadaki konum kırpılmış şekle göre kaydırılır.
            var firstFilled = FirstFilledCorner(data.shape);
            var position = new Cell(data.x + firstFilled.X, data.y + firstFilled.Y);
            var color = ParseColor(data.color);
            Block block;
            switch ((data.kind ?? "").Trim().ToLowerInvariant())
            {
                case "":
                    block = data.key ? new KeyBlock(data.id, color, shape) : new Block(data.id, color, shape);
                    break;
                case SimitKind:
                    if (shape.ToString() != SimitBlock.RingShape.ToString())
                        throw new LevelFormatException($"Blok {data.id}: simit 3x3 halka olmalı (XXX/X.X/XXX), şekil {shape}.");
                    if (data.key)
                        throw new LevelFormatException($"Blok {data.id}: simit anahtar lokum olamaz.");
                    block = new SimitBlock(data.id, color);
                    break;
                default:
                    throw new LevelFormatException($"Blok {data.id}: bilinmeyen blok türü \"{data.kind}\".");
            }
            return new BlockPlacement(block, position);
        }

        static Cell FirstFilledCorner(List<string> rows)
        {
            int minX = int.MaxValue, minY = int.MaxValue;
            for (int y = 0; y < rows.Count; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (rows[y][x] == 'X' || rows[y][x] == 'x')
                    {
                        minX = Math.Min(minX, x);
                        minY = Math.Min(minY, y);
                    }
            return new Cell(minX, minY);
        }

        static Gate ToGate(GateData data) => new Gate(ParseSide(data.side), data.start, data.length, ParseColor(data.color), data.locked);
    }
}
