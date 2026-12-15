using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Membuat level minigame selalu memiliki rasio tetap (sama dengan rasio gambar latar) dan berada di tengah layar,
    /// sehingga gambar latar dan objek di atasnya tidak pernah bergeser satu sama lain di layar HP/tablet berbeda.
    /// Sisa layar di kiri-kanan atau atas-bawah diisi salinan latar yang digelapkan (Backdrop), jadi tidak ada kotak kosong.
    /// </summary>
    public static class LevelFitter
    {
        public static float AspectOf(Sprite s)
        {
            if (s != null && s.rect.height > 1f) return s.rect.width / s.rect.height;
            return 16f / 9f;
        }

        /// <summary>Level pas di dalam layar (tidak terpotong), rasio = aspect.</summary>
        public static void FitInParent(RectTransform rt, float aspect)
        {
            AspectRatioFitter f = rt.GetComponent<AspectRatioFitter>();
            if (f == null) f = rt.gameObject.AddComponent<AspectRatioFitter>();
            f.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            f.aspectRatio = aspect;
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        }

        /// <summary>Lapisan latar penuh layar (di belakang level).</summary>
        public static Image CreateBackdrop(RectTransform container)
        {
            GameObject go = new GameObject("Backdrop", typeof(RectTransform));
            go.transform.SetParent(container, false);
            go.transform.SetAsFirstSibling();
            RectTransform r = (RectTransform)go.transform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.raycastTarget = false;
            AspectRatioFitter f = go.AddComponent<AspectRatioFitter>();
            f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            f.aspectRatio = 16f / 9f;
            return img;
        }

        public static void SetBackdrop(Image backdrop, Sprite sprite, Color placeholder)
        {
            if (backdrop == null) return;
            backdrop.sprite = sprite;
            backdrop.color = sprite != null
                ? new Color(0.6f, 0.6f, 0.6f, 1f)
                : new Color(placeholder.r * 0.6f, placeholder.g * 0.6f, placeholder.b * 0.6f, 1f);
            AspectRatioFitter f = backdrop.GetComponent<AspectRatioFitter>();
            if (f != null)
            {
                f.aspectRatio = AspectOf(sprite);
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)backdrop.transform);
            }
        }
    }
}
