using System;
using System.Collections.Generic;

namespace LokumJam.Core.Data
{
    // Bölüm dosyasının (JSON) birebir karşılığı. Yalnızca public alanlar ve basit tipler var;
    // böylece hem Unity'nin JsonUtility'si hem .NET'in System.Text.Json'u aynı dosyayı okuyup yazabilir.
    // Renk ve kenar adları metin olarak saklanır ("pink", "top"): dosya okunur kalır ve
    // enum sırası değişse bile eski bölümler bozulmaz.

    /// <summary>Bir bölüm dosyası. <see cref="LevelConverter"/> ile <see cref="Level"/>'a çevrilir.</summary>
    [Serializable]
    public class LevelData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public string id = "";
        public string name = "";

        /// <summary>İsteğe bağlı, oyuncuya gösterilen kısa ipucu (öğretici bölümler için). Boşsa gösterilmez.</summary>
        public string hint = "";

        public int width = 6;
        public int height = 6;

        /// <summary>0 = hamle sınırı yok.</summary>
        public int moveLimit;

        public List<CellData> walls = new List<CellData>();
        public List<BlockData> blocks = new List<BlockData>();
        public List<GateData> gates = new List<GateData>();
    }

    [Serializable]
    public class CellData
    {
        public int x;
        public int y;

        public CellData() { }

        public CellData(int x, int y)
        {
            this.x = x;
            this.y = y;
        }
    }

    [Serializable]
    public class BlockData
    {
        public int id;
        public string color = "";

        /// <summary>Şeklin sol üst köşesinin tahtadaki konumu.</summary>
        public int x;
        public int y;

        /// <summary>Şekil, satır satır: 'X' dolu, '.' boş. Örnek L: ["X.", "XX"].</summary>
        public List<string> shape = new List<string>();

        /// <summary>Kapalıçarşı: anahtar lokum. Bütün anahtarlar çıkınca kilitli kapılar açılır.</summary>
        public bool key;

        /// <summary>Özel blok türü: boş = normal lokum, "simit" = Galata simidi (şekli 3x3 halka olmalı).</summary>
        public string kind = "";
    }

    [Serializable]
    public class GateData
    {
        /// <summary>"top", "bottom", "left" veya "right".</summary>
        public string side = "";

        /// <summary>Kenar boyunca ilk hücre: üst/altta x, sol/sağda y.</summary>
        public int start;
        public int length = 1;
        public string color = "";

        /// <summary>Kapalıçarşı: kilitli kapı; bütün anahtar lokumlar çıkınca açılır.</summary>
        public bool locked;
    }
}
