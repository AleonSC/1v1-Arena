using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gap.Sim
{
    /// <summary>
    /// The rules of Stopgap, 60 steps a second. Two people in a hurry lay junk from rock to rock until one of them can walk to
    /// the outhouse. Everything that matters is weight and leverage (see World): what holds, holds.
    /// </summary>
    public sealed partial class GapSim
    {
        public const int Kept = 24;

        /// <summary>A piece of junk in play. Which one a slot holds changes when something is lost.</summary>
        public sealed class Thing
        {
            public Body Body;
            public Kind Kind;
            /// <summary>Hangs on a parachute.</summary>
            public bool Chute;
            /// <summary>Who had it last, or -1, and how long ago.</summary>
            public int From = -1;
            public float Since = 99f;
            /// <summary>How cracked it is. At 1 it snaps.</summary>
            public float Wear;
            internal float Heard;
        }

        public readonly Canyon Canyon;
        public readonly World World = new World(Rules.Gravity);
        public readonly Hauler[] Haulers = { new Hauler(), new Hauler() };
        /// <summary>By slot; an empty one is null.</summary>
        public readonly Thing[] Things = new Thing[Rules.MostThings];
        public readonly int Seed;

        /// <summary>Counts from before the start. Clock: seconds left.</summary>
        public float Time, Clock = Rules.Seconds;
        /// <summary>0 while it goes on, 1 or 2 for who won, 3 for a draw.</summary>
        public int Outcome;
        /// <summary>Seconds until the supply plane is back.</summary>
        public float Plane = Rules.FirstDrop;
        public int Drops;

        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        readonly Dictionary<Body, Thing> things = new Dictionary<Body, Thing>();
        readonly Feeler feeler = new Feeler();
        bool lastMinute;
        Dice dice;
        /// <summary>What a thing's turning is slowed by, unless it has been laid.</summary>
        const float loose = 0.4f;

        public GapSim(int seed)
        {
            Seed = seed;
            dice = new Dice(seed + 77);
            Canyon = new Canyon(seed);
            Canyon.Build(World);
            World.MayTouch = MayTouch;
            foreach (var o in Canyon.Strewn())
            {
                Lay(o.Kind, o.At, o.Yaw);
                if (o.At.x != 0f) Lay(o.Kind, new Vector3(-o.At.x, o.At.y, o.At.z), -o.Yaw);
            }
            for (int i = 0; i < 90; i++) World.Step(1f / 60f); // it has lain here for years
            for (int i = 0; i < 2; i++)
            {
                var h = Haulers[i];
                var hull = Hull.Drum(Vector3.zero, 1, Rules.Round, (Rules.Tall - Rules.StepUp) * 0.5f, 8);
                h.Body = World.Add(new Body { Light = 1f / Rules.Weight, Rough = 0f, Drag = 0.05f, Player = i + 1, Tag = -2, Shapes = new[] { new Shape(hull) }, At = Start(i) });
                h.Legs = new Legs { A = h.Body };
                World.Joints.Add(h.Legs);
                h.Pitch = h.AimPitch = -6f;
            }
        }

        static Vector3 Start(int who) => new Vector3(Canyon.Side(who) * Canyon.Lane, Hauler.Middle, Canyon.StartZ);

        void Lay(Kind k, Vector3 at, float yaw)
        {
            var j = Junk.Of(k);
            var face = Geo.Turn(Vector3.up, yaw) * j.Stands;
            at.y = 0.02f + (j.Stands.w == 1f ? j.Half.y : j.Half.z);
            Add(k, at, face);
        }

        public Thing Add(Kind k, Vector3 at, Quaternion face)
        {
            int i = Array.IndexOf(Things, null);
            if (i < 0) return null;
            var t = new Thing { Kind = k, Body = World.Add(Junk.Of(k).Make(k, at, face)) };
            things[t.Body] = t;
            return Things[i] = t;
        }
        public Thing Of(Body b) => b != null && things.TryGetValue(b, out var t) ? t : null;
        public int SlotOf(Body b) { var t = Of(b); return t == null ? -1 : Array.IndexOf(Things, t); }
        void Remove(int i)
        {
            var b = Things[i].Body;
            foreach (var h in Haulers)
            {
                h.Ghosts.Remove(b);
                if (h.Crew.Contains(b) && h.Held != b) h.Crew.Remove(b);
                if (h.Under == b) h.Under = null;
                if (h.Legs != null && h.Legs.B == b) h.Legs.B = null; // or their legs would go with it
            }
            things.Remove(b);
            World.Remove(b);
            Things[i] = null;
        }

        public Hauler Foe(int who) => Haulers[1 - who];
        void Tell(Happening kind, int who, int what, Vector3 at, Vector3 way = default) => Moments[MomentCount++ % Kept] = new Moment { Kind = kind, Who = who, What = what, At = at, Way = way };

        /// <summary>People walk through what they carry, and what they have only just let go of.</summary>
        bool MayTouch(Body a, Body b)
        {
            // What is taped together, being taped or being laid gets in nobody's way.
            if (!a.Still && !b.Still && World.Joined(a, b)) return false;
            if (slides.Count > 0 && (Laying(a) || Laying(b)) || World.Joining(a) || World.Joining(b)) return false;
            if (a.Player == 0 && b.Player == 0) return !(InHands(a) && World.Pegged(b)) && !(InHands(b) && World.Pegged(a)); // what they carry over a bridge doesn't sweep it away
            return Minds(a, b) && Minds(b, a);
        }
        bool InHands(Body b) => Haulers[0].Crew.Contains(b) || Haulers[1].Crew.Contains(b);
        bool Minds(Body who, Body what)
        {
            if (who.Player == 0) return true;
            var h = Haulers[who.Player - 1];
            return !h.Crew.Contains(what) && !h.Ghosts.Contains(what) && !h.Relieved;
        }

        /// <summary>Before the start: both stand and look at the canyon.</summary>
        public void Idle(float dt)
        {
            Time += dt;
            for (int i = 0; i < 2; i++) Walk(i, default, dt);
            World.Step(dt);
        }

        public void Step(Pad a, Pad b, float dt)
        {
            Time += dt;
            if (Outcome == 0) Clock -= dt;
            if (!lastMinute && Clock <= 60f) { lastMinute = true; Tell(Happening.LastMinute, 0, 0, Vector3.zero); }
            for (int i = 0; i < 2; i++)
            {
                var pad = i == 0 ? a : b;
                if (Outcome != 0) pad = default;
                Look(i, pad);
                Act(i, pad, dt);
                Walk(i, pad, dt);
            }
            if (Outcome == 0) Supply(dt);
            Sail();
            Slides(dt);
            World.Step(dt);
            foreach (var j in World.Broken) if (j is Weld w) Tell(Happening.Ripped, -1, 0, w.At);
            Knocks(dt);
            for (int i = 0; i < 2; i++) { Crack(i, dt); Mind(i, dt); }
            Clean();
            if (Outcome == 0 && Clock <= 0f) TimeUp();
        }

        void TimeUp()
        {
            Clock = 0f;
            float a = Haulers[0].Best, b = Haulers[1].Best;
            Outcome = Mathf.Abs(a - b) < 0.4f ? 3 : a > b ? 1 : 2;
        }

        // ---------------------------------------------------------------- on foot

        void Look(int who, Pad pad)
        {
            var h = Haulers[who];
            if (h.Relieved) return;
            h.Yaw = Geo.Wrap(h.Yaw + pad.Look.x);
            h.Pitch = Mathf.Clamp(h.Pitch + pad.Look.y, -Rules.LookDown, Rules.LookUp);
        }

        static readonly Vector2[] soles = { Vector2.zero, new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f) };

        /// <summary>What is under somebody's feet: the middle of them if that will do, or else whichever edge is highest.</summary>
        bool Footing(Hauler h, float up, float down, out Vector3 at, out Vector3 normal, out Body on)
        {
            at = Vector3.zero;
            normal = Vector3.up;
            on = null;
            Vector3 feet = h.At, low = Vector3.down;
            float best = float.MinValue;
            for (int i = 0; i < soles.Length; i++)
            {
                var from = feet + new Vector3(soles[i].x * Rules.FootWide, up, soles[i].y * Rules.FootWide);
                var met = World.Cast(from, low, up + down, b => b == h.Body || h.Crew.Contains(b) || h.Ghosts.Contains(b) || Laying(b), out float far, out var n);
                if (met == null) continue;
                float y = from.y - far;
                if (y < best + (i == 0 ? 0f : 0.09f)) continue;
                best = y;
                at = new Vector3(from.x, y, from.z);
                normal = n;
                on = met;
            }
            return on != null;
        }

        void Walk(int who, Pad pad, float dt)
        {
            var h = Haulers[who];
            var legs = h.Legs;
            h.NoLegs -= dt;
            h.Reel = Mathf.Max(0f, h.Reel - dt);
            legs.Go = Vector3.zero;
            legs.Effort = 0f;
            legs.Down = false;
            legs.B = null;
            if (h.Fallen || h.Relieved) { h.Grounded = false; h.Under = null; h.Pace = 0f; return; }

            bool was = h.Grounded;
            float rise = h.Going.y - (h.Under != null && h.Under.Here ? h.Under.GoingAt(h.At).y : 0f);
            Vector3 at = default, normal = Vector3.up;
            Body on = null;
            bool down = h.NoLegs <= 0f && Footing(h, was ? Rules.StepUp : h.Air > 0.7f && Mathf.Abs(h.Going.y) < 0.3f ? Rules.StepUp + 0.12f : Mathf.Max(Rules.Tuck, 0.05f - h.Going.y * dt * 1.5f), was ? 0.3f : 0.03f, out at, out normal, out on) && (was || rise < 1f);
            h.Air = down ? 0f : h.Air + dt;
            if (down && !was) Tell(Happening.FeetDown, who, on.Tag, at, new Vector3(0f, Mathf.Min(0f, h.Going.y), 0f));
            h.Grounded = down;
            if (down) h.Under = on;
            else if (h.Air > Rules.Coyote) h.Under = null;

            var m = Vector2.ClampMagnitude(pad.Move, 1f);
            float speed = pad.Run && m.y > 0.4f && h.Wind <= 0f ? Rules.Run : Rules.Walk;
            if (m.y < 0f) m.y *= Rules.Back;
            var want = (Geo.Right(h.Yaw) * m.x + Geo.Ahead(h.Yaw) * m.y) * speed;
            if (h.Held != null)
            {
                want /= 1f + Mathf.Min(h.Heft, 110f) / Rules.HalfPace;
                // What they hold is caught on something: not much further, then.
                h.Hands.Tugs = down ? Rules.Tugs : 1f;
                var off = Geo.Flat(h.Hands.Grip - h.Body.At - h.Hands.Want);
                float lag = off.magnitude, away = lag > 0.2f ? -Vector3.Dot(want, off) / lag : 0f;
                if (away > 0f) want += off * (away / lag * Mathf.Clamp01((lag - 0.2f) / 0.5f));
            }
            bool steep = down && normal.y < Rules.Steepest;
            legs.Go = want;
            legs.Effort = Rules.Weight * (h.Reel > 0f ? Rules.QuickReeling : down && !steep ? Rules.Quick : Rules.QuickInAir);
            if (!down && want.sqrMagnitude < 0.01f) legs.Effort = 0f;
            if (down)
            {
                legs.Down = true;
                legs.B = on;
                legs.Foot = at;
                legs.Normal = steep ? normal : Vector3.up;
                legs.Sunk = at.y - h.At.y;
                if (on.Asleep && !on.Still) on.Wake();
            }
            h.Pace = down ? Geo.Flat(h.Going - on.GoingAt(at)).magnitude : 0f;

            if (pad.Jump && !h.JumpWas && h.Air <= Rules.Coyote && h.NoLegs <= 0f && h.Reel <= 0.1f && !steep)
            {
                float spring = h.Under != null && h.Under.Tag >= 0 ? Junk.Of(h.Under.Tag).Spring : 1f;
                bool springy = spring > 1f;
                float up = Rules.JumpSpeed * spring / (1f + h.Heft / 160f);
                // Onto whatever is in front of them, if it isn't much higher than their hips.
                if (m.y > 0.3f)
                {
                    var front = h.At + Geo.Ahead(h.Yaw) * 0.6f;
                    var step = World.Cast(front + Vector3.up * 1.25f, Vector3.down, 0.95f, b => b.Player != 0 || h.Crew.Contains(b) || h.Ghosts.Contains(b) || Laying(b), out float below, out _);
                    if (step != null) up = Mathf.Max(up, Mathf.Sqrt(2f * Rules.Gravity * Mathf.Max(0f, 1.25f - below - 0.22f)));
                }
                h.Body.Going.y = Mathf.Max(0f, h.Body.Going.y) + up;
                h.Under?.Knock(new Vector3(0f, -Rules.Weight * up * 0.45f, 0f), h.At);
                h.NoLegs = Rules.JumpAgain;
                h.Air = 1f;
                h.Grounded = legs.Down = false;
                legs.B = null;
                Tell(springy ? Happening.Sprung : Happening.Jumped, who, 0, h.At);
            }
            h.JumpWas = pad.Jump;
        }

        // ---------------------------------------------------------------- hands

        static readonly Vector2[] feelers = { Vector2.zero, new Vector2(0f, -3f), new Vector2(3f, 0f), new Vector2(-3f, 0f), new Vector2(0f, 3f), new Vector2(0f, -7f), new Vector2(6f, -3f), new Vector2(-6f, -3f), new Vector2(6f, 4f), new Vector2(-6f, 4f) };

        /// <summary>What somebody is looking at, or nearly, within reach. foe: people count too.</summary>
        public Body Seen(int who, float reach, bool foe, out Vector3 at)
        {
            var h = Haulers[who];
            at = Vector3.zero;
            Body still = null;
            foreach (var f in feelers)
            {
                var way = Geo.Way(h.Yaw + f.x, h.Pitch + f.y);
                var met = World.Cast(h.Eye, way, reach, b => b == h.Body || h.Crew.Contains(b) || Laying(b) || !foe && b.Player != 0, out float far, out _);
                if (met == null || met.Still) { still = still ?? met; continue; }
                at = h.Eye + way * far;
                return met;
            }
            return null;
        }
        /// <summary>What a click would take hold of, for the picture to point out.</summary>
        public Body InReach(int who) => Haulers[who].Held == null && Haulers[who].Free ? Seen(who, Rules.Reach, false, out _) : null;

        void Act(int who, Pad pad, float dt)
        {
            var h = Haulers[who];
            h.SinceGrab += dt; h.SinceShove += dt; h.SinceThrow += dt; h.SinceTape += dt;
            bool grab = pad.Grab && !h.GrabWas, turn = pad.Turn && !h.TurnWas, tape = pad.Tape && !h.TapeWas, wind = pad.Throw && !h.ThrowWas, loose = !pad.Throw && h.ThrowWas;
            h.GrabWas = pad.Grab; h.TurnWas = pad.Turn; h.TapeWas = pad.Tape; h.ThrowWas = pad.Throw;
            h.Plan = default;
            if (!h.Free) { h.Wind = 0f; h.Winding = false; return; }

            if (h.Held == null)
            {
                h.Wind = 0f;
                h.Winding = false;
                if (grab) Grab(who);
                else if (wind) Shove(who);
                else if (tape) Tape(who);
                return;
            }
            if (wind) h.Winding = true;
            if (h.Winding && pad.Throw) h.Wind = Mathf.Min(1f, h.Wind + dt / Rules.ThrowTime);
            if (h.Winding && loose) { Throw(who); return; }
            if (grab)
            {
                h.Plan = Look(h);
                if (h.Plan.How == Laid.Safe) Lay(who); else LetGo(who);
                h.Plan = default;
                return;
            }
            if (turn) { h.Hold = (Hold)(((int)h.Hold + 1) % 3); Tell(Happening.Turned, who, (int)h.Hold, h.Hands.Grip); Take(h); }
            if (tape) Tape(who);
            Carry(h, dt);
            h.Plan = Look(h);
        }

        void Grab(int who)
        {
            var h = Haulers[who];
            var b = Seen(who, Rules.Reach, false, out var at);
            var gang = b != null && b.Player == 0 && !b.Still ? Gang(b) : null;
            if (gang != null && gang.Count > 1)
            {
                // By the end that is nearer.
                Reach(gang, b, b.Face * Vector3.forward, out _, out _, out var first, out var last);
                if (!gang.Contains(h.Under)) b = Geo.FlatGap(first.At, h.At) < Geo.FlatGap(last.At, h.At) ? first : last;
            }
            if (b == null || gang.Contains(h.Under)) { Tell(Happening.Whiffed, who, b == null ? 0 : 1, h.Eye + h.Look); h.SinceShove = 0.4f; return; }
            foreach (var g in gang) if (Peel(g)) { Tell(Happening.Ripped, who, 0, at); return; } // taped to the rock: that comes off first
            var t = Of(b);
            t.From = who;
            t.Since = 0f;
            h.Hands = new Hands { A = h.Body, B = b, Strength = Rules.Grip, Twist = Rules.Wrist };
            h.Hold = Hold.Ahead;
            h.AimYaw = h.Yaw;
            h.AimPitch = h.Pitch;
            h.Lost = 0f;
            h.SinceGrab = 0f;
            var ahead = Geo.Ahead(h.Yaw);
            if (gang.Count > 1) { ahead = Vector3.zero; foreach (var g in gang) ahead += g.At - b.At; }
            h.End = Vector3.Dot(b.Face * Vector3.forward, ahead) >= 0f ? 1 : -1;
            // Something short that stands is taken as it stands.
            var j = Junk.Of(t.Kind);
            if (gang.Count == 1 && !j.Decent && Mathf.Abs((b.Face * Vector3.forward).y) > 0.7f) h.Hold = Hold.Up;
            if (h.Hold == Hold.Up) h.End = (b.Face * Vector3.forward).y >= 0f ? 1 : -1;
            foreach (var g in gang) { g.Wake(); g.SpinDrag = loose; World.Joints.RemoveAll(o => o is Peg && o.A == g); }
            h.Way = -1;
            Take(h);
            Count(h);
            World.Joints.Add(h.Hands);
            Carry(h, 0f);
            Tell(Happening.Grabbed, who, b.Tag, at);
        }

        static void Take(Hauler h) => h.Hands.Own = Hauler.HandsOn(h.Load, h.Hold, h.End);

        void Carry(Hauler h, float dt)
        {
            Count(h);
            var j = h.Load;
            // Whatever it is, they get it off the ground: weight costs them time, not strength.
            float weight = h.Heft * Rules.Gravity;
            h.Hands.Strength = Mathf.Clamp(weight * 1.6f, Rules.Grip, Rules.Grip * 2.2f);
            h.Hands.Twist = Mathf.Clamp(weight * h.Long * 0.5f, Rules.Wrist, Rules.Wrist * 4f);
            float swing = Rules.Swing / (1f + h.Heft / 60f) * dt;
            h.AimYaw = Geo.Wrap(h.AimYaw + Mathf.Clamp(Geo.Wrap(h.Yaw - h.AimYaw), -swing, swing));
            h.AimPitch += Mathf.Clamp(h.Pitch - h.AimPitch, -swing, swing);

            // High enough to walk with, low enough to look over. Whoever looks down at where it should go bends down with it.
            float thick = h.Hold == Hold.Up ? 0f : j.Half.y, high = Mathf.Max(0.4f, Mathf.Min(Rules.HoldHigh, 1.22f - thick)), low = Mathf.Min(high, j.Half.y + 0.06f), ahead = Rules.HoldAhead - h.Wind * 0.12f;
            var fore = Geo.Ahead(h.AimYaw);
            Vector3 hand;
            Quaternion face;
            if (h.Hold == Hold.Up)
            {
                // Its foot is off the ground until they look down.
                float foot = Mathf.Lerp(0.02f, 0.2f, Mathf.InverseLerp(-45f, -15f, h.AimPitch));
                hand = fore * (0.42f + j.Half.y) + Vector3.up * (foot + Mathf.Min(0.8f, j.Half.z) - Hauler.Middle);
                face = Geo.Turn(Vector3.up, h.AimYaw) * Geo.Turn(Vector3.right, -90f * h.End);
                h.Frame = Geo.Facing(h.AimYaw);
            }
            else if (h.Hold == Hold.Across)
            {
                float y = h.AimPitch > 0f ? high + h.AimPitch * 0.01f : Mathf.Lerp(low, high, Mathf.InverseLerp(-45f, -12f, h.AimPitch));
                hand = fore * (0.42f + j.Half.x) + Vector3.up * (y - Hauler.Middle);
                face = Geo.Turn(Vector3.up, h.AimYaw + 90f * h.End) * Lies(j, 1);
                h.Frame = Geo.Facing(h.AimYaw + 90f);
            }
            else
            {
                // The far end goes where the eyes go: that is how it is laid down on a rock.
                float reach = h.Long - Mathf.Clamp(j.Length * Rules.Tail, Rules.TailLeast, Rules.TailMost), pitch = Mathf.Clamp(h.AimPitch, -65f, 60f);
                // The far end stays clear of the ground and the next rock, unless they look right down.
                pitch = Mathf.Lerp(Mathf.Max(pitch, -Mathf.Atan(Mathf.Max(0.2f, 1f - h.Thick) / Mathf.Max(1f, reach)) * Mathf.Rad2Deg), pitch, Mathf.InverseLerp(-38f, -52f, pitch));
                Vector3 way = Geo.Way(h.AimYaw, pitch), to = Geo.Way(h.AimYaw, pitch * 0.6f), eye = Vector3.up * (Rules.Eye - Hauler.Middle);
                float down = Mathf.InverseLerp(-55f, -20f, pitch);
                hand = fore * ahead + Vector3.up * (high - Hauler.Middle);
                for (int i = 0; i < 3 && reach > 1.1f; i++) // the lower the far end, the lower the hands, and so the other way round
                {
                    var off = eye - hand;
                    float need = off.sqrMagnitude - reach * reach, along = Vector3.Dot(way, off);
                    if (need >= 0f) break;
                    to = off + way * (Mathf.Sqrt(along * along - need) - along);
                    down = Mathf.InverseLerp(0.05f, 0.75f, hand.y + to.y + Hauler.Middle);
                    hand.y = Mathf.Lerp(low, high, down) - Hauler.Middle;
                }
                if (reach <= 1.1f) hand.y = Mathf.Lerp(low, high, down) - Hauler.Middle;
                h.Frame = Geo.Facing(Geo.YawOf(to), Geo.PitchOf(to));
                face = h.Frame * Lies(j, h.End);
            }
            // Any side up that will do, whichever is nearest to how it is now.
            if (j.Ways > 1)
            {
                var axis = Vector3.forward;
                var best = face;
                float like = -1f;
                int way = 0;
                for (int i = 0; i < j.Ways; i++)
                {
                    if (h.Crew.Count > 1 && h.Way >= 0 && i != h.Way) continue;
                    var f = face * Geo.Turn(axis, 360f / j.Ways * i);
                    float a = Geo.Alike(f, h.Held.Face) + (i == 0 ? 0.02f : 0f);
                    if (a > like) { like = a; best = f; way = i; }
                }
                h.Way = way;
                face = best;
            }
            h.Hands.Want = hand;
            h.Hands.Facing = face;
            foreach (var b in h.Crew)
            {
                b.Wake();
                // Most of the weight goes straight into their legs: a long thing doesn't hang down into the canyon and catch there.
                b.Going.y += Rules.Gravity * Rules.Bears * dt;
                h.Body.Going.y -= Rules.Gravity * Rules.Bears * dt * b.Mass / Rules.Weight;
                b.Rough = Junk.Of(b.Tag).Rough * Rules.Heave;
                var t = Of(b);
                t.From = Array.IndexOf(Haulers, h);
                t.Since = 0f;
            }
        }

        void LetGo(int who, bool tell = true)
        {
            var h = Haulers[who];
            var b = h.Held;
            if (b == null) return;
            World.Joints.Remove(h.Hands);
            h.Hands = null;
            foreach (var g in h.Crew)
            {
                if (!h.Ghosts.Contains(g)) h.Ghosts.Add(g);
                g.Rough = Junk.Of(g.Tag).Rough;
                g.Wake();
                if (!tell) continue;
                // Set down, not thrown.
                g.Going = Geo.Limit(g.Going, 1.2f);
                g.Spin = Geo.Limit(g.Spin, 1f);
            }
            h.Crew.Clear();
            h.Heft = h.Long = 0f;
            h.Wind = 0f;
            h.Winding = false;
            h.SinceGrab = 0f;
            if (!tell) return;
            Tell(Happening.SetDown, who, b.Tag, b.At);
        }

        void Throw(int who)
        {
            var h = Haulers[who];
            var b = h.Held;
            float heft = h.Heft, speed = Hauler.Throws(heft, h.Wind);
            var all = h.Crew.ToArray();
            var way = Hauler.ThrowWay(h.Yaw, h.Pitch);
            LetGo(who, false);
            foreach (var g in all)
            {
                g.Going = h.Going * 0.8f + way * speed;
                g.Spin = Geo.Limit(g.Spin, all.Length > 1 ? 0f : 1.5f);
            }
            h.Body.Going -= Geo.Flat(way) * (Mathf.Min(speed * heft, 200f) / Rules.Weight * Rules.ThrowBack);
            h.SinceThrow = 0f;
            var t = Of(b);
            t.From = who;
            t.Since = 0f;
            Tell(Happening.Thrown, who, b.Tag, b.At, b.Going);
        }

        void Shove(int who)
        {
            var h = Haulers[who];
            if (h.SinceShove < Rules.ShoveAgain) return;
            h.SinceShove = 0f;
            var b = Seen(who, Rules.ShoveReach, true, out var at);
            var way = Geo.Flat(h.Look).normalized;
            if (b == null) { Tell(Happening.Whiffed, who, 0, h.Eye + h.Look); return; }
            if (b.Player != 0)
            {
                b.Going += way * Rules.ShoveFoe + Vector3.up * 0.8f;
                Reel(b.Player - 1, Rules.ShoveFoe, b.At, way);
            }
            else
            {
                b.Knock(way * Mathf.Min(Rules.ShovePush, b.Mass * 5f), at);
                var t = Of(b);
                t.From = who;
                t.Since = 0f;
            }
            Tell(Happening.Shoved, who, b.Player != 0 ? -1 : b.Tag, at, way);
        }

        void Reel(int who, float knock, Vector3 at, Vector3 way)
        {
            var h = Haulers[who];
            if (knock < Rules.ReelFrom || !h.Free) return;
            h.Reel = Mathf.Max(h.Reel, Mathf.Min(Rules.ReelMost, knock * Rules.ReelPer));
            if (knock >= Rules.DropFrom && h.Held != null) LetGo(who);
            Tell(Happening.Struck, who, 0, at, way * knock);
        }

        // ---------------------------------------------------------------- tape

        /// <summary>Two things that touch, one of which is `b`, and that no tape holds yet: the pair nearest to `near`.</summary>
        Contact Seam(Body b, Vector3 near)
        {
            Contact best = null;
            float least = float.MaxValue;
            foreach (var c in World.Contacts)
            {
                if (c.Count == 0 || c.A != b && c.B != b || c.A.Player != 0 || c.B.Player != 0 || World.Joined(c.A, c.B)) continue;
                float d = (c.At - near).sqrMagnitude + (c.A.Still || c.B.Still ? 100f : 0f); // to the rock only if there is nothing better
                if (d < least) { least = d; best = c; }
            }
            return best;
        }
        /// <summary>Whether there is anything to tape: to what somebody holds, or where what they look at touches something else.</summary>
        public bool CanTape(int who)
        {
            var h = Haulers[who];
            if (!h.Free) return false;
            if (h.Held != null) return TapeTo(who) != null;
            var b = Seen(who, Rules.Reach, false, out var at);
            return b != null && !b.Still && Seam(b, at) != null;
        }

        /// <summary>With something in hand: what they look at goes on the far end of it. With empty hands: what touches is taped as it lies.</summary>
        void Tape(int who)
        {
            var h = Haulers[who];
            if (h.SinceTape < 0.3f) return;
            h.SinceTape = 0f;
            if (h.Tape <= 0) { Tell(Happening.NoTape, who, 0, h.Eye); return; }
            Vector3 at;
            if (h.Held != null)
            {
                var b = TapeTo(who);
                if (b == null) { Tell(Happening.NothingToTape, who, h.Crew.Count >= Rules.MostTaped ? 2 : 1, h.Eye); return; }
                Lengthen(h, b);
                at = b.At;
            }
            else
            {
                var b = Seen(who, Rules.Reach, false, out at);
                var seam = b != null && !b.Still ? Seam(b, at) : null;
                if (seam == null) { Tell(Happening.NothingToTape, who, 0, h.Eye); return; }
                Body one = seam.A, two = seam.B;
                if (one.Still) (one, two) = (two, one);
                at = seam.At;
                World.Joints.Insert(0, new Weld(one, two, at, seam.Normal));
            }
            h.Tape--;
            Tell(Happening.Taped, who, h.Tape, at);
        }

        // ---------------------------------------------------------------- the plane

        void Supply(float dt)
        {
            Plane -= dt;
            if (Plane > 0f) return;
            Plane = Rules.DropEvery;
            int room = 0;
            foreach (var t in Things) if (t == null) room++;
            if (room < 2) return;
            // Now and then something long. The rest has to be taped together, and there is a strip with every delivery.
            var pool = new[] { Kind.Ladder, Kind.Plank, Kind.Log, Kind.Lamp };
            var k = Drops++ % 3 == 1 ? pool[dice.Below(pool.Length)] : Canyon.Any(ref dice);
            float x = Canyon.Lane + dice.Range(-1.2f, 1.6f), z = dice.Range(-7.5f, -3.2f), yaw = dice.Range(60f, 120f);
            for (int side = -1; side <= 1; side += 2)
            {
                var t = Add(k, new Vector3(side * x, Rules.DropHigh, z), Geo.Turn(Vector3.up, side * yaw) * Junk.Of(k).Stands);
                t.Chute = true;
                Tell(Happening.Dropped, side < 0 ? 0 : 1, (int)k, t.Body.At);
            }
            foreach (var h in Haulers) h.Tape = Mathf.Min(Rules.TapeMost, h.Tape + 1);
        }

        /// <summary>Whatever hangs on a parachute sinks slowly, the right way up, until it touches something.</summary>
        void Sail()
        {
            foreach (var t in Things)
            {
                if (t == null || !t.Chute) continue;
                var b = t.Body;
                bool held = false;
                foreach (var h in Haulers) held |= h.Crew.Contains(b);
                foreach (var c in World.Contacts) if (c.Count > 0 && (c.A == b || c.B == b)) held = true;
                if (held) { t.Chute = false; Tell(Happening.Delivered, b.At.x < 0f ? 0 : 1, b.Tag, b.At); continue; }
                b.Wake();
                b.Going = new Vector3(b.Going.x * 0.97f, Mathf.Max(b.Going.y, -Rules.Float), b.Going.z * 0.97f);
                b.Spin *= 0.95f;
            }
        }

        // ---------------------------------------------------------------- what came of it

        void Knocks(float dt)
        {
            foreach (var t in Things) if (t != null) { t.Since += dt; t.Heard -= dt; }
            foreach (var c in World.Contacts)
            {
                if (c.Count == 0 || c.Pressed <= 0f) continue;
                if (c.A.Player != 0 || c.B.Player != 0)
                {
                    var body = c.A.Player != 0 ? c.A : c.B;
                    var other = c.Other(body);
                    if (other.Still) continue;
                    float knock = c.Pressed / Rules.Weight * Rules.KnockTimes;
                    if (c.Speed < 1.2f || knock < Rules.ReelFrom || other.Player == 0 && c.Came(other) < 1f) continue; // nobody staggers from walking into a sofa
                    var way = c.B == body ? c.Normal : -c.Normal;
                    if (Haulers[body.Player - 1].Reel < 0.05f) body.Going += Geo.Flat(way) * (knock * (Rules.KnockTimes - 1f));
                    Reel(body.Player - 1, knock, c.At, way);
                    continue;
                }
                if (!c.Fresh || c.Speed < 1.1f) continue;
                Thing a = Of(c.A), b = Of(c.B), loud = a != null && (b == null || a.Heard < b.Heard) ? a : b;
                if (loud == null || loud.Heard > 0f) continue;
                loud.Heard = 0.18f;
                Tell(Happening.Landed, Mathf.Max(0, loud.From), (int)loud.Kind, c.At, Vector3.down * c.Speed);
            }
        }

        /// <summary>Whoever stands over a gap bends what they stand on: their weight, and how far it is to where it lies.</summary>
        void Crack(int who, float dt)
        {
            var h = Haulers[who];
            var t = h.Grounded ? Of(h.Under) : null;
            float life = t != null && !World.Taped(t.Body) ? Junk.Of(t.Kind).Life : 0f; // tape holds it together
            if (life <= 0f) return;
            var b = t.Body;
            Vector3 foot = h.Legs.Foot;
            if (World.Cast(foot, Vector3.down, 0.35f, o => o == b || o.Player != 0, out _, out _) != null) return; // there is ground right under it
            float at = b.Own(foot).z, before = float.MaxValue, after = float.MaxValue;
            foreach (var c in World.Contacts)
            {
                if (c.Count == 0 || c.A != b && c.B != b || c.Other(b).Player != 0) continue;
                for (int i = 0; i < c.Count; i++)
                {
                    float z = (c.A == b ? c.Spots[i].OwnA : c.Spots[i].OwnB).z - at;
                    if (z < 0f) before = Mathf.Min(before, -z); else after = Mathf.Min(after, z);
                }
            }
            if (before > 9f || after > 9f) return;
            float bend = h.Legs.Bears * before * after / (before + after) / Rules.Bend, was = t.Wear;
            t.Wear += bend * Mathf.Lerp(Rules.StandingWears, 1f, h.Pace / Rules.Walk) * dt / life;
            for (int i = 1; i <= 4; i++) if (was < i * 0.22f && t.Wear >= i * 0.22f) Tell(Happening.Creaked, who, (int)t.Kind, foot, new Vector3(t.Wear, 0f, 0f));
            if (t.Wear >= 1f) Snap(t, foot);
        }

        void Snap(Thing t, Vector3 at)
        {
            var b = t.Body;
            var bits = Junk.Of(t.Kind).Bits;
            float half = Junk.Of(t.Kind).Half.z, part = Junk.Of(bits).Half.z;
            foreach (var h in Haulers) if (h.Crew.Contains(b)) LetGo(Array.IndexOf(Haulers, h));
            Tell(Happening.Snapped, Mathf.Max(0, t.From), (int)t.Kind, at);
            Remove(Array.IndexOf(Things, t));
            for (int end = -1; end <= 1; end += 2)
            {
                // The broken end is the far end of each half's z.
                var n = Add(bits, b.Out(new Vector3(0f, 0f, end * (half - part))), end < 0 ? b.Face : b.Face * Geo.Turn(Vector3.up, 180f));
                if (n == null) continue;
                n.Body.Going = b.GoingAt(n.Body.At) + Vector3.down * 0.6f;
                n.Body.Spin = b.Spin + b.Face * new Vector3(end * -1.2f, 0f, 0f);
                n.From = t.From;
            }
        }

        void Mind(int who, float dt)
        {
            var h = Haulers[who];
            if (h.Relieved) return;
            if (h.Fallen)
            {
                h.Back -= dt;
                if (h.Back <= 0f) Return(who);
                return;
            }
            // Arms that are left behind let go.
            if (h.Held != null)
            {
                float lag = h.Hands.Lag;
                h.Lost = lag > Rules.LoseAt && lag > h.LagWas - 0.25f * dt ? h.Lost + dt : 0f;
                h.LagWas = lag;
                if (!h.Held.Here || h.Lost > Rules.LoseAfter || h.At.y < -Rules.LetGoBelow) LetGo(who);
            }
            for (int i = h.Ghosts.Count - 1; i >= 0; i--) if (!Laying(h.Ghosts[i]) && (!h.Ghosts[i].Here || !Inside(h.Body, h.Ghosts[i]))) h.Ghosts.RemoveAt(i);

            if (h.At.y < -Rules.Deep) { h.Fallen = true; h.Back = Rules.Climb; h.Reel = 0f; return; }
            if (h.At.y < -Rules.LetGoBelow - 0.4f && h.Body.Going.y < -3f && h.Air > 0.3f && h.Winded <= 0f) { h.Winded = 1f; Tell(Happening.Falling, who, 0, h.At); }
            if (!h.Grounded || Outcome != 0) return;

            h.Winded = 0f;
            if (h.At.y > -1f) h.Best = Mathf.Max(h.Best, Mathf.Clamp(h.At.z, 0f, Canyon.Width));
            int rock = Canyon.On(h.At);
            if (rock > h.Rock && h.At.y > -1f) { h.Rock = rock; Tell(Happening.Reached, who, rock, h.At); }
            var door = Canyon.Door;
            if (Mathf.Abs(h.At.x - door.x) < 0.85f && h.At.z > door.z - 0.35f && h.At.z < door.z + 0.8f)
            {
                LetGo(who);
                h.Relieved = true;
                h.Body.Going = Vector3.zero;
                h.Body.At = Canyon.House + new Vector3(0f, Hauler.Middle - Canyon.HouseHalf.y, 0f);
                Outcome = who + 1;
                Tell(Happening.Relieved, who, 0, Canyon.House);
            }
        }

        bool Inside(Body a, Body b)
        {
            int last = 0;
            foreach (var s in a.Shapes) foreach (var t in b.Shapes) if (feeler.Touch(s, t, 0.03f, ref last, out _)) return true; else last = 0;
            return false;
        }

        void Return(int who)
        {
            var h = Haulers[who];
            var at = Start(who);
            // Not into a wardrobe.
            for (int i = 0; i < 24; i++)
            {
                var from = at + new Vector3(0f, 3f, 0f);
                bool free = true;
                foreach (var s in soles) free &= World.Cast(from + new Vector3(s.x * 0.3f, 0f, s.y * 0.3f), Vector3.down, 6f, b => b == h.Body, out _, out _)?.Still == true;
                if (free) break;
                at = Start(who) + new Vector3(dice.Range(-2f, 2f), 0f, dice.Range(-2.5f, 1.5f));
            }
            h.Fallen = false;
            h.Body.At = at;
            h.Body.Going = Vector3.zero;
            h.Body.Place();
            h.Ghosts.Clear();
            h.Reel = 0f;
            h.Grounded = true;
            h.Yaw = h.Pitch = 0f;
            h.Winded = 0f;
            Tell(Happening.Back, who, 0, h.At);
        }

        void Clean()
        {
            for (int i = 0; i < Things.Length; i++)
            {
                var t = Things[i];
                if (t == null || t.Body.At.y > -Rules.Gone) continue;
                Tell(Happening.Lost, Mathf.Max(0, t.From), (int)t.Kind, t.Body.At);
                foreach (var h in Haulers) if (h.Crew.Contains(t.Body)) LetGo(Array.IndexOf(Haulers, h));
                Remove(i);
            }
        }
    }
}
