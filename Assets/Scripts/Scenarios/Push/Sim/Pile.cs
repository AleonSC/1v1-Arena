using System;
using UnityEngine;

namespace Push.Sim
{
    /// <summary>Something round and flat: a coin, the big one, or the foot of the statue. Its axis is its own y.</summary>
    public struct Disc
    {
        public Vector3 At, Going, Spin, Axis;
        public Quaternion Turn;
        /// <summary>Radius and half its thickness.</summary>
        public float R, H;
        public float InvMass, InvAxis, InvAcross;
        public bool On, Awake;
        /// <summary>For how long it has hardly moved.</summary>
        public float Still;
    }

    /// <summary>A box that goes wherever it is told and shoves what it meets: a ram, or a gate. Low, High: its corners.</summary>
    public struct Block { public bool On; public Vector3 Low, High, Going; }

    /// <summary>
    /// The physics of a few hundred coins on a table. Every coin is a flat round thing with a rounded rim, free to tip, lean, slide
    /// under another and lie on top of it. Each step finds where they touch, then goes through a few smaller steps that push and rub
    /// (contacts are slightly springy, as in Box2D 3). Whatever has come to rest sleeps until something that moves gets to it.
    ///
    /// Written out in single numbers on purpose: this is what takes the time, and Unity's Mono is slow with vectors.
    /// </summary>
    public sealed class Pile
    {
        public const int Most = Rules.MostBodies;
        /// <summary>Number 0 is the statue.</summary>
        public const int Statue = 0;
        const int Table = Most, Blocks0 = Most + 1, All = Most + 5, MostTouches = 9000;
        const int Small = 4;                       // how many smaller steps to a step
        const float Slop = 0.004f, PushOut = 3.2f, Near = 0.02f;
        const float Cell = 0.9f;
        const int Columns = 12, Rows = 30;

        public readonly Disc[] D = new Disc[Most];
        /// <summary>The two rams, then the two gates.</summary>
        public readonly Block[] Blocks = new Block[4];
        /// <summary>One past the last disc in use.</summary>
        public int Count { get; private set; } = 1;
        public int AwakeCount { get; private set; }
        public int Touching => touching;

        /// <summary>Which way is down, and how hard. Leaning the table changes it.</summary>
        public Vector3 Gravity = new Vector3(0f, -Rules.Gravity, 0f);
        /// <summary>How rough everything is, compared to usual: less while the table is shaken.</summary>
        public float Rough = 1f;
        /// <summary>How hard the magnet under each half pulls down.</summary>
        public readonly float[] Magnet = new float[2];

        /// <summary>How hard things have knocked together in the last step, and how much was sliding: for the ears.</summary>
        public float Clink, Slide;
        /// <summary>What each block had to push against in the last step.</summary>
        public readonly float[] Load = new float[4];
        /// <summary>The hardest single knock of the last step on the statue.</summary>
        public float StatueHit;
        /// <summary>A bit for every block that disc has met in the last step.</summary>
        public readonly int[] Met = new int[Most];

        struct Touch
        {
            public int A, B;
            public float Nx, Ny, Nz, Tx, Ty, Tz, Sx, Sy, Sz;
            public float Ax, Ay, Az, Bx, By, Bz; // from the middle of each to where they touch
            public float Gap, Rub, Mn, Mt, Ms, Jn, Jt, Js, Most, Came;
        }
        Touch[] now = new Touch[MostTouches], old = new Touch[MostTouches];
        int touching;
        readonly int[] first = new int[Most + 1], many = new int[Most + 1];
        readonly int[] oldFirst = new int[Most + 1], oldMany = new int[Most + 1];

        // What the small steps work on
        readonly float[] vx = new float[All], vy = new float[All], vz = new float[All], wx = new float[All], wy = new float[All], wz = new float[All];
        readonly float[] px = new float[All], py = new float[All], pz = new float[All], qx = new float[All], qy = new float[All], qz = new float[All];
        readonly float[] im = new float[All], ia = new float[All], ic = new float[All], ux = new float[All], uy = new float[All], uz = new float[All];
        readonly int[] head = new int[Columns * Rows], next = new int[Most];
        readonly bool[] stir = new bool[Most];
        int tick;

        // ---------------------------------------------------------------- putting things there

        public int Add(Vector3 at, Quaternion turn, float r, float h, float mass)
        {
            int k = -1;
            for (int i = 1; i < Most; i++) if (!D[i].On) { k = i; break; }
            if (k < 0) return -1;
            Put(k, at, turn, r, h, mass, 0.25f * r * r + h * h / 3f, 0.5f * r * r);
            return k;
        }

        /// <summary>across, along: how hard it is to turn, for one of mass 1, over its rim and round its own axis.</summary>
        public void Put(int k, Vector3 at, Quaternion turn, float r, float h, float mass, float across, float along)
        {
            D[k] = new Disc { At = at, Turn = turn, Axis = turn * Vector3.up, R = r, H = h, InvMass = 1f / mass, InvAcross = 1f / (mass * across), InvAxis = 1f / (mass * along), On = true, Awake = true };
            if (k >= Count) Count = k + 1;
        }

        public void Take(int k)
        {
            D[k].On = false; D[k].Awake = false;
            while (Count > 1 && !D[Count - 1].On) Count--;
        }

        public void Wake(int k) { D[k].Awake = true; D[k].Still = 0f; }
        public void WakeAll() { for (int i = 0; i < Count; i++) if (D[i].On) Wake(i); }

        // ---------------------------------------------------------------- one step

        public void Step(float dt)
        {
            tick++;
            Clink = Slide = StatueHit = 0f;
            for (int k = 0; k < 4; k++) Load[k] = 0f;
            Begin();
            Find(dt);
            float h = dt / Small;
            // How springy a contact is (30 Hz, heavily damped)
            const float zeta = 10f;
            float omega = 2f * Mathf.PI * 30f, a1 = 2f * zeta + h * omega, a2 = h * omega * a1, a3 = 1f / (1f + a2);
            float rate = omega / a1, mass = a2 * a3, keep = a3;
            for (int s = 0; s < Small; s++)
            {
                Pull(h);
                Again();
                Solve(h, rate, mass, keep, true, ((s + tick) & 1) == 0);
                Drift(h);
                Solve(h, 0f, 1f, 0f, false, ((s + tick) & 1) != 0);
            }
            Bounce();
            End(dt);
        }

        void Begin()
        {
            AwakeCount = 0;
            for (int i = 0; i < Count; i++)
            {
                ref var d = ref D[i];
                Met[i] = 0;
                px[i] = py[i] = pz[i] = qx[i] = qy[i] = qz[i] = 0f;
                bool on = d.On && d.Awake;
                if (on) AwakeCount++;
                im[i] = on ? d.InvMass : 0f; ic[i] = on ? d.InvAcross : 0f; ia[i] = on ? d.InvAxis - d.InvAcross : 0f;
                ux[i] = d.Axis.x; uy[i] = d.Axis.y; uz[i] = d.Axis.z;
                vx[i] = on ? d.Going.x : 0f; vy[i] = on ? d.Going.y : 0f; vz[i] = on ? d.Going.z : 0f;
                wx[i] = on ? d.Spin.x : 0f; wy[i] = on ? d.Spin.y : 0f; wz[i] = on ? d.Spin.z : 0f;
            }
            for (int k = 0; k < 4; k++)
            {
                int i = Blocks0 + k;
                px[i] = py[i] = pz[i] = 0f;
                vx[i] = Blocks[k].Going.x; vy[i] = Blocks[k].Going.y; vz[i] = Blocks[k].Going.z;
            }
        }

        // ---------------------------------------------------------------- finding out what touches

        void Find(float dt)
        {
            var swap = old; old = now; now = swap;
            Array.Copy(first, oldFirst, first.Length); Array.Copy(many, oldMany, many.Length);
            touching = 0;
            for (int c = 0; c < head.Length; c++) head[c] = -1;
            for (int i = Count - 1; i >= 1; i--)
            {
                ref var d = ref D[i];
                if (!d.On || d.R > Rules.CoinR + 0.01f) { next[i] = -2; continue; } // the big ones are looked at by everybody
                int c = Column(d.At.x) + Columns * Row(d.At.z);
                next[i] = head[c]; head[c] = i;
            }
            for (int i = 0; i < Count; i++)
            {
                first[i] = touching;
                ref var d = ref D[i];
                if (d.On)
                {
                    if (d.Awake) { OnTable(i, dt); OnWalls(i, dt); OnBlocks(i, dt); }
                    if (i == Statue) { for (int j = 1; j < Count; j++) if (D[j].On && (d.Awake || D[j].Awake)) Coat(j, dt); }
                    else if (next[i] == -2) { for (int j = 1; j < Count; j++) if (D[j].On && j != i && (next[j] != -2 || j > i) && (d.Awake || D[j].Awake)) Pair(i, j, dt); }
                    else
                    {
                        int cx = Column(d.At.x), cz = Row(d.At.z);
                        for (int z = Math.Max(0, cz - 1); z <= Math.Min(Rows - 1, cz + 1); z++)
                            for (int x = Math.Max(0, cx - 1); x <= Math.Min(Columns - 1, cx + 1); x++)
                                for (int j = head[x + z * Columns]; j >= 0; j = next[j])
                                    if (j > i && (d.Awake || D[j].Awake)) Pair(i, j, dt);
                    }
                }
                many[i] = touching - first[i];
            }
        }

        static int Column(float x) => Mathf.Clamp((int)(x / Cell + Columns * 0.5f), 0, Columns - 1);
        static int Row(float z) => Mathf.Clamp((int)(z / Cell + Rows * 0.5f), 0, Rows - 1);

        /// <summary>A spot where a meets b. n: from a to b. gap: how far apart they still are there, less than 0 if they overlap.</summary>
        void Add(int a, int b, float nx, float ny, float nz, float x, float y, float z, float gap, float rub)
        {
            if (touching >= MostTouches) return;
            ref var t = ref now[touching++];
            t.A = a; t.B = b; t.Nx = nx; t.Ny = ny; t.Nz = nz; t.Gap = gap; t.Rub = rub;
            var pa = D[a].At;
            t.Ax = x - pa.x; t.Ay = y - pa.y; t.Az = z - pa.z;
            if (b < Most) { var pb = D[b].At; t.Bx = x - pb.x; t.By = y - pb.y; t.Bz = z - pb.z; }
            else t.Bx = t.By = t.Bz = 0f;
            // Two ways across it
            float l;
            if (Math.Abs(nx) > 0.6f) { l = 1f / (float)Math.Sqrt(nx * nx + nz * nz); t.Tx = nz * l; t.Ty = 0f; t.Tz = -nx * l; }
            else { l = 1f / (float)Math.Sqrt(ny * ny + nz * nz); t.Tx = 0f; t.Ty = -nz * l; t.Tz = ny * l; }
            t.Sx = ny * t.Tz - nz * t.Ty; t.Sy = nz * t.Tx - nx * t.Tz; t.Sz = nx * t.Ty - ny * t.Tx;
            t.Mn = 1f / (Give(ref t, nx, ny, nz) + 1e-9f); t.Mt = 1f / (Give(ref t, t.Tx, t.Ty, t.Tz) + 1e-9f); t.Ms = 1f / (Give(ref t, t.Sx, t.Sy, t.Sz) + 1e-9f);
            t.Jn = t.Jt = t.Js = t.Most = 0f;
            // How fast they come together
            t.Came = nx * (vx[b] - vx[a]) + ny * (vy[b] - vy[a]) + nz * (vz[b] - vz[a])
                + (b < Most ? wx[b] * (t.By * nz - t.Bz * ny) + wy[b] * (t.Bz * nx - t.Bx * nz) + wz[b] * (t.Bx * ny - t.By * nx) : 0f)
                - (wx[a] * (t.Ay * nz - t.Az * ny) + wy[a] * (t.Az * nx - t.Ax * nz) + wz[a] * (t.Ax * ny - t.Ay * nx));
            // It goes on from what it pushed with last time
            float best = 0.03f; int found = -1;
            for (int k = oldFirst[a], end = k + oldMany[a]; k < end; k++)
            {
                ref var o = ref old[k];
                if (o.B != b || o.A != a) continue;
                float dx = o.Ax - t.Ax, dy = o.Ay - t.Ay, dz = o.Az - t.Az, far = dx * dx + dy * dy + dz * dz;
                if (far < best) { best = far; found = k; }
            }
            if (found >= 0)
            {
                ref var o = ref old[found];
                t.Jn = o.Jn;
                float fx = o.Tx * o.Jt + o.Sx * o.Js, fy = o.Ty * o.Jt + o.Sy * o.Js, fz = o.Tz * o.Jt + o.Sz * o.Js;
                t.Jt = fx * t.Tx + fy * t.Ty + fz * t.Tz; t.Js = fx * t.Sx + fy * t.Sy + fz * t.Sz;
                o.A = -1; // taken
            }
        }

        /// <summary>How easily the two give way there, that way.</summary>
        float Give(ref Touch t, float x, float y, float z)
        {
            float k = 0f;
            int a = t.A, b = t.B;
            if (im[a] > 0f)
            {
                float cx = t.Ay * z - t.Az * y, cy = t.Az * x - t.Ax * z, cz = t.Ax * y - t.Ay * x, on = cx * ux[a] + cy * uy[a] + cz * uz[a];
                k += im[a] + ic[a] * (cx * cx + cy * cy + cz * cz) + ia[a] * on * on;
            }
            if (b < Most && im[b] > 0f)
            {
                float cx = t.By * z - t.Bz * y, cy = t.Bz * x - t.Bx * z, cz = t.Bx * y - t.By * x, on = cx * ux[b] + cy * uy[b] + cz * uz[b];
                k += im[b] + ic[b] * (cx * cx + cy * cy + cz * cz) + ia[b] * on * on;
            }
            return k;
        }

        void OnTable(int i, float dt)
        {
            ref var d = ref D[i];
            const float L = Rules.HalfLong;
            float reach = Math.Max(0f, -d.Going.y) * dt + Near;
            float across = (float)Math.Sqrt(Math.Max(0f, 1f - d.Axis.y * d.Axis.y));
            float core = i == Statue ? d.R : d.R - d.H; // the statue's foot has a sharp edge
            float round = i == Statue ? 0f : d.H;
            float ax = d.Axis.x, ay = d.Axis.y, az = d.Axis.z;
            if (ay < 0f) { ax = -ax; ay = -ay; az = -az; }
            float mx = d.At.x, my = d.At.y, mz = d.At.z;
            if (i == Statue) { mx -= d.Axis.x * d.H; my -= d.Axis.y * d.H; mz -= d.Axis.z * d.H; if (d.Axis.y < 0f) { mx += 2f * d.Axis.x * d.H; my += 2f * d.Axis.y * d.H; mz += 2f * d.Axis.z * d.H; } }
            if (my - core * across - round > reach || my < -1.2f || Math.Abs(mz) - d.R > L) return;
            float rub = i == Statue ? Rules.StatueRub : Rules.TableRub;
            // e: across the disc and level. f: across the disc and straight down it
            float ex, ey, ez, fx, fy, fz;
            if (across < 0.12f) { ex = 1f; ey = -ax / ay; ez = 0f; }
            else { ex = az / across; ey = 0f; ez = -ax / across; }
            float l = 1f / (float)Math.Sqrt(ex * ex + ey * ey + ez * ez); ex *= l; ey *= l; ez *= l;
            fx = ay * ez - az * ey; fy = az * ex - ax * ez; fz = ax * ey - ay * ex;
            if (fy > 0f) { fx = -fx; fy = -fy; fz = -fz; }
            if (across < 0.35f || i == Statue)
            {
                int n = i == Statue ? 8 : 4;
                for (int k = 0; k < n; k++)
                {
                    float c = n == 4 ? k == 0 ? 1f : k == 1 ? -1f : 0f : Ring[k * 2], s = n == 4 ? k == 2 ? 1f : k == 3 ? -1f : 0f : Ring[k * 2 + 1];
                    Rest(i, mx + (ex * c + fx * s) * core, my + (ey * c + fy * s) * core - round, mz + (ez * c + fz * s) * core, reach, rub);
                }
            }
            else
            {
                Rest(i, mx + fx * core, my + fy * core - round, mz + fz * core, reach, rub);
                const float c = 0.45f, s = 0.893f;
                Rest(i, mx + (fx * s + ex * c) * core, my + (fy * s + ey * c) * core - round, mz + (fz * s + ez * c) * core, reach, rub);
                Rest(i, mx + (fx * s - ex * c) * core, my + (fy * s - ey * c) * core - round, mz + (fz * s - ez * c) * core, reach, rub);
            }
            // Across the edge of the table: it rests where the edge runs under it
            float side = mz > 0f ? L : -L, out_ = side - mz;
            float gz = (float)Math.Sqrt(Math.Max(1e-6f, 1f - az * az)); // how fast z changes, going straight that way across the disc
            float to = out_ / gz;
            if (Math.Abs(to) < core)
            {
                // Across the disc, the way z grows fastest, and at right angles to that
                float hx = -az * ax / gz, hy = -az * ay / gz, hz = (1f - az * az) / gz;
                float kx = ay * hz - az * hy, ky = az * hx - ax * hz, kz = ax * hy - ay * hx, half = (float)Math.Sqrt(core * core - to * to);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = mx + hx * to + kx * half * s, y = my + hy * to + ky * half * s - round, z = mz + hz * to + kz * half * s;
                    if (y < reach && y > -0.3f) Add(i, Table, 0f, -1f, 0f, x, y, z, y, rub);
                }
            }
        }

        static readonly float[] Ring = Rounded(8);
        static float[] Rounded(int n) { var r = new float[n * 2]; for (int k = 0; k < n; k++) { r[k * 2] = Mathf.Cos(k * 2f * Mathf.PI / n); r[k * 2 + 1] = Mathf.Sin(k * 2f * Mathf.PI / n); } return r; }

        void Rest(int i, float x, float y, float z, float reach, float rub)
        {
            if (y < reach && y > -0.3f && z < Rules.HalfLong && z > -Rules.HalfLong) Add(i, Table, 0f, -1f, 0f, x, y, z, y, rub);
        }

        void OnWalls(int i, float dt)
        {
            ref var d = ref D[i];
            float reach = Math.Abs(d.Going.x) * dt + Near, half = i == Statue ? d.R : (d.R - d.H) * (float)Math.Sqrt(Math.Max(0f, 1f - d.Axis.x * d.Axis.x)) + d.H;
            for (int s = -1; s <= 1; s += 2)
            {
                float gap = Rules.HalfWide - s * d.At.x - half;
                if (gap > reach) continue;
                // The spot on its rim that is furthest over
                float x = s * (1f - d.Axis.x * d.Axis.x), y = -s * d.Axis.x * d.Axis.y, z = -s * d.Axis.x * d.Axis.z, l = (float)Math.Sqrt(x * x + y * y + z * z);
                l = l > 1e-4f ? (d.R - d.H) / l : 0f;
                Add(i, Table, s, 0f, 0f, d.At.x + x * l, d.At.y + y * l, d.At.z + z * l, gap, 0.12f);
            }
        }

        void OnBlocks(int i, float dt)
        {
            ref var d = ref D[i];
            for (int k = 0; k < 4; k++)
            {
                ref var b = ref Blocks[k];
                if (!b.On) continue;
                float reach = ((b.Going - d.Going).magnitude) * dt + Near, r = d.R + reach;
                if (d.At.z + r < b.Low.z || d.At.z - r > b.High.z || d.At.x + r < b.Low.x || d.At.x - r > b.High.x || d.At.y - r > b.High.y) continue;
                if (i == Statue) { StatueOnBlock(k, reach); continue; }
                float core = d.R - d.H;
                // Back and forth between the two until it settles on where they are nearest
                float x = d.At.x, y = d.At.y, z = d.At.z, bx = 0f, by = 0f, bz = 0f;
                for (int n = 0; n < 5; n++)
                {
                    bx = Mathf.Clamp(x, b.Low.x, b.High.x); by = Mathf.Clamp(y, b.Low.y, b.High.y); bz = Mathf.Clamp(z, b.Low.z, b.High.z);
                    OnDisc(ref d, core, bx, by, bz, out x, out y, out z);
                }
                float nx = bx - x, ny = by - y, nz = bz - z, far = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                if (far > 1e-3f)
                {
                    float gap = far - d.H;
                    if (gap > reach) continue;
                    far = 1f / far;
                    Add(i, Blocks0 + k, nx * far, ny * far, nz * far, x + nx * far * d.H, y + ny * far * d.H, z + nz * far * d.H, gap, 0.2f);
                }
                else
                {
                    // It is inside: out through the nearest side, or over the top
                    float half = core * (float)Math.Sqrt(Math.Max(0f, 1f - d.Axis.z * d.Axis.z)) + d.H, back = d.At.z + half - b.Low.z, ahead = b.High.z - (d.At.z - half), up = b.High.y - d.At.y + d.H;
                    if (k < 2) { if (k == 0) back = 99f; else ahead = 99f; } // a ram only ever pushes one way
                    if (up <= back && up <= ahead) Add(i, Blocks0 + k, 0f, -1f, 0f, d.At.x, d.At.y - d.H, d.At.z, -Math.Min(up, 0.2f), 0.2f);
                    else if (ahead < back) Add(i, Blocks0 + k, 0f, 0f, -1f, x, y, d.At.z - half, -Math.Min(ahead, 0.3f), 0.2f);
                    else Add(i, Blocks0 + k, 0f, 0f, 1f, x, y, d.At.z + half, -Math.Min(back, 0.3f), 0.2f);
                }
                Met[i] |= 1 << k;
            }
        }

        void StatueOnBlock(int k, float reach)
        {
            // Only its foot, and only level: nothing ever gets under it
            ref var d = ref D[Statue]; ref var b = ref Blocks[k];
            float x = Mathf.Clamp(d.At.x, b.Low.x, b.High.x), z = Mathf.Clamp(d.At.z, b.Low.z, b.High.z), nx = x - d.At.x, nz = z - d.At.z, far = (float)Math.Sqrt(nx * nx + nz * nz);
            if (b.High.y < 0.05f) return;
            float mid = d.At.y;
            if (far > 0.02f)
            {
                float gap = far - d.R;
                if (gap > reach) return;
                nx /= far; nz /= far;
                Add(Statue, Blocks0 + k, nx, 0f, nz, d.At.x + nx * d.R, mid, d.At.z + nz * d.R, Math.Max(gap, -0.35f), 0.1f);
            }
            else
            {
                float way = k == 0 || k == 3 ? 1f : k == 1 || k == 2 ? -1f : d.At.z > 0f ? -1f : 1f; // away from whoever it belongs to
                Add(Statue, Blocks0 + k, 0f, 0f, -way, d.At.x, mid, d.At.z - way * d.R, -0.35f, 0.1f);
            }
            Met[Statue] |= 1 << k;
        }

        /// <summary>The spot on a flat disc that is nearest to another.</summary>
        static void OnDisc(ref Disc d, float core, float x, float y, float z, out float ox, out float oy, out float oz)
        {
            float dx = x - d.At.x, dy = y - d.At.y, dz = z - d.At.z, off = dx * d.Axis.x + dy * d.Axis.y + dz * d.Axis.z;
            dx -= off * d.Axis.x; dy -= off * d.Axis.y; dz -= off * d.Axis.z;
            float far = dx * dx + dy * dy + dz * dz;
            if (far > core * core) { far = core / (float)Math.Sqrt(far); dx *= far; dy *= far; dz *= far; }
            ox = d.At.x + dx; oy = d.At.y + dy; oz = d.At.z + dz;
        }

        /// <summary>A coin against the statue: a wide foot with a narrower body on it.</summary>
        void Coat(int j, float dt)
        {
            ref var s = ref D[Statue]; ref var d = ref D[j];
            float dx = d.At.x - s.At.x, dy = d.At.y - s.At.y, dz = d.At.z - s.At.z, far = s.R + d.R;
            float speed = (Math.Abs(d.Going.x - s.Going.x) + Math.Abs(d.Going.y - s.Going.y) + Math.Abs(d.Going.z - s.Going.z)) * dt + Near;
            if (dx * dx + dz * dz > (far + speed) * (far + speed) || dy > Rules.StatueHigh + d.R || dy < -s.H - d.R - speed) return;
            Coat(j, ref s, ref d, -s.H, s.H, s.R, speed);
            if (dy > s.H * 0.5f) Coat(j, ref s, ref d, s.H, Rules.StatueHigh - s.H, Rules.StatueBody, speed);
        }

        void Coat(int j, ref Disc s, ref Disc d, float low, float high, float wide, float reach)
        {
            float core = d.R - d.H;
            float ax = s.Axis.x, ay = s.Axis.y, az = s.Axis.z;
            // Back and forth between coin and post
            float x = d.At.x, y = d.At.y, z = d.At.z, bx = x, by = y, bz = z, up = 0f, out_ = 0f, rx = 0f, ry = 0f, rz = 0f;
            for (int n = 0; n < 4; n++)
            {
                float ex = x - s.At.x, ey = y - s.At.y, ez = z - s.At.z;
                up = ex * ax + ey * ay + ez * az;
                rx = ex - up * ax; ry = ey - up * ay; rz = ez - up * az;
                out_ = (float)Math.Sqrt(rx * rx + ry * ry + rz * rz);
                float u = Mathf.Clamp(up, low, high), o = out_ > wide ? wide / out_ : 1f;
                bx = s.At.x + ax * u + rx * o; by = s.At.y + ay * u + ry * o; bz = s.At.z + az * u + rz * o;
                if (n < 3) OnDisc(ref d, core, bx, by, bz, out x, out y, out z);
            }
            float nx = x - bx, ny = y - by, nz = z - bz, far = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
            if (far > 1e-3f)
            {
                float gap = far - d.H;
                if (gap > reach) return;
                nx /= far; ny /= far; nz /= far;
                Add(Statue, j, nx, ny, nz, bx, by, bz, gap, Rules.StatueSide);
            }
            else if (out_ > 1e-3f)
            {
                // Inside it: out sideways, or down if it lies under the foot
                float side = wide - out_ + d.H, down = up - low + d.H;
                if (down < side && down < 0.14f && low < 0f) Add(Statue, j, -ax, -ay, -az, x, y, z, -down, Rules.StatueSide);
                else Add(Statue, j, rx / out_, ry / out_, rz / out_, x, y, z, -Math.Min(side, 0.3f), Rules.StatueSide);
            }
        }

        void Pair(int i, int j, float dt)
        {
            ref var a = ref D[i]; ref var b = ref D[j];
            float dx = b.At.x - a.At.x, dy = b.At.y - a.At.y, dz = b.At.z - a.At.z, most = a.R + b.R + Near, dd = dx * dx + dy * dy + dz * dz;
            float reach = Near;
            float cx = b.Going.x - a.Going.x, cy = b.Going.y - a.Going.y, cz = b.Going.z - a.Going.z, fast = cx * cx + cy * cy + cz * cz;
            if (fast > 0.25f) { reach += (float)Math.Sqrt(fast) * dt; most += reach; }
            if (dd > most * most) return;
            float ax = a.Axis.x, ay = a.Axis.y, az = a.Axis.z, bx = b.Axis.x, by = b.Axis.y, bz = b.Axis.z;
            // Both axes the way from a to b
            float da = dx * ax + dy * ay + dz * az, db = dx * bx + dy * by + dz * bz, same = ax * bx + ay * by + az * bz;
            if (da < 0f) { ax = -ax; ay = -ay; az = -az; da = -da; same = -same; }
            if (same < 0f) { bx = -bx; by = -by; bz = -bz; same = -same; }
            float ra = a.R - a.H, rb = b.R - b.H, thick = a.H + b.H;
            if (same > 0.965f)
            {
                float nx = ax + bx, ny = ay + by, nz = az + bz, l = 1f / (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                nx *= l; ny *= l; nz *= l;
                float up = dx * nx + dy * ny + dz * nz;
                if (up < 0f) { nx = -nx; ny = -ny; nz = -nz; ax = -ax; ay = -ay; az = -az; bx = -bx; by = -by; bz = -bz; up = -up; }
                if (up > thick + reach + 0.12f) return;
                float lx = dx - up * nx, ly = dy - up * ny, lz = dz - up * nz, s = (float)Math.Sqrt(lx * lx + ly * ly + lz * lz);
                if (s > 1e-4f) { lx /= s; ly /= s; lz /= s; }
                else { lx = 1f; ly = -nx / ny; lz = 0f; if (Math.Abs(ny) < 0.1f) { lx = 0f; ly = 1f; lz = -ny / nz; } l = 1f / (float)Math.Sqrt(lx * lx + ly * ly + lz * lz); lx *= l; ly *= l; lz *= l; }
                if (s >= ra + rb - 0.002f || ra + rb + thick - s < thick - up)
                {
                    // Rim to rim
                    float al = lx * ax + ly * ay + lz * az, bl = lx * bx + ly * by + lz * bz;
                    float ex = lx - al * ax, ey = ly - al * ay, ez = lz - al * az, fx = lx - bl * bx, fy = ly - bl * by, fz = lz - bl * bz;
                    float x0 = a.At.x + ex * ra, y0 = a.At.y + ey * ra, z0 = a.At.z + ez * ra, x1 = b.At.x - fx * rb, y1 = b.At.y - fy * rb, z1 = b.At.z - fz * rb;
                    float gx = x1 - x0, gy = y1 - y0, gz = z1 - z0, far = (float)Math.Sqrt(gx * gx + gy * gy + gz * gz), gap = far - thick;
                    if (s < ra + rb || far < 1e-3f) { gx = lx; gy = ly; gz = lz; far = 1f; gap = s - ra - rb - thick; }
                    if (gap > reach) return;
                    far = 1f / far; gx *= far; gy *= far; gz *= far;
                    Add(i, j, gx, gy, gz, x0 + gx * a.H, y0 + gy * a.H, z0 + gz * a.H, gap, Rules.CoinRub);
                    return;
                }
                // Face to face: the corners of what they share
                float tx = ny * lz - nz * ly, ty = nz * lx - nx * lz, tz = nx * ly - ny * lx, near, along, half, end;
                if (s < Math.Abs(ra - rb)) { float r = Math.Min(ra, rb); along = ra < rb ? 0f : s; half = r; near = along - r; end = along + r; }
                else { along = (s * s + ra * ra - rb * rb) / (2f * s); half = (float)Math.Sqrt(Math.Max(0f, ra * ra - along * along)); near = s - rb; end = ra; }
                float an = 1f / (ax * nx + ay * ny + az * nz), bn = 1f / (bx * nx + by * ny + bz * nz);
                for (int k = 0; k < 4; k++)
                {
                    float o = k == 0 ? near : k == 1 ? end : along, w = k == 2 ? half : k == 3 ? -half : 0f;
                    float x = a.At.x + lx * o + tx * w, y = a.At.y + ly * o + ty * w, z = a.At.z + lz * o + tz * w;
                    // How far up the two faces are there
                    float ha = ((a.At.x - x) * ax + (a.At.y - y) * ay + (a.At.z - z) * az) * an, hb = ((b.At.x - x) * bx + (b.At.y - y) * by + (b.At.z - z) * bz) * bn;
                    float gap = hb - ha - thick;
                    if (gap > reach) continue;
                    ha += a.H + gap * 0.5f;
                    Add(i, j, nx, ny, nz, x + nx * ha, y + ny * ha, z + nz * ha, gap, Rules.CoinRub);
                }
            }
            else
            {
                float x = b.At.x, y = b.At.y, z = b.At.z, qx1 = x, qy1 = y, qz1 = z;
                for (int n = 0; n < 6; n++) { OnDisc(ref a, ra, x, y, z, out qx1, out qy1, out qz1); OnDisc(ref b, rb, qx1, qy1, qz1, out x, out y, out z); }
                float nx = x - qx1, ny = y - qy1, nz = z - qz1, far = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz), gap = far - thick;
                if (gap > reach) return;
                if (far > 0.004f) { far = 1f / far; nx *= far; ny *= far; nz *= far; }
                else
                {
                    // One is stuck in the other: out along whichever face is crossed the least
                    bool flat = Math.Abs(da) / ra > Math.Abs(db) / rb;
                    if (flat) { nx = ax; ny = ay; nz = az; } else { float sg = db < 0f ? -1f : 1f; nx = bx * sg; ny = by * sg; nz = bz * sg; }
                    gap = -thick * 0.6f;
                }
                Add(i, j, nx, ny, nz, (x + qx1) * 0.5f, (y + qy1) * 0.5f, (z + qz1) * 0.5f, gap, Rules.CoinRub);
            }
        }

        // ---------------------------------------------------------------- the small steps

        void Pull(float h)
        {
            float gx = Gravity.x * h, gy = Gravity.y * h, gz = Gravity.z * h, low = Magnet[0] * h, high = Magnet[1] * h;
            for (int i = 0; i < Count; i++)
                if (im[i] > 0f)
                {
                    vx[i] += gx; vz[i] += gz;
                    ref var d = ref D[i];
                    vy[i] += gy - (d.At.y < 1.5f && Math.Abs(d.At.z) < Rules.HalfLong + 0.3f ? d.At.z < 0f ? low : high : 0f);
                }
        }

        void Drift(float h)
        {
            for (int i = 0; i < Count; i++)
                if (im[i] > 0f) { px[i] += vx[i] * h; py[i] += vy[i] * h; pz[i] += vz[i] * h; qx[i] += wx[i] * h; qy[i] += wy[i] * h; qz[i] += wz[i] * h; }
            for (int i = Blocks0; i < All; i++) { px[i] += vx[i] * h; py[i] += vy[i] * h; pz[i] += vz[i] * h; }
        }

        void Hit(ref Touch t, float x, float y, float z)
        {
            int a = t.A, b = t.B;
            float m = im[a];
            if (m > 0f)
            {
                vx[a] -= x * m; vy[a] -= y * m; vz[a] -= z * m;
                float cx = t.Ay * z - t.Az * y, cy = t.Az * x - t.Ax * z, cz = t.Ax * y - t.Ay * x, on = ia[a] * (cx * ux[a] + cy * uy[a] + cz * uz[a]), c = ic[a];
                wx[a] -= cx * c + ux[a] * on; wy[a] -= cy * c + uy[a] * on; wz[a] -= cz * c + uz[a] * on;
            }
            m = im[b];
            if (m > 0f)
            {
                vx[b] += x * m; vy[b] += y * m; vz[b] += z * m;
                float cx = t.By * z - t.Bz * y, cy = t.Bz * x - t.Bx * z, cz = t.Bx * y - t.By * x, on = ia[b] * (cx * ux[b] + cy * uy[b] + cz * uz[b]), c = ic[b];
                wx[b] += cx * c + ux[b] * on; wy[b] += cy * c + uy[b] * on; wz[b] += cz * c + uz[b] * on;
            }
        }

        /// <summary>Starts each small step with the pushes of the one before.</summary>
        void Again()
        {
            for (int k = 0; k < touching; k++)
            {
                ref var t = ref now[k];
                if (t.Jn == 0f) continue;
                Hit(ref t, t.Nx * t.Jn + t.Tx * t.Jt + t.Sx * t.Js, t.Ny * t.Jn + t.Ty * t.Jt + t.Sy * t.Js, t.Nz * t.Jn + t.Tz * t.Jt + t.Sz * t.Js);
            }
        }

        void Solve(float h, float rate, float mass, float keep, bool bias, bool backwards)
        {
            float per = 1f / h, rough = Rough;
            for (int n = 0; n < touching; n++)
            {
                ref var t = ref now[backwards ? touching - 1 - n : n];
                int a = t.A, b = t.B;
                // How far they have moved apart since the step began
                float sx = px[b] - px[a] + (qy[b] * t.Bz - qz[b] * t.By) - (qy[a] * t.Az - qz[a] * t.Ay);
                float sy = py[b] - py[a] + (qz[b] * t.Bx - qx[b] * t.Bz) - (qz[a] * t.Ax - qx[a] * t.Az);
                float sz = pz[b] - pz[a] + (qx[b] * t.By - qy[b] * t.Bx) - (qx[a] * t.Ay - qy[a] * t.Ax);
                float gap = t.Gap + sx * t.Nx + sy * t.Ny + sz * t.Nz;
                float extra = 0f, m = 1f, k = 0f;
                if (gap > 0f) extra = gap * per;
                else if (bias) { extra = Math.Max(rate * Math.Min(0f, gap + Slop), -PushOut); m = mass; k = keep; }
                float rx = vx[b] - vx[a] + (wy[b] * t.Bz - wz[b] * t.By) - (wy[a] * t.Az - wz[a] * t.Ay);
                float ry = vy[b] - vy[a] + (wz[b] * t.Bx - wx[b] * t.Bz) - (wz[a] * t.Ax - wx[a] * t.Az);
                float rz = vz[b] - vz[a] + (wx[b] * t.By - wy[b] * t.Bx) - (wx[a] * t.Ay - wy[a] * t.Ax);
                float was = t.Jn, j = -t.Mn * m * (rx * t.Nx + ry * t.Ny + rz * t.Nz + extra) - k * was;
                j = Math.Max(was + j, 0f);
                t.Jn = j;
                if (j > t.Most) t.Most = j;
                float push = j - was;
                // Rubbing: never more than its share of the push
                float limit = t.Rub * rough * j, jt = t.Jt - t.Mt * (rx * t.Tx + ry * t.Ty + rz * t.Tz), js = t.Js - t.Ms * (rx * t.Sx + ry * t.Sy + rz * t.Sz), all = jt * jt + js * js;
                if (all > limit * limit) { all = limit / (float)Math.Sqrt(all); jt *= all; js *= all; }
                float dt = jt - t.Jt, ds = js - t.Js;
                t.Jt = jt; t.Js = js;
                Hit(ref t, t.Nx * push + t.Tx * dt + t.Sx * ds, t.Ny * push + t.Ty * dt + t.Sy * ds, t.Nz * push + t.Tz * dt + t.Sz * ds);
            }
        }

        /// <summary>What came in fast goes back a little.</summary>
        void Bounce()
        {
            for (int n = 0; n < touching; n++)
            {
                ref var t = ref now[n];
                if (t.Most <= 0f) continue;
                int a = t.A, b = t.B;
                if (b >= Blocks0) Load[b - Blocks0] += t.Most;
                if (t.Came > -1.4f) continue;
                float hard = -t.Came * Math.Min(1f, t.Most * 4f);
                Clink += hard;
                if (a == Statue && b < Most) StatueHit = Math.Max(StatueHit, -t.Came / Math.Max(0.05f, D[b].InvMass));
                float v = t.Nx * (vx[b] - vx[a]) + t.Ny * (vy[b] - vy[a]) + t.Nz * (vz[b] - vz[a])
                    + wx[b] * (t.By * t.Nz - t.Bz * t.Ny) + wy[b] * (t.Bz * t.Nx - t.Bx * t.Nz) + wz[b] * (t.Bx * t.Ny - t.By * t.Nx)
                    - (wx[a] * (t.Ay * t.Nz - t.Az * t.Ny) + wy[a] * (t.Az * t.Nx - t.Ax * t.Nz) + wz[a] * (t.Ax * t.Ny - t.Ay * t.Nx));
                float j = -t.Mn * (v + Rules.Bounce * t.Came), was = t.Jn;
                t.Jn = Math.Max(was + j, 0f);
                j = t.Jn - was;
                Hit(ref t, t.Nx * j, t.Ny * j, t.Nz * j);
            }
        }

        void End(float dt)
        {
            for (int i = 0; i < Count; i++)
            {
                stir[i] = false;
                if (im[i] <= 0f) continue;
                ref var d = ref D[i];
                d.At.x += px[i]; d.At.y += py[i]; d.At.z += pz[i];
                float x = qx[i], y = qy[i], z = qz[i], angle = x * x + y * y + z * z;
                // It keeps turning the way it did, even as its axis goes over: that's what holds a rolling coin up
                var w = new Vector3(wx[i], wy[i], wz[i]);
                float across = 1f / d.InvAcross, along = 1f / d.InvAxis, on = Vector3.Dot(w, d.Axis);
                var swing = w * across + d.Axis * (on * (along - across));
                if (angle > 1e-12f)
                {
                    angle = (float)Math.Sqrt(angle);
                    float s = (float)Math.Sin(angle * 0.5f) / angle, c = (float)Math.Cos(angle * 0.5f);
                    var q = d.Turn;
                    float ox = x * s, oy = y * s, oz = z * s;
                    var r = new Quaternion(c * q.x + ox * q.w + oy * q.z - oz * q.y, c * q.y + oy * q.w + oz * q.x - ox * q.z, c * q.z + oz * q.w + ox * q.y - oy * q.x, c * q.w - ox * q.x - oy * q.y - oz * q.z);
                    float l = 1f / (float)Math.Sqrt(r.x * r.x + r.y * r.y + r.z * r.z + r.w * r.w);
                    d.Turn = new Quaternion(r.x * l, r.y * l, r.z * l, r.w * l);
                    d.Axis = new Vector3(2f * (d.Turn.x * d.Turn.y - d.Turn.w * d.Turn.z), 1f - 2f * (d.Turn.x * d.Turn.x + d.Turn.z * d.Turn.z), 2f * (d.Turn.y * d.Turn.z + d.Turn.w * d.Turn.x));
                }
                on = Vector3.Dot(swing, d.Axis);
                w = swing * d.InvAcross + d.Axis * (on * (d.InvAxis - d.InvAcross));
                float drag = i == Statue ? 0.985f : 0.992f;
                float air = i == Statue ? 1f - Rules.StatueDrag * dt : 0.9985f;
                d.Going = new Vector3(vx[i] * air, vy[i] * 0.9985f, vz[i] * air);
                d.Spin = w * drag;
                float turning = d.Spin.sqrMagnitude, most = d.R < 1f ? 60f : 25f;
                if (turning > most * most) d.Spin *= most / (float)Math.Sqrt(turning);
                float slow = d.Going.sqrMagnitude + turning * d.R * d.R * 0.5f;
                if (slow < 0.03f && i != Statue) { d.Going *= 0.92f; d.Spin *= 0.88f; } // all but still: it comes to rest
                if (d.At.y < 1f) Slide += Math.Min(4f, (float)Math.Sqrt(slow));
                stir[i] = slow > 0.02f;
                d.Still = slow > 0.0035f ? 0f : d.Still + dt;
                if (d.Still > 0.35f && i != Statue) { d.Awake = false; d.Going = d.Spin = Vector3.zero; }
            }
            // Whatever moves wakes all it touches
            for (int n = 0; n < touching; n++)
            {
                int a = now[n].A, b = now[n].B;
                if (b >= Most) continue;
                if (stir[a] && !D[b].Awake) Wake(b);
                else if (stir[b] && !D[a].Awake) Wake(a);
            }
        }
    }
}
