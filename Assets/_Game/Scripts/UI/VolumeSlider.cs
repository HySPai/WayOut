using UnityEngine;
using UnityEngine.UI;

namespace WayOut
{
    public enum VolumeChannel
    {
        Sfx,
        Background
    }

    /// <summary>
    /// Slider âm lượng cho một kênh, đọc và ghi qua <see cref="AudioController"/> (AudioController lưu bằng SaveData).
    /// </summary>
    public sealed class VolumeSlider : MonoBehaviour
    {
        private const float MinValue = 0.001f;

        [SerializeField] private Slider slider;
        [SerializeField] private VolumeChannel channel;

        private bool _isSetup;

        /// <summary>
        /// Gán giá trị đã lưu cho slider và bắt đầu lắng nghe thay đổi. Gọi nhiều lần chỉ có tác dụng lần đầu.
        /// </summary>
        public void Setup()
        {
            if (_isSetup || !AudioController.HasInstance) return;
            _isSetup = true;
            slider.minValue = MinValue;
            slider.SetValueWithoutNotify(channel == VolumeChannel.Sfx ? AudioController.Instance.SfxVolume : AudioController.Instance.BackgroundVolume);
            slider.onValueChanged.AddListener(OnValueChanged);
        }

        private void OnValueChanged(float value)
        {
            if (!AudioController.HasInstance) return;
            if (channel == VolumeChannel.Sfx) AudioController.Instance.SetSfxVolume(value);
            else AudioController.Instance.SetBackgroundVolume(value);
        }

        private void OnDisable()
        {
            if (_isSetup) SaveData.Save();
        }
    }
}
