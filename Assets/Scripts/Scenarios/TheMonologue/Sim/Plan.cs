using Foresight;
using UnityEngine;

namespace Lair.Sim
{
    public enum Trap { Henchmen, Sharks, Laser, Trapdoor, Press }

    /// <summary>The lair as the rules see it, in metres. Art/TheMonologue/base.py has the same numbers: change both.</summary>
    public static class Plan
    {
        public const int Floors = 5, PerFloor = 3, Traps = Floors * PerFloor;
        public const float Pitch = 5f, High = 4.3f, Back = 4.2f, Front = -1.5f;
        /// <summary>How far out the tubes stand, and where the hero climbs out of the water.</summary>
        public const float Tube = 13.7f, Start = -13.2f;
        public const float Hatch = 2.4f, Sharks = 4.4f, Reach = 3.5f, Press = 2.1f;
        public const float Button = 10.3f, Villain = 12.6f, VillainZ = 1.62f, Stage = 0.6f;
        public const float HighBeam = 1.25f, LowBeam = 0.42f;

        public static readonly string[] Names = { "Dock", "Canteen", "Laboratory", "Engine Room", "Control Room" };
        // What stands where on each floor, from the left.
        static readonly string[] rows = { "HSL", "PHT", "LTP", "TLP", "HLT" };
        static readonly float[] slots = { -7f, 0f, 7f };

        public static Trap Kind(int trap)
        {
            switch (rows[trap / PerFloor][trap % PerFloor])
            {
                case 'H': return Trap.Henchmen;
                case 'S': return Trap.Sharks;
                case 'L': return Trap.Laser;
                case 'T': return Trap.Trapdoor;
                default: return Trap.Press;
            }
        }

        /// <summary>The middle of a trap. The last one is in front of the stage.</summary>
        public static float At(int trap) => trap == Traps - 1 ? 5.6f : slots[trap % PerFloor];

        /// <summary>Which way the hero has to go on a floor: 1 for right.</summary>
        public static int Way(int floor) => floor % 2 == 0 ? 1 : -1;

        /// <summary>How far there is still to run, from here to the button.</summary>
        public static float Left(int floor, float x)
        {
            float here = floor == Floors - 1 ? Button - x : Tube - x * Way(floor);
            return here + Mathf.Max(0, Floors - 2 - floor) * Tube * 2f + (floor < Floors - 1 ? Tube + Button : 0f);
        }
    }

    /// <summary>What a player holds down. Hit: the button went down since the last step.</summary>
    public struct Pad
    {
        public Vector2 Move;
        public bool Act, Hit;

        /// <summary>What counts even if it was only pressed for a moment: Hit.</summary>
        public const long Taps = 1;

        /// <summary>In 18 bits.</summary>
        public long Pack()
        {
            var p = Press.Packing();
            Do(ref p);
            return p.All;
        }
        public static Pad Unpack(long all)
        {
            var p = Press.Unpacking(all);
            var pad = new Pad();
            pad.Do(ref p);
            return pad;
        }
        void Do(ref Press p) { p.Do(ref Hit); p.Do(ref Act); p.Do(ref Move, 8); }

        public void Sync(Tape t)
        {
            int all = (Act ? 1 : 0) | (Hit ? 2 : 0);
            t.Do(ref all); t.Do(ref Move);
            Act = (all & 1) != 0; Hit = (all & 2) != 0;
        }
    }
}
