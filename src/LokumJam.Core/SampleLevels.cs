namespace LokumJam.Core
{
    /// <summary>
    /// Geçici, kodla yazılmış bölümler. 3. adımda bölüm veri dosyaları ve editör gelince kaldırılacak.
    /// </summary>
    public static class SampleLevels
    {
        /// <summary>
        /// 6x6 deneme bölümü. Sıra önemli: turuncu, pembenin yolunu kapatıyor;
        /// sarı, yeşilin durması gereken yerde duruyor. En kısa çözüm 9 hamle.
        /// <code>
        ///    p p             P pembe, G yeşil, Y sarı, O turuncu, # duvar.
        ///   +-----------+    Kenardaki küçük harfler kapılar:
        ///   |. O . G . .|    üst x0-1 pembe, sağ y2-3 yeşil,
        ///   |. . . G . .|    alt x3-5 sarı, sol y4 turuncu.
        ///   |P P . . . .|g
        ///   |P P . . . .|g
        ///  o|. . Y Y Y .|
        ///   |. # . . . .|
        ///   +-----------+
        ///          y y y
        /// </code>
        /// </summary>
        public static Level Tutorial()
        {
            return new Level(
                width: 6,
                height: 6,
                walls: new[] { new Cell(1, 5) },
                blocks: new[]
                {
                    new BlockPlacement(new Block(1, BlockColor.Pink, Shapes.Square2), new Cell(0, 2)),
                    new BlockPlacement(new Block(2, BlockColor.Green, Shapes.Vertical(2)), new Cell(3, 0)),
                    new BlockPlacement(new Block(3, BlockColor.Yellow, Shapes.Horizontal(3)), new Cell(2, 4)),
                    new BlockPlacement(new Block(4, BlockColor.Orange, Shapes.Single), new Cell(1, 0)),
                },
                gates: new[]
                {
                    new Gate(Side.Top, 0, 2, BlockColor.Pink),
                    new Gate(Side.Right, 2, 2, BlockColor.Green),
                    new Gate(Side.Bottom, 3, 3, BlockColor.Yellow),
                    new Gate(Side.Left, 4, 1, BlockColor.Orange),
                });
        }
    }
}
