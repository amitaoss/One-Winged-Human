using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>
    /// Layar Credits: teks bergulir pelan dari bawah ke atas. Isi teks dari Assets/Resources/Credits.txt
    /// (boleh memakai tag rich text bawaan Unity seperti b dan size). Selesai otomatis, atau pemain bisa menekan "Lewati".
    /// Tahan layar = menggulung lebih cepat.
    /// </summary>
    public class CreditsUI : MonoBehaviour
    {
        public GameObject panel;
        public Text creditsText;
        public Button skipButton;
        [Tooltip("Kecepatan gulir (piksel per detik pada resolusi acuan 1920x1080).")]
        public float scrollSpeed = 90f;
        public float holdMultiplier = 4f;
        [Tooltip("Nama file di Assets/Resources (tanpa .txt).")]
        public string resourceName = "Credits";

        bool skip;

        void Awake()
        {
            skipButton.onClick.AddListener(OnSkip);
            panel.SetActive(false);
        }

        void OnSkip()
        {
            skip = true;
        }

        public void Begin(Action onDone)
        {
            panel.SetActive(true);
            StartCoroutine(Run(onDone));
        }

        IEnumerator Run(Action onDone)
        {
            TextAsset asset = Resources.Load<TextAsset>(resourceName);
            creditsText.text = asset != null ? asset.text : "ONE WINGED HUMAN\n\nTerima kasih sudah bermain.";
            skip = false;

            Canvas.ForceUpdateCanvases();
            RectTransform panelRect = (RectTransform)panel.transform;
            RectTransform tr = creditsText.rectTransform;
            float viewHeight = panelRect.rect.height;
            float textHeight = Mathf.Max(100f, creditsText.preferredHeight);
            tr.sizeDelta = new Vector2(tr.sizeDelta.x, textHeight);

            float y = -50f;                                 // teks mulai tepat di bawah layar
            float endY = viewHeight + textHeight + 50f;     // teks sudah lewat sepenuhnya di atas layar
            while (y < endY && !skip)
            {
                bool hold = Input.GetMouseButton(0) || Input.touchCount > 0;
                y += scrollSpeed * (hold ? holdMultiplier : 1f) * Time.deltaTime;
                tr.anchoredPosition = new Vector2(tr.anchoredPosition.x, y);
                yield return null;
            }
            if (!skip) yield return new WaitForSeconds(1.5f);

            panel.SetActive(false);
            if (onDone != null) onDone();
        }
    }
}
