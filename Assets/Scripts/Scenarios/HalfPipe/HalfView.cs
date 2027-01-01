using System.Collections.Generic;
using HalfPipe.Sim;
using UnityEngine;

namespace HalfPipe
{
    /// <summary>What there is to see of a race: the road, the two bikes and their light, what flies about, and the camera behind one of them.</summary>
    public sealed class HalfView : Foresight.IPicture<Race>
    {
        struct Bit { public Vector3 At, Speed, Round; public float Size, Turn, Spin, Left; public Color32 Color; }

        public readonly HalfEye Eye;
        /// <summary>Who the camera follows, and is blue.</summary>
        public int Me { get; private set; }
        /// <summary>Between two steps of the race: how far along, how far round, how fast, with a dash.</summary>
        public readonly float[] S = new float[2], A = new float[2], V = new float[2];
        /// <summary>No arrows on the floor: the pictures it all goes back to have none (Tools/HalfPress).</summary>
        public bool Bare;

        readonly bool watching;
        readonly Transform root;
        readonly HalfRoad road;
        readonly GameObject[] bikes = new GameObject[2];
        readonly Material solid, air, glass;
        readonly Material[] coats = new Material[2];
        readonly HalfHeap heap = new HalfHeap();
        Mesh light, pieces;
        readonly List<Bit> bits = new List<Bit>();
        readonly float[] lean = new float[2], round = new float[2], heat = new float[2], beforeS = new float[2], beforeA = new float[2], beforeV = new float[2], beforeW = new float[2], pads = new float[Track.Pads.Length];
        readonly Foresight.Slip[] slip = new Foresight.Slip[2];
        readonly Vector4[] b4 = new Vector4[2], way = new Vector4[32], arrows = new Vector4[6];
        readonly System.Random luck = new System.Random(7);
        Vector3 zero;
        float ring = 9f, swap;
        int ringOf;
        bool placed;

        static readonly int sunId = Shader.PropertyToID("_HalfSun"), colorId = Shader.PropertyToID("_HalfC"), bikeId = Shader.PropertyToID("_HalfB"), wayId = Shader.PropertyToID("_HalfWay"), padId = Shader.PropertyToID("_HalfPads"), farId = Shader.PropertyToID("_HalfFar");

        /// <param name="who">Who plays here, or -1 for somebody who only watches.</param>
        public HalfView(Transform parent, int who)
        {
            watching = who < 0;
            Me = Mathf.Max(0, who);
            root = new GameObject("Half Light").transform;
            root.SetParent(parent, false);
            solid = HalfLook.Get("HalfWorld"); air = HalfLook.Get("HalfWorld"); glass = HalfLook.Get("HalfLight");
            air.renderQueue = 2400; // behind all the rest, so only where nothing else is
            for (int i = 0; i < 2; i++) { coats[i] = HalfLook.Get("HalfWorld"); coats[i].SetFloat("_Bike", i); }
            road = new HalfRoad(root, solid);
            for (int p = 0; p < 2; p++) bikes[p] = HalfLook.Thing(root, "Bike " + (p + 1), HalfBike.Mesh, coats[0]);
            light = heap.Into(null, true); pieces = heap.Into(null, true);
            HalfLook.Thing(root, "Light", light, glass); HalfLook.Thing(root, "Pieces", pieces, solid);
            Eye = new HalfEye(root, air);
            Shader.SetGlobalTexture("_HalfClouds", HalfLook.Clouds);
        }

        public void Destroy()
        {
            road.Destroy(); Eye.Free();
            foreach (var m in new Object[] { solid, air, glass, coats[0], coats[1], light, pieces }) if (m != null) Object.Destroy(m);
        }

        /// <summary>Another race, or the same one from elsewhere.</summary>
        public void Reset() { placed = false; bits.Clear(); ring = 9f; for (int i = 0; i < pads.Length; i++) pads[i] = 0f; }

        /// <summary>Before every step.</summary>
        public void Before(Race g) { for (int p = 0; p < 2; p++) { var b = g.Riders[p]; beforeS[p] = b.S; beforeA[p] = b.A; beforeV[p] = b.Speed; beforeW[p] = b.W; } }

        // ---- When the host knows better. Slip is for places, so here the first number is along, the second and third the way round

        static Vector3 Between(Race a, Race b, int p, float t)
        {
            Rider x = a.Riders[p], y = b.Riders[p];
            float s = Mathf.Lerp(x.S, y.S, t), r = Mathf.LerpAngle(x.A, y.A, t);
            return new Vector3(s, r, 0f);
        }
        void Foresight.IPicture<Race>.Mark(Race a, Race b, float t) { for (int p = 0; p < 2; p++) slip[p].Mark(Between(a, b, p, t)); }
        void Foresight.IPicture<Race>.Settle(Race a, Race b, float t) { for (int p = 0; p < 2; p++) { slip[p].Settle(Between(a, b, p, t), 1000f); var by = slip[p].By; by.y = Track.Wrap(by.y); slip[p].By = Mathf.Abs(by.x) > 40f ? Vector3.zero : by; } }
        void Foresight.IPicture<Race>.Fade(float left) { for (int p = 0; p < 2; p++) slip[p].Fade(left); }

        // ----

        /// <summary>Whose colour somebody has: whoever sits here is blue. For somebody who only watches, that is Player 1.</summary>
        int Slot(int p) => watching ? p : p == Me ? 0 : 1;

        float Luck(float a, float b) => a + (b - a) * (float)luck.NextDouble();

        public void Happen(Race g, in Moment m)
        {
            var b = g.Riders[m.Who];
            bool mine = m.Who == Me;
            switch (m.Kind)
            {
                case Ev.Pad:
                    for (int i = 0; i < pads.Length; i++) if (Mathf.Abs(Track.Pads[i].S - b.S) < 30f) pads[i] = 1f;
                    break;
                case Ev.Smash:
                    var gate = Track.Gates[Mathf.Min(m.N, Track.Gates.Length - 1)];
                    Track.At(gate.S, out var p, out var t, out var u, out var n);
                    for (int i = 0; i < 70; i++)
                    {
                        float a = b.A + Luck(-50f, 50f), r = Luck(0.36f, 0.96f) * Track.R;
                        if (!gate.Hits(a, g.Time, 0f)) continue;
                        Vector3 at = Track.Point(gate.S, a, r), away = at - Track.Point(gate.S, b.A, Track.R - 1.5f);
                        Throw(at, t * (b.V * Rules.Mph * Luck(0.5f, 1.15f)) + away.normalized * Luck(6f, 26f) + u * Luck(-4f, 10f), Luck(0.35f, 1.15f), Luck(0.7f, 1.3f), HalfLook.Yellow);
                    }
                    if (mine) Eye.Shake(0.9f);
                    break;
                case Ev.Touch:
                    Sparks(b, 1 - Slot(m.Who), 26, 0.55f, 1f, 14f);
                    if (mine) Eye.Shake(0.7f);
                    break;
                case Ev.Boom:
                    ring = 0f; ringOf = m.Who;
                    if (mine) { Eye.Shake(1f); Eye.Picture.White = 0.3f; }
                    break;
                case Ev.Top: if (mine) Eye.Shake(0.6f); break;
                case Ev.Dash: Sparks(b, Slot(m.Who), 16, 0.35f, 0.75f, 8f); if (mine) Eye.Shake(0.5f); break;
                case Ev.Knock:
                    Sparks(b, 0, 16, 0.7f, 1.05f, 22f); Sparks(b, 1, 16, 0.7f, 1.05f, 22f);
                    Eye.Shake(mine ? 1f : 0.6f);
                    break;
            }
        }

        /// <summary>Splinters of light from a bike. slow, fast: how fast they go along, as parts of its own speed. wild: how far they fly apart.</summary>
        void Sparks(Rider b, int slot, int many, float slow, float fast, float wild)
        {
            var c = HalfLook.Light[slot];
            Track.At(b.S, out _, out var on, out _, out _);
            for (int i = 0; i < many; i++) Throw(Track.Point(b.S + Luck(-3f, 2f), b.A + Luck(-3f, 3f), Track.R - Luck(0.2f, 2.4f)), on * (b.V * Rules.Mph * Luck(slow, fast)) + new Vector3(Luck(-1f, 1f), Luck(-1f, 1f), Luck(-1f, 1f)) * wild, Luck(0.12f, 0.4f), Luck(0.3f, 0.7f), new Color32((byte)(c.x * 255f), (byte)(c.y * 255f), (byte)(c.z * 255f), 0));
        }

        void Throw(Vector3 at, Vector3 speed, float size, float lasts, Color32 color)
        {
            if (bits.Count > 260) bits.RemoveAt(0);
            var round = new Vector3(Luck(-1f, 1f), Luck(-1f, 1f), Luck(-1f, 1f));
            bits.Add(new Bit { At = at, Speed = speed, Size = size, Left = lasts, Color = color, Round = round.sqrMagnitude < 0.01f ? Vector3.up : round.normalized, Turn = Luck(0f, 360f), Spin = Luck(-900f, 900f) });
        }

        /// <summary>blend: how far from the last step to this one.</summary>
        public void Draw(Race g, float blend, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                var b = g.Riders[p];
                if (!placed) { beforeS[p] = b.S; beforeA[p] = b.A; beforeV[p] = b.Speed; beforeW[p] = b.W; slip[p].Fade(0f); }
                S[p] = Mathf.Lerp(beforeS[p], b.S, blend) + slip[p].By.x;
                A[p] = Track.Wrap(Mathf.LerpAngle(beforeA[p], b.A, blend) + slip[p].By.y);
                V[p] = Mathf.Lerp(beforeV[p], b.Speed, blend);
                round[p] = Mathf.Lerp(beforeW[p], b.W, blend);
                lean[p] = Mathf.Clamp(round[p] * 0.14f, -30f, 30f);
                heat[p] = Mathf.MoveTowards(heat[p], b.Dashing ? 1f : 0f, dt * (b.Dashing ? 12f : 3f));
            }
            if (watching)
            {
                // Whoever is behind sees both
                swap += dt;
                int back = S[0] < S[1] ? 0 : 1;
                if (!placed) Me = 0;
                else if (back != Me && Mathf.Abs(S[0] - S[1]) > 25f && swap > 4f) { Me = back; swap = 0f; Eye.Behind(S[Me], A[Me]); }
            }
            int you = Me;
            if (!placed) Eye.Behind(S[you], A[you]);

            // The middle of the world goes along, so that numbers stay small
            zero = Track.P[Mathf.Clamp(Mathf.FloorToInt(S[you] / 400f) * 80, 0, Track.P.Length - 1)];
            road.Draw(S[you], g.Time + (blend - 1f) * Rules.Dt, g.Broken, zero, !placed);
            for (int p = 0; p < 2; p++) Bike(p);
            Eye.Follow(S[you], A[you], V[you], zero, dt);
            Eye.Picture.White = Mathf.MoveTowards(Eye.Picture.White, 0f, dt * 1.1f);

            float shut = Track.Tunnel(S[you]);
            var sun = HalfLook.Sun(S[you], shut);
            Shader.SetGlobalVector(sunId, new Vector4(sun.x, sun.y, sun.z, shut));
            Shader.SetGlobalVector(farId, new Vector4(900f, 1080f, S[Me], 0f));
            Shader.SetGlobalVectorArray(colorId, HalfLook.Light);
            Ways(g, 0); Ways(g, 1);
            Shader.SetGlobalVectorArray(bikeId, b4);
            Shader.SetGlobalVectorArray(wayId, way);
            Arrows(dt);
            Lights(g, dt);
            Pieces(dt);
            placed = true;
        }

        void Bike(int p)
        {
            Track.At(S[p], out _, out var t, out _, out _);
            Vector3 up = Track.Inward(S[p], A[p]), right = Vector3.Cross(up, t).normalized;
            float l = lean[p] * Mathf.Deg2Rad;
            // It points where it goes, so that its light comes straight out of the back of it
            t = (t + right * Mathf.Clamp(round[p] * Mathf.Deg2Rad * Track.R / Mathf.Max(40f, V[p] * Rules.Mph), -0.4f, 0.4f)).normalized;
            var go = bikes[p];
            go.transform.localPosition = Track.Point(S[p], A[p], Track.R - 0.05f) - zero;
            go.transform.localRotation = Quaternion.LookRotation(t, up * Mathf.Cos(l) + right * Mathf.Sin(l));
            go.GetComponent<MeshRenderer>().sharedMaterial = coats[Slot(p)];
            coats[Slot(p)].SetFloat("_Heat", heat[p]);
        }

        /// <summary>Tells the shaders where the light of one of them stands.</summary>
        void Ways(Race g, int p)
        {
            int slot = Slot(p);
            var b = g.Riders[p];
            b4[slot] = new Vector4(S[p], A[p], b.Trail, Mathf.Clamp01((S[p] - Rules.Start - 3f) / 20f));
            // While it is being put right (online) a bike may be shown ahead of where its light has got to
            int last = Mathf.FloorToInt(S[p] / Rider.Every), there = Mathf.FloorToInt(b.S / Rider.Every);
            float a = A[p];
            for (int i = 0; i < 64; i++)
            {
                int k = last - Mathf.Min(i, 62);
                if (k <= there) a += Track.Wrap(b.Way(Mathf.Max(0, k)) - a);
                int at = slot * 16 + i / 4;
                var four = way[at];
                four[i % 4] = a;
                way[at] = four;
            }
        }

        /// <summary>The same as in the shader.</summary>
        float Way(int slot, float s)
        {
            float x = Mathf.Floor(b4[slot].x / Rider.Every) - s / Rider.Every;
            if (x < 0f) { float part = b4[slot].x / Rider.Every; return Mathf.Lerp(way[slot * 16].x, b4[slot].y, -x / Mathf.Max(part - Mathf.Floor(part), 0.0001f)); }
            int i = Mathf.Min((int)x, 62), j = i + 1;
            return Mathf.Lerp(way[slot * 16 + i / 4][i % 4], way[slot * 16 + j / 4][j % 4], x - i);
        }

        void Arrows(float dt)
        {
            int n = 0;
            for (int i = 0; i < pads.Length && n < arrows.Length; i++)
            {
                pads[i] = Mathf.MoveTowards(pads[i], 0f, dt * 1.6f);
                if (Bare || Track.Pads[i].S < S[Me] - 40f || Track.Pads[i].S > S[Me] + 1100f) continue;
                arrows[n++] = new Vector4(Track.Pads[i].S, Track.Pads[i].A, pads[i], 1f);
            }
            for (; n < arrows.Length; n++) arrows[n] = new Vector4(-1e6f, 0f, 0f, 0f);
            Shader.SetGlobalVectorArray(padId, arrows);
        }

        void Lights(Race g, float dt)
        {
            heap.Clear();
            for (int slot = 0; slot < 2; slot++)
            {
                const float step = 2.5f;
                float s0 = b4[slot].x, far = b4[slot].z;
                int last = -1, p = Slot(0) == slot ? 0 : 1;
                float l = lean[p] * Mathf.Deg2Rad;
                for (float d = 1.2f; d < far; d += d < 12f ? 0.6f : step)
                {
                    float s = s0 - d, a = Way(slot, s);
                    if (s < Rules.Start) break;
                    int low = heap.Corner(Track.Point(s, a, Track.R) - zero, Vector3.up, new Vector4(0f, d, slot, 1f));
                    // Close to the bike it leans as the bike does, and is no higher than the middle of its wheel
                    float with = l * (1f - Track.Ease((d - 2f) / 14f));
                    Track.At(s, out _, out var t, out _, out _);
                    Vector3 up = Track.Inward(s, a), right = Vector3.Cross(up, t).normalized;
                    heap.Corner(Track.Point(s, a, Track.R) + (up * Mathf.Cos(with) + right * Mathf.Sin(with)) * (Rules.High * Mathf.Lerp(0.45f, 1f, Track.Ease((d - 1.2f) / 8f))) - zero, Vector3.up, new Vector4(1f, d, slot, 1f));
                    if (last >= 0) heap.Four(last, low, low + 1, last + 1);
                    last = low;
                }
            }
            // The ring round whoever breaks the sound barrier
            ring += dt;
            const float lasts = 0.55f;
            if (ring < lasts)
            {
                float k = ring / lasts, r = 1.5f + 13f * Mathf.Sqrt(k), wide = 1.4f * (1f - k) + 0.1f, s = S[ringOf] - 1f;
                Track.At(s, out _, out _, out var u, out var n);
                var middle = Track.Point(s, A[ringOf], Track.R - 1.4f) - zero;
                int first = heap.Count;
                for (int i = 0; i <= 48; i++)
                {
                    float a = i / 48f * Mathf.PI * 2f;
                    var way = u * Mathf.Cos(a) + n * Mathf.Sin(a);
                    var kind = new Vector4(0f, 0f, 2f, 0.85f * (1f - k));
                    heap.Corner(middle + way * r, Vector3.up, kind);
                    kind.x = 1f;
                    heap.Corner(middle + way * (r + wide), Vector3.up, kind);
                    if (i > 0) { int q = first + i * 2; heap.Four(q - 2, q - 1, q + 1, q); }
                }
            }
            heap.Into(light, true);
        }

        void Pieces(float dt)
        {
            heap.Clear();
            var kind = new Vector4(0f, 0f, 0f, (float)Kind.Piece);
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                b.Left -= dt;
                if (b.Left <= 0f) { bits.RemoveAt(i); continue; }
                b.At += b.Speed * dt; b.Speed += Vector3.down * (14f * dt); b.Turn += b.Spin * dt;
                bits[i] = b;
                var turn = Quaternion.AngleAxis(b.Turn, b.Round);
                float size = b.Size * Mathf.Min(1f, b.Left * 5f);
                Vector3 x = turn * Vector3.right * size, y = turn * Vector3.up * (size * 0.7f), at = b.At - zero;
                heap.Flat(at - x - y, at + x - y * 0.6f, at + x * 0.7f + y, at - x * 0.8f + y * 0.8f, kind, kind, kind, kind, b.Color);
            }
            heap.Into(pieces, true);
        }

        /// <summary>Where a bike is in the picture: 0 to 1, from the bottom left. z: how far away.</summary>
        public Vector3 Seen(int p) => Eye.Seen(Track.Point(S[p], A[p], Track.R - 3.4f) - zero + root.position);
    }
}
