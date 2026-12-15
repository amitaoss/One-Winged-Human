using System;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    [Serializable]
    public class GallerySlotView
    {
        public Button button;
        [Tooltip("Gambar thumbnail di dalam kotak (CG).")]
        public Image image;
        [Tooltip("Keterangan di bawah thumbnail.")]
        public Text label;
        [Tooltip("Bingkai / latar kotak (diwarnai berbeda untuk terbuka & terkunci). Boleh kosong.")]
        public Image frame;
    }

    /// <summary>
    /// Gallery 8 slot. Slot terkunci kalau di-tap = layar abu-abu "Kamu belum sampai ke sana."
    /// Slot terbuka kalau di-tap = gambar full-screen. Tap layar mana saja untuk kembali.
    /// </summary>
    public class GalleryUI : MonoBehaviour
    {
        public GameObject panel;
        public Button backButton;
        public GallerySlotView[] slots;

        [Header("Warna (boleh diubah)")]
        public Color slotUnlockedColor = new Color(0.14f, 0.26f, 0.15f, 0.97f);
        public Color slotLockedColor = new Color(0.08f, 0.13f, 0.09f, 0.85f);
        public Color captionColor = new Color(0.95f, 0.91f, 0.76f, 1f);
        public Color captionLockedColor = new Color(0.6f, 0.58f, 0.48f, 1f);
        public Color lockedThumbColor = new Color(0.04f, 0.07f, 0.05f, 1f);

        [Header("Viewer (gambar penuh)")]
        public GameObject viewerPanel;
        public Button viewerButton;      // seluruh layar viewer = tombol tutup
        public Image viewerImage;
        public Text viewerLabel;

        void Awake()
        {
            backButton.onClick.AddListener(Close);
            viewerButton.onClick.AddListener(CloseViewer);
            for (int i = 0; i < slots.Length; i++)
            {
                int index = i;
                slots[i].button.onClick.AddListener(delegate { OnSlotClicked(index); });
            }
            panel.SetActive(false);
            viewerPanel.SetActive(false);
        }

        public void Open()
        {
            Refresh();
            viewerPanel.SetActive(false);
            panel.SetActive(true);
        }

        public void Close()
        {
            panel.SetActive(false);
        }

        public bool IsOpen
        {
            get { return panel.activeSelf; }
        }

        public bool IsViewerOpen
        {
            get { return viewerPanel.activeSelf; }
        }

        public void CloseViewer()
        {
            viewerPanel.SetActive(false);
        }

        Sprite SpriteFor(GalleryEntry e, int index)
        {
            if (e == null) return null;
            return e.GetImage(SaveSystem.GetGalleryVariant(index));
        }

        GalleryEntry Entry(int i)
        {
            GameDatabase db = GameDatabase.Instance;
            if (db.gallery != null && i >= 0 && i < db.gallery.Count) return db.gallery[i];
            return null;
        }

        void Refresh()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                GallerySlotView v = slots[i];
                GalleryEntry e = Entry(i);
                bool unlocked = SaveSystem.IsGalleryUnlocked(i);
                string title = (e != null && !string.IsNullOrEmpty(e.title)) ? e.title : "Gambar " + (i + 1);
                Color col = e != null ? e.placeholderColor : new Color(1f, 0.72f, 0.72f, 1f);

                if (v.image != null)
                {
                    v.image.preserveAspect = true;
                    if (unlocked)
                    {
                        Sprite sp = SpriteFor(e, i);
                        v.image.sprite = sp;
                        v.image.color = sp != null ? Color.white : col;
                    }
                    else
                    {
                        // Terkunci: kotak masih kosong (gelap)
                        v.image.sprite = null;
                        v.image.color = lockedThumbColor;
                    }
                }

                if (v.frame != null) v.frame.color = unlocked ? slotUnlockedColor : slotLockedColor;

                if (v.label != null)
                {
                    v.label.gameObject.SetActive(true);
                    v.label.text = unlocked ? title : "Gambar " + (i + 1);
                    v.label.color = unlocked ? captionColor : captionLockedColor;
                }
            }
        }

        void OnSlotClicked(int index)
        {
            viewerPanel.SetActive(true);
            viewerImage.preserveAspect = true;
            if (SaveSystem.IsGalleryUnlocked(index))
            {
                GalleryEntry e = Entry(index);
                Sprite sp = SpriteFor(e, index);
                Color col = e != null ? e.placeholderColor : new Color(1f, 0.72f, 0.72f, 1f);
                string title = (e != null && !string.IsNullOrEmpty(e.title)) ? e.title : "Gambar " + (index + 1);
                UIHelpers.ApplyVisual(viewerImage, viewerLabel, sp, col, title);
            }
            else
            {
                viewerImage.sprite = null;
                viewerImage.color = lockedThumbColor;
                viewerLabel.gameObject.SetActive(true);
                viewerLabel.color = captionColor;
                viewerLabel.text = "Kamu belum sampai ke sana.";
            }
        }
    }
}
