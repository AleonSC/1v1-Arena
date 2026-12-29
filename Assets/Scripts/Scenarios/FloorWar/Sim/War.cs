using System;
using System.Collections.Generic;
using UnityEngine;

namespace Toys.Sim
{
    /// <summary>
    /// The whole battle, without anything on screen: 60 steps a second. Two sides with three squads each fight over three spots on
    /// one of the floors in Map.cs. War.Fight.cs has the shooting, War.House.cs everybody else who lives there, War.Yard.cs the train and the sprinkler.
    /// </summary>
    public sealed partial class War
    {
        public const float Dt = 1f / 60f;
        public const int Kept = 48, Mines = Rules.MostMines * 2;

        public readonly int Seed;
        public readonly Map Map;
        public float Time, Clock = Rules.Seconds;
        public readonly Man[] Men = new Man[Rules.All];
        public readonly Side[] Sides = { new Side(), new Side() };
        /// <summary>Whose each spot is: -1 is all red's, 1 all blue's. And who owns it, -1 for nobody.</summary>
        public readonly float[] Hold = new float[3];
        public readonly int[] Owner = { -1, -1, -1 };
        public readonly Mine[] Laid = new Mine[Mines];
        /// <summary>Which of Map.Things are in pieces, a bit for each.</summary>
        public int Broken;
        readonly float[] whole;

        /// <summary>-1 while it goes on, then who won, or 2 for nobody.</summary>
        public int Winner = -1;
        public bool WipedOut;

        /// <summary>The latest things that happened: number n is at [n % Kept].</summary>
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        readonly System.Random dice;
        readonly Paths paths;
        readonly List<Missile> flying = new List<Missile>();
        int leader = -1;
        bool turn;

        /// <summary>map: the living room if there's none.</summary>
        public War(int seed, Map map = null)
        {
            Seed = seed;
            Map = map ?? Map.Home;
            paths = new Paths(Map);
            whole = new float[Map.Things.Length];
            DogAt = Map.Basket;
            dice = new System.Random(seed);
            for (int i = 0; i < Men.Length; i++) Men[i] = new Man(i);
            for (int i = 0; i < whole.Length; i++) whole[i] = Rules.BlockHealth;
            for (int side = 0; side < 2; side++)
                for (int s = 0; s < Rules.Squads; s++)
                {
                    // Lined up in front of their box, the crawlers nearest to the camera.
                    var goal = Map.Gate(side) + Map.By(side, 0f, (1 - s) * 0.34f);
                    Sides[side].Squads[s].Goal = goal;
                    for (int n = 0; n < Rules.Men; n++)
                    {
                        var at = goal + Map.By(side, (n % 2) * 0.09f - 0.02f, (n - 2) * 0.062f);
                        Men[Index(side, s, n)].Appear(at, side == 0 ? 90f : -90f);
                    }
                }
            Plan();
        }

        public static int Index(int side, int squad, int n) => (side * Rules.Squads + squad) * Rules.Men + n;

        float Roll() => (float)dice.NextDouble();
        float Roll(float from, float to) => from + (to - from) * Roll();

        void Tell(Happening kind, int who, int what = 0, Vector2 at = default, Vector2 to = default) =>
            Moments[MomentCount++ % Kept] = new Moment { Kind = kind, Who = who, What = what, At = at, To = to };

        public int Alive(int side, int squad)
        {
            int n = 0;
            for (int i = 0; i < Rules.Men; i++) if (Men[Index(side, squad, i)].Here) n++;
            return n;
        }

        /// <summary>On the floor, in the box, and on their way back.</summary>
        public int Left(int side)
        {
            int n = Sides[side].Reserve;
            for (int s = 0; s < Rules.Squads; s++) n += Alive(side, s) + Sides[side].Squads[s].Coming;
            return n;
        }

        /// <summary>The middle of a squad, or where it was sent if nobody's there.</summary>
        public Vector2 Middle(int side, int squad)
        {
            Vector2 sum = Vector2.zero;
            int n = 0;
            for (int i = 0; i < Rules.Men; i++) { var m = Men[Index(side, squad, i)]; if (m.Here) { sum += m.At; n++; } }
            return n > 0 ? sum / n : Sides[side].Squads[squad].Goal;
        }

        // ---------------------------------------------------------------- orders

        public Answer Do(int side, Order o)
        {
            if (Winner >= 0) return Answer.NotNow;
            var us = Sides[side];
            if (o.What == Verb.Freeze) { Freeze(side, o.On); return Answer.Done; }
            if (o.Squad < 0 || o.Squad >= Rules.Squads) return Answer.Nobody;
            var squad = us.Squads[o.Squad];
            if (o.What == Verb.Go)
            {
                if (squad.Hand >= 0f) return Answer.NotNow;
                if (Board(side, o.Squad, o.At)) return Answer.Done;
                GetOff(side, o.Squad, o.At);
                squad.Goal = Map.Rest(o.At, Broken);
                Place(side, o.Squad);
                return Answer.Done;
            }
            if (o.What != Verb.Special) return Answer.NotNow;
            if (squad.Hand >= 0f || Alive(side, o.Squad) == 0) return Answer.Nobody;
            if (us.Frozen) return Answer.NotNow;
            if (squad.Wait > 0f) return Answer.NotReady;
            var answer = Special(side, o.Squad, Field.Clamp(o.At, 0f));
            if (answer == Answer.Done) squad.Wait = Rules.Recharge[(int)squad.Kind];
            return answer;
        }

        void Freeze(int side, bool on)
        {
            var us = Sides[side];
            if (us.Frozen == on) return;
            us.Frozen = on;
            Tell(on ? Happening.Froze : Happening.Thawed, side);
        }

        readonly List<Vector2> places = new List<Vector2>();
        readonly List<float> worth = new List<float>();

        /// <summary>Gives everybody in a squad a place of his own round its goal, behind something if there is anything, and a way there.</summary>
        void Place(int side, int s)
        {
            var goal = Sides[side].Squads[s].Goal;
            Vector2 threat = Map.Gate(1 - side);
            float closest = 1.3f;
            foreach (var m in Men)
            {
                if (m.Side == side || !m.Here || !m.Seen) continue;
                float d = (m.At - goal).magnitude;
                if (d < closest) { closest = d; threat = m.At; }
            }
            places.Clear(); worth.Clear();
            void Try(Vector2 p)
            {
                if (!Map.Free(p, Broken) || Map.Train && Rails.Off(p, out _) < Rails.Clear) return;
                for (int k = 0; k < Rules.Squads; k++)
                {
                    if (k == s) continue;
                    for (int i = 0; i < Rules.Men; i++) { var o = Men[Index(side, k, i)]; if (o.Here && (o.Slot - p).sqrMagnitude < 0.055f * 0.055f) return; }
                }
                places.Add(p);
                // Of two that are equally good, blue takes the one that is for them what the other is for red.
                Vector2 off = Map.By(side, p - goal);
                worth.Add((p - goal).magnitude - (Covered(p, threat) >= 0 ? 0.17f : 0f) + off.x * 2e-3f + off.y * 1e-3f);
            }
            for (int row = -4; row <= 4; row++)
                for (int k = -4; k <= 4; k++)
                {
                    var off = Map.By(side, (k + (row & 1) * 0.5f) * Rules.Gap, row * Rules.Gap * 0.87f);
                    if (off.magnitude < 0.3f) Try(goal + off);
                }
            for (int c = 0; c < Map.Things.Length; c++)
            {
                var thing = Map.Things[c];
                if ((Broken >> c & 1) != 0 || Field.Off(thing, goal, out _) > 0.3f) continue;
                const float edge = Rules.Body + 0.016f;
                if (thing.Round) { for (int k = 0; k < 8; k++) Try(thing.At + Field.Way(k * 45f) * (thing.Half.x + edge)); continue; }
                for (int k = -2; k <= 2; k++)
                    for (int e = -1; e <= 1; e += 2)
                    {
                        if (Mathf.Abs(k * Rules.Gap) <= thing.Half.x) Try(thing.At + Field.Turned(new Vector2(k * Rules.Gap, e * (thing.Half.y + edge)), thing.Turn));
                        if (Mathf.Abs(k * Rules.Gap) <= thing.Half.y) Try(thing.At + Field.Turned(new Vector2(e * (thing.Half.x + edge), k * Rules.Gap), thing.Turn));
                    }
            }
            // The best place first, to whoever is nearest to it.
            int done = 0;
            for (int turn = 0; turn < Rules.Men; turn++)
            {
                int best = -1;
                for (int i = 0; i < places.Count; i++) if (worth[i] < 90f && (best < 0 || worth[i] < worth[best])) best = i;
                var spot = best >= 0 ? places[best] : goal;
                Man who = null;
                float least = 0f;
                for (int i = 0; i < Rules.Men; i++)
                {
                    var m = Men[Index(side, s, i)];
                    if (!m.Here || m.Seat >= 0 || (done >> i & 1) != 0) continue;
                    float far = (m.At - spot).magnitude + i * 1e-4f;
                    if (who == null || far < least) { who = m; least = far; }
                }
                if (who == null) return;
                done |= 1 << who.N;
                who.Slot = spot;
                paths.Find(who.At, spot, who.Way, side);
                for (int i = 0; i < places.Count; i++) if ((places[i] - spot).sqrMagnitude < Rules.Gap * Rules.Gap * 0.9f) worth[i] = 99f;
            }
        }

        // ---------------------------------------------------------------- one step

        /// <summary>Before the start: nothing moves.</summary>
        public void Idle(float dt) => Time += dt;

        public void Step()
        {
            Time += Dt;
            if (Winner >= 0) { Fly(); return; }
            Clock = Mathf.Max(0f, Clock - Dt);
            House();
            for (int side = 0; side < 2; side++) for (int s = 0; s < Rules.Squads; s++) Muster(side, s);
            Look();
            // Turn and turn about, so that neither side always shoots first.
            turn = !turn;
            for (int i = 0; i < Men.Length; i++) { var m = Men[turn ? i : Men.Length - 1 - i]; if (m.Here) Live(m); }
            Apart();
            Fly();
            Tread();
            Spots();
            End();
        }

        /// <summary>Who comes out of the box: a squad that was away, one after the other, and replacements for one that waits in front of it.</summary>
        void Muster(int side, int s)
        {
            var us = Sides[side];
            var squad = us.Squads[s];
            squad.Wait = Mathf.Max(0f, squad.Wait - Dt);
            if (squad.Hand >= 0f)
            {
                squad.Hand += Dt;
                if (squad.Hand < Rules.HandTime) return;
                squad.Hand = -1f;
                for (int n = 0; n < Rules.Men; n++) { var m = Men[Index(side, s, n)]; if (m.Here) { m.Do(Act.Gone); squad.Coming++; } }
                squad.Away = Rules.InBox;
                squad.Tidied = true;
                return;
            }
            if (squad.Away > 0f)
            {
                squad.Away -= Dt;
                if (squad.Away > 0f) return;
                squad.Away = 0f;
                if (!squad.Tidied) { squad.Coming = Mathf.Min(Rules.Men, us.Reserve); us.Reserve -= squad.Coming; }
                squad.Tidied = false;
                squad.Next = 0f;
                if (squad.Coming > 0) Tell(Happening.Back, side, s);
            }
            if (us.Frozen) return;
            int alive = 0, missing = -1;
            for (int n = Rules.Men - 1; n >= 0; n--) if (Men[Index(side, s, n)].Here) alive++; else missing = n;
            bool coming = squad.Coming > 0, home = alive > 0 && (Middle(side, s) - Map.Gate(side)).magnitude < Rules.RefillNear;
            if (home) for (int n = 0; n < Rules.Men; n++) { var m = Men[Index(side, s, n)]; if (m.Here) m.Health = Mathf.Min(Rules.Health, m.Health + Rules.Mend * Dt); }
            if (missing < 0 || !coming && !(home && us.Reserve > 0)) { squad.Next = Rules.RefillEvery; return; }
            squad.Next -= Dt;
            if (squad.Next > 0f) return;
            squad.Next = coming ? Rules.March : Rules.RefillEvery;
            if (coming) squad.Coming--; else us.Reserve--;
            Men[Index(side, s, missing)].Appear(Map.Gate(side) + Map.By(side, -0.06f, Roll(-0.05f, 0.05f)), side == 0 ? 90f : -90f);
            Place(side, s);
        }

        /// <summary>Crawlers are seen by whoever comes close.</summary>
        void Look()
        {
            foreach (var m in Men)
            {
                if (!m.Here || m.Kind != Kind.Crawlers) continue;
                m.Shown = Mathf.Max(0f, m.Shown - Dt);
                foreach (var o in Men)
                {
                    if (o.Side == m.Side || !o.Fit) continue;
                    float far = o.Sweeps ? Rules.Detected : Rules.Spotted;
                    if ((o.At - m.At).sqrMagnitude < far * far && Map.Sight(o.At, m.At)) { m.Shown = Mathf.Max(m.Shown, 0.8f); break; }
                }
            }
        }

        void Live(Man m)
        {
            m.ActT += Dt; m.SinceShot += Dt; m.Moves = false;
            if (m.Act == Act.Held) return;
            if (m.Act == Act.Down) { if (m.ActT > Rules.DogDown) m.Do(Act.Stand); return; }
            if (Sides[m.Side].Frozen) return;
            m.Load -= Dt;
            Walk(m);
            Fight(m);
            if (!m.Moves && (m.Act == Act.Run || m.Act == Act.Shoot && m.ActT > 0.45f || m.Act == Act.Throw && m.ActT > 0.5f || m.Act == Act.Defuse && m.ActT > Rules.DefuseTime)) m.Do(Act.Stand);
        }

        void Walk(Man m)
        {
            if (m.Way.Count == 0 || m.Aboard) return;
            float step = Rules.Speed[(int)m.Kind] * (1f - 0.55f * Mathf.InverseLerp(0.35f, 1f, m.Heat)) * Dt;
            Vector2 to = m.Way[0] - m.At;
            float far = to.magnitude;
            m.Moves = true;
            m.Do(Act.Run);
            if (far <= step || m.Way.Count > 1 && far < 0.03f)
            {
                if (m.Way.Count == 1) { m.At = m.Way[0]; m.Aboard = m.Seat >= 0; }
                m.Way.RemoveAt(0);
                return;
            }
            to /= far;
            m.At += to * step;
            m.Yaw = Mathf.MoveTowardsAngle(m.Yaw, Field.YawOf(to), 540f * Dt);
        }

        readonly Vector2[] pushed = new Vector2[Rules.All];

        /// <summary>Nobody stands in anybody else, or in anything. All of them give way at once, or it would matter who's first.</summary>
        void Apart()
        {
            const float room = Rules.Body * 2f;
            System.Array.Clear(pushed, 0, pushed.Length);
            for (int i = 0; i < Men.Length; i++)
            {
                var a = Men[i];
                if (!a.Here || a.Act == Act.Held || a.Climbs) continue;
                for (int j = i + 1; j < Men.Length; j++)
                {
                    var b = Men[j];
                    if (!b.Here || b.Act == Act.Held || b.Climbs || !a.Moves && !b.Moves) continue;
                    Vector2 off = a.At - b.At;
                    float far = off.sqrMagnitude;
                    if (far > room * room) continue;
                    far = Mathf.Sqrt(far);
                    off = far > 1e-4f ? off / far : new Vector2(1f, 0f);
                    // Past each other rather than head on: each to whichever side he is on already. Always the same side would favour whoever comes from the left.
                    var over = new Vector2(-off.y, off.x);
                    if (Vector2.Dot(over, (a.Moves ? Field.Way(a.Yaw) : Vector2.zero) - (b.Moves ? Field.Way(b.Yaw) : Vector2.zero)) < 0f) over = -over;
                    off = (off + over * 0.4f) * ((room - far) * 0.5f);
                    // Not whoever has just got to his place.
                    if (a.Way.Count > 0) pushed[i] += off;
                    if (b.Way.Count > 0) pushed[j] -= off;
                }
            }
            for (int i = 0; i < Men.Length; i++) if (Men[i].Here && Men[i].Moves && !Men[i].Climbs) Men[i].At = Map.Settle(AroundTrain(Men[i].At + Vector2.ClampMagnitude(pushed[i], room * 0.5f)), Broken);
        }

        /// <summary>For the tests.</summary>
        public void Kill(Man m) => Die(m, Death.Shot);

        // ---------------------------------------------------------------- the spots

        void Spots()
        {
            for (int i = 0; i < 3; i++)
            {
                int red = 0, blue = 0;
                foreach (var m in Men)
                    if (m.Here && m.Act != Act.Held && (m.At - Map.Spots[i]).sqrMagnitude < Field.Reach * Field.Reach) { if (m.Side == 0) red++; else blue++; }
                if (red > 0 == blue > 0) continue; // nobody there, or both
                int side = red > 0 ? 0 : 1;
                float rate = (1f + Rules.TakeMore * (red + blue - 1)) / Rules.TakeTime * Dt, way = side == 0 ? -1f : 1f, was = Hold[i];
                Hold[i] = Mathf.Clamp(was + way * rate, -1f, 1f);
                if (Owner[i] == 1 - side && Hold[i] * way >= 0f) { Tell(Happening.Lost, Owner[i], i, Map.Spots[i]); Owner[i] = -1; }
                if (Owner[i] != side && Mathf.Abs(Hold[i]) >= 1f) { Owner[i] = side; Tell(Happening.Taken, side, i, Map.Spots[i]); }
            }
            for (int side = 0; side < 2; side++)
            {
                int n = Owns(side);
                if (n > 1) Sides[side].Points += (n == 3 ? 2f : 1f) * Dt;
            }
            float lead = Sides[0].Points - Sides[1].Points;
            int ahead = lead > 0.5f ? 0 : lead < -0.5f ? 1 : leader;
            if (ahead == leader) return;
            leader = ahead;
            Tell(Happening.Leading, leader);
        }

        public int Owns(int side) => (Owner[0] == side ? 1 : 0) + (Owner[1] == side ? 1 : 0) + (Owner[2] == side ? 1 : 0);

        void End()
        {
            bool red = Left(0) == 0, blue = Left(1) == 0;
            float a = Sides[0].Points, b = Sides[1].Points;
            if (red || blue) { WipedOut = true; Winner = red && blue ? 2 : red ? 1 : 0; }
            else if (a >= Rules.ToWin || b >= Rules.ToWin) Winner = a > b ? 0 : b > a ? 1 : 2;
            else if (Clock <= 0f) Winner = Mathf.Abs(a - b) > 0.05f ? a > b ? 0 : 1 : Left(0) != Left(1) ? Left(0) > Left(1) ? 0 : 1 : 2;
            if (Winner >= 0) Tell(Happening.Won, Winner);
        }
    }
}
