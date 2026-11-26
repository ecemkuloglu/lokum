using System;

namespace LokumJam.Core
{
    /// <summary>
    /// Oyuncunun tek hamlesi: bir bloğu bir yönde <see cref="Steps"/> hücre kaydırmak.
    /// Mesafe ne olursa olsun bir hamle sayılır. Blok kenara ulaşırsa ve önünde uygun kapı varsa çıkar.
    /// <see cref="Steps"/> = 0 yalnızca blok zaten kapının önündeyse geçerlidir (kapıya itmek).
    /// </summary>
    public readonly struct Move : IEquatable<Move>
    {
        public readonly int BlockId;
        public readonly Direction Direction;
        public readonly int Steps;

        public Move(int blockId, Direction direction, int steps)
        {
            BlockId = blockId;
            Direction = direction;
            Steps = steps;
        }

        public bool Equals(Move other) => BlockId == other.BlockId && Direction == other.Direction && Steps == other.Steps;
        public override bool Equals(object obj) => obj is Move other && Equals(other);
        public override int GetHashCode() => (BlockId * 397) ^ ((int)Direction * 31) ^ Steps;
        public override string ToString() => $"Block#{BlockId} {Direction} x{Steps}";
    }
}
