using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Events;

namespace EasyTransition
{

    public class TransitionManager : MonoBehaviour
    {
        [SerializeField, HideInInspector] private GameObject transitionTemplate;
        [SerializeField] private Transition transitionPrefab;

        private bool runningTransition;

        public UnityAction onTransitionBegin;
        public UnityAction onTransitionCutPointReached;
        public UnityAction onTransitionEnd;

        private static TransitionManager instance;
        private static readonly List<TransitionManager> AliveManagers = new List<TransitionManager>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            AliveManagers.Clear();
        }

        private void Awake()
        {
            instance = this;
            AliveManagers.Add(this);
        }

        private void OnDestroy()
        {
            AliveManagers.Remove(this);
        }

        /// <summary>
        /// Returns the most recently awakened Transition Manager.
        /// </summary>
        public static TransitionManager Instance()
        {
            if (instance == null)
                Debug.LogError("You tried to access the instance before it exists.");

            return instance;
        }

        /// <summary>
        /// Starts a transition without loading a new level.
        /// </summary>
        /// <param name="transition">The settings of the transition you want to use.</param>
        /// <param name="startDelay">The delay before the transition starts.</param>
        public void Transition(TransitionSettings transition, float startDelay)
        {
            if (transition == null || runningTransition)
            {
                Debug.LogError("You have to assing a transition.");
                return;
            }

            runningTransition = true;
            RunTransitionAsync(startDelay, transition, PlayOutWithoutSceneLoad, true).Forget();
        }

        /// <summary>
        /// Loads the new Scene with a transition.
        /// </summary>
        /// <param name="sceneName">The name of the scene you want to load.</param>
        /// <param name="transition">The settings of the transition you want to use to load you new scene.</param>
        /// <param name="startDelay">The delay before the transition starts.</param>
        public void Transition(string sceneName, TransitionSettings transition, float startDelay)
        {
            if (transition == null || runningTransition)
            {
                Debug.LogError("You have to assing a transition.");
                return;
            }

            runningTransition = true;
            RunTransitionAsync(startDelay, transition, _ => SceneManager.LoadScene(sceneName), false).Forget();
        }

        /// <summary>
        /// Loads the new Scene with a transition.
        /// </summary>
        /// <param name="sceneIndex">The index of the scene you want to load.</param>
        /// <param name="transition">The settings of the transition you want to use to load you new scene.</param>
        /// <param name="startDelay">The delay before the transition starts.</param>
        public void Transition(int sceneIndex, TransitionSettings transition, float startDelay)
        {
            if (transition == null || runningTransition)
            {
                Debug.LogError("You have to assing a transition.");
                return;
            }

            runningTransition = true;
            RunTransitionAsync(startDelay, transition, _ => SceneManager.LoadScene(sceneIndex), false).Forget();
        }

        /// <summary>
        /// Gets the index of a scene from its name.
        /// </summary>
        /// <param name="sceneName">The name of the scene you want to get the index of.</param>
        int GetSceneIndex(string sceneName)
        {
            return SceneManager.GetSceneByName(sceneName).buildIndex;
        }

        private static void PlayOutWithoutSceneLoad(Transition transition)
        {
            transition.OnSceneLoad(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private async UniTaskVoid RunTransitionAsync(float startDelay, TransitionSettings transitionSettings, Action<Transition> onCutPoint, bool releaseWhenDone)
        {
            CancellationToken token = destroyCancellationToken;

            if (await WaitRealtime(startDelay, token))
                return;

            onTransitionBegin?.Invoke();

            if (transitionPrefab == null)
            {
                Debug.LogError("TransitionManager has no Transition prefab assigned.", this);
                runningTransition = false;
                return;
            }

            Transition template = Instantiate(transitionPrefab);
            template.transitionSettings = transitionSettings;

            float transitionTime = transitionSettings.transitionTime;
            if (transitionSettings.autoAdjustTransitionTime)
                transitionTime = transitionTime / transitionSettings.transitionSpeed;

            if (await WaitRealtime(transitionTime, token))
                return;

            onTransitionCutPointReached?.Invoke();

            onCutPoint(template);

            if (await WaitRealtime(transitionSettings.destroyTime, token))
                return;

            onTransitionEnd?.Invoke();

            if (releaseWhenDone)
                runningTransition = false;
        }

        private static UniTask<bool> WaitRealtime(float seconds, CancellationToken token)
        {
            return UniTask.Delay(TimeSpan.FromSeconds(Mathf.Max(0f, seconds)), ignoreTimeScale: true, cancellationToken: token).SuppressCancellationThrow();
        }

        private void Start()
        {
            MonitorDuplicateManagersAsync(destroyCancellationToken).Forget();
        }

        private async UniTaskVoid MonitorDuplicateManagersAsync(CancellationToken token)
        {
            while (gameObject.activeInHierarchy)
            {
                int managerCount = AliveManagers.Count;
                if (managerCount > 1)
                    Debug.LogError($"There are {managerCount.ToString()} Transition Managers in your scene. Please ensure there is only one Transition Manager in your scene or overlapping transitions may occur.");

                if (await WaitRealtime(1f, token))
                    return;
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (transitionTemplate != null && transitionTemplate.TryGetComponent(out Transition template))
                transitionPrefab = template;
        }
#endif
    }

}
