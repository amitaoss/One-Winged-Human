using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>Taruh di Button mana pun untuk memainkan SFX "sfx_click" saat ditekan.</summary>
    [RequireComponent(typeof(Button))]
    public class ClickSound : MonoBehaviour
    {
        void Awake()
        {
            GetComponent<Button>().onClick.AddListener(PlayIt);
        }

        void PlayIt()
        {
            AudioManager.Instance.PlayClick();
        }
    }
}
