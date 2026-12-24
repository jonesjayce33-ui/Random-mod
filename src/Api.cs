using System;
using System.Reflection;
using ThunderRoad;
using UnityEngine;

namespace BladeCombo
{
    // Game calls whose exact signatures are not in the public SDK are looked up by name,
    // so a difference in the installed game disables one effect instead of breaking the mod.
    public static class Api
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static MethodInfo push, hold, release;
        static FieldInfo brainField;
        static object hitType;

        // Run once: finds the optional calls and logs every member the mod depends on.
        public static void Check()
        {
            string missing = "";
            string[] creature = { "allActive", "isPlayer", "isKilled", "loaded", "ragdoll", "handLeft", "handRight", "animator", "brain", "OnDamageEvent", "Damage", "TryPush" };
            foreach (string name in creature)
                if (typeof(Creature).GetMember(name, Flags).Length == 0) missing += " Creature." + name;
            foreach (string name in new[] { "parts", "isGrabbed", "isTkGrabbed", "SetState" })
                if (typeof(Ragdoll).GetMember(name, Flags).Length == 0) missing += " Ragdoll." + name;
            foreach (string name in new[] { "impactVelocity", "contactPoint" })
                if (typeof(CollisionInstance).GetMember(name, Flags).Length == 0) missing += " CollisionInstance." + name;
            if (typeof(PlayerControl).GetMember("GetHand", Flags).Length == 0) missing += " PlayerControl.GetHand";

            try
            {
                foreach (MethodInfo m in typeof(Creature).GetMethods(Flags))
                {
                    ParameterInfo[] p = m.GetParameters();
                    if (m.Name == "TryPush" && p.Length >= 3 && p[0].ParameterType.IsEnum && p[1].ParameterType == typeof(Vector3) && p[2].ParameterType == typeof(int))
                    {
                        push = m;
                        hitType = Enum.Parse(p[0].ParameterType, "Hit");
                        break;
                    }
                }
                brainField = typeof(Creature).GetField("brain", Flags);
                if (brainField != null)
                {
                    hold = Single(brainField.FieldType, "AddNoStandUpModifier");
                    release = Single(brainField.FieldType, "RemoveNoStandUpModifier");
                }
            }
            catch (Exception e) { Debug.LogException(e); }

            Debug.Log("[BladeCombo] API check: " + (missing == "" ? "all members found" : "MISSING" + missing)
                + "; hit reaction " + (push != null) + ", get-up delay " + (hold != null && release != null));
        }

        static MethodInfo Single(Type type, string name)
        {
            foreach (MethodInfo m in type.GetMethods(Flags))
                if (m.Name == name && m.GetParameters().Length == 1) return m;
            return null;
        }

        // The game's own hit reaction animation.
        public static void Push(Creature c, Vector3 direction, int level)
        {
            if (push == null) return;
            try
            {
                ParameterInfo[] p = push.GetParameters();
                var args = new object[p.Length];
                args[0] = hitType;
                args[1] = direction;
                args[2] = level;
                for (int i = 3; i < p.Length; i++)
                {
                    Type t = p[i].ParameterType;
                    object value = p[i].HasDefaultValue ? p[i].DefaultValue : null;
                    if (t.IsEnum) value = Enum.ToObject(t, value ?? 0);
                    else if (value == null && t.IsValueType) value = Activator.CreateInstance(t);
                    args[i] = value;
                }
                push.Invoke(c, args);
            }
            catch (Exception e) { push = null; Debug.LogException(e); }
        }

        // Stops (or lets) a knocked down enemy get up.
        public static bool HoldDown(Creature c, object owner, bool down)
        {
            MethodInfo method = down ? hold : release;
            if (hold == null || release == null || c == null) return false;
            try
            {
                var brain = brainField.GetValue(c) as UnityEngine.Object;
                if (brain == null) return false;
                method.Invoke(brain, new[] { owner });
                return true;
            }
            catch (Exception e) { Debug.LogException(e); return false; }
        }
    }
}
