using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HarputEscape
{
    public enum GameState
    {
        Menu,
        Playing,
        Paused,
        Cinematic,
        Won,
        Lost
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Game Rules")]
        public float totalDurationSeconds = 330f; // 5m 30s dawn countdown
        public int totalKeysRequired = 3;

        public GameState State { get; private set; } = GameState.Menu;
        public float RemainingTime { get; private set; } = 330f;
        public int KeysCollected { get; private set; }
        public int CurrentLevelNumber { get; private set; } = 1;
        public string CurrentLevelName { get; private set; } = "1. Zindan";
        public string LossReason { get; private set; } = "";
        public float MaxAlertLevel { get; private set; }
        public float PeakAlertEver { get; private set; }
        public int StonesThrownCount { get; private set; }
        public int CloaksUsedCount { get; private set; }
        public int CloakCharges { get; private set; } = 1;
        public float CloakRemaining { get; private set; }
        public bool IsCloaked => CloakRemaining > 0f;
        public bool IsPlayerHidden { get; set; }
        public bool IsPlayerInSunlight { get; set; }
        /// <summary>Standing inside the shadow Eğri Minare casts on Surlar: harder to see.</summary>
        public bool IsInMinareShadow { get; set; }
        public bool IsBeingChased { get; private set; }
        public bool IsEraToday { get; private set; }
        public float EraCooldownRemaining { get; private set; }
        public bool PreferredCursorLocked { get; set; }
        public float StoneCooldownRemaining { get; private set; }
        public bool CanThrowStone => StoneCooldownRemaining <= 0f;
        public string ActiveInteractPrompt { get; private set; } = "";
        public float FadeAlpha { get; private set; }
        public bool SwitchActivatedThisLevel { get; private set; }
        public bool CanRetryLevel => State == GameState.Lost && RemainingTime > 5f && CurrentLevelNumber >= 1;

        /// <summary>From the 3rd key to the garden gate: bells ring, guards move faster and notice more.</summary>
        public bool IsAlarm => State == GameState.Playing && KeysCollected >= totalKeysRequired;

        public event Action<Vector3> OnAlarmRaised;
        public event Action OnStateChanged;
        public event Action<string, float> OnBannerRequested;
        public event Action<Vector3, float> OnDistractionSound;
        public event Action<Vector3, float> OnFootstepNoise;

        private const string MainMenuScene = "00_MainMenu";
        private static readonly string[] LevelScenes = { "01_Zindan", "02_KaleIci", "03_Surlar", "04_KaleBahcesi", "05_Final" };
        private static readonly string[] LevelTitles = { "1. Zindan", "2. Kale İçi", "3. Surlar", "4. Kale Bahçesi", "5. Final" };

        private float _alertThisFrame;
        private bool _chasedThisFrame;
        private float _noiseHold;
        private Vector3 _noiseMaskCenter;
        private float _noiseMaskRadius;
        private float _promptClearTimer;
        private float _fadeTarget;
        private float _levelStartTime = 330f;
        private int _levelStartKeys;

        private bool _handledInitialScene;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            RemainingTime = totalDurationSeconds;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void Start()
        {
            if (!_handledInitialScene)
                HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _handledInitialScene = true;
            _alertThisFrame = 0f;
            _chasedThisFrame = false;
            IsBeingChased = false;
            MaxAlertLevel = 0f;
            StoneCooldownRemaining = 0f;
            EraCooldownRemaining = 0f;
            IsEraToday = false;
            IsPlayerHidden = false;
            IsPlayerInSunlight = false;
            SwitchActivatedThisLevel = false;
            IsInMinareShadow = false;
            _noiseMaskRadius = 0f;
            ActiveInteractPrompt = "";
            FadeAlpha = 1f;
            _fadeTarget = 0f;

            if (scene.name == MainMenuScene)
            {
                State = GameState.Menu;
                Time.timeScale = 1f;
                AudioManager.Instance?.SetAmbience(0);
                OnStateChanged?.Invoke();
                return;
            }

            for (int i = 0; i < LevelScenes.Length; i++)
            {
                if (scene.name == LevelScenes[i])
                {
                    CurrentLevelNumber = i + 1;
                    CurrentLevelName = LevelTitles[i];
                    _levelStartTime = RemainingTime;
                    _levelStartKeys = KeysCollected;
                    CloakCharges = 1;
                    CloakRemaining = 0f;
                    NoiseRadius = 0f;
                    bool cinematic = i == LevelScenes.Length - 1;
                    State = cinematic ? GameState.Cinematic : GameState.Playing;
                    Time.timeScale = 1f;
                    AudioManager.Instance?.SetAmbience(i + 1);
                    EraObject.ApplyAll();
                    OnStateChanged?.Invoke();
                    if (!cinematic) ShowBanner(GetLevelIntro(i), 5.5f);
                    return;
                }
            }
        }

        private string GetLevelIntro(int idx)
        {
            switch (idx)
            {
                case 0: return "1. Zindan: Eğri Minare'nin gölgesi çekilmeden 1. Anahtar'ı bul! [E: Kilidi Aç | Q: Pelerin]";
                case 1: return "2. Kale İçi: Şalteri bul, fıçılarda saklan ve [F] ile zaman geçitlerini aç, 2. Anahtar'ı al!";
                case 2: return "3. Surlar: Muhafızlar şıngırtıyı duyar, [Shift] ile yürü! Şalteri indir ya da [F] ile geç, 3. Anahtar'ı al.";
                case 3: return "4. Kale Bahçesi: Kale alarmda, muhafızlar hızlı! [Shift] ile yürü, çeşmeyi açarsan su sesi seni gizler.";
                default: return "";
            }
        }

        private void Update()
        {
            FadeAlpha = Mathf.MoveTowards(FadeAlpha, _fadeTarget, Time.unscaledDeltaTime * 2.2f);

            if (_promptClearTimer > 0f)
            {
                _promptClearTimer -= Time.unscaledDeltaTime;
                if (_promptClearTimer <= 0f) ActiveInteractPrompt = "";
            }

            if (State != GameState.Playing)
            {
                if (State == GameState.Paused && UnityEngine.InputSystem.Keyboard.current != null &&
                    UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    TogglePause();
                }
                return;
            }

            if (UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                TogglePause();
                return;
            }

            RemainingTime = Mathf.Max(0f, RemainingTime - Time.deltaTime);
            if (CloakRemaining > 0f)
                CloakRemaining = Mathf.Max(0f, CloakRemaining - Time.deltaTime);
            if (StoneCooldownRemaining > 0f)
                StoneCooldownRemaining = Mathf.Max(0f, StoneCooldownRemaining - Time.deltaTime);
            if (EraCooldownRemaining > 0f)
                EraCooldownRemaining = Mathf.Max(0f, EraCooldownRemaining - Time.deltaTime);

            // Hold between two running steps so the noise meter does not flicker
            if (_noiseHold > 0f) _noiseHold -= Time.deltaTime;
            else NoiseRadius = 0f;

            MaxAlertLevel = Mathf.Lerp(MaxAlertLevel, _alertThisFrame, Time.deltaTime * 10f);
            if (MaxAlertLevel > PeakAlertEver) PeakAlertEver = MaxAlertLevel;
            IsBeingChased = _chasedThisFrame;
            _alertThisFrame = 0f;
            _chasedThisFrame = false;

            if (RemainingTime <= 0f)
            {
                TriggerCatch("Eğri Minare'nin gölgesi kapıdan çekildi! Kayıp Kapı bir yüz yıl daha mühürlendi.");
            }
        }

        public void SetInteractPrompt(string prompt)
        {
            ActiveInteractPrompt = prompt;
            _promptClearTimer = 0.14f;
        }

        public void MarkSwitchActivated()
        {
            SwitchActivatedThisLevel = true;
            OnStateChanged?.Invoke();
        }

        public void ReportAlert(float value, bool chasing = false)
        {
            if (value > _alertThisFrame) _alertThisFrame = value;
            if (chasing) _chasedThisFrame = true;
        }

        public bool TryToggleEra(Func<bool> canReturnTo1122Check)
        {
            if (State != GameState.Playing || EraCooldownRemaining > 0f) return false;

            if (IsEraToday && canReturnTo1122Check != null && !canReturnTo1122Check())
            {
                ShowBanner("Taş duvarın içindeyken 1122'ye dönülemez! Açık alana çık.", 2.6f);
                return false;
            }

            IsEraToday = !IsEraToday;
            EraCooldownRemaining = 0.8f;
            AudioManager.Instance?.PlayUnlock();
            EraObject.ApplyAll();
            OnStateChanged?.Invoke();
            ShowBanner(
                IsEraToday
                    ? "BUGÜN (Harabe): Mavi çatlaklı duvarlar yıkıldı, geçitler açıldı!"
                    : "YIL 1122 (Kale): Kale duvarları yeniden yükseldi.",
                2.8f);
            return true;
        }

        public void StartGame()
        {
            RemainingTime = totalDurationSeconds;
            KeysCollected = 0;
            _levelStartTime = totalDurationSeconds;
            _levelStartKeys = 0;
            LossReason = "";
            PeakAlertEver = 0f;
            StonesThrownCount = 0;
            CloaksUsedCount = 0;
            CloakCharges = 1;
            CloakRemaining = 0f;
            StoneCooldownRemaining = 0f;
            EraCooldownRemaining = 0f;
            IsEraToday = false;
            IsPlayerHidden = false;
            IsPlayerInSunlight = false;
            IsBeingChased = false;
            Time.timeScale = 1f;
            State = GameState.Playing;
            AudioManager.Instance?.PlayUnlock();
            SceneManager.LoadScene(LevelScenes[0]);
        }

        public void RetryCurrentLevel()
        {
            int idx = Mathf.Clamp(CurrentLevelNumber - 1, 0, LevelScenes.Length - 1);
            RemainingTime = Mathf.Max(45f, _levelStartTime);
            KeysCollected = _levelStartKeys;
            LossReason = "";
            IsEraToday = false;
            IsPlayerHidden = false;
            IsBeingChased = false;
            Time.timeScale = 1f;
            State = GameState.Playing;
            AudioManager.Instance?.PlayUnlock();
            SceneManager.LoadScene(LevelScenes[idx]);
        }

        public void RestartGame() => StartGame();

        public void ReturnToMenu()
        {
            PreferredCursorLocked = false;
            Time.timeScale = 1f;
            State = GameState.Menu;
            SceneManager.LoadScene(MainMenuScene);
        }

        public void TogglePause()
        {
            if (State == GameState.Playing)
            {
                State = GameState.Paused;
                Time.timeScale = 0f;
                OnStateChanged?.Invoke();
            }
            else if (State == GameState.Paused)
            {
                State = GameState.Playing;
                Time.timeScale = 1f;
                OnStateChanged?.Invoke();
            }
        }

        public void CollectKey(int keyNumber)
        {
            KeysCollected = Mathf.Max(KeysCollected + 1, keyNumber);
            KeysCollected = Mathf.Clamp(KeysCollected, 0, totalKeysRequired);
            AudioManager.Instance?.PlayKeyPickup();
            ShowBanner($"{KeysCollected}. Anahtar cebinde şıngırdıyor! Koşarsan duyulursun, [Shift] ile sessiz yürü.", 4.2f);
            OnStateChanged?.Invoke();
        }

        /// <summary>The last key was taken here: every guard comes to look.</summary>
        public void RaiseAlarm(Vector3 position)
        {
            if (!IsAlarm) return;
            AudioManager.Instance?.PlayHorn();
            ShowBanner("ÇANLAR ÇALIYOR! Muhafızlar hızlandı ve buraya geliyor. Saklan ya da kapıya koş!", 5f);
            OnAlarmRaised?.Invoke(position);
        }

        public void LoadNextLevelOrWin()
        {
            if (CurrentLevelNumber < LevelScenes.Length)
            {
                AudioManager.Instance?.PlayDoorOpen();
                SceneManager.LoadScene(LevelScenes[CurrentLevelNumber]);
            }
            else
            {
                TriggerWin();
            }
        }

        public void TriggerCatch(string reason)
        {
            if (State != GameState.Playing) return;
            LossReason = reason;
            State = GameState.Lost;
            Time.timeScale = 0f;
            AudioManager.Instance?.PlayDefeat();
            OnStateChanged?.Invoke();
        }

        public void TriggerWin()
        {
            if (State != GameState.Playing) return;
            State = GameState.Won;
            Time.timeScale = 0f;
            AudioManager.Instance?.PlayVictory();
            OnStateChanged?.Invoke();
        }

        public void FinishCinematic()
        {
            if (State != GameState.Cinematic) return;
            State = GameState.Won;
            Time.timeScale = 0f;
            AudioManager.Instance?.PlayVictory();
            OnStateChanged?.Invoke();
        }

        public bool TryUseCloak()
        {
            if (State != GameState.Playing || CloakCharges <= 0 || IsCloaked) return false;
            CloakCharges--;
            CloaksUsedCount++;
            CloakRemaining = 4.5f;
            AudioManager.Instance?.PlayCloak();
            ShowBanner("Keşiş Pelerini aktif — nöbetçiler 4.5 sn seni fark etmeyecek!", 3f);
            OnStateChanged?.Invoke();
            return true;
        }

        public bool TryConsumeStoneCooldown(float cooldown = 2.6f)
        {
            if (State != GameState.Playing || StoneCooldownRemaining > 0f) return false;
            StoneCooldownRemaining = cooldown;
            StonesThrownCount++;
            return true;
        }

        public void EmitDistraction(Vector3 position, float radius)
        {
            AudioManager.Instance?.PlayStoneTap();
            OnDistractionSound?.Invoke(position, radius);
        }

        /// <summary>How far running can be heard. Every key in the pocket jingles louder.</summary>
        public float FootstepNoiseRadius => 4.2f + 1.3f * KeysCollected;

        /// <summary>Radius of the noise the player is making right now (0 = silent).</summary>
        public float NoiseRadius { get; private set; }

        /// <summary>Running water: inside this circle the player's noise carries only half as far.</summary>
        public void SetNoiseMask(Vector3 center, float radius)
        {
            _noiseMaskCenter = center;
            _noiseMaskRadius = radius;
        }

        public bool IsNoiseMasked(Vector3 position)
        {
            Vector3 d = position - _noiseMaskCenter;
            d.y = 0f;
            return _noiseMaskRadius > 0f && d.magnitude <= _noiseMaskRadius;
        }

        public void EmitFootstepNoise(Vector3 position, float radius)
        {
            if (IsNoiseMasked(position)) radius *= 0.5f;
            NoiseRadius = radius;
            _noiseHold = 0.42f;
            OnFootstepNoise?.Invoke(position, radius);
        }

        public void ShowBanner(string message, float duration = 3.5f)
        {
            OnBannerRequested?.Invoke(message, duration);
        }

        public float DawnProgress => 1f - Mathf.Clamp01(RemainingTime / Mathf.Max(1f, totalDurationSeconds));
    }
}
