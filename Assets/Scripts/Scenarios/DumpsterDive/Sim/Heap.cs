using System;
using UnityEngine;

namespace Dump.Sim
{
    /// <summary>One loose piece of rubbish.</summary>
    public struct Thing
    {
        public Kind Kind;
        public Vector3 At, Going, Spin;
        public Quaternion Turn;
        public bool Awake;
        /// <summary>Burnt, or on its way into the fire: nothing touches it any more.</summary>
        public bool Gone;
        /// <summary>It isn't where the round began.</summary>
        public bool Moved;
        /// <summary>Whose hand it is in: 0, 1, or -1 for nobody's.</summary>
        public int Hand;
        /// <summary>Who sent it flying, while it can still hurt the other one. Otherwise -1.</summary>
        public int From;
        public float Flew, Still, Quiet;
        /// <summary>On its way into the fire: how far (0 to 1), where from, and for whom.</summary>
        public float Feed;
        public Vector3 FeedFrom;
    }

    /// <summary>
    /// The loose rubbish: about a thousand things that can be waded through, picked up, thrown and fallen into. Each is a few balls
    /// (see Junk), pushed apart wherever they overlap. What has come to rest sleeps, and costs nothing until somebody disturbs it.
    /// </summary>
    public sealed class Heap
    {
        const float Slop = 0.008f, Push = 0.16f, PushMost = 1.6f, Doze = 0.55f, Cell = 0.9f;
        const int Turns = 7, Columns = 52, Rows = 42, MostContacts = 8192;

        public Thing[] Things = new Thing[0];
        public int Count => Things.Length;
        public int AwakeCount { get; private set; }
        /// <summary>Told when something lands or is knocked hard enough to hear: which, and how fast.</summary>
        public Action<int, float> Knock;

        readonly Pit pit;
        Vector3[] balls = new Vector3[0]; // where every ball of everything is now, MostBalls to each
        int[] head = new int[Columns * Rows], next = new int[0], cell = new int[0], awake = new int[0];

        struct Touch { public int A, B; public Vector3 N, Ra, Rb, Jt; public float Mass, MassT, Want, Jn, Rough; }
        readonly Touch[] touches = new Touch[MostContacts];
        int touching;

        public Heap(Pit pit) { this.pit = pit; }

        // ---------------------------------------------------------------- where things are

        static int CellOf(Vector3 p) => Mathf.Clamp((int)((p.x + Columns * Cell * 0.5f) / Cell), 0, Columns - 1) + Columns * Mathf.Clamp((int)((p.z + Rows * Cell * 0.5f) / Cell), 0, Rows - 1);

        public void Fill(System.Collections.Generic.List<Laid> laid)
        {
            Things = new Thing[laid.Count];
            balls = new Vector3[laid.Count * Junk.MostBalls];
            next = new int[laid.Count]; cell = new int[laid.Count]; awake = new int[laid.Count];
            for (int i = 0; i < head.Length; i++) head[i] = -1;
            for (int i = 0; i < Things.Length; i++)
            {
                Things[i] = new Thing { Kind = laid[i].Kind, At = laid[i].At, Turn = laid[i].Turn, Hand = -1, From = -1 };
                cell[i] = -1;
                Settle(i);
            }
        }

        /// <summary>Call after moving something: works out where its balls are.</summary>
        public void Settle(int i)
        {
            ref var t = ref Things[i];
            var shape = Junk.Of(t.Kind).Balls;
            for (int k = 0, at = i * Junk.MostBalls; k < shape.Length; k++) balls[at + k] = t.At + t.Turn * (Vector3)shape[k];
            int c = CellOf(t.At);
            if (c == cell[i]) return;
            Unlink(i);
            cell[i] = c;
            next[i] = head[c];
            head[c] = i;
        }

        void Unlink(int i)
        {
            if (cell[i] < 0) return;
            if (head[cell[i]] == i) head[cell[i]] = next[i];
            else
            {
                int k = head[cell[i]];
                while (next[k] != i) k = next[k];
                next[k] = next[i];
            }
            cell[i] = -1;
        }

        public Vector3 Ball(int i, int k) => balls[i * Junk.MostBalls + k];

        /// <summary>Goes through everything near a spot: for (int i = Near(p, out var w); i >= 0; i = w.Next()).</summary>
        public Walk Near(Vector3 p, float r) => new Walk(this, p, r);
        public struct Walk
        {
            readonly Heap h; readonly int x0, x1, z1; int x, z, i;
            public Walk(Heap h, Vector3 p, float r)
            {
                this.h = h;
                x0 = Mathf.Clamp((int)((p.x - r + Columns * Cell * 0.5f) / Cell), 0, Columns - 1); x1 = Mathf.Clamp((int)((p.x + r + Columns * Cell * 0.5f) / Cell), 0, Columns - 1);
                z = Mathf.Clamp((int)((p.z - r + Rows * Cell * 0.5f) / Cell), 0, Rows - 1); z1 = Mathf.Clamp((int)((p.z + r + Rows * Cell * 0.5f) / Cell), 0, Rows - 1);
                x = x0;
                i = h.head[z * Columns + x];
            }
            /// <summary>The next one, or -1.</summary>
            public int Next()
            {
                while (i < 0)
                {
                    if (++x > x1) { x = x0; if (++z > z1) return -1; }
                    i = h.head[z * Columns + x];
                }
                int n = i;
                i = h.next[i];
                return n;
            }
        }

        // ---------------------------------------------------------------- waking and taking away

        public void Wake(int i)
        {
            ref var t = ref Things[i];
            t.Still = 0f;
            if (t.Awake || t.Gone) return;
            t.Awake = t.Moved = true;
            t.Going = t.Spin = Vector3.zero;
        }

        /// <summary>Wakes whatever leans on something, before that is taken away.</summary>
        public void Rouse(int i)
        {
            ref var t = ref Things[i];
            float r = Junk.Of(t.Kind).Size;
            var w = Near(t.At, r + 0.45f);
            for (int j = w.Next(); j >= 0; j = w.Next())
                if (j != i && Things[j].Hand < 0 && !Things[j].Gone && Close(i, j, 0.03f)) Wake(j);
        }

        bool Close(int i, int j, float gap)
        {
            Junk a = Junk.Of(Things[i].Kind), b = Junk.Of(Things[j].Kind);
            float far = a.Size + b.Size + gap;
            if ((Things[i].At - Things[j].At).sqrMagnitude > far * far) return false;
            for (int k = 0; k < a.Balls.Length; k++)
                for (int l = 0; l < b.Balls.Length; l++)
                {
                    float r = a.Balls[k].w + b.Balls[l].w + gap;
                    if ((Ball(i, k) - Ball(j, l)).sqrMagnitude < r * r) return true;
                }
            return false;
        }

        /// <summary>Out of the way for good (or until it is put back).</summary>
        public void Remove(int i) { Things[i].Gone = true; Things[i].Awake = false; Unlink(i); }
        public void Return(int i) { Things[i].Gone = false; Settle(i); Wake(i); }

        /// <summary>How high the loose rubbish reaches round a spot. Only counts what is under `below`.</summary>
        public float Top(Vector3 p, float wide, float below)
        {
            float top = -99f;
            var w = Near(p, wide + 0.4f);
            for (int i = w.Next(); i >= 0; i = w.Next())
            {
                ref var t = ref Things[i];
                if (t.Hand >= 0 || t.Going.sqrMagnitude > 4f) continue;
                var shape = Junk.Of(t.Kind).Balls;
                for (int k = 0; k < shape.Length; k++)
                {
                    var b = Ball(i, k);
                    float r = shape[k].w, x = b.x - p.x, z = b.z - p.z, off = Mathf.Max(0f, Mathf.Sqrt(x * x + z * z) - wide);
                    if (off >= r || b.y > below) continue;
                    top = Mathf.Max(top, b.y + Mathf.Sqrt(r * r - off * off));
                }
            }
            return top;
        }

        // ---------------------------------------------------------------- one step

        public void Step(float dt)
        {
            int n = 0;
            for (int i = 0; i < Things.Length; i++)
            {
                ref var t = ref Things[i];
                if (!t.Awake || t.Gone || t.Hand >= 0) continue;
                awake[n++] = i;
                t.Going.y -= Rules.Gravity * dt;
                t.Quiet -= dt;
                if (t.From >= 0) t.Flew += dt;
            }
            AwakeCount = n;
            touching = 0;
            for (int q = 0; q < n; q++) Gather(awake[q], dt);
            for (int turn = 0; turn < Turns; turn++)
                for (int c = 0; c < touching; c++) Solve(ref touches[c]);
            for (int q = 0; q < n; q++) Move(awake[q], dt);
        }

        void Gather(int i, float dt)
        {
            ref var t = ref Things[i];
            var j = Junk.Of(t.Kind);
            float hard = 0f;
            for (int k = 0; k < j.Balls.Length; k++)
            {
                var p = Ball(i, k);
                float r = j.Balls[k].w;
                float h = pit.Ground(p.x, p.z);
                if (p.y - r < h + 0.35f)
                {
                    pit.Ground(p.x, p.z, out var up);
                    float deep = r - (p.y - h) * up.y;
                    if (deep > 0f) Add(i, -1, up, p - up * r, deep, j, j, dt, ref hard);
                }
                float inside = Pit.Inside(p.x, p.z, out var away);
                if (inside < r) Add(i, -1, away, p - away * r, r - inside, j, j, dt, ref hard);
                if (p.z > 13f && Mathf.Abs(p.x) < 3.3f)
                    foreach (var b in Pit.Blocks)
                    {
                        var on = new Vector3(Mathf.Clamp(p.x, b.Low.x, b.High.x), Mathf.Clamp(p.y, b.Low.y, b.High.y), Mathf.Clamp(p.z, b.Low.z, b.High.z));
                        var d = p - on;
                        float m = d.sqrMagnitude;
                        if (m > r * r) continue;
                        if (m > 1e-8f) { m = Mathf.Sqrt(m); Add(i, -1, d / m, on, r - m, j, j, dt, ref hard); continue; }
                        // Right inside it: out through the nearest face that isn't the back.
                        float front = p.z - b.Low.z, left = p.x - b.Low.x, right = b.High.x - p.x, top = b.High.y - p.y, least = Mathf.Min(Mathf.Min(front, top), Mathf.Min(left, right));
                        var n = least == front ? Vector3.back : least == top ? Vector3.up : least == left ? Vector3.left : Vector3.right;
                        Add(i, -1, n, p, Mathf.Min(0.3f, r + least), j, j, dt, ref hard);
                    }
            }
            var w = Near(t.At, j.Size + 0.42f);
            for (int o = w.Next(); o >= 0; o = w.Next())
            {
                if (o == i) continue;
                ref var u = ref Things[o];
                if (u.Hand >= 0 || u.Awake && o < i) continue;
                var l = Junk.Of(u.Kind);
                float far = j.Size + l.Size;
                if ((t.At - u.At).sqrMagnitude > far * far) continue;
                bool met = false;
                for (int a = 0; a < j.Balls.Length; a++)
                    for (int b = 0; b < l.Balls.Length; b++)
                    {
                        float r = j.Balls[a].w + l.Balls[b].w;
                        Vector3 pa = Ball(i, a), pb = Ball(o, b), d = pa - pb;
                        float m = d.sqrMagnitude;
                        if (m >= r * r) continue;
                        met = true;
                        if (m < 1e-8f) d = Vector3.up * 1e-3f;
                        m = Mathf.Sqrt(Mathf.Max(m, 1e-6f));
                        d /= m;
                        Add(i, u.Awake ? o : -2 - o, d, pb + d * l.Balls[b].w, r - m, j, l, dt, ref hard);
                    }
                if (!met || u.Awake) continue;
                // Something asleep holds still like the ground does, until it's hit hard enough or what it lies on slides away.
                float fast = t.Going.magnitude;
                if (fast > 0.7f && fast * j.Heft > 1.1f * l.Heft || fast > 0.45f && u.At.y > t.At.y + 0.04f) Wake(o);
            }
            if (hard > 1.6f && t.Quiet <= 0f) { t.Quiet = 0.12f; Knock?.Invoke(i, hard); }
        }

        void Add(int a, int b, Vector3 n, Vector3 at, float deep, Junk ja, Junk jb, float dt, ref float hard)
        {
            if (touching >= MostContacts) return;
            ref var ta = ref Things[a];
            ref var c = ref touches[touching++];
            c = default;
            c.A = a; c.B = b < 0 ? -1 : b;
            c.N = n;
            c.Ra = at - ta.At;
            var v = ta.Going + Vector3.Cross(ta.Spin, c.Ra);
            float m = 1f / ja.Heft + Vector3.Cross(c.Ra, n).sqrMagnitude / ja.Inertia, mt = 1f / ja.Heft + c.Ra.sqrMagnitude * 0.7f / ja.Inertia;
            if (b >= 0)
            {
                ref var tb = ref Things[b];
                c.Rb = at - tb.At;
                v -= tb.Going + Vector3.Cross(tb.Spin, c.Rb);
                m += 1f / jb.Heft + Vector3.Cross(c.Rb, n).sqrMagnitude / jb.Inertia;
                mt += 1f / jb.Heft + c.Rb.sqrMagnitude * 0.7f / jb.Inertia;
            }
            c.Mass = 1f / m; c.MassT = 1f / mt;
            float vn = Vector3.Dot(v, n);
            hard = Mathf.Max(hard, -vn);
            c.Want = Mathf.Min(PushMost, Mathf.Max(0f, deep - Slop) * Push / dt);
            if (vn < -0.9f) c.Want = Mathf.Max(c.Want, -vn * Mathf.Max(ja.Bounce, b == -1 ? 0f : jb.Bounce * 0.7f));
            c.Rough = b == -1 ? ja.Rough : Mathf.Sqrt(ja.Rough * jb.Rough);
        }

        void Solve(ref Touch c)
        {
            ref var a = ref Things[c.A];
            var ja = Junk.Of(a.Kind);
            var v = a.Going + Vector3.Cross(a.Spin, c.Ra);
            if (c.B >= 0) { ref var o = ref Things[c.B]; v -= o.Going + Vector3.Cross(o.Spin, c.Rb); }
            float vn = v.x * c.N.x + v.y * c.N.y + v.z * c.N.z;
            float was = c.Jn;
            c.Jn = Mathf.Max(0f, was + (c.Want - vn) * c.Mass);
            var j = c.N * (c.Jn - was);
            // Friction: whatever goes sideways, as far as the push allows.
            var old = c.Jt;
            c.Jt = Geo.Limit(old - (v - c.N * vn) * c.MassT, c.Rough * c.Jn);
            j += c.Jt - old;
            a.Going += j / ja.Heft;
            a.Spin += Vector3.Cross(c.Ra, j) / ja.Inertia;
            if (c.B < 0) return;
            ref var b = ref Things[c.B];
            var jb = Junk.Of(b.Kind);
            b.Going -= j / jb.Heft;
            b.Spin -= Vector3.Cross(c.Rb, j) / jb.Inertia;
        }

        void Move(int i, float dt)
        {
            ref var t = ref Things[i];
            var j = Junk.Of(t.Kind);
            t.Going = Geo.Limit(t.Going, 24f);
            t.Spin = Geo.Limit(t.Spin, 26f);
            bool slow = t.Going.sqrMagnitude + t.Spin.sqrMagnitude * j.Size * j.Size * 0.5f < 0.09f;
            // The slower, the stickier, or a heap would creep for ever.
            float stick = slow ? j.Settle * 1.6f : t.Going.sqrMagnitude < 2f ? j.Settle * 0.5f : 0.25f;
            t.Spin *= Mathf.Max(0f, 1f - stick * dt);
            if (slow) t.Going *= Mathf.Max(0f, 1f - 1.5f * dt);
            t.At += t.Going * dt;
            var w = t.Spin * (0.5f * dt);
            var q = t.Turn;
            t.Turn = Geo.Even(new Quaternion(
                q.x + w.x * q.w + w.y * q.z - w.z * q.y,
                q.y + w.y * q.w + w.z * q.x - w.x * q.z,
                q.z + w.z * q.w + w.x * q.y - w.y * q.x,
                q.w - w.x * q.x - w.y * q.y - w.z * q.z));
            float h = pit.Ground(t.At.x, t.At.z);
            if (t.At.y < h - 0.25f) { t.At.y = h + 0.05f; if (t.Going.y < 0f) t.Going.y = 0f; } // squeezed right through: back on top
            Settle(i);
            t.Still = slow ? t.Still + dt : 0f;
            if (t.Still > Doze) { t.Awake = false; t.Going = t.Spin = Vector3.zero; t.From = -1; }
        }
    }
}
