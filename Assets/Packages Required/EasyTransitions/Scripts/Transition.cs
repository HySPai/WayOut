using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EasyTransition
{

    public class Transition : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public TransitionSettings transitionSettings;

        public Transform transitionPanelIN;
        public Transform transitionPanelOUT;

        public CanvasScaler transitionCanvas;

        public Material multiplyColorMaterial;
        public Material additiveColorMaterial;

        bool hasTransitionTriggeredOnce;

        private void Start()
        {
            DontDestroyOnLoad(gameObject);

            transitionCanvas.referenceResolution = transitionSettings.refrenceResolution;

            transitionPanelIN.gameObject.SetActive(false);
            transitionPanelOUT.gameObject.SetActive(false);

            transitionPanelIN.gameObject.SetActive(true);
            TransitionVisual visualIn = SpawnVisual(transitionSettings.transitionInVisual, transitionSettings.transitionIn, transitionPanelIN, out GameObject transitionIn);

            multiplyColorMaterial = transitionSettings.multiplyColorMaterial;
            additiveColorMaterial = transitionSettings.addColorMaterial;

            if (multiplyColorMaterial == null || additiveColorMaterial == null)
                Debug.LogWarning("There are no color tint materials set for the transition. Changing the color tint will not affect the transition anymore!");

            ApplyTint(visualIn);
            ApplyFlip(transitionIn.transform);
            ApplySpeed(visualIn);

            SceneManager.sceneLoaded += OnSceneLoad;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoad;
        }

        /// <summary>
        /// Plays the OUT half of the transition and schedules this instance for destruction. Runs only once per instance.
        /// </summary>
        public void OnSceneLoad(Scene scene, LoadSceneMode mode)
        {
            if (hasTransitionTriggeredOnce) return;

            transitionPanelIN.gameObject.SetActive(false);

            transitionPanelOUT.gameObject.SetActive(true);
            TransitionVisual visualOut = SpawnVisual(transitionSettings.transitionOutVisual, transitionSettings.transitionOut, transitionPanelOUT, out GameObject transitionOut);

            ApplyTint(visualOut);
            ApplyFlip(transitionOut.transform);
            ApplySpeed(visualOut);

            hasTransitionTriggeredOnce = true;

            float destroyTime = transitionSettings.destroyTime;
            if (transitionSettings.autoAdjustTransitionTime)
                destroyTime = destroyTime / transitionSettings.transitionSpeed;

            Destroy(gameObject, destroyTime);
        }

        private TransitionVisual SpawnVisual(TransitionVisual visualPrefab, GameObject fallbackPrefab, Transform parent, out GameObject instance)
        {
            TransitionVisual visual = null;
            if (visualPrefab != null)
            {
                visual = Instantiate(visualPrefab, parent);
                instance = visual.gameObject;
            }
            else
            {
                Debug.LogWarning($"Transition prefab '{(fallbackPrefab != null ? fallbackPrefab.name : "null")}' has no TransitionVisual reference in '{transitionSettings.name}'. Color tint and speed will not be applied.");
                instance = Instantiate(fallbackPrefab, parent);
            }

            instance.AddComponent<CanvasGroup>().blocksRaycasts = transitionSettings.blockRaycasts;
            return visual;
        }

        private void ApplyTint(TransitionVisual visual)
        {
            if (transitionSettings.isCutoutTransition || visual == null)
                return;

            Image[] images = visual.TintImages;
            for (int i = 0; i < images.Length; i++)
            {
                Image image = images[i];
                if (image == null)
                    continue;

                if (transitionSettings.colorTintMode == ColorTintMode.Multiply)
                {
                    image.material = multiplyColorMaterial;
                    image.material.SetColor(ColorId, transitionSettings.colorTint);
                }
                else if (transitionSettings.colorTintMode == ColorTintMode.Add)
                {
                    image.material = additiveColorMaterial;
                    image.material.SetColor(ColorId, transitionSettings.colorTint);
                }
            }
        }

        private void ApplyFlip(Transform target)
        {
            if (transitionSettings.flipX)
                target.localScale = new Vector3(-target.localScale.x, target.localScale.y, target.localScale.z);
            if (transitionSettings.flipY)
                target.localScale = new Vector3(target.localScale.x, -target.localScale.y, target.localScale.z);
        }

        private void ApplySpeed(TransitionVisual visual)
        {
            if (visual == null || transitionSettings.transitionSpeed == 0)
                return;

            Animator[] animators = visual.SpeedAnimators;
            for (int i = 0; i < animators.Length; i++)
            {
                if (animators[i] != null)
                    animators[i].speed = transitionSettings.transitionSpeed;
            }
        }
    }

}
