using UnityEngine;

namespace OneWingedHuman
{
    /// <summary>
    /// Membuka slot Gallery berdasarkan aturan di GameDatabase:
    ///  - Items > Gallery Slot (+ Gallery Variant): slot terbuka saat item itu masuk ke inventory.
    ///  - Gallery Rules: slot terbuka saat chapter tertentu selesai (perintah END / CREDITS), dengan varian gambar
    ///    tetap, berdasarkan pilihan terakhir (accept/reject), atau berdasarkan ending (good/bad/secret).
    /// Perintah naskah "GALLERY: n [varian]" tetap bisa dipakai untuk kasus khusus.
    /// </summary>
    public static class GalleryRules
    {
        public static void OnItemObtained(string itemName)
        {
            ItemEntry e = GameDatabase.Instance.FindItem(itemName);
            if (e == null || e.gallerySlot < 1 || e.gallerySlot > GameConfig.GallerySlots) return;
            SaveSystem.UnlockGallery(e.gallerySlot - 1, e.galleryVariant, true);
        }

        public static void OnChapterEnd(string chapterId, string lastChoice, string ending)
        {
            GameDatabase db = GameDatabase.Instance;
            if (db.galleryRules == null) return;
            for (int i = 0; i < db.galleryRules.Count; i++)
            {
                ChapterGalleryRule r = db.galleryRules[i];
                if (!UIHelpers.SameName(r.chapterId, chapterId)) continue;
                if (r.slot < 1 || r.slot > GameConfig.GallerySlots) continue;

                string variant = null;
                switch (r.variantMode)
                {
                    case GalleryVariantMode.Fixed: variant = r.fixedVariant; break;
                    case GalleryVariantMode.LastChoice: variant = lastChoice; break;
                    case GalleryVariantMode.Ending: variant = ending; break;
                }
                SaveSystem.UnlockGallery(r.slot - 1, variant, !r.keepExistingVariant);
            }
        }
    }
}
