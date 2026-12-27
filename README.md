# Eğik Minarenin Gölgesi — Harput Kalesi'nden Kaçış

> **Harput (Süt Kalesi) · Dev Güneş Saati** — Tarayıcıda oynanan, 3 anahtarlı, 4 oynanabilir bölüm ve sinematik finalden oluşan, yaklaşık 5 dakikalık 3D gizlilik/kaçış oyunu.

Harput'un **Eğri Minare**'si kaza eseri eğilmedi — o, yüzlerce yıl önce kurulmuş dev bir güneş saatidir. Yüz yılda bir gelen tek şafakta minarenin gölgesi surlardaki **Kayıp Kapı**'nın kilidine düşer. Zindanda uyanan kaçak olarak 3 anahtarı topla ve gölge kapıdan çekilmeden Süt Kalesi'nden kaç!

---

## Bölümler ve Akış

| Sahne | Bölüm | Amaç |
| :--- | :--- | :--- |
| `00_MainMenu` | **Başlangıç** | Hikâye özeti, kontroller ve oyunu başlatma |
| `01_Zindan` | **1. Zindan** | Hücre kilidini `[E]` ile aç (ya da süt harçlı çatlaktan sız), zindandaki **Kral II. Baudouin**'i dinle ve **1. Anahtar**'ı bul |
| `02_KaleIci` | **2. Kale İçi** | Saat Kulesi şalterini indir, fıçılarda saklan, `[F]` zaman geçitlerini kullan ve Meteris Kapısı için **2. Anahtar**'ı al |
| `03_Surlar` | **3. Surlar** | Dev **Eğri Minare** gölgesi (`SundialShadowBeam`) Kayıp Kapı'dan çekilmeden **3. Anahtar**'ı al. Burç kapısını şalterle aç ya da `[F]` ile yıkık duvardan geç. Muhafızlar burada sese daha duyarlı |
| `04_KaleBahcesi` | **4. Kale Bahçesi** | Üç anahtar cebinde şıngırdarken çit labirentinden `[Shift]` ile sessizce geç. Çeşmenin vanasını açıp sesi gizle ya da süt harçlı çatlaktan sız |
| `05_Final` | **5. Final (sinematik)** | Kaçış, muhafızlar ve Belek Gazi. `Boşluk` ile geçilir |

- **Kazanma:** 3 anahtarı toplayıp gün doğumu sayacı (`05:30`) bitmeden 4. bölümdeki Bahçe Kapısı'na ulaşmak.
- **Kaybetme:** Nöbetçilere yakalanmak *(bölümü tekrarlama imkânıyla)* veya gün doğumu sayacının `00:00`'a düşmesi.

---

## Öne Çıkan Mekanikler & Harput Öğeleri

- **Sürpriz kural, "Kale uyandı" (`GameManager.RaiseAlarm`):** 3. anahtar alınınca boru öter, çanlar çalar. Muhafızların devriyesi %35 hızlanır, kovalamaları da hızlanır. Alarm Kale Bahçesi boyunca sürer.
- **Eğri Minare Güneş Saati (`SundialShadowBeam`):** 3. bölüm ufkunda yer alan Eğri Minare'nin gölgesi süre ilerledikçe Kayıp Kapı üzerinde canlı olarak kayar. Nöbetçiler bu gölgede duran oyuncuyu ancak yakınına gelince fark eder. Minare bir ibadet yeridir: içine girilmez, çevresinde dövüş olmaz.
- **Şıngırdayan Anahtarlar (`FootstepNoiseRadius`):** Toplanan her anahtar koşarken daha uzaktan duyulur; `Shift` ile yavaş yürüyünce ses çıkmaz. Sol alttaki gösterge sesin kaç metreden duyulduğunu yazar. Araya giren duvar sesi azaltır.
- **Bahçe Çeşmesi (`InteractType.FountainValve`):** Vana açılınca su sesi, çeşmenin 10 metre çevresinde şıngırtının duyulduğu uzaklığı yarıya indirir.
- **Yürüyüş Animasyonu (`CharacterAnimator`):** Ayaklar ters kinematikle yere basar, adım sesleri adımlarla eşleşir. Toplanan anahtarlar kaçağın kemerinde sallanır.
- **Zaman Çırası — `1122 ↔ Bugün` (`[F]`, `EraObject`):** Sağlam kale duvarları ile harap olmuş geçitler arasında geçiş yapıp taktiksel kestirmeler açabilirsin.
- **Süt Kalesi Çatlakları (`InteractableProp.MilkPassage`):** Efsaneye göre harcı sütle yoğrulan duvarların zayıf noktalarından `[E]` ile sessizce sız.
- **Şafak & Gölge Gizliliği (`DawnLighting`, `ShadowExposure`):** Süre ilerledikçe gün doğar; gölgelerde görünürlüğün azalırken açık gün ışığında fark edilme riskin artar.
- **Raycast Görüş Konileri (`GuardAI`):** Nöbetçiler devriye gezer, duvarların arkasını göremez, koşma sesine ve atılan taşlara tepki verir.
- **Saklanma Noktaları (`HideSpot`):** Avlu ve koridorlardaki fıçı/siper noktalarına `[E]` ile girip gizlenebilirsin *(kovalanırken önce izini kaybettirmen gerekir)*.
- **Dikkat Dağıtma Taşı (`PlayerController`):** Fare ile hedef alıp **Sol Tık** yaptığında çakıl taşı fırlatır ve yakındaki nöbetçileri o sese çekersin.
- **Keşiş Pelerini (`GameManager`):** Her bölümde tek kullanımlık `[Q]` yeteneğiyle `4.5` saniye boyunca fark edilmeden süzülebilirsin.
- **Eğri Minare & Tarihî Uyum:** Eğri Minare yalnızca ufukta dev güneş saati nirengisidir; ibadet yeri olarak içine girilmez ve dövüş içermez.

---

## Kontroller

| Tuş / Girdi | Eylem |
| :--- | :--- |
| `WASD` / `Ok Tuşları` | Hareket |
| `Shift` | Yavaş ve sessiz yürüyüş (anahtarlar şıngırdamaz) |
| `E` | Etkileşim (kilit aç, şalter indir, saklan/çık, süt çatlağından sız, ipucu oku) |
| `Sol Tık` (Fare) | Hedeflenen noktaya dikkat dağıtıcı çakıl taşı fırlatma |
| `Q` | Keşiş Pelerini (bölüm başı 1 hak, 4.5 sn gizlilik) |
| `F` | Zaman Çırası (`1122` Kale ↔ `Bugün` Harabe geçişi) |
| `Sağ Tık` / `Tab` | Sağ Tık ile etrafa bakma / `Tab` ile fare kilidini açıp kapama |
| `Esc` | Duraklatma menüsü |

---

## Teknik Yapı

- **Motor:** Unity `6000.6.5f1` (`3D URP`)
- **Hedef Platform:** WebGL (Chrome'da kurulumsuz ve üyeliksiz)
- **Çalışma Zamanı Kuralı:** Oyun çalışırken hiçbir dış yapay zekâ API'sine bağlanmaz.

```text
HarputKalesindenKacis/
├── Assets/_Project/
│   ├── Materials/          # Prosedürel/PBR kale, zindan, zırh ve su materyalleri
│   ├── Meshes/             # Dünya ölçekli UV tekrarlı mimari mesh'ler
│   ├── Resources/          # WebGL uyumlu TurkishUI.ttf fontu ve temel materyaller
│   ├── Scenes/             # 00_MainMenu, 01_Zindan, 02_KaleIci, 03_Surlar, 04_KaleBahcesi, 05_Final
│   └── Scripts/
│       ├── Characters/     # HumanoidRigBuilder, CharacterAnimator
│       ├── Core/           # GameManager, GameBootstrap, AudioManager
│       ├── Editor/         # HarputSceneBuilderV2, TextureGenerator
│       ├── Player/         # PlayerController
│       ├── Stealth/        # GuardAI
│       ├── UI/             # HudController
│       └── World/          # DawnLighting, EraObject, ShadowExposure, SundialShadowBeam, CinematicDirector, HideSpot, InteractableProp, KeyPickup, LevelDoor, TorchFlicker, WaterScroller, FlagWave, MenuCameraDrift
├── Packages/
└── ProjectSettings/
```

---

## Projeyi Açma ve Derleme

1. Unity Hub üzerinden **`Unity 6000.6.5f1`** (WebGL Build Support ile) kullanarak `HarputKalesindenKacis/` klasörünü açın.
2. `Assets/_Project/Scenes/00_MainMenu.unity` sahnesini açıp **Play** ile test edin.
3. **WebGL Build:** `File > Build Profiles > WebGL` üzerinden derleyin (build sahneleri `00_MainMenu` → `05_Final` sırasıyla tanımlıdır).

---

## Canlı Demo & Otomatik Yayın

- **Tarayıcıda Oyna:** https://oyun-receli.vercel.app
- **Otomatik Dağıtım:** `main` dalına gelen Unity WebGL değişiklikleri GitHub Actions ([deploy-vercel.yml](.github/workflows/deploy-vercel.yml)) üzerinden otomatik derlenip Vercel'e yayınlanır.
- **Hikâye Dokümanı:** [oyun_hikayesi_ve_ilerleyis.txt](oyun_hikayesi_ve_ilerleyis.txt)
