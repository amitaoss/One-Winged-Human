using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Puzzle Torn-Pieces: geser (drag) potongan foto ke posisi yang benar. Potongan menempel kalau dilepas dekat posisinya
    /// dan terkunci; puzzle selesai kalau semua potongan sudah menempel.
    /// </summary>
    public class PuzzleGame : MonoBehaviour
    {
        public GameObject panel;
        public RectTransform levelContainer;
        public Text hintText;
        public Button pauseButton;
        [Tooltip("Tombol 'Lanjut' yang muncul setelah foto utuh. Kosong = langsung lanjut otomatis.")]
        public Button continueButton;

        [Header("Suara & animasi")]
        public string snapSfx = "sfx_puzzle_snap";
        public string completeSfx = "sfx_complete";
        public float snapSeconds = 0.2f;

        public bool IsRunning { get; private set; }
        public bool CanDrag { get { return IsRunning && !completing; } }

        GameObject levelInstance;
        PuzzleLevel level;
        readonly List<PuzzlePiece> pieces = new List<PuzzlePiece>();
        readonly Dictionary<string, RectTransform> slots = new Dictionary<string, RectTransform>(StringComparer.OrdinalIgnoreCase);
        int remaining;
        bool completing;
        bool continuePressed;
        Action onFinished;

        void Awake()
        {
            if (continueButton != null)
            {
                continueButton.onClick.AddListener(OnContinuePressed);
                continueButton.gameObject.SetActive(false);
            }
            panel.SetActive(false);
        }

        void OnContinuePressed()
        {
            continuePressed = true;
        }

        public void Begin(string levelName, Action onComplete)
        {
            onFinished = onComplete;
            GameObject prefab = Resources.Load<GameObject>("PuzzleLevels/" + levelName);
            if (prefab == null)
            {
                Debug.LogError("[Puzzle] Prefab level tidak ditemukan: Assets/Resources/PuzzleLevels/" + levelName + ".prefab");
                if (onFinished != null) onFinished();
                return;
            }

            panel.SetActive(true);
            completing = false;
            continuePressed = false;
            if (continueButton != null) continueButton.gameObject.SetActive(false);

            levelInstance = Instantiate(prefab, levelContainer, false);
            RectTransform rt = levelInstance.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            level = levelInstance.GetComponent<PuzzleLevel>();
            if (level == null)
            {
                Debug.LogError("[Puzzle] Prefab '" + levelName + "' tidak punya komponen PuzzleLevel di akarnya.");
                Finish();
                return;
            }
            level.ApplyBackgroundFromDatabase();
            hintText.text = level.hint;

            pieces.Clear();
            slots.Clear();
            PuzzlePiece[] found = levelInstance.GetComponentsInChildren<PuzzlePiece>(true);
            for (int i = 0; i < found.Length; i++)
            {
                found[i].Setup(this);
                pieces.Add(found[i]);
            }

            RectTransform[] rects = levelInstance.GetComponentsInChildren<RectTransform>(true);
            for (int i = 0; i < rects.Length; i++)
            {
                if (!rects[i].name.StartsWith("Slot_")) continue;
                slots[rects[i].name.Substring("Slot_".Length)] = rects[i];
                Graphic[] gs = rects[i].GetComponentsInChildren<Graphic>(true);
                for (int g = 0; g < gs.Length; g++) gs[g].enabled = false;   // penanda tidak terlihat saat main
            }

            remaining = pieces.Count;
            IsRunning = true;
            if (remaining == 0)
            {
                Debug.LogWarning("[Puzzle] Level tidak punya potongan (PuzzlePiece).");
                StartCoroutine(Complete());
            }
        }

        public void OnPieceReleased(PuzzlePiece piece)
        {
            if (!IsRunning || piece.Locked) return;

            RectTransform slot;
            if (!slots.TryGetValue(piece.pieceName, out slot)) return;

            RectTransform rt = (RectTransform)piece.transform;
            Vector3 pieceCenter = rt.TransformPoint(rt.rect.center);
            Vector3 slotCenter = slot.TransformPoint(slot.rect.center);
            float threshold = level.snapDistance * levelContainer.rect.width * levelContainer.lossyScale.x;

            if (Vector3.Distance(pieceCenter, slotCenter) <= threshold)
                StartCoroutine(Snap(piece, rt.position + (slotCenter - pieceCenter)));
        }

        IEnumerator Snap(PuzzlePiece piece, Vector3 targetPos)
        {
            piece.Lock();
            AudioManager.Instance.PlaySfx(snapSfx);
            yield return StartCoroutine(piece.MoveRoutine(targetPos, snapSeconds));
            remaining--;
            if (remaining <= 0 && !completing) StartCoroutine(Complete());
        }

        IEnumerator Complete()
        {
            completing = true;
            AudioManager.Instance.PlaySfx(completeSfx);
            if (level != null && !string.IsNullOrEmpty(level.completeHint)) hintText.text = level.completeHint;

            if (continueButton != null)
            {
                // Pemain bebas memandangi foto yang sudah utuh; lanjut hanya setelah menekan tombol.
                yield return new WaitForSeconds(0.6f);
                continuePressed = false;
                continueButton.gameObject.SetActive(true);
                while (!continuePressed) yield return null;
                continueButton.gameObject.SetActive(false);
            }
            else
            {
                yield return new WaitForSeconds(level != null ? level.finishDelay : 1f);
            }
            Finish();
        }

        void Finish()
        {
            IsRunning = false;
            panel.SetActive(false);
            if (levelInstance != null) Destroy(levelInstance);
            Action cb = onFinished;
            onFinished = null;
            if (cb != null) cb();
        }
    }
}
