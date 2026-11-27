using UnityEngine;

namespace LokumJam.Game
{
    /// <summary>Koddan kurulan kanvasların ortak ölçeği (1080x1920 referans) ve güvenli alanı (çentik).</summary>
    public static class UiScale
    {
        public const float ReferenceWidth = 1080f;
        public const float ReferenceHeight = 1920f;

        public static float For(Camera camera) =>
            Mathf.Min(camera.pixelWidth / ReferenceWidth, camera.pixelHeight / ReferenceHeight);

        /// <summary>Ekran pikseli cinsinden güvenli alan. Hedef doku varsa (ekran görüntüsü) ya da oyun dışında bütün alan.</summary>
        public static Rect SafeArea(Camera camera)
        {
            if (camera.targetTexture != null || !Application.isPlaying) return new Rect(0, 0, camera.pixelWidth, camera.pixelHeight);
            return Screen.safeArea;
        }

        /// <summary>Güvenli alanı kanvas içindeki bir RectTransform'un çapalarına uygular.</summary>
        public static void FitSafeArea(RectTransform rect, Camera camera)
        {
            var safe = SafeArea(camera);
            float w = camera.pixelWidth, h = camera.pixelHeight;
            rect.anchorMin = new Vector2(safe.xMin / w, safe.yMin / h);
            rect.anchorMax = new Vector2(safe.xMax / w, safe.yMax / h);
        }
    }
}
