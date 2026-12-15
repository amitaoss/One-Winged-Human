using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Mekanik Password-Input: Locked Box dengan sandi 4 digit.
    ///  - Tombol angka 0-9 + hapus di tengah layar, kolom angka yang diinput di atasnya.
    ///  - 4 digit salah -> SFX bergetar + kolom bergetar + angka terhapus. Benar -> box terbuka dan cerita lanjut.
    ///  - Tombol "Clue Here": melihat Notes satu per satu (panah kiri/kanan); sentuh layar di luar panah untuk kembali.
    ///  - Tombol Hint: panel petunjuk cara memecahkan teka-teki + tombol "Back to game".
    /// </summary>
    public class PasswordGame : MonoBehaviour
    {
        public GameObject panel;
        public RectTransform levelContainer;
        public Text promptText;

        [Header("Input")]
        public RectTransform inputGroup;            // wadah 4 kotak angka (bergetar saat salah)
        public Text[] digitTexts;                   // 4 teks angka
        public Button[] digitButtons;               // 10 tombol: indeks = angka 0..9
        public Button backspaceButton;

        [Header("Tombol lain")]
        public Button clueButton;
        public Button hintButton;
        public Button pauseButton;

        [Header("Panel petunjuk (Clue)")]
        public GameObject cluePanel;
        public RectTransform noteHolder;
        public Button clueCatcherButton;            // seluruh layar: sentuh = kembali ke tampilan utama
        public Button prevNoteButton;
        public Button nextNoteButton;

        [Header("Panel Hint")]
        public GameObject hintPanel;
        public Text hintPanelText;
        public Button hintBackButton;

        [Header("Suara")]
        public string keySfx = "sfx_keypad";
        public string wrongSfx = "sfx_wrong";
        public string successSfx = "sfx_unlock";

        public bool IsRunning { get; private set; }

        GameObject levelInstance;
        PasswordLevel level;
        string entered = "";
        bool locked;
        int clueIndex;
        Transform shownNote;
        Transform shownNoteParent;
        Action onFinished;

        void Awake()
        {
            for (int i = 0; i < digitButtons.Length; i++)
            {
                int d = i;
                digitButtons[i].onClick.AddListener(delegate { OnDigit(d); });
            }
            backspaceButton.onClick.AddListener(OnBackspace);
            clueButton.onClick.AddListener(OpenClue);
            hintButton.onClick.AddListener(OpenHint);
            hintBackButton.onClick.AddListener(CloseHint);
            clueCatcherButton.onClick.AddListener(CloseClue);
            prevNoteButton.onClick.AddListener(PrevNote);
            nextNoteButton.onClick.AddListener(NextNote);
            panel.SetActive(false);
        }

        public void Begin(string levelName, Action onComplete)
        {
            onFinished = onComplete;
            GameObject prefab = Resources.Load<GameObject>("PasswordLevels/" + levelName);
            if (prefab == null)
            {
                Debug.LogError("[Password] Prefab level tidak ditemukan: Assets/Resources/PasswordLevels/" + levelName + ".prefab");
                if (onFinished != null) onFinished();
                return;
            }

            panel.SetActive(true);
            cluePanel.SetActive(false);
            hintPanel.SetActive(false);

            levelInstance = Instantiate(prefab, levelContainer, false);
            RectTransform rt = levelInstance.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            level = levelInstance.GetComponent<PasswordLevel>();
            if (level == null)
            {
                Debug.LogError("[Password] Prefab '" + levelName + "' tidak punya komponen PasswordLevel di akarnya.");
                Finish();
                return;
            }
            level.ApplyBackgroundFromDatabase();
            if (level.lockedBoxImage != null && level.boxClosedSprite != null)
                level.lockedBoxImage.sprite = level.boxClosedSprite;   // mulai dengan lampu merah
            promptText.text = level.prompt;
            hintPanelText.text = level.hint;

            if (level.notes != null)
                for (int i = 0; i < level.notes.Length; i++)
                    if (level.notes[i] != null) level.notes[i].SetActive(false);   // catatan hanya tampil di panel Clue

            entered = "";
            locked = false;
            clueIndex = 0;
            shownNote = null;
            UpdateDisplay();
            IsRunning = true;
        }

        bool InputBlocked
        {
            get { return !IsRunning || locked || cluePanel.activeSelf || hintPanel.activeSelf; }
        }

        // ---------------------------------------------------------------- input angka
        void OnDigit(int d)
        {
            if (InputBlocked || entered.Length >= 4) return;
            entered += d.ToString();
            AudioManager.Instance.PlaySfx(keySfx);
            UpdateDisplay();
            if (entered.Length == 4) StartCoroutine(Evaluate());
        }

        void OnBackspace()
        {
            if (InputBlocked || entered.Length == 0) return;
            entered = entered.Substring(0, entered.Length - 1);
            AudioManager.Instance.PlaySfx(keySfx);
            UpdateDisplay();
        }

        void UpdateDisplay()
        {
            for (int i = 0; i < digitTexts.Length; i++)
                digitTexts[i].text = i < entered.Length ? entered.Substring(i, 1) : "";
        }

        IEnumerator Evaluate()
        {
            locked = true;
            yield return new WaitForSeconds(0.25f);   // beri waktu melihat angka ke-4

            if (entered == level.password)
            {
                // Lampu box berubah merah -> hijau, lalu jeda (successDelay) supaya terlihat jelas
                if (level.lockedBoxImage != null && level.boxOpenSprite != null)
                    level.lockedBoxImage.sprite = level.boxOpenSprite;
                AudioManager.Instance.PlaySfx(successSfx);
                yield return new WaitForSeconds(level.successDelay);
                Finish();
                yield break;
            }

            AudioManager.Instance.PlaySfx(wrongSfx);
            yield return StartCoroutine(Shake());
            entered = "";
            UpdateDisplay();
            locked = false;
        }

        IEnumerator Shake()
        {
            Vector2 start = inputGroup.anchoredPosition;
            float t = 0f;
            const float dur = 0.4f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float x = Mathf.Sin(t * 70f) * 18f * (1f - Mathf.Clamp01(t / dur));
                inputGroup.anchoredPosition = start + new Vector2(x, 0f);
                yield return null;
            }
            inputGroup.anchoredPosition = start;
        }

        // ---------------------------------------------------------------- Clue (Notes)
        void OpenClue()
        {
            if (!IsRunning || locked || hintPanel.activeSelf || cluePanel.activeSelf) return;
            if (level.notes == null || level.notes.Length == 0) return;
            cluePanel.SetActive(true);
            clueIndex = 0;
            ShowNote(clueIndex);
        }

        void CloseClue()
        {
            RestoreNote();
            cluePanel.SetActive(false);
        }

        void NextNote()
        {
            if (level.notes == null || level.notes.Length == 0) return;
            clueIndex = (clueIndex + 1) % level.notes.Length;
            ShowNote(clueIndex);
        }

        void PrevNote()
        {
            if (level.notes == null || level.notes.Length == 0) return;
            clueIndex = (clueIndex - 1 + level.notes.Length) % level.notes.Length;
            ShowNote(clueIndex);
        }

        void ShowNote(int index)
        {
            RestoreNote();
            GameObject n = level.notes[index];
            if (n == null) return;
            shownNote = n.transform;
            shownNoteParent = n.transform.parent;
            n.transform.SetParent(noteHolder, false);
            Graphic[] gs = n.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < gs.Length; i++) gs[i].raycastTarget = false;   // sentuhan menembus catatan ke "kembali"
            n.SetActive(true);
        }

        void RestoreNote()
        {
            if (shownNote == null) return;
            shownNote.SetParent(shownNoteParent, false);
            shownNote.gameObject.SetActive(false);
            shownNote = null;
        }

        // ---------------------------------------------------------------- Hint
        void OpenHint()
        {
            if (!IsRunning || locked || hintPanel.activeSelf) return;
            hintPanel.SetActive(true);
        }

        void CloseHint()
        {
            hintPanel.SetActive(false);
        }

        void Finish()
        {
            IsRunning = false;
            RestoreNote();
            cluePanel.SetActive(false);
            hintPanel.SetActive(false);
            panel.SetActive(false);
            if (levelInstance != null) Destroy(levelInstance);
            Action cb = onFinished;
            onFinished = null;
            if (cb != null) cb();
        }
    }
}
