using System;
using System.Collections.Generic;

namespace LokumJam.Core
{
    public enum SolveStatus
    {
        /// <summary>En kısa çözüm bulundu.</summary>
        Solved,
        /// <summary>Tüm durumlar denendi; çözüm yok.</summary>
        Unsolvable,
        /// <summary>Durum sınırına ulaşıldı; çözülebilir olup olmadığı bilinmiyor.</summary>
        LimitReached,
    }

    public sealed class SolveResult
    {
        public SolveStatus Status { get; }

        /// <summary>Bulunan çözüm (Solved değilse boş).</summary>
        public IReadOnlyList<Move> Solution { get; }

        /// <summary>
        /// Çözümün en kısa olduğu kanıtlandı mı? Kesin arama sınıra dayanıp yedek arama çözüm bulduysa false;
        /// o durumda <see cref="MinMoves"/> en kısa çözüm için bir üst sınırdır.
        /// </summary>
        public bool IsOptimal { get; }

        /// <summary>Çözümün hamle sayısı; Solved değilse -1. Bkz. <see cref="IsOptimal"/>.</summary>
        public int MinMoves => Status == SolveStatus.Solved ? Solution.Count : -1;

        /// <summary>Ziyaret edilen farklı tahta durumu. Bölümün "arama genişliği" için kaba bir zorluk göstergesi.</summary>
        public int StatesExplored { get; }

        public SolveResult(SolveStatus status, IReadOnlyList<Move> solution, int statesExplored, bool isOptimal = true)
        {
            Status = status;
            Solution = solution;
            StatesExplored = statesExplored;
            IsOptimal = status == SolveStatus.Solved && isOptimal;
        }
    }

    /// <summary>
    /// Bölümün en kısa çözümünü A* araması ile bulur.
    /// <list type="bullet">
    /// <item>Her hamle, kayma mesafesinden bağımsız olarak 1 sayılır.</item>
    /// <item>Tahmin (h), her blok için: aynı renkte bir kapının hizasındaysa 1, değilse 2
    /// (önce hizalanmalı, sonra çıkmalı). Bir hamle yalnızca bir bloğu oynattığı için tahmin hiçbir zaman
    /// fazla söylemez; bu yüzden bulunan ilk çözüm en kısasıdır.
    /// Not: Blokları kendiliğinden hareket ettiren mekanikler (ör. yürüyen bant) gelince bu tahmin gözden geçirilmeli.</item>
    /// <item>Kesin arama durum sınırına ulaşırsa, tahmine daha çok ağırlık veren hızlı bir yedek arama
    /// çözülebilirliği kanıtlamaya çalışır; bulduğu çözüm en kısa olmayabilir.</item>
    /// <item>Hamle sınırı aramada yok sayılır; sonuç sınırla karşılaştırılarak denetlenir.</item>
    /// </list>
    /// </summary>
    public static class Solver
    {
        public const int DefaultMaxStates = 2_000_000;
        const int FallbackWeight = 3;

        public static SolveResult Solve(Level level, int maxStates = DefaultMaxStates)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));

            // Hiçbir kapıdan geçemeyecek blok varsa aramaya gerek yok.
            foreach (var placement in level.Blocks)
                if (!CanEverExit(level, placement.Block))
                    return new SolveResult(SolveStatus.Unsolvable, Array.Empty<Move>(), 1);

            var exact = Search(level, 1, maxStates);
            if (exact.Status != SolveStatus.LimitReached) return exact;

            var fallback = Search(level, FallbackWeight, maxStates);
            int total = exact.StatesExplored + fallback.StatesExplored;
            return fallback.Status == SolveStatus.Solved
                ? new SolveResult(SolveStatus.Solved, fallback.Solution, total, isOptimal: false)
                : new SolveResult(SolveStatus.LimitReached, Array.Empty<Move>(), total);
        }

        /// <summary>f = g + weight·h ile arama. weight = 1 en kısa çözümü garanti eder.</summary>
        static SolveResult Search(Level level, int weight, int maxStates)
        {
            // Hamle sınırını kaldır: arama sırasında "kaybetme" durumu olmasın.
            var start = new Board(new Level(level.Width, level.Height, level.Walls, level.Blocks, level.Gates, null));
            var ids = new int[level.Blocks.Count];
            for (int i = 0; i < ids.Length; i++) ids[i] = level.Blocks[i].Block.Id;

            if (start.Status == GameStatus.Won)
                return new SolveResult(SolveStatus.Solved, Array.Empty<Move>(), 1);

            string startKey = KeyOf(start, ids);
            var nodes = new Dictionary<string, Node> { [startKey] = new Node(null, default, 0) };

            // f değerine göre kova kuyruğu. f küçük bir tam sayı olduğu için öncelik kuyruğu gerekmez.
            var buckets = new List<Queue<(Board Board, string Key, int G)>>();
            Push(buckets, weight * Estimate(start), (start, startKey, 0));

            for (int f = 0; f < buckets.Count; f++)
            {
                var bucket = buckets[f];
                while (bucket.Count > 0)
                {
                    var (board, key, g) = bucket.Dequeue();
                    if (g > nodes[key].G) continue; // daha kısa yoldan zaten gelinmiş

                    if (board.Status == GameStatus.Won)
                        return new SolveResult(SolveStatus.Solved, Rebuild(nodes, key), nodes.Count);

                    foreach (var (move, nextKey) in Successors(board, key, ids))
                    {
                        int nextG = g + 1;
                        if (nodes.TryGetValue(nextKey, out var known) && known.G <= nextG) continue;
                        if (nodes.Count >= maxStates)
                            return new SolveResult(SolveStatus.LimitReached, Array.Empty<Move>(), nodes.Count);

                        var next = board.Clone();
                        next.Move(move);
                        nodes[nextKey] = new Node(key, move, nextG);
                        Push(buckets, nextG + weight * Estimate(next), (next, nextKey, nextG));
                    }
                }
            }

            return new SolveResult(SolveStatus.Unsolvable, Array.Empty<Move>(), nodes.Count);
        }

        /// <summary>Kalan en az hamle tahmini: hizalı blok 1, hizasız blok 2.</summary>
        static int Estimate(Board board)
        {
            int h = 0;
            foreach (var block in board.Blocks)
                h += IsAligned(board.Level, block, board.PositionOf(block.Id)) ? 1 : 2;
            return h;
        }

        /// <summary>Blok, şu anki satırı/sütunu bozulmadan geçebileceği bir kapının hizasında mı? (Engeller önemsiz.)</summary>
        static bool IsAligned(Level level, Block block, Cell position)
        {
            foreach (var gate in level.Gates)
            {
                if (!Usable(block, gate)) continue;
                bool horizontalEdge = gate.Side == Side.Top || gate.Side == Side.Bottom;
                int min = horizontalEdge ? position.X : position.Y;
                int max = min + (horizontalEdge ? block.Shape.Width : block.Shape.Height) - 1;
                if (gate.Covers(min, max)) return true;
            }
            return false;
        }

        /// <summary>Blok genişliği/yüksekliği, geçebileceği renkteki en az bir kapıya sığıyor mu?</summary>
        static bool CanEverExit(Level level, Block block)
        {
            foreach (var gate in level.Gates)
            {
                if (!Usable(block, gate)) continue;
                bool horizontalEdge = gate.Side == Side.Top || gate.Side == Side.Bottom;
                if (gate.Length >= (horizontalEdge ? block.Shape.Width : block.Shape.Height)) return true;
            }
            return false;
        }

        /// <summary>
        /// Blok bu kapıyı hiç kullanabilir mi? Kilitler ancak bütün anahtarlar çıkınca açıldığı için anahtar lokum
        /// kilitli kapıdan asla çıkamaz; diğer bloklar için kilitli kapı ileride açılacağından (iyimser tahmin) sayılır.
        /// </summary>
        static bool Usable(Block block, Gate gate) => block.CanExitThrough(gate) && !(gate.Locked && block.IsKey);

        /// <summary>
        /// Önerilen hamle sınırı: en kısa çözüm + tampon. Tampon, çözümün yaklaşık dörtte biri, en az 2 hamle.
        /// İlk bölümlerde sınır kullanılmaz (0); bu karar bölüm tasarımcısınındır.
        /// </summary>
        public static int SuggestMoveLimit(int minMoves) => minMoves + Math.Max(2, (int)Math.Ceiling(minMoves * 0.25));

        readonly struct Node
        {
            public readonly string Parent;
            public readonly Move Move;
            public readonly int G;

            public Node(string parent, Move move, int g)
            {
                Parent = parent;
                Move = move;
                G = g;
            }
        }


        static void Push(List<Queue<(Board, string, int)>> buckets, int f, (Board, string, int) item)
        {
            while (buckets.Count <= f) buckets.Add(new Queue<(Board, string, int)>());
            buckets[f].Enqueue(item);
        }

        /// <summary>
        /// Tüm yasal hamleler ve vardıkları durumun anahtarı. Anahtar tahtayı kopyalamadan hesaplanır;
        /// tahta yalnızca yeni bir duruma varılınca kopyalanır.
        /// </summary>
        static IEnumerable<(Move Move, string Key)> Successors(Board board, string key, int[] ids)
        {
            var chars = key.ToCharArray();
            for (int i = 0; i < ids.Length; i++)
            {
                int id = ids[i];
                if (!board.Contains(id)) continue;
                var position = board.PositionOf(id);

                for (var direction = Direction.Up; direction <= Direction.Right; direction++)
                {
                    int max = board.MaxSlide(id, direction);
                    bool exitsAtMax = board.WouldExit(id, direction);

                    for (int steps = max == 0 && exitsAtMax ? 0 : 1; steps <= max; steps++)
                    {
                        // Simit geçidinin üstünde durulamaz (oradan çıkılıyorsa olur).
                        if (steps > 0 && !(steps == max && exitsAtMax) && !board.CanStopWithinReach(id, direction, steps)) continue;
                        char ox = chars[2 * i], oy = chars[2 * i + 1];
                        if (steps == max && exitsAtMax)
                        {
                            chars[2 * i] = '\0';
                            chars[2 * i + 1] = '\0';
                        }
                        else
                        {
                            var p = position.Offset(direction, steps);
                            chars[2 * i] = (char)(p.X + 1);
                            chars[2 * i + 1] = (char)(p.Y + 1);
                        }
                        yield return (new Move(id, direction, steps), new string(chars));
                        chars[2 * i] = ox;
                        chars[2 * i + 1] = oy;
                    }
                }
            }
        }

        /// <summary>Durumun kimliği: her bloğun konumu (çıktıysa iki boş karakter). Blok sırası sabit.</summary>
        static string KeyOf(Board board, int[] ids)
        {
            var chars = new char[ids.Length * 2];
            for (int i = 0; i < ids.Length; i++)
            {
                if (!board.Contains(ids[i])) continue;
                var p = board.PositionOf(ids[i]);
                chars[2 * i] = (char)(p.X + 1);
                chars[2 * i + 1] = (char)(p.Y + 1);
            }
            return new string(chars);
        }

        static IReadOnlyList<Move> Rebuild(Dictionary<string, Node> nodes, string key)
        {
            var moves = new List<Move>();
            while (nodes[key].Parent != null)
            {
                moves.Add(nodes[key].Move);
                key = nodes[key].Parent;
            }
            moves.Reverse();
            return moves;
        }
    }
}
