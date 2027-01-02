using Loops.Sim;
using UnityEngine;

namespace Loops
{
    /// <summary>
    /// Everything you see of the game, on every machine: the ship, everybody who is on it or has been, the film that runs backwards,
    /// and the end. It only looks at the game and never changes it.
    /// </summary>
    public sealed class LoopsView : Foresight.IPicture<Voyage>
    {
        const int Each = Rules.Selves + 1, All = Each * 2; // of either player: every self they had, and the one they are

        readonly Transform root;
        readonly LoopsShip ship;
        readonly LoopsAir air;
        readonly LoopsBody[] bodies = new LoopsBody[All];
        readonly LoopsEye[] eyes = new LoopsEye[2];
        readonly LoopsTour tour;
        readonly LoopsAudio audio;

        // The film of this loop: every step of it, so that it can run backwards
        readonly Moment[] film = new Moment[(Rules.Ticks + 1) * All];
        readonly Aboard[] things = new Aboard[Rules.Ticks + 1];
        int filmed = -1;

        readonly Moment[] was = new Moment[All], now = new Moment[All], shown = new Moment[All];
        readonly Vector2[] fast = new Vector2[All];
        readonly float[] ran = new float[All];
        readonly int[] held = new int[Deck.Stations];
        Aboard thingsWas, thingsNow;
        float clock, woke = 99f, lamps = 1f, floats;
        int seed = int.MinValue, loop;
        int latest; // the last step that the legs know of
        bool follows;
        readonly Foresight.Slip[] slide = new Foresight.Slip[All];
        readonly Foresight.Spin[] twist = new Foresight.Spin[All];
        Voyage voyage;

        /// <summary>Counts up from when each of these last happened to each player: for the HUD.</summary>
        public readonly float[] SinceHit = Old(), SinceGrab = Old();
        /// <summary>The loop that the self is from who pushed them last, or 0 if it was the other player in person.</summary>
        public readonly int[] Ambush = new int[2];
        /// <summary>What hit them last: 0 a push, 1 fire, 2 the tank, 3 they fell.</summary>
        public readonly int[] By = new int[2];
        readonly float[][] counts;
        static float[] Old() => new[] { 99f, 99f };

        public Camera Eye(int who) => eyes[who].Camera;
        public Camera Tour => tour.Camera;
        public LoopsShip Ship => ship;
        /// <summary>Seconds since everybody was last back in their bunks.</summary>
        public float Woke => woke;
        /// <summary>How fast the film runs backwards, 0 to 1.</summary>
        public float Back { get; private set; }
        /// <summary>Which time it is in the ship right now. It runs backwards as well.</summary>
        public float Time => ship.Now.T;
        public float Floats => floats;

        /// <summary>i: 0 to 7 for the self from loop i + 1, 8 for the one that is played.</summary>
        public LoopsBody Body(int who, int i) => bodies[who * Each + i];
        public Moment Shown(int who, int i) => shown[who * Each + i];
        public const int Live = Rules.Selves;

        public LoopsView(Transform parent)
        {
            root = new GameObject("Again").transform;
            root.SetParent(parent, false);
            counts = new[] { SinceHit, SinceGrab };
            LoopsLook.Prepare();
            LoopsLook.Sky(root);
            ship = new LoopsShip(root);
            for (int p = 0; p < 2; p++) for (int i = 0; i < Each; i++) bodies[p * Each + i] = new LoopsBody(root, p, Make.PlayerName(p) + (i < Live ? ", loop " + (i + 1) : ""));
            air = new LoopsAir(root);
            for (int p = 0; p < 2; p++) eyes[p] = new LoopsEye(root, p);
            tour = new LoopsTour(root);
            audio = new LoopsAudio(root.gameObject);
        }

        public void Destroy() { foreach (var b in bodies) b.Free(); air.Free(); }

        /// <summary>A new game, or the first the joiner hears of it.</summary>
        public void Reset(Voyage v)
        {
            seed = v.Seed;
            latest = v.Tick;
            ship.Reset(v);
            air.Reset(); tour.Jump();
            for (int p = 0; p < 2; p++) eyes[p].Jump();
            foreach (var since in counts) since[0] = since[1] = 99f;
            Wake(v);
            Tick(v); Tick(v); // both of the last two steps are this one
        }

        /// <summary>The film starts anew.</summary>
        void Wake(Voyage v)
        {
            loop = v.Loop; filmed = -1; woke = 0f;
            System.Array.Clear(ran, 0, ran.Length);
            foreach (var b in bodies) b.Jump();
        }

        static Moment Of(Self s, float ran) => new Moment { Here = true, At = s.At, Yaw = s.Yaw, Act = s.Act, Station = s.Act == Act.Hold ? s.Station : -1, Slot = s.Slot, Since = s.Time, Run = ran };

        static Self One(Voyage v, int k) => k % Each < Live ? v.Past[k / Each][k % Each] : v.Live[k / Each];
        static bool Here(Voyage v, int k) => k % Each == Live || k % Each < v.Loop - 1;

        /// <summary>After every step of the game.</summary>
        public void Tick(Voyage v)
        {
            if (v.Loop != loop) { Wake(v); Look(v, true); System.Array.Copy(now, was, All); thingsWas = thingsNow; }
            else { System.Array.Copy(now, was, All); thingsWas = thingsNow; Look(v, false); }
        }

        /// <summary>Instead of that, for whoever isn't the host: their game goes back and forth between two pictures.</summary>
        public void Follow(Voyage before, Voyage v)
        {
            follows = true;
            int steps = Mathf.Max(0, v.Tick - latest);
            latest += steps;
            bool fresh = v.Loop > loop;
            if (fresh) Wake(v);
            if (before.Loop != v.Loop) before = v; // there's nothing between two loops
            for (int k = 0; k < All; k++)
            {
                if (!Here(v, k)) { was[k] = default; continue; }
                Self a = One(before, k), b = One(v, k);
                float far = Mathf.Min(0.5f, (b.At - a.At).magnitude);
                if (now[k].Here) ran[k] += far * steps;
                was[k] = Of(a, Mathf.Max(0f, ran[k] - far));
                Began(ref was[k], now[k], a, fresh);
            }
            Look(v, fresh, false);
            for (int k = 0; k < All; k++) if (was[k].Here && was[k].Act == now[k].Act) { was[k].Began = now[k].Began; was[k].Way = now[k].Way; }
            thingsWas = Aboard.Of(before);
        }

        // See Foresight.IPicture. Those who don't exist yet are nowhere, before and after
        static Vector3 Where(Voyage a, Voyage b, int k, float t, out Quaternion turn)
        {
            Self y = One(b, k), x = a.Loop == b.Loop ? One(a, k) : y;
            turn = Quaternion.Euler(0f, Mathf.LerpAngle(x.Yaw, y.Yaw, t), 0f);
            Vector2 at = (y.At - x.At).sqrMagnitude > 4f ? y.At : Vector2.Lerp(x.At, y.At, t);
            return new Vector3(at.x, 0f, at.y);
        }
        void Foresight.IPicture<Voyage>.Mark(Voyage a, Voyage b, float t)
        {
            for (int k = 0; k < All; k++) { slide[k].Mark(Where(a, b, k, t, out var turn)); twist[k].Mark(turn); }
        }
        void Foresight.IPicture<Voyage>.Settle(Voyage a, Voyage b, float t)
        {
            for (int k = 0; k < All; k++) { slide[k].Settle(Where(a, b, k, t, out var turn), 3f); twist[k].Settle(turn); }
        }
        void Foresight.IPicture<Voyage>.Fade(float left)
        {
            for (int k = 0; k < All; k++) { slide[k].Fade(left); twist[k].Fade(left); }
        }

        /// <summary>Where they began with what they are at, and which way they were sent. old: how they were drawn last.</summary>
        static void Began(ref Moment m, in Moment old, Self s, bool fresh)
        {
            if (!fresh && old.Here && old.Act == s.Act && old.Since <= m.Since + 0.05f) { m.Began = old.Began; m.Way = old.Way; }
            else { m.Began = s.At; m.Way = s.Speed; }
            if (m.Act == Act.Down && m.Since < 0.1f && s.Speed.sqrMagnitude > 1f) m.Way = s.Speed;
        }

        /// <summary>runs: how far they have come since the last look is counted here.</summary>
        void Look(Voyage v, bool fresh, bool runs = true)
        {
            thingsNow = Aboard.Of(v);
            for (int k = 0; k < All; k++)
            {
                if (!Here(v, k)) { now[k] = default; continue; }
                var s = One(v, k);
                var old = now[k];
                if (runs && !fresh && old.Here) ran[k] += Mathf.Min(0.5f, (s.At - old.At).magnitude);
                var m = Of(s, ran[k]);
                Began(ref m, old, s, fresh);
                now[k] = m;
            }
            if (v.Phase == Phase.Rewind) return;
            // Write it down. When time flies, or a message got lost, what's missing is made up
            int to = Mathf.Clamp(v.T, 0, Rules.Ticks), from = filmed;
            if (from < 0 || from > to) { from = to; Film(to, 1f, to); }
            for (int t = from + 1; t <= to; t++) Film(t, (t - from) / (float)(to - from), from);
            filmed = to;
        }

        void Film(int t, float k, int from)
        {
            for (int b = 0; b < All; b++) film[t * All + b] = k >= 1f ? now[b] : Moment.Mix(film[from * All + b], now[b], k);
            things[t] = k >= 1f ? thingsNow : Aboard.Mix(things[from], thingsNow, k);
        }

        // ---------------------------------------------------------------- things that happen

        public void Happen(Voyage v, Sim.Event e)
        {
            int who = Mathf.Clamp(e.Who, 0, 1);
            Vector3 at = new Vector3(e.At.x, 0f, e.At.y);
            var me = bodies[who * Each + Live];
            var tint = LoopsLook.Whose(who);
            void Went(int by) { SinceHit[who] = 0f; By[who] = by; eyes[who].Shake(1f); me.Flash(0.7f); }
            switch (e.Kind)
            {
                case Ev.Shove: { float a = v.Live[who].Yaw * Mathf.Deg2Rad; Vector3 way = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); air.Swish(at + Vector3.up * 1.1f + way * 0.3f, way, LoopsLook.Cream); break; }
                case Ev.Hit: Went(0); Ambush[who] = e.N > 0 && e.N < v.Loop ? e.N : 0; if (Ambush[who] == 0) eyes[1 - who].Shake(0.4f); air.Bang(at + Vector3.up * 1.2f, LoopsLook.Gold, 0.5f); break;
                case Ev.Fall: Went(3); now[who * Each + Live].Began = e.At; break;
                case Ev.Burn: Went(1); air.Puff(at + Vector3.up * 0.8f, 9, 0.16f, new Color(0.30f, 0.27f, 0.36f), 0.8f, 1.6f); air.Bang(at + Vector3.up * 0.9f, new Color(1f, 0.45f, 0.12f), 0.5f); break;
                case Ev.Bump: Went(2); air.Bang(at + Vector3.up * 0.7f, LoopsLook.Gold, 0.5f); break;
                case Ev.Grab: SinceGrab[who] = 0f; if (e.N >= 0 && Deck.KindOf(e.N) == Kind.Lever) air.Puff(ship.Handle(Deck.SideOf(e.N)), 3, 0.05f, LoopsLook.Cream, 0.4f); break;
                case Ev.Shut:
                    if (e.N < 0) break;
                    float s = Deck.Sign(Deck.SideOf(e.N));
                    if (Deck.KindOf(e.N) == Kind.Lever) air.Puff(new Vector3(s * Deck.LaneX, 0.1f, Deck.DoorZ), 4, 0.10f, LoopsLook.Cream, 0.7f, 0.4f);
                    break;
                case Ev.Free: { var hub = new Vector3(Deck.Sign(who) * Deck.HatchX, 1.1f, Deck.EndZ - 0.4f); air.Puff(hub, 14, 0.2f, LoopsLook.Cream, 1.6f, 0.9f); air.Bang(hub, LoopsLook.Gold, 0.9f); for (int p = 0; p < 2; p++) eyes[p].Shake(0.35f); break; }
                case Ev.Off: for (int p = 0; p < 2; p++) eyes[p].Shake(0.3f); break;
                case Ev.On: for (int p = 0; p < 2; p++) eyes[p].Shake(0.6f); for (int p = 0; p < 2; p++) { Vector3 f = bodies[p * Each + Live].Root; air.Puff(new Vector3(f.x, 0.1f, f.z), 5, 0.10f, LoopsLook.Cream, 1f, 0.3f); } break;
                case Ev.Escape: eyes[who].Flash(0.5f); break;
            }
            audio.Happen(v, this, e);
        }

        // ---------------------------------------------------------------- one picture

        /// <summary>How far back the film is after so many seconds of rewinding, 0 to 1. Slowly at first, then very fast.</summary>
        public static float Rewound(float since) { float k = Mathf.Clamp01(since / (Rules.Rewind - 0.12f)); return k * k * k * (k * (k * 6f - 15f) + 10f); }

        /// <summary>t: how far from the last step to the next this picture is.</summary>
        public void Draw(Voyage v, Hands[] hands, float t, bool started, float dt)
        {
            if (seed != v.Seed) Reset(v);
            voyage = v;
            clock += dt;
            if (started) woke += dt;
            foreach (var since in counts) { since[0] += dt; since[1] += dt; }

            bool back = v.Phase == Phase.Rewind && filmed > 0;
            float since_ = v.Since + (back ? t * Rules.Frame : 0f), done = back ? Rewound(since_) : 0f;
            Back = back ? Mathf.Clamp01((done - Rewound(since_ - 0.05f)) * 8f + 0.25f * Mathf.Clamp01(since_ * 4f)) : Mathf.MoveTowards(Back, 0f, dt * 5f);
            Aboard aboard;
            if (back)
            {
                float at = filmed * (1f - done);
                int a = Mathf.Clamp((int)at, 0, filmed - 1);
                for (int b = 0; b < All; b++)
                {
                    Moment x = film[a * All + b], y = film[(a + 1) * All + b];
                    shown[b] = Moment.Mix(x, y, at - a);
                    fast[b] = x.Here && y.Here && (y.At - x.At).sqrMagnitude < 1f ? (y.At - x.At) / Rules.Frame : Vector2.zero;
                }
                aboard = Aboard.Mix(things[a], things[a + 1], at - a);
            }
            else
            {
                for (int b = 0; b < All; b++)
                {
                    shown[b] = Moment.Mix(was[b], now[b], t);
                    if (follows)
                    {
                        // Where the host's word has put them, they get to in a moment
                        shown[b].At += new Vector2(slide[b].By.x, slide[b].By.z);
                        Vector3 looks = twist[b].By * Quaternion.Euler(0f, shown[b].Yaw, 0f) * Vector3.forward;
                        shown[b].Yaw = Mathf.Atan2(looks.x, looks.z) * Mathf.Rad2Deg;
                    }
                    Vector2 go = was[b].Here && now[b].Here && (now[b].At - was[b].At).sqrMagnitude < 1f ? (now[b].At - was[b].At) / Rules.Frame : Vector2.zero;
                    fast[b] = Vector2.Lerp(fast[b], go, 1f - Mathf.Exp(-dt * 18f));
                }
                aboard = Aboard.Mix(thingsWas, thingsNow, t);
            }

            // Gravity: it goes at once and takes the lamps with it
            float off = aboard.T - v.Trouble.Off;
            floats = started && off > 0f && off < Rules.Weightless ? Poses.Smooth(0f, 0.6f, off) * (1f - Poses.Smooth(Rules.Weightless - 0.12f, Rules.Weightless, off)) : 0f;
            float want = off > 0f && off < Rules.Weightless && started ? 0.34f + 0.22f * (Mathf.PerlinNoise(clock * 14f, 3f) > 0.55f ? 1f : 0f) : 1f;
            lamps = Mathf.Lerp(lamps, want, 1f - Mathf.Exp(-dt * 16f));
            LoopsLook.Clock(clock, off > 0f && off < Rules.Weightless ? 1f : 0f);

            System.Array.Clear(held, 0, held.Length);
            for (int b = 0; b < All; b++)
            {
                var m = shown[b];
                if (!m.Here || m.Act >= Act.Gone) continue;
                if (m.Act == Act.Hold && m.Station >= 0 && m.Since > Rules.GrabTime * 0.5f) held[m.Station]++;
                if (m.Act != Act.Fall) for (int side = 0; side < 2; side++) { int plate = Deck.Station(Kind.Plate, side); if ((m.At - Deck.At(plate, 0)).sqrMagnitude < Rules.Plate * Rules.Plate) held[plate]++; }
            }
            ship.Launch(v.Over && v.Escaped && v.Since > LoopsTour.First && v.Since < LoopsTour.Second ? v.Since - LoopsTour.First : -1f);
            ship.Draw(aboard, held, clock, lamps, dt);

            bool bunks = v.Over && v.Since > (v.Escaped ? LoopsTour.Second : LoopsTour.First);
            if (bunks) Bunks(v, dt);
            else
                for (int p = 0; p < 2; p++)
                    for (int i = 0; i < Each; i++)
                    {
                        int b = p * Each + i, from = i < Live ? i + 1 : v.Loop;
                        float old = v.Loop - from + done;
                        // Whoever is new is drawn first, and then they are there
                        float rubbed = i == Live && v.Loop > 1 && !back ? 1f - Mathf.Clamp01(woke / 0.45f) : 0f;
                        bodies[b].Draw(shown[b], fast[b], floats, ship, from, old, clock, dt, rubbed);
                    }

            air.Tick(dt);
            for (int p = 0; p < 2; p++)
            {
                var m = shown[p * Each + Live];
                bool own = hands[p].Own && !back && !v.Over; // whoever sits at this machine turns their head at once
                float yaw = own ? hands[p].Yaw : m.Yaw;
                if (m.Act == Act.Fall && !own) yaw = 0f;
                eyes[p].Draw(m, bodies[p * Each + Live], aboard, yaw, hands[p].Own ? hands[p].Pitch : -9f, Back, floats, clock, dt);
            }
            tour.Draw(v, ship.Pod, clock, dt);
            for (int p = 0; p < 2; p++) air.Draw(p, GameManager.ViewportFor(p).HasValue && !tour.Camera.enabled, eyes[p].Camera.transform, ship, this, clock, lamps);
            air.Draw(2, tour.Camera.enabled, tour.Camera.transform, ship, this, clock, lamps);
            audio.Draw(v, this, started, dt);
        }

        // ---------------------------------------------------------------- the end

        // Where everybody is who never got off, and what they make of it: x, z, which way they look, and how
        static readonly Vector4[] spots =
        {
            new Vector4(0.10f, -0.35f, 0f, 0f), new Vector4(-1.90f, -2.75f, 62f, 1f), new Vector4(1.90f, -2.75f, -62f, 1f), new Vector4(-0.95f, -1.25f, 14f, 2f), new Vector4(1.15f, -1.05f, -18f, 3f),
            new Vector4(-1.95f, 0.10f, 38f, 2f), new Vector4(2.05f, 0.35f, -42f, 0f), new Vector4(0.30f, -2.30f, 4f, 3f), new Vector4(-0.55f, -2.95f, 8f, 0f),
        };

        /// <summary>Everybody whoever is left has ever been, in one small room.</summary>
        void Bunks(Voyage v, float dt)
        {
            float s = v.Since - (v.Escaped ? LoopsTour.Second : LoopsTour.First);
            foreach (var b in bodies) b.Hide();
            int n = 0;
            for (int p = 0; p < 2; p++)
            {
                if (v.Escaped && p == v.Winner) continue;
                int many = v.Escaped ? Each : 5;
                for (int k = 0; k < many; k++)
                {
                    // The one of today in front, then the latest, and so on
                    int from = v.Loop - k;
                    if (from < 1) break;
                    int spot = v.Escaped ? k : k * 2 + p;
                    if (spot >= spots.Length) break;
                    var at = spots[spot];
                    var b = bodies[p * Each + (k == 0 ? Live : from - 1)];
                    float t = clock + n * 1.7f, x = at.x;
                    var pose = at.w < 0.5f ? Poses.Shrug : at.w < 1.5f ? Poses.Sit : at.w < 2.5f ? Poses.Bored : Poses.Idle(t);
                    if (at.w < 0.5f) pose = Shape.Mix(Poses.Idle(t), Poses.Shrug, Poses.Smooth(0.6f, 0.9f, s - 0.12f * k) * (1f - Poses.Smooth(2.2f, 2.6f, s - 0.12f * k)));
                    if (at.w > 1.5f && at.w < 2.5f && Mathf.Repeat(t * 2.4f, 1f) < 0.4f) pose.ShinR = new Vector3(0.10f, -1f, 0.22f);
                    // They all look round at the camera
                    float look = Poses.Smooth(0.9f + 0.1f * k, 1.4f + 0.1f * k, s);
                    pose.Head = Vector3.Slerp(pose.Head, new Vector3(0.10f * Mathf.Sin(t), 1f, 0.05f), look);
                    b.Pose(pose, new Vector3(x, at.w > 0.5f && at.w < 1.5f ? 0.02f : 0f, at.y), Mathf.LerpAngle(at.z * 1.8f, at.z, look), from, k, 0f, dt);
                    n++;
                }
            }
        }

        // ---------------------------------------------------------------- what isn't solid

        /// <summary>A dark spot under everybody and everything.</summary>
        public void Shadows(AirMesh m)
        {
            for (int b = 0; b < All; b++)
            {
                var it = bodies[b];
                if (!it.Seen) continue;
                Vector3 hips = it.Figure.At[Figure.Hips];
                bool hole = hips.z > Deck.GapFrom && hips.z < Deck.GapTo && ship.Now.Open(Deck.Station(Kind.Plate, Deck.Side(hips.x))) < 0.6f;
                if (hole || hips.y < 0f) continue;
                float old = b % Each == Live ? 0f : loop - (b % Each + 1), high = Mathf.Clamp01(hips.y - 0.9f), lies = Mathf.Clamp01((0.7f - hips.y) * 3f), a = (old < 0.5f ? 0.62f : old < 1.5f ? 0.5f : old < 2.5f ? 0.38f : 0.16f) * (1f - 0.5f * high) * (1f - it.Gone);
                Vector3 way = it.Figure.At[Figure.Head] - it.Figure.At[Figure.FootL]; way.y = 0f;
                Vector3 along = lies > 0f && way.sqrMagnitude > 0.05f ? way.normalized * (0.34f + 0.55f * lies) : Vector3.forward * 0.34f, across = Vector3.Cross(Vector3.up, along).normalized * 0.40f;
                m.Add(Air.Shadow, new Vector3(hips.x, 0.02f + 0.0007f * b + LoopsShip.Floor(new Vector2(hips.x, hips.z)), hips.z), across * (1f + 0.3f * high), along * (1f + 0.3f * high), new Color(1f, 1f, 1f, a), b * 0.13f);
            }
            float x = ship.Trouble.Tank(ship.Now.T);
            m.Add(Air.Shadow, new Vector3(x, 0.019f, Deck.TankZ), Vector3.right * 0.62f, Vector3.forward * 1.35f, new Color(1f, 1f, 1f, 0.65f), 0.4f);
        }

        /// <summary>Only for one of them: where there's something to do for them, and where one of the other's past selves is about to push.</summary>
        public void Marks(int who, AirMesh m, Vector3 right, Vector3 up)
        {
            var me = shown[who * Each + Live];
            if (!me.Here || Back > 0.05f || me.Act == Act.Out) return;
            for (int i = 0; i < voyage.Loop - 1; i++)
            {
                var o = voyage.Past[1 - who][i];
                if (!o.Aims || (o.AimAt - me.At).magnitude > 18f || !Deck.Sees(me.At, o.AimAt)) continue;
                // Broad and long, as far as it goes. A second one inside it grows until the push comes
                float a = o.AimYaw * Mathf.Deg2Rad, near = 1f - Mathf.Clamp01(o.Aim / Rules.Warns);
                Vector3 ahead = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), across = new Vector3(ahead.z, 0f, -ahead.x), mid = new Vector3(o.AimAt.x, 0.05f, o.AimAt.y) + ahead * (Rules.Lunges * 0.5f);
                float wide = Rules.Broad * 1.25f, high = Rules.Lunges * 0.58f;
                var red = new Color(0.95f, 0.22f, 0.14f);
                m.Add(Air.Dot, mid, across * wide, ahead * high, UI.Alpha(red, 0.32f));
                m.Add(Air.Dot, mid + Vector3.up * 0.004f, across * wide * near, ahead * high * near, UI.Alpha(red, 0.75f));
            }
            if (me.Act == Act.Hold) return;
            for (int i = 0; i < Deck.Stations; i++)
            {
                var kind = Deck.KindOf(i);
                int side = Deck.SideOf(i);
                if (kind == Kind.Wheel && (side == 0 ? ship.Now.C0 : ship.Now.C1) >= 1f) continue;
                int slot = 0;
                if (kind != Kind.Plate) while (slot < Deck.Slots - 1 && Taken(i, slot)) slot++;
                Vector2 at = Deck.At(i, slot);
                float far = (at - me.At).magnitude;
                if (far > 7f || !Deck.Sees(me.At, at)) continue;
                float a = Mathf.Clamp01((7f - far) * 0.6f) * (held[i] > 0 && kind != Kind.Wheel ? 0.28f : 0.85f), size = kind == Kind.Plate ? 0.80f : 0.52f + 0.03f * Mathf.Sin(clock * 5f);
                m.Add(Air.Stand, new Vector3(at.x, kind == Kind.Plate ? 0.085f : 0.045f, at.y), Vector3.right * size, Vector3.forward * size, UI.Alpha(LoopsLook.Gold, a));
            }
        }

        bool Taken(int station, int slot)
        {
            foreach (var m in shown) if (m.Here && m.Act == Act.Hold && m.Station == station && m.Slot == slot) return true;
            return false;
        }

        /// <summary>Stars go round the head of whoever is on the floor.</summary>
        public void Extra(int which, AirMesh m, Vector3 right, Vector3 up)
        {
            if (tour.Camera.enabled) return;
            for (int b = 0; b < All; b++)
            {
                var it = shown[b];
                if (!it.Here || !bodies[b].Seen || it.Act != Act.Down || it.Since < 0.3f || it.Since > 1.35f) continue;
                Vector3 top = bodies[b].Figure.Top + Vector3.up * 0.18f;
                for (int k = 0; k < 4; k++)
                {
                    float a = clock * 7f + k * Mathf.PI * 0.5f;
                    m.Add(Air.Bang, top + new Vector3(Mathf.Cos(a) * 0.30f, 0.05f * Mathf.Sin(a * 2f), Mathf.Sin(a) * 0.30f), right * 0.085f, up * 0.085f, LoopsLook.Gold, 0.1f * k);
                }
            }
        }
    }
}
