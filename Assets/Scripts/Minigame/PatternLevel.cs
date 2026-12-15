using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Taruh di akar prefab level pattern-matching (Assets/Resources/PatternLevels/*.prefab).
    /// Isi prefab: 'Background', 'PetalArea' (kotak hitam), 'Petals' (kelopak putih), 'TargetBox' + 'TargetImage' (kelopak hitam di bawah).
    /// </summary>
    public class PatternLevel : MonoBehaviour
    {
        [TextArea(1, 2)] public string prompt = "Temukan yang memiliki pola sama!";
        [Tooltip("Nama BG di GameDatabase. Kalau sprite-nya sudah diisi di sana, otomatis dipakai sebagai latar.")]
        public string backgroundName = "";
        public Image backgroundImage;
        public Text backgroundLabel;
        [Tooltip("Image di kotak bawah yang menampilkan kelopak hitam (pola yang harus dicari).")]
        public Image targetImage;
        [Tooltip("Dicentang = urutan kelopak hitam yang muncul diacak tiap permainan.")]
        public bool shuffleOrder = true;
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
