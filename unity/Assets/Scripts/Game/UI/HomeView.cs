using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using LokumJam.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LokumJam.Game
{
    /// <summary>
    /// Ana sayfa (koddan kurulan uGUI): üstte semt adı, ortada semtin lokum dükkânı vitrini (kazanılan bölüm kadar
    /// raflarda lokum), altta Başla düğmesi. Tahtanın üstünü opak arka planla örter.
    /// İleride gelecek özelliklerin yuvaları (kenar etkinlik düğmeleri, alt sekme, ayarlar) burada kurulur ama
    /// özellik gelene kadar gizli kalır; "Yakında" yazısı ve sahte sayaç yok.
    /// </summary>
    public sealed class HomeView : MonoBehaviour
    {
        const int SlotsPerShelf = 5;
        const int Shelves = 2;

        public event Action PlayClicked;

        Canvas _canvas;
        CanvasGroup _group;
        RectTransform _safeArea;
        Rect _appliedSafeArea = new Rect(-1, -1, 0, 0);
        Image _background, _awning, _sign, _facade, _playButton;
        Text _district, _playTitle, _playLevel, _decor;
        readonly List<Image> _slots = new List<Image>();
        readonly List<Image> _trays = new List<Image>();
        Font _font;
        bool _visible;

        // Gelecek özellik yuvaları: kurulu ama gizli.
        RectTransform _eventSlotsLeft, _eventSlotsRight, _tabBar, _settings;

        public bool IsVisible => _visible;
        public string DistrictText => _district.text;
        public string PlayText => _playTitle.text + " " + _playLevel.text;
        public string DecorText => _decor.text;
        public int VisibleTrays { get; private set; }

        static readonly BlockColor[] TrayColors =
        {
            BlockColor.Pink, BlockColor.Green, BlockColor.Yellow, BlockColor.Orange, BlockColor.Purple, BlockColor.Red,
        };

        public static HomeView Create(Transform parent, Camera camera)
        {
            var go = new GameObject("Home", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<HomeView>();
            view.Build(camera);
            return view;
        }

        public void Show(HomeSummary summary, LokumTheme theme)
        {
            var turkish = new CultureInfo("tr-TR");
            _district.text = (summary.District ?? "").ToUpper(turkish);
            _playLevel.text = $"Bölüm {summary.LevelInDistrict}";
            _decor.text = $"Dekor {summary.DecorCount} / {summary.DecorTotal}";

            _background.sprite = LokumArt.Background(theme);
            _awning.sprite = LokumArt.ShopAwning(theme);
            _facade.color = theme.Tray * 0.85f + new Color(0f, 0f, 0f, 1f);
            _sign.color = theme.Tray * 0.55f + new Color(0f, 0f, 0f, 1f);
            _playButton.color = theme.UiAccent;
            _district.color = theme.HudText;
            _decor.color = theme.HudText;

            // Raflar: semtin bölüm sayısı kadar yuva; kazanılan kadarında lokum.
            VisibleTrays = 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                bool exists = i < summary.DecorTotal;
                bool filled = i < summary.DecorCount;
                _slots[i].gameObject.SetActive(exists);
                _trays[i].gameObject.SetActive(filled);
                if (filled)
                {
                    _trays[i].sprite = LokumArt.Block(Shapes.Square2, theme.ColorOf(TrayColors[i % TrayColors.Length]));
                    VisibleTrays++;
                }
            }

            _visible = true;
            gameObject.SetActive(true);
            _group.alpha = 1f;
            _group.blocksRaycasts = true;
            ApplyLayout(_canvas.worldCamera);
        }

        /// <summary>Ana sayfayı kapatır. <paramref name="fade"/>: oyundayken kısa bir solmayla.</summary>
        public void Hide(bool fade = false)
        {
            _visible = false;
            _group.blocksRaycasts = false;
            if (fade && Application.isPlaying && isActiveAndEnabled) StartCoroutine(FadeOut(0.25f));
            else gameObject.SetActive(false);
        }

        IEnumerator FadeOut(float duration)
        {
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                _group.alpha = 1f - t / duration;
                yield return null;
            }
            if (!_visible) gameObject.SetActive(false);
        }

        // --- Yerleşim ---

        void LateUpdate() => ApplyLayout(_canvas.worldCamera);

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

        void Build(Camera camera)
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = camera;
            _canvas.planeDistance = 0.9f;
            _canvas.sortingOrder = 200;
            gameObject.AddComponent<GraphicRaycaster>();
            _group = gameObject.AddComponent<CanvasGroup>();

            // Opak arka plan: tahtayı tamamen örter ve dokunuşları tutar.
            _background = Img("Background", transform, null, Color.white);
            Stretch(_background.rectTransform);
            _background.raycastTarget = true;

            _safeArea = Rect("Safe Area", transform);
            Stretch(_safeArea);

            _district = Label("District", _safeArea, 64, FontStyle.Bold);
            Place(_district.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1000f, 90f));
            Shadow(_district.gameObject);

            BuildShop();

            _decor = Label("Decor", _safeArea, 44, FontStyle.Bold);
            Place(_decor.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -390f), new Vector2(800f, 70f));
            Shadow(_decor.gameObject);

            BuildPlayButton();
            BuildFutureSlots();
        }

        void BuildShop()
        {
            var shop = Rect("Shop", _safeArea);
            Place(shop, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(920f, 820f));

            // Cephe ve vitrin camı.
            _facade = Img("Facade", shop, LokumArt.RoundedPanel(), Color.white);
            _facade.type = Image.Type.Sliced;
            Place(_facade.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(860f, 600f), new Vector2(0.5f, 0f));
            Shadow(_facade.gameObject, new Vector2(0f, -12f), 0.35f);

            var window = Img("Window", _facade.transform, LokumArt.RoundedPanel(), new Color(1f, 0.97f, 0.9f, 0.92f));
            window.type = Image.Type.Sliced;
            Place(window.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(780f, 500f));

            // İki raf; her rafın üstünde beş yuva.
            for (int shelf = 0; shelf < Shelves; shelf++)
            {
                float y = shelf == 0 ? 50f : -170f;
                var plank = Img($"Shelf {shelf + 1}", window.transform, LokumArt.RoundedPanel(), new Color(0.55f, 0.34f, 0.2f));
                plank.type = Image.Type.Sliced;
                Place(plank.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y - 70f), new Vector2(740f, 26f));

                for (int i = 0; i < SlotsPerShelf; i++)
                {
                    float x = (i - (SlotsPerShelf - 1) / 2f) * 145f;
                    var slot = Img("Slot", window.transform, LokumArt.RoundedPanel(), new Color(0.35f, 0.22f, 0.15f, 0.14f));
                    slot.type = Image.Type.Sliced;
                    Place(slot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(118f, 118f));
                    _slots.Add(slot);

                    var tray = Img("Lokum", slot.transform, null, Color.white);
                    tray.preserveAspect = true;
                    Place(tray.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(196f, 196f)); // sprite gölge payı içerir
                    _trays.Add(tray);
                }
            }

            // Tente ve tabela cephenin üstünde.
            _awning = Img("Awning", shop, null, Color.white);
            _awning.preserveAspect = true;
            Place(_awning.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 520f), new Vector2(920f, 245f), new Vector2(0.5f, 0f));

            _sign = Img("Sign", shop, LokumArt.RoundedPanel(), Color.white);
            _sign.type = Image.Type.Sliced;
            Place(_sign.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 730f), new Vector2(460f, 100f), new Vector2(0.5f, 0f));
            var signText = Label("Text", _sign.transform, 50, FontStyle.Bold);
            signText.color = new Color(1f, 0.88f, 0.6f);
            signText.text = "LOKUMCU";
            Stretch(signText.rectTransform);
        }

        void BuildPlayButton()
        {
            _playButton = Img("Play", _safeArea, LokumArt.RoundedPanel(), Color.white);
            _playButton.type = Image.Type.Sliced;
            _playButton.raycastTarget = true;
            Place(_playButton.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(680f, 210f), new Vector2(0.5f, 0f));
            Shadow(_playButton.gameObject, new Vector2(0f, -10f), 0.3f);

            _playTitle = Label("Title", _playButton.transform, 78, FontStyle.Bold);
            _playTitle.color = Color.white;
            _playTitle.text = "Başla";
            Place(_playTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 28f), new Vector2(640f, 100f));

            _playLevel = Label("Level", _playButton.transform, 42, FontStyle.Normal);
            _playLevel.color = new Color(1f, 1f, 1f, 0.9f);
            Place(_playLevel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(640f, 60f));

            var button = _playButton.gameObject.AddComponent<Button>();
            button.targetGraphic = _playButton;
            button.onClick.AddListener(() => PlayClicked?.Invoke());
            _playButton.gameObject.AddComponent<PressScale>();
        }

        /// <summary>Yarışlar, görevler, lider tablosu ve ayarlar için yerler. Özellikler gelince doldurulup açılacak.</summary>
        void BuildFutureSlots()
        {
            _eventSlotsLeft = Rect("Event Slots Left", _safeArea);
            Place(_eventSlotsLeft, new Vector2(0f, 0.5f), new Vector2(70f, 200f), new Vector2(140f, 500f), new Vector2(0f, 0.5f));
            _eventSlotsRight = Rect("Event Slots Right", _safeArea);
            Place(_eventSlotsRight, new Vector2(1f, 0.5f), new Vector2(-70f, 200f), new Vector2(140f, 500f), new Vector2(1f, 0.5f));
            _tabBar = Rect("Tab Bar", _safeArea);
            Place(_tabBar, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(1080f, 120f), new Vector2(0.5f, 0f));
            _settings = Rect("Settings", _safeArea);
            Place(_settings, new Vector2(1f, 1f), new Vector2(-60f, -60f), new Vector2(110f, 110f), new Vector2(1f, 1f));
            foreach (var slot in new[] { _eventSlotsLeft, _eventSlotsRight, _tabBar, _settings })
                slot.gameObject.SetActive(false);
        }

        // --- Küçük kurucular ---

        static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        static Image Img(string name, Transform parent, Sprite sprite, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        Text Label(string name, Transform parent, int size, FontStyle style)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(parent, false);
            text.font = _font;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size, Vector2? pivot = null)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static void Shadow(GameObject go, Vector2? distance = null, float alpha = 0.35f)
        {
            var shadow = go.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, alpha);
            shadow.effectDistance = distance ?? new Vector2(0f, -4f);
        }
    }
}
