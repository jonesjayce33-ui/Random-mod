using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace BladeCombo
{
    // Settings from config.txt in the mod folder. Read when the mod loads and every 5 seconds after a change.
    public static class Config
    {
        public static float ComboWindow, LaunchStrength, HangTime, Knockback, FinisherKnockback, FinisherDamage, EffectSize, LightningDamage;
        public static float KnockdownAtHit, RecoveryDelay, StaggerTime, BounceStrength, HapticStrength, SparkAmount;
        public static bool EffectLights, ImpactSound;
        public static string SparkColor, FinisherColor;
        public static Difficulty Difficulty;
        public static bool Knockdown, Stagger, Juggle, Bounce, Finishers, WeaponsCount, ComboNumber, Sparks, ScreenFlash, ScreenShake, Haptics, HandAura, Lightning;

        static DateTime stamp;
        static bool loaded;

        static string Location
        {
            get { return Path.Combine(Application.persistentDataPath, "Mods", "BladeCombo", "config.txt"); }
        }

        static void Defaults()
        {
            ComboWindow = 3f; LaunchStrength = 6.5f; HangTime = 3f; Knockback = 3.5f; FinisherKnockback = 9f;
            FinisherDamage = 15f; EffectSize = 1f; LightningDamage = 30f; Difficulty = Difficulty.Normal;
            Knockdown = Stagger = Juggle = Bounce = Finishers = WeaponsCount = ComboNumber = Sparks = true;
            ScreenFlash = ScreenShake = Haptics = HandAura = Lightning = ImpactSound = true;
            KnockdownAtHit = 3f; RecoveryDelay = 1.5f; StaggerTime = 0.45f; BounceStrength = 4.8f;
            HapticStrength = 1f; SparkAmount = 1f; EffectLights = false; SparkColor = FinisherColor = "auto";
        }

        public static void Load()
        {
            try
            {
                string path = Location;
                bool exists = File.Exists(path);
                DateTime time = exists ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
                if (loaded && time == stamp) return;
                loaded = true;
                stamp = time;
                Defaults();
                if (!exists) { Debug.Log("[BladeCombo] no config at " + path + ", using defaults"); return; }
                foreach (string line in File.ReadAllLines(path)) Apply(line);
                Debug.Log("[BladeCombo] config loaded");
            }
            catch (Exception e)
            {
                Defaults();
                loaded = true;
                Debug.LogException(e);
            }
        }

        static void Apply(string line)
        {
            string text = line.Trim();
            int eq = text.IndexOf('=');
            if (text.StartsWith("#") || eq < 1) return;
            var field = typeof(Config).GetField(text.Substring(0, eq).Trim());
            string value = text.Substring(eq + 1).Trim();
            if (field == null) { Debug.LogWarning("[BladeCombo] unknown setting: " + text); return; }

            if (field.FieldType == typeof(bool) && bool.TryParse(value, out bool b)) field.SetValue(null, b);
            else if (field.FieldType == typeof(float) && float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float f))
                field.SetValue(null, Mathf.Clamp(f, 0f, 100f));
            else if (field.FieldType == typeof(Difficulty) && Enum.TryParse(value, true, out Difficulty d)) field.SetValue(null, d);
            else if (field.FieldType == typeof(string)) field.SetValue(null, value);
            else Debug.LogWarning("[BladeCombo] bad value: " + text);
        }
    }
}
