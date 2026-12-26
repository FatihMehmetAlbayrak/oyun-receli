using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HarputEscape
{
    public class HudController : MonoBehaviour
    {
        public static HudController Instance { get; private set; }

        private Font _font;
        private Sprite _whiteSprite;
        private Canvas _canvas;

        private GameObject _hudRoot;
        private Text _levelText;
        private Text _keysText;
        private Text _timerText;
        private Text _cloakText;
        private Text _stoneText;
        private Text _eraText;
        private Text _muteBtnText;
        private Text _menuMuteBtnText;
        private Text _sunBadge;
        private Text _compassText;
        private Text _noiseText;
        private GameObject _crosshair;

        private GameObject _alertRoot;
        private Image _alertFill;
        private Image _vignette;
        private Image _fadeOverlay;

        private GameObject _promptRoot;
        private Text _promptText;

        private GameObject _bannerRoot;
        private Text _bannerText;
        private float _bannerTimer;

        private GameObject _menuOverlay;
        private GameObject _controlsModal;
        private GameObject _pauseOverlay;
        private GameObject _endOverlay;
        private Text _endTitle;
        private Text _endSubtitle;
        private GameObject _btnRetryLevel;

        private PlayerController _cachedPlayer;
        private KeyPickup _cachedKey;
        private LevelDoor _cachedDoor;
        private float _targetSearchCooldown;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _font = Resources.Load<Font>("Fonts/TurkishUI");
            if (_font == null) _font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "Tahoma" }, 18);
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));

            SceneManager.sceneLoaded += HandleSceneLoaded;
            BuildUI();
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += RefreshOverlays;
                GameManager.Instance.OnBannerRequested += ShowBanner;
            }
            RefreshOverlays();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= RefreshOverlays;
                GameManager.Instance.OnBannerRequested -= ShowBanner;
            }
        }

        private void HandleSceneLoaded(Scene s, LoadSceneMode m)
        {
            _cachedPlayer = null;
            _cachedKey = null;
            _cachedDoor = null;
            _targetSearchCooldown = 0f;
        }

        private void ShowBanner(string msg, float dur)
        {
            if (_bannerRoot == null || _bannerText == null) return;
            _bannerText.text = msg;
            _bannerTimer = dur;
            _bannerRoot.SetActive(true);
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (_fadeOverlay != null)
                _fadeOverlay.color = new Color(0f, 0f, 0f, gm.FadeAlpha);

            if (_hudRoot.activeSelf)
            {
                _levelText.text = gm.CurrentLevelName;
                _keysText.text = $"Anahtar: {gm.KeysCollected}/{gm.totalKeysRequired}" + (gm.IsAlarm ? "  ALARM!" : "");
                _keysText.color = gm.IsAlarm ? Color.Lerp(new Color(1f, 0.30f, 0.24f), new Color(0.98f, 0.85f, 0.45f), Mathf.PingPong(Time.time * 1.6f, 1f)) : new Color(0.98f, 0.85f, 0.45f);

                int sec = Mathf.CeilToInt(gm.RemainingTime);
                _timerText.text = $"Gölge Süresi: {sec / 60:00}:{sec % 60:00}";
                _timerText.color = sec <= 50 ? new Color(1f, 0.35f, 0.3f) : new Color(0.98f, 0.85f, 0.45f);

                _cloakText.text = gm.IsCloaked
                    ? $"[Q] Pelerin: {gm.CloakRemaining:0.0}s"
                    : gm.CloakCharges > 0 ? "[Q] Pelerin: Hazır" : "[Q] Pelerin: Bitti";
                _cloakText.color = gm.IsCloaked
                    ? new Color(0.45f, 0.85f, 1f)
                    : gm.CloakCharges > 0 ? new Color(0.92f, 0.95f, 0.99f) : new Color(0.58f, 0.62f, 0.68f);

                _stoneText.text = gm.CanThrowStone
                    ? "[Sol Tık] Taş: Hazır"
                    : $"[Sol Tık] Taş: {gm.StoneCooldownRemaining:0.0}s";

                if (_eraText != null)
                {
                    _eraText.text = gm.IsEraToday ? "[F] BUGÜN (Harabe)" : "[F] 1122 (Kale)";
                    _eraText.color = gm.IsEraToday ? new Color(0.55f, 0.88f, 1f) : new Color(0.98f, 0.84f, 0.48f);
                }

                if (_sunBadge != null)
                {
                    if (gm.IsPlayerHidden)
                    {
                        _sunBadge.text = "[GİZLİ]";
                        _sunBadge.color = new Color(0.40f, 0.92f, 0.60f);
                    }
                    else if (gm.IsPlayerInSunlight)
                    {
                        _sunBadge.text = "[GÜN IŞIĞI +Risk]";
                        _sunBadge.color = new Color(1.0f, 0.64f, 0.22f);
                    }
                    else
                    {
                        _sunBadge.text = gm.IsInMinareShadow ? "[MİNARE GÖLGESİ]" : "[GÖLGEDE]";
                        _sunBadge.color = new Color(0.76f, 0.84f, 0.98f);
                    }
                }

                if (_crosshair != null)
                {
                    bool locked = Cursor.lockState == CursorLockMode.Locked && gm.State == GameState.Playing;
                    if (_crosshair.activeSelf != locked)
                        _crosshair.SetActive(locked);
                }

                if (_noiseText != null)
                {
                    bool noisy = gm.NoiseRadius > 0.5f;
                    _noiseText.text = !noisy ? "SES: SESSİZ" : gm.KeysCollected > 0 ? $"SES: ŞINGIRTI! ({gm.NoiseRadius:0} m)" : $"SES: AYAK SESİ ({gm.NoiseRadius:0} m)";
                    _noiseText.color = noisy ? new Color(1f, 0.62f, 0.24f) : new Color(0.48f, 0.92f, 0.62f);
                }

                float alert = gm.MaxAlertLevel;
                _alertRoot.SetActive(alert > 0.08f);
                if (_alertRoot.activeSelf)
                {
                    _alertFill.fillAmount = Mathf.Clamp01(alert);
                    _alertFill.color = Color.Lerp(new Color(1f, 0.72f, 0.16f), new Color(0.95f, 0.18f, 0.18f), alert);
                }

                if (_vignette != null)
                {
                    if (alert > 0.1f)
                        _vignette.color = new Color(0.75f, 0.08f, 0.06f, Mathf.Clamp01(alert * 0.42f));
                    else if (gm.IsEraToday)
                        _vignette.color = new Color(0.08f, 0.18f, 0.30f, 0.16f);
                    else if (gm.IsPlayerHidden || gm.IsCloaked)
                        _vignette.color = new Color(0.05f, 0.16f, 0.22f, 0.28f);
                    else if (gm.IsAlarm) // red pulse in time with the bells
                        _vignette.color = new Color(0.75f, 0.08f, 0.04f, 0.03f + 0.09f * Mathf.Pow(1f - Mathf.Repeat(Time.time / 0.75f, 1f), 2f));
                    else
                        _vignette.color = new Color(0f, 0f, 0f, 0f);
                }

                bool hasPrompt = !string.IsNullOrEmpty(gm.ActiveInteractPrompt);
                _promptRoot.SetActive(hasPrompt);
                if (hasPrompt) _promptText.text = gm.ActiveInteractPrompt;

                UpdateCompass();
            }

            if (_bannerRoot.activeSelf)
            {
                _bannerTimer -= Time.unscaledDeltaTime;
                if (_bannerTimer <= 0f) _bannerRoot.SetActive(false);
            }
        }

        private void UpdateCompass()
        {
            if (_compassText == null) return;
            if (_cachedPlayer == null) _cachedPlayer = FindAnyObjectByType<PlayerController>();
            if (_cachedPlayer == null) { _compassText.text = ""; return; }

            if (_cachedKey == null && _cachedDoor == null)
            {
                _targetSearchCooldown -= Time.unscaledDeltaTime;
                if (_targetSearchCooldown <= 0f)
                {
                    _targetSearchCooldown = 0.4f;
                    _cachedKey = FindAnyObjectByType<KeyPickup>();
                    if (_cachedKey == null)
                        _cachedDoor = FindAnyObjectByType<LevelDoor>();
                }
            }

            Transform target = null;
            string label = "";
            if (_cachedKey != null)
            {
                target = _cachedKey.transform;
                label = $"{_cachedKey.keyNumber}. Anahtar";
            }
            else if (_cachedDoor != null)
            {
                target = _cachedDoor.transform;
                label = "Kapı";
            }

            if (target == null) { _compassText.text = ""; return; }

            Vector3 d = target.position - _cachedPlayer.Position;
            d.y = 0f;
            float dist = d.magnitude;

            // Compute direction relative to the player's current facing!
            Vector3 localDir = _cachedPlayer.transform.InverseTransformDirection(d);
            string dirLabel;
            if (Mathf.Abs(localDir.z) >= Mathf.Abs(localDir.x))
                dirLabel = localDir.z >= 0f ? "İLERİ" : "GERİ";
            else
                dirLabel = localDir.x >= 0f ? "SAĞ" : "SOL";

            _compassText.text = $"[{dirLabel}] {label}: {dist:0}m";
        }

        private void RefreshOverlays()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            _cachedPlayer = null;
            _cachedKey = null;
            _cachedDoor = null;

            _menuOverlay.SetActive(gm.State == GameState.Menu);
            if (_controlsModal != null && gm.State != GameState.Menu)
                _controlsModal.SetActive(false);

            _hudRoot.SetActive(gm.State == GameState.Playing || gm.State == GameState.Paused);
            _pauseOverlay.SetActive(gm.State == GameState.Paused);
            _endOverlay.SetActive(gm.State == GameState.Won || gm.State == GameState.Lost);

            if (_vignette != null && gm.State != GameState.Playing)
                _vignette.color = Color.clear;

            if (_btnRetryLevel != null)
                _btnRetryLevel.SetActive(gm.CanRetryLevel);

            if (gm.State == GameState.Won)
            {
                int elapsed = Mathf.RoundToInt(gm.totalDurationSeconds - gm.RemainingTime);
                _endTitle.text = "GÖLGE ÇEKİLMEDEN KAÇTIN!";
                _endTitle.color = new Color(0.38f, 0.95f, 0.55f);
                _endSubtitle.text =
                    $"3 anahtarla Eğri Minare'nin şafak gölgesinde Kayıp Kapı'yı açtın!\n" +
                    $"Harput'un sırrı bir yüz yıl daha kapandı.\n" +
                    $"Süre: {elapsed / 60:00}:{elapsed % 60:00}  •  Atılan taş: {gm.StonesThrownCount}  •  Pelerin: {gm.CloaksUsedCount}  •  Zirve risk: %{(int)(gm.PeakAlertEver * 100)}";
            }
            else if (gm.State == GameState.Lost)
            {
                _endTitle.text = "KAÇAMADIN!";
                _endTitle.color = new Color(1f, 0.35f, 0.32f);
                _endSubtitle.text =
                    $"{gm.LossReason}\nToplanan anahtar: {gm.KeysCollected}/{gm.totalKeysRequired}  •  Atılan taş: {gm.StonesThrownCount}";
            }

            SyncMuteLabels();
        }

        private void SyncMuteLabels()
        {
            bool muted = AudioManager.Instance != null && AudioManager.Instance.IsMuted;
            if (_muteBtnText != null) _muteBtnText.text = muted ? "SES: KAPALI" : "SES: AÇIK";
            if (_menuMuteBtnText != null) _menuMuteBtnText.text = muted ? "SES: KAPALI" : "SES: AÇIK";
        }

        private void ToggleMuteFromUI()
        {
            AudioManager.Instance?.ToggleMute();
            SyncMuteLabels();
        }

        private void BuildUI()
        {
            var canvasGo = new GameObject("GameCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(transform, false);
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            // Screen edge danger/hide vignette (non-blocking)
            var vigGo = CreatePanel(canvasGo.transform, "Vignette", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));
            _vignette = vigGo.GetComponent<Image>();
            _vignette.raycastTarget = false;

            // ==================== IN-GAME HUD ====================
            _hudRoot = CreatePanel(canvasGo.transform, "HUD", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));
            _hudRoot.GetComponent<Image>().raycastTarget = false;

            var topBar = CreateFramedPanel(_hudRoot.transform, "TopBar",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -72f), Vector2.zero,
                new Color(0.05f, 0.08f, 0.16f, 0.90f), new Color(0.86f, 0.60f, 0.20f, 0.45f));

            _levelText = CreateText(topBar.transform, "1. Zindan", 20, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.46f), new Vector2(0.19f, 1f), new Vector2(16, 0), Vector2.zero, new Color(0.97f, 0.95f, 0.90f));
            _sunBadge = CreateText(topBar.transform, "[GÖLGEDE]", 15, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(0.19f, 0.48f), new Vector2(16, 2), Vector2.zero, new Color(0.76f, 0.84f, 0.98f));

            _keysText = CreateText(topBar.transform, "Anahtar: 0/3", 19, TextAnchor.MiddleCenter,
                new Vector2(0.19f, 0.46f), new Vector2(0.38f, 1f), Vector2.zero, Vector2.zero, new Color(1f, 0.86f, 0.34f));
            _compassText = CreateText(topBar.transform, "", 16, TextAnchor.MiddleCenter,
                new Vector2(0.19f, 0f), new Vector2(0.38f, 0.48f), Vector2.zero, Vector2.zero, new Color(0.96f, 0.92f, 0.74f));

            _timerText = CreateText(topBar.transform, "Gün Doğumu: 05:30", 21, TextAnchor.MiddleCenter,
                new Vector2(0.38f, 0.46f), new Vector2(0.61f, 1f), Vector2.zero, Vector2.zero, new Color(0.98f, 0.85f, 0.45f));
            _eraText = CreateText(topBar.transform, "[F] 1122 (Kale)", 16, TextAnchor.MiddleCenter,
                new Vector2(0.38f, 0f), new Vector2(0.61f, 0.48f), Vector2.zero, Vector2.zero, new Color(0.98f, 0.84f, 0.48f));

            _cloakText = CreateText(topBar.transform, "[Q] Pelerin: Hazır", 16, TextAnchor.MiddleRight,
                new Vector2(0.61f, 0.48f), new Vector2(0.84f, 1f), Vector2.zero, new Vector2(-10, -2), Color.white);
            _stoneText = CreateText(topBar.transform, "[Sol Tık] Taş: Hazır", 16, TextAnchor.MiddleRight,
                new Vector2(0.61f, 0f), new Vector2(0.84f, 0.50f), Vector2.zero, new Vector2(-10, 2), new Color(0.86f, 0.88f, 0.94f));

            var muteBtn = CreateButton(_hudRoot.transform, "SES: AÇIK",
                new Vector2(0.835f, 0.915f), new Vector2(0.912f, 0.985f),
                new Color(0.14f, 0.20f, 0.34f), ToggleMuteFromUI, 14);
            _muteBtnText = muteBtn.GetComponentInChildren<Text>();

            CreateButton(_hudRoot.transform, "DURAKLAT",
                new Vector2(0.917f, 0.915f), new Vector2(0.992f, 0.985f),
                new Color(0.24f, 0.18f, 0.16f), () => GameManager.Instance?.TogglePause(), 13);

            var bottomHint = CreatePanel(_hudRoot.transform, "ControlsBar",
                new Vector2(0.03f, 0.01f), new Vector2(0.97f, 0.065f), Vector2.zero, Vector2.zero, new Color(0.04f, 0.07f, 0.14f, 0.78f));
            bottomHint.GetComponent<Image>().raycastTarget = false;
            CreateText(bottomHint.transform,
                "WASD: Hareket  •  Shift: Yavaş/Sessiz  •  E: Etkileşim/Saklan  •  Sol Tık: Taş  •  Q: Pelerin  •  F: Zaman (1122/Bugün)  •  Sağ Tık: Bak  •  Tab: Fare Kilidi",
                15, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0), new Color(0.95f, 0.93f, 0.86f, 0.92f));

            // Noise meter: tells the player whether the keys can be heard
            var noisePanel = CreateFramedPanel(_hudRoot.transform, "NoiseMeter",
                new Vector2(0.03f, 0.08f), new Vector2(0.25f, 0.135f), Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.08f, 0.16f, 0.88f), new Color(0.86f, 0.60f, 0.20f, 0.45f));
            noisePanel.GetComponent<Image>().raycastTarget = false;
            _noiseText = CreateText(noisePanel.transform, "SES: SESSİZ", 17, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.48f, 0.92f, 0.62f));

            // Center Crosshair (only visible while cursor is locked!)
            _crosshair = CreatePanel(_hudRoot.transform, "Crosshair",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-4f, -4f), new Vector2(4f, 4f), new Color(1f, 0.96f, 0.82f, 0.82f));
            _crosshair.GetComponent<Image>().raycastTarget = false;
            _crosshair.SetActive(false);

            // Interaction prompt pill
            _promptRoot = CreateFramedPanel(_hudRoot.transform, "InteractPrompt",
                new Vector2(0.32f, 0.17f), new Vector2(0.68f, 0.245f), Vector2.zero, Vector2.zero,
                new Color(0.06f, 0.09f, 0.18f, 0.92f), new Color(0.95f, 0.72f, 0.22f, 0.85f));
            _promptText = CreateText(_promptRoot.transform, "[E] İncele", 19, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1f, 0.92f, 0.52f));
            _promptRoot.SetActive(false);

            // Alert bar (sprite assigned so Image.Type.Filled works reliably!)
            _alertRoot = CreateFramedPanel(_hudRoot.transform, "AlertBar",
                new Vector2(0.34f, 0.095f), new Vector2(0.66f, 0.148f), Vector2.zero, Vector2.zero,
                new Color(0.14f, 0.07f, 0.08f, 0.90f), new Color(0.95f, 0.35f, 0.25f, 0.80f));
            var fillGo = CreatePanel(_alertRoot.transform, "Fill", Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4), new Color(1f, 0.72f, 0.16f));
            _alertFill = fillGo.GetComponent<Image>();
            _alertFill.sprite = _whiteSprite;
            _alertFill.type = Image.Type.Filled;
            _alertFill.fillMethod = Image.FillMethod.Horizontal;
            _alertFill.fillAmount = 0f;
            CreateText(_alertRoot.transform, "TEHLİKE!", 16, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
            _alertRoot.SetActive(false);

            // Toast banner
            _bannerRoot = CreateFramedPanel(_hudRoot.transform, "Banner",
                new Vector2(0.10f, 0.78f), new Vector2(0.90f, 0.88f), Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.08f, 0.16f, 0.92f), new Color(0.92f, 0.68f, 0.24f, 0.75f));
            _bannerText = CreateText(_bannerRoot.transform, "", 19, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(18, 4), new Vector2(-18, -4), new Color(0.99f, 0.95f, 0.82f));
            _bannerRoot.SetActive(false);

            // ==================== MAIN MENU (01_giris_ekrani_konsept + resmi hikâye) ====================
            _menuOverlay = CreatePanel(canvasGo.transform, "MainMenu", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.04f, 0.09f, 0.25f));

            var leftCard = CreateFramedPanel(_menuOverlay.transform, "MenuCard",
                new Vector2(0.035f, 0.10f), new Vector2(0.45f, 0.90f), Vector2.zero, Vector2.zero,
                new Color(0.04f, 0.07f, 0.16f, 0.94f), new Color(0.92f, 0.66f, 0.22f, 0.90f));

            CreateText(leftCard.transform, "EĞİK MİNARENİN\nGÖLGESİ", 36, TextAnchor.MiddleLeft,
                new Vector2(0.08f, 0.68f), new Vector2(0.94f, 0.93f), Vector2.zero, Vector2.zero, new Color(1f, 0.84f, 0.38f));
            CreateText(leftCard.transform, "HARPUT KALESİ'NDEN KAÇIŞ  •  SÜT KALESİ", 15, TextAnchor.MiddleLeft,
                new Vector2(0.08f, 0.59f), new Vector2(0.94f, 0.67f), Vector2.zero, Vector2.zero, new Color(0.86f, 0.78f, 0.58f));
            CreateText(leftCard.transform,
                "Eğri Minare kaza eseri eğilmedi — dev bir güneş saatidir. Yüz yılda bir bu şafakta gölgesi Kayıp Kapı'ya düşer. 3 anahtarı topla, gölge çekilmeden kaç!",
                16, TextAnchor.UpperLeft,
                new Vector2(0.08f, 0.37f), new Vector2(0.94f, 0.58f), Vector2.zero, Vector2.zero, new Color(0.93f, 0.94f, 0.97f));

            CreateButton(leftCard.transform, "OYNA",
                new Vector2(0.08f, 0.22f), new Vector2(0.92f, 0.34f),
                new Color(0.84f, 0.50f, 0.12f), () => GameManager.Instance?.StartGame(), 24);

            CreateButton(leftCard.transform, "KONTROLLER",
                new Vector2(0.08f, 0.08f), new Vector2(0.48f, 0.18f),
                new Color(0.14f, 0.20f, 0.34f), () =>
                {
                    if (_controlsModal != null) _controlsModal.SetActive(!_controlsModal.activeSelf);
                }, 17);

            var menuMute = CreateButton(leftCard.transform, "SES: AÇIK",
                new Vector2(0.52f, 0.08f), new Vector2(0.92f, 0.18f),
                new Color(0.14f, 0.20f, 0.34f), ToggleMuteFromUI, 17);
            _menuMuteBtnText = menuMute.GetComponentInChildren<Text>();

            _controlsModal = CreateFramedPanel(_menuOverlay.transform, "ControlsModal",
                new Vector2(0.55f, 0.22f), new Vector2(0.95f, 0.78f), Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.08f, 0.16f, 0.93f), new Color(0.92f, 0.66f, 0.22f, 0.85f));
            CreateText(_controlsModal.transform, "KONTROLLER & HARPUT MEKANİKLERİ", 20, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.80f), new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero, new Color(1f, 0.84f, 0.38f));
            CreateText(_controlsModal.transform,
                "• WASD / Oklar: Hareket ve dönüş\n" +
                "• Shift: Yavaş ve sessiz yürü (cepteki anahtarlar şıngırdamaz)\n" +
                "• E: Kilit aç, şalter indir, fıçılarda saklan, süt geçidinden sız\n" +
                "• Sol Tık: Çakıl taşı fırlat (nöbetçiyi o sese çek)\n" +
                "• Q: Keşiş Pelerini (bölüm başı 1 hak, 4.5 sn görünmezlik)\n" +
                "• F: Zaman Çırası (1122 Kale ↔ Bugün Harabe duvarları)\n" +
                "• Sağ Tık: Etrafa bak  |  Tab: Fare kilidini aç/kapat",
                16, TextAnchor.UpperLeft,
                new Vector2(0.07f, 0.16f), new Vector2(0.93f, 0.78f), Vector2.zero, Vector2.zero, new Color(0.93f, 0.94f, 0.97f));
            CreateButton(_controlsModal.transform, "KAPAT",
                new Vector2(0.32f, 0.05f), new Vector2(0.68f, 0.15f),
                new Color(0.76f, 0.44f, 0.12f), () => _controlsModal.SetActive(false), 16);
            _controlsModal.SetActive(false);

            // ==================== PAUSE OVERLAY ====================
            _pauseOverlay = CreatePanel(canvasGo.transform, "PauseOverlay", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.06f, 0.12f, 0.82f));
            var pauseCard = CreateFramedPanel(_pauseOverlay.transform, "PauseCard",
                new Vector2(0.32f, 0.20f), new Vector2(0.68f, 0.82f), Vector2.zero, Vector2.zero,
                new Color(0.06f, 0.09f, 0.18f, 0.95f), new Color(0.92f, 0.66f, 0.22f, 0.8f));
            CreateText(pauseCard.transform, "DURAKLATILDI", 34, TextAnchor.MiddleCenter,
                new Vector2(0.1f, 0.76f), new Vector2(0.9f, 0.92f), Vector2.zero, Vector2.zero, new Color(1f, 0.84f, 0.38f));
            CreateButton(pauseCard.transform, "DEVAM ET",
                new Vector2(0.14f, 0.56f), new Vector2(0.86f, 0.70f), new Color(0.20f, 0.64f, 0.38f), () => GameManager.Instance?.TogglePause(), 20);
            CreateButton(pauseCard.transform, "BÖLÜMÜ TEKRARLA",
                new Vector2(0.14f, 0.39f), new Vector2(0.86f, 0.53f), new Color(0.78f, 0.46f, 0.14f), () => GameManager.Instance?.RetryCurrentLevel(), 19);
            CreateButton(pauseCard.transform, "BAŞTAN BAŞLA",
                new Vector2(0.14f, 0.22f), new Vector2(0.86f, 0.36f), new Color(0.32f, 0.24f, 0.20f), () => GameManager.Instance?.RestartGame(), 18);
            CreateButton(pauseCard.transform, "ANA MENÜ",
                new Vector2(0.14f, 0.06f), new Vector2(0.86f, 0.19f), new Color(0.16f, 0.22f, 0.34f), () => GameManager.Instance?.ReturnToMenu(), 18);

            // ==================== END OVERLAY ====================
            _endOverlay = CreatePanel(canvasGo.transform, "EndOverlay", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.05f, 0.11f, 0.90f));
            var endCard = CreateFramedPanel(_endOverlay.transform, "EndCard",
                new Vector2(0.16f, 0.16f), new Vector2(0.84f, 0.84f), Vector2.zero, Vector2.zero,
                new Color(0.06f, 0.09f, 0.18f, 0.96f), new Color(0.92f, 0.66f, 0.22f, 0.85f));
            _endTitle = CreateText(endCard.transform, "", 40, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.68f), new Vector2(0.94f, 0.88f), Vector2.zero, Vector2.zero, Color.white);
            _endSubtitle = CreateText(endCard.transform, "", 20, TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.40f), new Vector2(0.92f, 0.66f), Vector2.zero, Vector2.zero, new Color(0.93f, 0.94f, 0.97f));

            _btnRetryLevel = CreateButton(endCard.transform, "BÖLÜMÜ TEKRARLA",
                new Vector2(0.10f, 0.14f), new Vector2(0.38f, 0.30f), new Color(0.20f, 0.62f, 0.38f), () => GameManager.Instance?.RetryCurrentLevel(), 19);
            CreateButton(endCard.transform, "BAŞTAN OYNA",
                new Vector2(0.41f, 0.14f), new Vector2(0.66f, 0.30f), new Color(0.84f, 0.50f, 0.12f), () => GameManager.Instance?.RestartGame(), 19);
            CreateButton(endCard.transform, "ANA MENÜ",
                new Vector2(0.69f, 0.14f), new Vector2(0.90f, 0.30f), new Color(0.16f, 0.22f, 0.34f), () => GameManager.Instance?.ReturnToMenu(), 19);

            // Scene fade overlay
            var fadeGo = CreatePanel(canvasGo.transform, "Fade", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));
            _fadeOverlay = fadeGo.GetComponent<Image>();
            _fadeOverlay.raycastTarget = false;
        }

        private GameObject CreatePanel(Transform parent, string name, Vector2 minA, Vector2 maxA, Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = minA;
            rt.anchorMax = maxA;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private GameObject CreateFramedPanel(Transform parent, string name, Vector2 minA, Vector2 maxA, Vector2 offsetMin, Vector2 offsetMax, Color bg, Color border)
        {
            var go = CreatePanel(parent, name, minA, maxA, offsetMin, offsetMax, bg);
            var outline = go.AddComponent<Outline>();
            outline.effectColor = border;
            outline.effectDistance = new Vector2(2f, -2f);
            return go;
        }

        private Text CreateText(Transform parent, string content, int size, TextAnchor align, Vector2 minA, Vector2 maxA, Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = minA;
            rt.anchorMax = maxA;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.text = content;
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        private GameObject CreateButton(Transform parent, string label, Vector2 minA, Vector2 maxA, Color bg, UnityEngine.Events.UnityAction onClick, int fontSize = 20)
        {
            var go = CreateFramedPanel(parent, label + "Btn", minA, maxA, Vector2.zero, Vector2.zero, bg, new Color(0.96f, 0.78f, 0.34f, 0.72f));
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            btn.onClick.AddListener(onClick);
            CreateText(go.transform, label, fontSize, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
            return go;
        }
    }
}
