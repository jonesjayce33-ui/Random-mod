using System;
using System.Collections.Generic;
using System.Reflection;
using ThunderRoad;
using UnityEngine;

namespace BladeCombo
{
    // Works out whether a hand has the game's lightning spell selected.
    // The spell classes are looked up by type name at run time, and what is found is logged.
    public class LightningSpell
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        object caster;
        string seen;
        float nextCheck;
        bool selected;

        public bool IsSelected(RagdollHand hand)
        {
            if (Time.time >= nextCheck) { nextCheck = Time.time + 0.25f; selected = Look(hand); }
            return selected;
        }

        bool Look(RagdollHand hand)
        {
            try
            {
                var old = caster as UnityEngine.Object;
                if (caster == null || old == null) caster = FindCaster(hand);
                if (caster == null) { Report("no SpellCaster found"); return false; }

                string found = "";
                foreach (object spell in Values(caster, "SpellCastData")) found += " " + spell.GetType().Name;
                Report("spells on hand:" + (found == "" ? " none" : found));
                return found.IndexOf("Lightning", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch (Exception e) { Report("spell check failed: " + e); return false; }
        }

        static object FindCaster(RagdollHand hand)
        {
            foreach (object found in Values(hand, "SpellCaster")) return found;
            var player = Player.local != null ? Player.local.creature : null;
            if (player == null) return null;
            foreach (var part in player.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (part == null || !IsA(part.GetType(), "SpellCaster")) continue;
                foreach (object owner in Values(part, "RagdollHand"))
                    if (ReferenceEquals(owner, hand)) return part;
            }
            return null;
        }

        static bool IsA(Type type, string name)
        {
            for (; type != null; type = type.BaseType)
                if (type.Name == name) return true;
            return false;
        }

        // Every field or property on target that holds an object of the named type.
        static List<object> Values(object target, string typeName)
        {
            var list = new List<object>();
            for (var type = target.GetType(); type != null && type != typeof(MonoBehaviour); type = type.BaseType)
            {
                foreach (var field in type.GetFields(Flags))
                {
                    object value = field.GetValue(target);
                    if (value != null && IsA(value.GetType(), typeName)) list.Add(value);
                }
                foreach (var property in type.GetProperties(Flags))
                {
                    if (!IsA(property.PropertyType, typeName) || property.GetIndexParameters().Length > 0) continue;
                    object value = property.GetValue(target);
                    if (value != null) list.Add(value);
                }
            }
            return list;
        }

        void Report(string text)
        {
            if (seen == text) return;
            seen = text;
            Debug.Log("[BladeCombo] " + text);
        }
    }
}
