using System.Collections.Generic;
using ThunderRoad;
using UnityEngine;

namespace BladeCombo
{
    // What happens to an enemy after a hit: stagger, knockdown, juggle, bounce and finishers.
    public class Combat
    {
        const float BounceHang = 1.2f, SpikeSpeed = 7f;
        const float SlamFall = 3f;      // fall speed needed to bounce
        const float AirHeight = 0.5f, GroundHeight = 0.25f, DownHeight = 0.8f;

        class State
        {
            public float hangStart, hangEnd;  // gravity is cancelled between these
            public float armedUntil;          // a slam in progress bounces until this time
            public float fall;                // recent peak fall speed
            public float nextAction;          // no new launch or bounce before this time
            public float nextStateChange;
            public float holdUntil;           // no standing up before this time
            public bool held;
            public Vector3? launch;           // velocity to apply on the next physics step
            public float bounceAt;            // lightning: earliest time to bounce towards the player (0 = none)
            public Vector3 bounceTo;
            public bool wasDown;               // lightning hit an enemy already on the ground
        }

        readonly Dictionary<Creature, State> states = new Dictionary<Creature, State>();

        State Get(Creature c)
        {
            if (!states.TryGetValue(c, out State s)) states[c] = s = new State();
            return s;
        }

        public void Clear()
        {
            foreach (var pair in states)
                if (pair.Value.held) Api.HoldDown(pair.Key, this, false);
            states.Clear();
            Unstun(true);
        }

        class Held { public Animator animator; public float speed, until; }
        readonly List<Held> held = new List<Held>();

        // Brief hit stun: the enemy's animation almost stops, and each new hit extends it.
        void Stun(Creature c)
        {
            Animator a = c.animator;
            if (!Config.Stagger || a == null) return;
            Held h = null;
            for (int i = 0; i < held.Count; i++) if (held[i].animator == a) h = held[i];
            if (h == null) { h = new Held { animator = a, speed = a.speed }; held.Add(h); }
            h.until = Time.time + Config.StaggerTime;
            a.speed = h.speed * 0.15f;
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

        public void Hit(Creature c, Creature player, Dir dir, Vector3 swing, Finisher finisher, int count, float freshness)
        {
            if (c == null || !c.loaded || c.ragdoll == null || !Heights(c, out float low, out float high)) return;
            float now = Time.time;
            State s = Get(c);
            // A floating enemy stays up through any number of hits; only a downward hit slams them.
            bool airborne = low > AirHeight || (now < s.hangEnd && low > GroundHeight);
            if (airborne && Config.Juggle && dir != Dir.Down) finisher = Finisher.None;
            if (finisher == Finisher.None && s.nextAction > now) return;
            s.bounceAt = 0f;
            s.nextAction = now + 0.25f;
            if (!c.isKilled) Stun(c);

            Vector3 away = c.ragdoll.transform.position - player.transform.position;
            away.y = 0f;
            away.Normalize();
            // Sideways hits send the enemy the way you swung.
            swing.y = 0f;
            if (dir == Dir.Side) { swing.Normalize(); away = swing + away * 0.5f; away.Normalize(); }

            if (finisher != Finisher.None) { Debug.Log("[BladeCombo] finisher: " + finisher); Finish(c, s, away, finisher); return; }

            // Fresh moves and long combos hit harder.
            float scale = Mathf.Lerp(0.6f, 1f, freshness) * Mathf.Min(1f + count * 0.03f, 1.3f);

            if (airborne)
            {
                if (!Config.Juggle) return;
                Destabilize(c);
                if (dir == Dir.Down) Spike(s);
                else
                {
                    s.hangStart = now;
                    s.hangEnd = now + Config.HangTime;
                    s.armedUntil = 0f;
                    s.launch = Vector3.up * 0.5f + away * 0.3f;
                }
            }
            else if (high < DownHeight)
            {
                return; // already on the ground: no slam or bounce from a hit
            }
            else if (dir == Dir.Up && Config.Juggle && count >= Config.KnockdownAtHit)
            {
                Launch(c, Config.LaunchStrength);
                Vfx.Burst(c.ragdoll.transform.position + Vector3.up, new Color(1f, 0.8f, 0.2f), 4);
            }
            else if (Config.Knockdown && count >= Config.KnockdownAtHit)
            {
                Destabilize(c);
                if (dir == Dir.Down) s.armedUntil = now + 2f;
                s.launch = away * (Config.Knockback * scale) + (dir == Dir.Down ? Vector3.down * 3f : Vector3.up * 1.5f);
            }
            else if (Config.Stagger && !c.isKilled)
            {
                Api.Push(c, away, count >= 2 ? 2 : 1); // still standing: flinch so the chain continues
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
            else if (finisher == Finisher.AxeKick) { Spike(s); s.launch = Vector3.down * power + away * 2f; }
            else if (finisher == Finisher.Haymaker) s.launch = away * (power * 1.2f) + Vector3.up * 1f;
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
            s.holdUntil = Mathf.Max(s.holdUntil, Time.time + speed / 9.81f + Config.HangTime + Config.RecoveryDelay);
            s.armedUntil = 0f;
            s.hangStart = Time.time + speed / 9.81f;
            s.hangEnd = s.hangStart + Config.HangTime;
        }

        // Lightning: slams the enemy into the ground, then bounces them towards the player.
        public void LaunchToward(Creature c, Vector3 target)
        {
            State s = Get(c);
            Destabilize(c);
            s.wasDown = Heights(c, out _, out float high) && high < DownHeight;
            s.launch = s.wasDown ? (Vector3?)null : Vector3.down * SpikeSpeed;
            s.hangStart = s.hangEnd = 0f;
            s.armedUntil = 0f;
            s.bounceTo = target;
            s.bounceAt = s.wasDown ? Time.time : Time.time + 0.3f;
        }

        // Arcs the enemy to just in front of the player.
        void BounceToward(Creature c, State s)
        {
            Vector3 to = s.bounceTo - c.ragdoll.transform.position;
            to.y = 0f;
            float up = Config.BounceStrength;
            float air = Mathf.Max(2f * up / 9.81f, 0.5f); // seconds until it lands
            float distance = Mathf.Max(to.magnitude - 1.5f, 0f);
            s.launch = to.normalized * (distance / air) + Vector3.up * up;
            s.bounceAt = 0f;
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

            gone.Clear();
            foreach (var pair in states)
            {
                Creature c = pair.Key;
                State s = pair.Value;
                if (c == null || !Creature.allActive.Contains(c)) { gone.Add(c); continue; }
                if (s.held && (c.isKilled || now >= s.holdUntil)) { Api.HoldDown(c, this, false); s.held = false; }
                if (c.ragdoll == null || !c.loaded || c.ragdoll.isGrabbed) continue;

                // Bounce once they reach the floor, or after a second if the floor is not found.
                if (s.bounceAt > 0f && now >= s.bounceAt && !s.launch.HasValue)
                {
                    bool found = Heights(c, out float height, out _);
                    if (s.wasDown || (found && height < 0.35f) || now >= s.bounceAt + 1f)
                    {
                        Debug.Log("[BladeCombo] lightning bounce");
                        BounceToward(c, s);
                        if (found && !s.wasDown) Vfx.Slam(floor);
                    }
                }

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
            foreach (Creature c in gone)
            {
                if (states[c].held) Api.HoldDown(c, this, false);
                states.Remove(c);
            }
        }

        static void Bounce(State s, float now)
        {
            float speed = Config.BounceStrength;
            s.launch = Vector3.up * speed;
            s.armedUntil = 0f;
            s.hangStart = now + speed / 9.81f; // start floating at the top
            s.hangEnd = s.hangStart + BounceHang;
        }

        // Changing the ragdoll state over and over is risky, so do it at most once a second.
        void Destabilize(Creature c)
        {
            State s = Get(c);
            if (c.isKilled) return;
            s.holdUntil = Mathf.Max(s.holdUntil, Time.time + Config.RecoveryDelay);
            if (!s.held && Config.RecoveryDelay > 0f) s.held = Api.HoldDown(c, this, true);
            if (Time.time < s.nextStateChange) return;
            s.nextStateChange = Time.time + 1f;
            c.ragdoll.SetState(Ragdoll.State.Destabilized);
        }

        static readonly List<Rigidbody> bodies = new List<Rigidbody>(32);
        static readonly RaycastHit[] hits = new RaycastHit[16];
        readonly List<Creature> gone = new List<Creature>();

        static List<Rigidbody> Bodies(Creature c)
        {
            bodies.Clear();
            foreach (RagdollPart part in c.ragdoll.parts)
            {
                Rigidbody body = part != null && part.physicBody != null ? part.physicBody.rigidBody : null;
                if (body != null && !body.isKinematic) bodies.Add(body);
            }
            return bodies;
        }

        static void SetVelocity(Creature c, Vector3 velocity)
        {
            foreach (Rigidbody body in Bodies(c)) body.velocity = velocity;
        }

        static float VerticalSpeed(Creature c)
        {
            float sum = 0f;
            var list = Bodies(c);
            foreach (Rigidbody body in list) sum += body.velocity.y;
            return list.Count > 0 ? sum / list.Count : 0f;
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
            int found = Physics.RaycastNonAlloc(lowest + Vector3.up * 0.3f, Vector3.down, hits, 30f);
            for (int i = 0; i < found; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.collider != null && !hit.collider.isTrigger && hit.collider.attachedRigidbody == null && hit.normal.y > 0.5f)
                    ground = Mathf.Max(ground, hit.point.y);
            }
            if (ground == float.MinValue) return false;

            floor = new Vector3(lowest.x, ground, lowest.z);
            low = min - ground;
            high = max - ground;
            return true;
        }
    }
}
