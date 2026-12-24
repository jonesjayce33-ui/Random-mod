using System.Collections.Generic;
using ThunderRoad;
using UnityEngine;

namespace BladeCombo
{
    // What happens to an enemy after a hit: stagger, knockdown, juggle, bounce and finishers.
    public class Combat
    {
        const float BounceHang = 1.2f, BounceSpeed = 4.8f, SpikeSpeed = 7f;
        const float SlamFall = 3f;      // fall speed needed to bounce
        const float AirHeight = 0.5f, GroundHeight = 0.25f, DownHeight = 0.8f;

        class State
        {
            public float hangStart, hangEnd;  // gravity is cancelled between these
            public float armedUntil;          // a slam in progress bounces until this time
            public float fall;                // recent peak fall speed
            public float nextAction;          // no new launch or bounce before this time
            public float nextStateChange;
            public Vector3? launch;           // velocity to apply on the next physics step
        }

        readonly Dictionary<Creature, State> states = new Dictionary<Creature, State>();

        State Get(Creature c)
        {
            if (!states.TryGetValue(c, out State s)) states[c] = s = new State();
            return s;
        }

        public void Clear() { states.Clear(); Unstun(true); }

        class Held { public Animator animator; public float speed, until; }
        readonly List<Held> held = new List<Held>();

        // Brief hit stun: the enemy's animation almost stops for a moment.
        void Stun(Creature c)
        {
            if (!Config.Stagger) return;
            foreach (Animator a in c.GetComponentsInChildren<Animator>())
            {
                Held h = held.Find(x => x.animator == a);
                if (h == null) { h = new Held { animator = a, speed = a.speed }; held.Add(h); }
                h.until = Time.time + 0.35f;
                a.speed = h.speed * 0.15f;
            }
        }

        void Unstun(bool all)
        {
            for (int i = held.Count - 1; i >= 0; i--)
            {
                if (!all && Time.time < held[i].until) continue;
                if (held[i].animator != null) held[i].animator.speed = held[i].speed;
                held.RemoveAt(i);
            }
        }

        public static bool Airborne(Creature c)
        {
            return c.ragdoll != null && Heights(c, out float low, out _) && low > AirHeight;
        }

        public void Hit(Creature c, Creature player, Dir dir, Finisher finisher)
        {
            if (c == null || !c.loaded || c.ragdoll == null || !Heights(c, out float low, out float high)) return;
            float now = Time.time;
            State s = Get(c);
            if (finisher == Finisher.None && s.nextAction > now) return;
            s.nextAction = now + 0.25f;
            if (!c.isKilled) Stun(c);

            Vector3 away = c.ragdoll.transform.position - player.transform.position;
            away.y = 0f;
            away.Normalize();

            if (finisher != Finisher.None) { Finish(c, s, away, finisher); return; }

            if (low > AirHeight)
            {
                if (!Config.Juggle) return;
                Destabilize(c);
                if (dir == Dir.Down) Spike(s);
                else
                {
                    s.hangStart = now;
                    s.hangEnd = now + Config.HangTime;
                    s.armedUntil = 0f;
                    s.launch = Vector3.up * 0.5f;
                }
            }
            else if (high < DownHeight)
            {
                if (!Config.Bounce) return;
                Destabilize(c);
                Bounce(s, now);
                Vfx.Slam(floor);
            }
            else if (dir == Dir.Up && Config.Juggle)
            {
                Launch(c, Config.LaunchStrength);
                Vfx.Burst(c.ragdoll.transform.position + Vector3.up, new Color(1f, 0.8f, 0.2f), 4);
            }
            else if (Config.Knockdown)
            {
                Destabilize(c);
                if (dir == Dir.Down) s.armedUntil = now + 2f;
                s.launch = away * Config.Knockback + (dir == Dir.Down ? Vector3.down * 3f : Vector3.up * 1.5f);
            }
        }

        void Spike(State s)
        {
            s.hangEnd = 0f;
            s.armedUntil = Time.time + 2f;
            s.launch = Vector3.down * SpikeSpeed;
        }

        void Finish(Creature c, State s, Vector3 away, Finisher finisher)
        {
            Destabilize(c);
            float power = Config.FinisherKnockback;
            s.hangEnd = 0f;
            s.armedUntil = 0f;
            if (finisher == Finisher.RisingDragon) Launch(c, Config.LaunchStrength * 1.4f);
            else if (finisher == Finisher.Meteor) { Spike(s); s.launch = Vector3.down * power + away; }
            else if (finisher == Finisher.CycloneKick) s.launch = away * power + Vector3.up * (power * 0.5f);
            else s.launch = away * power + Vector3.up * 2f;

            Vfx.Finish(c.ragdoll.transform.position + Vector3.up, finisher);
            if (Config.FinisherDamage > 0f && !c.isKilled) Damage(c, Config.FinisherDamage);
        }

        static void Damage(Creature c, float amount)
        {
            try { c.Damage(amount); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        // Throws an enemy up to hang in the air.
        public void Launch(Creature c, float speed)
        {
            State s = Get(c);
            Destabilize(c);
            s.launch = Vector3.up * speed;
            s.armedUntil = 0f;
            s.hangStart = Time.time + speed / 9.81f;
            s.hangEnd = s.hangStart + Config.HangTime;
        }

        public void FixedUpdate()
        {
            float now = Time.time;
            if (Creature.allActive == null) return;

            Unstun(false);

            // A telekinesis grab arms the bounce, including for a short time after you let go.
            foreach (Creature c in Creature.allActive)
                if (c != null && !c.isPlayer && c.loaded && c.ragdoll != null && c.ragdoll.isTkGrabbed)
                {
                    State s = Get(c);
                    s.armedUntil = now + 2f;
                    s.hangEnd = 0f;
                }

            var gone = new List<Creature>();
            foreach (var pair in states)
            {
                Creature c = pair.Key;
                State s = pair.Value;
                if (c == null || !Creature.allActive.Contains(c)) { gone.Add(c); continue; }
                if (c.ragdoll == null || !c.loaded || c.ragdoll.isGrabbed) continue;

                if (s.launch.HasValue)
                {
                    SetVelocity(c, s.launch.Value);
                    s.launch = null;
                    s.fall = 0f;
                    continue;
                }

                if (now >= s.armedUntil && now >= s.hangEnd) { s.fall = 0f; continue; }

                float speed = VerticalSpeed(c);
                s.fall = Mathf.Max(s.fall * 0.92f, -speed);

                if (Config.Bounce && !c.isKilled && now >= s.nextAction && now < s.armedUntil && s.fall >= SlamFall && Heights(c, out float low, out _) && low < GroundHeight)
                {
                    s.nextAction = now + 0.4f;
                    Bounce(s, now);
                    Vfx.Slam(floor);
                }
                else if (now >= s.hangStart && now < s.hangEnd)
                {
                    Float(c);
                }
            }
            foreach (Creature c in gone) states.Remove(c);
        }

        static void Bounce(State s, float now)
        {
            s.launch = Vector3.up * BounceSpeed;
            s.armedUntil = 0f;
            s.hangStart = now + BounceSpeed / 9.81f; // start floating at the top
            s.hangEnd = s.hangStart + BounceHang;
        }

        // Changing the ragdoll state over and over is risky, so do it at most once a second.
        void Destabilize(Creature c)
        {
            State s = Get(c);
            if (c.isKilled || Time.time < s.nextStateChange) return;
            s.nextStateChange = Time.time + 1f;
            c.ragdoll.SetState(Ragdoll.State.Destabilized);
        }

        static IEnumerable<Rigidbody> Bodies(Creature c)
        {
            foreach (RagdollPart part in c.ragdoll.parts)
            {
                Rigidbody body = part != null && part.physicBody != null ? part.physicBody.rigidBody : null;
                if (body != null && !body.isKinematic) yield return body;
            }
        }

        static void SetVelocity(Creature c, Vector3 velocity)
        {
            foreach (Rigidbody body in Bodies(c)) body.velocity = velocity;
        }

        static float VerticalSpeed(Creature c)
        {
            float sum = 0f;
            int count = 0;
            foreach (Rigidbody body in Bodies(c)) { sum += body.velocity.y; count++; }
            return count > 0 ? sum / count : 0f;
        }

        // Cancels gravity and slows drifting so the enemy stays put.
        static void Float(Creature c)
        {
            foreach (Rigidbody body in Bodies(c))
            {
                if (body.useGravity) body.AddForce(-Physics.gravity, ForceMode.Acceleration);
                body.velocity *= 0.92f;
            }
        }

        static Vector3 floor; // under the last creature measured

        // Height of the lowest and highest body parts above the floor.
        static bool Heights(Creature c, out float low, out float high)
        {
            float min = float.MaxValue, max = float.MinValue;
            Vector3 lowest = Vector3.zero;
            foreach (RagdollPart part in c.ragdoll.parts)
            {
                if (part == null) continue;
                Vector3 p = part.transform.position;
                if (p.y < min) { min = p.y; lowest = p; }
                max = Mathf.Max(max, p.y);
            }
            low = high = 0f;
            if (min > max) return false;

            float ground = float.MinValue;
            foreach (RaycastHit hit in Physics.RaycastAll(lowest + Vector3.up * 0.3f, Vector3.down, 30f))
                if (hit.collider != null && !hit.collider.isTrigger && hit.collider.attachedRigidbody == null && hit.normal.y > 0.5f)
                    ground = Mathf.Max(ground, hit.point.y);
            if (ground == float.MinValue) return false;

            floor = new Vector3(lowest.x, ground, lowest.z);
            low = min - ground;
            high = max - ground;
            return true;
        }
    }
}
