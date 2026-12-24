using System;
using System.Collections.Generic;
using UnityEngine;

namespace Robbery.Sim
{
    public sealed class Burglar
    {
        public Vector2 At, Going;
        public float Yaw, Pitch;
        /// <summary>0 upright, 1 down low.</summary>
        public float Duck;
        /// <summary>Seconds left of each.</summary>
        public float Slide, SlideWait, Stun, Safe, Rush;
        public Vector2 SlideWay;
        public int Smokes = Rules.Smokes;
        public bool Blackout = true;
        /// <summary>Each gets them out of one pair of cuffs.</summary>
        public int Flashbangs = Rules.Flashbangs;
        public readonly List<int> Carried = new List<int>();
        /// <summary>The case being cut or the exit being forced, or -1.</summary>
        public int Cutting = -1, Forcing = -1;
        /// <summary>How close a camera is to raising the alarm, 0 to 1.</summary>
        public float Seen;
        public float Tall => Mathf.Lerp(Rules.StandTall, Rules.DuckTall, Duck);
        public float Eye => Mathf.Lerp(Rules.StandEye, Rules.DuckEye, Duck);
        public int Worth { get { int n = 0; foreach (int l in Carried) n += HeistSim.Worth(l); return n; } }
        public bool Loud => Duck < 0.5f && Slide <= 0f && Going.magnitude > 3.2f;
    }

    public sealed class Watchman
    {
        public Vector2 At, Going;
        public float Yaw, Pitch;
        /// <summary>Seconds left of each.</summary>
        public float DartWait, Lunge, LungeWait, Stumble, Dazed, LockWait, TorchOut;
        public Vector2 LungeWay;
        /// <summary>Looking through a camera instead of their own eyes, and which one.</summary>
        public bool OnScreens;
        public int Screen;
        public bool TorchOn => TorchOut <= 0f;
    }

    /// <summary>
    /// The whole game without any scene objects: Museum is the place, this is what happens in it. The host runs it and
    /// HeistState copies out what both machines need to draw it.
    /// </summary>
    public sealed class HeistSim
    {
        public struct Cloud { public Vector2 At; public float Left; }
        public struct Dart { public Vector3 At, Way; public float Left; }

        public readonly Burglar Thief = new Burglar();
        public readonly Watchman Guard = new Watchman();
        public readonly System.Random Luck;

        /// <summary>Seconds until the police arrive.</summary>
        public float Clock = Rules.StealSeconds;
        public float Time;
        /// <summary>How long ago the lockdown began, or -1.</summary>
        public float Lockdown = -1f;
        public bool Locked => Lockdown >= 0f;
        /// <summary>Seconds left of the power cut.</summary>
        public float Dark;

        /// <summary>Which loot is on show this time, how far its glass is cut (0 to 1), and whether it's gone.</summary>
        public readonly bool[] OnShow = new bool[Museum.Cases.Length], Gone = new bool[Museum.Cases.Length];
        public readonly float[] Cut = new float[Museum.Cases.Length];
        readonly float[] caseAlarm = new float[Museum.Cases.Length];
        /// <summary>How far down each grille is (0 to 1), and how long it is still meant to be shut.</summary>
        public readonly float[] Shut = new float[Museum.Doors], Hold = new float[Museum.Doors];
        /// <summary>Which ways out open at the lockdown, and how far each has been forced.</summary>
        public readonly bool[] Usable = new bool[Museum.Exits.Length];
        public readonly float[] Forced = new float[Museum.Exits.Length];
        /// <summary>Where each camera points now, in degrees, and which of them sees the thief (-1 = none).</summary>
        public readonly float[] WatcherYaw = new float[Museum.Watchers.Length];
        readonly float[] sweep = new float[Museum.Watchers.Length];
        public int SeenBy = -1;
        /// <summary>What the guard knows: where the thief was last given away, and how long the mark still shows.</summary>
        public Vector2 AlertAt;
        public float Alert;
        /// <summary>Loot lying on the floor, or -1.</summary>
        public int Fallen = -1;
        public Vector2 FallenAt;
        float fallenWait;
        public readonly List<Cloud> Clouds = new List<Cloud>();
        public Dart Flying;
        public bool DartInAir;

        /// <summary>The latest things that happened: number n is at [n % Kept].</summary>
        public const int Kept = 12;
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        /// <summary>0 = still going, 1 = the thief got away, 2 = the thief was caught, 3 = the police came first.</summary>
        public int Outcome;

        Pad oldThief, oldGuard;
        float stride;

        public static int Worth(int loot) => loot == Museum.Star ? 2 : 1;

        public HeistSim(int seed)
        {
            Luck = new System.Random(seed);
            // The Star, and five of the other seven.
            var others = new List<int>();
            for (int i = 0; i < Museum.Cases.Length; i++) if (i != Museum.Star) others.Add(i);
            Shuffle(others);
            OnShow[Museum.Star] = true;
            for (int i = 0; i < Rules.OnShow - 1; i++) OnShow[others[i]] = true;

            // In through one door, and out through two others.
            var ways = new List<int> { 0, 1, 2, 3 };
            Shuffle(ways);
            var way = Museum.Exits[ways[0]];
            Thief.At = way.At + Heading(way.In) * 1.2f;
            Thief.Yaw = way.In;
            Usable[ways[1]] = Usable[ways[2]] = true;

            // The guard is on the far side of the building.
            var from = new Paths();
            from.Measure(Thief.At);
            float best = -1f;
            for (int k = 0; k < 40; k++)
            {
                int c = Paths.Floor[Luck.Next(Paths.Floor.Count)];
                float far = Mathf.Min(from.Map[c], 34f) + (float)Luck.NextDouble() * 3f;
                if (far > best) { best = far; Guard.At = Paths.Point(c); }
            }
            Guard.Yaw = Bearing(-Guard.At);
            for (int i = 0; i < sweep.Length; i++) sweep[i] = (float)Luck.NextDouble() * Rules.SweepSeconds;
            Sweep(0f);
        }

        void Shuffle(List<int> l)
        {
            for (int i = l.Count - 1; i > 0; i--) { int j = Luck.Next(i + 1); (l[i], l[j]) = (l[j], l[i]); }
        }

        public static Vector2 Heading(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        public static float Bearing(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
        public static Vector3 Up(Vector2 p, float y) => new Vector3(p.x, y, p.y);

        void Note(Happening kind, Vector2 at, float what = 0f)
        {
            Moments[MomentCount % Kept] = new Moment { Kind = kind, At = at, What = what };
            MomentCount++;
        }

        // ---------------------------------------------------------------- every step

        public void Step(Pad thief, Pad guard, float dt)
        {
            if (Outcome != 0) return;
            Time += dt;
            Clock -= dt;
            if (Locked) Lockdown += dt;
            if (Dark > 0f && (Dark -= dt) <= 0f) { Dark = 0f; Note(Happening.PowerBack, Vector2.zero); }
            Alert = Mathf.Max(0f, Alert - dt);
            for (int i = Clouds.Count - 1; i >= 0; i--)
            {
                var c = Clouds[i];
                c.Left -= dt;
                if (c.Left <= 0f) Clouds.RemoveAt(i); else Clouds[i] = c;
            }

            Grilles(dt);
            Sweep(dt);
            MoveThief(thief, dt);
            MoveGuard(guard, dt);
            Watch(dt);
            Lasers();
            Steal(thief, dt);
            Floor(dt);
            FlyDart(dt);
            Escape(thief, dt);
            oldThief = thief; oldGuard = guard;
            if (Outcome == 0 && Clock <= 0f) { Clock = 0f; Outcome = 3; Note(Happening.TimeUp, Thief.At); }
        }

        // ---------------------------------------------------------------- the thief

        Vector2 thiefWas;

        void MoveThief(Pad pad, float dt)
        {
            var t = Thief;
            thiefWas = t.At;
            t.Yaw = Mathf.Repeat(t.Yaw + pad.Look.x, 360f);
            t.Pitch = Mathf.Clamp(t.Pitch + pad.Look.y, -80f, 80f);
            t.Stun = Mathf.Max(0f, t.Stun - dt);
            t.Safe = Mathf.Max(0f, t.Safe - dt);
            t.Rush = Mathf.Max(0f, t.Rush - dt);
            t.SlideWait = Mathf.Max(0f, t.SlideWait - dt);

            var wish = Wish(pad, t.Yaw);
            if (pad.Jump && t.SlideWait <= 0f && t.Slide <= 0f)
            {
                t.SlideWay = wish.sqrMagnitude > 0.05f ? wish.normalized : Heading(t.Yaw);
                t.Slide = Rules.SlideTime;
                t.SlideWait = Rules.SlideWait;
                Note(Happening.Slide, t.At);
            }
            if (t.Slide > 0f)
            {
                t.Slide = Mathf.Max(0f, t.Slide - dt);
                t.SlideWay = Vector2.Lerp(t.SlideWay, wish.sqrMagnitude > 0.05f ? wish.normalized : t.SlideWay, dt * 1.5f).normalized;
                t.Going = t.SlideWay * Rules.SlideSpeed * Mathf.Lerp(0.72f, 1f, t.Slide / Rules.SlideTime);
            }
            else
            {
                float speed = (t.Duck > 0.4f || pad.Crouch ? Rules.SneakSpeed : Rules.RunSpeed) * (t.Rush > 0f ? Rules.RushFactor : 1f) * (t.Stun > 0f ? Rules.StunFactor : 1f);
                if (t.Cutting >= 0 || t.Forcing >= 0) speed = Rules.CutSpeed;
                t.Going = Vector2.MoveTowards(t.Going, wish * speed, 48f * dt);
            }
            // Nobody can stand up under a grille that is on its way down.
            bool low = pad.Crouch || t.Slide > 0f || Under(t.At);
            t.Duck = Mathf.MoveTowards(t.Duck, low ? 1f : 0f, dt / (t.Slide > 0f ? 0.09f : 0.16f));
            t.At = Walk(t.At, t.Going, t.Tall, dt);

            if (t.Loud && (stride += t.Going.magnitude * dt) > Rules.StepLength) { stride = 0f; Note(Happening.Footstep, t.At); }

            if (pad.Reload && !oldThief.Reload && t.Smokes > 0 && t.Stun <= 0f)
            {
                t.Smokes--;
                Clouds.Add(new Cloud { At = t.At, Left = Rules.SmokeTime });
                Note(Happening.Smoke, t.At);
            }
            if (pad.Aim && !oldThief.Aim && t.Blackout)
            {
                t.Blackout = false;
                Dark = Rules.BlackoutTime;
                Guard.TorchOut = Rules.TorchOutTime;
                Guard.OnScreens = false;
                t.Seen = 0f; SeenBy = -1;
                for (int i = 0; i < Hold.Length; i++) Hold[i] = 0f;
                Note(Happening.Blackout, t.At);
            }
        }

        static Vector2 Wish(Pad pad, float yaw)
        {
            Vector2 ahead = Heading(yaw), right = new Vector2(ahead.y, -ahead.x);
            return Vector2.ClampMagnitude(right * pad.Move.x + ahead * pad.Move.y, 1f);
        }

        /// <summary>Is this spot below a grille too low to stand up under?</summary>
        bool Under(Vector2 p)
        {
            for (int i = 0; i < Shut.Length; i++)
            {
                if (!Museum.Blocks(Shut[i], Rules.StandTall)) continue;
                var off = p - Museum.AllDoors[i].At;
                if (Museum.AllDoors[i].Across) off = new Vector2(off.y, off.x);
                if (Mathf.Abs(off.x) < Museum.DoorHalf && Mathf.Abs(off.y) < Rules.Radius + 0.1f) return true;
            }
            return false;
        }

        Vector2 Walk(Vector2 at, Vector2 going, float tall, float dt)
        {
            var move = going * dt;
            int parts = Mathf.Max(1, Mathf.CeilToInt(move.magnitude / 0.12f));
            for (int i = 0; i < parts; i++) at = Museum.Settle(at + move / parts, Rules.Radius, tall, Shut);
            return at;
        }

        void Steal(Pad pad, float dt)
        {
            var t = Thief;
            t.Cutting = -1;
            if (!pad.Fire || t.Stun > 0f || t.Slide > 0f) return;
            int c = CaseInReach();
            if (c < 0) return;
            t.Cutting = c;
            Cut[c] += dt / (c == Museum.Star ? Rules.StarTime : Rules.CutTime);
            if (Cut[c] < 1f) return;
            Cut[c] = 1f;
            Gone[c] = true;
            t.Cutting = -1;
            Note(Happening.GlassCut, Museum.Cases[c], c);
            Collect(c);
            if (!Locked) caseAlarm[c] = Rules.CaseAlarmDelay; else Raise(Museum.Cases[c]);
        }

        /// <summary>The case in front of the thief, or -1.</summary>
        public int CaseInReach()
        {
            int best = -1;
            float near = Rules.Reach;
            for (int i = 0; i < Museum.Cases.Length; i++)
            {
                if (!OnShow[i] || Gone[i]) continue;
                var to = Museum.Cases[i] - Thief.At;
                if (to.magnitude < near && Mathf.Abs(Mathf.DeltaAngle(Thief.Yaw, Bearing(to))) < 70f) { near = to.magnitude; best = i; }
            }
            return best;
        }

        void Collect(int loot)
        {
            Thief.Carried.Add(loot);
            Note(Happening.Taken, Thief.At, loot);
            if (Locked || Thief.Worth < Rules.Need) return;
            Lockdown = 0f;
            Clock = Rules.EscapeSeconds;
            // A third of the building shuts for good, but never so that a room can't be reached.
            var doors = new List<int>();
            for (int i = 0; i < Museum.Doors; i++) doors.Add(i);
            Shuffle(doors);
            int closed = 0;
            foreach (int d in doors)
            {
                if (closed == 3) break;
                if ((Museum.AllDoors[d].At - Thief.At).magnitude < 3f || (Museum.AllDoors[d].At - Guard.At).magnitude < 3f) continue;
                sealed_[d] = true;
                if (Joined()) closed++; else sealed_[d] = false;
            }
            Note(Happening.Lockdown, Thief.At);
            Raise(Thief.At);
        }

        readonly bool[] sealed_ = new bool[Museum.Doors];
        /// <summary>Shut until the end of the round.</summary>
        public bool Sealed(int door) => sealed_[door];

        /// <summary>Every room still has two doors, and there is a way from each to all the others.</summary>
        bool Joined()
        {
            var ways = new int[Museum.Rooms];
            var group = new int[Museum.Rooms];
            for (int r = 0; r < group.Length; r++) group[r] = r;
            for (int d = 0; d < Museum.Doors; d++)
            {
                if (sealed_[d]) continue;
                int a = Museum.AllDoors[d].A, b = Museum.AllDoors[d].B, from = group[a], to = group[b];
                ways[a]++; ways[b]++;
                for (int r = 0; r < group.Length; r++) if (group[r] == from) group[r] = to;
            }
            for (int r = 0; r < group.Length; r++) if (group[r] != group[0] || ways[r] < 2) return false;
            return true;
        }

        void Escape(Pad pad, float dt)
        {
            var t = Thief;
            t.Forcing = -1;
            for (int i = 0; i < Usable.Length; i++)
            {
                var to = Museum.Exits[i].At - t.At;
                bool here = Locked && Usable[i] && t.Worth >= Rules.Need && t.Stun <= 0f && t.Slide <= 0f && to.magnitude < Rules.ExitReach;
                if (!here || !pad.Fire) { if (Forced[i] > 0f) Forced[i] = Mathf.Max(0f, Forced[i] - dt * 0.15f); continue; }
                t.Forcing = i;
                float before = Forced[i];
                Forced[i] += dt / Rules.ExitTime;
                if (before < 0.12f && Forced[i] >= 0.12f) { Note(Happening.ExitForced, Museum.Exits[i].At, i); Raise(t.At); }
                if (Forced[i] < 1f) continue;
                Forced[i] = 1f;
                Outcome = 1;
                Note(Happening.Escaped, t.At, i);
                return;
            }
        }

        /// <summary>The thief dropped something: whoever gets to it first has it.</summary>
        void Floor(float dt)
        {
            if (Fallen < 0) return;
            fallenWait -= dt;
            if (fallenWait <= 0f && (Thief.At - FallenAt).magnitude < 0.95f && Thief.Stun <= 0f)
            {
                int loot = Fallen;
                Fallen = -1;
                Note(Happening.PickedUp, FallenAt, loot);
                Collect(loot);
            }
            else if (fallenWait <= 0f && Guard.Dazed <= 0f && !Guard.OnScreens && (Guard.At - FallenAt).magnitude < 0.95f)
            {
                // Back in its case, but the glass is still half cut.
                Gone[Fallen] = false;
                Cut[Fallen] = 0.5f;
                Note(Happening.Recovered, FallenAt, Fallen);
                Fallen = -1;
            }
        }

        // ---------------------------------------------------------------- the guard

        void MoveGuard(Pad pad, float dt)
        {
            var g = Guard;
            g.DartWait = Mathf.Max(0f, g.DartWait - dt);
            g.LungeWait = Mathf.Max(0f, g.LungeWait - dt);
            g.Stumble = Mathf.Max(0f, g.Stumble - dt);
            g.Dazed = Mathf.Max(0f, g.Dazed - dt);
            g.LockWait = Mathf.Max(0f, g.LockWait - dt);
            g.TorchOut = Mathf.Max(0f, g.TorchOut - dt);

            bool screens = pad.Aim && g.Dazed <= 0f && g.Lunge <= 0f && Dark <= 0f;
            if (screens && !g.OnScreens)
            {
                // Start with the camera that has something to show, or the last one looked through.
                if (SeenBy >= 0) g.Screen = SeenBy;
                Note(Happening.ScreenOn, g.At, g.Screen);
            }
            if (pad.Aim && !oldGuard.Aim && Dark > 0f) Note(Happening.Denied, g.At);
            g.OnScreens = screens;

            if (pad.Reload && !oldGuard.Reload) Lock(g.OnScreens ? Museum.Watchers[g.Screen].Room : Museum.RoomAt(g.At));

            if (g.OnScreens)
            {
                if (pad.Fire && !oldGuard.Fire) { g.Screen = (g.Screen + 1) % Museum.Watchers.Length; Note(Happening.ScreenNext, g.At, g.Screen); }
                // The mouse turns the camera instead of the guard's head.
                float limit = Museum.Watchers[g.Screen].Swing + 14f, middle = Museum.Watchers[g.Screen].Turn;
                WatcherYaw[g.Screen] = middle + Mathf.Clamp(Mathf.DeltaAngle(middle, WatcherYaw[g.Screen] + pad.Look.x), -limit, limit);
                g.Going = Vector2.MoveTowards(g.Going, Vector2.zero, 60f * dt);
                g.At = Walk(g.At, g.Going, Rules.StandTall, dt);
                return;
            }

            g.Yaw = Mathf.Repeat(g.Yaw + pad.Look.x, 360f);
            g.Pitch = Mathf.Clamp(g.Pitch + pad.Look.y, -80f, 80f);
            var wish = Wish(pad, g.Yaw);
            if (pad.Jump && g.Lunge <= 0f && g.LungeWait <= 0f && g.Dazed <= 0f && g.Stumble <= 0f)
            {
                g.LungeWay = Heading(g.Yaw);
                g.Lunge = Rules.LungeTime;
                g.LungeWait = Rules.LungeWait;
                Note(Happening.Lunge, g.At);
            }
            var to = Thief.At - g.At;
            bool touch = Thief.Safe <= 0f && Museum.Sees(Up(g.At, 1.2f), Up(Thief.At, 0.7f)) && !Grated(g.At, Thief.At);
            float off = Mathf.Abs(Mathf.DeltaAngle(g.Yaw, Bearing(to)));
            if (g.Lunge > 0f)
            {
                g.Lunge -= dt;
                g.Going = g.LungeWay * Rules.LungeSpeed;
                if (touch && to.magnitude < Rules.GrabReach && off < 75f) { Grab(); return; }
                if (g.Lunge <= 0f) { g.Lunge = 0f; g.Stumble = Rules.StumbleTime; Note(Happening.Stumble, g.At); }
            }
            else
            {
                float speed = Rules.GuardSpeed * (g.Dazed > 0f ? Rules.DazedFactor : g.Stumble > 0f ? Rules.StumbleFactor : 1f);
                g.Going = Vector2.MoveTowards(g.Going, wish * speed, 46f * dt);
            }
            g.At = Walk(g.At, g.Going, Rules.StandTall, dt);

            if (!pad.Fire || oldGuard.Fire || g.Dazed > 0f || g.Lunge > 0f) return;
            if (touch && to.magnitude < Rules.FireGrabReach && off < 50f) { Grab(); return; }
            if (g.DartWait > 0f) { Note(Happening.Denied, g.At); return; }
            g.DartWait = Rules.DartWait;
            var way = Quaternion.Euler(-g.Pitch, g.Yaw, 0f) * Vector3.forward;
            Flying = new Dart { At = Up(g.At, Rules.GuardEye - 0.12f) + way * 0.35f, Way = way, Left = Rules.DartRange };
            DartInAir = true;
            Note(Happening.DartFired, g.At);
        }

        /// <summary>Is there a lowered grille on the line between two people?</summary>
        bool Grated(Vector2 a, Vector2 b)
        {
            for (int i = 0; i < Shut.Length; i++)
            {
                if (!Museum.Blocks(Shut[i], 1.2f)) continue;
                var d = Museum.AllDoors[i];
                float from = d.Across ? a.x - d.At.x : a.y - d.At.y, to = d.Across ? b.x - d.At.x : b.y - d.At.y;
                if (from * to > 0f) continue;
                float t = from / (from - to), side = d.Across ? Mathf.Lerp(a.y, b.y, t) - d.At.y : Mathf.Lerp(a.x, b.x, t) - d.At.x;
                if (Mathf.Abs(side) < Museum.DoorHalf) return true;
            }
            return false;
        }

        void Grab()
        {
            var t = Thief; var g = Guard;
            g.Lunge = 0f;
            if (t.Flashbangs <= 0)
            {
                Outcome = 2;
                Note(Happening.Busted, t.At);
                return;
            }
            t.Flashbangs--;
            t.Stun = t.Slide = 0f;
            t.Safe = Rules.DazedTime + 0.4f;
            t.Rush = Rules.RushTime;
            t.SlideWait = 0f;
            g.Dazed = Rules.DazedTime;
            g.Going = Vector2.zero;
            g.DartWait = Mathf.Max(g.DartWait, Rules.DazedTime);
            Note(Happening.Flashbang, t.At);
            if (t.Carried.Count == 0) return;
            // The last thing taken spills onto the floor between them.
            if (Fallen >= 0) { Gone[Fallen] = false; Cut[Fallen] = 0.5f; }
            Fallen = t.Carried[t.Carried.Count - 1];
            t.Carried.RemoveAt(t.Carried.Count - 1);
            var away = (t.At - g.At).normalized;
            FallenAt = Museum.Settle(t.At + away * 0.9f, 0.3f, 0.5f, Shut);
            fallenWait = 0.45f;
            Note(Happening.Dropped, FallenAt, Fallen);
        }

        void FlyDart(float dt)
        {
            if (!DartInAir) return;
            float far = Mathf.Min(Rules.DartSpeed * dt, Flying.Left);
            Vector3 a = Flying.At, b = a + Flying.Way * far;
            float wall = Museum.Cast(a, b);
            // Where along the way does it pass closest to the thief?
            var t = Thief;
            var flat = new Vector2(b.x - a.x, b.z - a.z);
            float at = Mathf.Clamp(Vector2.Dot(t.At - new Vector2(a.x, a.z), flat) / Mathf.Max(flat.sqrMagnitude, 1e-6f), 0f, wall);
            var p = Vector3.Lerp(a, b, at);
            if ((new Vector2(p.x, p.z) - t.At).magnitude < Rules.Radius + 0.12f && p.y > 0f && p.y < t.Tall)
            {
                DartInAir = false;
                if (t.Safe > 0f) { Note(Happening.DartMissed, t.At, p.y); return; }
                t.Stun = Rules.StunTime;
                t.Safe = 0f;
                t.Slide = 0f;
                Note(Happening.DartHit, t.At);
                Raise(t.At);
                return;
            }
            Flying.At = Vector3.Lerp(a, b, wall);
            Flying.Left -= far;
            if (wall < 1f || Flying.Left <= 0f || Flying.At.y < 0f)
            {
                DartInAir = false;
                Note(Happening.DartMissed, new Vector2(Flying.At.x, Flying.At.z), Flying.At.y);
            }
        }

        // ---------------------------------------------------------------- the building

        /// <summary>Drop every grille round a room.</summary>
        void Lock(int room)
        {
            if (Guard.LockWait > 0f || Dark > 0f) { Note(Happening.Denied, Guard.At); return; }
            Guard.LockWait = Rules.LockWait;
            for (int i = 0; i < Museum.Doors; i++)
                if (Museum.AllDoors[i].A == room || Museum.AllDoors[i].B == room) Hold[i] = Rules.LockTime + Rules.GrilleFall;
            Note(Happening.GrilleDrop, RoomMiddle(room), room);
        }

        public static Vector2 RoomMiddle(int room) => new Vector2(new[] { -13.5f, 0f, 13.5f }[room % 3], new[] { -11f, 0f, 11f }[room / 3]);

        void Grilles(float dt)
        {
            for (int i = 0; i < Shut.Length; i++)
            {
                Hold[i] = Mathf.Max(0f, Hold[i] - dt);
                bool down = Dark <= 0f && (Hold[i] > 0f || sealed_[i]);
                float before = Shut[i], to = Mathf.MoveTowards(before, down ? 1f : 0f, dt / (down ? Rules.GrilleFall : Rules.GrilleRise));
                // It stops on anyone in its way.
                if (to > before && (InWay(i, Thief.At, Thief.Tall, to) || InWay(i, Guard.At, Rules.StandTall, to))) to = before;
                Shut[i] = to;
                if (before < 1f && to >= 1f) Note(Happening.GrilleShut, Museum.AllDoors[i].At, i);
                else if (before >= 1f && to < 1f) Note(Happening.GrilleOpen, Museum.AllDoors[i].At, i);
            }
        }

        static bool InWay(int door, Vector2 p, float tall, float shut)
        {
            var off = p - Museum.AllDoors[door].At;
            if (Museum.AllDoors[door].Across) off = new Vector2(off.y, off.x);
            return Mathf.Abs(off.x) < Museum.DoorHalf + 0.1f && Mathf.Abs(off.y) < Rules.Radius + 0.08f && Museum.Blocks(shut, tall);
        }

        void Sweep(float dt)
        {
            if (Dark > 0f) return;
            for (int i = 0; i < WatcherYaw.Length; i++)
            {
                if (Guard.OnScreens && Guard.Screen == i) continue; // someone is steering it
                sweep[i] += dt;
                float want = Museum.Watchers[i].Turn + Mathf.Sin(sweep[i] / Rules.SweepSeconds * 2f * Mathf.PI) * Museum.Watchers[i].Swing;
                // Follows whoever it has seen.
                if (SeenBy == i) want = Bearing(Thief.At - Museum.Watchers[i].At);
                float limit = Museum.Watchers[i].Swing + 14f, middle = Museum.Watchers[i].Turn;
                want = middle + Mathf.Clamp(Mathf.DeltaAngle(middle, want), -limit, limit);
                WatcherYaw[i] = dt <= 0f ? want : WatcherYaw[i] + Mathf.Clamp(Mathf.DeltaAngle(WatcherYaw[i], want), -60f * dt, 60f * dt);
            }
        }

        /// <summary>Is there smoke on the line between two points?</summary>
        public bool Smoky(Vector2 a, Vector2 b)
        {
            foreach (var c in Clouds)
            {
                if (c.Left > Rules.SmokeTime - 0.35f || c.Left < 0.7f) continue; // still spreading, or all but gone
                var d = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(c.At - a, d) / Mathf.Max(d.sqrMagnitude, 1e-6f));
                if ((a + d * t - c.At).magnitude < Rules.SmokeRadius * 0.8f) return true;
            }
            return false;
        }

        /// <summary>Can this camera see the thief right now? Each only minds its own room.</summary>
        public bool InView(int watcher)
        {
            var w = Museum.Watchers[watcher];
            var to = Thief.At - w.At;
            return Dark <= 0f && Museum.RoomAt(Thief.At) == w.Room && to.magnitude < Rules.WatcherRange && Mathf.Abs(Mathf.DeltaAngle(WatcherYaw[watcher], Bearing(to))) < Rules.WatcherHalfAngle
                && !Smoky(w.At, Thief.At) && Museum.Sees(Up(w.At, Museum.WatcherTall), Up(Thief.At, Thief.Tall - 0.15f));
        }

        void Watch(float dt)
        {
            int by = -1;
            for (int i = 0; i < Museum.Watchers.Length && by < 0; i++) if (InView(i)) by = i;
            if (by < 0) { Thief.Seen = Mathf.Max(0f, Thief.Seen - dt * 0.7f); SeenBy = -1; }
            else
            {
                float before = Thief.Seen;
                Thief.Seen = Mathf.Min(1f, before + dt / (Thief.Duck > 0.5f ? Rules.SpotDuckTime : Rules.SpotTime));
                if (Thief.Seen >= 1f)
                {
                    if (before < 1f) Note(Happening.Spotted, Thief.At, by);
                    SeenBy = by;
                    AlertAt = Thief.At;
                    Alert = Rules.AlertTime;
                }
            }
            for (int i = 0; i < caseAlarm.Length; i++)
                if (caseAlarm[i] > 0f && (caseAlarm[i] -= dt) <= 0f) { Note(Happening.CaseAlarm, Museum.Cases[i], i); Raise(Museum.Cases[i]); }
        }

        void Raise(Vector2 at) { AlertAt = at; Alert = Rules.AlertTime; }

        public bool LasersOn => Dark <= 0f && !Locked && (!Gone[Museum.Star]);
        float laserWait;

        void Lasers()
        {
            if (Time < laserWait || !LasersOn || Thief.Tall < Rules.LaserHeights[0]) return;
            foreach (int i in Rules.LaserDoors)
            {
                var d = Museum.AllDoors[i];
                float a = d.Across ? thiefWas.x - d.At.x : thiefWas.y - d.At.y, b = d.Across ? Thief.At.x - d.At.x : Thief.At.y - d.At.y;
                float side = d.Across ? Thief.At.y - d.At.y : Thief.At.x - d.At.x;
                if (Mathf.Abs(side) > Museum.DoorHalf || Mathf.Abs(b) > Rules.Radius && a * b > 0f) continue;
                laserWait = Time + 2f;
                Note(Happening.LaserTrip, Thief.At, i);
                Raise(Thief.At);
                return;
            }
        }
    }
}
