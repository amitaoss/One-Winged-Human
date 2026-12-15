#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman.EditorTools
{
    /// <summary>
    /// Menu: One Winged Human > Pulihkan Tombol dan Panel Gallery (Main Menu).
    /// Mengembalikan tombol Gallery dan panel Gallery yang hilang di scene MainMenu, lalu menyambungkannya lagi ke MainMenuUI.
    /// Hanya membuat bagian yang HILANG (yang masih ada tidak diganti), jadi aman dijalankan kapan saja.
    /// Hasilnya langsung bergaya sama dengan Save &amp; Load / Sound Settings.
    /// </summary>
    public static class GalleryRestoreTool
    {
        static readonly Color Cream = new Color(0.95f, 0.91f, 0.76f, 1f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.45f, 1f);
        static readonly Color PanelColor = new Color(0.04f, 0.08f, 0.05f, 0.97f);
        static readonly Color ViewerColor = new Color(0.02f, 0.04f, 0.03f, 0.97f);
        static readonly Color Border = new Color(0.78f, 0.62f, 0.27f, 0.85f);

        [MenuItem("One Winged Human/Pulihkan Tombol dan Panel Gallery (Main Menu)")]
        public static void Restore()
        {
            MainMenuUI main = Object.FindObjectOfType<MainMenuUI>(true);
            if (main == null)
            {
                EditorUtility.DisplayDialog("Gallery", "Buka scene MainMenu dulu, lalu jalankan menu ini lagi.", "OK");
                return;
            }
            if (main.continueButton == null || main.quitButton == null)
            {
                EditorUtility.DisplayDialog("Gallery", "Tombol Continue / Quit di MainMenuUI juga kosong. Perbaiki itu dulu (atau kirim screenshot Inspector MainMenuUI ke Claude).", "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Pulihkan Gallery");
            string report = "";

            Transform canvas = main.continueButton.GetComponentInParent<Canvas>().rootCanvas.transform;
            Text menuLabel = main.continueButton.GetComponentInChildren<Text>(true);
            Font font = menuLabel != null ? menuLabel.font : null;
            Sprite btnSprite = main.continueButton.image != null ? main.continueButton.image.sprite : null;

            // ---- 1) Tombol Gallery
            if (main.galleryButton == null)
            {
                Transform existing = FindDeep(canvas, "GalleryButton");
                Button b = existing != null ? existing.GetComponent<Button>() : null;
                if (b == null)
                {
                    GameObject clone = (GameObject)Object.Instantiate(main.quitButton.gameObject, main.quitButton.transform.parent, false);
                    Undo.RegisterCreatedObjectUndo(clone, "Tombol Gallery");
                    clone.name = "GalleryButton";
                    b = clone.GetComponent<Button>();
                    for (int i = b.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                        UnityEventTools.RemovePersistentListener(b.onClick, i);
                    Text label = clone.GetComponentInChildren<Text>(true);
                    if (label != null) label.text = "Gallery";
                    // posisi lama: kolom kiri baris ketiga (sejajar tombol Quit)
                    RectTransform r = (RectTransform)clone.transform;
                    r.anchorMin = r.anchorMax = new Vector2(0.2f, 0.52f);
                    r.pivot = new Vector2(0.5f, 0.5f);
                    r.anchoredPosition = new Vector2(819f, -294f);
                    r.sizeDelta = new Vector2(400f, 120f);
                    report += "- Tombol Gallery dibuat ulang (disalin dari tombol Quit).\n";
                }
                else
                {
                    report += "- Tombol Gallery yang masih ada di scene disambungkan lagi.\n";
                }
                Undo.RecordObject(main, "Gallery button");
                main.galleryButton = b;
            }

            // ---- 2) Panel Gallery
            GalleryUI g = main.gallery;
            if (g == null) g = Object.FindObjectOfType<GalleryUI>(true);
            if (g != null && !IsComplete(g))
            {
                Undo.DestroyObjectImmediate(g.gameObject);
                g = null;
                report += "- Panel Gallery lama rusak (referensi kosong), dibuat ulang.\n";
            }
            if (g == null)
            {
                g = BuildGallery(canvas, font, btnSprite);
                report += "- Panel Gallery dibuat ulang.\n";
            }
            Undo.RecordObject(main, "Gallery panel");
            main.gallery = g;

            EditorUtility.SetDirty(main);
            EditorSceneManager.MarkSceneDirty(main.gameObject.scene);
            if (report.Length == 0) report = "Tombol dan panel Gallery sudah lengkap, tidak ada yang perlu dipulihkan.\n";
            EditorUtility.DisplayDialog("Gallery", report + "\nJangan lupa simpan scene (Ctrl+S).", "OK");
        }

        static bool IsComplete(GalleryUI g)
        {
            if (g.panel == null || g.backButton == null || g.viewerPanel == null || g.viewerButton == null || g.viewerImage == null || g.viewerLabel == null) return false;
            if (g.slots == null || g.slots.Length == 0) return false;
            for (int i = 0; i < g.slots.Length; i++)
                if (g.slots[i] == null || g.slots[i].button == null || g.slots[i].image == null || g.slots[i].label == null) return false;
            return true;
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform f = FindDeep(root.GetChild(i), name);
                if (f != null) return f;
            }
            return null;
        }

        // ------------------------------------------------------------ bangun panel dari nol

        static GalleryUI BuildGallery(Transform canvas, Font font, Sprite btnSprite)
        {
            GameObject rootGo = NewUI("Gallery", canvas);
            Undo.RegisterCreatedObjectUndo(rootGo, "Gallery");
            Stretch(rootGo);
            GalleryUI g = rootGo.AddComponent<GalleryUI>();

            // Panel
            GameObject panel = NewUI("Panel", rootGo.transform);
            Stretch(panel);
            Image pimg = panel.AddComponent<Image>();
            pimg.color = PanelColor;
            g.panel = panel;

            MakeText("Title", panel.transform, font, "Gallery", 76, TextAnchor.MiddleLeft, Gold, 0.04f, 0.88f, 0.80f, 0.98f);

            // Tombol Back (kolom kiri)
            GameObject back = NewUI("BackButton", panel.transform);
            SetAnchors(back, 0.03f, 0.68f, 0.25f, 0.80f);
            Image bimg = back.AddComponent<Image>();
            if (btnSprite != null) { bimg.sprite = btnSprite; bimg.preserveAspect = true; bimg.color = Color.white; }
            else { bimg.color = new Color(0.16f, 0.30f, 0.17f, 1f); AddOutline(back); }
            Button bb = back.AddComponent<Button>();
            bb.targetGraphic = bimg;
            MakeText("Label", back.transform, font, "Back", 44, TextAnchor.MiddleCenter, Cream, 0.08f, 0.10f, 0.92f, 0.90f);
            g.backButton = bb;

            // 8 kotak gambar (4 kolom x 2 baris)
            const float ax0 = 0.28f, ax1 = 0.97f, ay0 = 0.16f, ay1 = 0.84f;
            int cols = 4, rows = 2;
            g.slots = new GallerySlotView[8];
            for (int i = 0; i < 8; i++)
            {
                int col = i % cols, row = i / cols;
                float cw = (ax1 - ax0) / cols, ch = (ay1 - ay0) / rows;
                float x0 = ax0 + col * cw, y1 = ay1 - row * ch;
                GameObject slot = NewUI("Slot" + (i + 1), panel.transform);
                SetAnchors(slot, x0, y1 - ch, x0 + cw, y1);
                RectTransform sr = (RectTransform)slot.transform;
                sr.offsetMin = new Vector2(10f, 60f);
                sr.offsetMax = new Vector2(-10f, -60f);
                Image bg = slot.AddComponent<Image>();
                bg.color = new Color(0.14f, 0.26f, 0.15f, 0.97f);
                AddOutline(slot);
                Button sb = slot.AddComponent<Button>();
                sb.targetGraphic = bg;

                GameObject th = NewUI("Thumb", slot.transform);
                SetAnchors(th, 0.04f, 0.22f, 0.96f, 0.96f);
                Image thumb = th.AddComponent<Image>();
                thumb.raycastTarget = false;
                thumb.preserveAspect = true;

                Text label = MakeText("Label", slot.transform, font, "Gambar " + (i + 1), 34, TextAnchor.MiddleCenter, Cream, 0.04f, 0.02f, 0.96f, 0.22f);

                GallerySlotView v = new GallerySlotView();
                v.button = sb; v.image = thumb; v.label = label; v.frame = bg;
                g.slots[i] = v;
            }

            // Viewer (gambar penuh)
            GameObject viewer = NewUI("Viewer", rootGo.transform);
            Stretch(viewer);
            Image vimg = viewer.AddComponent<Image>();
            vimg.color = ViewerColor;
            Button vb = viewer.AddComponent<Button>();
            vb.targetGraphic = vimg;
            g.viewerPanel = viewer;
            g.viewerButton = vb;

            GameObject pic = NewUI("Image", viewer.transform);
            SetAnchors(pic, 0.04f, 0.10f, 0.96f, 0.94f);
            Image picImg = pic.AddComponent<Image>();
            picImg.raycastTarget = false;
            picImg.preserveAspect = true;
            g.viewerImage = picImg;

            g.viewerLabel = MakeText("Label", viewer.transform, font, "", 52, TextAnchor.MiddleCenter, Cream, 0.1f, 0.4f, 0.9f, 0.6f);
            MakeText("Hint", viewer.transform, font, "Tap layar mana saja untuk kembali", 36, TextAnchor.MiddleCenter, Gold, 0.2f, 0.01f, 0.8f, 0.09f);

            panel.SetActive(false);
            viewer.SetActive(false);
            return g;
        }

        // ---- helper

        static GameObject NewUI(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        static void Stretch(GameObject go)
        {
            RectTransform r = (RectTransform)go.transform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }

        static void SetAnchors(GameObject go, float x0, float y0, float x1, float y1)
        {
            RectTransform r = (RectTransform)go.transform;
            r.anchorMin = new Vector2(x0, y0);
            r.anchorMax = new Vector2(x1, y1);
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }

        static void AddOutline(GameObject go)
        {
            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = Border;
            ol.effectDistance = new Vector2(2, -2);
        }

        static Text MakeText(string name, Transform parent, Font font, string text, int size, TextAnchor anchor, Color color, float x0, float y0, float x1, float y1)
        {
            GameObject go = NewUI(name, parent);
            SetAnchors(go, x0, y0, x1, y1);
            Text t = go.AddComponent<Text>();
            if (font != null) t.font = font;
            t.text = text;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 14;
            t.resizeTextMaxSize = size;
            return t;
        }
    }
}
#endif
