using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    public enum StepKind
    {
        TapObject,      // pemain harus tap satu objek tertentu
        TapAnywhere     // tap di mana saja untuk lanjut
    }

    public enum StepAction
    {
        None,           // tidak ada gerakan (mis. tap rak kaca = hanya SFX)
        Lift,           // objek terangkat (bergeser ke atas)
        MoveTo          // objek pindah ke penanda "Target_..." di level
    }

    /// <summary>Satu langkah urutan point-and-click. Daftar langkah diatur di Inspector prefab level.</summary>
    [Serializable]
    public class PointClickStep
    {
        [Tooltip("Teks petunjuk di kiri atas layar, mis. 'LILI: Hmm sepertinya butuh kunci…'")]
        [TextArea(1, 3)] public string hint;
        public StepKind kind = StepKind.TapObject;
        [Tooltip("Nama objek (Point Click Item > Object Name) yang harus di-tap.")]
        public string targetObject;
        [Tooltip("Objek yang kalau di-tap dianggap SALAH (SFX getar + objek bergetar). Pemain tetap harus tap target.")]
        public string[] wrongObjects = new string[0];
        public StepAction action = StepAction.MoveTo;
        [Tooltip("MoveTo: nama penanda tujuan (anak prefab berawalan 'Target_').")]
        public string moveTarget;
        [Tooltip("Lift: geser sebesar pecahan lebar/tinggi level. (0, 0.4) = naik 40% tinggi layar.")]
        public Vector2 liftOffset = new Vector2(0f, 0.4f);
        [Tooltip("MoveTo: skala objek saat sampai (1 = ukuran tetap).")]
        public float arriveScale = 1f;
        public float moveSeconds = 0.6f;
        [Tooltip("Nama SFX yang diputar saat tap benar (kosong = tidak ada).")]
        public string sfx;
        [Tooltip("Jeda setelah aksi, mis. 3 detik untuk efek kunci terbuka.")]
        public float waitAfterSeconds;
        [Tooltip("SFX yang diputar SETELAH aksi selesai (mis. bunyi gembok terbuka saat kunci sampai). Kosong = tidak ada.")]
        public string sfxAfter;
        [Tooltip("Objek yang dimunculkan (fade-in) pada langkah ini. Objek tersebut sebaiknya bercentang 'Start Hidden'.")]
        public string[] showObjects = new string[0];
        [Tooltip("Objek yang disembunyikan (fade-out) pada langkah ini.")]
        public string[] hideObjects = new string[0];
        [Tooltip("Centang = munculkan/sembunyikan objek di atas BERSAMAAN dengan aksi. Tidak dicentang = sesudah aksi selesai.")]
        public bool showHideFirst;
        [Tooltip("Centang = objek target dipindah ke lapisan paling depan saat langkah dimulai (agar tidak tertutup objek pengecoh).")]
        public bool bringTargetToFront;
    }

    /// <summary>
    /// Taruh di akar prefab level point-and-click (Assets/Resources/PointClickLevels/*.prefab).
    /// Isi 'Steps' = urutan yang harus dilakukan pemain.
    /// </summary>
    public class PointClickLevel : MonoBehaviour
    {
        public string locationName = "Lokasi";
        [Tooltip("Nama BG di GameDatabase. Kalau sprite-nya sudah diisi di sana, otomatis dipakai sebagai latar level ini.")]
        public string backgroundName = "";
        public Image backgroundImage;
        public Text backgroundLabel;
        public float finishDelay = 0.8f;
        public List<PointClickStep> steps = new List<PointClickStep>();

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
