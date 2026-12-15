using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Pemutar naskah. Membaca Assets/Resources/Story/&lt;nama&gt;.txt dan menjalankan perintahnya satu per satu.
    /// Autosave terjadi di awal setiap blok BG (sesuai tanda kurung [ ] di Naskah Gameplay Detail).
    /// </summary>
    public class StoryRunner : MonoBehaviour
    {
        [Header("Komponen VN")]
        public DialogBoxUI dialog;
        public CharacterDisplay characters;
        public BackgroundDisplay background;
        public ChoiceUI choiceUI;
        public InventoryUI inventoryUI;
        public PauseMenuUI pauseMenu;
        public HiddenObjectGame hiddenObject;
        public PointClickGame pointClick;   // diisi oleh menu 'Pasang Fitur Chapter 1'
        public PopupDisplay popup;          // diisi oleh menu 'Pasang Fitur Chapter 1'
        public PuzzleGame puzzle;           // diisi oleh menu 'Pasang Chapter 3'
        public CrackOverlay crackOverlay;   // diisi oleh menu 'Pasang Chapter 3'
        public PasswordGame password;       // diisi oleh menu 'Pasang Chapter 4'
        public PatternGame pattern;         // diisi oleh menu 'Pasang Epilog'
        public ScreenFader screenFader;     // diisi oleh menu 'Pasang Epilog'
        public CreditsUI credits;           // diisi oleh menu 'Pasang Epilog'

        [Header("Penentuan ending")]
        [Tooltip("Kalau jumlah pilihan menerima = menolak (tidak mungkin dengan 3 pilihan, kecuali data hilang): good atau bad.")]
        public string tieEnding = "good";

        [Header("Input & HUD")]
        public Button clickCatcherButton;        // tombol transparan seluruh layar: tap di mana saja = lanjut
        public GameObject vnHud;                 // ikon inventory + tombol pause

        [Header("Panel akhir chapter")]
        public GameObject chapterEndPanel;
        public Text chapterEndTitle;
        public Text chapterEndBody;
        public Button nextChapterButton;
        public Text nextChapterLabel;
        public Button endMenuButton;

        [Header("Panel pesan error (naskah tidak ditemukan)")]
        public GameObject messagePanel;
        public Text messageText;
        public Button messageMenuButton;

        string scriptName = "";
        string nextScriptName;
        List<StoryNode> nodes = new List<StoryNode>();
        readonly Dictionary<string, int> labels = new Dictionary<string, int>();
        string currentBgm = "";
        string currentSkin = "";
        int acceptCount;
        int rejectCount;
        string lastChoiceTag = "";
        string endingKey = "";
        bool tapFlag;
        string chosenLabel;

        void Start()
        {
            Time.timeScale = 1f;
            if (!GameSession.initialized) GameSession.StartEditorTest();

            clickCatcherButton.onClick.AddListener(OnTap);
            endMenuButton.onClick.AddListener(BackToMenu);
            messageMenuButton.onClick.AddListener(BackToMenu);
            nextChapterButton.onClick.AddListener(OnNextChapterPressed);

            chapterEndPanel.SetActive(false);
            messagePanel.SetActive(false);
            choiceUI.Hide();

            currentSkin = GameSession.skin ?? "";
            acceptCount = GameSession.accept;
            rejectCount = GameSession.reject;
            lastChoiceTag = GameSession.lastChoice ?? "";
            endingKey = GameSession.ending ?? "";
            dialog.SetSkin(currentSkin);
            StartScript(GameSession.script, GameSession.line, GameSession.bgm);
        }

        void Update()
        {
            // Tombol Back Android = Escape di Input lama -> buka/tutup pause
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (chapterEndPanel.activeSelf || messagePanel.activeSelf) return;
                pauseMenu.HandleBack();   // tutup Save & Load kalau terbuka, atau buka/tutup Pause Menu
            }
        }

        void OnTap()
        {
            tapFlag = true;
        }

        void BackToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(GameConfig.MainMenuScene);
        }

        void OnNextChapterPressed()
        {
            chapterEndPanel.SetActive(false);
            StartScript(nextScriptName, 0, currentBgm);
        }

        // ---------------------------------------------------------------- memulai naskah

        void StartScript(string script, int startNode, string bgm)
        {
            StopAllCoroutines();
            scriptName = script;

            TextAsset asset = Resources.Load<TextAsset>("Story/" + script);
            if (asset == null)
            {
                SetHud(false);
                clickCatcherButton.gameObject.SetActive(false);
                messageText.text = "Naskah '" + ChapterInfo.DisplayName(script) + "' belum tersedia.\n(Assets/Resources/Story/" + script + ".txt)";
                messagePanel.SetActive(true);
                return;
            }

            nodes = StoryParser.Parse(asset.text);
            labels.Clear();
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i].type == NodeType.Label) labels[nodes[i].arg.ToLowerInvariant()] = i;

            currentBgm = bgm ?? "";
            if (!string.IsNullOrEmpty(currentBgm)) AudioManager.Instance.PlayBgm(currentBgm);

            // Masuk ke awal chapter: catat (membuka Chapter Select + menyimpan keadaan saat masuk)
            if (startNode == 0)
                SaveSystem.RecordChapterStart(script, InventoryManager.Snapshot(), acceptCount, rejectCount, lastChoiceTag, currentSkin, currentBgm);

            // Posisi awal juga dicatat sebagai checkpoint, supaya Save manual dari Pause Menu selalu menyimpan posisi yang benar
            Save(startNode);

            SetHud(true);
            clickCatcherButton.gameObject.SetActive(true);
            StartCoroutine(Run(startNode));
        }

        void SetHud(bool on)
        {
            vnHud.SetActive(on);
        }

        int Jump(string label)
        {
            int idx;
            if (labels.TryGetValue((label ?? "").ToLowerInvariant(), out idx)) return idx;
            Debug.LogError("[Story] Label tidak ditemukan: " + label);
            return nodes.Count;
        }

        // Menyalin keadaan yang ikut tersimpan di checkpoint (skin dialog, hitungan pilihan menerima/menolak)
        void CommitState()
        {
            SaveSystem.Data.dialogSkin = currentSkin;
            SaveSystem.Data.acceptCount = acceptCount;
            SaveSystem.Data.rejectCount = rejectCount;
            SaveSystem.Data.lastChoice = lastChoiceTag;
            SaveSystem.Data.ending = endingKey;
        }

        void Save(int nodeIndex)
        {
            CommitState();
            SaveSystem.Checkpoint(scriptName, nodeIndex, currentBgm);
        }

        // ---------------------------------------------------------------- loop utama

        IEnumerator Run(int index)
        {
            while (index >= 0 && index < nodes.Count)
            {
                StoryNode n = nodes[index];
                switch (n.type)
                {
                    case NodeType.Bg:
                        yield return StartCoroutine(DoBg(n, index));
                        index++;
                        break;

                    case NodeType.Center:
                        dialog.ShowCenter(n.text);
                        yield return StartCoroutine(WaitForTap(0f));
                        index++;
                        break;

                    case NodeType.Say:
                        yield return StartCoroutine(DoSay(n));
                        index++;
                        break;

                    case NodeType.Show:
                        yield return StartCoroutine(characters.ShowRoutine(n.arg, n.arg2));
                        index++;
                        break;

                    case NodeType.Hide:
                        yield return StartCoroutine(characters.HideRoutine());
                        index++;
                        break;

                    case NodeType.Choice:
                        yield return StartCoroutine(DoChoice(n));
                        index = Jump(chosenLabel);
                        break;

                    case NodeType.Label:
                        index++;
                        break;

                    case NodeType.Goto:
                        index = Jump(n.arg);
                        break;

                    case NodeType.Item:
                        yield return StartCoroutine(DoItem(n));
                        index++;
                        break;

                    case NodeType.Gallery:
                        {
                            // Format: GALLERY: 3      atau      GALLERY: 3 A   (A = varian gambar)
                            string[] gp = n.arg.Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                            int g;
                            if (gp.Length > 0 && int.TryParse(gp[0], out g))
                                SaveSystem.UnlockGallery(g - 1, gp.Length > 1 ? gp[1] : null);   // di naskah: 1..8
                            index++;
                            break;
                        }

                    case NodeType.Bgm:
                        if (UIHelpers.SameName(n.arg, "stop") || UIHelpers.SameName(n.arg, "none"))
                        {
                            currentBgm = "";
                            AudioManager.Instance.StopBgm();
                        }
                        else
                        {
                            currentBgm = n.arg;
                            AudioManager.Instance.PlayBgm(n.arg);
                        }
                        index++;
                        break;

                    case NodeType.Sfx:
                        AudioManager.Instance.PlaySfx(n.arg);
                        index++;
                        break;

                    case NodeType.Wait:
                        yield return new WaitForSeconds(n.number);
                        index++;
                        break;

                    case NodeType.Hidden:
                        yield return StartCoroutine(DoHidden(n, index));
                        index++;
                        break;

                    case NodeType.PointClick:
                        yield return StartCoroutine(DoPointClick(n, index));
                        index++;
                        break;

                    case NodeType.Ending:
                        index = Jump(DecideEnding(n));
                        break;

                    case NodeType.BoxText:
                        dialog.ShowBoxCenter(n.text);
                        yield return StartCoroutine(WaitForTap(0f));
                        index++;
                        break;

                    case NodeType.FadeOut:
                        yield return StartCoroutine(DoFadeOut(n.number > 0f ? n.number : 3f));
                        index++;
                        break;

                    case NodeType.Pattern:
                        yield return StartCoroutine(DoPattern(n, index));
                        index++;
                        break;

                    case NodeType.Credits:
                        yield return StartCoroutine(DoCredits());
                        yield break;

                    case NodeType.Skin:
                        currentSkin = (n.arg ?? "").Trim().ToLowerInvariant();
                        dialog.SetSkin(currentSkin);
                        index++;
                        break;

                    case NodeType.Password:
                        yield return StartCoroutine(DoPassword(n, index));
                        index++;
                        break;

                    case NodeType.PopupTap:
                        yield return StartCoroutine(DoPopupTap(n));
                        index++;
                        break;

                    case NodeType.Puzzle:
                        yield return StartCoroutine(DoPuzzle(n, index));
                        index++;
                        break;

                    case NodeType.Popup:
                        yield return StartCoroutine(DoPopup(n));
                        index++;
                        break;

                    case NodeType.IfItem:
                        if (InventoryManager.Has(n.arg)) index = Jump(n.arg2);
                        else index++;
                        break;

                    case NodeType.End:
                        DoEnd(n);
                        yield break;

                    default:
                        index++;
                        break;
                }
            }

            if (index >= nodes.Count)
                Debug.Log("[Story] Naskah '" + scriptName + "' selesai tanpa perintah END.");
        }

        // ---------------------------------------------------------------- perintah

        IEnumerator DoBg(StoryNode n, int index)
        {
            dialog.Hide();
            characters.HideInstant();
            if (popup != null) popup.HideInstant();
            if (crackOverlay != null) crackOverlay.ResetInstant();
            if (screenFader != null) screenFader.ResetInstant();
            yield return StartCoroutine(background.ChangeRoutine(n.arg));
            Save(index);   // autosave di awal blok BG
        }

        IEnumerator DoSay(StoryNode n)
        {
            background.SetBlur(n.blur);
            characters.SetBlur(n.blurAll);

            if (!string.IsNullOrEmpty(n.sfx))
            {
                if (n.silent > 0f) AudioManager.Instance.PlaySfxTimed(n.sfx, n.silent);
                else AudioManager.Instance.PlaySfx(n.sfx);
            }
            if (n.silent > 0f) AudioManager.Instance.SilenceBgm(n.silent);

            if (n.crack >= 0 && crackOverlay != null) crackOverlay.SetLevel(n.crack);
            dialog.ShowDialog(n.speaker, n.text, n.IsSpoken);
            yield return StartCoroutine(WaitForTap(n.silent));
        }

        IEnumerator DoChoice(StoryNode n)
        {
            chosenLabel = null;
            clickCatcherButton.gameObject.SetActive(false);
            choiceUI.Show(n.choices, OnChoicePicked);
            while (chosenLabel == null) yield return null;
            choiceUI.Hide();
            clickCatcherButton.gameObject.SetActive(true);

            // Pilihan bertanda "#accept" / "#reject" dihitung untuk menentukan ending
            for (int i = 0; i < n.choices.Count; i++)
            {
                if (n.choices[i].label != chosenLabel || string.IsNullOrEmpty(n.choices[i].tag)) continue;
                if (n.choices[i].tag == "accept") { acceptCount++; lastChoiceTag = "accept"; }
                else if (n.choices[i].tag == "reject") { rejectCount++; lastChoiceTag = "reject"; }
                break;
            }
        }

        void OnChoicePicked(string label)
        {
            chosenLabel = label;
        }

        IEnumerator DoItem(StoryNode n)
        {
            InventoryManager.Add(n.arg, n.secret);
            AudioManager.Instance.PlaySfx("sfx_item");
            inventoryUI.PunchIcon();
            dialog.ShowNotice("Item \u2018" + n.arg + "\u2019 diperoleh ke inventory");
            yield return StartCoroutine(WaitForTap(0f));
        }

        IEnumerator DoHidden(StoryNode n, int index)
        {
            dialog.Hide();
            characters.HideInstant();
            background.ResetBlur();
            Save(index);   // kalau keluar di tengah minigame, Continue mengulang minigame dari awal

            SetHud(false);
            clickCatcherButton.gameObject.SetActive(false);

            bool done = false;
            hiddenObject.Begin(n.arg, delegate { done = true; });
            while (!done) yield return null;

            clickCatcherButton.gameObject.SetActive(true);
            SetHud(true);
        }

        IEnumerator DoPointClick(StoryNode n, int index)
        {
            if (pointClick == null)
            {
                Debug.LogError("[Story] PointClickGame belum terpasang di scene Game. Jalankan menu One Winged Human > 4. Pasang Fitur Chapter 1.");
                yield break;
            }
            dialog.Hide();
            characters.HideInstant();
            if (popup != null) popup.HideInstant();
            background.ResetBlur();
            Save(index);   // kalau keluar di tengah minigame, Continue mengulang minigame dari awal

            SetHud(false);
            clickCatcherButton.gameObject.SetActive(false);

            bool done = false;
            pointClick.Begin(n.arg, delegate { done = true; });
            while (!done) yield return null;

            clickCatcherButton.gameObject.SetActive(true);
            SetHud(true);
        }

        IEnumerator DoPuzzle(StoryNode n, int index)
        {
            if (puzzle == null)
            {
                Debug.LogError("[Story] PuzzleGame belum terpasang di scene Game. Jalankan menu One Winged Human > 6. Pasang Chapter 3.");
                yield break;
            }
            dialog.Hide();
            characters.HideInstant();
            if (popup != null) popup.HideInstant();
            if (crackOverlay != null) crackOverlay.ResetInstant();
            background.ResetBlur();
            Save(index);   // kalau keluar di tengah puzzle, Continue mengulang puzzle dari awal

            SetHud(false);
            clickCatcherButton.gameObject.SetActive(false);

            bool done = false;
            puzzle.Begin(n.arg, delegate { done = true; });
            while (!done) yield return null;

            clickCatcherButton.gameObject.SetActive(true);
            SetHud(true);
        }

        IEnumerator DoPassword(StoryNode n, int index)
        {
            if (password == null)
            {
                Debug.LogError("[Story] PasswordGame belum terpasang di scene Game. Jalankan menu One Winged Human > 8. Pasang Chapter 4.");
                yield break;
            }
            dialog.Hide();
            characters.HideInstant();
            if (popup != null) popup.HideInstant();
            if (crackOverlay != null) crackOverlay.ResetInstant();
            background.ResetBlur();
            Save(index);   // kalau keluar di tengah puzzle, Continue mengulang puzzle dari awal

            SetHud(false);
            clickCatcherButton.gameObject.SetActive(false);

            bool done = false;
            password.Begin(n.arg, delegate { done = true; });
            while (!done) yield return null;

            clickCatcherButton.gameObject.SetActive(true);
            SetHud(true);
        }

        // POPUPTAP: pemain harus menyentuh objek pop-up yang sedang tampil; objek lalu berganti menjadi item lain.
        IEnumerator DoPopupTap(StoryNode n)
        {
            if (popup == null)
            {
                Debug.LogError("[Story] PopupDisplay belum terpasang di scene Game.");
                yield break;
            }
            dialog.ShowNotice("Tap untuk melihat isinya");
            if (popup.HasTapButton)
            {
                clickCatcherButton.gameObject.SetActive(false);
                yield return StartCoroutine(popup.WaitForObjectTapRoutine());
                clickCatcherButton.gameObject.SetActive(true);
            }
            else
            {
                // Scene belum punya Button di objek pop-up: sentuh layar mana saja
                yield return StartCoroutine(WaitForTap(0f));
            }
            yield return StartCoroutine(popup.SwapRoutine(n.arg));
        }

        // Menentukan ending: Secret Object di kotak "?" -> secret; selain itu lebih banyak menerima -> good, lebih banyak menolak -> bad.
        string DecideEnding(StoryNode n)
        {
            string key;
            if (!string.IsNullOrEmpty(InventoryManager.GetSlot(GameConfig.SecretSlot))) key = "secret";
            else if (acceptCount > rejectCount) key = "good";
            else if (rejectCount > acceptCount) key = "bad";
            else key = string.IsNullOrEmpty(tieEnding) ? "good" : tieEnding.ToLowerInvariant();

            endingKey = key;
            Debug.Log("[Story] Ending: " + key + " (menerima=" + acceptCount + ", menolak=" + rejectCount + ")");
            for (int i = 0; i < n.choices.Count; i++)
                if (n.choices[i].text == key) return n.choices[i].label;
            Debug.LogError("[Story] ENDING tidak punya label untuk '" + key + "'.");
            return "";
        }

        // FADEOUT: seluruh layar (BG, karakter, kotak dialog) pelan-pelan memburam dan menghitam
        IEnumerator DoFadeOut(float seconds)
        {
            float oldBg = background.blurSpeed;
            float oldCh = characters.blurSpeed;
            background.blurSpeed = 1f / seconds;
            characters.blurSpeed = 1f / seconds;
            background.SetBlur(true);
            characters.SetBlur(true);
            if (screenFader != null) yield return StartCoroutine(screenFader.FadeTo(1f, seconds));
            else yield return new WaitForSeconds(seconds);
            background.blurSpeed = oldBg;
            characters.blurSpeed = oldCh;
        }

        IEnumerator DoPattern(StoryNode n, int index)
        {
            if (pattern == null)
            {
                Debug.LogError("[Story] PatternGame belum terpasang di scene Game. Jalankan menu One Winged Human > 9. Pasang Epilog.");
                yield break;
            }
            dialog.Hide();
            characters.HideInstant();
            if (popup != null) popup.HideInstant();
            if (crackOverlay != null) crackOverlay.ResetInstant();
            background.ResetBlur();
            Save(index);   // kalau keluar di tengah minigame, Continue mengulang minigame dari awal

            SetHud(false);
            clickCatcherButton.gameObject.SetActive(false);

            bool done = false;
            pattern.Begin(n.arg, delegate { done = true; });
            while (!done) yield return null;

            clickCatcherButton.gameObject.SetActive(true);
            SetHud(true);
        }

        // CREDITS: akhir game. Setelah credits selesai, kembali ke Main Menu (save ditandai selesai: Continue nonaktif).
        IEnumerator DoCredits()
        {
            dialog.Hide();
            characters.HideInstant();
            if (popup != null) popup.HideInstant();
            if (crackOverlay != null) crackOverlay.ResetInstant();
            if (screenFader != null) screenFader.ResetInstant();
            background.ResetBlur();
            SetHud(false);
            clickCatcherButton.gameObject.SetActive(false);

            if (credits == null)
            {
                Debug.LogError("[Story] CreditsUI belum terpasang di scene Game. Jalankan menu One Winged Human > 9. Pasang Epilog.");
            }
            else
            {
                bool done = false;
                credits.Begin(delegate { done = true; });
                while (!done) yield return null;
            }

            GalleryRules.OnChapterEnd("Epilog", lastChoiceTag, endingKey);   // slot Gallery ending
            SaveSystem.Data.hasSave = false;   // game tamat: New Game untuk main lagi (Gallery tetap tersimpan)
            SaveSystem.Save();
            BackToMenu();
        }

        IEnumerator DoPopup(StoryNode n)
        {
            if (popup == null)
            {
                Debug.LogError("[Story] PopupDisplay belum terpasang di scene Game. Jalankan menu One Winged Human > 4. Pasang Fitur Chapter 1.");
                yield break;
            }
            if (UIHelpers.SameName(n.arg, "hide")) yield return StartCoroutine(popup.HideRoutine());
            else yield return StartCoroutine(popup.ShowRoutine(n.arg));
        }

        void DoEnd(StoryNode n)
        {
            if (popup != null) popup.HideInstant();
            if (crackOverlay != null) crackOverlay.ResetInstant();
            dialog.Hide();
            characters.HideInstant();
            background.ResetBlur();

            string chapterId = string.IsNullOrEmpty(n.arg) ? scriptName : n.arg;
            string next = ChapterInfo.Next(chapterId);
            nextScriptName = next;
            GalleryRules.OnChapterEnd(chapterId, lastChoiceTag, endingKey);   // buka slot Gallery sesuai aturan di GameDatabase

            // Simpan: Continue berikutnya mulai dari awal chapter selanjutnya (inventory ikut tersimpan).
            CommitState();
            if (next != null) SaveSystem.Checkpoint(next, 0, currentBgm);
            else SaveSystem.Checkpoint(chapterId, 0, currentBgm);

            bool nextAvailable = next != null && ChapterInfo.ScriptExists(next);
            chapterEndTitle.text = ChapterInfo.DisplayName(chapterId) + " selesai";
            if (nextAvailable)
            {
                chapterEndBody.text = "";
                nextChapterLabel.text = "Lanjut ke " + ChapterInfo.DisplayName(next);
            }
            else
            {
                chapterEndBody.text = next != null ? "(" + ChapterInfo.DisplayName(next) + " belum dibuat.)" : "";
            }
            nextChapterButton.gameObject.SetActive(nextAvailable);

            SetHud(false);
            clickCatcherButton.gameObject.SetActive(false);
            chapterEndPanel.SetActive(true);
        }

        // ---------------------------------------------------------------- tunggu tap

        /// <summary>
        /// Tap pertama saat teks masih mengetik = tampilkan teks penuh. Tap berikutnya = lanjut.
        /// lockSeconds > 0: tap diabaikan selama itu (mis. momen sunyi 6 detik).
        /// </summary>
        IEnumerator WaitForTap(float lockSeconds)
        {
            if (lockSeconds > 0f)
            {
                float t = 0f;
                while (t < lockSeconds)
                {
                    t += Time.deltaTime;
                    yield return null;
                }
            }
            tapFlag = false;
            while (true)
            {
                if (tapFlag)
                {
                    tapFlag = false;
                    if (dialog.IsTyping) dialog.Complete();
                    else break;
                }
                yield return null;
            }
        }
    }
}
