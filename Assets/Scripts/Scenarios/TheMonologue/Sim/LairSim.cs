using Foresight;
using UnityEngine;

namespace Lair.Sim
{
    public enum Doing { Free, Slide, Punch, Tube, Falling, Down, Flat, Hot, Thrown, Cool, Slam }
    public enum Phase { Ready, Warn, Strike, Rest }
    public enum GoonDoing { Gone, Enter, Walk, Aim, Bash, Out }

    public sealed class Hero
    {
        public int Floor, Facing = 1;
        /// <summary>Along the floor, and above it.</summary>
        public float X = Plan.Start, Y, Speed, Rise;
        public Doing Doing;
        /// <summary>Seconds in what he is doing, and where it started. Falling, or flattened: where he slides to.</summary>
        public float Since, From;
        public float Still, Safe;
        /// <summary>How long he can still say something cool, and about what.</summary>
        public float Chance;
        public Trap About;
        internal float Rest, Quiet, Up, Down;
        internal bool WasUp, WasDown;

        /// <summary>He has something cool to say as soon as he is back on his feet.</summary>
        internal bool Tells;

        public bool Grounded => Y <= 0f && Rise <= 0f;
        public bool Busy => Doing != Doing.Free && Doing != Doing.Slide && Doing != Doing.Punch;
        /// <summary>Which floor the villain should be worrying about.</summary>
        public int Heading => Doing == Doing.Tube && Since > 0.4f ? Floor + 1 : Doing == Doing.Falling ? Floor - 1 : Floor;

        public void Sync(Tape t)
        {
            int all = Floor | (Facing > 0 ? 8 : 0) | (int)Doing << 4 | (int)About << 8 | (WasUp ? 2048 : 0) | (WasDown ? 4096 : 0) | (Tells ? 8192 : 0);
            t.Do(ref all);
            Floor = all & 7; Facing = (all & 8) != 0 ? 1 : -1; Doing = (Doing)(all >> 4 & 15); About = (Trap)(all >> 8 & 7);
            WasUp = (all & 2048) != 0; WasDown = (all & 4096) != 0; Tells = (all & 8192) != 0;
            t.Do(ref X); t.Do(ref Y); t.Do(ref Speed); t.Do(ref Rise); t.Do(ref Since); t.Do(ref From); t.Do(ref Still); t.Do(ref Safe); t.Do(ref Chance);
            t.Do(ref Rest); t.Do(ref Quiet); t.Do(ref Up); t.Do(ref Down);
        }
    }

    public sealed class Villain
    {
        /// <summary>Which of the floor's three traps he has his hand on.</summary>
        public int Hand = 1;
        public int Speech, Sentence;
        /// <summary>Seconds into the sentence, sentences in a row, and how long he has been talking.</summary>
        public float Into, Roll, Talk;
        public float Lost, Busy;
        internal bool WasLeft, WasRight, WasUp, WasDown;
        public bool Talking => Talk > 0f;

        public void Sync(Tape t)
        {
            int all = Hand | Speech << 2 | Sentence << 4 | (WasLeft ? 512 : 0) | (WasRight ? 1024 : 0) | (WasUp ? 2048 : 0) | (WasDown ? 4096 : 0);
            t.Do(ref all);
            Hand = all & 3; Speech = all >> 2 & 3; Sentence = all >> 4 & 31;
            WasLeft = (all & 512) != 0; WasRight = (all & 1024) != 0; WasUp = (all & 2048) != 0; WasDown = (all & 4096) != 0;
            t.Do(ref Into); t.Do(ref Roll); t.Do(ref Talk); t.Do(ref Lost); t.Do(ref Busy);
        }
    }

    public struct TrapState
    {
        public Phase Phase;
        public float Since;
        /// <summary>The laser: high enough to slide under, rather than low enough to jump.</summary>
        public bool High;
        internal bool Near, Told;

        public void Sync(Tape t)
        {
            int all = (int)Phase | (High ? 4 : 0) | (Near ? 8 : 0) | (Told ? 16 : 0);
            t.Do(ref all); t.Do(ref Since);
            Phase = (Phase)(all & 3); High = (all & 4) != 0; Near = (all & 8) != 0; Told = (all & 16) != 0;
        }
    }

    public struct Goon
    {
        public GoonDoing Doing;
        public int Floor, Facing;
        public float X, Since, Reload;
        /// <summary>Which door he came out of.</summary>
        public float Door;

        public void Sync(Tape t)
        {
            int all = (int)Doing | Floor << 3 | (Facing > 0 ? 64 : 0);
            t.Do(ref all); t.Do(ref X); t.Do(ref Since); t.Do(ref Reload); t.Do(ref Door);
            Doing = (GoonDoing)(all & 7); Floor = all >> 3 & 7; Facing = (all & 64) != 0 ? 1 : -1;
        }
    }

    public enum Happening { None, Jump, Slide, Land, Swing, Knock, Spring, Strike, Caught, Quip, Said, Shot, Bash, Tube, Pick, Stopped, Fired }

    /// <summary>Something to see or hear. What: a trap, a sentence, a quip or whether a shot hit; Floor and X: where; When: in which step.</summary>
    public struct Moment : IMoment
    {
        public Happening Kind;
        public int What, Floor, When;
        public float X;

        public void Sync(Tape t)
        {
            int all = (int)Kind | What << 5 | Floor << 9;
            t.Do(ref all); t.Do(ref When); t.Do(ref X);
            Kind = (Happening)(all & 31); What = all >> 5 & 15; Floor = all >> 9 & 7;
        }
    }

    /// <summary>
    /// The whole game without a single thing on screen. The hero runs up through five floors to the button; the villain
    /// either talks, which charges the laser, or springs traps, which doesn't.
    /// </summary>
    public sealed class LairSim : ITold<Moment>
    {
        public const int Kept = 16;

        public float Time, Clock = Rules.Seconds;
        /// <summary>0 while it goes on, 1 for the hero, 2 for the villain; Late: the hero won because time ran out.</summary>
        public int Outcome;
        public bool Late;
        public readonly Hero Hero = new Hero();
        public readonly Villain Villain = new Villain();
        public readonly TrapState[] Traps = new TrapState[Plan.Traps];
        public readonly Goon[] Goons = new Goon[Rules.Goons];
        public Moments<Moment> Moments { get; } = new Moments<Moment>(Kept);
        /// <summary>Steps taken, and seconds since it was decided.</summary>
        public int Tick { get; private set; }
        public float Over;
        /// <summary>What the two pressed last.</summary>
        public Pad HeroHeld, VillainHeld;
        /// <summary>On the joiner's machine, which runs ahead of the host's: 1 when they are the hero, 2 when they are the villain. How it ends is not for that one to say; nor, to the villain, whether the hero got away.</summary>
        public int Led;

        readonly Dice dice;
        int lastQuip;

        public LairSim(int seed)
        {
            dice = new Dice(seed);
            Villain.Speech = dice.Next(Speech.All.Length);
        }

        public Speech.Sentence[] Words => Speech.All[Villain.Speech];

        /// <summary>How far the laser is charged, 0 to 1.</summary>
        public float Charge => ChargeOf(Villain);
        public static float ChargeOf(Villain v)
        {
            float all = 0f, done = 0f;
            var words = Speech.All[v.Speech];
            for (int i = 0; i < words.Length; i++)
            {
                all += words[i].Long;
                done += i < v.Sentence ? words[i].Long : i == v.Sentence ? Mathf.Min(v.Into, words[i].Long) : 0f;
            }
            return done / all;
        }

        void Tell(Happening kind, int what, float x, int floor)
        {
            Moments.Add(new Moment { Kind = kind, What = what, X = x, Floor = floor, When = Tick });
        }
        void Tell(Happening kind, int what = 0) => Tell(kind, what, Hero.X, Hero.Floor);

        /// <summary>All of it, for the line.</summary>
        public void Sync(Tape t)
        {
            int tick = Tick, all = Outcome | (Late ? 4 : 0) | lastQuip << 3;
            t.Do(ref tick); t.Do(ref all); t.Do(ref Time); t.Do(ref Clock); t.Do(ref Over);
            Tick = tick; Outcome = all & 3; Late = (all & 4) != 0; lastQuip = all >> 3 & 3;
            HeroHeld.Sync(t); VillainHeld.Sync(t);
            Hero.Sync(t); Villain.Sync(t); dice.Sync(t);
            for (int i = 0; i < Traps.Length; i++) Traps[i].Sync(t);
            for (int i = 0; i < Goons.Length; i++) Goons[i].Sync(t);
            Moments.Sync(t);
        }

        public void Step(Pad hero, Pad villain, float dt)
        {
            Tick++;
            Time += dt;
            HeroHeld = hero; VillainHeld = villain;
            HeroHeld.Hit = VillainHeld.Hit = false;
            if (Outcome != 0) { hero = villain = default; Over += dt; }
            else
            {
                Clock -= dt;
                if (Clock <= 0f) { Clock = 0f; if (Led == 0) { Outcome = 1; Late = true; Tell(Happening.Stopped, 1); } }
            }
            StepVillain(villain, dt);
            StepTraps(dt);
            StepHero(hero, dt);
            StepGoons(dt);
        }

        // ---------------------------------------------------------------- the villain

        void StepVillain(Pad pad, float dt)
        {
            var v = Villain;
            bool left = pad.Move.x < -0.5f, right = pad.Move.x > 0.5f, up = pad.Move.y > 0.5f, down = pad.Move.y < -0.5f;
            v.Lost = Mathf.Max(0f, v.Lost - dt);
            v.Busy = Mathf.Max(0f, v.Busy - dt);
            if (Outcome == 0)
            {
                bool talk = pad.Act && v.Lost <= 0f && v.Busy <= 0f;
                if (talk)
                {
                    v.Talk += dt;
                    if (v.Talk > Rules.Lead) v.Into += dt * (1f + Mathf.Min(Rules.RollMost, v.Roll * Rules.Roll));
                    if (Led != 0 && v.Sentence == Words.Length - 1) v.Into = Mathf.Min(v.Into, Words[v.Sentence].Long * 0.999f);
                    if (v.Into >= Words[v.Sentence].Long)
                    {
                        Tell(Happening.Said, v.Sentence);
                        v.Sentence++; v.Into = 0f; v.Roll++;
                        if (v.Sentence >= Words.Length) { Outcome = 2; v.Talk = 0f; Tell(Happening.Fired); }
                    }
                }
                else
                {
                    v.Talk = v.Roll = 0f;
                    if (left && !v.WasLeft && v.Hand > 0) { v.Hand--; Tell(Happening.Pick, v.Hand); }
                    if (right && !v.WasRight && v.Hand < Plan.PerFloor - 1) { v.Hand++; Tell(Happening.Pick, v.Hand); }
                    if ((up && !v.WasUp || down && !v.WasDown) && v.Lost <= 0f && v.Busy <= 0f) Spring(Hero.Heading * Plan.PerFloor + v.Hand, up);
                }
            }
            else v.Talk = 0f;
            v.WasLeft = left; v.WasRight = right; v.WasUp = up; v.WasDown = down;
        }

        public bool CanSpring(int trap)
        {
            if (Traps[trap].Phase != Phase.Ready) return false;
            if (Plan.Kind(trap) != Trap.Henchmen) return true;
            int free = 0;
            foreach (var g in Goons) if (g.Doing == GoonDoing.Gone) free++;
            return free >= 2;
        }

        void Spring(int trap, bool high)
        {
            if (!CanSpring(trap)) return;
            Traps[trap] = new TrapState { Phase = Phase.Warn, High = high };
            Villain.Busy = Rules.Pull;
            Tell(Happening.Spring, trap, Plan.At(trap), trap / Plan.PerFloor);
        }

        // ---------------------------------------------------------------- the traps

        void StepTraps(float dt)
        {
            for (int i = 0; i < Traps.Length; i++)
            {
                ref var t = ref Traps[i];
                if (t.Phase == Phase.Ready) continue;
                t.Since += dt;
                var kind = Plan.Kind(i);
                int floor = i / Plan.PerFloor;
                float at = Plan.At(i), off = Mathf.Abs(Hero.X - at);
                bool here = Hero.Floor == floor && Hero.Doing != Doing.Tube && Hero.Doing != Doing.Falling && Hero.Doing != Doing.Thrown;
                if (t.Phase == Phase.Warn && t.Since >= Rules.Warn(kind))
                {
                    t.Phase = Phase.Strike; t.Since = 0f;
                    t.Near = here && off < Wide(kind) + Rules.Close && kind != Trap.Henchmen;
                    Tell(Happening.Strike, i, at, floor);
                    if (kind == Trap.Henchmen) Send(floor, at);
                    if (kind == Trap.Press)
                    {
                        if (here && off < Plan.Press * 0.5f + 0.12f && Hurt(Doing.Flat, kind)) { Hero.From = Mathf.Clamp(Hero.X, at - 0.7f, at + 0.7f); t.Near = false; }
                        for (int g = 0; g < Goons.Length; g++) if (Up(g) && Goons[g].Floor == floor && Mathf.Abs(Goons[g].X - at) < Plan.Press * 0.5f) Knock(g);
                    }
                }
                if (t.Phase == Phase.Strike)
                {
                    if (kind == Trap.Laser && here && off < Plan.Reach && Burns(t.High) && Hurt(Doing.Hot, kind)) t.Near = false;
                    if (kind == Trap.Trapdoor || kind == Trap.Sharks)
                    {
                        if (here && Hero.Grounded && off < Wide(kind) && !(Hero.Doing == Doing.Down || Hero.Doing == Doing.Flat) && Drop(kind, at)) t.Near = false;
                        for (int g = 0; g < Goons.Length; g++) if (Up(g) && Goons[g].Floor == floor && Mathf.Abs(Goons[g].X - at) < Wide(kind)) Knock(g);
                    }
                    // It went off beside him and he is still in one piece: now is the time to say something.
                    if (t.Near && !t.Told && t.Since > Mathf.Min(0.45f, Rules.Strike(kind) - 0.02f)) { t.Told = true; Offer(kind); }
                    if (t.Since >= Rules.Strike(kind)) { t.Phase = Phase.Rest; t.Since = 0f; }
                }
                else if (t.Phase == Phase.Rest && t.Since >= Rules.Rest(kind)) t = default;
            }
        }

        /// <summary>How far from its middle a trap still gets somebody.</summary>
        public static float Wide(Trap kind) => kind == Trap.Trapdoor ? Plan.Hatch * 0.5f - 0.12f : kind == Trap.Sharks ? Plan.Sharks * 0.5f - 0.3f : kind == Trap.Laser ? Plan.Reach : Plan.Press * 0.5f + 0.12f;

        bool Burns(bool high) => high ? Hero.Doing != Doing.Slide && Hero.Doing != Doing.Down && Hero.Doing != Doing.Flat && Hero.Y < Plan.HighBeam : Hero.Y < Plan.LowBeam && Hero.Doing != Doing.Flat;

        bool Hurt(Doing how, Trap by)
        {
            if (Hero.Safe > 0f || Outcome != 0 || Led == 2) return false;
            Begin(how);
            Hero.Speed = 0f; Hero.Chance = 0f; Hero.Tells = false;
            float lasts = how == Doing.Flat ? Rules.Flat : how == Doing.Hot ? Rules.Hot : how == Doing.Thrown ? Rules.Thrown + Rules.GetUp : Rules.GetUp;
            Hero.Safe = lasts + Rules.Safe;
            Tell(Happening.Caught, (int)by);
            return true;
        }

        bool Drop(Trap kind, float at)
        {
            if (Outcome != 0 || Led == 2) return false;
            Hero.Safe = 0f; // nobody is too tough for a hole in the floor
            Hurt(kind == Trap.Sharks ? Doing.Thrown : Doing.Falling, kind);
            if (kind == Trap.Trapdoor) Hero.From = Mathf.Lerp(Hero.X, at, 0.3f);
            return true;
        }

        void Offer(Trap about)
        {
            if (Hero.Quiet > 0f || Hero.Busy || Outcome != 0) return;
            Hero.Chance = Rules.Chance; Hero.About = about;
        }

        // ---------------------------------------------------------------- the hero

        void Begin(Doing what) { Hero.Doing = what; Hero.Since = 0f; Hero.From = Hero.X; }

        void StepHero(Pad pad, float dt)
        {
            var h = Hero;
            bool up = pad.Move.y > 0.5f, down = pad.Move.y < -0.5f;
            h.Up = up && !h.WasUp ? Rules.Ready : h.Up - dt;
            h.Down = down && !h.WasDown ? Rules.Ready : h.Down - dt;
            h.WasUp = up; h.WasDown = down;
            h.Since += dt;
            h.Safe = Mathf.Max(0f, h.Safe - dt); h.Rest = Mathf.Max(0f, h.Rest - dt); h.Quiet = Mathf.Max(0f, h.Quiet - dt); h.Chance = Mathf.Max(0f, h.Chance - dt);

            switch (h.Doing)
            {
                case Doing.Tube:
                    if (h.Since < Rules.TubeTime) return;
                    h.Floor++; h.Facing = Plan.Way(h.Floor); h.Speed = 0f; h.Still = 0f; Begin(Doing.Free);
                    return;
                case Doing.Falling:
                    h.Y = -0.5f * Rules.Gravity * h.Since * h.Since;
                    h.X = Mathf.MoveTowards(h.X, h.From, 2f * dt);
                    if (h.Y > -Plan.Pitch) return;
                    h.Floor--; h.Y = 0f; h.Rise = 0f; h.Facing = Plan.Way(h.Floor); Begin(Doing.Down); Tell(Happening.Land, 1);
                    return;
                case Doing.Thrown:
                    float t = Mathf.Clamp01(h.Since / Rules.Thrown);
                    h.X = Mathf.Lerp(h.From, Plan.Start + 0.6f, t); h.Y = 2.6f * 4f * t * (1f - t);
                    if (t < 1f) return;
                    h.Y = 0f; h.Rise = 0f; Begin(Doing.Down); Tell(Happening.Land, 1);
                    return;
                case Doing.Down: if (h.Since >= Rules.GetUp) Begin(Doing.Free); break;
                case Doing.Flat: h.X = Mathf.MoveTowards(h.X, h.From, 6f * dt); if (h.Since >= Rules.Flat) Begin(Doing.Free); break;
                case Doing.Hot: if (h.Since >= Rules.Hot) Begin(Doing.Free); break;
                case Doing.Cool: if (h.Since >= Rules.CoolTime) Begin(Doing.Free); break;
                case Doing.Punch: if (h.Since >= Rules.PunchTime) Begin(Doing.Free); break;
                case Doing.Slide: if (h.Since >= Rules.SlideTime) { Begin(Doing.Free); h.Rest = Rules.SlideRest; } break;
                case Doing.Slam: return;
            }

            // With his trousers on fire he runs back where he came from.
            float go = h.Doing == Doing.Hot && Outcome == 0 ? -Plan.Way(h.Floor) : h.Busy ? 0f : Mathf.Abs(pad.Move.x) > 0.3f ? Mathf.Sign(pad.Move.x) : 0f;
            if (h.Doing == Doing.Slide) h.Speed = h.Facing * Mathf.Lerp(Rules.SlidePace, Rules.Pace * 0.9f, h.Since / Rules.SlideTime);
            else h.Speed = Mathf.MoveTowards(h.Speed, go * Rules.Pace, Rules.Quick * (h.Grounded ? 1f : 0.45f) * dt);
            if (go != 0f && (h.Doing == Doing.Free || h.Doing == Doing.Hot)) h.Facing = (int)go;

            if (!h.Busy)
            {
                if (pad.Hit) Act();
                if (h.Tells && h.Grounded && !h.Busy) { h.Tells = false; if (h.Chance > 0f) Joke(); }
                // A punch into the air is no reason to run into something.
                if (h.Up > 0f && h.Grounded && !h.Busy)
                {
                    h.Rise = Rules.Leap; h.Up = 0f;
                    if (h.Doing != Doing.Free) Begin(Doing.Free);
                    Tell(Happening.Jump);
                }
                else if (h.Down > 0f && h.Grounded && !h.Busy && h.Doing != Doing.Slide && h.Rest <= 0f) { Begin(Doing.Slide); h.Down = 0f; Tell(Happening.Slide); }
            }

            if (!h.Grounded || h.Rise > 0f)
            {
                h.Rise -= Rules.Gravity * dt; h.Y += h.Rise * dt;
                if (h.Y <= 0f) { h.Y = 0f; h.Rise = 0f; Tell(Happening.Land); }
            }

            float was = h.X;
            h.X += h.Speed * dt;
            Block(was, dt);
            h.Still = Mathf.Abs(h.X - was) > 0.6f * dt || !h.Grounded ? 0f : h.Still + dt;

            // Ends of the floor: a tube, or the button, or nothing.
            int way = Plan.Way(h.Floor);
            bool last = h.Floor == Plan.Floors - 1;
            float end = last ? Plan.Button - 0.55f : Plan.Tube;
            if (h.X * way > end)
            {
                h.X = end * way;
                if (!h.Busy && Outcome == 0 && (last ? Led == 0 : h.Grounded))
                {
                    h.Speed = 0f; h.Chance = 0f;
                    if (last) { h.Y = 0f; h.Rise = 0f; h.Facing = 1; Outcome = 1; Begin(Doing.Slam); Tell(Happening.Stopped); }
                    else { h.X = Plan.Tube * way; Begin(Doing.Tube); Tell(Happening.Tube); }
                }
            }
            float back = h.Floor == 0 ? -Plan.Start : Plan.Tube;
            if (h.X * way < -back) { h.X = -back * way; h.Speed = 0f; }
        }

        /// <summary>Some things are in the way: a press that is down, and henchmen who are up.</summary>
        void Block(float was, float dt)
        {
            var h = Hero;
            for (int k = 0; k < Plan.PerFloor; k++)
            {
                int i = h.Floor * Plan.PerFloor + k;
                if (Plan.Kind(i) != Trap.Press || Traps[i].Phase != Phase.Strike || h.Doing == Doing.Flat) continue;
                Stop(was, Plan.At(i), Plan.Press * 0.5f + 0.25f, dt);
            }
            for (int g = 0; g < Goons.Length; g++)
            {
                if (!Up(g) || Goons[g].Floor != h.Floor) continue;
                float off = Mathf.Abs(h.X - Goons[g].X);
                if (off > 0.75f) continue;
                if (h.Doing == Doing.Slide) { Knock(g); continue; }
                if (h.Rise < 0f && h.Y > 0.5f && h.Y < 1.7f && off < 0.6f) { Knock(g); h.Rise = Rules.Leap * 0.75f; continue; }
                if (h.Doing == Doing.Hot) { Knock(g); continue; } // out of the way!
                if (h.Y < 1.1f && !h.Busy) Stop(was, Goons[g].X, 0.55f, dt);
            }
        }

        /// <summary>He can't get any nearer than that. If he already is, he is pushed out, but not at once.</summary>
        void Stop(float was, float at, float half, float dt)
        {
            if (Mathf.Abs(Hero.X - at) >= half) return;
            Hero.X = Mathf.MoveTowards(was, at + (was >= at ? half : -half), Rules.SlidePace * dt);
            Hero.Speed = 0f;
        }

        void Act()
        {
            var h = Hero;
            for (int g = 0; g < Goons.Length; g++)
            {
                float d = Goons[g].X - h.X;
                if (!Up(g) || Goons[g].Floor != h.Floor || Mathf.Abs(d) > Rules.PunchReach) continue;
                h.Facing = d >= 0f ? 1 : -1;
                Begin(Doing.Punch); Tell(Happening.Swing);
                Knock(g);
                return;
            }
            if (h.Chance > 0f) { if (h.Grounded) Joke(); else h.Tells = true; return; }
            if (h.Doing == Doing.Free) { Begin(Doing.Punch); Tell(Happening.Swing); }
        }

        void Joke()
        {
            var h = Hero;
            Begin(Doing.Cool); // he skids to a halt for it
            h.Chance = 0f; h.Quiet = Rules.CoolRest; h.Safe = Mathf.Max(h.Safe, Rules.CoolTime + 0.2f);
            lastQuip = (lastQuip + 1 + dice.Next(2)) % 3;
            Tell(Happening.Quip, (int)h.About * 3 + lastQuip);
            // He loses his place, and has to start the sentence again.
            var v = Villain;
            v.Lost = Rules.Fluster; v.Talk = v.Into = v.Roll = 0f;
        }

        // ---------------------------------------------------------------- the henchmen

        bool Up(int g) => Goons[g].Doing == GoonDoing.Walk || Goons[g].Doing == GoonDoing.Aim || Goons[g].Doing == GoonDoing.Bash;

        void Send(int floor, float door)
        {
            int sent = 0;
            for (int g = 0; g < Goons.Length && sent < 2; g++)
            {
                if (Goons[g].Doing != GoonDoing.Gone) continue;
                Goons[g] = new Goon { Doing = GoonDoing.Enter, Floor = floor, X = door, Door = door, Since = -0.4f * sent, Facing = Hero.X >= door ? 1 : -1, Reload = 0.7f + 0.3f * sent };
                sent++;
            }
        }

        void Knock(int g)
        {
            Goons[g].Doing = GoonDoing.Out; Goons[g].Since = 0f;
            Goons[g].Facing = Hero.X >= Goons[g].X ? 1 : -1;
            Tell(Happening.Knock, g, Goons[g].X, Goons[g].Floor);
            if (Goons[g].Floor == Hero.Floor) Offer(Trap.Henchmen);
        }

        void StepGoons(float dt)
        {
            var h = Hero;
            for (int i = 0; i < Goons.Length; i++)
            {
                ref var g = ref Goons[i];
                if (g.Doing == GoonDoing.Gone) continue;
                g.Since += dt; g.Reload -= dt;
                float d = h.X - g.X, off = Mathf.Abs(d);
                bool sees = h.Floor == g.Floor && h.Doing != Doing.Tube && h.Doing != Doing.Falling && h.Doing != Doing.Thrown && Outcome == 0;
                switch (g.Doing)
                {
                    case GoonDoing.Enter: if (g.Since >= Rules.GoonIn) { g.Doing = GoonDoing.Walk; g.Since = 0f; } continue;
                    case GoonDoing.Out: if (g.Since >= Rules.GoonOut) g.Doing = GoonDoing.Gone; continue;
                    case GoonDoing.Bash:
                        if (g.Since - dt < Rules.BashAt && g.Since >= Rules.BashAt)
                        {
                            bool hit = sees && off < Rules.BashReach && d * g.Facing > -0.2f && h.Y < 0.9f && h.Doing != Doing.Slide && Hurt(Doing.Down, Trap.Henchmen);
                            if (hit) h.Speed = g.Facing * Rules.Shove;
                            Tell(Happening.Bash, hit ? 1 : 0, g.X, g.Floor);
                        }
                        if (g.Since >= Rules.BashTime) { g.Doing = GoonDoing.Aim; g.Since = 0f; g.Reload = Mathf.Max(g.Reload, 0.5f); }
                        continue;
                }
                if (!sees)
                {
                    // Nobody left to chase: after a while they go back to their lunch.
                    if (g.Doing != GoonDoing.Aim) { g.Doing = GoonDoing.Aim; g.Since = 0f; }
                    if (h.Floor != g.Floor && g.Since > 4f) g.Doing = GoonDoing.Gone;
                    continue;
                }
                g.Facing = d >= 0f ? 1 : -1;
                if (off < 1.15f && !h.Busy && h.Y < 0.9f && g.Reload < 0.6f) { g.Doing = GoonDoing.Bash; g.Since = 0f; continue; }
                float stand = Rules.StandOff + i % 2 * 1.3f;
                if (g.Doing == GoonDoing.Walk ? off > stand : off > stand + 1.2f)
                {
                    if (g.Doing != GoonDoing.Walk) { g.Doing = GoonDoing.Walk; g.Since = 0f; }
                    g.X = Mathf.Clamp(g.X + g.Facing * Rules.GoonPace * dt, -Plan.Tube + 1f, g.Floor == Plan.Floors - 1 ? 9f : Plan.Tube - 1f);
                }
                else if (g.Doing == GoonDoing.Walk) { g.Doing = GoonDoing.Aim; g.Since = 0f; }
                if (g.Reload > 0f || off > 9f || h.Busy) continue;
                // They can't hit a barn door, let alone somebody who runs.
                bool struck = h.Still > Rules.Still && Hurt(Doing.Down, Trap.Henchmen);
                g.Reload = Rules.Reload + (float)dice.NextDouble() * 0.4f;
                Tell(Happening.Shot, i * 2 + (struck ? 1 : 0), g.X, g.Floor);
            }
        }
    }
}
