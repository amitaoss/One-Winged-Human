using UnityEngine;
using UnityEngine.UI;

namespace OneWingedHuman
{
    /// <summary>Slider volume BGM & SFX. Dipakai di Main Menu dan di Pause Menu.</summary>
    public class SoundSettingsUI : MonoBehaviour
    {
        public Slider bgmSlider;
        public Slider sfxSlider;

        void Awake()
        {
            bgmSlider.onValueChanged.AddListener(OnBgmChanged);
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        }

        void OnEnable()
        {
            bgmSlider.SetValueWithoutNotify(AudioManager.Instance.BgmVolume);
            sfxSlider.SetValueWithoutNotify(AudioManager.Instance.SfxVolume);
        }

        void OnBgmChanged(float v)
        {
            AudioManager.Instance.BgmVolume = v;
        }

        void OnSfxChanged(float v)
        {
            AudioManager.Instance.SfxVolume = v;
        }
    }
}
