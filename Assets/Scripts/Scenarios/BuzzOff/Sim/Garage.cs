using System;
using UnityEngine;

namespace Buzz.Sim
{
    /// <summary>
    /// Dad's garage, late on a Saturday. x goes from the drive (less than 0) through the garage's door to the shelves (110), z from the wall
    /// with the bicycle (0) to the workbench (62). Models: Art/BuzzOff/garage.py, which reads the course from here; what moves must fit it.
    /// </summary>
    public sealed class Garage : Map
    {
        enum Area { Bench, Shelves, Tyres, Front, Engine, Cabin, Boot, Door, Drive, Back, Under, Side, Loft, Rafters, Down }

        /// <summary>x, y, z, how far one may stray from the line there, and where that is.</summary>
        static readonly float[] knots =
        {
            // Along the workbench
            24.0f, 11.60f, 55.2f, 5, 0,   30.0f, 11.00f, 56.0f, 5, 0,   36.0f, 10.90f, 56.3f, 4, 0,   42.0f, 10.90f, 56.1f, 5, 0,   48.0f, 11.00f, 55.7f, 5, 0,   54.0f, 11.00f, 55.9f, 5, 0,   60.0f, 11.00f, 56.3f, 4, 0,   66.0f, 11.00f, 56.3f, 5, 0,   72.0f, 11.10f, 55.9f, 5, 0,   78.0f, 11.30f, 55.5f, 5, 0,   84.0f, 11.20f, 55.4f, 6, 1,
            90.0f, 10.40f, 55.0f, 6, 1,   95.6f, 8.40f, 53.2f, 6, 1,   99.6f, 5.90f, 49.8f, 5, 1,
            // Through the winter tyres
            101.2f, 3.60f, 45.4f, 3, 2,   101.4f, 3.30f, 40.8f, 3, 2,   100.4f, 3.50f, 36.4f, 4, 3,   96.8f, 4.90f, 32.8f, 6, 3,   91.6f, 6.00f, 31.2f, 6, 3,   85.6f, 6.60f, 31.0f, 5, 3,   80.0f, 6.70f, 31.0f, 4, 4,
            // In where the radiator was, out of the bonnet, and right through the car
            75.0f, 6.90f, 31.0f, 3, 4,   70.4f, 8.60f, 31.0f, 4, 4,   66.0f, 10.90f, 31.0f, 4, 4,   61.8f, 12.20f, 30.9f, 4, 5,   57.2f, 12.10f, 30.8f, 4, 5,   52.0f, 11.60f, 30.9f, 4, 5,   46.0f, 11.40f, 31.0f, 4, 5,   40.0f, 11.20f, 31.0f, 4, 6,   34.0f, 10.60f, 31.0f, 4, 6,
            // Under the door, round on the drive, and in again
            28.0f, 9.00f, 31.0f, 6, 6,   21.0f, 7.30f, 31.0f, 7, 7,   13.0f, 6.00f, 31.0f, 7, 7,   5.0f, 5.20f, 31.0f, 6, 7,   -3.0f, 5.00f, 30.4f, 6, 8,   -9.8f, 5.40f, 27.6f, 7, 8,   -13.8f, 5.60f, 22.0f, 7, 8,   -13.2f, 5.20f, 16.0f, 7, 8,   -8.4f, 4.50f, 12.0f, 7, 8,   -1.0f, 4.00f, 10.8f, 6, 9,
            6.0f, 3.50f, 11.4f, 6, 9,   13.0f, 2.80f, 14.6f, 6, 9,   19.0f, 2.20f, 19.8f, 6, 9,   24.2f, 1.85f, 24.8f, 5, 9,
            // Under the car
            30.0f, 1.75f, 28.8f, 4, 10,   36.0f, 1.70f, 30.7f, 3, 10,   42.0f, 1.70f, 31.0f, 3, 10,   48.0f, 1.75f, 30.4f, 4, 10,   53.2f, 1.70f, 27.8f, 4, 10,   57.4f, 1.75f, 23.6f, 4, 11,   62.2f, 2.90f, 19.8f, 6, 11,   68.4f, 6.20f, 18.6f, 7, 11,   75.4f, 9.20f, 18.8f, 7, 11,
            // Up, and back between the rafters
            82.0f, 12.20f, 18.4f, 7, 12,   87.2f, 15.00f, 15.4f, 6, 12,   87.8f, 17.40f, 10.4f, 6, 12,   83.4f, 19.00f, 6.9f, 5, 12,   77.0f, 19.70f, 6.3f, 5, 13,   70.0f, 20.00f, 6.4f, 5, 13,   63.0f, 20.20f, 6.8f, 5, 13,   56.0f, 20.20f, 7.0f, 5, 13,   49.0f, 20.00f, 7.0f, 5, 13,   42.0f, 19.80f, 7.0f, 5, 13,   35.0f, 19.60f, 7.4f, 5, 13,
            28.0f, 19.20f, 8.6f, 6, 13,   21.6f, 18.80f, 12.0f, 7, 13,   17.4f, 18.40f, 17.6f, 7, 14,   15.8f, 17.90f, 24.0f, 7, 14,   15.4f, 17.00f, 31.0f, 7, 14,   15.6f, 15.60f, 38.0f, 7, 14,   16.4f, 13.90f, 45.0f, 7, 14,   19.2f, 12.50f, 50.8f, 6, 14,
        };

        static readonly (int area, float into, float right, float up)[] hung =
        {
            ((int)Area.Bench, 16f, 0f, 0.2f), ((int)Area.Bench, 48f, 0.5f, 0f), ((int)Area.Shelves, 12f, 0f, 0f), ((int)Area.Tyres, 6f, 0f, 0f), ((int)Area.Front, 12f, 0f, 0f), ((int)Area.Engine, 11f, 0f, 0f), ((int)Area.Cabin, 11f, 0f, 0f), ((int)Area.Boot, 14f, 0f, 0f),
            ((int)Area.Drive, 14f, 0f, 0f), ((int)Area.Back, 12f, 0f, 0f), ((int)Area.Under, 11f, 0f, 0f), ((int)Area.Side, 9f, 0f, 0f), ((int)Area.Loft, 8f, 0f, 0f), ((int)Area.Rafters, 17f, 0f, 0.2f), ((int)Area.Rafters, 38f, 0f, 0f), ((int)Area.Down, 17f, 0f, 0f),
        };

        static readonly Place[] places =
        {
            new Place("Bench", "THE WORKBENCH", "he left everything running", Dust.Wood), new Place("Shelves", null, null, Dust.Earth), new Place("Tyres", "WINTER TYRES", "through all five", Dust.Plain), new Place("Front", null, null),
            new Place("Engine", "UNDER THE BONNET", "mind the fan", Dust.Sparks), new Place("Cabin", "THE FAMILY CAR", "windscreen's on order", Dust.Fluff), new Place("Boot", null, null, Dust.Fluff), new Place("Door", "THE GARAGE DOOR", "up, down, up, down"),
            new Place("Drive", null, null, Dust.Leaves), new Place("Back", null, null), new Place("Under", "UNDER THE CAR", "it drips", Dust.Sparks), new Place("Side", null, null), new Place("Loft", null, null, Dust.Wood),
            new Place("Rafters", "THE RAFTERS", "something up here hits back", Dust.Wood), new Place("Down", null, null, Dust.Wood),
        };

        /// <summary>A boxing glove on a spring, in a box on the wall.</summary>
        static readonly Reach glove = new Reach
        {
            Shoulder = new Vector3(56.0f, 20.0f, 0.9f), Rest = new Vector3(56.0f, 20.0f, 1.9f),
            Ready = new Vector3(56.0f, 20.0f, 1.5f), Aside = new Vector3(0.1f, 0f, 0f), End = new Vector3(56.0f, 20.1f, 7.6f), Beyond = new Vector3(0.5f, 0f, 0f),
            Bulge = new Vector3(0f, 0.3f, 0f), Big = 0.85f, Arm = 0.28f, Sees = 6.8f, S = 0f,
        };

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Thing Rod(Vector3 a, Vector3 b, float r) => new Thing { A = a, B = b, Half = new Vector3(r, 0f, 0f) };
        static Thing Box(Vector3 at, float x, float y, float z) => new Thing { Is = Thing.Shape.Box, A = at, X = Vector3.right, Y = Vector3.up, Z = Vector3.forward, Half = new Vector3(x, y, z) };
        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        // ---- The bench: a saw that comes down, and a drill

        const float SawEvery = 2.7f, SawBig = 2.1f, DrillEvery = 2.1f;
        static float Saw(float t) { float k = Mathf.Repeat(t / SawEvery, 1f); return Mathf.Lerp(16.2f, 11.4f, Smooth(k / 0.16f) * Smooth((0.46f - k) / 0.16f)); }
        static float Drill(float t) { float k = Mathf.Repeat(t / DrillEvery + 0.4f, 1f); return Mathf.Lerp(14.6f, 11.1f, Smooth(k / 0.2f) * Smooth((0.55f - k) / 0.15f)); }

        // ---- The car

        static readonly Vector3 fan = V(74.0f, 7.0f, 31.0f), mirror = V(57.2f, 15.1f, 30.8f);
        const float FanTurn = 126f, Blade = 2.7f, DripEvery = 0.9f, DripFrom = 2.75f, DripFall = 26f;

        static Thing[] Blades()
        {
            var all = new Thing[5];
            for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0f, 0f, i * 90f); all[i] = new Thing { Is = Thing.Shape.Box, A = q * V(0f, 1.6f, 0f), X = q * Vector3.right, Y = q * Vector3.up, Z = Vector3.forward, Half = V(0.42f, 1.1f, 0.10f) }; }
            all[4] = Rod(V(0f, 0f, -0.3f), V(0f, 0f, 0.3f), 0.5f);
            return all;
        }

        static Mover Oil(float x, float z, float phase) => new Mover
        {
            Kind = Kind.Drip, Reach = 0.4f, Solid = new[] { Rod(V(0f, 0f, 0f), V(0f, 0.05f, 0f), 0.10f) },
            At = t => { float k = Mathf.Repeat(t / DripEvery + phase, 1f) * DripEvery; return V(x, Mathf.Max(-0.3f, DripFrom - DripFall * k * k * 0.5f), z); },
        };

        /// <summary>How high the door's lower edge is.</summary>
        static float Door(float t) => 8.2f + 6.4f * Mathf.Sin(t * 0.95f);

        static readonly Mover[] movers =
        {
            new Mover { Kind = Kind.Saw, Model = "Saw", Reach = 7f, Shade = 1.2f, At = t => V(36.0f, Saw(t), 56.3f), Solid = new[] { new Thing { Is = Thing.Shape.Disc, A = Vector3.zero, Z = Vector3.right, Half = V(SawBig, 0f, 0.07f) }, Box(V(0f, 1.3f, 0.2f), 0.45f, 1.25f, 2.3f) } },
            new Mover { Kind = Kind.Press, Model = "Drill", Reach = 5f, At = t => V(60.0f, Drill(t), 56.3f), Solid = new[] { Rod(V(0f, 0.2f, 0f), V(0f, 1.6f, 0f), 0.16f), Rod(V(0f, 2.2f, 0f), V(0f, 5f, 0f), 0.55f) } },
            new Mover { Kind = Kind.Fan, Model = "CarFan", Reach = Blade + 0.3f, At = _ => fan, Turn = t => Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(0f, 0f, t * FanTurn), Solid = Blades() },
            new Mover { Kind = Kind.Dice, Model = "Dice", Reach = 5f, At = _ => mirror, Turn = t => Quaternion.Euler(16f * Mathf.Sin(t * 2.2f), 0f, 9f * Mathf.Sin(t * 1.5f + 1f)), Solid = new[] { Box(V(0f, -2.9f, 0.55f), 0.42f, 0.42f, 0.42f), Box(V(0f, -3.5f, -0.45f), 0.42f, 0.42f, 0.42f) } },
            // In its rails outside the wall
            new Mover { Kind = Kind.Door, Model = "Door", Reach = 40f, At = t => V(-0.9f, Door(t), 23f), Solid = new[] { Box(V(0f, 9f, 0f), 0.35f, 9f, 18.4f) } },
            Oil(39.4f, 30.8f, 0f), Oil(39.4f, 30.8f, 0.5f), Oil(45.6f, 30.9f, 0.3f), Oil(45.6f, 30.9f, 0.8f), Oil(50.6f, 29.3f, 0.6f),
            // It rolls about on its own under there
            new Mover { Kind = Kind.Creeper, Model = "Creeper", Reach = 4f, Shade = 1.4f, At = t => V(31.0f, 0f, 29.0f + 5.6f * Mathf.Sin(t * 0.8f)), Solid = new[] { Box(V(0f, 0.75f, 0f), 1.9f, 0.42f, 1.5f), Rod(V(0f, 1.3f, 0f), V(0f, 1.75f, 0f), 0.75f) } },
            new Mover { Kind = Kind.Hook, Model = "Hook", Reach = 11f, At = _ => V(72.0f, 28.6f, 6.4f), Turn = t => Quaternion.Euler(24f * Mathf.Sin(t * 1.25f), 0f, 0f), Solid = new[] { Rod(Vector3.zero, V(0f, -7.4f, 0f), 0.12f), Rod(V(0f, -7.4f, 0f), V(0f, -8.8f, 0f), 0.62f), Rod(V(0f, -9.0f, 0f), V(0f, -10.2f, 0f), 0.4f) } },
            new Mover { Kind = Kind.Hook, Model = "Lamp", Reach = 12f, At = _ => V(38.0f, 29.0f, 7.0f), Turn = t => Quaternion.Euler(20f * Mathf.Sin(t * 1.5f + 1f), 0f, 0f), Solid = new[] { Rod(Vector3.zero, V(0f, -8f, 0f), 0.09f), new Thing { Is = Thing.Shape.Disc, A = V(0f, -8.9f, 0f), Z = Vector3.up, Half = V(1.45f, 0f, 0.55f) } } },
        };

        static Course Way() { var way = new Course(knots, hung); glove.S = way.Near(V(56f, 20.2f, 7f), way.Start((int)Area.Rafters) + 20f, 8f); return way; }

        public Garage() : base("THE GARAGE", "Garage", Way(), places, glove, movers) { }
    }
}
