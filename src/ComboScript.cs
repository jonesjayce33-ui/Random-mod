using System;
using System.Collections.Generic;
using ThunderRoad;
using UnityEngine;

namespace BladeCombo
{
    // Entry point: listens for hits, runs the combo rules and drives the effects.
    public class ComboScript : ThunderScript
    {
        readonly Dictionary<Creature, Creature.DamageEvent> hooked = new Dictionary<Creature, Creature.DamageEvent>();
        readonly Dictionary<Creature, float> lastHit = new Dictionary<Creature, float>();
        struct Queued { public Creature target; public Vector3 point; public Limb limb; public Dir dir; public Vector3 swing; }
        readonly List<Queued> queue = new List<Queued>();

        readonly ComboEngine engine = new ComboEngine();
        readonly Attacks attacks = new Attacks();
        readonly Combat combat = new Combat();
        readonly Lightning lightning = new Lightning();
        readonly Aura rightAura = new Aura(), leftAura = new Aura();
        float nextScan, nextConfig;
        readonly List<Creature> gone = new List<Creature>();
        bool scanBroken, handsBroken, physicsBroken;

        public override void ScriptEnable()
        {
            base.ScriptEnable();
            Config.Load();
            Debug.Log("[BladeCombo] 2.0.0 loaded");
            try { Api.Check(); }
            catch (Exception e) { Debug.LogException(e); }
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
            float now = Time.unscaledTime;
            if (now >= nextConfig) { nextConfig = now + 5f; Config.Load(); }

            if (!handsBroken)
            {
                try { UpdateHands(); }
                catch (Exception e) { handsBroken = true; Debug.LogException(e); }
            }

            if (scanBroken || now < nextScan) return;
            nextScan = now + 0.5f;
            try { Scan(); }
            catch (Exception e) { scanBroken = true; Debug.LogException(e); }
        }

        public override void ScriptFixedUpdate()
        {
            base.ScriptFixedUpdate();
            if (physicsBroken) return;
            try
            {
                Creature player = Player.local != null ? Player.local.creature : null;
                if (player != null && player.loaded)
                {
                    attacks.Sample(player);
                    // Hits are handled here, outside the game's damage callback.
                    foreach (Queued q in queue) Handle(q, player);
                }
                queue.Clear();
                combat.FixedUpdate();
            }
            catch (Exception e) { physicsBroken = true; Debug.LogException(e); }
        }

        void Handle(Queued q, Creature player)
        {
            Creature target = q.target;
            if (target == null || !target.loaded) return;
            float now = Time.unscaledTime;
            if (lastHit.TryGetValue(target, out float previous) && now - previous < 0.25f) return;
            Limb limb = q.limb;
            Dir dir = q.dir;
            if (!Config.WeaponsCount && (limb == Limb.LeftWeapon || limb == Limb.RightWeapon)) return;
            lastHit[target] = now;

            engine.Window = Config.ComboWindow;
            engine.Difficulty = Config.Difficulty;
            Finisher finisher = engine.Register(limb, dir, now, Combat.Airborne(target));
            if (!Config.Finishers) finisher = Finisher.None;
            int count = engine.Count;

            combat.Hit(target, player, dir, q.swing, finisher, count, engine.Freshness);
            Feedback(q.point, limb, count, finisher);
        }

        void Feedback(Vector3 point, Limb limb, int count, Finisher finisher)
        {
            int tier = Mathf.Min(count / 3 + 1, 4);
            Color color = Vfx.ComboColor(count);
            if (Config.Sparks) Vfx.Burst(point, color, tier);
            if (Config.ComboNumber && count >= 2) Vfx.Number(point, count, color, tier);

            bool big = finisher != Finisher.None;
            if (big && Config.ScreenFlash) Vfx.ViewFlash(color, Config.ScreenShake);
            if (big && Config.ImpactSound) Vfx.Thud(point);
            if (!Config.Haptics) return;
            float strength = Config.HapticStrength;
            if (strength <= 0f) return;
            bool left = limb == Limb.LeftHand || limb == Limb.LeftFoot || limb == Limb.LeftWeapon;
            PlayerControl.GetHand(left ? Side.Left : Side.Right)?.HapticShort(Mathf.Min((big ? 1f : Mathf.Min(0.3f + count * 0.07f, 0.8f)) * strength, 1f));
            if (big) PlayerControl.GetHand(left ? Side.Right : Side.Left)?.HapticShort(Mathf.Min(strength, 1f));
        }

        void UpdateHands()
        {
            Creature player = Player.local != null ? Player.local.creature : null;
            if (player == null || !player.loaded) return;
            engine.Expire(Time.unscaledTime);
            int count = Config.HandAura ? engine.Count : 0;
            rightAura.Show(player.handRight != null ? player.handRight.transform : null, count);
            leftAura.Show(player.handLeft != null ? player.handLeft.transform : null, count);
            if (Config.Lightning) lightning.Update(player, combat);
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
            gone.Clear();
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
            queue.Clear();
            combat.Clear();
            rightAura.Destroy();
            leftAura.Destroy();
            engine.Reset();
        }

        void OnHit(Creature target, CollisionInstance hit, EventTime time)
        {
            // Both phases are accepted so a killing blow still counts; Handle() drops the duplicate.
            if (hit == null) return;
            try
            {
                if (hit.impactVelocity.magnitude < 1f) return;
                // Getting hit breaks the combo.
                if (target.isPlayer) { engine.Reset(); return; }
                // Read the hit now: the game may reuse this object later.
                Vector3 point = hit.contactPoint;
                if (queue.Count < 8 && attacks.Identify(hit, point, out Limb limb, out Dir dir, out Vector3 swing))
                    queue.Add(new Queued { target = target, point = point, limb = limb, dir = dir, swing = swing });
            }
            catch (Exception e) { Debug.LogException(e); }
        }
    }
}
