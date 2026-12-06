using System;

namespace WayOut
{
    public enum AutoRefScope
    {
        Self,
        Children,
        Parent
    }

    /// <summary>
    /// Đánh dấu field [SerializeField] để Tools > WayOut > Wire References tự gán trong Editor.
    /// Runtime không gọi GetComponent: giá trị đã được lưu sẵn trong scene/prefab.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class AutoRefAttribute : Attribute
    {
        public AutoRefScope Scope { get; }

        public AutoRefAttribute(AutoRefScope scope = AutoRefScope.Self)
        {
            Scope = scope;
        }
    }

#if UNITY_EDITOR
    /// <summary>
    /// Gán các reference không suy ra được bằng [AutoRef]. Chỉ chạy trong Editor bởi Wire References.
    /// </summary>
    public interface IAutoWire
    {
        void AutoWire();
    }
#endif
}
