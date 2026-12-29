using System.Collections.Generic;
using Toys.Sim;
using UnityEngine;

namespace Toys
{
    /// <summary>
    /// The soldiers. They are plastic, so they don't bend: they hop from one moulded pose to the next, like in a stop-motion film,
    /// and when they're hit they fall over.
    /// </summary>
    public sealed class ToyMen
    {
        /// <summary>The models are life-size. This makes them 10.5 cm.</summary>
        public const float Size = 0.062f, Tall = 1.72f * Size;
        static readonly Color[] plastic = { new Color(0.86f, 0.13f, 0.10f), new Color(0.14f, 0.38f, 0.95f) };

        sealed class Figure
        {
            public ToyModel Model;
            public string Pose;
            public Act Was;
            public float Gait, Kick, Flash, Tilt, Since;
            public Vector2 Last;
            public Vector3 Fell; // which way he was knocked over
        }

        /// <summary>One who's out of it: falls over, or flies, and lies there for a while.</summary>
        sealed class Fallen
        {
            public ToyModel Model;
            public Death How;
            public Vector3 At, Way, Axis;
            public Quaternion Turn;
            public Color Color;
            public float T, Spin, Angle, Heat;
            public bool Landed;
        }

        readonly Figure[] figures = new Figure[Rules.All];
        readonly List<Fallen> fallen = new List<Fallen>();
        readonly Transform root;
        readonly ToyBits bits;
        int nextFallen;

        public static Color Plastic(int side) => plastic[side];

        public ToyMen(Transform parent, ToyBits bits)
        {
            this.bits = bits;
            root = new GameObject("Soldiers").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < figures.Length; i++)
            {
                figures[i] = new Figure { Model = ToyLook.Add("RifleAim", root), Pose = "RifleAim" };
                figures[i].Model.Root.localScale = Vector3.one * Size;
                figures[i].Model.Shown = false;
            }
        }

        static string PoseOf(in Body m, int id, float gait)
        {
            int n = id % Rules.Men, step = (int)gait & 1;
            switch ((Kind)(id % Rules.PerSide / Rules.Men))
            {
                case Kind.Rifles:
                    if (n == Rules.Men - 1) return m.Moves && step == 1 ? "Sweeper1" : "Sweeper0";
                    if (m.Moves) return step == 0 ? "RifleRun0" : "RifleRun1";
                    return m.Act == Act.Throw ? "RifleThrow" : m.Safe || n == 1 ? "RifleKneel" : "RifleAim";
                case Kind.Rockets: return m.Moves ? step == 0 ? "RocketRun0" : "RocketRun1" : "RocketAim";
                default: return m.Moves ? step == 0 ? "Crawl0" : "Crawl1" : "CrawlAim";
            }
        }

        /// <summary>How high he stands: on the floor, or on the train.</summary>
        public static float Under(in Body m) => m.Aboard ? ToyYard.Deck : ToyMarks.Ground(m.At);

        /// <summary>The end of his gun.</summary>
        public Vector3 Muzzle(in Body m, int id)
        {
            var kind = (Kind)(id % Rules.PerSide / Rules.Men);
            float high = kind == Kind.Rockets ? 0.95f : kind == Kind.Crawlers ? 0.31f : m.Safe || id % Rules.Men == 1 ? 0.91f : 1.38f, ahead = kind == Kind.Crawlers ? 1.55f : 1.2f;
            Vector2 at = m.At + Field.Way(m.Yaw) * (ahead * Size);
            return new Vector3(at.x, Under(m) + high * Size, at.y);
        }

        public void Kick(int id) => figures[id].Kick = 1f;
        public void Flash(int id) => figures[id].Flash = 1f;

        /// <summary>He's out. from: where it came from: the shot, the mouth of the vacuum cleaner, the train, or behind the water.</summary>
        public void Die(int id, Death how, Vector2 at, Vector2 from)
        {
            var f = figures[id];
            if (how == Death.Dog) return; // it has him
            Fallen l = null;
            if (fallen.Count < 28)
            {
                l = new Fallen { Model = ToyLook.Add("RifleAim", root) };
                fallen.Add(l);
            }
            else l = fallen[nextFallen++ % fallen.Count];
            ToyLook.Pose(l.Model.First, how == Death.Lamp ? "Puddle" : f.Pose);
            l.Model.Shown = true;
            l.How = how; l.T = 0f; l.Color = plastic[id / Rules.PerSide]; l.Landed = false; l.Angle = 0f; l.Heat = how == Death.Lamp ? 1f : 0f;
            l.At = new Vector3(at.x, ToyMarks.Ground(at), at.y);
            l.Turn = f.Model.Shown ? f.Model.Root.rotation : Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            Vector2 way = at - from;
            way = way.sqrMagnitude > 1e-6f ? way.normalized : Random.insideUnitCircle.normalized;
            l.Axis = Vector3.Cross(Vector3.up, new Vector3(way.x, 0f, way.y));
            l.Way = how == Death.Train ? new Vector3(way.x * Random.Range(0.3f, 0.7f), Random.Range(0.6f, 1.0f), way.y * Random.Range(0.3f, 0.7f)) : how == Death.Water ? new Vector3(way.x, 0f, way.y) * Random.Range(0.26f, 0.40f) : how == Death.Blast ? new Vector3(way.x * Random.Range(0.25f, 0.6f), Random.Range(0.9f, 1.5f), way.y * Random.Range(0.25f, 0.6f)) : new Vector3(from.x, 0.03f, from.y);
            l.Spin = Random.Range(400f, 800f);
            l.Model.Root.localScale = Vector3.one * Size;
        }

        /// <summary>One frame. held: where Mom's hand has got to with a squad, or null.</summary>
        public void Update(ToyState s, float dt, float time, System.Func<int, Vector3?> held)
        {
            for (int id = 0; id < figures.Length; id++)
            {
                var f = figures[id];
                var m = s.Men[id];
                int side = id / Rules.PerSide;
                if (f.Model.Shown != m.Here) { f.Model.Shown = m.Here; f.Last = m.At; f.Tilt = f.Kick = f.Flash = 0f; f.Since = 0f; }
                if (!m.Here) { f.Was = Act.Gone; continue; }
                if (f.Was != m.Act)
                {
                    if (m.Act == Act.Down) f.Fell = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.right;
                    f.Was = m.Act;
                }
                f.Since += dt;
                f.Kick = Mathf.MoveTowards(f.Kick, 0f, dt * 7f);
                f.Flash = Mathf.MoveTowards(f.Flash, 0f, dt * 6f);
                f.Tilt = Mathf.Lerp(f.Tilt, m.Act == Act.Down ? 1f : 0f, 1f - Mathf.Exp(-(m.Act == Act.Down ? 16f : 9f) * dt));
                float went = (m.At - f.Last).magnitude;
                f.Last = m.At;
                bool crawls = id % Rules.PerSide / Rules.Men == (int)Kind.Crawlers;
                if (m.Moves) f.Gait += Mathf.Min(went, 0.05f) / (crawls ? 0.034f : 0.042f);
                string pose = PoseOf(m, id, f.Gait);
                if (pose != f.Pose) { f.Pose = pose; ToyLook.Pose(f.Model.First, pose); }

                float hop = m.Moves ? Mathf.Abs(Mathf.Sin(f.Gait * Mathf.PI)) : 0f, sway = m.Moves ? Mathf.Sin(f.Gait * Mathf.PI) * (crawls ? 3f : 6f) : 0f;
                if (s.Winner == side) { hop = Mathf.Abs(Mathf.Sin(time * 7f + id * 1.7f)) * 2.6f; sway = Mathf.Sin(time * 7f + id * 1.7f) * 8f; }
                var at = new Vector3(m.At.x, Under(m) + hop * (crawls ? 0.003f : 0.007f), m.At.y);
                var turn = Quaternion.Euler(0f, m.Yaw, 0f) * Quaternion.Euler(-7f * f.Kick * (crawls ? 0.3f : 1f), 0f, sway);
                at -= Quaternion.Euler(0f, m.Yaw, 0f) * Vector3.forward * (0.006f * f.Kick);
                if (f.Tilt > 0.01f)
                {
                    // Over the edge of his base.
                    var edge = Vector3.Cross(f.Fell, Vector3.up) * -0.022f;
                    var over = Quaternion.AngleAxis(84f * f.Tilt, f.Fell);
                    at += edge - over * edge;
                    turn = over * turn;
                }
                var hand = m.Act == Act.Held ? held(id) : null;
                if (hand.HasValue) { at = hand.Value; turn = Quaternion.Euler(Mathf.Sin(id * 7f) * 38f, m.Yaw, Mathf.Cos(id * 5f) * 38f); }
                f.Model.Root.SetPositionAndRotation(at, turn);
                // A crawler that the other side hasn't seen is only on his own side's screen.
                f.Model.Layer(m.Seen ? 0 : Make.PrivateLayer(side));
                float k = f.Flash * 0.55f + (f.Since < 0.4f ? (0.4f - f.Since) * 0.8f : 0f);
                f.Model.Man(plastic[side], new Color(k, k, k), Mathf.Pow(m.Heat, 1.4f) * 0.8f, m.Seen ? 1f : 0.62f, Tall);
            }
            foreach (var l in fallen) if (l.Model.Shown) Fall(l, dt);
        }

        void Fall(Fallen l, float dt)
        {
            l.T += dt;
            var t = l.Model.Root;
            float stays = l.How == Death.Lamp ? 16f : l.How == Death.Water ? 1.9f : 3f, shown = Mathf.Clamp01((stays - l.T) / 0.7f);
            if (l.T > stays) { l.Model.Shown = false; return; }
            switch (l.How)
            {
                case Death.Shot:
                    // Tips over, faster and faster, and bounces once.
                    l.Angle = l.T < 0.32f ? 86f * Mathf.Pow(l.T / 0.32f, 2f) : 86f - 9f * Mathf.Abs(Mathf.Sin((l.T - 0.32f) * 16f)) * Mathf.Exp(-(l.T - 0.32f) * 9f);
                    var edge = Vector3.Cross(l.Axis, Vector3.up) * -0.024f;
                    var over = Quaternion.AngleAxis(l.Angle, l.Axis);
                    t.SetPositionAndRotation(l.At + edge - over * edge, over * l.Turn);
                    break;
                case Death.Blast: case Death.Train:
                    if (!l.Landed)
                    {
                        l.Way.y -= 5.5f * dt;
                        l.At += l.Way * dt;
                        l.Angle += l.Spin * dt;
                        float floor = ToyMarks.Ground(new Vector2(l.At.x, l.At.z)) + 0.02f;
                        if (l.At.y < floor && l.Way.y < 0f)
                        {
                            l.At.y = floor;
                            if (l.Way.y > -0.5f) { l.Landed = true; l.At.y = floor - 0.004f; } else { l.Way = new Vector3(l.Way.x * 0.5f, -l.Way.y * 0.35f, l.Way.z * 0.5f); l.Spin *= 0.5f; }
                        }
                    }
                    else l.Angle = Mathf.LerpAngle(l.Angle, Mathf.Round((l.Angle - 88f) / 180f) * 180f + 88f, 1f - Mathf.Exp(-14f * dt));
                    var spun = Quaternion.AngleAxis(l.Angle, l.Axis) * l.Turn;
                    t.SetPositionAndRotation(l.At - spun * Vector3.up * (l.Landed ? 0f : 0.045f), spun);
                    break;
                case Death.Vacuum:
                    float u = l.T / 0.28f;
                    if (u >= 1f) { l.Model.Shown = false; return; }
                    t.SetPositionAndRotation(Vector3.Lerp(l.At, l.Way, u * u) + Vector3.up * (0.04f * Mathf.Sin(u * Mathf.PI)), Quaternion.AngleAxis(u * 500f, l.Axis) * l.Turn);
                    t.localScale = Vector3.one * (Size * (1f - 0.8f * u));
                    break;
                case Death.Water:
                    // Off his feet, and rolled along until the water has drained away.
                    l.At += l.Way * (dt * Mathf.Clamp01(1.5f - l.T));
                    l.Angle = l.T < 0.18f ? 88f * l.T / 0.18f : 88f;
                    var rolls = Quaternion.AngleAxis(l.T * 240f * Mathf.Clamp01(1.6f - l.T), Vector3.Cross(l.Axis, Vector3.up)) * Quaternion.AngleAxis(l.Angle, l.Axis) * l.Turn;
                    t.SetPositionAndRotation(l.At + Vector3.up * (0.012f + 0.004f * Mathf.Sin(l.T * 17f)) - rolls * Vector3.up * (0.045f * Mathf.Clamp01(l.T / 0.18f)), rolls);
                    break;
                case Death.Lamp:
                    l.Heat = Mathf.MoveTowards(l.Heat, 0f, dt * 0.22f);
                    t.SetPositionAndRotation(l.At, l.Turn);
                    t.localScale = new Vector3(1f, 1f, 1f) * (Size * Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(l.T * 1.5f)));
                    if (l.Heat > 0.2f && Random.value < dt * 7f) bits.Smoke(l.At + Vector3.up * 0.015f, 0.008f, 0.03f, 1.1f, new Color(0.75f, 0.72f, 0.7f, 0.35f), new Vector3(0f, 0.12f, 0f), 0.4f);
                    break;
            }
            l.Model.Man(l.Color, new Color(0.9f, 0.28f, 0.06f) * (l.Heat * l.Heat * 0.5f), 0f, shown, Tall);
        }

        /// <summary>Something soft and dark under everybody, and under whoever fell.</summary>
        public void Shadows(ToyState s, ToyMarks marks)
        {
            for (int id = 0; id < figures.Length; id++)
            {
                var m = s.Men[id];
                if (!m.Here || !m.Seen || m.Act == Act.Held) continue;
                bool crawls = id % Rules.PerSide / Rules.Men == (int)Kind.Crawlers;
                marks.Floor(Shape.Spot, m.At, crawls ? new Vector2(0.045f, 0.078f) : new Vector2(0.046f, 0.050f), m.Yaw, new Color(0f, 0f, 0f, 0.62f), 0f, false, m.Aboard ? ToyYard.Deck + 0.001f : -1f);
            }
            foreach (var l in fallen)
                if (l.Model.Shown && l.How != Death.Vacuum) marks.Round(Shape.Spot, new Vector2(l.At.x, l.At.z), 0.055f, new Color(0f, 0f, 0f, 0.5f * Mathf.Clamp01(3f - l.T) * Mathf.Clamp01(1f - l.At.y * 4f)));
        }
    }
}
