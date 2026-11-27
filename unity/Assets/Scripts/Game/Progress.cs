using System;
using System.Collections.Generic;
using UnityEngine;

namespace LokumJam.Game
{
    /// <summary>
    /// Oyuncunun ilerlemesi: en son oynadığı bölüm ve açtığı en ileri bölüm. Bölüm kimliğiyle (ör. "013") saklanır,
    /// sıra numarasıyla değil; böylece bölüm eklenince ya da sıra değişince oyuncunun yeri kaymaz.
    /// Kayıt <see cref="IProgressStore"/> üzerinden yapılır; oyunda PlayerPrefs, testlerde bellek.
    /// </summary>
    public sealed class Progress
    {
        const string CurrentKey = "Current";
        const string FurthestKey = "Furthest";
        const string CompletedKey = "Completed";

        readonly IProgressStore _store;

        public Progress(IProgressStore store) { _store = store ?? throw new ArgumentNullException(nameof(store)); }

        /// <summary>En son oynanan bölümün kimliği; hiç oynanmadıysa boş.</summary>
        public string CurrentId => _store.Get(CurrentKey);

        /// <summary>Açılmış en ileri bölümün kimliği; hiç oynanmadıysa boş.</summary>
        public string FurthestId => _store.Get(FurthestKey);

        /// <summary>Kazanılmış en ileri bölümün kimliği; hiç kazanılmadıysa boş. Geri gitmez.</summary>
        public string CompletedId => _store.Get(CompletedKey);

        /// <summary>Kaldığı yer: en son oynanan bölümün listedeki sırası. Bulunamazsa (silinmiş bölüm, ilk açılış) 0.</summary>
        public int ResumeIndex(IReadOnlyList<string> levelIds)
        {
            int index = IndexOf(levelIds, CurrentId);
            return index >= 0 ? index : 0;
        }

        /// <summary>Bölüm açıldı (oynanmaya başlandı). Açılmış en ileri bölüm de en az bu kadar olur.</summary>
        public void Started(IReadOnlyList<string> levelIds, int index)
        {
            if (index < 0 || index >= levelIds.Count) return;
            _store.Set(CurrentKey, levelIds[index]);
            Unlock(levelIds, index);
            _store.Save();
        }

        /// <summary>Bölüm kazanıldı: sonraki bölüm açılır ve kaldığı yer orası olur.</summary>
        public void Won(IReadOnlyList<string> levelIds, int index)
        {
            if (index < 0 || index >= levelIds.Count) return;
            if (index > IndexOf(levelIds, CompletedId)) _store.Set(CompletedKey, levelIds[index]);
            int next = Math.Min(index + 1, levelIds.Count - 1);
            _store.Set(CurrentKey, levelIds[next]);
            Unlock(levelIds, next);
            _store.Save();
        }

        /// <summary>Bölüm açık mı (oynanabilir mi)? İlk bölüm her zaman açık.</summary>
        public bool IsUnlocked(IReadOnlyList<string> levelIds, int index) =>
            index == 0 || (index > 0 && index <= IndexOf(levelIds, FurthestId));

        public void Reset()
        {
            _store.Delete(CurrentKey);
            _store.Delete(FurthestKey);
            _store.Delete(CompletedKey);
            _store.Save();
        }

        void Unlock(IReadOnlyList<string> levelIds, int index)
        {
            if (index > IndexOf(levelIds, FurthestId)) _store.Set(FurthestKey, levelIds[index]);
        }

        /// <summary>Kimliğin listedeki sırası; yoksa -1.</summary>
        public static int IndexOf(IReadOnlyList<string> ids, string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            for (int i = 0; i < ids.Count; i++)
                if (ids[i] == id) return i;
            return -1;
        }
    }

    public interface IProgressStore
    {
        string Get(string key);
        void Set(string key, string value);
        void Delete(string key);
        void Save();
    }

    /// <summary>Cihazda kalıcı kayıt (PlayerPrefs). Anahtarlar "LokumJam.Progress." ile başlar.</summary>
    public sealed class PlayerPrefsProgressStore : IProgressStore
    {
        public const string Prefix = "LokumJam.Progress.";

        public string Get(string key) => PlayerPrefs.GetString(Prefix + key, "");
        public void Set(string key, string value) => PlayerPrefs.SetString(Prefix + key, value);
        public void Delete(string key) => PlayerPrefs.DeleteKey(Prefix + key);
        public void Save() => PlayerPrefs.Save();
    }

    /// <summary>Bellekte kayıt: testler ve kayıt istenmeyen durumlar için.</summary>
    public sealed class MemoryProgressStore : IProgressStore
    {
        readonly Dictionary<string, string> _values = new Dictionary<string, string>();

        public string Get(string key) => _values.TryGetValue(key, out var value) ? value : "";
        public void Set(string key, string value) => _values[key] = value;
        public void Delete(string key) => _values.Remove(key);
        public void Save() { }
    }
}
