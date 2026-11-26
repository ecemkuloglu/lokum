using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LokumJam.Core;
using UnityEngine;

namespace LokumJam.Game
{
    /// <summary>Bir bloğun görseli. Kökü bloğun (0,0) hücresinin merkezindedir.</summary>
    public sealed class BlockView : MonoBehaviour
    {
        const float CellFill = 0.86f;
        const int SortingOrder = 10;
        const int DraggingSortingOrder = 20;

        public int BlockId { get; private set; }
        public bool IsAnimating { get; private set; }

        readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>();

        public static BlockView Create(Block block, Transform parent)
        {
            var go = new GameObject($"Block {block.Id} ({block.Color})");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<BlockView>();
            view.Build(block);
            return view;
        }

        void Build(Block block)
        {
            BlockId = block.Id;
            var color = PlaceholderArt.ColorOf(block.Color);
            var cells = new HashSet<Cell>(block.Shape.Cells);

            foreach (var cell in cells)
            {
                _renderers.Add(PlaceholderArt.CreateQuad("Cell", transform, ToLocal(cell), Vector2.one * CellFill, color, SortingOrder));

                // Komşu hücreler arasındaki boşluğu doldur; blok tek parça görünsün.
                var right = new Cell(cell.X + 1, cell.Y);
                if (cells.Contains(right))
                    _renderers.Add(PlaceholderArt.CreateQuad("Bridge", transform, (ToLocal(cell) + ToLocal(right)) / 2f, new Vector2(1f - CellFill, CellFill), color, SortingOrder));
                var down = new Cell(cell.X, cell.Y + 1);
                if (cells.Contains(down))
                    _renderers.Add(PlaceholderArt.CreateQuad("Bridge", transform, (ToLocal(cell) + ToLocal(down)) / 2f, new Vector2(CellFill, 1f - CellFill), color, SortingOrder));

                // 2x2 dolu kare varsa dört hücrenin ortasındaki küçük boşluğu da doldur.
                var diagonal = new Cell(cell.X + 1, cell.Y + 1);
                if (cells.Contains(right) && cells.Contains(down) && cells.Contains(diagonal))
                    _renderers.Add(PlaceholderArt.CreateQuad("Bridge", transform, (ToLocal(cell) + ToLocal(diagonal)) / 2f, Vector2.one * (1f - CellFill), color, SortingOrder));
            }
        }

        /// <summary>Şekil içi hücre ofsetini yerel konuma çevirir (tahtada y aşağı, dünyada yukarı).</summary>
        static Vector2 ToLocal(Cell offset) => new Vector2(offset.X, -offset.Y);

        public void SetDragging(bool dragging)
        {
            foreach (var r in _renderers) r.sortingOrder = dragging ? DraggingSortingOrder : SortingOrder;
            transform.localScale = dragging ? Vector3.one * 1.04f : Vector3.one;
        }

        public void SlideTo(Vector3 target, float duration, Action onComplete = null)
        {
            StopAllCoroutines();
            StartCoroutine(Animate(target, duration, false, onComplete));
        }

        /// <summary>Kapıdan dışarı kayar, küçülerek kaybolur ve kendini yok eder.</summary>
        public void ExitTo(Vector3 target, float duration, Action onComplete = null)
        {
            StopAllCoroutines();
            StartCoroutine(Animate(target, duration, true, onComplete));
        }

        IEnumerator Animate(Vector3 target, float duration, bool exit, Action onComplete)
        {
            IsAnimating = true;
            var start = transform.localPosition;
            var startScale = transform.localScale;
            var colors = _renderers.Select(r => r.color).ToArray();

            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = EaseOutCubic(t / duration);
                transform.localPosition = Vector3.LerpUnclamped(start, target, k);
                if (exit)
                {
                    transform.localScale = Vector3.Lerp(startScale, startScale * 0.6f, k);
                    for (int i = 0; i < _renderers.Count; i++)
                        _renderers[i].color = new Color(colors[i].r, colors[i].g, colors[i].b, 1f - k);
                }
                yield return null;
            }

            transform.localPosition = target;
            IsAnimating = false;
            onComplete?.Invoke();
            if (exit) Destroy(gameObject);
        }

        static float EaseOutCubic(float x)
        {
            float inv = 1f - Mathf.Clamp01(x);
            return 1f - inv * inv * inv;
        }
    }
}
