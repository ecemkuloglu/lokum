namespace LokumJam.Core
{
    /// <summary>Hareket yönü.</summary>
    public enum Direction
    {
        Up,
        Down,
        Left,
        Right,
    }

    /// <summary>Tahtanın kenarı. Bir bloğu bu kenardaki kapıya, kenarla aynı adlı yönde kaydırarak çıkarırsın.</summary>
    public enum Side
    {
        Top,
        Bottom,
        Left,
        Right,
    }

    /// <summary>
    /// Mantıksal renk. Görsel karşılığı (lokum aroması, kedi rengi vb.) tema katmanında belirlenir;
    /// oyun mantığı yalnızca renklerin eşit olup olmadığına bakar.
    /// </summary>
    public enum BlockColor
    {
        Pink,    // Lokum teması: gül
        Green,   // fıstık
        Yellow,  // limon
        Orange,  // portakal
        Red,     // nar
        Purple,  // lavanta
        Cream,   // sade
    }

    public enum MoveOutcome
    {
        /// <summary>Hamle kurallara aykırı; tahta değişmedi ve hamle sayılmadı.</summary>
        Invalid,
        /// <summary>Blok kaydı ve tahtada kaldı.</summary>
        Moved,
        /// <summary>Blok kaydı ve kapıdan çıktı.</summary>
        Exited,
    }

    public enum GameStatus
    {
        Playing,
        Won,
        Lost,
    }

    public static class DirectionExtensions
    {
        /// <summary>Bu yönde ilerleyen bloğun ulaşacağı kenar.</summary>
        public static Side ToSide(this Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return Side.Top;
                case Direction.Down: return Side.Bottom;
                case Direction.Left: return Side.Left;
                default: return Side.Right;
            }
        }
    }
}
