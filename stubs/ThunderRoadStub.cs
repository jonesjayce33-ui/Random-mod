// Compile-time declarations only. Never ship the DLL built from this: the game supplies the real ThunderRoad.dll.
using System.Collections.Generic;
using UnityEngine;

namespace ThunderRoad
{
    public enum Side { Right = 0, Left = 1 }
    public enum EventTime { OnStart = 0, OnEnd = 1 }
    public class ThunderBehaviour : MonoBehaviour { }
    public abstract class ThunderEntity : ThunderBehaviour { }
    public class CollisionInstance { public Vector3 impactVelocity; public Vector3 contactPoint; }
    public class PhysicBody { public Rigidbody rigidBody; }
    public class RagdollPart : ThunderBehaviour
    {
        [System.Flags]
        public enum Type
        {
            Head = 1 << 0, Neck = 1 << 1, Torso = 1 << 2, LeftArm = 1 << 3, RightArm = 1 << 4, LeftHand = 1 << 5,
            RightHand = 1 << 6, LeftLeg = 1 << 7, RightLeg = 1 << 8, LeftFoot = 1 << 9, RightFoot = 1 << 10,
            LeftWing = 1 << 11, RightWing = 1 << 12, Tail = 1 << 13,
        }
        public Type type;
        public PhysicBody physicBody;
    }
    public class RagdollHand : RagdollPart { }
    public class Ragdoll : ThunderBehaviour
    {
        public enum State { Inert = 0, Destabilized = 1, Frozen = 2, Standing = 3, Kinematic = 4, NoPhysic = 5, Disabled = 6 }
        public bool isGrabbed, isTkGrabbed;
        public List<RagdollPart> parts;
        public void SetState(State newState) { }
    }
    public class Creature : ThunderEntity
    {
        public static List<Creature> allActive;
        public bool isPlayer, isKilled, loaded;
        public Animator animator;
        public Ragdoll ragdoll;
        public RagdollHand handLeft;
        public RagdollHand handRight;
        public delegate void DamageEvent(CollisionInstance collisionInstance, EventTime eventTime);
        public event DamageEvent OnDamageEvent;
        public void Damage(float amount) { }
    }
    public class Player : ThunderBehaviour { public static Player local; public Creature creature; }
    public class PlayerControl : ThunderBehaviour
    {
        public class Hand { public bool gripPressed, usePressed; public void HapticShort(float intensity, bool oneFrameCooldown = false) { } }
        public static Hand GetHand(Side side) => null;
    }
    public abstract class ThunderScript
    {
        public virtual void ScriptEnable() { }
        public virtual void ScriptDisable() { }
        public virtual void ScriptUpdate() { }
        public virtual void ScriptFixedUpdate() { }
    }
}
