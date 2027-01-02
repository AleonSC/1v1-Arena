using System;
using UnityEngine;

namespace Buzz.Sim
{
    /// <summary>
    /// The garden on a summer afternoon. x goes from the washing line (0) to the greenhouse (110), z from the fence (0) to the back of the
    /// house (62). Models: Art/BuzzOff/garden.py, which reads the course from here; what moves must fit it.
    /// </summary>
    public sealed class Garden : Map
    {
        enum Area { Patio, Pipe, Herbs, Greenhouse, Roof, Beds, Tree, Crown, Swing, Lawn, Grill, Washing, Pond, Log, Meadow, Mill, Table }

        /// <summary>x, y, z, how far one may stray from the line there, and where that is.</summary>
        static readonly float[] knots =
        {
            // Along the terrace, and through the pipe the plumber left
            33.0f, 1.90f, 57.2f, 6, 0,   38.0f, 1.55f, 56.4f, 5, 0,   42.4f, 1.46f, 55.7f, 4, 0,   46.0f, 1.45f, 55.3f, 3, 1,   51.0f, 1.45f, 55.0f, 3, 1,   56.0f, 1.55f, 54.6f, 4, 2,
            62.0f, 2.30f, 53.6f, 6, 2,   68.0f, 3.50f, 52.2f, 7, 2,   74.0f, 4.30f, 51.2f, 7, 2,   79.0f, 4.45f, 51.0f, 5, 2,
            // In at the greenhouse's door, and out of the window in its roof
            83.5f, 4.50f, 51.0f, 4, 3,   89.0f, 5.00f, 51.7f, 5, 3,   95.0f, 6.60f, 52.8f, 5, 3,   99.8f, 9.20f, 51.2f, 5, 3,   100.2f, 12.20f, 47.8f, 4, 3,   97.0f, 15.40f, 45.4f, 3, 3,   93.2f, 17.90f, 42.0f, 5, 4,
            91.2f, 18.20f, 37.6f, 7, 4,   92.4f, 15.60f, 33.2f, 7, 4,   95.6f, 11.40f, 30.2f, 6, 5,   99.4f, 7.40f, 27.4f, 5, 5,
            // Between the vegetables
            101.4f, 4.50f, 23.0f, 5, 5,   98.4f, 2.90f, 18.7f, 4, 5,   91.0f, 2.40f, 17.6f, 4, 5,   85.0f, 2.40f, 17.6f, 4, 5,   79.6f, 2.60f, 18.0f, 4, 5,   74.8f, 3.30f, 17.0f, 6, 6,
            // Up round the apple tree
            69.0f, 4.80f, 15.4f, 6, 6,   62.0f, 6.90f, 13.4f, 6, 6,   55.4f, 9.40f, 15.8f, 6, 6,   53.6f, 12.20f, 21.4f, 5, 6,   57.4f, 15.00f, 26.2f, 5, 6,   63.4f, 17.60f, 25.4f, 5, 7,   66.4f, 19.60f, 20.0f, 5, 7,
            63.0f, 21.00f, 15.0f, 5, 7,   57.0f, 20.80f, 14.4f, 5, 7,   51.2f, 18.80f, 17.8f, 5, 7,   47.6f, 15.20f, 23.2f, 5, 8,   46.6f, 11.50f, 28.6f, 4, 8,
            // Through the tyre, and low over the lawn
            47.0f, 8.40f, 33.5f, 3, 8,   48.0f, 5.40f, 38.6f, 5, 8,   47.2f, 2.60f, 43.2f, 6, 9,   43.8f, 1.65f, 46.2f, 6, 9,   38.4f, 1.60f, 46.2f, 6, 9,   32.0f, 1.70f, 44.8f, 6, 9,   26.0f, 2.60f, 43.4f, 7, 9,
            // Over the hot grill, and through the washing
            20.4f, 7.60f, 44.4f, 6, 10,   15.2f, 9.90f, 45.4f, 4, 10,   10.4f, 10.40f, 43.0f, 5, 10,   7.7f, 10.80f, 37.2f, 4, 11,   8.5f, 11.00f, 31.0f, 4, 11,   7.7f, 10.40f, 25.0f, 4, 11,   9.6f, 7.60f, 19.2f, 6, 11,
            // Over the pond, under the little bridge, and through the log
            13.0f, 3.60f, 14.0f, 6, 12,   17.8f, 1.40f, 11.4f, 5, 12,   23.0f, 1.00f, 10.6f, 4, 12,   28.5f, 1.20f, 10.9f, 4, 12,   33.0f, 1.45f, 11.6f, 4, 13,   37.0f, 1.55f, 12.1f, 3, 13,   41.0f, 1.60f, 12.6f, 3, 13,   45.0f, 1.75f, 13.6f, 4, 14,
            48.6f, 2.60f, 16.4f, 6, 14,   48.8f, 3.90f, 20.8f, 6, 14,   45.4f, 5.60f, 24.6f, 7, 14,   40.2f, 7.20f, 27.0f, 7, 14,
            // Past the windmill's sails, over the table, and down again
            34.8f, 8.40f, 29.6f, 5, 15,   30.6f, 8.90f, 34.8f, 6, 15,   27.6f, 9.10f, 41.0f, 7, 15,   25.0f, 9.10f, 47.0f, 6, 16,   23.6f, 8.80f, 52.6f, 5, 16,   24.2f, 7.20f, 56.8f, 5, 16,   27.6f, 4.20f, 58.6f, 5, 16,
        };

        static readonly (int area, float into, float right, float up)[] hung =
        {
            ((int)Area.Pipe, 7f, 0f, 0.3f), ((int)Area.Herbs, 14f, 0.8f, 0f), ((int)Area.Greenhouse, 15f, 0f, 0.2f), ((int)Area.Greenhouse, 27f, 0f, 0f), ((int)Area.Beds, 9f, 0f, 0f), ((int)Area.Beds, 26f, 0f, 0f),
            ((int)Area.Tree, 25f, 0.8f, 0f), ((int)Area.Crown, 12f, -0.6f, 0f), ((int)Area.Swing, 12f, 0f, 0f), ((int)Area.Lawn, 18f, -1f, 1.2f), ((int)Area.Grill, 9.5f, 0f, 0.2f), ((int)Area.Washing, 6f, 0f, 0f),
            ((int)Area.Pond, 13f, 0f, 0f), ((int)Area.Log, 6f, 0f, 0f), ((int)Area.Mill, 1f, 0f, 0f), ((int)Area.Table, 9f, 0f, 0f),
        };

        static readonly Place[] places =
        {
            new Place("Patio", "THE TERRACE", "mind the flower pots", Dust.Earth), new Place("Pipe", "THE DRAINPIPE", "one pipe, two of you"), new Place("Herbs", null, null, Dust.Leaves),
            new Place("Greenhouse", "THE GREENHOUSE", "in at the door, out by the roof", Dust.Leaves), new Place("Roof", null, null, Dust.Leaves), new Place("Beds", "THE VEGETABLES", "mind the bees", Dust.Leaves),
            new Place("Tree", "THE APPLE TREE", "round it, all the way up", Dust.Wood), new Place("Crown", null, null, Dust.Leaves), new Place("Swing", "THE TYRE SWING", "through the middle", Dust.Plain),
            new Place("Lawn", "THE LAWN", "it is being mown. And watered", Dust.Leaves), new Place("Grill", "THE BARBECUE", "don't get cooked", Dust.Sparks), new Place("Washing", "THE WASHING LINE", "dodge the trousers", Dust.Fluff),
            new Place("Pond", "THE POND", "somebody down there is hungry", Dust.Leaves), new Place("Log", "THE HOLLOW LOG", null, Dust.Wood), new Place("Meadow", null, null, Dust.Leaves), new Place("Mill", "THE WINDMILL", "count the sails", Dust.Wood),
            new Place("Table", "LUNCH", "over the lemonade", Dust.Crumbs),
        };

        /// <summary>The frog on its stone: out comes its tongue.</summary>
        static readonly Reach frog = new Reach
        {
            Shoulder = new Vector3(20.4f, 1.25f, 15.0f), Rest = new Vector3(20.4f, 1.2f, 14.75f),
            Ready = new Vector3(20.4f, 1.2f, 14.7f), End = new Vector3(20.6f, 0.9f, 9.2f), Aside = new Vector3(0.12f, 0f, 0f), Beyond = new Vector3(0.9f, 0f, 0f),
            Bulge = new Vector3(0f, 0.5f, 0f), Big = 0.36f, Arm = 0.1f, Sees = 6.6f, S = 0f,
        };

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Thing Box(Vector3 at, float x, float y, float z) => new Thing { Is = Thing.Shape.Box, A = at, X = Vector3.right, Y = Vector3.up, Z = Vector3.forward, Half = new Vector3(x, y, z) };
        static Thing Rod(Vector3 a, Vector3 b, float r) => new Thing { A = a, B = b, Half = new Vector3(r, 0f, 0f) };

        /// <summary>Hangs from a line and swings round it in the wind: x is along the line.</summary>
        static Mover Hung(string model, float x, float z, float phase, params Thing[] solid) => new Mover
        {
            Kind = Kind.Washing, Model = model, Reach = 10f, At = _ => V(x, 17f, z), Solid = solid,
            Turn = t => Quaternion.Euler(5f + 7f * Mathf.Sin(t * 1.3f + phase) + 2f * Mathf.Sin(t * 2.9f + phase * 2f), 0f, 0f),
        };

        static Mover Bee(float x, float y, float z, float wide, float speed, float phase)
        {
            Vector3 At(float t) => V(x + wide * Mathf.Sin(t * speed + phase), y + 0.5f * Mathf.Sin(t * 2.3f + phase * 3f), z + 1.1f * Mathf.Sin(2f * (t * speed + phase)));
            return new Mover
            {
                Kind = Kind.Bee, Model = "Bee", Reach = 0.6f, At = At, Solid = new[] { Rod(V(0f, 0f, -0.2f), V(0f, 0f, 0.2f), 0.3f) },
                Turn = t => { var w = At(t + 0.05f) - At(t - 0.05f); return Quaternion.Euler(0f, Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg, 0f); },
            };
        }

        /// <summary>Where the jets come out, how far they get, and how fast they go round.</summary>
        static readonly Vector3 sprinkler = V(30.6f, 1.5f, 38.8f);
        const float JetLong = 7.6f, JetTurn = 52f;
        /// <summary>Where the rope of the swing is tied, how long it is, and how big the tyre: to the middle of its rubber.</summary>
        static readonly Vector3 branch = V(47.0f, 23.4f, 33.5f);
        const float Rope = 15.0f, Tyre = 2.6f;
        /// <summary>The middle of the sails, which way they face, and how long they are.</summary>
        static readonly Vector3 hub = V(32.9f, 9.6f, 26.9f);
        const float MillTurn = -53f, Sail = 5.2f;

        static Thing[] Ring(float r, float thick, int n, Vector3 down)
        {
            var all = new Thing[n + 1];
            for (int i = 0; i < n; i++)
            {
                float a = i * 2f * Mathf.PI / n, b = (i + 1) * 2f * Mathf.PI / n;
                all[i] = Rod(down + V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f), down + V(Mathf.Cos(b) * r, Mathf.Sin(b) * r, 0f), thick);
            }
            all[n] = Rod(Vector3.zero, down + Vector3.up * r, 0.1f);
            return all;
        }

        static readonly Mover[] movers =
        {
            // Forth and back over the lawn, and never in a hurry
            new Mover { Kind = Kind.Mower, Model = "Mower", Reach = 3.4f, Shade = 2.2f, At = t => V(39.5f, 0f, 44.4f + 4.4f * Mathf.Sin(t * 0.55f)), Solid = new[] { Box(V(0f, 1.0f, 0f), 1.7f, 0.65f, 2.3f), Box(V(0f, 1.75f, -0.3f), 1.0f, 0.2f, 1.3f) } },
            new Mover { Kind = Kind.Drip, Reach = JetLong + 0.5f, At = _ => sprinkler, Turn = t => Quaternion.Euler(0f, t * JetTurn, 0f), Solid = new[] { Rod(V(0.4f, 0f, 0f), V(JetLong, 1.5f, 0f), 0.1f), Rod(V(-0.4f, 0f, 0f), V(-JetLong, 1.5f, 0f), 0.1f) } },
            new Mover { Kind = Kind.Mower, Model = "Sprinkler", Reach = 1f, At = _ => sprinkler, Turn = t => Quaternion.Euler(0f, t * JetTurn, 0f) },
            new Mover { Kind = Kind.Tyre, Model = "Tyre", Reach = Rope + Tyre + 1f, Shade = 0f, At = _ => branch, Turn = t => Quaternion.Euler(4.5f * Mathf.Sin(t * 1.1f), 0f, 0f), Solid = Ring(Tyre, 0.62f, 12, Vector3.down * Rope) },
            Hung("Towel", 3.2f, 37.2f, 0f, Box(V(0f, -4.4f, 0f), 2.7f, 4.4f, 0.07f)), Hung("Shirt", 12.2f, 37.2f, 1.2f, Box(V(0f, -3.4f, 0f), 2.2f, 3.4f, 0.12f), Rod(V(-2.2f, -0.9f, 0f), V(-3.0f, -4.4f, 0f), 0.45f), Rod(V(2.2f, -0.9f, 0f), V(3.0f, -4.4f, 0f), 0.45f)),
            Hung("Trousers", 8.6f, 31.0f, 2.5f, Box(V(0f, -1.7f, 0f), 1.9f, 1.7f, 0.16f), Rod(V(-1.25f, -3.2f, 0f), V(-1.62f, -9f, 0f), 0.62f), Rod(V(1.25f, -3.2f, 0f), V(1.62f, -9f, 0f), 0.62f)),
            Hung("Towel", 3.2f, 25.0f, 3.1f, Box(V(0f, -4.4f, 0f), 2.7f, 4.4f, 0.07f)), Hung("Shirt", 12.2f, 25.0f, 4.4f, Box(V(0f, -3.4f, 0f), 2.2f, 3.4f, 0.12f), Rod(V(-2.2f, -0.9f, 0f), V(-3.0f, -4.4f, 0f), 0.45f), Rod(V(2.2f, -0.9f, 0f), V(3.0f, -4.4f, 0f), 0.45f)),
            Bee(94f, 2.9f, 18.2f, 3.0f, 0.9f, 0f), Bee(87f, 2.6f, 17.6f, 3.4f, 0.75f, 2f), Bee(81f, 3.0f, 17.9f, 2.6f, 1.05f, 4f),
            new Mover
            {
                Kind = Kind.Sail, Model = "Sails", Reach = Sail + 1f, At = _ => hub, Turn = t => Quaternion.Euler(0f, MillTurn, 0f) * Quaternion.Euler(0f, 0f, t * 58f),
                Solid = new[] { Box(V(0f, 2.9f, 0f), 0.62f, 2.3f, 0.08f), Box(V(0f, -2.9f, 0f), 0.62f, 2.3f, 0.08f), Box(V(2.9f, 0f, 0f), 2.3f, 0.62f, 0.08f), Box(V(-2.9f, 0f, 0f), 2.3f, 0.62f, 0.08f), Rod(V(0f, 0f, -0.3f), V(0f, 0f, 0.5f), 0.45f) },
            },
        };

        static Course Way() { var way = new Course(knots, hung); frog.S = way.Near(V(20.6f, 1.1f, 11f), way.Start((int)Area.Pond) + 8f, 8f); return way; }

        public Garden() : base("THE GARDEN", "Garden", Way(), places, frog, movers) { }

        public override bool Thick(Vector3 p, float s)
        {
            // The hedge behind the vegetables, and the crown of the tree outside the way round it
            var q = p - V(60f, 27f, 20f);
            return q.x * q.x / 170f + q.y * q.y / 60f + q.z * q.z / 170f < 1f && (p - Course.At(s)).sqrMagnitude > 9f;
        }
    }
}
