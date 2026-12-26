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

        private GameObject _alertRoot;
        private Image _alertFill;

        private GameObject _bannerRoot;
        private Text _bannerText;
        private float _bannerTimer;

        private GameObject _menuOverlay;
        private GameObject _pauseOverlay;
        private GameObject _endOverlay;
        private Text _endTitle;
        private Text _endSubtitle;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 16);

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

            if (_hudRoot.activeSelf)
            {
                _levelText.text = gm.CurrentLevelName;
                _keysText.text = $"Anahtar: {gm.KeysCollected}/{gm.totalKeysRequired}";

                int sec = Mathf.CeilToInt(gm.RemainingTime);
                int m = sec / 60;
                int s = sec % 60;
                _timerText.text = $"Gün Doğumu: {m:00}:{s:00}";
                _timerText.color = sec <= 45
                    ? new Color(1f, 0.35f, 0.3f)
                    : new Color(0.98f, 0.85f, 0.45f);

                _cloakText.text = gm.IsCloaked
                    ? $"[Q] Pelerin: {gm.CloakRemaining:0.0}s"
                    : gm.CloakCharges > 0
                        ? "[Q] Pelerin: Hazır"
                        : "[Q] Pelerin: Bitti";
                _cloakText.color = gm.IsCloaked
                    ? new Color(0.45f, 0.85f, 1f)
                    : gm.CloakCharges > 0
                        ? new Color(0.88f, 0.92f, 0.98f)
                        : new Color(0.55f, 0.58f, 0.62f);

                _stoneText.text = gm.CanThrowStone
                    ? "[Sol Tık] Taş: Hazır"
                    : $"[Sol Tık] Taş: {gm.StoneCooldownRemaining:0.0}s";

                float alert = gm.MaxAlertLevel;
                _alertRoot.SetActive(alert > 0.08f);
                if (_alertRoot.activeSelf)
                {
                    _alertFill.fillAmount = Mathf.Clamp01(alert);
                    _alertFill.color = Color.Lerp(new Color(1f, 0.72f, 0.16f), new Color(0.95f, 0.18f, 0.18f), alert);
                }
            }

            if (_bannerRoot.activeSelf)
            {
                _bannerTimer -= Time.unscaledDeltaTime;
                if (_bannerTimer <= 0f)
                    _bannerRoot.SetActive(false);
            }
        }

        private void RefreshOverlays()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            _menuOverlay.SetActive(gm.State == GameState.Menu);
            _hudRoot.SetActive(gm.State == GameState.Playing || gm.State == GameState.Paused);
            _pauseOverlay.SetActive(gm.State == GameState.Paused);
            _endOverlay.SetActive(gm.State == GameState.Won || gm.State == GameState.Lost);

            if (gm.State == GameState.Won)
            {
                int elapsed = Mathf.RoundToInt(gm.totalDurationSeconds - gm.RemainingTime);
                _endTitle.text = "HARPUT KALESİ'NDEN KAÇTIN!";
                _endTitle.color = new Color(0.38f, 0.95f, 0.55f);
                _endSubtitle.text = $"3 anahtarla şafaktan önce Fırat'a doğru özgürlüğe ulaştın.\nGeçen süre: {elapsed / 60:00}:{elapsed % 60:00}";
            }
            else if (gm.State == GameState.Lost)
            {
                _endTitle.text = "YAKALANDIN!";
                _endTitle.color = new Color(1f, 0.35f, 0.32f);
                _endSubtitle.text = $"{gm.LossReason}\nToplanan anahtar: {gm.KeysCollected}/{gm.totalKeysRequired}";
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

            // HUD root
            _hudRoot = CreatePanel(canvasGo.transform, "HUD", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));

            var topBar = CreatePanel(_hudRoot.transform, "TopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -58f), new Vector2(0f, 0f), new Color(0.06f, 0.08f, 0.14f, 0.84f));
            _levelText = CreateText(topBar.transform, "1. Zindan", 20, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0.24f, 1f), new Vector2(20, 0), Vector2.zero, new Color(0.95f, 0.94f, 0.90f));
            _keysText = CreateText(topBar.transform, "Anahtar: 0/3", 20, TextAnchor.MiddleCenter, new Vector2(0.24f, 0f), new Vector2(0.45f, 1f), Vector2.zero, Vector2.zero, new Color(1f, 0.86f, 0.34f));
            _timerText = CreateText(topBar.transform, "Gün Doğumu: 05:00", 20, TextAnchor.MiddleCenter, new Vector2(0.45f, 0f), new Vector2(0.70f, 1f), Vector2.zero, Vector2.zero, new Color(0.98f, 0.85f, 0.45f));
            _cloakText = CreateText(topBar.transform, "[Q] Pelerin: Hazır", 15, TextAnchor.MiddleRight, new Vector2(0.70f, 0.48f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-18, -2), Color.white);
            _stoneText = CreateText(topBar.transform, "[Sol Tık] Taş: Hazır", 15, TextAnchor.MiddleRight, new Vector2(0.70f, 0f), new Vector2(1f, 0.52f), Vector2.zero, new Vector2(-18, 2), new Color(0.84f, 0.86f, 0.92f));

            // Bottom Controls Hint
            CreateText(_hudRoot.transform, "WASD: Hareket   |   Shift: Sessiz Yürü   |   Sol Tık: Taş At (Dikkat Dağıt)   |   Q: Keşiş Pelerini   |   Esc: Duraklat",
                14, TextAnchor.LowerCenter, new Vector2(0f, 0f), new Vector2(1f, 0.08f), new Vector2(12, 10), new Vector2(-12, 0), new Color(0.92f, 0.90f, 0.85f, 0.8f));

            // Alert bar
            _alertRoot = CreatePanel(_hudRoot.transform, "AlertBar", new Vector2(0.35f, 0.10f), new Vector2(0.65f, 0.145f), Vector2.zero, Vector2.zero, new Color(0.12f, 0.08f, 0.08f, 0.85f));
            var fillGo = CreatePanel(_alertRoot.transform, "Fill", Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3), new Color(1f, 0.72f, 0.16f));
            _alertFill = fillGo.GetComponent<Image>();
            _alertFill.type = Image.Type.Filled;
            _alertFill.fillMethod = Image.FillMethod.Horizontal;
            CreateText(_alertRoot.transform, "DİKKAT!", 14, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
            _alertRoot.SetActive(false);

            // Toast banner
            _bannerRoot = CreatePanel(_hudRoot.transform, "Banner", new Vector2(0.16f, 0.82f), new Vector2(0.84f, 0.90f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.10f, 0.18f, 0.88f));
            _bannerText = CreateText(_bannerRoot.transform, "", 18, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(16, 4), new Vector2(-16, -4), new Color(0.99f, 0.94f, 0.78f));
            _bannerRoot.SetActive(false);

            // Main Menu Overlay
            _menuOverlay = CreatePanel(canvasGo.transform, "MainMenu", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.06f, 0.13f, 0.94f));
            CreateText(_menuOverlay.transform, "HARPUT KALESİ'NDEN KAÇIŞ", 48, TextAnchor.MiddleCenter, new Vector2(0.08f, 0.62f), new Vector2(0.92f, 0.80f), Vector2.zero, Vector2.zero, new Color(1f, 0.82f, 0.34f));
            CreateText(_menuOverlay.transform,
                "Yıl 1122. Süt Kalesi'nin derin kaya zindanında esirsin.\nGün doğmadan 3 anahtarı bul, Artuklu nöbetçilerine yakalanmadan\nZindan, Kale İçi ve Surlar'ı aşarak kaç!",
                21, TextAnchor.MiddleCenter, new Vector2(0.15f, 0.42f), new Vector2(0.85f, 0.62f), Vector2.zero, Vector2.zero, new Color(0.92f, 0.93f, 0.96f));
            CreateButton(_menuOverlay.transform, "OYNA", new Vector2(0.39f, 0.24f), new Vector2(0.61f, 0.35f), new Color(0.88f, 0.56f, 0.14f), () => GameManager.Instance?.StartGame());
            CreateText(_menuOverlay.transform, "WASD Hareket  •  Shift Sessiz  •  Sol Tık Taş At  •  Q Keşiş Pelerini  •  E Etkileşim",
                16, TextAnchor.MiddleCenter, new Vector2(0.1f, 0.10f), new Vector2(0.9f, 0.18f), Vector2.zero, Vector2.zero, new Color(0.75f, 0.78f, 0.86f));

            // Pause Overlay
            _pauseOverlay = CreatePanel(canvasGo.transform, "PauseOverlay", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.06f, 0.12f, 0.78f));
            CreateText(_pauseOverlay.transform, "DURAKLATILDI", 42, TextAnchor.MiddleCenter, new Vector2(0.2f, 0.6f), new Vector2(0.8f, 0.75f), Vector2.zero, Vector2.zero, Color.white);
            CreateButton(_pauseOverlay.transform, "DEVAM ET", new Vector2(0.38f, 0.43f), new Vector2(0.62f, 0.53f), new Color(0.22f, 0.68f, 0.42f), () => GameManager.Instance?.TogglePause());
            CreateButton(_pauseOverlay.transform, "YENİDEN BAŞLA", new Vector2(0.38f, 0.30f), new Vector2(0.62f, 0.40f), new Color(0.80f, 0.48f, 0.16f), () => GameManager.Instance?.RestartGame());

            // End Overlay
            _endOverlay = CreatePanel(canvasGo.transform, "EndOverlay", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.06f, 0.13f, 0.90f));
            _endTitle = CreateText(_endOverlay.transform, "", 44, TextAnchor.MiddleCenter, new Vector2(0.1f, 0.60f), new Vector2(0.9f, 0.76f), Vector2.zero, Vector2.zero, Color.white);
            _endSubtitle = CreateText(_endOverlay.transform, "", 22, TextAnchor.MiddleCenter, new Vector2(0.15f, 0.40f), new Vector2(0.85f, 0.58f), Vector2.zero, Vector2.zero, new Color(0.92f, 0.93f, 0.96f));
            CreateButton(_endOverlay.transform, "TEKRAR OYNA", new Vector2(0.36f, 0.24f), new Vector2(0.64f, 0.35f), new Color(0.88f, 0.56f, 0.14f), () => GameManager.Instance?.RestartGame());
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

        private void CreateButton(Transform parent, string label, Vector2 minA, Vector2 maxA, Color bg, UnityEngine.Events.UnityAction onClick)
        {
            var go = CreatePanel(parent, label + "Btn", minA, maxA, Vector2.zero, Vector2.zero, bg);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            btn.onClick.AddListener(onClick);
            CreateText(go.transform, label, 22, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
        }
    }
}
