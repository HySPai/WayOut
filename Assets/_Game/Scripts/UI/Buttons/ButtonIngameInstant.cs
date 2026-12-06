using UnityEngine.EventSystems;

namespace WayOut
{
    /// <summary>
    /// Nút chạy action ngay khi nhấn xuống (pointer down) thay vì khi thả tay. Tiếng click cũng phát lúc nhấn xuống.
    /// Persistent onClick gán trong Inspector vẫn chạy như bình thường khi thả tay.
    /// Ví dụ: <c>jumpButton.InitActionButton(player.Jump);</c>
    /// </summary>
    public class ButtonIngameInstant : ButtonIngameBase
    {
        /// <summary>Không làm gì khi click: action và tiếng click đã chạy lúc pointer down.</summary>
        protected override void OnClickInternal()
        {
        }

        /// <summary>Giữ hành vi pulse của lớp gốc, sau đó phát tiếng click và chạy action nếu nút đang tương tác được.</summary>
        protected override void OnPointerDownInternal(PointerEventData eventData)
        {
            base.OnPointerDownInternal(eventData);
            if (button == null || !button.interactable) return;
            PlayClickSfx();
            _cachedAction?.Invoke();
        }
    }
}
