using System.Collections.Generic;
using Neon.Sim;
using UnityEngine;

namespace Neon
{
    /// <summary>
    /// Everything you see of the game, on every machine: the court, the two of them, the balls and the line your throw will take.
    /// It only looks at the game and never changes it. NeonView.Effects.cs has the sparks.
    /// </summary>
    public sealed partial class NeonView : Foresight.IPicture<Game>
    {
        const int Balls = Rules.MostBalls;

        readonly Transform root;
        readonly NeonCamera[] eyes = new NeonCamera[2];
        readonly NeonGlow glow;
        readonly NeonGlow[] own = new NeonGlow[2]; // what only one of them may see
        readonly NeonAudio audio;
        readonly Mesh[] meshes;
        readonly Renderer[] balls = new Renderer[Balls], ballsBelow = new Renderer[Balls];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static readonly int team = Shader.PropertyToID("_Team"), state = Shader.PropertyToID("_State");

        readonly Vector3[] ballWas = new Vector3[Balls], ballNow = new Vector3[Balls], ballAt = new Vector3[Balls];
        readonly Foresight.Slip[] ballSlide = new Foresight.Slip[Balls];
        readonly Is[] ballState = new Is[Balls];
        readonly Quaternion[] ballTurn = new Quaternion[Balls];
        readonly float[] ballLit = new float[Balls], ballThere = new float[Balls], slow = new float[2], shown = new float[2];
        readonly Trail[] trails = new Trail[Balls];
        readonly List<Vector3> path = new List<Vector3>();
        float clock, crowd, lightning, rush;
        int latest; // the last step that the trails know of

        public readonly NeonBody[] Bodies = new NeonBody[2];
        /// <summary>Counts up from when each of these last happened to, or was done by, each player: for the HUD.</summary>
        public readonly float[] SinceHurt = Old(), SinceHit = Old(), SinceCatch = Old(), SinceCaught = Old(), SinceBat = Old(), SinceClose = Old(), SinceBack = Old(), SinceEmpty = Old(), SinceLost = Old();
        /// <summary>How many walls the ball had met that they hit with last.</summary>
        public readonly int[] Banks = new int[2];
        public float SinceRush = 99f, SinceSudden = 99f, SinceOver = 99f;
        /// <summary>Where each one's throw would first meet something.</summary>
        public readonly Vector3[] Mark = new Vector3[2];
        readonly float[][] counts;
        static float[] Old() => new[] { 99f, 99f };

        public Camera Eye(int player) => eyes[player].Camera;
        public NeonCamera[] Eyes => eyes;
        public Vector3 BallAt(int k) => ballAt[k];
        public float Slow => Mathf.Max(slow[0], slow[1]);

        public NeonView(Transform parent)
        {
            root = new GameObject("Ricochet").transform;
            root.SetParent(parent, false);
            counts = new[] { SinceHurt, SinceHit, SinceCatch, SinceCaught, SinceBat, SinceClose, SinceBack, SinceEmpty, SinceLost };
            meshes = new[] { NeonLook.Around(), NeonLook.Floor(), NeonLook.Glass(1f), NeonLook.Glass(-1f), NeonLook.Ball() };
            NeonLook.Hold("Outside", root, meshes[0], NeonLook.Get("NeonSky"));
            NeonLook.Hold("Floor", root, meshes[1], NeonLook.Get("NeonFloor"));
            NeonLook.Hold("Glass", root, meshes[2], NeonLook.Get("NeonGlass"));
            NeonLook.Hold("Glass below", root, meshes[3], NeonLook.Get("NeonGlass", true));
            for (int i = 0; i < 2; i++) { Bodies[i] = new NeonBody(root, i); eyes[i] = new NeonCamera(root, i); own[i] = new NeonGlow(root, 120, false, Make.PrivateLayer(i)); }
            for (int k = 0; k < Balls; k++)
            {
                balls[k] = NeonLook.Hold("Ball", root, meshes[4], NeonLook.Get("NeonBall"));
                ballsBelow[k] = NeonLook.Hold("Ball below", root, meshes[4], NeonLook.Get("NeonBall", true));
                ballTurn[k] = Quaternion.Euler(k * 50f, k * 80f, 20f);
                trails[k] = new Trail();
            }
            glow = new NeonGlow(root, 2600, true);
            audio = new NeonAudio(eyes[0].Camera.gameObject);
        }

        public void Destroy()
        {
            glow.Destroy();
            foreach (var g in own) g.Destroy();
            foreach (var b in Bodies) b.Destroy();
            foreach (var m in meshes) if (m != null) Object.Destroy(m);
        }

        /// <summary>A new game, or the first the joiner hears of it. arrived: it is already going on.</summary>
        public void Reset(Game g, bool arrived)
        {
            NeonLook.Reset();
            foreach (var since in counts) since[0] = since[1] = 99f;
            SinceRush = SinceSudden = SinceOver = 99f;
            clock = crowd = lightning = rush = 0f;
            latest = g.Tick;
            for (int i = 0; i < 2; i++) { Bodies[i].Reset(g.Poses[i], arrived); eyes[i].Jump(arrived); slow[i] = shown[i] = 0f; }
            for (int k = 0; k < Balls; k++) { ballNow[k] = ballWas[k] = ballAt[k] = g.Balls[k].Pos; ballState[k] = g.Balls[k].State; ballLit[k] = 0f; ballThere[k] = 0f; ballSlide[k] = default; trails[k].Clear(); }
            for (int k = 0; k < bits.Length; k++) bits[k].Life = 0f;
            for (int k = 0; k < waves.Length; k++) waves[k].Life = 0f;
        }

        /// <summary>After every step of the game.</summary>
        public void Tick(Game g)
        {
            for (int i = 0; i < 2; i++) Bodies[i].Tick(g.Poses[i]);
            for (int k = 0; k < Balls; k++) { ballWas[k] = ballNow[k]; ballNow[k] = g.Balls[k].Pos; Changed(g, k); }
        }

        /// <summary>Instead of that, for whoever isn't the host: their game goes back and forth between two pictures.</summary>
        public void Follow(Game before, Game g)
        {
            for (int i = 0; i < 2; i++) Bodies[i].Follow(before.Poses[i], g.Poses[i]);
            for (int k = 0; k < Balls; k++)
            {
                ballWas[k] = before.Balls[k].State == Is.Away ? g.Balls[k].Pos : before.Balls[k].Pos; ballNow[k] = g.Balls[k].Pos;
                if (before.Tick > latest) Changed(before, k);
                if (g.Tick > latest) Changed(g, k);
            }
            latest = Mathf.Max(latest, g.Tick);
        }

        void Changed(Game g, int k)
        {
            ref var b = ref g.Balls[k];
            if (b.State != ballState[k])
            {
                // It has only just come
                if (ballState[k] == Is.Away) { ballWas[k] = b.Pos; ballThere[k] = 0f; }
                if (b.State == Is.Live) trails[k].Clear();
                ballState[k] = b.State;
            }
            if (b.State == Is.Live) trails[k].Add(b.Pos, g.Time, NeonLook.Of(b.Who));
        }

        // See Foresight.IPicture
        static Vector3 Between(Game a, Game b, int k, float t) => a.Balls[k].State == Is.Away ? b.Balls[k].Pos : Vector3.LerpUnclamped(a.Balls[k].Pos, b.Balls[k].Pos, t);
        void Foresight.IPicture<Game>.Mark(Game a, Game b, float t)
        {
            for (int i = 0; i < 2; i++) Bodies[i].Mark(a.Poses[i], b.Poses[i], t);
            for (int k = 0; k < Balls; k++) ballSlide[k].Mark(Between(a, b, k, t));
        }
        void Foresight.IPicture<Game>.Settle(Game a, Game b, float t)
        {
            for (int i = 0; i < 2; i++) Bodies[i].Settle(a.Poses[i], b.Poses[i], t);
            for (int k = 0; k < Balls; k++) ballSlide[k].Settle(Between(a, b, k, t), 3f);
        }
        void Foresight.IPicture<Game>.Fade(float left)
        {
            foreach (var b in Bodies) b.Fade(left);
            for (int k = 0; k < Balls; k++) ballSlide[k].Fade(left);
        }

        // ---------------------------------------------------------------- one picture

        /// <summary>t: how far from the last step to the next this picture is.</summary>
        public void Draw(Game g, Hands[] hands, float t, bool started, float dt)
        {
            float real = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            clock += dt;
            glow.Begin();
            foreach (var since in counts) { since[0] += real; since[1] += real; }
            SinceRush += real; SinceSudden += real; SinceOver += real;
            crowd = Mathf.MoveTowards(crowd, g.Rushed ? 0.35f : 0.12f, real * 0.35f);
            lightning = Mathf.MoveTowards(lightning, 0f, real * 2.2f);
            rush = Mathf.MoveTowards(rush, g.Rushed && !g.Over ? 1f : 0f, real * 0.8f);

            for (int i = 0; i < 2; i++)
            {
                slow[i] = Mathf.MoveTowards(slow[i], 0f, real * 2.2f);
                Bodies[i].Update(g.R[i], t, dt);
                NeonLook.Stand(i, Bodies[i].At[Stance.Hips], Bodies[i].Light);
            }
            TheBalls(g, t, dt);
            for (int i = 0; i < 2; i++)
            {
                bool mine = hands[i].Own;
                var r = g.R[i];
                eyes[i].Draw(g, Bodies, mine ? hands[i].Yaw : r.Yaw, mine ? hands[i].Pitch : r.Pitch, slow[i] > 0f ? 1f : 0f, started, dt);
                own[i].Begin();
                Aim(g, i, mine ? hands[i].Yaw : r.Yaw, mine ? hands[i].Pitch : r.Pitch, started, dt);
                own[i].End();
                Feet(g.R[i], dt);
            }
            Sparks(dt);
            NeonLook.Set(clock, crowd, lightning, rush, dt);
            glow.End();
            audio.Draw(g, this, started, dt);
        }

        // ---------------------------------------------------------------- balls

        void TheBalls(Game g, float t, float dt)
        {
            for (int k = 0; k < Balls; k++)
            {
                ref var b = ref g.Balls[k];
                bool on = b.State != Is.Away, live = b.State == Is.Live;
                if (balls[k].enabled != on) balls[k].enabled = ballsBelow[k].enabled = on;
                ballThere[k] = on ? Mathf.MoveTowards(ballThere[k], 1f, dt * 2.5f) : 0f;
                ballLit[k] = live ? 1f : Mathf.MoveTowards(ballLit[k], 0f, dt * 4f);
                Vector3 at = Vector3.LerpUnclamped(ballWas[k], ballNow[k], t) + ballSlide[k].By;
                bool held = b.State == Is.Held && b.Who >= 0;
                if (held) at = Vector3.Lerp(Bodies[b.Who].Ball, at, Mathf.Clamp01(1f - g.R[b.Who].SinceCatch / 0.12f) * 0.5f);
                ballAt[k] = at;
                var c = NeonLook.Of(b.Who);
                if (on)
                {
                    // Rolls along the floor, and spins through the air
                    Vector3 vel = b.Vel;
                    if (!held) ballTurn[k] = Quaternion.AngleAxis(Mathf.Min(vel.magnitude, 14f) / Rules.Radius * Mathf.Rad2Deg * dt, Vector3.Cross(Vector3.up, vel).normalized + new Vector3(0f, 0.001f, 0f)) * ballTurn[k];
                    else ballTurn[k] = Quaternion.Slerp(ballTurn[k], Bodies[b.Who].Turn[Stance.HandR] * Quaternion.Euler(0f, 0f, 90f), 1f - Mathf.Exp(-dt * 12f));
                    float wound = held ? g.R[b.Who].Charge : 0f, band = held ? 1f : 0.75f + 0.45f * Mathf.Sin(clock * 5f + k * 2f);
                    float grown = 1f + 0.35f * ballLit[k] * Mathf.Exp(-b.Age * 9f);
                    foreach (var r in new[] { balls[k], ballsBelow[k] })
                    {
                        r.transform.SetPositionAndRotation(at, ballTurn[k]);
                        r.transform.localScale = Vector3.one * Rules.Radius * grown;
                    }
                    block.Clear();
                    block.SetVector(team, held || live ? c : NeonLook.White);
                    block.SetVector(state, new Vector4(ballLit[k], band, ballThere[k], wound));
                    balls[k].SetPropertyBlock(block); ballsBelow[k].SetPropertyBlock(block);
                    if (live)
                    {
                        glow.Dot(at, 0.62f, c, 0.85f); glow.Dot(at, 1.5f, c, 0.16f);
                        glow.Dot(at, 0.75f, c, 0.55f, NeonGlow.Glint);
                    }
                    else if (held && wound > 0.02f)
                    {
                        // Wound up: light gathers round it
                        glow.Dot(at, 0.26f + 0.16f * wound, c, 0.42f * wound);
                        float beat = Mathf.Repeat(clock * 2.6f, 1f);
                        glow.Dot(at, Mathf.Lerp(0.62f, 0.2f, beat), c, wound * 0.8f * Mathf.Sin(beat * Mathf.PI), NeonGlow.Ring, 0f, 0.5f);
                    }
                    else if (!held)
                    {
                        // Free for the taking
                        glow.Dot(at, 0.42f, NeonLook.White, 0.22f + 0.08f * Mathf.Sin(clock * 5f + k * 2f));
                        float beat = Mathf.Repeat(clock * 0.9f + k * 0.3f, 1f);
                        if (at.y < 0.5f) glow.Flat(new Vector3(at.x, 0.012f, at.z), Vector3.up, 0.22f + 0.5f * beat, NeonLook.White, 0.40f * (1f - beat), NeonGlow.Ring, 0f, 0.6f);
                    }
                }
                NeonLook.Lamp(k, at, live ? c : held ? c : NeonLook.White, !on ? 0f : live ? 1.25f : held ? 0.06f + 0.4f * g.R[b.Who].Charge : 0.09f);
                trails[k].Draw(glow, live ? at : (Vector3?)null, Mathf.Lerp(g.Time - Rules.Frame, g.Time, t));
            }
        }

        /// <summary>The way a ball has come, corners and all.</summary>
        sealed class Trail
        {
            const int Length = 40;
            const float Lasts = 0.34f;
            readonly Vector3[] at = new Vector3[Length];
            readonly float[] when = new float[Length];
            int newest = -1, count;
            Color color;

            public void Clear() => count = 0;

            public void Add(Vector3 p, float time, Color c)
            {
                color = c;
                newest = (newest + 1) % Length; at[newest] = p; when[newest] = time; count = Mathf.Min(count + 1, Length);
            }

            public void Draw(NeonGlow glow, Vector3? head, float now)
            {
                Vector3 last = head ?? Vector3.zero;
                bool has = head.HasValue;
                float lastLeft = 1f, along = 0f;
                for (int k = 0; k < count; k++)
                {
                    int i = (newest - k + Length) % Length;
                    if (when[i] > now) continue;
                    float left = 1f - (now - when[i]) / Lasts;
                    if (left <= 0f) return;
                    left *= left;
                    if (has && (at[i] - last).sqrMagnitude > 1e-6f)
                    {
                        glow.Line(last, at[i], 0.035f + 0.115f * lastLeft, 0.035f + 0.115f * left, color, 1.25f, NeonGlow.Trail, along, lastLeft, left);
                        along += (at[i] - last).magnitude;
                    }
                    last = at[i]; lastLeft = left; has = true;
                }
            }
        }

        // ---------------------------------------------------------------- for one of them only

        /// <summary>The line a throw would take, off the first two walls, and a mark wherever it meets one.</summary>
        void Aim(Game g, int i, float yaw, float pitch, bool started, float dt)
        {
            var r = g.R[i];
            bool on = started && r.Ball >= 0 && r.Standing && !g.Over;
            shown[i] = Mathf.MoveTowards(shown[i], on ? 1f : 0f, dt * 7f);
            Vector3 from = g.Muzzle(i), way = Court.Way(i, yaw, pitch);
            Court.Path(from, way, 2, path);
            Mark[i] = path[1];
            if (shown[i] <= 0.01f) return;
            var c = Color.Lerp(NeonLook.Of(i), Color.white, 0.25f * r.Charge);
            var hand = Bodies[i].Ball;
            float bright = shown[i] * (r.Winding ? 0.55f + 0.45f * r.Charge : 0.32f), along = 0f, left = r.Winding ? Mathf.Lerp(16f, 34f, r.Charge) : 13f;
            Vector3 rival = Bodies[1 - i].Heart;
            for (int k = 0; k < path.Count - 1 && left > 0f; k++)
            {
                Vector3 a = k == 0 ? Vector3.Lerp(hand, path[0], 0.7f) : path[k], b = path[k + 1], d = b - a;
                float far = d.magnitude;
                if (far < 0.01f) continue;
                // It ends where it would hit them
                float to = Mathf.Clamp(Vector3.Dot(rival - a, d) / far, 0f, far);
                bool hits = g.R[1 - i].Standing && (a + d * (to / far) - rival).magnitude < 0.55f && to > 0.5f;
                float run = Mathf.Min(left, hits ? to : far);
                b = a + d * (run / far);
                float f0 = Mathf.Clamp01(left / 9f), f1 = Mathf.Clamp01((left - run) / 9f);
                float w = 0.020f + 0.022f * r.Charge;
                own[i].Line(a, b, k == 0 ? w * 0.4f : w, w, c, bright * 1.5f, NeonGlow.Path, along, f0, f1);
                along += run; left -= run;
                if (hits) { own[i].Dot(b, 0.62f - 0.12f * r.Charge, Color.Lerp(c, Color.white, 0.5f), bright * 1.3f, NeonGlow.Mark); return; }
                if (left > 0f) own[i].Flat(b, k < path.Count - 2 ? Out(b) : -d, 0.24f, c, bright * 1.25f * f1, NeonGlow.Mark);
            }
        }

        /// <summary>Which way the glass looks there.</summary>
        static Vector3 Out(Vector3 p)
        {
            Vector3 low = p - Court.Low, high = Court.High - p;
            float best = float.MaxValue; var way = Vector3.up;
            for (int k = 0; k < 3; k++)
            {
                if (low[k] < best) { best = low[k]; way = Vector3.zero; way[k] = 1f; }
                if (high[k] < best) { best = high[k]; way = Vector3.zero; way[k] = -1f; }
            }
            return way;
        }

        /// <summary>Planted: their feet are locked to the floor, by a ring that runs down with their balance. Hands that are ready have a shield in front.</summary>
        void Feet(Runner r, float dt)
        {
            var body = Bodies[r.Who];
            if (body.Apart || body.There < 0.9f) return;
            var c = NeonLook.Of(r.Who);
            if (r.Act == Act.Plant)
            {
                float locked = Mathf.Clamp01(r.T / 0.09f), left = 1f - r.Strain, beat = r.Wobbly ? 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(clock * 22f)) : 1f;
                var mid = r.Root + Vector3.up * 0.015f;
                glow.Flat(mid, Vector3.up, Mathf.Lerp(1.15f, 0.62f, locked), c, 1.3f * locked * beat, NeonGlow.Ring, 0f, 0.8f);
                glow.Flat(mid, Vector3.up, 0.10f + 0.50f * left, Color.Lerp(c, Color.white, 0.5f), 0.7f * locked * beat, NeonGlow.Ring, 0f, 1f);
                glow.Flat(mid, Vector3.up, 0.8f, c, 0.35f * locked, NeonGlow.Soft);
                for (int f = 0; f < 2; f++)
                {
                    var foot = body.At[f == 0 ? Stance.FootL : Stance.FootR];
                    glow.Flat(new Vector3(foot.x, 0.02f, foot.z), Vector3.up, 0.20f, Color.white, 0.75f * locked * beat, NeonGlow.Ring, 0f, 0.2f);
                }
            }
            if (r.Ready && r.SincePress < Rules.Catch + 0.02f)
            {
                float u = Mathf.Clamp01(r.SincePress / Rules.Catch);
                var way = Court.Way(r.Who, 0f, 0f);
                glow.Flat(body.Heart + way * 0.52f, way, 0.50f + 0.08f * u, c, 1.15f * Mathf.Clamp01(r.SincePress / 0.03f), NeonGlow.Shield, 0f, u);
            }
        }
    }
}
