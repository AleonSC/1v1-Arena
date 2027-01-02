using System.Collections.Generic;
using Rc.Sim;
using UnityEngine;

namespace Rc
{
    using Model = Sim.Model; // the arena has another one

    /// <summary>Everything there is to see of Short Circuit: the workbench with the three cars, then the place they race in, and the remote in your hands.</summary>
    public sealed class RcView : Foresight.IPicture<Game>
    {
        /// <summary>A word over the track.</summary>
        public sealed class Word { public string Text; public Vector3 At; public float T, Lasts, Size; public int Who; }

        public static readonly Color[] Paint = { new Color(0.92f, 0.12f, 0.10f), new Color(0.05f, 0.36f, 0.92f) };
        /// <summary>Where the cars stand on the workbench, and how high.</summary>
        static readonly float[] stands = { -2.2f, 0f, 2.2f };
        const float Stand = 0.10f, OnStand = 1.18f;

        public readonly RcEye Eye;
        public readonly List<Word> Words = new List<Word>();
        readonly Place place;
        readonly Scene there;
        readonly Prop set, bench;
        readonly RcCar[] cars = new RcCar[2], shelf = new RcCar[3];
        readonly Prop[] rings = new Prop[3], batteries;
        readonly Prop cat, ball, remote;
        readonly Prop[] sticks = new Prop[2], bars = new Prop[5];
        readonly RcMarks marks;
        readonly Transform hands;
        const float Held = 12.8f; // how far away they are
        readonly Vector4[] under = new Vector4[4], underSize = new Vector4[4];
        static readonly int underId = Shader.PropertyToID("_RcUnder"), underSizeId = Shader.PropertyToID("_RcUnderSize");

        // Where everything is, a step ago and now
        struct Spot { public Vector2 Pos; public float Yaw, High; }
        readonly Spot[] was = new Spot[2], now = new Spot[2];
        readonly Vector2[] at = new Vector2[2];
        readonly float[] yaw = new float[2], owe = new float[2];
        Vector2 ballWas, ballNow, ballAt;
        Quaternion rolled = Quaternion.identity;
        readonly Foresight.Slip[] slide = new Foresight.Slip[3];
        readonly Foresight.Spin[] spin = new Foresight.Spin[2];
        readonly float[] back;
        float clock, dark = 1f, tiltX, tiltY;
        bool racing;

        public RcView(Transform parent, Place where)
        {
            place = where; there = Scene.Of(where);
            Eye = new RcEye(parent);
            Prop Set(Scene s) { var m = new Material(RcLook.Get("RcSet")) { name = "Rc " + s.Name }; m.SetTexture("_Plate", RcLook.Picture(s.Name)); return new Prop(parent, "set" + s.Name, false, m); }
            set = Set(there); bench = Set(Scene.All[Scene.Bench]);
            for (int i = 0; i < 3; i++) { shelf[i] = new RcCar(parent); rings[i] = new Prop(parent, "ring", false); rings[i].Put(new Vector3(stands[i], 0f, 0f), Quaternion.identity); }
            for (int p = 0; p < 2; p++) cars[p] = new RcCar(parent);
            var track = Track.Of((int)where);
            batteries = new Prop[track.Batteries.Length]; back = new float[batteries.Length];
            for (int i = 0; i < batteries.Length; i++) batteries[i] = new Prop(parent, "battery");
            cat = new Prop(parent, "sit0") { Shown = track.HasCat };
            ball = new Prop(parent, "ball") { Shown = track.HasBall };
            marks = new RcMarks(parent);
            hands = new GameObject("Hands").transform;
            hands.SetParent(Eye.World.transform, false);
            hands.localRotation = Quaternion.Euler(-62f, 0f, 0f) * Quaternion.Euler(0f, 7f, 0f);
            hands.localScale = Vector3.one * 1.5f;
            remote = new Prop(hands, "remote", false); remote.Held();
            for (int i = 0; i < 2; i++) { sticks[i] = new Prop(hands, "stick", false); sticks[i].Held(); }
            for (int i = 0; i < 5; i++) { bars[i] = new Prop(hands, "bar", false); bars[i].Held(); bars[i].Put(new Vector3(-0.12f + 0.06f * i, 0.139f, 0.115f), Quaternion.identity, new Vector3(0.045f, 0.004f, 0.11f)); }
        }

        public void Destroy() => marks.Destroy();

        // ---------------------------------------------------------------- what the game says

        static Spot Of(Car c) => new Spot { Pos = c.Pos, Yaw = c.Yaw, High = c.High };

        /// <summary>Another game, or the same one from somewhere else: nothing slides there.</summary>
        public void Reset(Game g)
        {
            for (int p = 0; p < 2; p++) { was[p] = now[p] = Of(g.Cars[p]); slide[p] = default; spin[p] = default; cars[p].Jump(); }
            ballWas = ballNow = ballAt = g.Ball; slide[2] = default;
            marks.Clear(); Words.Clear();
            for (int i = 0; i < back.Length; i++) back[i] = 1f;
            racing = g.Phase != Phase.Pick;
            dark = 1f;
        }

        /// <summary>After every step of the game.</summary>
        public void Tick(Game g) { for (int p = 0; p < 2; p++) { was[p] = now[p]; now[p] = Of(g.Cars[p]); } ballWas = ballNow; ballNow = g.Ball; }
        /// <summary>Instead of that, for whoever isn't the host: their game goes back and forth between two pictures.</summary>
        public void Follow(Game a, Game b) { for (int p = 0; p < 2; p++) { was[p] = Of(a.Cars[p]); now[p] = Of(b.Cars[p]); } ballWas = a.Ball; ballNow = b.Ball; }

        static Vector3 Between(Game a, Game b, int p, float t) => p == 2 ? Vector2.LerpUnclamped(a.Ball, b.Ball, t) : Far(Of(a.Cars[p]), Of(b.Cars[p])) ? b.Cars[p].Pos : Vector2.LerpUnclamped(a.Cars[p].Pos, b.Cars[p].Pos, t);
        static Quaternion Turned(Game a, Game b, int p, float t) => Quaternion.Euler(0f, -Mathf.LerpAngle(a.Cars[p].Yaw, b.Cars[p].Yaw, t), 0f);
        /// <summary>It didn't drive there.</summary>
        static bool Far(Spot a, Spot b) => (a.Pos - b.Pos).sqrMagnitude > 0.5f;
        void Foresight.IPicture<Game>.Mark(Game a, Game b, float t) { for (int p = 0; p < 3; p++) slide[p].Mark(Between(a, b, p, t)); for (int p = 0; p < 2; p++) spin[p].Mark(Turned(a, b, p, t)); }
        void Foresight.IPicture<Game>.Settle(Game a, Game b, float t) { for (int p = 0; p < 3; p++) slide[p].Settle(Between(a, b, p, t), 2f); for (int p = 0; p < 2; p++) spin[p].Settle(Turned(a, b, p, t)); }
        void Foresight.IPicture<Game>.Fade(float left) { for (int p = 0; p < 3; p++) slide[p].Fade(left); for (int p = 0; p < 2; p++) spin[p].Fade(left); }

        Vector3 V(Vector2 p, float up) => new Vector3(p.x, RcLook.Height(place, p) + up, p.y);
        static Color Thin(Color c, float a) => new Color(c.r, c.g, c.b, a);
        void Say(string text, Vector3 where, int who, float size = 1f, float lasts = 0.9f) { Words.RemoveAll(w => (w.At - where).sqrMagnitude < 0.6f); Words.Add(new Word { Text = text, At = where, Lasts = lasts, Size = size, Who = who }); }

        void Burst(Vector3 from, int many, float fast, float size, Color c, float up = 0.8f)
        {
            for (int i = 0; i < many; i++) { float a = Random.value * Mathf.PI * 2f, v = fast * Random.Range(0.4f, 1f); marks.Throw(from, new Vector3(Mathf.Cos(a) * v, up * Random.Range(0.3f, 1f), Mathf.Sin(a) * v), size * Random.Range(0.6f, 1.2f), Random.Range(0.45f, 0.9f), c); }
        }

        /// <summary>me: who sits here, or -1.</summary>
        public void Happen(Game g, Sim.Event e, int me)
        {
            bool mine = e.Who == me || me < 0;
            var dust = Thin(there.Dust, 0.42f);
            switch (e.Kind)
            {
                case Ev.Battery: Burst(V(e.At, 0.3f), 7, 1.1f, 0.13f, new Color(1f, 0.86f, 0.25f, 0.75f)); if (mine) Say("+boost", V(e.At, 0.7f), e.Who, 0.9f); break;
                case Ev.Land: cars[e.Who].Land(1f); Burst(V(e.At, 0.05f), 9, 1.7f, 0.22f, dust, 0.4f); break;
                case Ev.Jump: Burst(V(e.At, 0.2f), 4, 0.9f, 0.18f, dust, 0.4f); break;
                case Ev.Bump:
                    if (e.N >= 1) { Eye.Shake(0.35f + 0.2f * e.N); Say(e.N > 1 ? "CRUNCH!" : "bump!", V(e.At, 0.8f), 2, 0.9f + 0.25f * e.N); }
                    cars[0].Hit(0.5f + e.N * 0.5f); cars[1].Hit(0.5f + e.N * 0.5f);
                    Burst(V(e.At, 0.25f), 4 + 3 * e.N, 1.6f, 0.13f, new Color(1f, 0.93f, 0.75f, 0.7f));
                    break;
                case Ev.Thud: cars[e.Who].Hit(1f); Burst(V(e.At, 0.1f), 5, 1.1f, 0.18f, dust, 0.4f); break;
                case Ev.Kick: cars[e.Who].Hit(0.4f); break;
                case Ev.Cat: Eye.Shake(0.7f); Say("MROW!", V(e.At, 1.3f), 2, 1.5f, 1.2f); cars[e.Who].Hit(1.4f); Burst(V(e.At, 0.4f), 10, 1.8f, 0.15f, new Color(0.95f, 0.62f, 0.30f, 0.7f)); break;
                case Ev.Splash: Burst(V(e.At, 0.05f), 13, 1.8f, 0.14f, new Color(0.22f, 0.13f, 0.08f, 0.85f), 1.8f); break;
                case Ev.Lost: Burst(V(e.At, 0.2f), 8, 1.2f, 0.25f, dust); Say("oops", V(e.At, 0.9f), e.Who, 1.1f, 1.1f); break;
                case Ev.Finish: if (g.Winner >= 0) Burst(V(g.Cars[g.Winner].Pos, 0.5f), 30, 3.4f, 0.16f, Thin(Color.Lerp(Paint[g.Winner], Color.white, 0.25f), 0.9f), 3f); break;
            }
        }

        /// <summary>Over a car, for whatever the HUD has to say there.</summary>
        public Vector3 Head(int p) => V(at[p], Mathf.LerpUnclamped(was[p].High, now[p].High, 1f) + 0.62f);
        public Vector2 Where(int p) => racing ? at[p] : Vector2.zero;
        /// <summary>Over a stand, and below it.</summary>
        public Vector3 Shelf(int k, bool above) => above ? new Vector3(stands[k], k == 1 ? 1.12f : 0.92f, 0f) : new Vector3(stands[k], 0f, -1.1f);
        /// <summary>From the left edge of the HUD to that of the remote.</summary>
        public float HandsLeft => Eye.Spot(hands.TransformPoint(new Vector3(-0.86f, 0f, 0f))).x;
        /// <summary>The track is on the screen rather than the workbench.</summary>
        public bool Racing => racing;
        /// <summary>0: black.</summary>
        public float There => dark;

        // ---------------------------------------------------------------- one picture

        /// <summary>t: how far from the last step to the next this picture is.</summary>
        public void Draw(Game g, int me, float t, float dt)
        {
            clock += dt;
            float real = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            bool wants = g.Phase != Phase.Pick;
            // Black for a moment between the workbench and the track
            if (wants != racing) { dark = Mathf.MoveTowards(dark, 0f, real * 4.5f); if (dark <= 0f) racing = wants; }
            else dark = Mathf.MoveTowards(dark, 1f, real * 3f);
            set.Shown = racing; bench.Shown = !racing;
            for (int i = 0; i < 3; i++) { shelf[i].Shown = !racing; rings[i].Shown = !racing; }
            for (int p = 0; p < 2; p++) cars[p].Shown = racing;
            marks.Shown = racing;
            Eye.Go(racing ? there : Scene.All[Scene.Bench]);
            Eye.Show(clock, dt, dark);
            Shader.SetGlobalTexture("_RcSunny", racing ? RcLook.Sunny(place) : Texture2D.whiteTexture);
            for (int k = 0; k < 4; k++) underSize[k] = Vector4.zero;
            if (racing) { Race(g, me, t, dt); Hands(g, me, dt); } else { Bench(g, me, dt); }
            Things(racing, me);
            Shader.SetGlobalVectorArray(underId, under);
            Shader.SetGlobalVectorArray(underSizeId, underSize);
            for (int i = Words.Count - 1; i >= 0; i--) if ((Words[i].T += dt) > Words[i].Lasts) Words.RemoveAt(i);
            marks.Show(Eye.World.transform, dt);
        }

        void Things(bool on, int me)
        {
            foreach (var b in batteries) if (!on) b.Shown = false;
            if (!on) { cat.Shown = ball.Shown = false; }
            bool held = on && me >= 0;
            remote.Shown = held;
            foreach (var s in sticks) s.Shown = held;
            foreach (var b in bars) b.Shown = held;
        }

        /// <summary>Three stands. The car somebody looks at has their colour, and so has the light under it.</summary>
        void Bench(Game g, int me, float dt)
        {
            int mine = Mathf.Max(0, me);
            for (int k = 0; k < 3; k++)
            {
                bool my = (int)g.Cars[mine].Model == k, his = (int)g.Cars[1 - mine].Model == k;
                int who = my || !his ? mine : 1 - mine;
                shelf[k].Look((Model)k, who);
                bool some = my || his;
                float bounce = some && g.Cars[who].Ready ? 0.05f * Mathf.Abs(Mathf.Sin(clock * 7f)) : 0f;
                shelf[k].Pose(new Vector3(stands[k], Stand + bounce, 0f), -128f + 30f * Mathf.Sin(clock * 0.5f + k * 1.7f) + (some ? 16f * Mathf.Sin(clock * 0.9f) : 0f), OnStand, 14f * Mathf.Sin(clock * 0.8f + k));
                var c = Color.Lerp(Paint[who], Color.white, 0.12f);
                rings[k].Tint(some ? c : new Color(0.32f, 0.33f, 0.37f), 1f);
                { float a = 232f * Mathf.Deg2Rad; under[k] = new Vector4(stands[k], 0f, Mathf.Cos(a), Mathf.Sin(a)); underSize[k] = new Vector4(0.62f, 0.38f, 0.55f, 0f); }
            }
        }

        void Race(Game g, int me, float t, float dt)
        {
            var track = g.Track;
            for (int p = 0; p < 2; p++)
            {
                var c = g.Cars[p];
                if (Far(was[p], now[p])) { was[p] = now[p]; cars[p].Jump(); }
                at[p] = Vector2.LerpUnclamped(was[p].Pos, now[p].Pos, t) + (Vector2)slide[p].By;
                var turn = spin[p].By * Quaternion.Euler(0f, -Mathf.LerpAngle(was[p].Yaw, now[p].Yaw, t), 0f);
                var way = turn * Vector3.right;
                yaw[p] = Mathf.Atan2(way.z, way.x) * Mathf.Rad2Deg;
                float high = Mathf.LerpUnclamped(was[p].High, now[p].High, t);
                bool fetched = c.Act == Act.Fetched, there_ = !fetched || c.T > 0.35f;
                if (fetched) { float u = Mathf.Clamp01((c.T - 0.35f) / (Rules.FetchFor - 0.35f)); high += 1.7f * (1f - u) * (1f - u); } // somebody lets it down
                Vector2 ahead = new Vector2(way.x, way.z), left = new Vector2(-ahead.y, ahead.x);
                float on = Vector2.Dot(c.Vel, ahead), across = Vector2.Dot(c.Vel, left);
                cars[p].Look(c.Model, p);
                cars[p].Shown = there_;
                cars[p].Drive(place, at[p], high, yaw[p], c.Wheel, on, across, c.Flies || fetched, fetched ? 0f : c.Up, dt);
                float off = Mathf.Max(0f, high - track.Height(at[p], ahead, out _));
                under[p] = new Vector4(at[p].x, at[p].y, ahead.x, ahead.y);
                underSize[p] = new Vector4(0.52f, 0.31f, there_ ? 0.62f * Mathf.Clamp01(1f - off * 1.6f) : 0f, 0f);
                Leave(g, p, c, ahead, on, across, dt);
            }
            for (int i = 0; i < batteries.Length; i++)
            {
                bool on = g.Gone[i] <= 0f;
                back[i] = Mathf.MoveTowards(back[i], on ? 1f : 0f, dt * (on ? 3f : 9f));
                batteries[i].Shown = back[i] > 0.02f;
                var p = track.At(track.Batteries[i].x, track.Batteries[i].y);
                float s = back[i] * (1f + 0.5f * Mathf.Sin(back[i] * Mathf.PI) * (on ? 1f : 0f));
                batteries[i].Put(V(p, 0.50f + 0.05f * Mathf.Sin(clock * 3f + i)), Quaternion.Euler(18f, clock * 130f + i * 80f, 0f), s * 0.98f);
                if (back[i] > 0.02f) marks.Ring(V(p, place == Place.Dirt ? 0.13f : 0.03f), 0.36f * s + 0.03f * Mathf.Sin(clock * 5f), new Color(1f, 0.85f, 0.25f, 0.75f));
            }
            if (track.HasCat) Cat(g);
            if (track.HasBall)
            {
                var to = Vector2.LerpUnclamped(ballWas, ballNow, t) + (Vector2)slide[2].By;
                var gone = to - ballAt;
                if (gone.sqrMagnitude > 1e-8f && gone.sqrMagnitude < 1f) rolled = Quaternion.AngleAxis(gone.magnitude / Rules.BallWide * Mathf.Rad2Deg, new Vector3(gone.y, 0f, -gone.x).normalized) * rolled;
                ballAt = to;
                ball.Shown = true;
                ball.Put(V(to, Rules.BallWide - 0.02f), rolled);
                under[3] = new Vector4(to.x, to.y, 1f, 0f); underSize[3] = new Vector4(0.30f, 0.30f, 0.6f, 0f);
            }
        }

        void Cat(Game g)
        {
            g.Cat.At(g.Time, out var where, out var way, out float does);
            cat.Shown = true;
            float look = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            if (does >= 1f)
            {
                float gone = (does - 1f) * (g.Track.CatTo - g.Track.CatFrom).magnitude;
                cat.Model = Steps[(int)(gone / 0.66f * 10f) % 10];
            }
            else cat.Model = does > 0f || Mathf.Repeat(clock * 0.23f, 1f) < 0.5f ? "sit0" : "sit1";
            cat.Put(V(where, 0f), Quaternion.Euler(0f, -look, 0f), does > 0f && does < 1f ? 1f + 0.05f * Mathf.Abs(Mathf.Sin(clock * 9f)) : 1f);
            under[2] = new Vector4(where.x, where.y, way.x, way.y); underSize[2] = new Vector4(0.62f, 0.26f, 0.5f, 0f);
        }
        static readonly string[] Steps = { "cat0", "cat1", "cat2", "cat3", "cat4", "cat5", "cat6", "cat7", "cat8", "cat9" };

        /// <summary>Tracks and dust.</summary>
        void Leave(Game g, int p, Car c, Vector2 ahead, float on, float across, float dt)
        {
            bool down = !c.Flies && c.Act != Act.Fetched, off = !g.OnTrack(c), mud = g.Track.InMud(c.Pos), slides = down && (c.Slides || Mathf.Abs(across) > 1.1f || c.Held.Brake > 0.5f && on > 2f);
            bool line = down && (slides || place == Place.Dirt && !off && on > 0.5f || place == Place.Rug && on > 0.5f);
            // On the pavement the chalk of the lines sticks to them, in their own colour a little
            var hue = place == Place.Chalk ? Color.Lerp(there.Track, Paint[p], 0.45f) : there.Track;
            float much = place == Place.Chalk ? 0.42f : slides ? 0.40f : place == Place.Dirt ? 0.20f : 0.13f;
            for (int s = 0; s < 2; s++)
            {
                var where = cars[p].Rear(s);
                float high = g.Track.Height(where, ahead, out _);
                marks.Draw(p * 2 + s, line && high < 0.02f, V(where, 0.045f), new Vector3(ahead.x, 0f, ahead.y), c.Model == Model.Truck ? 0.085f : 0.06f, Thin(hue, much));
            }
            if (!down || dt <= 0f || g.Over && on < 1f) return;
            float rate = c.Fast ? 34f : slides ? 36f : off ? 16f * Mathf.Clamp01(on / 3f) : place == Place.Dirt ? 13f * Mathf.Clamp01(on / 4f) : 0f;
            owe[p] += rate * dt;
            while (owe[p] >= 1f)
            {
                owe[p] -= 1f;
                var where = cars[p].Rear(Random.Range(0, 2));
                var push = -ahead * (0.5f + 0.18f * on) + new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(-0.3f, 0.3f));
                var col = mud ? new Color(0.24f, 0.14f, 0.09f, 0.7f) : c.Fast && Random.value < 0.6f ? new Color(1f, Random.Range(0.55f, 0.85f), 0.18f, 0.85f) : place == Place.Chalk ? Thin(Color.Lerp(there.Dust, Paint[p], 0.5f), 0.36f) : Thin(there.Dust, place == Place.Dirt ? 0.40f : 0.20f);
                marks.Throw(V(where, 0.09f), new Vector3(push.x, Random.Range(0.15f, 0.5f), push.y), (c.Fast ? 0.15f : 0.24f) * Random.Range(0.7f, 1.3f), Random.Range(0.4f, 0.95f), col);
            }
        }

        /// <summary>The remote: its sticks do what yours do, and its little screen says how much boost there is.</summary>
        void Hands(Game g, int me, float dt)
        {
            if (me < 0) return;
            var c = g.Cars[me];
            hands.localPosition = new Vector3(Eye.Half.x * Held - 1.38f, 0.02f - Eye.Half.y * Held, Held); // in the corner
            float k = 1f - Mathf.Exp(-22f * dt);
            tiltX = Mathf.Lerp(tiltX, c.Held.Steer * 26f, k);
            tiltY = Mathf.Lerp(tiltY, (c.Held.Gas - c.Held.Brake) * 24f, k);
            sticks[0].Put(new Vector3(-0.44f, 0.12f, 0.10f), Quaternion.Euler(tiltY, 0f, 0f));
            sticks[1].Put(new Vector3(0.44f, 0.12f, 0.10f), Quaternion.Euler(0f, 0f, -tiltX));
            for (int i = 0; i < 5; i++)
            {
                float full = Mathf.Clamp01(c.Boost * 5f - i);
                bool on = full > 0.05f && !(c.Fast && Mathf.Repeat(clock * 9f, 1f) < 0.35f && full < 1f);
                bars[i].Tint(on ? new Color(0.07f, 0.13f, 0.07f) : new Color(0.56f, 0.74f, 0.47f), 1f);
                float high = on ? Mathf.Lerp(0.02f, 0.11f, full) : 0.11f;
                bars[i].Put(new Vector3(-0.12f + 0.06f * i, 0.139f, 0.115f - (0.11f - high) * 0.5f), Quaternion.identity, new Vector3(0.045f, 0.004f, high));
            }
        }
    }
}
