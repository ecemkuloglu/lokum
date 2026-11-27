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
            bool exits = board.WouldExit(blockId, direction);

            if (steps > 0)
            {
                // Simit halkasının üstünde durulamaz: en yakın durulabilir hücreye otur (eşitlikte sürükleme yönünde ilerle).
                steps = NearestStop(board, blockId, direction, steps, max, exits, distance);
                if (steps > 0)
                {
                    move = new Move(blockId, direction, steps);
                    return true;
                }
            }

            if (max == 0 && distance >= ExitThreshold && exits)
            {
                move = new Move(blockId, direction, 0);
                return true;
            }

            move = default;
            return false;
        }

        static int NearestStop(Board board, int blockId, Direction direction, int steps, int max, bool exits, float distance)
        {
            bool Ok(int s) => s >= 1 && s <= max && ((s == max && exits) || board.CanStop(blockId, direction, s));
            if (Ok(steps)) return steps;
            for (int delta = 1; delta <= max; delta++)
            {
                int ahead = steps + delta, behind = steps - delta;
                bool aheadOk = Ok(ahead), behindOk = Ok(behind);
                if (aheadOk && behindOk) return Math.Abs(ahead - distance) <= Math.Abs(behind - distance) ? ahead : behind;
                if (aheadOk) return ahead;
                if (behindOk) return behind;
            }
            return 0;
        }

        static float Limit(Board board, int blockId, Direction direction)
        {
            float limit = board.MaxSlide(blockId, direction);
            if (board.WouldExit(blockId, direction)) limit += ExitOvershoot;
            return limit;
        }
    }
}
