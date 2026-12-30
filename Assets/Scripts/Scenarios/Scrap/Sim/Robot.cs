using Foresight;
using UnityEngine;

namespace Scrap.Sim
{
    /// <summary>What a driver does in one frame, and before the fight what a builder presses. In one number: see Pack.</summary>
    public struct Pad
    {
        public float Go, Turn, Side;
        public bool Fire, Alt;
        // Building: these count once.
        public bool Up, Down, Left, Right, Act;
        /// <summary>With the mouse: which row (from 1), and which way it was clicked on: 1 left, 2 right, 3 the row itself.</summary>
        public int Row, Way;

        /// <summary>What counts even if it was pressed for less than a frame.</summary>
        public static readonly long Taps = new Pad { Fire = true, Alt = true, Up = true, Down = true, Left = true, Right = true, Act = true, Row = 15, Way = 3 }.Buttons();

        void Do(ref Press p)
        {
            p.Do(ref Fire); p.Do(ref Alt); p.Do(ref Up); p.Do(ref Down); p.Do(ref Left); p.Do(ref Right); p.Do(ref Act);
            p.Do(ref Row, 4); p.Do(ref Way, 2);
            p.Do(ref Go, -1f, 1f, 7); p.Do(ref Turn, -1f, 1f, 7); p.Do(ref Side, -1f, 1f, 5);
        }
        /// <summary>These presses too.</summary>
        public Pad With(in Pad o)
        {
            var c = this;
            c.Fire |= o.Fire; c.Alt |= o.Alt; c.Up |= o.Up; c.Down |= o.Down; c.Left |= o.Left; c.Right |= o.Right; c.Act |= o.Act;
            if (o.Way > 0) { c.Row = o.Row; c.Way = o.Way; }
            return c;
        }
        long Buttons() => Pack() & (1L << 13) - 1;
        public long Pack() { var p = Press.Packing(); var c = this; c.Do(ref p); return p.All; }
        public static Pad Unpack(long all) { var p = Press.Unpacking(all); var c = new Pad(); c.Do(ref p); return c; }
    }

    /// <summary>One robot in the box: how it moves and what is left of it.</summary>
    public sealed class Robot
    {
        public Build Build;
        Spec spec;
        public Spec Spec { get { if (spec == null || !spec.Build.Same(Build)) spec = new Spec(Build); return spec; } }

        // ---- Building
        public int Row;
        public bool Done;

        // ---- Moving
        public Vector3 At, Vel, Spin;
        public Quaternion Turn = Quaternion.identity;
        /// <summary>The weapon: how far round it is and how fast (radians). For an arm: how far it is up.</summary>
        public float Angle, Rate;
        /// <summary>Spinning, or squeezing, cutting, burning: whether it's on. And the other way round.</summary>
        public bool On, Reverse, Held;
        /// <summary>What is left in the tank of a flipper or a flamethrower, 1 to 0; and seconds until it can be used again, or has held on for.</summary>
        public float Gas, Wait, Grip;
        /// <summary>Seconds that a shot of the flipper or a swing of the hammer still has to go.</summary>
        public float Shot;
        /// <summary>Until a small scrape of its weapon is worth telling again.</summary>
        public float Hush;
        /// <summary>The other one is in the crusher's jaws, by this spot of theirs.</summary>
        public bool Biting;
        public Vector3 Bite;
        /// <summary>How far the wheels on either side have turned, in metres. For the picture, and for the legs.</summary>
        public float RollLeft, RollRight, RollSide;

        // ---- What's left. 1 is new, 0 is gone.
        public readonly float[] Wear = new float[Rules.Cells], Dent = new float[Rules.Cells];
        public readonly float[] Feet = new float[6], Parts = new float[5], Bolts = new float[6];
        public float Frame, WeaponLeft, Heat, Fire;
        /// <summary>What the frame has lost since that was last told, and for how long that has been.</summary>
        public float Sore, Ache;
        /// <summary>A flipper has thrown it, and it hasn't come down yet.</summary>
        public bool Thrown;
        /// <summary>How long it hasn't been able to move, and what is left of the ten seconds.</summary>
        public float Stuck, Count;
        /// <summary>Joules it has taken, for who wins on time.</summary>
        public float Taken;
        public bool Dead;

        /// <summary>Held from the last step, to see what is new.</summary>
        public bool WasFire, WasAlt;

        // Worked out again for every step.
        public Vector3 Ax, Ay, Az;
        public float InvMass;
        public Vector3 InvInertia;
        public int Standing;

        public void Repair()
        {
            for (int i = 0; i < Wear.Length; i++) { Wear[i] = 0f; Dent[i] = 0f; }
            for (int i = 0; i < 6; i++) { Feet[i] = i < Spec.Drive.Feet ? 1f : 0f; Bolts[i] = 1f; }
            for (int i = 0; i < 5; i++) Parts[i] = 1f;
            Frame = WeaponLeft = Gas = 1f;
            Heat = Fire = Stuck = Taken = Angle = Rate = Wait = Grip = Shot = Hush = Sore = Ache = 0f;
            Count = Rules.CountSeconds;
            On = Reverse = Held = Biting = Dead = WasFire = WasAlt = Thrown = false;
            Vel = Spin = Vector3.zero;
            RollLeft = RollRight = RollSide = 0f;
        }

        public void Prepare()
        {
            Ax = Turn * Vector3.right; Ay = Turn * Vector3.up; Az = Turn * Vector3.forward;
            InvMass = 1f / Spec.Mass;
            Vector3 i = Spec.Inertia;
            InvInertia = new Vector3(1f / i.x, 1f / i.y, 1f / i.z);
        }

        public Vector3 Out(Vector3 v) => Ax * v.x + Ay * v.y + Az * v.z;
        public Vector3 In(Vector3 v) => new Vector3(Vector3.Dot(Ax, v), Vector3.Dot(Ay, v), Vector3.Dot(Az, v));
        public Vector3 World(Vector3 p) => At + Out(p);
        public Vector3 Local(Vector3 p) => In(p - At);
        public Vector3 VelAt(Vector3 world) => Vel + Vector3.Cross(Spin, world - At);
        /// <summary>What a twist does to how it turns.</summary>
        public Vector3 Twist(Vector3 torque) { var t = In(torque); return Out(new Vector3(t.x * InvInertia.x, t.y * InvInertia.y, t.z * InvInertia.z)); }
        public void Push(Vector3 impulse, Vector3 world) { Vel += impulse * InvMass; Spin += Twist(Vector3.Cross(world - At, impulse)); }
        /// <summary>One over the mass that a push at a point, in a direction, has to move.</summary>
        public float Give(Vector3 world, Vector3 way) { var r = Vector3.Cross(world - At, way); return InvMass + Vector3.Dot(r, Twist(r)); }

        // ---- What still works

        public bool Powered => !Dead && Parts[(int)Part.Battery] > 0f && Parts[(int)Part.Brain] > 0f;
        public bool Armed => WeaponLeft > 0f;
        public bool WeaponWorks => Armed && Powered && Parts[(int)Part.WeaponMotor] > 0f;
        public float Side(int right) => Powered ? Mathf.Lerp(0.55f, 1f, Parts[(int)(right == 0 ? Part.MotorLeft : Part.MotorRight)] * 2f) * (Parts[(int)(right == 0 ? Part.MotorLeft : Part.MotorRight)] > 0f ? 1f : 0f) * Juice : 0f;
        /// <summary>A hurt battery gives less.</summary>
        public float Juice => Mathf.Lerp(0.6f, 1f, Parts[(int)Part.Battery] * 2f);
        public bool Upside => (Turn * Vector3.up).y < 0f;
        public float Armour { get { float w = 0f; foreach (float c in Wear) w += Mathf.Min(1f, c); return 1f - w / Wear.Length; } }
        public float Footing { get { float w = 0f; for (int i = 0; i < Spec.Drive.Feet; i++) w += Feet[i]; return w / Spec.Drive.Feet; } }

        /// <summary>How good it still is, 1 to 0: decides when time runs out.</summary>
        public float Condition
        {
            get
            {
                if (Dead) return 0f;
                float inside = 0f;
                foreach (float p in Parts) inside += p / Parts.Length;
                return Frame * 0.35f + Armour * 0.2f + Footing * 0.15f + inside * 0.2f + WeaponLeft * 0.1f;
            }
        }

        // ---- Over the line

        /// <summary>
        /// How worn and dented a square is goes in 12 bits each, both in one number. So that a copy goes on just as the first one does,
        /// that is as exactly as they are known here too: see Snap.
        /// </summary>
        const float Fine = 4095f;
        public void Snap()
        {
            for (int i = 0; i < Rules.Cells; i++) { Wear[i] = Mathf.RoundToInt(Mathf.Clamp01(Wear[i]) * Fine) / Fine; Dent[i] = Mathf.RoundToInt(Mathf.Clamp01(Dent[i]) * Fine) / Fine; }
        }

        public void Sync(Tape t, bool fighting)
        {
            Build.Sync(t);
            t.Do(ref Row); t.Do(ref Done);
            t.Do(ref At); t.Do(ref Turn.x); t.Do(ref Turn.y); t.Do(ref Turn.z); t.Do(ref Turn.w);
            if (!fighting) return;
            t.Do(ref Vel); t.Do(ref Spin);
            t.Do(ref Angle); t.Do(ref Rate);
            int flags = (On ? 1 : 0) | (Reverse ? 2 : 0) | (Biting ? 4 : 0) | (Dead ? 8 : 0) | (WasFire ? 16 : 0) | (WasAlt ? 32 : 0) | (Held ? 64 : 0) | (Thrown ? 128 : 0);
            t.Do(ref flags);
            On = (flags & 1) != 0; Reverse = (flags & 2) != 0; Biting = (flags & 4) != 0; Dead = (flags & 8) != 0; WasFire = (flags & 16) != 0; WasAlt = (flags & 32) != 0; Held = (flags & 64) != 0; Thrown = (flags & 128) != 0;
            t.Open();
            t.Rare(ref Wait); t.Rare(ref Grip); t.Rare(ref Shot); t.Rare(ref Hush); t.Rare(ref Heat); t.Rare(ref Fire); t.Rare(ref Stuck); t.Rare(ref Bite); t.Rare(ref Sore); t.Rare(ref Ache);
            t.Close();
            t.Do(ref Gas); t.Do(ref Count); t.Do(ref Taken); t.Do(ref Frame); t.Do(ref WeaponLeft);
            t.Do(ref Standing); t.Do(ref RollLeft); t.Do(ref RollRight); t.Do(ref RollSide);
            for (int i = 0; i < 6; i++) { t.Do(ref Feet[i]); t.Do(ref Bolts[i]); }
            for (int i = 0; i < 5; i++) t.Do(ref Parts[i]);
            for (int i = 0; i < Rules.Cells; i++)
            {
                if (i % 16 == 0) t.Open();
                float both = Mathf.RoundToInt(Wear[i] * Fine) + 4096 * Mathf.RoundToInt(Dent[i] * Fine);
                t.Rare(ref both);
                if (!t.Writing) { int all = Mathf.Clamp((int)both, 0, (1 << 24) - 1); Wear[i] = (all & 4095) / Fine; Dent[i] = (all >> 12) / Fine; }
                if (i % 16 == 15) t.Close();
            }
        }
    }
}
