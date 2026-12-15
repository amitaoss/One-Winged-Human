using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Lapisan hitam yang menutupi SELURUH layar (background, karakter, dan kotak dialog) untuk transisi pelan.
    /// Dipakai oleh perintah naskah FADEOUT: detik. Hilang otomatis saat BG berikutnya.
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        public Image image;

        void Awake()
        {
            ResetInstant();
        }

        public void ResetInstant()
        {
            StopAllCoroutines();
            SetAlpha(0f);
        }

        public IEnumerator FadeTo(float target, float seconds)
        {
            float from = image.color.a;
            image.gameObject.SetActive(true);
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                SetAlpha(Mathf.Lerp(from, target, Mathf.Clamp01(t / seconds)));
                yield return null;
            }
            SetAlpha(target);
        }

        void SetAlpha(float a)
        {
            Color c = image.color;
            c.a = a;
            image.color = c;
            image.gameObject.SetActive(a > 0.001f);
        }
    }
}
