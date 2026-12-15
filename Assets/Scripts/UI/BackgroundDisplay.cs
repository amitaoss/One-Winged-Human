using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Background / CG. ...
    /// </summary>
    public class BackgroundDisplay : MonoBehaviour
    {
        public Image bgImage;
        public Text bgLabel;
        public Image ghostImage;
        public Image whiteOverlay;
        public Image fader;
        public float fadeDuration = 0.3f;
        public float blurSpeed = 3f;
        [Range(0f, 1f)] public float whiteMaxAlpha = 0.22f;   // BlurWhite
        [Range(0f, 1f)] public float ghostMaxAlpha = 0.55f;   // BlurGhost

        string currentName;
        float blurTarget;
        float blurAmount;

        // pan
        PanMode panMode = PanMode.None;
        float panSeconds = 20f;
        float panZoom = 1.15f;
        bool panLoop;
        float panTime;

        void Awake()
        {
            SetFader(1f);   // mulai dari hitam, lalu fade-in saat BG pertama
        }

        public IEnumerator ChangeRoutine(string bgName)
        {
            if (currentName != null && UIHelpers.SameName(currentName, bgName)) yield break;
            if (currentName != null) yield return StartCoroutine(Fade(0f, 1f));
            Apply(bgName);
            currentName = bgName;
            yield return StartCoroutine(Fade(1f, 0f));
        }

        void Apply(string bgName)
        {
            BackgroundEntry entry = GameDatabase.Instance.FindBackground(bgName);
            Sprite sp = entry != null ? entry.sprite : null;
            Color col = entry != null ? entry.placeholderColor : UIHelpers.ColorFromName(bgName);
            UIHelpers.ApplyVisual(bgImage, bgLabel, sp, col, "BG: " + bgName);
            ghostImage.sprite = bgImage.sprite;
            ResetBlur();

            // Efek pan (kalau diatur untuk BG ini)
            panMode = entry != null ? entry.pan : PanMode.None;
            panSeconds = (entry != null && entry.panSeconds > 0.1f) ? entry.panSeconds : 20f;
            panZoom = (entry != null && entry.panZoom > 1f) ? entry.panZoom : 1.15f;
            panLoop = entry != null && entry.panLoop;
            panTime = 0f;
            ApplyPan();
        }

        public void SetBlur(bool on)
        {
            blurTarget = on ? 1f : 0f;
        }

        public void ResetBlur()
        {
            blurTarget = 0f;
            blurAmount = 0f;
            ghostImage.gameObject.SetActive(false);
            whiteOverlay.gameObject.SetActive(false);
        }

        // Menghitung posisi & skala BG saat ini (diam atau bergeser)
        void CurrentPan(out Vector2 offset, out float scale)
        {
            offset = Vector2.zero;
            scale = 1f;
            if (panMode == PanMode.None) return;

            float t = panLoop ? Mathf.PingPong(panTime / panSeconds, 1f) : Mathf.Clamp01(panTime / panSeconds);
            float slack = bgImage.rectTransform.rect.width * (panZoom - 1f) * 0.5f;
            float x = Mathf.Lerp(-slack, slack, t);
            if (panMode == PanMode.MoveLeft) x = -x;
            offset = new Vector2(x, 0f);
            scale = panZoom;
        }

        void ApplyPan()
        {
            Vector2 offset;
            float scale;
            CurrentPan(out offset, out scale);
            bgImage.rectTransform.anchoredPosition = offset;
            bgImage.rectTransform.localScale = new Vector3(scale, scale, 1f);
        }

        void Update()
        {
            if (panMode != PanMode.None) panTime += Time.deltaTime;
            Vector2 panOffset;
            float panScale;
            CurrentPan(out panOffset, out panScale);
            bgImage.rectTransform.anchoredPosition = panOffset;
            bgImage.rectTransform.localScale = new Vector3(panScale, panScale, 1f);

            blurAmount = Mathf.MoveTowards(blurAmount, blurTarget, blurSpeed * Time.deltaTime);
            bool on = blurAmount > 0.001f;
            ghostImage.gameObject.SetActive(on);
            whiteOverlay.gameObject.SetActive(on);
            if (!on) return;

            Color c = bgImage.color;
            c.a = ghostMaxAlpha * blurAmount;;
            ghostImage.color = c;
            ghostImage.sprite = bgImage.sprite;

            float t = Time.time;
            Vector2 wobble = new Vector2(Mathf.Sin(t * 2.1f) * 14f, Mathf.Cos(t * 1.7f) * 10f) * blurAmount;
            ghostImage.rectTransform.anchoredPosition = panOffset + wobble;
            float s = panScale * (1f + 0.04f * blurAmount);
            ghostImage.rectTransform.localScale = new Vector3(s, s, 1f);

            Color w = whiteOverlay.color;
            w.a = whiteMaxAlpha * blurAmount;
            whiteOverlay.color = w;
        }

        IEnumerator Fade(float from, float to)
        {
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.deltaTime;
                SetFader(Mathf.Lerp(from, to, Mathf.Clamp01(t / fadeDuration)));
                yield return null;
            }
            SetFader(to);
        }

        void SetFader(float a)
        {
            Color c = fader.color;
            c.a = a;
            fader.color = c;
        }
    }
}
