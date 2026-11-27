using System;
using System.Collections.Generic;
using System.Linq;

namespace LokumJam.Core
{
    /// <summary>
    /// Bir bölümün oynanan hâli: blokların konumları, kalan hamleler ve oyun durumu.
    /// Unity'den bağımsızdır; görsel katman yalnızca bu sınıfı okur ve <see cref="Move"/> çağırır.
    /// </summary>
    public sealed class Board
    {
        const int Empty = -1;
        const int Wall = -2;

        public Level Level { get; }
        public int Width => Level.Width;
        public int Height => Level.Height;

        public int MovesUsed { get; private set; }
        public GameStatus Status { get; private set; }

        /// <summary>Kalan hamle; sınırsız bölümde <c>null</c>.</summary>
        public int? MovesLeft => Level.MoveLimit.HasValue ? Level.MoveLimit.Value - MovesUsed : (int?)null;

        // Hücre başına içerik: blok kimliği, Empty veya Wall. [x, y]
        readonly int[,] _grid;
        readonly Dictionary<int, Block> _blocks;
        readonly Dictionary<int, Cell> _positions;
        int _keysLeft; // tahtada kalan anahtar lokum sayısı

        /// <summary>Kilitli kapılar açık mı? Tahtada anahtar lokum kalmayınca açılır.</summary>
        public bool LocksOpen => _keysLeft == 0;

        /// <summary>Tahtada kalan anahtar lokum sayısı.</summary>
        public int KeysLeft => _keysLeft;

        public Board(Level level)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));
            _grid = new int[level.Width, level.Height];
            _blocks = new Dictionary<int, Block>();
            _positions = new Dictionary<int, Cell>();

            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    _grid[x, y] = Empty;
            foreach (var wall in level.Walls)
                _grid[wall.X, wall.Y] = Wall;

            foreach (var placement in level.Blocks)
            {
                _blocks.Add(placement.Block.Id, placement.Block);
                _positions.Add(placement.Block.Id, placement.Position);
                Stamp(placement.Block, placement.Position, placement.Block.Id);
                if (placement.Block.IsKey) _keysLeft++;
            }

            UpdateStatus();
        }

        Board(Board other)
        {
            Level = other.Level;
            MovesUsed = other.MovesUsed;
            Status = other.Status;
            _grid = (int[,])other._grid.Clone();
            _blocks = new Dictionary<int, Block>(other._blocks);
            _positions = new Dictionary<int, Cell>(other._positions);
            _keysLeft = other._keysLeft;
        }

        /// <summary>Bağımsız bir kopya. Çözücü ve geri alma için.</summary>
        public Board Clone() => new Board(this);

        // --- Sorgular ---

        /// <summary>Tahtada kalan bloklar.</summary>
        public IEnumerable<Block> Blocks => _blocks.Values;

        public int BlockCount => _blocks.Count;

        public bool Contains(int blockId) => _blocks.ContainsKey(blockId);

        public Cell PositionOf(int blockId)
        {
            if (!_positions.TryGetValue(blockId, out var position))
                throw new KeyNotFoundException($"Blok {blockId} tahtada değil.");
            return position;
        }

        public bool IsWall(Cell cell) => Level.IsInside(cell) && _grid[cell.X, cell.Y] == Wall;

        /// <summary>Hücredeki blok; boşsa, duvarsa veya tahta dışıysa <c>null</c>.</summary>
        public Block BlockAt(Cell cell)
        {
            if (!Level.IsInside(cell)) return null;
            int id = _grid[cell.X, cell.Y];
            return id >= 0 ? _blocks[id] : null;
        }

        /// <summary>
        /// Blok bu yönde en fazla kaç hücre ilerleyebilir (çıkış hariç)? Simit geçitlerinin içinden geçilen hücreler de
        /// sayılır; bu yüzden her ara konumda durulamayabilir, bkz. <see cref="CanStop"/>.
        /// </summary>
        public int MaxSlide(int blockId, Direction direction)
        {
            var block = _blocks[blockId];
            var position = _positions[blockId];
            int steps = 0;
            while (CanPass(block, position.Offset(direction, steps + 1), direction))
                steps++;
            return steps;
        }

        /// <summary>Blok bu yönde <paramref name="steps"/> hücre ilerleyip orada durabilir mi? (Geçitlerin üstünde durulamaz.)</summary>
        public bool CanStop(int blockId, Direction direction, int steps) =>
            steps >= 1 && steps <= MaxSlide(blockId, direction) && CanStopWithinReach(blockId, direction, steps);

        /// <summary><see cref="CanStop"/>, ama <paramref name="steps"/>'in erişim içinde olduğu zaten biliniyorsa (çözücü için hızlı).</summary>
        internal bool CanStopWithinReach(int blockId, Direction direction, int steps) =>
            CanOccupy(_blocks[blockId], _positions[blockId].Offset(direction, steps));

        /// <summary>Blok bu yönde sonuna kadar kayarsa kapıdan çıkar mı?</summary>
        public bool WouldExit(int blockId, Direction direction)
        {
            var block = _blocks[blockId];
            var end = _positions[blockId].Offset(direction, MaxSlide(blockId, direction));
            return FindExitGate(block, end, direction) != null;
        }

        /// <summary>Şu anki tüm yasal hamleler. Oyun bittiyse boştur.</summary>
        public IEnumerable<Move> GetLegalMoves()
        {
            if (Status != GameStatus.Playing) yield break;

            foreach (var id in _blocks.Keys.OrderBy(id => id).ToList())
            {
                for (var direction = Direction.Up; direction <= Direction.Right; direction++)
                {
                    int max = MaxSlide(id, direction);
                    bool exits = WouldExit(id, direction);
                    var block = _blocks[id];
                    var start = _positions[id];
                    for (int steps = 1; steps <= max; steps++)
                        if ((steps == max && exits) || CanOccupy(block, start.Offset(direction, steps)))
                            yield return new Move(id, direction, steps);
                    if (max == 0 && exits)
                        yield return new Move(id, direction, 0);
                }
            }
        }

        // --- Hamle ---

        public MoveOutcome Move(Move move)
        {
            if (Status != GameStatus.Playing) return MoveOutcome.Invalid;
            if (!_blocks.TryGetValue(move.BlockId, out var block)) return MoveOutcome.Invalid;
            if (move.Steps < 0) return MoveOutcome.Invalid;

            int max = MaxSlide(move.BlockId, move.Direction);
            if (move.Steps > max) return MoveOutcome.Invalid;

            var from = _positions[move.BlockId];
            var to = from.Offset(move.Direction, move.Steps);

            // Kapı yalnızca blok kenara kadar kaydıysa devreye girer.
            bool exits = move.Steps == max && FindExitGate(block, to, move.Direction) != null;
            if (move.Steps == 0 && !exits) return MoveOutcome.Invalid;
            if (!exits && !CanOccupy(block, to)) return MoveOutcome.Invalid; // simit geçidinin üstünde durulamaz

            Stamp(block, from, Empty);
            if (exits)
            {
                _blocks.Remove(move.BlockId);
                _positions.Remove(move.BlockId);
                if (block.IsKey) _keysLeft--;
            }
            else
            {
                Stamp(block, to, block.Id);
                _positions[move.BlockId] = to;
            }

            MovesUsed++;
            UpdateStatus();
            return exits ? MoveOutcome.Exited : MoveOutcome.Moved;
        }

        // --- İç yardımcılar ---

        /// <summary>
        /// Blok bu konumdan geçebilir mi? Durabileceği her yerden geçebilir; ayrıca ince bir blok, başka bir bloğun
        /// (simit) bu yöndeki geçit hücrelerinin içinden geçebilir.
        /// </summary>
        bool CanPass(Block block, Cell position, Direction direction)
        {
            bool thin = CrossWidth(block.Shape, direction) == 1;
            foreach (var offset in block.Shape.Cells)
            {
                var cell = position + offset;
                if (!Level.IsInside(cell)) return false;
                int content = _grid[cell.X, cell.Y];
                if (content == Empty || content == block.Id) continue;
                if (content < 0 || !thin) return false;
                var host = _blocks[content];
                var hostCell = new Cell(cell.X - _positions[content].X, cell.Y - _positions[content].Y);
                if (!host.IsTunnel(hostCell, direction)) return false;
            }
            return true;
        }

        /// <summary>Şeklin hareket yönüne dik genişliği.</summary>
        static int CrossWidth(Shape shape, Direction direction) =>
            direction == Direction.Left || direction == Direction.Right ? shape.Height : shape.Width;

        /// <summary>Blok bu konumda durabilir mi (tahtanın içinde, boş hücrelerde)?</summary>
        bool CanOccupy(Block block, Cell position)
        {
            foreach (var offset in block.Shape.Cells)
            {
                var cell = position + offset;
                if (!Level.IsInside(cell)) return false;
                int content = _grid[cell.X, cell.Y];
                if (content != Empty && content != block.Id) return false;
            }
            return true;
        }

        /// <summary>
        /// Blok <paramref name="position"/>'da duruyorken <paramref name="direction"/> yönündeki kenara
        /// yaslıysa ve o kenarda bloğun tüm genişliğini kapsayan, bloğun geçebileceği açık bir kapı varsa onu döner.
        /// </summary>
        Gate FindExitGate(Block block, Cell position, Direction direction)
        {
            var shape = block.Shape;
            bool vertical = direction == Direction.Up || direction == Direction.Down;

            bool flush;
            switch (direction)
            {
                case Direction.Up: flush = position.Y == 0; break;
                case Direction.Down: flush = position.Y + shape.Height == Height; break;
                case Direction.Left: flush = position.X == 0; break;
                default: flush = position.X + shape.Width == Width; break;
            }
            if (!flush) return null;

            // Bloğun kenar boyunca kapladığı aralık.
            int min = vertical ? position.X : position.Y;
            int max = min + (vertical ? shape.Width : shape.Height) - 1;
            var side = direction.ToSide();

            foreach (var gate in Level.Gates)
                if (gate.Side == side && gate.Covers(min, max) && block.CanExitThrough(gate) && (!gate.Locked || LocksOpen))
                    return gate;
            return null;
        }

        void Stamp(Block block, Cell position, int value)
        {
            foreach (var offset in block.Shape.Cells)
            {
                var cell = position + offset;
                _grid[cell.X, cell.Y] = value;
            }
        }

        void UpdateStatus()
        {
            if (_blocks.Count == 0)
                Status = GameStatus.Won;
            else if (MovesLeft.HasValue && MovesLeft.Value <= 0)
                Status = GameStatus.Lost;
            else
                Status = GameStatus.Playing;
        }
    }
}
