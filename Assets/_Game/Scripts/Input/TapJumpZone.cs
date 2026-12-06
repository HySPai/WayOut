using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace WayOut
{
    /// <summary>
    /// Vùng chạm nhảy cho nửa phải màn hình. Gắn lên Image trong suốt phủ vùng chạm.
    /// Mỗi ngón chạm xuống gọi <see cref="GameController.PressJump"/> (ngón thứ hai = nhảy tiếp nếu còn lượt);
    /// <see cref="GameController.ReleaseJump"/> chỉ gọi khi ngón cuối cùng nhấc lên để giữ chiều cao nhảy theo thời gian giữ.
    /// Theo dõi pointerId nên chạy song song với <see cref="TouchJoystick"/> ở nửa trái.
    /// </summary>
    public sealed class TapJumpZone : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private const int PointerCapacity = 4;

        private readonly List<int> _pointers = new List<int>(PointerCapacity);

        /// <summary>
        /// Có ngón tay đang giữ vùng nhảy hay không.
        /// </summary>
        public bool IsHeld => _pointers.Count > 0;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || _pointers.Contains(eventData.pointerId)) return;
            _pointers.Add(eventData.pointerId);
            if (GameController.HasInstance) GameController.Instance.PressJump();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_pointers.Remove(eventData.pointerId) || _pointers.Count > 0) return;
            if (GameController.HasInstance) GameController.Instance.ReleaseJump();
        }

        private void OnDisable() => _pointers.Clear();

        private void OnApplicationPause(bool paused)
        {
            if (paused) ReleaseAll();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ReleaseAll();
        }

        private void ReleaseAll()
        {
            if (_pointers.Count == 0) return;
            _pointers.Clear();
            if (GameController.HasInstance) GameController.Instance.ReleaseJump();
        }
    }
}
