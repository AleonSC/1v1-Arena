using System.Collections.Generic;
using Beach.Sim;
using UnityEngine;

namespace Beach
{
    /// <summary>Everything there is to see of Wish You Were Here: the beach and what is on it, the two, their tanks, and the pelican.</summary>
    public sealed class BeachView : Foresight.IPicture<Game>
    {
        /// <summary>A word over the beach. Hue: 0 paper, 1 red, 2 yellow.</summary>
        public sealed class Word { public string Text; public Vector3 At; public float T, Lasts, Size; public int Hue; }
        sealed class Drop { public Prop Prop; public Vector3 At, Vel; public float Left, Size; }

        public static readonly Color Red = new Color(0.90f, 0.18f, 0.15f), Blue = new Color(0.08f, 0.42f, 0.86f), Yellow = new Color(0.99f, 0.83f, 0.16f);

        public readonly BeachEye Eye;
        readonly BeachBody[] bodies = new BeachBody[2];
        readonly Prop[] items = new Prop[Shore.Vessels.Length], within = new Prop[Shore.Vessels.Length], water = new Prop[2], holes = new Prop[Shore.Vessels.Length];
        readonly Prop pelican, crab, duck, boat, turtle, ball, yacht;
        readonly Drop[] drops = new Drop[90];
        int nextDrop, nextSpot;

        // Where everybody is, a step ago and now
        readonly Vector2[] was = new Vector2[2], now = new Vector2[2], at = new Vector2[2];
        readonly float[] wasYaw = new float[2], nowYaw = new float[2], yaw = new float[2], level = new float[2], had = new float[2], owe = new float[2], leak = new float[Shore.Vessels.Length];
        readonly Foresight.Slip[] slide = new Foresight.Slip[2];
        readonly Vector4[] spots = new Vector4[32], rings = new Vector4[4], hues = new Vector4[4];
        public readonly List<Word> Words = new List<Word>();
        static readonly int gazeId = Shader.PropertyToID("_BeachGaze"), ringId = Shader.PropertyToID("_BeachRing"), hueId = Shader.PropertyToID("_BeachHue"), spotId = Shader.PropertyToID("_BeachSpot");
        float clock, gaze, look, nod, sure;

        /// <summary>The water in each: how high its middle is empty and full, how wide it is there from side to side, and from front to back; where from its middle (x, ahead).</summary>
        static readonly (float Low, float High, float Wide, float Deep, float Ahead)[] pools =
        {
            (0f, 0f, 0f, 0f, 0f), (0.10f, 0.30f, 0.19f, 0.19f, 0f), (0.12f, 0.27f, 0.13f, 0.15f, 0f), (0.08f, 0.33f, 0.19f, 0.19f, 0f), (0f, 0f, 0f, 0f, 0f),
            (0.10f, 0.31f, 0.13f, 0.13f, 0f), (0f, 0f, 0f, 0f, 0f), (0.08f, 0.33f, 0.21f, 0.21f, 0f), (0.10f, 0.40f, 0.33f, 0.15f, 0f), (0.40f, 0.58f, 0.24f, 0.33f, 0.22f), (0.30f, 0.57f, 0.74f, 0.34f, 0f),
        };
        const float Things = 1.1f;
        /// <summary>The floor of a tank, and how high the water is when it is full.</summary>
        const float Floor = 0.27f, Rise = 1.22f;
        static readonly Vector3 perch = new Vector3(0f, 1.87f, 5.0f);

        public BeachView(Transform parent)
        {
            var sun = Make.Sun(parent, Color.white, 1f, Quaternion.LookRotation(BeachEye.Sun).eulerAngles);
            sun.shadowStrength = 1f; sun.shadowBias = 0.02f; sun.shadowNormalBias = 0.25f;
            Eye = new BeachEye(parent);
            new Prop(parent, "Ground", false);
            new Prop(parent, "Hills", false);
            new Prop(parent, "Beach");
            new Prop(parent, "Palms", false);
            for (int p = 0; p < 2; p++)
            {
                var spot = Shore.Tanks[p];
                float ground = BeachLook.Height(spot) - 0.02f;
                new Prop(parent, p == 0 ? "Red tank" : "Blue tank").Put(spot, ground, 90f);
                water[p] = new Prop(parent, "Water");
                water[p].Marks(ground + Floor, Rise / 6f, spot.x + (p == 0 ? 0.25f : -0.25f));
                bodies[p] = new BeachBody(parent, p);
            }
            for (int i = 0; i < items.Length; i++)
            {
                items[i] = new Prop(parent, ((Kind)i).ToString());
                within[i] = new Prop(items[i].At, (Kind)i == Kind.Cooler ? "Sheet" : "Disc", false) { Shown = false };
                holes[i] = new Prop(parent, "Drop", false) { Shown = false };
                holes[i].Tint(new Color(0.10f, 0.05f, 0.12f), 1f);
            }
            pelican = new Prop(parent, "Pelican"); crab = new Prop(parent, "Crab"); duck = new Prop(parent, "Duck"); boat = new Prop(parent, "Boat"); turtle = new Prop(parent, "Turtle"); ball = new Prop(parent, "Ball"); yacht = new Prop(parent, "Yacht");
            for (int i = 0; i < drops.Length; i++) drops[i] = new Drop { Prop = new Prop(parent, "Drop") { Shown = false } };
        }

        public void Destroy() => Eye.Free();

        // ---------------------------------------------------------------- what the game says

        /// <summary>Another game, or the same one from somewhere else: nothing slides there.</summary>
        public void Reset(Game g)
        {
            for (int p = 0; p < 2; p++) { was[p] = now[p] = at[p] = g.P[p].Pos; wasYaw[p] = nowYaw[p] = yaw[p] = g.P[p].Yaw; slide[p] = default; level[p] = g.P[p].Tank; had[p] = 0f; owe[p] = 0f; bodies[p].Jump(); }
            foreach (var d in drops) { d.Left = 0f; d.Prop.Shown = false; }
            for (int i = 0; i < spots.Length; i++) spots[i] = Vector4.zero;
            Words.Clear();
            look = g.Gaze;
        }

        /// <summary>After every step of the game.</summary>
        public void Tick(Game g) { for (int p = 0; p < 2; p++) { was[p] = now[p]; now[p] = g.P[p].Pos; wasYaw[p] = nowYaw[p]; nowYaw[p] = g.P[p].Yaw; } }
        /// <summary>Instead of that, for whoever isn't the host: their game goes back and forth between two pictures.</summary>
        public void Follow(Game a, Game b) { for (int p = 0; p < 2; p++) { was[p] = a.P[p].Pos; now[p] = b.P[p].Pos; wasYaw[p] = a.P[p].Yaw; nowYaw[p] = b.P[p].Yaw; } }

        static Vector3 Between(Game a, Game b, int p, float t) => Vector2.LerpUnclamped(a.P[p].Pos, b.P[p].Pos, t);
        void Foresight.IPicture<Game>.Mark(Game a, Game b, float t) { for (int p = 0; p < 2; p++) slide[p].Mark(Between(a, b, p, t)); }
        void Foresight.IPicture<Game>.Settle(Game a, Game b, float t) { for (int p = 0; p < 2; p++) slide[p].Settle(Between(a, b, p, t), 3f); }
        void Foresight.IPicture<Game>.Fade(float left) { for (int p = 0; p < 2; p++) slide[p].Fade(left); }

        /// <summary>me: who sits at this machine, or -1 if somebody only watches.</summary>
        public void Happen(Game g, Sim.Event e, int me)
        {
            bool mine = e.Who == me || me < 0;
            float high = BeachLook.Height(e.At);
            switch (e.Kind)
            {
                case Ev.Full: if (mine) Say("full!", V(e.At, 2.6f), 0.8f, 0.9f, 0); break;
                case Ev.Pour: Say("+" + Mathf.RoundToInt(e.At.x) + " L", V(Shore.Tanks[e.Who], 2.5f), 1.4f, 1.25f, e.Who == 0 ? 1 : 3); break;
                case Ev.Hit:
                {
                    Eye.Shake(0.8f);
                    bool wet = e.N >= 0 && had[1 - e.Who] > 0.3f;
                    Say(wet ? "SPLASH!" : "THWACK!", V(e.At, 2.6f), 1f, 1.5f, 2);
                    float much = wet ? Mathf.Clamp(had[1 - e.Who] * 1.6f, 8f, 34f) : 0f;
                    for (int i = 0; i < much; i++) Throw(V(e.At, high + 1.1f), 2.6f, 2.8f, 0.05f, 0.11f);
                    if (wet) for (int i = 0; i < 4; i++) Spill(e.At + new Vector2(Random.Range(-0.7f, 0.7f), Random.Range(-0.5f, 0.5f)), Random.Range(0.25f, 0.45f));
                    break;
                }
                case Ev.Pop:
                    Say("POP!", V(e.At, 1.7f), 0.9f, 1.2f, 2);
                    for (int i = 0; i < 6; i++) Throw(V(e.At, high + 0.4f), 1.3f, 1.8f, 0.03f, 0.06f);
                    break;
                case Ev.Wake:
                    Eye.Shake(0.3f);
                    Say("WHAT?!", perch + new Vector3(0f, 1.35f, 0f), 1.4f, 1.4f, 2);
                    break;
                case Ev.Seen:
                    Eye.Shake(0.5f);
                    Say("HEY!", perch + new Vector3(0f, 1.35f, 0f), 1.4f, 1.5f, 1);
                    for (int i = 0; i < 16; i++) Throw(V(e.At, 0.9f), 1.2f, 1.4f, 0.05f, 0.10f);
                    break;
                case Ev.Brim: for (int i = 0; i < 40; i++) Throw(V(Shore.Tanks[e.Who], 1.7f), 1.8f, 4.5f, 0.05f, 0.12f); break;
            }
        }

        static Vector3 V(Vector2 p, float up) => new Vector3(p.x, up, p.y);
        void Say(string text, Vector3 where, float lasts, float size, int hue) { Words.RemoveAll(w => (w.At - where).sqrMagnitude < 0.5f); Words.Add(new Word { Text = text, At = where, Lasts = lasts, Size = size, Hue = hue }); }
        void Throw(Vector3 from, float out_, float up, float least, float most)
        {
            var d = drops[nextDrop = (nextDrop + 1) % drops.Length];
            float a = Random.value * Mathf.PI * 2f, v = out_ * Random.Range(0.2f, 1f);
            d.At = from; d.Vel = new Vector3(Mathf.Cos(a) * v, up * Random.Range(0.5f, 1.1f), Mathf.Sin(a) * v); d.Size = Random.Range(least, most); d.Left = 2f; d.Prop.Shown = true;
        }
        void Spill(Vector2 where, float wide) { if (Shore.Wet(where)) return; spots[nextSpot = (nextSpot + 1) % spots.Length] = new Vector4(where.x, where.y, wide, 1f); }

        public Vector3 Head(int p) => bodies[p].Top;
        public Vector2 Where(int p) => at[p];
        /// <summary>Over the pelican's head.</summary>
        public Vector3 Bird => perch + new Vector3(0f, 1.3f, 0f);
        public float Level(int p) => level[p];

        // ---------------------------------------------------------------- one picture

        /// <summary>t: how far from the last step to the next this picture is.</summary>
        public void Draw(Game g, int me, float t, float dt)
        {
            clock += dt;
            for (int p = 0; p < 2; p++)
            {
                bool jumps = (now[p] - was[p]).sqrMagnitude > 1f;
                at[p] = (jumps ? now[p] : Vector2.LerpUnclamped(was[p], now[p], t)) + (Vector2)slide[p].By;
                yaw[p] = Mathf.LerpAngle(wasYaw[p], nowYaw[p], t);
                bodies[p].Show(g, p, at[p], yaw[p], BeachLook.Height(at[p]), clock, !g.Over || g.Winner < 0 ? 0 : g.Winner == p ? 1 : -1, dt);
                // The tank
                level[p] = Mathf.Lerp(level[p], g.P[p].Tank, 1f - Mathf.Exp(-9f * dt));
                float high = Mathf.Max(0.001f, level[p] / Rules.Tank * Rise), low = BeachLook.Height(Shore.Tanks[p]) - 0.02f + Floor;
                water[p].Shown = level[p] > 0.4f;
                water[p].Put(new Vector3(Shore.Tanks[p].x, low, Shore.Tanks[p].y), Quaternion.identity, new Vector3(0.965f, high, 0.965f));
            }
            Goods(g, dt);
            Wet(g, dt);
            Bird_(g, dt);
            Around(dt);
            Ground(g, me, dt);
            Words.RemoveAll(w => (w.T += dt) >= w.Lasts);
            Eye.Show(clock, dt);
        }

        void Goods(Game g, float dt)
        {
            for (int i = 0; i < items.Length; i++)
            {
                ref var it = ref g.Items[i];
                if (it.By >= 0) items[i].Put(bodies[it.By].LoadAt, bodies[it.By].LoadTurn, Things);
                else items[i].Put(it.Pos, BeachLook.Height(it.Pos) - 0.01f, it.Yaw, Things);
                Hole(g, i, dt);
                var pool = pools[i];
                float full = it.Water / Shore.Vessels[i].Litres;
                within[i].Shown = pool.Wide > 0f && full > 0.03f;
                if (!within[i].Shown) continue;
                // It stays level, more or less, whatever is done with the thing
                float k = 0.75f + 0.25f * full;
                within[i].Put(new Vector3(0f, Mathf.Lerp(pool.Low, pool.High, full), pool.Ahead), Quaternion.identity, new Vector3(pool.Wide * k, 1f, pool.Deep * k));
            }
        }

        /// <summary>A dark hole in its side, always the one you see, and what comes out of it.</summary>
        void Hole(Game g, int i, float dt)
        {
            ref var it = ref g.Items[i];
            holes[i].Shown = it.Holed;
            if (!it.Holed) return;
            var grip = BeachBody.Grips[i];
            Vector3 foot = items[i].At.localPosition; var turn = items[i].At.localRotation;
            // Where a line to the camera leaves the thing: about an ellipse
            var way = Quaternion.Inverse(turn) * Vector3.back;
            way.y = 0f;
            way = way.sqrMagnitude > 0.01f ? way.normalized : Vector3.back;
            var spot = punctures[i];
            float round = 1f / Mathf.Sqrt(way.x * way.x / (spot.x * spot.x) + way.z * way.z / (spot.z * spot.z));
            var side = turn * way;
            var at = foot + turn * (new Vector3(way.x * round, spot.y, way.z * round + spot.w) * Things);
            holes[i].Put(at, Quaternion.LookRotation(side), new Vector3(0.075f, 0.075f, 0.02f));
            if (it.Water < 0.1f) { leak[i] = 0f; return; }
            leak[i] += dt * (8f + 1.2f * it.Water);
            while (leak[i] > 1f)
            {
                leak[i] -= 1f;
                Throw(at, 0.10f, 0.25f, 0.045f, 0.075f);
                drops[nextDrop].Vel += side * 1.1f;
                if (Random.value < 0.2f) Spill(new Vector2(at.x, at.z) + new Vector2(side.x, side.z) * 0.25f, Random.Range(0.10f, 0.20f));
            }
        }

        /// <summary>Where a hole goes: how wide the thing is there to the side (x) and ahead (z), how high (y), and where its middle is (w, ahead).</summary>
        static readonly Vector4[] punctures =
        {
            new Vector4(0.16f, 0.14f, 0.16f), new Vector4(0.18f, 0.17f, 0.18f), new Vector4(0.17f, 0.15f, 0.17f), new Vector4(0.18f, 0.18f, 0.18f), new Vector4(0.17f, 0.15f, 0.17f), new Vector4(0.19f, 0.17f, 0.19f),
            new Vector4(0.22f, 0.15f, 0.15f), new Vector4(0.25f, 0.18f, 0.25f), new Vector4(0.40f, 0.22f, 0.24f), new Vector4(0.30f, 0.45f, 0.42f, 0.22f), new Vector4(0.80f, 0.35f, 0.40f),
        };

        /// <summary>What splashes, and what is spilt.</summary>
        void Wet(Game g, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                var me = g.P[p];
                float holds = me.Holds >= 0 ? g.Items[me.Holds].Water : 0f, lost = had[p] - holds;
                had[p] = holds;
                var mid = bodies[p].LoadAt + bodies[p].LoadTurn * new Vector3(0f, 0.35f, 0f);
                bool shallow = Shore.Wet(at[p]);
                if (me.Fills) { if ((owe[p] += dt * 22f) > 1f) { owe[p] = 0f; Throw(new Vector3(mid.x, 0.05f, mid.z), 1.1f, 2.0f, 0.03f, 0.07f); } }
                else if (me.Pours)
                {
                    // Over the rim
                    var tank = Shore.Tanks[p];
                    owe[p] += dt * 60f;
                    while (owe[p] > 1f)
                    {
                        owe[p] -= 1f;
                        Throw(mid, 0.12f, 0.2f, 0.06f, 0.10f);
                        var d = drops[nextDrop];
                        var way = new Vector3(tank.x, 0f, tank.y) - new Vector3(mid.x, 0f, mid.z);
                        d.Vel += way.normalized * 1.3f; d.Left = 0.42f;
                    }
                }
                else if (lost > 0f && lost < 1f && me.Act == Act.Free)
                {
                    owe[p] += lost * 7f;
                    while (owe[p] > 1f)
                    {
                        owe[p] -= 1f;
                        Throw(mid + new Vector3(Random.Range(-0.15f, 0.15f), 0f, Random.Range(-0.15f, 0.15f)), 0.7f, 1.7f, 0.035f, 0.075f);
                        if (Random.value < 0.5f) Spill(at[p] + new Vector2(Random.Range(-0.25f, 0.25f), Random.Range(-0.2f, 0.2f)), Random.Range(0.10f, 0.22f));
                    }
                }
                if (shallow && bodies[p].Stepped) for (int i = 0; i < 4; i++) Throw(V(at[p], 0.04f), 1.2f, 1.6f, 0.03f, 0.07f);
            }
            foreach (var d in drops)
            {
                if (d.Left <= 0f) continue;
                d.Left -= dt;
                d.Vel.y -= 10f * dt;
                d.At += d.Vel * dt;
                float ground = Mathf.Max(0f, BeachLook.Height(new Vector2(d.At.x, d.At.z)));
                if (d.Left <= 0f || d.At.y < ground) { d.Left = 0f; d.Prop.Shown = false; continue; }
                d.Prop.Put(d.At, d.Vel.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d.Vel) : Quaternion.identity, new Vector3(d.Size, d.Size, d.Size * (1f + 0.12f * d.Vel.magnitude)) * 0.5f);
            }
            for (int i = 0; i < spots.Length; i++) spots[i].w = Mathf.Max(0f, spots[i].w - dt / 9f);
        }

        void Bird_(Game g, float dt)
        {
            bool dozes = g.Dozes || g.Over;
            float to = g.Gaze;
            look = Mathf.Lerp(look, to, 1f - Mathf.Exp(-25f * dt));
            gaze = Mathf.MoveTowards(gaze, dozes ? 0f : 1f, dt * 3f);
            nod = Mathf.MoveTowards(nod, dozes ? 1f : 0f, dt * 2.5f);
            float eyes = 0f;
            for (int p = 0; p < 2; p++) if (g.Watched(p)) eyes = Mathf.Max(eyes, g.P[p].Seen);
            sure = Mathf.MoveTowards(sure, eyes, dt * 6f);
            bool shouts = g.P[0].Act == Act.Told || g.P[1].Act == Act.Told || g.Woke > Rules.WokeFor - 0.8f;
            float way = Mathf.Atan2(look, 0.9f) * Mathf.Rad2Deg + 180f; // the model looks this way
            pelican.Put(perch + Vector3.up * (shouts ? 0.12f * Mathf.Abs(Mathf.Sin(clock * 16f)) : 0f), Quaternion.Euler(-24f * nod - 1.5f * nod * Mathf.Sin(clock * 2f) + (shouts ? 12f : 0f), way, 0f), 1.15f);
            Shader.SetGlobalVector(gazeId, new Vector4(look, Rules.GazeHalf, gaze, sure));
        }

        /// <summary>Whatever is only there to be looked at.</summary>
        void Around(float dt)
        {
            float t = clock;
            float Bob(float k) => 0.05f * Mathf.Sin(t * 1.1f + k);
            duck.Put(new Vector3(3.3f + 0.2f * Mathf.Sin(t * 0.2f), Bob(0f) - 0.04f, 8.3f), Quaternion.Euler(4f * Mathf.Sin(t), 200f + 14f * Mathf.Sin(t * 0.3f), 5f * Mathf.Sin(t * 0.9f)));
            boat.Put(new Vector3(7.2f, Bob(1f) * 0.8f - 0.05f, 11.5f), Quaternion.Euler(1.5f * Mathf.Sin(t * 0.7f), 14f, 3f * Mathf.Sin(t * 0.8f)));
            turtle.Put(new Vector3(-4.6f + 0.5f * Mathf.Sin(t * 0.08f), Bob(2f) - 0.12f, 9.3f), Quaternion.Euler(-6f, 100f + 20f * Mathf.Cos(t * 0.08f), 0f), 1.1f);
            ball.Put(new Vector3(-2.2f, 0.24f + Bob(3f), 8.0f), Quaternion.Euler(t * 9f, t * 4f, 0f));
            yacht.Put(new Vector3(-10.5f + Mathf.Repeat(t * 0.05f, 6f), Bob(4f) * 1.4f - 0.1f, 25f), Quaternion.Euler(0f, 80f, 4f * Mathf.Sin(t * 0.8f)), 2.6f);
            // Sideways, of course
            float walk = Mathf.PingPong(t * 0.35f, 4f), wait = Mathf.Repeat(t * 0.35f, 4f) < 3.4f ? 1f : 0f;
            crab.Put(new Vector3(-3.6f + Mathf.Min(walk, 3.4f), BeachLook.Height(new Vector2(-2f, -3.5f)) + 0.03f * Mathf.Abs(Mathf.Sin(t * 14f)) * wait, -3.55f), Quaternion.Euler(0f, 180f, 3f * Mathf.Sin(t * 14f) * wait), 0.8f);
        }

        void Ground(Game g, int me, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                rings[p] = new Vector4(at[p].x, at[p].y, 0.62f, 1f);
                hues[p] = p == 0 ? Red : Blue;
            }
            // What would be picked up
            int near = me >= 0 && !g.Over && g.P[me].Act == Act.Free && !g.CanPour(me) && !g.CanWake(me) && !Shore.Wet(g.P[me].Pos) ? g.Nearest(me) : -1;
            rings[2] = near < 0 ? Vector4.zero : new Vector4(g.Items[near].Pos.x, g.Items[near].Pos.y, BeachBody.Grips[near].How == BeachBody.Hold.Pushed ? 0.95f : 0.50f, 1f);
            // Where to go with what they have
            bool home = me >= 0 && !g.Over && g.Fullness(me) > 0.3f && !g.AtTank(me) && !Shore.Wet(g.P[me].Pos);
            rings[3] = home ? new Vector4(Shore.Tanks[me].x, Shore.Tanks[me].y, 1.42f + 0.05f * Mathf.Sin(clock * 5f), 1f) : Vector4.zero;
            hues[2] = hues[3] = Yellow;
            Shader.SetGlobalVectorArray(ringId, rings);
            Shader.SetGlobalVectorArray(hueId, hues);
            Shader.SetGlobalVectorArray(spotId, spots);
        }
    }
}
