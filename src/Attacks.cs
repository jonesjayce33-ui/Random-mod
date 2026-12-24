using System;
using System.Reflection;
using ThunderRoad;
using UnityEngine;

namespace BladeCombo
{
    // Tracks how the player's hands and feet move, and works out which one landed a hit.
    public class Attacks
    {
        const int Samples = 16; // about a fifth of a second

        class Track
        {
            public Transform part;
            public Vector3 last;
            public bool hasLast;
            public readonly Vector3[] speeds = new Vector3[Samples];
        }

        readonly Track[] tracks = { new Track(), new Track(), new Track(), new Track() };
        Creature owner;
        int next, logged;

        public void Sample(Creature player)
        {
            if (player != owner || tracks[0].part == null) Bind(player);
            float dt = Time.fixedDeltaTime;
            foreach (Track t in tracks)
            {
                if (t.part == null) continue;
                // Measured relative to the body, so walking does not count as a swing.
                Vector3 position = t.part.position - player.transform.position;
                t.speeds[next] = t.hasLast && dt > 0f ? (position - t.last) / dt : Vector3.zero;
                if (t.speeds[next].sqrMagnitude > 900f) t.speeds[next] = Vector3.zero; // teleport
                t.last = position;
                t.hasLast = true;
            }
            next = (next + 1) % Samples;
        }

        void Bind(Creature player)
        {
            owner = player;
            foreach (Track t in tracks) { t.part = null; t.hasLast = false; }
            tracks[0].part = player.handLeft != null ? player.handLeft.transform : null;
            tracks[1].part = player.handRight != null ? player.handRight.transform : null;
            if (player.ragdoll == null) return;
            foreach (RagdollPart part in player.ragdoll.parts)
            {
                if (part == null) continue;
                if (part.type == RagdollPart.Type.LeftFoot) tracks[2].part = part.transform;
                if (part.type == RagdollPart.Type.RightFoot) tracks[3].part = part.transform;
            }
        }

        Vector3 Peak(int limb)
        {
            Vector3 best = Vector3.zero;
            foreach (Vector3 v in tracks[limb].speeds)
                if (v.sqrMagnitude > best.sqrMagnitude) best = v;
            return best;
        }

        // Returns false for hits that are not the player's (floor impacts, other enemies, magic).
        public bool Identify(CollisionInstance hit, Vector3 point, out Limb limb, out Dir dir, out Vector3 swing)
        {
            swing = Vector3.zero;
            limb = Limb.RightHand;
            dir = Dir.Forward;
            if (owner == null) return false;
            int index = -1;
            bool weapon = false;

            object group = Read(hit, "sourceColliderGroup");
            object handler = Read(group, "collisionHandler");
            object item = Read(handler, "item");
            object bodyPart = Read(handler, "ragdollPart");

            if (item as UnityEngine.Object != null)
            {
                object hand = Read(item, "lastHandler");
                if (hand != null)
                {
                    if (!IsPlayer(Read(hand, "creature"))) return false;
                    index = ReferenceEquals(hand, owner.handLeft) ? 0 : 1;
                    weapon = true;
                }
            }
            else if (bodyPart as RagdollPart != null)
            {
                var part = (RagdollPart)bodyPart;
                if (!IsPlayer(Read(Read(part, "ragdoll"), "creature"))) return false;
                string type = part.type.ToString();
                index = type.StartsWith("Left") ? 0 : 1;
                if (type.EndsWith("Leg") || type.EndsWith("Foot")) index += 2;
            }

            // Source unknown: take the moving hand or foot that is right at the point of impact.
            if (index < 0)
            {
                float best = 0.6f;
                for (int i = 0; i < 4; i++)
                {
                    if (tracks[i].part == null || Peak(i).magnitude < 1.2f) continue;
                    float distance = (tracks[i].part.position - point).magnitude;
                    if (distance < best) { best = distance; index = i; }
                }
                if (index < 0) return false;
                weapon = index < 2 && best > 0.3f;
            }

            limb = weapon ? (index == 0 ? Limb.LeftWeapon : Limb.RightWeapon) : (Limb)index;
            swing = Peak(index);
            dir = Direction(swing);
            if (logged++ < 20) Debug.Log("[BladeCombo] hit: " + limb + " " + dir);
            return true;
        }

        static Dir Direction(Vector3 v)
        {
            float flat = new Vector2(v.x, v.z).magnitude;
            if (v.y > 1.5f && v.y > flat * 0.7f) return Dir.Up;
            if (v.y < -1.5f && -v.y > flat * 0.7f) return Dir.Down;
            Camera head = Camera.main;
            if (head == null) return Dir.Forward;
            float side = Mathf.Abs(Vector3.Dot(v, head.transform.right));
            float forward = Mathf.Abs(Vector3.Dot(v, head.transform.forward));
            return side > forward ? Dir.Side : Dir.Forward;
        }

        static bool IsPlayer(object creature)
        {
            var c = creature as Creature;
            return c != null && c.isPlayer;
        }

        // Reads a field or property by name, so a difference in the game's code cannot break the mod.
        static object Read(object target, string name)
        {
            if (target == null) return null;
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
                for (Type type = target.GetType(); type != null; type = type.BaseType)
                {
                    FieldInfo field = type.GetField(name, flags);
                    if (field != null) return field.GetValue(target);
                    PropertyInfo property = type.GetProperty(name, flags);
                    if (property != null) return property.GetValue(target);
                }
            }
            catch (Exception e) { Debug.LogException(e); }
            return null;
        }
    }
}
