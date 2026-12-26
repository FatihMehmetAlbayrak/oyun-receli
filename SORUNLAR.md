# Harput Kalesi'nden Kaçış: Sorunlar ve Eksikler

**Tarih:** 26.12.2026
**İncelenen sürüm:** `ozellik/bahce-final-singirti` dalı, yeni karakterler ve harita düzeniyle

**P0** teslimi engeller, **P1** puanı etkiler, **P2** kaliteyi düşürür, **P3** zaman kalırsa.

---

## 1. Açık sorunlar

### P0: Teslimi engelleyenler

| # | Sorun | Yapılacak |
|---|---|---|
| 1 | Oyunun internet bağlantısı yok. Kılavuz, oyunun Chrome'da bağlantıyla açılmasını istiyor | Web derlemesini itch.io'ya veya GitHub Pages'e yükleyin, gizli pencerede açıp deneyin |
| 2 | Oyun insan eliyle baştan sona bitirilmedi | Üç kişi de birer kez bitirsin |

### P1: Puanı etkileyenler

| # | Sorun | Yapılacak |
|---|---|---|
| 3 | Toplam süre ölçülmedi. Hedef yaklaşık 5 dakika, sayaç 5:30 | Oyunu ilk kez gören biriyle ölçün. Yetişmiyorsa `GameManager.totalDurationSeconds` değerini artırın |
| 4 | Sürpriz kural (10 puan) oyunda yok | Kuralı okuyup hangi mekanikle karşılanacağına karar verin |
| 5 | `[F]` ile "Bugün"e geçince 1122'nin muhafızları yerinde kalıyor. Jüri bunu tutarsız bulabilir | "Bugün"de muhafızları soluk gölge gibi gösterin ya da bir cümleyle açıklayın |
| 6 | Zaman geçişinin bedeli yok. Her bölümde en kısa yol `[F]` oluyor, şalter ikinci planda kalıyor | Bölüm başına kullanım hakkı ya da kısa bir süre sınırı koyun |
| 7 | Eğri Minare 1156-1157'de yapıldı, oyun 1122'de geçiyor | Sunumda "kurgu" olduğunu söyleyin ya da menüye bir cümle ekleyin |

### P2: Kaliteyi düşürenler

| # | Sorun | Yer |
|---|---|---|
| 8 | Yön göstergesi hedefi kuş uçuşu gösteriyor, bazen duvara yönlendiriyor | `HudController.UpdateCompass` |
| 9 | Oyun alanı 960x600. Dar tarayıcı pencerelerinde taşıyor | WebGL şablonu |
| 10 | Web sürümü `0.8` çizim ölçeğiyle çalışıyor, görüntü biraz bulanık | `Mobile_RPAsset` |
| 11 | Gökyüzü tek renk | `DawnLighting` |
| 12 | Gün ışığı riski yalnızca Surlar'da çalışıyor | `ShadowExposure.activeOnThisLevel` |
| 13 | Muhafızlar yol bulma kullanmıyor, duvar boyunca kayıyor. Köşelerde takılabilirler | `GuardAI.MoveTowardWithAvoidance` |
| 14 | Yazılar küçük, projeksiyonda zor okunabilir | `HudController` |
| 15 | Sesler kodla üretiliyor ve henüz dinlenerek kontrol edilmedi | `AudioManager` |

### P3: Zaman kalırsa

- **16.** Müzik kısa bir döngü, tekrar ettiği fark edilebilir.
- **17.** `com.unity.ai.assistant` paketi projede duruyor. Oyun kullanmıyor, kaldırılabilir.
- **18.** `Assets/_Project/Meshes` içinde artık kullanılmayan eski parçalar var. Oyunu bozmaz.

---

## 2. Bu sürümde düzeltilenler

**Karakterler**
- Kaçak, muhafız, Belek Gazi ve Kral II. Baudouin (eski Yaşlı Usta) yeniden tasarlandı: kukuleta ve pelerin, pullu zırh, sivri miğfer, sarık, mızrak ve sekiz köşeli yıldızlı kalkan.
- Toplanan anahtarlar kaçağın kemerinde görünüyor ve koşarken sallanıyor.

**Animasyonlar**
- Yürüme, koşma, sinsi yürüme, geri yürüme, taş atma, uzanma, kovalama ve teslim olma baştan yazıldı.
- Ayaklar yere basıyor. Koşarken ayak kayması kare başına en fazla 3 cm.
- Adım sesleri adımlarla eşleşiyor.

**Az kullanılan mekanikler**

| Mekanik | Önce | Şimdi |
|---|---|---|
| Eğri Minare'nin gölgesi | Yalnızca görüntü | İçinde duran oyuncu daha zor görülüyor |
| Şalter | Zindan ve Kale İçi | Surlar'daki burç kapısı ve bahçedeki çeşme de |
| Süt harçlı çatlak | Zindan ve Kale İçi | Bahçede de |
| Ses gizleme | Yok | Çeşme açılınca yanında şıngırtı yarı mesafeden duyuluyor |

**Harita düzeni**
- Zindan iki salona bölündü. Anahtar ayrı bir odada, `[F]` kestirmesi artık gerçekten yol açıyor.
- Surlar'a burç kapısı eklendi. Şalterle veya `[F]` ile geçiliyor.
- Ufuktaki düz tuğla duvarların yerine tepeler geldi.

---

## 3. Yapılan denemeler

| Deneme | Sonuç |
|---|---|
| Haritaların bitirilebilirliği (yol hesabıyla) | Dört bölümde de anahtara ve kapıya ulaşılıyor |
| Muhafız yolları | Engele takılan yol yok |
| Sahne geçişleri, yakalanma, tekrar, sinematik, kazanma | Çalışıyor. Geçişler kodla yapıldı |
| Surlar şalteri, minare gölgesi, çeşme, bahçedeki çatlak | Çalışıyor |
| Tarayıcı derlemesi | Hatasız. Zindan'ın başı gerçek tuşlarla denendi: hücre kilidi, koşma, sessiz yürüyüş |
| Kale İçi, Surlar ve bahçenin elle oynanması | **Yapılmadı** |
| Seslerin dinlenmesi | **Yapılmadı** |
| Toplam oyun süresi | **Ölçülmedi** |

---

## 4. Geliştirme uyarıları

1. Sahneler kodla üretiliyor. `Harput > Rebuild All Scenes V2` çalışınca sahnede elle yapılan değişiklikler silinir. Kalıcı değişikliği `HarputSceneBuilderV2.cs` içinde yapın.
2. Aynı `.unity` dosyasını iki kişi aynı anda değiştirmesin, çakışmayı çözmek zor olur.
3. Unity'nin kendiliğinden değiştirdiği `UniversalRenderPipelineGlobalSettings`, `ProjectAuditorSettings`, `ShaderGraphSettings` ve `_Recovery` dosyalarını göndermeyin.
