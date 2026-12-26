using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tiny.Sim
{
    public enum Strike : byte { None, Palm, Finger, Fist }

    /// <summary>The tiny one.</summary>
    public sealed class Runner
    {
        public Vector2 At, Going;
        public float Yaw, Pitch = 8f;
        public bool Duck;
        /// <summary>How far down they are: 0 upright, 1 on their belly; and 0 on the ground, 1 down in a crack.</summary>
        public float Low, Sunk;
        /// <summary>The crack they are in, or -1, and how long they've been pushing against its side.</summary>
        public int Crack = -1;
        public float Pushing;
        /// <summary>Seconds left: climbing out, in a dive and flat after it, until the next one, off their feet, not to be knocked down again.</summary>
        public float Hop, Dive, DiveRest, Down, Shield;
        public Vector2 HopFrom, HopTo, DiveWay;
        /// <summary>The wagon they're in, or -1.</summary>
        public int Riding = -1;
        public int Gems, Decoys = Rules.Decoys;
        /// <summary>The gem they are working loose, or -1, and how far they've got, 0 to 1.</summary>
        public int Digging = -1;
        public float Dug;
        /// <summary>How noticed they are, 0 to 1; seconds the giant still knows where they are; seconds a thump still gives them away.</summary>
        public float Seen, Shown, Rattled;
        /// <summary>The giant could see them right now; and nobody would tell them from a figure.</summary>
        public bool Exposed, Posing;
        public bool Diving => Dive > Rules.DiveLie;
        public bool InCrack => Crack >= 0 && Hop <= 0f;
        public float Height => Mathf.Lerp(Rules.Eye, 0.3f, Low) - Rules.CrackDeep * Sunk;
    }

    public sealed class Giant
    {
        /// <summary>Where round the table they stand: 0 north, 90 east. How far they lean in, 0 to 1.</summary>
        public float Round = 180f, Lean = 0.3f, Pace;
        /// <summary>The spot of the table they look at, and the one their hand is over.</summary>
        public Vector2 Aim, Hand;
        public Strike Doing;
        /// <summary>Seconds since the hand began to come down; below 0 it's still on its way there.</summary>
        public float T;
        public Vector2 Target;
        public bool Landed;
        /// <summary>Seconds the hand still hurts, and until the next thump.</summary>
        public float Hurt, FistRest = 3f;
        /// <summary>The house whose roof they have hold of, or -1, and how far up it is, 0 to 1.</summary>
        public int Roof = -1;
        public float Lift;
        public int Open => Lift > Rules.OpenAt ? Roof : -1;

        /// <summary>The table is round at its corners, and so is the way about it.</summary>
        public static Vector2 StandAt(float round)
        {
            var way = new Vector2(Mathf.Sin(round * Mathf.Deg2Rad), Mathf.Cos(round * Mathf.Deg2Rad));
            float x = way.x / (Town.East + Rules.StandOff), y = way.y / (Town.North + Rules.StandOff);
            return way / Mathf.Pow(x * x * x * x + y * y * y * y, 0.25f);
        }
        public Vector2 Stand => StandAt(Round);
        public Vector3 Eye
        {
            get
            {
                Vector2 s = Stand, e = s - s.normalized * Rules.LeanIn * Lean;
                return new Vector3(e.x, Mathf.Lerp(Rules.EyeHigh, Rules.EyeLow, Lean), e.y);
            }
        }
        /// <summary>The nearest a hand gets to that spot.</summary>
        public Vector2 InReach(Vector2 p)
        {
            p = Vector2.ClampMagnitude(p - Stand, Rules.Reach) + Stand;
            return new Vector2(Mathf.Clamp(p.x, -Town.East, Town.East), Mathf.Clamp(p.y, -Town.North, Town.North));
        }

        /// <summary>The spot they look at once their eyes have turned by so many degrees. It stays put while they walk or lean.</summary>
        public Vector2 Looked(Vector2 turn)
        {
            var eye = Eye;
            var flat = new Vector2(eye.x, eye.z);
            Vector2 d = Aim - flat, inward = -Stand.normalized;
            float ahead = TownSim.Bearing(inward), yaw = Mathf.DeltaAngle(ahead, TownSim.Bearing(d)) + turn.x, down = Mathf.Atan2(eye.y, d.magnitude) * Mathf.Rad2Deg - turn.y;
            yaw = Mathf.Clamp(yaw, -Rules.LookWide, Rules.LookWide);
            down = Mathf.Clamp(down, Rules.LookLow, Rules.LookSteep);
            var p = flat + TownSim.Heading(ahead + yaw) * eye.y / Mathf.Tan(down * Mathf.Deg2Rad);
            return new Vector2(Mathf.Clamp(p.x, -Town.East - 3f, Town.East + 3f), Mathf.Clamp(p.y, -Town.North - 3f, Town.North + 3f));
        }
    }

    public sealed class Train
    {
        /// <summary>How far along the line the engine is, how fast it goes, and seconds: at the station, off the rails.</summary>
        public float S = Town.StationAt - 60f, Speed, Waiting, Off;

        public void Wagon(int i, out Vector2 at, out float yaw) => Town.Rail(S - i * Rules.WagonGap, out at, out yaw);
    }

    public sealed class Decoy { public Vector2 At; public float Yaw, Left; }

    /// <summary>Roughly where the last gem was taken, and for how much longer the giant is shown.</summary>
    public sealed class Hint { public Vector2 At; public float Left; }

    /// <summary>
    /// The whole game without any scene objects: Town is the place, this is what happens in it. The host runs it and
    /// TownState copies out what both machines need to draw it.
    /// </summary>
    public sealed class TownSim
    {
        public readonly Runner Runner = new Runner();
        public readonly Giant Giant = new Giant();
        public readonly Train Train = new Train();
        public readonly Decoy Decoy = new Decoy();
        public readonly Hint Hint = new Hint();
        public readonly System.Random Luck;

        public float Clock = Rules.Seconds, Time;
        /// <summary>Which things have been hit.</summary>
        public readonly bool[] Broken = new bool[Town.Things.Length];
        /// <summary>The spot each gem of this game is at, and which have been picked up.</summary>
        public readonly int[] Gems = new int[Rules.Gems];
        public readonly bool[] Got = new bool[Rules.Gems];

        /// <summary>The latest things that happened: number n is at [n % Kept].</summary>
        public const int Kept = 24;
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        /// <summary>0 = still going, 1 = squashed, 2 = got their gems, 3 = out of time.</summary>
        public int Outcome;

        public static readonly Vector2[] Starts = { new Vector2(-1.4f, 19.2f), new Vector2(-17f, 16.4f), new Vector2(27f, 15.4f), new Vector2(8.6f, 12.6f) };

        Pad oldTiny, oldGiant;
        float stride, walked, bumped;

        public TownSim(int seed)
        {
            Luck = new System.Random(seed);
            Runner.At = Starts[Luck.Next(Starts.Length)];
            Runner.Yaw = 180f;
            Giant.Aim = Giant.Hand = new Vector2(0f, -8f);
            Scatter();
        }

        /// <summary>Which of the spots have a gem this time: so many indoors, as many outside, and the one on the train.</summary>
        void Scatter()
        {
            List<int> inside = new List<int>(), outside = new List<int>();
            for (int i = 0; i < Town.GemSpots.Length; i++) (Town.GemSpots[i].In >= 0 ? inside : outside).Add(i);
            int n = 0;
            void Draw(List<int> from, int until)
            {
                while (n < until)
                {
                    int k = Luck.Next(from.Count);
                    Gems[n++] = from[k];
                    from.RemoveAt(k);
                }
            }
            Draw(inside, Rules.Indoors);
            Draw(outside, Rules.Gems - 1);
            Gems[n] = Town.TrainGem;
        }

        public Vector2 GemAt(int gem)
        {
            if (Gems[gem] < Town.GemSpots.Length) return Town.GemSpots[Gems[gem]].At;
            Train.Wagon(Town.GemWagon, out var at, out _);
            return at;
        }

        public static Vector2 Heading(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        public static float Bearing(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
        void Say(Happening kind, Vector2 at, float what = 0f) => Moments[MomentCount++ % Kept] = new Moment { Kind = kind, At = at, What = what };

        /// <summary>Under a roof that's on.</summary>
        public bool Indoors(Vector2 p) { int h = Town.HouseAt(p); return h >= 0 && h != Giant.Open; }

        public void Step(Pad tiny, Pad giant, float dt)
        {
            if (Outcome != 0) return;
            Time += dt;
            Clock -= dt;
            Hint.Left = Mathf.Max(0f, Hint.Left - dt);
            Roll(dt);
            Loom(giant, dt);
            if (Outcome == 0) Move(tiny, dt);
            if (Outcome == 0) Pick(dt);
            Wind(dt);
            Notice(dt);
            oldTiny = tiny; oldGiant = giant;
            if (Outcome == 0 && Clock <= 0f) { Outcome = 3; Say(Happening.TimeUp, Runner.At); }
        }

        // ---------------------------------------------------------------- the train

        void Roll(float dt)
        {
            var t = Train;
            if (t.Off > 0f)
            {
                t.Off -= dt; t.Speed = 0f;
                if (t.Off <= 0f) { t.Off = 0f; t.Wagon(0, out var on, out _); Say(Happening.Rerailed, on); }
                return;
            }
            if (t.Waiting > 0f)
            {
                t.Waiting -= dt; t.Speed = 0f;
                if (t.Waiting <= 0f) { t.Waiting = 0f; t.Wagon(0, out var on, out _); Say(Happening.Whistle, on); }
                return;
            }
            float left = Mathf.Repeat(Town.StationAt - t.S, Town.RailLong), most = left < 8f ? Mathf.Lerp(0.8f, Rules.TrainSpeed, left / 8f) : Rules.TrainSpeed;
            t.Speed = Mathf.MoveTowards(t.Speed, most, (t.Speed > most ? 30f : 4f) * dt);
            float step = t.Speed * dt;
            if (left > 0f && step >= left) { t.S = Town.StationAt; t.Waiting = Rules.StationWait; return; }
            t.S = Mathf.Repeat(t.S + step, Town.RailLong);
        }

        void Derail(int wagon)
        {
            if (Train.Off > 0f) return;
            Train.Off = Rules.DerailTime;
            Train.Wagon(wagon, out var at, out float yaw);
            Say(Happening.Derailed, at, wagon);
            if (Runner.Riding < 0) return;
            Train.Wagon(Runner.Riding, out at, out yaw);
            var side = Side(at, yaw, -at); // towards the town
            Runner.Riding = -1;
            Runner.At = side;
            Runner.Down = Rules.KnockTime; Runner.Shield = Rules.KnockTime + Rules.ShieldTime;
            Say(Happening.Knocked, Runner.At);
        }

        /// <summary>The spot beside a wagon, on the side that `way` points to if there is room.</summary>
        Vector2 Side(Vector2 at, float yaw, Vector2 way)
        {
            var right = Heading(yaw + 90f) * (Rules.WagonWide + Rules.Radius + 0.35f);
            if (Vector2.Dot(right, way) < 0f) right = -right;
            return Town.Free(at + right, Rules.Radius, false, Broken) ? at + right : at - right;
        }

        /// <summary>The wagon someone at p could climb into, or -1.</summary>
        public int Boardable(Vector2 p)
        {
            if (Train.Off > 0f) return -1;
            for (int i = 1; i < Rules.Wagons; i++)
            {
                Train.Wagon(i, out var at, out float yaw);
                var ahead = Heading(yaw);
                float along = Mathf.Abs(Vector2.Dot(p - at, ahead)), off = Mathf.Abs(Vector2.Dot(p - at, new Vector2(ahead.y, -ahead.x)));
                if (along < Rules.WagonLong && off < Rules.WagonWide + Rules.BoardReach) return i;
            }
            return -1;
        }

        /// <summary>Out of the train's way, and off one's feet if it was moving.</summary>
        Vector2 PastTrain(Vector2 p, float dt)
        {
            bumped -= dt;
            for (int i = 0; i < Rules.Wagons; i++)
            {
                Train.Wagon(i, out var at, out float yaw);
                Vector2 ahead = Heading(yaw), right = new Vector2(ahead.y, -ahead.x), d = p - at;
                float along = Vector2.Dot(d, ahead), off = Vector2.Dot(d, right), wide = Rules.WagonWide + Rules.Radius, lng = Rules.WagonLong + Rules.Radius;
                if (Mathf.Abs(along) >= lng || Mathf.Abs(off) >= wide) continue;
                bool end = lng - Mathf.Abs(along) < wide - Mathf.Abs(off) && Train.Speed < 1f;
                if (end) p = at + right * off + ahead * Mathf.Sign(along) * lng;
                else p = at + ahead * along + right * (off >= 0f ? wide : -wide);
                if (Train.Speed > 2f && bumped <= 0f)
                {
                    bumped = 1.2f;
                    if (Runner.Shield <= 0f) { Runner.Down = Rules.KnockTime; Runner.Dive = 0f; }
                    Say(Happening.Bumped, p);
                }
            }
            return p;
        }

        // ---------------------------------------------------------------- the giant

        void Loom(Pad pad, float dt)
        {
            var g = Giant;
            g.Hurt = Mathf.Max(0f, g.Hurt - dt);
            g.FistRest = Mathf.Max(0f, g.FistRest - dt);

            // Round the table, but not with a roof in one hand.
            float pace = g.Roof >= 0 ? 0f : -Mathf.Clamp(pad.Move.x, -1f, 1f) * Rules.WalkSpeed * (g.Doing == Strike.None ? 1f : 0.35f);
            g.Pace = Mathf.MoveTowards(g.Pace, pace, 160f * dt);
            g.Round = Mathf.Repeat(g.Round + g.Pace * dt, 360f);
            walked += Mathf.Abs(g.Pace) * dt;
            if (walked > 26f) { walked = 0f; Say(Happening.Walked, g.Stand); }
            g.Lean = Mathf.Clamp01(g.Lean + Mathf.Clamp(pad.Move.y, -1f, 1f) * dt / Rules.LeanTime);
            g.Aim = g.Looked(pad.Look);
            Roofs(pad, dt);

            var over = g.InReach(g.Aim);
            if (g.Doing == Strike.None)
            {
                g.Hand = Vector2.MoveTowards(g.Hand, over, Rules.HandSpeed * dt);
                if (g.Hurt > 0f) return;
                if (pad.Jump && !oldGiant.Jump && g.FistRest <= 0f) Begin(Strike.Fist, over);
                else if (pad.Fire) Begin(Fits(over) ? Strike.Palm : Strike.Finger, over);
                return;
            }
            float was = g.T;
            g.T += dt;
            g.Hand = Vector2.MoveTowards(g.Hand, g.Target, Rules.HandSpeed * dt);
            if (was < 0f && g.T >= 0f) Say(Happening.Raise, g.Target, (int)g.Doing);
            if (!g.Landed && g.T >= Rules.Windup(g.Doing)) { g.Landed = true; g.Hand = g.Target; Land(); }
            if (g.T >= Rules.Windup(g.Doing) + Rules.Rest(g.Doing)) g.Doing = Strike.None;
        }

        void Begin(Strike what, Vector2 at)
        {
            Giant.Doing = what; Giant.Target = at; Giant.Landed = false;
            Giant.T = -Mathf.Max(0f, (at - Giant.Hand).magnitude - 2f) / Rules.HandSpeed;
            if (what == Strike.Fist) Giant.FistRest = Rules.FistWait;
            if (Giant.T >= 0f) Say(Happening.Raise, at, (int)what);
        }

        void Roofs(Pad pad, float dt)
        {
            var g = Giant;
            if (g.Roof < 0)
            {
                if (!pad.Aim || g.Hurt > 0f) return;
                int h = Liftable();
                if (h < 0) return;
                g.Roof = h; g.Lift = 0f;
                Say(Happening.RoofUp, Town.Houses[h].Mid, h);
            }
            bool up = pad.Aim && g.Hurt <= 0f;
            float was = g.Lift;
            g.Lift = Mathf.Clamp01(g.Lift + (up ? dt / Rules.LiftTime : -dt / Rules.LowerTime));
            if (!up && was > 0f && g.Lift <= 0f) { Say(Happening.RoofDown, Town.Houses[g.Roof].Mid, g.Roof); g.Roof = -1; }
        }

        /// <summary>The house whose roof they could lift now, or -1: the one they look at.</summary>
        public int Liftable()
        {
            // Roofs stick up, so look a little nearer than the ground behind them too.
            var eye = Giant.Eye;
            var flat = new Vector2(eye.x, eye.z);
            for (int i = 0; i < 2; i++)
            {
                var p = i == 0 ? Vector2.Lerp(Giant.Aim, flat, 5f / eye.y) : Giant.Aim;
                int h = Town.HouseAt(p);
                if (h >= 0 && !Town.Houses[h].Fixed && (Town.Houses[h].Mid - Giant.Stand).magnitude < Rules.Reach + 3f) return h;
            }
            return -1;
        }

        /// <summary>Is there room for a flat hand, or only for a finger?</summary>
        public bool Fits(Vector2 at)
        {
            Vector2 ahead = (at - Giant.Stand).normalized, right = new Vector2(ahead.y, -ahead.x);
            for (int i = -1; i <= 1; i++)
                for (int k = -1; k <= 1; k++)
                    if (Town.HouseAt(at + right * (i * Rules.PalmWide * 0.85f) + ahead * (k * Rules.PalmLong * 0.85f)) >= 0) return false;
            return true;
        }

        /// <summary>How far p is from being under the hand that comes down at the target: 0 or less is under it.</summary>
        public float Beside(Vector2 p, Strike what, Vector2 target)
        {
            if (what != Strike.Palm) return (p - target).magnitude - (what == Strike.Finger ? Rules.FingerWide : Rules.FistWide);
            Vector2 ahead = (target - Giant.Stand).normalized, d = p - target;
            float x = Mathf.Abs(Vector2.Dot(d, new Vector2(ahead.y, -ahead.x))) - Rules.PalmWide, y = Mathf.Abs(Vector2.Dot(d, ahead)) - Rules.PalmLong;
            return x > 0f && y > 0f ? new Vector2(x, y).magnitude : Mathf.Max(x, y);
        }

        /// <summary>The hand comes down.</summary>
        void Land()
        {
            var g = Giant;
            var r = Runner;
            var at = g.Target;
            bool fist = g.Doing == Strike.Fist, blocked = Indoors(at);
            Say(blocked ? Happening.Knock : fist ? Happening.Thump : g.Doing == Strike.Palm ? Happening.Slap : Happening.Poke, at, (int)g.Doing);

            if (!blocked)
            {
                // Whatever stands there takes the hit, for whoever is under it as well.
                bool sheltered = false, stung = false;
                for (int i = 0; i < Town.Things.Length; i++)
                {
                    var t = Town.Things[i];
                    if (Broken[i] || t.In >= 0 && t.In != g.Open) continue;
                    var n = Town.Of(t.What);
                    bool round = n.Trunk > 0f || t.What == Kind.Bush;
                    var near = round ? t.At : new Vector2(Mathf.Clamp(at.x, t.At.x - t.Half.x, t.At.x + t.Half.x), Mathf.Clamp(at.y, t.At.y - t.Half.y, t.At.y + t.Half.y));
                    if (Beside(near, g.Doing, at) > (round ? n.Trunk + (g.Doing == Strike.Palm ? 0f : n.Half.x * 0.6f) : 0f)) continue;
                    Broken[i] = true;
                    stung |= n.Sharp;
                    sheltered |= n.Shelter && Town.Within(r.At, t, 0.1f);
                    Say(Happening.Broke, t.At, i);
                }
                if (stung) { g.Hurt = Rules.HurtTime; g.Doing = Strike.None; Say(Happening.Ow, at); }
                for (int i = 0; i < Rules.Wagons; i++)
                {
                    Train.Wagon(i, out var w, out _);
                    if (Town.HouseAt(w) < 0 && Beside(w, stung ? Strike.Palm : g.Doing, at) < 0.6f) { if (r.Riding >= 0) sheltered = true; Derail(i); break; }
                }
                if (Decoy.Left > 0f && Beside(Decoy.At, g.Doing, at) < 0.2f) Decoy.Left = 0f;

                bool safe = r.Sunk > 0.5f || Indoors(r.At);
                float off = Beside(r.At, g.Doing == Strike.None ? Strike.Palm : g.Doing, at);
                if (!safe && !sheltered && !stung && off < Rules.Radius * 0.4f)
                {
                    Outcome = 1; r.Riding = -1;
                    Say(Happening.Squashed, r.At);
                    return;
                }
                if (!safe && off < Rules.NearMiss * (g.Doing == Strike.Finger ? 0.45f : 1f) && r.Shield <= 0f && r.Riding < 0)
                {
                    Fall(Rules.KnockTime);
                    var away = r.At - at;
                    r.Going = away.normalized * (sheltered ? 0f : 5f);
                    Say(Happening.Knocked, r.At);
                }
            }
            if (!fist) return;
            // Everything on the table jumps, and squeaks unless it was ready for it.
            bool near2 = (r.At - at).magnitude < 9f, braced = r.Duck || r.Going.magnitude < 0.5f && !near2;
            if (braced || r.Riding >= 0) return;
            r.Rattled = Rules.FistShows;
            if (r.Shield <= 0f && r.Hop <= 0f) Fall(Rules.RattleTime);
            Say(Happening.Rattle, r.At);
        }

        void Fall(float seconds)
        {
            var r = Runner;
            r.Down = Mathf.Max(r.Down, seconds); r.Shield = seconds + Rules.ShieldTime;
            r.Dive = 0f;
        }

        // ---------------------------------------------------------------- the tiny one

        void Move(Pad pad, float dt)
        {
            var r = Runner;
            r.Yaw = Mathf.Repeat(r.Yaw + pad.Look.x, 360f);
            r.Pitch = Mathf.Clamp(r.Pitch - pad.Look.y, -70f, 60f);
            r.Shield = Mathf.Max(0f, r.Shield - dt); r.DiveRest = Mathf.Max(0f, r.DiveRest - dt); r.Rattled = Mathf.Max(0f, r.Rattled - dt);
            bool use = pad.Fire && !oldTiny.Fire;

            if (r.Riding >= 0)
            {
                Train.Wagon(r.Riding, out var at, out float yaw);
                r.At = at; r.Going = Heading(yaw) * Train.Speed; r.Low = Mathf.MoveTowards(r.Low, pad.Crouch ? 1f : 0.35f, dt * 6f); r.Duck = pad.Crouch;
                if (!use && !(pad.Jump && !oldTiny.Jump) || Town.HouseAt(at) >= 0) return;
                r.Riding = -1;
                r.At = Town.Settle(Side(at, yaw, pad.Move.sqrMagnitude > 0.1f ? Wish(pad) : Heading(r.Yaw)), Rules.Radius, false, Broken);
                r.Going = Vector2.zero;
                Say(Happening.Off, r.At);
                return;
            }

            if (r.Hop > 0f) // up over the edge of a crack
            {
                r.Hop -= dt;
                float t = Mathf.Clamp01(1f - r.Hop / Rules.ClimbTime);
                r.At = Vector2.Lerp(r.HopFrom, r.HopTo, t);
                r.Sunk = 1f - Mathf.Clamp01(t * 1.6f);
                if (r.Hop <= 0f) { r.Crack = -1; r.Sunk = 0f; r.Hop = 0f; }
                return;
            }

            if (r.Down > 0f)
            {
                r.Down = Mathf.Max(0f, r.Down - dt);
                r.Low = Mathf.MoveTowards(r.Low, 1f, dt * 9f);
                r.Going = Vector2.MoveTowards(r.Going, Vector2.zero, 14f * dt);
                Go(dt, true);
                return;
            }

            if (use)
            {
                int w = r.InCrack ? -1 : Boardable(r.At);
                if (w >= 0) { r.Riding = w; r.Dive = 0f; r.Sunk = 0f; r.Crack = -1; Say(Happening.Aboard, r.At, w); return; }
                if (r.Decoys > 0 && Decoy.Left <= 0f && r.Dive <= 0f)
                {
                    r.Decoys--;
                    Decoy.At = r.At; Decoy.Yaw = r.Yaw; Decoy.Left = Rules.DecoyTime;
                    Say(Happening.Windup, r.At);
                }
            }

            if (r.Dive > 0f)
            {
                r.Dive = Mathf.Max(0f, r.Dive - dt);
                r.Going = r.Diving ? r.DiveWay * Rules.DiveSpeed : Vector2.MoveTowards(r.Going, Vector2.zero, 60f * dt);
                r.Low = Mathf.MoveTowards(r.Low, 1f, dt * 12f);
                Go(dt, true);
                return;
            }

            var wish = Wish(pad);
            bool jump = pad.Jump && !oldTiny.Jump;
            if (jump && !r.InCrack && r.DiveRest <= 0f)
            {
                r.DiveWay = wish.sqrMagnitude > 0.05f ? wish.normalized : Heading(r.Yaw);
                r.Dive = Rules.DiveTime + Rules.DiveLie; r.DiveRest = Rules.DiveWait;
                Say(Happening.Dive, r.At);
                return;
            }

            // Under a car they can't get up.
            r.Duck = pad.Crouch || !r.InCrack && !Town.Free(r.At, Rules.Radius, false, Broken) && Town.Free(r.At, Rules.Radius, true, Broken);
            r.Low = Mathf.MoveTowards(r.Low, r.Duck ? 1f : 0f, dt * 6f);
            float top = r.Duck ? Rules.SneakSpeed : r.InCrack ? Rules.CrackSpeed : Rules.RunSpeed;
            r.Going = Vector2.MoveTowards(r.Going, wish * top, Rules.Push * dt);
            if (r.InCrack) Squeeze(wish, jump, dt); else Go(dt, r.Duck);

            float speed = r.Going.magnitude;
            stride += speed * dt;
            if (stride > (r.Duck ? 1f : 1.25f)) { stride = 0f; Say(Happening.Step, r.At, r.Duck ? 0.25f : r.InCrack ? 0.5f : 1f); }
        }

        Vector2 Wish(Pad pad)
        {
            Vector2 ahead = Heading(Runner.Yaw), right = new Vector2(ahead.y, -ahead.x), m = Vector2.ClampMagnitude(pad.Move, 1f);
            return right * m.x + ahead * m.y;
        }

        /// <summary>Across the ground, round what's in the way, and down into any crack in it.</summary>
        void Go(float dt, bool low)
        {
            var r = Runner;
            if (r.InCrack) { Squeeze(Vector2.zero, false, dt); return; }
            var before = r.At;
            r.At = Town.Settle(PastTrain(before + r.Going * dt, dt), Rules.Radius, low, Broken);
            // Against a wall there's no speed left.
            if (dt > 0f) { var real = (r.At - before) / dt; if (real.magnitude < r.Going.magnitude) r.Going = Vector2.Lerp(r.Going, real, 0.5f); }
            if (r.Diving || Town.ToCrack(r.At, out var middle, out int which) > Rules.CrackHalf * 0.62f) return;
            r.Crack = which; r.Pushing = 0f; r.Dive = 0f;
            r.HopTo = middle;
            Say(Happening.Drop, r.At);
        }

        /// <summary>Along a crack, and out of it for whoever keeps pushing against its side.</summary>
        void Squeeze(Vector2 wish, bool jump, float dt)
        {
            var r = Runner;
            r.Sunk = Mathf.MoveTowards(r.Sunk, 1f, dt / Rules.DropTime);
            var p = r.At + r.Going * dt;
            const float room = Rules.CrackHalf - Rules.Radius;
            float off = Town.ToCrack(p, out var middle, out int which);
            r.Crack = which;
            var side = off > 1e-4f ? (p - middle) / off : Vector2.zero;
            bool against = off > room;
            if (against) p = middle + side * room;
            r.At = p;
            bool pushing = against && Vector2.Dot(wish, side) > 0.5f;
            r.Pushing = pushing ? r.Pushing + dt : 0f;
            if (r.Sunk < 1f || !(r.Pushing > 0.16f || jump && wish.sqrMagnitude > 0.1f)) return;
            if (jump && !pushing) side = wish.normalized;
            for (int i = 0; i < 3; i++) // straight out, or a little to one side if something stands there
            {
                float a = i == 0 ? 0f : i == 1 ? 40f : -40f;
                var to = middle + Heading(Bearing(side) + a) * (Rules.CrackHalf + Rules.Radius + 0.1f);
                if (Town.ToCrack(to, out _, out _) < Rules.CrackHalf || !Town.Free(to, Rules.Radius, false, Broken)) continue;
                r.HopFrom = r.At; r.HopTo = to; r.Hop = Rules.ClimbTime; r.Pushing = 0f; r.Going = Vector2.zero;
                Say(Happening.Climb, r.At);
                return;
            }
        }

        void Pick(float dt)
        {
            var r = Runner;
            int near = -1;
            for (int i = 0; i < Gems.Length && near < 0; i++)
                if (!Got[i] && (Gems[i] == Town.TrainGem ? r.Riding == Town.GemWagon : r.Riding < 0 && r.Sunk < 0.5f && (GemAt(i) - r.At).magnitude < Rules.GemReach)) near = i;
            if (near != r.Digging) { r.Digging = near; r.Dug = 0f; if (near >= 0) Say(Happening.Dig, r.At, near); }
            if (near < 0 || r.Down > 0f) return;
            r.Dug += dt / Rules.GemTime;
            if (r.Dug < 1f) return;
            Got[near] = true;
            r.Gems++; r.Digging = -1; r.Dug = 0f;
            Say(Happening.Gem, r.At, r.Gems);
            if (r.Gems < Rules.Needed) { Tell(r.At); return; }
            Outcome = 2;
            Say(Happening.Enough, r.At);
        }

        /// <summary>Gives the giant a general idea: a ring with the place in it, but hardly ever in the middle of it.</summary>
        void Tell(Vector2 at)
        {
            var p = at + Heading(360f * (float)Luck.NextDouble()) * (Rules.HintWide * 0.85f * Mathf.Sqrt((float)Luck.NextDouble()));
            Hint.At = new Vector2(Mathf.Clamp(p.x, -Town.East, Town.East), Mathf.Clamp(p.y, -Town.North, Town.North));
            Hint.Left = Rules.HintTime;
        }

        void Wind(float dt)
        {
            var d = Decoy;
            if (d.Left <= 0f) return;
            d.Left -= dt;
            var to = d.At + Heading(d.Yaw) * Rules.DecoySpeed * dt;
            var kept = Town.Settle(to, Rules.Radius, false, Broken);
            if ((kept - to).magnitude > Rules.DecoySpeed * dt * 0.4f) d.Yaw += 100f + 160f * (float)Luck.NextDouble();
            d.At = kept;
        }

        // ---------------------------------------------------------------- who sees what

        /// <summary>How well the giant sees something there: 0 not at all, 1 plainly.</summary>
        public float Watched(Vector2 p, float height)
        {
            var eye = Giant.Eye;
            var spot = new Vector3(p.x, height, p.y);
            float off = Vector3.Angle(new Vector3(Giant.Aim.x, 0f, Giant.Aim.y) - eye, spot - eye);
            if (off > Rules.ViewWide) return 0f;
            int house = Town.HouseAt(p);
            if (house >= 0 && house != Giant.Open || Town.Under(p, Broken) >= 0) return 0f;
            return Town.Sees(eye, spot, Giant.Open, Broken) ? 1f - 0.6f * Mathf.InverseLerp(Rules.ViewSharp, Rules.ViewWide, off) : 0f;
        }

        void Notice(float dt)
        {
            var r = Runner;
            float plain = r.Sunk > 0.5f ? 0f : Watched(r.At, Mathf.Max(0.25f, r.Height));
            r.Exposed = plain > 0f;
            float speed = r.Riding >= 0 ? 0f : r.Going.magnitude;
            r.Posing = false;
            if (r.Exposed && speed < 0.3f && r.Riding < 0 && r.Down <= 0f && r.Shown <= 0f)
                for (int i = 0; i < Town.Things.Length && !r.Posing; i++) r.Posing = Town.Things[i].What == Kind.Figure && !Broken[i] && (Town.Things[i].At - r.At).magnitude < Rules.CrowdReach;

            if (r.Shown > 0f)
            {
                r.Shown = r.Exposed ? Rules.SpottedHold : r.Shown - dt;
                if (r.Shown > 0f) return;
                r.Shown = 0f; r.Seen = 0.35f;
                Say(Happening.Lost, r.At);
                return;
            }
            if (r.Exposed && !r.Posing)
            {
                float time = speed < 0.3f ? Rules.NoticeStill : r.Duck ? Rules.NoticeSneak : Rules.NoticeRun;
                r.Seen += dt / time * plain * (r.Riding >= 0 ? Rules.WagonHides * Rules.NoticeStill / Rules.NoticeRun : 1f);
            }
            else r.Seen = Mathf.Max(0f, r.Seen - dt / Rules.ForgetTime * (r.Posing ? 0.4f : 1f));
            if (r.Seen < 1f) return;
            r.Seen = 1f; r.Shown = Rules.SpottedHold;
            Say(Happening.Spotted, r.At);
        }
    }
}
