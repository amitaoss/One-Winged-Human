using System;
using System.IO;
using UnityEngine;

namespace OneWingedHuman
{
    /// <summary>Satu slot save manual (isi = posisi checkpoint terakhir saat pemain menyimpan).</summary>
    [Serializable]
    public class SaveSlotData
    {
        public bool used;
        public string script = "";
        public int line;
        public string bgm = "";
        public int accept;
        public int reject;
        public string lastChoice = "";
        public string ending = "";
        public string skin = "";
        public string[] inventory = new string[GameConfig.InventorySlots];
        public string savedAt = "";
    }

    [Serializable]
    class SaveSlotFile
    {
        public SaveSlotData[] slots;
    }

    /// <summary>
    /// 12 slot save manual (Save &amp; Load). Disimpan di Application.persistentDataPath/slots.json,
    /// terpisah dari save.json (autosave / tombol Continue). New Game TIDAK menghapus slot manual.
    /// </summary>
    public static class SaveSlots
    {
        public const int Count = 12;
        public const int Columns = 3;   // 3 kolom x 4 baris

        static SaveSlotData[] slots;

        static string FilePath
        {
            get { return Path.Combine(Application.persistentDataPath, "slots.json"); }
        }

        static void EnsureLoaded()
        {
            if (slots != null) return;
            try
            {
                if (File.Exists(FilePath))
                {
                    SaveSlotFile f = JsonUtility.FromJson<SaveSlotFile>(File.ReadAllText(FilePath));
                    if (f != null) slots = f.slots;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Slots] Gagal membaca slot: " + e.Message);
            }

            SaveSlotData[] fixedSlots = new SaveSlotData[Count];
            for (int i = 0; i < Count; i++)
            {
                SaveSlotData s = (slots != null && i < slots.Length) ? slots[i] : null;
                if (s == null) s = new SaveSlotData();
                if (s.inventory == null || s.inventory.Length != GameConfig.InventorySlots)
                {
                    string[] inv = new string[GameConfig.InventorySlots];
                    if (s.inventory != null) Array.Copy(s.inventory, inv, Mathf.Min(s.inventory.Length, inv.Length));
                    s.inventory = inv;
                }
                fixedSlots[i] = s;
            }
            slots = fixedSlots;
        }

        static void Write()
        {
            try
            {
                SaveSlotFile f = new SaveSlotFile();
                f.slots = slots;
                File.WriteAllText(FilePath, JsonUtility.ToJson(f, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Slots] Gagal menulis slot: " + e.Message);
            }
        }

        public static SaveSlotData Get(int index)
        {
            EnsureLoaded();
            if (index < 0 || index >= Count) return new SaveSlotData();
            return slots[index];
        }

        public static bool IsUsed(int index)
        {
            return Get(index).used;
        }

        /// <summary>Salin checkpoint terakhir (yang juga dipakai tombol Continue) ke slot. False kalau belum ada yang bisa disimpan.</summary>
        public static bool SaveFromCurrent(int index)
        {
            EnsureLoaded();
            if (index < 0 || index >= Count) return false;
            SaveData d = SaveSystem.Data;
            if (!d.hasSave) return false;

            SaveSlotData s = new SaveSlotData();
            s.used = true;
            s.script = d.script;
            s.line = d.line;
            s.bgm = d.bgm ?? "";
            s.accept = d.acceptCount;
            s.reject = d.rejectCount;
            s.lastChoice = d.lastChoice ?? "";
            s.ending = d.ending ?? "";
            s.skin = d.dialogSkin ?? "";
            s.inventory = new string[GameConfig.InventorySlots];
            if (d.inventory != null)
                Array.Copy(d.inventory, s.inventory, Mathf.Min(d.inventory.Length, s.inventory.Length));
            s.savedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            slots[index] = s;
            Write();
            return true;
        }

        /// <summary>Jadikan isi slot sebagai posisi permainan (juga menjadi autosave/Continue). Setelah ini tinggal LoadScene(Game).</summary>
        public static bool LoadIntoSession(int index)
        {
            EnsureLoaded();
            if (index < 0 || index >= Count) return false;
            SaveSlotData s = slots[index];
            if (!s.used) return false;

            SaveData d = SaveSystem.Data;
            d.hasSave = true;
            d.script = s.script;
            d.line = s.line;
            d.bgm = s.bgm ?? "";
            d.acceptCount = s.accept;
            d.rejectCount = s.reject;
            d.lastChoice = s.lastChoice ?? "";
            d.ending = s.ending ?? "";
            d.dialogSkin = s.skin ?? "";
            d.inventory = new string[GameConfig.InventorySlots];
            if (s.inventory != null)
                Array.Copy(s.inventory, d.inventory, Mathf.Min(s.inventory.Length, d.inventory.Length));
            SaveSystem.Save();

            GameSession.StartContinue();
            return true;
        }

        public static void Delete(int index)
        {
            EnsureLoaded();
            if (index < 0 || index >= Count) return;
            slots[index] = new SaveSlotData();
            Write();
        }

        /// <summary>Khusus menu Editor untuk testing.</summary>
        public static void DeleteAll()
        {
            slots = null;
            try { if (File.Exists(FilePath)) File.Delete(FilePath); } catch (Exception) { }
            EnsureLoaded();
        }
    }
}
