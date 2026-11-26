using System.Collections.Generic;
using System.Linq;
using LokumJam.Core;
using LokumJam.Core.Data;
using UnityEngine;

namespace LokumJam.Game
{
    /// <summary>
    /// Oyun akışı: bölümü yükler, sürüklemeyi hamleye çevirir, görseli günceller, HUD çizer.
    /// Oyun kuralları <see cref="Board"/>'da; burada yalnızca giriş ve görsel var.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        /// <summary>Bölüm editörünün "Oyna" düğmesi test edilecek bölümün JSON'unu bu anahtarla bırakır.</summary>
        public const string TestLevelKey = "LokumJam.TestLevelJson";

        const float DragStartThreshold = 0.15f; // hücre cinsinden; eksen bu mesafeden sonra kilitlenir
        const float SlideDuration = 0.14f;
        const float ExitDuration = 0.22f;

        [SerializeField] Camera _camera;

        Level _level;
        BoardView _boardView;

        // Bölüm listesi
        List<TextAsset> _levelAssets = new List<TextAsset>();
        int _levelIndex = -1;
        string _levelName = "";
        string _loadError;
        bool _isTestLevel;

        // Sürükleme durumu
        BlockView _dragged;
        Vector3 _dragStartWorld;
        Vector3 _dragOriginLocal;
        bool? _dragHorizontal;

        public Board Board { get; private set; }

        public bool IsAnimating => _boardView != null && _boardView.Blocks.Values.Any(b => b.IsAnimating);

        void Awake()
        {
            if (_camera == null) _camera = Camera.main;
            _boardView = new GameObject("Board").AddComponent<BoardView>();
            _boardView.transform.SetParent(transform, false);
        }

        void Start()
        {
            if (Board != null) return;

#if UNITY_EDITOR
            string testJson = UnityEditor.SessionState.GetString(TestLevelKey, "");
            if (!string.IsNullOrEmpty(testJson))
            {
                UnityEditor.SessionState.EraseString(TestLevelKey);
                _isTestLevel = true;
                LoadJson(testJson);
                return;
            }
#endif
            _levelAssets = LevelLibrary.LoadAssets();
            if (_levelAssets.Count == 0)
            {
                _loadError = $"{LevelLibrary.AssetsFolder} klasöründe hiç bölüm yok.";
                return;
            }
            LoadLevelAt(0);
        }

        public bool HasNextLevel => !_isTestLevel && _levelIndex + 1 < _levelAssets.Count;

        public void LoadLevelAt(int index)
        {
            _levelIndex = index;
            LoadJson(_levelAssets[index].text);
        }

        /// <summary>Bölümü JSON metninden yükler. Testler ve editörün "Oyna" düğmesi kullanır.</summary>
        public void LoadJson(string json)
        {
            try
            {
                var data = LevelLibrary.Parse(json);
                _levelName = string.IsNullOrEmpty(data.name) ? data.id : data.name;
                LoadLevel(LevelConverter.ToLevel(data));
            }
            catch (LevelFormatException e)
            {
                _loadError = e.Message;
                Board = null;
                _boardView.Clear();
                Debug.LogError($"[LokumJam] Bölüm yüklenemedi: {e.Message}");
            }
        }

        public void LoadLevel(Level level)
        {
            _loadError = null;
            _level = level;
            Restart();
        }

        public void Restart()
        {
            if (_level == null) return;
            CancelDrag();
            Board = new Board(_level);
            _boardView.Build(Board);
            FitCamera();
        }

        /// <summary>Hamleyi uygular ve görseli günceller. Sürükleme de testler de bunu kullanır.</summary>
        public MoveOutcome ApplyMove(Move move)
        {
            var view = _boardView.ViewOf(move.BlockId);
            if (view == null || !Board.Contains(move.BlockId)) return MoveOutcome.Invalid;

            var from = Board.PositionOf(move.BlockId);
            var outcome = Board.Move(move);

            if (outcome == MoveOutcome.Exited)
            {
                // Kenara kadar kay, sonra kapının içinden dışarı çık.
                var edge = _boardView.CellToLocal(from.Offset(move.Direction, move.Steps));
                var target = edge + BoardView.ToLocalVector(move.Direction) * 2.5f;
                _boardView.Forget(move.BlockId);
                view.ExitTo(target, ExitDuration);
            }
            else
            {
                // Geçersiz hamlede blok bulunduğu yere geri döner.
                view.SlideTo(_boardView.CellToLocal(Board.PositionOf(move.BlockId)), SlideDuration);
            }
            return outcome;
        }

        // --- Giriş (eski Input Manager; dokunmatik ekranda fare olayları dokunuşları da kapsar) ---

        void Update()
        {
            if (Board == null || Board.Status != GameStatus.Playing) return;

            if (Input.GetMouseButtonDown(0)) BeginDrag(PointerWorld());
            else if (_dragged != null && Input.GetMouseButton(0)) UpdateDrag(PointerWorld());
            else if (_dragged != null && Input.GetMouseButtonUp(0)) EndDrag(PointerWorld());
        }

        Vector3 PointerWorld()
        {
            var world = _camera.ScreenToWorldPoint(Input.mousePosition);
            world.z = 0f;
            return world;
        }

        void BeginDrag(Vector3 world)
        {
            var block = Board.BlockAt(_boardView.WorldToCell(world));
            if (block == null) return;
            var view = _boardView.ViewOf(block.Id);
            if (view == null || view.IsAnimating) return;

            _dragged = view;
            _dragStartWorld = world;
            _dragOriginLocal = view.transform.localPosition;
            _dragHorizontal = null;
            view.SetDragging(true);
        }

        void UpdateDrag(Vector3 world)
        {
            var delta = _boardView.transform.InverseTransformVector(world - _dragStartWorld);
            if (_dragHorizontal == null)
            {
                if (delta.magnitude < DragStartThreshold) return;
                _dragHorizontal = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y);
            }

            bool horizontal = _dragHorizontal.Value;
            float along = horizontal ? delta.x : -delta.y; // tahtada aşağı = dünyada -y
            along = DragResolver.ClampAlong(Board, _dragged.BlockId, horizontal, along);
            _dragged.transform.localPosition = _dragOriginLocal + (horizontal ? new Vector3(along, 0f) : new Vector3(0f, -along));
        }

        void EndDrag(Vector3 world)
        {
            UpdateDrag(world);
            var view = _dragged;
            view.SetDragging(false);

            if (_dragHorizontal.HasValue)
            {
                bool horizontal = _dragHorizontal.Value;
                var offset = view.transform.localPosition - _dragOriginLocal;
                float along = horizontal ? offset.x : -offset.y;
                if (DragResolver.TryResolve(Board, view.BlockId, horizontal, along, out var move))
                {
                    ApplyMove(move);
                    _dragged = null;
                    return;
                }
            }

            view.SlideTo(_dragOriginLocal, SlideDuration);
            _dragged = null;
        }

        void CancelDrag()
        {
            if (_dragged != null) _dragged.SetDragging(false);
            _dragged = null;
        }

        void FitCamera()
        {
            if (_camera == null) return;
            const float margin = 1.2f; // kapılar ve HUD için
            float halfHeight = Board.Height / 2f + margin + 0.6f;
            float halfWidth = Board.Width / 2f + margin;
            _camera.orthographic = true;
            _camera.orthographicSize = Mathf.Max(halfHeight, halfWidth / _camera.aspect);
            _camera.transform.position = new Vector3(0f, 0f, -10f);
            _camera.backgroundColor = PlaceholderArt.Background;
            _camera.clearFlags = CameraClearFlags.SolidColor;
        }

        // --- Geçici HUD (IMGUI) ---

        void OnGUI()
        {
            float scale = Screen.height / 900f;
            var label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(36 * scale), alignment = TextAnchor.MiddleCenter, wordWrap = true };
            label.normal.textColor = Color.white;
            var button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(28 * scale) };

            if (_loadError != null)
            {
                GUI.Label(new Rect(40 * scale, 0, Screen.width - 80 * scale, Screen.height), "Bölüm yüklenemedi:\n" + _loadError, label);
                return;
            }
            if (Board == null) return;

            string title = _isTestLevel ? $"TEST · {_levelName}" : _levelName;
            GUI.Label(new Rect(0, 15 * scale, Screen.width, 50 * scale), title, label);

            string moves = Board.Level.MoveLimit.HasValue
                ? $"Hamle: {Board.MovesUsed} / {Board.Level.MoveLimit.Value}"
                : $"Hamle: {Board.MovesUsed}";
            var small = new GUIStyle(label) { fontSize = Mathf.RoundToInt(28 * scale) };
            GUI.Label(new Rect(0, 65 * scale, Screen.width, 40 * scale), moves, small);

            float buttonWidth = 280 * scale, buttonHeight = 70 * scale;
            var restartRect = new Rect(Screen.width / 2f - buttonWidth / 2f, Screen.height - 110 * scale, buttonWidth, buttonHeight);
            if (GUI.Button(restartRect, "Yeniden Başla", button)) Restart();

            if (Board.Status != GameStatus.Playing && !IsAnimating)
            {
                string text = Board.Status == GameStatus.Won ? "Tebrikler! Bölüm tamamlandı" : "Hamlen bitti";
                var big = new GUIStyle(label) { fontSize = Mathf.RoundToInt(52 * scale), fontStyle = FontStyle.Bold };
                GUI.Label(new Rect(0, Screen.height / 2f - 60 * scale, Screen.width, 120 * scale), text, big);

                if (Board.Status == GameStatus.Won && HasNextLevel)
                {
                    var nextRect = new Rect(restartRect.x, restartRect.y - buttonHeight - 20 * scale, buttonWidth, buttonHeight);
                    if (GUI.Button(nextRect, "Sonraki Bölüm", button)) LoadLevelAt(_levelIndex + 1);
                }
            }
        }
    }
}
