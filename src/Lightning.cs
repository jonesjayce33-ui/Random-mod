using System;
using ThunderRoad;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BladeCombo
{
    // Raise a hand above your head and squeeze grip + trigger to strike the enemy you are looking at.
    public class Lightning
    {
        const float Cooldown = 4f, Range = 15f, Damage = 30f;

        bool rightWas, leftWas;
        float nextStrike;
        AudioClip thunder;

        public void Update(Creature player, Juggle juggle)
        {
            bool right = Pressed(player.handRight, Side.Right, ref rightWas);
            bool left = Pressed(player.handLeft, Side.Left, ref leftWas);
            if (!right && !left || Time.time < nextStrike) return;

            Creature target = LookedAt();
            if (target == null) return;
            nextStrike = Time.time + Cooldown;

            Vector3 point = Chest(target);
            Vfx.Bolt(point, (right ? player.handRight : player.handLeft).transform.position);
            PlayerControl.GetHand(right ? Side.Right : Side.Left)?.HapticShort(1f);

            // Each step is separate so one failing does not stop the others.
            try { PlayThunder(point); } catch (Exception e) { Debug.LogException(e); }
            try { juggle.Launch(target); } catch (Exception e) { Debug.LogException(e); }
            try { Hurt(target); } catch (Exception e) { Debug.LogException(e); }
        }

        static void Hurt(Creature target) { target.Damage(Damage); }

        static bool Pressed(RagdollHand hand, Side side, ref bool was)
        {
            var input = PlayerControl.GetHand(side);
            bool now = input != null && input.gripPressed && input.usePressed;
            bool just = now && !was;
            was = now;
            Camera head = Camera.main;
            return just && hand != null && head != null && hand.transform.position.y > head.transform.position.y + 0.1f;
        }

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
