using Cats.Sim;
using UnityEngine;

namespace Cats
{
    /// <summary>Everything there is to catch, on screen: running about, sitting in a mouth, or lying there with a ribbon round it.</summary>
    public sealed class CatsWild
    {
        const float MouseLong = 0.082f, RatLong = 0.185f, BirdLong = 0.135f, WingLong = 0.075f, FishLong = 0.21f; // the same as in Art/YoureWelcome/prey.py
        static readonly Color[] wings = { new Color(1f, 0.62f, 0.12f), new Color(0.38f, 0.62f, 1f), new Color(1f, 0.92f, 0.35f) };

        /// <summary>One animal, made of parts that hang on joints.</summary>
        sealed class Beast
        {
            public Kind Kind;
            public Transform Root, Head, WingL, WingR, Legs, Tail;
            public readonly Transform[] Feet = new Transform[4], Tails = new Transform[3];
            public Renderer[] Skins;
            /// <summary>Wag: how far its tail has got. Counted up, since the time times how quick it is would leap whenever that changes. Late: how much is left of From.</summary>
            public float Step, Speed, Look, Turn, Wag, Late;
            /// <summary>Where it was seen last, and how far that was from where a mouth took it, or let go of it.</summary>
            public Vector3 Was, Drawn, From;
            public Quaternion Facing = Quaternion.identity, Off = Quaternion.identity;
            public bool Seen, Held;
        }

        readonly Transform root;
        readonly Beast[] beasts;
        readonly Transform[] gifts = new Transform[GiftSim.GiftsKept];
        readonly Transform[] bows = new Transform[GiftSim.GiftsKept];
        readonly int[] shown = new int[GiftSim.GiftsKept];
        readonly float[] since = new float[GiftSim.GiftsKept];

        public CatsWild(Transform root)
        {
            this.root = root;
            beasts = new Beast[CatsState.Count];
            for (int i = 0; i < shown.Length; i++) shown[i] = -1;
        }

        static Transform Part(string part, Transform parent, Vector3 at = default) { var j = CatsLook.Joint(part, parent, at); CatsLook.Part("Prey", part, j); return j; }

        Beast New(Kind kind, int n)
        {
            var b = new Beast { Kind = kind, Root = CatsLook.Joint(kind.ToString(), root) };
            var r = b.Root;
            switch (kind)
            {
                case Kind.Mouse: case Kind.Rat:
                {
                    string name = kind.ToString();
                    float k = kind == Kind.Mouse ? MouseLong : RatLong, tail = kind == Kind.Mouse ? 0.34f : 0.34f * 1.25f;
                    CatsLook.Part("Prey", name, r);
                    for (int i = 0; i < 4; i++) b.Feet[i] = Part(name + "Foot", r, new Vector3(i % 2 == 0 ? -0.13f : 0.13f, 0.06f, i < 2 ? 0.24f : -0.20f) * k);
                    b.Tails[0] = Part(name + "Tail0", r, new Vector3(0f, 0.20f, -0.43f) * k);
                    for (int i = 1; i < 3; i++) b.Tails[i] = Part(name + "Tail" + i, b.Tails[i - 1], new Vector3(0f, 0f, -tail * k));
                    break;
                }
                case Kind.Sparrow:
                    CatsLook.Part("Prey", "Sparrow", r);
                    b.Head = Part("SparrowHead", r, new Vector3(0f, 0.80f, 0.24f) * BirdLong);
                    b.Legs = Part("SparrowLegs", r);
                    b.WingL = Part("SparrowWingL", r, new Vector3(-0.15f, 0.62f, 0.12f) * BirdLong); b.WingR = Part("SparrowWingR", r, new Vector3(0.15f, 0.62f, 0.12f) * BirdLong);
                    break;
                case Kind.Butterfly:
                    CatsLook.Part("Prey", "Butterfly", r);
                    b.WingL = Part("ButterflyWingL", r); b.WingR = Part("ButterflyWingR", r);
                    break;
                default:
                    CatsLook.Part("Prey", "Fish", r);
                    b.Tail = Part("FishTail", r, new Vector3(0f, 0f, -0.36f) * FishLong);
                    break;
            }
            b.Skins = r.GetComponentsInChildren<Renderer>();
            foreach (var s in b.Skins) CatsLook.Paint(s, kind == Kind.Butterfly ? wings[n % wings.Length] : Color.white);
            return b;
        }

        /// <summary>How it lies when it's held by the middle: what of it is its middle.</summary>
        static Vector3 Middle(Kind kind) => kind == Kind.Mouse ? new Vector3(0f, 0.36f, 0.02f) * MouseLong : kind == Kind.Rat ? new Vector3(0f, 0.42f, 0.02f) * RatLong : kind == Kind.Sparrow ? new Vector3(0f, 0.58f, 0f) * BirdLong : Vector3.zero;

        public void Update(CatsState s, CatsCat[] cats, float dt)
        {
            float t = s.Time;
            for (int i = 0; i < beasts.Length; i++)
            {
                var p = s.Prey[i];
                bool hidden = p.State == Life.Gone || p.State == Life.Home && p.Kind != Kind.Sparrow;
                if (beasts[i] == null || beasts[i].Kind != p.Kind)
                {
                    if (hidden) continue;
                    if (beasts[i] != null) Object.Destroy(beasts[i].Root.gameObject);
                    beasts[i] = New(p.Kind, i);
                }
                var b = beasts[i];
                if (b.Seen == hidden) { b.Seen = !hidden; b.Root.gameObject.SetActive(!hidden); b.Was = new Vector3(p.At.x, p.High, p.At.y); b.Late = 0f; b.Held = p.State == Life.Carried; }
                if (hidden) continue;
                bool held = p.State == Life.Carried && p.By >= 0;
                Vector3 at = new Vector3(p.At.x, p.High, p.At.y);
                Quaternion turn;
                if (held)
                {
                    // Across the mouth, limp, swinging a little.
                    var cat = cats[p.By];
                    float swing = 6f * Mathf.Sin(t * 9f + i);
                    turn = cat.MouthTurn * Quaternion.Euler(swing, p.Kind == Kind.Butterfly ? 0f : 90f, 0f) * Quaternion.Euler(p.Kind == Kind.Fish ? 0f : 8f, 0f, 0f);
                    at = cat.Mouth + cat.MouthTurn * new Vector3(0f, p.Kind == Kind.Rat ? -0.020f : -0.008f, 0.004f) - turn * Middle(p.Kind);
                }
                else
                {
                    var gone = at - b.Was;
                    if (dt > 0f) b.Speed = Mathf.Lerp(b.Speed, new Vector2(gone.x, gone.z).magnitude / dt, 1f - Mathf.Exp(-12f * dt));
                    turn = Quaternion.Euler(0f, p.Yaw, 0f);
                }
                b.Was = at;
                b.Step += b.Speed * dt;
                Pose(b, p, i, t, dt, held, ref at, ref turn);
                // Into the mouth and out of it again in one quick move, not from one picture to the next.
                if (held != b.Held) { b.Held = held; b.Late = 1f; b.From = b.Drawn - at; b.Off = b.Facing * Quaternion.Inverse(turn); }
                if (b.Late > 0f)
                {
                    b.Late = Mathf.MoveTowards(b.Late, 0f, dt * 9f);
                    float left = Mathf.SmoothStep(0f, 1f, b.Late);
                    at += b.From * left; turn = Quaternion.Slerp(Quaternion.identity, b.Off, left) * turn;
                }
                b.Drawn = at; b.Facing = turn;
                b.Root.SetPositionAndRotation(at, turn);
            }
            Gifts(s, dt);
        }

        void Pose(Beast b, Prey p, int n, float t, float dt, bool held, ref Vector3 at, ref Quaternion turn)
        {
            float wild = held || p.State == Life.Dazed ? 0f : 1f, own = n * 2.3f;
            switch (p.Kind)
            {
                case Kind.Mouse: case Kind.Rat:
                {
                    float k = p.Kind == Kind.Mouse ? MouseLong : RatLong, beat = b.Step / k * 3.1f, go = Mathf.Clamp01(b.Speed / 0.5f) * wild, fast = Mathf.Clamp01(b.Speed / 3f);
                    bool alert = p.State == Life.Out && p.Alarm > Prey.Uneasy || p.State == Life.Peep, stands = p.State == Life.Stand;
                    for (int i = 0; i < 4; i++)
                    {
                        float a = beat + (i == 0 || i == 3 ? 0f : Mathf.PI) * (1f - fast) + (i > 1 ? 2.4f * fast : 0f);
                        b.Feet[i].localRotation = Quaternion.Euler(held ? 50f : 38f * Mathf.Sin(a) * go, 0f, 0f);
                    }
                    float rear = stands ? 38f + 5f * Mathf.Sin(t * 13f) : alert ? 26f : 0f;
                    b.Look = Mathf.Lerp(b.Look, rear, 1f - Mathf.Exp(-11f * dt));
                    float hop = 0.10f * k * Mathf.Abs(Mathf.Sin(beat * 0.5f)) * go, sniff = go < 0.2f ? 2.5f * Mathf.Sin(t * 17f + own) * wild : 0f;
                    if (p.State == Life.Dazed) turn *= Quaternion.Euler(0f, 0f, 82f + 6f * Mathf.Sin(t * 11f));
                    else if (!held) { turn *= Quaternion.Euler(-b.Look + sniff + 5f * Mathf.Sin(beat) * fast, 0f, 0f); at += Vector3.up * (hop + Mathf.Sin(b.Look * Mathf.Deg2Rad) * 0.26f * k); }
                    if (p.State == Life.Dazed) at += Vector3.up * (0.16f * k);
                    b.Wag = Mathf.Repeat(b.Wag + (stands ? 9f : 3.5f + 6f * fast) * dt, 2f * Mathf.PI);
                    for (int i = 0; i < 3; i++) b.Tails[i].localRotation = Quaternion.Euler(held ? -34f : (i == 0 ? 4f + b.Look * 0.9f : 7f), (held ? 6f : 13f + 8f * fast) * Mathf.Sin(b.Wag - i * 1.1f + own), 0f);
                    break;
                }
                case Kind.Sparrow:
                {
                    bool flies = p.State == Life.Fly || p.State == Life.Home && b.Speed > 0.6f, dazed = p.State == Life.Dazed;
                    float open = flies ? 1f : dazed ? 0.6f : held ? 0.45f : 0f, flap = flies ? 58f * Mathf.Sin(t * 46f + own) + 8f : dazed ? 14f * Mathf.Sin(t * 30f) : held ? -34f : 0f;
                    b.Turn = Mathf.MoveTowards(b.Turn, open, 7f * dt);
                    float fold = 1f - b.Turn;
                    b.WingL.localRotation = Quaternion.Euler(0f, -62f * fold, 0f) * Quaternion.Euler(0f, 0f, -flap * b.Turn + 62f * fold); b.WingR.localRotation = Quaternion.Euler(0f, 62f * fold, 0f) * Quaternion.Euler(0f, 0f, flap * b.Turn - 62f * fold);
                    // It hops, pecks, and looks up in jerks.
                    float peck = p.State == Life.Out && p.Alarm < Prey.Uneasy && b.Speed < 0.1f ? Mathf.Max(0f, Mathf.Sin(t * 7f + own)) * (Mathf.PerlinNoise(t * 0.5f, own) > 0.45f ? 1f : 0f) : 0f;
                    float jerk = Mathf.Round(3f * Mathf.PerlinNoise(t * 1.1f, own + 5f) - 1.5f) * 30f * wild * (1f - peck);
                    b.Look = Mathf.MoveTowardsAngle(b.Look, jerk, 700f * dt);
                    b.Head.localRotation = Quaternion.Euler(52f * peck + (held ? 48f : 0f), b.Look, held ? 30f : 0f);
                    b.Legs.localRotation = Quaternion.Euler(flies ? 62f : 0f, 0f, 0f);
                    b.Legs.localPosition = flies ? new Vector3(0f, 0.20f, -0.10f) * BirdLong : Vector3.zero;
                    if (held) break;
                    if (dazed) { turn *= Quaternion.Euler(0f, 0f, 70f + 8f * Mathf.Sin(t * 14f)); at += Vector3.up * 0.045f; break; }
                    turn *= Quaternion.Euler(flies ? -14f : 34f * peck, 0f, 0f);
                    if (!flies) at += Vector3.up * (0.035f * Mathf.Abs(Mathf.Sin(b.Step * 16f)) * Mathf.Clamp01(b.Speed / 0.3f));
                    break;
                }
                case Kind.Butterfly:
                {
                    b.Wag = Mathf.Repeat(b.Wag + (p.State == Life.Flee ? 34f : 21f) * dt, 2f * Mathf.PI);
                    float beat = p.State == Life.Dazed ? 25f + 20f * Mathf.Sin(t * 22f) : held ? 66f + 8f * Mathf.Sin(t * 9f) : 28f + 46f * Mathf.Sin(b.Wag + own);
                    b.WingL.localRotation = Quaternion.Euler(0f, 0f, -beat); b.WingR.localRotation = Quaternion.Euler(0f, 0f, beat);
                    if (!held) { turn *= Quaternion.Euler(-24f + 9f * Mathf.Sin(t * 3f + own), 0f, 10f * Mathf.Sin(t * 2.3f + own)); if (wild > 0f) at += Vector3.up * (0.03f * Mathf.Sin(t * 9f + own)); }
                    break;
                }
                default:
                {
                    bool wet = !held && p.State != Life.Dazed;
                    b.Wag = Mathf.Repeat(b.Wag + (wet ? 4f + 7f * Mathf.Clamp01(b.Speed) : p.State == Life.Dazed ? 24f : 13f) * dt, 2f * Mathf.PI);
                    float beat = b.Wag, much = wet ? 22f : p.State == Life.Dazed ? 40f : 16f;
                    b.Tail.localRotation = Quaternion.Euler(0f, much * Mathf.Sin(beat + own), 0f);
                    if (wet) turn *= Quaternion.Euler(0f, 6f * Mathf.Sin(beat + own - 1.2f), 0f);
                    else if (p.State == Life.Dazed) { turn *= Quaternion.Euler(0f, 14f * Mathf.Sin(beat), 88f); at += Vector3.up * (0.03f + 0.05f * Mathf.Abs(Mathf.Sin(t * 8f))); }
                    break;
                }
            }
        }

        /// <summary>What the owner has been given stays where it was put.</summary>
        void Gifts(CatsState s, float dt)
        {
            for (int n = Mathf.Max(0, s.GiftCount - GiftSim.GiftsKept); n < s.GiftCount; n++)
            {
                int i = n % GiftSim.GiftsKept;
                var g = s.Gifts[i];
                if (shown[i] != n)
                {
                    if (gifts[i] != null) Object.Destroy(gifts[i].gameObject);
                    var b = New(g.Kind, n);
                    var j = gifts[i] = b.Root;
                    j.name = "Gift";
                    since[i] = shown[i] == -1 && s.Time < 0.5f ? 9f : 0f;
                    shown[i] = n;
                    // On its side, neatly, with a bow in the giver's colour.
                    float turn = 137f * n;
                    var lie = Quaternion.Euler(0f, turn, 0f) * (g.Kind == Kind.Butterfly ? Quaternion.identity : g.Kind == Kind.Sparrow ? Quaternion.Euler(0f, 0f, 178f) : Quaternion.Euler(0f, 0f, 84f));
                    float thick = g.Kind == Kind.Mouse ? 0.21f * MouseLong : g.Kind == Kind.Rat ? 0.21f * RatLong : g.Kind == Kind.Sparrow ? 0.80f * BirdLong : g.Kind == Kind.Fish ? 0.11f * FishLong : 0.012f;
                    j.SetPositionAndRotation(new Vector3(g.At.x, g.High + thick, g.At.y), lie);
                    if (b.WingL != null && g.Kind == Kind.Butterfly) { b.WingL.localRotation = Quaternion.Euler(0f, 0f, -8f); b.WingR.localRotation = Quaternion.Euler(0f, 0f, 8f); }
                    if (g.Kind == Kind.Sparrow) { b.WingL.localRotation = Quaternion.Euler(0f, -62f, 0f) * Quaternion.Euler(0f, 0f, 62f); b.WingR.localRotation = Quaternion.Euler(0f, 62f, 0f) * Quaternion.Euler(0f, 0f, -62f); b.Head.localRotation = Quaternion.Euler(-20f, 24f, 0f); }
                    for (int k = 0; k < 3 && b.Tails[k] != null; k++) b.Tails[k].localRotation = Quaternion.Euler(0f, 20f, 0f);
                    bows[i] = CatsLook.Joint("Bow", root);
                    CatsLook.Paint(CatsLook.Part("Prey", "Bow", bows[i]), Make.PlayerColors[Mathf.Clamp(g.Who, 0, 1)], 0.10f);
                    bows[i].SetParent(j, true);
                    float r = g.Kind == Kind.Rat ? 0.22f * RatLong : g.Kind == Kind.Mouse ? 0.27f * MouseLong : g.Kind == Kind.Sparrow ? 0.25f * BirdLong : g.Kind == Kind.Fish ? 0.150f * FishLong : 0.012f;
                    bows[i].SetPositionAndRotation(new Vector3(g.At.x, g.High + Mathf.Min(thick, r), g.At.y), Quaternion.Euler(0f, turn, 0f));
                }
                since[i] += dt;
                // It pops up a bit when it's put down.
                float pop = since[i] < 0.5f ? 1f + 0.35f * Mathf.Sin(since[i] / 0.5f * Mathf.PI) : 1f, size = g.Kind == Kind.Rat ? 1.36f : g.Kind == Kind.Fish ? 1.05f : g.Kind == Kind.Butterfly ? 0.55f : g.Kind == Kind.Sparrow ? 1.15f : 0.80f;
                gifts[i].localScale = Vector3.one * pop;
                bows[i].localScale = Vector3.one * size;
            }
        }
    }
}
