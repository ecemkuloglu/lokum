using System.Collections.Generic;

namespace LokumJam.Game
{
    /// <summary>
    /// Ana sayfada gösterilenler: kaldığın bölüm, semti ve semtin dükkân dekoru. Dekor = o semtte kazanılmış
    /// bölüm sayısı (en ileri kazanılan bölüme göre; önceki bir bölümü tekrar oynamak azaltmaz).
    /// </summary>
    public readonly struct HomeSummary
    {
        public string District { get; }
        public int LevelIndex { get; }
        public int LevelInDistrict { get; }
        public int DecorCount { get; }
        public int DecorTotal { get; }

        public HomeSummary(string district, int levelIndex, int levelInDistrict, int decorCount, int decorTotal)
        {
            District = district;
            LevelIndex = levelIndex;
            LevelInDistrict = levelInDistrict;
            DecorCount = decorCount;
            DecorTotal = decorTotal;
        }

        /// <param name="ids">Bölüm kimlikleri, oyun sırasıyla.</param>
        /// <param name="names">Bölüm adları ("Kapalıçarşı 4"), aynı sırayla.</param>
        public static HomeSummary From(IReadOnlyList<string> ids, IReadOnlyList<string> names, Progress progress)
        {
            if (ids.Count == 0) return new HomeSummary("", 0, 1, 0, 0);

            int index = progress.ResumeIndex(ids);
            GameController.SplitTitle(names[index], out string district, out _);
            int completed = Progress.IndexOf(ids, progress.CompletedId);

            int inDistrict = 0, total = 0, decor = 0;
            for (int i = 0; i < names.Count; i++)
            {
                GameController.SplitTitle(names[i], out string d, out _);
                if (d != district) continue;
                total++;
                if (i <= index) inDistrict++;
                if (i <= completed) decor++;
            }
            return new HomeSummary(district, index, inDistrict, decor, total);
        }
    }
}
