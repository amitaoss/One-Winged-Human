using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Menu Save &amp; Load (dipakai Main Menu dan Pause Menu).
    /// Objeknya dibangun SEKALI lewat menu "One Winged Human > Bangun Save &amp; Load + Sound Settings" dan tersimpan di scene,
    /// jadi semua gambar, posisi, ukuran, warna, dan teksnya bisa kamu ubah langsung di Unity.
    /// Script ini hanya mengisi isi slot/chapter dan menjalankan tombolnya.
    /// Tab: SAVE (hanya di Pause Menu), LOAD, CHAPTER SELECT. 12 slot (3 kolom x 4 baris).
    /// </summary>
    public class SaveLoadUI : MonoBehaviour
    {
        public enum Tab { Save, Load, Chapter }

        [Serializable]
        public class SlotView
        {
            public Button button;
            public Image bg;
            public Text title;
            public Text info;
            public Button deleteButton;
        }

        [Serializable]
        public class ChapterView
        {
            public Button button;
            public Image bg;
            public Image thumb;
            public Text label;
        }

        [Header("Mode")]
        [Tooltip("Centang kalau panel ini ada di Game scene (Pause Menu): tab SAVE tersedia.")]
        public bool inGame;
        [Tooltip("HANYA untuk uji coba: membuka semua chapter. Matikan untuk versi rilis.")]
        public bool unlockAllForTesting;

        [Header("Warna (boleh diubah)")]
        public Color slotUsedColor = new Color(0.14f, 0.26f, 0.15f, 0.97f);
        public Color slotEmptyColor = new Color(0.08f, 0.13f, 0.09f, 0.85f);
        public Color tabActiveColor = Color.white;
        public Color tabInactiveColor = new Color(0.5f, 0.5f, 0.5f, 1f);
        public Color tabLabelActiveColor = new Color(1f, 0.85f, 0.45f, 1f);
        public Color tabLabelInactiveColor = new Color(0.75f, 0.73f, 0.62f, 1f);
        [Tooltip("Warna gambar chapter yang masih terkunci.")]
        public Color lockedTint = new Color(0.3f, 0.3f, 0.3f, 1f);

        [Header("Referensi (diisi otomatis oleh menu Bangun)")]
        public Button backButton;
        public Tab[] tabOfIndex;
        public Button[] tabButtons;
        public Image[] tabImages;
        public Text[] tabLabels;
        public GameObject slotsRoot;
        public GameObject chapterRoot;
        public SlotView[] slotViews;
        public ChapterView[] chapterViews;
        public Text toastText;
        public GameObject confirmRoot;
        public Text confirmMessage;
        public Text confirmYesLabel;
        public Text confirmNoLabel;
        public Button confirmYesButton;
        public Button confirmNoButton;

        // ---- hanya dipakai saat membangun
        Font font;
        Sprite buttonSprite;

        // ---- state runtime
        Tab tab = Tab.Load;
        bool inited;
        Action confirmAction;
        Coroutine toastRoutine;

        static readonly Color Cream = new Color(0.95f, 0.91f, 0.76f, 1f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.45f, 1f);
        static readonly Color PanelColor = new Color(0.04f, 0.08f, 0.05f, 0.97f);
        static readonly Color Border = new Color(0.78f, 0.62f, 0.27f, 0.85f);

        public bool IsOpen
        {
            get { return gameObject.activeSelf; }
        }

        // ============================================================ inisialisasi runtime

        /// <summary>Dipanggil pemilik (Main Menu / Pause Menu) saat scene mulai: pasang tombol lalu sembunyikan panel.</summary>
        public void Prepare()
        {
            EnsureInit();
            gameObject.SetActive(false);
        }

        void EnsureInit()
        {
            if (inited) return;
            inited = true;

            if (backButton != null) backButton.onClick.AddListener(Close);

            if (tabButtons != null)
            {
                for (int i = 0; i < tabButtons.Length; i++)
                {
                    if (tabButtons[i] == null) continue;
                    int idx = i;
                    tabButtons[i].onClick.AddListener(delegate { SetTab(tabOfIndex[idx]); });
                }
            }

            if (slotViews != null)
            {
                for (int i = 0; i < slotViews.Length; i++)
                {
                    int index = i;
                    SlotView v = slotViews[i];
                    if (v.button != null) v.button.onClick.AddListener(delegate { OnSlot(index); });
                    if (v.deleteButton != null) v.deleteButton.onClick.AddListener(delegate { OnDelete(index); });
                }
            }

            if (chapterViews != null)
            {
                for (int i = 0; i < chapterViews.Length; i++)
                {
                    int index = i;
                    if (chapterViews[i].button != null) chapterViews[i].button.onClick.AddListener(delegate { OnChapter(index); });
                }
            }

            if (confirmYesButton != null) confirmYesButton.onClick.AddListener(OnConfirmYes);
            if (confirmNoButton != null) confirmNoButton.onClick.AddListener(CloseConfirm);
        }

        // ============================================================ buka / tutup

        /// <summary>Buka panel. Di Main Menu tab SAVE tidak ada, jadi Tab.Save otomatis menjadi Load.</summary>
        public void Open(Tab startTab)
        {
            EnsureInit();
            if (!inGame && startTab == Tab.Save) startTab = Tab.Load;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            CloseConfirm();
            if (toastText != null) toastText.gameObject.SetActive(false);
            SetTab(startTab);
        }

        public void Close()
        {
            CloseConfirm();
            gameObject.SetActive(false);
        }

        /// <summary>Dipanggil saat tombol Back / Escape. Return true kalau ada yang ditutup.</summary>
        public bool HandleBack()
        {
            if (!IsOpen) return false;
            if (confirmRoot != null && confirmRoot.activeSelf) CloseConfirm();
            else Close();
            return true;
        }

        int TabIndexOf(Tab t)
        {
            if (tabOfIndex == null) return -1;
            for (int i = 0; i < tabOfIndex.Length; i++)
                if (tabOfIndex[i] == t) return i;
            return -1;
        }

        void SetTab(Tab t)
        {
            tab = t;
            if (tabOfIndex != null)
            {
                for (int i = 0; i < tabOfIndex.Length; i++)
                {
                    bool active = tabOfIndex[i] == t;
                    if (tabImages != null && i < tabImages.Length && tabImages[i] != null)
                        tabImages[i].color = active ? tabActiveColor : tabInactiveColor;
                    if (tabLabels != null && i < tabLabels.Length && tabLabels[i] != null)
                        tabLabels[i].color = active ? tabLabelActiveColor : tabLabelInactiveColor;
                }
            }
            if (slotsRoot != null) slotsRoot.SetActive(t != Tab.Chapter);
            if (chapterRoot != null) chapterRoot.SetActive(t == Tab.Chapter);
            Refresh();
        }

        void Refresh()
        {
            if (tab == Tab.Chapter) RefreshChapters();
            else RefreshSlots();
        }

        // ============================================================ slot

        void RefreshSlots()
        {
            bool canSave = SaveSystem.Data.hasSave;
            for (int i = 0; i < slotViews.Length; i++)
            {
                SlotView v = slotViews[i];
                SaveSlotData s = SaveSlots.Get(i);
                string num = (i + 1).ToString("00");
                if (s.used)
                {
                    v.title.text = num + " - " + ChapterInfo.DisplayName(s.script);
                    v.info.text = s.savedAt;
                    v.bg.color = slotUsedColor;
                }
                else
                {
                    v.title.text = num + " - Empty Slot";
                    v.info.text = tab == Tab.Save ? "Tekan untuk menyimpan di sini" : "";
                    v.bg.color = slotEmptyColor;
                }
                v.button.interactable = tab == Tab.Save ? canSave : s.used;
                if (v.deleteButton != null) v.deleteButton.gameObject.SetActive(s.used);
            }
        }

        void OnSlot(int index)
        {
            SaveSlotData s = SaveSlots.Get(index);
            string num = (index + 1).ToString("00");
            if (tab == Tab.Save)
            {
                if (s.used)
                    ShowConfirm("Timpa Slot " + num + "?\n(" + ChapterInfo.DisplayName(s.script) + ", " + s.savedAt + ")", "Timpa", "Batal", delegate { DoSave(index); });
                else
                    DoSave(index);
            }
            else if (tab == Tab.Load)
            {
                if (!s.used) return;
                if (inGame)
                    ShowConfirm("Muat Slot " + num + "?\nProgres yang belum disimpan akan hilang.", "Muat", "Batal", delegate { DoLoad(index); });
                else
                    DoLoad(index);
            }
        }

        void OnDelete(int index)
        {
            string num = (index + 1).ToString("00");
            ShowConfirm("Hapus Slot " + num + "?", "Hapus", "Batal", delegate
            {
                SaveSlots.Delete(index);
                RefreshSlots();
            });
        }

        void DoSave(int index)
        {
            if (SaveSlots.SaveFromCurrent(index))
            {
                RefreshSlots();
                Toast("Tersimpan di Slot " + (index + 1).ToString("00"));
            }
            else
            {
                Toast("Belum ada progres yang bisa disimpan");
            }
        }

        void DoLoad(int index)
        {
            Time.timeScale = 1f;
            if (SaveSlots.LoadIntoSession(index))
                SceneManager.LoadScene(GameConfig.GameScene);
        }

        // ============================================================ chapter select

        void RefreshChapters()
        {
            for (int i = 0; i < chapterViews.Length; i++)
            {
                ChapterView v = chapterViews[i];
                if (i >= ChapterInfo.Order.Length)
                {
                    v.button.gameObject.SetActive(false);
                    continue;
                }
                string id = ChapterInfo.Order[i];
                bool open = unlockAllForTesting || SaveSystem.IsChapterUnlocked(id);
                open = open && ChapterInfo.ScriptExists(id);
                v.button.interactable = open;

                if (v.thumb != null)
                {
                    if (v.thumb.sprite == null)
                    {
                        Sprite fromRes = Resources.Load<Sprite>("ChapterThumbs/" + id);
                        if (fromRes != null) v.thumb.sprite = fromRes;
                    }
                    if (v.thumb.sprite != null)
                    {
                        v.thumb.color = open ? Color.white : lockedTint;
                    }
                    else
                    {
                        Color c = UIHelpers.ColorFromName(id);
                        v.thumb.color = open ? new Color(c.r * 0.55f, c.g * 0.55f, c.b * 0.55f, 1f) : new Color(0.1f, 0.1f, 0.1f, 1f);
                    }
                }
                if (v.label != null) v.label.text = ChapterInfo.DisplayName(id) + (open ? "" : "\n(terkunci)");
            }
        }

        void OnChapter(int index)
        {
            if (index < 0 || index >= ChapterInfo.Order.Length) return;
            string id = ChapterInfo.Order[index];
            string msg = "Mulai " + ChapterInfo.DisplayName(id) + " dari awal?\nProgres 'Continue' saat ini akan tergantikan.\n(Slot save tidak terpengaruh.)";
            if (SaveSystem.Data.hasSave || inGame)
                ShowConfirm(msg, "Mulai", "Batal", delegate { StartChapterNow(id); });
            else
                StartChapterNow(id);
        }

        void StartChapterNow(string id)
        {
            Time.timeScale = 1f;
            GameSession.StartChapter(id);
            SceneManager.LoadScene(GameConfig.GameScene);
        }

        // ============================================================ konfirmasi & toast

        void ShowConfirm(string message, string yes, string no, Action onYes)
        {
            confirmMessage.text = message;
            confirmYesLabel.text = yes;
            confirmNoLabel.text = no;
            confirmAction = onYes;
            confirmRoot.transform.SetAsLastSibling();
            confirmRoot.SetActive(true);
        }

        void CloseConfirm()
        {
            if (confirmRoot != null) confirmRoot.SetActive(false);
            confirmAction = null;
        }

        void OnConfirmYes()
        {
            Action a = confirmAction;
            CloseConfirm();
            if (a != null) a();
        }

        void Toast(string message)
        {
            if (toastText == null) return;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine(message));
        }

        IEnumerator ToastRoutine(string message)
        {
            toastText.text = message;
            toastText.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(1.8f);   // realtime: Pause Menu memakai timeScale = 0
            toastText.gameObject.SetActive(false);
            toastRoutine = null;
        }

        // ============================================================ membangun hierarchy (dipakai menu Editor / cadangan runtime)

        /// <summary>
        /// Membuat objek panel di bawah canvas dan mengisi semua referensi. Hasilnya tidak aktif.
        /// Biasanya dipanggil dari menu Editor; kalau scene belum dibangun, pemilik memanggilnya saat runtime sebagai cadangan.
        /// </summary>
        public static SaveLoadUI Create(Transform canvasParent, bool inGame, Font font, Sprite buttonSprite, Sprite[] chapterSprites, bool unlockAll)
        {
            GameObject go = new GameObject("SaveLoadPanel", typeof(RectTransform));
            go.transform.SetParent(canvasParent, false);
            SaveLoadUI ui = go.AddComponent<SaveLoadUI>();
            ui.inGame = inGame;
            ui.unlockAllForTesting = unlockAll;
            ui.Build(font, buttonSprite, chapterSprites);
            return ui;
        }

        void Build(Font f, Sprite btnSprite, Sprite[] chapSprites)
        {
            font = f != null ? f : UIHelpers.GetFont();
            buttonSprite = btnSprite;

            if (buttonSprite == null)
            {
                tabActiveColor = new Color(0.30f, 0.50f, 0.25f, 1f);
                tabInactiveColor = new Color(0.12f, 0.22f, 0.13f, 1f);
            }

            RectTransform rt = (RectTransform)transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image overlay = gameObject.AddComponent<Image>();
            overlay.color = PanelColor;

            MakeText("Title", rt, "Save & Load", 76, TextAnchor.MiddleLeft, Gold, 0.04f, 0.88f, 0.80f, 0.98f);

            // Tab di kolom kiri (SAVE hanya saat di dalam game)
            if (inGame) tabOfIndex = new Tab[] { Tab.Save, Tab.Load, Tab.Chapter };
            else tabOfIndex = new Tab[] { Tab.Load, Tab.Chapter };
            string[] names = { "Save", "Load", "Chapter Select" };
            int n = tabOfIndex.Length;
            tabButtons = new Button[n];
            tabImages = new Image[n];
            tabLabels = new Text[n];
            for (int i = 0; i < n; i++)
            {
                Tab t = tabOfIndex[i];
                float yTop = 0.80f - i * 0.15f;
                tabButtons[i] = MakeButton("Tab" + t, rt, names[(int)t], 0.03f, yTop - 0.12f, 0.25f, yTop, out tabLabels[i]);
                tabImages[i] = tabButtons[i].GetComponent<Image>();
            }

            // Tombol Back tepat di bawah tab terakhir
            float backTop = 0.80f - n * 0.15f;
            Text backLabel;
            backButton = MakeButton("BackButton", rt, "Back", 0.03f, backTop - 0.12f, 0.25f, backTop, out backLabel);

            RectTransform content = MakeRect("Content", rt, 0.28f, 0.06f, 0.97f, 0.86f);
            slotsRoot = content.gameObject;
            BuildSlots(content);

            RectTransform chap = MakeRect("ChapterContent", rt, 0.28f, 0.06f, 0.97f, 0.86f);
            chapterRoot = chap.gameObject;
            BuildChapters(chap, chapSprites);

            toastText = MakeText("Toast", rt, "", 36, TextAnchor.MiddleCenter, Gold, 0.2f, 0.005f, 0.8f, 0.055f);
            toastText.gameObject.SetActive(false);

            BuildConfirm(rt);

            gameObject.SetActive(false);
        }

        void BuildSlots(RectTransform parent)
        {
            int cols = SaveSlots.Columns;
            int rows = (SaveSlots.Count + cols - 1) / cols;
            slotViews = new SlotView[SaveSlots.Count];
            for (int i = 0; i < SaveSlots.Count; i++)
            {
                int col = i % cols;
                int row = i / cols;
                float x0 = (float)col / cols;
                float x1 = (float)(col + 1) / cols;
                float y1 = 1f - (float)row / rows;
                float y0 = 1f - (float)(row + 1) / rows;

                SlotView v = new SlotView();
                RectTransform r = MakeRect("Slot" + (i + 1), parent, x0, y0, x1, y1);
                r.offsetMin = new Vector2(10, 10);
                r.offsetMax = new Vector2(-10, -10);
                v.bg = r.gameObject.AddComponent<Image>();
                v.bg.color = slotUsedColor;
                Outline ol = r.gameObject.AddComponent<Outline>();
                ol.effectColor = Border;
                ol.effectDistance = new Vector2(2, -2);
                v.button = r.gameObject.AddComponent<Button>();
                v.button.targetGraphic = v.bg;

                v.title = MakeText("Title", r, "", 44, TextAnchor.MiddleLeft, Cream, 0.05f, 0.45f, 0.80f, 0.95f);
                v.info = MakeText("Info", r, "", 32, TextAnchor.MiddleLeft, new Color(0.8f, 0.78f, 0.65f, 1f), 0.05f, 0.08f, 0.95f, 0.45f);

                Text dl;
                v.deleteButton = MakeFlatButton("Delete", r, "X", 0.84f, 0.62f, 0.96f, 0.94f, new Color(0.45f, 0.12f, 0.12f, 0.95f), out dl);

                slotViews[i] = v;
            }
        }

        void BuildChapters(RectTransform parent, Sprite[] chapSprites)
        {
            int n = ChapterInfo.Order.Length;
            chapterViews = new ChapterView[n];
            int cols = 3;
            int rows = (n + cols - 1) / cols;
            for (int i = 0; i < n; i++)
            {
                int col = i % cols;
                int row = i / cols;
                float x0 = (float)col / cols;
                float x1 = (float)(col + 1) / cols;
                float y1 = 1f - (float)row / rows;
                float y0 = 1f - (float)(row + 1) / rows;
                float pad = 0.08f;
                y1 -= pad * 0.5f;
                y0 += pad * 0.5f;

                ChapterView v = new ChapterView();
                RectTransform r = MakeRect("Chapter" + i, parent, x0, y0, x1, y1);
                r.offsetMin = new Vector2(16, 12);
                r.offsetMax = new Vector2(-16, -12);
                v.bg = r.gameObject.AddComponent<Image>();
                v.bg.color = new Color(0.02f, 0.04f, 0.03f, 1f);
                Outline ol = r.gameObject.AddComponent<Outline>();
                ol.effectColor = Border;
                ol.effectDistance = new Vector2(2, -2);
                v.button = r.gameObject.AddComponent<Button>();
                v.button.targetGraphic = v.bg;

                RectTransform tr = MakeRect("Thumb", r, 0f, 0f, 1f, 1f);
                v.thumb = tr.gameObject.AddComponent<Image>();
                v.thumb.raycastTarget = false;
                v.thumb.preserveAspect = false;
                if (chapSprites != null && i < chapSprites.Length && chapSprites[i] != null)
                    v.thumb.sprite = chapSprites[i];

                v.label = MakeText("Label", r, "", 56, TextAnchor.MiddleCenter, Cream, 0.05f, 0.1f, 0.95f, 0.9f);
                Shadow sh = v.label.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0, 0, 0, 0.9f);
                sh.effectDistance = new Vector2(3, -3);

                chapterViews[i] = v;
            }
        }

        void BuildConfirm(RectTransform parent)
        {
            RectTransform cr = MakeRect("Confirm", parent, 0f, 0f, 1f, 1f);
            Image dim = cr.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.65f);
            confirmRoot = cr.gameObject;

            RectTransform box = MakeRect("Box", cr, 0.26f, 0.32f, 0.74f, 0.68f);
            Image bi = box.gameObject.AddComponent<Image>();
            bi.color = new Color(0.07f, 0.14f, 0.08f, 1f);
            Outline ol = box.gameObject.AddComponent<Outline>();
            ol.effectColor = Border;
            ol.effectDistance = new Vector2(3, -3);

            confirmMessage = MakeText("Message", box, "", 42, TextAnchor.MiddleCenter, Cream, 0.05f, 0.40f, 0.95f, 0.95f);
            confirmYesButton = MakeButton("Yes", box, "Ya", 0.05f, 0.07f, 0.48f, 0.35f, out confirmYesLabel);
            confirmNoButton = MakeButton("No", box, "Batal", 0.52f, 0.07f, 0.95f, 0.35f, out confirmNoLabel);

            confirmRoot.SetActive(false);
        }

        // ---- helper pembuat UI

        static RectTransform MakeRect(string name, Transform parent, float x0, float y0, float x1, float y1)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform r = (RectTransform)go.transform;
            r.anchorMin = new Vector2(x0, y0);
            r.anchorMax = new Vector2(x1, y1);
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            return r;
        }

        Text MakeText(string name, Transform parent, string text, int size, TextAnchor anchor, Color color, float x0, float y0, float x1, float y1)
        {
            RectTransform r = MakeRect(name, parent, x0, y0, x1, y1);
            Text t = r.gameObject.AddComponent<Text>();
            t.font = font;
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

        Button MakeButton(string name, Transform parent, string label, float x0, float y0, float x1, float y1, out Text labelText)
        {
            RectTransform r = MakeRect(name, parent, x0, y0, x1, y1);
            Image img = r.gameObject.AddComponent<Image>();
            if (buttonSprite != null)
            {
                img.sprite = buttonSprite;
                img.preserveAspect = true;
                img.color = Color.white;
            }
            else
            {
                img.color = new Color(0.16f, 0.30f, 0.17f, 1f);
                Outline ol = r.gameObject.AddComponent<Outline>();
                ol.effectColor = Border;
                ol.effectDistance = new Vector2(2, -2);
            }
            Button b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            labelText = MakeText("Label", r, label, 44, TextAnchor.MiddleCenter, Cream, 0.08f, 0.1f, 0.92f, 0.9f);
            return b;
        }

        Button MakeFlatButton(string name, Transform parent, string label, float x0, float y0, float x1, float y1, Color color, out Text labelText)
        {
            RectTransform r = MakeRect(name, parent, x0, y0, x1, y1);
            Image img = r.gameObject.AddComponent<Image>();
            img.color = color;
            Button b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            labelText = MakeText("Label", r, label, 40, TextAnchor.MiddleCenter, Cream, 0f, 0f, 1f, 1f);
            return b;
        }
    }
}
