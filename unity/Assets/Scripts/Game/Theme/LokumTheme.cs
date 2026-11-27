using LokumJam.Core;
using UnityEngine;

namespace LokumJam.Game
{
    /// <summary>
    /// Bir semtin görsel teması: renkler ve doku ayarları. Görseller bu değerlerden kodla üretilir
    /// (<see cref="LokumArt"/>), bu yüzden yeni semt eklemek yeni bir tema varlığı oluşturmak kadar kolaydır.
    /// Sahnede tema atanmamışsa <see cref="Eminonu"/> kullanılır.
    /// </summary>
    [CreateAssetMenu(menuName = "Lokum Jam/Semt Teması", fileName = "Theme")]
    public sealed class LokumTheme : ScriptableObject
    {
        [Header("Arka plan")]
        public Color BackgroundTop = new Color32(0x1F, 0x4E, 0x5F, 0xFF);
        public Color BackgroundBottom = new Color32(0x12, 0x2B, 0x3A, 0xFF);
        [Tooltip("Arka plandaki sekiz köşeli yıldız deseninin görünürlüğü.")]
        [Range(0f, 0.3f)] public float PatternStrength = 0.04f;

        [Header("Tahta")]
        [Tooltip("Tepsinin metal rengi (Eminönü: bakır).")]
        public Color Tray = new Color32(0xC0, 0x6A, 0x3A, 0xFF);
        public Color TileLight = new Color32(0xF6, 0xEC, 0xDA, 0xFF);
        public Color TileDark = new Color32(0xEC, 0xDE, 0xC6, 0xFF);

        public enum WallStyle { Iznik, Kilim, Stone }

        [Header("Duvar")]
        [Tooltip("İznik: dört yapraklı çini (Eminönü). Kilim: basamaklı baklava (Kapalıçarşı). Stone: kesme taş (Galata).")]
        public WallStyle Wall = WallStyle.Iznik;
        public Color WallBase = new Color32(0x1D, 0x4F, 0x9A, 0xFF);
        public Color WallMotif = new Color32(0xF4, 0xF1, 0xE8, 0xFF);
        public Color WallAccent = new Color32(0xD2, 0x3B, 0x3B, 0xFF);

        [Header("Lokum renkleri")]
        public Color Pink = new Color32(0xF2, 0x7E, 0xA9, 0xFF);   // gül
        public Color Green = new Color32(0x7F, 0xB8, 0x4E, 0xFF);  // fıstık
        public Color Yellow = new Color32(0xF4, 0xC8, 0x3A, 0xFF); // limon
        public Color Orange = new Color32(0xF2, 0x8A, 0x2E, 0xFF); // portakal
        public Color Red = new Color32(0xD8, 0x34, 0x4A, 0xFF);    // nar
        public Color Purple = new Color32(0x9A, 0x6F, 0xD0, 0xFF); // menekşe
        public Color Cream = new Color32(0xF5, 0xEA, 0xD2, 0xFF);  // sade

        [Header("Arayüz")]
        public Color UiPanel = new Color32(0xFF, 0xF8, 0xEC, 0xFF);
        public Color UiText = new Color32(0x4A, 0x2C, 0x2A, 0xFF);
        public Color UiAccent = new Color32(0xE2, 0x5D, 0x86, 0xFF);
        public Color HudText = new Color32(0xFF, 0xF4, 0xE2, 0xFF);

        public Color ColorOf(BlockColor color)
        {
            switch (color)
            {
                case BlockColor.Pink: return Pink;
                case BlockColor.Green: return Green;
                case BlockColor.Yellow: return Yellow;
                case BlockColor.Orange: return Orange;
                case BlockColor.Red: return Red;
                case BlockColor.Purple: return Purple;
                default: return Cream;
            }
        }

        static LokumTheme _eminonu, _kapalicarsi, _galata;

        /// <summary>Semt adına göre tema ("Eminönü 3" → Eminönü). Bilinmeyen semtte Eminönü.</summary>
        public static LokumTheme ForDistrict(string district)
        {
            switch ((district ?? "").Trim().ToLowerInvariant())
            {
                case "kapalıçarşı":
                case "kapalicarsi":
                    return Kapalicarsi;
                case "galata":
                    return Galata;
                default:
                    return Eminonu;
            }
        }

        /// <summary>
        /// Galata: kulenin akşam laciverti, ceviz tepsi, kesme taş duvarlar. "Sade" (Cream) renk bu semtte simit
        /// kızarıklığıdır; simitler ve onların kapıları bu renktedir.
        /// </summary>
        public static LokumTheme Galata
        {
            get
            {
                if (_galata != null) return _galata;
                var t = CreateInstance<LokumTheme>();
                t.name = "Galata (varsayılan)";
                t.hideFlags = HideFlags.DontSave;
                t.BackgroundTop = new Color32(0x2C, 0x3A, 0x6E, 0xFF);
                t.BackgroundBottom = new Color32(0x14, 0x1A, 0x38, 0xFF);
                t.PatternStrength = 0.045f;
                t.Tray = new Color32(0x7A, 0x4B, 0x2C, 0xFF);   // ceviz
                t.Wall = WallStyle.Stone;
                t.WallBase = new Color32(0x8E, 0x86, 0x7A, 0xFF);
                t.WallMotif = new Color32(0xC9, 0xBF, 0xAE, 0xFF);
                t.Cream = new Color32(0xD8, 0x95, 0x4A, 0xFF);   // simit
                t.UiAccent = new Color32(0xE0, 0x8A, 0x3C, 0xFF);
                return _galata = t;
            }
        }

        /// <summary>Kapalıçarşı: kubbe altındaki bordo-altın çarşı, pirinç tepsi, kilim duvarlar.</summary>
        public static LokumTheme Kapalicarsi
        {
            get
            {
                if (_kapalicarsi != null) return _kapalicarsi;
                var t = CreateInstance<LokumTheme>();
                t.name = "Kapalıçarşı (varsayılan)";
                t.hideFlags = HideFlags.DontSave;
                t.BackgroundTop = new Color32(0x6B, 0x22, 0x2C, 0xFF);
                t.BackgroundBottom = new Color32(0x3A, 0x12, 0x1C, 0xFF);
                t.PatternStrength = 0.05f;
                t.Tray = new Color32(0xC9, 0x9A, 0x3E, 0xFF);   // pirinç
                t.TileLight = new Color32(0xF8, 0xEE, 0xDC, 0xFF);
                t.TileDark = new Color32(0xEF, 0xE0, 0xC4, 0xFF);
                t.Wall = WallStyle.Kilim;
                t.WallBase = new Color32(0xA8, 0x2A, 0x2E, 0xFF);  // kök boya kırmızısı
                t.WallMotif = new Color32(0xF2, 0xE3, 0xC4, 0xFF);
                t.WallAccent = new Color32(0x24, 0x3B, 0x6B, 0xFF); // çivit
                t.UiAccent = new Color32(0xC8, 0x47, 0x4F, 0xFF);
                return _kapalicarsi = t;
            }
        }

        /// <summary>Varsayılan tema: Eminönü — Haliç'in akşam mavisi, bakır tepsi, İznik çinisi.</summary>
        public static LokumTheme Eminonu
        {
            get
            {
                if (_eminonu == null)
                {
                    _eminonu = CreateInstance<LokumTheme>();
                    _eminonu.name = "Eminönü (varsayılan)";
                    _eminonu.hideFlags = HideFlags.DontSave;
                }
                return _eminonu;
            }
        }
    }
}
