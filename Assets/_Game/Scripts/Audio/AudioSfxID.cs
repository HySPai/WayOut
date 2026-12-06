namespace WayOut
{
    /// <summary>
    /// ID của SFX trong <see cref="AudioClipData"/>. Giá trị số được serialize trong asset: chỉ thêm mới ở cuối, không đổi số cũ.
    /// Ví dụ: <c>AudioController.Instance.PlaySfx(AudioSfxID.Jump);</c>
    /// </summary>
    public enum AudioSfxID
    {
        None = 0,
        Jump = 1,
        UiClick = 2,
        LevelComplete = 3,
        Death = 4,
        CoinPickup = 5,
        JumpAlt = 6,
        Wasted = 7,
    }
}
