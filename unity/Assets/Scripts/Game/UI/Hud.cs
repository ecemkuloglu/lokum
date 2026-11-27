using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LokumJam.Game
{
    /// <summary>
    /// Oyun arayüzü (uGUI, koddan kurulur): üstte semt ve bölüm, sağ üstte hamle sayacı, altta yeniden başla,
    /// bölüm bitince sonuç kartı. Kanvas "Screen Space - Camera" modunda; böylece ekran görüntüsü aracı
    /// arayüzü de yakalar. Ölçek 1080x1920 referansına göre, güvenli alan (çentik) hesaba katılarak ayarlanır.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {

        /// <summary>Üst ve alt şeritlerin tahtaya bırakmadığı yükseklik (referans piksel).</summary>
        public const float TopBand = 330f;
        public const float BottomBand = 300f;

        public event Action RestartClicked;
        public event Action NextClicked;
        public event Action RetryClicked;
        public event Action AnyButtonClicked;
        public event Action HomeClicked;

        Button _home;

        /// <summary>Sol üstteki ev düğmesi (ana sayfaya döner).</summary>
        public Button HomeButton => _home;

        /// <summary>Sonuç kartının ikincil düğmesi ("Ana sayfa").</summary>
        public Button SecondaryButton => _secondary;
        public string SecondaryLabel => _secondaryLabel.text;

        /// <summary>Oyun arayüzünü gösterir/gizler (ana sayfa açıkken gizli).</summary>
        public void SetVisible(bool visible) => _canvas.enabled = visible;

        Canvas _canvas;
        RectTransform _safeArea;
        Rect _appliedSafeArea;
        Text _district, _level, _movesLabel, _moves, _error, _hint;
        GameObject _testBadge;
        RectTransform _overlay, _card;
        Image _dim;
        Text _resultTitle, _resultSubtitle;
        Button _primary, _secondary;
        Text _primaryLabel, _secondaryLabel;
        Action _primaryAction, _secondaryAction;
        LokumTheme _theme;
        Font _font;

        public static Hud Create(Transform parent, Camera camera, LokumTheme theme)
        {
            var go = new GameObject("HUD", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var hud = go.AddComponent<Hud>();
            hud.Build(camera, theme);
            return hud;
        }

        /// <summary>İşaretçi bir arayüz öğesinin üzerinde mi? (Düğmeye basmak tahtada sürükleme başlatmasın.)</summary>
        public static bool IsPointerOverUi()
        {
            var events = EventSystem.current;
            if (events == null) return false;
            if (events.IsPointerOverGameObject()) return true;
            for (int i = 0; i < Input.touchCount; i++)
                if (events.IsPointerOverGameObject(Input.GetTouch(i).fingerId)) return true;
            return false;
        }

        /// <summary>Üst/alt şeritlerin ekran pikseli cinsinden yüksekliği (güvenli alan dahil). Kamera yerleşimi için.</summary>
        public void ReservedPixels(Camera camera, out float top, out float bottom)
        {
            float scale = UiScale.For(camera);
            var safe = UiScale.SafeArea(camera);
            top = (camera.pixelHeight - safe.yMax) + TopBand * scale;
            bottom = safe.yMin + BottomBand * scale;
        }

        // --- Durum ---

        public void SetTitle(string district, string level, bool isTest)
        {
            _district.text = district.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
            _district.gameObject.SetActive(!string.IsNullOrEmpty(district));
            _level.text = level;
            _testBadge.SetActive(isTest);
            _error.gameObject.SetActive(false);
        }

        /// <summary>Öğretici ipucu; boşsa gizlenir. İlk hamleden sonra soluklaşır.</summary>
        public void SetHint(string hint, bool dimmed = false)
        {
            _hint.text = hint ?? "";
            _hint.gameObject.SetActive(!string.IsNullOrEmpty(hint));
            var c = _theme.HudText;
            c.a = dimmed ? 0.45f : 1f;
            _hint.color = c;
        }

        public void SetMoves(int used, int? limit)
        {
            _movesLabel.text = limit.HasValue ? "KALAN HAMLE" : "HAMLE";
            _moves.text = limit.HasValue ? Mathf.Max(0, limit.Value - used).ToString() : used.ToString();
            _moves.color = limit.HasValue && limit.Value - used <= 2 ? new Color(1f, 0.55f, 0.55f) : _theme.HudText;
        }

        public void ShowError(string message)
        {
            HideResult();
            _error.text = "Bölüm yüklenemedi\n\n" + message;
            _error.gameObject.SetActive(true);
        }

        public bool IsResultVisible => _overlay.gameObject.activeSelf;

        public void ShowResult(bool won, int moves, bool hasNext)
        {
            _resultTitle.text = won ? "Harika!" : "Hamlen bitti";
            _resultSubtitle.text = won ? $"{moves} hamlede tamamlandı" : "Bir daha dene, bu sefer olacak.";
            // İkincil düğme her durumda ana sayfaya döner.
            Action home = () => HomeClicked?.Invoke();
            if (won && hasNext)
            {
                SetButtons("Sonraki Bölüm", () => NextClicked?.Invoke(), "Ana sayfa", home);
            }
            else if (won)
            {
                SetButtons("Tekrar Oyna", () => RetryClicked?.Invoke(), "Ana sayfa", home);
                _resultSubtitle.text += "\nYeni bölümler yolda!";
            }
            else
            {
                SetButtons("Tekrar Dene", () => RetryClicked?.Invoke(), "Ana sayfa", home);
            }

            _overlay.gameObject.SetActive(true);
            if (Application.isPlaying && isActiveAndEnabled) StartCoroutine(PopIn());
            else _card.localScale = Vector3.one;
        }

        public void HideResult()
        {
            if (Application.isPlaying) StopAllCoroutines();
            _overlay.gameObject.SetActive(false);
        }

        void SetButtons(string primary, Action primaryAction, string secondary, Action secondaryAction)
        {
            _primaryLabel.text = primary;
            _primaryAction = primaryAction;
            _secondary.gameObject.SetActive(secondary != null);
            _secondaryLabel.text = secondary ?? "";
            _secondaryAction = secondaryAction;
        }

        IEnumerator PopIn()
        {
            const float duration = 0.38f;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;
                _dim.color = new Color(0.05f, 0.03f, 0.08f, 0.6f * Mathf.Clamp01(k * 2f));
                _card.localScale = Vector3.one * Ease.OutBack(k);
                yield return null;
            }
            _dim.color = new Color(0.05f, 0.03f, 0.08f, 0.6f);
            _card.localScale = Vector3.one;
        }

        // --- Yerleşim ---

        void LateUpdate() => ApplyLayout(_canvas.worldCamera);

        /// <summary>Ölçeği ve güvenli alanı uygular. Oyun dışında (ekran görüntüsü aracı) elle çağrılır.</summary>
        public void ApplyLayout(Camera camera)
        {
            if (camera == null) return;
            _canvas.scaleFactor = UiScale.For(camera);
            var safe = UiScale.SafeArea(camera);
            if (safe == _appliedSafeArea) return;
            _appliedSafeArea = safe;
            UiScale.FitSafeArea(_safeArea, camera);
        }

        // --- Kurulum ---

        void Build(Camera camera, LokumTheme theme)
        {
            _theme = theme;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = camera;
            _canvas.planeDistance = 1f;
            _canvas.sortingOrder = 100;
            gameObject.AddComponent<GraphicRaycaster>();

            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                events.transform.SetParent(transform.parent, false);
            }

            _safeArea = Rect("Safe Area", transform, Vector2.zero, Vector2.one);
            _appliedSafeArea = new Rect(-1, -1, 0, 0);

            // Üst şerit: semt adı ve bölüm numarası (solda), hamle sayacı (sağda).
            var top = Rect("Top", _safeArea, new Vector2(0f, 1f), new Vector2(1f, 1f));
            top.pivot = new Vector2(0.5f, 1f);
            top.sizeDelta = new Vector2(0f, TopBand);

            _district = Label("District", top, 40, FontStyle.Bold, TextAnchor.LowerLeft, theme.HudText * new Color(1, 1, 1, 0.75f));
            Place(_district.rectTransform, new Vector2(0f, 1f), new Vector2(210f, -150f), new Vector2(520f, 60f), new Vector2(0f, 0f));
            _level = Label("Level", top, 96, FontStyle.Bold, TextAnchor.UpperLeft, theme.HudText);
            Place(_level.rectTransform, new Vector2(0f, 1f), new Vector2(206f, -150f), new Vector2(560f, 120f), new Vector2(0f, 1f));
            AddShadow(_level.gameObject);

            _testBadge = Pill("Test", top, new Vector2(0f, 1f), new Vector2(285f, -70f), new Vector2(150f, 56f), theme.UiAccent).gameObject;

            var home = RoundButton("Home", top, new Vector2(0f, 1f), new Vector2(60f, -88f), 124f, theme.UiPanel,
                LokumArt.HomeIcon(), theme.UiText, () => HomeClicked?.Invoke());
            home.pivot = new Vector2(0f, 1f);
            _home = home.GetComponent<Button>();
            var testText = Label("Text", _testBadge.transform, 32, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            Stretch(testText.rectTransform);
            testText.text = "TEST";

            var counter = Pill("Moves", top, new Vector2(1f, 1f), new Vector2(-70f, -78f), new Vector2(250f, 190f), new Color(0f, 0f, 0f, 0.22f));
            counter.pivot = new Vector2(1f, 1f);
            _movesLabel = Label("Label", counter, 30, FontStyle.Bold, TextAnchor.MiddleCenter, theme.HudText * new Color(1, 1, 1, 0.7f));
            Place(_movesLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(240f, 44f), new Vector2(0.5f, 1f));
            _moves = Label("Value", counter, 96, FontStyle.Bold, TextAnchor.MiddleCenter, theme.HudText);
            Place(_moves.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(240f, 120f), new Vector2(0.5f, 0f));

            // Alt şerit: yeniden başla.
            var restart = RoundButton("Restart", _safeArea, new Vector2(0.5f, 0f), new Vector2(0f, 110f), 150f, theme.UiPanel,
                LokumArt.RestartIcon(), theme.UiText, () => RestartClicked?.Invoke());
            restart.pivot = new Vector2(0.5f, 0f);

            _hint = Label("Hint", _safeArea, 40, FontStyle.Bold, TextAnchor.MiddleCenter, theme.HudText);
            Place(_hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 290f), new Vector2(900f, 110f), new Vector2(0.5f, 0f));
            AddShadow(_hint.gameObject);

            _error = Label("Error", _safeArea, 44, FontStyle.Normal, TextAnchor.MiddleCenter, theme.HudText);
            Place(_error.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 900f), new Vector2(0.5f, 0.5f));
            _error.gameObject.SetActive(false);

            BuildResult(theme);
            ApplyLayout(camera);
        }

        void BuildResult(LokumTheme theme)
        {
            _overlay = Rect("Result", transform, Vector2.zero, Vector2.one);
            _dim = _overlay.gameObject.AddComponent<Image>();
            _dim.color = new Color(0.05f, 0.03f, 0.08f, 0.6f);

            _card = Pill("Card", _overlay, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 760f), theme.UiPanel);
            AddShadow(_card.gameObject, new Vector2(0f, -14f), 0.25f);

            var ribbon = Pill("Ribbon", _card, new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(380f, 110f), theme.UiAccent);
            var ribbonText = Label("Text", ribbon, 46, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            Stretch(ribbonText.rectTransform);
            ribbonText.text = "EMİNÖNÜ";
            _ribbon = ribbonText;

            _resultTitle = Label("Title", _card, 110, FontStyle.Bold, TextAnchor.MiddleCenter, theme.UiText);
            Place(_resultTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(800f, 150f), new Vector2(0.5f, 1f));
            _resultSubtitle = Label("Subtitle", _card, 46, FontStyle.Normal, TextAnchor.UpperCenter, theme.UiText * new Color(1, 1, 1, 0.75f));
            Place(_resultSubtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -270f), new Vector2(760f, 130f), new Vector2(0.5f, 1f));

            _primary = TextButton("Primary", _card, new Vector2(0.5f, 0f), new Vector2(0f, 170f), new Vector2(640f, 150f),
                theme.UiAccent, Color.white, 54, out _primaryLabel, () => _primaryAction?.Invoke());
            _secondary = TextButton("Secondary", _card, new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(480f, 100f),
                new Color(0f, 0f, 0f, 0f), theme.UiText * new Color(1, 1, 1, 0.7f), 42, out _secondaryLabel, () => _secondaryAction?.Invoke());

            _overlay.gameObject.SetActive(false);
        }

        Text _ribbon;

        /// <summary>Semt değişince vurgu rengini (sonuç kartı şeridi, ana düğme, test rozeti) temaya uydurur.</summary>
        public void ApplyTheme(LokumTheme theme)
        {
            _theme = theme;
            _ribbon.transform.parent.GetComponent<Image>().color = theme.UiAccent;
            _primary.GetComponent<Image>().color = theme.UiAccent;
            _testBadge.GetComponent<Image>().color = theme.UiAccent;
        }

        /// <summary>Sonuç kartındaki şerit (semt adı).</summary>
        public void SetRibbon(string text)
        {
            _ribbon.text = text.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
            _ribbon.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        // --- Küçük kurucular ---

        static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size, Vector2 pivot)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        Text Label(string name, Transform parent, int size, FontStyle style, TextAnchor anchor, Color color)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(parent, false);
            text.font = _font;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = anchor;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        static RectTransform Pill(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = LokumArt.RoundedPanel();
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            Place(image.rectTransform, anchor, position, size, new Vector2(0.5f, 0.5f));
            return image.rectTransform;
        }

        Button TextButton(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color fill, Color textColor, int fontSize,
            out Text label, Action onClick)
        {
            var rect = Pill(name, parent, anchor, position, size, fill);
            rect.pivot = new Vector2(0.5f, 0f);
            var image = rect.GetComponent<Image>();
            image.raycastTarget = true;
            if (fill.a > 0f) AddShadow(rect.gameObject, new Vector2(0f, -8f), 0.2f);
            label = Label("Label", rect, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter, textColor);
            Stretch(label.rectTransform);
            return MakeButton(rect, image, onClick);
        }

        RectTransform RoundButton(string name, Transform parent, Vector2 anchor, Vector2 position, float size, Color fill, Sprite icon, Color iconColor, Action onClick)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = LokumArt.Circle();
            image.color = fill;
            Place(image.rectTransform, anchor, position, new Vector2(size, size), new Vector2(0.5f, 0.5f));
            AddShadow(image.gameObject, new Vector2(0f, -8f), 0.25f);

            var glyph = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            glyph.transform.SetParent(image.transform, false);
            glyph.sprite = icon;
            glyph.color = iconColor;
            glyph.raycastTarget = false;
            Stretch(glyph.rectTransform);
            glyph.rectTransform.offsetMin = Vector2.one * size * 0.14f;
            glyph.rectTransform.offsetMax = -Vector2.one * size * 0.14f;

            MakeButton(image.rectTransform, image, onClick);
            return image.rectTransform;
        }

        Button MakeButton(RectTransform rect, Image target, Action onClick)
        {
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = target;
            var colors = button.colors;
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f);
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                AnyButtonClicked?.Invoke();
                onClick();
            });
            rect.gameObject.AddComponent<PressScale>();
            return button;
        }

        static void AddShadow(GameObject go, Vector2? distance = null, float alpha = 0.35f)
        {
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, alpha);
            shadow.effectDistance = distance ?? new Vector2(0f, -4f);
        }
    }

    /// <summary>Basılan düğme hafifçe küçülür; bırakınca geri yaylanır.</summary>
    public sealed class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        float _target = 1f;

        public void OnPointerDown(PointerEventData eventData) => _target = 0.93f;
        public void OnPointerUp(PointerEventData eventData) => _target = 1f;

        void Update()
        {
            float s = Mathf.Lerp(transform.localScale.x, _target, 1f - Mathf.Exp(-25f * Time.unscaledDeltaTime));
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
