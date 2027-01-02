using Gods.Sim;
using UnityEngine;

namespace Gods
{
    /// <summary>
    /// One of the two planets with everybody on it, made anew about 14 times a second, like a puppet film. The ground shows how
    /// wet it is, and how people fare can be seen from what they do.
    /// </summary>
    public sealed class GodsWorld
    {
        const float R = Table.Radius, Sea = R * 0.955f, Gap = 1f / 14f;
        const int Spots = 5;

        struct Side { public int Lot; public bool Coast; }

        static readonly Side[][] sides = new Side[Globe.Lots][];  // what is on the other side of each edge
        static readonly int[][] beside = new int[Globe.Lots][];   // the other lot that has this corner too
        static readonly Vector3[][] spots = new Vector3[Globe.Lots][]; // where houses stand
        static readonly Vector3[] ahead = new Vector3[Globe.Lots];

        static GodsWorld()
        {
            for (int i = 0; i < Globe.Lots; i++)
            {
                var c = Globe.Corners[i];
                sides[i] = new Side[c.Length]; beside[i] = new int[c.Length];
                for (int k = 0; k < c.Length; k++)
                {
                    Vector3 mid = (c[k] + c[(k + 1) % c.Length]).normalized;
                    int best = -1; float most = -9f;
                    for (int j = 0; j < Globe.All; j++) { if (j == i) continue; float d = Vector3.Dot(Globe.At[j], mid); if (d > most) { most = d; best = j; } }
                    sides[i][k] = new Side { Lot = best, Coast = best >= Globe.Lots };
                }
                for (int k = 0; k < c.Length; k++) { var a = sides[i][k]; var b = sides[i][(k + c.Length - 1) % c.Length]; beside[i][k] = a.Coast ? b.Lot : a.Lot; }
                ahead[i] = Vector3.Cross(Vector3.Cross(Globe.At[i], Vector3.up), Globe.At[i]).normalized;
                spots[i] = new Vector3[Spots];
                for (int s = 0; s < Spots; s++) spots[i][s] = Over(i, s * 72f + i * 31f, s % 2 == 0 ? 0.56f : 0.62f);
            }
        }

        /// <summary>A direction on a lot: how far round it, and how far out from its middle, 1 at the edge.</summary>
        static Vector3 Over(int lot, float round, float far)
        {
            Vector3 up = Globe.At[lot], z = ahead[lot], x = Vector3.Cross(up, z);
            float a = round * Mathf.Deg2Rad;
            return (up + (x * Mathf.Sin(a) + z * Mathf.Cos(a)) * (far * 0.345f)).normalized;
        }

        readonly int who;
        readonly Transform root;
        readonly Renderer drawn;
        readonly Brush brush;
        readonly Color[] ground = new Color[Globe.Lots];
        readonly float[] trees = new float[Globe.Lots], fright = new float[Globe.Lots], joy = new float[Globe.Lots];
        float next, clock;

        public GodsWorld(Transform parent, int who)
        {
            this.who = who;
            root = new GameObject("Planet " + (who + 1)).transform;
            root.SetParent(parent, false);
            root.localPosition = Table.Planet(who);
            brush = new Brush("Gods planet", false, new Bounds(Vector3.zero, Vector3.one * 1.2f));
            drawn = GodsLook.Body("Everybody", root, brush.Mesh, "Gods", "World");
            next = who * Gap * 0.5f; // not both in the same picture
        }

        public void Free() => brush.Free();
        public void Jump() { next = 0f; for (int i = 0; i < Globe.Lots; i++) trees[i] = fright[i] = joy[i] = 0f; }
        public void Show(bool on) => GodsLook.Show(drawn, on);
        /// <summary>Everybody there is out of their mind for a while: with fear, or with joy.</summary>
        public void Scare(int lot, float seconds) { if (lot >= 0 && lot < Globe.Lots) fright[lot] = Mathf.Max(fright[lot], seconds); }
        public void Cheer(float seconds) { for (int i = 0; i < Globe.Lots; i++) joy[i] = Mathf.Max(joy[i], seconds); }

        /// <summary>Where the ground is, seen from the planet's own middle.</summary>
        public static Vector3 Ground(Vector3 way) => way * (R * 1.012f);

        // ---------------------------------------------------------------- what the ground looks like

        static readonly (float wet, Color colour)[] tones =
        {
            (-1f, new Color(0.96f, 0.70f, 0.38f)), (-0.80f, new Color(0.94f, 0.76f, 0.38f)), (-0.42f, new Color(0.76f, 0.78f, 0.28f)), (-0.1f, new Color(0.38f, 0.74f, 0.22f)),
            (0.25f, new Color(0.24f, 0.66f, 0.28f)), (0.45f, new Color(0.22f, 0.58f, 0.46f)), (0.80f, new Color(0.34f, 0.48f, 0.66f)), (1f, new Color(0.36f, 0.42f, 0.70f)),
        };

        public static Color Tone(float wet)
        {
            for (int i = 1; i < tones.Length; i++)
                if (wet <= tones[i].wet) return Color.Lerp(tones[i - 1].colour, tones[i].colour, Mathf.InverseLerp(tones[i - 1].wet, tones[i].wet, wet));
            return tones[tones.Length - 1].colour;
        }

        static readonly Color Icy = new Color(0.80f, 0.93f, 1f), Burnt = new Color(0.42f, 0.34f, 0.30f), Water = new Color(0.20f, 0.40f, 0.62f), Deep = new Color(0.12f, 0.26f, 0.46f), Bone = new Color(0.9f, 0.87f, 0.76f);

        static float Any(int n) { uint h = (uint)n * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return (h >> 8) / 16777216f; }
        static Color Dim(Color c, float by) => new Color(c.r * by, c.g * by, c.b * by, c.a);

        // ---------------------------------------------------------------- all of it

        /// <summary>lift: how far up the rocket has gone, in metres; way: which way it flies, seen from outside.</summary>
        public void Draw(Creation c, Quaternion turn, float dt)
        {
            root.localRotation = turn;
            clock += dt;
            for (int i = 0; i < Globe.Lots; i++) { fright[i] = Mathf.Max(0f, fright[i] - dt); joy[i] = Mathf.Max(0f, joy[i] - dt); }
            next -= dt;
            if (next > 0f) return;
            next = Mathf.Max(next + Gap, 0f);

            var g = c.G[who];
            brush.Clear();
            GodsLook.Paint(drawn, 0.30f, 0.62f);
            for (int i = 0; i < Globe.Lots; i++)
            {
                var l = g.Lots[i];
                ground[i] = Color.Lerp(Color.Lerp(Tone(l.Wet), Burnt, l.Scar * 0.75f), Icy, Mathf.Clamp01(l.Ice * 1.6f));
                trees[i] = Mathf.MoveTowards(trees[i], l.Green && !l.Frozen && l.Scar < 0.2f ? 1f : l.Harsh || l.Scar > 0.5f ? 0f : 0.55f, Gap * 0.7f);
            }
            for (int i = 0; i < Globe.Lots; i++) Land(g, i);
            for (int i = Globe.Lots; i < Globe.All; i++) Water_(g, i);
            for (int i = 0; i < Globe.Lots; i++) Town(c, g, i);
            if (g.Pad >= 0) Rocket(c, g);
            brush.Done();
        }

        void Land(God g, int i)
        {
            var l = g.Lots[i];
            var c = Globe.Corners[i];
            Vector3 mid = Globe.At[i];
            float bump = 0.010f + 0.012f * Any(i + 3), dent = l.Scar * 0.16f;
            Vector3 top = mid * (R * (1f + bump - dent));
            Color own = ground[i];
            Tile tile = l.Frozen ? Tile.Ice : l.Wet < -0.62f ? Tile.Dust : l.Wet > 0.62f ? Tile.Swamp : Tile.Grass, inner = l.Scar > 0.25f ? Tile.Crater : tile;
            if (tile == Tile.Swamp) own = Color.Lerp(own, Color.white, 0.22f); // its picture has a colour already
            bool farmed = l.Folk > 1.6f && l.Green && !l.Frozen && inner == Tile.Grass;
            for (int k = 0; k < c.Length; k++)
            {
                int n = (k + 1) % c.Length;
                Vector3 a = c[k] * R, b = c[n] * R;
                Vector3 ia = Vector3.Lerp(mid, c[k], 0.58f).normalized * (R * (1.006f + 0.014f * Any(i * 7 + k) + dent * 0.12f)), ib = Vector3.Lerp(mid, c[n], 0.58f).normalized * (R * (1.006f + 0.014f * Any(i * 7 + n) + dent * 0.12f));
                Color ca = Color.Lerp(own, ground[beside[i][k]], 0.32f), cb = Color.Lerp(own, ground[beside[i][n]], 0.32f);
                float shade = 0.90f + 0.20f * Any(i * 13 + k);
                // The picture lies flat on the lot
                Vector3 z = ahead[i], x = Vector3.Cross(mid, z);
                Vector2 On(Tile t, Vector3 p) => GodsLook.On(t, Mathf.Clamp01(0.5f + Vector3.Dot(p, x) / (R * 0.86f)), Mathf.Clamp01(0.5f + Vector3.Dot(p, z) / (R * 0.86f)));
                brush.Tri(a, b, ib, On(tile, a), On(tile, b), On(tile, ib), Dim(ca, 0.86f * shade), Dim(cb, 0.86f * shade), Dim(own, shade));
                brush.Tri(a, ib, ia, On(tile, a), On(tile, ib), On(tile, ia), Dim(ca, 0.86f * shade), Dim(own, shade), Dim(own, shade));
                bool field = farmed && (k == i % 6 || l.Folk > 2.8f && k == (i + 3) % 6);
                Tile t2 = field ? Tile.Field : inner;
                Color cc = field ? Color.Lerp(own, new Color(0.92f, 0.82f, 0.30f), 0.55f) : Dim(own, 1.05f * shade);
                brush.Tri(top, ia, ib, On(t2, top), On(t2, ia), On(t2, ib), cc, cc, cc);
                if (!sides[i][k].Coast) continue;
                Color edge = l.Frozen ? Icy : new Color(0.95f, 0.88f, 0.70f);
                brush.Quad(b * (Sea * 0.985f / R), b, a, a * (Sea * 0.985f / R), Tile.Cliff, Dim(edge, 0.5f), edge);
            }
        }

        void Water_(God g, int i)
        {
            var c = Globe.Corners[i];
            Vector3 mid = Globe.At[i] * (Sea + 0.0012f * Mathf.Sin(clock * 1.7f + i));
            float ice = 0f;
            foreach (int n in Globe.Near[i]) ice += g.Lots[n].Frozen ? 1f / Globe.Near[i].Length : 0f;
            bool solid = ice > 0.55f;
            Color deep = Color.Lerp(Deep, Icy, solid ? 0.8f : ice * 0.4f), light = Color.Lerp(Water, Icy, solid ? 0.9f : ice * 0.5f);
            Tile tile = solid ? Tile.Ice : Tile.Sea;
            float shift = Mathf.Floor(clock * 3f) * 0.11f;
            for (int k = 0; k < c.Length; k++)
            {
                Vector3 a = c[k] * Sea, b = c[(k + 1) % c.Length] * Sea;
                float u = k * 0.4f + shift;
                Vector2 T(float x, float y) => GodsLook.On(tile, Mathf.PingPong(x, 1f), y);
                brush.Tri(mid, a, b, T(u + 0.2f, 0f), T(u, 1f), T(u + 0.4f, 1f), deep, light, light);
            }
        }

        // ---------------------------------------------------------------- what stands on it

        static readonly Color[] roofs = { new Color(0.78f, 0.34f, 0.22f), new Color(0.70f, 0.50f, 0.26f), new Color(0.42f, 0.48f, 0.52f), new Color(0.62f, 0.28f, 0.30f), new Color(0.50f, 0.56f, 0.34f) };

        void Town(Creation c, God g, int i)
        {
            var l = g.Lots[i];
            // Trees, or what is left of them
            float tall = trees[i];
            if (i != g.Pad && tall > 0.05f)
                for (int k = 0; k < 3; k++)
                {
                    if (l.Folk > 1.2f + k * 1.3f) continue; // cut down
                    Vector3 up = Over(i, k * 120f + i * 53f + 40f, 0.74f + 0.1f * Any(i * 5 + k));
                    float h = (0.020f + 0.010f * Any(i * 3 + k)) * tall;
                    Vector3 z = Vector3.Cross(up, ahead[(i + k) % Globe.Lots] + up * 0.1f).normalized, foot = Ground(up);
                    brush.Block(foot, up, z, 0.003f, 0.003f, h * 0.4f, 1f, Tile.Cliff, new Color(0.62f, 0.5f, 0.4f), 0, 0f, Color.white);
                    brush.Block(foot + up * (h * 0.3f), up, z, 0.012f * (0.6f + 0.4f * tall), 0.012f * (0.6f + 0.4f * tall), 0f, 1f, Tile.Grass, Color.white, 2, h, Color.Lerp(new Color(0.66f, 0.50f, 0.20f), l.Frozen ? Icy : new Color(0.30f, 0.62f, 0.24f), tall), 1f);
                }
            if (l.Folk <= 0f) return;

            bool pad = i == g.Pad;
            int houses = Mathf.Min(Spots, Mathf.CeilToInt(l.Folk));
            for (int s = 0; s < houses; s++)
            {
                float full = Mathf.Clamp01(l.Folk - s);
                if (full < 0.25f) continue;
                int kind = Mathf.Min(g.Age, 2);
                if (kind == 2 && (s + i) % 2 == 1) kind = 1; else if (kind == 1 && s >= 3) kind = 0;
                Vector3 up = spots[i][s], z = Vector3.Cross(up, Vector3.Cross(spots[i][(s + 2) % Spots] - up, up)).normalized, foot = Ground(up) - up * 0.002f;
                Color roof = roofs[(int)(Any(i * 11 + s) * 4.99f)], wall = Color.white;
                if (l.Frozen) { roof = Color.Lerp(roof, Icy, 0.8f); wall = Icy; }
                float size = 0.75f + 0.25f * full;
                if (kind == 0) brush.Block(foot, up, z, 0.017f * size, 0.017f * size, 0.011f * size, 0.92f, Tile.Hut, wall, 2, 0.013f * size, Color.Lerp(roof, new Color(0.86f, 0.70f, 0.36f), 0.8f), 1.35f);
                else if (kind == 1) brush.Block(foot, up, z, 0.018f * size, 0.022f * size, 0.014f * size, 1f, Tile.House, wall, 3, 0.011f * size, roof, 1.2f);
                else
                {
                    float h = (0.030f + 0.012f * Any(i * 17 + s)) * size;
                    brush.Block(foot, up, z, 0.017f * size, 0.017f * size, h, 0.94f, Tile.Tower, wall, 1, 0f, roof);
                    brush.Block(foot + up * h + z * 0.004f, up, z, 0.005f, 0.005f, 0.013f, 0.8f, Tile.Cliff, new Color(0.8f, 0.6f, 0.55f), 1, 0f, new Color(0.1f, 0.1f, 0.1f));
                }
            }
            People(c, g, i, l, pad);
        }

        // ---------------------------------------------------------------- the people

        enum Mood { Walk, Pray, Panic, Still, Silly, Cheer }

        static readonly Color[] skins = { new Color(0.96f, 0.78f, 0.60f), new Color(0.80f, 0.58f, 0.40f), new Color(0.56f, 0.38f, 0.26f), new Color(0.90f, 0.70f, 0.50f) };

        void People(Creation c, God g, int i, Lot l, bool pad)
        {
            int count = Mathf.Clamp(Mathf.RoundToInt(l.Folk), 1, 5);
            Vector3 place = Globe.At[i];
            Mood mood = Mood.Walk;
            bool wet = false;
            Vector3 to = Vector3.up; // what they look at, seen from the planet's middle
            for (int p = 0; p < 2; p++)
                if (c.G[p].On.Planet == who && c.G[p].On.Lot == i) { mood = Mood.Pray; to = Quaternion.Inverse(g.Turn) * (Table.Eye(p) - Table.Planet(who)); }
            if (g.Act == Act.Rain && g.On.Planet == who && Vector3.Angle(Globe.At[i], Quaternion.Inverse(g.Turn) * (g.On.At - Table.Planet(who))) < Rules.Wide) wet = true;
            for (int k = 0; k < Creation.Rocks; k++)
            {
                if (c.R[k].Free || c.R[k].From == who) continue;
                Vector3 way = Quaternion.Inverse(g.Turn) * c.R[k].Way;
                if (Vector3.Angle(way, place) < 40f) { mood = Mood.Panic; to = way; }
            }
            if (fright[i] > 0f) mood = Mood.Panic;
            if (joy[i] > 0f || g.Count > 0f) mood = Mood.Cheer;
            if (l.Silly) mood = Mood.Silly;
            if (l.Frozen) mood = Mood.Still;
            if (l.Harsh && mood == Mood.Walk) mood = Mood.Still;

            for (int n = 0; n < count; n++)
            {
                int id = who * 1000 + i * 16 + n;
                float a = Any(id), b = Any(id + 500), t = clock * (0.7f + 0.5f * a) + a * 40f, round = a * 360f, far = 0.30f + 0.36f * b, hop = 0f, step = 0f, lift = 0f, spin = 0f;
                switch (mood)
                {
                    case Mood.Walk: round += 34f * Mathf.Sin(t * 0.8f) + 20f * Mathf.Sin(t * 0.33f + b * 9f); far += 0.14f * Mathf.Sin(t * 0.61f + b * 5f); step = t * 9f; break;
                    case Mood.Pray: lift = 0.85f + 0.15f * Mathf.Sin(clock * 5f + a * 9f); break;
                    case Mood.Panic: round += clock * (220f + 160f * a) * (n % 2 == 0 ? 1f : -1f); far += 0.2f * Mathf.Sin(clock * 6f + a * 20f); step = clock * 26f; lift = 1f; hop = 0.003f * Mathf.Abs(Mathf.Sin(clock * 11f + a * 9f)); break;
                    case Mood.Cheer: hop = 0.009f * Mathf.Abs(Mathf.Sin(clock * 6f + a * 9f)); lift = 1f; break;
                    case Mood.Silly:
                        switch (l.Which % 5)
                        {
                            case 0: round = n * 72f + clock * 150f; far = 0.45f; step = clock * 20f; break;       // round and round
                            case 1: hop = 0.013f * Mathf.Abs(Mathf.Sin(clock * 7f + n)); lift = 0.5f; break;       // hopping
                            case 2: spin = clock * 500f; lift = 0.4f; break;                                        // spinning
                            case 3: hop = -0.006f * (0.5f + 0.5f * Mathf.Sin(clock * 5f + n * 1.3f)); lift = Mathf.Sin(clock * 5f + n * 1.3f) > 0f ? 1f : 0f; break; // digging
                            default: round = 20f + n * 24f; far = 0.55f; lift = Mathf.Floor(clock * 1.5f + n) % 2f; break; // all in a row
                        }
                        break;
                }
                if (pad) far = Mathf.Max(far, 0.5f);
                Vector3 up = Over(i, round, Mathf.Clamp(far, 0.12f, 0.80f)), later = Over(i, round + (mood == Mood.Panic && n % 2 == 1 ? -4f : 4f), Mathf.Clamp(far, 0.12f, 0.80f));
                Vector3 face = mood == Mood.Pray || mood == Mood.Cheer ? to - up * Vector3.Dot(to, up) : later - up;
                if (mood == Mood.Walk && Mathf.Cos(t * 0.8f) < 0f) face = -face;
                face = (face - up * Vector3.Dot(face, up)).normalized;
                if (face.sqrMagnitude < 0.5f) face = ahead[i];
                if (spin != 0f) face = Quaternion.AngleAxis(spin + n * 60f, up) * face;
                Color coat = b < 0.55f ? Color.Lerp(Make.PlayerColors[who], Color.white, 0.12f + 0.3f * a) : new Color(0.55f + 0.4f * a, 0.50f + 0.3f * Any(id + 9), 0.35f + 0.4f * Any(id + 7));
                Color skin = skins[(int)(Any(id + 77) * 3.99f)];
                if (l.Frozen) { coat = Color.Lerp(coat, Icy, 0.75f); skin = Icy; }
                Person(Ground(up) + up * hop, up, face, coat, skin, step, lift, wet && !l.Frozen, Any(id + 21), mood == Mood.Silly && n == 0);
            }
        }

        /// <summary>Somebody one and a half centimetres tall. lift: how high they hold their arms, 0 to 1.</summary>
        void Person(Vector3 foot, Vector3 up, Vector3 face, Color coat, Color skin, float step, float lift, bool umbrella, float luck, bool sign)
        {
            const float tall = 0.0165f;
            Vector3 right = Vector3.Cross(up, face);
            float swing = step != 0f ? Mathf.Sin(step) : 0f;
            Color dark = Dim(coat, 0.45f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 hip = foot + right * (s * 0.0012f) + up * (tall * 0.36f), toe = foot + right * (s * 0.0014f) + face * (0.0032f * swing * s) + up * (tall * 0.05f * Mathf.Max(0f, swing * s));
                Strip(hip, toe, right, 0.0011f, dark);
                Vector3 shoulder = foot + right * (s * 0.0024f) + up * (tall * 0.70f);
                Vector3 hand = shoulder + (Vector3.Slerp(-up * 0.96f + right * (s * 0.28f), up * 0.92f + right * (s * 0.38f), lift) + face * (0.4f * swing * -s * (1f - lift))) * (tall * 0.36f);
                Strip(shoulder, hand, face, 0.0008f, coat);
            }
            brush.Block(foot + up * (tall * 0.30f), up, face, 0.0060f, 0.0046f, tall * 0.42f, 0.66f, Tile.Plain, coat, 1, 0f, coat);
            Color hair = Color.Lerp(new Color(0.16f, 0.10f, 0.06f), new Color(0.72f, 0.56f, 0.30f), luck);
            brush.Block(foot + up * (tall * 0.73f), up, face, 0.0046f, 0.0046f, tall * 0.23f, 0.95f, Tile.Plain, skin, luck > 0.7f ? 2 : 1, tall * 0.16f, hair, 1.25f);
            if (umbrella)
            {
                Vector3 hold = foot + right * 0.0028f;
                Strip(hold + up * (tall * 1.35f), hold + up * (tall * 0.5f), right, 0.0004f, dark);
                brush.Block(hold + up * (tall * 1.22f), up, face, 0.014f, 0.014f, 0f, 1f, Tile.Plain, coat, 2, tall * 0.28f, Dim(coat, 1.2f), 1f);
            }
            if (sign)
            {
                Vector3 post = foot - right * 0.0034f, top = post + up * (tall * 1.75f);
                Strip(top, post + up * (tall * 0.4f), right, 0.0005f, new Color(0.4f, 0.28f, 0.16f));
                Vector3 w = right * 0.0070f, h = up * 0.0046f;
                brush.Quad(top - w - h + face * 0.0005f, top + -w + h + face * 0.0005f, top + w + h + face * 0.0005f, top + w - h + face * 0.0005f, Tile.Plain, Bone, Color.white);
                brush.Quad(top + w - h, top + w + h, top - w + h, top - w - h, Tile.Plain, Bone, Color.white);
            }
        }

        /// <summary>A stick with three sides, thin enough that nobody counts them.</summary>
        void Strip(Vector3 a, Vector3 b, Vector3 across, float thick, Color c)
        {
            Vector3 w = across * thick, d = Vector3.Cross((b - a).normalized, across) * thick;
            Vector2 u = GodsLook.On(Tile.Plain, 0.5f, 0.5f);
            Vector3 p = -w - d * 0.6f, q = w - d * 0.6f, r = d;
            void Side(Vector3 s, Vector3 t)
            {
                brush.Tri(b + s, a + s, a + t, u, u, u, c, c, c);
                brush.Tri(b + s, a + t, b + t, u, u, u, c, c, c);
            }
            Side(p, q); Side(q, r); Side(r, p);
        }

        // ---------------------------------------------------------------- the rocket

        /// <summary>How tall it is when it's done, and how high its engine sits.</summary>
        public const float Tall = 0.135f, Low = 0.012f;

        void Rocket(Creation c, God g)
        {
            Vector3 up = Globe.At[g.Pad], z = ahead[g.Pad], foot = Ground(up);
            float built = Mathf.InverseLerp(Rules.Ages[3], 100f, g.Work);
            if (g.Count != 0f) built = 1f;
            Color frame = new Color(0.75f, 0.42f, 0.28f);
            // What holds it up
            brush.Block(foot - up * 0.004f, up, z, 0.052f, 0.052f, 0.010f, 0.9f, Tile.Cliff, new Color(0.9f, 0.88f, 0.84f), 1, 0f, new Color(0.62f, 0.60f, 0.56f));
            Vector3 x = Vector3.Cross(up, z);
            float mast = 0.03f + (Tall - 0.01f) * Mathf.Clamp01(built * 1.4f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 at = foot + x * 0.026f + z * (s * 0.008f);
                Strip(at + up * mast, at, z, 0.0012f, frame);
            }
            for (float h = 0.014f; h < mast; h += 0.017f) Strip(foot + x * 0.026f + z * 0.008f + up * h, foot + x * 0.026f - z * 0.008f + up * (h + 0.012f), up, 0.0009f, frame);
            if (g.Count < 0f) return; // it has gone: see GodsView
            Ship(brush, foot + up * Low, up, z, built, g.Count > 0f ? 1f - g.Count / Rules.Count : 0f, who);
        }

        /// <summary>The rocket itself, as far as they have got with it.</summary>
        public static void Ship(Brush brush, Vector3 foot, Vector3 up, Vector3 z, float built, float hot, int who)
        {
            Vector3 x = Vector3.Cross(up, z);
            const int n = 6;
            // How high, and how wide there
            var rows = new[] { (0f, 0.0095f), (0.018f, 0.0155f), (0.060f, 0.0165f), (0.088f, 0.0140f), (0.108f, 0.0085f), (Tall - Low, 0f) };
            float top = Mathf.Max(0.012f, (Tall - Low) * built);
            Color hull = new Color(0.98f, 0.96f, 0.90f), tip = Color.Lerp(Make.PlayerColors[who], Color.white, 0.1f);
            Vector3 P(int k, float h, float r) { float a = k * 2f * Mathf.PI / n; return foot + up * h + (x * Mathf.Sin(a) + z * Mathf.Cos(a)) * r; }
            for (int i = 0; i + 1 < rows.Length && rows[i].Item1 < top; i++)
            {
                float h0 = rows[i].Item1, h1 = Mathf.Min(top, rows[i + 1].Item1), r0 = rows[i].Item2, r1 = Mathf.Lerp(r0, rows[i + 1].Item2, Mathf.InverseLerp(h0, rows[i + 1].Item1, h1));
                bool nose = i >= 3;
                for (int k = 0; k < n; k++)
                {
                    // Clockwise from outside: round the other way than the angle goes
                    Vector3 a = P(k + 1, h0, r0), b = P(k + 1, h1, r1), c = P(k, h1, r1), d = P(k, h0, r0);
                    Color tone = nose ? tip : i == 1 && k % 2 == 0 ? hull : Dim(hull, 0.9f);
                    Tile tile = nose ? Tile.Plain : i == 1 && k == 0 ? Tile.Rocket : Tile.Plain;
                    brush.Quad(a, b, c, d, tile, tone, tone);
                }
                if (h1 >= top && r1 > 0.001f) for (int k = 0; k < n; k++) brush.Tri(foot + up * h1, P(k, h1, r1), P(k + 1, h1, r1), GodsLook.On(Tile.Crater, 0.5f, 0.5f), GodsLook.On(Tile.Crater, 0f, 0f), GodsLook.On(Tile.Crater, 1f, 0f), Color.gray, Color.gray, Color.gray);
            }
            if (built > 0.45f)
                for (int k = 0; k < 3; k++)
                {
                    Vector3 o = Quaternion.AngleAxis(k * 120f + 60f, up) * z, w = Vector3.Cross(up, o) * 0.0014f;
                    Vector3 a = foot + o * 0.013f + up * 0.040f, b = foot + o * 0.030f + up * -0.006f, e = foot + o * 0.013f + up * 0.008f;
                    Vector2 u = GodsLook.On(Tile.Plain, 0.5f, 0.5f);
                    brush.Tri(a + w, b + w, e + w, u, u, u, tip, tip, tip); brush.Tri(a - w, e - w, b - w, u, u, u, tip, tip, tip);
                    brush.Tri(a - w, b - w, b + w, u, u, u, tip, tip, tip); brush.Tri(a - w, b + w, a + w, u, u, u, tip, tip, tip);
                }
            if (hot > 0f)
            {
                Color fire = new Color(1f, 0.55f + 0.35f * hot, 0.2f, 0f);
                for (int k = 0; k < n; k++) brush.Tri(foot - up * (0.012f * hot), P(k + 1, 0f, 0.009f), P(k, 0f, 0.009f), GodsLook.On(Tile.Lit, 0.5f, 0.5f), GodsLook.On(Tile.Lit, 0f, 0f), GodsLook.On(Tile.Lit, 1f, 0f), fire, fire, fire);
            }
        }
    }
}
