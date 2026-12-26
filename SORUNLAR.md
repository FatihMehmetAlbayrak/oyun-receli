# Harput Kalesi'nden Kaçış: Sorun Listesi

**Tarama:** 26.12.2026, sürüm `1ed5b8f`
**Kapsam:** Oyun kodunun büyük bölümü, 4 sahnenin bileşenleri, proje ayarları. Unity içinde kısa deneme.
**Tarayıcı sürümü:** Takım kararıyla en sona bırakıldı, bu yüzden derlenip denenmedi.

## Nasıl okunur?

| Kanıt | Anlamı |
|---|---|
| **Görüldü** | Oyunda veya ekran görüntüsünde görüldü |
| **Kodda kesin** | Kod veya sahne bunu açıkça gösteriyor |
| **Risk** | Olması beklenir, denenerek doğrulanmalı |

Öncelik: **P0** oyun bitmez veya sıralamaya girmez, **P1** puanı doğrudan etkiler, **P2** kaliteyi düşürür, **P3** zaman kalırsa.

## Özet: önce bunlar

| # | Sorun | Öncelik | Kanıt | Önerilen kişi |
|---|---|---|---|---|
| 1 | Tarayıcıda anahtar alınamayabilir, oyun bitmez | P0 | Risk | Fatih |
| 2 | Tarayıcıda yazılar görünmeyebilir | P0 | Risk | Fatih |
| 3 | Özgün fikir yok (25 puan) | P1 | Kodda kesin | İsmail |
| 4 | Yön oku yanlış yönü gösteriyor | P1 | Kodda kesin | İsmail |
| 5 | Kale İçi'ndeki şalter gereksiz, parmaklığın yanından geçiliyor | P1 | Kodda kesin | Miraç |
| 6 | Yakalanınca oyun en baştan başlıyor | P1 | Kodda kesin | İsmail |
| 7 | Görülünce 1 saniyeden kısa sürede kaybediliyor | P1 | Kodda kesin | Miraç |
| 8 | Hikâye ve tarih hataları | P1 | Kodda kesin | Miraç |
| 9 | Ekran çok karanlık | P1 | Görüldü | Fatih |

---

## P0: Oyunun bitmesini engelleyebilecekler

> 1 ve 2 yalnızca tarayıcı sürümünde ortaya çıkar, Unity içinde fark edilmez. Derleme en sona kalsa bile **bu kod düzeltmeleri şimdi yapılabilir**.

### 1. Tarayıcıda anahtar alınamayabilir
- **Yer:** [KeyPickup.cs](HarputKalesindenKacis/Assets/_Project/Scripts/World/KeyPickup.cs), [GuardAI.cs](HarputKalesindenKacis/Assets/_Project/Scripts/Stealth/GuardAI.cs), [PlayerController.cs](HarputKalesindenKacis/Assets/_Project/Scripts/Player/PlayerController.cs)
- **Neden:** Kod `Universal Render Pipeline/Unlit` gölgelendiricisini adıyla arıyor. Projede onu kullanan hiçbir malzeme yok ve "Always Included Shaders" listesinde de değil. Unity kullanılmayan gölgelendiricileri derlemeye koymaz.
- **Sonuç:** Arama boş dönerse hata oluşur:
  - Anahtar "alındı" işaretlenir, efekt hata verir, `CollectKey` hiç çalışmaz. **Kapı açılmaz.**
  - Nöbetçinin görüş konisi kurulamaz, attığın taşı da duymaz.
  - Her adımda toz efekti hata verir.
- **Çözüm:**
  1. `Project Settings > Graphics > Always Included Shaders` listesine `Universal Render Pipeline/Unlit` ekleyin. Ya da bu gölgelendiriciyle bir malzeme yapıp sahnedeki bir nesneye atayın.
  2. `KeyPickup` içinde `CollectKey(keyNumber)` satırını `SpawnGoldBurst` satırının **üstüne** alın. Böylece efekt bozulsa da anahtar alınır.

### 2. Tarayıcıda yazılar görünmeyebilir
- **Yer:** [HudController.cs](HarputKalesindenKacis/Assets/_Project/Scripts/UI/HudController.cs), satır 53-55
- **Neden:** Kod `Resources/Fonts/TurkishUI` yazı tipini arıyor, ama depoda böyle bir dosya ve `Resources` klasörü yok. Yedek olarak bilgisayardaki Segoe UI kullanılıyor. Tarayıcı, bilgisayarın yazı tiplerine erişemez.
- **Çözüm:** Türkçe harfleri olan, lisansı uygun bir yazı tipini (ör. Noto Sans) `Assets/_Project/Resources/Fonts/TurkishUI.ttf` olarak ekleyin. Dosya Fatih'in bilgisayarında varsa GitHub'a göndermeyi unutmuş olabilir.
- **Kontrol:** `ğ ü ş ı ö ç İ` ve `↑ ↓ → ← ◐ ☀ ●` karakterleri görünmeli.

---

## P1: Puanı doğrudan etkileyenler

### 3. Özgün fikir yok (25 puan)
- Şu anki özellikler (görüş konisi, taş atma, saklanma, pelerin) gizlilik oyunlarında yaygın.
- **Öneri:** Çırayla 1122 ile bugün arasında geçiş. 1122'de sağlam olan duvar bugün yıkıktır.
- **En küçük hâli:** Her bölümde `Donem_1122` ve `Donem_Bugun` adlı iki grup, bir tuşla biri açılır diğeri kapanır. Oyuncu duvarın içinde kalacaksa geçişe izin verilmemeli.

### 4. Yön oku yanlış yönü gösteriyor
- **Yer:** `HudController.cs`, satır 191-195
- **Neden:** Ok haritanın sabit yönlerine göre hesaplanıyor. Kamera artık karakterle dönüyor. Oyuncu arkasını dönünce "↑" aslında arkasını gösterir.
- **Çözüm:** Yönü karaktere göre hesaplayın:
  ```csharp
  Vector3 yerel = _cachedPlayer.transform.InverseTransformDirection(d);
  string arrow = Mathf.Abs(yerel.z) >= Mathf.Abs(yerel.x)
      ? (yerel.z >= 0 ? "↑" : "↓")
      : (yerel.x >= 0 ? "→" : "←");
  ```

### 5. Kale İçi'ndeki şalter bulmacası işlemiyor
- **Yer:** [HarputSceneBuilderV2.cs](HarputKalesindenKacis/Assets/_Project/Scripts/Editor/HarputSceneBuilderV2.cs), satır 549-553
- **Neden:** Parmaklık 4,8 birim genişliğinde, avlu 32 birim. İki yanında duvar yok. Oyuncu şaltere dokunmadan yanından geçip kapıya gidebilir.
- **Çözüm:** Parmaklığın iki yanına, dış duvarlara kadar (yaklaşık x = ±2,4 ile ±15,3 arası, z = 26,8) duvar ekleyin.

### 6. Yakalanınca oyun en baştan başlıyor
- **Yer:** [GameManager.cs](HarputKalesindenKacis/Assets/_Project/Scripts/Core/GameManager.cs), `RestartGame`
- **Neden:** Her zaman 1. bölümü açıyor. Surlar'da yakalanan jüri üyesi Zindan'a döner.
- **Çözüm:** Bölüm başındaki süreyi ve anahtar sayısını saklayın, bitiş ekranına **BÖLÜMÜ TEKRARLA** düğmesi ekleyin. Süre bitince oyun baştan başlayabilir.

### 7. Görülünce neredeyse anında kaybediliyor
- **Yer:** `GuardAI.cs`, satır 80 ve 130
- **Neden:** Şüphe yaklaşık **0,83 saniyede**, güneşte **0,57 saniyede** doluyor. Uzaklığın etkisi yok. Oyuncu arkasındaki nöbetçiyi yeni kamerada göremediği için tepki veremez. Kovalama da neredeyse hiç yaşanmaz.
- **Çözüm:** `suspicionFillSpeed` değerini `1.2` yerine `0.5-0.6` deneyin, uzakta daha yavaş dolsun. Kaybetme yalnızca nöbetçi oyuncuya ulaşınca olsun.

### 8. Hikâye ve tarih hataları

| Şu an | Sorun | Yapılacak |
|---|---|---|
| Oyuncu Urfa Kontu, Belek Gazi'den kaçıyor | Kahraman Elazığlı değil | Çıracı Gakko: iftiraya uğrayan Harputlu |
| 1122'de zindanda II. Baudouin var | Nisan 1123'te esir düştü | Yerine başka bir mahkûm koyun |
| README: "Urfa Kontu II. Baudouin" | Urfa Kontu Joscelin'di, Baudouin Kudüs Kralı'ydı | README'yi düzeltin |
| Tulum yazısında "Kaçış Planı (1123)" | Oyun 1122'de geçiyor | Yılı kaldırın veya 1122 yapın |
| 1122'de Eğri Minare var | Minare 1156-1157'de yapıldı | Yalnızca "bugün" görünümünde gösterin |

**Değişecek yerler:** `HudController.cs` satır 216 civarı ve 307, `GameManager.cs` bölüm girişleri, `HarputSceneBuilderV2.cs` (`Player_UrfaKontu`, `NPC_II_Baudouin`, `FiratRaftHint`), `README.md`.

Fırat'ı tulumla geçme bilgisini araştırmada doğrulayamadık. Kaynak bulunmadan sunumda tarihî gerçek gibi anlatmayın.

### 9. Ekran çok karanlık
- Duvar, zemin ve karakter birbirine karışıyor, yarışma projeksiyonunda daha kötü görünür.
- **Çözüm:** [DawnLighting.cs](HarputKalesindenKacis/Assets/_Project/Scripts/World/DawnLighting.cs) içinde ortam ışığını (`ambientLight`) ve `minIntensity` değerini artırın. Işığı yalnızca sahneden değiştirmek işe yaramaz, bu kod her karede üzerine yazıyor.

### 10. Harput ögeleri daha çok dekor (20 puan)
- Kale, Süt Kalesi ve Eğri Minare var, yani zorunlu 3 öge sayısı tutuyor. Ancak puan "Harput'un **oyuna etkisi**" için veriliyor.
- **Çözüm:** Sütlü harçlı taşlar gizli geçidi göstersin, minarenin gölgesi 3. anahtarın yerini işaret etsin.

### 11. Oyun kısa olabilir
- 1. bölüm, harita bilinerek yaklaşık 45 saniyede bitti. Kılavuz yaklaşık 5 dakika istiyor.
- **Çözüm:** Oyunu hiç görmemiş 2-3 kişiye oynatıp süre tutun, sonra bulmaca ekleyin.

---

## P2: Kaliteyi düşürenler

| # | Sorun | Kanıt | Yer | Çözüm |
|---|---|---|---|---|
| 12 | Tehlike çubuğu hep dolu görünür | Risk | `HudController.cs` 291-294 | Resmin `sprite` alanı boş, `Filled` bu yüzden çalışmaz. Sprite atayın veya genişliği değiştirin |
| 13 | Duraklatınca ve bölüm geçince fare kilidi kapanıyor, `A/D` "yana yürü"den "dön"e değişiyor | Kodda kesin | `PlayerController.cs` | Oyuncunun seçimini saklayıp geri yükleyin |
| 14 | Ana menüde `Tab` ve sağ tık yazmıyor | Görüldü | `HudController.cs` 310 | Kontrol metnini güncelleyin |
| 15 | Ses düğmesi boş kutu görünüyor | Görüldü | `HudController.cs` 270 | Emoji yerine "SES" yazın |
| 16 | Taş, nöbetçiyi çoğu zaman hedefe kadar çekmiyor | Kodda kesin | `GuardAI.cs` 63 ve 198 | Nöbetçi yalnızca 1,7 saniye, yaklaşık 5 birim yürüyor; ses 10,5 birimden duyuluyor. Varana kadar yürüsün |
| 17 | Saklanınca kovalanırken bile tam güvendesin | Kodda kesin | `HideSpot.cs` | Mesaj "yakına gelmedikçe" diyor ama böyle bir kontrol yok. Kovalanırken saklanmayı engelleyin |
| 18 | Saklanma yerinden çıkarken fıçıya sıkışma | Risk | `PlayerController.SetHidden` | Oyuncu fıçıların ortasına taşınıyor. Eski konumunu saklayıp oraya döndürün |
| 19 | Kovalayan nöbetçi duvardan geçebilir | Risk | `GuardAI.cs` 238 | Konum doğrudan değişiyor. `CharacterController.Move` kullanın |
| 20 | Görüş konisi yarı saydam değil, düz sarı | Görüldü | `GuardAI.cs` 268-276 | `_SURFACE_TYPE_TRANSPARENT` anahtarını açın |
| 21 | `Shift` ses çıkarmayı etkilemiyor, sadece görülme mesafesini kısaltıyor | Kodda kesin | `GuardAI.cs` 146 | Koşma sesini duyursun ya da metni "Çömel" yapın |
| 22 | Duraklatma ve bitiş ekranında ana menüye dönüş yok | Kodda kesin | `HudController.cs` | Hazır duran `ReturnToMenu` için düğme ekleyin |
| 23 | Fare kilitli değilken taş imlece gidiyor, nişan noktası ortada duruyor | Kodda kesin | `PlayerController.HandleActions` | Kilit kapalıyken nişan noktasını gizleyin |
| 24 | Ses düğmesine basınca taş da atılabilir | Risk | `PlayerController.HandleActions` | İmleç arayüzün üstündeyken taş atmayın |

---

## P3: Zaman kalırsa

- **25.** Yazılar küçük (13-14 punto). Projeksiyon için en az 18 yapın.
- **26.** Müzik 8 saniyelik bir döngü, sıkabilir. Harput ezgisine yakın, telifsiz bir kayıt kullanın.
- **27.** Arayüz her karede sahnede anahtar ve kapı arıyor, pelerin her karede yeniden hesaplanıyor. Zayıf bilgisayarda yavaşlık yapabilir.
- **28.** Tarayıcı kalite ayarı `Mobile`, çizim ölçeği `0.8`. Görüntü bulanık olabilir.
- **29.** `com.unity.ai.assistant` paketi kurulu. Oyun kodunda yapay zekâ bağlantısı bulunmadı, ama jürinin kafası karışmasın diye kullanmıyorsanız kaldırın.

---

## Takım çalışması uyarıları

1. **Sahneler kodla üretiliyor.** `HarputSceneBuilderV2` yeniden çalıştırılırsa sahnede **elle yapılan her şey silinir**. Bölüm değişikliklerini ya hep kodda ya hep sahnede yapın, buna şimdi karar verin.
2. **Aynı sahneyi iki kişi değiştirmesin.** `.unity` dosyalarındaki çakışmayı çözmek çok zor.
3. **Unity'nin kendiliğinden değiştirdiği ayar dosyalarını göndermeyin.** İsmail'in bilgisayarında şu an dört tane var: `UniversalRenderPipelineGlobalSettings`, `EditorBuildSettings`, `ProjectAuditorSettings`, `ShaderGraphSettings`.
4. Gönderi öncesi `git pull`, sonrasında gruba haber.

---

## Önerilen sıra

| Sıra | İsmail | Miraç | Fatih |
|---|---|---|---|
| 1 | Yön oku (4) | Şalter duvarları (5) | Anahtar ve yazı tipi (1, 2) |
| 2 | Bölümü tekrarla (6) | Nöbetçi zorluğu (7) | Işık (9) |
| 3 | Dönem geçişi (3) | Hikâye metinleri (8) | Arayüz (12, 14, 15) |
| 4 | Dönem geçişi (3) | Haritaların "bugün" hâli (3, 10) | Görüş konisi, müzik (20, 26) |
| 5 | **Tarayıcı sürümü ve test** | Baştan sona oynama testi | Sunum |

`HudController.cs` hem 4, hem 8, hem de arayüz işlerinde geçiyor. Bu dosyayı aynı anda tek kişi değiştirsin.

**Saat uyarısı:** Kılavuza göre ilk bağlantı **16:00'da** gönderiliyor. Tarayıcı sürümü en sona kalacaksa "en son", 19:00 değil **16:00 öncesi** demek. İlk derlemenin ne kadar süreceği bilinmiyor, pay bırakın.

---

## Henüz denenmeyenler

- [ ] Kale İçi'ni baştan sona oynamak
- [ ] Surlar'ı oynamak ve oyunu kazanmak
- [ ] Yakalanma, süre bitimi ve kazanma ekranları
- [ ] Yeni sürümde anahtar alma (hata düzeldi mi?)
- [ ] Saklanma yerine girip çıkmak
- [ ] Sesler
- [ ] Tarayıcı sürümü (Chrome)
