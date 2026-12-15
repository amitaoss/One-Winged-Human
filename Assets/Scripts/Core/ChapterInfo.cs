using UnityEngine;

namespace OneWingedHuman
{
    /// <summary>
    /// Urutan chapter. Nama harus sama dengan nama file naskah di Assets/Resources/Story/.
    /// Epilog (Good/Bad/Secret ending) akan dicabangkan nanti saat Epilog dibuat.
    /// </summary>
    public static class ChapterInfo
    {
        public static readonly string[] Order = { "Prolog", "Chapter1", "Chapter2", "Chapter3", "Chapter4", "Epilog" };

        public static string DisplayName(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            if (id == "Prolog") return "Prolog";
            if (id == "Epilog") return "Epilog";
            if (id.StartsWith("Chapter")) return "Chapter " + id.Substring("Chapter".Length);
            return id;
        }

        public static string Next(string id)
        {
            for (int i = 0; i < Order.Length - 1; i++)
                if (Order[i] == id) return Order[i + 1];
            return null;
        }

        public static bool ScriptExists(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            return Resources.Load<TextAsset>("Story/" + id) != null;
        }
    }
}
