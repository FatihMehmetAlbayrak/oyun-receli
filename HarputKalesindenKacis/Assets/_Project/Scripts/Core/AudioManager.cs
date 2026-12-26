using UnityEngine;

namespace HarputEscape
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public bool IsMuted { get; private set; }

        private AudioSource _sfx;
        private AudioSource _ambience;
        private AudioSource _music;
        private AudioClip _keyClip;
        private AudioClip _stoneClip;
        private AudioClip _alertClip;
        private AudioClip _doorClip;
        private AudioClip _unlockClip;
        private AudioClip _cloakClip;
        private AudioClip _stepClip;
        private AudioClip _winClip;
        private AudioClip _loseClip;
        private AudioClip _dungeonAmb;
        private AudioClip _windAmb;
        private AudioClip _melodyClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _sfx.volume = 0.42f;

            _ambience = gameObject.AddComponent<AudioSource>();
            _ambience.loop = true;
            _ambience.playOnAwake = false;
            _ambience.volume = 0.16f;

            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true;
            _music.playOnAwake = false;
            _music.volume = 0.10f;

            _keyClip = CreateChime(new[] { 587f, 880f, 1175f }, 0.14f);
            _stoneClip = CreateNoiseBurst(0.08f, 1300f);
            _alertClip = CreateToneSweep(220f, 540f, 0.24f);
            _doorClip = CreateToneSweep(150f, 85f, 0.36f);
            _unlockClip = CreateChime(new[] { 440f, 554f, 659f }, 0.12f);
            _cloakClip = CreateNoiseBurst(0.28f, 450f);
            _stepClip = CreateNoiseBurst(0.045f, 680f);
            _winClip = CreateChime(new[] { 523f, 659f, 784f, 1046f }, 0.18f);
            _loseClip = CreateChime(new[] { 330f, 277f, 220f }, 0.24f);

            _dungeonAmb = CreateDungeonAmbience(4.0f);
            _windAmb = CreateWindAmbience(4.0f);
            _melodyClip = CreateHarputMoodLoop();

            _music.clip = _melodyClip;
            _music.Play();
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            AudioListener.volume = IsMuted ? 0f : 1f;
        }

        public void SetAmbience(int levelNumber)
        {
            if (_ambience == null) return;
            AudioClip next = levelNumber == 1 ? _dungeonAmb : _windAmb;
            if (_ambience.clip != next)
            {
                _ambience.clip = next;
                _ambience.volume = levelNumber == 1 ? 0.18f : (levelNumber == 3 ? 0.24f : 0.13f);
                _ambience.Play();
            }
        }

        public void PlayKeyPickup() => Play(_keyClip);
        public void PlayStoneTap() => Play(_stoneClip);
        public void PlayAlert() => Play(_alertClip);
        public void PlayDoorOpen() => Play(_doorClip);
        public void PlayUnlock() => Play(_unlockClip);
        public void PlayCloak() => Play(_cloakClip);
        public void PlayFootstep(bool crouching)
        {
            if (_sfx != null && _stepClip != null)
                _sfx.PlayOneShot(_stepClip, crouching ? 0.16f : 0.32f);
        }
        public void PlayVictory() => Play(_winClip);
        public void PlayDefeat() => Play(_loseClip);

        private void Play(AudioClip clip)
        {
            if (_sfx != null && clip != null) _sfx.PlayOneShot(clip);
        }

        private AudioClip CreateChime(float[] freqs, float noteLen)
        {
            int sr = 44100;
            int total = (int)(sr * noteLen * freqs.Length);
            float[] data = new float[total];
            for (int n = 0; n < freqs.Length; n++)
            {
                int start = (int)(n * noteLen * sr);
                int len = (int)(noteLen * sr);
                for (int i = 0; i < len && start + i < total; i++)
                {
                    float t = (float)i / sr;
                    float env = Mathf.Exp(-t * 13f);
                    data[start + i] = Mathf.Sin(2f * Mathf.PI * freqs[n] * t) * env * 0.55f;
                }
            }
            var clip = AudioClip.Create("chime", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateToneSweep(float startFreq, float endFreq, float duration)
        {
            int sr = 44100;
            int total = (int)(sr * duration);
            float[] data = new float[total];
            float phase = 0f;
            for (int i = 0; i < total; i++)
            {
                float u = (float)i / total;
                float f = Mathf.Lerp(startFreq, endFreq, u);
                phase += 2f * Mathf.PI * f / sr;
                data[i] = Mathf.Sin(phase) * (1f - u) * 0.45f;
            }
            var clip = AudioClip.Create("sweep", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateNoiseBurst(float duration, float filterFreq)
        {
            int sr = 44100;
            int total = (int)(sr * duration);
            float[] data = new float[total];
            float prev = 0f;
            float alpha = Mathf.Clamp01(filterFreq / sr * 6.28f);
            for (int i = 0; i < total; i++)
            {
                float u = (float)i / total;
                prev = prev + alpha * (Random.Range(-1f, 1f) - prev);
                data[i] = prev * Mathf.Exp(-u * 10f) * 0.9f;
            }
            var clip = AudioClip.Create("noise", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateDungeonAmbience(float duration)
        {
            int sr = 22050;
            int total = (int)(sr * duration);
            float[] data = new float[total];
            float prev = 0f;
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / sr;
                prev = prev + 0.015f * (Random.Range(-1f, 1f) - prev);
                float drip = 0f;
                float local = t % 1.85f;
                if (local < 0.08f)
                    drip = Mathf.Sin(2f * Mathf.PI * (900f - local * 4200f) * local) * Mathf.Exp(-local * 55f) * 0.35f;
                data[i] = prev * 0.45f + drip;
            }
            var clip = AudioClip.Create("dungeon_amb", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateWindAmbience(float duration)
        {
            int sr = 22050;
            int total = (int)(sr * duration);
            float[] data = new float[total];
            float prev = 0f;
            for (int i = 0; i < total; i++)
            {
                float t = (float)i / sr;
                float gust = 0.45f + 0.4f * Mathf.Sin(t * Mathf.PI * 0.5f);
                prev = prev + 0.03f * (Random.Range(-1f, 1f) - prev);
                data[i] = prev * gust * 0.75f;
            }
            var clip = AudioClip.Create("wind_amb", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Subtle Anatolian Hijaz-inspired ambient drone & plucked notes
        private AudioClip CreateHarputMoodLoop()
        {
            int sr = 22050;
            float[] notes = { 146.8f, 155.6f, 185.0f, 196.0f, 220.0f, 196.0f, 185.0f, 146.8f };
            float noteDur = 1.0f;
            int total = (int)(sr * notes.Length * noteDur);
            float[] data = new float[total];
            for (int n = 0; n < notes.Length; n++)
            {
                int start = (int)(n * noteDur * sr);
                int len = (int)(noteDur * sr);
                for (int i = 0; i < len && start + i < total; i++)
                {
                    float t = (float)i / sr;
                    float env = Mathf.Sin(Mathf.Clamp01(t / 0.08f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 2.2f);
                    float drone = Mathf.Sin(2f * Mathf.PI * 73.4f * ((float)(start + i) / sr)) * 0.14f;
                    float pluck = (Mathf.Sin(2f * Mathf.PI * notes[n] * t) + 0.25f * Mathf.Sin(4f * Mathf.PI * notes[n] * t)) * env * 0.26f;
                    data[start + i] = drone + pluck;
                }
            }
            var clip = AudioClip.Create("harput_mood", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
