namespace WayOut
{
    /// <summary>
    /// ID của nhóm nhạc nền trong <see cref="AudioClipData"/>. Giá trị số được serialize trong asset: chỉ thêm mới ở cuối.
    /// Ví dụ: <c>AudioController.Instance.PlayBackgroundShuffle(AudioBackgroundID.Gameplay);</c>
    /// </summary>
    public enum AudioBackgroundID
    {
        None = 0,
        Gameplay = 1,
        Menu = 2,
    }
}
