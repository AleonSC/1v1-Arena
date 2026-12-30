using System.Collections.Generic;
using Foresight;
using Tapes.Sim;
using UnityEngine;

namespace Tapes
{
    /// <summary>
    /// What there is to see: the yard, the two kids, the ghost on the tape and what else it left behind, through one of two cameras. One is
    /// behind whoever runs. The other is in the hands of whoever films, and there the picture is just what the rules go by (Match.Seen).
    /// </summary>
    public sealed class TapesView : IPicture<Match>
    {
        /// <summary>Behind them: how far, and how wide it sees.</summary>
        const float Far = 3.5f, Wide = 84f;

        readonly Transform root;
        readonly TapesDeck deck;
        readonly TapesOsd osd = new TapesOsd();
        readonly YardLook yard;
        readonly Kid[] kids = new Kid[2], ghosts = new Kid[2];
        readonly Trail trail;
        readonly Bits bits;
        readonly Camcorder camcorder;
        readonly PlayerView whose;
        readonly List<TapesOsd.Sticker> stickers = new List<TapesOsd.Sticker>();
        /// <summary>What was to be heard since somebody last asked, how loud, and how far to the right.</summary>
        public readonly List<(Snd What, float Loud, float Pan)> Heard = new List<(Snd, float, float)>();

        public readonly Camera Camera;
        public int Me { get; private set; }
        /// <summary>Where they are on the screen right now.</summary>
        public Frame Run { get; private set; }
        public Vector3 Man { get; private set; }

        /// <summary>Looks from here to there instead, for the menu's picture (Tools/TapesPress).</summary>
        public (Vector3 From, Vector3 To, float Open)? Eye;

        Frame was; Vector3 wasMan, look; Slip slip, slipMan;
        int place = -1, stepped, lamp;
        Mode mode;
        float clock, shake, fov = Wide, up = 1.25f, dist = 1f, ghostAt, ghostThere, lap, low, lift, torn, flash, fast, lastFall;
        bool snap = true;
        // The one who films, when that isn't whoever sits here
        Vector3 filmAt, filmWas; float filmStride, filmUp, filmYaw; bool filmed;
        // Until somebody plays: two computers do
        Match tour; Brain tourA, tourB; float tourTime;

        public TapesView(Transform parent)
        {
            root = parent;
            var sun = Make.Sun(root, Color.white, 1f, Quaternion.LookRotation(-TapesLook.Sun).eulerAngles);
            sun.shadowStrength = 1f; sun.shadowBias = 0.03f; sun.shadowNormalBias = 0.2f;
            yard = new YardLook(root);
            for (int i = 0; i < 2; i++) { kids[i] = new Kid(root, i, false); ghosts[i] = new Kid(root, i, true) { Seen = 0f }; }
            trail = new Trail(root); bits = new Bits(root); camcorder = new Camcorder(root);
            Camera = Make.Cam(root, "Camcorder", Color.black);
            Camera.nearClipPlane = 0.08f; Camera.farClipPlane = 400f;
            Camera.allowMSAA = false; // every dot counts
            Camera.GetComponent<PostFx>().enabled = false;
            deck = Camera.gameObject.AddComponent<TapesDeck>();
            whose = Camera.gameObject.AddComponent<PlayerView>();
        }

        public void Destroy()
        {
            yard.Destroy(); trail.Destroy(); bits.Destroy(); camcorder.Destroy(); osd.Destroy();
            foreach (var k in kids) k.Destroy();
            foreach (var k in ghosts) k.Destroy();
        }

        public void Reset(Match g) { place = -1; snap = true; slip = slipMan = default; torn = flash = shake = 0f; bits.Clear(); osd.Reset(); Heard.Clear(); Before(g); Run = g.Runner.Frame; Man = g.Man; }

        // ---------------------------------------------------------------- between two steps

        /// <summary>How it was a step ago.</summary>
        public void Before(Match g) { was = g.Runner.Frame; wasMan = g.Man; }

        static Vector3 On(Vector3 a, Vector3 b, float t) => (a - b).sqrMagnitude > 1f ? b : Vector3.Lerp(a, b, t);
        void IPicture<Match>.Mark(Match a, Match b, float t) { slip.Mark(On(a.Runner.At, b.Runner.At, t)); slipMan.Mark(On(a.Man, b.Man, t)); }
        void IPicture<Match>.Settle(Match a, Match b, float t) { slip.Settle(On(a.Runner.At, b.Runner.At, t), 4f); slipMan.Settle(On(a.Man, b.Man, t), 4f); }
        void IPicture<Match>.Fade(float left) { slip.Fade(left); slipMan.Fade(left); }

        // ---------------------------------------------------------------- what happens

        void Hear(Snd what, float loud = 1f) => Heard.Add((what, loud, 0f));
        /// <summary>From where they are.</summary>
        void Hear(Snd what, float loud, Vector3 at)
        {
            var way = Quaternion.Inverse(Camera.transform.rotation) * (at - Camera.transform.position);
            float far = new Vector2(way.x, way.z).magnitude;
            Heard.Add((what, loud * Mathf.Clamp01(1.3f / (1f + far / 9f)), far < 1f ? 0f : way.x / far * 0.6f));
        }
        static Snd Of(Kind k) => k switch { Kind.Vault => Snd.Vault, Kind.Climb => Snd.Climb, Kind.Slide => Snd.Slide, Kind.Roll => Snd.Roll, Kind.Rail => Snd.Rail, Kind.WallRun => Snd.WallRun, Kind.WallKick => Snd.WallKick, Kind.Gap => Snd.Count, _ => Snd.Flip };

        public void Happen(Match g, in Tapes.Sim.Event e)
        {
            bool mine = e.Who == Me && !NetSession.Watching;
            var at = g.Runner.At;
            switch (e.Kind)
            {
                case Ev.Beep: Hear(e.N == 0 ? Snd.Go : Snd.Beep, 0.6f); break;
                case Ev.Take:
                {
                    var k = (Kind)(e.N & 15); bool seen = (e.N & 16) != 0;
                    osd.Say(TapesOsd.Name(k), seen || mine ? Pix.C(0xF6F4EA) : Pix.C(0xFF8D7A), mine ? "" : seen ? "" : "OUT OF THE PICTURE");
                    Hear(Of(k), 1f, at); kids[e.Who].Grin(0.8f);
                    bits.Sparks(at + Vector3.up * 0.8f, TapesLook.Ink[e.Who], 6, 2.6f);
                    break;
                }
                case Ev.Made: Hear(Of((Kind)e.N), 1f, at); break;
                case Ev.Graded:
                {
                    int i = e.N & 31; var grade = (Grade)(e.N >> 5 & 7);
                    osd.Say(TapesOsd.Name(grade), TapesOsd.Grades[(int)grade], i < g.Reel.Count ? TapesOsd.Name(g.Reel.Moves[i].Kind) : "");
                    Hear(grade == Grade.Perfect ? Snd.Perfect : grade == Grade.Good ? Snd.Good : grade == Grade.Sloppy ? Snd.Sloppy : Snd.Missed, 0.8f);
                    if (grade != Grade.Missed) { bits.Sparks(at + Vector3.up, TapesOsd.Grades[(int)grade], grade == Grade.Perfect ? 16 : 8, 3.4f); if (grade == Grade.Perfect) kids[e.Who].Grin(1.2f); }
                    break;
                }
                case Ev.Skip: Cut(0.8f); Hear(Snd.Rewind, 0.7f); snap = true; osd.Say("SKIPPED", Pix.C(0xFF7A66)); break;
                case Ev.Cut: Cut(0.5f); Hear(Snd.Clunk); break;
                case Ev.Bail:
                    Hear(Snd.Bail); shake = 1f; bits.Puff(at, 14, 1.6f); torn = Mathf.Max(torn, 0.35f);
                    osd.Say(NetSession.Watching ? "BAIL" : mine ? "YOU ATE IT" : "THEY ATE IT", Pix.C(0xFF7A66), g.Phase == Phase.Record ? "THE TAPE IS RUINED" : "", 1.3f, 4);
                    break;
                case Ev.Score: Hear(Snd.Tick, 0.6f); if (e.N >= Rules.Pass) Hear(Snd.Clean, 0.8f); break;
                case Ev.Letter: Hear(Snd.Letter); shake = 1f; torn = Mathf.Max(torn, 0.5f); break;
                case Ev.Next: Cut(1f); if (e.N == 8) snap = true; else if (e.N == (int)Phase.Copy) Hear(Snd.Rewind); else Hear(Snd.Clunk, 0.6f); osd.Reset(); break;
                case Ev.Over: Hear(e.N == 1 ? Snd.Letter : mine || NetSession.Watching ? Snd.Win : Snd.Lose); break;
            }
        }

        /// <summary>The picture tears, as when a tape is cut.</summary>
        void Cut(float how) { torn = Mathf.Max(torn, how); flash = Mathf.Max(flash, how * 0.5f); }

        /// <summary>Their shoes: dust, and something to hear.</summary>
        void Feet(in Frame f, float loud)
        {
            int step = f.Stride < Mathf.PI ? 0 : 1;
            if ((f.Mode == Mode.Run || f.Mode == Mode.Wall) && f.Speed > 2f && step != stepped)
            {
                Hear(Snd.Step, loud * (f.Mode == Mode.Wall ? 1.4f : 0.8f), f.At);
                if (f.Speed > 6f && f.Mode == Mode.Run) bits.Puff(f.At, 2, 0.6f);
            }
            stepped = step;
            if (f.Mode != mode)
            {
                if (mode == Mode.Air && f.Mode == Mode.Run) { Hear(Snd.Land, loud * Mathf.Clamp(lastFall / 9f, 0.35f, 1f), f.At); bits.Puff(f.At, 7, Mathf.Clamp(lastFall / 8f, 0.6f, 1.3f)); }
                if (f.Mode == Mode.Air && f.Vel.y > 4f && (mode == Mode.Run || mode == Mode.Slide)) Hear(Snd.Jump, loud, f.At);
                if (f.Mode == Mode.Slide || f.Mode == Mode.Roll) bits.Puff(f.At, 9, 1.2f);
                mode = f.Mode;
            }
            if (f.Mode == Mode.Air) lastFall = Mathf.Max(0f, -f.Vel.y);
            if (f.Mode == Mode.Slide && Random.value < 0.4f) bits.Puff(f.At, 1, 0.8f);
            if (f.Mode == Mode.Rail && Random.value < 0.5f) bits.Sparks(f.At, Pix.C(0xFFD45A), 1, 1.8f);
        }

        // ---------------------------------------------------------------- a picture

        /// <param name="hands">Of whoever plays here, or null.</param>
        /// <param name="blend">How far from the last step to this one.</param>
        /// <param name="ready">It is about to begin, or has. Until then two computers show how it goes.</param>
        public void Draw(Match g, Hands hands, float blend, bool ready, float dt)
        {
            clock += dt; torn = Mathf.Max(0f, torn - dt * 3.2f); flash = Mathf.Max(0f, flash - dt * 5f); shake = Mathf.Max(0f, shake - dt * 2.5f);
            whose.Player = GameManager.LocalPlayer; Me = GameManager.LocalPlayer;
            if (!ready) { Tour(dt); return; }
            if (tour != null) { tour = null; place = -1; snap = true; Cut(1f); }
            var run = Frame.Between(was, g.Runner.Frame, blend); run.At += slip.By;
            Show(g, run, On(wasMan, g.Man, blend) + slipMan.By, hands, Eye != null, dt);
        }

        void Tour(float dt)
        {
            if (tour == null || tour.Phase == Phase.Ruined || tour.Phase == Phase.Verdict) { int seed = Random.Range(1, 100000); tour = new Match(tour == null ? 1 - Me : 1 - tour.First); tourA = new Brain(0.6f, seed); tourB = new Brain(0.6f, seed + 5); while (tour.T < -0.3f) tour.Step(default, default); Before(tour); place = -1; snap = true; Cut(1f); }
            for (tourTime += Mathf.Min(dt, 0.1f); tourTime >= Rules.Frame; tourTime -= Rules.Frame) { Before(tour); tour.Step(tourA.Think(tour, 0), tourB.Think(tour, 1)); }
            tour.Events.Clear();
            Show(tour, Frame.Between(was, tour.Runner.Frame, tourTime / Rules.Frame), On(wasMan, tour.Man, tourTime / Rules.Frame), null, true, dt);
            Heard.Clear();
        }

        void Show(Match g, Frame run, Vector3 man, Hands hands, bool demo, float dt)
        {
            Run = run; Man = man;
            int now = g.Turn * 8 + (int)g.Phase;
            if (now != place) { place = now; snap = true; mode = run.Mode; ghostAt = 0f; ghostThere = 0f; filmed = false; foreach (var k in kids) k.Forget(); }
            bool live = g.Phase == Phase.Record || g.Phase == Phase.Copy, film = live && (demo || g.Films == Me);
            float yaw = hands != null ? hands.Yaw : g.Held[demo ? g.Films : Me].Yaw, pitch = hands != null ? hands.Pitch : g.Held[demo ? g.Films : Me].Pitch;
            stickers.Clear();
            if (live)
            {
                int who = g.Runs;
                kids[who].Seen = 1f; kids[who].Move(run, g.T < 0f ? Act.Ready : Act.None, dt);
                if (!demo) Feet(run, 1f);
                if (film) Film(run, man, yaw, pitch, dt); else Behind(run, yaw, pitch, dt);
                Rival(g, run, man, film, dt);
                Ghost(g, run, film, demo, dt);
            }
            else Card(g, dt);
            snap = false;

            bits.Draw(Camera.transform, dt);
            deck.Wear += ((g.Phase == Phase.Copy ? g.Wear == 0 ? 0.10f : g.Wear == 1 ? 0.45f : 0.9f : live ? 0.03f : 0.12f) - deck.Wear) * (1f - Mathf.Exp(-6f * dt));
            float wind = g.Phase == Phase.Copy && g.T < -Rules.Ready ? 1f : g.Phase == Phase.Copy && g.Runs == g.Computer && g.Held[g.Films].Jump && g.Running ? 0.5f : 0f;
            fast = Mathf.MoveTowards(fast, wind, dt * 6f);
            deck.Torn = torn; deck.Flash = flash * 0.6f; deck.Wind = fast;
            deck.Letters = osd.Draw(TapesDeck.Across(Camera), g, demo ? g.Films : Me, NetSession.Watching && !demo, demo, Match.Where(man, yaw, pitch, run.At, out _), stickers, dt);
            deck.Ready(YardLook.Haze);
        }

        /// <summary>On foot behind them, with a wide lens.</summary>
        void Behind(in Frame f, float yaw, float pitch, float dt)
        {
            up += ((f.Mode == Mode.Slide || f.Mode == Mode.Bail || f.Mode == Mode.Roll ? 0.75f : 1.25f) - up) * (1f - Mathf.Exp(-16f * dt));
            var to = f.At + Vector3.up * up;
            look = snap ? to : Vector3.Lerp(look, to, 1f - Mathf.Exp(-14f * dt));
            look.x = to.x + (look.x - to.x) * 0.6f; look.z = to.z + (look.z - to.z) * 0.6f;
            // A wall behind them: higher up, until there's room
            float want = 0f, best = 0f, rise = 0.35f * (up - 0.45f);
            for (float more = 0f; more <= 51f && best < 0.6f; more += 17f)
            {
                float room = Yard.Clear(look, look + Quaternion.Euler(Mathf.Min(80f, more - pitch), yaw, 0f) * Vector3.back * Far + Vector3.up * rise);
                if (room > best + 0.08f) { best = room; want = more; }
            }
            if (up < 1f) want = 0f;
            lift = snap ? want : lift + (want - lift) * (1f - Mathf.Exp(-7f * dt));
            var turn = Quaternion.Euler(Mathf.Min(80f, lift - pitch), yaw, 0f); var off = turn * Vector3.back * Far + Vector3.up * rise;
            // Under something low they'd fill the picture: go down behind them instead
            var flat = new Vector3(off.x, Mathf.Min(off.y, 0.05f), off.z);
            low = Mathf.MoveTowards(low, Yard.Clear(look, look + off) < 0.7f && Yard.Clear(look, look + flat) > 0.7f ? 1f : 0f, dt * 7f);
            off = Vector3.Lerp(off, flat, low);
            float free = Mathf.Max(0.22f, Yard.Clear(look, look + off));
            dist = snap ? free : Mathf.Min(free, dist + dt * 1.6f);
            var eye = look + off * dist; eye.y = Mathf.Max(0.25f, eye.y);
            // Over their shoulder when there's no room behind them
            Place(eye, Quaternion.LookRotation(look + turn * Vector3.forward * 0.6f - eye), Wide + Mathf.Clamp((f.Speed - 6f) * 4f, 0f, 10f), dt);
            kids[Me].Seen = Mathf.Clamp01((dist * Far - 0.8f) * 1.1f);
        }

        /// <summary>In their own hands. This is what Match.Where goes by, so it must not be anywhere else.</summary>
        void Film(in Frame f, Vector3 man, float yaw, float pitch, float dt)
        {
            var turn = Quaternion.Euler(-pitch, yaw, 0f); var from = f.At + Vector3.up * 1.2f; var eye = man;
            float free = Yard.Clear(from, man);
            if (free < 1f) eye = from + (man - from) * Mathf.Max(0.3f, free);
            turn = turn * Quaternion.Euler(Mathf.Sin(clock * 3.3f) * 0.35f, Mathf.Sin(clock * 2.1f) * 0.45f, Mathf.Sin(clock * 1.3f) * 0.6f);
            Place(eye, turn, Rules.Wide, dt);
        }

        void Place(Vector3 eye, Quaternion turn, float open, float dt)
        {
            if (Eye != null) { eye = Eye.Value.From; turn = Quaternion.LookRotation(Eye.Value.To - eye); open = fov = Eye.Value.Open; }
            float s = shake * shake * 0.18f, t = clock * 40f;
            Camera.transform.position = eye + new Vector3(Mathf.Sin(t), Mathf.Sin(t * 1.3f), 0f) * s; Camera.transform.rotation = turn;
            fov = snap ? open : fov + (open - fov) * (1f - Mathf.Exp(-6f * dt));
            Camera.fieldOfView = fov;
        }

        /// <summary>Whoever films, seen by the other one: a kid with a camcorder, always running after them.</summary>
        void Rival(Match g, in Frame run, Vector3 man, bool film, float dt)
        {
            var kid = kids[g.Films];
            if (film) { kid.Seen = 0f; camcorder.Hide(); return; }
            // Their feet: on whatever is under the camera
            float y = Yard.Floor(man.x, man.z, Mathf.Max(man.y, 0.4f));
            for (int i = 0; i < 3 && !Yard.Free(man.x, y + 0.02f, man.z); i++) y = Yard.Floor(man.x, man.z, y + 3f);
            if (!filmed || (filmAt - man).sqrMagnitude > 16f + filmAt.y * filmAt.y) { filmed = true; filmAt = filmWas = new Vector3(man.x, y, man.z); filmUp = 0f; kid.Forget(); filmYaw = Mathf.Atan2(run.At.x - man.x, run.At.z - man.z); }
            filmUp -= Rules.Gravity * dt;
            if (y > filmAt.y + 0.05f) filmUp = Mathf.Max(filmUp, Mathf.Sqrt(2f * Rules.Gravity * (y - filmAt.y + 0.25f)));
            float h = Mathf.Max(filmAt.y + filmUp * dt, filmUp <= 0f ? y : 0f); if (h <= y && filmUp <= 0f) { h = y; filmUp = 0f; }
            filmWas = filmAt; filmAt = new Vector3(man.x, h, man.z);
            var vel = dt > 0.0001f ? (filmAt - filmWas) / dt : Vector3.zero; vel.y = 0f;
            filmStride = Mathf.Repeat(filmStride + vel.magnitude * dt * 2.1f, Mathf.PI * 2f);
            filmYaw += Runner.Turned(Mathf.Atan2(run.At.x - man.x, run.At.z - man.z) - filmYaw) * (1f - Mathf.Exp(-10f * dt));
            kid.Move(new Frame { At = filmAt, Vel = vel, Yaw = filmYaw, Stride = filmStride, Mode = Mode.Run, Flip = -1f, Side = 1 }, Act.Film, dt);
            float near = (Camera.transform.position - (filmAt + Vector3.up)).magnitude;
            if (near < 1.3f) { kid.Seen = 0f; camcorder.Hide(); } else { kid.Seen = 1f; camcorder.Hold(kid, g.Phase == Phase.Record && Mathf.Repeat(clock, 1f) < 0.6f); }
        }

        // ---------------------------------------------------------------- what is on the tape

        void Ghost(Match g, in Frame run, bool film, bool demo, float dt)
        {
            foreach (var k in ghosts) k.Seen = 0f;
            // Whoever films has recorded it, and may see it all
            int wear = film ? 0 : g.Wear, by = g.Recorder, next = g.Copy.Next;
            if (g.Phase != Phase.Copy || g.T < -Rules.Ready || g.Reel.Length < 9) { trail.Hide(); return; }
            float to = g.T < 0f ? 0f : Mathf.Max(0f, g.Copy.Now + Rules.Lead * 0.5f);
            ghostAt = snap || Mathf.Abs(to - ghostAt) > 3f ? to : ghostAt + Mathf.Clamp(to - ghostAt, -dt * 2f, dt * 1.8f);
            var f = g.Reel.Play(ghostAt);
            float d = (f.At - run.At).magnitude;
            bool on = wear == 0 && g.End <= 0f && !(g.Runs == g.Computer && run.Mode == Mode.Bail);
            ghostThere = Mathf.MoveTowards(ghostThere, on ? Mathf.Clamp((d - 0.5f) * 0.9f + 0.15f, 0.15f, 0.92f) : 0f, dt * 5f);
            if (ghostThere > 0.02f) { ghosts[by].Move(f, g.T < 0f ? Act.Ready : Act.None, dt); ghosts[by].Seen = ghostThere * (0.92f + 0.08f * Mathf.Sin(clock * 23f)); }
            trail.Strip(g.Reel, by, Mathf.Max(ghostAt - 0.4f, 0f), on ? 1f : 0f);
            for (int i = 0; i < Trail.Most; i++)
            {
                int n = next + i;
                if (wear > 1 || n >= g.Reel.Count || g.End > 0f || g.T < 0f && i > 1) { trail.NoRing(i); continue; }
                var m = g.Reel.Moves[n]; float there = i == 0 ? 1f : i == 1 ? 0.6f : 0.3f;
                trail.Ring(i, m, by, there, i == 0 ? Mathf.Sin(clock * 7f) : 0f);
                Stick(m, i, wear == 0 || m.Filmed, there);
            }
        }

        /// <summary>A sticker over a move, always as large on the screen. The next one stays at the edge when it is somewhere else.</summary>
        void Stick(in Move m, int i, bool known, float there)
        {
            var t = Camera.transform; var p = Quaternion.Inverse(t.rotation) * (m.At + Vector3.up * (m.Kind == Kind.Slide ? 1.2f : 2.1f) - t.position);
            float open = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad); int w = TapesDeck.Across(Camera); const int h = TapesDeck.High;
            float z = Mathf.Max(0.1f, Mathf.Abs(p.z)), x = p.x / (z * open) * h * 0.5f, y = p.y / (z * open) * h * 0.5f;
            int off = p.z < 0.1f ? p.x < 0f ? -1 : 1 : x < 20 - w / 2 ? -1 : x > w / 2 - 20 ? 1 : 0;
            if (off != 0 && i > 0) return;
            // Never over whoever runs: above their head then
            var head = Quaternion.Inverse(t.rotation) * (Run.At + Vector3.up * 1.95f - t.position); float per = h * 0.5f / (Mathf.Max(0.1f, head.z) * open);
            if (off == 0 && head.z > 0.1f && Mathf.Abs(x - head.x * per) < 26f + 0.45f * per && y < head.y * per && y > (head.y - 2.1f) * per) y = head.y * per;
            stickers.Add(new TapesOsd.Sticker { X = Mathf.RoundToInt(w * 0.5f + x), Y = Mathf.Clamp(off != 0 ? h / 2 : Mathf.RoundToInt(h * 0.5f - y), 66, h - 70), Kind = m.Kind, Known = known, Next = i == 0, There = there, Off = off });
        }

        // ---------------------------------------------------------------- between two tapes

        /// <summary>The two of them back at the start, and the camera going to and fro.</summary>
        void Card(Match g, float dt)
        {
            lap += dt * 0.16f; trail.Hide(); camcorder.Hide(); foreach (var k in ghosts) k.Seen = 0f;
            for (int i = 0; i < 2; i++)
            {
                float side = (i == Me ? -1f : 1f) * 0.62f;
                var act = Act.None;
                if (g.Phase == Phase.Over) act = g.Winner == i ? Act.Cheer : g.Winner < 0 ? Act.None : Act.Slump;
                else if (g.Phase == Phase.Ruined) act = i == g.Recorder ? Act.Slump : Act.None;
                else if (g.T > 0.7f && i == g.Runs) act = g.Score >= Rules.Pass ? Act.Cheer : Act.Slump;
                kids[i].Seen = 1f;
                kids[i].Move(new Frame { At = new Vector3(side, 0f, -14.2f), Yaw = Mathf.PI + (side < 0f ? 0.3f : -0.3f), Mode = Mode.Run, Flip = -1f, Side = 1, Since = g.T }, act, dt);
            }
            float a = 0.15f + Mathf.Sin(lap) * 0.4f; var eye = new Vector3(Mathf.Sin(a) * 3.1f, 1.15f, -14.2f - Mathf.Cos(a) * 3.1f);
            Place(eye, Quaternion.LookRotation(new Vector3(-1.05f, 0.98f, -14.2f) - eye), 58f, dt);
        }
    }
}
