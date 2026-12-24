using System;
using System.Collections.Generic;
using ThunderRoad;
using UnityEngine;

namespace BladeCombo
{
    // Chain hits to build a combo. Higher tiers give bigger, hotter effects.
    public class ComboScript : ThunderScript
    {
        const float Window = 3f;     // seconds to land the next hit
        const float MinSpeed = 1.5f; // ignore light touches
        const float Reach = 2.5f;    // hits farther from you are not counted as yours
        const float Gap = 0.25f;     // stops one swing counting twice

        static readonly Color[] Colors =
        {
            Color.white, new Color(0.2f, 0.8f, 1f), new Color(0.7f, 0.3f, 1f),
            new Color(1f, 0.45f, 0.05f), new Color(1f, 0.05f, 0.05f)
        };

        readonly Dictionary<Creature, Creature.DamageEvent> hooked = new Dictionary<Creature, Creature.DamageEvent>();
        readonly Dictionary<Creature, float> lastHit = new Dictionary<Creature, float>();
        readonly Juggle juggle = new Juggle();
        int count;
        float comboTime, nextScan;
        bool broken, juggleBroken;

        public override void ScriptEnable()
        {
            base.ScriptEnable();
            Debug.Log("[BladeCombo] loaded");
        }

        public override void ScriptDisable()
        {
            try { Unhook(); }
            catch (Exception e) { Debug.LogException(e); }
            base.ScriptDisable();
        }

        public override void ScriptUpdate()
        {
            base.ScriptUpdate();
            if (broken || Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 0.5f;
            try { Scan(); }
            catch (Exception e) { broken = true; Debug.LogException(e); }
        }

        public override void ScriptFixedUpdate()
        {
            base.ScriptFixedUpdate();
            if (juggleBroken) return;
            try { juggle.FixedUpdate(); }
            catch (Exception e) { juggleBroken = true; Debug.LogException(e); }
        }

        // Listens to every creature, including the player, as they appear.
        void Scan()
        {
            if (Creature.allActive == null) return;
            foreach (Creature creature in Creature.allActive)
            {
                if (creature == null || !creature.loaded || hooked.ContainsKey(creature)) continue;
                Creature target = creature;
                Creature.DamageEvent handler = (hit, time) => OnHit(target, hit, time);
                creature.OnDamageEvent += handler;
                hooked[creature] = handler;
            }

            // Forget creatures that despawned or were recycled.
            var gone = new List<Creature>();
            foreach (Creature creature in hooked.Keys)
                if (creature == null || !Creature.allActive.Contains(creature)) gone.Add(creature);
            foreach (Creature creature in gone)
            {
                if (creature != null) creature.OnDamageEvent -= hooked[creature];
                hooked.Remove(creature);
                lastHit.Remove(creature);
            }
        }

        void Unhook()
        {
            foreach (var pair in hooked)
                if (pair.Key != null) pair.Key.OnDamageEvent -= pair.Value;
            hooked.Clear();
            lastHit.Clear();
            juggle.Clear();
            count = 0;
        }

        static bool Swinging(RagdollHand hand, Vector3 point)
        {
            Rigidbody body = hand != null && hand.physicBody != null ? hand.physicBody.rigidBody : null;
            return body != null && body.velocity.magnitude > 1f && (hand.transform.position - point).magnitude < 1.8f;
        }

        void OnHit(Creature target, CollisionInstance hit, EventTime time)
        {
            if (time != EventTime.OnEnd || hit == null) return;
            try
            {
                if (hit.impactVelocity.magnitude < MinSpeed) return;

                // Getting hit breaks the combo.
                if (target.isPlayer) { count = 0; return; }

                Creature player = Player.local != null ? Player.local.creature : null;
                if (player == null) return;
                Vector3 offset = hit.contactPoint - player.transform.position;
                offset.y = 0f; // launched enemies are high up, so only count distance along the floor
                if (offset.magnitude > Reach) return;
                // The floor hurting an enemy also counts as damage. Only a swinging hand is your hit.
                if (!Swinging(player.handLeft, hit.contactPoint) && !Swinging(player.handRight, hit.contactPoint)) return;

                float now = Time.unscaledTime;
                if (lastHit.TryGetValue(target, out float previous) && now - previous < Gap) return;
                lastHit[target] = now;
                juggle.Queue(target, hit.contactPoint);
                count = now - comboTime <= Window ? count + 1 : 1;
                comboTime = now;

                if (count < 2) return;
                int tier = Mathf.Min(count / 3 + 1, Colors.Length - 1);
                Vfx.Burst(hit.contactPoint, Colors[tier], tier);
                Vfx.Number(hit.contactPoint, count, Colors[tier], tier);
            }
            catch (Exception e) { Debug.LogException(e); }
        }
    }
}
