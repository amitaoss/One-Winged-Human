using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Satu kelopak putih. Image di objek ini = kelopak putih; 'Black Sprite' = siluet hitam yang sama bentuknya
    /// (ditampilkan di kotak bawah saat kelopak ini yang harus dicari).
    /// </summary>
    public class PatternPetal : MonoBehaviour, IPointerClickHandler
    {
        public string petalName = "Kelopak";
        public Sprite blackSprite;

        PatternGame game;

        public void Setup(PatternGame owner)
        {
            game = owner;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (game != null) game.OnPetalTapped(this);
        }

        public IEnumerator ShakeRoutine(float seconds, float strength)
        {
            RectTransform rt = (RectTransform)transform;
            Vector2 start = rt.anchoredPosition;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float x = Mathf.Sin(t * 80f) * strength * (1f - Mathf.Clamp01(t / seconds));
                rt.anchoredPosition = start + new Vector2(x, 0f);
                yield return null;
            }
            rt.anchoredPosition = start;
        }

        public IEnumerator DisappearRoutine(float seconds)
        {
            CanvasGroup cg = GetComponent<CanvasGroup>();
            if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
            Image img = GetComponent<Image>();
            if (img != null) img.raycastTarget = false;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / seconds);
                cg.alpha = 1f - k;
                float s = Mathf.Lerp(1f, 1.25f, k);
                transform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
