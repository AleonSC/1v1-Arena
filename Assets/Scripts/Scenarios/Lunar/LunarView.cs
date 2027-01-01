using System.Collections.Generic;
using Lunar.Sim;
using UnityEngine;

namespace Lunar
{
    /// <summary>Everything there is to see of Moon Race: the sheet and what lies on it, the room round it, the two with their landers, and the hoops they have to get back to.</summary>
    public sealed class LunarView : Foresight.IPicture<Game>
    {
        /// <summary>A word over the moon. Hue: 0 ink, 1 red, 2 blue, 3 green.</summary>
        public sealed class Word { public string Text; public Vector3 At; public float T, Lasts, Size; public int Hue; }
        sealed class Puff { public Prop Prop; public Vector3 At, Vel; public Quaternion Turn; public float T, Lasts, Size; }
        sealed class Bit { public Prop Prop; public Vector3 At, Vel, Spin; public Quaternion Turn; public float Left, Size; }
        struct Spot { public Vector3 Pos; public Vector2 Lean; public float Yaw; public Stage Stage; }

        public static readonly Color Red = new Color(0.88f, 0.22f, 0.17f), Blue = new Color(0.17f, 0.49f, 0.88f);

        public readonly LunarEye Eye;
        readonly LunarBody[] kids = new LunarBody[2];
        readonly Prop[] upper = new Prop[2], lower = new Prop[2], patchUp = new Prop[2], patchLow = new Prop[2], flame = new Prop[2], flags = new Prop[2], hoops = new Prop[2];
        readonly Prop[] samples = new Prop[Luna.Samples], rings = new Prop[Luna.Samples];
        readonly Puff[] puffs = new Puff[64];
        readonly Bit[] bits = new Bit[110];
        int nextPuff, nextBit;

        // Where everybody is, a step ago and now
        readonly Spot[] was = new Spot[2], now = new Spot[2];
        readonly Vector3[] at = new Vector3[2], middle = new Vector3[2];
        readonly Vector2[] lean = new Vector2[2];
        readonly float[] yaw = new float[2], burn = new float[2], owe = new float[2], sink = new float[2], sinkBy = new float[2], fall = new float[2], show = new float[Luna.Samples], flagT = new float[2];
        readonly Foresight.Slip[] slide = new Foresight.Slip[2];
        readonly Vector4[] fires = new Vector4[2], drops = new Vector4[2], pads = new Vector4[2], hues = new Vector4[2];
        public readonly List<Word> Words = new List<Word>();
        static readonly int lampId = Shader.PropertyToID("_LunarLamp"), fireId = Shader.PropertyToID("_LunarFire"), dropId = Shader.PropertyToID("_LunarDrop"), padId = Shader.PropertyToID("_LunarPad"), hueId = Shader.PropertyToID("_LunarHue"), hillId = Shader.PropertyToID("_LunarHill");
        float clock, hill = 1f, watched;
        Stage filmed = Stage.Land;
        /// <summary>Whom the camera follows.</summary>
        public int Star { get; private set; }

        public LunarView(Transform parent)
        {
            var sun = Make.Sun(parent, Color.white, 1f, Quaternion.LookRotation(-LunarEye.Lamp).eulerAngles);
            sun.shadowStrength = 1f; sun.shadowBias = 0.04f; sun.shadowNormalBias = 0.3f;
            Eye = new LunarEye(parent);
            new Prop(parent, "Sheet", LunarLook.Sheet, LunarLook.Card, false);
            new Prop(parent, "Room", false);
            for (int p = 0; p < 2; p++)
            {
                string name = p == 0 ? "Red " : "Blue ";
                upper[p] = new Prop(parent, name + "upper"); lower[p] = new Prop(parent, name + "lower");
                patchUp[p] = new Prop(upper[p].At, "Patch upper"); patchLow[p] = new Prop(lower[p].At, "Patch lower");
                flame[p] = new Prop(parent, name + "flame", LunarLook.Shape("Flame"), LunarLook.Fire, false);
                flags[p] = new Prop(parent, name + "flag"); hoops[p] = new Prop(parent, name + "hoop", false);
                kids[p] = new LunarBody(parent, p);
                pads[p] = new Vector4(Luna.Pads[p].x, Luna.Pads[p].y, 0f, 0f);
                hues[p] = p == 0 ? Red : Blue;
            }
            for (int i = 0; i < samples.Length; i++) { samples[i] = new Prop(parent, "Rock"); rings[i] = new Prop(parent, "Ring", false); }
            for (int i = 0; i < puffs.Length; i++) puffs[i] = new Puff { Prop = new Prop(parent, i % 2 == 0 ? "Wool 1" : "Wool 2") { Shown = false } };
            string[] scraps = { "Bit card", "Bit foil", "Bit tissue", "Bit yellow", "Bit foil" };
            for (int i = 0; i < bits.Length; i++) bits[i] = new Bit { Prop = new Prop(parent, scraps[i % scraps.Length]) { Shown = false } };
            Litter(parent);
        }

        /// <summary>What lies about: crumpled card, and egg boxes further out.</summary>
        static void Litter(Transform parent)
        {
            var dice = new System.Random(11);
            float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            for (int i = 0; i < 58; i++)
            {
                float a = Any(0f, Mathf.PI * 2f), r = i < 34 ? Any(5f, 37f) : Any(39f, 47f), size = i < 34 ? Any(0.10f, 0.34f) : Any(0.6f, 2.1f);
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if ((p - Luna.Pads[0]).magnitude < 10f || (p - Luna.Pads[1]).magnitude < 10f) continue;
                new Prop(parent, "Stone " + (1 + i % 3)).Put(new Vector3(p.x, Luna.At(p) - 0.12f * size, p.y), Quaternion.Euler(Any(-14f, 14f), Any(0f, 360f), Any(-14f, 14f)), size);
            }
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.7f + Any(-0.2f, 0.2f), r = Any(39.5f, 43f);
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                new Prop(parent, "Eggs").Put(new Vector3(p.x, Luna.At(p) - 0.1f, p.y), Quaternion.FromToRotation(Vector3.up, Luna.Up(p, 1.5f)) * Quaternion.Euler(0f, Any(0f, 360f), 0f), Any(1f, 1.5f));
            }
        }

        // ---------------------------------------------------------------- what the game says

        static Spot Of(Racer r) => new Spot { Pos = r.Pos, Lean = r.Lean, Yaw = r.Yaw, Stage = r.Stage };

        /// <summary>Another game, or the same one from somewhere else: nothing slides there.</summary>
        public void Reset(Game g, int me)
        {
            for (int p = 0; p < 2; p++) { was[p] = now[p] = Of(g.P[p]); at[p] = g.P[p].Pos; yaw[p] = g.P[p].Yaw; slide[p] = default; burn[p] = 0f; sink[p] = sinkBy[p] = fall[p] = 0f; flagT[p] = 9f; kids[p].Jump(); }
            for (int i = 0; i < samples.Length; i++) { samples[i].Model = g.Samples[i].Kind.ToString(); show[i] = 1f; }
            foreach (var d in puffs) { d.T = d.Lasts = 0f; d.Prop.Shown = false; }
            foreach (var d in bits) { d.Left = 0f; d.Prop.Shown = false; }
            Words.Clear();
            Star = Mathf.Max(0, me);
            filmed = Stage.Home;
            Film(g, Star, true);
        }

        /// <summary>After every step of the game.</summary>
        public void Tick(Game g) { for (int p = 0; p < 2; p++) { was[p] = now[p]; now[p] = Of(g.P[p]); } }
        /// <summary>Instead of that, for whoever isn't the host: their game goes back and forth between two pictures.</summary>
        public void Follow(Game a, Game b) { for (int p = 0; p < 2; p++) { was[p] = Of(a.P[p]); now[p] = Of(b.P[p]); } }

        static Vector3 Between(in Spot a, in Spot b, float t) => a.Stage != b.Stage || (a.Pos - b.Pos).sqrMagnitude > 4f ? b.Pos : Vector3.LerpUnclamped(a.Pos, b.Pos, t);
        static Vector3 Between(Game a, Game b, int p, float t) => Between(Of(a.P[p]), Of(b.P[p]), t);
        void Foresight.IPicture<Game>.Mark(Game a, Game b, float t) { for (int p = 0; p < 2; p++) slide[p].Mark(Between(a, b, p, t)); }
        void Foresight.IPicture<Game>.Settle(Game a, Game b, float t) { for (int p = 0; p < 2; p++) slide[p].Settle(Between(a, b, p, t), 3f); }
        void Foresight.IPicture<Game>.Fade(float left) { for (int p = 0; p < 2; p++) slide[p].Fade(left); }

        /// <summary>me: who sits at this machine, or -1 if somebody only watches.</summary>
        public void Happen(Game g, Sim.Event e, int me)
        {
            bool mine = e.Who == me || me < 0;
            int hue = 1 + e.Who;
            float near = Near(e.At);
            switch (e.Kind)
            {
                case Ev.Down:
                    sinkBy[e.Who] = -Mathf.Clamp(g.P[e.Who].Touch.x, 0.4f, 4f) * 0.9f;
                    Eye.Shake(near * Mathf.Clamp(g.P[e.Who].Touch.x * 0.25f, 0.2f, 0.9f));
                    for (int i = 0; i < 12; i++) Kick(e.At, 2.4f, 4.5f, 0.5f, 1f);
                    break;
                case Ev.Crash:
                    Eye.Shake(near * 1.3f);
                    for (int i = 0; i < 46; i++) Throw(e.At + Vector3.up * 2.5f, 5.5f, 6f, 1f, 2.4f);
                    for (int i = 0; i < 18; i++) Kick(e.At, 2.5f, 6f, 0.7f, 1.3f);
                    Say("CRUNCH!", e.At + Vector3.up * 7.5f, 1.6f, 1.6f, 1);
                    break;
                case Ev.Hop: for (int i = 0; i < 3; i++) Kick(e.At, 0.2f, 1.1f, 0.10f, 0.2f); break;
                case Ev.Thud: for (int i = 0; i < 5; i++) Kick(e.At, 0.3f, 1.5f, 0.12f, 0.26f); break;
                case Ev.Dug:
                    Say(g.Samples[e.N].Kind == Kind.Fuel ? "Fuel!" : "+" + Luna.Stuffs[(int)g.Samples[e.N].Kind].Points, e.At + Vector3.up * 2.6f, 1.2f, mine ? 1.1f : 0.8f, hue);
                    for (int i = 0; i < 4; i++) Kick(e.At, 0.7f, 1.2f, 0.12f, 0.25f);
                    break;
                case Ev.Stowed: for (int i = 0; i < 6; i++) Throw(Lander(e.Who) + Vector3.up * 1.4f, 1.4f, 2.4f, 0.4f, 0.9f); break;
                case Ev.Fuel: Say("+" + e.N + " % fuel", e.At + Vector3.up * 2.6f, 1.6f, mine ? 1.2f : 0.8f, hue); break;
                case Ev.Flag:
                    flagT[e.Who] = 0f;
                    Say("+" + Rules.Flag, new Vector3(Luna.Hill.x, Luna.At(Luna.Hill) + 3.4f, Luna.Hill.y), 1.6f, 1.3f, hue);
                    for (int i = 0; i < 16; i++) Throw(new Vector3(Luna.Hill.x, Luna.At(Luna.Hill) + 2.2f, Luna.Hill.y), 1.6f, 2.6f, 0.5f, 1f);
                    break;
                case Ev.Bump: Eye.Shake(e.Who == me || 1 - e.Who == me ? 0.5f : 0f); Say("BONK!", e.At + Vector3.up * 2.7f, 1f, 1.3f, 3); for (int i = 0; i < 5; i++) Kick(e.At, 0.4f, 1.6f, 0.15f, 0.3f); break;
                case Ev.Lift:
                    Eye.Shake(near * 0.6f);
                    for (int i = 0; i < 40; i++) Throw(e.At + Vector3.up * 3f, 4f, 3.4f, 0.8f, 2f);
                    for (int i = 0; i < 14; i++) Kick(e.At, 2.4f, 4.5f, 0.6f, 1.2f);
                    break;
                case Ev.Fell: Eye.Shake(near * 1.1f); fall[e.Who] = 1f; for (int i = 0; i < 24; i++) Throw(e.At + Vector3.up * 1.5f, 4f, 4f, 0.8f, 2f); for (int i = 0; i < 14; i++) Kick(e.At, 2f, 5f, 0.6f, 1.2f); Say("CRUNCH!", e.At + Vector3.up * 5.5f, 1.4f, 1.4f, 1); break;
                case Ev.Home:
                {
                    var hoop = g.Hoops[e.Who];
                    for (int i = 0; i < 60; i++) Throw(hoop + new Vector3(Random.Range(-3.5f, 3.5f), Random.Range(0f, 2f), Random.Range(-3.5f, 3.5f)), 2.4f, 3.5f, 0.8f, 1.8f);
                    Say(e.N == 1 ? "First home! +" + Rules.First : "Home!", hoop + Vector3.up * 3.6f, 2.6f, 1.4f, hue);
                    break;
                }
            }
        }

        float Near(Vector3 what) => Mathf.Clamp01(1.25f - (what - at[Star]).magnitude / 24f);
        void Say(string text, Vector3 where, float lasts, float size, int hue) { Words.RemoveAll(w => (w.At - where).sqrMagnitude < 0.5f); Words.Add(new Word { Text = text, At = where, Lasts = lasts, Size = size, Hue = hue }); }
        /// <summary>Cotton wool, along the ground: how far out it begins, how fast it goes, and how large it gets.</summary>
        void Kick(Vector3 from, float out_, float fast, float least, float most)
        {
            var d = puffs[nextPuff = (nextPuff + 1) % puffs.Length];
            float a = Random.value * Mathf.PI * 2f;
            var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            d.At = from + way * (out_ * Random.Range(0.6f, 1.1f)); d.Vel = way * (fast * Random.Range(0.4f, 1f)); d.Size = Random.Range(least, most); d.T = 0f; d.Lasts = Random.Range(1.2f, 2.6f) * (0.6f + 0.4f * d.Size); d.Turn = Random.rotation;
        }
        void Throw(Vector3 from, float out_, float up, float least, float most)
        {
            var d = bits[nextBit = (nextBit + 1) % bits.Length];
            float a = Random.value * Mathf.PI * 2f, v = out_ * Random.Range(0.2f, 1f);
            d.At = from; d.Vel = new Vector3(Mathf.Cos(a) * v, up * Random.Range(0.3f, 1.1f), Mathf.Sin(a) * v); d.Spin = Random.insideUnitSphere * 500f; d.Turn = Random.rotation; d.Size = Random.Range(least, most); d.Left = Random.Range(3.5f, 6f); d.Prop.Shown = true;
        }

        public Vector3 Head(int p) => kids[p].Top;
        /// <summary>Is the child out there to be seen?</summary>
        public bool Out(int p) => kids[p].Shown;
        /// <summary>The middle of the lander, or of what flies of it.</summary>
        public Vector3 Lander(int p) => middle[p];
        public Vector3 Where(int p) => at[p];
        public float Fire(int p) => burn[p];
        public bool Stepped(int p) => kids[p].Shown && kids[p].Stepped;
        /// <summary>Where something in the ground is, a little above it.</summary>
        public static Vector3 On(Vector2 p, float up) => new Vector3(p.x, Luna.At(p) + up, p.y);

        // ---------------------------------------------------------------- one picture

        /// <summary>t: how far from the last step to the next this picture is.</summary>
        public void Draw(Game g, int me, float t, float dt)
        {
            clock += dt;
            for (int p = 0; p < 2; p++)
            {
                bool same = was[p].Stage == now[p].Stage;
                at[p] = Between(was[p], now[p], t) + slide[p].By;
                lean[p] = same ? Vector2.LerpUnclamped(was[p].Lean, now[p].Lean, t) : now[p].Lean;
                yaw[p] = same ? Mathf.LerpAngle(was[p].Yaw, now[p].Yaw, t) : now[p].Yaw;
                Ship(g, p, dt);
                Child(g, p, dt);
                flagT[p] += dt;
                var me_ = g.P[p];
                bool plants = me_.Stage == Stage.Plant;
                flags[p].Shown = plants || me_.Flag > 0;
                if (plants) flags[p].Put(kids[p].HandAt - Vector3.up * 0.95f, Quaternion.Euler(0f, 90f - yaw[p] + 60f, 0f));
                else if (me_.Flag > 0) flags[p].Put(On(Luna.Hill, 0f), Quaternion.Euler(3f * Mathf.Sin(clock * 1.3f) + 9f * Mathf.Exp(-flagT[p] * 3f) * Mathf.Sin(flagT[p] * 24f), 20f, 4f));
                hoops[p].Put(g.Hoops[p], Quaternion.Euler(2.5f * Mathf.Sin(clock * 0.7f + p), clock * 5f, 2.5f * Mathf.Sin(clock * 0.9f + p * 2f)));
            }
            Goods(g, me, dt);
            Wool(g, dt);
            Shader.SetGlobalVector(lampId, new Vector4(LunarEye.Lamp.x, LunarEye.Lamp.y, LunarEye.Lamp.z, clock));
            Shader.SetGlobalVectorArray(fireId, fires); Shader.SetGlobalVectorArray(dropId, drops); Shader.SetGlobalVectorArray(padId, pads); Shader.SetGlobalVectorArray(hueId, hues);
            hill = Mathf.MoveTowards(hill, g.Flagged < 0 ? 1f : 0.25f, dt);
            Shader.SetGlobalVector(hillId, new Vector4(Luna.Hill.x, Luna.Hill.y, hill, 0f));
            Words.RemoveAll(w => (w.T += dt) >= w.Lasts);
            if (me < 0) Watch(g, dt); else Star = me;
            Film(g, Star, false, dt);
        }

        /// <summary>Somebody who only watches sees now one, now the other.</summary>
        void Watch(Game g, float dt)
        {
            if ((watched += dt) > 14f || g.P[Star].Stage == Stage.Home && g.P[1 - Star].Stage != Stage.Home) { watched = 0f; Star = 1 - Star; filmed = (Stage)99; }
        }

        void Film(Game g, int p, bool jump, float dt = 0.02f)
        {
            var me = g.P[p];
            var kind = me.Flies || me.Stage == Stage.Fell || me.Stage == Stage.Home ? me.Stage == Stage.Land ? Stage.Land : Stage.Lift : me.Stage == Stage.Tape ? Stage.Tape : Stage.Foot;
            if (kind != filmed)
            // On foot from beside the lander, and for the way home from where its face is
            {
                float to = kind == Stage.Land ? Way(Luna.Pads[p] - me.Flat) : kind == Stage.Foot ? p == 0 ? 80f : 100f : kind == Stage.Lift ? p == 0 ? 124f : 56f : Eye.Yaw;
                if (jump || (int)filmed == 99) Eye.Jump(to); else { Eye.Anew(); swing = 1.1f; aim = to; }
                filmed = kind;
            }
            if (swing > 0f && !jump) { swing -= dt; if (kind != Stage.Tape) Eye.Swing(aim, dt * 2f); }
            float high = me.Pos.y - Luna.At(me.Flat);
            switch (kind)
            {
                case Stage.Land: Eye.Show(g, middle[p] + Vector3.down * 0.4f, 14.5f, Mathf.Lerp(13f, 56f, Mathf.Clamp01(high / 26f)), -8f, 82f, 14f, clock, dt); break;
                // At the end there is a page over half of it
                case Stage.Lift: Eye.Show(g, middle[p] + Vector3.up * (me.Stage == Stage.Home ? 0.5f : 1.2f) - (g.Over ? Eye.World.transform.right * 5f : Vector3.zero), 13.5f, me.Stage == Stage.Home ? 12f : high < 26f ? -20f : -34f, -62f, 70f, 14f, clock, dt); break;
                case Stage.Tape: Eye.Swing(Eye.Yaw + 14f, dt); Eye.Show(g, middle[p] + Vector3.down * 0.6f, 13f, 15f, -10f, 70f, 6f, clock, dt); break;
                default: Eye.Show(g, (me.Walks ? at[p] : kidAt[p]) + Vector3.up * 1.95f - (g.Over ? Eye.World.transform.right * 1.8f : Vector3.zero), 5.6f, 14f, -26f, 65f, 11f, clock, dt); break;
            }
        }

        float swing, aim;
        static float Way(Vector2 to) => Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;

        /// <summary>The model's face, with the ladder, is behind it.</summary>
        static Quaternion Facing(int p) => Quaternion.Euler(0f, 90f - Luna.Fronts[p] + 180f, 0f);
        static Quaternion Tip(Vector2 lean) => Quaternion.FromToRotation(Vector3.up, Racer.Up(lean));

        void Ship(Game g, int p, float dt)
        {
            var me = g.P[p];
            // It goes down on its legs, and up again
            sinkBy[p] += (-sink[p] * 190f - sinkBy[p] * 13f) * dt;
            sink[p] = Mathf.Clamp(sink[p] + sinkBy[p] * dt, -0.34f, 0.15f);
            fall[p] = Mathf.MoveTowards(fall[p], 0f, dt / Rules.Again);
            burn[p] = Mathf.Lerp(burn[p], me.Burns ? 1f : me.Gentles ? 0.45f : 0f, 1f - Mathf.Exp(-14f * dt));
            var face = Facing(p);
            Vector3 fire;
            float wide = 1.5f;
            var ground = Vector3.zero;
            if (me.Stage == Stage.Land)
            {
                var turn = Tip(lean[p]) * face;
                var pivot = at[p] + Vector3.up * 2.6f;
                var foot = pivot - turn * new Vector3(0f, 2.6f, 0f);
                upper[p].Put(foot, turn); lower[p].Put(foot, turn);
                middle[p] = foot + turn * new Vector3(0f, 3.6f, 0f);
                fire = foot + turn * new Vector3(0f, 0.75f, 0f);
                flame[p].Put(fire, turn, new Vector3(wide, 0.35f + 0.85f * burn[p], wide));
            }
            else
            {
                var stand = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, Luna.Up(me.Site, 3f)), 0.8f) * face;
                var foot = On(me.Site, 0f) + Vector3.up * sink[p];
                Vector3 topAt = foot; var topTurn = stand;
                if (me.Stage == Stage.Tape)
                {
                    // In two pieces, until it has been taped up
                    float k = Mathf.Clamp01((me.T - 2.2f) / (Rules.TapeUp - 2.8f)), off = 1f - k * k * (3f - 2f * k), first = Mathf.Clamp01(me.T * 5f), jog = k > 0f && k < 1f ? 0.05f * Mathf.Sin(clock * 30f) : 0f;
                    stand = stand * Quaternion.Euler(9f * off, 0f, 7f * off + jog * 30f);
                    foot += Vector3.up * (0.25f * off);
                    topTurn = stand * Quaternion.Euler(-26f * off * first, 24f * off * first, 34f * off * first);
                    topAt = foot + stand * (new Vector3(1.9f, -0.75f + 0.35f * (1f - off), 0.9f) * (off * first)) + stand * new Vector3(0f, 2.7f, 0f) - topTurn * new Vector3(0f, 2.7f, 0f) + Vector3.up * jog;
                }
                lower[p].Put(foot, stand);
                if (me.Split)
                {
                    // Away from what it left behind it comes down lower
                    float aside = new Vector2(at[p].x - me.Site.x, at[p].z - me.Site.y).magnitude, low = 2.35f * Mathf.SmoothStep(0f, 1f, (aside - 1.4f) / 2.6f), tip = fall[p] > 0f ? 38f * Mathf.Clamp01(fall[p] * 4f) * Mathf.Clamp01((1f - fall[p]) * 9f) : 0f;
                    topTurn = Tip(lean[p]) * Quaternion.Euler(0f, 0f, tip) * Quaternion.Euler(me.Stage == Stage.Home ? 3f * Mathf.Sin(clock * 0.8f) : 0f, me.Stage == Stage.Home ? 9f * Mathf.Sin(clock * 0.3f) : 0f, 0f) * face;
                    var mid = at[p] + Vector3.up * (4f - low);
                    topAt = mid - topTurn * new Vector3(0f, 4f, 0f);
                }
                upper[p].Put(topAt, topTurn);
                middle[p] = topAt + topTurn * new Vector3(0f, 4f, 0f);
                fire = topAt + topTurn * new Vector3(0f, 2.42f, 0f);
                wide = 1.15f;
                flame[p].Put(fire, topTurn, new Vector3(wide, 0.35f + 0.75f * burn[p], wide));
            }
            patchUp[p].Shown = patchLow[p].Shown = me.Wreck && (me.Stage != Stage.Tape || me.T > 2.6f);
            flame[p].Shown = burn[p] > 0.06f;
            if (flame[p].Shown) flame[p].Burn(burn[p], p * 3f, clock);
            var below = fire + Vector3.down * 1.1f;
            fires[p] = new Vector4(below.x, Mathf.Max(below.y, Luna.At(below) + 0.7f), below.z, burn[p] * (0.9f + 0.1f * Mathf.Sin(clock * 31f + p)));
            // What it blows away
            ground = new Vector3(fire.x, Luna.At(fire), fire.z);
            float over = fire.y - ground.y;
            if (burn[p] > 0.1f && over < 9f)
            {
                owe[p] += dt * burn[p] * 24f * (1f - over / 9f);
                while (owe[p] > 1f) { owe[p] -= 1f; Kick(ground, 1.2f, 5.5f, 0.35f, 1f); }
            }
            drops[p] = me.Stage == Stage.Land ? new Vector4(at[p].x, at[p].z, 0.9f + 0.035f * Mathf.Max(0f, at[p].y), p == Star ? 1f : 0.35f) : Vector4.zero;
            hues[p].w = 1f;
        }

        readonly Vector3[] kidAt = new Vector3[2];

        void Child(Game g, int p, float dt)
        {
            var me = g.P[p];
            var body = kids[p];
            body.Shown = me.Walks || me.Stage == Stage.Tape || me.Stage == Stage.Out;
            if (!body.Shown) { kidAt[p] = at[p]; return; }
            var front = new Vector3(Mathf.Cos(Luna.Fronts[p] * Mathf.Deg2Rad), 0f, Mathf.Sin(Luna.Fronts[p] * Mathf.Deg2Rad));
            Vector3 site = On(me.Site, 0f), spot = at[p];
            float way = yaw[p];
            if (me.Stage == Stage.Tape)
            {
                float a = me.T * 70f + Luna.Fronts[p];
                spot = On(me.Site + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * 3f, 0f); way = a + 180f;
            }
            else if (me.Stage == Stage.Out)
            {
                float k = Mathf.Clamp01(me.T / Rules.Out);
                spot = site + front * Mathf.Lerp(1.95f, 3.45f, k) + Vector3.up * Mathf.Lerp(2.3f, 0f, k); way = Luna.Fronts[p] + 180f;
            }
            else if (me.Stage == Stage.In)
            {
                // One hop, and in
                float k = Mathf.Clamp01(me.T / Rules.In), s = k * k * (3f - 2f * k);
                spot = Vector3.Lerp(at[p], site + front * 1.5f + Vector3.up * 2.7f, s) + Vector3.up * (1.1f * Mathf.Sin(k * Mathf.PI)); way = Way(new Vector2(site.x - spot.x, site.z - spot.z));
            }
            kidAt[p] = spot;
            body.Show(g, p, spot, way, clock, !g.Over || g.Winner < 0 ? 0 : g.Winner == p ? 1 : -1, g.Kilos(p) / (float)Rules.Bag, dt);
            if (body.Stepped && me.Stage == Stage.Foot && !me.Air) Kick(spot, 0.15f, 0.7f, 0.06f, 0.13f);
        }

        /// <summary>The samples: in the ground with a ring round them, in a bucket, or on the roof of a lander.</summary>
        void Goods(Game g, int me, float dt)
        {
            for (int i = 0; i < samples.Length; i++)
            {
                ref var it = ref g.Samples[i];
                bool lies = it.By < 0;
                rings[i].Shown = lies;
                if (lies)
                {
                    int by = g.P[0].Digs == i ? 0 : g.P[1].Digs == i ? 1 : -1;
                    float dug = by < 0 ? 0f : Mathf.Clamp01(g.P[by].T / g.Takes(by));
                    show[i] = Mathf.MoveTowards(show[i], 1f, dt * 3f);
                    var up = Quaternion.FromToRotation(Vector3.up, Luna.Up(it.Pos, 0.6f));
                    samples[i].Shown = true;
                    samples[i].Put(On(it.Pos, -0.05f + 0.30f * dug + 0.7f * (1f - show[i])), up * Quaternion.Euler(dug > 0f ? 7f * Mathf.Sin(clock * 34f) : 0f, i * 67f, 0f), 1.05f * (0.35f + 0.65f * show[i]) * (1f + 0.04f * Mathf.Sin(clock * 3f + i)));
                    rings[i].Put(On(it.Pos, 0.02f), up, 1f);
                    continue;
                }
                if (it.Stowed) { Pile(g, i, dt); continue; }
                // On top of the bucket: the last four
                int over = 0;
                for (int k = 0; k < samples.Length; k++) if (g.Samples[k].By == it.By && !g.Samples[k].Stowed && g.Samples[k].Nth > it.Nth) over++;
                var who = g.P[it.By];
                samples[i].Shown = who.Walks && who.Stage != Stage.In && over < 4;
                show[i] = 0f;
                if (!samples[i].Shown) continue;
                var body = kids[it.By];
                float a = it.Nth * 2.4f;
                samples[i].Put(body.BucketAt + body.BucketTurn * new Vector3(0.085f * Mathf.Cos(a), 0.02f + 0.035f * (3 - over), 0.085f * Mathf.Sin(a)), body.BucketTurn * Quaternion.Euler(20f * Mathf.Sin(a * 3f), a * 60f, 20f * Mathf.Cos(a)), 0.30f);
            }
        }

        /// <summary>What has been stored lies on the edge of the roof, over the ladder: a row of five, and more on top. Empty fuel cans are gone.</summary>
        void Pile(Game g, int i, float dt)
        {
            ref var it = ref g.Samples[i];
            samples[i].Shown = it.Kind != Kind.Fuel;
            if (!samples[i].Shown) { show[i] = 0f; return; }
            int n = 0;
            for (int k = 0; k < samples.Length; k++) if (k != i && g.Samples[k].By == it.By && g.Samples[k].Stowed && g.Samples[k].Kind != Kind.Fuel && (g.Samples[k].Nth < it.Nth || g.Samples[k].Nth == it.Nth && k < i)) n++;
            // It drops in from a little above
            show[i] = Mathf.MoveTowards(show[i], 1f, dt * 2.5f);
            int layer = n / 5;
            var roof = upper[it.By].At;
            var spot = new Vector3((n % 5 - 2) * 0.46f + (layer % 2 == 1 ? 0.2f : 0f), 4.85f + 0.19f * layer + 1.2f * (1f - show[i]) * (1f - show[i]), -0.84f + 0.05f * layer);
            samples[i].Put(roof.localPosition + roof.localRotation * spot, roof.localRotation * Quaternion.Euler(0f, i * 67f, 0f), 0.52f * Mathf.Clamp01(show[i] * 4f));
        }

        /// <summary>Cotton wool rolls away along the ground, and scraps of paper come down slowly.</summary>
        void Wool(Game g, float dt)
        {
            foreach (var d in puffs)
            {
                if (d.T >= d.Lasts) { d.Prop.Shown = false; continue; }
                d.T += dt;
                d.Vel *= Mathf.Exp(-1.9f * dt);
                d.At += d.Vel * dt;
                float k = d.T / d.Lasts, size = d.Size * Mathf.Min(1f, d.T * 4.5f + 0.15f) * Mathf.Clamp01((1f - k) * 3f);
                d.Prop.Shown = size > 0.01f;
                if (size <= 0.01f) continue;
                var roll = Vector3.Cross(Vector3.up, d.Vel);
                if (roll.sqrMagnitude > 0.01f) d.Turn = Quaternion.AngleAxis(roll.magnitude / Mathf.Max(0.2f, d.Size) * 46f * dt, roll.normalized) * d.Turn;
                d.Prop.Put(new Vector3(d.At.x, Luna.At(d.At) + 0.42f * size, d.At.z), d.Turn, size);
            }
            foreach (var d in bits)
            {
                if (d.Left <= 0f) continue;
                d.Left -= dt;
                d.Vel.y = Mathf.Max(d.Vel.y - 3.6f * dt, -1.5f);
                d.Vel.x *= Mathf.Exp(-0.7f * dt); d.Vel.z *= Mathf.Exp(-0.7f * dt);
                float ground = Luna.At(d.At) + 0.03f;
                bool lies = d.At.y <= ground && d.Vel.y <= 0f;
                if (!lies) { d.At += d.Vel * dt; d.Turn = Quaternion.Euler(d.Spin * dt) * d.Turn; }
                if (d.Left <= 0f) { d.Prop.Shown = false; continue; }
                d.Prop.Put(new Vector3(d.At.x, Mathf.Max(d.At.y, ground), d.At.z), d.Turn, d.Size * Mathf.Clamp01(d.Left * 2f));
            }
        }
    }
}
