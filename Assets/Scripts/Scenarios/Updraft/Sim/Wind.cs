using System.Threading.Tasks;
using UnityEngine;

namespace Fold.Sim
{
    /// <summary>
    /// The air above the town. First a guess: wind that blows harder the higher up, still or turning back behind every building.
    /// Then it is put right until no air is made or lost anywhere and none goes through a wall. That makes it squeeze between
    /// towers, climb up the fronts and sink behind them (a "mass-consistent" wind field, as used to see where smoke goes in a town).
    /// On top of it: gusts that drift along with the wind, rougher behind buildings, and warm air over sun-baked roofs.
    /// All speeds are on screen, in the planes' own time (see Rules.Big and Rules.Pace).
    /// </summary>
    public sealed class Wind
    {
        public const float Cell = 8f;
        const int X = 74, Y = 20, Z = 82;
        const float FromX = -X * Cell * 0.5f, FromZ = -136f;
        const int Slab = X * Y;

        /// <summary>Where it blows to, and how hard at the height of the balcony, in metres a second on a real one.</summary>
        public readonly Vector3 Way;
        public readonly float Speed;
        /// <summary>0 to 1: how gusty the forecast calls it.</summary>
        public readonly float Rough;
        public readonly City City;

        // On the walls between cells, each on the side towards 0; and how rough it is in the middle of each cell.
        readonly float[] u = new float[X * Y * Z], v = new float[X * Y * Z], w = new float[X * Y * Z], rough = new float[X * Y * Z];
        readonly bool[] solid = new bool[X * Y * Z];

        const int Modes = 14;
        readonly Vector3[] wave = new Vector3[Modes], push = new Vector3[Modes];
        readonly float[] beat = new float[Modes], shift = new float[Modes];
        readonly Vector3[] warm;

        // It takes a moment to work out, and nothing flies before a plane is folded: so that is done on the side.
        Task work;
        /// <summary>Asking before this is allowed, but then it has to be waited for.</summary>
        public bool Ready => work == null || work.IsCompleted;
        void Wait() { var w = work; if (w == null) return; w.Wait(); work = null; }

        public Wind(City city, int seed)
        {
            City = city;
            var dice = new Dice(seed, 2);
            float angle = dice.Roll(-Mathf.PI, Mathf.PI);
            Way = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            // Straight into the faces of the players it is never a storm.
            Speed = Mathf.Lerp(Rules.Calm, Rules.Breeze, dice.Roll()) * (1f - 0.35f * Mathf.Max(0f, -Way.z));
            Rough = dice.Roll();
            Gusts(ref dice);
            int hot = 0;
            foreach (var b in city.Blocks) if (b.Hot) hot++;
            warm = new Vector3[hot];
            foreach (var b in city.Blocks) if (b.Hot) warm[--hot] = new Vector3(b.Middle.x, b.Top, b.Middle.y);
            work = Task.Run(() => { Guess(); PutRight(); });
        }

        static int At(int x, int y, int z) => z * Slab + y * X + x;
        static Vector3 Middle(int x, int y, int z) => new Vector3(FromX + (x + 0.5f) * Cell, (y + 0.5f) * Cell, FromZ + (z + 0.5f) * Cell);

        /// <summary>How hard it blows in the open at this height.</summary>
        float Open(float high) => Speed * Rules.Big * Mathf.Pow(Mathf.Clamp(high, 3f, 170f) / Rules.Floor, 0.26f);

        void Guess()
        {
            var slow = new float[X * Y * Z]; // 1: as in the open. 0: still. Less: it turns back.
            for (int i = 0; i < slow.Length; i++) slow[i] = 1f;
            foreach (var b in City.Blocks)
            {
                Vector2 size = b.Size, mid = b.Middle;
                float high = b.Top, half = 0.5f * (Mathf.Abs(Way.x) * size.x + Mathf.Abs(Way.z) * size.y), wide = 0.5f * (Mathf.Abs(Way.z) * size.x + Mathf.Abs(Way.x) * size.y);
                // The pocket of dead air behind it, and the wake after that.
                float pocket = 1.8f * wide * 2f / (Mathf.Pow(Mathf.Clamp(half * 2f / high, 0.3f, 3f), 0.3f) * (1f + 0.24f * wide * 2f / high));
                bool own = b.Min.z < 0f && b.Max.z == 0f; // the players' own: they have to be able to throw
                for (int z = 0; z < Z; z++)
                    for (int x = 0; x < X; x++)
                    {
                        Vector3 m = Middle(x, 0, z);
                        bool inside = b.Over(m.x, m.z);
                        float dx = m.x - mid.x, dz = m.z - mid.y, along = dx * Way.x + dz * Way.z - half, off = Mathf.Abs(dx * Way.z - dz * Way.x) / wide;
                        bool behind = !own && !inside && along > -Cell * 0.5f && along < pocket * 3f && off < 1f;
                        if (!inside && !behind) continue;
                        for (int y = 0; y < Y; y++)
                        {
                            int i = At(x, y, z);
                            float at = (y + 0.5f) * Cell;
                            if (inside) { if (at < high && at > b.Min.y) solid[i] = true; continue; }
                            float up = at / high;
                            if (up > 1.05f) break;
                            float reach = pocket * Mathf.Sqrt(Mathf.Max(0.02f, 1f - up * up * 0.85f)) * Mathf.Sqrt(1f - off * off * 0.8f), a = Mathf.Max(0f, along) / reach;
                            float k = a < 1f ? -0.45f * (1f - a) * (1f - a) : 1f - Mathf.Pow(1f / a, 1.5f);
                            slow[i] = Mathf.Min(slow[i], k);
                        }
                    }
            }
            for (int z = 0; z < Z; z++)
                for (int y = 0; y < Y; y++)
                    for (int x = 0; x < X; x++)
                    {
                        int i = At(x, y, z);
                        float open = Open((y + 0.5f) * Cell), k = slow[i];
                        // Every face takes the mean of the two cells beside it.
                        u[i] = Way.x * open * (x > 0 ? 0.5f * (k + slow[i - 1]) : k);
                        w[i] = Way.z * open * (z > 0 ? 0.5f * (k + slow[i - Slab]) : k);
                        rough[i] = open * (Rules.RoughOpen + (Rules.RoughLee - Rules.RoughOpen) * Mathf.Clamp01(1f - k)) * Mathf.Lerp(0.55f, 1.35f, Rough) + 0.06f;
                        if (solid[i] || x > 0 && solid[i - 1]) u[i] = 0f;
                        if (solid[i] || z > 0 && solid[i - Slab]) w[i] = 0f;
                    }
        }

        /// <summary>Finds the smallest push on every cell that leaves as much air coming in as going out.</summary>
        void PutRight()
        {
            const float Over = 1.72f; // every step goes this much too far: that gets there sooner
            var lack = new float[X * Y * Z];
            var p = new float[X * Y * Z];
            var share = new float[X * Y * Z];
            for (int z = 1; z < Z - 1; z++)
                for (int y = 0; y < Y - 1; y++)
                    for (int x = 1; x < X - 1; x++)
                    {
                        int i = At(x, y, z);
                        if (solid[i]) continue;
                        lack[i] = u[i + 1] - u[i] + v[i + X] - v[i] + w[i + Slab] - w[i];
                        int open = (solid[i + 1] ? 0 : 1) + (solid[i - 1] ? 0 : 1) + (solid[i + X] ? 0 : 1) + (y == 0 || solid[i - X] ? 0 : 1) + (solid[i + Slab] ? 0 : 1) + (solid[i - Slab] ? 0 : 1);
                        share[i] = open == 0 ? 0f : Over / open;
                    }
            // Inside walls the push stays 0, so all six neighbours can be added up without looking which of them are open.
            for (int turn = 0; turn < 110; turn++)
                for (int z = 1; z < Z - 1; z++)
                    for (int y = 0; y < Y - 1; y++)
                        for (int i = At(1, y, z), end = i + X - 2; i < end; i++)
                        {
                            float sum = p[i + 1] + p[i - 1] + p[i + X] + p[i + Slab] + p[i - Slab] - lack[i];
                            if (y > 0) sum += p[i - X];
                            p[i] = sum * share[i] - p[i] * (Over - 1f);
                        }
            for (int z = 1; z < Z; z++)
                for (int y = 0; y < Y; y++)
                    for (int x = 1; x < X; x++)
                    {
                        int i = At(x, y, z);
                        if (solid[i]) continue;
                        if (!solid[i - 1]) u[i] -= p[i] - p[i - 1];
                        if (y > 0 && !solid[i - X]) v[i] -= p[i] - p[i - X];
                        if (!solid[i - Slab]) w[i] -= p[i] - p[i - Slab];
                    }
        }

        void Gusts(ref Dice dice)
        {
            float total = 0f;
            for (int m = 0; m < Modes; m++)
            {
                float length = 11f * Mathf.Pow(8f, (m + dice.Roll()) / Modes), size = Mathf.Pow(length, 0.333f); // small ones are weaker
                float up = dice.Roll(-0.8f, 0.8f), round = dice.Roll(0f, 6.2832f), flat = Mathf.Sqrt(1f - up * up);
                var way = new Vector3(Mathf.Cos(round) * flat, up, Mathf.Sin(round) * flat);
                // Across the way it goes, so that it makes no air either.
                var side = Vector3.Cross(way, new Vector3(dice.Roll(-1f, 1f), dice.Roll(-1f, 1f), dice.Roll(-1f, 1f)));
                push[m] = side.normalized * size;
                total += size * size * 0.5f;
                wave[m] = way * (6.2832f / length);
                // It drifts along with the wind, and changes a little as it does.
                beat[m] = Vector3.Dot(wave[m], Way) * Open(60f) + dice.Roll(-1f, 1f) * 2.2f / Mathf.Sqrt(length);
                shift[m] = dice.Roll(0f, 6.2832f);
            }
            float k = 1f / Mathf.Sqrt(total);
            for (int m = 0; m < Modes; m++) push[m] *= k;
        }

        /// <summary>What the air does here. time: seconds in the planes' own time.</summary>
        public Air Feel(Vector3 at, float time, bool gusts = true)
        {
            if (work != null) Wait();
            var air = Steady(at, out float wild);
            Warm(at, ref air);
            if (!gusts) return air;
            for (int m = 0; m < Modes; m++)
            {
                float phase = Vector3.Dot(wave[m], at) - beat[m] * time + shift[m];
                Vector3 a = push[m] * wild;
                float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
                air.Move += a * s;
                air.X += a * (c * wave[m].x); air.Y += a * (c * wave[m].y); air.Z += a * (c * wave[m].z);
            }
            return air;
        }

        /// <summary>Goes up in the middle, comes down around it, and leans over with the wind.</summary>
        void Warm(Vector3 at, ref Air air)
        {
            foreach (var hot in warm)
            {
                float up = at.y - hot.y;
                if (up < 0f || up > 110f) continue;
                Vector3 lean = Way * (Speed * 2.4f * up * 0.09f);
                float dx = at.x - hot.x - lean.x, dz = at.z - hot.z - lean.z, wide = Rules.WarmWide * (0.75f + 0.006f * up), r2 = (dx * dx + dz * dz) / (wide * wide);
                if (r2 > 7f) continue;
                float strong = Rules.WarmRise * Mathf.Clamp01(up / 14f) * Mathf.Clamp01((110f - up) / 40f), e = Mathf.Exp(-r2);
                air.Move.y += strong * (1f - 0.55f * r2) * e;
                float slope = strong * e * (-1.55f + 0.55f * r2) * 2f / (wide * wide);
                air.X.y += slope * dx; air.Z.y += slope * dz;
            }
        }

        /// <summary>The wind without its gusts, from the walls of the cell around this spot and how it changes from there.</summary>
        Air Steady(Vector3 at, out float wild)
        {
            float x = Mathf.Clamp((at.x - FromX) / Cell, 1.01f, X - 2.01f), y = Mathf.Clamp(at.y / Cell, 0.01f, Y - 2.01f), z = Mathf.Clamp((at.z - FromZ) / Cell, 1.01f, Z - 2.01f);
            var air = new Air();
            Vector3 g;
            air.Move.x = Mix(u, x, y - 0.5f, z - 0.5f, out g); air.X.x = g.x; air.Y.x = g.y; air.Z.x = g.z;
            air.Move.y = Mix(v, x - 0.5f, y, z - 0.5f, out g); air.X.y = g.x; air.Y.y = g.y; air.Z.y = g.z;
            air.Move.z = Mix(w, x - 0.5f, y - 0.5f, z, out g); air.X.z = g.x; air.Y.z = g.y; air.Z.z = g.z;
            wild = Mix(rough, x - 0.5f, y - 0.5f, z - 0.5f, out _);
            return air;
        }

        static float Mix(float[] a, float x, float y, float z, out Vector3 slope)
        {
            y = Mathf.Max(y, 0f);
            int i = (int)x, j = (int)y, k = (int)z, at = At(i, j, k);
            float fx = x - i, fy = y - j, fz = z - k;
            float a00 = a[at], b00 = a[at + 1], a10 = a[at + X], b10 = a[at + X + 1], a01 = a[at + Slab], b01 = a[at + Slab + 1], a11 = a[at + Slab + X], b11 = a[at + Slab + X + 1];
            float c00 = a00 + (b00 - a00) * fx, c10 = a10 + (b10 - a10) * fx, c01 = a01 + (b01 - a01) * fx, c11 = a11 + (b11 - a11) * fx;
            float d0 = c00 + (c10 - c00) * fy, d1 = c01 + (c11 - c01) * fy;
            float sx0 = (b00 - a00) + ((b10 - a10) - (b00 - a00)) * fy, sx1 = (b01 - a01) + ((b11 - a11) - (b01 - a01)) * fy;
            slope = new Vector3(sx0 + (sx1 - sx0) * fz, (c10 - c00) + ((c11 - c01) - (c10 - c00)) * fz, d1 - d0) / Cell;
            return d0 + (d1 - d0) * fz;
        }

        /// <summary>How much air is made or lost in the worst cell, for a wind of 1. For the tests.</summary>
        public float Leak()
        {
            Wait();
            float worst = 0f;
            for (int z = 2; z < Z - 2; z++)
                for (int y = 0; y < Y - 2; y++)
                    for (int x = 2; x < X - 2; x++)
                    {
                        int i = At(x, y, z);
                        if (!solid[i]) worst = Mathf.Max(worst, Mathf.Abs(u[i + 1] - u[i] + v[i + X] - v[i] + w[i + Slab] - w[i]));
                    }
            return worst / Open(Rules.Floor);
        }
    }
}
