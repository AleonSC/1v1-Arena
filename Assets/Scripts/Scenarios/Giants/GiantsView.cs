using Giants.Sim;
using UnityEngine;

namespace Giants
{
    /// <summary>Everything there is to see of Loose Ball: the ball, ten men as tall as houses, a wet pitch at night, and the stands round it.</summary>
    public sealed class GiantsView : Foresight.IPicture<Game>
    {
        sealed class Clod { public Prop Prop; public Vector3 At, Vel, Spin; public Quaternion Turn; public float Left, Size; }
        sealed class Splash { public Prop Prop; public Vector3 At, Vel; public Color Hue; public float T, Lasts, Size; }
        struct Spot { public Vector2 Pos, Vel; public float Face, T; public Does Does; }

        static readonly Color[] colors = { new Color(0.86f, 0.13f, 0.15f), new Color(0.13f, 0.42f, 0.88f) };
        public static Color Hue(int p) => colors[p];
        /// <summary>The same as a lamp.</summary>
        public static Color Lamp(int p) => p == 0 ? new Color(1f, 0.40f, 0.36f) : new Color(0.42f, 0.68f, 1f);

        public readonly GiantsEye Eye;
        public readonly GiantsBody[] Men = new GiantsBody[10];
        readonly GiantsBall ball;
        readonly GiantsSign sign = new GiantsSign();
        readonly Prop board, night, star, ring;
        readonly Prop[] posts = new Prop[2];
        readonly Clod[] clods = new Clod[110];
        readonly Splash[] splashes = new Splash[46];
        int nextClod, nextSplash;
        /// <summary>How far behind the line the sign hangs.</summary>
        const float SignBack = 19.5f;

        // A step ago and now
        readonly Spot[] was = new Spot[10], now = new Spot[10];
        Spot ballWas, ballNow;
        readonly Foresight.Slip[] slide = new Foresight.Slip[10];
        Foresight.Slip ballSlide;
        readonly Vector3[] at = new Vector3[10];
        readonly bool[] landed = new bool[10];
        readonly Vector4[] lanes = new Vector4[3], reaches = new Vector4[3];
        static readonly int sunId = Shader.PropertyToID("_GiantsSun"), ballId = Shader.PropertyToID("_GiantsBall"), hueId = Shader.PropertyToID("_GiantsHue"), laneId = Shader.PropertyToID("_GiantsLane"), reachId = Shader.PropertyToID("_GiantsReach"), crowdId = Shader.PropertyToID("_GiantsCrowd");
        float clock, loud, starT = 9f, ringT = 9f, cooled, trail;
        Vector3 starAt;
        /// <summary>How long ago the last kick was.</summary>
        public float HitT { get; private set; } = 9f;
        public Vector3 Ball => ball.At;
        /// <summary>How loud the stands are, 0 to 1.</summary>
        public float Loud => loud;
        /// <summary>A man has just come down out of the sky: his number, or -1.</summary>
        public int Landed { get; private set; } = -1;

        public GiantsView(Transform parent)
        {
            var sun = Make.Sun(parent, Color.white, 1f, Quaternion.LookRotation(-GiantsEye.Lamp).eulerAngles);
            sun.shadowStrength = 1f; sun.shadowBias = 0.06f; sun.shadowNormalBias = 0.4f;
            Eye = new GiantsEye(parent);
            new Prop(parent, "Turf", GiantsLook.Ground, "Turf", false);
            new Prop(parent, "Grass", GiantsLook.Grass, "Grass", false);
            new Prop(parent, "Rain", GiantsLook.Rain, "Fx", false);
            foreach (string what in new[] { "Stand", "Crowd", "Boards", "Masts" }) new Prop(parent, what, false);
            new Prop(parent, "Goals");
            night = new Prop(parent, "Night", GiantsLook.Night, "Place", false);
            board = new Prop(parent, "Sign", false);
            GiantsLook.Stuff("Place").SetTexture("_Sign", sign.Picture);
            foreach (float x in new[] { -104f, -62f, -21f, 21f, 62f, 104f })
            {
                var glow = new Prop(parent, "Glow", GiantsLook.Flat(1), "Fx", false);
                glow.Put(new Vector3(x, 39f, Rules.Deep + 59f), Quaternion.identity, new Vector3(46f, 46f, 1f));
                glow.Tint(Color.white, 0.75f);
            }
            for (int i = 0; i < Men.Length; i++) Men[i] = new GiantsBody(parent, i);
            ball = new GiantsBall(parent);
            star = new Prop(parent, "Star", GiantsLook.Flat(2), "Fx", false) { Shown = false };
            ring = new Prop(parent, "Ring", GiantsLook.Flat(4), "Fx", false) { Shown = false };
            for (int i = 0; i < clods.Length; i++) clods[i] = new Clod { Prop = new Prop(parent, "Clod") { Shown = false } };
            for (int i = 0; i < splashes.Length; i++) splashes[i] = new Splash { Prop = new Prop(parent, "Spray", GiantsLook.Flat(3), "Fx", false) { Shown = false } };
        }

        // ---------------------------------------------------------------- what the game says

        static Spot Of(Man m) => new Spot { Pos = m.Pos, Vel = m.Vel, Face = m.Face, T = m.T, Does = m.Does };
        static Spot Ofball(Game g) => new Spot { Pos = g.Pos, Vel = g.Vel, T = g.Stun, Face = g.Turn };

        /// <summary>Another game, or the same one from somewhere else: nothing slides there.</summary>
        public void Reset(Game g)
        {
            for (int i = 0; i < 10; i++) { was[i] = now[i] = Of(g.Men[i]); slide[i] = default; Men[i].Jump(); landed[i] = false; }
            ballWas = ballNow = Ofball(g); ballSlide = default;
            foreach (var c in clods) { c.Left = 0f; c.Prop.Shown = false; }
            foreach (var s in splashes) { s.T = s.Lasts = 0f; s.Prop.Shown = false; }
            starT = ringT = HitT = 9f; loud = 0.2f;
            ball.Jump(); Eye.Jump();
        }

        /// <summary>After every step of the game.</summary>
        public void Tick(Game g) { for (int i = 0; i < 10; i++) { was[i] = now[i]; now[i] = Of(g.Men[i]); } ballWas = ballNow; ballNow = Ofball(g); }
        /// <summary>Instead of that, for whoever isn't the host: their game goes back and forth between two pictures.</summary>
        public void Follow(Game a, Game b) { for (int i = 0; i < 10; i++) { was[i] = Of(a.Men[i]); now[i] = Of(b.Men[i]); } ballWas = Ofball(a); ballNow = Ofball(b); }

        static Vector3 Between(in Spot a, in Spot b, float t) { var p = (a.Pos - b.Pos).sqrMagnitude > 9f ? b.Pos : Vector2.LerpUnclamped(a.Pos, b.Pos, t); return new Vector3(p.x, 0f, p.y); }
        void Foresight.IPicture<Game>.Mark(Game a, Game b, float t) { for (int i = 0; i < 10; i++) slide[i].Mark(Between(Of(a.Men[i]), Of(b.Men[i]), t)); ballSlide.Mark(Between(Ofball(a), Ofball(b), t)); }
        void Foresight.IPicture<Game>.Settle(Game a, Game b, float t) { for (int i = 0; i < 10; i++) slide[i].Settle(Between(Of(a.Men[i]), Of(b.Men[i]), t), 6f); ballSlide.Settle(Between(Ofball(a), Ofball(b), t), 6f); }
        void Foresight.IPicture<Game>.Fade(float left) { for (int i = 0; i < 10; i++) slide[i].Fade(left); ballSlide.Fade(left); }

        public void Happen(Game g, Sim.Event e)
        {
            var where = new Vector3(e.At.x, 0f, e.At.y);
            var way = new Vector3(Mathf.Cos(e.Way * Mathf.Deg2Rad), 0f, Mathf.Sin(e.Way * Mathf.Deg2Rad));
            switch (e.Kind)
            {
                case Ev.Turn: for (int i = 0; i < 10; i++) { landed[i] = false; slide[i] = default; } ball.Jump(); ballSlide = default; Eye.Jump(); HitT = 9f; break;
                case Ev.Dash: for (int i = 0; i < 7; i++) Spray(where + Vector3.up * 0.5f, -way * Random.Range(3f, 11f), 3f, Random.Range(0.5f, 1.2f), false); for (int i = 0; i < 4; i++) Throw(where, -way * 8f, 7f, 5f, 0.3f); ringT = 9f; break;
                case Ev.Bounce: ball.Squash(0.7f); Eye.Shake(0.25f); for (int i = 0; i < 5; i++) Spray(where + Vector3.up, way * Random.Range(1f, 6f), 3f, Random.Range(0.5f, 1f), false); break;
                case Ev.Swing: for (int i = 0; i < 5; i++) Throw(where, -way * 9f, 8f, 5f, 0.45f); break;
                case Ev.Kick:
                    Men[Mathf.Clamp(e.N, 0, 9)].Hit();
                    ball.Squash(1f); Eye.Shake(1.1f); HitT = 0f; loud = 1f;
                    starT = 0f; starAt = where + Vector3.up * 1.8f - way * 0.6f;
                    for (int i = 0; i < 22; i++) Throw(where, way * 12f, 15f, 11f, 0.6f);
                    for (int i = 0; i < 10; i++) Spray(where + Vector3.up * 0.8f, way * Random.Range(2f, 14f), 7f, Random.Range(0.8f, 2f), i % 2 == 0);
                    break;
                case Ev.Miss:
                    loud = Mathf.Max(loud, 0.6f); Eye.Shake(0.35f);
                    for (int i = 0; i < 12; i++) Throw(where + way * 2f, way * 10f, 11f, 8f, 0.55f);
                    for (int i = 0; i < 8; i++) Spray(where + way * Random.Range(0f, 4f) + Vector3.up * 0.4f, way * Random.Range(2f, 10f), 5f, Random.Range(0.8f, 1.8f), i % 2 == 0);
                    break;
                case Ev.Time: loud = Mathf.Max(loud, 0.75f); break;
                case Ev.End: loud = 1f; break;
            }
        }

        void Throw(Vector3 from, Vector3 way, float out_, float up, float most)
        {
            var c = clods[nextClod = (nextClod + 1) % clods.Length];
            float a = Random.value * Mathf.PI * 2f, v = out_ * Random.Range(0.1f, 0.8f);
            c.At = from + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.6f + Vector3.up * 0.3f; c.Vel = way * Random.Range(0.3f, 1.2f) + new Vector3(Mathf.Cos(a) * v, up * Random.Range(0.5f, 1.8f), Mathf.Sin(a) * v);
            c.Spin = Random.insideUnitSphere * 700f; c.Turn = Random.rotation; c.Size = most * Random.Range(0.2f, 1f); c.Left = 2.2f; c.Prop.Shown = true;
        }
        void Spray(Vector3 from, Vector3 way, float up, float size, bool mud)
        {
            var s = splashes[nextSplash = (nextSplash + 1) % splashes.Length];
            s.At = from; s.Vel = way + Random.insideUnitSphere * 3f + Vector3.up * up * Random.Range(0.5f, 1.3f); s.Size = size; s.T = 0f; s.Lasts = Random.Range(0.25f, 0.6f); s.Hue = mud ? new Color(0.24f, 0.17f, 0.11f) : new Color(0.62f, 0.72f, 0.74f); s.Prop.Shown = true;
        }

        // ---------------------------------------------------------------- one picture

        /// <summary>How far one of them still is from the ground.</summary>
        static float Fall(Game g, int i, float ahead) { if (g.Phase != Phase.Ready || g.Over) return 0f; float t = Mathf.Clamp01((g.T + ahead - 0.25f - i * 0.07f) * 2.6f); return (1f - t * t) * 34f; }

        /// <summary>t: how far from the last step to the next this picture is.</summary>
        public void Draw(Game g, int me, float t, float dt)
        {
            clock += dt; HitT += dt; Landed = -1;
            loud = Mathf.MoveTowards(loud, g.Over ? 0.9f : g.Phase == Phase.Live ? 0.14f + 0.22f * g.Late : 0.3f, dt * (loud > 0.5f ? 0.45f : 0.3f));

            // The ball
            bool same = ballWas.Face == ballNow.Face;
            var b = (same ? Between(ballWas, ballNow, t) : new Vector3(ballNow.Pos.x, 0f, ballNow.Pos.y)) + ballSlide.By;
            float stun = Mathf.Lerp(ballWas.T, ballNow.T, ballWas.T < ballNow.T ? 1f : t);
            b.y = Rules.Ball + (stun > 0f ? Mathf.Sin(stun / Rules.Stun * Mathf.PI) * 3.4f : 0f);
            var held = g.Held[g.Who].Move;
            var threat = Vector3.zero; float nearest = 13f;
            for (int i = 0; i < 10; i++) if (now[i].Does == Does.Wind || now[i].Does == Does.Kick) { var off = new Vector3(now[i].Pos.x - b.x, 3f, now[i].Pos.y - b.z); if (off.magnitude < nearest) { nearest = off.magnitude; threat = off; } }
            bool there = g.Grace <= 0f || g.Stun > 0f || g.Phase != Phase.Live || Mathf.Repeat(clock * 7f, 1f) < 0.66f;
            ball.Draw(b, ballNow.Vel, g.Phase == Phase.Live ? held : Vector2.zero, threat, g.Dash > 0f, g.Stun > 0.12f, there, Hue(g.Who), 0.35f + 0.65f * g.Turn / Rules.Turns, dt);
            Eye.Show(new Vector3(b.x, 0f, b.z), clock, dt);
            var eye = Eye.World.transform.localPosition;
            // It leaves water behind when it goes fast
            if (g.Phase == Phase.Live && ballNow.Vel.magnitude > 12f && b.y < Rules.Ball + 0.4f && (trail -= dt) < 0f) { trail = 0.05f; Spray(new Vector3(b.x, 0.3f, b.z), -new Vector3(ballNow.Vel.x, 0f, ballNow.Vel.y) * 0.12f, 2.6f, Random.Range(0.35f, 0.7f), false); }

            // The men
            int lane = 0;
            for (int i = 0; i < 10; i++)
            {
                var m = g.Men[i];
                bool on = was[i].Does == now[i].Does && now[i].T >= was[i].T;
                at[i] = Between(was[i], now[i], t) + slide[i].By;
                float face = Mathf.LerpAngle(was[i].Face, now[i].Face, t), since = on ? Mathf.Lerp(was[i].T, now[i].T, t) : now[i].T, fall = Fall(g, i, (t - 1f) * Rules.Frame);
                if (fall <= 0f && !landed[i]) { landed[i] = true; if (g.Phase == Phase.Ready && g.T > 0.2f) { Landed = i; Eye.Shake(0.30f); for (int k = 0; k < 5; k++) Throw(at[i], Vector3.zero, 10f, 5f, 0.4f); for (int k = 0; k < 3; k++) Spray(at[i], Random.insideUnitSphere * 5f, 3f, 1.4f, true); } }
                // Between us and the ball he is hardly there, and right in front of us not at all
                float want = at[i].z < eye.z + 5.5f && Mathf.Abs(at[i].x - eye.x) < 16f ? 0f : at[i].z < b.z - 0.5f && Mathf.Abs(at[i].x - b.x) < 13f ? 0.35f : 1f;
                Men[i].Draw(m, now[i].Does, since, new Vector2(at[i].x, at[i].z), now[i].Does == Does.Run || now[i].Does == Does.Wind ? now[i].Vel : Vector2.zero, face, b, fall, want, dt);
                if (lane >= 3 || !m.Busy) continue;
                float grown = now[i].Does == Does.Wind ? Mathf.Clamp01(since / (m.Wind * 0.6f)) : 1f, clear = now[i].Does == Does.Wind ? Mathf.Clamp01(since * 12f) : 1f - since / Rules.LungeFor;
                var way = m.Way;
                lanes[lane] = new Vector4(at[i].x + way.x * 1.6f, at[i].z + way.y * 1.6f, way.x, way.y);
                reaches[lane++] = new Vector4(11.5f * grown + 0.1f, Mathf.Clamp01(clear), m.Sure ? 1f : 0f, Mathf.Repeat(clock, 4f));
            }
            for (; lane < 3; lane++) lanes[lane] = reaches[lane] = Vector4.zero;

            // What flies about
            foreach (var c in clods)
            {
                if (c.Left <= 0f) continue;
                c.Left -= dt; c.Vel.y -= 34f * dt; c.At += c.Vel * dt;
                if (c.At.y < 0.06f) { c.At.y = 0.06f; c.Vel = Vector3.zero; c.Spin = Vector3.zero; }
                c.Turn = Quaternion.Euler(c.Spin * dt) * c.Turn;
                c.Prop.Put(c.At, c.Turn, c.Size * Mathf.Clamp01(c.Left * 4f));
                if (c.Left <= 0f) c.Prop.Shown = false;
            }
            var ahead = Eye.World.transform.localRotation;
            foreach (var s in splashes)
            {
                if (s.T >= s.Lasts) continue;
                s.T += dt; s.Vel.y -= 14f * dt; s.Vel *= Mathf.Exp(-2f * dt); s.At += s.Vel * dt; s.At.y = Mathf.Max(0.2f, s.At.y);
                float part = s.T / s.Lasts;
                s.Prop.Put(s.At, ahead * Quaternion.Euler(0f, 0f, s.Size * 700f), s.Size * (0.5f + 1.1f * part));
                s.Prop.Tint(s.Hue, 0.55f * (1f - part));
                if (part >= 1f) s.Prop.Shown = false;
            }
            starT += dt; star.Shown = starT < 0.32f;
            if (star.Shown) { star.Put(starAt - ahead * Vector3.forward * 3f, ahead * Quaternion.Euler(0f, 0f, starAt.x * 40f), 5.4f * Mathf.Min(1f, 0.35f + starT * 12f)); star.Tint(Color.white, Mathf.Clamp01((0.32f - starT) * 7f)); }
            if (cooled > 0f && g.Cool <= 0f && g.Phase == Phase.Live) ringT = 0f;
            cooled = g.Cool; ringT += dt; ring.Shown = ringT < 0.35f && (g.Who == me || me < 0);
            if (ring.Shown) { ring.Put(new Vector3(b.x, 0.25f, b.z), Quaternion.Euler(90f, 0f, 0f), 1.9f + 3.4f * ringT); ring.Tint(Lamp(g.Who), 0.9f * (1f - ringT / 0.35f)); }

            // The sign goes along with us, over the stand
            float deep = Rules.Deep + SignBack - eye.z, size = 0.0112f * deep;
            board.Put(new Vector3(eye.x * 0.94f, eye.y + deep * 0.128f, Rules.Deep + SignBack), Quaternion.identity, size);
            sign.Draw(g, me, HitT, clock);
            night.At.localPosition = new Vector3(eye.x, 60f, 200f);

            Shader.SetGlobalVector(sunId, new Vector4(GiantsEye.Lamp.x, GiantsEye.Lamp.y, GiantsEye.Lamp.z, clock));
            Shader.SetGlobalVector(ballId, new Vector4(b.x, b.y, b.z, Mathf.Clamp01(1f - HitT)));
            var hue = Hue(g.Who);
            Shader.SetGlobalVector(hueId, new Vector4(hue.r, hue.g, hue.b, loud));
            Shader.SetGlobalVectorArray(laneId, lanes); Shader.SetGlobalVectorArray(reachId, reaches);
            Shader.SetGlobalVector(crowdId, new Vector4(0f, g.Phase == Phase.Live && g.Clock <= Rules.LastSeconds ? 1f : 0f, 0f, 0f));
            GiantsLook.Stuff("Grass").SetVector("_Patch", new Vector4(b.x * 0.95f, eye.z + 33f, GiantsLook.PatchWide, GiantsLook.PatchDeep));
        }

        /// <summary>Where one of them stands.</summary>
        public Vector3 Where(int man) => at[man];
    }
}
