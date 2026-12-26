# Harput Kalesi'nden Kaçış: Proje Analizi ve Eksikler

**Tarih:** 26.12.2026
**İncelenen sürüm:** `1ed5b8f`
**Kapsam:** Oyun kodunun büyük bölümü, 4 sahnenin bileşenleri, proje ayarları ve Unity içinde kısa bir deneme.
**Kapsam dışı:** Tarayıcı sürümü derlenmedi. 2. bölümün devamı ve 3. bölüm oynanmadı.

## Kanıt ve öncelik

| Kanıt | Anlamı |
|---|---|
| **Görüldü** | Oyun çalışırken görüldü |
| **Kodda kesin** | Kod veya sahne açıkça gösteriyor |
| **Risk** | Olması beklenir, denenerek doğrulanmalı |

**P0** oyunun bitmesini engelleyebilir, **P1** puanı doğrudan etkiler, **P2** kaliteyi düşürür, **P3** zaman kalırsa.

---

## 1. Kılavuza göre durum

| Şart | Durum | Not |
|---|---|---|
| 3 bölüm | Var | Zindan, Kale İçi, Surlar |
| 3 anahtar | Var | Her bölümde bir tane |
| Nöbetçi | Var | Devriye, şüphe, kovalama |
| Süre | Var | 5:30 geri sayım |
| Başlangıç ve bitiş ekranı | Var | Bitiş ekranları denenmedi |
| Klavye ve fare | Var | |
| En az 3 yerel öge | Var | Kale, Süt Kalesi efsanesi, Eğri Minare |
| İbadet yerinde dövüş olmaması | Uygun | Minare yalnızca ufukta |
| Çalışırken yapay zekâya bağlanmama | Uygun | Oyun kodunda ağ bağlantısı bulunmadı |
| Baştan sona bitirilebilme | **Doğrulanmadı** | 1. bölüm önceki sürümde bitirildi |
| Yaklaşık 5 dakika | **Doğrulanmadı** | 1. bölüm, harita bilinerek yaklaşık 45 saniye sürdü |
| Chrome'da bağlantıyla açılma | **Eksik** | Web çıktısı ve GitHub Pages yok |
| ZIP yedeği | **Eksik** | Web çıktısından sonra hazırlanmalı |
| Özgün fikir | **Zayıf** | Bkz. sorun 3 |

## 2. Çalışan kısımlar

- Proje Unity `6000.6.5f1` ile derleme hatası olmadan açılıyor.
- Ana menü, bölüm geçişi, süre, anahtar sayacı ve duraklatma çalışıyor.
- Hücre kapısı, yeni kamera ve yeni karakterler çalışıyor.
- Meşalelerdeki pembe parça sorunu son sürümde düzelmiş.

---

## 3. P0: Oyunun bitmesini engelleyebilecekler

Bu iki sorun yalnızca tarayıcı sürümünde ortaya çıkar, Unity içinde fark edilmez.

### 1. Tarayıcıda anahtar alınamayabilir (Risk)
- **Yer:** [KeyPickup.cs](HarputKalesindenKacis/Assets/_Project/Scripts/World/KeyPickup.cs), [GuardAI.cs](HarputKalesindenKacis/Assets/_Project/Scripts/Stealth/GuardAI.cs), [PlayerController.cs](HarputKalesindenKacis/Assets/_Project/Scripts/Player/PlayerController.cs)
- **Neden:** Kod `Universal Render Pipeline/Unlit` gölgelendiricisini adıyla arıyor. Projede onu kullanan malzeme yok, "Always Included Shaders" listesinde de değil. Unity, kullanılmayan gölgelendiricileri derlemeye koymaz.
- **Sonuç:** Arama boş dönerse:
  - Anahtar "alındı" işaretlenir, efekt hata verir, `CollectKey` çalışmaz. **Kapı açılmaz.**
  - Nöbetçinin görüş konisi kurulamaz, nöbetçi atılan taşı duymaz.
  - Her adımda toz efekti hata verir.
- **Çözüm:**
  1. `Project Settings > Graphics > Always Included Shaders` listesine `Universal Render Pipeline/Unlit` ekleyin.
  2. `KeyPickup` içinde `CollectKey(keyNumber)` satırını `SpawnGoldBurst` satırının üstüne alın.

### 2. Tarayıcıda yazılar görünmeyebilir (Risk)
- **Yer:** [HudController.cs](HarputKalesindenKacis/Assets/_Project/Scripts/UI/HudController.cs), satır 53-55
- **Neden:** Kod `Resources/Fonts/TurkishUI` yazı tipini arıyor, ama depoda bu dosya ve `Resources` klasörü yok. Yedek olarak bilgisayardaki Segoe UI kullanılıyor. Tarayıcı, bilgisayarın yazı tiplerine erişemez.
- **Çözüm:** Türkçe harfleri olan, lisansı uygun bir yazı tipini `Assets/_Project/Resources/Fonts/TurkishUI.ttf` olarak ekleyin.
- **Kontrol:** `ğ ü ş ı ö ç İ` ve `↑ ↓ → ← ◐ ☀ ●` karakterleri görünmeli.

---

## 4. P1: Puanı doğrudan etkileyenler

### 3. Özgün fikir öne çıkmıyor, 25 puan (Kodda kesin)
- Görüş konisi, taş atma, saklanma ve pelerin gizlilik oyunlarında yaygın.
- En ayırt edici mekanik, gün doğdukça gölgede kalma. Ancak **yalnızca 3. bölümde** çalışıyor ve sürenin ilk 66 saniyesinde devreye girmiyor.
- **Çözüm:** Bu mekaniği oyunun merkezine alıp diğer bölümlere de yayın ya da takımca başka bir özgün mekanik belirleyin.

### 4. Yön oku yanlış yönü gösteriyor (Kodda kesin)
- **Yer:** `HudController.cs`, satır 191-195
- **Neden:** Ok haritanın sabit yönlerine göre hesaplanıyor, kamera ise artık karakterle dönüyor. Oyuncu arkasını dönünce "↑" arkasını gösterir.
- **Çözüm:**
  ```csharp
  Vector3 yerel = _cachedPlayer.transform.InverseTransformDirection(d);
  string arrow = Mathf.Abs(yerel.z) >= Mathf.Abs(yerel.x)
      ? (yerel.z >= 0 ? "↑" : "↓")
      : (yerel.x >= 0 ? "→" : "←");
  ```

### 5. Kale İçi'ndeki şalter bulmacası atlanabiliyor (Kodda kesin)
- **Yer:** [HarputSceneBuilderV2.cs](HarputKalesindenKacis/Assets/_Project/Scripts/Editor/HarputSceneBuilderV2.cs), satır 549-553
- **Neden:** Parmaklık 4,8 birim, avlu 32 birim genişliğinde ve parmaklığın iki yanında duvar yok. Oyuncu şaltere dokunmadan yanından geçebilir.
- **Çözüm:** Parmaklığın iki yanına dış duvarlara kadar (yaklaşık x = ±2,4 ile ±15,3 arası, z = 26,8) duvar ekleyin.

### 6. Yakalanınca oyun en baştan başlıyor (Kodda kesin)
- **Yer:** [GameManager.cs](HarputKalesindenKacis/Assets/_Project/Scripts/Core/GameManager.cs), `RestartGame`
- **Sonuç:** 3. bölümde yakalanan oyuncu 1. bölüme döner.
- **Çözüm:** Bölüm başındaki süreyi ve anahtar sayısını saklayın, bitiş ekranına "Bölümü tekrarla" düğmesi ekleyin.

### 7. Görülünce neredeyse anında kaybediliyor (Kodda kesin)
- **Yer:** `GuardAI.cs`, satır 80 ve 130
- **Neden:** Şüphe yaklaşık 0,83 saniyede, güneşte 0,57 saniyede doluyor ve uzaklık bunu etkilemiyor. Oyuncunun kaçacak zamanı kalmıyor, kovalama neredeyse hiç yaşanmıyor.
- **Çözüm:** `suspicionFillSpeed` değerini `1.2` yerine `0.5-0.6` deneyin, uzakta daha yavaş dolsun.

### 8. Tarih ve metin tutarsızlıkları (Kodda kesin)

| Şu an | Sorun |
|---|---|
| Oyun 1122'de geçiyor, zindanda II. Baudouin var | Baudouin Nisan 1123'te esir düştü |
| README: "Urfa Kontu II. Baudouin" | Urfa Kontu Joscelin'di, Baudouin Kudüs Kralı'ydı |
| Tulum yazısında "Kaçış Planı (1123)" | Oyunun yılı 1122 |

- **Çözüm:** Yılları ve kişileri eşleştirin ya da menüde hikâyenin kurgu olduğunu belirtin.
- **Yer:** `HudController.cs` satır 307, `GameManager.cs` bölüm girişleri, `HarputSceneBuilderV2.cs`, [README.md](README.md)

### 9. Ekran çok karanlık (Görüldü)
- Duvar, zemin ve karakter birbirine karışıyor. Projeksiyonda daha da zor seçilebilir.
- **Çözüm:** [DawnLighting.cs](HarputKalesindenKacis/Assets/_Project/Scripts/World/DawnLighting.cs) içinde `ambientLight` renklerini ve `minIntensity` değerini artırın. Işığı yalnızca sahneden değiştirmek işe yaramaz, bu kod her karede üzerine yazıyor.

### 10. Harput ögelerinin oynanışa etkisi az, 20 puan (Kodda kesin)
- Süt Kalesi bir yazıt ve taş rengi, Eğri Minare ufukta bir görüntü olarak kalıyor. Kılavuz "Harput'un oyuna etkisi"ni puanlıyor.
- **Çözüm:** En az bir yerel ögeyi bir bulmacanın veya yolun parçası yapın.

### 11. Tarayıcı sürümü yok (Kodda kesin)
- Kılavuza göre ilk bağlantı 16:00'da, son teslim 19:00'da. Kılavuz web çıktısının ilk iki saatte denenmesini öneriyor.
- **Çözüm:** WebGL çıktısı alın, GitHub Pages veya itch.io'ya koyun, gizli pencerede Chrome ile deneyin.

---

## 5. P2: Kaliteyi düşürenler

| # | Sorun | Kanıt | Yer | Çözüm |
|---|---|---|---|---|
| 12 | Tehlike çubuğu hep dolu görünebilir | Risk | `HudController.cs` 291-294 | Resmin `sprite` alanı boş, `Filled` çalışmaz. Sprite atayın |
| 13 | Duraklatınca ve bölüm geçince fare kilidi kapanıyor, `A/D` "yana yürü"den "dön"e değişiyor | Kodda kesin | `PlayerController.cs` | Oyuncunun seçimini saklayıp geri yükleyin |
| 14 | Ana menüde `Tab` ve sağ tık yazmıyor | Görüldü | `HudController.cs` 310 | Kontrol metnini güncelleyin |
| 15 | Ses düğmesi boş kutu görünüyor | Görüldü | `HudController.cs` 270 | Emoji yerine yazı veya resim kullanın |
| 16 | Nöbetçi, uzağa atılan taşa ulaşmadan vazgeçiyor | Kodda kesin | `GuardAI.cs` 63 ve 198 | Yaklaşık 5 birim yürüyor, ses 10,5 birimden duyuluyor. Hedefe varana kadar yürüsün |
| 17 | Kovalanırken bile saklanınca tam güvende olunuyor | Kodda kesin | [HideSpot.cs](HarputKalesindenKacis/Assets/_Project/Scripts/World/HideSpot.cs) | Mesaj "yakına gelmedikçe" diyor, böyle bir kontrol yok. Kontrolü ekleyin |
| 18 | Saklanma yerinden çıkarken fıçılara sıkışma | Risk | `PlayerController.SetHidden` | Eski konumu saklayıp oraya döndürün |
| 19 | Kovalayan nöbetçi duvardan geçebilir | Risk | `GuardAI.cs` 238 | `CharacterController.Move` kullanın |
| 20 | Görüş konisi yarı saydam değil, düz sarı | Görüldü | `GuardAI.cs` 268-276 | `_SURFACE_TYPE_TRANSPARENT` anahtarını açın |
| 21 | `Shift` "Sessiz" diye yazıyor ama sesle ilgisi yok, görülme mesafesini kısaltıyor | Kodda kesin | `GuardAI.cs` 146 | Koşma sesini duyursun ya da metni "Çömel" yapın |
| 22 | Duraklatma ve bitiş ekranında ana menüye dönüş yok | Kodda kesin | `HudController.cs` | Hazır duran `ReturnToMenu` için düğme ekleyin |
| 23 | Fare kilitli değilken taş imlece gidiyor, nişan noktası ortada duruyor | Kodda kesin | `PlayerController.HandleActions` | Kilit kapalıyken nişan noktasını gizleyin |
| 24 | Ses düğmesine basınca taş da atılabilir | Risk | `PlayerController.HandleActions` | İmleç arayüzün üstündeyken taş atmayın |

## 6. P3: Zaman kalırsa

- **25.** Yazılar küçük (13-14 punto). Projeksiyon için büyütün.
- **26.** Müzik 8 saniyelik bir döngü, tekrar hissi verebilir.
- **27.** Arayüz her karede sahnede nesne arıyor, pelerin her karede yeniden hesaplanıyor. Zayıf bilgisayarda yavaşlatabilir.
- **28.** Web kalite ayarı `Mobile`, çizim ölçeği `0.8`. Görüntü bulanık olabilir.
- **29.** `com.unity.ai.assistant` paketi kurulu. Kullanılmıyorsa kaldırılabilir.
- **30.** Eğri Minare 1156-1157'de yapıldı, oyun 1122'de geçiyor. Kılavuz minareyi örnek öge olarak saydığı için kalabilir, ama jüri sorabilir.

---

## 7. Geliştirme riskleri

1. **Sahneler kodla üretiliyor.** `HarputSceneBuilderV2` yeniden çalıştırılırsa sahnede elle yapılan değişiklikler silinir. Bölümler ya hep kodda ya hep sahnede düzenlenmeli.
2. **Sahne dosyaları çok büyük.** Aynı `.unity` dosyasını iki kişi değiştirirse çakışmayı çözmek zor olur.
3. **Unity bazı ayar dosyalarını kendiliğinden değiştiriyor** (`UniversalRenderPipelineGlobalSettings`, `EditorBuildSettings`, `ProjectAuditorSettings`, `ShaderGraphSettings`). Bilerek değiştirilmediyse gönderilmemeli.

## 8. Önerilen düzeltme sırası

1. Gölgelendirici, anahtar ve yazı tipi: 1, 2
2. Hızlı düzeltmeler: 4, 5, 7, 9
3. İlk tarayıcı denemesi: 11
4. Bölümü tekrarlama ve metinler: 6, 8, 14, 15
5. Özgün fikir ve Harput etkisi: 3, 10
6. Kalan P2 ve P3 maddeleri

## 9. Test listesi

- [ ] Son sürümde anahtar alma
- [ ] Kale İçi'ni baştan sona oynama
- [ ] Surlar'ı oynama ve oyunu kazanma
- [ ] Yakalanma, süre bitimi ve kazanma ekranları
- [ ] Saklanma yerine girip çıkma
- [ ] Sesler
- [ ] Oyunu ilk kez gören biriyle toplam süreyi ölçme
- [ ] Chrome'da bağlantıyla açma
