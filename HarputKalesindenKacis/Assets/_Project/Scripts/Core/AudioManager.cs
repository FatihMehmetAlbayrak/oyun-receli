using UnityEngine;

namespace HarputEscape
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource _sfx;
        private AudioClip _keyClip;
        private AudioClip _stoneClip;
        private AudioClip _alertClip;
        private AudioClip _doorClip;
        private AudioClip _unlockClip;
        private AudioClip _cloakClip;
        private AudioClip _winClip;
        private AudioClip _loseClip;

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
            _sfx.spatialBlend = 0f;
            _sfx.volume = 0.45f;

            _keyClip = CreateChime(new[] { 587f, 880f, 1175f }, 0.14f);
            _stoneClip = CreateNoiseBurst(0.09f, 1200f);
            _alertClip = CreateToneSweep(220f, 520f, 0.22f);
            _doorClip = CreateToneSweep(160f, 90f, 0.35f);
            _unlockClip = CreateChime(new[] { 440f, 554f, 659f }, 0.12f);
            _cloakClip = CreateNoiseBurst(0.28f, 450f);
            _winClip = CreateChime(new[] { 523f, 659f, 784f, 1046f }, 0.18f);
            _loseClip = CreateChime(new[] { 330f, 277f, 220f }, 0.22f);
        }

        public void PlayKeyPickup() => Play(_keyClip);
        public void PlayStoneTap() => Play(_stoneClip);
        public void PlayAlert() => Play(_alertClip);
        public void PlayDoorOpen() => Play(_doorClip);
        public void PlayUnlock() => Play(_unlockClip);
        public void PlayCloak() => Play(_cloakClip);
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
                    float env = Mathf.Exp(-t * 14f);
                    data[start + i] = Mathf.Sin(2f * Mathf.PI * freqs[n] * t) * env * 0.6f;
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
                float env = 1f - u;
                data[i] = Mathf.Sin(phase) * env * 0.45f;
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
                float raw = Random.Range(-1f, 1f);
                prev = prev + alpha * (raw - prev);
                float env = Mathf.Exp(-u * 10f);
                data[i] = prev * env * 0.9f;
            }
            var clip = AudioClip.Create("noise", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
