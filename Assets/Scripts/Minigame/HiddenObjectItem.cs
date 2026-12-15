using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Satu objek di level hidden-object.
    /// isTarget = true  -> objek yang harus dicari (bisa di-tap, masuk daftar bawah layar).
    /// isTarget = false -> pelengkap / pengecoh (tidak bisa di-tap).
    /// Image di objek ini = gambar objek (ganti sprite-nya di Inspector).
    /// </summary>
    public class HiddenObjectItem : MonoBehaviour, IPointerClickHandler
    {
        public string objectName = "Objek";
        [Tooltip("Dicentang = objek ini BOLEH jadi yang dicari (masuk 'pool' yang diacak tiap permainan). Tidak dicentang = selalu pengecoh.")]
        public bool isTarget = true;
        [Tooltip("Dicentang = objek ini WAJIB selalu jadi yang dicari (mis. Keranjang di Prolog, Sisir di Chapter 2).")]
        public bool alwaysTarget = false;
        [Tooltip("Objek RAHASIA: bisa di-tap tapi TIDAK masuk daftar nama. Masuk ke kotak '?' di inventory (membuka Secret Ending).")]
        public bool isSecret = false;
        [Tooltip("Nama item di inventory untuk objek rahasia (harus ada di GameDatabase > Items). Kosong = memakai Object Name.")]
        public string secretItemName = "";

        /// <summary>Apakah objek ini yang dicari pada permainan SAAT INI (hasil pengacakan).</summary>
        public bool IsActiveTarget { get; private set; }

        public bool Found { get; private set; }
        public bool Glossy { get; private set; }

        HiddenObjectGame game;
        Image image;
        Image hintOverlay;
        Image glossOverlay;
        CanvasGroup group;
        float hintUntil;
        Sprite hintSpriteRef;
        Sprite glossSpriteRef;

        public string InventoryName
        {
            get { return string.IsNullOrEmpty(secretItemName) ? objectName : secretItemName; }
        }

        public void Setup(HiddenObjectGame owner, Sprite hintSprite, Sprite glossSprite, bool activeTarget)
        {
            game = owner;
            hintSpriteRef = hintSprite;
            glossSpriteRef = glossSprite;
            IsActiveTarget = false;
            image = GetComponent<Image>();

            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();

            if (isSecret)
            {
                if (image != null) image.raycastTarget = true;   // bisa di-tap, tapi tidak masuk daftar
                return;
            }

            if (image != null) image.raycastTarget = false;
            if (activeTarget) ActivateAsTarget();
        }

        /// <summary>Menjadikan objek ini target yang bisa di-tap (juga dipakai saat kelompok daftar berikutnya muncul).</summary>
        public void ActivateAsTarget()
        {
            IsActiveTarget = true;
            if (image != null) image.raycastTarget = true;
            if (hintOverlay == null) hintOverlay = MakeOverlay("HintOverlay", new Color(1f, 0.9f, 0.2f, 0f), hintSpriteRef, 18f);
            if (glossOverlay == null) glossOverlay = MakeOverlay("GlossOverlay", new Color(1f, 1f, 1f, 0f), glossSpriteRef, 0f);
        }

        Image MakeOverlay(string overlayName, Color color, Sprite sprite, float grow)
        {
            GameObject go = new GameObject(overlayName, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-grow, -grow);
            rt.offsetMax = new Vector2(grow, grow);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (Found || game == null) return;
            if (isSecret)
            {
                game.OnSecretTapped(this);
                return;
            }
            if (!IsActiveTarget) return;
            game.OnItemTapped(this);
        }

        /// <summary>Petunjuk dari tombol Hint: berkedip kuning beberapa detik.</summary>
        public void ShowHint(float seconds)
        {
            hintUntil = Time.time + seconds;
        }

        /// <summary>Petunjuk otomatis (20 detik tanpa menemukan objek): efek glossy sampai objek ditemukan.</summary>
        public void SetGlossy(bool on)
        {
            Glossy = on;
        }

        void Update()
        {
            if (Found) return;
            float t = Time.time;
            if (glossOverlay != null)
            {
                float a = Glossy ? 0.15f + 0.25f * (0.5f + 0.5f * Mathf.Sin(t * 4f)) : 0f;
                Color c = glossOverlay.color;
                c.a = a;
                glossOverlay.color = c;
            }
            if (hintOverlay != null)
            {
                bool on = t < hintUntil;
                float a = on ? 0.25f + 0.35f * (0.5f + 0.5f * Mathf.Sin(t * 9f)) : 0f;
                Color c = hintOverlay.color;
                c.a = a;
                hintOverlay.color = c;
            }
        }

        public void MarkFound()
        {
            Found = true;
            Glossy = false;
            if (image != null) image.raycastTarget = false;
            StartCoroutine(FoundRoutine());
        }

        IEnumerator FoundRoutine()
        {
            float t = 0f;
            const float dur = 0.35f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                float s = 1f + 0.4f * k;
                transform.localScale = new Vector3(s, s, 1f);
                group.alpha = 1f - k;
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
