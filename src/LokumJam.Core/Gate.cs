namespace LokumJam.Core
{
    /// <summary>
    /// Tahtanın bir kenarındaki renkli kapı.
    /// <see cref="Start"/>, kapının kenar boyunca başladığı hücre indeksidir:
    /// üst/alt kenarda x, sol/sağ kenarda y. Kapı <see cref="Length"/> hücre uzunluğundadır.
    /// </summary>
    public sealed class Gate
    {
        public Side Side { get; }
        public int Start { get; }
        public int Length { get; }
        public BlockColor Color { get; }

        /// <summary>Kapalıçarşı: kilitli kapı. Bütün anahtar lokumlar çıkana kadar hiçbir blok buradan çıkamaz.</summary>
        public bool Locked { get; }

        public int End => Start + Length - 1;

        public Gate(Side side, int start, int length, BlockColor color, bool locked = false)
        {
            Side = side;
            Start = start;
            Length = length;
            Color = color;
            Locked = locked;
        }

        /// <summary>Kenar boyunca [min, max] aralığı tamamen bu kapının içinde mi?</summary>
        public bool Covers(int min, int max) => min >= Start && max <= End;

        public override string ToString() => $"Gate {Side} {Start}..{End} {Color}{(Locked ? " (kilitli)" : "")}";
    }
}
