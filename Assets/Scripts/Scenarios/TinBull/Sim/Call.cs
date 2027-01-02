using Foresight;
using UnityEngine;

namespace Bull.Sim
{
    /// <summary>What the bull can ask of whoever sits on it.</summary>
    public enum Kind { Tap, Hold, Mash, Lean, Row, Spin, Dont }

    /// <summary>What a player has in their hands, held. Four keys, four arrows, how far they lean, and where a mouse or a stick that goes round is.</summary>
    public struct Stick
    {
        /// <summary>The keys, by number: E, Left Shift, Space and F. On a gamepad X, LT, A and RT.</summary>
        public const int E = 0, Shift = 1, Space = 2, F = 3, Keys = 4;
        /// <summary>A bit for every key, and one for every arrow: up, right, down, left.</summary>
        public int Held, Arrows;
        public float Lean;
        /// <summary>It goes round, and this is where it is now, in degrees.</summary>
        public bool Goes;
        public float Round;

        /// <summary>What counts even if it was only tapped.</summary>
        public const long Taps = 0xFF;

        public bool Key(int k) => (Held >> k & 1) != 0;

        void Go(ref Press p)
        {
            p.Do(ref Held, Keys); p.Do(ref Arrows, 4);
            p.Do(ref Lean, -1f, 1f, 5);
            p.Do(ref Goes); p.Turn(ref Round, 7);
        }
        public long Pack() { var p = Press.Packing(); var s = this; s.Go(ref p); return p.All; }
        public static Stick Unpack(long all) { var p = Press.Unpacking(all); var s = new Stick(); s.Go(ref p); return s; }

        public void Sync(Tape t)
        {
            int all = (int)Pack();
            t.Do(ref all);
            this = Unpack(all);
        }
    }

    /// <summary>One call: what is asked, and how it is going. All of them are played in Play.</summary>
    public struct Call
    {
        /// <summary>What Play says.</summary>
        public const int Missed = -1, Going = 0, Good = 1, Perfect = 2;

        public Kind Kind;
        /// <summary>Which key it is about, and one more that has to be held all the time, or -1.</summary>
        public int Key, Also;
        /// <summary>How long it has been there, and how long it stays. For a tap: until the ring is closed.</summary>
        public float T, Lasts;
        /// <summary>How many presses, arrows or times round; how far it has come, 0 to 1.</summary>
        public float Need, Done;
        /// <summary>Where the red or the gold begins, or its middle, and how wide it is. Also how early a tap may be.</summary>
        public float Mark, Wide;
        /// <summary>The needle, and how hard the bull pulls at it.</summary>
        public float Needle, Pull;
        /// <summary>Two bits for every arrow: up, right, down, left. How many are done.</summary>
        public int Arrows, Step;
        /// <summary>1: against the clock, -1: with it.</summary>
        public int Way;
        /// <summary>The key is, or was, down; so is the other one, and for how long it hasn't been.</summary>
        public bool Down, Has;
        public float Loose;
        /// <summary>How long since a wrong arrow.</summary>
        public float Wrong;

        public bool On => Lasts > 0f;
        public int Arrow(int i) => Arrows >> i * 2 & 3;
        /// <summary>The middle of the gold, now.</summary>
        public float Gold => Mathf.Clamp(Mark + 0.34f * Mathf.Sin(T * 1.5f * Way), -0.8f, 0.8f);
        /// <summary>For a tap: how far the ring still is, 1 to 0.</summary>
        public float Ring => 1f - T / Lasts;

        public static Call New(Kind kind, bool two, float hard, Dice dice)
        {
            float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            var c = new Call { Kind = kind, Also = -1, Way = dice.Next(2) * 2 - 1 };
            switch (kind)
            {
                case Kind.Tap:
                    c.Key = new[] { Stick.E, Stick.Space, Stick.F }[dice.Next(3)];
                    c.Lasts = Rules.At(Rules.TapClose, hard) * Any(0.88f, 1.16f); c.Wide = Rules.At(Rules.TapWide, hard);
                    break;
                case Kind.Hold:
                    c.Key = dice.Next(3); // not F: that finger is needed for something else soon
                    c.Lasts = Rules.At(Rules.HoldFill, hard); c.Wide = Rules.At(Rules.HoldRed, hard); c.Mark = Any(0.5f, 0.97f - c.Wide);
                    break;
                case Kind.Mash:
                    c.Key = new[] { Stick.Space, Stick.E, Stick.F }[two ? 0 : dice.Next(3)];
                    c.Need = Mathf.Round(Rules.At(Rules.MashNeed, hard)); c.Lasts = Rules.At(Rules.MashLasts, hard);
                    break;
                case Kind.Lean:
                    c.Lasts = Rules.LeanLasts; c.Wide = Rules.At(Rules.LeanGold, hard); c.Pull = Rules.At(Rules.LeanPull, hard); c.Mark = Any(0.15f, 0.45f) * c.Way;
                    break;
                case Kind.Row:
                    c.Need = Mathf.Round(Rules.At(Rules.RowNeed, hard)); c.Lasts = 0.5f + c.Need * Rules.At(Rules.RowEach, hard);
                    for (int i = 0, last = -1; i < c.Need; i++) { int a = dice.Next(4); if (a == last && dice.Next(3) > 0) a = (a + 1 + dice.Next(3)) % 4; c.Arrows |= a << i * 2; last = a; }
                    break;
                case Kind.Spin:
                    c.Need = Rules.At(Rules.SpinNeed, hard); c.Lasts = Rules.At(Rules.SpinLasts, hard);
                    break;
                case Kind.Dont:
                    c.Key = dice.Next(Stick.Keys); c.Lasts = Rules.DontLasts;
                    break;
            }
            if (!two) return c;
            // Something the other hand can do meanwhile
            c.Also = kind == Kind.Mash || dice.Next(2) == 0 ? Stick.Shift : Stick.Space;
            c.Lasts += Rules.AlsoMore;
            return c;
        }

        /// <summary>One step of it. slipped: that was a wrong arrow.</summary>
        public int Play(in Stick now, in Stick was, out bool slipped)
        {
            const float dt = Rules.Frame;
            slipped = false;
            if (Kind == Kind.Hold && !Down) { if ((Loose += dt) > Rules.HoldStart) return Missed; } else T += dt;
            Wrong = Mathf.Max(0f, Wrong - dt);
            bool deaf = (Kind == Kind.Hold ? Loose : T) < Rules.Deaf;
            int pressed = now.Held & ~was.Held;
            bool mine = (pressed >> Key & 1) != 0;
            if (Also >= 0)
            {
                if (now.Key(Also)) { Has = true; Loose = 0f; }
                else if ((Loose += dt) > (Has ? Rules.AlsoSlack : Rules.AlsoStart)) return Missed;
            }
            switch (Kind)
            {
                case Kind.Tap:
                {
                    float off = Mathf.Abs(T - Lasts);
                    if (pressed != 0 && !deaf) return mine && off <= Wide ? off <= Rules.TapPerfect ? Perfect : Good : Missed;
                    return T > Lasts + Wide ? Missed : Going;
                }
                case Kind.Hold:
                    if (!Down) { Down = mine; return Going; }
                    Done += dt / Lasts;
                    if (Done > Mark + Wide) return Missed;
                    if (now.Key(Key)) return Going;
                    return Done < Mark ? Missed : Mathf.Abs(Done - Mark - Wide * 0.5f) < Wide * 0.2f ? Perfect : Good;
                case Kind.Mash:
                    Done = Mathf.Max(0f, Done - Rules.MashLeak * dt) + (mine ? 1f / Need : 0f);
                    if (Done >= 0.999f) return T < Lasts * 0.6f ? Perfect : Good;
                    break;
                case Kind.Lean:
                    Needle = Mathf.Clamp(Needle + (now.Lean * Rules.LeanPush + Pull * Mathf.Sin(T * 2.6f + Mark * 9f)) * dt, -1f, 1f);
                    if (Mathf.Abs(Needle - Gold) < Wide) Done += dt / Rules.LeanFor;
                    if (Done >= 1f) return T < Rules.LeanFor * 1.4f ? Perfect : Good;
                    break;
                case Kind.Row:
                {
                    int arrows = now.Arrows & ~was.Arrows, wanted = 1 << Arrow(Step);
                    if (arrows == 0) break;
                    if ((arrows & wanted) != 0) { Step++; Done = Step / Need; Wrong = 0f; if (Step >= Need) return T < Lasts * 0.5f ? Perfect : Good; }
                    else if (!deaf) { slipped = true; Wrong = 0.35f; }
                    break;
                }
                case Kind.Spin:
                    if (now.Goes && was.Goes)
                    {
                        float by = Mathf.DeltaAngle(was.Round, now.Round) * Way;
                        if (Mathf.Abs(by) < 130f) Done = Mathf.Max(0f, Done + by / 360f / Need);
                    }
                    if (Done >= 1f) return T < Lasts * 0.6f ? Perfect : Good;
                    break;
                case Kind.Dont:
                    if (mine && !deaf) return Missed;
                    return T >= Lasts ? Good : Going;
            }
            return T >= Lasts ? Missed : Going;
        }

        public void Sync(Tape t)
        {
            int all = (int)Kind | Key << 3 | Also + 1 << 5 | (Way > 0 ? 1 : 0) << 8 | (Down ? 1 : 0) << 9 | (Has ? 1 : 0) << 10 | Step << 11;
            t.Do(ref all);
            Kind = (Kind)Mathf.Min(all & 7, (int)Kind.Dont); Key = all >> 3 & 3; Also = Mathf.Min(all >> 5 & 7, Stick.Keys) - 1; Way = (all >> 8 & 1) * 2 - 1; Down = (all >> 9 & 1) != 0; Has = (all >> 10 & 1) != 0; Step = Mathf.Min(all >> 11 & 7, 7);
            t.Do(ref Arrows);
            t.Do(ref T); t.Do(ref Lasts); t.Do(ref Need); t.Do(ref Done); t.Do(ref Mark); t.Do(ref Wide); t.Do(ref Needle); t.Do(ref Pull); t.Do(ref Loose); t.Do(ref Wrong);
        }
    }
}
