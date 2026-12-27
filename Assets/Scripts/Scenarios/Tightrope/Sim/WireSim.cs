using UnityEngine;

namespace Wire.Sim
{
    /// <summary>
    /// The game itself: two people on one rope, each with a stick. There are no scene objects in here; Tightrope.cs steps it
    /// 60 times a second, and TightropeView shows it.
    /// </summary>
    public sealed class WireSim
    {
        public readonly Walker[] Walkers = { new Walker(), new Walker() };
        public float Time, Clock = Rules.Seconds;
        /// <summary>0 while it goes on, 1 or 2 for who won, 3 for a draw.</summary>
        public int Outcome;
        /// <summary>The wind, towards +x if it's more than 0. In degrees per second, per second.</summary>
        public float Wind;

        /// <summary>The latest things that happened: number n is at [n % Kept].</summary>
        public const int Kept = 16;
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        readonly System.Random dice;
        readonly float phaseA, phaseB, phaseC;
        bool gale;

        public WireSim(int seed)
        {
            dice = new System.Random(seed);
            phaseA = Range(0f, 6.28f); phaseB = Range(0f, 6.28f); phaseC = Range(0f, 6.28f);
        }

        float Range(float a, float b) => a + (b - a) * (float)dice.NextDouble();

        /// <summary>Which way a player looks along z. It's also which way along x their right is.</summary>
        public static int Way(int who) => who == 0 ? 1 : -1;
        /// <summary>Where a player stands, along z.</summary>
        public float Spot(int who) => Way(who) * (Walkers[who].Along - Rules.Length * 0.5f);
        public float Gap => Rules.Length - Walkers[0].Along - Walkers[1].Along;

        void Tell(Happening kind, int who, int side = 0) => Moments[MomentCount++ % Kept] = new Moment { Kind = kind, Who = who, Side = side };

        public void Step(Pad one, Pad two, float dt)
        {
            Time += dt;
            if (Outcome == 0) Clock = Mathf.Max(0f, Clock - dt);
            Breathe(dt);
            Act(0, one, dt); Act(1, two, dt);
            Strike();
            for (int i = 0; i < 2; i++) Balance(i, dt);
            Move(dt);
            Judge();
        }

        /// <summary>A breeze that comes and goes, and grows into a gale.</summary>
        void Breathe(float dt)
        {
            float grown = Mathf.Clamp01((Time - Rules.GaleFrom) / (Rules.Seconds - Rules.GaleFrom));
            float gust = 0.55f * Mathf.Sin(Time * 0.83f + phaseA) + 0.3f * Mathf.Sin(Time * 1.71f + phaseB) + 0.25f * Mathf.Sin(Time * 0.37f + phaseC);
            Wind = gust * Mathf.Lerp(Rules.Breeze, Rules.Gale, grown);
            if (gale || Time < Rules.GaleFrom || Outcome != 0) return;
            gale = true;
            Tell(Happening.Gust, 0);
        }

        void Act(int who, Pad pad, float dt)
        {
            var w = Walkers[who];
            w.Hurt += dt; w.Jarred += dt;
            if (!w.Up) { w.Fallen += dt; return; }
            bool over = Outcome != 0;
            w.Effort = over ? 0f : Mathf.Clamp(pad.Move.x, -1f, 1f);

            Shield(w, pad, over, dt);

            float shaky = Mathf.InverseLerp(Rules.Stuck, Rules.Unsteady, Mathf.Abs(w.Lean));
            float go = over ? 0f : Mathf.Clamp(pad.Move.y, -1f, 1f);
            float want = go * (go > 0f ? Rules.Walk : Rules.Back) * shaky * (w.Guard != 0 ? Rules.GuardWalk : 1f);
            if (Mathf.Abs(go) < 0.1f && w.Hurt > 0.3f)
            {
                // Both feet on the rope: on to the nearest step.
                float off = Mathf.Round(w.Along / Rules.Pace) * Rules.Pace - w.Along;
                want = Mathf.Clamp(off * 9f, -Rules.Back, Rules.Back);
            }
            w.Speed = Mathf.MoveTowards(w.Speed, want, Rules.Quickness * dt);

            w.NextLeft -= dt;
            if (!over && pad.Left != pad.Right) { w.Next = pad.Left ? -1 : 1; w.NextLeft = Rules.Early; }
            if (w.Side != 0)
            {
                w.Swing += dt;
                if (w.Blow != Blow.Coming) w.Since += dt;
                if (w.Stopped ? w.Since >= Rules.ClashTime : w.Swing >= Rules.SwingTime) w.Side = 0;
            }
            if (w.Side != 0 || w.Next == 0 || w.NextLeft < 0f) return;
            w.Side = w.Next; w.Next = 0;
            w.Swing = w.Since = 0f;
            w.Blow = Blow.Coming;
            Tell(Happening.Swing, who, w.Side * Way(who));
        }

        /// <summary>Holds the stick up on the side that is asked for, unless it's busy swinging.</summary>
        static void Shield(Walker w, Pad pad, bool over, float dt)
        {
            // With both held, the last one pressed counts.
            if (pad.BlockLeft != pad.BlockRight) w.Asked = pad.BlockLeft ? -1 : 1;
            else if (!pad.BlockLeft) w.Asked = 0;
            else if (w.HeldLeft != w.HeldRight) w.Asked = w.HeldLeft ? 1 : -1;
            else if (w.Asked == 0) w.Asked = 1;
            w.HeldLeft = pad.BlockLeft; w.HeldRight = pad.BlockRight;

            int side = over || w.Side != 0 ? 0 : w.Asked;
            if (w.Raised <= 0f) w.Guard = side; // it has to come down before it goes up on the other side
            w.Raised = Mathf.MoveTowards(w.Raised, side != 0 && side == w.Guard ? 1f : 0f, dt / Rules.GuardUp);
            if (w.Raised <= 0f) w.Guard = side;
        }

        void Strike()
        {
            // Whichever began first lands first.
            int first = Walkers[1].Swing > Walkers[0].Swing ? 1 : 0;
            Land(first); Land(1 - first);
        }

        void Land(int who)
        {
            Walker w = Walkers[who], rival = Walkers[1 - who];
            if (!w.Up || !w.Live || w.Swing < Rules.Cross) return;
            float gap = Gap;
            int side = w.Side * Way(who); // of the rope
            if (rival.Up && rival.Live && rival.Side * Way(1 - who) == side && rival.Swing >= Rules.ClashFrom && gap <= Rules.ClashReach)
            {
                w.Blow = rival.Blow = Blow.Clash;
                w.Since = rival.Since = 0f;
                Tell(Happening.Clash, who, side);
                return;
            }
            if (Outcome == 0 && rival.Up && rival.Blocks && rival.Guard * Way(1 - who) == side && gap <= Rules.Reach)
            {
                // It rocks whoever swung as much as a miss does, and hardly bothers the other.
                w.Blow = Blow.Blocked;
                w.Since = rival.Jarred = 0f;
                w.Tilt += w.Side * Rules.MissSway * (1f + Mathf.Abs(w.Lean) / 18f);
                rival.Tilt += w.Side * Push() * Rules.GuardLeaks;
                rival.Speed = Mathf.Min(rival.Speed, 0f) - Rules.Shove * Rules.GuardLeaks;
                Tell(Happening.Block, 1 - who, side);
                return;
            }
            if (w.Swing < Rules.Contact) return;
            w.Since = 0f;
            bool hit = rival.Up && Outcome == 0 && gap <= Rules.Reach;
            w.Blow = hit ? Blow.Hit : Blow.Miss;
            // Already off balance, it takes more out of you.
            w.Tilt += w.Side * (hit ? Rules.SwingSway : Rules.MissSway) * (1f + Mathf.Abs(w.Lean) / 18f);
            if (!hit) { Tell(Happening.Whiff, who, side); return; }
            // Struck on one side, tipped to the other. The two face each other, so that is the side that the striker swung at.
            rival.Tilt += w.Side * Push();
            rival.Speed = Mathf.Min(rival.Speed, 0f) - Rules.Shove;
            rival.Hurt = 0f;
            rival.HurtSide = -w.Side;
            Tell(Happening.Hit, 1 - who, side);
        }

        /// <summary>How hard a hit tips someone by now.</summary>
        float Push() => Mathf.Lerp(Rules.LatePush, Rules.Push, Clock / Rules.Seconds) * Range(0.94f, 1.06f);

        void Balance(int who, float dt)
        {
            var w = Walkers[who];
            if (!w.Up) return;
            float lean = Mathf.Abs(w.Lean);
            if (Outcome != 0)
            {
                // It's over: whoever is still up stays up.
                w.Tilt = Mathf.Lerp(w.Tilt, -w.Lean * 2.5f, 1f - Mathf.Exp(-8f * dt));
                w.Lean += w.Tilt * dt;
                return;
            }
            float pull = lean > Rules.Steady ? Mathf.Sign(w.Lean) * (lean - Rules.Steady) * Rules.Gravity : -w.Lean * Rules.Settle;
            float drag = Rules.Drag;
            if (lean < Rules.Steady * 1.5f && Mathf.Abs(w.Effort) < 0.2f) drag += Rules.Calm;
            w.Tilt += (pull + w.Effort * Rules.Effort + w.Guard * w.Raised * Rules.GuardLean + Wind * Way(who) - w.Tilt * drag) * dt;
            w.Lean += w.Tilt * dt;
            if (Mathf.Abs(w.Lean) < Rules.FallAt) return;
            w.Fallen = 0f;
            Tell(Happening.Fall, who, (int)Mathf.Sign(w.Lean) * Way(who));
        }

        void Move(float dt)
        {
            float room = Gap - Rules.Near;
            for (int i = 0; i < 2; i++)
            {
                var w = Walkers[i];
                if (!w.Up) continue;
                float step = w.Speed * dt;
                if (step > 0f)
                {
                    // Nobody pushes past, or walks into, the other.
                    float free = Mathf.Max(0f, room);
                    if (step > free) { step = free; w.Speed = Mathf.Min(w.Speed, 0.2f); }
                    room -= step;
                }
                float before = w.Along;
                w.Along = Mathf.Max(Rules.End, w.Along + step);
                if (w.Along <= Rules.End) w.Speed = Mathf.Max(0f, w.Speed);
                int foot = Mathf.FloorToInt(w.Along / Rules.Pace + Rules.Lands);
                if (foot == Mathf.FloorToInt(before / Rules.Pace + Rules.Lands)) continue;
                w.Tilt += (foot % 2 == 0 ? 1f : -1f) * Rules.StepSway * Range(0.4f, 1.6f) * Mathf.Clamp01(Mathf.Abs(w.Speed));
                Tell(Happening.Step, i, foot % 2 == 0 ? 1 : -1);
            }
        }

        void Judge()
        {
            if (Outcome != 0) return;
            Walker a = Walkers[0], b = Walkers[1];
            if (!a.Up || !b.Up)
            {
                // The other may be going too.
                if (Mathf.Max(a.Fallen, b.Fallen) < Rules.Together && (a.Up || b.Up)) return;
                Outcome = a.Up ? 1 : b.Up ? 2 : 3;
                return;
            }
            if (Clock > 0f) return;
            // Nobody fell: whoever drove the other back.
            float ahead = a.Along - b.Along;
            Outcome = Mathf.Abs(ahead) < 0.05f ? 3 : ahead > 0f ? 1 : 2;
            Tell(Happening.TimeUp, Outcome - 1);
        }
    }
}
