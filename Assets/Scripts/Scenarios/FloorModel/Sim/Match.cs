using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Showroom.Sim
{
    /// <summary>What a player does in one step, on either side.</summary>
    public struct Stick
    {
        /// <summary>The guard checks what they look at, or a cushion is thrown.</summary>
        public bool Do;
        /// <summary>The guard's flashlight goes on or off.</summary>
        public bool Torch;
        public bool Run;
        /// <summary>x to the right, y forwards.</summary>
        public Vector2 Move;
        /// <summary>Degrees: to the right, and up.</summary>
        public float Yaw, Pitch;

        public const float Highest = 60f;
        /// <summary>These count even if they were only pressed for a moment.</summary>
        public const long Taps = 1 | 2;

        void Go(ref Press p) { p.Do(ref Do); p.Do(ref Torch); p.Do(ref Run); p.Do(ref Move, 6); p.Turn(ref Yaw, 14); p.Do(ref Pitch, -Highest, Highest, 13); }
        public long Pack() { var p = Press.Packing(); var s = this; s.Go(ref p); return p.All; }
        public static Stick Unpack(long all) { var p = Press.Unpacking(all); var s = new Stick(); s.Go(ref p); return s; }
    }

    public enum Ev
    {
        /// <summary>The night begins.</summary>
        Dark,
        /// <summary>The flashlight goes on, goes off, and is empty.</summary>
        On, Off, Empty,
        /// <summary>It is being charged, and full again.</summary>
        Plug, Full,
        /// <summary>The guard has checked piece N, and it is only furniture. Nothing: there was nothing near enough, or no light.</summary>
        Wrong, Nothing,
        /// <summary>A cushion is thrown, from At, and lands, at At.</summary>
        Throw, Thump,
        /// <summary>Somebody begins to push door N.</summary>
        Creak,
        /// <summary>Seconds left, near the end.</summary>
        Hurry,
        /// <summary>N: how, see End.</summary>
        Over,
    }

    public enum End { None, Out, Fired, Caught, Morning }

    public struct Event : IMoment
    {
        public Ev Kind;
        public int Who, N;
        public Vector2 At;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who << 4 | N << 5;
            t.Do(ref what);
            Kind = (Ev)Mathf.Clamp(what & 15, 0, (int)Ev.Over); Who = what >> 4 & 1; N = what >> 5 & 255;
            t.Open(); t.Rare(ref At); t.Close();
        }
    }

    /// <summary>
    /// A night in a furniture store, in steps of a sixtieth of a second. One player is a piece of furniture and wants to get out, the other
    /// is the guard with the flashlight. Nothing here knows about the screen. The same two sticks always give the same game.
    /// </summary>
    public sealed class Match : ITold<Event>
    {
        public readonly Store Store;
        /// <summary>Which player is the guard, and which one is furniture.</summary>
        public readonly int Guards, Hides;

        public const int Kept = 20;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();

        int tick;
        public int Tick => tick;
        public float Time => tick * Rules.Frame;
        /// <summary>How long the lights are still on, and then how long the night still is.</summary>
        public float Opening = Rules.Opening, Left = Rules.Night;
        public End End;
        /// <summary>This isn't the host's game, so it doesn't decide when it is over.</summary>
        public bool Led;

        // ---- The one who is furniture
        public Vector2 At;
        /// <summary>Which way they are turned, and how far they have got up: from 0, only furniture, to 1.</summary>
        public float Yaw, Up;
        /// <summary>How fast they go, and how far they have gone.</summary>
        public float Speed, Walked;
        /// <summary>How long each door has been pushed, and whether one is being pushed now.</summary>
        public readonly float[] Open = new float[2];
        public bool Pushes;
        public int Cushions = Rules.Cushions;
        /// <summary>How long the one in the air still flies, from where, to where, and how long until the next can be thrown.</summary>
        public float Flies, Wait;
        public Vector2 From, To;
        /// <summary>Where the ones that were thrown lie.</summary>
        public readonly Vector2[] Lie = new Vector2[Rules.Cushions];

        // ---- The guard
        public Vector2 Guard;
        public float Look, Pitch, Pace, Paced;
        /// <summary>The switch, how full the batteries are (0 to 1), and how much longer it is out after a mistake.</summary>
        public bool Switch = true, Plugged;
        public float Battery = 1f, Out;
        public int Wrong;
        /// <summary>Which pieces they have checked.</summary>
        public readonly bool[] Checked;

        /// <summary>What their hands did in the last step, by player.</summary>
        public readonly Stick[] Held = new Stick[2];

        public bool Over => End != End.None;
        public int Winner => End == End.None ? -1 : End == End.Out || End == End.Fired ? Hides : Guards;
        public bool Lights => Opening > 0f;
        /// <summary>The flashlight shines.</summary>
        public bool Shines => !Lights && Switch && Battery > 0f && Out <= 0f && !Plugged;
        public float Wide => Store.Wide(Store.Is);

        /// <param name="seed">What the store is thrown from.</param>
        public Match(int seed, int guards)
        {
            Store = new Store(seed);
            Guards = guards & 1; Hides = 1 - Guards;
            Checked = new bool[Store.Pieces.Count];
            At = Store.Start; Yaw = Mathf.Repeat(Store.StartYaw + 180f, 360f) - 180f;
            Guard = Store.Post; Look = -120f;
            Held[Guards] = Stick.Unpack(new Stick { Yaw = Look }.Pack());
            Held[Hides] = Stick.Unpack(new Stick { Yaw = Yaw }.Pack());
        }

        public void Sync(Tape t)
        {
            t.Do(ref tick); t.Do(ref Opening); t.Do(ref Left);
            int bits = (int)End | Cushions << 3 | Wrong << 5 | (Switch ? 1 << 7 : 0) | (Plugged ? 1 << 8 : 0) | (Pushes ? 1 << 9 : 0);
            t.Do(ref bits);
            End = (End)Mathf.Clamp(bits & 7, 0, (int)End.Morning); Cushions = bits >> 3 & 3; Wrong = bits >> 5 & 3; Switch = (bits >> 7 & 1) != 0; Plugged = (bits >> 8 & 1) != 0; Pushes = (bits >> 9 & 1) != 0;
            t.Do(ref At); t.Do(ref Yaw); t.Do(ref Walked); t.Do(ref Guard); t.Do(ref Look); t.Do(ref Pitch); t.Do(ref Pace); t.Do(ref Paced); t.Do(ref Battery); t.Do(Checked);
            t.Open();
            t.Rare(ref Up); t.Rare(ref Speed); t.Rare(ref Open[0]); t.Rare(ref Open[1]); t.Rare(ref Flies); t.Rare(ref Wait); t.Rare(ref From); t.Rare(ref To); t.Rare(ref Out);
            for (int i = 0; i < Lie.Length; i++) t.Rare(ref Lie[i]);
            t.Close();
            for (int i = 0; i < 2; i++)
            {
                // As they were pressed: two numbers
                long all = Held[i].Pack();
                int low = (int)(all & 0xFFFFFF), high = (int)(all >> 24);
                t.Do(ref low); t.Do(ref high);
                if (!t.Writing) Held[i] = Stick.Unpack((long)low | (long)high << 24);
            }
            Moments.Sync(t);
        }

        void Tell(Ev kind, int who, int n = 0, Vector2 at = default)
        {
            var e = new Event { Kind = kind, Who = who, N = n, At = at };
            Events.Add(e);
            Moments.Add(e);
        }

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            tick++;
            const float dt = Rules.Frame;
            Stick hide = Hides == 0 ? a : b, guard = Guards == 0 ? a : b;
            if (Over) { Speed = Pace = 0f; Held[0] = a; Held[1] = b; return; }
            if (Opening > 0f)
            {
                if ((Opening -= dt) <= 0f) { Opening = 0f; Tell(Ev.Dark, Guards); }
            }
            else
            {
                float was = Left;
                Left = Mathf.Max(0f, Left - dt);
                if (Left > 0f && Left < 10f && Mathf.CeilToInt(Left) != Mathf.CeilToInt(was)) Tell(Ev.Hurry, 0, Mathf.CeilToInt(Left));
            }
            Hide(hide, dt);
            Watch(guard, dt);
            Held[0] = a; Held[1] = b;
            if (!Over && Left <= 0f) Finish(End.Morning);
        }

        void Finish(End how)
        {
            if (Led || Over) return;
            End = how;
            Tell(Ev.Over, Winner, (int)how, At);
        }

        static Vector2 Way(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        static Vector2 Turned(Vector2 move, float yaw) { var f = Way(yaw); return new Vector2(move.x * f.y + move.y * f.x, move.y * f.y - move.x * f.x); }
        static float Round(float yaw) => Mathf.Repeat(yaw + 180f, 360f) - 180f;

        // ---------------------------------------------------------------- the one who is furniture

        /// <summary>Which door they stand at, or -1.</summary>
        public int AtDoor()
        {
            for (int i = 0; i < Store.Doors.Length; i++)
            {
                var d = Store.Doors[i];
                if (Mathf.Abs(At.x - d.At.x) < 0.95f && Mathf.Abs(At.y - d.At.y) < Wide + 0.35f) return i;
            }
            return -1;
        }

        void Hide(Stick s, float dt)
        {
            var move = Vector2.ClampMagnitude(s.Move, 1f);
            bool goes = !Lights && move.sqrMagnitude > 0.02f;
            Up = Mathf.MoveTowards(Up, goes ? 1f : 0f, dt / Rules.Rise);
            float fast = 0f;
            if (goes)
            {
                Yaw = Round(Mathf.MoveTowardsAngle(Yaw, s.Yaw, Rules.Turn * dt));
                fast = (s.Run ? Rules.Run : Rules.Creep) * Mathf.Clamp01((Up - 0.5f) * 2f);
            }
            var from = At;
            if (fast > 0f)
            {
                At = Store.Out(At + Turned(move, s.Yaw) * (fast * dt), Wide);
                var off = At - Guard; // not through the guard
                float near = off.magnitude, room = Wide + Rules.Wide;
                if (near < room && near > 0.001f) At = Store.Out(Guard + off * (room / near), Wide);
            }
            float gone = (At - from).magnitude;
            Speed += (gone / dt - Speed) * 0.3f;
            if (Speed < 0.01f) Speed = 0f;
            Walked += gone;

            int door = AtDoor();
            bool pushed = Pushes;
            Pushes = goes && door >= 0 && Vector2.Dot(Turned(move, s.Yaw), -Store.Doors[door].In) > 0.3f;
            if (Pushes)
            {
                if (!pushed) Tell(Ev.Creak, Hides, door, Store.Doors[door].At);
                if ((Open[door] += dt * Store.Weight(Store.Is)) >= Rules.Push) { Open[door] = Rules.Push; Finish(End.Out); }
            }

            // Cushions
            Wait = Mathf.Max(0f, Wait - dt);
            if (Flies > 0f && (Flies -= dt) <= 0f)
            {
                Flies = 0f;
                Lie[Mathf.Clamp(Rules.Cushions - 1 - Cushions, 0, Rules.Cushions - 1)] = To;
                Tell(Ev.Thump, Hides, 0, To);
            }
            if (s.Do && !Held[Hides].Do && !Lights && Cushions > 0 && Wait <= 0f && Flies <= 0f)
            {
                Cushions--;
                Wait = Rules.ThrowWait; Flies = Rules.Flight;
                From = At;
                var way = Way(s.Yaw);
                // Over what is low, but not through walls
                Store.First(new Vector3(At.x, 1.9f, At.y), new Vector3(At.x + way.x * Rules.Throw, 1.4f, At.y + way.y * Rules.Throw), out float part);
                To = Store.Out(At + way * (Rules.Throw * Mathf.Min(1f, part)), 0.25f);
                Tell(Ev.Throw, Hides, 0, At);
            }
        }

        // ---------------------------------------------------------------- the guard

        public Vector3 Eye => new Vector3(Guard.x, Rules.Eye, Guard.y);
        /// <summary>Where they look.</summary>
        public Vector3 Aim => Aimed(Look, Pitch);
        public static Vector3 Aimed(float yaw, float pitch) { var w = Way(yaw); float c = Mathf.Cos(pitch * Mathf.Deg2Rad); return new Vector3(w.x * c, Mathf.Sin(pitch * Mathf.Deg2Rad), w.y * c); }
        /// <summary>Where the light comes from.</summary>
        public Vector3 Torch => TorchAt(Guard, Look);
        public static Vector3 TorchAt(Vector2 guard, float look)
        {
            var w = Way(look);
            return new Vector3(guard.x + w.x * Rules.TorchAhead + w.y * Rules.TorchRight, Rules.TorchHigh, guard.y + w.y * Rules.TorchAhead - w.x * Rules.TorchRight);
        }

        /// <summary>Is this spot in the light of the flashlight?</summary>
        public bool InBeam(Vector3 spot, float more = 0f)
        {
            if (!Shines) return false;
            var way = spot - Torch;
            float far = way.magnitude;
            return far < Rules.Reach && Vector3.Dot(way, Aim) > far * Mathf.Cos((Rules.Beam + more) * Mathf.Deg2Rad) && Store.Clear(Torch, spot);
        }

        /// <summary>Is any of the one who is furniture in the light?</summary>
        public bool Lit
        {
            get
            {
                if (!Shines || (At - Guard).sqrMagnitude > (Rules.Reach + 1f) * (Rules.Reach + 1f)) return false;
                float high = Store.Size(Store.Is).y;
                var side = At - Guard;
                side = side.sqrMagnitude > 0.001f ? new Vector2(side.y, -side.x).normalized * (Wide * 0.8f) : Vector2.zero;
                for (int i = 0; i < 4; i++)
                {
                    var p = At + (i < 2 ? Vector2.zero : i == 2 ? side : -side);
                    if (InBeam(new Vector3(p.x, high * (i == 1 ? 0.92f : 0.45f), p.y))) return true;
                }
                return false;
            }
        }

        void Watch(Stick s, float dt)
        {
            Stick was = Held[Guards];
            Look = s.Yaw; Pitch = s.Pitch;
            var from = Guard;
            Guard = Store.Out(Guard + Turned(Vector2.ClampMagnitude(s.Move, 1f), Look) * ((s.Run ? Rules.Hurry : Rules.Walk) * dt), Rules.Wide);
            var off = Guard - At;
            float near = off.magnitude, room = Wide + Rules.Wide;
            if (near < room && near > 0.001f) Guard = Store.Out(At + off * (room / near), Rules.Wide);
            float gone = (Guard - from).magnitude;
            Pace += (gone / dt - Pace) * 0.3f;
            if (Pace < 0.01f) Pace = 0f;
            Paced += gone;
            if (Lights) return;

            // The flashlight
            if (s.Torch && !was.Torch && Battery > 0f) { Switch = !Switch; Tell(Switch ? Ev.On : Ev.Off, Guards); }
            Out = Mathf.Max(0f, Out - dt);
            bool charger = false;
            foreach (var c in Store.Chargers) charger |= (c - Guard).sqrMagnitude < Rules.Plug * Rules.Plug;
            if (!charger) Plugged = false;
            else if (!Plugged && Battery < 0.9f) { Plugged = true; Tell(Ev.Plug, Guards); }
            if (Plugged) { if ((Battery += dt / Rules.Charge) >= 1f) { Battery = 1f; Plugged = false; Switch = true; Tell(Ev.Full, Guards); } }
            else if (Shines && (Battery -= dt / Rules.Battery) <= 0f) { Battery = 0f; Tell(Ev.Empty, Guards); }

            if (s.Do && !was.Do) Check();
        }

        /// <summary>What they would check now: a piece, -1 for the one who is furniture, or -2.</summary>
        public int Before()
        {
            if (!Shines) return -2;
            // In first person a click goes where the middle of the picture is
            Vector3 eye = Eye, to = eye + Aim * Rules.Check;
            int who = Store.First(eye, to, out float part);
            var size = Store.Size(Store.Is);
            var them = new Box(At, new Vector2(size.x + 0.06f, size.z + 0.06f), Yaw, size.y + 0.35f * Up + 0.05f);
            if (them.Hit(eye, to - eye) < part) return -1;
            return who >= 0 && who < Store.Pieces.Count ? who : -2;
        }

        void Check()
        {
            int who = Before();
            if (who == -1) { Finish(End.Caught); return; }
            if (who < 0 || Checked[who]) { Tell(Ev.Nothing, Guards); return; }
            Checked[who] = true;
            Wrong++;
            Out = Rules.Dropped;
            Tell(Ev.Wrong, Guards, who, Store.Pieces[who].At);
            if (Wrong >= Rules.Mistakes) Finish(End.Fired);
        }
    }
}
