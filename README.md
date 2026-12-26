# Harput Kalesi'nden Kaçış

> **Yıl 1122 · Harput (Süt Kalesi)** — Tarayıcıda oynanan, 3 bölümlü ve yaklaşık 5 dakikalık 3D gizlilik/kaçış oyunu.

Yıl 1122'de iftiraya uğrayarak Harput Kalesi'nin kaya zindanına atılan Harputlu Çıracı Gakko olarak, gün doğmadan üç anahtarı toplayıp nöbetçilere yakalanmadan kaleden kaçmaya çalışırsın.

---

## Bölümler ve Akış

| Sahne | Bölüm | Amaç |
| :--- | :--- | :--- |
| `00_MainMenu` | **Başlangıç** | Hikâye özeti, kontroller ve oyunu başlatma |
| `01_Zindan` | **1. Zindan** | Hücre kilidini `[E]` ile aç (ya da süt harçlı çatlaktan sız), yaşlı mahkûmu dinle ve **1. Anahtarı** bul |
| `02_KaleIci` | **2. Kale İçi** | Şalteri indir, fıçılarda saklan, `[F]` ile zaman geçitlerini kullan ve Meteris Kapısı için **2. Anahtarı** al |
| `03_Surlar` | **3. Surlar** | Şafak gölgesinde ilerle, `[F]` ile Bugün'de Eğri Minare gölgesini izle, **3. Anahtarı** al ve kapıdan kaç |

- **Kazanma:** 3 anahtarı toplayıp gün doğumu sayacı (`05:30`) bitmeden 3. bölümdeki çıkış kapısına ulaşmak.
- **Kaybetme:** Nöbetçilere yakalanmak *(bölümü tekrarlama imkânıyla)* veya gün doğumu sayacının `00:00`'a düşmesi.

---

## Öne Çıkan Mekanikler & Harput Öğeleri

- **Zaman Çırası — `1122 ↔ Bugün` (`[F]`, `EraObject`):** Çıra ışığında `1122` yılındaki sağlam kale duvarları ile `Bugün` harap olmuş geçitler arasında geçiş yap. Yıkık duvarlardan kestirme aç, yalnızca Bugün'de görünen **Eğri Minare**'nin gölgesinden faydalan!
- **Süt Kalesi Çatlakları (`InteractableProp.MilkPassage`):** Efsaneye göre harcı sütle yoğrulan duvarların zayıf noktalarından `[E]` ile sessizce sız.
- **Şafak & Gölge Gizliliği (`DawnLighting`, `ShadowExposure`):** Süre ilerledikçe gün doğar; gölgelerde görünürlüğün azalırken açık gün ışığında fark edilme riskin artar.
- **Raycast Görüş Konileri (`GuardAI`):** Nöbetçiler devriye gezer, duvarların arkasını göremez, koşma sesine ve atılan taşlara tepki verir.
- **Saklanma Noktaları (`HideSpot`):** Avlu ve koridorlardaki fıçı/siper noktalarına `[E]` ile girip gizlenebilirsin *(kovalanırken önce izini kaybettirmen gerekir)*.
- **Dikkat Dağıtma Taşı (`PlayerController`):** Fare ile hedef alıp **Sol Tık** yaptığında çakıl taşı fırlatır ve yakındaki nöbetçileri o sese çekersin.
- **Keşiş Pelerini (`GameManager`):** Her bölümde tek kullanımlık `[Q]` yeteneğiyle `4.5` saniye boyunca fark edilmeden süzülebilirsin.
- **Eğri Minare & Tarihî Uyum:** 1156–1157'de inşa edilen Eğri Minare yalnızca `Bugün` zaman katmanında belirir; ibadet yeri olarak içine girilmez ve dövüş içermez.

---

## Kontroller

| Tuş / Girdi | Eylem |
| :--- | :--- |
| `WASD` / `Ok Tuşları` | Hareket |
| `Shift` | Çömelme & Sessiz yürüyüş (ayak sesi çıkmaz) |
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
│   ├── Scenes/             # 00_MainMenu, 01_Zindan, 02_KaleIci, 03_Surlar
│   └── Scripts/
│       ├── Characters/     # HumanoidRigBuilder, CharacterAnimator
│       ├── Core/           # GameManager, GameBootstrap, AudioManager
│       ├── Editor/         # HarputSceneBuilderV2, TextureGenerator
│       ├── Player/         # PlayerController
│       ├── Stealth/        # GuardAI
│       ├── UI/             # HudController
│       └── World/          # DawnLighting, EraObject, ShadowExposure, HideSpot, InteractableProp, KeyPickup, LevelDoor, TorchFlicker, WaterScroller, FlagWave, MenuCameraDrift
├── Packages/
└── ProjectSettings/
```

---

## Projeyi Açma ve Derleme

1. Unity Hub üzerinden **`Unity 6000.6.5f1`** (WebGL Build Support ile) kullanarak `HarputKalesindenKacis/` klasörünü açın.
2. `Assets/_Project/Scenes/00_MainMenu.unity` sahnesini açıp **Play** ile test edin.
3. **WebGL Build:** `File > Build Profiles > WebGL` üzerinden derleyin (build sahneleri `00_MainMenu` → `03_Surlar` sırasıyla tanımlıdır).

---

## Belgeler

- [Yarışmacı El Kılavuzu](Harput_Kalesinden_Kacis_-_El_Kilavuzu.pdf)
