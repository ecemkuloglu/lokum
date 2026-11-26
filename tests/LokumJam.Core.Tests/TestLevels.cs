namespace LokumJam.Core.Tests
{
    /// <summary>
    /// Testlerin dayandığı sabit bölümler. Oyundaki bölüm dosyaları tasarım sürecinde değişebileceği için
    /// kurallara dair testler bunları kullanır. "Klasik", 2. adımdaki ilk elle tasarlanmış bölümdür.
    /// </summary>
    public static class TestLevels
    {
        public const string ClassicJson = @"{
    ""version"": 1,
    ""id"": ""classic"",
    ""name"": ""Klasik"",
    ""width"": 6,
    ""height"": 6,
    ""moveLimit"": 0,
    ""walls"": [
        { ""x"": 1, ""y"": 5 }
    ],
    ""blocks"": [
        { ""id"": 1, ""color"": ""pink"", ""x"": 0, ""y"": 2, ""shape"": [""XX"", ""XX""] },
        { ""id"": 2, ""color"": ""green"", ""x"": 3, ""y"": 0, ""shape"": [""X"", ""X""] },
        { ""id"": 3, ""color"": ""yellow"", ""x"": 2, ""y"": 4, ""shape"": [""XXX""] },
        { ""id"": 4, ""color"": ""orange"", ""x"": 1, ""y"": 0, ""shape"": [""X""] }
    ],
    ""gates"": [
        { ""side"": ""top"", ""start"": 0, ""length"": 2, ""color"": ""pink"" },
        { ""side"": ""right"", ""start"": 2, ""length"": 2, ""color"": ""green"" },
        { ""side"": ""bottom"", ""start"": 3, ""length"": 3, ""color"": ""yellow"" },
        { ""side"": ""left"", ""start"": 4, ""length"": 1, ""color"": ""orange"" }
    ]
}
";
    }
}
