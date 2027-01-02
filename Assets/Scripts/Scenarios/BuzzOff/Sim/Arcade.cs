using System;
using UnityEngine;

namespace Buzz.Sim
{
    /// <summary>
    /// The arcade after closing time. x goes from the pinball table (0) to the prizes (110), z from the wall behind the cabinets (0) to the
    /// skee-ball lanes (62). Models: Art/BuzzOff/arcade.py, which reads the course from here; what moves must fit it.
    /// </summary>
    public sealed class Arcade : Map
    {
        enum Area { Aisle, Skee, Target, Prizes, Claw, Moles, Corner, Behind, Inside, Floor, Hockey, Turn, Hoops, Dance, Pinball, Exit }

        /// <summary>x, y, z, how far one may stray from the line there, and where that is.</summary>
        static readonly float[] knots =
        {
            // Low over the carpet, and up the lane
            31.0f, 2.40f, 54.2f, 6, 0,   37.0f, 2.00f, 54.6f, 6, 0,   43.0f, 3.20f, 54.6f, 6, 0,   49.0f, 5.50f, 54.2f, 6, 0,   55.0f, 6.80f, 54.0f, 5, 1,   61.0f, 6.90f, 54.0f, 4, 1,   67.0f, 6.95f, 54.0f, 4, 1,   73.0f, 7.10f, 54.0f, 4, 1,   78.6f, 8.00f, 54.0f, 4, 1,
            // Through the fifty, and out behind
            83.6f, 10.60f, 54.0f, 4, 2,   88.0f, 13.20f, 54.0f, 3, 2,   91.6f, 14.40f, 53.8f, 3, 2,   96.2f, 14.60f, 52.4f, 4, 2,   100.4f, 14.40f, 49.0f, 5, 3,
            // Along the prizes
            103.0f, 14.00f, 44.0f, 5, 3,   103.8f, 13.60f, 38.4f, 5, 3,   104.0f, 13.80f, 32.6f, 5, 3,   103.0f, 14.40f, 26.6f, 5, 3,   100.2f, 14.70f, 21.0f, 5, 4,
            // Through the claw machine, and over the moles
            96.0f, 14.50f, 17.0f, 4, 4,   91.0f, 14.00f, 15.0f, 5, 4,   85.4f, 13.20f, 14.5f, 4, 4,   80.6f, 11.20f, 14.6f, 5, 5,   76.0f, 9.70f, 14.4f, 5, 5,   71.6f, 9.20f, 12.6f, 6, 5,
            // Behind the cabinets, where the cables are
            68.4f, 8.00f, 8.8f, 5, 6,   65.0f, 6.40f, 5.2f, 5, 6,   60.4f, 5.20f, 3.4f, 4, 7,   55.0f, 4.80f, 3.0f, 4, 7,   49.0f, 5.20f, 3.0f, 4, 7,   43.0f, 5.80f, 3.0f, 4, 7,   37.4f, 5.60f, 3.1f, 4, 7,
            // In at the back of the big one, and out where its screen was
            32.6f, 5.60f, 4.4f, 4, 8,   29.0f, 6.60f, 7.2f, 4, 8,   27.2f, 8.60f, 11.0f, 4, 8,   27.2f, 10.60f, 15.0f, 4, 8,   29.4f, 11.40f, 19.0f, 6, 9,   33.6f, 10.80f, 22.4f, 6, 9,
            // Over the hockey table
            39.0f, 9.40f, 24.0f, 5, 10,   45.0f, 8.80f, 24.4f, 5, 10,   51.0f, 8.75f, 24.4f, 5, 10,   57.0f, 8.85f, 24.4f, 5, 10,   63.0f, 9.40f, 24.4f, 6, 10,   68.6f, 10.40f, 26.0f, 7, 11,   72.0f, 11.20f, 30.2f, 7, 11,   71.4f, 11.70f, 35.2f, 7, 11,   67.0f, 11.90f, 38.6f, 6, 11,
            // Under the baskets
            61.4f, 11.80f, 39.8f, 5, 12,   55.6f, 11.70f, 40.0f, 5, 12,   49.8f, 11.70f, 40.0f, 5, 12,   44.0f, 11.60f, 39.6f, 5, 12,   38.4f, 11.60f, 37.8f, 6, 13,   33.2f, 11.80f, 34.6f, 6, 13,   28.2f, 12.20f, 31.0f, 6, 13,
            // Round the bumpers, and down past the coin machine
            22.8f, 12.10f, 28.6f, 5, 13,   17.2f, 11.20f, 28.8f, 5, 14,   13.2f, 10.60f, 32.2f, 4, 14,   12.0f, 10.90f, 37.0f, 4, 14,   12.6f, 11.90f, 41.4f, 4, 14,   15.2f, 13.40f, 45.4f, 4, 14,   19.8f, 12.20f, 48.6f, 6, 15,   25.4f, 6.60f, 52.0f, 6, 15,
        };

        static readonly (int area, float into, float right, float up)[] hung =
        {
            ((int)Area.Aisle, 12f, 0f, 0f), ((int)Area.Skee, 10f, 0.7f, 0.4f), ((int)Area.Target, 6f, 0f, 0f), ((int)Area.Prizes, 10f, 0.5f, 0f), ((int)Area.Prizes, 21f, -0.4f, 0f), ((int)Area.Claw, 11f, 0f, 0.2f),
            ((int)Area.Moles, 6f, 0f, 0.6f), ((int)Area.Corner, 3f, 0f, 0f), ((int)Area.Behind, 15f, 0f, 0f), ((int)Area.Inside, 7f, 0f, 0f), ((int)Area.Hockey, 11f, 0.6f, 0.3f), ((int)Area.Turn, 9f, 0f, 0f),
            ((int)Area.Hoops, 9f, 0f, -0.3f), ((int)Area.Dance, 9f, 0f, 0f), ((int)Area.Pinball, 15f, 0f, 0f), ((int)Area.Exit, 4f, 0f, 0f),
        };

        static readonly Place[] places =
        {
            new Place("Aisle", "AFTER CLOSING", "somebody left it all on"), new Place("Skee", "SKEE-BALL", "the balls come back", Dust.Wood), new Place("Target", "FIFTY POINTS", "right through the hole", Dust.Wood),
            new Place("Prizes", "THE PRIZES", "nobody ever won the big one", Dust.Fluff), new Place("Claw", "THE CLAW MACHINE", "it only ever grips when it matters", Dust.Fluff), new Place("Moles", "WHACK-A-MOLE", "now it's their turn"),
            new Place("Corner", null, null), new Place("Behind", "BEHIND THE CABINETS", "mind the fan", Dust.Fluff), new Place("Inside", "OUT OF ORDER", "in at the back, out by the screen", Dust.Sparks), new Place("Floor", null, null),
            new Place("Hockey", "AIR HOCKEY", "follow the puck"), new Place("Turn", null, null), new Place("Hoops", "HOT SHOTS", "it's raining basketballs"), new Place("Dance", null, null), new Place("Pinball", "PINBALL", "don't tilt", Dust.Sparks), new Place("Exit", null, null),
        };

        /// <summary>The claw. It hangs from its own ceiling, and comes down.</summary>
        static readonly Reach claw = new Reach
        {
            Shoulder = new Vector3(91.0f, 21.4f, 15.2f), Rest = new Vector3(91.0f, 18.6f, 15.2f),
            Ready = new Vector3(91.0f, 18.4f, 15.2f), Aside = new Vector3(0f, 0f, 0.9f), End = new Vector3(91.0f, 13.7f, 15.1f), Beyond = new Vector3(0f, 0f, 0.25f),
            Bulge = new Vector3(0f, 0f, 0f), Big = 0.62f, Arm = 0.12f, Sees = 6.8f, S = 0f,
        };

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Thing Rod(Vector3 a, Vector3 b, float r) => new Thing { A = a, B = b, Half = new Vector3(r, 0f, 0f) };
        static Thing Box(Vector3 at, float x, float y, float z) => new Thing { Is = Thing.Shape.Box, A = at, X = Vector3.right, Y = Vector3.up, Z = Vector3.forward, Half = new Vector3(x, y, z) };
        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        /// <summary>There and back again, 0 to 1 to 0, at an even pace.</summary>
        static float Pong(float t) { t = Mathf.Repeat(t, 2f); return t < 1f ? t : 2f - t; }

        // ---- Skee-ball: from the foot of the ramp back to whoever would be throwing

        const float LaneFrom = 80.5f, LaneTo = 53.4f, LaneEvery = 4.6f, SkeeBall = 0.52f;
        static Mover Rolling(float z, float phase)
        {
            float X(float t) => Mathf.Lerp(LaneFrom, LaneTo, Mathf.Repeat(t / LaneEvery + phase, 1f));
            return new Mover
            {
                Kind = Kind.Ball, Model = "SkeeBall", Reach = 0.6f, Shade = 0.4f, Solid = new[] { Rod(V(-0.01f, 0f, 0f), V(0.01f, 0f, 0f), SkeeBall) },
                // The lane rises a little towards the ramp
                At = t => { float x = X(t); return V(x, 5.05f + (x - 53f) * 0.018f + SkeeBall, z); },
                Turn = t => Quaternion.Euler(0f, 0f, -X(t) / SkeeBall * Mathf.Rad2Deg),
            };
        }

        // ---- Moles

        const float MoleEvery = 2.6f;
        static Mover Mole(float x, float z, float phase)
        {
            float Up(float t) { float k = Mathf.Repeat(t / MoleEvery + phase, 1f); return Smooth(k / 0.09f) * Smooth((0.52f - k) / 0.12f); }
            return new Mover
            {
                Kind = Kind.Mole, Model = "Mole", Reach = 2.6f, At = t => V(x, 5.1f + 2.75f * Up(t), z), Turn = t => Quaternion.Euler(0f, 90f + 14f * Mathf.Sin(t * 3f + phase * 20f), 0f),
                Solid = new[] { Rod(V(0f, 0.2f, 0f), V(0f, 1.55f, 0f), 0.72f) },
            };
        }

        // ---- The fan behind the cabinets

        static readonly Vector3 fan = V(46.0f, 5.5f, 3.0f);
        const float FanTurn = 118f, Blade = 2.05f;

        // ---- Hockey: two that play by themselves

        const float RinkWest = 41.4f, RinkEast = 62.6f, RinkSouth = 20.6f, RinkNorth = 28.2f, RinkTop = 8.0f;
        static Vector3 Puck(float t) => V(Mathf.Lerp(RinkWest + 1.9f, RinkEast - 1.9f, Pong(t * 0.62f)), RinkTop, Mathf.Lerp(RinkSouth + 0.7f, RinkNorth - 0.7f, Pong(t * 0.62f * 1.37f + 0.3f)));
        static Mover Mallet(bool west) => new Mover
        {
            Kind = Kind.Puck, Model = west ? "MalletRed" : "MalletBlue", Reach = 1.4f, Shade = 0.5f, Solid = new[] { new Thing { Is = Thing.Shape.Disc, A = V(0f, 0.28f, 0f), Z = Vector3.up, Half = V(0.85f, 0f, 0.28f) }, Rod(V(0f, 0.3f, 0f), V(0f, 1.0f, 0f), 0.3f) },
            // Where the puck is going to be, more or less
            At = t => { var p = Puck(t + 0.12f); float near = Mathf.Clamp01(1f - Mathf.Abs(p.x - (west ? RinkWest : RinkEast)) / 9f); return V((west ? RinkWest + 1.0f : RinkEast - 1.0f), RinkTop, Mathf.Lerp((RinkSouth + RinkNorth) / 2f, p.z, 0.3f + 0.7f * near)); },
        };

        // ---- Baskets: up from the front, in, and back down the slope

        const float ShotEvery = 3.1f, BallBig = 0.95f;
        static Mover Shot(float x, float phase)
        {
            Vector3 At(float t)
            {
                float k = Mathf.Repeat(t / ShotEvery + phase, 1f) * ShotEvery;
                if (k < 1.05f) { float a = k / 1.05f; return V(x, Mathf.Lerp(7.4f, 17.4f, a) + 4f * 4.2f * a * (1f - a), Mathf.Lerp(33.6f, 41.6f, a)); }      // thrown
                if (k < 1.62f) { float a = (k - 1.05f) / 0.57f; return V(x, Mathf.Lerp(17.4f, 9.55f, 0.55f * a + 0.45f * a * a), Mathf.Lerp(41.6f, 41.0f, a)); } // through, and down
                { float a = Mathf.Clamp01((k - 1.62f) / 1.48f), z = Mathf.Lerp(41.0f, 33.6f, 0.4f * a + 0.6f * a * a); return V(x, 7.4f + (z - 33.6f) * 0.29f + 1.1f * Mathf.Abs(Mathf.Sin(a * 3f * Mathf.PI)) * (1f - a) * (1f - a), z); } // and hops down the slope
            }
            return new Mover { Kind = Kind.Basket, Model = "Basketball", Reach = 1.1f, Shade = 0.8f, At = At, Turn = t => Quaternion.Euler(-At(t).z * 60f, 20f, 0f), Solid = new[] { Rod(V(-0.01f, 0f, 0f), V(0.01f, 0f, 0f), BallBig) } };
        }

        // ---- Pinball: the table rises towards the north, 0.16 for every one

        const float Slope = 0.16f, TableTop = 8.0f, TableFrom = 25.0f;
        static float Table(float z) => TableTop + (z - TableFrom) * Slope;
        static readonly Mover steel = new Mover
        {
            Kind = Kind.Steel, Model = "Steel", Reach = 0.7f, Shade = 0.4f, Solid = new[] { Rod(V(-0.01f, 0f, 0f), V(0.01f, 0f, 0f), 0.5f) },
            At = Steel, Turn = t => { var p = Steel(t); return Quaternion.Euler(p.z / 0.5f * Mathf.Rad2Deg, 0f, -p.x / 0.5f * Mathf.Rad2Deg); },
        };
        // From bumper to bumper; the sharp corners are where it hits one
        static Vector3 Steel(float t) { float x = Mathf.Lerp(8.2f, 16.6f, Pong(t * 0.9f + 0.2f)), z = Mathf.Lerp(28.4f, 44.0f, Pong(t * 0.37f)); return V(x, Table(z) + 0.5f + 0.6f * Mathf.Abs(Mathf.Sin(t * 0.9f * Mathf.PI)), z); }
        static Mover Flipper(float x, bool left) => new Mover
        {
            Kind = Kind.Flipper, Model = "Flipper", Reach = 3.2f, At = _ => V(x, Table(27.0f) + 0.15f, 27.0f), Solid = new[] { Rod(V(0f, 0.35f, 0f), V(2.5f, 0.35f, 0f), 0.32f) },
            Turn = t => { float k = Mathf.Repeat(t / 1.35f + (left ? 0f : 0.5f), 1f), up = Smooth(k / 0.06f) * Smooth((0.34f - k) / 0.14f), a = Mathf.Lerp(24f, -30f, up); return Quaternion.Euler(-9.1f, 0f, 0f) * Quaternion.Euler(0f, left ? a : 180f - a, 0f); },
        };

        static readonly Mover[] movers =
        {
            Rolling(53.1f, 0f), Rolling(55.0f, 0.36f), Rolling(53.8f, 0.7f),
            Mole(79.6f, 16.6f, 0f), Mole(79.6f, 12.8f, 0.45f), Mole(76.0f, 14.6f, 0.75f), Mole(72.6f, 16.4f, 0.25f), Mole(72.6f, 12.4f, 0.6f),
            new Mover { Kind = Kind.Fan, Model = "Blades", Reach = Blade + 0.3f, At = _ => fan, Turn = t => Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(0f, 0f, t * FanTurn), Solid = Blades() },
            new Mover { Kind = Kind.Puck, Model = "Puck", Reach = 1f, Shade = 0.5f, At = Puck, Solid = new[] { new Thing { Is = Thing.Shape.Disc, A = V(0f, 0.16f, 0f), Z = Vector3.up, Half = V(0.8f, 0f, 0.14f) } } }, Mallet(true), Mallet(false),
            Shot(59.0f, 0f), Shot(55.4f, 0.4f), Shot(49.6f, 0.75f), Shot(46.0f, 0.2f),
            steel, Flipper(9.0f, true), Flipper(16.0f, false),
        };

        static Thing[] Blades()
        {
            var all = new Thing[4];
            for (int i = 0; i < 3; i++) { var q = Quaternion.Euler(0f, 0f, i * 120f); all[i] = new Thing { Is = Thing.Shape.Box, A = q * V(0f, 1.2f, 0f), X = q * Vector3.right, Y = q * Vector3.up, Z = Vector3.forward, Half = V(0.42f, 0.85f, 0.10f) }; }
            all[3] = Rod(V(0f, 0f, -0.25f), V(0f, 0f, 0.25f), 0.34f);
            return all;
        }

        static Course Way() { var way = new Course(knots, hung); claw.S = way.Near(V(91f, 14f, 15f), way.Start((int)Area.Claw) + 10f, 8f); return way; }

        public Arcade() : base("THE ARCADE", "Arcade", Way(), places, claw, movers) { }
    }
}
