#if UNITY_EDITOR
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman.EditorTools
{
    /// <summary>
    /// Menu: One Winged Human > Bangun Level Point&Click Food Stall (Chapter 1).
    /// Membuat ulang prefab Resources/PointClickLevels/Chapter1_FoodStall.prefab dengan background PASAR_BUAH dan aset MAKANAN yang baru.
    /// Prefab lama otomatis dicadangkan di Assets/PointClickBackup. Setelah dibangun, semua tetap bisa diedit di Inspector prefab.
    /// </summary>
    public static class FoodStallLevelBuilder
    {
        const float W = 1920f;
        const float H = 1080f;

        class ItemDef
        {
            public string name, file;
            public float x0, y0, x1, y1;
            public bool plain;   // true = hanya gambar (bukan objek yang bisa di-tap)
            public ItemDef(string name, string file, float x0, float y0, float x1, float y1, bool plain)
            {
                this.name = name; this.file = file; this.x0 = x0; this.y0 = y0; this.x1 = x1; this.y1 = y1; this.plain = plain;
            }
        }

        // Urutan = lapisan dari belakang ke depan. Koordinat piksel gambar 1920x1080 (sumbu Y ke bawah).
        static readonly ItemDef[] Items =
        {
            new ItemDef("Tray Bertumpuk", "FS_TrayBertumpuk", 24.0f, 759.0f, 466.0f, 932.0f, true),
            new ItemDef("Tray 1", "FS_Tray1", 19.0f, 721.0f, 471.0f, 874.0f, false),
            new ItemDef("Apel", "FS_Apel", 570.0f, 412.0f, 717.0f, 494.0f, false),
            new ItemDef("Blueberry", "FS_Blueberry", 1292.0f, 419.0f, 1424.0f, 518.0f, false),
            new ItemDef("Roti", "FS_Roti", 494.0f, 611.0f, 800.0f, 779.0f, false),
            new ItemDef("Roti Pilin", "FS_RotiPilin", 916.0f, 609.0f, 1041.0f, 774.0f, false),
            new ItemDef("Sayuran", "FS_Sayuran", 833.0f, 378.0f, 1174.0f, 527.0f, false),
            new ItemDef("Puding", "FS_Puding", 1288.0f, 670.0f, 1471.0f, 782.0f, false),
        };

        // Penanda tujuan: (nama, pusat X, pusat Y, lebar, tinggi). Makanan mendarat di atas Tray 1 yang sudah pindah.
        static readonly object[][] Markers =
        {
            new object[] { "Target_Tray",  236f, 879.5f, 80f, 50f },   // posisi akhir Tray 1 (sesuai aset: di depan tumpukan)
            new object[] { "Target_Apel",  105f, 868f,   60f, 40f },
            new object[] { "Target_Roti",  215f, 862f,   60f, 40f },
            new object[] { "Target_Sayur", 325f, 874f,   60f, 40f },
            new object[] { "Target_Snack", 395f, 874f,   60f, 40f },
        };

        [MenuItem("One Winged Human/Bangun Level Point&Click Food Stall (Chapter 1)")]
        public static void Build()
        {
            string[] bgGuids = AssetDatabase.FindAssets("FS_BG t:Texture2D");
            if (bgGuids.Length == 0)
            {
                EditorUtility.DisplayDialog("Food Stall",
                    "Folder PointClickFoodStall belum ada di Assets.\nSalin folder PointClickFoodStall dari zip ke dalam Assets, tunggu Unity selesai mengimpor, lalu jalankan menu ini lagi.", "OK");
                return;
            }
            string folder = Path.GetDirectoryName(AssetDatabase.GUIDToAssetPath(bgGuids[0])).Replace('\\', '/');
            string[] all = AssetDatabase.FindAssets("FS_ t:Texture2D", new[] { folder });
            for (int i = 0; i < all.Length; i++) EnsureSprite(AssetDatabase.GUIDToAssetPath(all[i]));

            Sprite bgSprite = LoadSprite(folder, "FS_BG");
            if (bgSprite == null)
            {
                EditorUtility.DisplayDialog("Food Stall", "FS_BG.png gagal dibaca sebagai Sprite.", "OK");
                return;
            }

            string path = "Assets/Resources/PointClickLevels/Chapter1_FoodStall.prefab";
            string[] found = AssetDatabase.FindAssets("Chapter1_FoodStall t:Prefab");
            for (int i = 0; i < found.Length; i++)
            {
                string p = AssetDatabase.GUIDToAssetPath(found[i]);
                if (p.EndsWith("/Chapter1_FoodStall.prefab") && p.Contains("/Resources/PointClickLevels/")) path = p;
            }
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder("Assets/Resources/PointClickLevels")) AssetDatabase.CreateFolder("Assets/Resources", "PointClickLevels");

            if (File.Exists(path))
            {
                if (!AssetDatabase.IsValidFolder("Assets/PointClickBackup")) AssetDatabase.CreateFolder("Assets", "PointClickBackup");
                string backup = "Assets/PointClickBackup/Chapter1_FoodStall_OLD.prefab";
                if (!File.Exists(backup)) AssetDatabase.CopyAsset(path, backup);
            }

            GameObject root = new GameObject("Chapter1_FoodStall", typeof(RectTransform));
            Stretch((RectTransform)root.transform);
            PointClickLevel level = root.AddComponent<PointClickLevel>();
            level.locationName = "Food Stall";
            level.backgroundName = "";   // kosong: pakai gambar background di prefab ini, bukan dari GameDatabase
            level.finishDelay = 0.8f;

            GameObject bg = Child(root, "Background");
            Stretch((RectTransform)bg.transform);
            Image bgImg = bg.AddComponent<Image>();
            bgImg.sprite = bgSprite;
            bgImg.color = Color.white;
            bgImg.raycastTarget = false;
            level.backgroundImage = bgImg;

            GameObject objects = Child(root, "Objects");
            Stretch((RectTransform)objects.transform);

            for (int i = 0; i < Items.Length; i++)
            {
                ItemDef d = Items[i];
                GameObject go = Child(objects, d.name);
                SetRectFromPixels((RectTransform)go.transform, d.x0, d.y0, d.x1, d.y1);
                Image img = go.AddComponent<Image>();
                img.sprite = LoadSprite(folder, d.file);
                img.color = Color.white;
                img.preserveAspect = false;
                if (d.plain)
                {
                    img.raycastTarget = false;
                }
                else
                {
                    PointClickItem item = go.AddComponent<PointClickItem>();
                    item.objectName = d.name;
                }
            }

            for (int i = 0; i < Markers.Length; i++)
            {
                object[] m = Markers[i];
                float cx = (float)m[1], cy = (float)m[2], w = (float)m[3], h = (float)m[4];
                GameObject go = Child(objects, (string)m[0]);
                SetRectFromPixels((RectTransform)go.transform, cx - w / 2f, cy - h / 2f, cx + w / 2f, cy + h / 2f);
                Image dbg = go.AddComponent<Image>();   // penanda di editor saja; disembunyikan saat game berjalan
                dbg.color = new Color(1f, 0f, 1f, 0.35f);
                dbg.raycastTarget = false;
            }

            // ---- Urutan langkah ----
            // Makanan yang tidak pernah diambil (Blueberry, Roti Pilin) selalu SALAH kalau di-tap. Makanan yang belum waktunya juga SALAH.
            string[] semua = { "Apel", "Blueberry", "Roti", "Roti Pilin", "Sayuran", "Puding" };
            level.steps = new List<PointClickStep>();

            level.steps.Add(Step("LILI: Butuh tray untuk menaruh belanjaan sebelum dibayar.",
                "Tray 1", semua, "Target_Tray", 1f, 0.7f));
            level.steps.Add(Step("VIONA: Udara makin dingin. Bukankah sudah waktunya kita membeli buah untuk dibawa pulang? Yang merah dan matang itu kelihatannya segar!",
                "Apel", Without(semua, "Apel"), "Target_Apel", 0.85f, 0.6f));
            level.steps.Add(Step("LILI: Tentunya perlu ada asupan karbohidrat.",
                "Roti", new[] { "Blueberry", "Roti Pilin", "Sayuran", "Puding" }, "Target_Roti", 0.5f, 0.6f));
            level.steps.Add(Step("VIONA: Nanti akan sulit memanen sayuran begitu salju turun, sedangkan itu dibutuhkan untuk membuat sesuatu yang hangat!",
                "Sayuran", new[] { "Blueberry", "Roti Pilin", "Puding" }, "Target_Sayur", 0.42f, 0.6f));

            PointClickStep ket1 = new PointClickStep();
            ket1.hint = "LILI: Untuk Will\u2026sesuatu yang dia suka.";
            ket1.kind = StepKind.TapAnywhere;
            level.steps.Add(ket1);

            PointClickStep ket2 = new PointClickStep();
            ket2.hint = "VIONA: Oh? Manis sekali kamu mengingatnya. Cie..kakak yang baik nih!";
            ket2.kind = StepKind.TapAnywhere;
            level.steps.Add(ket2);

            level.steps.Add(Step("LILI: \u2026.No komen.",
                "Puding", new[] { "Blueberry", "Roti Pilin" }, "Target_Snack", 0.55f, 0.6f));

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Object prefab = AssetDatabase.LoadAssetAtPath<Object>(path);
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            EditorUtility.DisplayDialog("Food Stall",
                "Level Food Stall berhasil dibangun:\n" + path + "\n\nPrefab lama dicadangkan di Assets/PointClickBackup.\nKlik dua kali prefab untuk melihat/mengedit tata letaknya.", "OK");
        }

        static string[] Without(string[] src, string name)
        {
            List<string> l = new List<string>();
            for (int i = 0; i < src.Length; i++) if (src[i] != name) l.Add(src[i]);
            return l.ToArray();
        }

        static PointClickStep Step(string hint, string target, string[] wrong, string moveTarget, float arriveScale, float seconds)
        {
            PointClickStep s = new PointClickStep();
            s.hint = hint;
            s.kind = StepKind.TapObject;
            s.targetObject = target;
            s.wrongObjects = wrong ?? new string[0];
            s.action = StepAction.MoveTo;
            s.moveTarget = moveTarget;
            s.arriveScale = arriveScale;
            s.moveSeconds = seconds;
            s.sfx = "";
            s.sfxAfter = "";
            s.showObjects = new string[0];
            s.hideObjects = new string[0];
            return s;
        }

        static GameObject Child(GameObject parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }

        // Rect berdasarkan pecahan layar (seperti prefab lama), supaya ikut menyesuaikan ukuran container.
        static void SetRectFromPixels(RectTransform r, float x0, float y0, float x1, float y1)
        {
            r.anchorMin = new Vector2(x0 / W, 1f - y1 / H);
            r.anchorMax = new Vector2(x1 / W, 1f - y0 / H);
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            r.pivot = new Vector2(0.5f, 0.5f);
        }

        static Sprite LoadSprite(string folder, string file)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(folder + "/" + file + ".png");
        }

        static void EnsureSprite(string assetPath)
        {
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;
            bool changed = false;
            if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; changed = true; }
            if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; changed = true; }
            if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; changed = true; }
            if (ti.mipmapEnabled) { ti.mipmapEnabled = false; changed = true; }
            if (ti.maxTextureSize < 2048) { ti.maxTextureSize = 2048; changed = true; }
            if (changed) ti.SaveAndReimport();
        }
    }
}
#endif
