using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>Fungsi bantu umum untuk UI & placeholder.</summary>
    public static class UIHelpers
    {
        static Font cachedFont;

        /// <summary>Font bawaan Unity (dipakai selama belum ada font sendiri).</summary>
        public static Font GetFont()
        {
            if (cachedFont == null)
                cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return cachedFont;
        }

        /// <summary>Warna placeholder yang konsisten untuk satu nama.</summary>
        public static Color ColorFromName(string name)
        {
            if (string.IsNullOrEmpty(name)) return Color.gray;
            int h = 17;
            string lower = name.ToLowerInvariant();
            for (int i = 0; i < lower.Length; i++) h = h * 31 + lower[i];
            float hue = (Mathf.Abs(h % 360)) / 360f;
            return Color.HSVToRGB(hue, 0.35f, 0.9f);
        }

        /// <summary>
        /// Kalau sprite ada -> tampilkan sprite. Kalau belum -> kotak berwarna + label nama (placeholder).
        /// </summary>
        public static void ApplyVisual(Image image, Text label, Sprite sprite, Color placeholderColor, string labelText)
        {
            if (image == null) return;
            if (sprite != null)
            {
                image.sprite = sprite;
                image.color = Color.white;
                if (label != null) label.gameObject.SetActive(false);
            }
            else
            {
                image.sprite = null;
                image.color = placeholderColor;
                if (label != null)
                {
                    label.text = labelText;
                    label.gameObject.SetActive(true);
                }
            }
        }

        public static bool SameName(string a, string b)
        {
            return string.Equals((a ?? "").Trim(), (b ?? "").Trim(), System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
