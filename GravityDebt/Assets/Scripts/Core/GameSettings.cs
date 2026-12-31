using System;
using UnityEngine;

namespace GravityDebt.Core
{
    public enum LandingHelp { Relaxed = 0, Standard = 1, Strict = 2 }

    /// <summary>Player settings, saved in PlayerPrefs. Change values, then call Apply.</summary>
    public static class GameSettings
    {
        public static bool Muted = true;
        public static float MasterVolume = 0.8f, MusicVolume = 0.6f, EffectsVolume = 0.9f;
        public static float FieldOfView = 62f, CameraDistance = 4.6f;
        public static bool CameraShake = true;
        /// <summary>0.5 needs a big flick, 1.5 a small one.</summary>
        public static float FlickSensitivity = 1f;
        public static float SteerSensitivity = 1f;
        public static LandingHelp LandingHelp = LandingHelp.Standard;
        /// <summary>Goofy swaps which foot leads, and mirrors kickflip and heelflip flicks.</summary>
        public static bool Goofy;
        public static bool Fullscreen = true, VSync = true;
        public static int Quality = 2;      // 0 low, 1 medium, 2 high
        public static bool ShowTrickGuide = true;

        public static event Action Changed;

        const string Key = "settings.";

        /// <summary>Keeps values in range, saves them and tells everyone.</summary>
        public static void Apply()
        {
            MasterVolume = Mathf.Clamp01(MasterVolume);
            MusicVolume = Mathf.Clamp01(MusicVolume);
            EffectsVolume = Mathf.Clamp01(EffectsVolume);
            FieldOfView = Mathf.Clamp(FieldOfView, 50f, 95f);
            CameraDistance = Mathf.Clamp(CameraDistance, 3f, 8f);
            FlickSensitivity = Mathf.Clamp(FlickSensitivity, 0.5f, 1.5f);
            SteerSensitivity = Mathf.Clamp(SteerSensitivity, 0.5f, 1.5f);
            Quality = Mathf.Clamp(Quality, 0, 2);
            Set("muted", Muted); Set("master", MasterVolume); Set("music", MusicVolume); Set("effects", EffectsVolume);
            Set("fov", FieldOfView); Set("distance", CameraDistance); Set("shake", CameraShake);
            Set("flick", FlickSensitivity); Set("steer", SteerSensitivity);
            PlayerPrefs.SetInt(Key + "landing2", (int)LandingHelp);
            Set("goofy", Goofy); Set("fullscreen", Fullscreen); Set("vsync", VSync);
            PlayerPrefs.SetInt(Key + "quality", Quality); Set("guide", ShowTrickGuide);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void ResetToDefaults()
        {
            Defaults();
            Apply();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Load()
        {
            Changed = null;
            Defaults();
            Muted = Get("muted", Muted); MasterVolume = Get("master", MasterVolume);
            MusicVolume = Get("music", MusicVolume); EffectsVolume = Get("effects", EffectsVolume);
            FieldOfView = Get("fov", FieldOfView); CameraDistance = Get("distance", CameraDistance);
            CameraShake = Get("shake", CameraShake);
            FlickSensitivity = Get("flick", FlickSensitivity); SteerSensitivity = Get("steer", SteerSensitivity);
            LandingHelp = (LandingHelp)Mathf.Clamp(PlayerPrefs.GetInt(Key + "landing2", (int)LandingHelp), 0, 2);
            Goofy = Get("goofy", Goofy); Fullscreen = Get("fullscreen", Fullscreen); VSync = Get("vsync", VSync);
            Quality = Mathf.Clamp(PlayerPrefs.GetInt(Key + "quality", Quality), 0, 2);
            ShowTrickGuide = Get("guide", ShowTrickGuide);
        }

        static void Defaults()
        {
            Muted = true; MasterVolume = 0.8f; MusicVolume = 0.6f; EffectsVolume = 0.9f;
            FieldOfView = 62f; CameraDistance = 4.6f; CameraShake = true;
            FlickSensitivity = 1f; SteerSensitivity = 1f; LandingHelp = LandingHelp.Standard;
            Goofy = false; Fullscreen = true; VSync = true; Quality = 2; ShowTrickGuide = true;
        }

        static void Set(string name, bool value) => PlayerPrefs.SetInt(Key + name, value ? 1 : 0);
        static void Set(string name, float value) => PlayerPrefs.SetFloat(Key + name, value);
        static bool Get(string name, bool fallback) => PlayerPrefs.GetInt(Key + name, fallback ? 1 : 0) != 0;
        static float Get(string name, float fallback) => PlayerPrefs.GetFloat(Key + name, fallback);
    }
}
