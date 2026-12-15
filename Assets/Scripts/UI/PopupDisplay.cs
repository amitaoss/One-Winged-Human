using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Pop-up objek di tengah layar (hanya gambarnya), slide in dari bawah dan slide out ke bawah.
    /// Dipanggil dari naskah: POPUP: Nama Item  /  POPUP: hide
    /// Gambar diambil dari GameDatabase > Items (Popup Sprite, kalau kosong memakai Icon).
    /// </summary>
    public class PopupDisplay : MonoBehaviour
    {
        public RectTransform box;
        public Image image;
        public Text label;
        public float slideSeconds = 0.45f;
        public float slideDistance = 1000f;
        [Tooltip("Button pada objek pop-up, dipakai oleh POPUPTAP (pemain harus menyentuh objeknya). Kosong = sentuh layar mana saja.")]
        public Button tapButton;

        Vector2 shownPos;
        bool initialized;
        bool objectTapped;

        void Awake()
        {
            Init();
        }

        void Init()
        {
            if (initialized) return;
            initialized = true;
            shownPos = box.anchoredPosition;
            if (tapButton != null) tapButton.onClick.AddListener(OnObjectTapped);
            if (image != null) image.raycastTarget = false;
            box.gameObject.SetActive(false);
        }

        void OnObjectTapped()
        {
            objectTapped = true;
        }

        public bool HasTapButton
        {
            get { return tapButton != null; }
        }

        /// <summary>Menunggu pemain menyentuh objek pop-up (objek berdenyut pelan).</summary>
        public IEnumerator WaitForObjectTapRoutine()
        {
            Init();
            objectTapped = false;
            if (image != null) image.raycastTarget = true;
            float t = 0f;
            while (!objectTapped)
            {
                t += Time.deltaTime;
                float s = 1f + 0.04f * Mathf.Sin(t * 4f);
                box.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            box.localScale = Vector3.one;
            if (image != null) image.raycastTarget = false;
        }

        /// <summary>Mengganti gambar pop-up dengan item lain (efek balik cepat).</summary>
        public IEnumerator SwapRoutine(string itemName)
        {
            Init();
            float half = 0.15f;
            float t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                box.localScale = new Vector3(Mathf.Lerp(1f, 0f, Mathf.Clamp01(t / half)), 1f, 1f);
                yield return null;
            }

            ItemEntry entry = GameDatabase.Instance.FindItem(itemName);
            Sprite sp = null;
            if (entry != null) sp = entry.popupSprite != null ? entry.popupSprite : entry.icon;
            Color col = entry != null ? entry.placeholderColor : UIHelpers.ColorFromName(itemName);
            UIHelpers.ApplyVisual(image, label, sp, col, itemName);

            t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                box.localScale = new Vector3(Mathf.Lerp(0f, 1f, Mathf.Clamp01(t / half)), 1f, 1f);
                yield return null;
            }
            box.localScale = Vector3.one;
        }

        public void HideInstant()
        {
            Init();
            StopAllCoroutines();
            box.anchoredPosition = shownPos;
            box.localScale = Vector3.one;
            if (image != null) image.raycastTarget = false;
            box.gameObject.SetActive(false);
        }

        public IEnumerator ShowRoutine(string itemName)
        {
            Init();
            ItemEntry entry = GameDatabase.Instance.FindItem(itemName);
            Sprite sp = null;
            if (entry != null) sp = entry.popupSprite != null ? entry.popupSprite : entry.icon;
            Color col = entry != null ? entry.placeholderColor : UIHelpers.ColorFromName(itemName);
            UIHelpers.ApplyVisual(image, label, sp, col, itemName);

            Vector2 hidden = shownPos + new Vector2(0f, -slideDistance);
            box.anchoredPosition = hidden;
            box.gameObject.SetActive(true);
            yield return StartCoroutine(Slide(hidden, shownPos));
        }

        public IEnumerator HideRoutine()
        {
            Init();
            if (!box.gameObject.activeSelf) yield break;
            Vector2 hidden = shownPos + new Vector2(0f, -slideDistance);
            yield return StartCoroutine(Slide(shownPos, hidden));
            box.gameObject.SetActive(false);
            box.anchoredPosition = shownPos;
        }

        IEnumerator Slide(Vector2 from, Vector2 to)
        {
            float t = 0f;
            while (t < slideSeconds)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / slideSeconds));
                box.anchoredPosition = Vector2.Lerp(from, to, k);
                yield return null;
            }
            box.anchoredPosition = to;
        }
    }
}
