using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Giá trị cấu hình đọc lúc chạy (serialize trên <see cref="AudioController"/> để chỉnh trong Inspector).
    /// </summary>
    public interface IAudioRuntimeSettings
    {
        /// <summary>Khoảng nghỉ ngẫu nhiên (min, max) giây giữa hai bản nhạc khi shuffle.</summary>
        Vector2 BackgroundGap { get; }

        /// <summary>Thời gian fade out nhạc nền khi tạm dừng.</summary>
        float BackgroundFadeOut { get; }

        /// <summary>Thời gian fade in nhạc nền khi bắt đầu / tiếp tục.</summary>
        float BackgroundFadeIn { get; }

        /// <summary>Khoảng nghỉ giữa các clip trong chuỗi SFX.</summary>
        float SfxSequenceGap { get; }
    }
}
