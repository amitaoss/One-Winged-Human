using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OneWingedHuman
{
    /// <summary>Catatan saat pemain masuk ke sebuah chapter (untuk Chapter Select). Tidak dihapus oleh New Game.</summary>
    [Serializable]
    public class ChapterRecord
    {
        public string id;
        public string[] inventory;
        public int accept;
        public int reject;
        public string lastChoice;
        public string skin;
        public string bgm;
    }

    [Serializable]
    public class SaveData
    {
        public bool hasSave;                 // true setelah checkpoint pertama
        public string script = "Prolog";     // nama file naskah di Resources/Story
        public int line;                     // indeks node tempat checkpoint (awal blok BG)
        public string bgm = "";              // BGM yang sedang main saat checkpoint
        public int acceptCount;              // jumlah pilihan "menerima" (Chapter 2-4) -> menentukan Good/Bad ending
        public string lastChoice = "";       // tag pilihan terakhir: "accept" / "reject" (untuk varian gambar Gallery)
        public string ending = "";           // ending yang didapat: good / bad / secret
        public int rejectCount;              // jumlah pilihan "menolak"
        public string dialogSkin = "";       // skin kotak dialog saat checkpoint ("" / "fairy" = peri, "human" = manusia)
        public string[] inventory = new string[GameConfig.InventorySlots];
        public bool[] gallery = new bool[GameConfig.GallerySlots];
        public string[] galleryVariant = new string[GameConfig.GallerySlots];
        public List<ChapterRecord> chapters = new List<ChapterRecord>();   // chapter yang pernah dimasuki (Chapter Select)   // varian gambar per slot (mis. "A" / "B")
    }

    /// <summary>
    /// Simpan progres ke file JSON di memori lokal (Application.persistentDataPath/save.json).
    /// Autosave terjadi di setiap awal blok BG pada naskah.
    /// </summary>
    public static class SaveSystem
    {
        static SaveData data;

        static string FilePath
        {
            get { return Path.Combine(Application.persistentDataPath, "save.json"); }
        }

        public static SaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        static void Load()
        {
            try
            {
                if (File.Exists(FilePath))
                    data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] Gagal membaca save: " + e.Message);
            }
            if (data == null) data = new SaveData();
            if (data.chapters == null) data.chapters = new List<ChapterRecord>();
            if (data.inventory == null || data.inventory.Length != GameConfig.InventorySlots)
            {
                string[] fixedInv = new string[GameConfig.InventorySlots];
                if (data.inventory != null)
                    Array.Copy(data.inventory, fixedInv, Mathf.Min(data.inventory.Length, fixedInv.Length));
                data.inventory = fixedInv;
            }
            if (data.galleryVariant == null || data.galleryVariant.Length != GameConfig.GallerySlots)
            {
                string[] fixedVar = new string[GameConfig.GallerySlots];
                if (data.galleryVariant != null)
                    Array.Copy(data.galleryVariant, fixedVar, Mathf.Min(data.galleryVariant.Length, fixedVar.Length));
                data.galleryVariant = fixedVar;
            }
            if (data.gallery == null || data.gallery.Length != GameConfig.GallerySlots)
            {
                bool[] fixedGal = new bool[GameConfig.GallerySlots];
                if (data.gallery != null)
                    Array.Copy(data.gallery, fixedGal, Mathf.Min(data.gallery.Length, fixedGal.Length));
                data.gallery = fixedGal;
            }
        }

        public static void Save()
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] Gagal menulis save: " + e.Message);
            }
        }

        /// <summary>New Game: progres cerita & inventory dihapus, Gallery yang sudah terbuka tetap disimpan.</summary>
        public static void StartNewGame()
        {
            bool[] keepGallery = Data.gallery;
            string[] keepVariant = Data.galleryVariant;
            List<ChapterRecord> keepChapters = Data.chapters;
            data = new SaveData();
            data.gallery = keepGallery;
            data.galleryVariant = keepVariant;
            data.chapters = keepChapters;
            Save();
        }

        public static void Checkpoint(string script, int line, string bgm)
        {
            SaveData d = Data;
            d.hasSave = true;
            d.script = script;
            d.line = line;
            d.bgm = bgm ?? "";
            d.inventory = InventoryManager.Snapshot();
            Save();
        }

        public static void UnlockGallery(int index)
        {
            UnlockGallery(index, null);
        }

        /// <summary>Buka slot Gallery. variant (opsional) = gambar mana yang ditampilkan; yang terakhir dipilih menang.</summary>
        public static void UnlockGallery(int index, string variant)
        {
            UnlockGallery(index, variant, true);
        }

        /// <summary>overwriteVariant = false: kalau slot sudah punya varian, varian lama dipertahankan.</summary>
        public static void UnlockGallery(int index, string variant, bool overwriteVariant)
        {
            if (index < 0 || index >= GameConfig.GallerySlots) return;
            bool changed = false;
            if (!Data.gallery[index])
            {
                Data.gallery[index] = true;
                changed = true;
            }
            bool canWriteVariant = overwriteVariant || string.IsNullOrEmpty(Data.galleryVariant[index]);
            if (canWriteVariant && !string.IsNullOrEmpty(variant) && Data.galleryVariant[index] != variant)
            {
                Data.galleryVariant[index] = variant;
                changed = true;
            }
            if (changed) Save();
        }

        // ------------------------------------------------------------ Chapter Select
        public static void RecordChapterStart(string id, string[] inventory, int accept, int reject, string lastChoice, string skin, string bgm)
        {
            if (string.IsNullOrEmpty(id)) return;
            ChapterRecord r = GetChapterRecord(id);
            if (r == null)
            {
                r = new ChapterRecord();
                r.id = id;
                Data.chapters.Add(r);
            }
            r.inventory = inventory != null ? (string[])inventory.Clone() : new string[GameConfig.InventorySlots];
            r.accept = accept;
            r.reject = reject;
            r.lastChoice = lastChoice ?? "";
            r.skin = skin ?? "";
            r.bgm = bgm ?? "";
            Save();
        }

        public static ChapterRecord GetChapterRecord(string id)
        {
            for (int i = 0; i < Data.chapters.Count; i++)
                if (UIHelpers.SameName(Data.chapters[i].id, id)) return Data.chapters[i];
            return null;
        }

        /// <summary>Chapter terbuka kalau pernah dimasuki. Prolog selalu terbuka. Save lama (tanpa catatan): semua chapter sampai posisi save terbuka.</summary>
        public static bool IsChapterUnlocked(string id)
        {
            if (Array.IndexOf(ChapterInfo.Order, id) == 0) return true;
            if (GetChapterRecord(id) != null) return true;
            if (Data.hasSave)
            {
                int cur = Array.IndexOf(ChapterInfo.Order, Data.script);
                int idx = Array.IndexOf(ChapterInfo.Order, id);
                return cur >= 0 && idx >= 0 && idx <= cur;
            }
            return false;
        }

        public static string GetGalleryVariant(int index)
        {
            if (index < 0 || index >= GameConfig.GallerySlots) return null;
            return Data.galleryVariant[index];
        }

        public static bool IsGalleryUnlocked(int index)
        {
            if (index < 0 || index >= GameConfig.GallerySlots) return false;
            return Data.gallery[index];
        }

        /// <summary>Dipakai menu Editor untuk menghapus save saat testing.</summary>
        public static void DeleteAll()
        {
            data = null;
            try { if (File.Exists(FilePath)) File.Delete(FilePath); } catch (Exception) { }
            data = new SaveData();
        }
    }
}
