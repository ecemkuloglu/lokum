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
            Color At(float u, float v) => Pixel(sprite, u, v);

            Assert.That(At(0.5f, 0.5f).a, Is.EqualTo(1f).Within(0.01f), "dolu hücre");
            Assert.That(At(1.5f, 2.5f).a, Is.EqualTo(1f).Within(0.01f), "dolu hücre");
            Assert.That(At(1.5f, 0.5f).a, Is.EqualTo(0f).Within(0.01f), "boş hücre");
            Assert.That(At(0.5f, 1.0f).a, Is.EqualTo(1f).Within(0.01f), "aynı bloğun hücreleri arasında boşluk olmamalı");
        }

        static Color Pixel(Sprite sprite, float u, float v)
        {
            var texture = sprite.texture;
            float ppu = LokumArt.BlockPixelsPerUnit, pad = LokumArt.ShadowPadding;
            return texture.GetPixel(Mathf.RoundToInt((u + pad) * ppu), Mathf.RoundToInt(texture.height - (v + pad) * ppu));
        }

        // Karedeki opak piksellerin ortalaması: tek tanenin sonucu bozmasını önler.
        static Color AveragePixel(Sprite sprite, float u, float v, float halfSize)
        {
            Color sum = Color.clear;
            int n = 0;
            for (float du = -halfSize; du <= halfSize + 1e-4f; du += 1f / LokumArt.BlockPixelsPerUnit)
                for (float dv = -halfSize; dv <= halfSize + 1e-4f; dv += 1f / LokumArt.BlockPixelsPerUnit)
                {
                    var c = Pixel(sprite, u + du, v + dv);
                    if (c.a < 1f) continue;
                    sum += c; n++;
                }
            return n == 0 ? Color.clear : sum / n;
        }

        [Test]
        public void BlockTop_KeepsMostOfItsColor()
        {
            // Pudra rengi örtmemeli: 1x1 pembe lokumun ortası, temel rengin doygunluğunun en az %75'ini korur.
            var pink = LokumTheme.Eminonu.Pink;
            Color.RGBToHSV(pink, out _, out float baseS, out _);
            Color.RGBToHSV(AveragePixel(LokumArt.Block(Shape.Parse("X"), pink), 0.5f, 0.5f, 0.1f), out _, out float s, out _);
            Assert.That(s, Is.GreaterThanOrEqualTo(baseS * 0.75f));
        }

        [Test]
        public void Block_HasHighlightTowardLight()
        {
            // Sol üst bölgedeki en parlak piksel, sağ alttaki en parlak pikselden belirgin parlak.
            var sprite = LokumArt.Block(Shape.Parse("X"), LokumTheme.Eminonu.Green);
            float MaxV(float u0, float v0) { float m = 0; for (float u = u0; u < u0 + 0.4f; u += 0.02f) for (float v = v0; v < v0 + 0.4f; v += 0.02f) { var c = Pixel(sprite, u, v); if (c.a < 1f) continue; Color.RGBToHSV(c, out _, out _, out float val); m = Mathf.Max(m, val); } return m; }
            Assert.That(MaxV(0.08f, 0.08f), Is.GreaterThan(MaxV(0.52f, 0.52f) + 0.1f));
        }

        [Test]
        public void CreamBlock_IsNotWashedOut()
        {
            var cream = LokumTheme.Eminonu.Cream;
            var c = Pixel(LokumArt.Block(Shape.Parse("X"), cream), 0.5f, 0.5f);
            Assert.That(c.r + c.g + c.b, Is.LessThan(2.97f), "orta beyaza doymamalı");
            Assert.That(c.r, Is.GreaterThan(c.b), "krem tonu korunmalı");
        }

        [Test]
        public void BlockColors_StayDistinct()
        {
            // Tema renk çiftleri lokum ortasında, temel renkler arasındaki uzaklığın en az %85'i kadar ayrı.
            var t = LokumTheme.Eminonu;
            var pairs = new[] { (t.Red, t.Pink), (t.Orange, t.Yellow), (t.Red, t.Orange), (t.Purple, t.Pink) };
            foreach (var (a, b) in pairs)
            {
                Color ca = AveragePixel(LokumArt.Block(Shape.Parse("X"), a), 0.5f, 0.5f, 0.1f), cb = AveragePixel(LokumArt.Block(Shape.Parse("X"), b), 0.5f, 0.5f, 0.1f);
                float baseDist = Vector3.Distance((Vector4)a, (Vector4)b), dist = Vector3.Distance((Vector4)ca, (Vector4)cb);
                Assert.That(dist, Is.GreaterThanOrEqualTo(baseDist * 0.85f), $"{a} / {b}");
            }
        }
    }
}
