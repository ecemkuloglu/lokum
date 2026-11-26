using System.Collections;
using System.Collections.Generic;
using LokumJam.Core;
using UnityEngine;

namespace LokumJam.Game
{
    /// <summary>
    /// Tahtanın görseli: tepsi, zemin karoları, duvarlar, kapılar ve blok görselleri.
    /// Bir hücre 1 dünya birimidir; tahta orijine ortalanır.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        public const float TrayRim = 0.34f;
        const float GateThickness = 0.42f;
        const float GateInset = 0.05f; // kapı merkezinin tahta kenarından uzaklığı = GateInset + kalınlık/2

        /// <summary>Kapıların ve kapıdan çıkan blokların sıralama katmanı (blok kapının altında kalır).</summary>
        public const int GateOrder = 5;
        public const int ExitingBlockOrder = 3;

        readonly Dictionary<int, BlockView> _blocks = new Dictionary<int, BlockView>();
        readonly List<(Gate Gate, Transform View)> _gates = new List<(Gate, Transform)>();
        readonly List<LockView> _locks = new List<LockView>();

        /// <summary>Kilitli bir kapının görseli: kararmış kapı ve üstünde asma kilit.</summary>
        sealed class LockView
        {
            public SpriteRenderer Gate;
            public Transform Padlock;
            public SpriteRenderer Body;
            public SpriteRenderer Shackle;
        }

        static readonly Color LockedTint = new Color(0.55f, 0.52f, 0.55f, 1f);
        Board _board;
        LokumTheme _theme;

        public IReadOnlyDictionary<int, BlockView> Blocks => _blocks;
        public LokumTheme Theme => _theme;

        /// <summary>Tepsi dahil tahtanın dünya birimi cinsinden boyutu.</summary>
        public Vector2 Extents => _board == null ? Vector2.zero : new Vector2(_board.Width / 2f + TrayRim + 0.1f, _board.Height / 2f + TrayRim + 0.1f);

        public void Build(Board board, LokumTheme theme, bool animateIn = false)
        {
            Clear();
            _board = board;
            _theme = theme;

            var tray = Sprite("Tray", LokumArt.Tray(board.Width, board.Height, TrayRim, theme.Tray), Vector3.zero, 0);
            tray.transform.SetAsFirstSibling();

            var tile = LokumArt.Tile();
            var wall = LokumArt.WallTile(theme);
            for (int x = 0; x < board.Width; x++)
            {
                for (int y = 0; y < board.Height; y++)
                {
                    var cell = new Cell(x, y);
                    var tileRenderer = Sprite("Tile", tile, CellToLocal(cell), 1);
                    tileRenderer.color = (x + y) % 2 == 0 ? theme.TileLight : theme.TileDark;
                    if (board.IsWall(cell)) Sprite("Wall", wall, CellToLocal(cell), 3);
                }
            }

            foreach (var gate in board.Level.Gates)
                BuildGate(gate, theme);

            // Çıkan bloklar yalnızca bu alanın içinde görünür: kapının altından geçip dış kenarında kaybolurlar.
            var mask = new GameObject("Exit Mask").AddComponent<SpriteMask>();
            mask.transform.SetParent(transform, false);
            mask.sprite = LokumArt.Square();
            float reach = 2f * (GateInset + GateThickness);
            mask.transform.localScale = new Vector3(board.Width + reach, board.Height + reach, 1f);

            int order = 0;
            foreach (var block in board.Blocks)
            {
                var view = BlockView.Create(block, transform, theme);
                view.transform.localPosition = CellToLocal(board.PositionOf(block.Id));
                _blocks.Add(block.Id, view);
                if (animateIn) view.Pop(0.05f + order++ * 0.05f);
            }
        }

        public void Clear()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
            }
            _blocks.Clear();
            _gates.Clear();
            _locks.Clear();
        }

        public BlockView ViewOf(int blockId) => _blocks.TryGetValue(blockId, out var view) ? view : null;

        public void Forget(int blockId) => _blocks.Remove(blockId);

        /// <summary>Hücre merkezinin yerel konumu.</summary>
        public Vector3 CellToLocal(Cell cell)
        {
            return new Vector3(cell.X - (_board.Width - 1) / 2f, (_board.Height - 1) / 2f - cell.Y, 0f);
        }

        public Cell WorldToCell(Vector3 world)
        {
            var local = transform.InverseTransformPoint(world);
            int x = Mathf.RoundToInt(local.x + (_board.Width - 1) / 2f);
            int y = Mathf.RoundToInt((_board.Height - 1) / 2f - local.y);
            return new Cell(x, y);
        }

        /// <summary>Tahta yönündeki birim vektörün yerel karşılığı (tahtada aşağı = dünyada -y).</summary>
        public static Vector3 ToLocalVector(Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return Vector3.up;
                case Direction.Down: return Vector3.down;
                case Direction.Left: return Vector3.left;
                default: return Vector3.right;
            }
        }

        /// <summary>Bloğun çıktığı kapıyı kısa bir büyüme ile vurgular; kapının yerel konumunu döner.</summary>
        public Vector3 PulseGate(Side side, int from, int to)
        {
            foreach (var (gate, view) in _gates)
            {
                if (gate.Side != side || !gate.Covers(from, to)) continue;
                if (Application.isPlaying && isActiveAndEnabled) StartCoroutine(Pulse(view));
                return view.localPosition;
            }
            return Vector3.zero;
        }

        static IEnumerator Pulse(Transform view)
        {
            const float duration = 0.28f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                if (view == null) yield break;
                float k = Mathf.Sin(t / duration * Mathf.PI);
                view.localScale = new Vector3(1f + 0.08f * k, 1f + 0.25f * k, 1f);
                yield return null;
            }
            if (view != null) view.localScale = Vector3.one;
        }

        static Vector3 OutwardOf(Side side)
        {
            switch (side)
            {
                case Side.Top: return Vector3.up;
                case Side.Bottom: return Vector3.down;
                case Side.Left: return Vector3.left;
                default: return Vector3.right;
            }
        }

        /// <summary>Kilitli kapı var mı (açılmamış)?</summary>
        public bool HasLocks => _locks.Count > 0;

        /// <summary>Bütün kilitleri açar: halka kalkar, kilit havalanıp kaybolur, kapı rengine kavuşur.</summary>
        public void UnlockAll(System.Action<Vector3> onEachUnlock = null)
        {
            int i = 0;
            foreach (var lockView in _locks)
            {
                onEachUnlock?.Invoke(lockView.Padlock.localPosition);
                if (Application.isPlaying && isActiveAndEnabled) StartCoroutine(Unlock(lockView, i++ * 0.08f));
                else { lockView.Gate.color = Color.white; DestroyImmediate(lockView.Padlock.gameObject); }
            }
            _locks.Clear();
        }

        static IEnumerator Unlock(LockView view, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            // 1) Halka yukarı fırlar ve yana döner.
            const float open = 0.16f;
            for (float t = 0f; t < open; t += Time.deltaTime)
            {
                if (view.Padlock == null) yield break;
                float k = Ease.OutBack(t / open);
                view.Shackle.transform.localPosition = new Vector3(0.06f * k, 0.1f + 0.1f * k, 0f);
                view.Shackle.transform.localRotation = Quaternion.Euler(0f, 0f, -25f * k);
                yield return null;
            }
            // 2) Kilit havalanıp küçülerek kaybolur, kapı rengine kavuşur.
            const float fly = 0.35f;
            var start = view.Padlock.localPosition;
            for (float t = 0f; t < fly; t += Time.deltaTime)
            {
                if (view.Padlock == null) yield break;
                float k = t / fly;
                view.Padlock.localPosition = start + new Vector3(0f, 0.6f * Ease.OutCubic(k), 0f);
                view.Padlock.localScale = Vector3.one * 1.5f * (1f - 0.5f * k);
                var fade = new Color(1f, 1f, 1f, 1f - k * k);
                view.Body.color = fade;
                view.Shackle.color = fade;
                if (view.Gate != null) view.Gate.color = Color.Lerp(LockedTint, Color.white, k);
                yield return null;
            }
            if (view.Gate != null) view.Gate.color = Color.white;
            if (view.Padlock != null) Destroy(view.Padlock.gameObject);
        }

        void BuildGate(Gate gate, LokumTheme theme)
        {
            float halfW = _board.Width / 2f;
            float halfH = _board.Height / 2f;
            float offset = GateInset + GateThickness / 2f;

            float along = (gate.Start + gate.End) / 2f;
            Vector3 position;
            float angle;
            switch (gate.Side)
            {
                case Side.Top: position = new Vector3(along - (_board.Width - 1) / 2f, halfH + offset); angle = 0f; break;
                case Side.Bottom: position = new Vector3(along - (_board.Width - 1) / 2f, -halfH - offset); angle = 180f; break;
                case Side.Left: position = new Vector3(-halfW - offset, (_board.Height - 1) / 2f - along); angle = 90f; break;
                default: position = new Vector3(halfW + offset, (_board.Height - 1) / 2f - along); angle = -90f; break;
            }

            var renderer = Sprite($"Gate {gate.Side} {gate.Color}", LokumArt.Gate(gate.Length, theme.ColorOf(gate.Color)), position, GateOrder);
            renderer.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            _gates.Add((gate, renderer.transform));

            if (gate.Locked)
            {
                renderer.color = LockedTint;
                var padlock = new GameObject("Padlock").transform;
                padlock.SetParent(transform, false);
                // Kilit kapının dış kenarına biraz taşsın ki tahtadaki blokları örtmesin.
                padlock.localPosition = position + OutwardOf(gate.Side) * 0.12f;
                padlock.localScale = Vector3.one * 1.5f;
                var shackle = Sprite("Shackle", LokumArt.PadlockShackle(), Vector3.zero, GateOrder + 1);
                shackle.transform.SetParent(padlock, false);
                shackle.transform.localPosition = new Vector3(0f, 0.1f, 0f);
                var body = Sprite("Body", LokumArt.PadlockBody(), Vector3.zero, GateOrder + 2);
                body.transform.SetParent(padlock, false);
                body.transform.localPosition = new Vector3(0f, -0.04f, 0f);
                _locks.Add(new LockView { Gate = renderer, Padlock = padlock, Body = body, Shackle = shackle });
            }
        }

        SpriteRenderer Sprite(string name, Sprite sprite, Vector3 position, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform, false);
            renderer.transform.localPosition = position;
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}
