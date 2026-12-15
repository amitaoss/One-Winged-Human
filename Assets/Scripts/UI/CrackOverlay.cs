using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Efek retakan layar. Lapisan ini berada DI ATAS background dan karakter (retak ikut mengenai karakter)
    /// tetapi DI BAWAH kotak dialog (teks tetap nyaman dibaca).
    /// Dipanggil dari naskah lewat tag dialog:  LILI{blur;crack=3}: teks
    /// crack=N menampilkan retakan 1..N; crack=0 menghapus semua. Retakan otomatis hilang saat BG berganti.
    /// Gambar tiap retakan = Image anak 'Crack1'..'Crack5' (ganti Source Image dengan gambar retakanmu, PNG transparan seukuran layar).
    /// </summary>
    public class CrackOverlay : MonoBehaviour
    {
        public Image[] cracks;
        public float appearSeconds = 0.18f;
        [Tooltip("SFX saat retakan bertambah (satu kali per penambahan, walau beberapa retakan muncul sekaligus). Nama harus ada di GameDatabase > Audio.")]
        public string crackSfx = "sfx_crack";

        int level;

        void Awake()
        {
            ResetInstant();
        }

        public void SetLevel(int n)
        {
            n = Mathf.Clamp(n, 0, cracks.Length);
            if (n == level) return;
            int old = level;
            level = n;
            if (n > old && !string.IsNullOrEmpty(crackSfx)) AudioManager.Instance.PlaySfx(crackSfx);
            for (int i = 0; i < cracks.Length; i++)
            {
                if (i < n)
                {
                    if (i >= old) StartCoroutine(Appear(cracks[i]));
                }
                else
                {
                    cracks[i].gameObject.SetActive(false);
                }
            }
        }

        public void ResetInstant()
        {
            StopAllCoroutines();
            level = 0;
            for (int i = 0; i < cracks.Length; i++)
            {
                Color c = cracks[i].color;
                c.a = 1f;
                cracks[i].color = c;
                cracks[i].rectTransform.localScale = Vector3.one;
                cracks[i].gameObject.SetActive(false);
            }
        }

        IEnumerator Appear(Image img)
        {
            img.gameObject.SetActive(true);
            float t = 0f;
            while (t < appearSeconds)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / appearSeconds);
                Color c = img.color;
                c.a = k;
                img.color = c;
                float s = Mathf.Lerp(1.05f, 1f, k);
                img.rectTransform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            Color end = img.color;
            end.a = 1f;
            img.color = end;
            img.rectTransform.localScale = Vector3.one;
        }
    }
}
