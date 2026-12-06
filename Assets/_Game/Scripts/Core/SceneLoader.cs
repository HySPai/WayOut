using EasyTransition;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WayOut
{
    /// <summary>
    /// Chuyển scene với hiệu ứng EasyTransitions ngẫu nhiên.
    /// Ví dụ: <c>sceneLoader.LoadScene(SceneNames.EndMenu);</c>
    /// </summary>
    public sealed class SceneLoader : MonoBehaviour
    {
        [SerializeField] private TransitionSettings[] transitions;
        [SerializeField] private float startDelay;

        public void LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            if (transitions == null || transitions.Length == 0)
            {
                SceneManager.LoadScene(sceneName);
                return;
            }

            TransitionManager manager = TransitionManager.Instance();
            if (manager == null)
            {
                SceneManager.LoadScene(sceneName);
                return;
            }

            manager.Transition(sceneName, transitions[Random.Range(0, transitions.Length)], startDelay);
        }

        public void StartNewGame(string sceneName)
        {
            SaveData.ResetProgress();
            LoadScene(sceneName);
        }
    }
}
