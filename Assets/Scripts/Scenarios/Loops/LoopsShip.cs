using Loops.Sim;
using UnityEngine;

namespace Loops
{
    /// <summary>How far everything aboard is at one moment: the gates, the two hatches' cranks, and the time.</summary>
    public struct Aboard
    {
        public float T;
        public float O0, O1, O2, O3, O4, O5, O6, O7, C0, C1;
        public float Open(int i) => i switch { 0 => O0, 1 => O1, 2 => O2, 3 => O3, 4 => O4, 5 => O5, 6 => O6, _ => O7 };

        public static Aboard Of(Voyage v) => new Aboard { T = v.Time, O0 = v.Open[0], O1 = v.Open[1], O2 = v.Open[2], O3 = v.Open[3], O4 = v.Open[4], O5 = v.Open[5], O6 = v.Open[6], O7 = v.Open[7], C0 = v.Crank[0], C1 = v.Crank[1] };

        public static Aboard Mix(in Aboard a, in Aboard b, float t)
        {
            if (Mathf.Abs(a.T - b.T) > 0.5f) return b;
            float L(float x, float y) => x + (y - x) * t;
            return new Aboard { T = L(a.T, b.T), O0 = L(a.O0, b.O0), O1 = L(a.O1, b.O1), O2 = L(a.O2, b.O2), O3 = L(a.O3, b.O3), O4 = L(a.O4, b.O4), O5 = L(a.O5, b.O5), O6 = L(a.O6, b.O6), O7 = L(a.O7, b.O7), C0 = L(a.C0, b.C0), C1 = L(a.C1, b.C1) };
        }
    }

    /// <summary>The ship, and everything on it that moves. It is given the time and puts it all where it was then.</summary>
    public sealed class LoopsShip
    {
        const float LeverLong = 0.52f, PinX = 3.12f, PinY = 1.12f, ShutterRise = 1.9f, WheelY = 1.22f, WheelR = 0.46f, WheelZ = 61.68f, HatchY = 1.16f, HatchR = 0.86f, Turns = 3f;
        const int Pieces = 5;
        /// <summary>Where the bar is that shutters are lifted by.</summary>
        public const float BarZ = Deck.ShutterZ - 0.62f;
        /// <summary>The ship from outside, far from everything else.</summary>
        public static readonly Vector3 Outside = new Vector3(0f, -400f, 0f);

        readonly Thing[] lever = new Thing[2], doorA = new Thing[2], doorB = new Thing[2], shutter = new Thing[2], plate = new Thing[2], wheel = new Thing[2], hatch = new Thing[2];
        readonly Thing[,] bridge = new Thing[2, Pieces];
        readonly Thing tank, hull, pod;
        readonly Thing[] loose = new Thing[14];
        readonly Vector4[] lies = new Vector4[14]; // where, and how it is turned
        readonly float[] angle = new float[2], bar = new float[2], turned = new float[2];
        readonly float[] glow = new float[Deck.Stations];
        Trouble trouble;

        public Aboard Now { get; private set; }
        /// <summary>Where the pod is, seen from outside.</summary>
        public Vector3 Pod { get; private set; }

        public LoopsShip(Transform parent)
        {
            LoopsLook.Ship(parent);
            for (int p = 0; p < 2; p++)
            {
                lever[p] = LoopsLook.Part("Lever" + p, parent); doorA[p] = LoopsLook.Part("Door" + p + "a", parent); doorB[p] = LoopsLook.Part("Door" + p + "b", parent);
                shutter[p] = LoopsLook.Part("Shutter" + p, parent); plate[p] = LoopsLook.Part("Plate" + p, parent); wheel[p] = LoopsLook.Part("Wheel" + p, parent); hatch[p] = LoopsLook.Part("Hatch" + p, parent);
                for (int i = 0; i < Pieces; i++) bridge[p, i] = LoopsLook.Part("Bridge" + p + i, parent);
            }
            tank = LoopsLook.Part("Tank", parent); hull = LoopsLook.Part("Hull", parent); pod = LoopsLook.Part("Pod", parent);
            string[] names = { "Mug", "Box", "Book", "Ball", "Wrench" };
            for (int i = 0; i < loose.Length; i++) loose[i] = LoopsLook.Part(names[i % names.Length], parent);
            Launch(-1f);
        }

        /// <summary>Another match, other troubles.</summary>
        public void Reset(Voyage v)
        {
            trouble = v.Trouble;
            var luck = new System.Random(v.Seed);
            float N(float a, float b) => a + (b - a) * (float)luck.NextDouble();
            for (int i = 0; i < loose.Length; i++)
            {
                // Along the walls, clear of the fires, the hole and the tank
                float z = i < 5 ? N(1.8f, 15.5f) : i < 8 ? N(23f, 28.5f) : i < 10 ? N(36f, 38f) : N(47.5f, 60f);
                if (Mathf.Abs(z - Deck.LeverZ) < 1.6f) z -= 3.2f;
                if (Mathf.Abs(z - Deck.FireZ1) < 1.2f) z += 2.4f;
                lies[i] = new Vector4((i % 2 == 0 ? -1f : 1f) * N(2.45f, 2.95f), 0.02f, z, N(0f, 360f));
            }
        }

        public Trouble Trouble => trouble;

        // ---------------------------------------------------------------- where hands go

        static Vector3 Pin(int side) => new Vector3(Deck.Sign(side) * PinX, PinY, Deck.LeverZ);
        /// <summary>The middle of a lever's handle.</summary>
        public Vector3 Handle(int side) { float a = angle[side] * Mathf.Deg2Rad; return Pin(side) + new Vector3(-Deck.Sign(side) * Mathf.Cos(a), Mathf.Sin(a), 0f) * LeverLong; }
        /// <summary>How high the bar of a shutter is.</summary>
        public float Bar(int side) => bar[side];
        public static Vector3 Hub(int side) => new Vector3(Deck.Sign(side) * Deck.WheelX, WheelY, WheelZ);

        /// <summary>A place on a wheel, so many degrees round it. crank: the handle that sticks out.</summary>
        public Vector3 Rim(int side, float degrees, bool crank)
        {
            float a = crank ? turned[side] : Mathf.Repeat(turned[side], 50f) - 25f;
            a = (a + degrees) * Mathf.Deg2Rad;
            return Hub(side) + new Vector3(Mathf.Cos(a) * WheelR, Mathf.Sin(a) * WheelR, crank ? -0.10f : -0.02f);
        }

        // ---------------------------------------------------------------- one picture

        /// <summary>How high one stands there: the plates stick out a little, also when they're down.</summary>
        public static float Floor(Vector2 at) => 0.028f * (1f - Poses.Smooth(0.64f, 0.80f, new Vector2(Mathf.Abs(at.x) - Deck.LaneX, at.y - Deck.PlateZ).magnitude));

        /// <summary>held: how many have hold of each station.</summary>
        public void Draw(in Aboard a, int[] held, float time, float lamps, float dt)
        {
            Now = a;
            for (int i = 0; i < glow.Length; i++) glow[i] = Mathf.MoveTowards(glow[i], held[i] > 0 ? 1f : 0f, Mathf.Abs(dt) * 7f);
            for (int p = 0; p < 2; p++)
            {
                float s = Deck.Sign(p), x = s * Deck.LaneX;
                float g = glow[Deck.Station(Kind.Lever, p)];
                angle[p] = Mathf.Lerp(104f, 27f, g * g * (3f - 2f * g));
                lever[p].At(Pin(p), Quaternion.Euler(0f, 0f, -s * angle[p]));
                LoopsLook.Tint(lever[p].Fill, Color.white, 0.25f * g);
                float o = Ease(a.Open(Deck.Station(Kind.Lever, p)));
                doorA[p].At(new Vector3(-o * (Deck.DoorHalf - 0.02f), 0f, Deck.DoorZ)); doorB[p].At(new Vector3(o * (Deck.DoorHalf - 0.02f), 0f, Deck.DoorZ));

                g = glow[Deck.Station(Kind.Plate, p)];
                plate[p].At(new Vector3(x, -0.038f * g, Deck.PlateZ));
                LoopsLook.Tint(plate[p].Fill, Color.white, 0.45f * g);
                o = a.Open(Deck.Station(Kind.Plate, p));
                for (int i = 0; i < Pieces; i++) bridge[p, i].At(new Vector3(x, 0f, Mathf.Lerp(Deck.GapFrom - 1.1f, Deck.GapFrom + i * 1f, Mathf.Clamp01(o * 1.02f))));

                o = Ease(a.Open(Deck.Station(Kind.Shutter, p)));
                bool shaken = o > 0.02f && o < 0.98f;
                float rise = o * ShutterRise + (shaken ? 0.012f * Mathf.Sin(time * 70f) : 0f);
                shutter[p].At(new Vector3(0f, rise, Deck.ShutterZ));
                bar[p] = 0.12f + rise;

                float c = p == 0 ? a.C0 : a.C1;
                turned[p] = -c * 360f * Turns + 90f;
                wheel[p].At(Hub(p), Quaternion.Euler(0f, 0f, turned[p]));
                LoopsLook.Tint(wheel[p].Fill, Color.white, 0.22f * glow[Deck.Station(Kind.Wheel, p)]);
                o = Ease(a.Open(Deck.Station(Kind.Wheel, p)));
                float roll = o * 2f * HatchR * 1.02f;
                hatch[p].At(new Vector3(s * (Deck.HatchX + roll), HatchY, Deck.EndZ), Quaternion.Euler(0f, 0f, -s * roll / HatchR * Mathf.Rad2Deg));
            }
            float tx = trouble.Tank(a.T);
            tank.At(new Vector3(tx, 0.60f, Deck.TankZ), Quaternion.Euler(0f, 0f, -tx / 0.56f * Mathf.Rad2Deg));

            // Up they go, turn over, and come down with a bounce
            float off = a.T - trouble.Off, up = Mathf.Clamp01(off / Rules.Weightless), after = off - Rules.Weightless;
            for (int i = 0; i < loose.Length; i++)
            {
                Vector4 l = lies[i];
                float own = (i * 0.618f) % 1f, high = 0.55f + 0.9f * own, y = 0f, turn = 0f;
                if (off > 0f && after < 0f) { y = high * Poses.Smooth(0f, 1f, up * 1.15f) + 0.05f * Mathf.Sin(a.T * 2f + i); turn = up * (50f + 120f * own); }
                else if (after >= 0f)
                {
                    float fall = Mathf.Sqrt(2f * high / 9.8f), b = after - fall, hop = 0.45f * (1f - own * 0.4f);
                    y = after < fall ? high - 4.9f * after * after : b < hop ? 4.9f * b * (hop - b) * 0.8f : 0f;
                    turn = after < fall ? 50f + 120f * own : Mathf.Lerp(50f + 120f * own, 0f, b * 6f);
                }
                loose[i].At(new Vector3(l.x, l.y + y, l.z), Quaternion.Euler(turn * 0.6f, l.w + turn * 0.3f, turn));
            }
            Dim(lamps);
        }

        static float Ease(float t) => t * t * (3f - 2f * t);
        static readonly int lampsId = Shader.PropertyToID("_Lamps");
        void Dim(float lamps)
        {
            LoopsLook.Get("LoopsShip").SetFloat(lampsId, lamps);
            LoopsLook.Get("LoopsShip", true).SetFloat(lampsId, lamps);
        }

        /// <summary>The pod leaves. Below 0: it is still where it belongs, and nobody looks from outside.</summary>
        public void Launch(float since)
        {
            bool on = since >= 0f;
            hull.Show(on); pod.Show(on);
            const float nose = Deck.EndZ * 0.36f + 1.35f;
            float t = Mathf.Max(0f, since - 0.55f), far = 1.2f * t + 5.5f * t * t;
            Pod = Outside + new Vector3(0.30f * t * t, -0.1f + 0.55f * t * t, nose + far);
            if (!on) return;
            hull.At(Outside, Quaternion.Euler(0f, 0f, 3f * Mathf.Sin(since * 0.6f)));
            pod.At(Pod, Quaternion.Euler(-9f * Mathf.Clamp01(t), 6f * Mathf.Clamp01(t), 25f * t));
        }
    }
}
