using UnityEngine;

namespace HealingKnight.Gameplay.Player
{
    public static class MobileSettings
    {
        private const string Key = "hk.mobile.layout";
        [System.Serializable]
        private class Options
        {
            public float size = 1f, opacity = 0.7f, deadZone = 0.18f;
            public bool left, toggleShield, rightShield, autoFire, vibrate = true, limitFps;
            public int assist = 1;
            public Vector2[] offsets = new Vector2[9];
        }
        private static Options options;
        private static Options Data
        {
            get
            {
                if (options != null) return options;
                options = new Options();
                if (PlayerPrefs.HasKey(Key)) JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Key), options);
                if (options.offsets == null || options.offsets.Length != 9) options.offsets = new Vector2[9];
                return options;
            }
        }
        public static float Size { get => Data.size; set => Data.size = Mathf.Clamp(value, .75f, 1.35f); }
        public static float Opacity { get => Data.opacity; set => Data.opacity = Mathf.Clamp(value, .3f, 1); }
        public static float DeadZone { get => Data.deadZone; set => Data.deadZone = Mathf.Clamp(value, .05f, .4f); }
        public static bool Left { get => Data.left; set => Data.left = value; }
        public static bool RightShield { get => Data.rightShield; set => Data.rightShield = value; }
        public static bool ToggleShield { get => Data.toggleShield; set => Data.toggleShield = value; }
        public static bool AutoFire { get => Data.autoFire; set => Data.autoFire = value; }
        public static bool Vibrate { get => Data.vibrate; set => Data.vibrate = value; }
        public static bool LimitFps { get => Data.limitFps; set => Data.limitFps = value; }
        public static int Assist { get => Data.assist; set => Data.assist = Mathf.Clamp(value, 0, 2); }
        public static Vector2 Offset(TouchAction action) => Data.offsets[(int)action];
        public static void SetOffset(TouchAction action, Vector2 pos) => Data.offsets[(int)action] = pos;
        public static void Save() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data)); PlayerPrefs.Save(); }
        public static void Reset() { options = new Options(); Save(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void ApplyFrameRate()
        {
            if (Application.platform != RuntimePlatform.Android) return;
            Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Application.targetFrameRate = LimitFps ? 30 : 60;
        }
    }
}
