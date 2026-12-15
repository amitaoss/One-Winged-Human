using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Minigame Hidden-Object.
    ///  - Level berisi banyak objek (disarankan >= 30). Tiap permainan, sejumlah 'Target Count' objek dipilih acak sebagai yang dicari
    ///    (objek 'Always Target' selalu ikut). Objek lain jadi pengecoh.
    ///  - Daftar nama target di bawah layar; nama hilang saat objek ditemukan. (Opsional: daftar per kelompok, mis. 10-10.)
    ///  - Tombol Hint (kanan bawah): menunjuk 1 target acak, cooldown 30 detik.
    ///  - 20 detik tanpa menemukan objek: 1 target acak diberi efek glossy.
    ///  - Mode room-shifting (opsional): beberapa ruangan, pindah dengan tombol panah kiri/kanan.
    ///  - Objek rahasia (Is Secret): bisa di-tap tanpa masuk daftar, masuk ke kotak "?" di inventory.
    /// Semua angka bisa diubah di Inspector.
    /// </summary>
    public class HiddenObjectGame : MonoBehaviour
    {
        public GameObject panel;
        public RectTransform levelContainer;
        public Text locationText;
        public Transform listContainer;
        public GameObject listEntryTemplate;     // objek nonaktif; dikloning untuk tiap nama target
        public Button hintButton;
        public Text hintLabel;
        public Button pauseButton;
        public GameObject completeBanner;

        [Header("Mode room-shifting (diisi oleh menu 'Pasang Chapter 4')")]
        public Button prevRoomButton;
        public Button nextRoomButton;

        [Header("Aturan")]
        public float hintCooldownSeconds = 30f;
        public float idleGlossSeconds = 20f;
        public float hintShowSeconds = 3f;
        public float completeDelaySeconds = 1.3f;

        [Header("Daftar nama di bawah layar")]
        [Tooltip("Kalau objek yang tampil di daftar lebih dari 6, daftar otomatis disusun 2 baris dengan ukuran kotak menyesuaikan bar.")]
        public bool autoFitList = true;
        public int listRows = 2;

        [Header("Opsional: sprite efek (kosong = kotak berwarna)")]
        public Sprite hintRingSprite;
        public Sprite glossySprite;

        public bool IsRunning { get; private set; }

        GameObject levelInstance;
        HiddenObjectLevel level;
        Image backdrop;
        RectTransform levelRect;
        readonly List<HiddenObjectItem> targets = new List<HiddenObjectItem>();      // target yang sedang tampil di daftar
        readonly List<HiddenObjectItem> pending = new List<HiddenObjectItem>();      // target yang menunggu kelompok berikutnya
        readonly Dictionary<HiddenObjectItem, GameObject> listEntries = new Dictionary<HiddenObjectItem, GameObject>();
        readonly Dictionary<HiddenObjectItem, int> itemRoom = new Dictionary<HiddenObjectItem, int>();
        int remaining;
        int batchSize;
        int roomIndex;
        bool multiRoom;
        float hintCooldown;
        float idleTimer;
        Action onFinished;

        void Awake()
        {
            hintButton.onClick.AddListener(OnHintPressed);
            if (prevRoomButton != null) prevRoomButton.onClick.AddListener(PrevRoom);
            if (nextRoomButton != null) nextRoomButton.onClick.AddListener(NextRoom);
            panel.SetActive(false);
        }

        public void Begin(string levelName, Action onComplete)
        {
            onFinished = onComplete;
            GameObject prefab = Resources.Load<GameObject>("HiddenObjectLevels/" + levelName);
            if (prefab == null)
            {
                Debug.LogError("[HiddenObject] Prefab level tidak ditemukan: Assets/Resources/HiddenObjectLevels/" + levelName + ".prefab");
                if (onFinished != null) onFinished();
                return;
            }

            panel.SetActive(true);
            completeBanner.SetActive(false);

            levelInstance = Instantiate(prefab, levelContainer, false);
            RectTransform rt = levelInstance.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            level = levelInstance.GetComponent<HiddenObjectLevel>();
            if (level != null) level.ApplyBackgroundFromDatabase();
            locationText.text = level != null ? level.locationName : levelName;

            // Level dipertahankan pada rasio gambar latar & di tengah layar; sisa layar diisi salinan latar (tanpa kotak kosong)
            levelRect = rt;
            Sprite bgSprite = level != null ? level.GetBackgroundSprite(0) : null;
            float aspect = (level != null && level.designAspect > 0.1f) ? level.designAspect : LevelFitter.AspectOf(bgSprite);
            backdrop = LevelFitter.CreateBackdrop(levelContainer);
            LevelFitter.SetBackdrop(backdrop, bgSprite, level != null ? level.GetBackgroundColor(0) : Color.gray);
            if (level != null && level.designAspect > 0.1f) backdrop.GetComponent<AspectRatioFitter>().aspectRatio = aspect;
            if (rt != null) LevelFitter.FitInParent(rt, aspect);

            targets.Clear();
            pending.Clear();
            listEntries.Clear();
            itemRoom.Clear();
            HiddenObjectItem[] items = levelInstance.GetComponentsInChildren<HiddenObjectItem>(true);

            // ---- Ruangan (mode room-shifting)
            multiRoom = level != null && level.rooms != null && level.rooms.Count > 0;
            if (multiRoom)
            {
                for (int i = 0; i < items.Length; i++)
                {
                    for (int r = 0; r < level.rooms.Count; r++)
                    {
                        GameObject rr = level.rooms[r].root;
                        if (rr != null && items[i].transform.IsChildOf(rr.transform)) { itemRoom[items[i]] = r; break; }
                    }
                }
                ShowRoom(0);
            }
            bool showArrows = multiRoom && level.rooms.Count > 1;
            if (prevRoomButton != null) prevRoomButton.gameObject.SetActive(showArrows);
            if (nextRoomButton != null) nextRoomButton.gameObject.SetActive(showArrows);

            // ---- Pengacakan objek yang dicari (tiap permainan berbeda)
            int want = level != null ? level.targetCount : 10;
            int minObjects = level != null ? level.minObjectCount : 30;
            batchSize = level != null ? level.listBatchSize : 0;
            if (items.Length < minObjects)
                Debug.LogWarning("[HiddenObject] Level '" + levelName + "' hanya punya " + items.Length + " objek (minimal disarankan " + minObjects + ").");

            List<HiddenObjectItem> chosen = new List<HiddenObjectItem>();
            List<HiddenObjectItem> pool = new List<HiddenObjectItem>();
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].isSecret) continue;                       // objek rahasia tidak pernah masuk daftar
                if (items[i].alwaysTarget) chosen.Add(items[i]);       // wajib selalu ikut
                else if (items[i].isTarget) pool.Add(items[i]);        // boleh diacak
            }
            Shuffle(pool);
            for (int i = 0; i < pool.Count && chosen.Count < want; i++) chosen.Add(pool[i]);
            if (chosen.Count < want)
                Debug.LogWarning("[HiddenObject] Level '" + levelName + "' hanya punya " + chosen.Count + " objek yang boleh dicari (diminta " + want + "). Centang Is Target di lebih banyak objek.");

            // Mode kelompok: urutan target diacak, lalu hanya kelompok pertama yang tampil
            if (batchSize > 0) Shuffle(chosen);
            int firstCount = batchSize > 0 ? Mathf.Min(batchSize, chosen.Count) : chosen.Count;
            HashSet<HiddenObjectItem> listedSet = new HashSet<HiddenObjectItem>();
            for (int i = 0; i < chosen.Count; i++)
            {
                if (i < firstCount) listedSet.Add(chosen[i]);
                else pending.Add(chosen[i]);
            }

            for (int i = 0; i < items.Length; i++)
            {
                HiddenObjectItem item = items[i];
                bool active = listedSet.Contains(item);
                item.Setup(this, hintRingSprite, glossySprite, active);
                if (active) targets.Add(item);
            }

            FitList(firstCount);
            for (int i = 0; i < targets.Count; i++) AddEntry(targets[i]);

            remaining = chosen.Count;
            hintCooldown = 0f;
            idleTimer = 0f;
            IsRunning = true;

            if (remaining == 0)
            {
                Debug.LogWarning("[HiddenObject] Level tidak punya objek target (isTarget).");
                StartCoroutine(CompleteRoutine());
            }
        }

        static void Shuffle(List<HiddenObjectItem> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                HiddenObjectItem tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        void AddEntry(HiddenObjectItem item)
        {
            GameObject entry = Instantiate(listEntryTemplate, listContainer, false);
            entry.SetActive(true);
            Text t = entry.GetComponentInChildren<Text>();
            if (t != null)
            {
                t.text = item.objectName;
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = 14;
                t.resizeTextMaxSize = Mathf.Max(14, t.fontSize);
            }
            listEntries[item] = entry;
        }

        // ---------------------------------------------------------------- ruangan
        void ShowRoom(int index)
        {
            int n = level.rooms.Count;
            roomIndex = ((index % n) + n) % n;
            for (int i = 0; i < n; i++)
                if (level.rooms[i].root != null) level.rooms[i].root.SetActive(i == roomIndex);
            locationText.text = level.rooms[roomIndex].roomName;
            if (backdrop != null) LevelFitter.SetBackdrop(backdrop, level.GetBackgroundSprite(roomIndex), level.GetBackgroundColor(roomIndex));
        }

        public void NextRoom()
        {
            if (IsRunning && multiRoom) ShowRoom(roomIndex + 1);
        }

        public void PrevRoom()
        {
            if (IsRunning && multiRoom) ShowRoom(roomIndex - 1);
        }

        // ---------------------------------------------------------------- loop
        void Update()
        {
            if (!IsRunning) return;

            if (hintCooldown > 0f)
            {
                hintCooldown -= Time.deltaTime;
                if (hintCooldown < 0f) hintCooldown = 0f;
            }
            if (hintCooldown > 0f)
            {
                hintButton.interactable = false;
                hintLabel.text = "Hint\n" + Mathf.CeilToInt(hintCooldown) + " dtk";
            }
            else
            {
                hintButton.interactable = true;
                hintLabel.text = "Hint";
            }

            idleTimer += Time.deltaTime;
            if (idleTimer >= idleGlossSeconds)
            {
                idleTimer = 0f;
                GlossRandomTarget();
            }
        }

        // Menyusun daftar nama jadi beberapa baris kalau objek yang tampil banyak (> 6)
        void FitList(int count)
        {
            if (!autoFitList || count <= 6) return;
            GridLayoutGroup grid = listContainer.GetComponent<GridLayoutGroup>();
            RectTransform lr = listContainer as RectTransform;
            if (grid == null || lr == null) return;

            int rows = Mathf.Max(1, listRows);
            int cols = Mathf.CeilToInt(count / (float)rows);
            float w = lr.rect.width - grid.padding.left - grid.padding.right;
            float h = lr.rect.height - grid.padding.top - grid.padding.bottom;
            if (w < 10f || h < 10f) return;

            float cw = (w - grid.spacing.x * (cols - 1)) / cols;
            float ch = (h - grid.spacing.y * (rows - 1)) / rows;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = cols;
            grid.cellSize = new Vector2(Mathf.Max(40f, cw), Mathf.Max(24f, Mathf.Min(ch, grid.cellSize.y)));
        }

        List<HiddenObjectItem> Unfound(bool onlyNotGlossy)
        {
            List<HiddenObjectItem> list = new List<HiddenObjectItem>();
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i].Found) continue;
                if (onlyNotGlossy && targets[i].Glossy) continue;
                list.Add(targets[i]);
            }
            return list;
        }

        void GlossRandomTarget()
        {
            List<HiddenObjectItem> pool = Unfound(true);
            if (pool.Count == 0) return;
            pool[UnityEngine.Random.Range(0, pool.Count)].SetGlossy(true);
        }

        void OnHintPressed()
        {
            if (!IsRunning || hintCooldown > 0f) return;
            List<HiddenObjectItem> pool = Unfound(false);
            if (pool.Count == 0) return;

            HiddenObjectItem pick;
            if (multiRoom)
            {
                // Utamakan target di ruangan yang sedang dilihat; kalau tidak ada, pindah ke ruangan target.
                List<HiddenObjectItem> here = new List<HiddenObjectItem>();
                for (int i = 0; i < pool.Count; i++)
                {
                    int r;
                    if (itemRoom.TryGetValue(pool[i], out r) && r == roomIndex) here.Add(pool[i]);
                }
                if (here.Count > 0) pick = here[UnityEngine.Random.Range(0, here.Count)];
                else
                {
                    pick = pool[UnityEngine.Random.Range(0, pool.Count)];
                    int target;
                    if (itemRoom.TryGetValue(pick, out target)) ShowRoom(target);
                }
            }
            else
            {
                pick = pool[UnityEngine.Random.Range(0, pool.Count)];
            }

            pick.ShowHint(hintShowSeconds);
            hintCooldown = hintCooldownSeconds;
            AudioManager.Instance.PlaySfx("sfx_hint");
        }

        public void OnItemTapped(HiddenObjectItem item)
        {
            if (!IsRunning || item.Found) return;
            item.MarkFound();
            AudioManager.Instance.PlaySfx("sfx_found");

            GameObject entry;
            if (listEntries.TryGetValue(item, out entry) && entry != null) Destroy(entry);

            remaining--;
            idleTimer = 0f;

            // Semua nama di daftar sudah ditemukan -> munculkan kelompok berikutnya
            if (pending.Count > 0 && AllListedFound()) ReleaseNextBatch();

            if (remaining <= 0) StartCoroutine(CompleteRoutine());
        }

        /// <summary>Objek rahasia di-tap: masuk ke kotak "?" di inventory. Tidak mempengaruhi daftar maupun penyelesaian level.</summary>
        public void OnSecretTapped(HiddenObjectItem item)
        {
            if (!IsRunning || item.Found) return;
            item.MarkFound();
            InventoryManager.Add(item.InventoryName, true);
            AudioManager.Instance.PlaySfx("sfx_secret");
        }

        bool AllListedFound()
        {
            for (int i = 0; i < targets.Count; i++)
                if (!targets[i].Found) return false;
            return true;
        }

        void ReleaseNextBatch()
        {
            int n = batchSize > 0 ? Mathf.Min(batchSize, pending.Count) : pending.Count;
            for (int i = 0; i < n; i++)
            {
                HiddenObjectItem item = pending[0];
                pending.RemoveAt(0);
                item.ActivateAsTarget();
                targets.Add(item);
                AddEntry(item);
            }
        }

        IEnumerator CompleteRoutine()
        {
            IsRunning = false;
            hintButton.interactable = false;
            completeBanner.SetActive(true);
            AudioManager.Instance.PlaySfx("sfx_complete");
            yield return new WaitForSeconds(completeDelaySeconds);
            completeBanner.SetActive(false);
            panel.SetActive(false);
            if (levelInstance != null) Destroy(levelInstance);
            if (backdrop != null) Destroy(backdrop.gameObject);
            Action cb = onFinished;
            onFinished = null;
            if (cb != null) cb();
        }
    }
}
