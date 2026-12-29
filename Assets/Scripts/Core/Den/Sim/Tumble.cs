using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// The blocks of the Wobbly Tower, coming down: boxes that hit each other, the table, the floor and whoever sits there, until they
    /// lie still. Only to be looked at: nothing depends on where they end up, so every machine may have its own heap.
    /// </summary>
    public sealed class Tumble
    {
        /// <summary>Seconds until they lie, and until nothing moves any more, whatever happens.</summary>
        public const float Whole = 3.6f, Last = 6f;
        const int Fixed = 3, All = Tower.Blocks + Fixed, Full = 1600, Rounds = 9;
        const float Beat = 1f / 120f, Gravity = 5.4f, Rub = 0.42f, Skin = 0.0009f; // a little slower than it really is, to be seen

        struct Touch
        {
            public int A, B;          // B < 0: the floor
            public Vector3 N, T, U, Ra, Rb;
            public float Mn, Mt, Mu, Pn, Pt, Pu, Bias;
        }

        readonly Vector3[] at = new Vector3[All], half = new Vector3[All], move = new Vector3[All], spin = new Vector3[All], ease = new Vector3[All];
        readonly Vector3[] ax = new Vector3[All], ay = new Vector3[All], az = new Vector3[All];
        readonly Quaternion[] turn = new Quaternion[All];
        readonly float[] light = new float[All], round = new float[All], quiet = new float[All]; // one over what it weighs; how far its corners are; since its last bang
        readonly Touch[] touches = new Touch[Full];
        Vector3[] clip = new Vector3[16], cut = new Vector3[16];
        int n, count;
        float due, fastest;

        /// <summary>How long it has been coming down.</summary>
        public float Clock { get; private set; } = Last;
        /// <summary>How many hard knocks there were in the last step, and how hard the hardest was.</summary>
        public int Knocks { get; private set; }
        public float Loud { get; private set; }

        public Vector3 At(int i) => at[Fixed + i];
        public Quaternion Turn(int i) => turn[Fixed + i];

        public Tumble()
        {
            var table = Floor.Thing("GameTable");
            Still(0, new Vector3(table.At.x, Floor.TableTop - 0.06f, table.At.y), new Vector3(table.Half.x, 0.06f, table.Half.y));
            int k = 1;
            foreach (var s in Floor.Seats) if (s.Kind == Rest.Stool && k < Fixed) Still(k++, new Vector3(s.At.x, Floor.NookUp + 0.95f, s.At.y), new Vector3(0.10f, 0.65f, 0.12f)); // whoever sits there
        }

        void Still(int i, Vector3 where, Vector3 size)
        {
            at[i] = where; half[i] = size; turn[i] = Quaternion.identity; round[i] = size.magnitude;
            ax[i] = Vector3.right; ay[i] = Vector3.up; az[i] = Vector3.forward;
        }

        /// <summary>None of them has gone anywhere yet. Then Put, for each.</summary>
        public void Begin() { n = 0; Clock = due = 0f; Knocks = 0; Loud = 0f; }

        /// <summary>One more block: where it is, and how it moves.</summary>
        public void Put(Vector3 where, Quaternion how, Vector3 going, Vector3 turning)
        {
            if (n >= Tower.Blocks) return;
            int i = Fixed + n++;
            at[i] = where; turn[i] = how; move[i] = going; spin[i] = turning; quiet[i] = 0f;
            half[i] = new Vector3(Tower.Long, Tower.High, Tower.Wide) * 0.5f - Vector3.one * 0.0002f;
            round[i] = half[i].magnitude;
            light[i] = 1f;
            Vector3 h = half[i], q = new Vector3(h.x * h.x, h.y * h.y, h.z * h.z) / 3f;
            ease[i] = new Vector3(1f / (q.y + q.z), 1f / (q.x + q.z), 1f / (q.x + q.y));
        }

        /// <summary>This one isn't quite there yet: it's still where somebody let go of it.</summary>
        public void Lift(int i, Vector3 where, Quaternion how) { at[Fixed + i] = where; turn[Fixed + i] = how; }

        /// <summary>The tower as it stands, going over that way.</summary>
        public void Begin(Tower tower, int way, int pulled, int side, float far)
        {
            Begin();
            tower.Breaks(way, out int level, out Vector3 round, out Vector3 axis);
            const float fast = 0.5f; // radians a second
            for (int c = 0; c < Tower.Cells; c++)
            {
                if (!tower.Has(c)) continue;
                Vector3 p; Quaternion q;
                if (c == pulled) tower.Slid(c, side, far, out p, out q); else tower.Where(c, out p, out q);
                bool goes = c / 3 >= level;
                Put(p, q, goes ? Vector3.Cross(axis, p - round) * fast : Vector3.zero, goes ? axis * fast : Vector3.zero);
            }
        }

        public void Step(float dt)
        {
            Knocks = 0; Loud = 0f;
            due = Mathf.Min(due + dt, 0.1f);
            for (; due >= Beat; due -= Beat)
            {
                if (Clock >= Last || Clock >= Whole && fastest < 0.0009f) { due = 0f; return; } // one or the other may take longer to roll off the table
                Go(Beat); Clock += Beat;
            }
        }

        // ------------------------------------------------------------------ one beat

        void Go(float dt)
        {
            int end = Fixed + n;
            float slow = Mathf.Exp(-dt * (0.3f + 7f * Mathf.Clamp01((Clock - 2f) / (Whole - 2f)))); // it does come to rest
            for (int i = Fixed; i < end; i++)
            {
                move[i].y -= Gravity * dt;
                move[i] *= slow; spin[i] *= slow;
                quiet[i] += dt;
                Quaternion q = turn[i];
                ax[i] = q * Vector3.right; ay[i] = q * Vector3.up; az[i] = q * Vector3.forward;
            }
            count = 0; fastest = 0f;
            for (int i = Fixed; i < end; i++)
            {
                Ground(i);
                for (int k = 0; k < i; k++)
                {
                    Vector3 d = at[i] - at[k];
                    if (k >= Fixed) { float r = round[i] + round[k]; if (d.x * d.x + d.y * d.y + d.z * d.z > r * r) continue; }
                    else if (Mathf.Abs(d.x) > half[k].x + round[i] || Mathf.Abs(d.y) > half[k].y + round[i] || Mathf.Abs(d.z) > half[k].z + round[i]) continue;
                    Meet(k, i, d);
                }
            }
            for (int k = 0; k < count; k++) Ready(ref touches[k], dt);
            for (int r = 0; r < Rounds; r++) for (int k = 0; k < count; k++) Solve(ref touches[r % 2 == 0 ? k : count - 1 - k]);
            for (int i = Fixed; i < end; i++)
            {
                at[i] += move[i] * dt;
                fastest = Mathf.Max(fastest, move[i].sqrMagnitude);
                Vector3 w = spin[i];
                float a = w.magnitude * dt;
                if (a > 1e-7f) turn[i] = Neat(Q.Axis(a * Mathf.Rad2Deg, w.x * dt / a, w.y * dt / a, w.z * dt / a) * turn[i]);
            }
        }

        static Quaternion Neat(Quaternion q)
        {
            float k = 1f / Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return new Quaternion(q.x * k, q.y * k, q.z * k, q.w * k);
        }

        void Add(int a, int b, Vector3 normal, Vector3 where, float gap)
        {
            if (count >= Full) return;
            ref Touch t = ref touches[count++];
            t.A = a; t.B = b; t.N = normal; t.Ra = where - at[a]; t.Rb = b < 0 ? Vector3.zero : where - at[b];
            t.Bias = gap; t.Pn = t.Pt = t.Pu = 0f;
        }

        /// <summary>The floor, or the rug under the table.</summary>
        void Ground(int i)
        {
            if (at[i].y > Floor.NookUp + 0.08f) return;
            float x = at[i].x - Floor.NookX, z = at[i].z - Floor.NookZ, floor = Floor.NookUp + (x * x + z * z < 0.80f * 0.80f ? 0.0105f : 0f);
            for (int c = 0; c < 8; c++)
            {
                Vector3 p = at[i] + ax[i] * ((c & 1) == 0 ? half[i].x : -half[i].x) + ay[i] * ((c & 2) == 0 ? half[i].y : -half[i].y) + az[i] * ((c & 4) == 0 ? half[i].z : -half[i].z);
                if (p.y < floor + Skin) Add(i, -1, Vector3.down, p, p.y - floor);
            }
        }

        Vector3 Axis(int i, int k) => k == 0 ? ax[i] : k == 1 ? ay[i] : az[i];
        static float Part(Vector3 v, int k) => k == 0 ? v.x : k == 1 ? v.y : v.z;
        float Shadow(int i, Vector3 on) => half[i].x * Mathf.Abs(Vector3.Dot(ax[i], on)) + half[i].y * Mathf.Abs(Vector3.Dot(ay[i], on)) + half[i].z * Mathf.Abs(Vector3.Dot(az[i], on));

        /// <summary>Where two boxes touch, if they do. d: from the first to the second.</summary>
        void Meet(int a, int b, Vector3 d)
        {
            float face = float.MinValue, edge = float.MinValue;
            int best = -1, ea = 0, eb = 0;
            Vector3 normal = Vector3.zero, along = Vector3.zero;
            for (int k = 0; k < 6; k++)
            {
                bool first = k < 3;
                Vector3 n = Axis(first ? a : b, k % 3);
                float far = Vector3.Dot(d, n), gap = Mathf.Abs(far) - Part(half[first ? a : b], k % 3) - Shadow(first ? b : a, n);
                if (gap > Skin) return;
                if (gap > face + (k == 3 ? 0.0002f : 0f)) { face = gap; best = k; normal = far < 0f ? -n : n; }
            }
            for (int i = 0; i < 3; i++)
                for (int k = 0; k < 3; k++)
                {
                    Vector3 n = Vector3.Cross(Axis(a, i), Axis(b, k));
                    float size = n.magnitude;
                    if (size < 0.05f) continue;
                    n /= size;
                    float far = Vector3.Dot(d, n), gap = Mathf.Abs(far) - Shadow(a, n) - Shadow(b, n);
                    if (gap > Skin) return;
                    if (gap > edge) { edge = gap; ea = i; eb = k; along = far < 0f ? -n : n; }
                }
            if (edge > face * 0.9f + 0.0004f) Edges(a, b, ea, eb, along, edge);
            else Faces(a, b, best, normal);
        }

        void Edges(int a, int b, int i, int k, Vector3 n, float gap)
        {
            Vector3 p = at[a], q = at[b], u = Axis(a, i), v = Axis(b, k);
            for (int e = 0; e < 3; e++)
            {
                if (e != i) { Vector3 x = Axis(a, e); p += x * (Vector3.Dot(x, n) > 0f ? Part(half[a], e) : -Part(half[a], e)); }
                if (e != k) { Vector3 x = Axis(b, e); q -= x * (Vector3.Dot(x, n) > 0f ? Part(half[b], e) : -Part(half[b], e)); }
            }
            float uv = Vector3.Dot(u, v), even = 1f - uv * uv;
            Vector3 w = q - p;
            float s = even < 0.001f ? 0f : (Vector3.Dot(w, u) - uv * Vector3.Dot(w, v)) / even, t = even < 0.001f ? 0f : (uv * Vector3.Dot(w, u) - Vector3.Dot(w, v)) / even;
            Add(a, b, n, (p + u * s + q + v * t) * 0.5f, gap);
        }

        /// <summary>One face lies on another: what's left of the smaller one within the edges of the other. axis: whose face it is, and which.</summary>
        void Faces(int a, int b, int axis, Vector3 normal)
        {
            bool first = axis < 3;
            int r = first ? a : b, o = first ? b : a, k = axis % 3;
            Vector3 n = first ? normal : -normal; // out of the face
            // The face across from it.
            int turned = 0;
            float most = -1f;
            for (int e = 0; e < 3; e++) { float v = Mathf.Abs(Vector3.Dot(Axis(o, e), n)); if (v > most) { most = v; turned = e; } }
            Vector3 f = Axis(o, turned);
            Vector3 mid = at[o] + f * (Vector3.Dot(f, n) > 0f ? -Part(half[o], turned) : Part(half[o], turned));
            int e1 = (turned + 1) % 3, e2 = (turned + 2) % 3, many = 4;
            Vector3 x = Axis(o, e1) * Part(half[o], e1), y = Axis(o, e2) * Part(half[o], e2);
            clip[0] = mid + x + y; clip[1] = mid - x + y; clip[2] = mid - x - y; clip[3] = mid + x - y;
            for (int s = 0; s < 4 && many > 0; s++)
            {
                int side = (k + 1 + s / 2) % 3;
                Vector3 to = s % 2 == 0 ? Axis(r, side) : -Axis(r, side);
                float edge = Vector3.Dot(to, at[r]) + Part(half[r], side);
                int kept = 0;
                Vector3 last = clip[many - 1];
                float was = Vector3.Dot(to, last) - edge;
                for (int i = 0; i < many; i++)
                {
                    Vector3 p = clip[i];
                    float now = Vector3.Dot(to, p) - edge;
                    if (now <= 0f != was <= 0f) cut[kept++] = last + (p - last) * (was / (was - now));
                    if (now <= 0f) cut[kept++] = p;
                    last = p; was = now;
                }
                many = kept;
                var swap = clip; clip = cut; cut = swap;
            }
            float top = Vector3.Dot(n, at[r]) + Part(half[r], k);
            for (int i = 0; i < many; i++)
            {
                float gap = Vector3.Dot(n, clip[i]) - top;
                if (gap < Skin) Add(a, b, normal, clip[i] - n * (gap * 0.5f), gap);
            }
        }

        // ------------------------------------------------------------------ knocks

        Vector3 Lazy(int i, Vector3 v) => ax[i] * (Vector3.Dot(ax[i], v) * ease[i].x) + ay[i] * (Vector3.Dot(ay[i], v) * ease[i].y) + az[i] * (Vector3.Dot(az[i], v) * ease[i].z);

        float Weight(in Touch t, Vector3 way)
        {
            float k = light[t.A] + (t.B >= 0 ? light[t.B] : 0f);
            if (light[t.A] > 0f) { Vector3 c = Vector3.Cross(t.Ra, way); k += Vector3.Dot(c, Lazy(t.A, c)); }
            if (t.B >= 0 && light[t.B] > 0f) { Vector3 c = Vector3.Cross(t.Rb, way); k += Vector3.Dot(c, Lazy(t.B, c)); }
            return k > 0f ? 1f / k : 0f;
        }

        /// <summary>How the second one moves as the first one sees it, where they touch.</summary>
        Vector3 Past(in Touch t)
        {
            Vector3 v = -(move[t.A] + Vector3.Cross(spin[t.A], t.Ra));
            return t.B < 0 ? v : v + move[t.B] + Vector3.Cross(spin[t.B], t.Rb);
        }

        void Push(in Touch t, Vector3 by)
        {
            if (light[t.A] > 0f) { move[t.A] -= by * light[t.A]; spin[t.A] -= Lazy(t.A, Vector3.Cross(t.Ra, by)); }
            if (t.B >= 0 && light[t.B] > 0f) { move[t.B] += by * light[t.B]; spin[t.B] += Lazy(t.B, Vector3.Cross(t.Rb, by)); }
        }

        void Ready(ref Touch t, float dt)
        {
            Vector3 n = t.N;
            t.T = (Mathf.Abs(n.x) > 0.6f ? new Vector3(n.y, -n.x, 0f) : new Vector3(0f, n.z, -n.y)).normalized;
            t.U = Vector3.Cross(n, t.T);
            t.Mn = Weight(t, n); t.Mt = Weight(t, t.T); t.Mu = Weight(t, t.U);
            float gap = t.Bias, fast = Vector3.Dot(Past(t), n);
            t.Bias = gap > 0f ? gap / dt : gap > -0.0003f ? 0f : Mathf.Max(-0.35f, (gap + 0.0003f) * 0.18f / dt); // at most this fast towards each other, or out of each other
            if (fast > -0.3f) return;
            t.Bias = Mathf.Min(t.Bias, fast * 0.22f); // it bounces a bit
            int own = light[t.A] > 0f ? t.A : t.B, other = t.B >= 0 ? t.B : own;
            if (quiet[own] < 0.09f && quiet[other] < 0.09f) return;
            quiet[own] = quiet[other] = 0f;
            Knocks++;
            Loud = Mathf.Max(Loud, -fast);
        }

        void Solve(ref Touch t)
        {
            float was = t.Pn;
            t.Pn = Mathf.Max(0f, was - (Vector3.Dot(Past(t), t.N) + t.Bias) * t.Mn);
            Push(t, t.N * (t.Pn - was));
            float most = Rub * t.Pn;
            Vector3 v = Past(t);
            was = t.Pt; t.Pt = Mathf.Clamp(was - Vector3.Dot(v, t.T) * t.Mt, -most, most);
            float also = t.Pu; t.Pu = Mathf.Clamp(also - Vector3.Dot(v, t.U) * t.Mu, -most, most);
            Push(t, t.T * (t.Pt - was) + t.U * (t.Pu - also));
        }
    }
}
