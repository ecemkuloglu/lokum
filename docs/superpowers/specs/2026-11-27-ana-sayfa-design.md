# Ana sayfa: dükkân vitrini — tasarım

Tarih: 2026-11-27 · Durum: onaylandı (2026-11-27)

## Amaç ve neden

Oyun açılınca doğrudan tahtaya düşmesin; önce bir ana sayfa gelsin. Ana sayfada **Başla** düğmesi ve
oyuncunun kaçıncı bölümde olduğu yazsın. Ana sayfa oyunun zamanla büyüyecek merkezi: ileride lider
tablosu, günlük/haftalık/aylık yarışlar ve görevler buraya eklenecek. Portföy açısından, Dream Games'in
Royal Match'iyle aynı iskelet (ortada dekore edilen bir alan, altta büyük oyna düğmesi, kenarlarda etkinlik
düğmeleri) hedef stüdyolara tanıdık gelir; tasarım dokümanındaki "her semtte bir lokum dükkânı açılıp
dekore edilir" fikrini de hayata geçirir.

## Hedefler

- Açılışta ana sayfa: semt adı, bölüm numarası, büyük **Başla · Bölüm N** düğmesi.
- Ortada bulunduğun semtin **lokum dükkânı vitrini**; semtin temasıyla (renkler, desen) çizilir.
- Vitrin bölüm geçtikçe dolar: semtte kazanılan her bölüm vitrine bir lokum tepsisi ekler ("dekor 3/10").
- Oyundan ana sayfaya dönüş: oyun ekranında sol üstte ev düğmesi; sonuç kartında "Ana sayfa" seçeneği.
- İleride gelecek özellikler için **yer**: kenar etkinlik düğmeleri ve alt sekme çubuğu kodda tanımlı
  yuvalar olarak durur; özelliği gelene kadar ekranda **görünmez**.

## Hedef olmayanlar (bu adımda)

- Para/jeton, yıldız ekonomisi ve dekor için harcama seçimi. (Dokümandaki "jeton kazan, dekore et"
  döngüsü sonra; bu adımda dekor doğrudan kazanılan bölüm sayısından gelir.)
- Lider tablosu, yarışlar, görevler, takım: yalnızca yuvaları.
- Ayarlar ekranı (ses kapat vb.), bölüm seçme ekranı.
- Semt haritası (dokümandaki 8. adım; vitrin onun yerine geçmiyor, ileride haritaya bağlanabilir).

## Anti-hedefler

- Var olmayan özellikleri "Yakında" kutularıyla göstermek: boş vaatler ekranı kalabalıklaştırır ve
  stüdyoya yarım iş izlenimi verir.
- Sahte bir para sayacı göstermek.
- Ana sayfanın oyuna girişi yavaşlatması: Başla'ya bir dokunuşla kaldığın bölüm açılmalı.

## Yaklaşımlar

Üç yön konuşuldu ve A seçildi:

- **A · Dükkân vitrini (seçildi):** ortada semtin dükkânı, kenarlarda etkinlik düğmeleri, alt sekme çubuğu.
  Dokümandaki dükkân dekoru fikrine ve hedef stüdyoların yapısına oturuyor; en çok işi o çıkarıyor.
- **B · Bölüm haritası:** Candy Crush tarzı yol. İlerlemeyi net gösterir ama türde yorgun bir kalıp ve
  dükkân fikri boşta kalır.
- **C · Sade kart:** en hızlısı, ama oyuna özgü kimliği yok.

## Ekran (ilk sürüm)

```
┌─────────────────────────────┐
│                      [⚙]*   │   * ayarlar yuvası: bu adımda gizli
│        KAPALIÇARŞI          │
│   (o)                 (o)   │   (o) kenar etkinlik yuvaları: gizli
│   ┌───────────────────┐     │
│   │  ▓▓ tente ▓▓▓▓▓▓  │     │   semt temasının renkleriyle dükkân cephesi
│   │  [lokum][lokum][ ]│     │   raflarda kazanılan bölüm kadar lokum tepsisi
│   │  [lokum][ ][ ]    │     │
│   └───────────────────┘     │
│        Dekor 3 / 10         │
│   ┌───────────────────┐     │
│   │      Başla        │     │   büyük, semtin vurgu renginde
│   │     Bölüm 13      │     │
│   └───────────────────┘     │
│  [ alt sekme yuvası: gizli ]│
└─────────────────────────────┘
```

Oyun ekranı: sol üstte ev düğmesi eklenir (semt/bölüm başlığı sağa kayar). Sonuç kartı: kazanınca
"Sonraki Bölüm" + "Ana sayfa", kaybedince "Tekrar Dene" + "Ana sayfa".

## Kurallar ve davranış

- **Kaldığın yer:** Başla, ilerleme kaydındaki bölümü açar (`Progress.ResumeIndex`).
- **Semt:** ana sayfanın teması ve vitrini, kaldığın bölümün semtidir.
- **Dekor sayısı:** o semtte kazanılmış bölüm sayısı = açılmış en ileri bölümün semt içindeki sırası
  (ör. en ileri açık bölüm Kapalıçarşı 4 ise 3 tepsi). Semtin son bölümü kazanılınca 10/10.
- **Semt bitince:** sonraki semtin ilk bölümüne geçilmişse ana sayfa yeni semti, boş vitrinle gösterir.
- **Editörün "Oyna" düğmesi:** ana sayfayı atlar, test bölümü doğrudan açılır (bugünkü gibi).
- **Geçiş:** ana sayfa ↔ oyun arasında kısa bir solma; aynı sahnede iki durum, sahne yüklemesi yok.

## Kısıtlar

- Hazır görsel dosyası yok; vitrin de diğer her şey gibi kodla (`LokumArt`) üretilir, tema renklerini kullanır.
- Arayüz uGUI, koddan kurulur (mevcut `Hud` gibi); 1080x1920 referans, güvenli alan desteği.
- Ekran görüntüsü aracı ana sayfayı da yakalayabilmeli (mağaza görselleri için).
- Mevcut testler bozulmamalı; oyun testleri ana sayfayı atlayabilmeli.

## Yapımcıya kalanlar

- Vitrinin tam çizimi (tente deseni, raf sayısı, tepsilerin dizilişi), geçiş süresi, düğme ölçüleri.
- Kod yapısı: ana sayfa için ayrı bir görünüm sınıfı ve uygulama durumu (ana sayfa / oyun) yönetimi.

## Benim verdiğim kararlar (kontrol et)

1. Dekor bu adımda doğrudan kazanılan bölüm sayısından gelir; para/yıldız yok.
2. Gelecek özelliklerin yuvaları ekranda görünmez (ne "Yakında" ne de boş düğme).
3. Para sayacı gösterilmez.
4. Ana sayfa ile oyun aynı sahnede iki durum olarak çalışır.
