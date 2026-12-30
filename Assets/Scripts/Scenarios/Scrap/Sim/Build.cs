using System;
using Foresight;
using UnityEngine;

namespace Scrap.Sim
{
    /// <summary>What a player has put together. One number for every choice: see Rows.</summary>
    public struct Build
    {
        public Shape Shape;
        public Drive Drive;
        public Weapon Weapon;
        public int Size;
        public Metal Metal;
        /// <summary>How thick the plates are, in steps: nose, sides, back, top, belly.</summary>
        public int Front, Sides, Back, Top, Belly;
        public Extra Extra;

        /// <summary>What can be chosen: a ready-made robot, then the parts of it.</summary>
        public const int Rows = 12, Preset = 0;
        public static readonly string[] RowNames = { "ROBOT", "BODY", "DRIVE", "WEAPON", "WEAPON SIZE", "ARMOUR", "NOSE PLATE", "SIDE PLATES", "BACK PLATE", "TOP PLATE", "BELLY PLATE", "EXTRA" };

        public static int Choices(int row) => row switch
        {
            0 => Presets.Length, 1 => Rules.Shapes.Length, 2 => Rules.Drives.Length, 3 => Rules.Weapons.Length, 4 => Rules.Sizes.Length, 5 => Rules.Metals.Length, 11 => Rules.Extras.Length, _ => Rules.MostPlate + 1,
        };

        public int this[int row]
        {
            get => row switch { 1 => (int)Shape, 2 => (int)Drive, 3 => (int)Weapon, 4 => Size, 5 => (int)Metal, 6 => Front, 7 => Sides, 8 => Back, 9 => Top, 10 => Belly, 11 => (int)Extra, _ => 0 };
            set
            {
                value = Mathf.Clamp(value, 0, Choices(row) - 1);
                switch (row)
                {
                    case 1: Shape = (Shape)value; break;
                    case 2: Drive = (Drive)value; break;
                    case 3: Weapon = (Weapon)value; break;
                    case 4: Size = value; break;
                    case 5: Metal = (Metal)value; break;
                    case 6: Front = value; break;
                    case 7: Sides = value; break;
                    case 8: Back = value; break;
                    case 9: Top = value; break;
                    case 10: Belly = value; break;
                    case 11: Extra = (Extra)value; break;
                }
            }
        }

        public int Plate(int face) => (Face)face switch { Face.Front => Front, Face.Back => Back, Face.Top => Top, Face.Belly => Belly, _ => Sides };
        public float Millimetres(int steps) => steps * Rules.PlateStep / Rules.Metals[(int)Metal].Density * 1000f;

        public bool Same(in Build o) => Shape == o.Shape && Drive == o.Drive && Weapon == o.Weapon && Size == o.Size && Metal == o.Metal && Front == o.Front && Sides == o.Sides && Back == o.Back && Top == o.Top && Belly == o.Belly && Extra == o.Extra;

        /// <summary>To keep it: every row but the first, as numbers.</summary>
        public string Text() { var s = new string[Rows - 1]; for (int i = 1; i < Rows; i++) s[i - 1] = this[i].ToString(System.Globalization.CultureInfo.InvariantCulture); return string.Join(",", s); }

        /// <summary>False if that isn't one, or not one that may fight.</summary>
        public static bool Read(string text, out Build b)
        {
            b = default;
            var s = (text ?? "").Split(',');
            if (s.Length != Rows - 1) return false;
            for (int i = 1; i < Rows; i++)
            {
                if (!int.TryParse(s[i - 1], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int n) || n >= Choices(i)) return false;
                b[i] = n;
            }
            return b.Legal;
        }

        /// <summary>
        /// What to press next to turn this robot into that one, one part at a time. A favorite is loaded with presses like any other
        /// change, so nothing new has to be sent online. False once they are the same.
        /// </summary>
        public bool Towards(in Build want, out Pad pad)
        {
            pad = default;
            for (int row = 1; row < Rows; row++)
            {
                int by = want[row] - this[row], n = Choices(row);
                if (by == 0) continue;
                bool ends = row == 4 || row >= 6 && row <= 10; // the others go round
                bool up = ends || Mathf.Abs(by) * 2 <= n ? by > 0 : by < 0;
                pad.Row = row + 1; pad.Way = up ? 2 : 1;
                return true;
            }
            return false;
        }

        /// <summary>In two numbers.</summary>
        public void Sync(Tape t)
        {
            int a = (int)Shape | (int)Drive << 4 | (int)Weapon << 8 | Size << 12 | (int)Metal << 14 | (int)Extra << 18, b = Front | Sides << 3 | Back << 6 | Top << 9 | Belly << 12;
            t.Do(ref a); t.Do(ref b);
            if (t.Writing) return;
            this[1] = a & 15; this[2] = a >> 4 & 15; this[3] = a >> 8 & 15; this[4] = a >> 12 & 3; this[5] = a >> 14 & 15; this[11] = a >> 18 & 15;
            this[6] = b & 7; this[7] = b >> 3 & 7; this[8] = b >> 6 & 7; this[9] = b >> 9 & 7; this[10] = b >> 12 & 7;
        }

        // ---- What it weighs

        public float Limit => Drive == Drive.Legs ? Rules.MostWalker : Rules.MostMass;
        public float WeaponMass => Rules.Weapons[(int)Weapon].Mass * Rules.SizeMass[Size];

        public static float Area(Shape shape, int face)
        {
            var s = Rules.Shapes[(int)shape];
            return (Face)face switch
            {
                Face.Front => s.Wide * new Vector2(s.SlopeTop, s.High).magnitude, Face.Back => s.Wide * s.High,
                Face.Top => s.Wide * (s.Long - s.SlopeTop), Face.Belly => s.Wide * s.Long, _ => s.High * (s.Long - s.SlopeTop * 0.5f),
            };
        }

        public float PlateMass(int face) => Area(Shape, face) * Plate(face) * Rules.PlateStep;

        public float Mass
        {
            get
            {
                float m = Rules.Shapes[(int)Shape].Mass + Rules.InsideMass + Rules.Drives[(int)Drive].Mass + WeaponMass + Rules.Extras[(int)Extra].Mass;
                for (int f = 0; f < 6; f++) m += PlateMass(f);
                return m;
            }
        }
        public bool Legal => Mass <= Limit + 0.001f;

        /// <summary>Time's up and it's still too heavy: thinner plates, always the thickest one, then a lighter weapon.</summary>
        public void Slim()
        {
            for (int n = 0; n < 40 && !Legal; n++)
            {
                int most = 6;
                for (int row = 7; row <= 10; row++) if (this[row] > this[most]) most = row;
                if (this[most] > 0) this[most]--;
                else if (Size > 0) Size--;
                else Extra = Extra.None;
            }
        }

        // ---- Ready-made ones

        public static readonly (string Name, Build Build)[] Presets =
        {
            ("Paperweight", Of(Shape.Brick, Drive.FourWheels, Weapon.Disc, 1, Metal.Steel, 4, 3, 3, 3, 2, Extra.Righter)),
            ("Bad Tenant", Of(Shape.Coffin, Drive.TwoWheels, Weapon.Bar, 2, Metal.Titanium, 4, 4, 3, 3, 2, Extra.Righter)),
            ("Spring Cleaning", Of(Shape.Wedge, Drive.SixWheels, Weapon.Flipper, 1, Metal.Titanium, 5, 3, 3, 3, 1, Extra.None)),
            ("Hat Stand", Of(Shape.Pancake, Drive.FourWheels, Weapon.Shell, 1, Metal.Aluminium, 3, 3, 3, 3, 1, Extra.None)),
            ("Second Opinion", Of(Shape.Tub, Drive.Legs, Weapon.Hammer, 2, Metal.Steel, 4, 4, 4, 4, 2, Extra.Mounts)),
            ("Loan Shark", Of(Shape.Wedge, Drive.Tracks, Weapon.Crusher, 0, Metal.Steel, 4, 2, 2, 3, 1, Extra.Righter)),
            ("Warm Welcome", Of(Shape.Brick, Drive.Mecanum, Weapon.Flame, 1, Metal.Titanium, 4, 3, 3, 3, 1, Extra.Forks)),
            ("Open Wide", Of(Shape.Pancake, Drive.FourWheels, Weapon.Drum, 1, Metal.Carbon, 4, 2, 2, 2, 1, Extra.Battery)),
            ("Bread Knife", Of(Shape.Brick, Drive.Hover, Weapon.Saw, 1, Metal.Carbon, 4, 4, 4, 4, 2, Extra.Righter)),
            ("Doorstop", Of(Shape.Wedge, Drive.Magnets, Weapon.Ram, 2, Metal.Steel, 5, 3, 2, 2, 1, Extra.Righter)),
        };

        static Build Of(Shape shape, Drive drive, Weapon weapon, int size, Metal metal, int front, int sides, int back, int top, int belly, Extra extra)
            => new Build { Shape = shape, Drive = drive, Weapon = weapon, Size = size, Metal = metal, Front = front, Sides = sides, Back = back, Top = top, Belly = belly, Extra = extra };

        /// <summary>Which of the ready-made ones this is, or -1.</summary>
        public int Known { get { for (int i = 0; i < Presets.Length; i++) if (Same(Presets[i].Build)) return i; return -1; } }
    }

    /// <summary>
    /// Everything about a robot that follows from how it is built: where its parts are, what it weighs and how that is spread.
    /// Its own space: x to the right, y up, z ahead, and its centre of mass is the origin.
    /// </summary>
    public sealed class Spec
    {
        public readonly Build Build;
        public readonly Rules.ShapeSpec Shape;
        public readonly Rules.DriveSpec Drive;
        public readonly Rules.WeaponSpec Weapon;
        public readonly Rules.MetalSpec Metal;

        public readonly float Mass;
        /// <summary>Moments of inertia about its three axes.</summary>
        public readonly Vector3 Inertia;
        /// <summary>From the centre of mass to the middle of the hull.</summary>
        public readonly Vector3 Middle;
        /// <summary>The hull: six planes, one for each plate, pointing out. A point is inside if it's behind them all.</summary>
        public readonly Vector3[] Normals = new Vector3[6];
        public readonly float[] Offsets = new float[6];
        /// <summary>A corner of each plate and its two sides, for the squares on it.</summary>
        public readonly Vector3[] Corner = new Vector3[6], Across = new Vector3[6], Along = new Vector3[6];
        /// <summary>What touches the floor and the other one: corners and edges, then what sticks out (from Solid on), which only touches.</summary>
        public readonly Vector3[] Points;
        public readonly int Solid;
        public readonly Vector3[] Feet;
        public readonly Vector3[] Parts = new Vector3[5];
        /// <summary>The furthest anything of it is from its middle.</summary>
        public readonly float Reach;

        // The weapon: where it turns, about what, how far it reaches and how heavy it is to turn.
        public readonly Vector3 Hub, Axis;
        public readonly float Radius, HalfWidth, WeaponInertia, Power, WeaponMass;
        /// <summary>What a square of each plate stands, in joules.</summary>
        public readonly float[] Strength = new float[6];
        public readonly float Thrust, TopSpeed;

        public float Half(int axis) => axis == 0 ? Shape.Wide * 0.5f : axis == 1 ? Shape.High * 0.5f : Shape.Long * 0.5f;
        public const float Clearance = 0.03f;

        public Spec(in Build b)
        {
            Build = b;
            Shape = Rules.Shapes[(int)b.Shape]; Drive = Rules.Drives[(int)b.Drive]; Weapon = Rules.Weapons[(int)b.Weapon]; Metal = Rules.Metals[(int)b.Metal];
            float x = Shape.Wide * 0.5f, y = Shape.High * 0.5f, z = Shape.Long * 0.5f, size = Rules.SizeReach[b.Size];
            Mass = b.Mass;
            WeaponMass = b.WeaponMass;
            float volts = b.Extra == Extra.Battery ? 1.33f : 1f;
            Power = Weapon.Power * Mathf.Lerp(1f, Rules.SizeMass[b.Size], 0.6f) * volts;
            Thrust = Drive.Force * (volts > 1f ? 1.15f : 1f); TopSpeed = Drive.Speed * (volts > 1f ? 1.08f : 1f);
            Radius = Weapon.Radius * size; HalfWidth = Weapon.HalfWidth;

            // Where the weapon goes.
            Axis = Vector3.right;
            float turning = WeaponMass * 0.62f; // the rest of it is motor, shaft and frame
            switch (b.Weapon)
            {
                case Sim.Weapon.Disc: Hub = new Vector3(0f, Mathf.Max(0.03f, Radius + 0.03f - Clearance - y), z + 0.10f); WeaponInertia = 0.5f * turning * Radius * Radius; break;
                case Sim.Weapon.Drum: Hub = new Vector3(0f, Mathf.Max(0f, Radius + 0.022f - Clearance - y), z + 0.07f); WeaponInertia = 0.7f * turning * Radius * Radius; break;
                case Sim.Weapon.Bar: Axis = Vector3.up; Hub = new Vector3(0f, -y + 0.125f, z + Radius + 0.03f); WeaponInertia = turning * Radius * Radius / 3f; break;
                case Sim.Weapon.Shell: Axis = Vector3.up; Hub = new Vector3(0f, 0.01f, 0f); Radius = new Vector2(x + 0.10f, z).magnitude * 0.99f * (0.98f + 0.02f * size); WeaponInertia = 0.8f * turning * Radius * Radius; break;
                case Sim.Weapon.Flipper: Hub = new Vector3(0f, y + 0.015f, z + 0.10f - Radius); WeaponInertia = 8f * Radius * Radius / 3f; break;
                case Sim.Weapon.Hammer: Hub = new Vector3(0f, y + 0.05f, -0.10f); WeaponInertia = WeaponMass * 0.36f * Radius * Radius; break;
                case Sim.Weapon.Crusher: Hub = new Vector3(0f, y + 0.06f, z + 0.16f - Radius); WeaponInertia = 3f; break;
                case Sim.Weapon.Saw: Hub = new Vector3(0f, y * 0.4f, z + 0.06f); WeaponInertia = 0.02f; break;
                case Sim.Weapon.Flame: Hub = new Vector3(0f, 0f, z + 0.08f); WeaponInertia = 1f; break;
                default: Hub = new Vector3(0f, -y + 0.07f, z); WeaponInertia = 1f; break;
            }

            // The centre of mass: plates, weapon, wheels and what is inside.
            Vector3 sum = Vector3.zero;
            float all = 0f;
            void Add(float m, Vector3 at) { sum += at * m; all += m; }
            Planes(x, y, z);
            for (int f = 0; f < 6; f++) Add(b.PlateMass(f), Corner[f] + (Across[f] + Along[f]) * 0.5f);
            Add(Shape.Mass + Rules.InsideMass + Rules.Extras[(int)b.Extra].Mass, new Vector3(0f, -y * 0.25f, -Shape.SlopeTop * 0.25f - 0.03f));
            float low = -y - Clearance;
            Add(Drive.Mass, new Vector3(0f, low + Drive.Radius, 0f));
            Add(WeaponMass * 0.65f, Hub + Resting(b.Weapon));
            Add(WeaponMass * 0.35f, new Vector3(0f, 0f, Hub.z > 0f ? 0f : Hub.z)); // its motor and battery are kept well back
            Vector3 com = sum / all;
            com.x = 0f;
            Middle = -com;
            Hub -= com;

            // Spread like a box of that size, with the weapon out at its hub.
            float body = Mass - WeaponMass * 0.65f;
            Vector3 far = Hub + Resting(b.Weapon);
            Vector3 box = new Vector3(4f * (y * y + z * z), 4f * ((x + 0.05f) * (x + 0.05f) + z * z), 4f * ((x + 0.05f) * (x + 0.05f) + y * y)) * (body / 11f); // a little more than solid: the plates are outside
            float w = WeaponMass * 0.65f;
            Inertia = box + new Vector3(far.y * far.y + far.z * far.z, far.x * far.x + far.z * far.z, far.x * far.x + far.y * far.y) * w;
            if (Weapon.Spins) Inertia += new Vector3(1f, 1f, 1f) * (WeaponInertia * 0.5f);

            Planes(x, y, z);
            for (int f = 0; f < 6; f++)
            {
                Corner[f] -= com;
                Offsets[f] = Vector3.Dot(Normals[f], Corner[f]);
                Rules.Grid(f, out int across, out int along);
                // The hull itself is worth a thin sheet, even without a plate on it.
                Strength[f] = Build.Area(b.Shape, f) / (across * along) * (b.Millimetres(b.Plate(f)) * 0.001f * Metal.Toughness + 18000f);
            }

            // What it stands on.
            float wheelX = x + (b.Drive == Sim.Drive.Legs ? 0.14f : 0.045f), wheelY = low + Drive.Radius;
            Feet = new Vector3[Drive.Feet];
            int rows = Drive.Feet / 2;
            for (int i = 0; i < Feet.Length; i++)
            {
                float along = rows == 1 ? -z * 0.30f : Mathf.Lerp(z * 0.70f - Shape.SlopeTop * 0.35f, -z * 0.74f, (i / 2) / (rows - 1f));
                Feet[i] = new Vector3(i % 2 == 0 ? -wheelX : wheelX, wheelY, along) - com;
            }

            Parts[(int)Part.Battery] = new Vector3(0f, -y * 0.3f, -z * 0.45f) - com;
            Parts[(int)Part.Brain] = new Vector3(x * 0.35f, y * 0.3f, -z * 0.1f) - com;
            Parts[(int)Part.MotorLeft] = new Vector3(-x * 0.65f, -y * 0.2f, 0f) - com;
            Parts[(int)Part.MotorRight] = new Vector3(x * 0.65f, -y * 0.2f, 0f) - com;
            Parts[(int)Part.WeaponMotor] = new Vector3(-x * 0.15f, 0f, z * 0.35f - Shape.SlopeTop * 0.2f) - com;

            // Corners and edges of the hull.
            var points = new System.Collections.Generic.List<Vector3>();
            Vector3 P(int i) => new Vector3((i & 1) == 0 ? -x : x, (i & 2) == 0 ? -y : y, (i & 4) == 0 ? -z : (i & 2) == 0 ? z : z - Shape.SlopeTop) - com;
            for (int i = 0; i < 8; i++)
            {
                points.Add(P(i));
                for (int bit = 1; bit < 8; bit <<= 1)
                    if ((i & bit) == 0) for (int k = 1; k < 4; k++) points.Add(Vector3.Lerp(P(i), P(i | bit), k / 4f));
            }
            for (int f = 0; f < 6; f++) points.Add(Corner[f] + (Across[f] + Along[f]) * 0.5f);
            Solid = points.Count;
            Stick(points, b, x, y, z, com);
            Points = points.ToArray();
            foreach (var p in Points) Reach = Mathf.Max(Reach, p.magnitude);
            foreach (var p in Feet) Reach = Mathf.Max(Reach, p.magnitude + Drive.Radius);
            Reach = Mathf.Max(Reach, Hub.magnitude + (b.Weapon == Sim.Weapon.Flame ? 0f : Radius)) + 0.05f;
        }

        void Planes(float x, float y, float z)
        {
            float t = Shape.SlopeTop;
            void Set(Face f, Vector3 corner, Vector3 across, Vector3 along)
            {
                Corner[(int)f] = corner; Across[(int)f] = across; Along[(int)f] = along;
                Normals[(int)f] = Vector3.Cross(along, across).normalized;
            }
            // Each seen from outside: across to the right, along up (or away, for the top).
            Set(Face.Front, new Vector3(x, -y, z), new Vector3(-2f * x, 0f, 0f), new Vector3(0f, 2f * y, -t));
            Set(Face.Back, new Vector3(-x, -y, -z), new Vector3(2f * x, 0f, 0f), new Vector3(0f, 2f * y, 0f));
            Set(Face.Left, new Vector3(-x, -y, z), new Vector3(0f, 0f, -2f * z), new Vector3(0f, 2f * y, 0f));
            Set(Face.Right, new Vector3(x, -y, -z), new Vector3(0f, 0f, 2f * z), new Vector3(0f, 2f * y, 0f));
            Set(Face.Top, new Vector3(-x, y, -z), new Vector3(2f * x, 0f, 0f), new Vector3(0f, 0f, 2f * z - t));
            Set(Face.Belly, new Vector3(-x, -y, z), new Vector3(2f * x, 0f, 0f), new Vector3(0f, 0f, -2f * z));
        }

        /// <summary>Where the heavy end of a weapon is while it does nothing, from its hub.</summary>
        Vector3 Resting(Weapon w) => w switch
        {
            Sim.Weapon.Hammer => new Vector3(0f, 0.10f, -Radius * 0.4f), Sim.Weapon.Flipper => new Vector3(0f, -0.05f, Radius * 0.5f), Sim.Weapon.Crusher => new Vector3(0f, 0.1f, Radius * 0.5f), _ => Vector3.zero,
        };

        /// <summary>What sticks out of the hull and can be stood on or run into.</summary>
        void Stick(System.Collections.Generic.List<Vector3> to, in Build b, float x, float y, float z, Vector3 com)
        {
            float low = -y - Clearance;
            void At(float px, float py, float pz) => to.Add(new Vector3(px, py, pz) - com);
            Vector3 hub = Hub + com;
            switch (b.Weapon)
            {
                case Sim.Weapon.Disc:
                    float r = Radius * 0.78f;
                    At(0f, hub.y + r, hub.z); At(0f, hub.y - Mathf.Min(r, hub.y - low - 0.004f), hub.z); At(0f, hub.y, hub.z + r);
                    break;
                case Sim.Weapon.Drum:
                    for (int s = -1; s <= 1; s += 2) { At(s * HalfWidth, hub.y, hub.z + Radius * 0.75f); At(s * HalfWidth, hub.y + Radius * 0.75f, hub.z); At(s * HalfWidth, hub.y - Radius * 0.75f, hub.z); }
                    break;
                case Sim.Weapon.Bar:
                    At(0f, low + 0.006f, hub.z); At(0f, hub.y + 0.09f, hub.z); At(-0.10f, hub.y, hub.z + 0.05f); At(0.10f, hub.y, hub.z + 0.05f);
                    break;
                case Sim.Weapon.Shell:
                    for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f; for (int s = -1; s <= 1; s += 2) At(Mathf.Sin(a) * Radius * 0.95f, hub.y + s * 0.05f, Mathf.Cos(a) * Radius * 0.95f); }
                    At(0f, y + 0.05f, 0f);
                    break;
                case Sim.Weapon.Flipper:
                    At(-HalfWidth, low + 0.012f, z + 0.10f); At(HalfWidth, low + 0.012f, z + 0.10f); At(0f, low + 0.012f, z + 0.10f);
                    break;
                case Sim.Weapon.Hammer: At(-0.09f, y + 0.12f, -0.10f); At(0.09f, y + 0.12f, -0.10f); break;
                case Sim.Weapon.Crusher: At(-0.13f, low + 0.012f, z + 0.18f); At(0.13f, low + 0.012f, z + 0.18f); At(0f, y + 0.14f, hub.z); break;
                case Sim.Weapon.Saw: At(-0.05f, y * 0.4f, z + 0.10f); At(0.05f, y * 0.4f, z + 0.10f); break;
                case Sim.Weapon.Flame: At(0f, 0f, z + 0.10f); break;
                case Sim.Weapon.Ram: for (int s = -2; s <= 2; s++) At(s * 0.15f, hub.y, z + Radius); break;
            }
            if (b.Extra == Extra.Forks) for (int s = -1; s <= 1; s += 2) { At(s * x * 0.72f, low + 0.008f, z + 0.20f); At(s * x * 0.72f, low + 0.03f, z + 0.10f); }
            if (Drive.Feet == 2 && Weapon.Name != "Spinning bar") { At(-x * 0.5f, low + 0.004f, z * 0.86f - Shape.SlopeTop * 0.1f); At(x * 0.5f, low + 0.004f, z * 0.86f - Shape.SlopeTop * 0.1f); } // skids, in place of front wheels
        }

        /// <summary>How deep inside the hull a point of its own space is (less than 0: outside), and under which plate.</summary>
        public float Depth(Vector3 p, out int face)
        {
            float least = float.MaxValue;
            face = 0;
            for (int f = 0; f < 6; f++)
            {
                float d = Offsets[f] - Vector3.Dot(Normals[f], p);
                if (d < least) { least = d; face = f; }
            }
            return least;
        }

        /// <summary>The square of a plate that is nearest to a point.</summary>
        public int Cell(int face, Vector3 p)
        {
            Rules.Grid(face, out int across, out int along);
            Vector3 q = p - Corner[face];
            int u = Mathf.Clamp((int)(Vector3.Dot(q, Across[face]) / Across[face].sqrMagnitude * across), 0, across - 1), v = Mathf.Clamp((int)(Vector3.Dot(q, Along[face]) / Along[face].sqrMagnitude * along), 0, along - 1);
            return Rules.FirstCell(face) + v * across + u;
        }

        public Vector3 CellAt(int cell)
        {
            int face = FaceOf(cell);
            Rules.Grid(face, out int across, out int along);
            int i = cell - Rules.FirstCell(face);
            return Corner[face] + Across[face] * ((i % across + 0.5f) / across) + Along[face] * ((i / across + 0.5f) / along);
        }
        public static int FaceOf(int cell) => cell < 32 ? cell / 8 : cell < 48 ? 4 : 5;
    }
}
