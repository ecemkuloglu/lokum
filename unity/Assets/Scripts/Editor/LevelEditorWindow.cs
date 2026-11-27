using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LokumJam.Core;
using LokumJam.Core.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LokumJam.Game.Editor
{
    /// <summary>Editördeki bölümü tutar; Unity'nin Geri Al (Ctrl/Cmd+Z) sistemi bu nesne üzerinden çalışır.</summary>
    public sealed class LevelDocument : ScriptableObject
    {
        public LevelData data = new LevelData();
    }

    /// <summary>
    /// Bölüm editörü. Menü: Lokum Jam → Bölüm Editörü.
    /// Tahtaya tıklayarak blok, duvar ve kapı yerleştirilir; bölüm JSON olarak kaydedilir ve tek tuşla oynanır.
    /// Kurallar <see cref="LevelEditing"/>'de; bu pencere yalnızca çizer ve tıklamaları iletir.
    /// </summary>
    public sealed class LevelEditorWindow : EditorWindow
    {
        enum Tool { Block, Wall, Gate, Recolor, KeyLock, Simit, Erase }

        static readonly string[] ToolNames = { "Blok", "Duvar", "Kapı", "Boya", "Anahtar/Kilit", "Simit", "Sil" };
        static readonly string[] ToolHints =
        {
            "Boş hücrelerin üzerinden sürükle: bırakınca seçili renkte blok olur.",
            "Hücreye tıkla: duvar koy / kaldır.",
            "Tahtanın dışındaki kenar şeridinde sürükle: seçili renkte kapı olur.",
            "Bloğa tıkla: seçili renge boyar.",
            "Bloğa, duvara ya da kapıya tıkla: siler.",
        };

        const float CellSize = 44f;
        const float GateBand = 22f;

        [SerializeField] LevelDocument _doc;
        [SerializeField] string _path = "";
        [SerializeField] string _savedJson = "";
        [SerializeField] Tool _tool = Tool.Block;
        [SerializeField] BlockColor _color = BlockColor.Pink;
        [SerializeField] Vector2 _scroll;

        // Sürükleme durumu
        readonly List<Cell> _paint = new List<Cell>();
        Side? _gateSide;
        int _gateFrom, _gateTo;

        LevelData Data => _doc.data;
        bool IsDirty => LevelLibrary.ToJson(Data) != _savedJson;

        [MenuItem("Lokum Jam/Bölüm Editörü")]
        public static void Open() => GetWindow<LevelEditorWindow>("Bölüm Editörü");

        void OnEnable()
        {
            if (_doc == null)
            {
                _doc = CreateInstance<LevelDocument>();
                _doc.hideFlags = HideFlags.HideAndDontSave;
                _doc.data = NewLevel();
                _savedJson = LevelLibrary.ToJson(_doc.data);
            }
            Undo.undoRedoPerformed += Repaint;
            wantsMouseMove = true;
        }

        void OnDisable() => Undo.undoRedoPerformed -= Repaint;

        void OnGUI()
        {
            titleContent = new GUIContent(IsDirty ? "Bölüm Editörü *" : "Bölüm Editörü");
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            DrawFileBar();
            EditorGUILayout.Space(4);
            DrawProperties();
            EditorGUILayout.Space(4);
            DrawTools();
            EditorGUILayout.Space(8);
            DrawBoard();
            EditorGUILayout.Space(8);
            DrawReport();

            EditorGUILayout.EndScrollView();
        }

        // --- Üst kısım ---

        void DrawFileBar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Yeni", EditorStyles.toolbarButton, GUILayout.Width(50))) NewDocument();
                if (GUILayout.Button("Aç…", EditorStyles.toolbarButton, GUILayout.Width(50))) OpenDocument();
                if (GUILayout.Button("Kaydet", EditorStyles.toolbarButton, GUILayout.Width(60))) Save();
                GUILayout.Space(10);
                if (GUILayout.Button("▶ Oyna", EditorStyles.toolbarButton, GUILayout.Width(70))) PlayTest();
                GUILayout.FlexibleSpace();
                GUILayout.Label(string.IsNullOrEmpty(_path) ? "(kaydedilmedi)" : _path, EditorStyles.miniLabel);
            }
        }

        void DrawProperties()
        {
            EditorGUI.BeginChangeCheck();
            string id = EditorGUILayout.TextField("Kimlik (dosya adı)", Data.id);
            string levelName = EditorGUILayout.TextField("Ad", Data.name);
            string hint = EditorGUILayout.TextField(new GUIContent("İpucu", "Oyuncuya gösterilir; öğretici bölümler için. Boş bırakılabilir."), Data.hint ?? "");
            int width = EditorGUILayout.IntSlider("Genişlik", Data.width, LevelEditing.MinSize, LevelEditing.MaxSize);
            int height = EditorGUILayout.IntSlider("Yükseklik", Data.height, LevelEditing.MinSize, LevelEditing.MaxSize);
            int limit = Mathf.Max(0, EditorGUILayout.IntField(new GUIContent("Hamle sınırı", "0 = sınırsız"), Data.moveLimit));
            if (!EditorGUI.EndChangeCheck()) return;

            Change("Bölüm özellikleri", d =>
            {
                d.id = id.Trim();
                d.name = levelName;
                d.hint = hint.Trim();
                d.moveLimit = limit;
                if (width != d.width || height != d.height) LevelEditing.Resize(d, width, height);
                return true;
            });
        }

        void DrawTools()
        {
            _tool = (Tool)GUILayout.Toolbar((int)_tool, ToolNames);

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Renk", GUILayout.Width(40));
                foreach (BlockColor color in Enum.GetValues(typeof(BlockColor)))
                {
                    var rect = GUILayoutUtility.GetRect(26, 26, GUILayout.Width(26));
                    if (color == _color) EditorGUI.DrawRect(rect, Color.white);
                    EditorGUI.DrawRect(Inset(rect, color == _color ? 3 : 1), LokumTheme.Eminonu.ColorOf(color));
                    if (GUI.Button(rect, new GUIContent("", LevelConverter.ColorName(color)), GUIStyle.none)) _color = color;
                }
                GUILayout.FlexibleSpace();
            }

            EditorGUILayout.HelpBox(ToolHints[(int)_tool] + "  Sağ tık her araçta siler. Geri al: Cmd/Ctrl+Z.", MessageType.None);
        }

        // --- Tahta ---

        struct Hit
        {
            public bool IsCell;
            public bool IsGate;
            public Cell Cell;
            public Side Side;
            public int Index;
        }

        void DrawBoard()
        {
            float boardW = Data.width * CellSize, boardH = Data.height * CellSize;
            var area = GUILayoutUtility.GetRect(boardW + 2 * GateBand, boardH + 2 * GateBand, GUILayout.ExpandWidth(false));
            var origin = new Vector2(area.x + GateBand, area.y + GateBand);

            if (Event.current.type == EventType.Repaint) Paint(area, origin);
            HandleMouse(origin);
        }

        void Paint(Rect area, Vector2 origin)
        {
            EditorGUI.DrawRect(area, LokumTheme.Eminonu.BackgroundBottom);

            for (int x = 0; x < Data.width; x++)
                for (int y = 0; y < Data.height; y++)
                {
                    var cell = new Cell(x, y);
                    var color = LevelEditing.IsWall(Data, cell) ? LokumTheme.Eminonu.WallBase
                        : (x + y) % 2 == 0 ? LokumTheme.Eminonu.TileLight : LokumTheme.Eminonu.TileDark;
                    EditorGUI.DrawRect(CellRect(origin, cell), color);
                }

            foreach (var block in Data.blocks) PaintBlock(origin, block);

            foreach (var gate in Data.gates)
            {
                if (!TryParseColor(gate.color, out var color)) color = BlockColor.Cream;
                var side = LevelConverter.ParseSide(gate.side);
                var rect = GateRect(origin, side, gate.start, gate.start + gate.length - 1);
                EditorGUI.DrawRect(rect, LokumTheme.Eminonu.ColorOf(color));
                if (gate.locked)
                {
                    // Kilitli kapı: koyu çizgili, ortasında küçük kilit kutusu.
                    EditorGUI.DrawRect(Inset(rect, 3), new Color(0f, 0f, 0f, 0.45f));
                    var center = rect.center;
                    EditorGUI.DrawRect(new Rect(center.x - 7, center.y - 6, 14, 12), new Color(0.95f, 0.78f, 0.3f));
                }
            }

            // Sürükleme önizlemeleri
            var preview = LokumTheme.Eminonu.ColorOf(_color);
            preview.a = 0.6f;
            foreach (var cell in _paint) EditorGUI.DrawRect(Inset(CellRect(origin, cell), 4), preview);
            if (_gateSide.HasValue) EditorGUI.DrawRect(GateRect(origin, _gateSide.Value, _gateFrom, _gateTo), preview);

            // Fare altındaki kenar şeridi (kapı yerleri) belirgin olsun
            var hover = HitTest(origin, Event.current.mousePosition);
            if (hover.IsGate && !_gateSide.HasValue)
                EditorGUI.DrawRect(GateRect(origin, hover.Side, hover.Index, hover.Index), new Color(1, 1, 1, 0.25f));
        }

        void PaintBlock(Vector2 origin, BlockData block)
        {
            if (!TryParseColor(block.color, out var blockColor)) blockColor = BlockColor.Cream;
            var color = LokumTheme.Eminonu.ColorOf(blockColor);
            var cells = new HashSet<Cell>(LevelEditing.CellsOf(block));
            const float inset = 4f;

            foreach (var cell in cells)
            {
                var rect = Inset(CellRect(origin, cell), inset);
                // Aynı bloğun komşu hücrelerine doğru boşluğu kapat: blok tek parça görünsün.
                if (cells.Contains(new Cell(cell.X + 1, cell.Y))) rect.xMax += 2 * inset;
                if (cells.Contains(new Cell(cell.X, cell.Y + 1))) rect.yMax += 2 * inset;
                EditorGUI.DrawRect(rect, color);
            }

            var first = cells.OrderBy(c => c.Y).ThenBy(c => c.X).First();
            GUI.Label(Inset(CellRect(origin, first), 6), block.id.ToString(), EditorStyles.boldLabel);
            if (block.key)
            {
                // Anahtar lokum: hücrenin ortasında altın bir rozet.
                var r = CellRect(origin, first);
                EditorGUI.DrawRect(new Rect(r.center.x - 8, r.center.y - 8, 16, 16), new Color(0.95f, 0.78f, 0.3f));
                GUI.Label(new Rect(r.center.x - 6, r.center.y - 9, 16, 18), "A", EditorStyles.boldLabel);
            }
        }

        void HandleMouse(Vector2 origin)
        {
            var e = Event.current;
            if (e.type == EventType.MouseMove) { Repaint(); return; }
            if (e.type != EventType.MouseDown && e.type != EventType.MouseDrag && e.type != EventType.MouseUp) return;

            var hit = HitTest(origin, e.mousePosition);

            // Sağ tık: her araçta sil
            if (e.button == 1)
            {
                if (e.type == EventType.MouseDown && (hit.IsCell || hit.IsGate)) { Erase(hit); e.Use(); }
                return;
            }
            if (e.button != 0) return;

            switch (e.type)
            {
                case EventType.MouseDown:
                    if (!hit.IsCell && !hit.IsGate) return;
                    OnPress(hit);
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    OnDrag(hit);
                    e.Use();
                    break;
                case EventType.MouseUp:
                    OnRelease();
                    e.Use();
                    break;
            }
            Repaint();
        }

        void OnPress(Hit hit)
        {
            switch (_tool)
            {
                case Tool.Block:
                    if (hit.IsCell && IsFree(hit.Cell)) _paint.Add(hit.Cell);
                    break;
                case Tool.Wall:
                    if (hit.IsCell) Change("Duvar", d => LevelEditing.ToggleWall(d, hit.Cell));
                    break;
                case Tool.Gate:
                    if (hit.IsGate)
                    {
                        _gateSide = hit.Side;
                        _gateFrom = _gateTo = hit.Index;
                    }
                    break;
                case Tool.Recolor:
                    if (hit.IsCell) Change("Boya", d => LevelEditing.RecolorAt(d, hit.Cell, _color));
                    break;
                case Tool.Simit:
                    // Tıklanan hücre simitin sol üst köşesi olur (3x3 halka).
                    if (hit.IsCell) Change("Simit", d => LevelEditing.AddSimit(d, hit.Cell, _color) > 0);
                    break;
                case Tool.KeyLock:
                    // Bloğa tıklamak onu anahtar lokum yapar; kapıya tıklamak kilitler. İkinci tıklama geri alır.
                    if (hit.IsCell) Change("Anahtar", d => LevelEditing.ToggleKeyAt(d, hit.Cell));
                    else if (hit.IsGate) Change("Kilit", d => LevelEditing.ToggleLockAt(d, hit.Side, hit.Index));
                    break;
                case Tool.Erase:
                    Erase(hit);
                    break;
            }
        }

        void OnDrag(Hit hit)
        {
            if (_tool == Tool.Block && _paint.Count > 0 && hit.IsCell && IsFree(hit.Cell) && !_paint.Contains(hit.Cell))
                _paint.Add(hit.Cell);

            if (_tool == Tool.Gate && _gateSide.HasValue && hit.IsGate && hit.Side == _gateSide.Value)
                _gateTo = hit.Index;
        }

        void OnRelease()
        {
            if (_paint.Count > 0)
            {
                var cells = _paint.ToList();
                _paint.Clear();
                Change("Blok ekle", d => LevelEditing.AddBlock(d, cells, _color) > 0);
            }

            if (_gateSide.HasValue)
            {
                var side = _gateSide.Value;
                int from = _gateFrom, to = _gateTo;
                _gateSide = null;
                Change("Kapı ekle", d => LevelEditing.SetGate(d, side, from, to, _color));
            }
        }

        void Erase(Hit hit)
        {
            if (hit.IsCell) Change("Sil", d => LevelEditing.RemoveAt(d, hit.Cell));
            else if (hit.IsGate) Change("Kapıyı sil", d => LevelEditing.RemoveGateAt(d, hit.Side, hit.Index));
        }

        bool IsFree(Cell cell) => !LevelEditing.IsWall(Data, cell) && LevelEditing.BlockAt(Data, cell) == null;

        Hit HitTest(Vector2 origin, Vector2 mouse)
        {
            var local = mouse - origin;
            int cx = Mathf.FloorToInt(local.x / CellSize);
            int cy = Mathf.FloorToInt(local.y / CellSize);
            bool inX = cx >= 0 && cx < Data.width;
            bool inY = cy >= 0 && cy < Data.height;
            float boardW = Data.width * CellSize, boardH = Data.height * CellSize;

            if (inX && inY) return new Hit { IsCell = true, Cell = new Cell(cx, cy) };
            if (inX && local.y >= -GateBand && local.y < 0) return new Hit { IsGate = true, Side = Side.Top, Index = cx };
            if (inX && local.y >= boardH && local.y < boardH + GateBand) return new Hit { IsGate = true, Side = Side.Bottom, Index = cx };
            if (inY && local.x >= -GateBand && local.x < 0) return new Hit { IsGate = true, Side = Side.Left, Index = cy };
            if (inY && local.x >= boardW && local.x < boardW + GateBand) return new Hit { IsGate = true, Side = Side.Right, Index = cy };
            return default;
        }

        static Rect CellRect(Vector2 origin, Cell cell) =>
            new Rect(origin.x + cell.X * CellSize, origin.y + cell.Y * CellSize, CellSize, CellSize);

        Rect GateRect(Vector2 origin, Side side, int from, int to)
        {
            int a = Mathf.Min(from, to), b = Mathf.Max(from, to);
            float start = a * CellSize + 3, length = (b - a + 1) * CellSize - 6;
            float boardW = Data.width * CellSize, boardH = Data.height * CellSize;
            const float t = GateBand - 8, gap = 4;
            switch (side)
            {
                case Side.Top: return new Rect(origin.x + start, origin.y - gap - t, length, t);
                case Side.Bottom: return new Rect(origin.x + start, origin.y + boardH + gap, length, t);
                case Side.Left: return new Rect(origin.x - gap - t, origin.y + start, t, length);
                default: return new Rect(origin.x + boardW + gap, origin.y + start, t, length);
            }
        }

        static Rect Inset(Rect r, float by) => new Rect(r.x + by, r.y + by, r.width - 2 * by, r.height - 2 * by);

        static bool TryParseColor(string name, out BlockColor color)
        {
            try
            {
                color = LevelConverter.ParseColor(name);
                return true;
            }
            catch (LevelFormatException)
            {
                color = default;
                return false;
            }
        }

        // --- Denetim ---

        // Son çözümün sonucu ve hangi bölüm hâli için hesaplandığı. Bölüm değişince geçersiz olur.
        SolveResult _solve;
        LevelAnalysis _analysis;
        string _solvedJson;
        double _solveSeconds;
        bool _showSolution;

        void DrawReport()
        {
            var report = LevelEditing.Check(Data);
            foreach (var error in report.Errors) EditorGUILayout.HelpBox(error, MessageType.Error);
            foreach (var warning in report.Warnings) EditorGUILayout.HelpBox(warning, MessageType.Warning);
            if (!report.IsValid) return;

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Çöz", GUILayout.Width(80))) Solve();
                GUILayout.Label("En kısa çözümü bulur ve bölümün çözülebilir olduğunu doğrular.", EditorStyles.miniLabel);
            }

            if (_solve == null) return;
            if (_solvedJson != LevelLibrary.ToJson(Data))
            {
                EditorGUILayout.HelpBox("Bölüm son çözümden sonra değişti. Yeniden çöz.", MessageType.None);
                return;
            }

            string stats = $"{_solve.StatesExplored:N0} durum, {_solveSeconds:0.00} sn";
            switch (_solve.Status)
            {
                case SolveStatus.Unsolvable:
                    EditorGUILayout.HelpBox($"Bu bölüm çözülemez. ({stats})", MessageType.Error);
                    return;
                case SolveStatus.LimitReached:
                    EditorGUILayout.HelpBox($"Arama sınırına ulaşıldı; çözülebilir olup olmadığı bilinmiyor. Bölüm fazla açık olabilir. ({stats})", MessageType.Warning);
                    return;
            }

            int min = _solve.MinMoves;
            int suggested = Solver.SuggestMoveLimit(min);
            EditorGUILayout.HelpBox(_solve.IsOptimal
                ? $"Çözülebilir: en az {min} hamle. ({stats})"
                : $"Çözülebilir: {min} hamlelik bir çözüm bulundu, ama en kısası olduğu kanıtlanamadı (bölüm çok açık). ({stats})",
                _solve.IsOptimal ? MessageType.Info : MessageType.Warning);

            if (_analysis != null && _analysis.Interference >= 0)
                EditorGUILayout.HelpBox(
                    $"Başta tek hamlede çıkabilen blok: {_analysis.ImmediateExits}. " +
                    $"Etkileşim: {_analysis.Interference} hamle (bloklar tek başına {_analysis.SoloMoves} hamlede çıkardı; " +
                    "fark, blokların birbirini engellemesinden geliyor).", MessageType.None);
            if (_analysis != null && _analysis.UselessWalls.Count > 0)
                EditorGUILayout.HelpBox("Bu duvarlar en kısa çözümü değiştirmiyor: " + string.Join(" ", _analysis.UselessWalls) +
                                        ". Bilerek süs olarak konmadıysa kaldır ya da yerini değiştir.", MessageType.Warning);

            if (Data.moveLimit > 0 && Data.moveLimit < min)
                EditorGUILayout.HelpBox($"Hamle sınırı ({Data.moveLimit}) en kısa çözümden ({min}) küçük; bölüm kaybedilmeden bitirilemez.", MessageType.Error);

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label($"Önerilen hamle sınırı: {suggested}", GUILayout.Width(180));
                if (GUILayout.Button("Uygula", GUILayout.Width(70)))
                    Change("Hamle sınırı", d => { d.moveLimit = suggested; return true; });
                if (GUILayout.Button("Sınırsız", GUILayout.Width(70)))
                    Change("Hamle sınırı", d => { d.moveLimit = 0; return true; });
            }

            _showSolution = EditorGUILayout.Foldout(_showSolution, "Çözüm adımları", true);
            if (_showSolution)
            {
                EditorGUI.indentLevel++;
                for (int i = 0; i < _solve.Solution.Count; i++)
                    EditorGUILayout.LabelField($"{i + 1}.", Describe(_solve.Solution[i]));
                EditorGUI.indentLevel--;
            }
        }

        void Solve()
        {
            Level level;
            try
            {
                level = LevelConverter.ToLevel(Data);
            }
            catch (LevelFormatException)
            {
                return; // hatalar zaten raporda gösteriliyor
            }

            var timer = System.Diagnostics.Stopwatch.StartNew();
            EditorUtility.DisplayProgressBar("Çözücü", "En kısa çözüm aranıyor…", 0.5f);
            try
            {
                _analysis = LevelAnalyzer.Analyze(level);
                _solve = _analysis.Solve;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            _solveSeconds = timer.Elapsed.TotalSeconds;
            _solvedJson = LevelLibrary.ToJson(Data);
        }

        string Describe(Move move)
        {
            var block = Data.blocks.FirstOrDefault(b => b.id == move.BlockId);
            string color = block != null ? block.color : "?";
            string direction;
            switch (move.Direction)
            {
                case Direction.Up: direction = "yukarı"; break;
                case Direction.Down: direction = "aşağı"; break;
                case Direction.Left: direction = "sola"; break;
                default: direction = "sağa"; break;
            }
            return move.Steps == 0
                ? $"Blok {move.BlockId} ({color}) {direction} kapıya it"
                : $"Blok {move.BlockId} ({color}) {direction} {move.Steps} kare";
        }

        // --- Dosya işlemleri ---

        void Change(string undoName, Func<LevelData, bool> action)
        {
            Undo.RecordObject(_doc, undoName);
            if (action(_doc.data)) EditorUtility.SetDirty(_doc);
            Repaint();
        }

        static string FolderFullPath() => Path.GetFullPath(LevelLibrary.AssetsFolder);

        static LevelData NewLevel()
        {
            int next = 1;
            if (Directory.Exists(FolderFullPath()))
            {
                var numbers = Directory.GetFiles(FolderFullPath(), "*.json")
                    .Select(f => int.TryParse(Path.GetFileNameWithoutExtension(f), out int n) ? n : 0);
                next = numbers.DefaultIfEmpty(0).Max() + 1;
            }
            return new LevelData { id = next.ToString("D3"), name = "" };
        }

        bool ConfirmDiscard()
        {
            return !IsDirty || EditorUtility.DisplayDialog("Kaydedilmemiş değişiklikler",
                "Bölümdeki değişiklikler kaydedilmedi. Yine de devam edilsin mi?", "Devam et", "Vazgeç");
        }

        void Load(LevelData data, string path)
        {
            Undo.ClearUndo(_doc);
            _doc.data = data;
            _path = path;
            _savedJson = string.IsNullOrEmpty(path) ? "" : LevelLibrary.ToJson(data);
            _paint.Clear();
            _gateSide = null;
            _solve = null;
            _analysis = null;
            GUI.FocusControl(null);
            Repaint();
        }

        void NewDocument()
        {
            if (!ConfirmDiscard()) return;
            Load(NewLevel(), "");
        }

        void OpenDocument()
        {
            if (!ConfirmDiscard()) return;
            string full = EditorUtility.OpenFilePanel("Bölüm aç", FolderFullPath(), "json");
            if (string.IsNullOrEmpty(full)) return;
            OpenFile(full);
        }

        public void OpenFile(string fullPath)
        {
            try
            {
                Load(LevelLibrary.Parse(File.ReadAllText(fullPath)), ToProjectPath(fullPath));
            }
            catch (Exception e) when (e is LevelFormatException || e is IOException)
            {
                EditorUtility.DisplayDialog("Bölüm açılamadı", e.Message, "Tamam");
            }
        }

        void Save()
        {
            if (string.IsNullOrWhiteSpace(Data.id))
            {
                EditorUtility.DisplayDialog("Kaydedilemedi", "Önce bölüme bir kimlik (ör. 002) ver; dosya adı bu olacak.", "Tamam");
                return;
            }

            string path = $"{LevelLibrary.AssetsFolder}/{Data.id}.json";
            if (path != _path && File.Exists(path) &&
                !EditorUtility.DisplayDialog("Dosya var", $"{path} zaten var. Üzerine yazılsın mı?", "Üzerine yaz", "Vazgeç"))
                return;

            Directory.CreateDirectory(LevelLibrary.AssetsFolder);
            string json = LevelLibrary.ToJson(Data);
            File.WriteAllText(path, json);
            AssetDatabase.ImportAsset(path);

            if (!string.IsNullOrEmpty(_path) && _path != path)
                Debug.Log($"[LokumJam] Bölüm {path} olarak kaydedildi. Eski dosya ({_path}) silinmedi.");

            _path = path;
            _savedJson = json;
        }

        void PlayTest()
        {
            var report = LevelEditing.Check(Data);
            if (!report.IsValid)
            {
                EditorUtility.DisplayDialog("Bölüm oynanamaz", string.Join("\n", report.Errors), "Tamam");
                return;
            }
            if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();

            if (EditorSceneManager.GetActiveScene().path != SceneBuilder.ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                if (!File.Exists(SceneBuilder.ScenePath)) SceneBuilder.Build();
                else EditorSceneManager.OpenScene(SceneBuilder.ScenePath);
            }

            SessionState.SetString(GameController.TestLevelKey, LevelLibrary.ToJson(Data));
            EditorApplication.EnterPlaymode();
        }

        static string ToProjectPath(string fullPath)
        {
            string root = Path.GetFullPath(".").Replace('\\', '/').TrimEnd('/') + "/";
            string normalized = Path.GetFullPath(fullPath).Replace('\\', '/');
            return normalized.StartsWith(root) ? normalized.Substring(root.Length) : normalized;
        }
    }
}
