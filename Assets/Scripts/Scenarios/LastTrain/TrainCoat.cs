using UnityEngine;

namespace Train
{
    /// <summary>
    /// The skirts of a gunman's coat: cloth that hangs from the belt round the back, split up the middle, in the wind of the ride.
    /// A few points that remember where they were, held together by threads, swing; what is drawn is finer cloth sewn through them, with
    /// pleats and a thickness. skirts() in Art/LastTrain/tailor.py does the same for the cards. Only sums in here.
    /// </summary>
    public sealed class TrainCoat
    {
        const int Wide = 6, Tall = 9, All = 2 * Wide * Tall;
        const int Finer = 4, Across = (Wide - 1) * Finer + 1, Down = (Tall - 1) * Finer + 1, Face = Across * Down; // how many times finer it is drawn; one side of one skirt
        const float Long = 0.60f, Dt = 1f / 60f, Thick = 0.006f, Pleat = 0.016f;

        /// <summary>The corners of both skirts, each outside and in, and which way the cloth faces there.</summary>
        public readonly Vector3[] Spots = new Vector3[4 * Face], Flat = new Vector3[4 * Face];
        readonly Vector3[] knots = new Vector3[All], before = new Vector3[All], rows = new Vector3[Tall * Across];
        readonly float[] across = new float[Tall]; // how far apart two threads are, further down
        readonly Vector2 thigh, shin; // how thick a leg is at its top and at its foot, with what is worn on it
        float left, time;
        bool hung;

        public TrainCoat(int who)
        {
            thigh = who == 0 ? new Vector2(0.118f, 0.095f) : new Vector2(0.122f, 0.098f); // the blue one wears chaps
            shin = who == 0 ? new Vector2(0.108f, 0.100f) : new Vector2(0.098f, 0.118f);
        }

        public static int[] Triangles()
        {
            var tris = new int[2 * 6 * (2 * (Across - 1) * (Down - 1) + (Across - 1) + 2 * (Down - 1))];
            int n = 0;
            void Quad(int a, int b, int c, int d) { tris[n++] = a; tris[n++] = b; tris[n++] = c; tris[n++] = b; tris[n++] = d; tris[n++] = c; }
            for (int side = 0; side < 4; side++)
                for (int r = 0; r < Down - 1; r++)
                    for (int c = 0; c < Across - 1; c++) { int k = side * Face + r * Across + c; Quad(k, k + 1, k + Across, k + Across + 1); }
            for (int s = 0; s < 2; s++) // its edges: along the hem and down both sides
            {
                int k = 2 * s * Face, hem = k + (Down - 1) * Across, end = Across - 1;
                for (int c = 0; c < Across - 1; c++) Quad(hem + c, hem + c + 1, hem + c + Face, hem + c + 1 + Face);
                for (int r = 0; r < Down - 1; r++) { int a = k + r * Across; Quad(a, a + Across, a + Face, a + Across + Face); a += end; Quad(a, a + Across, a + Face, a + Across + Face); }
            }
            return tris;
        }

        /// <summary>One ink: the player's.</summary>
        public static Color[] Colors()
        {
            var c = new Color[4 * Face];
            for (int i = 0; i < c.Length; i++) c[i] = Color.white;
            return c;
        }

        // ---------------------------------------------------------------- the cloth that's drawn

        static readonly float[] weights = Weights(), pleats = Pleats();

        /// <summary>A smooth line through four points: how much each of them counts, at each step from the second to the third.</summary>
        static float[] Weights()
        {
            var w = new float[4 * (Finer + 1)];
            for (int i = 0; i <= Finer; i++)
            {
                float t = i / (float)Finer;
                w[4 * i] = t * (-1f + t * (2f - t)) / 2f; w[4 * i + 1] = 1f + t * t * (3f * t - 5f) / 2f; w[4 * i + 2] = t * (1f + t * (4f - 3f * t)) / 2f; w[4 * i + 3] = t * t * (t - 1f) / 2f;
            }
            return w;
        }

        /// <summary>How far each corner stands out: nothing at the belt, folds at the hem.</summary>
        static float[] Pleats()
        {
            var p = new float[Face];
            for (int r = 0; r < Down; r++)
                for (int c = 0; c < Across; c++) p[r * Across + c] = Pleat * Mathf.Sin(c / (Across - 1f) * 4f * Mathf.PI + 0.4f) * Mathf.Pow(r / (Down - 1f), 1.2f);
            return p;
        }

        /// <summary>A line of points made finer. from, by: where the first is and how far on the next. Beyond its ends it goes straight on.</summary>
        static void Finely(Vector3[] a, int from, int by, int count, Vector3[] b, int to, int step)
        {
            for (int i = 0; i <= (count - 1) * Finer; i++)
            {
                int c = Mathf.Min(i / Finer, count - 2), w = 4 * (i - c * Finer);
                Vector3 p = a[from + c * by], q = a[from + (c + 1) * by], o = c > 0 ? a[from + (c - 1) * by] : p * 2f - q, r = c < count - 2 ? a[from + (c + 2) * by] : q * 2f - p;
                b[to + i * step] = o * weights[w] + p * weights[w + 1] + q * weights[w + 2] + r * weights[w + 3];
            }
        }

        /// <summary>Which way one side of a skirt faces.</summary>
        void Facing(int at)
        {
            for (int r = 0; r < Down; r++)
                for (int c = 0; c < Across; c++)
                {
                    int k = at + r * Across + c;
                    Vector3 x = Spots[c < Across - 1 ? k + 1 : k] - Spots[c > 0 ? k - 1 : k], y = Spots[r < Down - 1 ? k + Across : k] - Spots[r > 0 ? k - Across : k];
                    Flat[k] = Vector3.Cross(x, y).normalized;
                }
        }

        void Sew()
        {
            for (int s = 0; s < 2; s++)
            {
                int at = 2 * s * Face;
                for (int r = 0; r < Tall; r++) Finely(knots, Spot(s, r, 0), 1, Wide, rows, r * Across, 1);
                for (int c = 0; c < Across; c++) Finely(rows, c, Across, Tall, Spots, at + c, Across);
                Facing(at);
                for (int i = 0; i < Face; i++) Spots[at + i] += Flat[at + i] * pleats[i];
                Facing(at);
                for (int i = 0; i < Face; i++)
                {
                    Vector3 p = Spots[at + i], n = Flat[at + i];
                    Spots[at + i] = p + n * Thick; Spots[at + Face + i] = p - n * Thick; Flat[at + Face + i] = -n;
                }
            }
        }

        // ---------------------------------------------------------------- the points that swing

        static int Spot(int side, int row, int col) => (side * Tall + row) * Wide + col;

        /// <summary>Where the cloth is sewn on: from the left or right hip round to the back.</summary>
        static Vector3 Hem(TrainPose p, int side, int col, float down, float out_)
        {
            const int hips = (int)Bone.Hips;
            Vector3 up = (p.To[hips] - p.From[hips]).normalized, front = p.Pole[hips], right = Vector3.Cross(up, front);
            float a = Mathf.Lerp(66f, 178f, col / (Wide - 1f)) * Mathf.Deg2Rad * (side == 0 ? -1f : 1f);
            return p.From[hips] + up * (0.022f - down) + right * (Mathf.Sin(a) * (0.152f + out_)) + front * (Mathf.Cos(a) * (0.124f + out_) - 0.006f);
        }

        /// <summary>wind: how fast the air goes, and where to.</summary>
        public void Update(TrainPose p, Vector3 wind, float dt)
        {
            if (!hung || (Hem(p, 0, 0, 0f, 0f) - knots[0]).sqrMagnitude > 1f)
            {
                for (int r = 0; r < Tall; r++) across[r] = 1f + 0.42f * r / (Tall - 1f);
                for (int s = 0; s < 2; s++)
                    for (int r = 0; r < Tall; r++)
                        for (int c = 0; c < Wide; c++) { float k = r / (Tall - 1f); before[Spot(s, r, c)] = knots[Spot(s, r, c)] = Hem(p, s, c, Long * k, 0.10f * k); }
                left = hung ? 0f : 0.5f; // let it fall into place
                hung = true;
            }
            for (left = Mathf.Min(left + dt, 0.6f); left >= Dt; left -= Dt) Step(p, wind);
            for (int s = 0; s < 2; s++) for (int c = 0; c < Wide; c++) knots[Spot(s, 0, c)] = Hem(p, s, c, 0f, 0f);
            Sew();
        }

        void Step(TrainPose p, Vector3 wind)
        {
            time += Dt;
            for (int i = 0; i < All; i++)
            {
                if (i / Wide % Tall == 0) continue;
                Vector3 at = knots[i], v = (at - before[i]) / Dt;
                float gust = 0.75f + 0.35f * Mathf.Sin(time * 11.3f + at.y * 9f + i % Wide * 0.7f) + 0.30f * Mathf.Sin(time * 17.9f + at.x * 13f + i * 0.31f);
                var push = (wind * gust + new Vector3(Mathf.Sin(time * 13.1f + at.y * 7f) * 0.10f, 0.10f * Mathf.Sin(time * 9.7f + at.x * 11f), 0f) * wind.magnitude - v) * 2.4f;
                before[i] = at;
                knots[i] = at + v * (Dt * 0.985f) + (push + Vector3.down * TrainLine.Gravity) * (Dt * Dt);
            }
            for (int s = 0; s < 2; s++) for (int c = 0; c < Wide; c++) knots[Spot(s, 0, c)] = Hem(p, s, c, 0f, 0f);
            float down = Long / (Tall - 1f), wide = 0.056f;
            for (int turn = 0; turn < 5; turn++)
            {
                for (int s = 0; s < 2; s++)
                    for (int r = 0; r < Tall; r++)
                        for (int c = 0; c < Wide; c++)
                        {
                            int k = Spot(s, r, c);
                            if (r > 0) Tie(k - Wide, k, down, r == 1);
                            if (r > 1) Apart(k - 2 * Wide, k, down * 1.7f, r == 2);
                            if (c > 0 && r > 0) Tie(k - 1, k, wide * across[r], false);
                            if (c > 1 && r > 0) Apart(k - 2, k, wide * across[r] * 1.5f, false);
                        }
                Keep(p);
            }
        }

        /// <summary>A thread between two points. held: the first doesn't give.</summary>
        void Tie(int a, int b, float far, bool held)
        {
            var d = knots[b] - knots[a];
            float now = d.magnitude;
            if (now < 1e-5f) return;
            d *= (now - far) / now;
            if (held) { knots[b] -= d; return; }
            knots[a] += d * 0.5f; knots[b] -= d * 0.5f;
        }
        /// <summary>Cloth this thick doesn't fold up flat.</summary>
        void Apart(int a, int b, float least, bool held) { if ((knots[b] - knots[a]).sqrMagnitude < least * least) Tie(a, b, least, held); }

        /// <summary>Out of the legs, and off the roof. A little further than the legs are thick: between its points the cloth cuts corners.</summary>
        void Keep(TrainPose p)
        {
            float floor = p.Stand.At.y > -1f ? 0.012f : -99f;
            for (int i = 0; i < All; i++)
            {
                if (i / Wide % Tall == 0) continue;
                Out(ref knots[i], p, (int)Bone.LegL, thigh); Out(ref knots[i], p, (int)Bone.LegR, thigh);
                Out(ref knots[i], p, (int)Bone.ShinL, shin); Out(ref knots[i], p, (int)Bone.ShinR, shin);
                if (knots[i].y < floor) knots[i].y = floor;
            }
        }

        static void Out(ref Vector3 at, TrainPose p, int bone, Vector2 thick)
        {
            Vector3 a = p.From[bone], d = p.To[bone] - a;
            float k = Mathf.Clamp01(Vector3.Dot(at - a, d) / d.sqrMagnitude), r = Mathf.Lerp(thick.x, thick.y, k);
            var off = at - (a + d * k);
            float far = off.sqrMagnitude;
            if (far < r * r && far > 1e-8f) at += off * (r / Mathf.Sqrt(far) - 1f);
        }
    }
}
