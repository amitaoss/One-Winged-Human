using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    [Serializable]
    public class InventorySlotView
    {
        public Button button;
        public Image icon;       // isi item (placeholder / sprite)
        public Text iconLabel;   // nama item (placeholder)
        public Text question;    // tanda "?" untuk kotak secret
    }

    /// <summary>
    /// Inventory 6 kotak. Tap item = deskripsi singkat. Tap bagian layar mana saja selain kotak = tutup.
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        public Button openButton;        // ikon inventory di HUD
        public GameObject panel;
        public Button closeOverlay;      // lapisan gelap seluruh layar (tap = tutup)
        public InventorySlotView[] slots;
        public GameObject descPanel;
        public Text descName;
        public Text descBody;

        void Awake()
        {
            openButton.onClick.AddListener(Open);
            closeOverlay.onClick.AddListener(Close);
            for (int i = 0; i < slots.Length; i++)
            {
                int index = i;
                slots[i].button.onClick.AddListener(delegate { OnSlotClicked(index); });
            }
            panel.SetActive(false);
        }

        public void Open()
        {
            panel.SetActive(true);
            descPanel.SetActive(false);
            Refresh();
        }

        public void Close()
        {
            panel.SetActive(false);
        }

        public bool IsOpen
        {
            get { return panel.activeSelf; }
        }

        void Refresh()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                string itemName = InventoryManager.GetSlot(i);
                InventorySlotView v = slots[i];
                if (!string.IsNullOrEmpty(itemName))
                {
                    ItemEntry entry = GameDatabase.Instance.FindItem(itemName);
                    Sprite sp = entry != null ? entry.icon : null;
                    Color col = entry != null ? entry.placeholderColor : UIHelpers.ColorFromName(itemName);
                    v.icon.gameObject.SetActive(true);
                    UIHelpers.ApplyVisual(v.icon, v.iconLabel, sp, col, itemName);
                    v.question.gameObject.SetActive(false);
                }
                else
                {
                    v.icon.gameObject.SetActive(false);
                    v.question.gameObject.SetActive(i == GameConfig.SecretSlot);
                }
            }
        }

        void OnSlotClicked(int index)
        {
            string itemName = InventoryManager.GetSlot(index);
            if (string.IsNullOrEmpty(itemName)) return;
            ItemEntry entry = GameDatabase.Instance.FindItem(itemName);
            descName.text = itemName;
            descBody.text = (entry != null && !string.IsNullOrEmpty(entry.description)) ? entry.description : "(Deskripsi belum diisi di GameDatabase)";
            descPanel.SetActive(true);
        }

        /// <summary>Efek kecil pada ikon inventory saat item baru masuk.</summary>
        public void PunchIcon()
        {
            StartCoroutine(Punch());
        }

        IEnumerator Punch()
        {
            Transform t = openButton.transform;
            float time = 0f;
            while (time < 0.4f)
            {
                time += Time.deltaTime;
                float s = 1f + 0.35f * Mathf.Sin(Mathf.Clamp01(time / 0.4f) * Mathf.PI);
                t.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            t.localScale = Vector3.one;
        }
    }
}
