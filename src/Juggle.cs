using System.Collections.Generic;
using ThunderRoad;
using UnityEngine;

namespace BladeCombo
{
    // Air juggling: hang on airborne hits, spike on downward hits, bounce off the ground after a slam.
    public class Juggle
    {
        const float HangTime = 3f;      // after an airborne hit
        const float BounceHang = 1.2f;  // extra float at the top of a bounce
        const float BounceSpeed = 4.8f; // upward, about 1.2 m high
        const float SpikeSpeed = 7f;
        const float HandDownSpeed = 2f; // how fast your hand must move down to count as a slam
        const float SlamFall = 3f;      // fall speed needed to bounce
        const float AirHeight = 0.5f, GroundHeight = 0.25f, DownHeight = 0.8f;

        class State
        {
            public float hangStart, hangEnd;  // gravity is cancelled between these
            public float armedUntil;          // a slam in progress bounces until this time
            public float fall;                // recent peak fall speed
            public Vector3? launch;           // velocity to apply on the next physics step
        }

        readonly Dictionary<Creature, State> states = new Dictionary<Creature, State>();

        State Get(Creature c)
        {
            if (!states.TryGetValue(c, out State s)) states[c] = s = new State();
            return s;
        }

        public void Clear() { states.Clear(); }

        public void Hit(Creature c, Creature player)
        {
            if (c.ragdoll == null || !Heights(c, out float low, out float high)) return;
            float now = Time.time;
            bool downward = MovingDown(player.handLeft) || MovingDown(player.handRight);

            if (low > AirHeight)
            {
                State s = Get(c);
                Destabilize(c);
                if (downward)
                {
                    s.hangEnd = 0f;
                    s.armedUntil = now + 2f;
                    s.launch = Vector3.down * SpikeSpeed;
                }
                else
                {
                    s.hangStart = now;
                    s.hangEnd = now + HangTime;
                    s.armedUntil = 0f;
                    s.launch = Vector3.up * 0.5f;
                }
            }
            else if (high < DownHeight)
            {
                Destabilize(c);
                Bounce(Get(c), now); // hit while lying on the ground
            }
            else if (downward)
            {
                Get(c).armedUntil = now + 2f; // knocked down from standing
            }
        }

        public void FixedUpdate()
        {
            float now = Time.time;
            if (Creature.allActive == null) return;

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
                if (c.ragdoll == null || c.ragdoll.isGrabbed) continue;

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

                if (now < s.armedUntil && s.fall >= SlamFall && Heights(c, out float low, out _) && low < GroundHeight)
                {
                    Destabilize(c);
                    Bounce(s, now);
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

        static void Destabilize(Creature c)
        {
            if (!c.isKilled) c.ragdoll.SetState(Ragdoll.State.Destabilized);
        }

        static bool MovingDown(RagdollHand hand)
        {
            Rigidbody body = hand != null && hand.physicBody != null ? hand.physicBody.rigidBody : null;
            return body != null && body.velocity.y < -HandDownSpeed;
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

            low = min - ground;
            high = max - ground;
            return true;
        }
    }
}
