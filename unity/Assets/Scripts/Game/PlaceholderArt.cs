using LokumJam.Core;
using UnityEngine;

namespace LokumJam.Game
{
    /// <summary>
    /// Geçici görseller: düz kare sprite ve renk tablosu.
    /// 6. adımda tema katmanı (lokum görselleri) bunun yerini alacak.
    /// </summary>
    public static class PlaceholderArt
    {
        static Sprite _square;

        /// <summary>1x1 birimlik beyaz kare. Renk SpriteRenderer.color ile verilir.</summary>
        public static Sprite Square
        {
            get
            {
                if (_square != null) return _square;
                var texture = new Texture2D(4, 4) { filterMode = FilterMode.Point, name = "PlaceholderSquare" };
                var pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                texture.SetPixels(pixels);
                texture.Apply();
                _square = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                _square.name = "PlaceholderSquare";
                return _square;
            }
        }

        public static readonly Color Background = new Color32(0x2B, 0x23, 0x30, 0xFF);
        public static readonly Color Tile = new Color32(0xF3, 0xE9, 0xD8, 0xFF);
        public static readonly Color TileAlt = new Color32(0xEA, 0xDC, 0xC6, 0xFF);
        public static readonly Color Wall = new Color32(0x5A, 0x4A, 0x5E, 0xFF);

        public static Color ColorOf(BlockColor color)
        {
            switch (color)
            {
                case BlockColor.Pink: return new Color32(0xF2, 0x8F, 0xB1, 0xFF);
                case BlockColor.Green: return new Color32(0x8C, 0xC0, 0x5A, 0xFF);
                case BlockColor.Yellow: return new Color32(0xF5, 0xD0, 0x4C, 0xFF);
                case BlockColor.Orange: return new Color32(0xF5, 0x9A, 0x3E, 0xFF);
                case BlockColor.Red: return new Color32(0xD9, 0x3F, 0x4B, 0xFF);
                case BlockColor.Purple: return new Color32(0xA8, 0x86, 0xD6, 0xFF);
                default: return new Color32(0xF7, 0xF0, 0xE1, 0xFF);
            }
        }

        public static SpriteRenderer CreateQuad(string name, Transform parent, Vector2 localPosition, Vector2 size, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Square;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }
    }
}
