using System.Collections.Generic;

namespace OneWingedHuman
{
    public enum NodeType
    {
        Bg, Center, Say, Show, Hide, Choice, Label, Goto,
        Item, Gallery, Bgm, Sfx, Hidden, End, Wait,
        PointClick, Popup, IfItem, Puzzle, Password, PopupTap, Skin,
        Ending, Credits, BoxText, FadeOut, Pattern
    }

    public class ChoiceOption
    {
        public string text;
        public string label;
        public string tag;     // 'accept' / 'reject' (opsional, dari '=> LABEL #accept') untuk menghitung ending
    }

    /// <summary>Satu baris perintah dari file naskah.</summary>
    public class StoryNode
    {
        public NodeType type;
        public int sourceLine;               // nomor baris di file .txt (untuk pesan error)

        public string speaker = "";          // Say
        public string text = "";             // Say / Center
        public bool blur;                    // Say: {blur}
        public string sfx = "";              // Say: {sfx=nama}
        public float silent;                 // Say: {silent=detik}  (BGM sunyi + tap terkunci)
        public bool blurAll;                 // Say: {blurall}  (blur BG + karakter)
        public int crack = -1;               // Say: {crack=N}  (retakan layar sampai N; -1 = tidak diubah, 0 = hilang)

        public string arg = "";              // Bg / Show(nama karakter) / Item / Label / Goto / Bgm / Sfx / Hidden / End / Gallery
        public string arg2 = "";             // Show: ekspresi | IfItem: label tujuan
        public bool secret;                  // Item rahasia (kotak "?")
        public float number;                 // Wait: detik
        public List<ChoiceOption> choices;   // Choice

        /// <summary>True kalau teks diawali & diakhiri tanda kutip = ucapan langsung. Selain itu = narasi (miring).</summary>
        public bool IsSpoken
        {
            get
            {
                if (string.IsNullOrEmpty(text) || text.Length < 2) return false;
                char first = text[0];
                char last = text[text.Length - 1];
                bool open = first == '"' || first == '\u201C';
                bool close = last == '"' || last == '\u201D';
                return open && close;
            }
        }
    }
}
