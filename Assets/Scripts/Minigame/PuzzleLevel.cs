using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Taruh di akar prefab level puzzle (Assets/Resources/PuzzleLevels/*.prefab).
    /// Isi prefab: 'Background', 'Frame' (area foto utuh), 'Slots' (penanda Slot_&lt;nama potongan&gt;), 'Pieces' (potongan yang digeser).
    /// </summary>
    public class PuzzleLevel : MonoBehaviour
    {
        public string locationName = "Puzzle";
        [Tooltip("Nama BG di GameDatabase. Kalau sprite-nya sudah diisi di sana, otomatis dipakai sebagai latar puzzle.")]
        public string backgroundName = "";
        public Image backgroundImage;
        public Text backgroundLabel;
        [TextArea(1, 2)] public string hint = "Perbaiki menjadi foto yang utuh!";
        [Tooltip("Teks petunjuk setelah semua potongan menempel (saat tombol Lanjut muncul). Kosong = teks tidak berubah.")]
        [TextArea(1, 2)] public string completeHint = "Foto sudah utuh kembali.";
        [Tooltip("Seberapa dekat potongan harus dilepas dari posisinya supaya menempel (pecahan lebar layar). Makin besar = makin mudah.")]
        public float snapDistance = 0.06f;
        public float finishDelay = 1.0f;

        public void ApplyBackgroundFromDatabase()
        {
            if (string.IsNullOrEmpty(backgroundName) || backgroundImage == null) return;
            BackgroundEntry e = GameDatabase.Instance.FindBackground(backgroundName);
            if (e == null || e.sprite == null) return;
            backgroundImage.sprite = e.sprite;
            backgroundImage.color = Color.white;
            if (backgroundLabel != null) backgroundLabel.gameObject.SetActive(false);
        }
    }
}
