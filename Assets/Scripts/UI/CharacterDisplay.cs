using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    [Serializable]
    public class CharacterSlot
    {
        public RectTransform rect;
        public Image image;
        public Text label;
        [HideInInspector] public Vector2 shownPos;
        [HideInInspector] public Vector2 hiddenPos;
        [HideInInspector] public Image ghost;   // bayangan untuk efek blur (dibuat otomatis saat dibutuhkan)
    }

    /// <summary>
    /// Menampilkan karakter. Aturan: tidak pernah ada >1 karakter bersamaan; karakter utama di kanan, NPC di kiri;
    /// karakter baru = slide in, karakter hilang = slide out; ganti ekspresi karakter yang sama = langsung ganti.
    /// </summary>
    public class CharacterDisplay : MonoBehaviour
    {
        public CharacterSlot leftSlot;
        public CharacterSlot rightSlot;
        public float slideDuration = 0.35f;
        public float slideDistance = 1000f;
        public float blurSpeed = 3f;

        float blurTarget;
        float blurAmount;
        string currentName;
        CharacterSlot currentSlot;
        bool initialized;

        void Awake()
        {
            Init();
        }

        void Init()
        {
            if (initialized) return;
            initialized = true;
            Prepare(leftSlot, -1);
            Prepare(rightSlot, 1);
            HideInstant();
        }

        void Prepare(CharacterSlot s, int dir)
        {
            s.shownPos = s.rect.anchoredPosition;
            s.hiddenPos = s.shownPos + new Vector2(dir * slideDistance, 0f);
        }

        /// <summary>Efek blur pada karakter (bayangan bergoyang), dipakai oleh tag dialog {blurall}.</summary>
        public void SetBlur(bool on)
        {
            blurTarget = on ? 1f : 0f;
        }

        void Update()
        {
            blurAmount = Mathf.MoveTowards(blurAmount, blurTarget, blurSpeed * Time.deltaTime);
            UpdateGhost(leftSlot, 0f);
            UpdateGhost(rightSlot, 1.7f);
        }

        void UpdateGhost(CharacterSlot s, float phase)
        {
            if (s == null || s.rect == null) return;
            if (blurAmount <= 0.001f)
            {
                if (s.ghost != null && s.ghost.gameObject.activeSelf) s.ghost.gameObject.SetActive(false);
                return;
            }
            if (!s.rect.gameObject.activeInHierarchy) return;

            if (s.ghost == null)
            {
                GameObject go = new GameObject("BlurGhost", typeof(RectTransform));
                go.transform.SetParent(s.rect, false);
                RectTransform r = go.GetComponent<RectTransform>();
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = Vector2.zero;
                r.offsetMax = Vector2.zero;
                s.ghost = go.AddComponent<Image>();
                s.ghost.raycastTarget = false;
            }
            s.ghost.gameObject.SetActive(true);
            s.ghost.sprite = s.image.sprite;
            s.ghost.preserveAspect = s.image.preserveAspect;
            Color c = s.image.color;
            c.a = 0.55f * blurAmount;
            s.ghost.color = c;

            float t = Time.time + phase;
            s.ghost.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(t * 2.1f) * 12f, Mathf.Cos(t * 1.7f) * 9f) * blurAmount;
            float sc = 1f + 0.03f * blurAmount;
            s.ghost.rectTransform.localScale = new Vector3(sc, sc, 1f);
        }

        public void HideInstant()
        {
            blurTarget = 0f;
            blurAmount = 0f;
            StopAllCoroutines();
            leftSlot.rect.gameObject.SetActive(false);
            rightSlot.rect.gameObject.SetActive(false);
            leftSlot.rect.anchoredPosition = leftSlot.shownPos;
            rightSlot.rect.anchoredPosition = rightSlot.shownPos;
            currentName = null;
            currentSlot = null;
        }

        public IEnumerator ShowRoutine(string charName, string expression)
        {
            Init();
            CharacterEntry entry = GameDatabase.Instance.FindCharacter(charName);
            bool isMain = entry != null ? entry.isMainCharacter : UIHelpers.SameName(charName, "LILI");
            CharacterSlot target = isMain ? rightSlot : leftSlot;

            // Karakter yang sama: cukup ganti ekspresi
            if (currentName != null && UIHelpers.SameName(currentName, charName))
            {
                ApplyExpression(currentSlot, charName, expression);
                yield break;
            }

            // Ada karakter lain di layar: slide out dulu
            if (currentSlot != null)
            {
                CharacterSlot old = currentSlot;
                if (old != target) StartCoroutine(SlideOut(old));
                else yield return StartCoroutine(SlideOut(old));
            }

            currentName = charName;
            currentSlot = target;
            ApplyExpression(target, charName, expression);
            target.rect.anchoredPosition = target.hiddenPos;
            target.rect.gameObject.SetActive(true);
            yield return StartCoroutine(Slide(target, target.hiddenPos, target.shownPos));
        }

        public IEnumerator HideRoutine()
        {
            Init();
            if (currentSlot == null) yield break;
            CharacterSlot old = currentSlot;
            currentName = null;
            currentSlot = null;
            yield return StartCoroutine(SlideOut(old));
        }

        IEnumerator SlideOut(CharacterSlot s)
        {
            yield return StartCoroutine(Slide(s, s.shownPos, s.hiddenPos));
            s.rect.gameObject.SetActive(false);
        }

        IEnumerator Slide(CharacterSlot s, Vector2 from, Vector2 to)
        {
            float t = 0f;
            while (t < slideDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / slideDuration));
                s.rect.anchoredPosition = Vector2.Lerp(from, to, k);
                yield return null;
            }
            s.rect.anchoredPosition = to;
        }

        void ApplyExpression(CharacterSlot slot, string charName, string expression)
        {
            CharacterEntry entry = GameDatabase.Instance.FindCharacter(charName);
            Sprite sp = entry != null ? entry.GetExpressionSprite(expression) : null;
            Color col = entry != null ? entry.placeholderColor : UIHelpers.ColorFromName(charName);
            UIHelpers.ApplyVisual(slot.image, slot.label, sp, col, charName.ToUpperInvariant() + "\n(" + expression + ")");
        }
    }
}
