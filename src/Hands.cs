using ThunderRoad;
using UnityEngine;

namespace BladeCombo
{
    // A hand slows the moment it connects, so remember how it moved just before.
    public class Hands
    {
        const int Samples = 16; // about a fifth of a second of physics steps

        readonly Vector3[] right = new Vector3[Samples], left = new Vector3[Samples];
        int next;

        public void Sample(Creature player)
        {
            right[next] = Velocity(player.handRight);
            left[next] = Velocity(player.handLeft);
            next = (next + 1) % Samples;
        }

        static Vector3 Velocity(RagdollHand hand)
        {
            Rigidbody body = hand != null && hand.physicBody != null ? hand.physicBody.rigidBody : null;
            return body != null ? body.velocity : Vector3.zero;
        }

        // True if a hand near the hit was moving fast just now.
        public bool Swinging(Creature player, Vector3 point)
        {
            return Near(player.handRight, point) && Fastest(right) > 1f
                || Near(player.handLeft, point) && Fastest(left) > 1f;
        }

        static bool Near(RagdollHand hand, Vector3 point)
        {
            return hand != null && (hand.transform.position - point).magnitude < 1.8f;
        }

        static float Fastest(Vector3[] history)
        {
            float best = 0f;
            foreach (Vector3 v in history) best = Mathf.Max(best, v.magnitude);
            return best;
        }

        // Strongest recent up (positive) or down (negative) movement of the hand closest to the hit.
        public float SwingY(Creature player, Vector3 point)
        {
            bool useRight = player.handLeft == null || player.handRight != null &&
                (player.handRight.transform.position - point).sqrMagnitude <= (player.handLeft.transform.position - point).sqrMagnitude;
            float best = 0f;
            foreach (Vector3 v in useRight ? right : left)
                if (Mathf.Abs(v.y) > Mathf.Abs(best)) best = v.y;
            return best;
        }
    }
}
