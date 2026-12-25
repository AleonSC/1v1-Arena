using UnityEngine;

namespace Fold.Sim
{
    public enum Paper : byte { Tissue, Notebook, Card }

    /// <summary>What can be changed about a plane, in the order the rows are in.</summary>
    public enum Knob : byte { Paper, Wings, Nose, Flaps, Tilt, Fins }

    /// <summary>One player's plane: six settings, each a whole number, so that it is the same on every machine.</summary>
    public struct Design
    {
        public const int Knobs = 6;
        public int Paper, Wings, Nose, Flaps, Tilt, Fins;

        /// <summary>How many steps a setting has: it goes from 0 to one less.</summary>
        public static int Steps(int knob) => knob == 0 ? 3 : knob == 5 ? 5 : 9;

        /// <summary>What everybody starts with: a plane as folded in a hurry. It doesn't fly well.</summary>
        public static Design First => new Design { Paper = 1, Wings = 4, Nose = 2, Flaps = 4, Tilt = 3, Fins = 0 };

        public int this[int knob]
        {
            get => knob switch { 0 => Paper, 1 => Wings, 2 => Nose, 3 => Flaps, 4 => Tilt, _ => Fins };
            set
            {
                value = Mathf.Clamp(value, 0, Steps(knob) - 1);
                switch (knob)
                {
                    case 0: Paper = value; break;
                    case 1: Wings = value; break;
                    case 2: Nose = value; break;
                    case 3: Flaps = value; break;
                    case 4: Tilt = value; break;
                    default: Fins = value; break;
                }
            }
        }

        public bool Same(in Design o) => Paper == o.Paper && Wings == o.Wings && Nose == o.Nose && Flaps == o.Flaps && Tilt == o.Tilt && Fins == o.Fins;

        // What the settings come to, on a real sheet.
        /// <summary>0: a dart. 1: a glider.</summary>
        public float Wide => Wings / 8f;
        /// <summary>How much of the paper is folded into the nose, 0 to 1.</summary>
        public float Heavy => Nose / 8f;
        /// <summary>The back edge of the wings, in degrees: more than 0 is bent up.</summary>
        public float FlapAngle => (Flaps - 1) * 2.5f;
        /// <summary>How far the wings point up from level, in degrees.</summary>
        public float WingTilt => (Tilt - 1) * 5f;
        /// <summary>How tall the bent-up tips of the wings are, in metres.</summary>
        public float FinTall => Fins * 0.008f;
    }
}
