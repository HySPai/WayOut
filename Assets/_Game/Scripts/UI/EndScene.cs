using TMPro;
using UnityEngine;
using YuHy.GameSdk;

namespace WayOut
{
    /// <summary>
    /// Màn kết thúc: hiển thị thời gian, số lần chết, combo cao nhất và điểm.
    /// </summary>
    public sealed class EndScene : MonoBehaviour
#if UNITY_EDITOR
        , IAutoWire
#endif
    {
        private const float ScoreBase = 200000f;
        private const float MinSeconds = 1f;

        [Header("UI Elements")]
        [SerializeField] private TextMeshProUGUI time;
        [SerializeField] private TextMeshProUGUI failure;
        [SerializeField] private TextMeshProUGUI combo;
        [SerializeField] private TextMeshProUGUI scoreCount;

        [Header("Test Values")]
        [SerializeField] private bool test;
        [SerializeField] private float testElapsedTime;
        [SerializeField] private int testFailureCount;
        [SerializeField] private int testComboMultiplier = 1;

        [Header("References")]
        [SerializeField] private SceneLoader sceneLoader;

        private void Start()
        {
            float seconds = test ? testElapsedTime : SaveData.ElapsedTime;
            int deaths = test ? testFailureCount : SaveData.Deaths;
            int bestCombo = test ? testComboMultiplier : SaveData.BestCombo;
            int score = CalculateScore(seconds, bestCombo);

            int totalSeconds = Mathf.FloorToInt(seconds);
            time.text = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
            failure.SetText("{0}", deaths);
            combo.SetText("{0}", bestCombo);
            scoreCount.SetText("{0}", score);

            if (test) return;
            SaveData.Score = score;
            SaveData.Save();
            Analytics.Log("end_screen", ("score", score), ("deaths", deaths), ("combo", bestCombo));
            Rate.TryAsk();
        }

        public static int CalculateScore(float seconds, int comboMultiplier) =>
            Mathf.Max(0, Mathf.FloorToInt(ScoreBase / Mathf.Max(seconds, MinSeconds) * comboMultiplier));

        public void BackMainMenu() => sceneLoader.LoadScene(SceneNames.MainMenu);

#if UNITY_EDITOR
        public void AutoWire()
        {
            if (sceneLoader == null) sceneLoader = EditorWire.FindInScene<SceneLoader>(this);
        }
#endif
    }
}
