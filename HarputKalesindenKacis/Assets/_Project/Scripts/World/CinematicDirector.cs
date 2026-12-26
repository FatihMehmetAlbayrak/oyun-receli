using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HarputEscape
{
    /// <summary>
    /// Final cinematic (05_Final): the guards and Belek Gazi pour out of the castle while the fugitive
    /// runs down Harput mountain. Space / Enter / click skips. Always ends on the victory screen.
    /// Edit the lines and timings in Play() to change how the story continues.
    /// </summary>
    public class CinematicDirector : MonoBehaviour
    {
        public Camera cam;
        public CharacterAnimator hero;
        public CharacterAnimator belek;
        public CharacterAnimator[] guards;
        public Vector3[] guardMarks;
        public Vector3 heroStop = new Vector3(0f, 0f, 21f);
        public Vector3 belekMark = new Vector3(0f, 0f, 20.6f);
        public Vector3[] heroPath;

        private Text _speaker;
        private Text _line;
        private bool _done;
        private float _age;
        private float _run;

        private void Start()
        {
            if (cam == null) cam = Camera.main;
            foreach (var g in guards) g.gameObject.SetActive(false);
            belek.gameObject.SetActive(false);
            BuildUI();
            StartCoroutine(Play());
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_done || _age < 0.8f) return;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if ((kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) ||
                (mouse != null && mouse.leftButton.wasPressedThisFrame))
                Finish();
        }

        private void Finish()
        {
            if (_done) return;
            _done = true;
            StopAllCoroutines();
            GameManager.Instance?.FinishCinematic();
        }

        private IEnumerator Play()
        {
            var gm = GameManager.Instance;
            bool wasSilent = gm == null || gm.PeakAlertEver < 0.45f;

            // 1) Out of the gate and across the slope
            Say("", "Bahçe kapısı ardında kaldı. Özgürlük birkaç adım ötede...");
            StartCoroutine(Move(hero, heroStop, 5.0f, false));
            yield return Shot(new Vector3(3.4f, 1.7f, 12.5f), new Vector3(2.4f, 1.9f, 25.5f), () => hero.transform.position + Vector3.up * 1.2f, 4.4f);

            // 2) The horn: the fugitive stops at the edge of the terrace and looks back
            AudioManager.Instance?.PlayHorn();
            Say("", "Boru sesi! Bütün kale peşinde.");
            StartCoroutine(Turn(hero.transform, 180f, 0.7f));
            yield return Shot(new Vector3(1.7f, 1.8f, 17.2f), new Vector3(1.2f, 1.75f, 18.2f), () => hero.transform.position + Vector3.up * 1.45f, 2.2f);

            // 3) Guards rush out of the castle while the fugitive takes off down the mountain
            AudioManager.Instance?.PlayDoorOpen();
            Say("Muhafızlar", "İşte orada! Yakalayın!");
            for (int i = 0; i < guards.Length; i++)
            {
                guards[i].gameObject.SetActive(true);
                StartCoroutine(Move(guards[i], guardMarks[i], 5.0f, true, i * 0.3f));
            }
            StartCoroutine(RunDownhill(1.3f));
            yield return Shot(new Vector3(-6.0f, 3.0f, 28.0f), new Vector3(-5.0f, 2.4f, 27.0f), () => new Vector3(-0.5f, 1.0f, 12f), 4.0f);

            // 4) Running down Harput mountain, the castle and Eğri Minare high above
            belek.gameObject.SetActive(true);
            StartCoroutine(Move(belek, belekMark, 3.0f, false));
            Say("", "Harput Dağı'ndan aşağı! Arkana bakma!");
            _run = 9f;
            yield return Shot(new Vector3(3.2f, 2.6f, 7.5f), new Vector3(-2.2f, 2.9f, 8.5f), () => hero.transform.position + Vector3.up * 2.4f, 4.6f, hero.transform);

            // 5) Belek Gazi walks out through the gate
            AudioManager.Instance?.PlayHorn();
            Say("Muhafızlar", "Yol açın! Belek Gazi geliyor!");
            yield return Shot(new Vector3(1.8f, 0.8f, 21.6f), new Vector3(1.4f, 1.0f, 21.2f), () => belek.transform.position + Vector3.up * 1.6f, 3.4f);

            // 6) He watches from the edge. The line depends on how quietly the player escaped
            Say("Belek Gazi", wasSilent
                ? "Çanlar çalarken bile tek bir şıngırtı duymadık. Sen sıradan bir kaçak değilsin."
                : "Anahtarlarının şıngırtısı bütün kaleyi uyandırdı. Yine de elimizden kaçtın.");
            _run = 9f;
            yield return Shot(new Vector3(2.6f, 5.6f, 16.0f), new Vector3(2.0f, 6.2f, 17.4f), () => new Vector3(-0.3f, -7.0f, 40f), 5.2f);

            // 7) From the valley: the mountain, the castle and the minaret at sunrise
            Say("", "Şafak söktü. Eğri Minare'nin gölgesi çekildi, Harput Kalesi geride kaldı.");
            _run = 25f;
            yield return Shot(new Vector3(-6.5f, -13.0f, 74f), new Vector3(-8.0f, -11.5f, 78f), () => Vector3.Lerp(hero.transform.position, new Vector3(4f, 4f, 0f), 0.35f), 5.2f);
            Finish();
        }

        /// <summary>Follows heroPath at a sprint; _run is the distance covered, so a cut can move the runner along.</summary>
        private IEnumerator RunDownhill(float delay)
        {
            yield return new WaitForSeconds(delay);
            _run = 0f;
            Transform tr = hero.transform;
            while (true)
            {
                _run += 6.2f * Time.deltaTime;
                float left = _run;
                for (int i = 0; i + 1 < heroPath.Length; i++)
                {
                    Vector3 leg = heroPath[i + 1] - heroPath[i];
                    if (left > leg.magnitude && i + 2 < heroPath.Length) { left -= leg.magnitude; continue; }
                    tr.position = heroPath[i] + leg.normalized * Mathf.Min(left, leg.magnitude);
                    // Lean with the slope, so the feet land on it
                    float pitch = Mathf.Atan2(-leg.y, new Vector2(leg.x, leg.z).magnitude) * Mathf.Rad2Deg * 0.75f;
                    Quaternion want = Quaternion.LookRotation(new Vector3(leg.x, 0f, leg.z)) * Quaternion.Euler(pitch, 0f, 0f);
                    tr.rotation = Quaternion.Slerp(tr.rotation, want, 1f - Mathf.Exp(-7f * Time.deltaTime));
                    break;
                }
                yield return null;
            }
        }

        private IEnumerator Shot(Vector3 from, Vector3 to, System.Func<Vector3> lookAt, float duration, Transform follow = null)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0f, 1f, t / duration);
                cam.transform.position = Vector3.Lerp(from, to, u) + (follow != null ? follow.position : Vector3.zero);
                cam.transform.LookAt(lookAt());
                yield return null;
            }
        }

        private IEnumerator Move(CharacterAnimator actor, Vector3 target, float speed, bool chasing, float delay = 0f)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            actor.IsChasing = chasing;
            Transform tr = actor.transform;
            while ((target - tr.position).sqrMagnitude > 0.01f)
            {
                Vector3 dir = target - tr.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.0001f)
                    tr.rotation = Quaternion.Slerp(tr.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 9f);
                tr.position = Vector3.MoveTowards(tr.position, target, speed * Time.deltaTime);
                yield return null;
            }
            actor.IsChasing = false;
            if (actor == hero) yield break;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                Vector3 toHero = heroStop + Vector3.forward * 20f - tr.position;
                toHero.y = 0f;
                tr.rotation = Quaternion.Slerp(tr.rotation, Quaternion.LookRotation(toHero), Time.deltaTime * 8f);
                yield return null;
            }
        }

        private IEnumerator Turn(Transform tr, float yaw, float duration)
        {
            Quaternion a = tr.rotation, b = Quaternion.Euler(0f, yaw, 0f);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                tr.rotation = Quaternion.Slerp(a, b, t / duration);
                yield return null;
            }
            tr.rotation = b;
        }

        private void Say(string speaker, string line)
        {
            _speaker.text = speaker;
            _line.text = line;
        }

        private void BuildUI()
        {
            var go = new GameObject("CinematicCanvas");
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90; // below the HUD canvas, so its fade and end screen cover this
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;

            Bar(go.transform, new Vector2(0f, 0.90f), Vector2.one);
            Bar(go.transform, Vector2.zero, new Vector2(1f, 0.17f));

            Font font = Resources.Load<Font>("Fonts/TurkishUI");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _speaker = Label(go.transform, font, 20, new Color(1f, 0.82f, 0.36f), new Vector2(0.06f, 0.11f), new Vector2(0.94f, 0.165f), TextAnchor.MiddleCenter);
            _line = Label(go.transform, font, 24, Color.white, new Vector2(0.06f, 0.02f), new Vector2(0.94f, 0.115f), TextAnchor.MiddleCenter);
            Label(go.transform, font, 15, new Color(0.8f, 0.8f, 0.8f), new Vector2(0.70f, 0.92f), new Vector2(0.98f, 0.98f), TextAnchor.MiddleRight).text = "Boşluk: Geç";
        }

        private static void Bar(Transform parent, Vector2 min, Vector2 max)
        {
            var go = new GameObject("Letterbox");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = Color.black;
            Stretch(img.rectTransform, min, max);
        }

        private static Text Label(Transform parent, Font font, int size, Color color, Vector2 min, Vector2 max, TextAnchor align)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            Stretch(t.rectTransform, min, max);
            return t;
        }

        private static void Stretch(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
