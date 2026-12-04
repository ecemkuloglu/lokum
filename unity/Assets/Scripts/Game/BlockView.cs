using System;
using System.Collections;
using LokumJam.Core;
using UnityEngine;

namespace LokumJam.Game
{
    /// <summary>
    /// Bir bloğun görseli: tek parça lokum sprite'ı ve altındaki yumuşak gölge.
    /// Kökü bloğun (0,0) hücresinin merkezindedir. Ölçek ve esneme ayrı bir "gövde" nesnesine uygulanır;
    /// böylece kökün konumu her zaman tahtadaki gerçek yeri gösterir.
    /// </summary>
    public sealed class BlockView : MonoBehaviour
    {
        const int SortingOrder = 10;
        const int DraggingSortingOrder = 30;

        static readonly Vector3 RestShadowOffset = new Vector3(0f, -0.11f, 0f);
        static readonly Vector3 LiftedShadowOffset = new Vector3(0.07f, -0.2f, 0f);
        const float RestShadowAlpha = 0.34f;
        const float LiftedShadowAlpha = 0.22f;
        const float LiftedScale = 1.06f;

        public int BlockId => Block.Id;
        public Block Block { get; private set; }
        public bool IsAnimating { get; private set; }

        /// <summary>Şeklin merkezi, kök konumuna göre (hücre cinsinden; y yukarı).</summary>
        public Vector3 CenterOffset { get; private set; }

        Transform _body;       // ölçek / esneme
        SpriteRenderer _sprite;
        SpriteRenderer _shadow;
        SpriteRenderer _emblem; // anahtar lokumun altın anahtarı (yoksa null)
        Coroutine _move;
        Coroutine _pose;
        float _lift;           // 0 = yerde, 1 = parmakta

        public static BlockView Create(Block block, Transform parent, LokumTheme theme)
        {
            var go = new GameObject($"Block {block.Id} ({block.Color})");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<BlockView>();
            view.Build(block, theme);
            return view;
        }

        void Build(Block block, LokumTheme theme)
        {
            Block = block;
            CenterOffset = new Vector3((block.Shape.Width - 1) / 2f, -(block.Shape.Height - 1) / 2f, 0f);

            // Gövde, şeklin merkezinde durur ki esneme ve büyüme ortadan olsun.
            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);
            _body.localPosition = CenterOffset;

            _shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();
            _shadow.transform.SetParent(_body, false);
            _shadow.sprite = LokumArt.BlockShadow(block.Shape, block is SimitBlock);
            _shadow.sortingOrder = SortingOrder - 1;

            _sprite = new GameObject("Lokum").AddComponent<SpriteRenderer>();
            _sprite.transform.SetParent(_body, false);
            _sprite.transform.localPosition = -CenterOffset;
            _sprite.sprite = block is SimitBlock
                ? LokumArt.Simit(block.Shape, theme.ColorOf(block.Color))
                : LokumArt.Block(block.Shape, theme.ColorOf(block.Color));
            _sprite.sortingOrder = SortingOrder;

            if (block.IsKey)
            {
                _emblem = new GameObject("Key").AddComponent<SpriteRenderer>();
                _emblem.transform.SetParent(_sprite.transform, false);
                var cell = CenterCell(block.Shape);
                _emblem.transform.localPosition = new Vector3(cell.X, -cell.Y, 0f);
                _emblem.sprite = LokumArt.KeyEmblem();
                _emblem.transform.localScale = Vector3.one * 1.45f;
            }
            SetOrder(SortingOrder);

            ApplyLift();
        }

        /// <summary>Şeklin merkezine en yakın dolu hücre (amblem buraya konur).</summary>
        static Cell CenterCell(Shape shape)
        {
            float cx = (shape.Width - 1) / 2f, cy = (shape.Height - 1) / 2f;
            Cell best = shape.Cells[0];
            float bestDistance = float.MaxValue;
            foreach (var c in shape.Cells)
            {
                float d = (c.X - cx) * (c.X - cx) + (c.Y - cy) * (c.Y - cy);
                if (d < bestDistance) { bestDistance = d; best = c; }
            }
            return best;
        }

        void SetOrder(int order)
        {
            _sprite.sortingOrder = order;
            _shadow.sortingOrder = order - 1;
            if (_emblem != null) _emblem.sortingOrder = order + 1;
        }

        void SetMask(SpriteMaskInteraction interaction)
        {
            _sprite.maskInteraction = interaction;
            _shadow.maskInteraction = interaction;
            if (_emblem != null) _emblem.maskInteraction = interaction;
        }

        // --- Sürükleme ---

        public void SetDragging(bool dragging)
        {
            SetOrder(dragging ? DraggingSortingOrder : SortingOrder);
            if (_pose != null) StopCoroutine(_pose);
            if (Application.isPlaying && isActiveAndEnabled) _pose = StartCoroutine(LiftTo(dragging ? 1f : 0f, dragging ? 0.08f : 0.12f));
            else { _lift = dragging ? 1f : 0f; ApplyLift(); }
        }

        IEnumerator LiftTo(float target, float duration)
        {
            float start = _lift;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                _lift = Mathf.Lerp(start, target, Ease.OutCubic(t / duration));
                ApplyLift();
                yield return null;
            }
            _lift = target;
            ApplyLift();
            _pose = null;
        }

        void ApplyLift()
        {
            _body.localScale = Vector3.one * Mathf.Lerp(1f, LiftedScale, _lift);
            _shadow.transform.localPosition = Vector3.Lerp(RestShadowOffset, LiftedShadowOffset, _lift) - CenterOffset;
            _shadow.color = new UnityEngine.Color(0.08f, 0.02f, 0.05f, Mathf.Lerp(RestShadowAlpha, LiftedShadowAlpha, _lift));
        }

        // --- Hamle animasyonları ---

        /// <summary>Hedefe kayar. <paramref name="bump"/> verilirse varışta o yönde engele çarpmış gibi esner.</summary>
        public void SlideTo(Vector3 target, float duration, Direction? bump = null, Action onComplete = null)
        {
            if (_move != null) StopCoroutine(_move);
            _move = StartCoroutine(Slide(target, duration, bump, onComplete));
        }

        IEnumerator Slide(Vector3 target, float duration, Direction? bump, Action onComplete)
        {
            IsAnimating = true;
            var start = transform.localPosition;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                transform.localPosition = Vector3.LerpUnclamped(start, target, Ease.OutCubic(t / duration));
                yield return null;
            }
            transform.localPosition = target;
            IsAnimating = false;
            _move = null;
            onComplete?.Invoke();

            if (bump.HasValue) yield return Squash(bump.Value, 0.16f, 0.1f);
        }

        /// <summary>Çarpma esnemesi: hareket ekseninde basılır, diğer eksende genişler, yaylanarak geri döner.</summary>
        IEnumerator Squash(Direction direction, float duration, float amount)
        {
            bool horizontal = direction == Direction.Left || direction == Direction.Right;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.Sin(t / duration * Mathf.PI) * (1f - t / duration * 0.5f);
                float along = 1f - amount * k, across = 1f + amount * 0.6f * k;
                _body.localScale = horizontal ? new Vector3(along, across, 1f) : new Vector3(across, along, 1f);
                yield return null;
            }
            ApplyLift();
        }

        /// <summary>
        /// Kapıdan çıkış: kenara kadar kayar, kapının içine doğru basılarak küçülür, kaybolur ve kendini yok eder.
        /// <paramref name="onEnterGate"/>, blok kapıya değdiği an çağrılır (efekt ve ses için); <paramref name="onDone"/> en sonda.
        /// </summary>
        public void ExitThrough(Vector3 edge, Direction direction, float slideDuration, float exitDuration, Action onEnterGate, Action onDone)
        {
            if (_move != null) StopCoroutine(_move);
            if (_pose != null) StopCoroutine(_pose);
            _body.localScale = Vector3.one;
            _move = StartCoroutine(Exit(edge, direction, slideDuration, exitDuration, onEnterGate, onDone));
        }

        IEnumerator Exit(Vector3 edge, Direction direction, float slideDuration, float exitDuration, Action onEnterGate, Action onDone)
        {
            IsAnimating = true;
            // Kapının altından geçsin ve tahta maskesinin dışında kaybolsun.
            SetOrder(BoardView.ExitingBlockOrder);
            SetMask(SpriteMaskInteraction.VisibleInsideMask);

            var start = transform.localPosition;
            for (float t = 0f; t < slideDuration; t += Time.deltaTime)
            {
                transform.localPosition = Vector3.Lerp(start, edge, Ease.InQuad(t / slideDuration));
                yield return null;
            }
            transform.localPosition = edge;
            onEnterGate?.Invoke();

            // Bloğun hareket yönündeki boyu kadar + kapı kalınlığı kadar ilerle: tamamen kapının içine girer.
            var dir = BoardView.ToLocalVector(direction);
            bool horizontal = direction == Direction.Left || direction == Direction.Right;
            float length = (horizontal ? Block.Shape.Width : Block.Shape.Height) + 0.6f;
            var color = _sprite.color;
            for (float t = 0f; t < exitDuration; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / exitDuration);
                transform.localPosition = edge + dir * (length * Mathf.Lerp(k, k * k, 0.3f));
                float across = 1f - 0.12f * Mathf.Sin(k * Mathf.PI); // kapıdan geçerken hafifçe sıkışır
                _body.localScale = horizontal ? new Vector3(1f, across, 1f) : new Vector3(across, 1f, 1f);
                _shadow.color = new UnityEngine.Color(0f, 0f, 0f, RestShadowAlpha * (1f - k));
                yield return null;
            }
            _sprite.color = color;

            IsAnimating = false;
            onDone?.Invoke();
            Destroy(gameObject);
        }

        /// <summary>Kazanınca veya bölüm açılırken küçük bir zıplama.</summary>
        public void Pop(float delay)
        {
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            if (_pose != null) StopCoroutine(_pose);
            _pose = StartCoroutine(PopRoutine(delay));
        }

        IEnumerator PopRoutine(float delay)
        {
            _body.localScale = Vector3.zero;
            _shadow.enabled = false;
            if (delay > 0f) yield return new WaitForSeconds(delay);
            _shadow.enabled = true;
            const float duration = 0.32f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                _body.localScale = Vector3.one * Ease.OutBack(t / duration);
                yield return null;
            }
            _pose = null;
            ApplyLift();
        }
    }

    /// <summary>Animasyon eğrileri (0..1 → 0..1).</summary>
    public static class Ease
    {
        public static float OutCubic(float x) { float i = 1f - Mathf.Clamp01(x); return 1f - i * i * i; }
        public static float InCubic(float x) { x = Mathf.Clamp01(x); return x * x * x; }
        public static float InQuad(float x) { x = Mathf.Clamp01(x); return x * x; }

        public static float OutBack(float x)
        {
            x = Mathf.Clamp01(x);
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float m = x - 1f;
            return 1f + c3 * m * m * m + c1 * m * m;
        }
    }
}
