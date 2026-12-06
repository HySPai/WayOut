using UnityEngine;

namespace WayOut
{
    /// <summary>
    /// Chọn index track và pitch: index -1 là ngẫu nhiên, còn lại được clamp vào [0, count - 1].
    /// </summary>
    public static class AudioTrackPicker
    {
        /// <summary>Giá trị index nghĩa là chọn ngẫu nhiên.</summary>
        public const int RandomIndex = -1;

        /// <summary>
        /// Trả về index hợp lệ trong danh sách có <paramref name="count"/> phần tử (count phải &gt; 0).
        /// </summary>
        public static int PickIndex(int index, int count)
        {
            return index == RandomIndex
                ? UnityEngine.Random.Range(0, count)
                : Mathf.Clamp(index, 0, count - 1);
        }

        /// <summary>
        /// Random pitch trong <paramref name="range"/> (x = min, y = max); thành phần nào &lt;= 0 thì trả về 1.
        /// </summary>
        public static float PickPitch(Vector2 range)
        {
            if (range.x <= 0f || range.y <= 0f) return 1f;
            return UnityEngine.Random.Range(Mathf.Min(range.x, range.y), Mathf.Max(range.x, range.y));
        }
    }
}
