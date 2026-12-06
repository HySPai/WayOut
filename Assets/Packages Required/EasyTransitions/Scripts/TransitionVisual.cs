using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EasyTransition
{
    /// <summary>
    /// Sits on the root of a transition IN/OUT prefab and exposes the Images that receive the color tint
    /// and the Animators that receive the speed multiplier. Both arrays are filled at edit time.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TransitionVisual : MonoBehaviour
    {
        [SerializeField] private Image[] tintImages = Array.Empty<Image>();
        [SerializeField] private Animator[] speedAnimators = Array.Empty<Animator>();

        /// <summary>Images on the root and its direct children, root first.</summary>
        public Image[] TintImages => tintImages;

        /// <summary>The root Animator if present, otherwise the Animators on the direct children.</summary>
        public Animator[] SpeedAnimators => speedAnimators;

#if UNITY_EDITOR
        private void Reset()
        {
            CollectReferences();
        }

        private void OnValidate()
        {
            CollectReferences();
        }

        private void CollectReferences()
        {
            List<Image> images = new List<Image>();
            if (TryGetComponent(out Image rootImage))
                images.Add(rootImage);

            for (int i = 0; i < transform.childCount; i++)
            {
                if (transform.GetChild(i).TryGetComponent(out Image childImage))
                    images.Add(childImage);
            }

            List<Animator> animators = new List<Animator>();
            if (TryGetComponent(out Animator rootAnimator))
            {
                animators.Add(rootAnimator);
            }
            else
            {
                for (int i = 0; i < transform.childCount; i++)
                {
                    if (transform.GetChild(i).TryGetComponent(out Animator childAnimator))
                        animators.Add(childAnimator);
                }
            }

            tintImages = images.ToArray();
            speedAnimators = animators.ToArray();
        }
#endif
    }
}
