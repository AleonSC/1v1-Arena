using UnityEngine;

namespace Train
{
    /// <summary>
    /// The skirts of a gunman's coat: cloth that hangs from the belt round the back, split up the middle, in the wind of the ride.
    /// Points that remember where they were, held together by threads. Only sums in here.
    /// </summary>
    public sealed class TrainCoat
    {
        const int Wide = 6, Tall = 9;
        const float Long = 0.60f, Dt = 1f / 60f;

        /// <summary>The corners of both skirts, and which way the cloth faces there.</summary>
        public readonly Vector3[] Spots = new Vector3[2 * Wide * Tall], Flat = new Vector3[2 * Wide * Tall];
        readonly Vector3[] before = new Vector3[2 * Wide * Tall];
        readonly float[] across = new float[Tall]; // how far apart two threads are, further down
        float left, time;
        bool hung;

        public static int[] Triangles()
        {
            var tris = new int[2 * (Wide - 1) * (Tall - 1) * 6];
            int n = 0;
            for (int s = 0; s < 2; s++)
                for (int r = 0; r < Tall - 1; r++)
                    for (int c = 0; c < Wide - 1; c++)
                    {
                        int k = Spot(s, r, c);
                        new[] { k, k + 1, k + Wide, k + 1, k + Wide + 1, k + Wide }.CopyTo(tris, n);
                        n += 6;
                    }
            return tris;
        }

        /// <summary>Darker where it's tucked under the belt and along the hem.</summary>
        public static Color[] Colors()
        {
            var c = new Color[2 * Wide * Tall];
            for (int s = 0; s < 2; s++)
                for (int r = 0; r < Tall; r++)
                    for (int k = 0; k < Wide; k++) { float v = r == 0 ? 0.62f : r == 1 ? 0.86f : r == Tall - 1 ? 0.84f : 0.95f; c[Spot(s, r, k)] = new Color(v, v * 0.98f, v * 0.94f, 1f); }
            return c;
        }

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
            if (!hung || (Hem(p, 0, 0, 0f, 0f) - Spots[0]).sqrMagnitude > 1f)
            {
                for (int r = 0; r < Tall; r++) across[r] = 1f + 0.42f * r / (Tall - 1f);
                for (int s = 0; s < 2; s++)
                    for (int r = 0; r < Tall; r++)
                        for (int c = 0; c < Wide; c++) { float k = r / (Tall - 1f); before[Spot(s, r, c)] = Spots[Spot(s, r, c)] = Hem(p, s, c, Long * k, 0.10f * k); }
                left = hung ? 0f : 0.5f; // let it fall into place
                hung = true;
            }
            for (left = Mathf.Min(left + dt, 0.6f); left >= Dt; left -= Dt) Step(p, wind);
            for (int s = 0; s < 2; s++) for (int c = 0; c < Wide; c++) Spots[Spot(s, 0, c)] = Hem(p, s, c, 0f, 0f);
            for (int s = 0; s < 2; s++)
                for (int r = 0; r < Tall; r++)
                    for (int c = 0; c < Wide; c++)
                    {
                        Vector3 x = Spots[Spot(s, r, Mathf.Min(c + 1, Wide - 1))] - Spots[Spot(s, r, Mathf.Max(c - 1, 0))], y = Spots[Spot(s, Mathf.Min(r + 1, Tall - 1), c)] - Spots[Spot(s, Mathf.Max(r - 1, 0), c)];
                        Flat[Spot(s, r, c)] = Vector3.Cross(x, y).normalized;
                    }
        }

        void Step(TrainPose p, Vector3 wind)
        {
            time += Dt;
            for (int i = 0; i < Spots.Length; i++)
            {
                if (i / Wide % Tall == 0) continue;
                Vector3 at = Spots[i], v = (at - before[i]) / Dt;
                float gust = 0.75f + 0.35f * Mathf.Sin(time * 11.3f + at.y * 9f + i % Wide * 0.7f) + 0.30f * Mathf.Sin(time * 17.9f + at.x * 13f + i * 0.31f);
                var push = (wind * gust + new Vector3(Mathf.Sin(time * 13.1f + at.y * 7f) * 0.10f, 0.10f * Mathf.Sin(time * 9.7f + at.x * 11f), 0f) * wind.magnitude - v) * 2.4f;
                before[i] = at;
                Spots[i] = at + v * (Dt * 0.985f) + (push + Vector3.down * TrainLine.Gravity) * (Dt * Dt);
            }
            for (int s = 0; s < 2; s++) for (int c = 0; c < Wide; c++) Spots[Spot(s, 0, c)] = Hem(p, s, c, 0f, 0f);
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
            var d = Spots[b] - Spots[a];
            float now = d.magnitude;
            if (now < 1e-5f) return;
            d *= (now - far) / now;
            if (held) { Spots[b] -= d; return; }
            Spots[a] += d * 0.5f; Spots[b] -= d * 0.5f;
        }
        /// <summary>Cloth this thick doesn't fold up flat.</summary>
        void Apart(int a, int b, float least, bool held) { if ((Spots[b] - Spots[a]).sqrMagnitude < least * least) Tie(a, b, least, held); }

        /// <summary>Out of the legs, and off the roof. A little further than the legs are thick: between its points the cloth cuts corners.</summary>
        void Keep(TrainPose p)
        {
            float floor = p.Stand.At.y > -1f ? 0.012f : -99f;
            for (int i = 0; i < Spots.Length; i++)
            {
                if (i / Wide % Tall == 0) continue;
                Out(ref Spots[i], p, (int)Bone.LegL, 0.116f, 0.093f); Out(ref Spots[i], p, (int)Bone.LegR, 0.116f, 0.093f);
                Out(ref Spots[i], p, (int)Bone.ShinL, 0.090f, 0.080f); Out(ref Spots[i], p, (int)Bone.ShinR, 0.090f, 0.080f);
                if (Spots[i].y < floor) Spots[i].y = floor;
            }
        }

        static void Out(ref Vector3 at, TrainPose p, int bone, float thick, float thin)
        {
            Vector3 a = p.From[bone], d = p.To[bone] - a;
            float k = Mathf.Clamp01(Vector3.Dot(at - a, d) / d.sqrMagnitude), r = Mathf.Lerp(thick, thin, k);
            var off = at - (a + d * k);
            float far = off.sqrMagnitude;
            if (far < r * r && far > 1e-8f) at += off * (r / Mathf.Sqrt(far) - 1f);
        }
    }
}
