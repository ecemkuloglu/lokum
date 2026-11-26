using System;
using System.Collections.Generic;
using System.Linq;

namespace LokumJam.Core
{
    /// <summary>
    /// Bir bölümün değişmeyen tanımı: tahta boyutu, duvarlar, bloklar, kapılar ve hamle sınırı.
    /// Oluşturulurken doğrulanır; geçersiz bir bölüm hiç var olamaz.
    /// Oynanan hâli <see cref="Board"/>'dur.
    /// </summary>
    public sealed class Level
    {
        public int Width { get; }
        public int Height { get; }
        public IReadOnlyCollection<Cell> Walls { get; }
        public IReadOnlyList<BlockPlacement> Blocks { get; }
        public IReadOnlyList<Gate> Gates { get; }

        /// <summary>Hamle sınırı; <c>null</c> ise sınır yok (ilk bölümler).</summary>
        public int? MoveLimit { get; }

        public Level(
            int width,
            int height,
            IEnumerable<Cell> walls,
            IEnumerable<BlockPlacement> blocks,
            IEnumerable<Gate> gates,
            int? moveLimit = null)
        {
            if (width < 1 || height < 1)
                throw new ArgumentException($"Tahta en az 1x1 olmalı, {width}x{height} verildi.");
            if (moveLimit.HasValue && moveLimit.Value < 1)
                throw new ArgumentException("Hamle sınırı en az 1 olmalı.", nameof(moveLimit));

            Width = width;
            Height = height;
            MoveLimit = moveLimit;

            var wallSet = new HashSet<Cell>(walls ?? throw new ArgumentNullException(nameof(walls)));
            foreach (var wall in wallSet)
                if (!IsInside(wall))
                    throw new ArgumentException($"Duvar {wall} tahtanın dışında.");
            Walls = wallSet;

            Blocks = (blocks ?? throw new ArgumentNullException(nameof(blocks))).ToList().AsReadOnly();
            ValidateBlocks(wallSet);

            Gates = (gates ?? throw new ArgumentNullException(nameof(gates))).ToList().AsReadOnly();
            foreach (var gate in Gates)
                ValidateGate(gate);
            ValidateGateOverlaps();

            if (Gates.Any(g => g.Locked) && !Blocks.Any(b => b.Block.IsKey))
                throw new ArgumentException("Kilitli kapı var ama onu açacak anahtar lokum yok.");
        }

        public bool IsInside(Cell cell) => cell.X >= 0 && cell.Y >= 0 && cell.X < Width && cell.Y < Height;

        void ValidateBlocks(HashSet<Cell> walls)
        {
            var ids = new HashSet<int>();
            var occupied = new Dictionary<Cell, int>();

            foreach (var placement in Blocks)
            {
                var block = placement.Block;
                if (!ids.Add(block.Id))
                    throw new ArgumentException($"Blok kimliği {block.Id} birden fazla kez kullanılmış.");

                foreach (var offset in block.Shape.Cells)
                {
                    var cell = placement.Position + offset;
                    if (!IsInside(cell))
                        throw new ArgumentException($"Blok {block.Id}, {cell} hücresinde tahtanın dışına taşıyor.");
                    if (walls.Contains(cell))
                        throw new ArgumentException($"Blok {block.Id}, {cell} hücresinde duvarın üstünde.");
                    if (occupied.TryGetValue(cell, out int other))
                        throw new ArgumentException($"Blok {block.Id} ve blok {other}, {cell} hücresinde çakışıyor.");
                    occupied[cell] = block.Id;
                }
            }
        }

        void ValidateGate(Gate gate)
        {
            int edgeLength = gate.Side == Side.Top || gate.Side == Side.Bottom ? Width : Height;
            if (gate.Length < 1)
                throw new ArgumentException($"{gate}: kapı uzunluğu en az 1 olmalı.");
            if (gate.Start < 0 || gate.End >= edgeLength)
                throw new ArgumentException($"{gate}: kapı kenarın dışına taşıyor (kenar uzunluğu {edgeLength}).");
        }

        void ValidateGateOverlaps()
        {
            for (int i = 0; i < Gates.Count; i++)
                for (int j = i + 1; j < Gates.Count; j++)
                {
                    var a = Gates[i];
                    var b = Gates[j];
                    if (a.Side == b.Side && a.Start <= b.End && b.Start <= a.End)
                        throw new ArgumentException($"{a} ve {b} aynı kenarda üst üste biniyor.");
                }
        }
    }
}
