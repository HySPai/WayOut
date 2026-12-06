using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace WayOut
{
    /// <summary>
    /// Điều khiển các panel trong Canvas: chuyển menu, tắt tiếng, tạm dừng, quay về menu chính.
    /// </summary>
    public sealed class UIController : MonoBehaviour
#if UNITY_EDITOR
        , IAutoWire
#endif
    {
        private static readonly Color MutedColor = new Color(1f, 1f, 1f, 0.5f);

        [SerializeField] private GameObject mainMenu;

        [Header("Back Button")]
        [SerializeField] private GameObject pauseMenu;
        [SerializeField] private GameObject quitConfirmMenu;

        [Header("Volume")]
        [FormerlySerializedAs("slider")]
        [SerializeField] private VolumeSlider[] sliders;
        [SerializeField] private Image muteIcon;
        [SerializeField] private Image inGameMuteIcon;

        [Header("References")]
        [SerializeField] private SceneLoader sceneLoader;
        [SerializeField] private PopupView[] popups;
        [SerializeField] private GameObject[] persistentChildren;

        private readonly Dictionary<GameObject, PopupView> _popupByObject = new Dictionary<GameObject, PopupView>();
        private bool _isPaused;

        private void Awake()
        {
            if (popups == null) return;
            foreach (PopupView popup in popups)
            {
                if (popup != null) _popupByObject[popup.gameObject] = popup;
            }
        }

        private void Start()
        {
            foreach (VolumeSlider volume in sliders) volume.Setup();
            ApplyMute();
            ShowMenu(mainMenu, true);
        }

        private void OnDestroy()
        {
            if (_isPaused) Time.timeScale = 1f;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) HandleBack();
        }

        /// <summary>
        /// Nút Back (Android) / Escape: tạm dừng hoặc tiếp tục trong màn chơi, hỏi thoát ở menu chính, còn lại quay về panel gốc.
        /// </summary>
        public void HandleBack()
        {
            if (pauseMenu != null)
            {
                HandleBackInGame();
                return;
            }

            if (quitConfirmMenu != null && IsOpen(mainMenu))
            {
                SwitchMenuTo(quitConfirmMenu);
                return;
            }

            if (mainMenu != null && !IsOpen(mainMenu)) SwitchMenuTo(mainMenu);
        }

        private void HandleBackInGame()
        {
            if (_isPaused)
            {
                if (IsOpen(pauseMenu))
                {
                    SwitchMenuTo(mainMenu);
                    TogglePause();
                }
                else
                {
                    SwitchMenuTo(pauseMenu);
                }

                return;
            }

            if (IsOpen(mainMenu))
            {
                TogglePause();
                SwitchMenuTo(pauseMenu);
                return;
            }

            SwitchMenuTo(mainMenu);
        }

        public void SwitchMenuTo(GameObject menu)
        {
            ShowMenu(menu, false);
        }

        private bool IsOpen(GameObject menu)
        {
            if (menu == null) return false;
            return _popupByObject.TryGetValue(menu, out PopupView popup) ? popup.IsOpen : menu.activeSelf;
        }

        private void ShowMenu(GameObject menu, bool instant)
        {
            if (menu == null) return;
            for (int i = 0; i < transform.childCount; i++)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (child == menu || !child.activeSelf || IsPersistent(child)) continue;
                if (!instant && _popupByObject.TryGetValue(child, out PopupView popup)) popup.Hide();
                else child.SetActive(false);
            }

            if (_popupByObject.TryGetValue(menu, out PopupView target)) target.Show();
            else menu.SetActive(true);
        }

        private bool IsPersistent(GameObject child)
        {
            if (persistentChildren == null) return false;
            foreach (GameObject keep in persistentChildren)
            {
                if (keep == child) return true;
            }

            return false;
        }

        public void RestartLevel()
        {
            if (GameController.HasInstance) GameController.Instance.RestartLevel();
        }

        public void ToggleMute()
        {
            SaveData.Muted = !SaveData.Muted;
            SaveData.Save();
            ApplyMute();
        }

        public void StartGame() => ApplyMute();

        public void TogglePause()
        {
            _isPaused = !_isPaused;
            Time.timeScale = _isPaused ? 0f : 1f;
        }

        public void BackToMainMenu()
        {
            _isPaused = false;
            sceneLoader.LoadScene(SceneNames.MainMenu);
        }

        public void QuitGame() => Application.Quit();

        private void ApplyMute()
        {
            bool muted = SaveData.Muted;
            AudioListener.volume = muted ? 0f : 1f;
            Color tint = muted ? MutedColor : Color.white;
            if (muteIcon != null) muteIcon.color = tint;
            if (inGameMuteIcon != null) inGameMuteIcon.color = tint;
        }

#if UNITY_EDITOR
        public void AutoWire()
        {
            if (sceneLoader == null) sceneLoader = EditorWire.FindInScene<SceneLoader>(this);
            popups = GetComponentsInChildren<PopupView>(true);
            if (muteIcon != null && inGameMuteIcon != null) return;

            foreach (Button button in GetComponentsInChildren<Button>(true))
            {
                if (!CallsToggleMute(button) || !(button.targetGraphic is Image icon)) continue;
                if (icon == muteIcon || icon == inGameMuteIcon) continue;
                if (muteIcon == null) muteIcon = icon;
                else if (inGameMuteIcon == null) inGameMuteIcon = icon;
            }
        }

        private bool CallsToggleMute(Button button)
        {
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                if (button.onClick.GetPersistentTarget(i) == this && button.onClick.GetPersistentMethodName(i) == nameof(ToggleMute)) return true;
            }

            return false;
        }
#endif
    }
}
