using System;
using UnityEngine;
using UnityEngine.Localization;

namespace WayOut
{
    [Serializable]
    public sealed class LevelEntry
    {
        public GameObject levelPrefab;
        public LocalizedString message;
        public float cameraSize = 10f;
        public PlayerData playerData;
    }
}
