using System.Collections.Generic;
using UnityEngine;

namespace Buzz.Sim
{
    /// <summary>What the course through the house goes through, in this order.</summary>
    public enum Area { Presents, Tunnel, Rug, Couch, Clock, Heights, Mantel, Dollhouse, Crossing, Wall, Cupboard, Climb, Counter, Table, Gingerbread, Vent, Duct, Tree }

    /// <summary>
    /// The house on Christmas night. x goes from the living room (0 to 50) to the kitchen (54 to 90), z from the couch to the windows
    /// (0 to 40). What moves in it is in Things.cs.
    /// </summary>
    public sealed class House : Map
    {
        /// <summary>x, y, z, how far one may stray from the line there, and where that is.</summary>
        static readonly float[] knots =
        {
            // Along the toy railway, between the presents, and through its mountain
            35.0f, 2.00f, 20.0f, 5, 0,   30.0f, 1.90f, 20.0f, 5, 0,   25.4f, 1.90f, 20.0f, 4, 1,   21.0f, 1.90f, 20.0f, 3, 1,   17.0f, 1.80f, 19.8f, 5, 2,
            // Over the rug and in under the couch
            13.2f, 1.40f, 18.4f, 6, 2,   10.9f, 1.00f, 15.4f, 5, 2,   10.9f, 0.84f, 11.6f, 4, 3,   13.4f, 0.82f, 8.0f, 4, 3,   18.0f, 0.82f, 6.9f, 4, 3,   23.0f, 0.84f, 7.3f, 4, 3,   27.4f, 1.00f, 8.6f, 5, 3,
            // Round the pendulum, up through the works and out through the clock's face
            31.4f, 1.60f, 10.6f, 6, 4,   35.0f, 2.70f, 10.2f, 5, 4,   37.0f, 4.30f, 7.4f, 4, 4,   37.45f, 6.90f, 4.5f, 3, 4,   36.9f, 9.70f, 2.2f, 3, 4,   35.3f, 12.30f, 2.1f, 3, 4,   34.95f, 15.00f, 3.1f, 3, 4,
            35.9f, 17.85f, 4.7f, 3, 4,   36.0f, 18.80f, 7.2f, 4, 5,
            // High over the couch to the mantelpiece
            34.9f, 20.40f, 9.8f, 8, 5,   31.0f, 20.20f, 13.2f, 9, 5,   24.6f, 19.00f, 14.4f, 9, 5,   16.0f, 16.80f, 12.8f, 9, 5,   8.6f, 14.90f, 10.9f, 8, 5,   3.9f, 13.80f, 12.6f, 6, 6,   2.2f, 13.40f, 17.0f, 4, 6,
            2.05f, 13.35f, 22.4f, 4, 6,   2.7f, 13.10f, 27.6f, 6, 6,
            // In through the dollhouse's gable window, down its stairs and out of the front door
            5.2f, 12.20f, 32.4f, 6, 7,   9.4f, 10.90f, 35.3f, 4, 7,   13.0f, 10.30f, 35.5f, 3, 7,   16.6f, 8.40f, 35.4f, 3, 7,   20.4f, 7.60f, 35.2f, 4, 7,
            // Across the room, to the hole the plumber left
            24.6f, 7.80f, 32.6f, 8, 8,   27.4f, 8.00f, 26.6f, 9, 8,   31.0f, 7.80f, 19.0f, 9, 8,   36.0f, 6.90f, 11.4f, 8, 8,   42.0f, 5.60f, 7.0f, 8, 8,   47.4f, 4.80f, 7.8f, 6, 8,
            // Inside the wall
            50.8f, 4.50f, 11.2f, 4, 9,   52.0f, 4.90f, 15.6f, 3, 9,   52.0f, 6.80f, 21.4f, 3, 9,   52.0f, 5.30f, 26.8f, 3, 9,   52.2f, 3.90f, 31.2f, 3, 9,
            // Out under the kitchen sink
            54.1f, 3.60f, 35.0f, 4, 10,   57.8f, 3.70f, 37.2f, 4, 10,   61.6f, 4.00f, 36.4f, 4, 10,   64.0f, 4.70f, 33.2f, 5, 10,
            // Up, and along the worktop
            67.0f, 6.60f, 30.2f, 8, 11,   71.0f, 9.00f, 30.2f, 8, 11,   74.8f, 11.30f, 33.2f, 7, 11,   78.6f, 11.95f, 36.2f, 5, 12,   83.2f, 11.75f, 36.3f, 5, 12,   86.7f, 11.00f, 33.0f, 5, 12,   87.2f, 10.40f, 27.6f, 5, 12,
            87.2f, 10.50f, 21.4f, 5, 12,   85.6f, 10.60f, 15.6f, 6, 12,
            // Down to the table, and in at the gingerbread house's front door
            81.8f, 9.90f, 11.2f, 7, 13,   77.4f, 9.15f, 9.6f, 5, 14,   73.0f, 9.10f, 9.5f, 3, 14,   68.8f, 9.60f, 9.6f, 4, 14,
            // Up into the ceiling
            64.6f, 12.20f, 10.0f, 8, 15,   61.4f, 16.40f, 11.8f, 8, 15,   60.4f, 20.80f, 15.0f, 7, 15,   60.4f, 24.60f, 18.6f, 4, 15,
            60.4f, 26.75f, 23.0f, 3, 16,   58.6f, 27.00f, 27.6f, 3, 16,   54.4f, 27.00f, 30.6f, 3, 16,   49.0f, 26.25f, 31.2f, 3, 16,   43.0f, 27.00f, 31.2f, 3, 16,   38.0f, 26.70f, 31.0f, 3, 16,
            // And round the tree, all the way down
            34.9f, 25.10f, 31.2f, 5, 17,   33.2f, 22.30f, 32.3f, 5, 17,   34.3f, 18.90f, 34.1f, 4, 17,   37.4f, 15.70f, 34.6f, 4, 17,   40.4f, 12.70f, 32.9f, 4, 17,   42.4f, 9.80f, 29.6f, 5, 17,   43.6f, 6.80f, 26.0f, 6, 17,
            42.8f, 4.00f, 22.4f, 6, 17,   39.4f, 2.30f, 20.2f, 6, 17,
        };

        static readonly (int area, float into, float right, float up)[] hung =
        {
            ((int)Area.Tunnel, 4.5f, 0f, 0.35f), ((int)Area.Couch, 9f, 0.5f, -0.1f), ((int)Area.Clock, 15.5f, 0.1f, 0f), ((int)Area.Heights, 26f, 0f, -1.4f), ((int)Area.Mantel, 11.5f, -0.35f, -0.35f),
            ((int)Area.Dollhouse, 10.6f, 0f, 0.1f), ((int)Area.Crossing, 24f, 0f, 1.5f), ((int)Area.Wall, 11f, 0f, 0f), ((int)Area.Cupboard, 6.2f, 0f, 0f), ((int)Area.Counter, 14f, 0f, 0f), ((int)Area.Gingerbread, 4.4f, 0f, 0f),
            ((int)Area.Vent, 12f, 1.4f, 0f), ((int)Area.Duct, 20f, 0f, 0f), ((int)Area.Tree, 13f, 0.7f, 0f), ((int)Area.Tree, 26f, 0.6f, 0f),
        };

        public static readonly Course Way = new Course(knots, hung);

        static readonly Place[] places =
        {
            new Place("Presents", "UNDER THE TREE", "mind the train"), new Place("Tunnel", "MOUNT PAPER", "one tunnel, two of you"), new Place("Rug", null, null, Dust.Fluff), new Place("Couch", "UNDER THE COUCH", "the cat is awake", Dust.Fluff),
            new Place("Clock", "THE CLOCK", "round the pendulum, up through the works", Dust.Sparks), new Place("Heights", null, null), new Place("Mantel", "THE MANTELPIECE", "candles are hot"),
            new Place("Dollhouse", "THE DOLLHOUSE", "in at the attic, out at the front door", Dust.Wood), new Place("Crossing", null, null), new Place("Wall", "INSIDE THE WALL", "mind the wires", Dust.Wood), new Place("Cupboard", "UNDER THE SINK", "something leaks"),
            new Place("Climb", null, null), new Place("Counter", "THE WORKTOP", "toast, and coffee", Dust.Sparks), new Place("Table", null, null, Dust.Crumbs), new Place("Gingerbread", "GINGERBREAD HOUSE", "don't eat the walls", Dust.Crumbs),
            new Place("Vent", null, null, Dust.Fluff), new Place("Duct", "THE AIR DUCT", "mind the fan", Dust.Sparks), new Place("Tree", "THE TREE", "all the way down", Dust.Needles),
        };

        public House() : base("THE HOUSE", "", Way, places, Things.Paws, new Mover[0]) { }

        public override void Near(Vector3 p, float t, in Cat cat, List<Thing> list) => Things.Near(p, t, cat, list);

        public override bool Thick(Vector3 p, float s)
        {
            const float x = 36f, z = 31f, top = 22.4f;
            if (p.y < 2.6f || p.y > top) return false;
            float r = 0.46f * (top - p.y);
            r = Mathf.Min(r, 7.4f);
            if ((p.x - x) * (p.x - x) + (p.z - z) * (p.z - z) > r * r) return false;
            return (p - Way.At(s)).sqrMagnitude > 1.25f * 1.25f; // a tunnel is cut through it for them
        }
    }
}
