using System;
using LokumJam.Core;

namespace LokumJam.Game
{
    /// <summary>
    /// Parmağın sürükleme mesafesini oyun hamlesine çevirir. Unity'ye bağımlı değil; test edilebilir.
    /// <para>
    /// <c>along</c>: seçilen eksende hücre cinsinden işaretli sürükleme miktarı.
    /// Pozitif değer yatayda sağa, dikeyde aşağıya (tahta koordinatında) demektir.
    /// </para>
    /// </summary>
    public static class DragResolver
    {
        /// <summary>Blok zaten kapının önündeyken, çıkması için en az bu kadar itilmeli.</summary>
        public const float ExitThreshold = 0.5f;

        /// <summary>Kapıya doğru sürüklerken blok görsel olarak kenardan bu kadar dışarı taşabilir.</summary>
        public const float ExitOvershoot = 1f;

        public static Direction DirectionOf(bool horizontal, float along)
        {
            if (horizontal) return along >= 0 ? Direction.Right : Direction.Left;
            return along >= 0 ? Direction.Down : Direction.Up;
        }

        /// <summary>Sürükleme sırasında bloğun görsel olarak gidebileceği aralığa sıkıştırır.</summary>
        public static float ClampAlong(Board board, int blockId, bool horizontal, float along)
        {
            float positive = Limit(board, blockId, DirectionOf(horizontal, 1f));
            float negative = Limit(board, blockId, DirectionOf(horizontal, -1f));
            return Math.Max(-negative, Math.Min(positive, along));
        }

        /// <summary>Bırakılan sürüklemeye karşılık gelen hamleyi bulur. Hamle yoksa (blok yerine döner) false.</summary>
        public static bool TryResolve(Board board, int blockId, bool horizontal, float along, out Move move)
        {
            var direction = DirectionOf(horizontal, along);
            float distance = Math.Abs(along);
            int max = board.MaxSlide(blockId, direction);
            int steps = Math.Min(max, (int)Math.Round(distance, MidpointRounding.AwayFromZero));

            if (steps > 0)
            {
                move = new Move(blockId, direction, steps);
                return true;
            }

            if (max == 0 && distance >= ExitThreshold && board.WouldExit(blockId, direction))
            {
                move = new Move(blockId, direction, 0);
                return true;
            }

            move = default;
            return false;
        }

        static float Limit(Board board, int blockId, Direction direction)
        {
            float limit = board.MaxSlide(blockId, direction);
            if (board.WouldExit(blockId, direction)) limit += ExitOvershoot;
            return limit;
        }
    }
}
