namespace OneWingedHuman
{
    /// <summary>Titipan data antar-scene: dari Main Menu ke scene Game.</summary>
    public static class GameSession
    {
        public static bool initialized;
        public static string script = "Prolog";
        public static int line;
        public static string bgm = "";
        public static string skin = "";
        public static int accept;
        public static string lastChoice = "";
        public static string ending = "";
        public static int reject;

        public static void StartNewGame()
        {
            SaveSystem.StartNewGame();
            InventoryManager.Clear();
            script = "Prolog";
            line = 0;
            bgm = "";
            skin = "";
            accept = 0;
            reject = 0;
            lastChoice = "";
            ending = "";
            initialized = true;
        }

        public static void StartContinue()
        {
            SaveData d = SaveSystem.Data;
            InventoryManager.LoadFromSave();
            script = d.script;
            line = d.line;
            bgm = d.bgm;
            skin = d.dialogSkin ?? "";
            accept = d.acceptCount;
            reject = d.rejectCount;
            lastChoice = d.lastChoice ?? "";
            ending = d.ending ?? "";
            initialized = true;
        }

        /// <summary>Chapter Select: mulai dari awal sebuah chapter dengan keadaan (inventory, pilihan, skin) saat pertama kali memasukinya.</summary>
        public static void StartChapter(string id)
        {
            ChapterRecord r = SaveSystem.GetChapterRecord(id);
            if (r != null)
            {
                InventoryManager.LoadFrom(r.inventory);
                accept = r.accept;
                reject = r.reject;
                lastChoice = r.lastChoice ?? "";
                skin = r.skin ?? "";
                bgm = r.bgm ?? "";
            }
            else
            {
                InventoryManager.Clear();
                accept = 0;
                reject = 0;
                lastChoice = "";
                skin = id == "Epilog" ? "human" : "";
                bgm = "";
            }
            ending = "";
            script = id;
            line = 0;
            initialized = true;
        }

        /// <summary>Dipakai kalau scene Game di-Play langsung dari Editor (tanpa lewat Main Menu).</summary>
        public static void StartEditorTest()
        {
            InventoryManager.Clear();
            script = "Prolog";
            line = 0;
            bgm = "";
            skin = "";
            accept = 0;
            reject = 0;
            lastChoice = "";
            ending = "";
            initialized = true;
        }
    }
}
