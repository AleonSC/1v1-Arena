using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Hang.Sim
{
    public enum Doing { Air, Swing, Kick, Dodge, Hurt, Out }

    /// <summary>One of the two.</summary>
    public struct Flyer
    {
        public Vector3 At, Speed;
        public Doing Doing;
        /// <summary>Seconds into what they are doing.</summary>
        public float For;
        /// <summary>The line they hang from: whether there is one, where it holds, how long it is, how long it has held, and what is left of it, 1 to 0.</summary>
        public bool On;
        public Vector3 Hook;
        public float Long, Hung, Left;
        /// <summary>The line they start on holds by itself until they take it, or for a moment.</summary>
        public bool First;
        /// <summary>Which side the last line went to.</summary>
        public float Side;
        /// <summary>Seconds until a line can be thrown, and until each move is ready again.</summary>
        public float Regrip, Kick, Yank, Dodge;
        /// <summary>What was asked for and couldn't be done yet: seconds that it is remembered.</summary>
        public float AskKick, AskYank, AskDodge;
        /// <summary>Seconds left of being stunned, and of being out of reach after a hit.</summary>
        public float Stun, Safe;
        public int Hits;
        /// <summary>The kick has hit, or was thrown from too far away to home in.</summary>
        public bool Struck, Far;
        /// <summary>The line that yanks: whether it is out, for how long, and whether it has caught them.</summary>
        public bool Shot, Caught;
        public float ShotFor;
        /// <summary>For the eye only: a somersault that is left, 1 to 0, which way they roll, and the moment after a kick has landed.</summary>
        public float Flip, Spin, Land;
        public Vector3 Towards;
        public Stick Held;

        public bool Free => Doing == Doing.Air || Doing == Doing.Swing;

        public void Sync(Tape t)
        {
            int all = (int)Doing | Hits << 3 | (Side > 0f ? 1 : 0) << 10 | (int)Held.Pack() << 11;
            t.Do(ref all);
            Doing = (Doing)Mathf.Min(all & 7, (int)Doing.Out); Hits = all >> 3 & 127; Side = (all >> 10 & 1) != 0 ? 1f : -1f; Held = Stick.Unpack(all >> 11 & 4095);
            t.Do(ref At); t.Do(ref Speed); t.Do(ref For);
            t.Open();
            t.Rare(ref On); t.Rare(ref Hook); t.Rare(ref Long); t.Rare(ref Hung); t.Rare(ref Regrip); t.Rare(ref Kick); t.Rare(ref Yank); t.Rare(ref Dodge); t.Rare(ref AskKick); t.Rare(ref AskYank); t.Rare(ref AskDodge);
            t.Rare(ref Stun); t.Rare(ref Safe);
            t.Close();
            t.Open();
            t.Rare(ref Struck); t.Rare(ref Far); t.Rare(ref Shot); t.Rare(ref Caught); t.Rare(ref ShotFor); t.Rare(ref Flip); t.Rare(ref Spin); t.Rare(ref Land); t.Rare(ref Towards); t.Rare(ref First);
            t.Close();
            t.Do(ref Left);
        }
    }

    public enum Ev { Throw, Let, Snap, Cut, Wind, Shoot, Dodge, Hit, Yank, Read, Whiff, Wall, Fall }

    /// <summary>Something that has just happened. Who: whose line, move or fall it is; of a hit, who was hit.</summary>
    public struct Moment : IMoment
    {
        public Ev Kind;
        public int Who;
        public Vector3 At;

        public void Sync(Tape t)
        {
            int all = (int)Kind << 1 | Who;
            t.Do(ref all); t.Do(ref At);
            Kind = (Ev)Mathf.Clamp(all >> 1, 0, (int)Ev.Fall); Who = all & 1;
        }
    }

    /// <summary>
    /// The whole game: two of them swing up an avenue that never ends, and whoever touches the street has lost. No scene objects, and dice
    /// that go over the line, so the same hands always lead to the same game: that is what lets the joiner's machine run its own (Online.cs).
    /// </summary>
    public sealed class Chase : ITold<Moment>
    {
        const float Dt = Rules.Dt;
        /// <summary>That many of the latest events go over the line with the game.</summary>
        public const int Kept = 16;

        public readonly Flyer[] P = new Flyer[2];
        public readonly Avenue Avenue;
        public int Tick { get; private set; }
        /// <summary>Seconds of the round: slower than the clock on the wall while time is slow.</summary>
        public float Time { get; private set; }
        /// <summary>-1 until somebody has touched the street.</summary>
        public int Winner { get; private set; } = -1;
        public bool Over => Winner >= 0;
        /// <summary>Seconds since then.</summary>
        public float Since { get; private set; }
        /// <summary>How fast time goes: 0 while a hit is felt, less than 1 after a dodge at the last moment.</summary>
        public float Pace => stop > 0f ? 0f : slow > 0f ? Rules.Slow : 1f;
        /// <summary>This isn't the host's machine: nobody falls here until the host says so.</summary>
        public bool Led;

        public readonly List<Moment> Events = new List<Moment>();
        public Moments<Moment> Moments { get; } = new Moments<Moment>(Kept);

        readonly Dice dice;
        float stop, slow;

        public Chase(int seed)
        {
            dice = new Dice(seed);
            Avenue = new Avenue(seed);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                ref var p = ref P[i];
                p = new Flyer { At = new Vector3(side * 5f, 38f, 0f), Speed = new Vector3(0f, -2f, Rules.Run), Side = side, Left = 1f, Kick = 1.2f, Yank = 2.5f, On = true, First = true, Doing = Doing.Swing };
                p.Hook = Avenue.Hold(side, 21f, 62f);
                p.Long = (p.At - p.Hook).magnitude + 0.4f;
            }
        }

        void Say(Ev kind, int who, Vector3 at)
        {
            var m = new Moment { Kind = kind, Who = who, At = at };
            Events.Add(m);
            Moments.Add(m);
        }

        // ---------------------------------------------------------------- lines

        /// <summary>To the front of a building ahead: on the side they steer to, or else not the side they were on before.</summary>
        void Throw(ref Flyer p, int who)
        {
            p.Side = Mathf.Abs(p.Held.Steer) > 0.3f ? Mathf.Sign(p.Held.Steer) : Mathf.Abs(p.At.x) > 5f ? -Mathf.Sign(p.At.x) : -p.Side;
            float ahead = 19f + (float)dice.NextDouble() * 6f, up = 21f + (float)dice.NextDouble() * 4f;
            p.Hook = Avenue.Hold(p.Side, p.At.z + ahead, Mathf.Min(p.At.y + up, 80f), p.At.y + 9f);
            p.Long = (p.At - p.Hook).magnitude + 0.4f;
            p.On = true; p.Hung = 0f; p.Left = 1f;
            p.Doing = Doing.Swing; p.For = 0f;
            Say(Ev.Throw, who, p.Hook);
        }

        /// <summary>Let: of their own accord, which is worth a leap if they are on their way up. Otherwise it broke, or was cut.</summary>
        void Drop(ref Flyer p, int who, Ev why, bool leap = false)
        {
            if (!p.On) return;
            var hook = p.Hook;
            p.On = p.First = false; p.Left = 1f; p.Long = p.Hung = 0f; p.Hook = Vector3.zero;
            if (p.Doing == Doing.Swing)
            {
                p.Doing = Doing.Air; p.For = 0f;
                if (leap && p.Speed.y > 2f) { p.Speed.y += Rules.Leap + Mathf.Clamp((Rules.LeapFrom - p.At.y) * 0.26f, 0f, Rules.LeapLow); p.Flip = 1f; }
            }
            Say(why, who, hook);
        }

        // ---------------------------------------------------------------- moves

        void Ask(ref Flyer p, int who, in Stick now)
        {
            if (now.Kick && !p.Held.Kick) p.AskKick = Rules.Early;
            if (now.Yank && !p.Held.Yank) p.AskYank = Rules.Early;
            if (now.Dodge && !p.Held.Dodge) p.AskDodge = Rules.Early;
            p.Held = now;
            if (p.Stun > 0f || p.Doing == Doing.Out) return;

            if (p.AskDodge > 0f && p.Dodge <= 0f && p.Doing != Doing.Kick && p.Doing != Doing.Dodge)
            {
                p.AskDodge = 0f; p.Dodge = Rules.DodgeWait;
                p.Doing = Doing.Dodge; p.For = 0f;
                p.Spin = Mathf.Abs(now.Steer) > 0.3f ? Mathf.Sign(now.Steer) : p.At.x > 0f ? -1f : 1f;
                p.Speed.x += p.Spin * 9f; p.Speed.y += 3f;
                Say(Ev.Dodge, who, p.At);
            }
            if (!p.Free) return;
            if (p.AskKick > 0f && p.Kick <= 0f)
            {
                p.AskKick = 0f; p.Kick = Rules.KickWait;
                Drop(ref p, who, Ev.Let);
                p.Doing = Doing.Kick; p.For = 0f; p.Struck = false;
                p.Far = (P[1 - who].At - p.At).magnitude > Rules.KickReach;
                Say(Ev.Wind, who, p.At);
            }
            else if (p.AskYank > 0f && p.Yank <= 0f && !p.Shot)
            {
                p.AskYank = 0f; p.Yank = Rules.YankWait;
                p.Shot = true; p.Caught = false; p.ShotFor = 0f;
                Say(Ev.Shoot, who, p.At);
            }
        }

        void Hurt(ref Flyer q, int who, ref Flyer by, Vector3 thrown, float stun)
        {
            q.Hits = Mathf.Min(q.Hits + 1, 99);
            q.Safe = Rules.Safe;
            Drop(ref q, who, Ev.Cut);
            q.Shot = false; q.ShotFor = 0f; q.Flip = q.Land = 0f;
            q.Doing = Doing.Hurt; q.For = 0f;
            q.Stun = stun + Rules.Worse * Mathf.Min(q.Hits, Rules.WorstAt);
            q.Speed = thrown;
            by.Kick = Mathf.Min(by.Kick, 0.7f);
        }

        /// <summary>Dodged at the last moment: time slows down, all of theirs is ready again, and the other one hangs in the air.</summary>
        void Read(ref Flyer q, int who, ref Flyer p)
        {
            slow = Rules.SlowFor;
            q.Dodge = q.Kick = q.Yank = 0f;
            Drop(ref p, 1 - who, Ev.Cut);
            p.Doing = Doing.Hurt; p.For = 0f; p.Stun = 0.5f; p.Shot = false; p.ShotFor = 0f;
            Say(Ev.Read, who, q.At);
        }

        void Kick(ref Flyer p, ref Flyer q, int who, float dt)
        {
            var to = q.At - p.At;
            float d = to.magnitude;
            if (p.For < Rules.KickWind) { p.Speed.y = Mathf.Max(p.Speed.y, 0f); return; }
            if (!p.Struck)
            {
                if (p.For < Rules.KickWind + Rules.KickChase && !p.Far && q.Doing != Doing.Out)
                    p.Speed += (q.Speed * 0.92f + to / Mathf.Max(d, 0.1f) * (Rules.KickSpeed * 0.75f) - p.Speed) * Mathf.Min(1f, dt * 16f);
                if (d < Rules.KickHit && q.Safe <= 0f && q.Doing != Doing.Out)
                {
                    p.Struck = true;
                    if (q.Doing == Doing.Dodge) { if (q.For < Rules.Late) { Read(ref q, 1 - who, ref p); return; } }
                    else
                    {
                        float side = Mathf.Abs(to.x) > 0.05f ? Mathf.Sign(to.x) : q.At.x < 0f ? 1f : -1f;
                        var at = q.At;
                        Hurt(ref q, 1 - who, ref p, new Vector3(side * 7f + p.Speed.x * 0.2f, -5f, Rules.Run + 3f), Rules.KickStun);
                        p.Speed = new Vector3(-side * 5f, 14f, Rules.Run - 2f);
                        p.Doing = Doing.Air; p.For = 0f; p.Flip = 1f; p.Land = 0.2f; p.Towards = to;
                        stop = Rules.KickStop;
                        Say(Ev.Hit, 1 - who, at);
                        return;
                    }
                }
            }
            if (p.For > Rules.KickWind + Rules.KickFor)
            {
                p.Doing = Doing.Air; p.For = 0f;
                if (!p.Struck) Say(Ev.Whiff, who, p.At);
            }
        }

        void Reel(ref Flyer p, ref Flyer q, int who, float dt)
        {
            p.ShotFor += dt;
            if (!p.Caught && p.ShotFor > Rules.YankFlies && p.ShotFor < Rules.YankFor - 0.13f)
            {
                var to = p.At - q.At;
                float d = to.magnitude;
                if (d > Rules.YankReach || q.Doing == Doing.Out || q.Safe > 0f) p.ShotFor = Rules.YankFor - 0.12f;
                else if (q.Doing == Doing.Dodge) { Read(ref q, 1 - who, ref p); return; }
                else
                {
                    p.Caught = true;
                    to /= Mathf.Max(1f, d);
                    var at = q.At;
                    Hurt(ref q, 1 - who, ref p, new Vector3(to.x * 13f, -7f, Rules.Run + to.z * 9f), Rules.YankStun);
                    p.Speed.y = Mathf.Max(p.Speed.y, 0f) + 11f;
                    stop = Rules.YankStop;
                    Say(Ev.Yank, 1 - who, at);
                }
            }
            if (p.ShotFor > Rules.YankFor) { p.Shot = p.Caught = false; p.ShotFor = 0f; }
        }

        // ---------------------------------------------------------------- a step

        public void Step(Stick red, Stick blue)
        {
            Tick++;
            float dt = Dt * Pace;
            if (Over) Since += Dt;
            else { Ask(ref P[0], 0, red); Ask(ref P[1], 1, blue); }
            if (stop > 0f) { stop = Mathf.Max(0f, stop - Dt); return; }
            slow = Mathf.Max(0f, slow - Dt);
            Time += dt;

            float mid = (P[0].At.z + P[1].At.z) * 0.5f;
            for (int i = 0; i < 2; i++) Fly(ref P[i], ref P[1 - i], i, mid, dt);
            if (Over || Led) return;
            bool a = P[0].At.y < Rules.Floor, b = P[1].At.y < Rules.Floor;
            if (!a && !b) return;
            int down = a && b ? P[0].At.y < P[1].At.y ? 0 : P[1].At.y < P[0].At.y ? 1 : dice.Next(2) : a ? 0 : 1;
            ref var p = ref P[down];
            p.At.y = Rules.Floor;
            Drop(ref p, down, Ev.Cut);
            p.Doing = Doing.Out; p.For = 0f; p.Shot = false; p.Stun = 0f;
            Winner = 1 - down;
            Say(Ev.Fall, down, p.At);
        }

        static float Less(float v, float dt) => v > dt ? v - dt : 0f;

        void Fly(ref Flyer p, ref Flyer q, int who, float mid, float dt)
        {
            p.For += dt;
            p.Land = Less(p.Land, dt); p.Flip = Less(p.Flip, dt * 1.25f);
            p.Kick = Less(p.Kick, dt); p.Yank = Less(p.Yank, dt); p.Dodge = Less(p.Dodge, dt);
            p.AskKick = Less(p.AskKick, dt); p.AskYank = Less(p.AskYank, dt); p.AskDodge = Less(p.AskDodge, dt);
            p.Safe = Less(p.Safe, dt); p.Regrip = Less(p.Regrip, dt);
            if (p.Land <= 0f) p.Towards = Vector3.zero;
            if (p.Doing == Doing.Out) { p.Speed *= Mathf.Max(0f, 1f - 12f * dt); p.At.x += p.Speed.x * dt; p.At.z += p.Speed.z * dt; return; }

            // Whoever has won swings on by themselves
            if (Over) p.Held = new Stick { Swing = p.On ? !(p.At.z > p.Hook.z + 11f && p.Speed.y > 4f) : p.Speed.y < 0f && p.At.y < 44f };
            float steer = Mathf.Abs(p.Held.Steer) > 0.1f ? p.Held.Steer : 0f;
            if (p.Stun > 0f && (p.Stun -= dt) <= 0f) { p.Stun = 0f; p.Doing = Doing.Air; p.For = 0f; }

            if (p.Free && p.Held.Swing && !p.On && p.Regrip <= 0f && p.Stun <= 0f) { Throw(ref p, who); p.Regrip = Rules.Regrip; }
            if (p.First && (p.Held.Swing || p.Hung > Rules.FirstFor)) p.First = false;
            if (p.On && !p.Held.Swing && !p.First && p.Doing != Doing.Dodge) Drop(ref p, who, Ev.Let, true);
            if (p.Doing == Doing.Dodge && p.For > Rules.DodgeFor) { p.Doing = p.On ? Doing.Swing : Doing.Air; p.For = 0f; }

            p.Speed.y -= Rules.Gravity * dt * (p.Doing == Doing.Hurt ? 0.92f : 1f);
            if (p.Held.Dive && !p.On && p.Stun <= 0f) p.Speed.y -= Rules.Dive * dt;
            if (p.Doing != Doing.Hurt) p.Speed.x += (steer * Rules.Steer - p.At.x * Mathf.Lerp(2.2f, 0.6f, Mathf.Abs(steer)) - p.Speed.x * 1.6f) * dt;
            // The two never lose each other: whoever is behind goes faster
            if (p.Doing != Doing.Kick) p.Speed.z += (Rules.Run + Mathf.Clamp((mid - p.At.z) * 1.5f, -9f, 14f) - p.Speed.z) * (p.On ? 1.1f : 0.9f) * dt;

            if (p.On)
            {
                p.Hung += dt;
                p.Left = 1f - p.Hung / Rules.Holds(Time);
                if (p.Left <= 0f) { Drop(ref p, who, Ev.Snap); p.Regrip = Rules.Snapped; }
                else Hang(ref p, dt);
            }
            if (p.Doing == Doing.Kick) Kick(ref p, ref q, who, dt);
            if (p.Shot) Reel(ref p, ref q, who, dt);

            p.At += p.Speed * dt;
            if (Mathf.Abs(p.At.x) > Rules.Wall)
            {
                float side = Mathf.Sign(p.At.x);
                p.At.x = side * Rules.Wall;
                if (p.Speed.x * side > 0f)
                {
                    if (Mathf.Abs(p.Speed.x) > 5f) Say(Ev.Wall, who, p.At);
                    p.Speed.x *= -0.7f;
                }
            }
            if (p.At.y > Rules.Ceiling && p.Speed.y > 0f) p.Speed.y *= 1f - 4f * dt;
            if (Over && p.At.y < Rules.Floor) { p.At.y = Rules.Floor; p.Speed.y = 18f; }
            if (Led && p.At.y < Rules.Floor) { p.At.y = Rules.Floor; p.Speed.y = Mathf.Max(0f, p.Speed.y); }
        }

        /// <summary>A line that can't be longer than it is: it is pulled in on the way down, and more of it close to the street.</summary>
        static void Hang(ref Flyer p, float dt)
        {
            if (p.At.z <= p.Hook.z || p.At.y < 11f) p.Long = Mathf.Max(Rules.Shortest, p.Long - (p.Hung < 0.6f ? 4f : 1f) * (p.At.y < 20f ? 1f + (20f - p.At.y) * 0.35f : 1f) * dt);
            var off = p.At - p.Hook;
            float d = off.magnitude;
            if (d <= p.Long) return;
            off /= d;
            p.At -= off * ((d - p.Long) * 0.5f);
            float away = Vector3.Dot(p.Speed, off);
            if (away > 0f) { p.Speed.x -= off.x * away * 0.4f; p.Speed.y -= off.y * away; p.Speed.z -= off.z * away; }
            if (p.Speed.sqrMagnitude < Rules.Fastest * Rules.Fastest) p.Speed *= 1f + dt * (p.Speed.y < 0f ? 0.5f : 0.4f);
        }

        // ---------------------------------------------------------------- online

        public void Sync(Tape t)
        {
            int tick = Tick, winner = Winner + 1;
            float time = Time, since = Since;
            t.Do(ref tick); t.Do(ref winner); t.Do(ref time); t.Do(ref since); t.Do(ref stop); t.Do(ref slow);
            Tick = Mathf.Max(0, tick); Winner = Mathf.Clamp(winner, 0, 2) - 1; Time = time; Since = since;
            dice.Sync(t);
            for (int i = 0; i < 2; i++) P[i].Sync(t);
            Moments.Sync(t);
        }
    }
}
