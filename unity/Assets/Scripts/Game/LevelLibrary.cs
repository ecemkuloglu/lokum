using System;
using System.Collections.Generic;
using System.Linq;
using LokumJam.Core;
using LokumJam.Core.Data;
using UnityEngine;

namespace LokumJam.Game
{
    /// <summary>
    /// Oyundaki bölümler: Assets/Resources/Levels/*.json. Dosya adı bölüm sırasını belirler (001, 002, …).
    /// </summary>
    public static class LevelLibrary
    {
        public const string ResourcesFolder = "Levels";
        public const string AssetsFolder = "Assets/Resources/Levels";

        public static List<TextAsset> LoadAssets()
        {
            return Resources.LoadAll<TextAsset>(ResourcesFolder)
                .OrderBy(a => a.name, StringComparer.Ordinal)
                .ToList();
        }

        public static LevelData Parse(string json)
        {
            LevelData data;
            try
            {
                data = JsonUtility.FromJson<LevelData>(json);
            }
            catch (ArgumentException e)
            {
                throw new LevelFormatException($"JSON okunamadı: {e.Message}", e);
            }
            return data ?? throw new LevelFormatException("JSON boş.");
        }

        public static string ToJson(LevelData data) => JsonUtility.ToJson(data, true);

        public static Level ToLevel(string json) => LevelConverter.ToLevel(Parse(json));
    }
}
