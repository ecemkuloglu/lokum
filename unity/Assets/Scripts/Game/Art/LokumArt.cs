using System;
using System.Collections.Generic;
using System.Linq;
using LokumJam.Core;
using UnityEngine;

namespace LokumJam.Game
{
    /// <summary>
    /// Oyundaki tüm görseller kodla, uzaklık alanlarından üretilir; projede hazır görsel dosyası yoktur.
    /// Böylece her blok şekli (L, T, uzun çubuk…) tek parça, yuvarlak köşeli bir lokum olarak çizilir ve
    /// tema renkleri değişince görseller kendiliğinden uyar. Üretilen sprite'lar önbelleğe alınır.
    /// </summary>
    public static class LokumArt
    {
        /// <summary>Lokum dokularının çözünürlüğü: 1 hücre = 128 piksel.</summary>
        public const int BlockPixelsPerUnit = 128;

        /// <summary>Blok gölgesi için sprite'ın şeklin dışına taşan payı (hücre).</summary>
        public const float ShadowPadding = 0.3f;

        // Lokum ölçüleri (hücre cinsinden).
        const float BlockGap = 0.055f;     // komşu bloklar arasında kalan yarım boşluk
        const float CornerRadius = 0.2f;   // dış köşeler
        const float SimitCornerRadius = 0.42f; // simit daha yuvarlak dursun
        const float InnerRadius = 0.08f;   // L/T gibi şekillerin iç köşeleri
        const float BevelWidth = 0.13f;    // kenardaki yuvarlak eğim
        const float ShadowSoftness = 0.12f;

        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        static readonly Vector3 Light = new Vector3(-0.35f, 0.6f, 0.72f).normalized;

        // ---------------------------------------------------------------- Lokum blokları

        /// <summary>Bloğun gövdesi. Pivot, şeklin (0,0) hücresinin merkezidir.</summary>
        public static Sprite Block(Shape shape, Color color) => Cached($"block:{shape}:{ColorKey(color)}", () => BuildBlock(shape, color, false));

        /// <summary>Bloğun yumuşak gölgesi (beyaz; renk ve saydamlık SpriteRenderer'dan verilir).</summary>
        public static Sprite BlockShadow(Shape shape, bool simit = false) =>
            Cached($"shadow:{shape}:{simit}", () => BuildBlock(shape, Color.black, true, simit));

        /// <summary>Galata simidi: kızarmış halka, üstü susamlı. Pivot <see cref="Block"/> ile aynı.</summary>
        public static Sprite Simit(Shape shape, Color color) => Cached($"simit:{shape}:{ColorKey(color)}", () => BuildBlock(shape, color, false, simit: true));

        static Sprite BuildBlock(Shape shape, Color baseColor, bool shadow, bool simit = false)
        {
            const int P = BlockPixelsPerUnit;
            float pad = ShadowPadding;
            int w = Mathf.CeilToInt((shape.Width + 2 * pad) * P);
            int h = Mathf.CeilToInt((shape.Height + 2 * pad) * P);
            var cells = new HashSet<Cell>(shape.Cells);
            var highlightCenter = HighlightCenter(cells);

            // 1) Şekil maskesi: hücrelerin birleşimi.
            var mask = new bool[w * h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    ToShape(i, j, h, pad, out float u, out float v);
                    mask[j * w + i] = cells.Contains(new Cell(Mathf.FloorToInt(u), Mathf.FloorToInt(v)));
                }

            // 2) İç köşeleri yumuşat (kapama: genişlet, sonra daralt).
            var grown = Threshold(DistanceField.DistanceTo(mask, w, h), d => d <= InnerRadius * P);
            var closed = Threshold(DistanceField.DistanceTo(DistanceField.Invert(grown), w, h), d => d > InnerRadius * P);

            // 3) Boşluk kadar daralt ve dış köşeleri yuvarla (açma: daralt, sonra köşe yarıçapı kadar genişlet).
            float radius = simit ? SimitCornerRadius : CornerRadius;
            var core = Threshold(DistanceField.DistanceTo(DistanceField.Invert(closed), w, h), d => d > (BlockGap + radius) * P);
            var toCore = DistanceField.DistanceTo(core, w, h);
            var body = Threshold(toCore, d => d <= radius * P);
            var depth = DistanceField.DistanceTo(DistanceField.Invert(body), w, h); // gövde içinde kenara uzaklık

            var pixels = new Color32[w * h];
            for (int j = 0; j < h; j++)
            {
                for (int i = 0; i < w; i++)
                {
                    int k = j * w + i;
                    float outside = (toCore[k] - radius * P) / P; // gövde dışında kenara uzaklık (hücre)
                    if (shadow)
                    {
                        float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(outside / ShadowSoftness + 0.1f));
                        pixels[k] = new Color(1f, 1f, 1f, a);
                        continue;
                    }

                    float signedPx = body[k] ? 0.5f - depth[k] : outside * P;
                    float alpha = Mathf.Clamp01(0.5f - signedPx);
                    if (alpha <= 0f) { pixels[k] = new Color32(0, 0, 0, 0); continue; }

                    ToShape(i, j, h, pad, out float u, out float v);
                    float d = depth[k] / P;
                    var c = simit
                        ? ShadeSimit(baseColor, u, v, d, Gradient(depth, w, h, i, j))
                        : ShadeLokum(baseColor, u, v, d, Gradient(depth, w, h, i, j), cells, highlightCenter);
                    c.a = alpha;
                    pixels[k] = c;
                }
            }

            var pivot = new Vector2((pad + 0.5f) * P / w, 1f - (pad + 0.5f) * P / h);
            return MakeSprite(pixels, w, h, P, pivot, shadow ? "LokumShadow" : "Lokum");
        }

        /// <summary>Bloğun parlama merkezi: en sol üst dolu hücrenin merkezinden sol üste kaymış nokta.</summary>
        static Vector2 HighlightCenter(HashSet<Cell> cells)
        {
            Cell best = default;
            bool any = false;
            foreach (var c in cells)
                if (!any || c.Y < best.Y || (c.Y == best.Y && c.X < best.X)) { best = c; any = true; }
            return new Vector2(best.X + 0.5f - 0.18f, best.Y + 0.5f - 0.2f);
        }

        /// <summary>Lokum yüzeyi: canlı jöle gövde, yuvarlak kenarda ışık, üstte ince pudra şekeri, sol üstte parlama ve hücre ekleri.</summary>
        static Color ShadeLokum(Color baseColor, float u, float v, float depth, Vector2 inward, HashSet<Cell> cells, Vector2 highlightCenter)
        {
            // Kenar eğimi: kenardan içeri doğru çeyrek daire profili.
            float t = Mathf.Clamp01(depth / BevelWidth);
            float slope = 1f - t;
            var outward = -inward;
            var normal = new Vector3(outward.x * slope * 1.4f, outward.y * slope * 1.4f, 1f).normalized;
            float lambert = Mathf.Clamp01(Vector3.Dot(normal, Light));

            // Jöle: doygun taban, kenarda en fazla %25 koyulaşma.
            var vivid = Saturate(baseColor, 1.12f);
            var gel = Color.Lerp(vivid, vivid * 0.75f, 1f - t);

            // Pudra şekeri: tepede ince (en çok ~%14), kenarda yok; arada seyrek taneler.
            float cloud = ValueNoise(u * 3.1f, v * 3.1f, 11) * 0.6f + ValueNoise(u * 7.3f, v * 7.3f, 23) * 0.4f;
            float sugar = (0.04f + 0.08f * cloud) * Mathf.SmoothStep(0f, 1f, t);
            var albedo = Color.Lerp(gel, Color.white, Mathf.Clamp01(sugar));
            float grain = Hash(Mathf.FloorToInt(u * 128f), Mathf.FloorToInt(v * 128f), 7);
            if (grain > 0.94f) albedo = Color.Lerp(albedo, Color.Lerp(albedo, Color.white, 0.25f), t * (grain - 0.94f) / 0.06f);

            float shade = 0.72f + 0.4f * lambert;
            shade += (0.5f - v / 3f) * 0.03f; // üstten hafif aydınlık
            var color = albedo * shade;

            // Blok bazında sol üstte yumuşak beyaz parlama.
            float hd = (new Vector2(u, v) - highlightCenter).magnitude / 0.22f;
            color = Color.Lerp(color, Color.white, Mathf.Exp(-2.5f * hd * hd) * 0.7f);

            // Kenarın ışık alan tarafında parlak çizgi.
            float rim = Mathf.Pow(lambert, 6f) * (1f - t);
            color = Color.Lerp(color, Color.white, rim * 0.45f);

            // Aynı bloktaki hücrelerin birleşim yerleri: ayrı lokum küplerinin yapışık hâli.
            float seam = SeamDistance(u, v, cells);
            if (seam < 0.05f && depth > BevelWidth * 0.4f)
            {
                float s = 1f - seam / 0.05f;
                color = Color.Lerp(color, gel * 0.82f, s * s * 0.45f);
            }

            color.a = 1f;
            return color;
        }

        /// <summary>Simit yüzeyi: kenarda koyu kabuk, tepede parlak kızarıklık, dağınık susam taneleri.</summary>
        static Color ShadeSimit(Color baseColor, float u, float v, float depth, Vector2 inward)
        {
            const float bevel = 0.3f; // simit tombul: geniş, yuvarlak kenar
            float t = Mathf.Clamp01(depth / bevel);
            var normal = new Vector3(-inward.x * (1f - t) * 1.6f, -inward.y * (1f - t) * 1.6f, 1f).normalized;
            float lambert = Mathf.Clamp01(Vector3.Dot(normal, Light));

            var crust = Color.Lerp(baseColor * 0.62f, baseColor * 1.08f, Mathf.SmoothStep(0f, 1f, t));
            float bake = ValueNoise(u * 5f, v * 5f, 31);
            crust *= 0.92f + 0.14f * bake;
            var color = crust * (0.68f + 0.45f * lambert);
            color = Color.Lerp(color, new Color(1f, 0.92f, 0.75f), Mathf.Pow(lambert, 10f) * 0.3f);

            // Susam: 0,1 birimlik ızgarada her hücreye en fazla bir tane, rastgele yönde küçük elips.
            if (t > 0.25f)
            {
                const float cell = 0.1f;
                int gx = Mathf.FloorToInt(u / cell), gy = Mathf.FloorToInt(v / cell);
                for (int oy = -1; oy <= 1; oy++)
                    for (int ox = -1; ox <= 1; ox++)
                    {
                        int cx = gx + ox, cy = gy + oy;
                        if (Hash(cx, cy, 41) < 0.62f) continue;
                        var center = new Vector2((cx + 0.2f + 0.6f * Hash(cx, cy, 43)) * cell, (cy + 0.2f + 0.6f * Hash(cx, cy, 47)) * cell);
                        var local = Rotate(new Vector2(u, v) - center, Hash(cx, cy, 53) * Mathf.PI);
                        // Önce hafif gölge (aşağı kaydırılmış), sonra krem rengi tane.
                        float shade = Ellipse(local + new Vector2(0f, -0.006f), 0.034f, 0.018f);
                        if (shade < 0.004f) color = Color.Lerp(color, color * 0.7f, Mathf.Clamp01(0.5f - shade * BlockPixelsPerUnit) * 0.5f);
                        float seed = Ellipse(local, 0.032f, 0.016f);
                        if (seed < 0.004f)
                        {
                            float a = Mathf.Clamp01(0.5f - seed * BlockPixelsPerUnit);
                            var sesame = Color.Lerp(new Color(0.97f, 0.88f, 0.66f), new Color(1f, 0.97f, 0.88f), Mathf.Clamp01(0.5f - local.y * 30f));
                            color = Color.Lerp(color, sesame, a);
                        }
                    }
            }
            color.a = 1f;
            return color;
        }

        /// <summary>Bloğun içindeki hücre sınırına uzaklık (iki komşu hücre de bloktaysa), yoksa büyük bir değer.</summary>
        static float SeamDistance(float u, float v, HashSet<Cell> cells)
        {
            int cx = Mathf.FloorToInt(u), cy = Mathf.FloorToInt(v);
            float fx = u - cx, fy = v - cy;
            float best = 10f;
            var here = new Cell(cx, cy);
            if (!cells.Contains(here)) return best;
            if (fx < 0.5f && cells.Contains(new Cell(cx - 1, cy))) best = Mathf.Min(best, fx);
            if (fx >= 0.5f && cells.Contains(new Cell(cx + 1, cy))) best = Mathf.Min(best, 1f - fx);
            if (fy < 0.5f && cells.Contains(new Cell(cx, cy - 1))) best = Mathf.Min(best, fy);
            if (fy >= 0.5f && cells.Contains(new Cell(cx, cy + 1))) best = Mathf.Min(best, 1f - fy);
            return best;
        }

        static void ToShape(int i, int j, int h, float pad, out float u, out float v)
        {
            u = (i + 0.5f) / BlockPixelsPerUnit - pad;
            v = (h - j - 0.5f) / BlockPixelsPerUnit - pad; // şekilde y aşağı doğru artar
        }

        /// <summary>Uzaklık alanının içe dönük birim gradyanı (doku ekseninde: x sağ, y yukarı).</summary>
        static Vector2 Gradient(float[] field, int w, int h, int i, int j)
        {
            float l = field[j * w + Mathf.Max(0, i - 1)], r = field[j * w + Mathf.Min(w - 1, i + 1)];
            float b = field[Mathf.Max(0, j - 1) * w + i], t = field[Mathf.Min(h - 1, j + 1) * w + i];
            var g = new Vector2(r - l, t - b);
            return g.sqrMagnitude > 1e-6f ? g.normalized : Vector2.zero;
        }

        // ---------------------------------------------------------------- Kapılar

        /// <summary>Kapı: tepsinin kenarına açılmış renkli bir ağız ve dışarıyı gösteren oklar. Yatay, ok yukarı.</summary>
        public static Sprite Gate(int length, Color color) => Cached($"gate:{length}:{ColorKey(color)}", () =>
        {
            const int P = 96;
            float width = length - 0.1f, thickness = 0.42f;
            int w = Mathf.CeilToInt((width + 0.2f) * P), h = Mathf.CeilToInt((thickness + 0.2f) * P);
            var pixels = Render(w, h, P, (x, y) =>
            {
                float outer = RoundedBox(x, y, width / 2f, thickness / 2f, 0.16f);
                float inner = RoundedBox(x, y + 0.02f, width / 2f - 0.07f, thickness / 2f - 0.08f, 0.1f);
                if (outer > 0.02f) return Clear;

                var frame = Color.Lerp(Saturate(color, 1.1f) * 0.78f, color, Mathf.Clamp01(0.5f + y * 1.6f));
                frame = Color.Lerp(frame, Color.white, Mathf.Clamp01(1f - Mathf.Abs(outer + 0.03f) / 0.03f) * 0.25f * (y > 0 ? 1f : 0.2f));
                var c = frame;
                if (inner < 0f)
                {
                    // Kapının içi: koyu, alt kenarı gölgeli.
                    c = Color.Lerp(color * 0.42f, color * 0.62f, Mathf.Clamp01(0.5f + y * 2.5f));
                    c.a = 1f;
                    // Dışarı gösteren oklar.
                    float spacing = 1f; // hücre başına bir ok
                    int count = Mathf.Max(1, Mathf.RoundToInt(width / spacing));
                    float start = -(count - 1) * spacing / 2f;
                    float best = 10f;
                    for (int n = 0; n < count; n++) best = Mathf.Min(best, Chevron(x - (start + n * spacing), y + 0.01f));
                    float a = 1f - Step(0.018f, 0.032f, best);
                    c = Color.Lerp(c, new Color(1f, 0.97f, 0.92f), a * 0.95f);
                }
                else if (inner < 0.015f)
                {
                    c = Color.Lerp(c, color * 0.5f, 1f - inner / 0.015f);
                }
                c.a = Mathf.Clamp01(0.5f - outer * P);
                return c;
            });
            return MakeSprite(pixels, w, h, P, new Vector2(0.5f, 0.5f), "Gate");
        });

        static float Chevron(float x, float y)
        {
            var p = new Vector2(Mathf.Abs(x), y);
            return Segment(p, new Vector2(0f, 0.05f), new Vector2(0.085f, -0.035f));
        }

        // ---------------------------------------------------------------- Kapalıçarşı: anahtar ve kilit

        static readonly Color GoldLight = new Color(1f, 0.9f, 0.55f);
        static readonly Color GoldDark = new Color(0.72f, 0.48f, 0.12f);
        static readonly Color Ink = new Color(0.32f, 0.18f, 0.05f);

        /// <summary>Anahtar lokumun üstündeki altın anahtar (0,6 birim kare; çapraz duran eski usul anahtar).</summary>
        public static Sprite KeyEmblem() => Cached("fx:key", () =>
        {
            const int S = 128;
            var pixels = Render(S, S, S, (x, y) =>
            {
                var p = Rotate(new Vector2(x, y), Mathf.PI / 4f) * 1.65f; // çapraz dursun
                // Halka (baş), sap ve iki diş.
                float bow = Mathf.Abs(new Vector2(p.x + 0.36f, p.y).magnitude - 0.17f) - 0.065f;
                float shaft = RoundedBox(p.x - 0.13f, p.y, 0.32f, 0.045f, 0.04f);
                float tooth1 = RoundedBox(p.x - 0.36f, p.y - 0.1f, 0.045f, 0.09f, 0.02f);
                float tooth2 = RoundedBox(p.x - 0.2f, p.y - 0.08f, 0.04f, 0.07f, 0.02f);
                float d = Mathf.Min(Mathf.Min(bow, shaft), Mathf.Min(tooth1, tooth2)) / 1.65f;
                var key = Metal(d, y, S);
                // Arkada koyu yarı saydam madalyon: sarı/turuncu lokumda da anahtar seçilsin.
                float medallion = new Vector2(x, y).magnitude - 0.44f;
                var back = new Color(0.25f, 0.1f, 0.04f, 0.38f * Mathf.Clamp01(0.5f - medallion * S));
                float a = key.a + back.a * (1f - key.a);
                if (a <= 0f) return Clear;
                var c = (key * key.a + back * back.a * (1f - key.a)) / a;
                c.a = a;
                return c;
            });
            return MakeSprite(pixels, S, S, S / 0.6f, new Vector2(0.5f, 0.5f), "KeyEmblem");
        });

        /// <summary>Kilitli kapının üstündeki asma kilit (0,5 birim). Halka ayrı sprite: açılırken o kalkar.</summary>
        public static Sprite PadlockBody() => Cached("fx:padlock-body", () =>
        {
            const int S = 128;
            var pixels = Render(S, S, S, (x, y) =>
            {
                float body = RoundedBox(x, y + 0.08f, 0.3f, 0.22f, 0.07f);
                float hole = Mathf.Min(new Vector2(x, y + 0.04f).magnitude - 0.055f, RoundedBox(x, y + 0.15f, 0.022f, 0.07f, 0.02f));
                var c = Metal(body, y, S);
                if (body < 0f) c = Color.Lerp(c, Ink, (1f - Step(-0.008f, 0.008f, hole)) * 0.9f);
                return c;
            });
            return MakeSprite(pixels, S, S, S / 0.5f, new Vector2(0.5f, 0.5f), "PadlockBody");
        });

        public static Sprite PadlockShackle() => Cached("fx:padlock-shackle", () =>
        {
            const int S = 128;
            var pixels = Render(S, S, S, (x, y) =>
            {
                // Üstte yarım halka, iki bacağı gövdeye iner.
                float arc = y > 0.1f ? Mathf.Abs(new Vector2(x, y - 0.1f).magnitude - 0.17f) - 0.045f : 10f;
                float legs = Mathf.Min(RoundedBox(x - 0.17f, y + 0.02f, 0.045f, 0.13f, 0.02f), RoundedBox(x + 0.17f, y + 0.02f, 0.045f, 0.13f, 0.02f));
                float d = Mathf.Min(arc, legs);
                var c = Color.Lerp(new Color(0.85f, 0.85f, 0.88f), new Color(0.5f, 0.5f, 0.56f), Mathf.Clamp01(0.5f - y));
                c = Color.Lerp(Ink, c, Mathf.Clamp01(-d * S / 3f)); // kenarda koyu çizgi
                c.a = Mathf.Clamp01(0.5f - d * S);
                return c;
            });
            return MakeSprite(pixels, S, S, S / 0.5f, new Vector2(0.5f, 0.5f), "PadlockShackle");
        });

        /// <summary>Altın yüzey: kenarda koyu çizgi, üstten aydınlık, sol üstte parlama.</summary>
        static Color Metal(float d, float y, int ppu)
        {
            if (d > 2f / ppu) return Clear;
            var c = Color.Lerp(GoldDark, GoldLight, Mathf.Clamp01(0.55f + y * 1.6f));
            float rim = Mathf.Clamp01(-d * ppu / 3f); // kenardan 3 piksel içeri: koyu çizgi
            c = Color.Lerp(Ink, c, rim);
            c.a = Mathf.Clamp01(0.5f - d * ppu);
            return c;
        }

        // ---------------------------------------------------------------- Tahta

        /// <summary>Tepsi: tahtanın altındaki metal kenarlık. Boyut, tahtadan her yönde <paramref name="rim"/> büyüktür.</summary>
        public static Sprite Tray(int boardWidth, int boardHeight, float rim, Color metal) => Cached($"tray:{boardWidth}x{boardHeight}:{rim}:{ColorKey(metal)}", () =>
        {
            const int P = 64;
            float hw = boardWidth / 2f + rim, hh = boardHeight / 2f + rim;
            const float shadowPad = 0.45f;
            int w = Mathf.CeilToInt((hw + shadowPad) * 2 * P), h = Mathf.CeilToInt((hh + shadowPad) * 2 * P);
            var pixels = Render(w, h, P, (x, y) =>
            {
                float d = RoundedBox(x, y, hw, hh, 0.42f);
                float shadowD = RoundedBox(x, y + 0.14f, hw, hh, 0.42f);
                var shadow = new Color(0f, 0f, 0f, 0.45f * (1f - Step(0f, 0.4f, shadowD)));
                if (d > 0.01f) return shadow;

                // Dövme bakır: gradyan + çekiç izleri + kenarda parlak hat.
                float inner = RoundedBox(x, y, boardWidth / 2f + 0.02f, boardHeight / 2f + 0.02f, 0.12f);
                float hammer = ValueNoise(x * 4.5f, y * 4.5f, 5) * 0.6f + ValueNoise(x * 11f, y * 11f, 9) * 0.4f;
                float vertical = Mathf.Clamp01(0.5f + y / (hh * 2.4f));
                var c = Color.Lerp(metal * 0.72f, Saturate(metal, 0.9f) * 1.18f, vertical);
                c *= 0.9f + 0.18f * hammer;
                float edgeHighlight = 1f - Mathf.Clamp01(Mathf.Abs(d + 0.05f) / 0.05f);
                c = Color.Lerp(c, new Color(1f, 0.9f, 0.75f), edgeHighlight * (y > 0 ? 0.45f : 0.15f));
                // Tepsinin iç kenarında oyuk gölgesi.
                if (inner < 0.16f) c *= Mathf.Lerp(0.62f, 1f, Mathf.Clamp01(inner / 0.16f));
                c.a = 1f;
                return Color.Lerp(shadow, c, Mathf.Clamp01(0.5f - d * P));
            });
            return MakeSprite(pixels, w, h, P, new Vector2(0.5f, 0.5f), "Tray");
        });

        /// <summary>Zemin karosu (beyaz; renk SpriteRenderer'dan). 1x1 birim.</summary>
        public static Sprite Tile() => Cached("tile", () =>
        {
            const int P = 96;
            var pixels = Render(P, P, P, (x, y) =>
            {
                float d = RoundedBox(x, y, 0.49f, 0.49f, 0.1f);
                if (d > 0.01f) return Clear;
                float edge = Mathf.Clamp01(-d / 0.06f);
                float shade = Mathf.Lerp(0.9f, 1f, edge);
                float grain = ValueNoise(x * 9f, y * 9f, 3) * 0.04f;
                var c = new Color(shade - grain, shade - grain, shade - grain, Mathf.Clamp01(0.5f - d * P));
                return c;
            });
            return MakeSprite(pixels, P, P, P, new Vector2(0.5f, 0.5f), "Tile");
        });

        /// <summary>Duvar: Eminönü'nde İznik çinisi; kabarık, parlak, dört yapraklı motifli.</summary>
        public static Sprite WallTile(LokumTheme theme)
        {
            switch (theme.Wall)
            {
                case LokumTheme.WallStyle.Kilim: return KilimTile(theme);
                case LokumTheme.WallStyle.Stone: return StoneTile(theme);
                default: return IznikTile(theme);
            }
        }

        /// <summary>Galata duvarı: kesme taş; iki sıra tuğla örgü, harç çizgileri, aşınmış yüzey.</summary>
        static Sprite StoneTile(LokumTheme theme) => Cached($"stone:{ColorKey(theme.WallBase)}:{ColorKey(theme.WallMotif)}", () =>
        {
            const int P = 128;
            var pixels = Render(P, P, P, (x, y) =>
            {
                float d = RoundedBox(x, y, 0.47f, 0.47f, 0.05f);
                if (d > 0.01f) return Clear;
                // İki sıra taş; üst sıra yarım kaydırılmış.
                float row = y >= 0f ? 1f : 0f;
                float bx = x + (row > 0 ? 0.25f : 0f);
                float brickX = Mathf.Repeat(bx + 0.5f, 0.5f) - 0.25f;
                float brickY = Mathf.Repeat(y + 0.5f, 0.5f) - 0.25f;
                float mortar = Mathf.Min(0.25f - Mathf.Abs(brickX), 0.25f - Mathf.Abs(brickY));
                int id = Mathf.FloorToInt((bx + 0.5f) / 0.5f) * 7 + (int)row;
                var stone = Color.Lerp(theme.WallBase, theme.WallMotif, Hash(id, 3, 61) * 0.5f);
                stone *= 0.85f + 0.2f * ValueNoise(x * 14f, y * 14f, 67);
                float edge = Mathf.Clamp01(mortar / 0.04f);
                var c = Color.Lerp(theme.WallBase * 0.45f, stone * Mathf.Lerp(0.8f, 1f, edge), Step(0.008f, 0.018f, mortar));
                c *= Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(-d / 0.05f));
                c.a = Mathf.Clamp01(0.5f - d * P);
                return c;
            });
            return MakeSprite(pixels, P, P, P, new Vector2(0.5f, 0.5f), "StoneTile");
        });

        /// <summary>Kapalıçarşı duvarı: kalın dokuma kilim; basamaklı baklava, çivit göbek, saçaklı kenar hissi.</summary>
        static Sprite KilimTile(LokumTheme theme) => Cached($"kilim:{ColorKey(theme.WallBase)}:{ColorKey(theme.WallMotif)}:{ColorKey(theme.WallAccent)}", () =>
        {
            const int P = 128;
            var pixels = Render(P, P, P, (x, y) =>
            {
                float d = RoundedBox(x, y, 0.46f, 0.46f, 0.06f);
                if (d > 0.01f) return Clear;
                // Basamaklı baklava: |x|+|y| mesafesini basamaklara böl.
                float step = 0.055f;
                float qx = Mathf.Floor(Mathf.Abs(x) / step) * step, qy = Mathf.Floor(Mathf.Abs(y) / step) * step;
                float diamond = qx + qy;
                var c = theme.WallBase;
                if (diamond < 0.36f) c = theme.WallMotif;
                if (diamond < 0.26f) c = theme.WallBase;
                if (diamond < 0.15f) c = theme.WallAccent;
                if (diamond < 0.05f) c = theme.WallMotif;
                // Kenar bordürü: ince açık çizgi ve küçük dişler.
                float border = Mathf.Abs(RoundedBox(x, y, 0.4f, 0.4f, 0.02f));
                if (border < 0.012f) c = theme.WallMotif;
                // Dokuma dokusu: ince yatay/dikey iplik çizgileri.
                float weave = (Mathf.Sin(x * P * 1.6f) * Mathf.Sin(y * P * 1.6f)) * 0.04f;
                c *= 0.96f + weave;
                // Kalın halı: kenarda yumuşak gölge.
                c *= Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(-d / 0.06f));
                c.a = Mathf.Clamp01(0.5f - d * P);
                return c;
            });
            return MakeSprite(pixels, P, P, P, new Vector2(0.5f, 0.5f), "KilimTile");
        });

        static Sprite IznikTile(LokumTheme theme) => Cached($"wall:{ColorKey(theme.WallBase)}:{ColorKey(theme.WallMotif)}:{ColorKey(theme.WallAccent)}", () =>
        {
            const int P = 128;
            var pixels = Render(P, P, P, (x, y) =>
            {
                float d = RoundedBox(x, y, 0.455f, 0.455f, 0.1f);
                if (d > 0.01f) return Clear;
                var c = theme.WallBase;

                // Dört yaprak (lale/karanfil motifinin sadeleştirilmiş hâli) ve ortada kırmızı göbek.
                var p = new Vector2(x, y);
                float petals = 10f;
                for (int n = 0; n < 4; n++)
                {
                    float angle = n * Mathf.PI / 2f + Mathf.PI / 4f;
                    var center = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.16f;
                    petals = Mathf.Min(petals, Ellipse(Rotate(p - center, -angle), 0.15f, 0.085f));
                }
                float ring = Mathf.Abs(RoundedBox(x, y, 0.36f, 0.36f, 0.08f)) - 0.012f;
                float dot = p.magnitude - 0.065f;
                c = Color.Lerp(c, theme.WallMotif, 1f - Step(-0.006f, 0.006f, petals));
                c = Color.Lerp(c, theme.WallMotif * 0.95f, (1f - Step(-0.006f, 0.006f, ring)) * 0.8f);
                c = Color.Lerp(c, theme.WallAccent, 1f - Step(-0.006f, 0.006f, dot));

                // Sırlı yüzey: kenarda eğim, sol üstte parlama.
                float edge = Mathf.Clamp01(-d / 0.07f);
                c *= Mathf.Lerp(0.7f, 1f, edge);
                float gloss = Mathf.Clamp01(1f - new Vector2(x + 0.2f, y - 0.22f).magnitude / 0.28f);
                c = Color.Lerp(c, Color.white, gloss * gloss * 0.35f);
                c.a = Mathf.Clamp01(0.5f - d * P);
                return c;
            });
            return MakeSprite(pixels, P, P, P, new Vector2(0.5f, 0.5f), "WallTile");
        });

        /// <summary>Arka plan: dikey gradyan ve soluk sekiz köşeli yıldız deseni. 1 birim genişlik, 2 birim yükseklik.</summary>
        public static Sprite Background(LokumTheme theme) => Cached($"bg:{ColorKey(theme.BackgroundTop)}:{ColorKey(theme.BackgroundBottom)}:{theme.PatternStrength}", () =>
        {
            const int W = 384, H = 768, P = W;
            var pixels = Render(W, H, P, (x, y) =>
            {
                var c = Color.Lerp(theme.BackgroundBottom, theme.BackgroundTop, Mathf.Clamp01(y + 0.5f));
                // Yıldız deseni: hücre başına iki iç içe kare (biri 45° dönük).
                const float cell = 0.16f;
                float px = x / cell, py = y / cell;
                var local = new Vector2(px - Mathf.Round(px), py - Mathf.Round(py)) * cell;
                float a = Mathf.Max(Mathf.Abs(local.x), Mathf.Abs(local.y)) - cell * 0.3f;
                var r = Rotate(local, Mathf.PI / 4f);
                float b = Mathf.Max(Mathf.Abs(r.x), Mathf.Abs(r.y)) - cell * 0.3f;
                float star = Mathf.Abs(Mathf.Min(a, b)) - 0.0028f;
                float line = 1f - Step(0f, 0.003f, star);
                c = Color.Lerp(c, Color.white, line * theme.PatternStrength);
                // Kenarlara doğru hafif kararma.
                float vignette = Mathf.Clamp01(new Vector2(x * 1.4f, y).magnitude * 1.2f - 0.3f);
                c *= 1f - vignette * 0.25f;
                c.a = 1f;
                return c;
            });
            return MakeSprite(pixels, W, H, P, new Vector2(0.5f, 0.5f), "Background");
        });

        // ---------------------------------------------------------------- Ana sayfa: dükkân vitrini

        /// <summary>
        /// Dükkân tentesi: vurgu rengi ve krem şeritler, alt kenarı her şeritte yarım daire (dalgalı).
        /// 9 x 2,4 birim; UI Image olarak kullanılır.
        /// </summary>
        public static Sprite ShopAwning(LokumTheme theme) => Cached($"awning:{ColorKey(theme.UiAccent)}", () =>
        {
            const int P = 100, W = 900, H = 240;
            const float stripe = 0.9f, bottom = -0.45f, radius = stripe / 2f;
            var cream = new Color(1f, 0.96f, 0.88f);
            var pixels = Render(W, H, P, (x, y) =>
            {
                int index = Mathf.FloorToInt((x + 4.5f) / stripe);
                float center = -4.5f + (index + 0.5f) * stripe;
                // Gövde: üstten bottom'a kadar dikdörtgen; altında şerit başına yarım daire.
                float body = Mathf.Max(Mathf.Abs(x) - 4.5f, Mathf.Max(bottom - y, y - 1.05f));
                float scallop = new Vector2(x - center, y - bottom).magnitude - radius;
                float d = Mathf.Min(body, y < bottom ? scallop : body);
                if (d > 0.02f) return Clear;

                var c = index % 2 == 0 ? theme.UiAccent : cream;
                // Kumaş: üstte katlanma gölgesi, şerit kenarında ince koyu çizgi, altta hafif aydınlık.
                c *= Mathf.Lerp(1.02f, 0.78f, Mathf.Clamp01((y - bottom) / 1.5f));
                float seam = Mathf.Abs(Mathf.Repeat(x + 4.5f, stripe) - stripe / 2f) / (stripe / 2f);
                c *= Mathf.Lerp(1f, 0.9f, Mathf.Clamp01((seam - 0.9f) * 10f));
                if (d > -0.03f) c *= 0.75f;
                c.a = Mathf.Clamp01(0.5f - d * P);
                return c;
            });
            return MakeSprite(pixels, W, H, P, new Vector2(0.5f, 0.5f), "ShopAwning");
        });

        // ---------------------------------------------------------------- Arayüz ve efektler

        /// <summary>Dokuz parçalı yuvarlak köşeli beyaz panel (UI Image, Sliced).</summary>
        public static Sprite RoundedPanel() => Cached("ui:panel", () =>
        {
            const int S = 96;
            const float radius = 40f;
            var pixels = new Color32[S * S];
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float d = RoundedBox(i + 0.5f - S / 2f, j + 0.5f - S / 2f, S / 2f - 1f, S / 2f - 1f, radius);
                    pixels[j * S + i] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                }
            return MakeSprite(pixels, S, S, 100, new Vector2(0.5f, 0.5f), "UiPanel", new Vector4(radius + 2, radius + 2, radius + 2, radius + 2));
        });

        /// <summary>Düz beyaz kare, 1x1 birim (maskeler için).</summary>
        public static Sprite Square() => Cached("square", () =>
        {
            var pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            return MakeSprite(pixels, 4, 4, 4, new Vector2(0.5f, 0.5f), "Square");
        });

        /// <summary>Yumuşak kenarlı daire (parçacıklar ve yuvarlak düğmeler).</summary>
        public static Sprite Circle() => Cached("ui:circle", () =>
        {
            const int S = 128;
            var pixels = Render(S, S, S, (x, y) => new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - (new Vector2(x, y).magnitude - 0.48f) * S)));
            return MakeSprite(pixels, S, S, S, new Vector2(0.5f, 0.5f), "Circle");
        });

        /// <summary>"Yeniden başla" simgesi: ok başlı yay.</summary>
        public static Sprite RestartIcon() => Cached("ui:restart", () =>
        {
            const int S = 128;
            var pixels = Render(S, S, S, (x, y) =>
            {
                var p = new Vector2(x, y);
                float angle = Mathf.Atan2(y, x); // -π..π
                float ring = Mathf.Abs(p.magnitude - 0.27f) - 0.055f;
                // Sağ üstte boşluk bırak (ok başının yeri).
                float gap = angle > 0.35f && angle < 1.45f ? 1f : 0f;
                float d = gap > 0 ? 10f : ring;
                // Ok başı: yayın ucunda üçgen.
                var tip = new Vector2(Mathf.Cos(1.45f), Mathf.Sin(1.45f)) * 0.27f;
                var q = Rotate(p - tip, -1.45f - Mathf.PI / 2f);
                float tri = Mathf.Max(Mathf.Abs(q.x) * 0.9f + q.y * 0.55f - 0.075f, -q.y - 0.07f);
                d = Mathf.Min(d, tri);
                return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d * S));
            });
            return MakeSprite(pixels, S, S, S, new Vector2(0.5f, 0.5f), "RestartIcon");
        });

        /// <summary>"Ana sayfa" simgesi: çatılı ev, ortasında kapı.</summary>
        public static Sprite HomeIcon() => Cached("ui:home", () =>
        {
            const int S = 128;
            var pixels = Render(S, S, S, (x, y) =>
            {
                // Çatı: tepe (0, 0.3), saçaklar (±0.34, 0.02); gövde altta yuvarlak köşeli kutu; kapı oyuk.
                float roof = Mathf.Max(Mathf.Abs(x) * 0.88f + (y - 0.3f) * 1f, -(y - 0.0f));
                float body = RoundedBox(x, y + 0.14f, 0.23f, 0.17f, 0.04f);
                float door = RoundedBox(x, y + 0.2f, 0.065f, 0.11f, 0.03f);
                float d = Mathf.Max(Mathf.Min(roof, body), -door);
                return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d * S));
            });
            return MakeSprite(pixels, S, S, S, new Vector2(0.5f, 0.5f), "HomeIcon");
        });

        /// <summary>Dört kollu parıltı (şeker tozu efektleri).</summary>
        public static Sprite Sparkle() => Cached("fx:sparkle", () =>
        {
            const int S = 64;
            var pixels = Render(S, S, S, (x, y) =>
            {
                float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
                float star = Mathf.Sqrt(ax) + Mathf.Sqrt(ay) - 0.62f;
                float glow = Mathf.Clamp01(1f - new Vector2(x, y).magnitude / 0.5f);
                float a = Mathf.Max(Mathf.Clamp01(0.5f - star * S * 0.5f), glow * glow * 0.4f);
                return new Color(1f, 1f, 1f, a);
            });
            return MakeSprite(pixels, S, S, S, new Vector2(0.5f, 0.5f), "Sparkle");
        });

        // ---------------------------------------------------------------- Yardımcılar

        static readonly Color Clear = new Color(0f, 0f, 0f, 0f);

        static Sprite Cached(string key, Func<Sprite> build)
        {
            if (Cache.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            sprite = build();
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>Önbelleği boşaltır (tema değiştirildiğinde veya testlerde).</summary>
        public static void ClearCache()
        {
            foreach (var sprite in Cache.Values.Where(s => s != null))
            {
                UnityEngine.Object.DestroyImmediate(sprite.texture);
                UnityEngine.Object.DestroyImmediate(sprite);
            }
            Cache.Clear();
        }

        /// <summary>Her pikseli, merkezi orijinde ve birimi 1/<paramref name="ppu"/> olan koordinatlarda çizer.</summary>
        static Color32[] Render(int w, int h, int ppu, Func<float, float, Color> shade)
        {
            var pixels = new Color32[w * h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                    pixels[j * w + i] = shade((i + 0.5f - w / 2f) / ppu, (j + 0.5f - h / 2f) / ppu);
            return pixels;
        }

        static Sprite MakeSprite(Color32[] pixels, int w, int h, float ppu, Vector2 pivot, string name, Vector4 border = default)
        {
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            texture.SetPixels32(FillTransparent(pixels));
            texture.Apply(false, false); // okunabilir kalsın: testler pikselleri denetler, bellek payı küçük
            var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), pivot, ppu, 0, SpriteMeshType.FullRect, border);
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        /// <summary>
        /// Tamamen saydam pikselleri saydam beyaz yapar: bilinear süzgeç kenarda saydam siyahla
        /// karışınca açık renkli lokumların çevresinde koyu bir hale oluşur.
        /// </summary>
        static Color32[] FillTransparent(Color32[] pixels)
        {
            for (int i = 0; i < pixels.Length; i++)
                if (pixels[i].a == 0) pixels[i] = new Color32(255, 255, 255, 0);
            return pixels;
        }

        static bool[] Threshold(float[] field, Func<float, bool> predicate)
        {
            var result = new bool[field.Length];
            for (int i = 0; i < field.Length; i++) result[i] = predicate(field[i]);
            return result;
        }

        /// <summary>Yuvarlak köşeli dikdörtgenin işaretli uzaklığı (içeride negatif).</summary>
        static float RoundedBox(float x, float y, float hw, float hh, float r)
        {
            float qx = Mathf.Abs(x) - hw + r, qy = Mathf.Abs(y) - hh + r;
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        /// <summary>GLSL smoothstep: x, e0'dan e1'e giderken 0'dan 1'e yumuşakça. (Mathf.SmoothStep bu değildir.)</summary>
        static float Step(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        static float Ellipse(Vector2 p, float a, float b)
        {
            float k = new Vector2(p.x / a, p.y / b).magnitude;
            return (k - 1f) * Mathf.Min(a, b);
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            var pa = p - a;
            var ba = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(pa, ba) / ba.sqrMagnitude);
            return (pa - ba * t).magnitude;
        }

        static Vector2 Rotate(Vector2 p, float angle)
        {
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);
        }

        static Color Saturate(Color c, float amount)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            var result = Color.HSVToRGB(h, Mathf.Clamp01(s * amount), v);
            result.a = c.a;
            return result;
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint n = (uint)(x * 374761393 + y * 668265263 + seed * 144269504);
                n = (n ^ (n >> 13)) * 1274126177u;
                n ^= n >> 16;
                return (n & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        static float ValueNoise(float x, float y, int seed)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Hash(ix, iy, seed), b = Hash(ix + 1, iy, seed);
            float c = Hash(ix, iy + 1, seed), d = Hash(ix + 1, iy + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static string ColorKey(Color c) => ColorUtility.ToHtmlStringRGBA(c);
    }
}
