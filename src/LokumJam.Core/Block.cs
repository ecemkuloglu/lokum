using System;

namespace LokumJam.Core
{
    /// <summary>
    /// Bir bloğun değişmeyen tanımı: kimliği, rengi ve şekli. Konumu <see cref="Board"/> tutar.
    /// Özel bloklar (anahtar lokum, simit, altın blok…) bu sınıftan türeyip davranışı
    /// sanal metotlarla değiştirir; böylece yeni mekanik eklemek mevcut kodu bozmaz.
    /// </summary>
    public class Block
    {
        public int Id { get; }
        public BlockColor Color { get; }
        public Shape Shape { get; }

        public Block(int id, BlockColor color, Shape shape)
        {
            Id = id;
            Color = color;
            Shape = shape ?? throw new ArgumentNullException(nameof(shape));
        }

        /// <summary>Bu blok, verilen kapıdan çıkabilecek renkte mi? Genişlik, hiza ve kilidi <see cref="Board"/> kontrol eder.</summary>
        public virtual bool CanExitThrough(Gate gate) => gate.Color == Color;

        /// <summary>Anahtar lokum mu? Tahtadaki bütün anahtar lokumlar çıkınca kilitli kapılar açılır.</summary>
        public virtual bool IsKey => false;

        public override string ToString() => $"Block#{Id} {Color} {Shape}{(IsKey ? " (anahtar)" : "")}";
    }

    /// <summary>
    /// Kapalıçarşı: içinde anahtar olan lokum. Kendi renginde açık bir kapıdan çıkar; bütün anahtarlar
    /// çıkınca bölümdeki kilitli kapılar açılır (bkz. <see cref="Board.LocksOpen"/>).
    /// </summary>
    public sealed class KeyBlock : Block
    {
        public KeyBlock(int id, BlockColor color, Shape shape) : base(id, color, shape) { }

        public override bool IsKey => true;
    }

    /// <summary>Bir bloğun bölümdeki başlangıç konumu (şeklin (0,0) hücresinin tahtadaki yeri).</summary>
    public sealed class BlockPlacement
    {
        public Block Block { get; }
        public Cell Position { get; }

        public BlockPlacement(Block block, Cell position)
        {
            Block = block ?? throw new ArgumentNullException(nameof(block));
            Position = position;
        }
    }
}
