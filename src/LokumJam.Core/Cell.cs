using System;

namespace LokumJam.Core
{
    /// <summary>Izgara üzerindeki bir hücre. x sağa, y aşağı artar; (0,0) sol üst köşedir.</summary>
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Y;

        public Cell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public Cell Offset(Direction direction, int steps = 1)
        {
            switch (direction)
            {
                case Direction.Up: return new Cell(X, Y - steps);
                case Direction.Down: return new Cell(X, Y + steps);
                case Direction.Left: return new Cell(X - steps, Y);
                case Direction.Right: return new Cell(X + steps, Y);
                default: throw new ArgumentOutOfRangeException(nameof(direction));
            }
        }

        public static Cell operator +(Cell a, Cell b) => new Cell(a.X + b.X, a.Y + b.Y);
        public static bool operator ==(Cell a, Cell b) => a.Equals(b);
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);

        public bool Equals(Cell other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is Cell other && Equals(other);
        public override int GetHashCode() => (X * 397) ^ Y;
        public override string ToString() => $"({X},{Y})";
    }
}
