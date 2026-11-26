using System.Collections.Generic;
using LokumJam.Core;
using UnityEngine;

namespace LokumJam.Game
{
    /// <summary>
    /// Tahtanın görseli: zemin karoları, duvarlar, kapılar ve blok görselleri.
    /// Bir hücre 1 dünya birimidir; tahta orijine ortalanır.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        const float GateThickness = 0.28f;
        const float GateGap = 0.08f;

        readonly Dictionary<int, BlockView> _blocks = new Dictionary<int, BlockView>();
        Board _board;

        public IReadOnlyDictionary<int, BlockView> Blocks => _blocks;

        public void Build(Board board)
        {
            Clear();
            _board = board;

            for (int x = 0; x < board.Width; x++)
            {
                for (int y = 0; y < board.Height; y++)
                {
                    var cell = new Cell(x, y);
                    var color = board.IsWall(cell) ? PlaceholderArt.Wall : ((x + y) % 2 == 0 ? PlaceholderArt.Tile : PlaceholderArt.TileAlt);
                    PlaceholderArt.CreateQuad(board.IsWall(cell) ? "Wall" : "Tile", transform, CellToLocal(cell), Vector2.one, color, board.IsWall(cell) ? 1 : 0);
                }
            }

            foreach (var gate in board.Level.Gates)
                BuildGate(gate);

            foreach (var block in board.Blocks)
            {
                var view = BlockView.Create(block, transform);
                view.transform.localPosition = CellToLocal(board.PositionOf(block.Id));
                _blocks.Add(block.Id, view);
            }
        }

        public void Clear()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);
            _blocks.Clear();
        }

        public BlockView ViewOf(int blockId) => _blocks.TryGetValue(blockId, out var view) ? view : null;

        public void Forget(int blockId) => _blocks.Remove(blockId);

        /// <summary>Hücre merkezinin yerel konumu.</summary>
        public Vector3 CellToLocal(Cell cell)
        {
            return new Vector3(cell.X - (_board.Width - 1) / 2f, (_board.Height - 1) / 2f - cell.Y, 0f);
        }

        public Cell WorldToCell(Vector3 world)
        {
            var local = transform.InverseTransformPoint(world);
            int x = Mathf.RoundToInt(local.x + (_board.Width - 1) / 2f);
            int y = Mathf.RoundToInt((_board.Height - 1) / 2f - local.y);
            return new Cell(x, y);
        }

        /// <summary>Tahta yönündeki birim vektörün yerel karşılığı (tahtada aşağı = dünyada -y).</summary>
        public static Vector3 ToLocalVector(Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return Vector3.up;
                case Direction.Down: return Vector3.down;
                case Direction.Left: return Vector3.left;
                default: return Vector3.right;
            }
        }

        void BuildGate(Gate gate)
        {
            float halfW = _board.Width / 2f;
            float halfH = _board.Height / 2f;
            float offset = GateGap + GateThickness / 2f;
            bool horizontalEdge = gate.Side == Side.Top || gate.Side == Side.Bottom;

            // Kapının kenar boyunca merkezi (hücre indeksinden yerel koordinata).
            float along = (gate.Start + gate.End) / 2f;
            Vector2 position;
            switch (gate.Side)
            {
                case Side.Top: position = new Vector2(along - (_board.Width - 1) / 2f, halfH + offset); break;
                case Side.Bottom: position = new Vector2(along - (_board.Width - 1) / 2f, -halfH - offset); break;
                case Side.Left: position = new Vector2(-halfW - offset, (_board.Height - 1) / 2f - along); break;
                default: position = new Vector2(halfW + offset, (_board.Height - 1) / 2f - along); break;
            }

            float length = gate.Length - 0.1f;
            var size = horizontalEdge ? new Vector2(length, GateThickness) : new Vector2(GateThickness, length);
            PlaceholderArt.CreateQuad($"Gate {gate.Side} {gate.Color}", transform, position, size, PlaceholderArt.ColorOf(gate.Color), 2);
        }
    }
}
