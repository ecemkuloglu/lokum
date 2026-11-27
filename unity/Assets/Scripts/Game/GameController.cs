using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LokumJam.Core;
using LokumJam.Core.Data;
using UnityEngine;

namespace LokumJam.Game
{
    /// <summary>
    /// Oyun akışı: bölümü yükler, sürüklemeyi hamleye çevirir, görseli, sesi ve arayüzü günceller.
    /// Oyun kuralları <see cref="Board"/>'da; burada yalnızca giriş ve sunum var.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        /// <summary>Bölüm editörünün "Oyna" düğmesi test edilecek bölümün JSON'unu bu anahtarla bırakır.</summary>
        public const string TestLevelKey = "LokumJam.TestLevelJson";

        const float DragStartThreshold = 0.15f; // hücre cinsinden; eksen bu mesafeden sonra kilitlenir
        const float ExitIntoGateDuration = 0.1f;
        const float ResultDelay = 0.35f;

        [SerializeField] Camera _camera;
        [Tooltip("Boş bırakılırsa varsayılan Eminönü teması kullanılır.")]
        [SerializeField] LokumTheme _theme;
        [Tooltip("Her tıklamada giriş durumunu Console'a yazar (sürükleme sorunlarını teşhis için).")]
        [SerializeField] bool _logInput;

        Level _level;
        BoardView _boardView;
        SpriteRenderer _background;
        Hud _hud;
        GameAudio _audio;
        int _exiting;           // kapıdan çıkmakta olan (artık tahtada olmayan) bloklar
        bool _resultShown;
        Coroutine _resultRoutine;

        // Bölüm listesi
        List<TextAsset> _levelAssets = new List<TextAsset>();
        int _levelIndex = -1;
        string _levelName = "";
        string _levelHint = "";
        string _loadError;
        bool _isTestLevel;

        // Sürükleme durumu
        BlockView _dragged;
        Vector3 _dragStartWorld;
        Vector3 _dragOriginLocal;
        bool? _dragHorizontal;

        public Board Board { get; private set; }

        /// <summary>Etkin tema: sahnede atanmışsa o, değilse bölümün semtine göre (Eminönü, Kapalıçarşı…).</summary>
        public LokumTheme Theme => _theme != null ? _theme : _districtTheme != null ? _districtTheme : LokumTheme.Eminonu;

        LokumTheme _districtTheme;

        public Hud Hud => _hud;

        /// <summary>Herhangi bir blok kayıyor ya da kapıdan çıkıyor mu?</summary>
        public bool IsAnimating => _exiting > 0 || (_boardView != null && _boardView.Blocks.Values.Any(b => b.IsAnimating));

        bool _initialized;

        /// <summary>İlerlemenin nereye kaydedileceği. Oyunda cihaz (PlayerPrefs); testler belleğe yönlendirir.</summary>
        public static Func<IProgressStore> ProgressStoreFactory = () => new PlayerPrefsProgressStore();

        Progress _progress;
        readonly List<string> _levelIds = new List<string>();
        readonly List<string> _levelNames = new List<string>();
        HomeView _home;

        /// <summary>Ana sayfa görünümü.</summary>
        public HomeView Home => _home;

        public bool IsHomeVisible => _home != null && _home.IsVisible;

        /// <summary>Tahta dokunuşları kabul ediyor mu? Ana sayfa açıkken ya da bölüm bitmişken hayır.</summary>
        public bool AcceptsInput => !IsHomeVisible && Board != null && Board.Status == GameStatus.Playing;

        public Progress Progress => _progress;

        void Awake() => Initialize(_camera);

        /// <summary>
        /// Görsel katmanı kurar. Oyunda Awake çağırır; oyun dışında (ekran görüntüsü aracı) elle çağrılır.
        /// </summary>
        public void Initialize(Camera camera)
        {
            if (_initialized) return;
            _initialized = true;
            _camera = camera != null ? camera : Camera.main;

            _background = new GameObject("Background").AddComponent<SpriteRenderer>();
            _background.transform.SetParent(transform, false);
            _background.sprite = LokumArt.Background(Theme);
            _background.sortingOrder = -100;

            _boardView = new GameObject("Board").AddComponent<BoardView>();
            _boardView.transform.SetParent(transform, false);

            // Sahnede ses dinleyicisi yoksa ses çalınmaz ve Unity her karede uyarı basar.
            if (FindAnyObjectByType<AudioListener>() == null && _camera != null)
                _camera.gameObject.AddComponent<AudioListener>();
            _audio = gameObject.AddComponent<GameAudio>();
            _progress = new Progress(ProgressStoreFactory());

            _hud = Hud.Create(transform, _camera, Theme);
            _hud.RestartClicked += Restart;
            _hud.RetryClicked += Restart;
            _hud.NextClicked += () => { if (HasNextLevel) LoadLevelAt(_levelIndex + 1); };
            _hud.AnyButtonClicked += () => _audio.Tap();
            _hud.HomeClicked += ShowHome;

            _home = HomeView.Create(transform, _camera);
            _home.PlayClicked += () => { _audio.Tap(); PlayFromHome(); };
            _home.Hide();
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
            if (!LoadLibrary())
            {
                _loadError = $"{LevelLibrary.AssetsFolder} klasöründe hiç bölüm yok.";
                _hud.ShowError(_loadError);
                return;
            }
            LoadLevelAt(_progress.ResumeIndex(_levelIds)); // kaldığı yer, ana sayfanın arkasında hazır bekler
            ShowHome();
        }

        /// <summary>Bölüm listesini (kimlik ve ad) okur. Bölüm yoksa false. Ekran görüntüsü aracı da kullanır.</summary>
        public bool LoadLibrary()
        {
            _levelAssets = LevelLibrary.LoadAssets();
            _levelIds.Clear();
            _levelIds.AddRange(_levelAssets.Select(a => a.name));
            _levelNames.Clear();
            _levelNames.AddRange(_levelAssets.Select(NameOf));
            return _levelAssets.Count > 0;
        }

        static string NameOf(TextAsset asset)
        {
            try
            {
                var data = LevelLibrary.Parse(asset.text);
                return string.IsNullOrEmpty(data.name) ? data.id : data.name;
            }
            catch (LevelFormatException)
            {
                return asset.name;
            }
        }

        /// <summary>Ana sayfayı açar: kaldığın bölüm, semti ve dükkân vitrini.</summary>
        public void ShowHome()
        {
            CancelDrag();
            var summary = HomeSummary.From(_levelIds, _levelNames, _progress);
            var theme = _theme != null ? _theme : LokumTheme.ForDistrict(summary.District);
            _hud.HideResult();
            _hud.SetVisible(false);
            _home.Show(summary, theme);
        }

        /// <summary>Başla: kaldığın bölümü baştan açar ve ana sayfayı kapatır.</summary>
        public void PlayFromHome()
        {
            int resume = _levelIds.Count > 0 ? _progress.ResumeIndex(_levelIds) : _levelIndex;
            if (resume != _levelIndex && resume >= 0 && resume < _levelAssets.Count) LoadLevelAt(resume);
            else Restart();
            _hud.SetVisible(true);
            _home.Hide(fade: true);
        }

        public bool HasNextLevel => !_isTestLevel && _levelIndex + 1 < _levelAssets.Count;

        public void LoadLevelAt(int index)
        {
            _levelIndex = index;
            if (!_isTestLevel) _progress.Started(_levelIds, index);
            LoadJson(_levelAssets[index].text);
        }

        /// <summary>Bölümü JSON metninden yükler. Testler ve editörün "Oyna" düğmesi kullanır.</summary>
        public void LoadJson(string json)
        {
            try
            {
                var data = LevelLibrary.Parse(json);
                _levelName = string.IsNullOrEmpty(data.name) ? data.id : data.name;
                _levelHint = data.hint ?? "";
                if (_home != null && _home.IsVisible) { _home.Hide(); _hud.SetVisible(true); }
                SplitTitle(_levelName, out string district, out _);
                _districtTheme = LokumTheme.ForDistrict(district);
                LoadLevel(LevelConverter.ToLevel(data));
            }
            catch (LevelFormatException e)
            {
                _loadError = e.Message;
                Board = null;
                _boardView.Clear();
                _hud.ShowError(e.Message);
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
            if (_resultRoutine != null) StopCoroutine(_resultRoutine);
            _resultRoutine = null;
            _resultShown = false;
            _exiting = 0;
            _audio.ResetCombo();

            Board = new Board(_level);
            _background.sprite = LokumArt.Background(Theme);
            _hud.ApplyTheme(Theme);
            _boardView.Build(Board, Theme, animateIn: true);
            SplitTitle(_levelName, out string district, out string number);
            _hud.SetTitle(district, number, _isTestLevel);
            _hud.SetRibbon(district);
            _hud.SetMoves(Board.MovesUsed, Board.Level.MoveLimit);
            _hud.SetHint(_levelHint);
            _hud.HideResult();
            FitCamera();
        }

        /// <summary>"Eminönü 3" → ("Eminönü", "Bölüm 3"); sonda sayı yoksa ad olduğu gibi kalır.</summary>
        public static void SplitTitle(string name, out string district, out string level)
        {
            name = (name ?? "").Trim();
            int space = name.LastIndexOf(' ');
            if (space > 0 && int.TryParse(name.Substring(space + 1), out int number))
            {
                district = name.Substring(0, space);
                level = $"Bölüm {number}";
            }
            else
            {
                district = "";
                level = name;
            }
        }

        /// <summary>Hamleyi uygular ve görseli günceller. Sürükleme de testler de bunu kullanır.</summary>
        public MoveOutcome ApplyMove(Move move)
        {
            var view = _boardView.ViewOf(move.BlockId);
            if (view == null || Board == null || !Board.Contains(move.BlockId)) return MoveOutcome.Invalid;

            var from = Board.PositionOf(move.BlockId);
            bool againstObstacle = move.Steps >= 0 && move.Steps == Board.MaxSlide(move.BlockId, move.Direction);
            var outcome = Board.Move(move);

            if (outcome == MoveOutcome.Exited)
            {
                // Kenara kadar hızlanarak kay, kapının içine basılarak kaybol.
                var at = from.Offset(move.Direction, move.Steps);
                var edge = _boardView.CellToLocal(at);
                var block = view.Block;
                bool vertical = move.Direction == Direction.Up || move.Direction == Direction.Down;
                int min = vertical ? at.X : at.Y;
                int max = min + (vertical ? block.Shape.Width : block.Shape.Height) - 1;
                var side = move.Direction.ToSide();
                var color = Theme.ColorOf(block.Color);

                _boardView.Forget(move.BlockId);
                _exiting++;
                int length = vertical ? block.Shape.Height : block.Shape.Width;
                view.ExitThrough(edge, move.Direction, SlideDurationFor(move.Steps) * 0.8f, ExitIntoGateDuration + 0.04f * length,
                    onEnterGate: () =>
                    {
                        var gatePosition = _boardView.PulseGate(side, min, max);
                        SugarBurst.Spawn(_boardView.transform, gatePosition, BoardView.ToLocalVector(move.Direction), color, 22);
                        _audio.Exit();
                        // Son anahtar çıktıysa kilitler açılır.
                        if (block.IsKey && Board != null && Board.LocksOpen && _boardView.HasLocks)
                        {
                            _boardView.UnlockAll(at => SugarBurst.Spawn(_boardView.transform, at, Vector3.up, new Color(1f, 0.85f, 0.4f), 18, speed: 2.5f, spread: 120f));
                            _audio.Unlock();
                        }
                    },
                    onDone: () => _exiting--);
            }
            else if (outcome == MoveOutcome.Moved)
            {
                view.SlideTo(_boardView.CellToLocal(Board.PositionOf(move.BlockId)), SlideDurationFor(move.Steps),
                    againstObstacle ? move.Direction : (Direction?)null,
                    () => _audio.Land(againstObstacle));
            }
            else
            {
                // Geçersiz hamlede blok bulunduğu yere geri döner.
                view.SlideTo(_boardView.CellToLocal(Board.PositionOf(move.BlockId)), 0.12f);
            }

            _hud.SetMoves(Board.MovesUsed, Board.Level.MoveLimit);
            if (outcome != MoveOutcome.Invalid) _hud.SetHint(_levelHint, dimmed: true);
            return outcome;
        }

        static float SlideDurationFor(int steps) => Mathf.Min(0.08f + 0.03f * Mathf.Abs(steps), 0.2f);

        /// <summary>Bölüm bittiğinde, animasyonlar sakinleşince sonuç kartını gösterir.</summary>
        void CheckResult()
        {
            if (Board == null || Board.Status == GameStatus.Playing || _resultShown || IsAnimating) return;
            _resultShown = true;
            if (Board.Status == GameStatus.Won && !_isTestLevel && _levelIndex >= 0) _progress.Won(_levelIds, _levelIndex);
            _resultRoutine = StartCoroutine(ShowResultAfterDelay(Board.Status == GameStatus.Won));
        }

        IEnumerator ShowResultAfterDelay(bool won)
        {
            yield return new WaitForSeconds(won ? 0.1f : ResultDelay);
            if (won)
            {
                _audio.Win();
                Confetti();
                yield return new WaitForSeconds(ResultDelay);
            }
            _hud.ShowResult(won, Board.MovesUsed, HasNextLevel);
            _resultRoutine = null;
        }

        void Confetti()
        {
            float top = _camera.orthographicSize + _camera.transform.position.y;
            float halfWidth = _camera.orthographicSize * _camera.aspect;
            var colors = new[] { BlockColor.Pink, BlockColor.Green, BlockColor.Yellow, BlockColor.Orange, BlockColor.Purple };
            for (int i = 0; i < colors.Length; i++)
            {
                float x = Mathf.Lerp(-halfWidth * 0.8f, halfWidth * 0.8f, i / (colors.Length - 1f));
                SugarBurst.Spawn(transform, new Vector3(x, top + 0.3f, 0f), Vector3.down, Theme.ColorOf(colors[i]), 16,
                    speed: 5f, spread: 35f, gravity: 4f, lifetime: 1.7f, sortingOrder: 50);
            }
        }

        // --- Giriş (eski Input Manager; dokunmatik ekranda fare olayları dokunuşları da kapsar) ---

        void Update()
        {
            if (_logInput && Input.GetMouseButtonDown(0)) LogPointerDown();

            CheckResult();
            if (!AcceptsInput) return;

            if (Input.GetMouseButtonDown(0) && !Hud.IsPointerOverUi()) BeginDrag(PointerWorld());
            else if (_dragged != null && Input.GetMouseButton(0)) UpdateDrag(PointerWorld());
            else if (_dragged != null && Input.GetMouseButtonUp(0)) EndDrag(PointerWorld());
        }

        /// <summary>
        /// Tıklama anındaki giriş durumunu kaydeder: arayüz tıklamayı yuttu mu, oyun durumu, tıklanan hücre ve blok,
        /// blok animasyonda mı. "Bloklar sürüklenmiyor" gibi aralıklı sorunları teşhis etmek için.
        /// </summary>
        void LogPointerDown()
        {
            string over = "yok";
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events != null)
            {
                var hits = new List<UnityEngine.EventSystems.RaycastResult>();
                events.RaycastAll(new UnityEngine.EventSystems.PointerEventData(events) { position = Input.mousePosition }, hits);
                if (hits.Count > 0) over = string.Join(", ", hits.Select(h => h.gameObject.name));
            }
            var world = Board != null ? PointerWorld() : Vector3.zero;
            var cell = Board != null ? _boardView.WorldToCell(world) : default;
            var block = Board?.BlockAt(cell);
            var view = block != null ? _boardView.ViewOf(block.Id) : null;
            Debug.Log($"[LokumJam] Tıklama: bölüm={_levelName} durum={Board?.Status} arayüzÜstünde={Hud.IsPointerOverUi()} " +
                      $"arayüz=[{over}] hücre={cell} blok={block?.Id} görsel={view != null} animasyonda={view?.IsAnimating} " +
                      $"sürüklenen={_dragged?.BlockId} çıkan={_exiting} sonuçKartı={_hud.IsResultVisible} fps={1f / Mathf.Max(Time.unscaledDeltaTime, 1e-4f):0}");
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
            _audio.Pick();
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

            view.SlideTo(_dragOriginLocal, 0.12f);
            _dragged = null;
        }

        void CancelDrag()
        {
            if (_dragged != null) _dragged.SetDragging(false);
            _dragged = null;
        }

        /// <summary>
        /// Tahtayı, arayüzün üst ve alt şeritleri arasında kalan alana sığdırır ve arka planı ekranı kaplayacak
        /// şekilde büyütür. Ekran görüntüsü aracı da kullanır.
        /// </summary>
        public void FitCamera()
        {
            if (_camera == null || Board == null) return;
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Theme.BackgroundBottom;

            _hud.ApplyLayout(_camera);
            _hud.ReservedPixels(_camera, out float topPx, out float bottomPx);
            float h = _camera.pixelHeight;
            float free = Mathf.Max(0.3f, 1f - (topPx + bottomPx) / h);
            var extents = _boardView.Extents + new Vector2(0.25f, 0.2f); // kapılar tepsinin dışına taşar

            float size = Mathf.Max(extents.y / free, extents.x / (_camera.aspect * 0.96f));
            _camera.orthographicSize = size;
            // Tahtanın merkezi boş alanın ortasına gelsin.
            float freeCenter = (bottomPx + (h - topPx)) / 2f / h;
            _camera.transform.position = new Vector3(0f, (0.5f - freeCenter) * 2f * size, -10f);

            float viewHeight = size * 2f, viewWidth = viewHeight * _camera.aspect;
            float scale = Mathf.Max(viewWidth / 1f, viewHeight / 2f) * 1.02f; // arka plan sprite'ı 1x2 birim
            _background.transform.position = new Vector3(0f, _camera.transform.position.y, 0f);
            _background.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
