using System.Collections.Generic;
using Neon.Sim;
using UnityEngine;
using Pose = Neon.Sim.Pose;

namespace Neon
{
    /// <summary>
    /// One of the two on screen. How they stand is worked out by the rules (Sim/Stance.cs), as that is also what a ball hits; here
    /// the suit is bent to it. When they throw themselves about they leave echoes of light behind, and whoever loses falls apart
    /// into cubes, the same ones they came together from.
    /// </summary>
    public sealed class NeonBody
    {
        const int Bones = Stance.Bones, Echoes = 4, Kept = 32, Cubes = 1100;
        const float EchoEvery = 0.055f, Comes = 2.0f;

        /// <summary>One step's pose.</summary>
        sealed class Frame
        {
            public readonly Vector3[] At = new Vector3[Bones];
            public readonly Quaternion[] Turn = new Quaternion[Bones];
            public Vector3 Ball;
            public void Take(Pose p) { p.At.CopyTo(At, 0); p.Turn.CopyTo(Turn, 0); Ball = p.Ball; }
            public void Take(Frame f) { f.At.CopyTo(At, 0); f.Turn.CopyTo(Turn, 0); Ball = f.Ball; }
        }

        readonly int who;
        readonly Frame was = new Frame(), now = new Frame();
        readonly Renderer skin, skinBelow, bits, bitsBelow;
        readonly Renderer[] echoes = new Renderer[Echoes];
        readonly Mesh cubes;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Matrix4x4[] bent = new Matrix4x4[Bones], old = new Matrix4x4[Bones];
        readonly Matrix4x4 lies;
        // The last half second, for the echoes
        readonly Matrix4x4[][] past = new Matrix4x4[Kept][];
        readonly float[] pastTime = new float[Kept];
        int newest;
        float clock, there, apart = -1f, flash, struck = 9f, heat, fast, echo;
        Vector3 struckAt, push, from;
        readonly Foresight.Slip[] slide = new Foresight.Slip[Bones + 1]; // the last one is for the ball in their hand
        readonly Foresight.Spin[] twist = new Foresight.Spin[Bones];
        readonly float[] lit = { 1f, 1f, 1f, 1f, 1f }; // left leg, right leg, left arm, right arm, the rest
        readonly float[] flicker = new float[5];

        static readonly int parts = Shader.PropertyToID("_Parts"), team = Shader.PropertyToID("_Team"), state = Shader.PropertyToID("_State"), hit = Shader.PropertyToID("_Struck"), bones = Shader.PropertyToID("_Bones"), lie = Shader.PropertyToID("_Lies"), fly = Shader.PropertyToID("_Fly"), shove = Shader.PropertyToID("_Push"), origin = Shader.PropertyToID("_From");

        public readonly Vector3[] At = new Vector3[Bones];
        public readonly Quaternion[] Turn = new Quaternion[Bones];
        /// <summary>Where a ball in their hand is.</summary>
        public Vector3 Ball { get; private set; }
        public Vector3 Heart => At[Stance.Chest] + Turn[Stance.Chest] * new Vector3(0f, 0.12f, 0f);
        /// <summary>1: all there. 0: gone, or not here yet.</summary>
        public float There => apart >= 0f ? 0f : Mathf.Clamp01((there - 0.7f) / (Comes - 0.7f));
        public bool Apart => apart >= 0f;
        /// <summary>How much light the suit still gives.</summary>
        public float Light => There * (0.2f + 0.16f * (lit[0] + lit[1] + lit[2] + lit[3] + lit[4]));

        public NeonBody(Transform parent, int who)
        {
            this.who = who;
            var mesh = NeonLook.Suit(out lies);
            string name = "Player " + (who + 1);
            skin = NeonLook.Hold(name, parent, mesh, NeonLook.Get("NeonSuit"));
            skinBelow = NeonLook.Hold(name + " below", parent, mesh, NeonLook.Get("NeonSuit", true));
            for (int k = 0; k < Echoes; k++) { echoes[k] = NeonLook.Hold(name + " echo", parent, mesh, NeonLook.Get("NeonEcho")); echoes[k].enabled = false; }
            cubes = Cut(who * 7 + 5);
            bits = NeonLook.Hold(name + " bits", parent, cubes, NeonLook.Get("NeonBits"));
            bitsBelow = NeonLook.Hold(name + " bits below", parent, cubes, NeonLook.Get("NeonBits", true));
            for (int k = 0; k < Kept; k++) { past[k] = new Matrix4x4[Bones]; pastTime[k] = -99f; }
        }

        public void Destroy() { if (cubes != null) Object.Destroy(cubes); }

        /// <summary>Before they are there. arrived: no show, they already are.</summary>
        public void Reset(Pose p, bool arrived)
        {
            was.Take(p); now.Take(p);
            there = arrived ? Comes : 0f; apart = -1f; flash = heat = fast = 0f; struck = 9f; Fade(0f);
            for (int k = 0; k < 5; k++) { lit[k] = 1f; flicker[k] = 0f; }
            for (int k = 0; k < Kept; k++) pastTime[k] = -99f;
        }

        public void Tick(Pose p) { was.Take(now); now.Take(p); }
        /// <summary>Instead of that, for whoever isn't the host: their game goes back and forth between two pictures.</summary>
        public void Follow(Pose a, Pose b) { was.Take(a); now.Take(b); }

        // See Foresight.IPicture
        public void Mark(Pose a, Pose b, float t)
        {
            for (int k = 0; k < Bones; k++) { slide[k].Mark(Vector3.LerpUnclamped(a.At[k], b.At[k], t)); twist[k].Mark(Quaternion.SlerpUnclamped(a.Turn[k], b.Turn[k], t)); }
            slide[Bones].Mark(Vector3.LerpUnclamped(a.Ball, b.Ball, t));
        }
        public void Settle(Pose a, Pose b, float t)
        {
            for (int k = 0; k < Bones; k++) { slide[k].Settle(Vector3.LerpUnclamped(a.At[k], b.At[k], t), 2f); twist[k].Settle(Quaternion.SlerpUnclamped(a.Turn[k], b.Turn[k], t)); }
            slide[Bones].Settle(Vector3.LerpUnclamped(a.Ball, b.Ball, t), 2f);
        }
        public void Fade(float left)
        {
            for (int k = 0; k <= Bones; k++) slide[k].Fade(left);
            for (int k = 0; k < Bones; k++) twist[k].Fade(left);
        }

        public void Flash(float much) => flash = Mathf.Max(flash, much);
        public void Heat(float much) => heat = Mathf.Max(heat, much);
        /// <summary>A ball has hit them there.</summary>
        public void Strike(Vector3 where) { struckAt = where; struck = 0f; }
        /// <summary>That was the last light.</summary>
        public void Shatter(Vector3 where, Vector3 way) { apart = 0f; from = where; push = way; }

        public void Update(Runner r, float t, float dt)
        {
            clock += dt; struck += dt;
            flash = Mathf.MoveTowards(flash, 0f, dt * 8f); heat = Mathf.MoveTowards(heat, 0f, dt * 0.8f);
            if (apart >= 0f) apart += dt; else there = Mathf.Min(Comes, there + dt);
            Vector3 heart = Heart;
            for (int k = 0; k < Bones; k++)
            {
                At[k] = Vector3.LerpUnclamped(was.At[k], now.At[k], t) + slide[k].By; Turn[k] = twist[k].By * Quaternion.SlerpUnclamped(was.Turn[k], now.Turn[k], t);
                bent[k] = Matrix4x4.TRS(At[k], Turn[k], Vector3.one) * Matrix4x4.Translate(-Stance.Rest[k]);
            }
            Ball = Vector3.LerpUnclamped(was.Ball, now.Ball, t) + slide[Bones].By;
            if (dt > 0f) fast = Mathf.Lerp(fast, (Heart - heart).magnitude / dt, 1f - Mathf.Exp(-dt * 20f));

            // Which parts still have light: they go one by one, each with a flicker
            for (int k = 0; k < 5; k++)
            {
                bool on = r.Lights >= Rules.Lights - k;
                if (!on && lit[k] > 0.99f && flicker[k] <= 0f) flicker[k] = 0.9f;
                flicker[k] = Mathf.Max(0f, flicker[k] - dt);
                lit[k] = on ? Mathf.MoveTowards(lit[k], 1f, dt * 3f) : flicker[k] > 0f ? (Mathf.Repeat(Mathf.Sin(Mathf.Floor(clock * 24f) * 12.99f + k) * 437.5f, 1f) < flicker[k] ? 0.98f : 0.04f) : 0f;
            }

            bool whole = apart < 0f && there > 0.6f, cubed = apart >= 0f && apart < 4.5f || apart < 0f && there < Comes;
            var c = NeonLook.Of(who);
            float blink = r.Safe > 0f && r.Act != Act.Down ? 0.10f + 0.10f * Mathf.Sin(clock * 30f) : 0f;
            On(skin, whole); On(skinBelow, whole); On(bits, cubed); On(bitsBelow, cubed);
            if (whole)
            {
                block.Clear();
                block.SetVector(team, c);
                block.SetVector(parts, new Vector4(lit[0], lit[1], lit[2], lit[3]));
                block.SetVector(state, new Vector4(lit[4], Mathf.Max(flash, blink), There, Mathf.Max(heat, r.Winding ? 0.25f * r.Charge : 0f)));
                block.SetVector(hit, new Vector4(struckAt.x, struckAt.y, struckAt.z, struck));
                block.SetMatrix(lie, lies);
                block.SetMatrixArray(bones, bent);
                skin.SetPropertyBlock(block); skinBelow.SetPropertyBlock(block);
            }
            if (cubed)
            {
                block.Clear();
                block.SetVector(team, c);
                block.SetVector(fly, new Vector4(apart >= 0f ? apart : there, apart >= 0f ? 1f : -1f, 0f, 0f));
                block.SetVector(shove, new Vector4(push.x, push.y, push.z, 2.0f));
                block.SetVector(origin, apart >= 0f ? from : Heart);
                block.SetMatrixArray(bones, bent);
                bits.SetPropertyBlock(block); bitsBelow.SetPropertyBlock(block);
            }

            // Echoes: where they were a moment ago, as long as they are quick
            if (dt > 0f) { newest = (newest + 1) % Kept; bent.CopyTo(past[newest], 0); pastTime[newest] = clock; }
            float want = whole && (r.Dodging || r.Act == Act.Plant) ? Mathf.InverseLerp(1.0f, 3.2f, fast) : 0f;
            echo = Mathf.MoveTowards(echo, want, dt * (want > echo ? 12f : 3.5f));
            for (int k = 0; k < Echoes; k++)
            {
                // The further behind, the more of it: right on top of them it would only hide them
                float behind = echo > 0.02f && Before(clock - (k + 1) * EchoEvery) ? Mathf.InverseLerp(0.12f, 0.6f, (old[Stance.Chest].MultiplyPoint3x4(Stance.Rest[Stance.Chest]) - At[Stance.Chest]).magnitude) : 0f;
                On(echoes[k], behind > 0.01f);
                if (behind <= 0.01f) continue;
                block.Clear();
                block.SetVector(team, c);
                block.SetVector(state, new Vector4(behind * echo * 0.17f * (1f - k / (float)Echoes), 0f, 0f, 0f));
                block.SetMatrix(lie, lies);
                block.SetMatrixArray(bones, old);
                echoes[k].SetPropertyBlock(block);
            }
        }

        static void On(Renderer r, bool on) { if (r.enabled != on) r.enabled = on; }

        /// <summary>How they stood back then, into `old`.</summary>
        bool Before(float when)
        {
            for (int k = 0; k < Kept - 1; k++)
            {
                int i = (newest - k + Kept) % Kept;
                if (pastTime[i] > when) continue;
                if (when - pastTime[i] > 0.1f) return false;
                past[i].CopyTo(old, 0);
                return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- cubes

        static readonly (int From, int To, float Thick, float Share)[] limbs =
        {
            (Stance.Hips, Stance.Spine, 0.13f, 1.6f), (Stance.Spine, Stance.Chest, 0.12f, 1.7f), (Stance.Chest, Stance.Neck, 0.14f, 3f), (Stance.Head, -1, 0.11f, 1.4f),
            (Stance.ArmL, Stance.ForeL, 0.05f, 1f), (Stance.ForeL, Stance.HandL, 0.04f, 0.9f), (Stance.ArmR, Stance.ForeR, 0.05f, 1f), (Stance.ForeR, Stance.HandR, 0.04f, 0.9f),
            (Stance.ThighL, Stance.CalfL, 0.075f, 1.8f), (Stance.CalfL, Stance.FootL, 0.05f, 1.4f), (Stance.ThighR, Stance.CalfR, 0.075f, 1.8f), (Stance.CalfR, Stance.FootR, 0.05f, 1.4f), (Stance.FootL, -2, 0.045f, 0.4f), (Stance.FootR, -2, 0.045f, 0.4f),
        };

        /// <summary>Cubes all over the body, thicker where there is more of it.</summary>
        static Mesh Cut(int seed)
        {
            var dice = new System.Random(seed);
            float Any() => (float)dice.NextDouble();
            float all = 0f;
            foreach (var l in limbs) all += l.Share;
            var at = new List<Vector3>(Cubes * 24); var way = new List<Vector3>(Cubes * 24); var on = new List<Vector4>(Cubes * 24); var more = new List<Vector4>(Cubes * 24); var tris = new List<int>(Cubes * 36);
            for (int n = 0; n < Cubes; n++)
            {
                float roll = Any() * all;
                int k = 0;
                while (k < limbs.Length - 1 && roll > limbs[k].Share) roll -= limbs[k++].Share;
                var limb = limbs[k];
                Vector3 a = Stance.Rest[limb.From], b = limb.To >= 0 ? Stance.Rest[limb.To] : limb.To == -1 ? a + new Vector3(0f, 0.17f, 0f) : a + new Vector3(0f, -0.04f, 0.15f), along = (b - a).normalized, side = Vector3.Cross(along, Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.right).normalized, other = Vector3.Cross(along, side);
                float turn = Any() * 6.2832f, off = limb.Thick * (0.72f + 0.3f * Any());
                Vector3 p = Vector3.Lerp(a, b, Any()) + (side * Mathf.Cos(turn) + other * Mathf.Sin(turn)) * off;
                Vector4 where = new Vector4(p.x, p.y, p.z, 0f), rest = new Vector4(limb.From + 0.5f, Mathf.Lerp(0.010f, 0.027f, Any() * Any()), Any(), Any());
                for (int axis = 0; axis < 3; axis++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 f = Vector3.zero, u = Vector3.zero, v = Vector3.zero;
                        f[axis] = s; u[(axis + 1) % 3] = 1f; v[(axis + 2) % 3] = 1f;
                        int i = at.Count;
                        at.Add(f - u - v); at.Add(f - u + v); at.Add(f + u + v); at.Add(f + u - v);
                        for (int c = 0; c < 4; c++) { way.Add(f); on.Add(where); more.Add(rest); }
                        tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
                    }
            }
            var m = new Mesh { name = "Neon bits", hideFlags = HideFlags.DontSave };
            m.SetVertices(at); m.SetNormals(way); m.SetUVs(0, on); m.SetUVs(1, more); m.SetTriangles(tris, 0);
            return m;
        }
    }
}
