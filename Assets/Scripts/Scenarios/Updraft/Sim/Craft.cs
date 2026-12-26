using UnityEngine;

namespace Fold.Sim
{
    /// <summary>A flat piece of the plane that the air pushes on.</summary>
    public struct Plate
    {
        /// <summary>
        /// From the point the plane balances on: a quarter of the way along the piece, where its lift is while the air follows it,
        /// and the way it has to go from there to its middle, where it is once the air no longer does.
        /// </summary>
        public Vector3 At;
        public float Chord, Area;
        /// <summary>Square to it, towards the side that lifts.</summary>
        public Vector3 Up;
        /// <summary>The bent back edge of it, in radians: up is more than 0.</summary>
        public float Flap;
        public bool Wing;
    }

    /// <summary>
    /// A design as the air sees it: a real sheet of A4, in metres and kilograms. Nothing in here says how well a plane flies.
    /// That comes from where its weight is and what the air does to each of its plates (see Flight.cs).
    /// x: to the right, y: up, z: ahead.
    /// </summary>
    public sealed class Craft
    {
        public const float SheetArea = 0.0624f;

        public readonly Design Design;
        public readonly Plate[] Plates;
        /// <summary>Its weight, how hard it is to turn about each axis, and how far behind the tip of the nose it balances.</summary>
        public readonly float Mass, Balance;
        public readonly Vector3 Inertia;
        public readonly float Span, Root, Tip, Sweep, Keel, Aspect, Area;
        /// <summary>Lift for every radian, what lift costs in drag, drag by itself, and the angle at which the air lets go, in radians.</summary>
        public readonly float Lift, Cost, Drag, Stall;
        /// <summary>How far ahead of the wings' lift the weight is, for the length of a wing. Below 0 the nose won't stay down.</summary>
        public readonly float Margin;

        const int Strips = 3;

        public Craft(Design d)
        {
            Design = d;
            float w = d.Wide, nose = d.Heavy;
            // The more paper is folded into the nose, the less is left for the wings.
            float left = 1f - 0.20f * nose;
            Span = Mathf.Lerp(0.118f, 0.226f, w);
            Root = Mathf.Lerp(0.285f, 0.150f, w) * left;
            Tip = Mathf.Lerp(0.030f, 0.105f, w) * left;
            // How far the front edge runs back on its way out: the wings of a dart are one long point.
            Sweep = Mathf.Lerp(0.245f, 0.030f, w) * left;
            Keel = Mathf.Lerp(0.034f, 0.026f, w);
            Area = Span * (Root + Tip) * 0.5f;
            Aspect = Span * Span / Area;
            float fin = d.FinTall, wide = Aspect * (1f + 1.5f * fin / Span); // fins keep the air from slipping round the tips

            float sheet = d.Paper == 0 ? 0.045f : d.Paper == 1 ? 0.080f : 0.150f;
            Mass = sheet * SheetArea;

            Lift = 2f * Mathf.PI * wide / (2f + Mathf.Sqrt(4f + wide * wide));
            Cost = 1f / (Mathf.PI * 0.82f * wide);
            // Skin, folds that stand up, the keel and the fins. Tissue is never quite smooth.
            Drag = 0.021f + 0.010f * nose + 0.55f * fin * Mathf.Max(Tip, 0.05f) * 2f / Area * 0.05f + (d.Paper == 0 ? 0.004f : d.Paper == 2 ? -0.001f : 0f);
            Stall = Mathf.Lerp(24f, 12.5f, Mathf.InverseLerp(0.7f, 2f, Aspect)) * Mathf.Deg2Rad;

            // Where the weight is: the wings and the keel by their size, and the folds in the nose.
            float folded = 0.10f + 0.40f * nose, sheets = 1f - folded;
            float middle = 0f, sum = 0f;
            const int slices = 12;
            for (int i = 0; i < slices; i++)
            {
                float k = (i + 0.5f) / slices, c = Mathf.Lerp(Root, Tip, k);
                middle += c * (Sweep * k + c * 0.5f); sum += c;
            }
            middle = Mathf.Lerp(middle / sum, Root * 0.52f, 0.25f);
            float front = Mathf.Lerp(0.10f, -0.22f, w) * Root; // a glider's nose sticks out in front of its wings
            Balance = sheets * middle + folded * front;

            float tilt = d.WingTilt * Mathf.Deg2Rad, half = Span * 0.5f;
            var plates = new System.Collections.Generic.List<Plate>();
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < Strips; i++)
                {
                    float k = (i + 0.5f) / Strips, c = Mathf.Lerp(Root, Tip, k), y = half * k, wideOf = half / Strips;
                    plates.Add(new Plate
                    {
                        At = new Vector3(side * y * Mathf.Cos(tilt), y * Mathf.Sin(tilt) + Keel * 0.35f, Balance - (Sweep * k + c * 0.25f)),
                        Chord = c, Area = c * wideOf, Up = new Vector3(-side * Mathf.Sin(tilt), Mathf.Cos(tilt), 0f), Wing = true,
                        Flap = d.FlapAngle * Mathf.Deg2Rad * (i < 2 ? 1f : 0.4f),
                    });
                }
            // The keel is deepest at the back, so it works like the feathers of an arrow.
            plates.Add(new Plate { At = new Vector3(0f, -Keel * 0.15f, Balance - Root * Mathf.Lerp(0.46f, 0.80f, w)), Chord = Root * 0.75f, Area = Root * Keel * 0.62f, Up = Vector3.right });
            if (fin > 0f)
                for (int side = -1; side <= 1; side += 2)
                {
                    float c = Mathf.Max(Tip, 0.05f) * 0.9f;
                    plates.Add(new Plate { At = new Vector3(side * half * Mathf.Cos(tilt), half * Mathf.Sin(tilt) + Keel * 0.35f + fin * 0.5f, Balance - (Sweep + Tip * Mathf.Lerp(0.55f, 0.95f, w))), Chord = c, Area = c * fin, Up = Vector3.right });
                }
            Plates = plates.ToArray();

            float lifts = 0f, wings = 0f;
            foreach (var p in plates) if (p.Wing) { lifts += p.At.z * p.Area; wings += p.Area; }
            Margin = -lifts / wings / (Area / Span);

            // How hard it is to turn, with the air that has to turn along with it.
            float air = Rules.AirWeight * Mathf.PI * 0.25f * Area * (Area / Span) * 0.5f;
            float along = Root * Root * (0.055f + 0.02f * nose), across = Span * Span * 0.060f;
            Inertia = new Vector3(Mass * (along + Keel * Keel * 0.1f) + air * Root * Root * 0.04f, Mass * (along + across), Mass * (across + Keel * Keel * 0.1f) + air * Span * Span * 0.05f);
        }
    }
}
