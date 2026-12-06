using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using YuHy.GameSdk;

namespace WayOut
{
    /// <summary>
    /// Controller trung tâm của scene chơi: giữ Player, level hiện tại, camera và điều phối thắng/thua.
    /// Mọi class gameplay lấy reference qua <c>GameController.Instance</c>.
    /// Ví dụ: <c>GameController.Instance.KillPlayer();</c>
    /// </summary>
    public sealed class GameController : SingletonMonoBehaviour<GameController>
#if UNITY_EDITOR
        , IAutoWire
#endif
    {
        private const int InterstitialEveryLoads = 10;
        private const int SkipAfterDeaths = 3;
        private const float LoadShakeSeconds = 0.3f;
        private const float RestartShakeSeconds = 0.15f;

        [SerializeField] private bool testGame;

        [Header("Level")]
        [SerializeField] private LevelEntry[] levels;
        [SerializeField] private LocalizedString[] cheerText;
        [SerializeField] private int lvLoad;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private GameObject skipButton;

        [Header("Text")]
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private TextMeshProUGUI messengerText;
        [SerializeField] private TextMeshProUGUI comboText;
        [SerializeField] private TextMeshProUGUI timerText;

        [Header("Feel")]
        [SerializeField] private AnimationCurve curve;

        [Header("References")]
        [SerializeField] private PlayerMovement player;
        [SerializeField] private CameraShake cameraShake;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private SceneLoader sceneLoader;

        private readonly List<Crystal> _crystals = new List<Crystal>(8);
        private GameObject _currentLevel;
        private int _currentLevelIndex;
        private int _savedLevelIndex = -1;
        private int _comboMultiplier = 1;
        private int _deathsSinceSkip;
        private int _deathCount;
        private int _loadLevelCount;
        private float _elapsedTime;
        private float _levelStartTime;
        private int _shownSeconds = -1;
        private bool _isRespawning;
        private bool _isFinishing;

        public PlayerMovement Player => player;
        public CameraShake CameraShake => cameraShake;
        public Transform LevelRoot => _currentLevel != null ? _currentLevel.transform : null;
        public int LevelNumber => _currentLevelIndex + 1;

        private void Start()
        {
            _currentLevelIndex = testGame && lvLoad >= 0 && lvLoad < levels.Length
                ? lvLoad
                : Mathf.Clamp(SaveData.Level, 0, levels.Length - 1);
            _elapsedTime = SaveData.ElapsedTime;
            _comboMultiplier = Mathf.Max(1, SaveData.Combo);
            _deathCount = SaveData.Deaths;

            UpdateComboText();
            LoadLevel(_currentLevelIndex);
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        protected override void OnDestroy()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
            base.OnDestroy();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveProgress();
        }

        private void OnApplicationQuit() => SaveProgress();

        private void Update()
        {
            _elapsedTime += Time.deltaTime;
            int seconds = Mathf.FloorToInt(_elapsedTime);
            if (seconds == _shownSeconds) return;
            _shownSeconds = seconds;
            timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
        }

        public void RegisterCrystal(Crystal crystal)
        {
            if (!_crystals.Contains(crystal)) _crystals.Add(crystal);
        }

        public void UnregisterCrystal(Crystal crystal) => _crystals.Remove(crystal);

        public void PressJump()
        {
            if (player.IsFrozen) return;
            player.OnJumpInput();
            for (int i = _crystals.Count - 1; i >= 0; i--)
            {
                if (_crystals[i].PlayerInZone) _crystals[i].PerformJump();
            }
        }

        public void ReleaseJump()
        {
            if (player.IsFrozen) return;
            player.OnJumpUpInput();
        }

        public void Shake(float seconds, AnimationCurve shakeCurve) => cameraShake.Shake(seconds, shakeCurve);

        /// <summary>
        /// Sinh object vào level hiện tại để nó tự bị huỷ khi đổi level.
        /// </summary>
        public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float lifetime = 0f)
        {
            if (prefab == null) return null;
            GameObject instance = Instantiate(prefab, position, rotation, LevelRoot);
            if (lifetime > 0f) Destroy(instance, lifetime);
            return instance;
        }

        public T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component =>
            prefab == null ? null : Instantiate(prefab, position, rotation, LevelRoot);

        public void CompleteLevel() => TryCompleteLevel();

        private bool TryCompleteLevel()
        {
            if (_isFinishing || _isRespawning) return false;
            _isRespawning = true;
            AudioController.Instance.PlaySfx(AudioSfxID.LevelComplete);
            Analytics.LogLevelComplete(LevelNumber, Time.time - _levelStartTime);

            if (_savedLevelIndex != -1)
            {
                int target = _savedLevelIndex;
                _savedLevelIndex = -1;
                LoadLevel(target);
            }
            else if (_currentLevelIndex < levels.Length - 1)
            {
                _comboMultiplier++;
                LoadLevel(_currentLevelIndex + 1);
            }
            else
            {
                FinishGame();
            }

            UpdateComboText();
            ReleaseRespawnLockAsync().Forget();
            return true;
        }

        public void KillPlayer()
        {
            if (_isRespawning || _isFinishing) return;
            _isRespawning = true;

            AudioController.Instance.PlaySfx(AudioSfxID.Death);
            Analytics.LogLevelFail(LevelNumber, Time.time - _levelStartTime, "death");
            if (!testGame) _deathCount++;

            if (_currentLevelIndex > 0 && !testGame)
            {
                if (_savedLevelIndex == -1) _savedLevelIndex = _currentLevelIndex;
                _comboMultiplier = 1;
                _deathsSinceSkip++;
                LoadLevel(_currentLevelIndex - 1);
                if (_deathsSinceSkip >= SkipAfterDeaths) skipButton.SetActive(true);
            }
            else
            {
                RestartLevel();
            }

            UpdateComboText();
            ShowCheerText();
            ReleaseRespawnLockAsync().Forget();
        }

        public void RestartLevel()
        {
            _comboMultiplier = 1;
            LoadLevel(_currentLevelIndex);
            cameraShake.Shake(RestartShakeSeconds, curve);
            UpdateComboText();
        }

        public void SkipLevel()
        {
            if (!TryCompleteLevel()) return;
            skipButton.SetActive(false);
            _deathsSinceSkip = 0;
        }

        public void LoadLevel(int index)
        {
            cameraShake.Shake(LoadShakeSeconds, curve);

            if (_currentLevel != null) Destroy(_currentLevel);
            _crystals.Clear();

            LevelEntry entry = levels[index];
            _currentLevel = Instantiate(entry.levelPrefab, Vector3.zero, Quaternion.identity);
            _currentLevelIndex = index;
            _levelStartTime = Time.time;

            player.transform.position = spawnPoint.position;
            player.Data = entry.playerData;
            player.OnLoadLevel();
            mainCamera.orthographicSize = entry.cameraSize;

            levelText.SetText("Level {0}", index + 1);
            UpdateMessengerText();
            SaveProgress();
            Analytics.LogLevelStart(LevelNumber);

            _loadLevelCount++;
            if (_loadLevelCount >= InterstitialEveryLoads)
            {
                _loadLevelCount = 0;
                Ads.ShowInterstitial("level_load");
            }
        }

        private void FinishGame()
        {
            _isFinishing = true;
            SaveData.BestCombo = Mathf.Max(SaveData.BestCombo, _comboMultiplier);
            SaveProgress();
            Analytics.Log("game_complete", ("seconds", Mathf.RoundToInt(_elapsedTime)), ("deaths", _deathCount));
            sceneLoader.LoadScene(SceneNames.EndMenu);
        }

        private void SaveProgress()
        {
            if (testGame) return;
            SaveData.Level = _currentLevelIndex;
            SaveData.ElapsedTime = _elapsedTime;
            SaveData.Combo = _comboMultiplier;
            SaveData.Deaths = _deathCount;
            SaveData.Save();
        }

        private async UniTaskVoid ReleaseRespawnLockAsync()
        {
            await UniTask.NextFrame(destroyCancellationToken);
            _isRespawning = false;
        }

        private void OnLocaleChanged(Locale locale) => UpdateMessengerText();

        private void UpdateMessengerText()
        {
            int index = _currentLevelIndex;
            if (levels[index].message == null || levels[index].message.IsEmpty)
            {
                messengerText.text = string.Empty;
                return;
            }

            levels[index].message.GetLocalizedStringAsync().Completed += handle =>
            {
                if (this != null && index == _currentLevelIndex) messengerText.text = handle.Result;
            };
        }

        private void ShowCheerText()
        {
            if (cheerText.Length == 0) return;
            cheerText[Random.Range(0, cheerText.Length)].GetLocalizedStringAsync().Completed += handle =>
            {
                if (this != null) messengerText.text = handle.Result;
            };
        }

        private void UpdateComboText() => comboText.SetText("x{0}", _comboMultiplier);

#if UNITY_EDITOR
        public void AutoWire()
        {
            if (player == null) player = EditorWire.FindInScene<PlayerMovement>(this);
            if (cameraShake == null) cameraShake = EditorWire.FindInScene<CameraShake>(this);
            if (sceneLoader == null) sceneLoader = EditorWire.FindInScene<SceneLoader>(this);
            if (mainCamera == null && cameraShake != null) mainCamera = cameraShake.Camera;
        }
#endif
    }
}
