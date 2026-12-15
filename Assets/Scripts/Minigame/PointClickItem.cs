using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Satu objek di level point-and-click. Image di objek ini = gambarnya (ganti Source Image di Inspector).
    /// Hanya objek yang dipakai di 'Steps' yang bisa di-tap; sisanya hanya hiasan.
    /// </summary>
    public class PointClickItem : MonoBehaviour, IPointerClickHandler
    {
        public string objectName = "Objek";

        [Header("Pengecoh (variasi)")]
        [Tooltip("Centang = objek hiasan yang bisa di-tap kapan saja. Kalau di-tap, ia bertukar tempat dengan objek lain di grup yang sama. Tidak memengaruhi urutan langkah.")]
        public bool isDecoy;
        [Tooltip("Nama grup tukar-tempat. Pengecoh dengan grup yang sama saling bertukar posisi. Kosong = hanya melompat di tempat.")]
        public string swapGroup = "";

        [Header("Tampilan")]
        [Tooltip("Centang = disembunyikan saat level mulai (dimunculkan lewat 'Show Objects' pada sebuah langkah).")]
        public bool startHidden;

        /// <summary>True selama objek ini sedang bergerak (supaya tidak diacak dua kali).</summary>
        public bool IsBusy { get; set; }

        PointClickGame game;
        Image image;

        public void Setup(PointClickGame owner, bool interactive)
        {
            game = owner;
            image = GetComponent<Image>();
            SetInteractive(interactive);
            if (startHidden) gameObject.SetActive(false);
        }

        public void SetInteractive(bool on)
        {
            if (image != null) image.raycastTarget = on;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (game != null) game.OnItemTapped(this);
        }

        public IEnumerator MoveRoutine(Vector3 toPos, Vector3 toScale, float seconds)
        {
            RectTransform rt = (RectTransform)transform;
            Vector3 fromPos = rt.position;
            Vector3 fromScale = rt.localScale;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / seconds));
                rt.position = Vector3.Lerp(fromPos, toPos, k);
                rt.localScale = Vector3.Lerp(fromScale, toScale, k);
                yield return null;
            }
            rt.position = toPos;
            rt.localScale = toScale;
        }

        /// <summary>Melompat ke posisi (world) lain dengan lengkung ke atas setinggi 'height'.</summary>
        public IEnumerator HopRoutine(Vector3 toPos, float seconds, float height)
        {
            RectTransform rt = (RectTransform)transform;
            Vector3 from = rt.position;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / seconds);
                float k = Mathf.SmoothStep(0f, 1f, u);
                float arc = Mathf.Sin(u * Mathf.PI) * height;
                rt.position = Vector3.Lerp(from, toPos, k) + new Vector3(0f, arc, 0f);
                yield return null;
            }
            rt.position = toPos;
        }

        /// <summary>Muncul / menghilang perlahan. Dijalankan dari PointClickGame (bukan dari objek ini) karena objek bisa nonaktif.</summary>
        public IEnumerator FadeRoutine(bool show, float seconds)
        {
            CanvasGroup cg = GetComponent<CanvasGroup>();
            if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
            if (show)
            {
                gameObject.SetActive(true);
                cg.alpha = 0f;
            }
            else if (!gameObject.activeSelf)
            {
                yield break;
            }

            float from = cg.alpha;
            float to = show ? 1f : 0f;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                cg.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / seconds));
                yield return null;
            }
            cg.alpha = to;
            if (!show) gameObject.SetActive(false);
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
    }
}
