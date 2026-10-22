using Ludo.Logic.Audio;
using UnityEngine;

namespace Ludo.Presentation
{
    /// <summary>
    /// Android vibration through VibrationEffect (API 26+, our minimum). The patterns are data in Ludo.Logic.
    /// Needs the VIBRATE permission: see Assets/Plugins/Android/LudoPermissions.androidlib.
    /// Every call is a no-op in the editor and on any failure - a missing buzz must never break a game.
    /// </summary>
    public static class Haptics
    {
        public static bool Enabled = true;

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator;
        static bool initialised, failed;

        static void Init()
        {
            initialised = true;
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
            catch (System.Exception e)
            {
                failed = true;
                Debug.LogWarning("Haptics unavailable: " + e.Message);
            }
        }
#endif

        public static void Play(HapticKind kind)
        {
            if (!Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!initialised) Init();
            if (failed || vibrator == null) return;
            try
            {
                HapticPatterns.Get(kind, out long[] timings, out int amplitude);
                using (var effects = new AndroidJavaClass("android.os.VibrationEffect"))
                {
                    AndroidJavaObject effect;
                    if (timings.Length == 2)
                    {
                        effect = effects.CallStatic<AndroidJavaObject>("createOneShot", timings[1], amplitude);
                    }
                    else
                    {
                        var amps = new int[timings.Length];
                        for (int i = 1; i < amps.Length; i += 2) amps[i] = amplitude;
                        effect = effects.CallStatic<AndroidJavaObject>("createWaveform", timings, amps, -1);
                    }
                    vibrator.Call("vibrate", effect);
                    effect.Dispose();
                }
            }
            catch (System.Exception e)
            {
                failed = true;
                Debug.LogWarning("Haptics disabled after error: " + e.Message);
            }
#endif
        }
    }
}
