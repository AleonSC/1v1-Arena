using UnityEngine;

namespace Rainbow.Sim
{
    /// <summary>
    /// An open sack and the coins in it. Nothing here decides that gold is spilled: the sack is held up by springs, so it lags
    /// behind, tips and bounces with whoever carries it, and the coins are little balls that push each other and the cloth.
    /// What goes over the rim is gone. Everything is in the course's own space.
    /// </summary>
    public sealed class Sack
    {
        /// <summary>In the sack. Loose: flying or rolling. Lying: come to rest. Back: on its way into the sack again.</summary>
        public enum Is : byte { In, Loose, Lying, Back, Gone }

        public const float Coin = 0.057f; // radius of the ball it counts as
        /// <summary>The cloth from the middle of the bottom to the rim: how wide, how high. See Neck for the last two.</summary>
        static readonly Vector2[] cloth = { new Vector2(0f, 0f), new Vector2(0.17f, 0f), new Vector2(0.252f, 0.085f), new Vector2(0.285f, 0.22f), new Vector2(0.27f, 0.35f), new Vector2(0.24f, 0.45f), new Vector2(0.27f, 0.53f) };
        const float Brim = 0.53f; // how high the rim is with every coin in it
        const float NeckShut = 0.15f, RimShut = 0.02f;
        const int Parts = 4; // steps of the coins to one of the game

        /// <summary>The middle of its bottom, which way its mouth points, and how fast both change.</summary>
        public Vector3 At, Vel, Up = Vector3.up, Spin;
        /// <summary>0 held shut, 1 open.</summary>
        public float Open = 1f;
        /// <summary>How tall it stands: it slumps as it empties, so the last coins are as easily lost as the first, and grows with what the flags add.</summary>
        public float Tall = 1f;
        /// <summary>How high its rim is.</summary>
        public float High => Brim * Tall;

        public readonly Vector3[] X = new Vector3[Rules.Most], V = new Vector3[Rules.Most];
        public readonly Is[] State = new Is[Rules.Most];
        /// <summary>Seconds since it got into that state.</summary>
        public readonly float[] Age = new float[Rules.Most];
        readonly Vector3[] was = new Vector3[Rules.Most], from = new Vector3[Rules.Most];
        readonly Vector2[] wall = new Vector2[cloth.Length];
        readonly int[] inside = new int[Rules.Most];
        int many;
        float lid; // how high above its bottom the mouth is held shut

        public int Count { get; private set; }
        /// <summary>Coins that could still be picked up.</summary>
        public int Loose { get; private set; }
        /// <summary>1 with as much in it as at the start; the flags can make it more.</summary>
        public float Full => Count / (float)Rules.Coins;
        float Height => Full > 1f ? Full : Mathf.Lerp(Rules.Slumped, 1f, Full);

        // ---------------------------------------------------------------- filling it

        public void Fill(Vector3 at)
        {
            At = at; Vel = Vector3.zero; Up = Vector3.up; Spin = Vector3.zero; Open = Tall = 1f;
            for (int i = 0; i < X.Length; i++)
            {
                // Layers of twelve: three in the middle and nine round them. The rest falls into place.
                if (i >= Rules.Coins) { Set(i, Is.Gone); continue; } // for the flags to give
                int layer = i / 12, k = i % 12;
                float a = (k < 3 ? k / 3f : k / 9f) * Mathf.PI * 2f + layer * 0.5f, r = k < 3 ? 0.06f : 0.165f;
                X[i] = at + new Vector3(Mathf.Cos(a) * r, 0.06f + layer * 0.1f, Mathf.Sin(a) * r);
                V[i] = Vector3.zero;
                State[i] = Is.In; Age[i] = 0f;
            }
            Tally();
        }

        /// <summary>New coins, which hop into the sack from there one after the other.</summary>
        public void Give(Vector3 at, int coins)
        {
            for (int i = 0, n = 0; i < X.Length && n < coins; i++)
            {
                if (State[i] != Is.Gone) continue;
                Set(i, Is.Back);
                Age[i] = -0.07f * n++;
                X[i] = from[i] = at;
                V[i] = Vector3.zero;
            }
            Tally();
        }

        /// <summary>Puts back what flew out in the last few seconds and hasn't landed anywhere, and what was on its way in.</summary>
        public void Gather(float seconds)
        {
            for (int i = 0; i < X.Length; i++)
            {
                if (State[i] != Is.Back && (State[i] != Is.Loose || Age[i] > seconds)) continue;
                Set(i, Is.In);
                float a = i * 2.4f, q = 0.15f * Mathf.Sqrt((i + 0.5f) / X.Length);
                X[i] = At + new Vector3(Mathf.Cos(a) * q, High * (0.5f + 0.4f * i / X.Length), Mathf.Sin(a) * q);
            }
            Tally();
        }

        /// <summary>Puts it somewhere else with everything that is in it, and takes some out: the toll of a fall.</summary>
        public void Carry(Vector3 at, int keep)
        {
            Vector3 side = Side(Up);
            for (int i = 0; i < X.Length; i++)
            {
                if (State[i] == Is.Back) State[i] = Is.In;
                if (State[i] != Is.In) { if (State[i] == Is.Loose) Set(i, Is.Gone); continue; }
                Vector3 d = X[i] - At, across = Vector3.Cross(Up, side);
                X[i] = at + new Vector3(Vector3.Dot(d, side), Mathf.Clamp(Vector3.Dot(d, Up), Coin, High), Vector3.Dot(d, across)) * 0.96f;
                V[i] = Vector3.zero;
            }
            At = at; Vel = Vector3.zero; Up = Vector3.up; Spin = Vector3.zero; Open = 1f;
            Tally();
            while (Count > keep)
            {
                int top = -1;
                for (int i = 0; i < X.Length; i++) if (State[i] == Is.In && (top < 0 || X[i].y > X[top].y)) top = i;
                Set(top, Is.Gone);
                Tally();
            }
            Tall = Height;
        }

        static Vector3 Side(Vector3 up) => Vector3.Normalize(Vector3.Cross(up, Mathf.Abs(up.z) < 0.8f ? Vector3.forward : Vector3.right));

        void Set(int i, Is state) { State[i] = state; Age[i] = 0f; }

        void Tally()
        {
            Count = Loose = 0;
            for (int i = 0; i < State.Length; i++)
                if (State[i] == Is.In) Count++;
                else if (State[i] != Is.Gone) Loose++;
        }

        // ---------------------------------------------------------------- one step

        /// <summary>
        /// hold: where the hands want its bottom, moving at holdVel; up: where they want its mouth to point. hug: 0 carried, 1 held tight. back: 1 lying against somebody's back.
        /// flying: with no ground underfoot the arms give way at once, on the ground they spring back.
        /// wind: a push sideways. Returns how many coins went over the rim.
        /// </summary>
        public int Step(Vector3 hold, Vector3 holdVel, Vector3 up, float hug, float back, float open, bool flying, Vector3 wind, Course course, float dt)
        {
            float h = dt / Parts, openWas = Open;
            Vector3 start = hold - holdVel * dt;
            float upright = Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(Rules.Upright, Rules.UprightLoaded, Full), Rules.BackUpright, back), Rules.HugUpright, hug * hug);
            float damping = Mathf.Lerp(Mathf.Lerp(flying ? Rules.DampingInAir : Rules.Damping, Rules.BackDamping, back), Rules.HugDamping, hug);
            // In the air the arms give and stay so: springing back up there would throw the gold out.
            float give = 2f * Rules.Arms * (flying ? 1f : Mathf.Lerp(Rules.ArmsDamping, 1f, hug)), spring = flying ? 14f : Rules.Arms * Rules.Arms;
            Tall = Mathf.MoveTowards(Tall, Height, 0.35f * dt);
            int before = Count;
            for (int part = 1; part <= Parts; part++)
            {
                float t = part / (float)Parts;
                Open = Mathf.Lerp(openWas, open, t);
                // The arms: a spring to where the hands want it.
                Vector3 to = start + holdVel * (dt * t);
                Vector3 push = (to - At) * spring + (holdVel - Vel) * give;
                Vel += push * h;
                At += Vel * h;
                // Pushed at the bottom, the top stays behind; the arms bring it upright again.
                Vector3 tip = Vector3.Cross(Up, up) * (upright * upright) - Spin * (2f * damping * upright);
                tip += Vector3.Cross(Up, wind - Flat(push)) * (flying ? Rules.ToppleInAir : Rules.Topple) * (1f - 0.75f * hug) * (1f - 0.35f * back);
                Spin += tip * h;
                Vector3 upWas = Up;
                Up = Vector3.Normalize(Up + Vector3.Cross(Spin, Up) * h);
                Coins(h, upWas);
            }
            for (int i = 0; i < X.Length; i++) { Age[i] += dt; if (State[i] == Is.Loose) Fly(i, course, dt); else if (State[i] == Is.Back) Return(i, dt); }
            Tally();
            return Mathf.Max(0, before - Count);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void Shape()
        {
            for (int i = 0; i < cloth.Length; i++) wall[i] = new Vector2(cloth[i].x, cloth[i].y * (i < 2 ? 1f : Tall));
            int neck = cloth.Length - 2, rim = cloth.Length - 1;
            wall[neck].x = Mathf.Lerp(NeckShut, cloth[neck].x, Open);
            wall[rim].x = Mathf.Lerp(RimShut, cloth[rim].x, Open);
            lid = Open < 0.97f ? High + Mathf.Lerp(-0.05f, 0.2f, Open) : 9f;
            wall[neck - 1].x = Mathf.Lerp(cloth[neck - 1].x * 0.86f, cloth[neck - 1].x, Open);
        }

        void Coins(float h, Vector3 upWas)
        {
            Shape();
            many = 0;
            Vector3 g = new Vector3(0f, -Rules.Gravity * h, 0f), move = Vel * h;
            for (int i = 0; i < X.Length; i++)
            {
                if (State[i] != Is.In) continue;
                inside[many++] = i;
                was[i] = X[i];
                V[i] += g;
                X[i] += V[i] * h;
            }
            // How the cloth turned in this step: what is d away from the bottom went along by turned x d.
            Vector3 turned = Vector3.Cross(upWas, Up);
            for (int round = 0; round < 2; round++)
            {
                Apart();
                for (int a = 0; a < many; a++) Contain(inside[a], move, turned);
            }
            for (int a = 0; a < many; a++)
            {
                int i = inside[a];
                Vector3 v = (X[i] - was[i]) / h;
                // Pushing apart mustn't shoot them out: next to the sack, a coin only gains so much speed in one step.
                Vector3 with = Vel + Vector3.Cross(Spin, X[i] - At), gain = v - V[i];
                float most = 0.35f + 0.6f * (with - V[i]).magnitude, much = gain.magnitude;
                if (much > most) v = V[i] + gain * (most / much);
                V[i] = with + (v - with) * (1f - 2.5f * h);
            }
        }

        // Plain numbers, side by side: this is the one loop that costs anything.
        readonly float[] px = new float[Rules.Most], py = new float[Rules.Most], pz = new float[Rules.Most];
        readonly float[] wx = new float[Rules.Most], wy = new float[Rules.Most], wz = new float[Rules.Most];

        /// <summary>Pushes coins that are in each other apart.</summary>
        void Apart()
        {
            const float wide = Coin * 2f, sqWide = wide * wide;
            for (int a = 0; a < many; a++)
            {
                Vector3 p = X[inside[a]], w = was[inside[a]];
                px[a] = p.x; py[a] = p.y; pz[a] = p.z; wx[a] = w.x; wy[a] = w.y; wz[a] = w.z;
            }
            for (int a = 0; a < many; a++)
            {
                float ax = px[a], ay = py[a], az = pz[a];
                for (int b = a + 1; b < many; b++)
                {
                    float x = ax - px[b];
                    if (x >= wide || x <= -wide) continue;
                    float y = ay - py[b];
                    if (y >= wide || y <= -wide) continue;
                    float z = az - pz[b], sq = x * x + y * y + z * z;
                    if (sq >= sqWide || sq < 1e-12f) continue;
                    float far = Mathf.Sqrt(sq), deep = wide - far, half = deep * 0.5f / far;
                    ax += x * half; ay += y * half; az += z * half;
                    px[b] -= x * half; py[b] -= y * half; pz[b] -= z * half;
                    // Rubbing: they drag each other along.
                    float sx = ax - wx[a] - (px[b] - wx[b]), sy = ay - wy[a] - (py[b] - wy[b]), sz = az - wz[a] - (pz[b] - wz[b]);
                    float along = (sx * x + sy * y + sz * z) / sq;
                    sx -= x * along; sy -= y * along; sz -= z * along;
                    float s = Mathf.Sqrt(sx * sx + sy * sy + sz * sz);
                    if (s < 1e-7f) continue;
                    s = 0.5f * Mathf.Min(1f, Rules.Rub * deep / s);
                    ax -= sx * s; ay -= sy * s; az -= sz * s;
                    px[b] += sx * s; py[b] += sy * s; pz[b] += sz * s;
                }
                px[a] = ax; py[a] = ay; pz[a] = az;
            }
            for (int a = 0; a < many; a++) X[inside[a]] = new Vector3(px[a], py[a], pz[a]);
        }

        /// <summary>Keeps a coin inside the cloth, and lets the cloth drag it along.</summary>
        void Contain(int i, Vector3 move, Vector3 turned)
        {
            Vector3 x = X[i];
            float dx = x.x - At.x, dy = x.y - At.y, dz = x.z - At.z;
            float y = dx * Up.x + dy * Up.y + dz * Up.z;
            float ox = dx - Up.x * y, oy = dy - Up.y * y, oz = dz - Up.z * y, r = Mathf.Sqrt(ox * ox + oy * oy + oz * oz);
            if (r > 1e-6f) { ox /= r; oy /= r; oz /= r; }
            else { Vector3 any = Side(Up); ox = any.x; oy = any.y; oz = any.z; }
            float high = High;
            if (y > lid && r < cloth[cloth.Length - 1].x) // the hand that shuts the mouth presses it back in
            {
                float over = y - lid;
                x.x -= Up.x * over; x.y -= Up.y * over; x.z -= Up.z * over;
                dx = x.x - At.x; dy = x.y - At.y; dz = x.z - At.z;
                y = lid;
                X[i] = x;
            }
            if (y > high)
            {
                if (r > Mathf.Max(cloth[cloth.Length - 1].x, wall[wall.Length - 1].x) + Coin * 0.5f || y > high + 0.5f) { Set(i, Is.Loose); V[i] = (x - was[i]) * (Parts / (1f / 60f)); }
                if (y > high + Coin) return;
            }
            // The nearest spot of the cloth, seen from the side: r out from the middle, y up.
            float best = 1e9f, nr = 0f, ny = 0f, wide = -1f;
            for (int k = 1; k < wall.Length; k++)
            {
                float ar = wall[k - 1].x, ay = wall[k - 1].y, br = wall[k].x - ar, by = wall[k].y - ay;
                float t = ((r - ar) * br + (y - ay) * by) / (br * br + by * by);
                t = t < 0f ? 0f : t > 1f ? 1f : t;
                float qr = r - ar - br * t, qy = y - ay - by * t, sq = qr * qr + qy * qy;
                if (sq < best) { best = sq; nr = qr; ny = qy; }
                if (wide < 0f && k > 1 && y <= wall[k].y) wide = ar + br * Mathf.Clamp01((y - ay) / by); // how wide it is up here
            }
            float far = Mathf.Sqrt(best);
            bool through = y < 0f || y < high && r > wide; // to the wrong side: the cloth never lets go of it
            if (!through && far >= Coin) return;
            if (far > 1e-6f) { float n = through ? -1f / far : 1f / far; nr *= n; ny *= n; }
            else { nr = -1f; ny = 0f; }
            float deep = through ? Coin + far : Coin - far;
            float nx = ox * nr + Up.x * ny, nY = oy * nr + Up.y * ny, nz = oz * nr + Up.z * ny;
            float x1 = x.x + nx * deep, y1 = x.y + nY * deep, z1 = x.z + nz * deep;
            // How it slips along the cloth, which went on by move and turned round its bottom.
            Vector3 w = was[i];
            float sx = x1 - w.x - move.x - (turned.y * dz - turned.z * dy), sy = y1 - w.y - move.y - (turned.z * dx - turned.x * dz), sz = z1 - w.z - move.z - (turned.x * dy - turned.y * dx);
            float along = sx * nx + sy * nY + sz * nz;
            sx -= nx * along; sy -= nY * along; sz -= nz * along;
            float s = Mathf.Sqrt(sx * sx + sy * sy + sz * sz);
            s = s > 1e-7f ? Mathf.Min(1f, Rules.RubCloth * deep / s) : 0f;
            X[i] = new Vector3(x1 - sx * s, y1 - sy * s, z1 - sz * s);
        }

        // ---------------------------------------------------------------- out of the sack

        void Fly(int i, Course course, float dt)
        {
            for (int half = 0; half < 2; half++)
            {
                float h = dt * 0.5f;
                V[i] += new Vector3(0f, -Rules.Gravity * h, 0f);
                X[i] += V[i] * h;
                bool still = false;
                foreach (var s in course.Near(X[i].z))
                {
                    if (!s.There) continue;
                    float far = s.Distance(X[i], out Vector3 n) - Coin;
                    if (far >= 0f) continue;
                    X[i] -= n * far;
                    Vector3 ground = s.VelAt(X[i]), v = V[i] - ground;
                    float into = Vector3.Dot(v, n);
                    if (into >= 0f) continue;
                    Vector3 along = v - n * into;
                    v = along * Mathf.Max(0f, 1f - (s.Grip < 0.5f ? 0.02f : 0.12f)) - n * (into < -0.6f ? into * 0.38f : 0f);
                    V[i] = ground + v;
                    still |= n.y > 0.6f && v.sqrMagnitude < 0.02f && s.Grip > 0.5f && s.Way == Way.Still;
                }
                if (still && Age[i] > 0.3f) { Set(i, Is.Lying); V[i] = Vector3.zero; return; }
            }
            // The mouth of the sack may catch it again.
            Vector3 d = X[i] - At;
            float y = Vector3.Dot(d, Up);
            if (y > High * 0.8f && y < High + 0.1f && Open > 0.5f && Age[i] > 0.15f && (d - Up * y).magnitude < cloth[cloth.Length - 1].x - Coin && Vector3.Dot(V[i] - Vel, Up) < 0f) { Set(i, Is.In); return; }
            if (Age[i] > 6f || X[i].y < At.y - 40f) Set(i, Is.Gone); // down in the clouds
        }

        /// <summary>Picks up what lies near the feet. Returns how many.</summary>
        public int Pick(Vector3 feet)
        {
            int n = 0;
            for (int i = 0; i < X.Length; i++)
            {
                if (State[i] != Is.Lying && !(State[i] == Is.Loose && Age[i] > Rules.PickAfter)) continue;
                Vector3 d = X[i] - feet;
                if (d.x * d.x + d.z * d.z > Rules.PickNear * Rules.PickNear || Mathf.Abs(d.y) > 0.7f) continue;
                Set(i, Is.Back);
                from[i] = X[i];
                n++;
            }
            return n;
        }

        void Return(int i, float dt)
        {
            const float takes = 0.38f;
            float t = Mathf.Min(1f, Age[i] / takes);
            Vector3 to = At + Up * (High + 0.05f), p = Vector3.Lerp(from[i], to, t);
            p.y = Mathf.Lerp(from[i].y, to.y + 0.25f * Mathf.Sin(t * Mathf.PI), 1f - (1f - t) * (1f - t));
            X[i] = p;
            if (t < 1f) return;
            Set(i, Is.In);
            V[i] = Vel - Up * 1.5f;
        }
    }
}
