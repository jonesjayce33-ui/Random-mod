using System.Collections.Generic;

namespace BladeCombo
{
    // Pure combo logic with no game or Unity types, so it can be tested on its own.
    public enum Limb { LeftHand, RightHand, LeftFoot, RightFoot, LeftWeapon, RightWeapon }
    public enum Dir { Forward, Up, Down, Side }
    public enum Finisher { None, RisingDragon, CycloneKick, Flurry, Breaker, Meteor, Haymaker, AxeKick, DragonTail }
    public enum Difficulty { Easy, Normal, Hard }

    public class ComboEngine
    {
        struct Strike { public Limb limb; public Dir dir; }

        readonly List<Strike> chain = new List<Strike>();
        readonly List<Strike> recent = new List<Strike>(); // for freshness, survives finishers
        float lastTime = -100f;
        Finisher lastFinisher = Finisher.None;

        public float Window = 3f;
        public Difficulty Difficulty = Difficulty.Normal;
        public int Count { get; private set; }
        // 1 for a move not used lately, lower the more often it was just used.
        public float Freshness { get; private set; }

        public float EffectiveWindow
        {
            get { return Window * (Difficulty == Difficulty.Easy ? 1.5f : Difficulty == Difficulty.Hard ? 0.7f : 1f); }
        }

        public void Reset() { Count = 0; chain.Clear(); recent.Clear(); lastTime = -100f; lastFinisher = Finisher.None; Freshness = 1f; }

        public void Expire(float now) { if (Count > 0 && now - lastTime > EffectiveWindow) Reset(); }

        public static bool IsKick(Limb l) { return l == Limb.LeftFoot || l == Limb.RightFoot; }
        static bool IsLeft(Limb l) { return l == Limb.LeftHand || l == Limb.LeftFoot || l == Limb.LeftWeapon; }

        public Finisher Register(Limb limb, Dir dir, float now, bool airborne)
        {
            Expire(now);
            lastTime = now;

            float fresh = 1f;
            foreach (Strike s in recent)
                if (s.limb == limb && s.dir == dir) fresh -= 0.2f;
            Freshness = fresh < 0.4f ? 0.4f : fresh;
            recent.Add(new Strike { limb = limb, dir = dir });
            if (recent.Count > 4) recent.RemoveAt(0);

            // Repeating the exact same move earns nothing (and breaks the chain on Hard).
            bool repeat = chain.Count > 0 && chain[chain.Count - 1].limb == limb && chain[chain.Count - 1].dir == dir;
            if (repeat && Difficulty != Difficulty.Easy)
            {
                if (Difficulty == Difficulty.Hard) { Count = 1; chain.RemoveRange(0, chain.Count - 1); }
                return Finisher.None;
            }

            Count++;
            chain.Add(new Strike { limb = limb, dir = dir });
            if (chain.Count > 6) chain.RemoveAt(0);

            Finisher result = Match(airborne);
            if (result == Finisher.None) return result;
            chain.Clear(); // the count carries on, the sequence starts over
            // The same finisher twice running is stale.
            if (result == lastFinisher && Difficulty != Difficulty.Easy) return Finisher.None;
            lastFinisher = result;
            return result;
        }

        Strike Back(int n) { return chain[chain.Count - 1 - n]; }
        bool Kick(int n) { return IsKick(Back(n).limb); }

        Finisher Match(bool airborne)
        {
            int n = chain.Count;
            if (n >= 3 && airborne && Back(0).dir == Dir.Down) return Finisher.Meteor;
            if (n >= 3 && Kick(0) && !Kick(1) && !Kick(2)) return Back(0).dir == Dir.Down ? Finisher.AxeKick : Finisher.CycloneKick;
            if (n >= 3 && Kick(0) && !Kick(1) && Kick(2)) return Finisher.DragonTail;
            if (n >= 3 && !Kick(0) && !Kick(1) && !Kick(2))
            {
                if (Back(0).dir == Dir.Up) return Finisher.RisingDragon;
                if (Back(0).dir == Dir.Side && IsLeft(Back(1).limb) != IsLeft(Back(2).limb)) return Finisher.Haymaker;
            }
            if (n >= 2 && Kick(0) && Kick(1)) return Finisher.Breaker;
            if (n >= 4)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (Kick(i)) return Finisher.None;
                    if (i > 0 && IsLeft(Back(i).limb) == IsLeft(Back(i - 1).limb)) return Finisher.None;
                }
                return Finisher.Flurry;
            }
            return Finisher.None;
        }
    }
}
