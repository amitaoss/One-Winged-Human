using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>Satu ruangan pada level hidden-object bertipe "room-shifting" (Chapter 4).</summary>
    [Serializable]
    public class HiddenObjectRoom
    {
        public string roomName = "Ruangan";
        [Tooltip("Akar ruangan di prefab (berisi Background + Objects). Hanya satu ruangan yang aktif pada satu waktu.")]
        public GameObject root;
        [Tooltip("Nama BG di GameDatabase untuk latar ruangan ini (kalau sprite-nya sudah diisi, otomatis dipakai).")]
        public string backgroundName = "";
        public Image backgroundImage;
        public Text backgroundLabel;
    }

    /// <summary>
    /// Taruh di akar prefab level hidden-object (Assets/Resources/HiddenObjectLevels/*.prefab).
    /// Buka prefab -> geser anak-anak di bawah "Objects" untuk mengatur posisi objek.
    /// </summary>
    public class HiddenObjectLevel : MonoBehaviour
    {
        [Tooltip("Nama lokasi di kiri atas layar.")]
        public string locationName = "Lokasi";
        [Tooltip("Jumlah objek yang harus dicari tiap permainan. Diacak dari objek yang 'Is Target' dicentang; objek 'Always Target' selalu ikut.")]
        public int targetCount = 10;
        [Tooltip("Minimal jumlah objek di level ini (target + pengecoh). Hanya untuk peringatan di Console.")]
        public int minObjectCount = 30;
        [Tooltip("Nama BG di GameDatabase. Kalau sprite-nya sudah diisi di sana, otomatis dipakai sebagai latar level ini.")]
        public string backgroundName = "";
        public Image backgroundImage;
        public Text backgroundLabel;

        [Tooltip("Rasio gambar latar (lebar / tinggi). 0 = otomatis dari sprite latar (atau 16:9). Seluruh level dipertahankan pada rasio ini di semua ukuran layar.")]
        public float designAspect = 0f;

        [Header("Mode banyak ruangan / room-shifting (opsional; kosongkan untuk level biasa)")]
        [Tooltip("Isi dengan ruangan-ruangan (urutan = urutan perpindahan tombol panah kanan). Kosong = level biasa satu ruangan.")]
        public List<HiddenObjectRoom> rooms = new List<HiddenObjectRoom>();
        [Tooltip("Kalau > 0, daftar nama hanya menampilkan sebanyak ini dulu (mis. 10); kelompok berikutnya muncul setelah semuanya ditemukan. 0 = semua sekaligus.")]
        public int listBatchSize = 0;

        /// <summary>Sprite latar (setelah ApplyBackgroundFromDatabase). roomIndex diabaikan kalau level satu ruangan.</summary>
        public Sprite GetBackgroundSprite(int roomIndex)
        {
            if (rooms != null && rooms.Count > 0)
            {
                int i = Mathf.Clamp(roomIndex, 0, rooms.Count - 1);
                return rooms[i].backgroundImage != null ? rooms[i].backgroundImage.sprite : null;
            }
            return backgroundImage != null ? backgroundImage.sprite : null;
        }

        public Color GetBackgroundColor(int roomIndex)
        {
            if (rooms != null && rooms.Count > 0)
            {
                int i = Mathf.Clamp(roomIndex, 0, rooms.Count - 1);
                return rooms[i].backgroundImage != null ? rooms[i].backgroundImage.color : Color.gray;
            }
            return backgroundImage != null ? backgroundImage.color : Color.gray;
        }

        public void ApplyBackgroundFromDatabase()
        {
            ApplyTo(backgroundName, backgroundImage, backgroundLabel);
            if (rooms == null) return;
            for (int i = 0; i < rooms.Count; i++)
                ApplyTo(rooms[i].backgroundName, rooms[i].backgroundImage, rooms[i].backgroundLabel);
        }

        static void ApplyTo(string bgName, Image image, Text label)
        {
            if (string.IsNullOrEmpty(bgName) || image == null) return;
            BackgroundEntry e = GameDatabase.Instance.FindBackground(bgName);
            if (e == null || e.sprite == null) return;
            image.sprite = e.sprite;
            image.color = Color.white;
            if (label != null) label.gameObject.SetActive(false);
        }
    }
}
