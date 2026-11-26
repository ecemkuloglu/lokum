using LokumJam.Core;
using NUnit.Framework;
using UnityEngine;

namespace LokumJam.Game.Tests.EditMode
{
    public class PresentationTests
    {
        [TestCase("Eminönü 3", "Eminönü", "Bölüm 3")]
        [TestCase("Kapalıçarşı 12", "Kapalıçarşı", "Bölüm 12")]
        [TestCase("Deneme", "", "Deneme")]
        [TestCase("", "", "")]
        public void SplitTitle_SeparatesDistrictAndNumber(string name, string district, string level)
        {
            GameController.SplitTitle(name, out var d, out var l);
            Assert.That(d, Is.EqualTo(district));
            Assert.That(l, Is.EqualTo(level));
        }

        [Test]
        public void DistanceField_MatchesBruteForce()
        {
            const int w = 9, h = 7;
            var mask = new bool[w * h];
            mask[2 * w + 3] = mask[5 * w + 7] = true;
            var field = DistanceField.DistanceTo(mask, w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float expected = Mathf.Min(new Vector2(x - 3, y - 2).magnitude, new Vector2(x - 7, y - 5).magnitude);
                    Assert.That(field[y * w + x], Is.EqualTo(expected).Within(1e-4f), $"({x},{y})");
                }
        }

        [Test]
        public void BlockSprite_PivotIsFirstCellCenter_AndIsCached()
        {
            var shape = Shapes.L;
            var sprite = LokumArt.Block(shape, Color.red);
            float ppu = LokumArt.BlockPixelsPerUnit, pad = LokumArt.ShadowPadding;

            Assert.That(sprite.pivot.x / ppu, Is.EqualTo(pad + 0.5f).Within(0.01f));
            Assert.That((sprite.rect.height - sprite.pivot.y) / ppu, Is.EqualTo(pad + 0.5f).Within(0.01f));
            Assert.That(LokumArt.Block(shape, Color.red), Is.SameAs(sprite));
        }

        [Test]
        public void BlockSprite_IsOpaqueInsideCellsAndClearInHoles()
        {
            // L şeklinin sağ üstü (1,0) boş hücre: orada lokum olmamalı.
            var sprite = LokumArt.Block(Shapes.L, Color.green);
            var texture = sprite.texture;
            float ppu = LokumArt.BlockPixelsPerUnit, pad = LokumArt.ShadowPadding;
            Color At(float u, float v) => texture.GetPixel(Mathf.RoundToInt((u + pad) * ppu), Mathf.RoundToInt(texture.height - (v + pad) * ppu));

            Assert.That(At(0.5f, 0.5f).a, Is.EqualTo(1f).Within(0.01f), "dolu hücre");
            Assert.That(At(1.5f, 2.5f).a, Is.EqualTo(1f).Within(0.01f), "dolu hücre");
            Assert.That(At(1.5f, 0.5f).a, Is.EqualTo(0f).Within(0.01f), "boş hücre");
            Assert.That(At(0.5f, 1.0f).a, Is.EqualTo(1f).Within(0.01f), "aynı bloğun hücreleri arasında boşluk olmamalı");
        }
    }
}
