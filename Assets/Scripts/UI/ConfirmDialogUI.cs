using System;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>Dialog konfirmasi 2 tombol (Continue, Quit, dll).</summary>
    public class ConfirmDialogUI : MonoBehaviour
    {
        public GameObject panel;
        public Text messageText;
        public Button yesButton;
        public Text yesLabel;
        public Button noButton;
        public Text noLabel;

        Action onYes;

        void Awake()
        {
            yesButton.onClick.AddListener(OnYes);
            noButton.onClick.AddListener(Close);
        }

        public bool IsOpen
        {
            get { return panel.activeSelf; }
        }

        public void Show(string message, string yesText, string noText, Action yesAction)
        {
            messageText.text = message;
            yesLabel.text = yesText;
            noLabel.text = noText;
            onYes = yesAction;
            panel.SetActive(true);
        }

        public void Close()
        {
            panel.SetActive(false);
        }

        void OnYes()
        {
            panel.SetActive(false);
            if (onYes != null) onYes();
        }
    }
}
