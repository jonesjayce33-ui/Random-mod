using System;
using ThunderRoad;
using TMPro;
using UnityEngine;

namespace BladeCombo
{
    // Chain hits to build a combo. Higher tiers give bigger, hotter effects.
    public class ComboScript : ThunderScript
    {
        [ModOption(name = "Combo enabled", category = "Combo", order = 0)]
        public static bool Enabled = true;

        [ModOption(name = "Visual effects", category = "Combo", order = 1)]
        public static bool Effects = true;

        const float Window = 3f;        // seconds to land the next hit
        const float MinDamage = 1f;     // ignore light touches
        const float PerTargetGap = 0.25f; // stops one swing counting twice

        static readonly string[] Ranks = { "", "NICE", "BRUTAL", "SAVAGE", "UNSTOPPABLE" };
        static readonly Color[] Colors =
        {
            Color.white, new Color(0.2f, 0.8f, 1f), new Color(0.7f, 0.3f, 1f),
            new Color(1f, 0.45f, 0.05f), new Color(1f, 0.05f, 0.05f)
        };

        int count;
        float lastHit;
        int lastTarget;

        public override void ScriptEnable()
        {
            base.ScriptEnable();
            EventManager.onCreatureHit += OnHit;
            EventManager.onLevelLoad += OnLevelLoad;
        }

        public override void ScriptDisable()
        {
            EventManager.onCreatureHit -= OnHit;
            EventManager.onLevelLoad -= OnLevelLoad;
            count = 0;
            base.ScriptDisable();
        }

        void OnLevelLoad(LevelData level, LevelData.Mode mode, EventTime time)
        {
            count = 0;
        }

        void OnHit(Creature target, CollisionInstance hit, EventTime time)
        {
            if (!Enabled || time != EventTime.OnEnd || target == null || hit == null) return;
            try
            {
                float damage = hit.damageStruct.damage;
                if (damage < MinDamage) return;

                // Getting hurt breaks the combo.
                if (target.isPlayer) { count = 0; return; }
                if (!FromPlayer(hit)) return;

                float now = Time.unscaledTime;
                int id = target.GetInstanceID();
                if (id == lastTarget && now - lastHit < PerTargetGap) return;
                count = now - lastHit <= Window ? count + 1 : 1;
                lastHit = now;
                lastTarget = id;

                if (Effects && count >= 2)
                {
                    int tier = Mathf.Min(count / 3 + 1, Colors.Length - 1);
                    Vfx.Burst(hit.contactPoint, Colors[tier], tier);
                    Vfx.Label(hit.contactPoint, "x" + count + "  " + Ranks[tier], Colors[tier], tier);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BladeCombo] " + e);
            }
        }

        static bool FromPlayer(CollisionInstance hit)
        {
            CollisionHandler handler = hit.damageStruct.damager != null
                ? hit.damageStruct.damager.collisionHandler : null;
            if (handler == null && hit.sourceColliderGroup != null)
                handler = hit.sourceColliderGroup.collisionHandler;

            if (handler != null && handler.item != null)
            {
                RagdollHand hand = handler.item.lastHandler; // held or thrown
                return hand != null && hand.creature != null && hand.creature.isPlayer;
            }
            if (handler != null && handler.ragdollPart != null) // fists and kicks
            {
                Creature owner = handler.ragdollPart.ragdoll.creature;
                return owner != null && owner.isPlayer;
            }
            return hit.casterHand != null && hit.casterHand.mana != null
                && hit.casterHand.mana.creature.isPlayer;
        }
    }
}
