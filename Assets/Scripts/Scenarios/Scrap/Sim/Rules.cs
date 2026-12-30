using UnityEngine;

namespace Scrap.Sim
{
    public enum Shape { Brick, Wedge, Pancake, Tub, Coffin }
    public enum Drive { TwoWheels, FourWheels, SixWheels, Tracks, Mecanum, Legs, Hover, Magnets }
    public enum Weapon { Disc, Drum, Bar, Shell, Flipper, Hammer, Crusher, Saw, Flame, Ram }
    public enum Metal { Plastic, Aluminium, Titanium, Steel, Carbon }
    public enum Extra { None, Righter, Forks, Battery, Mounts, Extinguisher }
    /// <summary>The six plates of a hull.</summary>
    public enum Face { Front, Back, Left, Right, Top, Belly }
    /// <summary>What is inside, and gets it once a plate has a hole.</summary>
    public enum Part { Battery, Brain, MotorLeft, MotorRight, WeaponMotor }

    /// <summary>Every number to tune: metres, kilograms, seconds, newtons and joules.</summary>
    public static class Rules
    {
        // ---- The clock
        public const float Frame = 1f / 60f;
        /// <summary>How often physics is worked out in a frame.</summary>
        public const int Sub = 4;
        public const float BuildSeconds = 90f, RebuildSeconds = 40f, SetSeconds = 3.4f, FightSeconds = 150f, OverSeconds = 5f;
        /// <summary>How long a robot that can't move is given.</summary>
        public const float CountSeconds = 10f, CountGrace = 1.5f;
        /// <summary>How long one may lie on top of the other before they are taken apart.</summary>
        public const float PinSeconds = 5f;

        // ---- The box
        public const float Half = 6f, Gravity = 9.81f;
        /// <summary>The pit: half as wide as it is, how deep, and how many seconds before the end it opens.</summary>
        public const float PitHalf = 0.95f, PitDeep = 1.6f, PitLeft = 50f, PitOpening = 2f;
        /// <summary>The saws in the floor: where (and mirrored), how often a pair comes up, how long it warns and stays.</summary>
        public static readonly Vector2 SawAt = new Vector2(3.1f, 2.2f);
        public const float SawEvery = 13f, SawWarn = 1.1f, SawUp = 2.4f, SawRadius = 0.24f, SawEnergy = 1700f, SawKick = 210f;
        public const float FloorGrip = 0.35f, WallBounce = 0.15f;

        // ---- Building
        /// <summary>Walkers may be heavier, as in the real thing.</summary>
        public const float MostMass = 110f, MostWalker = 138f;
        public const int MostPlate = 6;
        /// <summary>What a square metre of plate weighs for each step of thickness.</summary>
        public const float PlateStep = 5.5f;
        const float BatteryMass = 9f, BrainMass = 1.5f;
        public const float InsideMass = BatteryMass + BrainMass;

        // ---- Damage
        /// <summary>How much a part inside, the frame, and a wheel can take, in joules.</summary>
        public const float PartHealth = 42000f, FrameHealth = 130000f;
        /// <summary>Of a hit: what shakes everything inside, however good the plate, and what goes into the frame.</summary>
        public const float Shock = 0.020f, ToFrame = 0.22f;
        /// <summary>What of a hit goes into the attacker's own weapon.</summary>
        public const float Recoil = 0.10f;
        /// <summary>What the bolts of a plate stand, in newton seconds for every metre round it.</summary>
        public const float Bolts = 620f;
        public const float FirePower = 1500f, FireSeconds = 9f;

        // ---- Blows: the hits that count. Each costs a good piece of the frame, throws both apart and breaks something.
        /// <summary>How far a spinning weapon has to be wound up (of its top speed) for one, the seconds after it in which it only passes by, and how much of its power is there to wind it up.</summary>
        public const float BlowAt = 0.42f, BlowWait = 2.2f, WindUp = 0.58f;
        /// <summary>What a blow of so many joules takes of the frame. Half the joules: about 0.7 of it.</summary>
        public const float Blow = 0.14f, BlowJoules = 13000f;
        /// <summary>How much of that it is where nothing is left of the plate, and under the thickest.</summary>
        public const float BlowOpen = 1.3f, BlowPlate = 0.8f;
        /// <summary>A hammer's; a flipper's throw itself; the fall after it and a ram's run, for every metre a second, from so many on.</summary>
        public const float BlowHammer = 0.5f, BlowToss = 0.05f, BlowFall = 0.024f, BlowRam = 0.023f, FallFrom = 2.6f, RamFrom = 2.6f, RamWait = 2f;
        /// <summary>Seconds from one swing of a hammer to the next, and from one throw of a flipper.</summary>
        public const float SwingWait = 3.6f, FlipWait = 2.6f;
        /// <summary>What holds on does it every so many seconds of holding on: jaws, saw, flame. And what that takes.</summary>
        public const float JawsEvery = 2f, JawsWait = 5f, SawBites = 2.1f, FlameBites = 2.4f, BlowJaws = 0.09f, BlowSaw = 0.095f, BlowFlame = 0.045f;
        /// <summary>Whatever else wears the frame down is told once it's this much, and not more often than that.</summary>
        public const float TollFrom = 0.02f, TollEvery = 0.6f;

        public struct ShapeSpec { public string Name, Note; public float Wide, Long, High, Mass, SlopeTop, Room; }
        public struct DriveSpec { public string Name, Note; public float Mass, Speed, Force, Grip, Radius, Health; public int Feet; public bool Strafes; }
        public struct WeaponSpec { public string Name, Note, Use; public float Mass, Radius, HalfWidth, Rate, Power, Health; public int Teeth; public bool Spins; }
        public struct MetalSpec { public string Name, Note; public float Density, Toughness, Cut, Burn, Brittle; }
        public struct ExtraSpec { public string Name, Note; public float Mass; }

        /// <summary>SlopeTop: how far back from the nose the top begins. Room: how well what's inside is kept apart from a hit.</summary>
        public static readonly ShapeSpec[] Shapes =
        {
            new ShapeSpec { Name = "Brick", Note = "Square, drives on its back too", Wide = 0.78f, Long = 0.82f, High = 0.24f, Mass = 15f, SlopeTop = 0.02f, Room = 1f },
            new ShapeSpec { Name = "Wedge", Note = "Gets under them", Wide = 0.80f, Long = 0.94f, High = 0.28f, Mass = 15f, SlopeTop = 0.46f, Room = 0.9f },
            new ShapeSpec { Name = "Pancake", Note = "Low, either way up is fine", Wide = 0.84f, Long = 0.80f, High = 0.15f, Mass = 13f, SlopeTop = 0.10f, Room = 0.75f },
            new ShapeSpec { Name = "Tub", Note = "Roomy: shrugs off shocks", Wide = 0.72f, Long = 0.80f, High = 0.38f, Mass = 16f, SlopeTop = 0.10f, Room = 1.4f },
            new ShapeSpec { Name = "Coffin", Note = "Long and hard to tip over", Wide = 0.60f, Long = 1.12f, High = 0.20f, Mass = 15f, SlopeTop = 0.16f, Room = 1f },
        };

        public static readonly DriveSpec[] Drives =
        {
            new DriveSpec { Name = "Two wheels", Note = "Light, turns on the spot", Mass = 11f, Speed = 6.6f, Force = 1500f, Grip = 0.95f, Radius = 0.145f, Health = 12000f, Feet = 2 },
            new DriveSpec { Name = "Four wheels", Note = "Good at everything", Mass = 16f, Speed = 6.2f, Force = 1700f, Grip = 0.95f, Radius = 0.14f, Health = 11200f, Feet = 4 },
            new DriveSpec { Name = "Six wheels", Note = "Lose a few, keep going", Mass = 21f, Speed = 5.6f, Force = 1850f, Grip = 1.0f, Radius = 0.115f, Health = 11200f, Feet = 6 },
            new DriveSpec { Name = "Tracks", Note = "Slow, pushes anything", Mass = 26f, Speed = 4.2f, Force = 2600f, Grip = 1.35f, Radius = 0.10f, Health = 33600f, Feet = 6 },
            new DriveSpec { Name = "Mecanum", Note = "Slides sideways", Mass = 20f, Speed = 5.0f, Force = 1700f, Grip = 0.85f, Radius = 0.14f, Health = 9600f, Feet = 4, Strafes = true },
            new DriveSpec { Name = "Legs", Note = "Slow, any way, 28 kg extra", Mass = 30f, Speed = 3.5f, Force = 2400f, Grip = 1.25f, Radius = 0.05f, Health = 24000f, Feet = 6, Strafes = true },
            new DriveSpec { Name = "Hover", Note = "Fast, no grip at all", Mass = 15f, Speed = 7.6f, Force = 760f, Grip = 0.02f, Radius = 0.04f, Health = 13600f, Feet = 4, Strafes = true },
            new DriveSpec { Name = "Magnets", Note = "Sticks to the steel floor", Mass = 23f, Speed = 5.0f, Force = 2300f, Grip = 0.95f, Radius = 0.105f, Health = 11200f, Feet = 4 },
        };
        /// <summary>How hard the magnets pull at the floor, all of them together.</summary>
        public const float Magnet = 950f;

        /// <summary>Rate: top speed in radians a second. Power: watts (Spins), else newton metres, or watts of cutting, squeezing or heat.</summary>
        public static readonly WeaponSpec[] Weapons =
        {
            new WeaponSpec { Name = "Vertical disc", Note = "Throws them in the air", Use = "Spin on and off", Mass = 19f, Radius = 0.25f, HalfWidth = 0.025f, Rate = 270f, Power = 6200f, Health = 46000f, Teeth = 2, Spins = true },
            new WeaponSpec { Name = "Drum", Note = "Small, quick, hard to break", Use = "Spin on and off", Mass = 21f, Radius = 0.115f, HalfWidth = 0.23f, Rate = 435f, Power = 2100f, Health = 60000f, Teeth = 2, Spins = true },
            new WeaponSpec { Name = "Spinning bar", Note = "Long reach, terrible hits", Use = "Spin on and off", Mass = 25f, Radius = 0.40f, HalfWidth = 0.022f, Rate = 190f, Power = 10000f, Health = 56000f, Teeth = 2, Spins = true },
            new WeaponSpec { Name = "Full shell", Note = "All of you is the weapon", Use = "Spin on and off", Mass = 33f, Radius = 0.60f, HalfWidth = 0.05f, Rate = 95f, Power = 7200f, Health = 62000f, Teeth = 3, Spins = true },
            new WeaponSpec { Name = "Flipper", Note = "Twelve or so great throws", Use = "Fire", Mass = 21f, Radius = 0.62f, HalfWidth = 0.27f, Rate = 0f, Power = 4600f, Health = 45000f },
            new WeaponSpec { Name = "Hammer", Note = "Through the roof", Use = "Swing", Mass = 18f, Radius = 0.72f, HalfWidth = 0.05f, Rate = 0f, Power = 3600f, Health = 52000f },
            new WeaponSpec { Name = "Crusher", Note = "Grabs hold and squeezes", Use = "Hold to bite", Mass = 27f, Radius = 0.52f, HalfWidth = 0.05f, Rate = 0f, Power = 4000f, Health = 55000f },
            new WeaponSpec { Name = "Saw arm", Note = "Cuts for as long as it touches", Use = "Hold to cut", Mass = 16f, Radius = 0.17f, HalfWidth = 0.02f, Rate = 300f, Power = 8200f, Health = 34000f, Teeth = 24 },
            new WeaponSpec { Name = "Flamethrower", Note = "Cooks what is inside", Use = "Hold to burn", Mass = 12f, Radius = 1.5f, HalfWidth = 0.05f, Rate = 0f, Power = 5800f, Health = 34000f },
            new WeaponSpec { Name = "Ram", Note = "No moving parts, all speed", Use = "Just drive", Mass = 13f, Radius = 0.18f, HalfWidth = 0.30f, Rate = 0f, Power = 11f, Health = 90000f },
        };
        public static readonly string[] Sizes = { "Light", "Medium", "Heavy" };
        public static readonly float[] SizeMass = { 0.72f, 1f, 1.36f }, SizeReach = { 0.88f, 1f, 1.1f };

        /// <summary>Toughness: joules it takes to tear out a cubic metre. Cut, Burn: how a saw and fire like it. Brittle: what a hard hit does on top.</summary>
        public static readonly MetalSpec[] Metals =
        {
            new MetalSpec { Name = "Plastic", Note = "Bends, hates saws and fire", Density = 950f, Toughness = 13.5e6f, Cut = 1.5f, Burn = 2.4f, Brittle = 0f },
            new MetalSpec { Name = "Aluminium", Note = "Thick for its weight", Density = 2700f, Toughness = 33e6f, Cut = 1.15f, Burn = 0.8f, Brittle = 0f },
            new MetalSpec { Name = "Titanium", Note = "Tough, throws white sparks", Density = 4430f, Toughness = 56e6f, Cut = 0.7f, Burn = 0.4f, Brittle = 0.05f },
            new MetalSpec { Name = "Hard steel", Note = "Laughs at saws, can crack", Density = 7850f, Toughness = 98e6f, Cut = 0.4f, Burn = 0.3f, Brittle = 0.22f },
            new MetalSpec { Name = "Carbon fibre", Note = "Strongest until it shatters", Density = 1550f, Toughness = 25e6f, Cut = 1.3f, Burn = 1.6f, Brittle = 0.5f },
        };

        public static readonly ExtraSpec[] Extras =
        {
            new ExtraSpec { Name = "Nothing", Note = "Saves the weight", Mass = 0f },
            new ExtraSpec { Name = "Self-righter", Note = "Kicks you back on your feet", Mass = 5f },
            new ExtraSpec { Name = "Forks", Note = "Slide under and lift them", Mass = 4f },
            new ExtraSpec { Name = "Big battery", Note = "A third more power", Mass = 7f },
            new ExtraSpec { Name = "Rubber mounts", Note = "Half the shock inside", Mass = 3f },
            new ExtraSpec { Name = "Extinguisher", Note = "Puts out every fire", Mass = 2.5f },
        };

        /// <summary>How many squares a plate is damaged in.</summary>
        public static void Grid(int face, out int across, out int along) { across = 4; along = face >= (int)Face.Top ? 4 : 2; }
        public const int Cells = 4 * 8 + 2 * 16;
        public static int FirstCell(int face) => face <= 4 ? face * 8 : 48;
    }
}
