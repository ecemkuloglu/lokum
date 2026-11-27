using System;
using System.Collections.Generic;
using System.Linq;

namespace LokumJam.Core.Data
{
    /// <summary>Bölüm dosyasının denetim sonucu. Hatalar bölümü oynanamaz yapar, uyarılar yapmaz.</summary>
    public sealed class LevelReport
    {
        public List<string> Errors { get; } = new List<string>();
        public List<string> Warnings { get; } = new List<string>();
        public bool IsValid => Errors.Count == 0;
    }

    /// <summary>
    /// Bölüm editörünün düzenleme işlemleri. Unity'den bağımsız; editör penceresi yalnızca
    /// tıklamaları bu metotlara iletir. Her işlem kuralı bozacaksa hiçbir şey değiştirmez ve false/-1 döner.
    /// </summary>
    public static class LevelEditing
    {
        public const int MinSize = 3;
        public const int MaxSize = 12;

        // --- Sorgular ---

        public static bool IsInside(LevelData data, Cell cell) =>
            cell.X >= 0 && cell.Y >= 0 && cell.X < data.width && cell.Y < data.height;

        public static bool IsWall(LevelData data, Cell cell) => data.walls.Any(w => w.x == cell.X && w.y == cell.Y);

        /// <summary>Bloğun tahtada kapladığı hücreler.</summary>
        public static IEnumerable<Cell> CellsOf(BlockData block)
        {
            for (int y = 0; y < block.shape.Count; y++)
                for (int x = 0; x < block.shape[y].Length; x++)
                    if (block.shape[y][x] == 'X' || block.shape[y][x] == 'x')
                        yield return new Cell(block.x + x, block.y + y);
        }

        public static BlockData BlockAt(LevelData data, Cell cell) => data.blocks.FirstOrDefault(b => CellsOf(b).Contains(cell));

        public static int EdgeLength(LevelData data, Side side) => side == Side.Top || side == Side.Bottom ? data.width : data.height;

        public static GateData GateAt(LevelData data, Side side, int index)
        {
            string name = LevelConverter.SideName(side);
            return data.gates.FirstOrDefault(g => g.side == name && index >= g.start && index < g.start + g.length);
        }

        // --- Düzenleme ---

        /// <summary>Boş hücreye duvar koyar, duvarı kaldırır. Blok olan hücrede bir şey yapmaz.</summary>
        public static bool ToggleWall(LevelData data, Cell cell)
        {
            if (!IsInside(data, cell) || BlockAt(data, cell) != null) return false;
            int removed = data.walls.RemoveAll(w => w.x == cell.X && w.y == cell.Y);
            if (removed == 0) data.walls.Add(new CellData(cell.X, cell.Y));
            return true;
        }

        /// <summary>
        /// Verilen hücrelerden yeni blok oluşturur. Hücreler tahtada, boş ve birbirine bağlı (kenardan komşu)
        /// olmalı. Yeni bloğun kimliğini, olmazsa -1 döner.
        /// </summary>
        public static int AddBlock(LevelData data, IEnumerable<Cell> cells, BlockColor color)
        {
            var set = new HashSet<Cell>(cells);
            if (set.Count == 0) return -1;
            foreach (var cell in set)
                if (!IsInside(data, cell) || IsWall(data, cell) || BlockAt(data, cell) != null)
                    return -1;
            if (!IsConnected(set)) return -1;

            int id = data.blocks.Count == 0 ? 1 : data.blocks.Max(b => b.id) + 1;
            int minX = set.Min(c => c.X), minY = set.Min(c => c.Y);
            var shape = new Shape(set);
            data.blocks.Add(new BlockData
            {
                id = id,
                color = LevelConverter.ColorName(color),
                x = minX,
                y = minY,
                shape = shape.ToRows().ToList(),
            });
            return id;
        }

        /// <summary>Hücredeki bloğu, yoksa duvarı siler.</summary>
        public static bool RemoveAt(LevelData data, Cell cell)
        {
            var block = BlockAt(data, cell);
            if (block != null)
            {
                data.blocks.Remove(block);
                return true;
            }
            return data.walls.RemoveAll(w => w.x == cell.X && w.y == cell.Y) > 0;
        }

        /// <summary>Bloğun rengini değiştirir.</summary>
        public static bool RecolorAt(LevelData data, Cell cell, BlockColor color)
        {
            var block = BlockAt(data, cell);
            if (block == null) return false;
            block.color = LevelConverter.ColorName(color);
            return true;
        }

        /// <summary>
        /// Kenarda <paramref name="from"/> ile <paramref name="to"/> arasına (ikisi dahil, sıra fark etmez) kapı koyar.
        /// Aynı kenarda çakışan kapılar silinir.
        /// </summary>
        public static bool SetGate(LevelData data, Side side, int from, int to, BlockColor color)
        {
            int edge = EdgeLength(data, side);
            int start = Math.Max(0, Math.Min(from, to));
            int end = Math.Min(edge - 1, Math.Max(from, to));
            if (start > end) return false;

            string sideName = LevelConverter.SideName(side);
            data.gates.RemoveAll(g => g.side == sideName && g.start <= end && start <= g.start + g.length - 1);
            data.gates.Add(new GateData { side = sideName, start = start, length = end - start + 1, color = LevelConverter.ColorName(color) });
            return true;
        }

        /// <summary>
        /// Sol üst köşesi <paramref name="topLeft"/> olan 3x3 alana simit koyar. Alan tahtada ve halka hücreleri boşsa
        /// yeni kimliği, değilse -1 döner. Ortadaki hücre boş kalabilir de dolu da olabilir.
        /// </summary>
        public static int AddSimit(LevelData data, Cell topLeft, BlockColor color)
        {
            var ring = SimitBlock.RingShape.Cells.Select(c => c + topLeft).ToList();
            if (ring.Any(c => !IsInside(data, c) || IsWall(data, c) || BlockAt(data, c) != null)) return -1;
            int id = data.blocks.Count == 0 ? 1 : data.blocks.Max(b => b.id) + 1;
            data.blocks.Add(new BlockData
            {
                id = id, color = LevelConverter.ColorName(color), x = topLeft.X, y = topLeft.Y,
                shape = SimitBlock.RingShape.ToRows().ToList(), kind = LevelConverter.SimitKind,
            });
            return id;
        }

        /// <summary>Hücredeki bloğu anahtar lokum yapar ya da anahtarını alır.</summary>
        public static bool ToggleKeyAt(LevelData data, Cell cell)
        {
            var block = BlockAt(data, cell);
            if (block == null || !string.IsNullOrEmpty(block.kind)) return false;
            block.key = !block.key;
            return true;
        }

        /// <summary>Kenardaki kapıyı kilitler ya da kilidini kaldırır.</summary>
        public static bool ToggleLockAt(LevelData data, Side side, int index)
        {
            var gate = GateAt(data, side, index);
            if (gate == null) return false;
            gate.locked = !gate.locked;
            return true;
        }

        public static bool RemoveGateAt(LevelData data, Side side, int index)
        {
            var gate = GateAt(data, side, index);
            return gate != null && data.gates.Remove(gate);
        }

        /// <summary>
        /// Tahtayı yeniden boyutlandırır. Dışarıda kalan duvarlar ve bloklar silinir,
        /// kapılar kısaltılır ya da silinir.
        /// </summary>
        public static void Resize(LevelData data, int width, int height)
        {
            data.width = Math.Max(MinSize, Math.Min(MaxSize, width));
            data.height = Math.Max(MinSize, Math.Min(MaxSize, height));

            data.walls.RemoveAll(w => !IsInside(data, new Cell(w.x, w.y)));
            data.blocks.RemoveAll(b => CellsOf(b).Any(c => !IsInside(data, c)));

            foreach (var gate in data.gates.ToList())
            {
                int edge = EdgeLength(data, LevelConverter.ParseSide(gate.side));
                if (gate.start >= edge) data.gates.Remove(gate);
                else gate.length = Math.Min(gate.length, edge - gate.start);
            }
        }

        // --- Denetim ---

        /// <summary>Bölümü oynanabilirlik açısından denetler. Çözülebilirliği 4. adımdaki çözücü denetleyecek.</summary>
        public static LevelReport Check(LevelData data)
        {
            var report = new LevelReport();
            try
            {
                LevelConverter.ToLevel(data);
            }
            catch (LevelFormatException e)
            {
                report.Errors.Add(e.Message);
                return report;
            }

            if (string.IsNullOrWhiteSpace(data.id)) report.Warnings.Add("Bölümün kimliği (id) boş.");
            if (data.blocks.Count == 0) report.Warnings.Add("Tahtada hiç blok yok.");

            var gateColors = new HashSet<string>(data.gates.Select(g => g.color));
            var blockColors = new HashSet<string>(data.blocks.Select(b => b.color));
            foreach (var color in blockColors.Where(c => !gateColors.Contains(c)).OrderBy(c => c))
                report.Warnings.Add($"\"{color}\" renkli blok var ama aynı renkte kapı yok; bu bloklar çıkamaz.");
            foreach (var color in gateColors.Where(c => !blockColors.Contains(c)).OrderBy(c => c))
                report.Warnings.Add($"\"{color}\" renkli kapı var ama aynı renkte blok yok.");

            // Üst/alt kapıdan geçmek için bloğun genişliği, sol/sağ kapıdan geçmek için yüksekliği sığmalı.
            foreach (var block in data.blocks.Where(b => gateColors.Contains(b.color)))
            {
                var shape = Shape.Parse(block.shape.ToArray());
                bool fits = data.gates.Any(g =>
                    g.color == block.color &&
                    g.length >= (g.side == "top" || g.side == "bottom" ? shape.Width : shape.Height));
                if (!fits)
                    report.Warnings.Add($"Blok {block.id} ({block.color}) aynı renkteki hiçbir kapıdan geçemeyecek kadar geniş.");
            }

            // Anahtar lokum kilitli kapıdan çıkamaz (kilitler ancak bütün anahtarlar çıkınca açılır).
            foreach (var block in data.blocks.Where(b => b.key))
                if (!data.gates.Any(g => g.color == block.color && !g.locked))
                    report.Warnings.Add($"Anahtar lokum {block.id} ({block.color}): kendi renginde kilitsiz kapı yok; hiç çıkamaz.");
            if (data.blocks.Any(b => b.key) && !data.gates.Any(g => g.locked))
                report.Warnings.Add("Anahtar lokum var ama kilitli kapı yok.");

            return report;
        }

        static bool IsConnected(HashSet<Cell> cells)
        {
            var start = cells.First();
            var seen = new HashSet<Cell> { start };
            var queue = new Queue<Cell>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                for (var d = Direction.Up; d <= Direction.Right; d++)
                {
                    var next = cell.Offset(d);
                    if (cells.Contains(next) && seen.Add(next)) queue.Enqueue(next);
                }
            }
            return seen.Count == cells.Count;
        }
    }
}
