using UnityEngine;
using UnityEngine.UI;

namespace HarputEscape
{
    public class HudController : MonoBehaviour
    {
        public static HudController Instance { get; private set; }

        private Font _font;
        private Canvas _canvas;

        private GameObject _hudRoot;
        private Text _levelText;
        private Text _keysText;
        private Text _timerText;
        private Text _cloakText;
        private Text _stoneText;
        private Text _muteBtnText;
        private Text _sunBadge;
        private Text _compassText;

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
        private GameObject _pauseOverlay;
        private GameObject _endOverlay;
        private Text _endTitle;
        private Text _endSubtitle;

        private PlayerController _cachedPlayer;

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
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= RefreshOverlays;
                GameManager.Instance.OnBannerRequested -= ShowBanner;
            }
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
                _keysText.text = $"Dişli Anahtar: {gm.KeysCollected}/{gm.totalKeysRequired}";

                int sec = Mathf.CeilToInt(gm.RemainingTime);
                _timerText.text = $"Gölge Süresi: {sec / 60:00}:{sec % 60:00}";
                _timerText.color = sec <= 50 ? new Color(1f, 0.35f, 0.3f) : new Color(0.98f, 0.85f, 0.45f);

                _cloakText.text = gm.IsCloaked
                    ? $"[Q] Pelerin: {gm.CloakRemaining:0.0}s"
                    : gm.CloakCharges > 0 ? "[Q] Pelerin: Hazır" : "[Q] Pelerin: Bitti";
                _cloakText.color = gm.IsCloaked
                    ? new Color(0.45f, 0.85f, 1f)
                    : gm.CloakCharges > 0 ? new Color(0.90f, 0.94f, 0.99f) : new Color(0.55f, 0.58f, 0.62f);

                _stoneText.text = gm.CanThrowStone
                    ? "[Sol Tık] Taş: Hazır"
                    : $"[Sol Tık] Taş: {gm.StoneCooldownRemaining:0.0}s";

                if (_sunBadge != null)
                {
                    if (gm.IsPlayerHidden)
                    {
                        _sunBadge.text = "● GİZLİ";
                        _sunBadge.color = new Color(0.40f, 0.90f, 0.58f);
                    }
                    else if (gm.IsPlayerInSunlight)
                    {
                        _sunBadge.text = "☀ GÜN IŞIĞI (+Risk)";
                        _sunBadge.color = new Color(1.0f, 0.64f, 0.22f);
                    }
                    else
                    {
                        _sunBadge.text = "◐ GÖLGEDE";
                        _sunBadge.color = new Color(0.72f, 0.80f, 0.95f);
                    }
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
                    else if (gm.IsPlayerHidden || gm.IsCloaked)
                        _vignette.color = new Color(0.05f, 0.16f, 0.22f, 0.28f);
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

            Transform target = null;
            string label = "";
            var key = FindAnyObjectByType<KeyPickup>();
            if (key != null)
            {
                target = key.transform;
                label = $"{key.keyNumber}. Anahtar";
            }
            else
            {
                var door = FindAnyObjectByType<LevelDoor>();
                if (door != null)
                {
                    target = door.transform;
                    label = "Kapı";
                }
            }

            if (target == null) { _compassText.text = ""; return; }
            Vector3 d = target.position - _cachedPlayer.Position;
            d.y = 0f;
            float dist = d.magnitude;
            string arrow = Mathf.Abs(d.z) >= Mathf.Abs(d.x) ? (d.z >= 0 ? "↑" : "↓") : (d.x >= 0 ? "→" : "←");
            _compassText.text = $"{arrow} {label}: {dist:0}m";
        }

        private void RefreshOverlays()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            _cachedPlayer = null;

            _menuOverlay.SetActive(gm.State == GameState.Menu);
            _hudRoot.SetActive(gm.State == GameState.Playing || gm.State == GameState.Paused);
            _pauseOverlay.SetActive(gm.State == GameState.Paused);
            _endOverlay.SetActive(gm.State == GameState.Won || gm.State == GameState.Lost);

            if (gm.State == GameState.Won)
            {
                int elapsed = Mathf.RoundToInt(gm.totalDurationSeconds - gm.RemainingTime);
                _endTitle.text = "GÖLGE ÇEKİLMEDEN KAÇTIN!";
                _endTitle.color = new Color(0.38f, 0.95f, 0.55f);
                _endSubtitle.text =
                    $"3 pirinç dişliyle Eğri Minare'nin şafak gölgesinde Kayıp Kapı'yı açtın!\n" +
                    $"Harput'un sırrı bir yüz yıl daha kapandı.\n" +
                    $"Süre: {elapsed / 60:00}:{elapsed % 60:00}  •  Atılan taş: {gm.StonesThrownCount}  •  Pelerin: {gm.CloaksUsedCount}  •  Zirve risk: %{(int)(gm.PeakAlertEver * 100)}";
            }
            else if (gm.State == GameState.Lost)
            {
                _endTitle.text = "KAÇAMADIN!";
                _endTitle.color = new Color(1f, 0.35f, 0.32f);
                _endSubtitle.text =
                    $"{gm.LossReason}\nToplanan dişli: {gm.KeysCollected}/{gm.totalKeysRequired}  •  Atılan taş: {gm.StonesThrownCount}";
            }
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

            // HUD root
            _hudRoot = CreatePanel(canvasGo.transform, "HUD", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));
            _hudRoot.GetComponent<Image>().raycastTarget = false;

            var topBar = CreatePanel(_hudRoot.transform, "TopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -64f), Vector2.zero, new Color(0.05f, 0.07f, 0.13f, 0.86f));
            _levelText = CreateText(topBar.transform, "1. Zindan", 20, TextAnchor.MiddleLeft, new Vector2(0f, 0.42f), new Vector2(0.22f, 1f), new Vector2(18, 0), Vector2.zero, new Color(0.95f, 0.94f, 0.90f));
            _sunBadge = CreateText(topBar.transform, "◐ GÖLGEDE", 14, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0.24f, 0.48f), new Vector2(18, 2), Vector2.zero, new Color(0.72f, 0.80f, 0.95f));

            _keysText = CreateText(topBar.transform, "Anahtar: 0/3", 19, TextAnchor.MiddleCenter, new Vector2(0.22f, 0.42f), new Vector2(0.42f, 1f), Vector2.zero, Vector2.zero, new Color(1f, 0.86f, 0.34f));
            _compassText = CreateText(topBar.transform, "", 14, TextAnchor.MiddleCenter, new Vector2(0.22f, 0f), new Vector2(0.42f, 0.48f), Vector2.zero, Vector2.zero, new Color(0.95f, 0.90f, 0.72f));

            _timerText = CreateText(topBar.transform, "Gün Doğumu: 05:30", 20, TextAnchor.MiddleCenter, new Vector2(0.42f, 0f), new Vector2(0.68f, 1f), Vector2.zero, Vector2.zero, new Color(0.98f, 0.85f, 0.45f));

            _cloakText = CreateText(topBar.transform, "[Q] Pelerin: Hazır", 15, TextAnchor.MiddleRight, new Vector2(0.68f, 0.48f), new Vector2(0.92f, 1f), Vector2.zero, new Vector2(-10, -2), Color.white);
            _stoneText = CreateText(topBar.transform, "[Sol Tık] Taş: Hazır", 15, TextAnchor.MiddleRight, new Vector2(0.68f, 0f), new Vector2(0.92f, 0.52f), Vector2.zero, new Vector2(-10, 2), new Color(0.84f, 0.86f, 0.92f));

            var muteBtn = CreateButton(topBar.transform, "🔊", new Vector2(0.93f, 0.14f), new Vector2(0.985f, 0.86f), new Color(0.18f, 0.22f, 0.32f), () =>
            {
                AudioManager.Instance?.ToggleMute();
                _muteBtnText.text = (AudioManager.Instance != null && AudioManager.Instance.IsMuted) ? "🔇" : "🔊";
            });
            _muteBtnText = muteBtn.GetComponentInChildren<Text>();

            CreateText(_hudRoot.transform, "W/S: İleri-Geri   |   A/D: Dön (Kamera İzler)   |   Sağ Tık: Etrafa Bak   |   Tab: Fare Kilidi   |   Shift: Sessiz   |   E: Etkileşim   |   Sol Tık: Taş   |   Q: Pelerin",
                13, TextAnchor.LowerCenter, new Vector2(0f, 0f), new Vector2(1f, 0.08f), new Vector2(12, 10), new Vector2(-12, 0), new Color(0.94f, 0.92f, 0.86f, 0.88f));

            // Subtle TPS Center Crosshair dot
            var ch = CreatePanel(_hudRoot.transform, "Crosshair", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-3f, -3f), new Vector2(3f, 3f), new Color(1f, 0.96f, 0.82f, 0.72f));
            ch.GetComponent<Image>().raycastTarget = false;

            // Interaction prompt pill
            _promptRoot = CreatePanel(_hudRoot.transform, "InteractPrompt", new Vector2(0.36f, 0.18f), new Vector2(0.64f, 0.245f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.10f, 0.16f, 0.88f));
            _promptText = CreateText(_promptRoot.transform, "[E] İncele", 17, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1f, 0.90f, 0.45f));
            _promptRoot.SetActive(false);

            // Alert bar
            _alertRoot = CreatePanel(_hudRoot.transform, "AlertBar", new Vector2(0.35f, 0.10f), new Vector2(0.65f, 0.145f), Vector2.zero, Vector2.zero, new Color(0.12f, 0.08f, 0.08f, 0.86f));
            var fillGo = CreatePanel(_alertRoot.transform, "Fill", Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3), new Color(1f, 0.72f, 0.16f));
            _alertFill = fillGo.GetComponent<Image>();
            _alertFill.type = Image.Type.Filled;
            _alertFill.fillMethod = Image.FillMethod.Horizontal;
            CreateText(_alertRoot.transform, "DİKKAT!", 14, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
            _alertRoot.SetActive(false);

            // Toast banner
            _bannerRoot = CreatePanel(_hudRoot.transform, "Banner", new Vector2(0.12f, 0.79f), new Vector2(0.88f, 0.88f), Vector2.zero, Vector2.zero, new Color(0.06f, 0.08f, 0.15f, 0.90f));
            _bannerText = CreateText(_bannerRoot.transform, "", 17, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(18, 4), new Vector2(-18, -4), new Color(0.99f, 0.94f, 0.78f));
            _bannerRoot.SetActive(false);

            // Main Menu Overlay (semi-transparent so the live Harput castle shines behind!)
            _menuOverlay = CreatePanel(canvasGo.transform, "MainMenu", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.05f, 0.11f, 0.52f));
            CreateText(_menuOverlay.transform, "EĞRİ MİNARE'NİN GÖLGESİ", 48, TextAnchor.MiddleCenter, new Vector2(0.06f, 0.65f), new Vector2(0.94f, 0.82f), Vector2.zero, Vector2.zero, new Color(1f, 0.84f, 0.36f));
            CreateText(_menuOverlay.transform,
                "Harput'un Eğri Minare'si kaza eseri eğilmedi — dev bir güneş saatidir.\nYüz yılda bir bu şafakta gölgesi surlardaki Kayıp Kapı'nın kilidine düşer.\n3 pirinç dişliyi topla, gölge çekilmeden Süt Kalesi'nden kaç!",
                21, TextAnchor.MiddleCenter, new Vector2(0.12f, 0.44f), new Vector2(0.88f, 0.64f), Vector2.zero, Vector2.zero, new Color(0.95f, 0.95f, 0.98f));
            CreateButton(_menuOverlay.transform, "OYNA", new Vector2(0.39f, 0.25f), new Vector2(0.61f, 0.36f), new Color(0.86f, 0.52f, 0.12f), () => GameManager.Instance?.StartGame());
            CreateText(_menuOverlay.transform, "WASD Hareket  •  Shift Sessiz  •  E Etkileşim/Saklan  •  Sol Tık Taş  •  Q Keşiş Pelerini",
                16, TextAnchor.MiddleCenter, new Vector2(0.1f, 0.10f), new Vector2(0.9f, 0.18f), Vector2.zero, Vector2.zero, new Color(0.84f, 0.86f, 0.92f));

            // Pause Overlay
            _pauseOverlay = CreatePanel(canvasGo.transform, "PauseOverlay", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.06f, 0.12f, 0.80f));
            CreateText(_pauseOverlay.transform, "DURAKLATILDI", 42, TextAnchor.MiddleCenter, new Vector2(0.2f, 0.62f), new Vector2(0.8f, 0.76f), Vector2.zero, Vector2.zero, Color.white);
            CreateButton(_pauseOverlay.transform, "DEVAM ET", new Vector2(0.38f, 0.45f), new Vector2(0.62f, 0.55f), new Color(0.20f, 0.66f, 0.40f), () => GameManager.Instance?.TogglePause());
            CreateButton(_pauseOverlay.transform, "YENİDEN BAŞLA", new Vector2(0.38f, 0.32f), new Vector2(0.62f, 0.42f), new Color(0.80f, 0.46f, 0.14f), () => GameManager.Instance?.RestartGame());

            // End Overlay
            _endOverlay = CreatePanel(canvasGo.transform, "EndOverlay", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.06f, 0.13f, 0.90f));
            _endTitle = CreateText(_endOverlay.transform, "", 44, TextAnchor.MiddleCenter, new Vector2(0.08f, 0.60f), new Vector2(0.92f, 0.76f), Vector2.zero, Vector2.zero, Color.white);
            _endSubtitle = CreateText(_endOverlay.transform, "", 21, TextAnchor.MiddleCenter, new Vector2(0.12f, 0.39f), new Vector2(0.88f, 0.58f), Vector2.zero, Vector2.zero, new Color(0.93f, 0.94f, 0.97f));
            CreateButton(_endOverlay.transform, "TEKRAR OYNA", new Vector2(0.36f, 0.23f), new Vector2(0.64f, 0.34f), new Color(0.86f, 0.52f, 0.12f), () => GameManager.Instance?.RestartGame());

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
            return t;
        }

        private GameObject CreateButton(Transform parent, string label, Vector2 minA, Vector2 maxA, Color bg, UnityEngine.Events.UnityAction onClick)
        {
            var go = CreatePanel(parent, label + "Btn", minA, maxA, Vector2.zero, Vector2.zero, bg);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            btn.onClick.AddListener(onClick);
            CreateText(go.transform, label, 22, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
            return go;
        }
    }
}
