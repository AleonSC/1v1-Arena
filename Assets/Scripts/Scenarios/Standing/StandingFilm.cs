using System;
using System.Collections.Generic;
using Standing.Sim;
using UnityEngine;

namespace Standing
{
    /// <summary>
    /// The intro, before the first round. It is played by the game itself: the same street, the same two, and StandingView draws it.
    /// The shots are at the top, in the numbers of the mockup (Mockups/LastTwoStandingIntro/film.js): metres, y is up, the street runs
    /// along z, whoever watches starts at z 27 and their rival at z -27. For the player at the other end all of it is turned round.
    /// Below that is what plays them.
    /// </summary>
    public sealed class StandingFilm
    {
        // ---------------------------------------------------------------- the shots

        enum Move { Slow, Even, Settle }

        /// <summary>Where the camera is, what it looks at, and how wide it sees: the smaller, the longer the lens.</summary>
        struct Eye
        {
            public Vector3 At, To;
            public float Wide;
            public Eye(float x, float y, float z, float toX, float toY, float toZ, float wide) { At = new Vector3(x, y, z); To = new Vector3(toX, toY, toZ); Wide = wide; }
        }

        struct Cue
        {
            public float At;
            public Action<StandingFilm> Do;
            public Cue(float at, Action<StandingFilm> what) { At = at; Do = what; }
        }

        sealed class Shot
        {
            /// <summary>Seconds. The last one goes on until the intro is over.</summary>
            public float Long = 9f;
            /// <summary>Where the camera begins and ends, how it gets there, and how unsteady it is.</summary>
            public Eye From, To;
            public Move How;
            public float Hand;
            /// <summary>The camera goes along with whoever watches. It ends where it is in a round.</summary>
            public bool With, Round;
            /// <summary>What each of them does, so many seconds into the shot. Null: they aren't there.</summary>
            public Func<float, Man> You, Rival;
            public float Bright = 1f;
            /// <summary>Through the rival's scope, and they aren't seen themselves then.</summary>
            public bool Scope;
            /// <summary>Between these the title is there, and between those the black bars open.</summary>
            public Vector2 Title, Open;
            /// <summary>It is black before this one, for so long.</summary>
            public float Dark;
            public Cue[] Cues = Array.Empty<Cue>();
        }

        /// <summary>Who did not make it. They lie there all along. Rival: in their clothes. Fall: which way they went down.</summary>
        static readonly (bool Rival, float X, float Z, float Yaw, float FallX, float FallZ, int Gun)[] fallen =
        {
            (true, -1f, 22.8f, 0.5f, -0.5f, -1f, 1), (false, 1.9f, 20.4f, 2.2f, 1f, 0.3f, 0), (false, -2.9f, 12.6f, -1f, -1f, 0.5f, 0),
            (true, 3.2f, 16.4f, 1f, 0.2f, -1f, 1), (true, -3.4f, -10.9f, 2.6f, 1f, -0.4f, 0), (false, 4.6f, -3.2f, 0.2f, 0.8f, 0.7f, 1),
        };

        // The rival's window, where they shoot at you, and where you hide
        const float GlassX = -3f, GlassZ = -7.25f, DownX = -2.5f, DownZ = 7.6f, CoverX = 0.05f, CoverZ = 3.86f;
        static readonly Vector3 struck = new Vector3(-2.2f, 0.8f, 8.98f);

        static readonly Shot[] shots =
        {
            new Shot // the street
            {
                Long = 3f, From = new Eye(2.6f, 8.6f, 27.2f, -4f, 3.4f, 0f, 36f), To = new Eye(1.4f, 4.6f, 23.5f, -3.4f, 2.6f, 0f, 36f), How = Move.Slow, Hand = 0.3f,
                Cues = new[]
                {
                    new Cue(0.3f, f => f.Hear(Noise.Far, 0.6f)),
                    new Cue(1.35f, f => { f.view.FilmShell(f.On(-1f, 0.2f, -13f)); f.Shake(0.5f); f.Hear(Noise.Boom, 1.5f, 1f, 2f, 0f, 18f); }),
                },
            },
            new Shot // the fallen
            {
                Long = 2.2f, From = new Eye(-0.15f, 0.34f, 24.6f, -0.75f, 0.42f, 20f, 34f), To = new Eye(-0.25f, 0.3f, 24.35f, -0.7f, 0.5f, 20f, 34f), How = Move.Even, Hand = 0.35f,
                You = t => Walk(t, 0.05f, 25.2f, -0.25f, 19f, 1.55f, -0.1f),
                Cues = new[] { new Cue(0.1f, f => f.Hear(Noise.Clink, 0.16f, 1.27f, -1f, 0.3f, 22f)) },
            },
            new Shot // you
            {
                Long = 2.3f, With = true, From = new Eye(0.75f, 1.12f, -2.5f, 0.05f, 1.42f, 0f, 27f), To = new Eye(0.5f, 1.2f, -1.75f, 0f, 1.5f, 0f, 24f), How = Move.Slow, Hand = 0.6f,
                You = t => { var m = Walk(t, -1.7f, 19.4f, -1.75f, 17f, 1.45f, -0.4f); if (t > 1.4f) m.Yaw -= 0.38f * Go(Move.Settle, Mathf.Min(1f, (t - 1.4f) / 0.3f)); return m; },
                Cues = new[] { new Cue(1.15f, f => f.Hear(Noise.Clink, 1f, 0.87f, -3f, 1f, -2f)), new Cue(1.4f, f => f.Hear(Noise.Cloth, 0.7f)) },
            },
            new Shot // your rival
            {
                Long = 2f, Bright = 1.75f, From = new Eye(-1.75f, 1.32f, -4.1f, -2.95f, 1.52f, -7.1f, 27f), To = new Eye(-2.05f, 1.36f, -4.6f, -2.95f, 1.55f, -7.1f, 25f), How = Move.Slow, Hand = 0.3f,
                Rival = t => Stand(GlassX, GlassZ, Mathf.PI, t > 0.5f),
                Cues = new[]
                {
                    new Cue(0.42f, f => f.Hear(Noise.Cloth, 0.7f)), new Cue(0.95f, f => f.Hear(Noise.Click, 0.8f, 0.63f)), new Cue(1.11f, f => f.Hear(Noise.Click, 0.8f, 0.96f)),
                    new Cue(1.45f, f => { f.view.FilmGlint(1 - f.me); f.Hear(Noise.Clink, 0.14f, 1.23f); }),
                },
            },
            new Shot // the shot
            {
                Long = 1.5f, Scope = true, From = new Eye(-3.02f, 1.56f, -6.3f, -3.35f, 1.05f, 8.2f, 15.5f), To = new Eye(-3.02f, 1.56f, -6.3f, -2.62f, 1.28f, 7.6f, 14.5f), How = Move.Settle, Hand = 0.32f,
                You = t => t < 1.02f ? Walk(t, -2.75f, 8.6f, DownX, DownZ, 1.4f, -0.15f) : Dash(t - 1.02f), Rival = t => Stand(GlassX, GlassZ, Mathf.PI, true),
                Cues = new[]
                {
                    new Cue(0.3f, f => f.Hear(Noise.Heart, 0.8f)),
                    new Cue(1.14f, f => { f.view.FilmShot(1 - f.me, f.On(struck), f.On(0f, 1f, -0.4f)); f.Shake(1.5f); f.Hear(Noise.Sniper, 0.95f); }),
                },
            },
            new Shot // cover
            {
                Long = 1.3f, From = new Eye(2.15f, 0.5f, 4.4f, -2.2f, 0.85f, 7f, 42f), To = new Eye(2.05f, 0.62f, 4.75f, -0.5f, 0.72f, 4.65f, 46f), How = Move.Settle, Hand = 0.8f,
                You = t => Dash(t + 0.2f),
                Cues = new[]
                {
                    new Cue(0.02f, f => { f.view.FilmDust(f.On(struck), f.On(0f, 0.9f, -0.4f)); f.Shake(1.3f); f.Hear(Noise.Crack, 1f, 1f, -2f, 1f, 8f); f.Hear(Noise.Slide, 0.9f, 1f, -1f, 0f, 6f); f.Dull = 0.5f; }),
                    new Cue(0.5f, f => f.Dull = 0f), new Cue(0.74f, f => f.Hear(Noise.Thud, 0.9f)), new Cue(0.8f, f => f.Hear(Noise.Clang, 0.4f, 0.5f)),
                },
            },
            new Shot // last two standing
            {
                Long = 3.3f, Bright = 1.4f, Title = new Vector2(1.15f, 3.15f), From = new Eye(5.6f, 4.6f, 0.1f, -0.4f, 1.1f, 0f, 33f), To = new Eye(7.9f, 8.8f, 0f, -1.1f, 0.5f, 0f, 30f), How = Move.Settle, Hand = 0.15f,
                You = t => Hide(1.55f), Rival = t => t < 0.62f ? Walk(t, -2.75f, -6f, -0.05f, -3.9f, 5.4f, 0f, true) : Stand(-0.05f, -3.88f, 0f, false),
                Cues = new[]
                {
                    new Cue(0.62f, f => f.Hear(Noise.Clang, 0.5f, 0.55f, 0f, 1f, -4f)), new Cue(0.75f, f => f.Hear(Noise.Heart, 0.8f)),
                    new Cue(1.15f, f => { f.Shake(0.5f); f.Hear(Noise.Boom, 1f, 0.9f); f.Hear(Noise.Lost, 0.8f); }),
                    new Cue(1.75f, f => f.Hear(Noise.Boom, 0.9f, 1f, 0f, 0f, 16f)), new Cue(2.6f, f => f.Hear(Noise.Heart, 0.8f)),
                },
            },
            new Shot // your round
            {
                Bright = 1.6f, Dark = 0.22f, Open = new Vector2(1.1f, 2.2f), Round = true, From = new Eye(-3.15f, 1.5f, 25.55f, -1.95f, 1.46f, 27.4f, 29f), How = Move.Slow, Hand = 0.15f,
                You = t => { var m = Stand(-2f, 27.4f, 0f, false); m.Load = t > 0.15f && t < 1.05f; return m; },
                Cues = new[] { new Cue(0.3f, f => f.Hear(Noise.Cloth, 0.7f)), new Cue(0.62f, f => f.Hear(Noise.Click, 0.8f, 0.8f)), new Cue(0.75f, f => f.Hear(Noise.Click, 0.75f, 1.12f)), new Cue(1.2f, f => f.Hear(Noise.Far, 0.6f)) },
            },
        };

        /// <summary>How tense the low note under it all is: from when, and 0 to 1.</summary>
        static readonly Vector2[] score =
        {
            new Vector2(0f, 0.12f), new Vector2(3f, 0.2f), new Vector2(5.2f, 0.3f), new Vector2(7.5f, 0.55f), new Vector2(9.5f, 0.75f), new Vector2(10.4f, 1f), new Vector2(10.55f, 0.15f),
            new Vector2(12.3f, 0.45f), new Vector2(13.4f, 0.8f), new Vector2(15.6f, 0.35f), new Vector2(18f, 0.08f),
        };

        // ---------------------------------------------------------------- what a soldier can do

        /// <summary>One of the two at one moment. Yaw is in radians here, and 0 is away from the end where whoever watches starts.</summary>
        sealed class Man
        {
            public float X, Z, SpeedX, SpeedZ, Yaw, Tall = Rules.Tall, Walked = 0.5f, SlideFor;
            public Vector2 Way;
            public bool Aim, Fast, Load, Slides;
        }

        static float Go(Move how, float t) => how == Move.Slow ? t * t * (3f - 2f * t) : how == Move.Even ? t : 1f - (1f - t) * (1f - t) * (1f - t);

        static Man Stand(float x, float z, float yaw, bool aim) => new Man { X = x, Z = z, Yaw = yaw, Aim = aim };
        static Man Hide(float tall) => new Man { X = CoverX, Z = CoverZ, Yaw = Mathf.PI, Tall = tall };

        /// <summary>In a straight line at so many metres a second, and then they stop. from: when they set off.</summary>
        static Man Walk(float t, float x0, float z0, float x1, float z1, float speed, float from, bool run = false)
        {
            float x = x1 - x0, z = z1 - z0, l = Mathf.Sqrt(x * x + z * z), end = l / speed, since = t - from, d = Mathf.Clamp(since, 0f, end) * speed;
            float look = (run ? speed : 4.2f) * Mathf.Min(Mathf.Clamp01(since / 0.2f), Mathf.Clamp01((end + 0.12f - since) / 0.24f)); // how far their legs reach
            x /= l; z /= l;
            return new Man { X = x0 + x * d, Z = z0 + z * d, SpeedX = x * look, SpeedZ = z * look, Yaw = Mathf.Atan2(-x, -z), Walked = d / (run ? 1.5f + speed * 0.09f : 0.72f), Fast = run };
        }

        /// <summary>Out of the open and behind the tank: two steps, a slide, and then their back is against the armour.</summary>
        static Man Dash(float t)
        {
            const float v = 7.4f;
            float x = CoverX - DownX, z = CoverZ + 0.12f - DownZ, l = Mathf.Sqrt(x * x + z * z), d = Mathf.Min(l, v * t - (t > 0.3f ? (t - 0.3f) * (t - 0.3f) * 3.2f : 0f));
            x /= l; z /= l;
            if (t >= 0.18f && d >= l - 0.05f) return Hide(1.35f);
            var m = new Man { X = DownX + x * d, Z = DownZ + z * d, SpeedX = x * v, SpeedZ = z * v, Walked = d / 2f, Yaw = Mathf.Atan2(-x, -z), Fast = true };
            if (t >= 0.18f) { m.Tall = 0.9f; m.Slides = true; m.SlideFor = t - 0.18f; m.Way = new Vector2(x, z); }
            return m;
        }

        // ---------------------------------------------------------------- playing it

        /// <summary>A sound that has just begun. Where is it? Null: right here.</summary>
        public struct Sound { public Noise Noise; public Vector3? At; public float Loud, Pitch; }

        const float Shape = 2.39f; // of the picture: so much wider than it is high

        readonly StandingView view;
        readonly StandingPose[] bodies = new StandingPose[fallen.Length];
        readonly int me;
        /// <summary>The two of them as they are in the intro.</summary>
        readonly Duel stage = new Duel(1) { Phase = Phase.Live };
        int now = -1;
        float time, before = -1f, shake;

        /// <summary>Who is to be seen now, and how bright it is: 1 is as in a fight.</summary>
        internal readonly bool[] Seen = new bool[2];
        internal float Bright { get; private set; } = 1f;
        /// <summary>What there is to hear, until StandingAudio takes it.</summary>
        public readonly List<Sound> Sounds = new List<Sound>();
        /// <summary>How little is heard of everything else, and how tense the low note is.</summary>
        public float Dull { get; private set; }
        public float Tense { get; private set; }

        /// <summary>How high each black bar is, how black everything is, and how long the title is there already (below 0: it isn't).</summary>
        float bar, black, title = -1f;

        /// <param name="me">Whose intro it is: they are the one that is shot at.</param>
        public StandingFilm(StandingView view, int me)
        {
            this.view = view; this.me = me;
            for (int i = 0; i < 2; i++) stage.P[i].Kit = new Kit { Main = i == me ? 0 : 2, Side = 0, A = 0, B = 1 };
            for (int i = 0; i < fallen.Length; i++)
            {
                var f = fallen[i];
                var p = new Soldier { Who = f.Rival ? 1 - me : me, Kit = new Kit { Main = f.Gun, Side = 0, A = 0, B = 1 }, At = On(f.X, 0f, f.Z), Yaw = Turned(f.Yaw), Dead = true, DeadFor = 9f, Hp = 72f /* no more blood than that */ };
                var fall = On(f.FallX, 0f, f.FallZ);
                p.Way = new Vector2(fall.x, fall.z);
                bodies[i] = new StandingPose(view.Root, p.Who);
                bodies[i].Draw(p, p.At, p.Yaw, 0f, 1f, 0f);
            }
        }

        public void End()
        {
            view.Film = null;
            foreach (var b in bodies) b.Remove();
        }

        /// <summary>From the numbers of a shot to a place in the street, or a way along it.</summary>
        Vector3 On(float x, float y, float z) => me == 0 ? new Vector3(x, y, -z) : new Vector3(-x, y, z);
        Vector3 On(Vector3 v) => On(v.x, v.y, v.z);
        float Turned(float yaw) => -yaw * Mathf.Rad2Deg + (me == 0 ? 0f : 180f);

        void Shake(float much) => shake = Mathf.Max(shake, much);
        void Hear(Noise n, float loud, float pitch = 1f) => Sounds.Add(new Sound { Noise = n, Loud = loud, Pitch = pitch });
        void Hear(Noise n, float loud, float pitch, float x, float y, float z) => Sounds.Add(new Sound { Noise = n, Loud = loud, Pitch = pitch, At = On(x, y, z) });

        /// <summary>One picture of it.</summary>
        /// <param name="until">How far the round says that it has got. Usually that is where it is by itself.</param>
        public void Draw(float dt, float until)
        {
            before = time > 0f || now >= 0 ? time : -1f;
            time += dt;
            if (Mathf.Abs(time - until) > 0.3f) { before = Mathf.Max(before, until - 0.1f); time = until; } // came in later, or was held up
            time = Mathf.Clamp(time, 0f, Rules.Film);
            view.Film = this;

            int last = now;
            float t = Find(time, out now);
            var s = shots[now];
            for (int i = 0; i < 2; i++) Put(i, (i == me ? s.You : s.Rival)?.Invoke(t), i == me || !s.Scope);
            view.Before(stage);
            if (now != last) view.Cut(stage);
            shake = Mathf.Max(0f, shake - dt * (1.6f + shake * 2.6f));
            Bright = Mathf.Lerp(s.Bright, 1f, Opened(s, t));

            int k = 0;
            while (k + 2 < score.Length && time >= score[k + 1].x) k++;
            Tense = Mathf.Lerp(score[k].y, score[k + 1].y, Mathf.InverseLerp(score[k].x, score[k + 1].x, time));
            title = t >= s.Title.x && t < s.Title.y ? t - s.Title.x : -1f;
            black = now == 0 ? 1f - Mathf.Clamp01(t / 0.7f) : s.Dark > 0f ? 1f - Mathf.Clamp01((t - s.Dark * 0.35f) / (s.Dark * 1.4f)) : now + 1 < shots.Length && shots[now + 1].Dark > 0f && t > s.Long - shots[now + 1].Dark * 0.7f ? 1f : 0f;

            view.Draw(stage, null, 1f, true, dt);
            if (now != last) view.FilmAsh(view.Camera.transform.position);
        }

        /// <summary>Which shot that is in. Returns how long it has been on.</summary>
        static float Find(float time, out int shot)
        {
            for (shot = 0; shot < shots.Length - 1 && time >= shots[shot].Long; shot++) time -= shots[shot].Long;
            return time;
        }

        static float Opened(Shot s, float t) => s.Open.y > 0f ? Go(Move.Slow, Mathf.InverseLerp(s.Open.x, s.Open.y, t)) : 0f;

        void Put(int i, Man m, bool seen)
        {
            var p = stage.P[i];
            Seen[i] = m != null && seen;
            if (m == null) { p.At = new Vector3(0f, -40f, 0f); p.Speed = Vector3.zero; p.Aim = p.Fast = false; p.Act = Act.None; p.Walked = 0.5f; return; }
            var way = On(m.Way.x, 0f, m.Way.y);
            p.At = On(m.X, 0f, m.Z); p.Speed = On(m.SpeedX, 0f, m.SpeedZ); p.Yaw = Turned(m.Yaw); p.Pitch = m.Aim ? -1.1f : 0f;
            p.Tall = m.Tall; p.Walked = m.Walked; p.Aim = m.Aim; p.Fast = m.Fast; p.Load = m.Load ? 1f : 0f;
            p.Act = m.Slides ? Act.Slide : Act.None; p.ActFor = m.SlideFor; p.Way = new Vector2(way.x, way.z);
        }

        /// <summary>Whatever begins now. The view calls it when both of them are where they should be.</summary>
        internal void Happen()
        {
            float start = 0f;
            foreach (var s in shots)
            {
                foreach (var c in s.Cues) if (start + c.At > before && start + c.At <= time) c.Do(this);
                start += s.Long;
            }
            for (int i = 0; i < 2; i++)
            {
                if (!Seen[i] || !view.Stepped[i]) continue;
                Sounds.Add(new Sound { Noise = (Noise)((int)Noise.Step1 + UnityEngine.Random.Range(0, 3)), Loud = stage.P[i].Fast ? 0.95f : 0.7f, Pitch = UnityEngine.Random.Range(0.95f, 1.1f), At = stage.P[i].At });
            }
        }

        // ---------------------------------------------------------------- the camera

        static float Drift(float t, float s) => Mathf.Sin(t * 1.1f + s) * 0.55f + Mathf.Sin(t * 2.3f + s * 2.1f) * 0.3f + Mathf.Sin(t * 4.7f + s * 3.7f) * 0.15f;
        static float Half(float wide) => Mathf.Tan(wide * Mathf.Deg2Rad / 2f);

        internal void Look(Camera camera)
        {
            float t = Find(time, out int n), aspect = camera.aspect;
            var s = shots[n];
            float u = Go(s.How, Mathf.Clamp01(t / (s.Open.y > 0f ? s.Open.y : s.Long))), open = Opened(s, t);
            Vector3 at, to;
            if (s.Round) // it turns about them, and doesn't go straight through
            {
                var m = s.You(t);
                Vector3 end = new Vector3(m.X + 0.56f, 1.72f, m.Z + 2.3f), a = s.From.At, look = (s.From.To - a).normalized;
                float A(Vector3 q) => Mathf.Atan2(q.x - m.X, q.z - m.Z);
                float R(Vector3 q) => new Vector2(q.x - m.X, q.z - m.Z).magnitude;
                float w = Mathf.LerpAngle(A(a) * Mathf.Rad2Deg, A(end) * Mathf.Rad2Deg, u) * Mathf.Deg2Rad, r = Mathf.Lerp(R(a), R(end), u);
                at = new Vector3(m.X + Mathf.Sin(w) * r, Mathf.Lerp(a.y, end.y, u), m.Z + Mathf.Cos(w) * r);
                float yaw = Mathf.LerpAngle(Mathf.Atan2(-look.x, -look.z) * Mathf.Rad2Deg, 0f, u) * Mathf.Deg2Rad, pitch = Mathf.Lerp(Mathf.Asin(look.y), 0f, u);
                to = at + new Vector3(-Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), -Mathf.Cos(yaw) * Mathf.Cos(pitch)) * 4f;
            }
            else { at = Vector3.Lerp(s.From.At, s.To.At, u); to = Vector3.Lerp(s.From.To, s.To.To, u); }
            if (s.With) { var m = s.You(t); var by = new Vector3(m.X, 0f, m.Z); at += by; to += by; }

            Vector3 eye = On(at), way = (On(to) - eye).normalized;
            float hand = s.Hand * (s.Round ? 1f - u : 1f) * 0.012f, jolt = shake * shake * 0.02f;
            float up = Mathf.Asin(way.y) + Drift(time, 3f) * hand + Drift(time * 17f, 9f) * jolt, round = Mathf.Atan2(way.x, way.z) + Drift(time, 7f) * hand + Drift(time * 19f, 4f) * jolt, roll = Drift(time, 1f) * hand * 0.5f + Drift(time * 15f, 6f) * jolt * 0.7f;
            camera.transform.position = eye;
            camera.transform.rotation = Quaternion.Euler(-up * Mathf.Rad2Deg, round * Mathf.Rad2Deg, roll * Mathf.Rad2Deg);

            // The picture is wide and low, and as high as the screen once the round opens
            float high = Mathf.Min(1f, Mathf.Max(aspect / Shape, 0.6f));
            bar = (1f - high) / 2f * (1f - open);
            float film = Half(Mathf.Lerp(s.From.Wide, s.Round ? 44f : s.To.Wide, u)) * Mathf.Max(1f, Mathf.Pow(Shape / (aspect / high), 0.75f)) / high;
            camera.fieldOfView = Mathf.Atan(Mathf.Lerp(film, Half(72f), open)) * 2f * Mathf.Rad2Deg;
        }

        // ---------------------------------------------------------------- over the picture

        static readonly Color ink = new Color(0.914f, 0.875f, 0.804f), dim = new Color(0.70f, 0.65f, 0.56f);

        /// <summary>The black bars, the scope, the title, and how to skip it.</summary>
        public void Over()
        {
            if (now < 0) return;
            float w = UI.W, h = 1080f, b = Mathf.Ceil(bar * h);
            var picture = new Rect(0f, b, w, h - 2f * b);
            UI.Vignette(picture, new Color(0.047f, 0.031f, 0.02f, 0.62f));
            if (shots[now].Scope) UI.Scope(picture);
            if (black > 0f) UI.Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, black));
            if (b > 0f) { UI.Fill(new Rect(0f, 0f, w, b), Color.black); UI.Fill(new Rect(0f, h - b, w, b), Color.black); }
            if (title >= 0f)
            {
                int size = Mathf.RoundToInt(Mathf.Min(190f, w * 0.096f));
                StandingType.Write(new Rect(0f, b + 40f, w, size), "Last two standing", size, ink, TextAnchor.MiddleCenter, true, 0.4f, 1f + 0.16f * Mathf.Exp(-title * 13f) + title * 0.012f);
            }
            if (time > 0.6f) StandingType.Write(new Rect(w - 460f, h - 62f, 420f, 40f), "Skip: " + Controls.Say("[Space]", "[A]").Replace("[", "").Replace("]", "") + (Controls.OnPad ? "" : " or click"), 27, dim, TextAnchor.MiddleRight);
        }

        /// <summary>Whoever sits here has seen enough of it. Not right at the start: they may still be pressing from before.</summary>
        public bool Skipped(List<PointerEvent> clicks)
        {
            if (time < 0.4f) return false;
            if (Controls.LocalPressed(Controls.Action)) return true;
            if (Controls.LocalPointer(out _, clicks)) foreach (var c in clicks) if (c.Down) return true;
            return false;
        }
    }
}
