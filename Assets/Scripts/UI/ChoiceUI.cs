using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>Mode pilihan: 2 tombol di tengah layar.</summary>
    public class ChoiceUI : MonoBehaviour
    {
        public GameObject panel;
        public Button[] buttons;
        public Text[] labels;

        public void Show(List<ChoiceOption> options, Action<string> onPick)
        {
            panel.SetActive(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (i < options.Count)
                {
                    buttons[i].gameObject.SetActive(true);
                    labels[i].text = options[i].text;
                    string target = options[i].label;
                    buttons[i].onClick.RemoveAllListeners();
                    buttons[i].onClick.AddListener(delegate { onPick(target); });
                }
                else
                {
                    buttons[i].gameObject.SetActive(false);
                }
            }
        }

        public void Hide()
        {
            panel.SetActive(false);
        }
    }
}
