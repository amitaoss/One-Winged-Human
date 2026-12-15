using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Mekanik Pattern-Matching kelopak bunga: kotak bawah menampilkan satu kelopak HITAM (pola);
    /// pemain menyentuh kelopak PUTIH yang bentuknya sama. Benar = kelopak putih menghilang dan kelopak hitam berganti.
    /// Salah = kelopak bergetar + SFX. Selesai kalau semua kelopak putih sudah habis.
    /// </summary>
    public class PatternGame : MonoBehaviour
    {
        public GameObject panel;
        public RectTransform levelContainer;
        public Text promptText;
        public Button pauseButton;

        [Header("Suara & animasi")]
        public string correctSfx = "sfx_petal_ok";
        public string wrongSfx = "sfx_wrong";
        public float shakeSeconds = 0.35f;
        public float shakeStrength = 16f;
        public float disappearSeconds = 0.35f;

        public bool IsRunning { get; private set; }

        GameObject levelInstance;
        PatternLevel level;
        readonly List<PatternPetal> order = new List<PatternPetal>();
        int current;
        bool acceptTaps;
        Action onFinished;

        void Awake()
        {
            panel.SetActive(false);
        }

        public void Begin(string levelName, Action onComplete)
        {
            onFinished = onComplete;
            GameObject prefab = Resources.Load<GameObject>("PatternLevels/" + levelName);
            if (prefab == null)
            {
                Debug.LogError("[Pattern] Prefab level tidak ditemukan: Assets/Resources/PatternLevels/" + levelName + ".prefab");
                if (onFinished != null) onFinished();
                return;
            }

            panel.SetActive(true);
            levelInstance = Instantiate(prefab, levelContainer, false);
            RectTransform rt = levelInstance.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            level = levelInstance.GetComponent<PatternLevel>();
            if (level == null || level.targetImage == null)
            {
                Debug.LogError("[Pattern] Prefab '" + levelName + "' butuh komponen PatternLevel dengan Target Image di akarnya.");
                Finish();
                return;
            }
            level.ApplyBackgroundFromDatabase();
            promptText.text = level.prompt;

            order.Clear();
            PatternPetal[] found = levelInstance.GetComponentsInChildren<PatternPetal>(true);
            for (int i = 0; i < found.Length; i++)
            {
                found[i].Setup(this);
                order.Add(found[i]);
            }
            if (level.shuffleOrder)
            {
                for (int i = order.Count - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    PatternPetal tmp = order[i];
                    order[i] = order[j];
                    order[j] = tmp;
                }
            }

            current = 0;
            IsRunning = true;
            if (order.Count == 0)
            {
                Debug.LogWarning("[Pattern] Level tidak punya kelopak (PatternPetal).");
                StartCoroutine(CompleteRoutine());
                return;
            }
            ShowTarget();
            acceptTaps = true;
        }

        void ShowTarget()
        {
            level.targetImage.sprite = order[current].blackSprite;
            level.targetImage.color = Color.white;
            level.targetImage.preserveAspect = true;
        }

        public void OnPetalTapped(PatternPetal petal)
        {
            if (!IsRunning || !acceptTaps) return;
            if (petal == order[current]) StartCoroutine(Correct(petal));
            else StartCoroutine(Wrong(petal));
        }

        IEnumerator Correct(PatternPetal petal)
        {
            acceptTaps = false;
            AudioManager.Instance.PlaySfx(correctSfx);
            yield return StartCoroutine(petal.DisappearRoutine(disappearSeconds));
            current++;
            if (current >= order.Count)
            {
                yield return StartCoroutine(CompleteRoutine());
            }
            else
            {
                ShowTarget();
                acceptTaps = true;
            }
        }

        IEnumerator Wrong(PatternPetal petal)
        {
            acceptTaps = false;
            AudioManager.Instance.PlaySfx(wrongSfx);
            yield return StartCoroutine(petal.ShakeRoutine(shakeSeconds, shakeStrength));
            acceptTaps = true;
        }

        IEnumerator CompleteRoutine()
        {
            IsRunning = false;
            yield return new WaitForSeconds(level != null ? level.finishDelay : 1f);
            Finish();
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
