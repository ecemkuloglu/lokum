using UnityEditor;
using UnityEngine;

namespace LokumJam.Game.Editor
{
    /// <summary>Geliştirme sırasında oyuncu ilerlemesini sıfırlamak için menü.</summary>
    public static class ProgressMenu
    {
        [MenuItem("Lokum Jam/İlerlemeyi Sıfırla")]
        public static void ResetProgress()
        {
            new Progress(new PlayerPrefsProgressStore()).Reset();
            Debug.Log("[LokumJam] İlerleme sıfırlandı; oyun 1. bölümden başlayacak.");
        }
    }
}
