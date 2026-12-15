using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Taruh di akar prefab level password-input (Assets/Resources/PasswordLevels/*.prefab).
    /// Isi prefab: 'Background', 'LockedBox' (gambar kotak), dan 'Notes' (catatan petunjuk, urutan = urutan dilihat pemain).
    /// </summary>
    public class PasswordLevel : MonoBehaviour
    {
        [Tooltip("Kombinasi angka yang benar.")]
        public string password = "8704";
        [Tooltip("Tulisan di kiri atas layar.")]
        [TextArea(1, 2)] public string prompt = "Masukkan password yang tepat untuk membuka box!";
        [Tooltip("Tulisan pada panel yang muncul saat tombol Hint ditekan.")]
        [TextArea(2, 4)] public string hint = "Perhatikan semua huruf pertama dari setiap kalimat dalam masing-masing Notes!";
        [Tooltip("Nama BG di GameDatabase. Kalau sprite-nya sudah diisi di sana, otomatis dipakai sebagai latar.")]
        public string backgroundName = "";
        public Image backgroundImage;
        public Text backgroundLabel;
        [Tooltip("Catatan petunjuk, urutan = urutan saat pemain menekan panah (mis. Hijau, Ungu, Kuning, Biru).")]
        public GameObject[] notes;
        [Tooltip("Jeda (detik) setelah password benar sebelum minigame selesai. Cukup lama supaya lampu box yang berubah merah -> hijau terlihat.")]
        public float successDelay = 2f;

        [Header("Box (lampu merah -> hijau)")]
        [Tooltip("Gambar box yang berganti saat password benar. Biasanya objek 'LockedBox'.")]
        public Image lockedBoxImage;
        [Tooltip("Gambar box saat terkunci (lampu merah).")]
        public Sprite boxClosedSprite;
        [Tooltip("Gambar box saat terbuka (lampu hijau).")]
        public Sprite boxOpenSprite;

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
