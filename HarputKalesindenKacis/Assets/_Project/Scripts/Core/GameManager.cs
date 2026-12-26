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
        Won,
        Lost
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Game Rules")]
        public float totalDurationSeconds = 330f; // 5m 30s dawn countdown for ~5 min gameplay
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
        public float StoneCooldownRemaining { get; private set; }
        public bool CanThrowStone => StoneCooldownRemaining <= 0f;
        public string ActiveInteractPrompt { get; private set; } = "";
        public float FadeAlpha { get; private set; }
        public bool SwitchActivatedThisLevel { get; private set; }

        public event Action OnStateChanged;
        public event Action<string, float> OnBannerRequested;
        public event Action<Vector3, float> OnDistractionSound;

        private const string MainMenuScene = "00_MainMenu";
        private static readonly string[] LevelScenes = { "01_Zindan", "02_KaleIci", "03_Surlar" };
        private static readonly string[] LevelTitles = { "1. Zindan", "2. Kale İçi", "3. Surlar" };

        private float _alertThisFrame;
        private float _promptClearTimer;
        private float _fadeTarget;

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

        private void OnDestroy()
        {
            if (Instance == this)
                SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _alertThisFrame = 0f;
            MaxAlertLevel = 0f;
            StoneCooldownRemaining = 0f;
            IsPlayerHidden = false;
            IsPlayerInSunlight = false;
            SwitchActivatedThisLevel = false;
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
                    CloakCharges = 1;
                    CloakRemaining = 0f;
                    State = GameState.Playing;
                    Time.timeScale = 1f;
                    AudioManager.Instance?.SetAmbience(i + 1);
                    OnStateChanged?.Invoke();
                    ShowBanner(GetLevelIntro(i), 5.5f);
                    return;
                }
            }
        }

        private string GetLevelIntro(int idx)
        {
            switch (idx)
            {
                case 0: return "1. Zindan: Eğri Minare'nin gölgesi çekilmeden 1. Pirinç Dişli'yi bul! [E: Kilidi Aç | Q: Pelerin]";
                case 1: return "2. Kale İçi: Şalteri indir, fıçılarda saklan ve 2. Güneş Saati Dişlisi'ni al!";
                case 2: return "3. Surlar: Eğri Minare'nin gölgesi Kayıp Kapı'ya düşüyor — 3. Dişli'yi al ve geç!";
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

            MaxAlertLevel = Mathf.Lerp(MaxAlertLevel, _alertThisFrame, Time.deltaTime * 10f);
            if (MaxAlertLevel > PeakAlertEver) PeakAlertEver = MaxAlertLevel;
            _alertThisFrame = 0f;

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

        public void ReportAlert(float value)
        {
            if (value > _alertThisFrame) _alertThisFrame = value;
        }

        public void StartGame()
        {
            RemainingTime = totalDurationSeconds;
            KeysCollected = 0;
            LossReason = "";
            PeakAlertEver = 0f;
            StonesThrownCount = 0;
            CloaksUsedCount = 0;
            CloakCharges = 1;
            CloakRemaining = 0f;
            StoneCooldownRemaining = 0f;
            IsPlayerHidden = false;
            IsPlayerInSunlight = false;
            Time.timeScale = 1f;
            State = GameState.Playing;
            AudioManager.Instance?.PlayUnlock();
            SceneManager.LoadScene(LevelScenes[0]);
        }

        public void RestartGame() => StartGame();

        public void ReturnToMenu()
        {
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
            ShowBanner($"{KeysCollected}. Pirinç Dişli alındı! Açılan kapıya ilerle.", 3.5f);
            OnStateChanged?.Invoke();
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

        public void ShowBanner(string message, float duration = 3.5f)
        {
            OnBannerRequested?.Invoke(message, duration);
        }

        public float DawnProgress => 1f - Mathf.Clamp01(RemainingTime / Mathf.Max(1f, totalDurationSeconds));
    }
}
