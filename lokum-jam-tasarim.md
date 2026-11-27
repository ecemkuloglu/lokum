# Lokum Jam — Oyun Tasarım Dokümanı (v0.2)

> v0.2 değişikliği: Kapsam 10 semtten 5 semte (100 → 50 bölüm) indirildi. Amaç, daha az ama daha cilalı bölüm. Kalan 5 semt v2'ye ertelendi (bkz. Bölüm 6.1).

> Çalışma adı: **Lokum Jam**. Tür: bölüm bazlı blok bulmaca (Jam / kapıdan çıkarma). Motor: Unity (C#). Platform: iOS + Android.

---

## 1. Amaç ve neden

- **Ana amaç:** Mobil oyun geliştirmeyi öğrenmek ve Türk oyun stüdyolarına başvururken gösterilecek sağlam bir portföy projesi üretmek.
- **Yan amaç:** Oyun yeterince olgunlaşırsa mağazaya çıkarmak.
- **Seri planı:** Bu oyun üç oyunluk serinin ilki (sonra kelime bulmaca ve üçlü eşleme). Mimari, sonraki oyunlarda yeniden kullanılabilecek şekilde kurulacak.
- **Neden Jam türü:** Blok bulmaca, 2025–2026'nın en hızlı büyüyen puzzle alt türlerinden biri ve Türk stüdyolarının (Rollic – Color Block Jam, Grand Games – Block Out) en güçlü olduğu alan. Bölüm bazlı yapısı 50 bölümlük hedefe birebir uyuyor ve bölüm tasarımı becerisini göstermeyi sağlıyor.

## 2. Başarı ölçütü

- 50 bölüm baştan sona oynanabilir, her bölüm çözülebilir (otomatik doğrulanmış).
- Her semt yeni bir mekanik tanıtıyor ve zorluk eğrisi düzgün.
- Kod; bölüm editörü, tema katmanı ve testlerle bir stüdyoya gösterilebilecek kalitede.

## 3. Hedefler / Hedef olmayanlar / Kaçınılacaklar

**Hedefler**
- Tatmin edici, akıcı kaydırma hissi (oyunun kalbi bu).
- 5 semt × 10 bölüm = 50 bölüm. Bölüm sayısı yerine his ve cilaya öncelik.
- Tema koddan bağımsız bir kaplama katmanı (ileride "Kedi Evi" versiyonu için).

**Hedef olmayanlar (v1'de yok)**
- Çok oyunculu, liderlik tablosu, sunucu/backend.
- Etkinlikler (LiveOps), sezon kartı.
- Gerçek para ile satın alma ve reklam entegrasyonu (mimaride yeri olacak, v1'de kapalı).
- 6.–10. semtler ve onların mekanikleri (v2'ye ertelendi).

**Kaçınılacaklar (pazar araştırmasından)**
- Agresif, zorunlu reklamlar — türün bir numaralı şikâyeti.
- İlk bölümlerde zamanlayıcı baskısı. Zorluk **hamle sınırı** ile verilecek, süre ile değil.
- Görsel tutarsızlık — oyun boyunca tek bir görsel dil.
- Dini yapıları oynanışın parçası yapmak (en fazla arka plan siluetinde).

## 4. Temel mekanik

- Tahta: kare ızgara (6×6 ile 10×10 arası, bölüme göre).
- **Bloklar:** Küçük karelerin birleşiminden oluşan şekilli parçalar (I, L, T, kare vb.). Her bloğun bir rengi var.
- **Kapılar:** Tahtanın kenarlarında, renkli ve belirli genişlikte. Blok, aynı renkteki ve kendisinin geçebileceği genişlikteki kapıya kaydırılınca tahtadan çıkar.
- Oyuncu bloğu sürükler; blok yalnızca boş hücrelerde, düz çizgide kayar.
- **Kazanma:** Tüm bloklar tahtadan çıktı.
- **Kaybetme:** Hamle sınırı doldu (ilk 20 bölümde sınır yok).
- Yardımcılar (sonra): geri al, bir bloğu yok et, ipucu.

## 5. Tema: İstanbul + Lokum

- **Genel öğe: Lokum.** Her standart blok yan yana dizilmiş lokum küplerinden oluşur. Kayarken hafif jöle sallanması.
- **Renk paleti (lokum aromaları):** gül pembe, fıstık yeşili, limon sarısı, portakal, nar kırmızısı, lavanta moru, sade (krem).
- **Kapılar:** Aynı renkteki lokum kutuları. Blok girince kapak kapanır, kutu paketlenir — küçük ödül anı.
- **Zemin ve çerçeve:** Çini desenleri.
- **Harita:** Semtler arası yolculuk. Her semtte bir lokum dükkânı açılıp dekore edilir.

## 6. Semtler, özel bloklar ve mekanikler

Her semt **bir yeni şey** tanıtır. Semtin ilk 3 bölümü onu öğretir, 4–9 arası onu önceki mekaniklerle karıştırır, 10. bölüm semtin "zor bölümü"dür.

| # | Semt | Bölümler | Semte özel öğe | Mekanik |
|---|------|----------|----------------|---------|
| 1 | Eminönü | 1–10 | — (sadece lokum) | Öğretici: sürükle, kaydır, kutuya çıkar. Sonlara doğru sabit duvar hücreleri. |
| 2 | Kapalıçarşı | 11–20 | Kilitli dükkân kapısı + anahtar lokum | Bir ya da birkaç kapı kilitli başlar; kilitli kapıdan hiçbir blok çıkamaz. Tahtadaki **bütün** anahtar lokumlar kendi renklerindeki açık kapılardan çıkınca kilitler açılır. Duvarlar bu semtte kilim. |
| 3 | Galata | 21–30 | **Simit** | 3x3 halka; ortası boş. Hareket yönüne dik genişliği 1 olan lokumlar simitin orta satırı boyunca yatay, orta sütunu boyunca dikey olarak içinden geçebilir; halkanın üstünde duramaz, ortadaki boşlukta durabilir. Ortasında lokum duran simit hareket edemez. Hamle sınırı bu semtte başlar. Duvarlar kesme taş. |
| 4 | Beyoğlu / İstiklal | 31–40 | Nostaljik tramvay | Rayın üzerindeki blok yalnızca ray yönünde (tek eksen) hareket eder. |
| 5 | Üsküdar | 41–50 | **Kız Kulesi** | Tahtanın ortasında sabit kule + çevresinde "su" hücreleri: suya giren blok durana kadar kaymaya devam eder. 50. bölüm oyunun finali: beş semtin tüm mekanikleri bir arada. |

> Not: Sıralama, mekaniklerin basitten karmaşığa gitmesine göre yapıldı; coğrafi sıra değil. İstenirse değiştirilebilir.

### 6.1 v2'ye ertelenen semtler

v1 tamamlanıp cilalandıktan sonra, aynı mimariyle (yeni özel blok sınıfı + 10 bölüm) eklenebilir:

| Semt | Semte özel öğe | Mekanik | Ertelenme nedeni |
|------|----------------|---------|------------------|
| Beşiktaş Çarşı | **Döner** | Her oyuncu hamlesinde 90° dönen blok. Doğru açıdayken kapıdan geçer. | Çözücünün durum uzayını büyütür. |
| Kadıköy | Vapur iskelesi | Yürüyen bant hücreleri: üzerindeki blok her hamle sonunda bir hücre kayar. | Hamle sonrası otomatik hareket, çözücüyü ağırlaştırır. |
| Ortaköy | Kumpir | Çift katlı blok: ilk kapıdan geçince üst kat (renk 1) çıkar, alt kat (renk 2) tahtada kalır. | Türde benzeri mevcut. |
| Balat | Renkli evler (boya hücresi) | Boya hücresinden geçen blok o hücrenin rengine boyanır. | Türde benzeri mevcut. |
| Topkapı Sarayı | Saray lokumu (altın blok) | Altın blok her renkteki kapıdan çıkabilir (bonus/çözüm anahtarı). | Final semti; v2'de yeni finale taşınır. |

## 7. Zorluk eğrisi

- **Bölüm 1–20:** Hamle sınırı yok, tahta küçük (6×6), az blok. Oyuncu takılmadan öğrenir.
- **Bölüm 21+:** Hamle sınırı devreye girer, cömert başlar.
- Semt içi desen: kolay → orta → zor, 10. bölüm zirve; yeni semtin 1. bölümü yine rahat ("nefes alma").
- 50. bölüm oyunun en zor bölümü ve finali.
- Her bölüm için hesaplanan değerler: en kısa çözüm hamlesi, hamle sınırı = en kısa çözüm + tampon.

## 8. İlerleme (meta)

- **Harita:** Semt semt ilerleyen yolculuk haritası.
- **Dükkân dekoru:** Bölüm geçince yıldız/jeton kazanılır, semtteki lokum dükkânı dekore edilir.
- **Koleksiyon (sonra):** Her semtten bir kartpostal.

## 9. Gelir modeli (yayın aşaması için, v1'de kapalı)

- Yalnızca **oyuncunun seçtiği ödüllü reklam** (ör. "ekstra hamle için izle").
- Reklam kaldırma satın alması.
- İlk bölümlerde hiç zorunlu reklam yok.

## 10. Teknik mimari (Unity)

- **Oyun mantığı saf C# (Unity'den bağımsız):** Izgara modeli, blok hareketi, kapı kontrolü, kazanma/kaybetme. Birim testleriyle test edilebilir.
- **Bölüm verisi:** Her bölüm bir veri dosyası (JSON veya ScriptableObject): tahta boyutu, duvarlar, bloklar, kapılar, özel hücreler, hamle sınırı.
- **Bölüm editörü:** Unity içinde bir editör penceresi — tıklayarak tahta çizme, kaydetme, test etme.
- **Çözücü / doğrulayıcı:** Her bölümün çözülebilir olduğunu ve en kısa çözüm hamlesini otomatik bulan arama algoritması (BFS / A*). Zorluk ayarının temeli.
- **Tema katmanı:** Blok görselleri, kutular, zemin, renk paleti ve sesler tek bir "tema" varlığında. Lokum ↔ Kedi Evi geçişi kod değişmeden yapılır.
- **Özel bloklar:** Ortak bir blok arayüzü + her özel davranış (simit, tramvay, su…) ayrı bir sınıf. Yeni mekanik eklemek mevcut kodu bozmaz.
- **Kayıt:** İlerleme cihazda yerel olarak saklanır.

## 11. Yapım sırası (öneri)

1. Saf C# oyun mantığı + testler (sadece standart lokum blokları).
2. Unity'de oynanabilir tek bölüm (geçici kare görsellerle).
3. Bölüm veri formatı + bölüm editörü.
4. Çözücü / doğrulayıcı.
5. Eminönü'nün 10 bölümü.
6. Tema katmanı + lokum görselleri + kaydırma hissi (animasyon, ses).
7. Semtler 2–5: her biri için önce mekanik, sonra 10 bölüm.
8. Harita ve dükkân meta.
9. (Yayın kararı verilirse) reklam/satın alma, mağaza hazırlığı.

## 12. Açık sorular

- Görseller nereden gelecek? (Asset Store, yapay zekâ ile üretim, illüstratör)
- Dil: Türkçe mi, İngilizce mi, ikisi birden mi?
- Önce hangi platform test edilecek (iOS / Android)?
- Oyunun kesin adı. ("Lokum" adında 2015 tarihli bir App Store oyunu var; çakışma kontrol edilmeli.)
- Semt sırası ve semte özel öğeler son hâli mi?
- Altın blok (saray lokumu) v1'de Üsküdar finaline bonus olarak alınsın mı?
