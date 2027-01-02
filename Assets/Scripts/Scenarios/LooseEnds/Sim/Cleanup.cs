using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Ends.Sim
{
    public enum Ev : byte
    {
        Take, Place, Swap, Tight, Undone, Deny,     // somebody's hands. N: which thing
        Throw, Shove, Kick, Grab, Dazed, Drop,      // somebody's body. N of Dazed: 0 a thing, 1 the rival, 2 a wall
        Bounce, Loose,                              // a thing hits a wall hard, comes out of its place. N: which
        Alarm,                                      // Who: whose job somebody else is undoing. N: which slot
        Warn, Burn, Quiet, TimeUp,                  // the engines, the clock. N of Warn and Burn: which burn
        Room, Stamp, Verdict,                       // the inspection. N of Stamp: which finding
    }

    public struct Event : IMoment
    {
        public Ev Kind;
        public int Who, N;
        public Vector3 At;
        public float Power;
        /// <summary>In which step, counted up to this and round again: many of the same come close together.</summary>
        public int When;
        public const int Round = 1024;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who << 5 | N + 1 << 6 | When << 12;
            t.Do(ref what); t.Do(ref At); t.Do(ref Power);
            Kind = (Ev)Mathf.Min(what & 31, (int)Ev.Verdict); Who = what >> 5 & 1; N = (what >> 6 & 63) - 1; When = what >> 12 & Round - 1;
        }
    }

    /// <summary>A tool, a cable's plug or a bag of cargo.</summary>
    public struct Thing
    {
        public Kind Kind;
        public int Label;
        public Vector3 Pos, Vel, Spin; // spin in degrees a second, round that axis
        public Quaternion Rot;
        /// <summary>In which slot, in whose hand, and who did the job last. -1 for none.</summary>
        public int On, By, Owner;
        public bool Strapped;
        /// <summary>How many straps it has, or had until just now: one more each time somebody undid the other's.</summary>
        public int Straps;
        /// <summary>Who threw it, and for how much longer it can't hit them.</summary>
        public int From;
        public float Mild;

        public bool Free => On < 0 && By < 0;
        public Shape Shape => Labels.Of(Label);

        /// <summary>Everything about it but where it is and how it moves, in one number. What it is and what's written on it the seed has settled.</summary>
        int What
        {
            get => On + 1 | By + 1 << 6 | Owner + 1 << 8 | From + 1 << 10 | (Strapped ? 1 << 12 : 0) | Straps << 13;
            set
            {
                int Who(int at) { int who = (value >> at & 3) - 1; return who > 1 ? -1 : who; }
                On = (value & 63) - 1; By = Who(6); Owner = Who(8); From = Who(10); Strapped = (value >> 12 & 1) != 0; Straps = Mathf.Min(value >> 13 & 3, Rules.Straps);
                if (On >= Station.Slots || On >= 0 && Station.All[On].Kind != Kind) On = -1;
            }
        }

        /// <summary>False if it's somewhere else now, or somebody else's.</summary>
        public bool Sync(Tape t)
        {
            int was = What, what = was;
            t.Do(ref what); t.Do(ref Pos); t.Do(ref Rot.x); t.Do(ref Rot.y); t.Do(ref Rot.z); t.Do(ref Rot.w);
            t.Open(); t.Rare(ref Vel); t.Rare(ref Spin); t.Rare(ref Mild); t.Close();
            if (t.Writing || what == was) return true;
            What = what;
            return false;
        }
    }

    /// <summary>
    /// The whole game: everything the players do to the station and to each other, 60 steps a second. Two machines that start from the
    /// same state and take the same input get the same game. That is what lets the joiner of an online game play on ahead of what
    /// they hear from the host.
    /// </summary>
    public sealed class Cleanup : ITold<Event>
    {
        public readonly int Seed;
        public int Tick { get; private set; }
        public float Time => Tick * Rules.Frame;
        public float Left => Mathf.Max(0f, Rules.Seconds - Time);
        /// <summary>Time is up: nobody does anything any more, and Mission Control looks round.</summary>
        public bool Over => Tick >= Mathf.RoundToInt(Rules.Seconds / Rules.Frame);
        /// <summary>How long it has been.</summary>
        public float Since => Time - Rules.Seconds;
        public bool Done => Over && Since >= Report.End;

        public readonly Crew[] C = { new Crew(), new Crew() };
        public readonly Thing[] T = new Thing[Station.Things];
        /// <summary>What's written at every slot, and which thing is in it, or -1.</summary>
        public readonly int[] Signs = new int[Station.Slots], In = new int[Station.Slots];
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();
        /// <summary>The same, for the line.</summary>
        public const int Kept = 16;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);
        /// <summary>
        /// On a machine that isn't the host's: who plays there, or 2 if nobody does. What this player does can be foreseen, what
        /// floats into them, and what goes by the clock. Not what comes of it for the other one, nor what the other one's hands
        /// get done: that waits for the host's word. -1: this is the host's.
        /// </summary>
        public int Led = -1;
        /// <summary>Only the host can say what becomes of this player, or what they do.</summary>
        bool Waits(int i) => Led >= 0 && Led != i;

        Report report;
        public Report Report => report ??= new Report(this);

        public Cleanup(int seed)
        {
            Seed = seed;
            var labels = new int[Station.Things];
            Labels.Deal(seed, Signs, labels);
            for (int s = 0; s < In.Length; s++) In[s] = -1;
            var dice = new Dice(seed ^ 0x5bd1);
            for (int i = 0; i < 2; i++)
            {
                C[i].Pos = new Vector3(-2.75f, 0f, i == 0 ? -0.55f : 0.55f);
                C[i].Yaw = 90f;
            }
            Room[] rooms = { Room.Galley, Room.Galley, Room.Lab, Room.Lab, Room.Cargo, Room.Cargo, Room.Node };
            for (int k = 0; k < T.Length; k++)
            {
                var t = new Thing { Kind = KindOf(k), Label = labels[k], On = -1, By = -1, Owner = -1, From = -1, Rot = Quaternion.Euler(dice.Any(-90f, 90f), dice.Any(-180f, 180f), dice.Any(-180f, 180f)) };
                float size = Rules.Bulk[(int)t.Kind];
                for (int tries = 0; tries < 30; tries++)
                {
                    if (t.Kind == Kind.Plug) t.Pos = Station.Roots[k - Station.FirstPlug] + Station.RootOut(k - Station.FirstPlug) * dice.Any(0.9f, 1.5f) + new Vector3(dice.Any(-0.5f, 0.5f), 0f, dice.Any(-0.4f, 0.4f));
                    else
                    {
                        // Neither at the far end of a room nor before a hatch, and bags not where they belong
                        var room = rooms[(k + (t.Kind == Kind.Bag ? 0 : dice.Below(7))) % (t.Kind == Kind.Bag ? 4 : 7)];
                        Vector3 way = Station.Way(room);
                        t.Pos = way * (room == Room.Node ? 0f : dice.Any(2.6f, 7.4f));
                        for (int a = 0; a < 3; a++) if (Mathf.Abs(way[a]) < 0.5f) t.Pos[a] = dice.Any(-0.95f, 0.95f);
                    }
                    if (!Station.Free(t.Pos, size)) continue;
                    bool crowded = false;
                    for (int j = 0; j < k; j++) crowded |= (T[j].Pos - t.Pos).sqrMagnitude < 0.45f;
                    if (!crowded) break;
                }
                Vector3 still = Vector3.zero;
                Station.Keep(ref t.Pos, ref still, size, 0f);
                t.Vel = new Vector3(dice.Any(-1f, 1f), dice.Any(-1f, 1f), dice.Any(-1f, 1f)) * 0.16f;
                t.Spin = new Vector3(dice.Any(-1f, 1f), dice.Any(-1f, 1f), dice.Any(-1f, 1f)) * 40f;
                T[k] = t;
            }
        }

        public static Kind KindOf(int thing) => thing < Station.FirstPlug ? Kind.Item : thing < Station.FirstBag ? Kind.Plug : Kind.Bag;

        // ---------------------------------------------------------------- how things stand

        /// <summary>What is in this slot belongs there.</summary>
        public bool Right(int slot) => In[slot] >= 0 && T[In[slot]].Label == Signs[slot];

        /// <summary>How many jobs carry this player's colour. They know that much, but not how many are right.</summary>
        public int Jobs(int who) { int n = 0; foreach (var t in T) if (t.On >= 0 && t.Owner == who) n++; return n; }
        public int Tight(int who) { int n = 0; foreach (var t in T) if (t.On >= 0 && t.Owner == who && t.Strapped) n++; return n; }

        /// <summary>Which burn is on or coming up next, or -1 after the last.</summary>
        public int Next { get { for (int i = 0; i < Rules.Burns.Length; i++) if (Time < Rules.Burns[i] + Rules.BurnFor) return i; return -1; } }
        public bool Burning { get { int n = Next; return n >= 0 && Time >= Rules.Burns[n]; } }
        /// <summary>Seconds until the engines fire, if it's soon enough for the warning; else 0.</summary>
        public float Warning { get { int n = Next; return n >= 0 && Time < Rules.Burns[n] && Time >= Rules.Burns[n] - Rules.Warn ? Rules.Burns[n] - Time : 0f; } }
        /// <summary>Which way everything falls: to the lab's end or the galley's, by turns.</summary>
        public Vector3 Falls(int burn) => (burn + Seed) % 2 == 0 ? Vector3.forward : Vector3.back;

        void Say(Ev kind, int who = 0, int n = 0, Vector3 at = default, float power = 0f)
        {
            var e = new Event { Kind = kind, Who = who, N = n, At = at, Power = power, When = Tick % Event.Round };
            Events.Add(e);
            Moments.Add(e);
        }

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            if (Over) { Look(); Tick++; return; }
            const float dt = Rules.Frame;
            int burn = Next;
            float to = burn >= 0 ? Rules.Burns[burn] - Time : 99f;
            bool on = to <= 0f;
            if (burn >= 0)
            {
                if (to <= Rules.Warn && to > Rules.Warn - dt) Say(Ev.Warn, 0, burn);
                if (on && to > -dt) { Say(Ev.Burn, 0, burn); Shake(burn); }
                if (to <= dt - Rules.BurnFor) Say(Ev.Quiet, 0, burn);
            }
            Vector3 pull = on ? Falls(burn) * Rules.Thrust : Vector3.zero;

            for (int i = 0; i < 2; i++) Act(i, i == 0 ? a : b, pull);
            Meet();
            for (int k = 0; k < T.Length; k++) Drift(k, pull);
            Tick++;
            if (Over) Finish();
        }

        void Act(int i, Stick s, Vector3 pull)
        {
            const float dt = Rules.Frame;
            var c = C[i];
            s.Move = Vector2.ClampMagnitude(s.Move, 1f);
            c.Held = s;
            c.Yaw = s.Yaw; c.Pitch = Mathf.Clamp(s.Pitch, -Rules.Steepest, Rules.Steepest);
            int now = s.Buttons, fresh = now & ~c.Before, gone = c.Before & ~now;
            c.Before = now;
            c.Dazed = Mathf.Max(0f, c.Dazed - dt); c.Peace = Mathf.Max(0f, c.Peace - dt); c.KickIn = Mathf.Max(0f, c.KickIn - dt); c.ShoveIn = Mathf.Max(0f, c.ShoveIn - dt);
            float wall = Station.Wall(c.Pos);
            bool near = wall < Station.Grab;

            if (!c.Awake) { c.Grip = 0f; Stop(c); }
            else
            {
                c.Look = Find(i);
                if ((fresh & 1) != 0) Use(i);
                Toil(i, s.Use);
                if ((fresh & 4) != 0) Toss(i);

                // Holding on, and pushing off
                if (s.Hold) { if (c.Grip <= Rules.Tap && c.Grip + dt > Rules.Tap && near && !c.Busy) Say(Ev.Grab, i, 0, c.Pos); c.Grip += dt; }
                else
                {
                    if ((gone & 2) != 0 && c.Grip <= Rules.Tap && near && c.KickIn <= 0f && !c.Busy)
                    {
                        float along = Mathf.Max(0f, Vector3.Dot(c.Vel, c.Fwd));
                        c.Vel += c.Fwd * Mathf.Min(Rules.Kick, Mathf.Max(0f, Rules.KickMost - along));
                        c.KickIn = Rules.KickIn;
                        Say(Ev.Kick, i, 0, c.Pos);
                    }
                    c.Grip = 0f;
                }
            }

            // ---- moving
            float laden = c.Hand >= 0 && T[c.Hand].Kind == Kind.Bag ? Rules.Lag : 1f;
            if (c.Awake && c.Busy)
            {
                // Up to the work, near enough for both hands
                var slot = Station.All[c.At];
                Vector3 at = slot.Pos + slot.Out * 0.12f, want = at + (c.Pos - at).normalized * 0.78f;
                if (Vector3.Dot(want - slot.Pos, slot.Out) < 0.45f) want += slot.Out * (0.45f - Vector3.Dot(want - slot.Pos, slot.Out));
                c.Vel = Vector3.MoveTowards(c.Vel, Vector3.ClampMagnitude((want - c.Pos) * 5f, 2.5f), 30f * dt);
            }
            else if (c.Awake && c.Grip > 0f && near) c.Vel *= Mathf.Exp(-10f * dt);
            else
            {
                if (c.Awake && s.Move.sqrMagnitude > 0.0004f)
                {
                    float most = Rules.Fast * (0.45f + 0.55f * laden), strong = Mathf.Lerp(Rules.Pull, Rules.Drift, Mathf.InverseLerp(0.7f, Station.Grab + 0.1f, wall)) * laden;
                    Vector3 way = c.Turn * new Vector3(s.Move.x, 0f, s.Move.y), wish = way * most, dir = way.normalized;
                    float along = Vector3.Dot(c.Vel, dir);
                    if (along > wish.magnitude) wish = dir * along; // whoever came flying faster isn't held back
                    c.Vel = Vector3.MoveTowards(c.Vel, wish, strong * dt);
                }
                c.Vel += pull * dt;
                c.Vel *= 1f - Rules.Air * dt;
            }
            c.Vel = Vector3.ClampMagnitude(c.Vel, 9f);
            c.Pos += c.Vel * dt;
            float hit = Station.Keep(ref c.Pos, ref c.Vel, Rules.Size, 0.25f);
            if (hit > Rules.Slam && c.Peace <= 0f && pull != Vector3.zero) Daze(i, Rules.SlamDazes, 2, hit);

            // ---- a cable is only so long
            if (c.Hand >= 0 && T[c.Hand].Kind == Kind.Plug && (c.Pos - Station.Roots[c.Hand - Station.FirstPlug]).magnitude > Rules.Cord + 0.55f && !Waits(i)) Let(i, Vector3.zero);
        }

        // ---------------------------------------------------------------- hands

        static readonly float[] wide = { 0.22f, 0.15f, 0.48f };

        /// <summary>What they'd get hold of.</summary>
        Target Find(int i)
        {
            var c = C[i];
            Vector3 way = c.Fwd;
            var best = Target.None;
            float least = 1f;
            // Things in the way of the hand would only be in the way: whatever is nearest to where they look wins
            float Off(Vector3 at, float room)
            {
                Vector3 to = at - c.Pos;
                float along = Vector3.Dot(to, way), far = to.magnitude;
                if (far > Rules.Reach || along < 0.05f && far > room) return 9f;
                float off = (to - way * along).magnitude / (room + 0.05f + far * 0.06f);
                if (off >= 1f) return 9f;
                for (float k = 0.3f; k < 0.95f; k += 0.3f) if (!Station.Free(c.Pos + to * k, 0f)) return 9f; // behind a corner
                return off * 0.8f + far * 0.1f;
            }
            if (c.Hand < 0)
                for (int k = 0; k < T.Length; k++)
                {
                    if (!T[k].Free) continue;
                    float off = Off(T[k].Pos, Rules.Bulk[(int)T[k].Kind] + 0.06f);
                    if (off < least) { least = off; best = new Target { Thing = k, Slot = -1 }; }
                }
            for (int s = 0; s < In.Length; s++)
            {
                var slot = Station.All[s];
                if (c.Hand >= 0 ? T[c.Hand].Kind != slot.Kind : In[s] < 0) continue;
                float off = Off(slot.Pos + slot.Out * 0.06f, wide[(int)slot.Kind]);
                if (off < least) { least = off; best = new Target { Thing = -1, Slot = s }; }
            }
            return best;
        }

        /// <summary>Somebody else has their hands on it.</summary>
        bool Taken(int i, int slot) => C[1 - i].Busy && C[1 - i].At == slot;

        void Use(int i)
        {
            var c = C[i];
            var t = c.Look;
            if (c.Busy) return;
            if (c.Hand >= 0)
            {
                int s = t.Slot;
                if (s < 0 || In[s] >= 0 && (T[In[s]].Strapped || Taken(i, s))) { Say(Ev.Deny, i, s, c.Pos); return; }
                int mine = c.Hand, theirs = In[s];
                if (theirs >= 0) { T[theirs].On = -1; T[theirs].Owner = -1; T[theirs].Straps = 0; }
                T[mine].By = -1; T[mine].On = s; T[mine].Owner = i; T[mine].Vel = T[mine].Spin = Vector3.zero;
                In[s] = mine;
                c.Hand = -1;
                Say(Ev.Place, i, mine, Station.All[s].Pos);
                if (theirs >= 0) { T[theirs].By = i; c.Hand = theirs; Say(Ev.Swap, i, theirs, Station.All[s].Pos); }
                else { c.Work = Work.Strap; c.At = s; c.Done = 0f; c.Fresh = true; }
            }
            else if (t.Thing >= 0)
            {
                T[t.Thing].By = i; c.Hand = t.Thing; T[t.Thing].Owner = -1;
                Say(Ev.Take, i, t.Thing, T[t.Thing].Pos);
            }
            else if (t.Slot >= 0 && !Taken(i, t.Slot))
            {
                c.At = t.Slot; c.Done = 0f; c.Fresh = false;
                c.Work = T[In[t.Slot]].Strapped ? Work.Undo : Work.Strap;
            }
            else Say(Ev.Deny, i, t.Slot, c.Pos);
        }

        /// <summary>How long what they're at takes.</summary>
        public float Needs(Crew c)
        {
            if (!c.Busy || In[c.At] < 0) return 1f;
            int kind = (int)Station.All[c.At].Kind;
            return c.Work == Work.Strap ? Rules.Strap[kind] : T[In[c.At]].Owner == (c == C[0] ? 0 : 1) ? Rules.UndoOwn : Rules.Undo[kind] * T[In[c.At]].Straps;
        }

        void Toil(int i, bool on)
        {
            var c = C[i];
            if (!c.Busy) return;
            int k = In[c.At];
            if (k < 0) { Stop(c); return; }
            if (!on)
            {
                // A short click on what isn't strapped takes it out
                if (c.Work == Work.Strap && !c.Fresh && c.Done < Rules.Quick)
                {
                    int s = c.At;
                    In[s] = -1; T[k].On = -1; T[k].Owner = -1; T[k].Straps = 0; T[k].By = i; c.Hand = k;
                    Say(Ev.Take, i, k, Station.All[s].Pos);
                }
                Stop(c);
                return;
            }
            Vector3 to = Station.All[c.At].Pos - c.Pos;
            if (to.magnitude > Rules.Lose || to.magnitude > 0.5f && Vector3.Angle(to, c.Fwd) > Rules.Off) { Stop(c); return; }
            bool theirs = T[k].Owner != i;
            float was = c.Done, need = Needs(c);
            c.Done += Rules.Frame;
            if (c.Work == Work.Undo && theirs && was < Rules.Alarm && c.Done >= Rules.Alarm) Say(Ev.Alarm, T[k].Owner, c.At, Station.All[c.At].Pos);
            if (c.Done < need) return;
            if (Waits(i)) { c.Done = need * 0.999f; return; }
            if (c.Work == Work.Undo)
            {
                T[k].Strapped = false;
                Say(Ev.Undone, i, k, T[k].Pos);
                Stop(c);
                if (theirs) { c.Work = Work.Strap; c.At = T[k].On; c.Fresh = true; } // and straight on: strapped again, it's theirs no more
            }
            else
            {
                T[k].Straps = Mathf.Min(Rules.Straps, theirs ? T[k].Straps + 1 : Mathf.Max(1, T[k].Straps));
                T[k].Strapped = true; T[k].Owner = i;
                Say(Ev.Tight, i, k, T[k].Pos);
                Stop(c);
            }
        }

        static void Stop(Crew c) { c.Work = Work.None; c.Done = 0f; c.Fresh = false; c.At = -1; }

        void Toss(int i)
        {
            var c = C[i];
            Stop(c);
            if (c.Hand >= 0)
            {
                int kind = (int)T[c.Hand].Kind;
                Say(Ev.Throw, i, c.Hand, T[c.Hand].Pos, Rules.Throw[kind]);
                Let(i, c.Fwd * Rules.Throw[kind]);
                c.Vel -= c.Fwd * (Rules.Recoil[kind] * (c.Braced ? 0.2f : 1f));
                return;
            }
            if (c.ShoveIn > 0f) return;
            var o = C[1 - i];
            Vector3 to = o.Pos + Vector3.down * 0.15f - c.Pos;
            c.ShoveIn = Rules.ShoveIn;
            bool hit = to.magnitude < Rules.ShoveReach && Vector3.Angle(to, c.Fwd) < 38f;
            Say(Ev.Shove, i, hit && !Waits(1 - i) ? 1 : 0, c.Pos + c.Fwd * 0.6f);
            if (!hit) return;
            if (!c.Braced) c.Vel -= c.Fwd * (Rules.Shove * 0.6f);
            if (Waits(1 - i)) return;
            o.Vel += c.Fwd * Rules.Shove;
            Daze(1 - i, Rules.ShoveDazes, 1, Rules.Shove);
        }

        /// <summary>What's in their hand goes its own way.</summary>
        void Let(int i, Vector3 speed)
        {
            var c = C[i];
            int k = c.Hand;
            if (k < 0) return;
            c.Hand = -1;
            T[k].By = -1; T[k].From = i; T[k].Mild = 0.45f;
            T[k].Vel = c.Vel + speed;
            T[k].Spin = c.Turn * new Vector3(60f, 25f, -40f) * (speed.sqrMagnitude > 1f ? 3f : 0.6f);
            if (speed == Vector3.zero) Say(Ev.Drop, i, k, T[k].Pos);
        }

        void Daze(int i, float time, int by, float power)
        {
            if (Waits(i)) return;
            var c = C[i];
            Say(Ev.Dazed, i, by, c.Pos, power);
            c.Dazed = Mathf.Max(c.Dazed, time); c.Peace = time + Rules.Peace;
            Stop(c);
            Let(i, Vector3.zero);
        }

        // ---------------------------------------------------------------- bumping into each other

        void Meet()
        {
            Crew a = C[0], b = C[1];
            Vector3 way = b.Pos - a.Pos;
            float far = way.magnitude, room = Rules.Size * 2f;
            if (far < room && far > 0.001f)
            {
                way /= far;
                float va = Vector3.Dot(a.Vel, way), vb = -Vector3.Dot(b.Vel, way), closing = va + vb;
                // Whoever holds on or works gives way less
                float sa = a.Braced ? 0.15f : 0.5f, sb = b.Braced ? 0.15f : 0.5f, sum = sa + sb;
                a.Pos -= way * ((room - far) * sa / sum); b.Pos += way * ((room - far) * sb / sum);
                if (closing > 0f)
                {
                    a.Vel -= way * (closing * 1.35f * sa / sum); b.Vel += way * (closing * 1.35f * sb / sum);
                    if (closing > Rules.Rams && Led < 0) // it takes knowing where both of them are
                    {
                        // The one who came flying keeps their wits
                        if (va < Rules.Rams * 0.8f && a.Peace <= 0f) Daze(0, Rules.RamDazes, 1, closing);
                        if (vb < Rules.Rams * 0.8f && b.Peace <= 0f) Daze(1, Rules.RamDazes, 1, closing);
                    }
                }
                Vector3 none = Vector3.zero;
                Station.Keep(ref a.Pos, ref none, Rules.Size, 0f); Station.Keep(ref b.Pos, ref none, Rules.Size, 0f);
            }

            for (int i = 0; i < 2; i++)
                for (int k = 0; k < T.Length; k++)
                {
                    if (!T[k].Free || T[k].From == i && T[k].Mild > 0f) continue;
                    var c = C[i];
                    int kind = (int)T[k].Kind;
                    Vector3 to = T[k].Pos - (c.Pos + Vector3.down * 0.12f);
                    float d = to.magnitude, r = 0.24f + Rules.Bulk[kind];
                    if (d >= r || d < 0.001f) continue;
                    to /= d;
                    float closing = Vector3.Dot(c.Vel - T[k].Vel, to), speed = -Vector3.Dot(T[k].Vel, to);
                    float heavy = kind == (int)Kind.Bag ? 0.45f : 0.06f;
                    T[k].Pos += to * (r - d);
                    if (closing <= 0f) continue;
                    T[k].Vel += to * (closing * 1.4f * (1f - heavy));
                    c.Vel -= to * (closing * 1.4f * heavy);
                    T[k].Spin += Vector3.Cross(to, c.Fwd) * (closing * 60f);
                    if (speed > Rules.Hurts && c.Peace <= 0f) Daze(i, Rules.Dazes[kind], 0, speed);
                }
        }

        // ---------------------------------------------------------------- things

        /// <summary>The engines fire: whatever isn't strapped comes out, unless somebody has their hands on it.</summary>
        void Shake(int burn)
        {
            for (int s = 0; s < In.Length; s++)
            {
                int k = In[s];
                if (k < 0 || T[k].Strapped) continue;
                if (C[0].Busy && C[0].At == s || C[1].Busy && C[1].At == s) continue;
                Pop(s);
            }
        }

        void Pop(int s)
        {
            int k = In[s];
            In[s] = -1;
            T[k].On = -1; T[k].Owner = -1; T[k].Straps = 0; T[k].From = -1;
            T[k].Pos = Station.All[s].Pos + Station.All[s].Out * (Rules.Bulk[(int)T[k].Kind] + 0.05f);
            T[k].Vel = Station.All[s].Out * 0.8f;
            T[k].Spin = Vector3.Cross(Station.All[s].Out, Station.All[s].Up) * 160f;
            Say(Ev.Loose, 0, k, T[k].Pos);
        }

        /// <summary>How something hangs in a slot: its label the right way up, its face to the room.</summary>
        public static Quaternion Set(int slot) => Quaternion.LookRotation(Station.All[slot].Out, Station.All[slot].Up);

        /// <summary>And where its middle is then.</summary>
        public static Vector3 Seat(int slot) => Station.All[slot].Pos + Station.All[slot].Out * Rules.Seat[(int)Station.All[slot].Kind];

        void Drift(int k, Vector3 pull)
        {
            const float dt = Rules.Frame;
            ref var t = ref T[k];
            float size = Rules.Bulk[(int)t.Kind];
            if (t.On >= 0)
            {
                t.Pos = Vector3.MoveTowards(t.Pos, Seat(t.On), 5f * dt); t.Rot = Quaternion.Slerp(t.Rot, Set(t.On), 18f * dt); t.Vel = t.Spin = Vector3.zero;
                return;
            }
            if (t.By >= 0)
            {
                var c = C[t.By];
                Vector3 at = c.Palm(t.Kind), none = Vector3.zero;
                Station.Keep(ref at, ref none, size * 0.7f, 0f);
                if (t.Kind == Kind.Plug) at = Tied(k, at);
                t.Vel = Vector3.ClampMagnitude((at - t.Pos) / dt, 12f);
                t.Pos += Vector3.ClampMagnitude(at - t.Pos, 9f * dt + c.Vel.magnitude * dt); // it flies into the hand rather than jumps
                Station.Keep(ref t.Pos, ref none, size * 0.7f, 0f);
                // Its label turned to who holds it
                t.Rot = Quaternion.Slerp(t.Rot, c.Turn * Quaternion.Euler(0f, 180f, 0f), 12f * dt);
                t.Spin = Vector3.zero;
                return;
            }
            t.Mild = Mathf.Max(0f, t.Mild - dt);
            t.Vel += pull * dt;
            // It slows down to a slow float, but never quite stops
            float fast = t.Vel.magnitude;
            if (fast > 0.18f) t.Vel *= 1f - (fast > 1.2f ? 0.25f : 0.55f) * dt;
            t.Vel = Vector3.ClampMagnitude(t.Vel, 9f);
            t.Pos += t.Vel * dt;
            float hit = Station.Keep(ref t.Pos, ref t.Vel, size, 0.5f);
            if (hit > 1.2f) { Say(Ev.Bounce, 0, k, t.Pos, hit); t.Spin = -t.Spin * 0.7f + new Vector3(t.Vel.z, t.Vel.x, t.Vel.y) * 30f; }
            if (t.Kind == Kind.Plug)
            {
                Vector3 held = Tied(k, t.Pos);
                if (held != t.Pos)
                {
                    Vector3 back = (held - t.Pos).normalized;
                    float away = -Vector3.Dot(t.Vel, back);
                    if (away > 0f) t.Vel += back * (away * 1.3f);
                    t.Pos = held;
                }
            }
            float turn = t.Spin.magnitude;
            if (turn > 45f) t.Spin *= 1f - 0.5f * dt;
            t.Spin = Vector3.ClampMagnitude(t.Spin, 400f);
            if (turn > 0.5f) t.Rot = Unit(Quaternion.AngleAxis(turn * dt, t.Spin) * t.Rot);
        }

        /// <summary>No further from where its cable comes out of the wall than the cable is long.</summary>
        static Vector3 Tied(int k, Vector3 at) { var root = Station.Roots[k - Station.FirstPlug]; return root + Vector3.ClampMagnitude(at - root, Rules.Cord); }

        static Quaternion Unit(Quaternion q) { float n = 1f / Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w); return new Quaternion(q.x * n, q.y * n, q.z * n, q.w * n); }

        // ---------------------------------------------------------------- the end

        void Finish()
        {
            for (int i = 0; i < 2; i++) { Stop(C[i]); Let(i, Vector3.zero); C[i].Look = Target.None; }
            report = null;
            Say(Ev.TimeUp);
        }

        /// <summary>Mission Control looks round.</summary>
        void Look()
        {
            float t = Since, next = t + Rules.Frame;
            if (Report.Where(t).stop != Report.Where(next).stop) Say(Ev.Room, 0, Report.Where(next).stop);
            for (int n = Report.Shown(t); n < Report.Shown(next); n++) { var f = Report.All[n]; Say(Ev.Stamp, f.Owner, n, Station.All[f.Slot].Pos, f.Right ? 1f : 0f); }
            if (t < Report.Verdict && next >= Report.Verdict) Say(Ev.Verdict, Mathf.Max(0, Report.Winner), Report.Winner);
            for (int k = 0; k < T.Length; k++) Drift(k, Vector3.zero);
        }

        // ---------------------------------------------------------------- over the network

        /// <summary>Everything that changes. What the seed has settled isn't in it.</summary>
        public void Sync(Tape t)
        {
            bool same = Over;
            int tick = Tick;
            t.Do(ref tick);
            Tick = tick;
            foreach (var c in C) c.Sync(t);
            for (int k = 0; k < T.Length; k++) same &= T[k].Sync(t);
            Moments.Sync(t);
            if (t.Writing) return;
            if (!same || !Over) report = null;
            for (int s = 0; s < In.Length; s++) In[s] = -1;
            for (int k = 0; k < T.Length; k++) if (T[k].On >= 0) In[T[k].On] = k;
            // Whatever may have become of the word: nobody holds what isn't in their hand
            for (int i = 0; i < 2; i++) if (C[i].Hand >= 0 && T[C[i].Hand].By != i) C[i].Hand = -1;
        }
    }
}
