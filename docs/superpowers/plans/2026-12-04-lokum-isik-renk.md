# Lokum ışık ve renk — uygulama planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Lokum bloklarını daha canlı renkli, hafif pudralı, belirgin parlamalı ve yumuşak gölgeli çizmek.

**Architecture:** Yalnızca `LokumArt.ShadeLokum` (lokum yüzey rengi) ve blok gölgesi ayarları değişir. Şekil hesabı, önbellek, simit, kapı, duvar aynı kalır. Görsel sonuç EditMode piksel testleriyle sınırlanır, ekran görüntüleriyle değerlendirilir.

**Tech Stack:** Unity 6000.6.11f1, C#, NUnit (EditMode/PlayMode), `LokumJam.Game.Editor.Screenshots.CaptureAll`.

**Spec:** `docs/superpowers/specs/2026-12-04-lokum-isik-renk-design.md`

## Global Constraints

- Değişen yalnızca lokum gövdesi ve gölgesi; simit (`ShadeSimit`), kapı, duvar, tepsi, köşe yarıçapı, `BlockGap` değişmez.
- Renkler birbirinden eskisi kadar ya da daha net ayrılmalı.
- Anahtar amblemi sarı/turuncu lokumda seçilebilir kalmalı.
- Sprite üretim süresi fark edilir biçimde uzamamalı (piksel başına ek gürültü örneği en fazla 1).
- Batch Unity çalıştırmadan önce `unity/Temp/UnityLockfile` yokluğu kontrol edilir.

## Review Focus

- Krem (`Cream`) lokum: neredeyse beyaz; parlama ve pudra onu beyaz bir lekeye çevirmemeli → Task 1'de krem testi.
- Kırmızı ile pembe, turuncu ile sarı: doygunluk artınca birbirine yaklaşmamalı → Task 1'de renk ayrımı testi.
- Uzun çubuk (1×4) ve L şekli: parlama her hücrede değil, blok başına tek sol üst bölgede olmalı → ekran görüntüsünde kontrol (Task 2).
- Ana sayfa vitrin tepsileri küçük boyutta: parlama küçük ölçekte çamurlaşmamalı → `home-progress.png` kontrolü (Task 2).
- Sürüklerken kalkan gölge (`LiftedShadow*`): yeni gölge yumuşaklığıyla kalkış hâli hâlâ ayırt edilmeli → Task 2'de oyun içi göz kontrolü.

---

### Task 1: Lokum yüzeyi — renk, pudra, parlama

**Files:**
- Modify: `unity/Assets/Scripts/Game/Art/LokumArt.cs` (`ShadeLokum`, yaklaşık 106-143. satırlar)
- Test: `unity/Assets/Tests/EditMode/PresentationTests.cs`

**Interfaces:**
- Consumes: `LokumArt.Block(Shape, Color)`, `LokumArt.BlockPixelsPerUnit`, `LokumArt.ShadowPadding`, `LokumTheme.Eminonu`, `Shapes`.
- Produces: imza değişikliği yok.

- [ ] **Step 1: Testleri yaz** (`PresentationTests` içine; mevcut `At(u, v)` yardımcı kalıbını ortak bir `static Color Pixel(Sprite, float u, float v)` yardımcısına çıkar)

```csharp
[Test]
public void BlockTop_KeepsMostOfItsColor()
{
    // Pudra rengi örtmemeli: 1x1 pembe lokumun ortası, temel rengin doygunluğunun en az %75'ini korur.
    var pink = LokumTheme.Eminonu.Pink;
    Color.RGBToHSV(pink, out _, out float baseS, out _);
    Color.RGBToHSV(Pixel(LokumArt.Block(Shape.Parse("X"), pink), 0.5f, 0.5f), out _, out float s, out _);
    Assert.That(s, Is.GreaterThanOrEqualTo(baseS * 0.75f));
}

[Test]
public void Block_HasHighlightTowardLight()
{
    // Sol üst bölgedeki en parlak piksel, sağ alttaki en parlak pikselden belirgin parlak.
    var sprite = LokumArt.Block(Shape.Parse("X"), LokumTheme.Eminonu.Green);
    float MaxV(float u0, float v0) { float m = 0; for (float u = u0; u < u0 + 0.4f; u += 0.02f) for (float v = v0; v < v0 + 0.4f; v += 0.02f) { var c = Pixel(sprite, u, v); if (c.a < 1f) continue; Color.RGBToHSV(c, out _, out _, out float val); m = Mathf.Max(m, val); } return m; }
    Assert.That(MaxV(0.08f, 0.08f), Is.GreaterThan(MaxV(0.52f, 0.52f) + 0.1f));
}

[Test]
public void CreamBlock_IsNotWashedOut()
{
    var cream = LokumTheme.Eminonu.Cream;
    var c = Pixel(LokumArt.Block(Shape.Parse("X"), cream), 0.5f, 0.5f);
    Assert.That(c.r + c.g + c.b, Is.LessThan(2.97f), "orta beyaza doymamalı");
    Assert.That(c.r, Is.GreaterThan(c.b), "krem tonu korunmalı");
}

[Test]
public void BlockColors_StayDistinct()
{
    // Tema renk çiftleri lokum ortasında, temel renkler arasındaki uzaklığın en az %85'i kadar ayrı.
    var t = LokumTheme.Eminonu;
    var pairs = new[] { (t.Red, t.Pink), (t.Orange, t.Yellow), (t.Red, t.Orange), (t.Purple, t.Pink) };
    foreach (var (a, b) in pairs)
    {
        Color ca = Pixel(LokumArt.Block(Shape.Parse("X"), a), 0.5f, 0.5f), cb = Pixel(LokumArt.Block(Shape.Parse("X"), b), 0.5f, 0.5f);
        float baseDist = Vector3.Distance((Vector4)a, (Vector4)b), dist = Vector3.Distance((Vector4)ca, (Vector4)cb);
        Assert.That(dist, Is.GreaterThanOrEqualTo(baseDist * 0.85f), $"{a} / {b}");
    }
}
```

- [ ] **Step 2: Testleri çalıştır, en az `BlockTop_KeepsMostOfItsColor` kırmızı olsun**

Run: `/Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath unity -runTests -testPlatform EditMode -testResults /private/tmp/claude-501/s/612113023169/scratchpad/edit.xml -logFile /private/tmp/claude-501/s/612113023169/scratchpad/edit.log`
Expected: `BlockTop_KeepsMostOfItsColor` FAIL (bugünkü pudra ~%30-45 beyaz katıyor). Diğerleri geçebilir; onlar koruma testi.

- [ ] **Step 3: `ShadeLokum(Color baseColor, float u, float v, float depth, Vector2 inward, HashSet<Cell> cells)` gövdesini yeniden ayarla**

Sabit ve imzalar aynı kalır. Kararlar:
- Jöle: `gel = Saturate(baseColor, 1.12f)` tabanı; kenarda (`1 - t`) en fazla %25 koyulaşma (bugünkü 0.85 çarpanı × 0.6 yerine).
- Pudra: tepede `0.06 + 0.08 * cloud` (en çok ~%14), kenarda ~0; taneler `grain > 0.94` ve beyaza değil `Color.Lerp(albedo, white, 0.6)` yönünde.
- Işık: `shade = 0.72f + 0.4f * lambert`.
- Parlama: tek hücre bazında değil **blok bazında** sol üst bölgede yumuşak beyaz leke — ilk hücrenin (0,0) sol üst çeyreğinde değil, bloğun en sol üst dolu hücresinin merkezine göre `(-0.18, -0.2)` kaymış, yarıçapı ~0.22 hücre olan bir Gauss, şiddet ~0.35. En sol üst hücre `cells` içinden en küçük `y`, eşitlikte en küçük `x` olarak bulunur (ShadeLokum'a ek parametre gerekmez; `cells`'ten hesaplanır, BuildBlock içinde bir kez hesaplanıp geçirilmesi tercih edilir — o zaman imza `ShadeLokum(..., Vector2 highlightCenter)` olur).
- Rim: `Pow(lambert, 6) * (1 - t) * 0.45`.
- Hücre ekleri aynen kalır.

- [ ] **Step 4: Testleri çalıştır, hepsi geçsin**

Run: Step 2'deki komut. Expected: tüm EditMode testleri PASS (önceki 35 + 4 yeni).

- [ ] **Step 5: Commit**

```bash
git add unity/Assets/Scripts/Game/Art/LokumArt.cs unity/Assets/Tests/EditMode/PresentationTests.cs
git commit -m "Lokum yüzeyi: canlı renk, hafif pudra, sol üstte parlama"
```

### Task 2: Gölge ve ekran görüntüsüyle ince ayar

**Files:**
- Modify: `unity/Assets/Scripts/Game/Art/LokumArt.cs` (`ShadowSoftness`)
- Modify: `unity/Assets/Scripts/Game/BlockView.cs` (`RestShadowOffset`, `RestShadowAlpha`)

**Interfaces:**
- Consumes: Task 1'in yeni `ShadeLokum`'u.
- Produces: yok.

- [ ] **Step 1: Önce/sonra için mevcut görüntüleri sakla**

Run: `mkdir -p /private/tmp/claude-501/s/612113023169/scratchpad/before && cp build/screenshots/{001,005,012,021,023,home-progress}.png /private/tmp/claude-501/s/612113023169/scratchpad/before/`
Expected: 6 dosya kopyalandı (Task 1 öncesi commit'ten üretilmişlerse; değilse Task 1'den önce `git stash` ile üret).

- [ ] **Step 2: Gölgeyi yumuşat:** `ShadowSoftness` 0.12 → 0.18; `RestShadowOffset` (0, -0.09) → (0, -0.11); `RestShadowAlpha` 0.3 → 0.34.

- [ ] **Step 3: Ekran görüntülerini üret**

Run: `/Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath unity -executeMethod LokumJam.Game.Editor.Screenshots.CaptureAll -quit -logFile /private/tmp/claude-501/s/612113023169/scratchpad/shots.log`
Expected: `build/screenshots/` güncellenir, log'da hata yok.

- [ ] **Step 4: Önce/sonra karşılaştır** (001, 005 Eminönü; 012 Kapalıçarşı anahtarlı; 021, 023 Galata simitli; home-progress)

Kontrol: renkler ayrı mı, krem beyaz leke değil mi, anahtar amblemi seçiliyor mu, uzun çubukta parlama tek mi, vitrin tepsileri temiz mi. Sorun varsa yalnızca Task 1'in sayılarını ayarla ve Task 1 testlerini tekrar çalıştır.

- [ ] **Step 5: Tüm testler**

Run: Task 1 Step 2 komutu, ardından aynı komut `-testPlatform PlayMode -testResults .../play.xml`.
Expected: EditMode 39, PlayMode 18 PASS.

- [ ] **Step 6: Commit**

```bash
git add unity/Assets/Scripts/Game/Art/LokumArt.cs unity/Assets/Scripts/Game/BlockView.cs build/screenshots
git commit -m "Lokum gölgesi daha yumuşak; ekran görüntüleri güncellendi"
```
