// Compile-time declarations only. Never ship the DLL built from this: the game supplies the real ThunderRoad.dll.
using System.Collections.Generic;
using UnityEngine;

namespace ThunderRoad
{
    public enum EventTime { OnStart = 0, OnEnd = 1 }
    public class ThunderBehaviour : MonoBehaviour { }
    public abstract class ThunderEntity : ThunderBehaviour { }
    public class CollisionInstance { public Vector3 impactVelocity; public Vector3 contactPoint; }
    public class Creature : ThunderEntity
    {
        public static List<Creature> allActive;
        public bool isPlayer, isKilled, loaded;
        public delegate void DamageEvent(CollisionInstance collisionInstance, EventTime eventTime);
        public event DamageEvent OnDamageEvent;
    }
    public class Player : ThunderBehaviour { public static Player local; public Creature creature; }
    public abstract class ThunderScript
    {
        public virtual void ScriptEnable() { }
        public virtual void ScriptDisable() { }
        public virtual void ScriptUpdate() { }
    }
}
