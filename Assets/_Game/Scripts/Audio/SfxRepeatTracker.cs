using System.Collections.Generic;

namespace WayOut
{
    /// <summary>
    /// Nhớ track kế tiếp cho từng <see cref="AudioSfxID"/> để phát tuần tự 0, 1, 2, ... rồi quay vòng.
    /// </summary>
    public class SfxRepeatTracker
    {
        private readonly Dictionary<AudioSfxID, int> _indexDict = new Dictionary<AudioSfxID, int>();

        /// <summary>
        /// Trả về index kế tiếp của <paramref name="id"/>; lần đầu là 0. Trả về -1 khi <paramref name="clipCount"/> &lt;= 0.
        /// </summary>
        public int GetNextIndex(AudioSfxID id, int clipCount)
        {
            if (clipCount <= 0) return -1;

            if (!_indexDict.TryGetValue(id, out int index))
            {
                _indexDict[id] = 0;
                return 0;
            }

            index = (index + 1) % clipCount;
            _indexDict[id] = index;
            return index;
        }

        /// <summary>Lần phát tuần tự kế tiếp của <paramref name="id"/> bắt đầu lại từ 0.</summary>
        public void Reset(AudioSfxID id) => _indexDict.Remove(id);

        /// <summary>Đặt lại toàn bộ ID.</summary>
        public void ResetAll() => _indexDict.Clear();
    }
}
