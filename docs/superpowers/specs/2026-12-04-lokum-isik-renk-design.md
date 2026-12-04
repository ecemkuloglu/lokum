# Lokum blokları: ışık ve renk — kısa tasarım

Tarih: 2026-12-04 · Durum: onaylandı (2026-12-04)

## Amaç ve neden

Tahtadaki lokumlar şu an "şekerli plastik karo" gibi duruyor: renk düz, pudra lekeli ve gri, parlaklık zayıf.
Oyuncu lokumların hem gerçek lokum gibi hem de tatlı/parlak (oyuncak gibi) görünmesini istiyor; üç yoldan
**3 · Işık ve renk** seçildi: çizimin yapısı aynı kalır, yalnızca ışık ve renk iyileşir.

## Hedefler

- Renkler daha doygun ve canlı; kenarda koyulaşma bulanık değil, temiz.
- Pudra şekeri hafifler: rengi örtmeyen ince bir toz ve seyrek parlak taneler.
- Sol üstten gelen ışıkta belirgin bir parlama (yumuşak beyaz leke) ve ışık alan kenarda parlak bir hat.
- Bloğun altındaki gölge biraz daha yumuşak ve derin, lokum tahtadan "kalksın".

## Hedef olmayanlar

- Yastık biçimi, yarı saydam jöle, iç dolgu (seçenek 1 ve 2): sonra istenirse.
- Simit, kapı, duvar, tepsi görünüşleri.
- Köşe yarıçapı, blok arası boşluk, şekil hesabı.

## Anti-hedefler

- Renkler birbirine yaklaşmamalı: her renk tahtada eskisi kadar ya da daha net ayırt edilmeli.
- Anahtar amblemi ve sarı/turuncu lokumlar seçilebilir kalmalı.
- Performans: sprite üretimi önbellekli; süre fark edilir biçimde uzamamalı.

## Yaklaşımlar

- 1 · Pudralı yastık + parlak jöle kenar: en "gerçek lokum", daha büyük iş. Seçilmedi.
- 2 · Şeffaf jöle + iç dolgu: iştah açıcı ama küçük boyutta kalabalık, renk okunurluğu riskli. Seçilmedi.
- **3 · Işık ve renk (seçildi):** en küçük, en güvenli değişiklik; mevcut yapı korunur.

## Nasıl (kodda)

Yalnızca `LokumArt.ShadeLokum` (ve gerekirse gölge yumuşaklığı sabiti) değişir:
- jöle rengi: doygunluk/parlaklık artışı; kenar koyulaşması daha az bulanık;
- pudra: yoğunluk düşer (tepede ~%12), taneler seyrek ve parlak;
- ışık: Lambert aralığı biraz genişler, sol üstte yumuşak bir speküler leke, ışık alan kenarda parlak hat;
- hücre ekleri aynen kalır.

Doğrulama: ekran görüntüsü aracıyla birkaç bölüm (Eminönü, Kapalıçarşı anahtarlı, Galata) ve ana sayfa önce/sonra
karşılaştırılır; Unity testleri geçer. Ayrıntılı ince ayar (sayılar) uygulayıcıya bırakılır, ekran görüntüsüyle
değerlendirilir.
