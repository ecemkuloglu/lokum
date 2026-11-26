using System;
using System.Collections.Generic;
using System.Linq;

namespace LokumJam.Core
{
    /// <summary>
    /// Bloğun şekli: birim karelerin göreli konumları. Her zaman (0,0)'a hizalanır,
    /// yani en soldaki hücrenin X'i ve en üstteki hücrenin Y'si 0'dır.
    /// </summary>
    public sealed class Shape
    {
        public IReadOnlyList<Cell> Cells { get; }
        public int Width { get; }
        public int Height { get; }

        public Shape(IEnumerable<Cell> cells)
        {
            if (cells == null) throw new ArgumentNullException(nameof(cells));
            var list = cells.ToList();
            if (list.Count == 0) throw new ArgumentException("Şekil en az bir hücre içermeli.", nameof(cells));
            if (list.Distinct().Count() != list.Count) throw new ArgumentException("Şekilde aynı hücre birden fazla kez var.", nameof(cells));

            int minX = list.Min(c => c.X);
            int minY = list.Min(c => c.Y);
            Cells = list.Select(c => new Cell(c.X - minX, c.Y - minY)).ToList().AsReadOnly();
            Width = Cells.Max(c => c.X) + 1;
            Height = Cells.Max(c => c.Y) + 1;
        }

        /// <summary>
        /// Satır satır metinden şekil oluşturur. 'X' dolu, diğer her karakter boş hücredir.
        /// Örnek: <c>Shape.Parse("X.", "XX")</c> bir L şeklidir.
        /// </summary>
        public static Shape Parse(params string[] rows)
        {
            if (rows == null) throw new ArgumentNullException(nameof(rows));
            var cells = new List<Cell>();
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (rows[y][x] == 'X' || rows[y][x] == 'x')
                        cells.Add(new Cell(x, y));
            return new Shape(cells);
        }

        /// <summary><see cref="Parse"/>'ın tersi: her satır bir string, 'X' dolu, '.' boş.</summary>
        public string[] ToRows()
        {
            var rows = new string[Height];
            for (int y = 0; y < Height; y++)
            {
                var chars = new char[Width];
                for (int x = 0; x < Width; x++)
                    chars[x] = Cells.Contains(new Cell(x, y)) ? 'X' : '.';
                rows[y] = new string(chars);
            }
            return rows;
        }

        public override string ToString() => string.Join("/", ToRows());
    }

    /// <summary>Sık kullanılan şekiller.</summary>
    public static class Shapes
    {
        public static readonly Shape Single = Shape.Parse("X");
        public static readonly Shape Square2 = Shape.Parse("XX", "XX");
        public static readonly Shape L = Shape.Parse("X.", "X.", "XX");
        public static readonly Shape T = Shape.Parse("XXX", ".X.");

        public static Shape Horizontal(int length) => Shape.Parse(new string('X', length));

        public static Shape Vertical(int length) => Shape.Parse(Enumerable.Repeat("X", length).ToArray());
    }
}
