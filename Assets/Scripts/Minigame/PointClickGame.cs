using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Minigame Point-and-Click. Urutan langkah dibaca dari PointClickLevel.steps pada prefab level.
    /// Teks petunjuk (LILI/VIONA) tampil di kiri atas dan berganti setiap langkah benar.
    /// </summary>
    public class PointClickGame : MonoBehaviour
    {
        public GameObject panel;
        public RectTransform levelContainer;
        public Text hintText;
        public Button tapAnywhereButton;     // lapisan tap-di-mana-saja (aktif hanya pada langkah TapAnywhere)
        public Button pauseButton;

        [Header("Aturan")]
        public string wrongSfx = "sfx_wrong";
        [Tooltip("SFX saat tap objek yang benar (beda dengan SFX hidden-object). Nama harus ada di GameDatabase > Audio.")]
        public string tapSfx = "sfx_pc_tap";
        public float shakeSeconds = 0.35f;
        public float shakeStrength = 14f;

        public bool IsRunning { get; private set; }

        GameObject levelInstance;
        PointClickLevel level;
        readonly Dictionary<string, PointClickItem> items = new Dictionary<string, PointClickItem>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, RectTransform> markers = new Dictionary<string, RectTransform>(StringComparer.OrdinalIgnoreCase);
        PointClickItem tapped;
        PointClickStep activeStep;
        PointClickItem activeTarget;
        bool acceptTaps;
        bool anywhereTapped;
        Action onFinished;

        void Awake()
        {
            tapAnywhereButton.onClick.AddListener(OnAnywhere);
            panel.SetActive(false);
        }

        void OnAnywhere()
        {
            anywhereTapped = true;
        }

        public void OnItemTapped(PointClickItem item)
        {
            if (!IsRunning) return;

            // Objek pengecoh: bisa di-tap kapan saja, bertukar tempat dengan pengecoh lain (tidak memengaruhi urutan langkah)
            if (item.isDecoy)
            {
                if (!item.IsBusy) StartCoroutine(DecoyRoutine(item));
                return;
            }

            if (!acceptTaps) return;
            tapped = item;
        }

        public void Begin(string levelName, Action onComplete)
        {
            onFinished = onComplete;
            GameObject prefab = Resources.Load<GameObject>("PointClickLevels/" + levelName);
            if (prefab == null)
            {
                Debug.LogError("[PointClick] Prefab level tidak ditemukan: Assets/Resources/PointClickLevels/" + levelName + ".prefab");
                if (onFinished != null) onFinished();
                return;
            }

            panel.SetActive(true);
            tapAnywhereButton.gameObject.SetActive(false);

            levelInstance = Instantiate(prefab, levelContainer, false);
            RectTransform rt = levelInstance.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            level = levelInstance.GetComponent<PointClickLevel>();
            if (level == null)
            {
                Debug.LogError("[PointClick] Prefab '" + levelName + "' tidak punya komponen PointClickLevel di akarnya.");
                Finish();
                return;
            }
            level.ApplyBackgroundFromDatabase();

            // Objek yang dipakai di langkah = bisa di-tap. Lainnya cuma hiasan.
            HashSet<string> used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < level.steps.Count; i++)
            {
                PointClickStep s = level.steps[i];
                if (s.kind != StepKind.TapObject) continue;
                if (!string.IsNullOrEmpty(s.targetObject)) used.Add(s.targetObject);
                if (s.wrongObjects != null)
                    for (int w = 0; w < s.wrongObjects.Length; w++) used.Add(s.wrongObjects[w]);
            }

            items.Clear();
            markers.Clear();
            PointClickItem[] found = levelInstance.GetComponentsInChildren<PointClickItem>(true);
            for (int i = 0; i < found.Length; i++)
            {
                items[found[i].objectName] = found[i];
                found[i].Setup(this, used.Contains(found[i].objectName) || found[i].isDecoy);
            }

            RectTransform[] rects = levelInstance.GetComponentsInChildren<RectTransform>(true);
            for (int i = 0; i < rects.Length; i++)
            {
                if (!rects[i].name.StartsWith("Target_")) continue;
                markers[rects[i].name] = rects[i];
                Graphic[] gs = rects[i].GetComponentsInChildren<Graphic>(true);
                for (int g = 0; g < gs.Length; g++) gs[g].enabled = false;   // penanda tidak terlihat saat main
            }

            IsRunning = true;
            tapped = null;
            StartCoroutine(Play());
        }

        bool IsWrong(PointClickStep step, PointClickItem item)
        {
            if (step.wrongObjects == null) return false;
            for (int i = 0; i < step.wrongObjects.Length; i++)
                if (UIHelpers.SameName(step.wrongObjects[i], item.objectName)) return true;
            return false;
        }

        IEnumerator Play()
        {
            for (int i = 0; i < level.steps.Count; i++)
            {
                PointClickStep step = level.steps[i];
                hintText.text = step.hint;

                if (step.kind == StepKind.TapAnywhere)
                {
                    anywhereTapped = false;
                    tapAnywhereButton.gameObject.SetActive(true);
                    while (!anywhereTapped) yield return null;
                    tapAnywhereButton.gameObject.SetActive(false);
                    continue;
                }

                PointClickItem target;
                if (!items.TryGetValue(step.targetObject ?? "", out target))
                {
                    Debug.LogError("[PointClick] Langkah " + (i + 1) + ": objek '" + step.targetObject + "' tidak ada di prefab. Dilewati.");
                    continue;
                }

                target.SetInteractive(true);   // objek yang sama boleh jadi target lagi di langkah berikutnya
                activeStep = step;
                activeTarget = target;
                if (step.bringTargetToFront) target.transform.SetAsLastSibling();
                tapped = null;
                acceptTaps = true;
                while (true)
                {
                    while (tapped == null) yield return null;
                    PointClickItem t = tapped;
                    tapped = null;
                    if (t == target) break;
                    if (IsWrong(step, t))
                    {
                        acceptTaps = false;
                        AudioManager.Instance.PlaySfx(wrongSfx);
                        yield return StartCoroutine(t.ShakeRoutine(shakeSeconds, shakeStrength));
                        tapped = null;
                        acceptTaps = true;
                    }
                }
                acceptTaps = false;
                target.SetInteractive(false);

                if (!string.IsNullOrEmpty(tapSfx)) AudioManager.Instance.PlaySfx(tapSfx);
                if (!string.IsNullOrEmpty(step.sfx)) AudioManager.Instance.PlaySfx(step.sfx);
                activeTarget = null;
                if (step.showHideFirst) StartCoroutine(ApplyVisibility(step));
                yield return StartCoroutine(DoAction(step, target));
                if (!string.IsNullOrEmpty(step.sfxAfter)) AudioManager.Instance.PlaySfx(step.sfxAfter);
                if (!step.showHideFirst) yield return StartCoroutine(ApplyVisibility(step));
                if (step.waitAfterSeconds > 0f) yield return new WaitForSeconds(step.waitAfterSeconds);
            }

            yield return new WaitForSeconds(level.finishDelay);
            Finish();
        }

        // ---- munculkan / sembunyikan objek (mis. gembok tertutup -> gembok terbuka)
        IEnumerator ApplyVisibility(PointClickStep step)
        {
            bool any = false;
            if (step.hideObjects != null)
            {
                for (int i = 0; i < step.hideObjects.Length; i++)
                {
                    PointClickItem it;
                    if (items.TryGetValue(step.hideObjects[i] ?? "", out it)) { StartCoroutine(it.FadeRoutine(false, 0.3f)); any = true; }
                    else Debug.LogWarning("[PointClick] Objek untuk disembunyikan tidak ada: '" + step.hideObjects[i] + "'");
                }
            }
            if (step.showObjects != null)
            {
                for (int i = 0; i < step.showObjects.Length; i++)
                {
                    PointClickItem it;
                    if (items.TryGetValue(step.showObjects[i] ?? "", out it)) { StartCoroutine(it.FadeRoutine(true, 0.3f)); any = true; }
                    else Debug.LogWarning("[PointClick] Objek untuk dimunculkan tidak ada: '" + step.showObjects[i] + "'");
                }
            }
            if (any) yield return new WaitForSeconds(0.32f);
        }

        // ---- objek pengecoh: bertukar tempat dengan pengecoh lain di grup yang sama (atau melompat di tempat)
        PointClickItem PickSwapPartner(PointClickItem item)
        {
            if (string.IsNullOrEmpty(item.swapGroup)) return null;
            List<PointClickItem> candidates = new List<PointClickItem>();
            foreach (KeyValuePair<string, PointClickItem> kv in items)
            {
                PointClickItem o = kv.Value;
                if (o == item || !o.isDecoy || o.IsBusy || !o.gameObject.activeInHierarchy) continue;
                if (!string.Equals(o.swapGroup, item.swapGroup, StringComparison.OrdinalIgnoreCase)) continue;
                candidates.Add(o);
            }
            if (candidates.Count == 0) return null;
            return candidates[UnityEngine.Random.Range(0, candidates.Count)];
        }

        IEnumerator DecoyRoutine(PointClickItem item)
        {
            item.IsBusy = true;
            if (!string.IsNullOrEmpty(tapSfx)) AudioManager.Instance.PlaySfx(tapSfx);

            float hop = levelContainer.rect.height * levelContainer.lossyScale.y * 0.04f;
            Vector3 a = item.transform.position;
            PointClickItem other = PickSwapPartner(item);

            if (other == null)
            {
                yield return StartCoroutine(item.HopRoutine(a, 0.35f, hop));
                item.IsBusy = false;
                yield break;
            }

            other.IsBusy = true;
            Vector3 b = other.transform.position;
            item.transform.SetAsLastSibling();
            other.transform.SetAsLastSibling();
            StartCoroutine(item.HopRoutine(b, 0.5f, hop));
            yield return StartCoroutine(other.HopRoutine(a, 0.5f, hop * 0.6f));
            item.IsBusy = false;
            other.IsBusy = false;

            // Objek target yang sedang ditunggu tetap di depan, tidak tertutup pengecoh
            if (activeTarget != null && activeStep != null && activeStep.bringTargetToFront)
                activeTarget.transform.SetAsLastSibling();
        }

        IEnumerator DoAction(PointClickStep step, PointClickItem item)
        {
            RectTransform rt = (RectTransform)item.transform;

            if (step.action == StepAction.Lift)
            {
                Rect r = levelContainer.rect;
                Vector3 offset = levelContainer.TransformVector(new Vector3(step.liftOffset.x * r.width, step.liftOffset.y * r.height, 0f));
                yield return StartCoroutine(item.MoveRoutine(rt.position + offset, rt.localScale, step.moveSeconds));
            }
            else if (step.action == StepAction.MoveTo)
            {
                RectTransform marker;
                if (!markers.TryGetValue(step.moveTarget ?? "", out marker))
                {
                    Debug.LogError("[PointClick] Penanda '" + step.moveTarget + "' tidak ada di prefab (nama harus berawalan 'Target_').");
                    yield break;
                }
                rt.SetAsLastSibling();
                Vector3 itemCenter = rt.TransformPoint(rt.rect.center);
                Vector3 markerCenter = marker.TransformPoint(marker.rect.center);
                Vector3 targetPos = rt.position + (markerCenter - itemCenter);
                yield return StartCoroutine(item.MoveRoutine(targetPos, rt.localScale * step.arriveScale, step.moveSeconds));
            }
        }

        void Finish()
        {
            IsRunning = false;
            acceptTaps = false;
            panel.SetActive(false);
            if (levelInstance != null) Destroy(levelInstance);
            Action cb = onFinished;
            onFinished = null;
            if (cb != null) cb();
        }
    }
}
