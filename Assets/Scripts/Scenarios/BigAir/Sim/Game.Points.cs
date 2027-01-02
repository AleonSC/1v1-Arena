using UnityEngine;

namespace Bmx.Sim
{
    /// <summary>What it's all worth.</summary>
    public sealed partial class Game
    {
        /// <summary>Everything done since the wheels last touched something.</summary>
        void Tricks(int p, bool sloppy)
        {
            ref var r = ref R[p];
            float k = sloppy ? 0.5f : 1f;
            bool gold = r.From == Hot && Hot != Spot.None;
            // Nearly there is there
            if (r.Trick == Trick.Bars && r.TrickAt >= Rules.Barspin * Rules.TrickSlack) r.Barspins++;
            if (r.Trick == Trick.Whip && r.TrickAt >= Rules.Tailwhip * Rules.TrickSlack) r.Whips++;

            int halves = Mathf.Abs(Mathf.RoundToInt(r.Spin / 180f)), flips = Mathf.RoundToInt(r.Flip / 360f), over = Mathf.Abs(flips);
            if (over > 0)
            {
                var kind = over > 1 ? Kind.DoubleFlip : flips > 0 ? Kind.Backflip : Kind.Frontflip;
                Add(p, kind, Rules.Backflip * over * (1f + 0.35f * (over - 1)) * k, gold, 0, flips);
            }
            if (halves > 0)
            {
                var kind = (Kind)((int)Kind.Spin180 + Mathf.Min(halves, 5) - 1);
                Add(p, kind, Rules.HalfTurn * halves * (1f + 0.2f * (halves - 1)) * k, gold, halves);
            }
            if (r.Whips > 0) Add(p, Kind.Whip, Rules.Whip * r.Whips * (1f + 0.25f * (r.Whips - 1)) * k, gold, r.Whips);
            if (r.Barspins > 0) Add(p, Kind.Bars, Rules.Bars * r.Barspins * k, gold, r.Barspins);
            if (r.Supers > 0f) Add(p, Kind.Super, (Rules.Super + Rules.SuperSecond * r.Supers) * k, gold);
            // Height alone is worth something, but only along with a trick
            if (r.AirTime > Rules.AirFrom && (over | halves | r.Whips | r.Barspins) + (r.Supers > 0f ? 1 : 0) > 0) Add(p, Kind.Air, Rules.AirSecond * r.AirTime * k, gold);
        }

        /// <summary>How much of its points a trick is still worth to this rider: the last eight count against it.</summary>
        public static float Fresh(in Rider r, Kind kind)
        {
            int n = 0;
            for (int i = 0; i < 4; i++) { if ((r.OldA >> (5 * i) & 31) == (int)kind) n++; if ((r.OldB >> (5 * i) & 31) == (int)kind) n++; }
            return Mathf.Max(Rules.Stalest, 1f / (1f + Rules.Stale * n));
        }

        void Add(int p, Kind kind, float points, bool gold, int turns = 0, int flips = 0)
        {
            if (Over) return;
            ref var r = ref R[p];
            points *= gold ? Rules.Hot : 1f;
            if (kind != Kind.Air)
            {
                points *= Fresh(r, kind);
                r.OldB = (r.OldB << 5 | r.OldA >> 15 & 31) & 0xFFFFF;
                r.OldA = (r.OldA << 5 | (int)kind) & 0xFFFFF;
                int bit = 1 << (int)kind;
                if ((r.Kinds & bit) == 0) { r.Kinds |= bit; r.Times = Mathf.Min(Rules.MostTimes, r.Times + 1); }
            }
            int whole = Mathf.Max(10, Mathf.RoundToInt(points / 10f) * 10);
            r.Pot += whole;
            Say(Happening.Trick, p, whole, kind, gold, turns, flips);
        }

        void Bank(int p)
        {
            if (Over) return;
            ref var r = ref R[p];
            int got = r.Worth;
            r.Score += got;
            r.Best = Mathf.Max(r.Best, got);
            Clear(ref r);
            Say(Happening.Bank, p, got);
        }

        static void Clear(ref Rider r) { r.Pot = 0f; r.Times = 0; r.Kinds = 0; r.Linking = false; r.LinkLeft = 0f; }
    }
}
