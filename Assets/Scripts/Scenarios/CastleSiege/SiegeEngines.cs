using System.Collections.Generic;
using Siege.Sim;
using UnityEngine;
using Engine = Siege.SiegeState.Engine;
using Man = Siege.SiegeState.Man;
using ManPart = SiegeArt.ManPart;
using Part = SiegeArt.EnginePart;

namespace Siege
{
    /// <summary>The weapons, the workshops, the people and what they throw at each other.</summary>
    public sealed partial class SiegeView
    {
        // ---------------------------------------------------------------- weapons

        /// <summary>One weapon or workshop. Everything faces right; the side on the right is mirrored.</summary>
        sealed class EngineView
        {
            public int Seen;
            public Transform Base, A, B, C, D, Crew;
            /// <summary>Seconds since it last fired.</summary>
            public float Since = 99f, LastReload, Aim, Smoke;
            public Kind Kind;
            public Vector2 At;
        }

        readonly Dictionary<int, EngineView> engines = new Dictionary<int, EngineView>();

        Transform Pivot(Transform parent, Vector3 at, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        Transform Add(Transform parent, Part part, int side, float x = 0f, float y = 0f, float z = 0f) => ArtModel.Add(parent, Art.SiegePart, SiegeArt.Of(part, side), new Vector3(x, y, z)).transform;
        Transform Add(Transform parent, ManPart part, int side, float x = 0f, float y = 0f, float z = 0f) => ArtModel.Add(parent, Art.SiegeMan, SiegeArt.Of(part, side), new Vector3(x, y, z)).transform;

        EngineView Assemble(Engine e)
        {
            var v = new EngineView { Kind = e.Kind, Base = Pivot(Root, Vector3.zero, e.Kind.ToString()), LastReload = e.Reload, Aim = e.Aim };
            int s = e.Side;
            var b = v.Base;
            void Man(float x, float z)
            {
                v.Crew = Pivot(b, new Vector3(x, 0f, z), "Crew");
                Add(v.Crew, ManPart.Crew, s);
                v.D = Add(v.Crew, ManPart.Hammer, s, 0f, 1.06f, -0.24f);
                if (e.Kind != Kind.Masons) v.D.gameObject.SetActive(false);
            }
            switch (e.Kind)
            {
                case Kind.King:
                    Add(b, Part.Throne, s);
                    v.A = Add(b, Part.King, s);
                    break;
                case Kind.Archers:
                    Add(b, Part.Screen, s);
                    for (int i = 0; i < 3; i++)
                    {
                        var a = Pivot(b, new Vector3(-0.42f + i * 0.5f, 0f, i == 1 ? 0.4f : -0.45f + i * 0.05f), "Archer");
                        Add(a, ManPart.Archer, s);
                        var bow = Add(a, ManPart.Bow, s, 0f, 1.06f, 0f);
                        if (i == 0) v.A = bow; else if (i == 1) v.B = bow; else v.C = bow;
                    }
                    break;
                case Kind.Ballista:
                    Add(b, Part.BallistaStand, s);
                    v.A = Add(b, Part.BallistaStock, s, 0f, 1.3f);
                    v.B = Add(v.A, Part.BallistaDrawn, s);
                    v.C = Add(v.A, Part.BallistaSlack, s);
                    Man(-1.2f, -0.35f);
                    break;
                case Kind.Catapult:
                case Kind.FirePot:
                    bool fire = e.Kind == Kind.FirePot;
                    Add(b, fire ? Part.FireFrame : Part.CatapultFrame, s);
                    v.A = Add(b, fire ? Part.FireArm : Part.CatapultArm, s, -0.15f, 0.62f);
                    v.B = Add(v.A, fire ? Part.FirePot : Part.CatapultStone, s, -0.14f, 1.86f);
                    Man(1.28f, -0.5f);
                    v.Crew.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    break;
                case Kind.Cannon:
                    v.C = Add(b, Part.Carriage, s);
                    v.A = Add(v.C, Part.Barrel, s, 0.05f, 1f);
                    Man(-1.25f, 0.35f);
                    break;
                case Kind.Oil:
                    Add(b, Part.OilFrame, s);
                    v.A = Add(b, Part.Cauldron, s, 0.5f, 1.45f);
                    Man(-0.45f, -0.3f);
                    break;
                case Kind.Mint:
                    Add(b, Part.MintPress, s);
                    v.A = Add(b, Part.MintWheel, s, 0f, 2.02f);
                    Man(-0.55f, -0.75f);
                    break;
                default:
                    Add(b, Part.Workshop, s);
                    Man(0.2f, -0.72f);
                    break;
            }
            return v;
        }

        static Quaternion Turn(float degrees) => Quaternion.Euler(0f, 0f, degrees);

        void Engines(float dt)
        {
            foreach (var e in now.Engines)
            {
                if (!engines.TryGetValue(e.Id, out var v)) engines[e.Id] = v = Assemble(e);
                v.Seen = frame;
                v.At = e.At;
                v.Since += dt;
                if (e.Reload > v.LastReload + 0.05f) v.Since = 0f;
                v.LastReload = e.Reload;
                int way = Field.Way(e.Side);
                float grown = e.Built >= 1f ? 1f : Mathf.Lerp(0.2f, 1f, e.Built);
                v.Base.localPosition = e.At;
                v.Base.localRotation = Turn(e.Tilt * Mathf.Rad2Deg);
                v.Base.localScale = new Vector3(way, grown, 1f);
                bool pointing = aims.TryGetValue(e.Id, out float aim);
                v.Aim = Mathf.MoveTowardsAngle(v.Aim, pointing && e.Reload < 0.92f ? aim : e.Aim, dt * 260f);
                Animate(v, e, dt);

                v.Smoke -= dt;
                if (e.Health < 0.45f && e.Kind != Kind.King && v.Smoke <= 0f)
                {
                    v.Smoke = Mathf.Lerp(0.12f, 0.5f, e.Health / 0.45f);
                    ArtFx.Smoke(Root, (Vector3)e.Middle + Vector3.back * 0.6f, new Vector3(now.Wind * 0.7f, 1.8f, 0f), 0.4f, 1.6f, 1.8f, new Color(0.2f, 0.19f, 0.18f, 0.45f));
                }
            }
            Sweep(engines, v => v.Seen, v => Object.Destroy(v.Base.gameObject));
        }

        /// <summary>Where a player on this machine is pointing a weapon right now, so it turns at once.</summary>
        readonly Dictionary<int, float> aims = new Dictionary<int, float>();
        public void Point(int id, float angle) => aims[id] = angle;
        public void StopPointing() => aims.Clear();

        void Animate(EngineView v, in Engine e, float dt)
        {
            float t = now.Time + e.Id * 1.7f, since = v.Since;
            bool busy = e.Reload > 0f;
            if (v.Crew != null)
            {
                v.Crew.gameObject.SetActive(e.Built >= 1f && !e.Falling);
                // Heaving at the winch while it reloads.
                bool works = busy || e.Kind == Kind.Mint;
                v.Crew.localScale = new Vector3(1f, 1f + (works ? 0.035f * Mathf.Sin(t * 9f) : 0.012f * Mathf.Sin(t * 2f)), 1f);
            }
            switch (e.Kind)
            {
                case Kind.King:
                    v.A.localPosition = new Vector3(0f, 0.012f * Mathf.Sin(t * 1.8f), 0f);
                    v.A.localRotation = Turn(hurt[e.Side] > 0f ? Mathf.Sin(now.Time * 60f) * 5f * hurt[e.Side] : Mathf.Sin(t * 0.7f) * 1.5f);
                    hurt[e.Side] = Mathf.Max(0f, hurt[e.Side] - dt * 2.5f);
                    break;
                case Kind.Archers:
                    for (int i = 0; i < 3; i++)
                    {
                        var bow = i == 0 ? v.A : i == 1 ? v.B : v.C;
                        float s = since - i * 0.06f, draw = Mathf.SmoothStep(0f, 1f, (s - 0.15f) / 0.6f);
                        bool idle = since > 2.5f;
                        bow.localRotation = Turn(idle ? -28f + Mathf.Sin(t + i) * 2f : v.Aim * draw + (1f - draw) * -40f);
                        bow.localPosition = new Vector3(s > 0f && s < 0.15f ? -0.06f : 0f, 1.06f, 0f);
                    }
                    break;
                case Kind.Ballista:
                    bool drawn = e.Reload < 0.2f;
                    if (v.B.gameObject.activeSelf != drawn) { v.B.gameObject.SetActive(drawn); v.C.gameObject.SetActive(!drawn); }
                    v.A.localRotation = Turn(v.Aim);
                    v.A.localPosition = new Vector3(0f, 1.3f, 0f) + Turn(v.Aim) * new Vector3(-0.22f * Mathf.Exp(-since * 9f), 0f, 0f);
                    break;
                case Kind.Catapult:
                case Kind.FirePot:
                    const float cocked = 80f, stop = -16f;
                    float swing = since < 0.11f ? Mathf.Lerp(cocked, stop, since / 0.11f * (since / 0.11f)) : stop + 14f * Mathf.Exp(-(since - 0.11f) * 5f) * Mathf.Abs(Mathf.Sin((since - 0.11f) * 14f));
                    if (since > 1.1f) swing = Mathf.Lerp(cocked, stop, Mathf.Clamp01(e.Reload / 0.75f));
                    if (!busy) swing = cocked;
                    v.A.localRotation = Turn(swing);
                    bool loaded = e.Reload < 0.12f;
                    if (v.B.gameObject.activeSelf != loaded) v.B.gameObject.SetActive(loaded);
                    break;
                case Kind.Cannon:
                    v.C.localPosition = new Vector3(-0.55f * Mathf.Exp(-since * 3f) * Mathf.Clamp01(since * 30f), 0f, 0f);
                    v.A.localRotation = Turn(v.Aim);
                    break;
                case Kind.Oil:
                    float tip = since < 1.4f ? Mathf.Sin(Mathf.Clamp01(since / 1.4f) * Mathf.PI) : 0f;
                    v.A.localRotation = Turn(-118f * Mathf.SmoothStep(0f, 1f, tip * 1.4f) + Mathf.Sin(t * 1.3f) * 1.2f);
                    break;
                case Kind.Mint:
                    if (e.Built >= 1f) v.A.localRotation = Quaternion.Euler(0f, Mathf.PingPong(t * 260f, 540f), 0f);
                    v.A.localPosition = new Vector3(0f, 2.02f + 0.05f * Mathf.Sin(t * 3f), 0f);
                    break;
                case Kind.Masons:
                    if (v.D == null) break;
                    if (!v.D.gameObject.activeSelf) v.D.gameObject.SetActive(true);
                    float blow = Mathf.Repeat(t * 1.8f, 1f);
                    v.D.localRotation = Turn(e.Aim > 0.5f ? (blow < 0.7f ? Mathf.Lerp(-35f, 60f, blow / 0.7f) : Mathf.Lerp(60f, -35f, (blow - 0.7f) / 0.3f)) : -30f);
                    break;
            }
        }

        /// <summary>How much each king is wincing.</summary>
        readonly float[] hurt = new float[2];

        // ---------------------------------------------------------------- troops

        sealed class ManView
        {
            public int Seen;
            public Transform Base, Leg0, Leg1, Sword, Shield, Log;
            public readonly Transform[] Wheels = new Transform[4];
            public float Walk, Lane, LastX;
        }

        readonly Dictionary<int, ManView> men = new Dictionary<int, ManView>();

        ManView Recruit(in Man m)
        {
            var v = new ManView { Base = Pivot(Root, Vector3.zero, m.Kind.ToString()), LastX = m.At.x, Walk = m.Id * 0.37f };
            int s = m.Side;
            var b = v.Base;
            v.Lane = m.Kind == Troop.Ram ? -0.4f : -1.7f + m.Id * 7 % 5 * 0.5f;
            if (m.Kind == Troop.Ram)
            {
                Add(b, ManPart.RamShed, s);
                v.Log = Add(b, ManPart.RamLog, s, 0f, 1f, 0f);
                for (int i = 0; i < 4; i++) { v.Wheels[i] = Add(b, ManPart.RamWheel, s, i % 2 == 0 ? -0.95f : 0.95f, 0.42f, i < 2 ? -0.88f : 0.88f); v.Wheels[i].localScale = Vector3.one * 0.95f; }
                return v;
            }
            Add(b, m.Kind == Troop.Swords ? ManPart.Swords : ManPart.Sapper, s);
            v.Leg0 = Add(b, ManPart.Leg, s, 0f, 0.6f, -0.11f);
            v.Leg1 = Add(b, ManPart.Leg, s, 0f, 0.6f, 0.11f);
            if (m.Kind != Troop.Swords) return v;
            v.Sword = Add(b, ManPart.SwordArm, s, 0.02f, 1.06f, -0.24f);
            v.Shield = Add(b, ManPart.ShieldArm, s, 0.02f, 1.06f, 0.24f);
            return v;
        }

        void Men(float dt)
        {
            foreach (var m in now.Men)
            {
                if (!men.TryGetValue(m.Id, out var v)) men[m.Id] = v = Recruit(m);
                v.Seen = frame;
                int way = Field.Way(m.Side);
                float moved = (m.At.x - v.LastX) * way;
                v.LastX = m.At.x;
                float slope = Mathf.Atan2(Field.Ground(map, m.At.x + 0.4f) - Field.Ground(map, m.At.x - 0.4f), 0.8f) * Mathf.Rad2Deg * way;
                float hop = 0f, lean = 0f;
                if (m.Kind == Troop.Ram)
                {
                    for (int i = 0; i < 4; i++) v.Wheels[i].Rotate(0f, 0f, -moved / 0.42f * Mathf.Rad2Deg, Space.Self);
                    float s = m.Swing;
                    v.Log.localPosition = new Vector3(s > 0.85f ? Mathf.Lerp(0.75f, 0.3f, (1f - s) / 0.15f) : m.Fighting ? Mathf.Lerp(-0.75f, 0.3f, s / 0.85f) : 0.05f * Mathf.Sin(now.Time * 3f), 1f, 0f);
                    lean = slope;
                }
                else
                {
                    v.Walk += moved * 3.6f;
                    float stride = m.Fighting ? 0.2f : Mathf.Sin(v.Walk), open = m.Fighting ? 14f : 34f;
                    v.Leg0.localRotation = Turn(stride * open);
                    v.Leg1.localRotation = Turn(-stride * open);
                    hop = m.Fighting ? 0f : Mathf.Abs(Mathf.Cos(v.Walk)) * 0.07f;
                    lean = m.Fighting ? -4f : -7f + slope * 0.25f;
                    if (v.Sword != null)
                    {
                        float s = m.Swing;
                        v.Sword.localRotation = Turn(m.Fighting ? (s > 0.8f ? Mathf.Lerp(-52f, 62f, (s - 0.8f) / 0.2f) : Mathf.Lerp(66f, -52f, s / 0.8f)) : 18f + stride * 10f);
                        v.Shield.localRotation = Turn(stride * -6f);
                    }
                }
                v.Base.localPosition = new Vector3(m.At.x, m.At.y + hop, v.Lane);
                v.Base.localRotation = Turn(lean * way);
                v.Base.localScale = new Vector3(way * 1.12f, 1.12f, 1.12f);
            }
            Sweep(men, v => v.Seen, v => Object.Destroy(v.Base.gameObject));
        }

        // ---------------------------------------------------------------- in the air

        sealed class FlyerView { public int Seen; public Transform Base; public Shot Kind; public float Trail; public Vector2 At; }
        readonly Dictionary<int, FlyerView> flyers = new Dictionary<int, FlyerView>();

        void Flyers(float dt)
        {
            foreach (var f in now.Flyers)
            {
                if (!flyers.TryGetValue(f.Id, out var v)) flyers[f.Id] = v = new FlyerView { Kind = f.Kind, Base = ArtModel.Add(Root, Art.SiegeShot, (int)f.Kind).transform, At = f.At };
                v.Seen = frame;
                v.Base.localPosition = new Vector3(f.At.x, f.At.y, -0.7f);
                if (f.Kind == Shot.Boulder) v.Base.Rotate(dt * 160f, dt * 90f, -dt * 330f * Mathf.Sign(f.Speed.x), Space.World);
                else if (f.Kind != Shot.Pot) v.Base.localRotation = Turn(Mathf.Atan2(f.Speed.y, f.Speed.x) * Mathf.Rad2Deg);
                v.Trail += (f.At - v.At).magnitude;
                for (float step = f.Kind == Shot.Pot ? 0.7f : 1.1f; v.Trail > step; v.Trail -= step)
                {
                    var p = new Vector3(f.At.x, f.At.y, -0.6f) - (Vector3)f.Speed.normalized * v.Trail;
                    if (f.Kind == Shot.Pot)
                    {
                        ArtFx.Smoke(Root, p, new Vector3(0f, 0.8f, 0f), 0.45f, 1.5f, 1.3f, new Color(0.16f, 0.14f, 0.13f, 0.5f));
                        ArtFx.Glow(Root, p, new Color(1f, 0.55f, 0.18f, 0.5f), 0.7f, 0.35f);
                    }
                    else if (f.Kind == Shot.Ball) ArtFx.Smoke(Root, p, Vector3.zero, 0.3f, 0.7f, 0.6f, new Color(0.8f, 0.8f, 0.8f, 0.28f));
                    else if (f.Kind == Shot.Boulder) ArtFx.Smoke(Root, p, Vector3.zero, 0.3f, 0.6f, 0.5f, new Color(0.75f, 0.68f, 0.58f, 0.25f));
                }
                v.At = f.At;
            }
            Sweep(flyers, v => v.Seen, v => Object.Destroy(v.Base.gameObject));
        }

        // ---------------------------------------------------------------- burning ground

        sealed class FireView { public int Seen; public Transform Flames; }
        readonly Dictionary<int, FireView> fires = new Dictionary<int, FireView>();

        void Fires(float dt)
        {
            foreach (var p in now.Patches)
            {
                if (!fires.TryGetValue(p.Id, out var v)) fires[p.Id] = v = new FireView { Flames = Flames(5) };
                v.Seen = frame;
                float k = Mathf.Clamp01(p.Left / 1.5f);
                for (int i = 0; i < 5; i++)
                {
                    float x = p.X + (i - 2) * Rules.GroundFireReach * 0.42f, s = k * (1.1f + 0.5f * Mathf.PerlinNoise(now.Time * 2.6f, p.Id + i * 3.1f)) * (i == 0 || i == 4 ? 0.7f : 1f);
                    var f = v.Flames.GetChild(i);
                    f.localPosition = new Vector3(x, Field.Ground(map, x) + s * 0.55f, i % 2 == 0 ? -1.9f : 0.4f);
                    f.localScale = new Vector3(s, s * 1.5f, s);
                }
                if (Random.value < dt * 2.5f) ArtFx.Smoke(Root, new Vector3(p.X + Random.Range(-1.5f, 1.5f), Field.Ground(map, p.X) + 1.4f, -0.5f), new Vector3(now.Wind * 0.8f, 2.4f, 0f), 0.7f, 2.4f, 2.2f, new Color(0.12f, 0.11f, 0.11f, 0.45f * k));
            }
            Sweep(fires, v => v.Seen, v => Object.Destroy(v.Flames.gameObject));
        }
    }
}
