# Eğri Minare'nin Gölgesi — Harput Kalesi'nden Kaçış

> **Harput (Süt Kalesi) · Dev Güneş Saati** — Tarayıcıda oynanan, 3 bölümlü ve yaklaşık 5 dakikalık 3D gizlilik/kaçış oyunu.

Harput'un **Eğri Minare**'si kaza eseri eğilmedi — o, yüzlerce yıl önce kurulmuş dev bir güneş saatidir. Yüz yılda bir gelen tek şafakta minarenin gölgesi surlardaki **Kayıp Kapı**'nın kilidine düşer. Zindanda uyanan kaçak olarak 3 pirinç güneş saati dişlisini (3 anahtarı) topla ve gölge kapıdan çekilmeden Süt Kalesi'nden kaç!

---

## Bölümler ve Akış

| Sahne | Bölüm | Amaç |
| :--- | :--- | :--- |
| `00_MainMenu` | **Başlangıç** | Hikâye özeti, kontroller ve oyunu başlatma |
| `01_Zindan` | **1. Zindan** | Hücre kilidini `[E]` ile aç (ya da süt harçlı çatlaktan sız), **Yaşlı Usta**'yı dinle ve **1. Pirinç Dişli**'yi bul |
| `02_KaleIci` | **2. Kale İçi** | Saat Kulesi şalterini indir, fıçılarda saklan, `[F]` zaman geçitlerini kullan ve Meteris Kapısı için **2. Pirinç Dişli**'yi al |
| `03_Surlar` | **3. Surlar** | Dev **Eğri Minare** gölgesi (`SundialShadowBeam`) Kayıp Kapı'dan çekilmeden **3. Pirinç Dişli**'yi al ve kaç |

- **Kazanma:** 3 anahtarı toplayıp gün doğumu sayacı (`05:30`) bitmeden 3. bölümdeki çıkış kapısına ulaşmak.
- **Kaybetme:** Nöbetçilere yakalanmak *(bölümü tekrarlama imkânıyla)* veya gün doğumu sayacının `00:00`'a düşmesi.

---

## Öne Çıkan Mekanikler & Harput Öğeleri

- **Eğri Minare Güneş Saati (`SundialShadowBeam`):** 3. bölüm ufkunda yer alan Eğri Minare'nin gölgesi süre ilerledikçe Kayıp Kapı üzerinde canlı olarak kayar; ibadet yeri olarak içine girilmez ve dövüş içermez.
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
│       └── World/          # DawnLighting, EraObject, ShadowExposure, SundialShadowBeam, HideSpot, InteractableProp, KeyPickup, LevelDoor, TorchFlicker, WaterScroller, FlagWave, MenuCameraDrift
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
