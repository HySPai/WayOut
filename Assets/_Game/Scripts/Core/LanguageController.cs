using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace WayOut
{
    /// <summary>
    /// Đổi và nhớ ngôn ngữ. Nút UI gọi <see cref="ChangeLocale"/> với chỉ số locale.
    /// </summary>
    public sealed class LanguageController : MonoBehaviour
    {
        private bool _isChanging;

        private void Start() => ChangeLocale(SaveData.Locale);

        public void ChangeLocale(int localeId)
        {
            if (_isChanging) return;
            SaveData.Locale = localeId;
            SaveData.Save();
            ApplyAsync(localeId).Forget();
        }

        private async UniTaskVoid ApplyAsync(int localeId)
        {
            _isChanging = true;
            await LocalizationSettings.InitializationOperation.Task;
            if (this == null) return;
            var locales = LocalizationSettings.AvailableLocales.Locales;
            if (localeId >= 0 && localeId < locales.Count) LocalizationSettings.SelectedLocale = locales[localeId];
            _isChanging = false;
        }
    }
}
