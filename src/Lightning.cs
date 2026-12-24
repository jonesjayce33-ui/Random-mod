using System;
using ThunderRoad;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BladeCombo
{
    // With the lightning spell selected, hold that hand above your head, then pull it down to strike.
    public class Lightning
    {
        const float Cooldown = 2f, Range = 15f;
        const float HoldTime = 0.5f, PullTime = 0.8f;

        class Gesture
        {
            public readonly LightningSpell spell = new LightningSpell();
            public float raisedSince = -1f, readyUntil;
            public bool buzzed;
        }

        readonly Gesture right = new Gesture(), left = new Gesture();
        float nextStrike;
        AudioClip thunder;

        public void Update(Creature player, Combat combat)
        {
            if (Pulled(player.handRight, Side.Right, right)) Strike(player.handRight, Side.Right, combat);
            if (Pulled(player.handLeft, Side.Left, left)) Strike(player.handLeft, Side.Left, combat);
        }

        // True on the moment a hand that was held up gets pulled down.
        bool Pulled(RagdollHand hand, Side side, Gesture g)
        {
            Camera head = Camera.main;
            if (hand == null || head == null) return false;
            float height = hand.transform.position.y - head.transform.position.y;

            if (height > 0.1f)
            {
                if (g.raisedSince < 0f) g.raisedSince = Time.time;
                if (Time.time - g.raisedSince >= HoldTime && g.spell.IsSelected(hand))
                {
                    g.readyUntil = Time.time + PullTime;
                    if (!g.buzzed) PlayerControl.GetHand(side)?.HapticShort(0.5f);
                    g.buzzed = true;
                }
                return false;
            }

            g.raisedSince = -1f;
            g.buzzed = false;
            if (Time.time >= g.readyUntil || height > -0.25f) return false;
            g.readyUntil = 0f;
            return true;
        }

        void Strike(RagdollHand hand, Side side, Combat combat)
        {
            if (Time.time < nextStrike) return;

            Creature target = LookedAt();
            if (target == null) return;
            nextStrike = Time.time + Cooldown;

            Debug.Log("[BladeCombo] strike: start");
            Vector3 point = Chest(target);
            Vfx.Bolt(point, hand.transform.position);
            PlayerControl.GetHand(side)?.HapticShort(1f);

            Debug.Log("[BladeCombo] strike: sound");
            // Each step is separate so one failing does not stop the others.
            try { PlayThunder(point); } catch (Exception e) { Debug.LogException(e); }
            Debug.Log("[BladeCombo] strike: throw");
            try { combat.LaunchToward(target, Camera.main.transform.position); } catch (Exception e) { Debug.LogException(e); }
            Debug.Log("[BladeCombo] strike: damage");
            try { Hurt(target); } catch (Exception e) { Debug.LogException(e); }
            Debug.Log("[BladeCombo] strike: done");
        }

        static void Hurt(Creature target) { target.Damage(Config.LightningDamage); }

        static Vector3 Chest(Creature c)
        {
            Vector3 sum = Vector3.zero;
            int n = 0;
            foreach (RagdollPart part in c.ragdoll.parts)
                if (part != null) { sum += part.transform.position; n++; }
            return n > 0 ? sum / n : c.transform.position;
        }

        static Creature LookedAt()
        {
            Camera head = Camera.main;
            if (head == null || Creature.allActive == null) return null;
            Creature best = null;
            float bestDot = 0.7f; // roughly within 45 degrees of where you look, sideways
            Vector3 forward = head.transform.forward;
            forward.y = 0f;
            foreach (Creature c in Creature.allActive)
            {
                if (c == null || c.isPlayer || c.isKilled || !c.loaded || c.ragdoll == null) continue;
                Vector3 to = c.transform.position - head.transform.position;
                to.y = 0f;
                if (to.magnitude > Range) continue;
                float dot = Vector3.Dot(forward.normalized, to.normalized);
                if (dot > bestDot) { bestDot = dot; best = c; }
            }
            return best;
        }

        // Thunder is generated in code: a sharp crack followed by a low rumble.
        void PlayThunder(Vector3 position)
        {
            if (thunder == null)
            {
                const int rate = 22050;
                var data = new float[rate * 3 / 2];
                var random = new System.Random(7);
                float low = 0f;
                for (int i = 0; i < data.Length; i++)
                {
                    float t = i / (float)rate;
                    float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                    low += (noise - low) * 0.04f;
                    data[i] = Mathf.Clamp(noise * Mathf.Exp(-t * 14f) + low * 3f * Mathf.Exp(-t * 2.5f), -1f, 1f);
                }
                thunder = AudioClip.Create("BladeComboThunder", data.Length, 1, rate, false);
                thunder.SetData(data, 0);
            }
            AudioSource.PlayClipAtPoint(thunder, position, 1f);
        }
    }
}
