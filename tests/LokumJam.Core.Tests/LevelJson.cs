using System;
using System.IO;
using System.Text.Json;
using LokumJam.Core.Data;

namespace LokumJam.Core.Tests
{
    /// <summary>.NET tarafında bölüm dosyalarını okuma/yazma (Unity tarafı aynı dosyaları JsonUtility ile okur).</summary>
    public static class LevelJson
    {
        static readonly JsonSerializerOptions Options = new JsonSerializerOptions { IncludeFields = true, WriteIndented = true };

        public static string Write(LevelData data) => JsonSerializer.Serialize(data, Options);

        public static LevelData Read(string json) => JsonSerializer.Deserialize<LevelData>(json, Options);

        /// <summary>Depo kökü: LokumJam.sln dosyasının bulunduğu klasör.</summary>
        public static string RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "LokumJam.sln")))
                dir = dir.Parent;
            return dir?.FullName ?? throw new DirectoryNotFoundException("LokumJam.sln bulunamadı.");
        }

        public static string LevelsFolder() => Path.Combine(RepoRoot(), "unity", "Assets", "Resources", "Levels");
    }
}
