using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Chapter Select di Main Menu. Sebuah chapter terbuka kalau pemain pernah masuk ke chapter itu (Prolog selalu terbuka).
    /// Memilih chapter = mulai dari AWAL chapter itu, dengan inventory/pilihan seperti saat pertama kali memasukinya.
    /// Yang terbuka tersimpan permanen dan tidak hilang saat New Game.
    /// </summary>
    public class ChapterSelectUI : MonoBehaviour
    {
        public GameObject panel;
        public Button backButton;
        [Tooltip("Satu tombol per chapter, urutan = Prolog, Chapter 1, 2, 3, 4, Epilog.")]
        public Button[] chapterButtons;
        public Text[] chapterLabels;
        public ConfirmDialogUI confirm;
        [Tooltip("HANYA untuk versi uji coba: membuka semua chapter. Matikan untuk versi rilis.")]
        public bool unlockAllForTesting = false;

        public bool IsOpen
        {
            get { return panel.activeSelf; }
        }

        void Awake()
        {
            backButton.onClick.AddListener(Close);
            for (int i = 0; i < chapterButtons.Length; i++)
            {
                int index = i;
                chapterButtons[i].onClick.AddListener(delegate { OnChapter(index); });
            }
            panel.SetActive(false);
        }

        public void Open()
        {
            Refresh();
            panel.SetActive(true);
        }

        public void Close()
        {
            panel.SetActive(false);
        }

        void Refresh()
        {
            for (int i = 0; i < chapterButtons.Length; i++)
            {
                if (i >= ChapterInfo.Order.Length)
                {
                    chapterButtons[i].gameObject.SetActive(false);
                    continue;
                }
                string id = ChapterInfo.Order[i];
                bool open = unlockAllForTesting || SaveSystem.IsChapterUnlocked(id);
                open = open && ChapterInfo.ScriptExists(id);
                chapterButtons[i].interactable = open;
                chapterLabels[i].text = ChapterInfo.DisplayName(id) + (open ? "" : "\n(terkunci)");
            }
        }

        void OnChapter(int index)
        {
            if (index < 0 || index >= ChapterInfo.Order.Length) return;
            string id = ChapterInfo.Order[index];
            if (confirm != null && SaveSystem.Data.hasSave)
                confirm.Show("Mulai " + ChapterInfo.DisplayName(id) + " dari awal?\nProgres 'Continue' saat ini akan tergantikan.", "Mulai", "Batal", delegate { StartNow(id); });
            else
                StartNow(id);
        }

        void StartNow(string id)
        {
            GameSession.StartChapter(id);
            SceneManager.LoadScene(GameConfig.GameScene);
        }
    }
}
