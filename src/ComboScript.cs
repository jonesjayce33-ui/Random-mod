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

        readonly Dictionary<Creature, Creature.DamageEvent> hooked = new Dictionary<Creature, Creature.DamageEvent>();
        readonly Dictionary<Creature, float> lastHit = new Dictionary<Creature, float>();
        readonly Juggle juggle = new Juggle();
        readonly Lightning lightning = new Lightning();
        readonly Aura rightAura = new Aura(), leftAura = new Aura();
        bool abilityBroken;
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
            if (!abilityBroken)
            {
                try { UpdateHands(); }
                catch (Exception e) { abilityBroken = true; Debug.LogException(e); }
            }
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

        void UpdateHands()
        {
            Creature player = Player.local != null ? Player.local.creature : null;
            if (player == null || !player.loaded) return;
            if (Time.unscaledTime - comboTime > Window) count = 0;
            rightAura.Show(player.handRight != null ? player.handRight.transform : null, count);
            leftAura.Show(player.handLeft != null ? player.handLeft.transform : null, count);
            lightning.Update(player, juggle);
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
            rightAura.Destroy();
            leftAura.Destroy();
            count = 0;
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
                if (!juggle.hands.Swinging(player, hit.contactPoint)) return;

                float now = Time.unscaledTime;
                if (lastHit.TryGetValue(target, out float previous) && now - previous < Gap) return;
                lastHit[target] = now;
                juggle.Queue(target, hit.contactPoint);
                count = now - comboTime <= Window ? count + 1 : 1;
                comboTime = now;

                if (count < 2) return;
                int tier = Mathf.Min(count / 3 + 1, 4);
                Vfx.Burst(hit.contactPoint, Vfx.ComboColor(count), tier);
                Vfx.Number(hit.contactPoint, count, Vfx.ComboColor(count), tier);
            }
            catch (Exception e) { Debug.LogException(e); }
        }
    }
}
