using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>A model in the room. Turn: degrees clockwise from facing the TV's wall (+z). Half: what of it you bump into, before it's turned; none if zero.</summary>
    public struct Placed
    {
        public string Name;
        public Vector2 At, Half;
        public float Turn;
        public bool Round;
        /// <summary>How high it is, if it only lies about.</summary>
        public float High;

        /// <summary>How far it is from a place to what it covers, seen from above. 0: right on it.</summary>
        public float Off(Vector2 at)
        {
            Vector2 d = at - At;
            if (Round) return Mathf.Max(0f, d.magnitude - Half.x);
            float a = Turn * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return new Vector2(Mathf.Max(0f, Mathf.Abs(d.x * c - d.y * s) - Half.x), Mathf.Max(0f, Mathf.Abs(d.x * s + d.y * c) - Half.y)).magnitude;
        }
    }

    public enum Rest { Couch, Beanbag, Floor, Stool }

    /// <summary>Somewhere to sit. At: under the hips. From: where you stand before you do.</summary>
    public struct Seat
    {
        public Rest Kind;
        public Vector2 At, From;
        public float Turn;
        /// <summary>Which way of sitting on the floor: 0 cross-legged, 1 knees up, 2 legs out. On a stool: which side of the table, 0 (red) or 1 (yellow).</summary>
        public int Style;
        /// <summary>Which of the TVs it's at. -1: none, it's at the table.</summary>
        public int Tv;
    }

    /// <summary>A TV with a console of its own, for two to play on. Screen: the middle of its glass. Turn: which way that looks.</summary>
    public struct Telly
    {
        public Vector3 Screen, Console;
        public float Wide, Tall, Turn;
        /// <summary>How far in front of it there's a good place to sit.</summary>
        public float Best;

        /// <summary>From the TV towards whoever watches it, and to their right.</summary>
        public Vector3 Out => Way(0f, 1f);
        public Vector3 Right => Way(-1f, 0f);
        /// <summary>Where a controller plugs in. side: 0 or 1, from the left.</summary>
        public Vector3 Port(int side) => Console + Way(side == 0 ? 0.045f : -0.015f, 0.115f) + Vector3.up * 0.022f;

        Vector3 Way(float x, float z)
        {
            float a = Turn * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return new Vector3(x * c + z * s, 0f, z * c - x * s);
        }
    }

    /// <summary>Mail and Parcel are at the front door too: what it's for depends on what they have in their hand, or outside.</summary>
    public enum Use { None, Seat, Wardrobe, Phone, Boombox, Lights, Door, Shelf, Arcade, Fridge, Catalogue, Camera, Album, Mail, Parcel }

    /// <summary>Something to press a button at. At: where it is, From: where you stand for it.</summary>
    public struct Spot
    {
        public Use What;
        public Vector2 At, From;
        public float Reach;
        /// <summary>For something long, such as a shelf: how far it goes to the left and to the right of there.</summary>
        public float Along;

        public float Far(Vector2 p) => Mathf.Min(Off(p - At), Off(p - From));
        float Off(Vector2 d) => new Vector2(Mathf.Max(0f, Mathf.Abs(d.x) - Along), d.y).magnitude;
    }

    /// <summary>
    /// The living room's floor plan, in metres: x to the right, z towards the wall with the TV, (0, 0) in the middle.
    /// Art/Den builds the room from the same numbers (layout.json, written by Tools > 1v1 Arena > Write Den Layout For Blender).
    /// </summary>
    public static class Floor
    {
        public const float Wide = 3.1f, Deep = 2.5f, Tall = 2.6f; // half, half, full
        public const float DoorX = -2.3f, DoorWide = 0.95f, DoorTall = 2.05f;
        public const float CouchHeight = 0.57f, BeanHeight = 0.37f, StoolHeight = 0.36f; // of what you sit on: the cushions, the dent in the bag, the wood
        public const float Mirrored = 226f; // which way you stand when you dress: towards the camera
        public const float Body = 0.2f; // how much room a guest takes up
        /// <summary>The nook behind the near wall, for games at a table: from where to where, how far it goes back and how high it is.</summary>
        public const float NookLeft = -0.5f, NookRight = 1.84f, NookDeep = 1.65f, NookTall = 2.2f, NookX = (NookLeft + NookRight) / 2f, NookZ = -3.10f;
        /// <summary>The kitchen next to it, the same way.</summary>
        public const float KitchenLeft = -2.56f, KitchenRight = -0.62f, KitchenDeep = 1.65f, KitchenTall = 2.2f, KitchenX = (KitchenLeft + KitchenRight) / 2f;

        public static readonly Vector2 Porch = new Vector2(DoorX, 3.5f), Mat = new Vector2(DoorX, 1.38f);
        /// <summary>What the front door turns on, how long it is, how far it opens in degrees, and how far from it people have to be.</summary>
        public static readonly Vector2 Hinge = new Vector2(DoorX - DoorWide / 2f + 0.015f, Deep + 0.04f);
        public const float Leaf = 0.92f, DoorTurn = 98f, DoorGap = 0.23f;

        /// <summary>How far somebody at p is from the front door when it's that far open, 0 to 1.</summary>
        public static float FromDoor(Vector2 p, float open)
        {
            float a = DoorTurn * Q.Ease(open) * Mathf.Deg2Rad;
            Vector2 way = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)), off = p - Hinge;
            return (off - way * Mathf.Clamp(Vector2.Dot(off, way), 0f, Leaf)).magnitude;
        }

        /// <summary>The big one, and the really small one on a milk crate next to the arcade.</summary>
        public static readonly Telly[] Tvs =
        {
            new Telly { Screen = new Vector3(0.75f, 0.86f, 1.93f), Wide = 0.56f, Tall = 0.42f, Turn = 180f, Best = 1.53f, Console = new Vector3(0.75f, 0.03f, 1.42f) },
            new Telly { Screen = new Vector3(2.66f, 0.44f, -0.50f), Wide = 0.16f, Tall = 0.12f, Turn = 245f, Best = 0.9f, Console = new Vector3(2.40f, 0.015f, -0.64f) },
        };

        static Placed Put(string name, float x, float z, float turn, float halfX = 0f, float halfZ = 0f, bool round = false) =>
            new Placed { Name = name, At = new Vector2(x, z), Turn = turn, Half = new Vector2(halfX, halfZ), Round = round };

        public static readonly Placed[] Things =
        {
            Put("Couch", -2.5f, -0.85f, 90f, 1.09f, 0.45f), Put("SideTable", -2.72f, 0.66f, 90f, 0.24f, 0.24f, true), Put("Beanbag", 2.15f, 0.32f, -62f, 0.40f, 0.40f, true),
            Put("Shelf", -1.02f, 2.32f, 180f, 0.55f, 0.18f), Put("TvStand", 0.75f, 2.17f, 180f, 0.78f, 0.27f), Put("Console", 0.75f, 1.42f, 180f, 0.16f, 0.14f),
            Put("FloorLamp", 1.82f, 2.18f, 180f, 0.16f, 0.16f, true), Put("Dresser", 2.55f, 2.24f, 180f, 0.46f, 0.24f), Put("Arcade", ArcadeX, ArcadeZ, 270f, 0.525f * ArcadeSize, 0.565f * ArcadeSize),
            Put("Plant", -2.82f, -2.14f, 0f, 0.24f, 0.24f, true), Put("Radiator", 2.99f, 0.62f, 270f, 0.72f, 0.09f), Put("Guitar", -2.88f, 1.20f, 112f, 0.17f, 0.17f, true), // the radiator as wide as the curtains over it
            Put("Crate", 2.79f, -0.49f, 245f, 0.20f, 0.17f), Put("Console2", 2.40f, -0.64f, 245f, 0.13f, 0.11f),
            Put("Records", -0.25f, 2.3f, 180f, 0.2f, 0.17f), Put("Rug", 0.62f, 0.35f, 0f),
            Put("GameTable", NookX, NookZ, 0f, 0.34f, 0.28f), Put("StoolRed", NookX - 0.5f, NookZ, 90f, 0.15f, 0.15f, true), Put("StoolYellow", NookX + 0.5f, NookZ, 270f, 0.15f, 0.15f, true),
            Put("GameShelf", NookX, -Deep - NookDeep + 0.13f, 0f, 1.16f, 0.13f),
            Put("Fridge", FridgeX, FridgeFront - 0.30f, 0f, 0.30f, 0.30f), Put("Counter", -1.285f, -Deep - KitchenDeep + 0.29f, 0f, 0.655f, 0.28f),
            Put("Catalogue", -0.80f, -0.62f, 270f), Put("Stash", -0.86f, -1.06f, 262f),
        };

        static Placed Lie(string name, float x, float z, float turn, float halfX, float halfZ, float high, bool round = false) =>
            new Placed { Name = name, At = new Vector2(x, z), Turn = turn, Half = new Vector2(halfX, halfZ), High = high, Round = round };

        /// <summary>
        /// What lies about on the rug, or next to it. You can walk through that, but nobody who sits there, lies down with the
        /// catalogue or stops to do something has a foot in it, and no cord goes through it: tests see to that. Each lies on the rug or off it, never across its edge.
        /// </summary>
        public static readonly Placed[] Litter =
        {
            Lie("Pizza", -0.39f, 1.01f, 5f, 0.205f, 0.205f, 0.045f), Lie("Popcorn", 0.37f, 0.03f, 11f, 0.085f, 0.085f, 0.24f, true), Lie("Cup", 0.50f, 0.62f, 0f, 0.048f, 0.048f, 0.26f, true),
            Lie("Cola", 0.55f, 0.76f, 60f, 0.033f, 0.033f, 0.122f, true), Lie("Lime", 0.46f, 0.20f, 200f, 0.033f, 0.033f, 0.122f, true), Lie("Lime", -0.07f, 0.99f, 20f, 0.033f, 0.033f, 0.122f, true),
            Lie("Empty", 1.36f, 1.44f, 110f, 0.033f, 0.062f, 0.065f), Lie("Chips", 1.59f, 1.52f, 136f, 0.11f, 0.21f, 0.075f), Lie("Tapes", 0.04f, 1.16f, 0f, 0.105f, 0.075f, 0.083f),
            Lie("Mags", 2.05f, 1.77f, 165f, 0.20f, 0.17f, 0.015f), Lie("Mag", -0.30f, 1.46f, 160f, 0.105f, 0.14f, 0.008f),
            Lie("CartGrey", 1.16f, 1.40f, 30f, 0.047f, 0.036f, 0.018f), Lie("CartBlack", 1.23f, 1.54f, -42f, 0.047f, 0.036f, 0.018f),
        };

        public static Placed Thing(string name)
        {
            foreach (var t in Things) if (t.Name == name) return t;
            return default;
        }

        static Seat Sit(Rest kind, float x, float z, float turn, float fromX, float fromZ, int style = 0, int tv = 0) =>
            new Seat { Tv = tv, Kind = kind, At = new Vector2(x, z), Turn = turn, From = new Vector2(fromX, fromZ), Style = style };

        public static readonly Seat[] Seats =
        {
            Sit(Rest.Floor, 0.10f, 0.42f, 21f, 0.0f, 0.02f, 0), Sit(Rest.Floor, 0.78f, 0.22f, 0f, 0.78f, -0.18f, 1), Sit(Rest.Floor, 1.34f, 0.44f, -21f, 1.38f, 0.02f, 2),
            Sit(Rest.Beanbag, 1.885f, 0.461f, -62f, 1.62f, 0.86f),
            Sit(Rest.Couch, -2.22f, -0.32f, 90f, -1.76f, -0.32f), Sit(Rest.Couch, -2.22f, -0.88f, 90f, -1.76f, -0.88f), Sit(Rest.Couch, -2.22f, -1.44f, 90f, -1.76f, -1.44f),
            // On the carpet by the small one: two to play, and room for two to look over their shoulders.
            Sit(Rest.Floor, 1.88f, -0.57f, 85f, 1.53f, -0.63f, 0, 1), Sit(Rest.Floor, 2.10f, -1.06f, 45f, 1.81f, -1.27f, 1, 1),
            Sit(Rest.Floor, 1.25f, -0.83f, 77f, 0.88f, -0.89f, 2, 1), Sit(Rest.Floor, 1.50f, -1.37f, 53f, 1.24f, -1.62f, 0, 1),
            // At the table in the nook, across from each other, for two who wait.
            Sit(Rest.Stool, NookX - 0.5f, NookZ, 90f, NookX - 0.58f, NookZ + 0.47f, 0, -1), Sit(Rest.Stool, NookX + 0.5f, NookZ, 270f, NookX + 0.58f, NookZ + 0.47f, 1, -1),
        };

        /// <summary>Next to every seat at a TV, where the rest of a very long controller cord ends up.</summary>
        public static readonly Vector2[] Slack =
        {
            new Vector2(-0.52f, 0.28f), new Vector2(0.42f, -0.34f), new Vector2(1.16f, -0.16f), new Vector2(1.62f, -0.30f),
            new Vector2(-1.42f, -0.22f), new Vector2(-1.42f, -0.84f), new Vector2(-1.42f, -1.46f),
            new Vector2(1.72f, -0.94f), new Vector2(2.46f, -1.26f), new Vector2(1.05f, -1.25f), new Vector2(1.41f, -1.88f),
        };

        /// <summary>A little ledge on the wall between the bookshelf and the TV: the instant camera's place on it, and the album's.</summary>
        public static readonly Vector3 Ledge = new Vector3(-0.10f, 1.20f, Deep), LedgeCam = new Vector3(-0.27f, 1.20f, Deep - 0.085f), LedgeBook = new Vector3(0.06f, 1.20f, Deep - 0.075f);

        public static readonly Spot[] Spots =
        {
            new Spot { What = Use.Wardrobe, At = new Vector2(2.55f, 2.1f), From = new Vector2(2.5f, 1.5f), Reach = 0.75f },
            new Spot { What = Use.Phone, At = new Vector2(-2.6f, 0.66f), From = new Vector2(-2.2f, 0.72f), Reach = 0.7f },
            new Spot { What = Use.Boombox, At = new Vector2(-1.02f, 2.2f), From = new Vector2(-1.02f, 1.82f), Reach = 0.6f },
            new Spot { What = Use.Lights, At = new Vector2(-1.68f, 2.45f), From = new Vector2(-1.72f, 1.95f), Reach = 0.45f },
            new Spot { What = Use.Door, At = new Vector2(DoorX, 2.4f), From = Mat, Reach = 0.8f },
            new Spot { What = Use.Shelf, At = new Vector2(NookX, -Deep - NookDeep + 0.13f), From = new Vector2(NookX, ShelfWalk), Reach = 0.34f, Along = 0.95f },
            new Spot { What = Use.Arcade, At = new Vector2(ArcadeX - 0.25f, ArcadeZ), From = new Vector2(1.90f, ArcadeZ + 0.19f), Reach = 0.55f },
            new Spot { What = Use.Fridge, At = new Vector2(FridgeX, FridgeFront), From = FridgeStand, Reach = 0.6f },
            new Spot { What = Use.Catalogue, At = new Vector2(-0.80f, -0.62f), From = new Vector2(-0.30f, -0.62f), Reach = 0.6f },
            new Spot { What = Use.Camera, At = new Vector2(LedgeCam.x, 2.0f), From = new Vector2(-0.36f, 1.80f), Reach = 0.45f },
            new Spot { What = Use.Album, At = new Vector2(LedgeBook.x, 1.85f), From = new Vector2(0.10f, 1.66f), Reach = 0.45f },
        };

        // ------------------------------------------------------------------ the catalogue, and the mail

        /// <summary>Where the hips of whoever reads the catalogue are, flat on their stomach, and which way they face.</summary>
        public static Vector2 Reads => Thing("Catalogue").At + new Vector2(0.72f, 0f);
        public const float ReadTurn = 270f;
        /// <summary>Where the slot in the front door is while that's shut, and where you stand to put something through it.</summary>
        public static readonly Vector3 MailSlot = new Vector3(DoorX, 0.942f, Deep + 0.015f);
        public static readonly Vector2 MailStand = new Vector2(DoorX, 2.06f);
        /// <summary>Where parcels are left, where you stand to pick one up, and where you open it.</summary>
        public static readonly Vector2 Doorstep = new Vector2(DoorX + 0.12f, 3.02f), LiftStand = new Vector2(DoorX + 0.12f, 2.62f), UnboxStand = new Vector2(-1.62f, 0.96f);
        public const float UnboxTurn = 168f;

        // ------------------------------------------------------------------ the arcade

        /// <summary>Where the arcade cabinet stands, how large it is next to the one in Pixel Clicker's intro, and where its middle is on that one, from front to back.</summary>
        public const float ArcadeX = 2.60f, ArcadeZ = -2.02f, ArcadeSize = 0.82f, ArcadeMid = 0.086f;
        /// <summary>Where you stand to play it: at the first player's stick and buttons, and closer than you would walk.</summary>
        public static Vector2 ArcadeStand => new Vector2(1.965f, ArcadeZ + 0.19f);
        /// <summary>Its glass.</summary>
        public const float ArcadeWide = 0.80f * ArcadeSize, ArcadeTall = 0.45f * ArcadeSize;
        public static readonly Vector3 ArcadeGlass = OnArcade(0f, 1.30f, -0.172f);
        /// <summary>What the first player's stick turns on, the ball on top of it, and the middle of their three buttons.</summary>
        public static readonly Vector3 StickFoot = OnArcade(-0.38f, 1.0f, -0.31f), StickBall = OnArcade(-0.38f, 1.09f, -0.31f), ArcadeButtons = OnArcade(-0.19f, 1.016f, -0.31f);

        /// <summary>A place on the cabinet by the numbers of Pixel Clicker's PixelStudioIntro.cs: to the right of whoever plays, up, and away from them.</summary>
        public static Vector3 OnArcade(float right, float up, float back) => new Vector3(ArcadeX + (back - ArcadeMid) * ArcadeSize, up * ArcadeSize, ArcadeZ - right * ArcadeSize);

        // ------------------------------------------------------------------ the nook

        /// <summary>Along here you get by between the table and the shelf, and past the stools: nearest to a wall.</summary>
        const float ShelfWalk = NookZ - 0.535f, PastLeft = NookLeft + 0.26f, PastRight = NookRight - 0.26f, TableFront = NookZ + 0.47f;

        public static bool InNook(Vector2 p, float more = 0f) => p.y < -Deep - more && p.x > NookLeft && p.x < NookRight;
        public static bool InKitchen(Vector2 p, float more = 0f) => p.y < -Deep - more && p.x > KitchenLeft && p.x < KitchenRight;

        /// <summary>From one of the two spots you can see the other: nothing but the wall with the nook and the kitchen behind it counts.</summary>
        public static bool Sees(Vector3 from, Vector3 to)
        {
            bool here = from.z < -Deep, over = to.z < -Deep, nook = (here ? from.x : to.x) > (NookLeft + KitchenRight) / 2f;
            if (!here && !over) return true;
            if (here && over) return nook == to.x > (NookLeft + KitchenRight) / 2f;
            Vector3 there = Vector3.Lerp(from, to, (from.z + Deep) / (from.z - to.z));
            return nook ? there.x > NookLeft && there.x < NookRight && there.y < NookTall : there.x > KitchenLeft && there.x < KitchenRight && there.y < KitchenTall;
        }

        /// <summary>In the nook the table is in the way: round it, by the side that's nearer. False if it isn't between them and where they go.</summary>
        public static bool Round(Vector2 at, Vector2 to, out Vector2 by)
        {
            by = to;
            bool Behind(Vector2 p) => InNook(p) && p.y < NookZ - 0.4f;
            bool here = Behind(at), there = Behind(to);
            if (here == there) return false;
            float x = Mathf.Abs(at.x - PastLeft) < Mathf.Abs(at.x - PastRight) ? PastLeft : PastRight;
            bool lane = Mathf.Abs(at.x - x) < 0.08f;
            by = new Vector2(x, here == lane ? TableFront : ShelfWalk);
            return true;
        }

        // ------------------------------------------------------------------ the kitchen

        /// <summary>The middle of the fridge, and its door: how wide, how high it begins and ends, and how far it opens in degrees. It turns on the side by the wall.</summary>
        public const float FridgeX = -2.25f, FridgeFront = -3.54f, FridgeWide = 0.60f, FridgeLow = 0.10f, FridgeTall = 1.55f, FridgeTurn = 88f;
        /// <summary>The top of the worktop, and the microwave on it: its middle, and what of its front opens.</summary>
        public const float WorkTop = 0.86f, MicroX = -1.685f, MicroFront = -3.64f, MicroWide = 0.44f, MicroTall = 0.26f, MicroLeaf = 0.31f, MicroTurn = 96f;
        /// <summary>Where you stand to open the fridge, at the microwave, and where you eat: with your face to the living room.</summary>
        public static Vector2 FridgeStand => new Vector2(-1.92f, -3.02f);
        public static Vector2 MicroStand => new Vector2(-1.72f, -3.27f);
        public static Vector2 EatStand => new Vector2(-1.60f, -2.93f);

        /// <summary>What the two doors turn on. Shut, they reach from there to the right and to the left, for whoever stands in front.</summary>
        public static readonly Vector3 FridgeHinge = new Vector3(FridgeX - FridgeWide / 2f + 0.012f, 0f, FridgeFront - 0.05f), MicroHinge = new Vector3(MicroX + MicroWide / 2f - 0.010f, WorkTop + 0.012f, MicroFront - 0.014f);

        /// <summary>The fridge's handle, with its door that far open, 0 to 1.</summary>
        public static Vector3 FridgeHandle(float open)
        {
            float a = FridgeTurn * open * Mathf.Deg2Rad, along = FridgeWide - 0.075f, out_ = 0.092f;
            return FridgeHinge + new Vector3(Mathf.Cos(a) * along - Mathf.Sin(a) * out_, 0.98f, Mathf.Sin(a) * along + Mathf.Cos(a) * out_);
        }

        /// <summary>How high the fridge's three shelves are, and how far apart things stand on them.</summary>
        public static readonly float[] FridgeShelves = { 1.13f, 0.84f, 0.55f };
        public const float FridgeStep = 0.25f, FridgeZ = -3.76f;
        /// <summary>Where a dish stands in there: two on every shelf, the first one at the top, on the left for whoever looks in.</summary>
        public static Vector3 OnShelf(Food food)
        {
            int i = Mathf.Clamp((int)food - 1, 0, 5);
            return new Vector3(FridgeX + (0.5f - i % 2) * FridgeStep, FridgeShelves[i / 2], FridgeZ);
        }
        /// <summary>Where the hand goes for it, and where it puts something into the microwave.</summary>
        public static Vector3 InFridge(Food food) => OnShelf(food) + new Vector3(0f, 0.07f, 0.06f);
        public static readonly Vector3 MicroPlate = new Vector3(MicroX + 0.055f, WorkTop + 0.045f, MicroFront - 0.15f), InMicro = MicroPlate + new Vector3(0f, 0.045f, 0.05f);

        /// <summary>Where they stand while they get something to eat and eat it.</summary>
        public static Vector2 Snacks(Food food, float clock)
        {
            if (clock < Kitchen.OpenAt - 0.05f) return FridgeStand;
            if (clock < Kitchen.GrabAt + 0.05f) return new Vector2(OnShelf(food).x + 0.16f, -3.27f);
            if (clock < Kitchen.ShutAt - 0.1f) return FridgeStand;
            return clock < Kitchen.EatsAt(food) - 0.1f ? MicroStand : EatStand;
        }

        // ------------------------------------------------------------------ the games on the table

        /// <summary>How high the table is, how high above it the rack's holes begin, from one hole to the next, and how big a disc is.</summary>
        public const float TableTop = 0.54f, RackFoot = 0.034f, RackStep = 0.043f, DiscRound = 0.0195f, DiscThick = 0.0115f;

        /// <summary>A place in the rack. It stands across the table, its columns from the wall into the room.</summary>
        public static Vector3 Hole(int column, float row) => new Vector3(NookX, TableTop + RackFoot + (row + 0.5f) * RackStep, NookZ + (column - (Four.Wide - 1) * 0.5f) * RackStep);

        /// <summary>The four games to pick from stand side by side on the third board of the shelf: how far apart, how high up, where, and how large their boxes are.</summary>
        public const float BoxStep = 0.44f, BoxUp = 0.8245f, BoxOut = -3.99f, BoxWide = 0.38f, BoxTall = 0.27f;

        /// <summary>Where a game stands on the shelf: the middle of its underside. The first one is on the left for whoever looks at it.</summary>
        public static Vector3 Box(int toy) => new Vector3(NookX + (1.5f - toy) * BoxStep, BoxUp, BoxOut);

        /// <summary>How thick the two boards are, how big their squares, their discs and the checkers' men; and how big a card is, and the gap between two.</summary>
        public const float BoardThick = 0.014f, FlipStep = 0.043f, FlipRound = 0.0185f, FlipThick = 0.0065f, ManStep = 0.044f, ManRound = 0.0178f, ManThick = 0.0105f, ChessRound = 0.0165f;
        static readonly float[] high = { 0.034f, 0.045f, 0.049f, 0.040f, 0.058f, 0.065f, ManThick, ManThick * 2.1f };
        /// <summary>How high a piece is.</summary>
        public static float High(PieceKind kind) => high[(int)kind];
        public const float CardLong = 0.067f, CardWide = 0.048f, CardGap = 0.009f;

        /// <summary>Where something lies on a board, or a card on the table: right on top of it. For the numbers, see each game's rules; checkers' are of the whole board.</summary>
        public static Vector3 Place(Toy kind, int cell)
        {
            if (kind == Toy.Four) return Hole(cell, Four.Tall);
            if (kind == Toy.Pairs) return new Vector3(NookX + (cell / Pairs.Columns - (Pairs.Rows - 1) * 0.5f) * (CardLong + CardGap), TableTop, NookZ + (cell % Pairs.Columns - (Pairs.Columns - 1) * 0.5f) * (CardWide + CardGap));
            float step = kind == Toy.Flip ? FlipStep : ManStep;
            return new Vector3(NookX + (cell / 8 - 3.5f) * step, TableTop + BoardThick, NookZ + (cell % 8 - 3.5f) * step);
        }

        /// <summary>From a side of the table: straight ahead, and to the right of whoever sits there.</summary>
        public static Vector3 Ahead(int side) => side == 0 ? Vector3.right : Vector3.left;
        public static Vector3 Right(int side) => side == 0 ? Vector3.back : Vector3.forward;

        /// <summary>Where a disc of theirs lies until it's needed, in three piles by their right hand. n: how many they've used before it.</summary>
        public static Vector3 Pile(Toy kind, int side, int n)
        {
            bool flip = kind == Toy.Flip;
            int high = flip ? 10 : Four.Most / 2 / 3;
            n = Mathf.Clamp(n, 0, high * 3 - 1);
            int pile = n / high, level = high - 1 - n % high;
            return new Vector3(NookX, TableTop + (level + 0.5f) * (flip ? FlipThick : DiscThick), NookZ) + Ahead(side) * (flip ? -0.265f : -0.215f) + Right(side) * (0.10f + 0.046f * pile);
        }

        /// <summary>Where the men and the cards go that somebody has taken: by their left hand. n: how many they had before it.</summary>
        public static Vector3 Won(Toy kind, int side, int n)
        {
            Vector3 at = new Vector3(NookX, TableTop, NookZ);
            if (kind == Toy.Pairs) return at + Ahead(side) * -0.235f + Right(side) * -0.16f + Vector3.up * (0.001f + 0.0011f * n) + Ahead(side) * (0.0035f * (n % 3));
            if (kind == Toy.Chess || kind == Toy.FastChess) return at + Ahead(side) * (-0.207f - 0.036f * (n / 4 % 4)) + Right(side) * (-0.155f - 0.036f * (n % 4));
            return at + Ahead(side) * (-0.215f - 0.042f * (n / 3 % 2)) + Right(side) * (-0.10f - 0.040f * (n % 3)) + Vector3.up * (ManThick * (n / 6));
        }

        /// <summary>How high the rug is, and half of how wide and deep.</summary>
        public const float RugTop = 0.0150f, RugWide = 1.30f, RugDeep = 0.90f;
        static readonly Vector2 rug = Thing("Rug").At;

        /// <summary>How high the floor is at a place: the rug lies on the carpet. edge: how far from it that begins to rise, for something large.</summary>
        public static float Ground(float x, float z, float edge = 0.02f)
        {
            float inside = Mathf.Min(RugWide - Mathf.Abs(x - rug.x), RugDeep - Mathf.Abs(z - rug.y));
            return RugTop * Mathf.Clamp01(inside / edge + 1f);
        }

        static Vector2 Turned(Vector2 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return new Vector2(v.x * c + v.y * s, v.y * c - v.x * s); // clockwise from above
        }

        /// <summary>Moves p out of the walls and everything that stands around. Outdoors: may stand in the doorway.</summary>
        public static Vector2 Clear(Vector2 p, float body = Body, bool outdoors = false)
        {
            for (int round = 0; round < 4; round++) // out of one thing can be into the next
            {
                foreach (var t in Things)
                {
                    if (t.Half == Vector2.zero) continue;
                    if (t.Round)
                    {
                        Vector2 off = p - t.At;
                        float far = off.magnitude, need = t.Half.x + body;
                        if (far < need) p = t.At + (far > 1e-4f ? off / far : Vector2.down) * need;
                        continue;
                    }
                    Vector2 q = Turned(p - t.At, -t.Turn), near = new Vector2(Mathf.Clamp(q.x, -t.Half.x, t.Half.x), Mathf.Clamp(q.y, -t.Half.y, t.Half.y)), away = q - near;
                    float d = away.magnitude;
                    if (d >= body) continue;
                    if (d > 1e-4f) q = near + away / d * body;
                    else // right inside it: out by the shortest way
                    {
                        float sx = t.Half.x - Mathf.Abs(q.x), sz = t.Half.y - Mathf.Abs(q.y);
                        if (sx < sz) q.x = Mathf.Sign(q.x) * (t.Half.x + body); else q.y = Mathf.Sign(q.y) * (t.Half.y + body);
                    }
                    p = t.At + Turned(q, t.Turn);
                }
                if (p.y < -Deep + body) // in the nook, in the kitchen, or in the wall next to one of them
                {
                    Vector2 nook = new Vector2(Mathf.Clamp(p.x, NookLeft + body, NookRight - body), Mathf.Max(p.y, -Deep - NookDeep + body)), room = new Vector2(Mathf.Clamp(p.x, -Wide + body, Wide - body), -Deep + body);
                    Vector2 kitchen = new Vector2(Mathf.Clamp(p.x, KitchenLeft + body, KitchenRight - body), Mathf.Max(p.y, -Deep - KitchenDeep + body));
                    if ((kitchen - p).sqrMagnitude < (nook - p).sqrMagnitude) nook = kitchen;
                    p = (nook - p).sqrMagnitude < (room - p).sqrMagnitude ? nook : room;
                    continue;
                }
                p.x = Mathf.Clamp(p.x, -Wide + body, Wide - body);
                bool inDoor = outdoors && Mathf.Abs(p.x - DoorX) < DoorWide * 0.5f - body + 0.1f;
                p.y = Mathf.Min(p.y, inDoor ? Porch.y : Deep - body);
            }
            return p;
        }

        public static bool Blocked(Vector2 p, float body = Body) => (Clear(p, body) - p).sqrMagnitude > 1e-5f;

        /// <summary>For Art/Den.</summary>
        public static string Json()
        {
            var s = new StringBuilder();
            string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
            string Fine(float v) => v.ToString("0.#####", CultureInfo.InvariantCulture);
            s.Append("{\n \"wide\": ").Append(N(Wide)).Append(", \"deep\": ").Append(N(Deep)).Append(", \"tall\": ").Append(N(Tall));
            s.Append(",\n \"door\": [").Append(N(DoorX)).Append(", ").Append(N(DoorWide)).Append(", ").Append(N(DoorTall)).Append(']');
            s.Append(",\n \"nook\": [").Append(string.Join(", ", N(NookLeft), N(NookRight), N(NookDeep), N(NookTall))).Append(']');
            s.Append(",\n \"kitchen\": [").Append(string.Join(", ", N(KitchenLeft), N(KitchenRight), N(KitchenDeep), N(KitchenTall))).Append(']');
            s.Append(",\n \"fridge\": [").Append(string.Join(", ", N(FridgeX), N(FridgeFront), N(FridgeWide), N(FridgeLow), N(FridgeTall), N(FridgeStep), N(FridgeZ), N(FridgeShelves[0]), N(FridgeShelves[1]), N(FridgeShelves[2]))).Append(']');
            s.Append(",\n \"micro\": [").Append(string.Join(", ", N(MicroX), N(MicroFront), N(MicroWide), N(MicroTall), N(MicroLeaf), N(WorkTop), N(MicroPlate.x), N(MicroPlate.y), N(MicroPlate.z))).Append(']');
            foreach (var tv in Tvs)
                s.Append(tv.Turn == 180f ? ",\n \"screen\": [" : ",\n \"screen2\": [").Append(string.Join(", ", N(tv.Screen.x), N(tv.Screen.y), N(tv.Screen.z), N(tv.Wide), N(tv.Tall))).Append(']');
            s.Append(",\n \"things\": {");
            for (int i = 0; i < Things.Length; i++)
                s.Append(i > 0 ? "," : "").Append("\n  \"").Append(Things[i].Name).Append("\": [").Append(string.Join(", ", N(Things[i].At.x), N(Things[i].At.y), N(Things[i].Turn))).Append(']');
            s.Append("\n },\n \"rug\": [").Append(string.Join(", ", N(RugTop), N(RugWide), N(RugDeep))).Append("],\n \"litter\": [");
            for (int i = 0; i < Litter.Length; i++)
                s.Append(i > 0 ? "," : "").Append("\n  [\"").Append(Litter[i].Name).Append("\", ").Append(string.Join(", ", N(Litter[i].At.x), N(Litter[i].At.y), N(Litter[i].Turn))).Append(']');
            s.Append("\n ],\n \"seats\": [");
            for (int i = 0; i < Seats.Length; i++)
                s.Append(i > 0 ? "," : "").Append("\n  [\"").Append(Seats[i].Kind).Append("\", ").Append(string.Join(", ", N(Seats[i].At.x), N(Seats[i].At.y), N(Seats[i].Turn))).Append(']');
            s.Append("\n ],\n \"four\": [").Append(string.Join(", ", Fine(StoolHeight), Fine(TableTop), Fine(RackFoot), Fine(RackStep), Fine(DiscRound), Fine(DiscThick)));
            s.Append("],\n \"boards\": [").Append(string.Join(", ", Fine(BoardThick), Fine(FlipStep), Fine(FlipRound), Fine(FlipThick), Fine(ManStep), Fine(ManRound), Fine(ManThick), Fine(CardLong), Fine(CardWide)));
            s.Append("],\n \"chess\": [").Append(Fine(ChessRound));
            for (var k = PieceKind.Pawn; k <= PieceKind.King; k++) s.Append(", ").Append(Fine(High(k)));
            s.Append("],\n \"arcade\": [").Append(string.Join(", ", Fine(ArcadeSize), Fine(ArcadeMid)));
            s.Append("],\n \"boxes\": [").Append(string.Join(", ", Fine(BoxStep), Fine(BoxUp), Fine(BoxOut))).Append("],\n \"body\": {");
            var sizes = new List<string>();
            foreach (var (name, size) in Frame.Sizes()) sizes.Add("\"" + name + "\": " + N(size));
            s.Append(string.Join(", ", sizes)).Append("},\n \"bones\": [");
            for (int i = 0; i < Rig.Count; i++) s.Append(i > 0 ? ", \"" : "\"").Append(i < Frame.Limbs ? ((Limb)i).ToString() : ((Rig.Bone)i).ToString()).Append('"');
            s.Append("]\n}\n");
            return s.ToString();
        }
    }
}
