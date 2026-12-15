using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneWingedHuman
{
    public enum PanMode
    {
        None,        // diam
        MoveRight,   // gambar bergeser ke kanan
        MoveLeft     // gambar bergeser ke kiri
    }

    [Serializable]
    public class BackgroundEntry
    {
        public string name;
        public Sprite sprite;
        public Color placeholderColor = new Color(0.75f, 0.75f, 0.75f, 1f);

        [Header("Efek gambar bergerak (opsional)")]
        [Tooltip("None = BG diam. MoveRight/MoveLeft = gambar bergeser pelan ke kanan/kiri.")]
        public PanMode pan = PanMode.None;
        [Tooltip("Lama satu kali geser (detik). Makin besar = makin pelan.")]
        public float panSeconds = 20f;
        [Tooltip("Pembesaran gambar supaya ada ruang untuk bergeser. 1.15 = 15% lebih besar. Makin besar = geseran makin jauh.")]
        public float panZoom = 1.15f;
        [Tooltip("Dicentang = bolak-balik terus. Tidak dicentang = sekali jalan lalu berhenti di ujung.")]
        public bool panLoop = false;
    }

    [Serializable]
    public class ExpressionEntry
    {
        public string expression;   // contoh: default, winced, smile
        public Sprite sprite;
    }

    [Serializable]
    public class CharacterEntry
    {
        public string name;
        [Tooltip("Karakter utama selalu muncul di kanan, NPC di kiri.")]
        public bool isMainCharacter;
        public Color placeholderColor = new Color(0.6f, 0.8f, 0.6f, 1f);
        public List<ExpressionEntry> expressions = new List<ExpressionEntry>();

        public Sprite GetExpressionSprite(string expression)
        {
            for (int i = 0; i < expressions.Count; i++)
                if (UIHelpers.SameName(expressions[i].expression, expression)) return expressions[i].sprite;
            return null;
        }
    }

    [Serializable]
    public class ItemEntry
    {
        public string name;
        public Sprite icon;
        [Tooltip("Gambar besar untuk pop-up di tengah layar (POPUP: ...). Kosong = memakai Icon.")]
        public Sprite popupSprite;
        [TextArea(2, 5)] public string description;
        public Color placeholderColor = new Color(0.67f, 0.56f, 0.85f, 1f);

        [Header("Gallery (opsional)")]
        [Tooltip("Saat item ini masuk ke inventory, slot Gallery ini terbuka (1-8). 0 = tidak membuka apa pun.")]
        [Range(0, 8)] public int gallerySlot = 0;
        [Tooltip("Varian gambar slot itu (mis. 'secret'). Kosong = gambar utama.")]
        public string galleryVariant = "";
    }

    public enum GalleryVariantMode
    {
        None,          // tanpa varian (memakai gambar utama slot)
        Fixed,         // varian tetap (isi 'Fixed Variant')
        LastChoice,    // varian = pilihan terakhir yang bertanda #accept / #reject
        Ending         // varian = ending yang didapat: good / bad / secret
    }

    /// <summary>Aturan: saat sebuah chapter selesai (perintah END / CREDITS), buka slot Gallery tertentu.</summary>
    [Serializable]
    public class ChapterGalleryRule
    {
        [Tooltip("Nama chapter, sama dengan nama file naskah: Chapter1, Chapter2, Chapter4, Epilog, dst.")]
        public string chapterId;
        [Tooltip("Slot Gallery yang dibuka (1-8).")]
        [Range(1, 8)] public int slot = 1;
        public GalleryVariantMode variantMode = GalleryVariantMode.None;
        [Tooltip("Dipakai kalau Variant Mode = Fixed.")]
        public string fixedVariant = "";
        [Tooltip("Dicentang = kalau slot sudah punya varian, JANGAN ditimpa.")]
        public bool keepExistingVariant = false;
    }

    [Serializable]
    public class GalleryVariant
    {
        [Tooltip("Kode varian, sama dengan yang ditulis di naskah: GALLERY: 3 A  ->  id = A")]
        public string id;
        public Sprite image;
    }

    [Serializable]
    public class GalleryEntry
    {
        public string title;
        [Tooltip("Gambar utama. Dipakai kalau slot dibuka tanpa varian (GALLERY: 3).")]
        public Sprite image;
        [Tooltip("Gambar alternatif untuk slot yang sama (mis. id A dan B untuk dua pilihan berbeda).")]
        public List<GalleryVariant> variants = new List<GalleryVariant>();
        public Color placeholderColor = new Color(1f, 0.72f, 0.72f, 1f);

        public Sprite GetImage(string variantId)
        {
            if (!string.IsNullOrEmpty(variantId) && variants != null)
            {
                for (int i = 0; i < variants.Count; i++)
                    if (UIHelpers.SameName(variants[i].id, variantId) && variants[i].image != null) return variants[i].image;
            }
            return image;
        }
    }

    [Serializable]
    public class AudioEntry
    {
        public string name;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    /// <summary>
    /// Satu-satunya tempat kamu mengganti placeholder dengan aset asli.
    /// Lokasi: Assets/Resources/GameDatabase.asset  (isi di Inspector).
    /// Nama di sini harus sama dengan nama yang dipakai di file naskah (Assets/Resources/Story/*.txt).
    /// </summary>
    [CreateAssetMenu(fileName = "GameDatabase", menuName = "One Winged Human/Game Database")]
    public class GameDatabase : ScriptableObject
    {
        public List<BackgroundEntry> backgrounds = new List<BackgroundEntry>();
        public List<CharacterEntry> characters = new List<CharacterEntry>();
        public List<ItemEntry> items = new List<ItemEntry>();
        public List<GalleryEntry> gallery = new List<GalleryEntry>();
        public List<AudioEntry> audio = new List<AudioEntry>();
        [Tooltip("Aturan pembukaan Gallery saat chapter selesai. Pembukaan karena item diatur di Items (Gallery Slot).")]
        public List<ChapterGalleryRule> galleryRules = new List<ChapterGalleryRule>();

        static GameDatabase instance;

        public static GameDatabase Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = Resources.Load<GameDatabase>("GameDatabase");
                    if (instance == null)
                    {
                        Debug.LogWarning("[GameDatabase] Assets/Resources/GameDatabase.asset tidak ditemukan. Jalankan menu One Winged Human > Setup Project.");
                        instance = CreateInstance<GameDatabase>();
                    }
                }
                return instance;
            }
        }

        public BackgroundEntry FindBackground(string n)
        {
            for (int i = 0; i < backgrounds.Count; i++)
                if (UIHelpers.SameName(backgrounds[i].name, n)) return backgrounds[i];
            return null;
        }

        public CharacterEntry FindCharacter(string n)
        {
            for (int i = 0; i < characters.Count; i++)
                if (UIHelpers.SameName(characters[i].name, n)) return characters[i];
            return null;
        }

        public ItemEntry FindItem(string n)
        {
            for (int i = 0; i < items.Count; i++)
                if (UIHelpers.SameName(items[i].name, n)) return items[i];
            return null;
        }

        public AudioEntry FindAudio(string n)
        {
            for (int i = 0; i < audio.Count; i++)
                if (UIHelpers.SameName(audio[i].name, n)) return audio[i];
            return null;
        }
    }
}
