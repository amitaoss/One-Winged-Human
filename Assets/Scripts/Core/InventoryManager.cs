using UnityEngine;

namespace OneWingedHuman
{
    /// <summary>
    /// Data inventory "hidup" selama bermain. Disimpan ke file hanya saat checkpoint
    /// (supaya Continue konsisten dengan awal blok cerita tempat kamu berhenti).
    /// Item biasa mengisi kotak dari kiri; kotak "?" (SecretSlot) hanya diisi Secret Object.
    /// </summary>
    public static class InventoryManager
    {
        static string[] slots = new string[GameConfig.InventorySlots];

        public static void Clear()
        {
            slots = new string[GameConfig.InventorySlots];
        }

        public static void LoadFromSave()
        {
            slots = new string[GameConfig.InventorySlots];
            string[] saved = SaveSystem.Data.inventory;
            for (int i = 0; i < slots.Length && i < saved.Length; i++)
                slots[i] = string.IsNullOrEmpty(saved[i]) ? null : saved[i];
        }

        public static void LoadFrom(string[] source)
        {
            slots = new string[GameConfig.InventorySlots];
            if (source == null) return;
            for (int i = 0; i < slots.Length && i < source.Length; i++)
                slots[i] = string.IsNullOrEmpty(source[i]) ? null : source[i];
        }

        public static string[] Snapshot()
        {
            return (string[])slots.Clone();
        }

        public static string GetSlot(int index)
        {
            if (index < 0 || index >= slots.Length) return null;
            return slots[index];
        }

        public static bool Has(string itemName)
        {
            for (int i = 0; i < slots.Length; i++)
                if (UIHelpers.SameName(slots[i], itemName) && slots[i] != null) return true;
            return false;
        }

        /// <summary>Tambah item. Return false kalau sudah ada / inventory penuh.</summary>
        public static bool Add(string itemName, bool secret)
        {
            if (string.IsNullOrEmpty(itemName)) return false;
            if (Has(itemName)) return false;

            if (secret)
            {
                slots[GameConfig.SecretSlot] = itemName;
                GalleryRules.OnItemObtained(itemName);
                return true;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (i == GameConfig.SecretSlot) continue;   // kotak "?" dilompati
                if (string.IsNullOrEmpty(slots[i]))
                {
                    slots[i] = itemName;
                    GalleryRules.OnItemObtained(itemName);
                    return true;
                }
            }
            Debug.LogWarning("[Inventory] Penuh, item tidak masuk: " + itemName);
            return false;
        }
    }
}
