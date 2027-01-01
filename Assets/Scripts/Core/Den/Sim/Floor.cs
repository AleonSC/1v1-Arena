using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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

    public enum Rest { Couch, Beanbag, Floor, Stool, Bar }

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
        /// <summary>There's no controller for whoever sits here: they only look on.</summary>
        public bool Looks;
        /// <summary>There's a port for whoever sits here, if nobody else has it.</summary>
        public bool Plays => Tv >= 0 && !Looks;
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

    /// <summary>
    /// Mail and Parcel are at the front door too: what it's for depends on what they have in their hand, or outside. Attic is the hatch in the garage's ceiling, Climb the stairs on it from
    /// either end, and Trophy one of the places for one up there.
    /// </summary>
    public enum Use { None, Seat, Wardrobe, Phone, Boombox, Lights, Door, Shelf, Arcade, Fridge, Catalogue, Camera, Album, Pool, Mail, Parcel, Yard, Attic, Climb, Trophy, Cellar }

    /// <summary>Something to press a button at. At: where it is, From: where you stand for it.</summary>
    public struct Spot
    {
        public Use What;
        public Vector2 At, From;
        public float Reach;
        /// <summary>Which lamp it is, or which lamp's switch.</summary>
        public Lamp Lamp;
        /// <summary>For something long, such as a shelf: how far it goes to the left and to the right of there.</summary>
        public float Along;
        /// <summary>For the hatch: 0 to open it, 1 to shut it. For a trophy: which of the places it is.</summary>
        public int Nth;

        public float Far(Vector2 p) => Mathf.Min(Off(p - At), Off(p - From));
        float Off(Vector2 d) => new Vector2(Mathf.Max(0f, Mathf.Abs(d.x) - Along), d.y).magnitude;
    }

    /// <summary>
    /// How the bedroom has been built. Whoever saves up for it can push two of its walls out: the left one, and the near one, that's behind the camera.
    /// Past the others there's the hallway, and the stairs to the basement. Whatever is in the left wall moves along with it, and can be moved along it.
    /// </summary>
    public sealed class Plan
    {
        /// <summary>How far each of the two goes.</summary>
        public const float More = 1.16f;
        public static readonly Plan Start = new Plan(false, false, Middle);
        public const float Middle = -4.67f;

        public readonly bool Side, Back;
        /// <summary>The middle of the closet's door, along the left wall.</summary>
        public readonly float Closet;

        public Plan(bool side, bool back, float closet) { Side = side; Back = back; Closet = closet; }
        public Plan With(float closet) => new Plan(Side, Back, closet);

        public float Left => Side ? -5.50f - More : -5.50f;
        public float Near => Back ? -7.17f - More : -7.17f;
        /// <summary>Where you stand to open the closet: not in its door's way.</summary>
        public Vector2 Stand => new Vector2(Left + 0.91f, Closet + 0.04f);
        /// <summary>The lamp hangs in the middle of the room, wherever that is.</summary>
        public Vector2 Lamp => new Vector2((Left + Floor.BedRight) * 0.5f, (Near + Floor.BedFar) * 0.5f);
    }

    /// <summary>
    /// The living room's floor plan, in metres: x to the right, z towards the wall with the fireplace and the front door. (0, 0) was its middle before it grew to the right.
    /// Art/Den builds the room from the same numbers (layout.json, written by Tools > 1v1 Arena > Write Den Layout For Blender).
    /// </summary>
    public static class Floor
    {
        public const float Wide = 3.1f, RightWall = 4.6f, Deep = 2.5f, Tall = 2.85f; // how far to the left and to the right, half, full
        public const float DoorX = -2.3f, DoorWide = 0.95f, DoorTall = 2.05f;
        public const float CouchHeight = 0.57f, BeanHeight = 0.37f, StoolHeight = 0.36f, BarHeight = 0.77f, ReadHeight = 0.47f; // of what you sit on: the cushions, the dent in the bag, the wood of the low stools and of the high ones, and the stool at the catalogue
        public const float Mirrored = 134f; // which way you stand when you dress: towards the camera
        public const float Body = 0.2f; // how much room a guest takes up
        /// <summary>The nook behind the near wall, for games at a table: from where to where, how far it goes back and how high it is, up to its ceiling and up to the beam over the way in.</summary>
        public const float NookLeft = -0.5f, NookRight = 4.05f, NookDeep = 2.20f, NookTall = 2.56f, NookOpen = 2.40f;
        /// <summary>Its floor is a step up. NookWay: right of this there's a rail across the opening. The middle of its table, and of the shelf with the games.</summary>
        public const float NookUp = 0.14f, NookWay = 1.94f, NookX = 1.25f, NookZ = -3.50f, ShelfX = 0.72f;
        /// <summary>The kitchen, beyond the wall on the left: from where to where. It's as high as the living room. Between the two the wall is as thick as from KitchenRight to -Wide.</summary>
        public const float KitchenLeft = -5.16f, KitchenRight = -3.23f, KitchenNear = -Deep, KitchenFar = 2.2f;
        /// <summary>The two openings in that wall, from where to where and how high: you walk through one, and look over the bar through the other.</summary>
        public const float WayNear = 0.56f, WayFar = 1.42f, HatchNear = -2.10f, HatchFar = 0.32f, HatchTall = 1.98f;
        /// <summary>The bar along the hatch: from where to where, and its top.</summary>
        public const float BarLeft = -3.31f, BarRight = -2.80f, BarTop = 0.995f;
        /// <summary>The hallway behind the near wall, next to the nook: from where to where, how far back the door at its end is, and how high the way in is. That door is the parents', and it stays shut.</summary>
        public const float HallLeft = -1.90f, HallRight = -0.90f, HallEnd = -7.40f, HallTall = 2.05f;
        /// <summary>The bedroom off it, which is yours, and empty until you furnish it (see Furniture.cs): from where to where. The doorway, right across from the bathroom's: from where to where along the hall, and how high. Two of its walls can be moved: see Plan.</summary>
        public const float BedRight = -2.02f, BedFar = -3.69f, BedTall = 2.40f, BedWayNear = -6.11f, BedWayFar = -5.29f, BedWayTall = 2.02f;
        /// <summary>How the bedroom has been built, for everybody who walks about: see Furnish.</summary>
        public static Plan Room { get; private set; } = Plan.Start;
        public static float BedLeft => Room.Left;
        public static float BedNear => Room.Near;
        /// <summary>The bathroom across from it, behind the nook, and its doorway. The door is ajar, but not so far that anybody gets in: to everyone who walks about it's a wall.</summary>
        public const float BathLeft = -0.78f, BathRight = 1.15f, BathNear = -6.95f, BathFar = -4.90f, BathWayNear = -6.07f, BathWayFar = -5.33f, BathTurn = 40f;
        /// <summary>The closet in the bedroom's left wall: how wide its door is, how high, how far that opens in degrees, and how deep it is behind it. Where it is along that wall is up to whoever lives there.</summary>
        public const float ClosetWide = 0.80f, ClosetTall = 2.00f, ClosetTurn = 108f, ClosetDeep = 0.62f;
        public static float ClosetNear => Room.Closet - ClosetWide / 2f;
        public static float ClosetFar => Room.Closet + ClosetWide / 2f;

        /// <summary>The garage, beyond the kitchen's wall on the left: from where to where, and how high.</summary>
        public const float GarageLeft = -10.40f, GarageRight = -5.30f, GarageNear = -2.50f, GarageFar = 2.70f, GarageTall = 2.60f;
        /// <summary>The doorway in that wall, where the kitchen's small table once stood: from where to where, and how high. Its door always stands open, on the garage's side.</summary>
        public const float GarageWayNear = -2.32f, GarageWayFar = -1.46f, GarageWayTall = 2.04f, GarageWay = (GarageWayNear + GarageWayFar) / 2f;
        /// <summary>The middle of the wall between the two: what's to the left of this is in the garage.</summary>
        public const float GarageWall = (GarageRight + KitchenLeft) / 2f;
        /// <summary>The middle of the table that flips over, and half of it with its rails: it stands along x. The two feet it hangs between stick out a little at either end. How high the cloth is, and everything on it, is in Pool.cs.</summary>
        public const float PoolX = -7.85f, PoolZ = 0.05f, PoolHalf = 1.14f, PoolDeep = 0.645f, PoolFeet = 1.23f, PoolFoot = 0.46f;

        /// <summary>
        /// The basement, right under the garage and as large as that, where whatever they've bought and don't use is kept (Storeroom.cs). Its floor and its ceiling, and its door in the kitchen's
        /// near wall, next to the height chart: from where to where, and how high.
        /// </summary>
        public const float CellarFloor = -2.62f, CellarRoof = -0.24f, CellarDoorLeft = -4.86f, CellarDoorRight = -4.06f, CellarDoorTall = 2.02f, CellarDoor = (CellarDoorLeft + CellarDoorRight) / 2f;
        /// <summary>The stairs down to it run along behind that wall, to the left, between the kitchen and the bedroom: from where to where. The landing's edge, how many steps, and how deep each of them is.
        /// StairsOpen: left of this there's a banister instead of a wall. StairsFoot: and here they end.</summary>
        public const float StairsLeft = -8.68f, StairsRight = -4.00f, StairsNear = -3.57f, StairsFar = -2.62f, StairsLip = -4.90f, Tread = 0.235f, StairsOpen = -5.90f, StairsFoot = StairsLip - (Steps - 1) * Tread;
        public const int Steps = 13;
        /// <summary>
        /// A floor plan has only one floor, and the basement is under another room. So on the plan it lies this far in front of where it really is, and whoever walks in or out goes from one place to the
        /// other (Crossed). The stairs are where they are. World and OnPlan turn the one into the other.
        /// </summary>
        public const float Under = 20f;
        /// <summary>The way from the stairs into the basement, and from the kitchen to the stairs, is over this line.</summary>
        public const float CellarLine = -Deep - 0.06f;

        /// <summary>
        /// The attic is right over the garage, and a floor plan has no room for one above the other: so on the plan it's this far to the left of there, and everybody who walks about up there does
        /// so in those numbers. Real says where that is. Its floor over the garage's, how high the low walls on both sides are and the ridge over the middle, and how far from there you can stand up.
        /// </summary>
        public const float AtticOff = -8f, AtticUp = GarageTall + 0.22f, AtticKnee = 0.85f, AtticRidge = 2.95f, AtticMid = (GarageLeft + GarageRight) / 2f, AtticHead = 2.32f;
        /// <summary>The hole with the hatch in it, in the garage's ceiling and in the attic's floor: it hangs from its left end.</summary>
        public const float LoftLeft = -9.30f, LoftRight = -7.84f, LoftNear = -1.93f, LoftFar = -1.17f, LoftZ = (LoftNear + LoftFar) / 2f;
        /// <summary>Where you stand to climb up, and where you get to: that one on the plan.</summary>
        public static readonly Vector2 LoftFoot = new Vector2(-7.20f, LoftZ), LoftTop = new Vector2(-9.62f + AtticOff, LoftZ);

        // Up here, since what follows needs them.
        static readonly Vector2 Nowhere = new Vector2(99f, 99f);
        static Vector2 arcade = Nowhere; // see HasArcade
        static float arcadeTurn;
        /// <summary>In front of the half of the sliding door that opens, on either side of it.</summary>
        public static readonly Vector2 YardIn = new Vector2(4.28f, YardWay), YardOut = new Vector2(5.22f, YardWay);
        /// <summary>In front of the door to the basement, and behind it on the stairs, out of its way.</summary>
        public static readonly Vector2 CellarIn = new Vector2(CellarDoor, -2.12f), CellarOut = new Vector2(-5.10f, -3.02f);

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

        /// <summary>What the closet's door turns on, by the end nearest the kitchen: shut, it reaches from there along the wall. And its knob, and where you stand to open it: not in its way.</summary>
        public static Vector2 ClosetHinge => new Vector2(BedLeft + 0.005f, ClosetFar - 0.008f);
        public static Vector2 ClosetStand => Room.Stand;
        public static Vector3 ClosetKnob => new Vector3(BedLeft + 0.06f, 0.96f, ClosetNear + 0.09f);

        /// <summary>The big TV stands in the far right corner and looks across the room.</summary>
        public const float TvX = 3.70f, TvZ = 1.70f, TvTurn = 225f;
        /// <summary>So far ahead of its stand, and to the right of that for whoever watches.</summary>
        static Vector2 ByTv(float ahead, float right) => new Vector2(TvX, TvZ) + Turned(new Vector2(-right, ahead), TvTurn);
        static Vector3 Up(Vector2 at, float y) => new Vector3(at.x, y, at.y);

        /// <summary>The big one, and the really small one at the end of the bar.</summary>
        public static readonly Telly[] Tvs =
        {
            new Telly { Screen = Up(ByTv(0.24f, 0f), 0.86f), Wide = 0.56f, Tall = 0.42f, Turn = TvTurn, Best = 1.53f, Console = Up(ByTv(0.75f, 0f), 0.03f) },
            new Telly { Screen = new Vector3(-3.10f, BarTop + 0.108f, -1.50f), Wide = 0.16f, Tall = 0.12f, Turn = 97f, Best = 0.55f, Console = new Vector3(-3.14f, BarTop, -1.90f) },
        };

        /// <summary>The couch has its back to the way from the front door to the hallway, with a long table behind it, and the loveseat has its back to the nook.</summary>
        const float CouchX = 0.54f, CouchZ = 0.02f, CouchTurn = 90f, LoveX = 2.34f, LoveZ = -1.36f, LoveTurn = 8f;
        /// <summary>The stools at the bar: they stand on the living room's side and look into the kitchen. The first two, on the left for whoever sits there, are at the small TV.</summary>
        const float BarSeatX = -2.59f, BarTurn = 270f;
        static float Bar(int stool) => -1.80f + (stool < 2 ? 0.55f : 0.56f) * stool;

        static Placed Put(string name, float x, float z, float turn, float halfX = 0f, float halfZ = 0f, bool round = false) =>
            new Placed { Name = name, At = new Vector2(x, z), Turn = turn, Half = new Vector2(halfX, halfZ), Round = round };

        public static readonly Placed[] Things =
        {
            Put("Couch", CouchX, CouchZ, CouchTurn, 1.09f, 0.45f), Put("SofaTable", -0.12f, 0.02f, 270f, 0.80f, 0.15f), Put("Loveseat", LoveX, LoveZ, LoveTurn, 0.82f, 0.43f),
            Put("CoffeeTable", 1.87f, -0.06f, 0f, 0.38f, 0.38f, true), Put("Beanbag", 3.66f, -0.36f, -3f, 0.40f, 0.40f, true),
            Put("Fireplace", FireX, Deep - 0.285f, 180f, 0.86f, 0.285f), Put("TvStand", TvX, TvZ, TvTurn, 0.78f, 0.27f), Put("Console", Tvs[0].Console.x, Tvs[0].Console.z, TvTurn, 0.16f, 0.14f),
            Put("Shelf", 4.42f, -1.85f, 270f, 0.55f, 0.18f), Put("FloorLamp", 4.32f, -1.12f, 270f, 0.16f, 0.16f, true),
            Put("Plant", -2.86f, -2.26f, 0f, 0.24f, 0.24f, true), Put("Coats", -1.14f, Deep - 0.12f, 180f, 0.36f, 0.12f), Put("Guitar", 0.76f, 2.28f, 172f, 0.17f, 0.17f, true),
            Put("Records", -0.18f, 2.3f, 180f, 0.2f, 0.17f), Put("Rug", 2.12f, 0.10f, 0f),
            Put("GameTable", NookX, NookZ, 0f, 0.34f, 0.28f), Put("StoolRed", NookX - 0.5f, NookZ, 90f, 0.15f, 0.15f, true), Put("StoolYellow", NookX + 0.5f, NookZ, 270f, 0.15f, 0.15f, true),
            Put("GameShelf", ShelfX, -Deep - NookDeep + 0.13f, 0f, 1.16f, 0.13f),
            Put("Rail", (NookWay + NookRight) / 2f, -Deep - 0.03f, 0f, (NookRight - NookWay) / 2f, 0.03f), Put("Bench", BenchX, BenchZ, 0f, 0.98f, BenchDeep / 2f),
            // In the kitchen.
            Put("Fridge", CounterX + FridgeFront - 0.30f, CounterZ - FridgeX, CounterTurn, 0.30f, 0.30f), Put("Counter", CounterX - Deep - 1.36f, CounterZ - (CounterEnd + FridgeX + 0.30f) / 2f, CounterTurn, (CounterEnd - FridgeX - 0.30f) / 2f, 0.28f),
            Put("Fern", -3.50f, -2.24f, 40f, 0.24f, 0.24f, true), Put("KitchenTable", TableX, TableZ, 180f, TableWide / 2f, TableDeep / 2f), Put("ReadStool", TableX - 0.16f, TableZ - TableDeep / 2f - 0.17f, ReadTurn, 0.13f, 0.13f, true),
            // And on this side of it.
            Put("Bar1", BarSeatX, Bar(0), BarTurn, 0.15f, 0.15f, true), Put("Bar2", BarSeatX, Bar(1), BarTurn, 0.15f, 0.15f, true), Put("Bar3", BarSeatX, Bar(2), BarTurn, 0.15f, 0.15f, true), Put("Bar4", BarSeatX, Bar(3), BarTurn, 0.15f, 0.15f, true),
            // On the kitchen table.
            Put("Catalogue", TableX - 0.16f, TableZ - 0.115f, ReadTurn), Put("Stash", TableX + 0.23f, TableZ - 0.02f, ReadTurn + 3f),
        };

        /// <summary>The ceiling fan: the middle of its blades. Its light hangs under it, and its switch is between the front door and the coats.</summary>
        public static readonly Vector3 Fan = new Vector3(0.46f, 2.50f, 0.10f);

        /// <summary>The middle of the fireplace, along the wall with the front door, and where its fire is.</summary>
        public const float FireX = 1.90f;
        public static readonly Vector3 Fire = new Vector3(FireX, 0.42f, 2.02f);

        static Placed Lie(string name, float x, float z, float turn, float halfX, float halfZ, float high, bool round = false) =>
            new Placed { Name = name, At = new Vector2(x, z), Turn = turn, Half = new Vector2(halfX, halfZ), High = high, Round = round };

        /// <summary>
        /// What lies about on the rug, or next to it. You can walk through that, but nobody who sits there or stops to do
        /// something has a foot in it, and no cord goes through it: tests see to that. Each lies on the rug or off it, never across its edge.
        /// </summary>
        public static readonly Placed[] Litter =
        {
            Lie("Lime", 1.36f, 0.30f, 20f, 0.033f, 0.033f, 0.122f, true), Lie("Tapes", 2.52f, 1.50f, 45f, 0.105f, 0.075f, 0.083f),
            Lie("Mags", 2.10f, 1.64f, 165f, 0.20f, 0.17f, 0.015f), Lie("CartGrey", 3.38f, 1.00f, 75f, 0.047f, 0.036f, 0.018f), Lie("CartBlack", 3.50f, 0.92f, 3f, 0.047f, 0.036f, 0.018f),
        };

        public static Placed Thing(string name)
        {
            foreach (var t in Things) if (t.Name == name) return t;
            return default;
        }

        static Seat Sit(Rest kind, float x, float z, float turn, float fromX, float fromZ, int style = 0, int tv = 0) =>
            new Seat { Tv = tv, Kind = kind, At = new Vector2(x, z), Turn = turn, From = new Vector2(fromX, fromZ), Style = style };
        static Seat On(float x, float z, float turn, float along, int tv = 0)
        {
            Vector2 mid = new Vector2(x, z), at = mid + Turned(new Vector2(along, 0.28f), turn), from = mid + Turned(new Vector2(along, 0.74f), turn);
            return Sit(Rest.Couch, at.x, at.y, turn, from.x, from.y, 0, tv);
        }
        static Seat OnCouch(float along) => On(CouchX, CouchZ, CouchTurn, along);
        static Seat OnLove(float along) => On(LoveX, LoveZ, LoveTurn, along);
        static Seat OnBench(float along) => new Seat { Tv = -1, Kind = Rest.Couch, At = new Vector2(BenchX + along, BenchZ + BenchDeep / 2f - 0.17f), Turn = 345f, From = new Vector2(BenchX + along, BenchZ + BenchDeep / 2f + 0.29f) };
        static Seat AtBar(int stool) => new Seat { Tv = 1, Looks = stool > 1, Kind = Rest.Bar, At = new Vector2(BarSeatX, Bar(stool)), Turn = BarTurn, From = new Vector2(BarSeatX + 0.48f, Bar(stool)) };

        public static readonly Seat[] Seats =
        {
            Sit(Rest.Floor, 2.00f, 0.92f, 66f, 1.65f, 0.71f, 0), Sit(Rest.Floor, 2.42f, 0.36f, 45f, 2.52f, -0.10f, 1), Sit(Rest.Floor, 2.90f, 0.06f, 24f, 2.90f, -0.30f, 2),
            Sit(Rest.Beanbag, 3.645f, -0.06f, -3f, 3.31f, 0.32f),
            OnCouch(-0.53f), OnCouch(0.03f), OnCouch(0.59f),
            // At the bar, with a view of the stove: two to play on the small one, and two to look over their shoulders.
            AtBar(0), AtBar(1), AtBar(2), AtBar(3),
            // At the table in the nook, across from each other, for two who wait.
            Sit(Rest.Stool, NookX - 0.5f, NookZ, 90f, NookX - 0.58f, NookZ + 0.47f, 0, -1), Sit(Rest.Stool, NookX + 0.5f, NookZ, 270f, NookX + 0.58f, NookZ + 0.47f, 1, -1),
            // On the loveseat.
            OnLove(-0.31f), OnLove(0.31f),
            // On the bench in the nook, to watch whoever plays there.
            OnBench(-0.60f), OnBench(0f), OnBench(0.60f),
            // In the garage, to watch whoever plays pool: on the loveseat, and in the beanbag.
            On(-9.90f, -1.50f, 90f, -0.31f, -1), On(-9.90f, -1.50f, 90f, 0.31f, -1), Sit(Rest.Beanbag, -6.196f, 1.778f, 235f, -6.59f, 1.50f, 0, -1),
        };

        /// <summary>Next to every seat at a TV, where the rest of a very long controller cord ends up.</summary>
        public static readonly Vector2[] Slack =
        {
            new Vector2(1.47f, 1.26f), new Vector2(2.02f, 0.42f), new Vector2(2.38f, -0.24f), new Vector2(3.02f, -0.30f),
            new Vector2(1.50f, 0.78f), new Vector2(1.35f, -0.42f), new Vector2(1.30f, -0.84f),
            new Vector2(-2.99f, -1.66f), new Vector2(-3.06f, -1.12f), default, default, // on the bar
            default, default, new Vector2(1.66f, -0.60f), new Vector2(3.02f, -0.62f), default, default, default, default, default, default,
        };

        /// <summary>A little ledge on the wall between the front door and the fireplace: the instant camera's place on it, and the album's.</summary>
        public static readonly Vector3 Ledge = new Vector3(-0.10f, 1.20f, Deep), LedgeCam = new Vector3(-0.27f, 1.20f, Deep - 0.085f), LedgeBook = new Vector3(0.06f, 1.20f, Deep - 0.075f);

        /// <summary>Where you switch each of the lamps: the living room's two are switched where they stand, by their bulbs, every other room has a switch on the wall, next to the way in, and the fan's is next to the front door.</summary>
        public static readonly Vector3[] Switches =
        {
            new Vector3(4.32f, 1.52f, -1.12f), new Vector3(-0.12f, 1.13f, 0.62f),
            new Vector3(NookLeft, NookUp + 1.18f, -2.66f), new Vector3(KitchenRight, 1.18f, 1.60f), new Vector3(HallLeft, 1.18f, -2.80f), new Vector3(BedRight, 1.14f, BedWayFar + 0.20f),
            new Vector3(GarageRight, 1.18f, -1.22f), new Vector3(-1.62f, 1.18f, Deep), new Vector3(CellarDoorLeft - 0.16f, 1.18f, StairsFar),
        };
        static Spot Light(Lamp lamp, float fromX, float fromZ, float reach) => new Spot { What = Use.Lights, Lamp = lamp, At = On(Switches[(int)lamp]), From = new Vector2(fromX, fromZ), Reach = reach };

        /// <summary>The sliding door, from the side somebody comes from.</summary>
        static Spot Slides(Vector2 from) => new Spot { What = Use.Yard, At = new Vector2(YardWall, YardWay), From = from, Reach = 0.62f };

        /// <summary>The door to the basement, in the same way.</summary>
        static Spot Down(Vector2 from) => new Spot { What = Use.Cellar, At = new Vector2(CellarDoor, CellarLine), From = from, Reach = 0.50f };

        static Spot Closet => new Spot { What = Use.Wardrobe, At = new Vector2(BedLeft, ClosetStand.y), From = ClosetStand, Reach = 0.75f };
        public static readonly Spot[] Spots =
        {
            Closet, Cabinet, // these two are the first ones: see Furnish
            new Spot { What = Use.Phone, At = new Vector2(-0.12f, 0.10f), From = new Vector2(-0.62f, 0.12f), Reach = 0.7f },
            new Spot { What = Use.Boombox, At = new Vector2(4.30f, -1.85f), From = new Vector2(3.92f, -1.85f), Reach = 0.6f },
            // The two lamps in the living room, and the switches of the other rooms.
            Light(Lamp.Floor, 3.93f, -1.10f, 0.45f), Light(Lamp.Table, -0.62f, 0.62f, 0.45f),
            Light(Lamp.Nook, -0.24f, -2.70f, 0.32f), Light(Lamp.Kitchen, -3.50f, 1.38f, 0.32f), Light(Lamp.Hall, -1.64f, -2.80f, 0.31f), Light(Lamp.Bed, -2.42f, BedWayFar + 0.03f, 0.31f), Light(Lamp.Garage, -5.66f, -1.14f, 0.36f), Light(Lamp.Fan, -1.62f, 2.00f, 0.36f), Light(Lamp.Cellar, -5.36f, -2.96f, 0.36f),
            new Spot { What = Use.Door, At = new Vector2(DoorX, 2.4f), From = Mat, Reach = 0.8f },
            new Spot { What = Use.Shelf, At = new Vector2(ShelfX, -Deep - NookDeep + 0.13f), From = new Vector2(ShelfX, ShelfWalk), Reach = 0.34f, Along = 0.95f },
            new Spot { What = Use.Fridge, At = On(ByCounter(new Vector3(FridgeX, 0f, FridgeFront))), From = FridgeStand, Reach = 0.6f },
            new Spot { What = Use.Catalogue, At = Thing("Catalogue").At, From = ReadFrom, Reach = 0.6f },
            new Spot { What = Use.Camera, At = new Vector2(LedgeCam.x, 2.0f), From = new Vector2(-0.36f, 1.80f), Reach = 0.45f },
            new Spot { What = Use.Album, At = new Vector2(LedgeBook.x, 1.85f), From = new Vector2(0.10f, 1.66f), Reach = 0.45f },
            // The pool table: from any side of it. They walk to whichever is nearest: see PoolSide.
            new Spot { What = Use.Pool, At = new Vector2(PoolX, PoolZ), From = new Vector2(PoolX, PoolZ - 1.02f), Reach = 1.12f, Along = 0.95f },
            Slides(YardIn), Slides(YardOut), Down(CellarIn), Down(CellarOut),
            // The hatch in the garage's ceiling, by its cord and then by the side of the stairs, and the stairs from below and from above.
            new Spot { What = Use.Attic, At = new Vector2(LoftRight, LoftNear + 0.10f), From = new Vector2(-7.40f, LoftZ), Reach = 0.62f },
            new Spot { What = Use.Attic, At = new Vector2(-8.00f, LoftFar), From = new Vector2(-7.95f, -0.95f), Reach = 0.40f, Along = 0.45f, Nth = 1 },
            new Spot { What = Use.Climb, At = LoftFoot + new Vector2(-0.35f, 0f), From = LoftFoot, Reach = 0.60f },
            new Spot { What = Use.Climb, At = LoftTop + new Vector2(0.40f, 0f), From = LoftTop, Reach = 0.62f },
            Stand(0), Stand(1), Stand(2), Stand(3), Stand(4), Stand(5), Stand(6), Stand(7), Stand(8),
        };

        // ------------------------------------------------------------------ the catalogue, and the mail

        /// <summary>The small table at the far end of the kitchen, under the blackboard: its middle, how long it is along that wall, how deep, and how high. The catalogue and the shoebox are on it.</summary>
        public const float TableX = -3.71f, TableZ = 1.89f, TableWide = 0.92f, TableDeep = 0.58f, KitchenTop = 0.66f;
        /// <summary>Where whoever reads the catalogue sits, leaning on the table, where they come from, and which way they face. They go round the stool on its right.</summary>
        public static Vector2 Reads => Thing("ReadStool").At;
        public static Vector2 ReadFrom => Reads + new Vector2(0.20f, -0.32f);
        /// <summary>On the way from there onto the stool, 0 to 1.</summary>
        public static Vector2 OntoStool(float k)
        {
            Vector2 a = ReadFrom, b = Reads + new Vector2(0.46f, -0.02f), c = Reads;
            return a * ((1f - k) * (1f - k)) + b * (2f * k * (1f - k)) + c * (k * k);
        }
        public const float ReadTurn = 0f;
        /// <summary>Where the slot in the front door is while that's shut, and where you stand to put something through it.</summary>
        public static readonly Vector3 MailSlot = new Vector3(DoorX, 0.942f, Deep + 0.015f);
        public static readonly Vector2 MailStand = new Vector2(DoorX, 2.06f);
        /// <summary>Where parcels are left, where you stand to pick one up, and where you open it.</summary>
        public static readonly Vector2 Doorstep = new Vector2(DoorX + 0.12f, 3.02f), LiftStand = new Vector2(DoorX + 0.12f, 2.62f), UnboxStand = new Vector2(-2.06f, 0.78f);
        public const float UnboxTurn = 168f;

        // ------------------------------------------------------------------ the arcade

        /// <summary>How large the arcade cabinet is next to the one in Pixel Clicker's intro, and where its middle is on that one, from front to back.</summary>
        public const float ArcadeSize = 0.82f, ArcadeMid = 0.086f;
        /// <summary>Whoever lives here has one in their bedroom: it's in the catalogue. Where its middle is, and which way it looks. See Furnish.</summary>
        public static bool HasArcade { get; private set; }
        /// <summary>Where you stand to play it, at the first player's stick and buttons, and closer than you would walk. Where you walk up to for that, and which way you face.</summary>
        public static Vector2 ArcadeStand => arcade + Turned(new Vector2(0.19f, 0.635f), arcadeTurn);
        public static Vector2 ArcadeFrom(Vector2 at, float turn) => at + Turned(new Vector2(0.19f, 0.70f), turn);
        public static float ArcadeFace => arcadeTurn + 180f;
        static Spot Cabinet => new Spot { What = Use.Arcade, At = arcade + Turned(new Vector2(0f, 0.25f), arcadeTurn), From = ArcadeFrom(arcade, arcadeTurn), Reach = 0.55f };
        /// <summary>Its glass.</summary>
        public const float ArcadeWide = 0.80f * ArcadeSize, ArcadeTall = 0.45f * ArcadeSize;
        public static Vector3 ArcadeGlass => OnArcade(0f, 1.30f, -0.172f);
        /// <summary>What the first player's stick turns on, the ball on top of it, and the middle of their three buttons.</summary>
        public static Vector3 StickFoot => OnArcade(-0.38f, 1.0f, -0.31f);
        /// <summary>The first of those by itself: on a cabinet that stands at 0 and looks along z.</summary>
        public static readonly Vector3 StickOn = new Vector3(0.38f, 1.0f, ArcadeMid + 0.31f) * ArcadeSize;
        /// <summary>Where the picture is seen from while you play it, in front of the glass and a little above it to see the panel as well, and what's in the middle of that.</summary>
        public static Vector3 ArcadeEyes => OnArcade(0f, 1.20f / ArcadeSize, ArcadeMid - 0.80f / ArcadeSize);
        public static Vector3 ArcadeLook => OnArcade(0f, 1.035f / ArcadeSize, ArcadeMid - 0.212f / ArcadeSize);
        public static Vector3 StickBall => OnArcade(-0.38f, 1.09f, -0.31f);
        public static Vector3 ArcadeButtons => OnArcade(-0.19f, 1.016f, -0.31f);

        /// <summary>A place on the cabinet by the numbers of Pixel Clicker's PixelStudioIntro.cs: to the right of whoever plays, up, and away from them.</summary>
        public static Vector3 OnArcade(float right, float up, float back)
        {
            Vector2 at = arcade + Turned(new Vector2(-right, ArcadeMid - back) * ArcadeSize, arcadeTurn);
            return new Vector3(at.x, up * ArcadeSize, at.y);
        }

        // ------------------------------------------------------------------ the yard

        /// <summary>The backyard behind the sliding door, with its fence all round: from where to where. You walk out into it like into any other room.</summary>
        public const float YardLeft = 4.86f, YardRight = 12.2f, YardNear = -4.4f, YardFar = 5.2f;
        /// <summary>The sliding door: its middle, how wide and how high. Its near half opens and shuts for whoever clicks it, and slides over the far one: see Slider. YardWay: the middle of the way through.</summary>
        public const float YardZ = 0.30f, YardWide = 1.50f, YardTall = 2.06f, YardWay = YardZ - YardWide / 4f;
        /// <summary>Its paving, from the house to here, and from where to where.</summary>
        public const float PatioRight = 8.0f, PatioNear = -2.7f, PatioFar = 2.9f;

        /// <summary>What you walk round out there.</summary>
        public static readonly Placed[] YardThings =
        {
            Put("PicnicTable", 6.55f, -1.45f, 90f, 0.90f, 0.72f), Put("Grill", 5.45f, 2.35f, 90f, 0.40f, 0.30f), Put("LawnChair1", 6.75f, 1.90f, 200f, 0.32f, 0.34f), Put("LawnChair2", 7.55f, 1.62f, 235f, 0.32f, 0.34f),
            Put("Tree", Treehouse.X, Treehouse.Z, 0f, 0.29f, 0.29f, true), Put("Shed", 11.15f, -3.35f, 270f, 1.00f, 0.95f), Put("DogHouse", 8.95f, -3.75f, 10f, 0.42f, 0.50f), Put("Cooler", 5.22f, -0.95f, 90f, 0.30f, 0.18f),
            Put("Pool", 11.25f, -1.15f, 0f, 0.56f, 0.56f, true), Put("Planter", 11.45f, 4.87f, 180f, 0.60f, 0.26f), Put("TrashCans", 5.16f, -3.72f, 90f, 0.52f, 0.25f),
        };

        /// <summary>The middle of the wall between the house and the yard: what's to the right of this is out there.</summary>
        public const float YardWall = (RightWall + YardLeft) / 2f;
        public static bool InYard(Vector2 p, float more = 0f) => p.x > YardWall + more;

        /// <summary>How far somebody at p is from the way through the sliding door.</summary>
        public static float FromYardDoor(Vector2 p) => new Vector2(p.x - YardWall, Mathf.Max(0f, Mathf.Abs(p.y - YardWay) - YardWide / 4f)).magnitude;

        /// <summary>
        /// Whoever heads for the sliding door ends up at the half of it that opens, not with their nose against the other one, and whoever heads for the garage isn't stopped by
        /// their shoulder. way: where they'd go by themselves.
        /// </summary>
        public static Vector2 ToDoor(Vector2 at, Vector2 way) =>
            at.y < -Deep + 1.1f && at.y > StairsNear && Mathf.Abs(at.x - CellarDoor) < 0.5f ? Over(Into(Over(at), Over(way), CellarLine, -Deep - CellarLine, CellarDoor, 0.5f, CellarDoor)) :
            at.x > 0f ? Into(at, way, YardWall, YardLeft - YardWall, YardZ, YardWide / 2f + 0.15f, YardWay) : Into(at, way, GarageWall, GarageWall - GarageRight, GarageWay, (GarageWayFar - GarageWayNear) / 2f + 0.05f, GarageWay);

        /// <summary>The same for a door in a wall that thick, half, around mid, for whoever is no further to its sides than reach. gap: where they get through.</summary>
        static Vector2 Over(Vector2 v) => new Vector2(v.y, v.x);
        static Vector2 Into(Vector2 at, Vector2 way, float wall, float thick, float mid, float reach, float gap)
        {
            float side = at.x > wall ? 1f : -1f, far = Mathf.Abs(at.x - wall), off = at.y - gap;
            if (way.x * side >= 0f || Mathf.Abs(way.y) > -way.x * side * 0.8f || far > 1.1f || Mathf.Abs(at.y - mid) > reach || Mathf.Abs(off) < 0.12f) return way;
            // Right in front of it, along the wall. Further away, slanting towards it.
            Vector2 to = new Vector2(-side * Mathf.Max(0f, far - thick - Body), gap + Mathf.Sign(off) * 0.08f - at.y);
            return to.normalized * way.magnitude;
        }

        // ------------------------------------------------------------------ the garage

        /// <summary>What you walk round in there.</summary>
        public static readonly Placed[] GarageThings =
        {
            Put("PoolTable", PoolX, PoolZ, 0f, PoolHalf, PoolDeep), Put("PoolFeet", PoolX, PoolZ, 0f, PoolFeet, PoolFoot), Put("DrumKit", -9.62f, 1.95f, 140f, 0.62f, 0.62f, true), Put("GuitarAmp", -10.10f, 0.88f, 90f, 0.30f, 0.20f), Put("Guitar", -10.12f, 0.30f, 90f, 0.17f, 0.17f, true),
            Put("Loveseat", -9.90f, -1.50f, 90f, 0.82f, 0.43f), Put("StereoTower", -5.62f, 0.10f, 270f, 0.26f, 0.22f), Put("Beanbag", -5.95f, 1.95f, 235f, 0.40f, 0.40f, true), Put("Bike", -6.90f, GarageNear + 0.32f, 4f, 0.86f, 0.18f),
        };

        public static bool InGarage(Vector2 p, float more = 0f) => p.x < GarageWall - more && p.y > GarageNear - 0.06f && !InAttic(p);

        // ------------------------------------------------------------------ the attic

        public static bool InAttic(Vector2 p) => p.x < GarageLeft + AtticOff / 4f;
        /// <summary>Where a place on the plan really is: the attic is over the garage. y: how high over the floor.</summary>
        public static Vector3 Real(Vector2 p, float y = 0f) => InAttic(p) ? new Vector3(p.x - AtticOff, AtticUp + y, p.y) : new Vector3(p.x, y, p.y);
        /// <summary>And the other way round: a place on the attic's floor, on the plan.</summary>
        public static Vector2 OnPlan(float x, float z) => new Vector2(x + AtticOff, z);
        /// <summary>Somewhere under the roof, really.</summary>
        public static bool Upstairs(Vector3 p) => p.y > GarageTall + 0.11f && p.x > GarageLeft - 0.05f && p.x < GarageWall && p.z > GarageNear - 0.06f && p.z < GarageFar + 0.05f;
        /// <summary>How high the roof is over the attic's floor there, really.</summary>
        public static float RoofAt(float x) => AtticRidge - (AtticRidge - AtticKnee) * Mathf.Abs(x - AtticMid) / ((GarageRight - GarageLeft) / 2f);

        /// <summary>The way between two spots, one up there and one not, goes through the hole in the floor. gap: where.</summary>
        public static bool ThroughLoft(Vector3 from, Vector3 to, out Vector3 gap)
        {
            gap = Vector3.Lerp(from, to, (from.y - AtticUp) / (from.y - to.y));
            return gap.x > LoftLeft && gap.x < LoftRight && gap.z > LoftNear && gap.z < LoftFar;
        }

        /// <summary>The nine places for a trophy, really: four boxes along either side, and the stand under the round window. How high each is over the floor, and which way it faces.</summary>
        public const int Stands = 9;
        public static Vector3 StandAt(int n) => n == Stands - 1 ? new Vector3(AtticMid, AtticUp + 0.30f, 1.72f) : new Vector3(n < 4 ? GarageLeft + 0.50f : GarageRight - 0.50f, AtticUp + 0.50f, -0.42f + 0.86f * (n % 4));
        public static float StandTurn(int n) => n == Stands - 1 ? 180f : n < 4 ? 90f : 270f;
        static Spot Stand(int n)
        {
            Vector3 at = StandAt(n);
            Vector2 on = OnPlan(at.x, at.z);
            return new Spot { What = Use.Trophy, Nth = n, At = on, From = on + Turned(new Vector2(0f, n == Stands - 1 ? 0.92f : 0.54f), StandTurn(n)), Reach = n == Stands - 1 ? 0.62f : 0.42f };
        }

        /// <summary>What you walk round up there, on the plan: the rail round the hole, the boxes the trophies stand on, and what's always been there.</summary>
        public static readonly Placed[] AtticThings =
        {
            Up("AtticRail", -8.515f, LoftZ, 0.765f, 0.465f), Up("AtticStage", AtticMid, 1.72f, 0.60f, 0.60f, true),
            Up("AtticBox0", -9.90f, -0.42f, 0.25f, 0.33f), Up("AtticBox1", -9.90f, 0.44f, 0.25f, 0.33f), Up("AtticBox2", -9.90f, 1.30f, 0.27f, 0.27f), Up("AtticBox3", -9.90f, 2.16f, 0.25f, 0.33f),
            Up("AtticBox4", -5.80f, -0.42f, 0.25f, 0.33f), Up("AtticBox5", -5.80f, 0.44f, 0.25f, 0.33f), Up("AtticBox6", -5.80f, 1.30f, 0.25f, 0.33f), Up("AtticBox7", -5.80f, 2.16f, 0.27f, 0.27f),
            Up("AtticXmas", -6.14f, -2.17f, 0.66f, 0.30f), Up("AtticCarton", -5.72f, -1.45f, 0.27f, 0.24f), Up("AtticRecords", -9.98f, -2.18f, 0.20f, 0.18f), Up("AtticCarpets", -10.10f, -1.27f, 0.10f, 0.14f),
        };
        static Placed Up(string name, float x, float z, float halfX, float halfZ, bool round = false) => Put(name, x + AtticOff, z, 0f, halfX, halfZ, round);

        /// <summary>The way from one spot to another, on either side of the kitchen's wall, goes through the doorway. gap: where.</summary>
        public static bool ThroughGarageDoor(Vector3 from, Vector3 to, out Vector3 gap)
        {
            gap = Vector3.Lerp(from, to, (from.x - GarageWall) / (from.x - to.x));
            return gap.y < GarageWayTall && gap.z > GarageWayNear && gap.z < GarageWayFar;
        }

        static readonly Vector2[] poolSides = { new Vector2(PoolX + 1.12f, PoolZ - 1.08f), new Vector2(PoolX + 1.12f, PoolZ + 1.08f), new Vector2(PoolX - 1.04f, PoolZ + 1.06f), new Vector2(PoolX - 1.04f, PoolZ - 1.06f) };
        /// <summary>Four places next to the pool table, one by each corner: where they step up to it, and where whoever's turn it isn't waits.</summary>
        public const int PoolSides = 4;
        public static Vector2 PoolSide(int n) => poolSides[n];
        /// <summary>The one that's nearest from there.</summary>
        public static Vector2 PoolSide(Vector2 from)
        {
            Vector2 best = poolSides[0];
            foreach (var p in poolSides) if ((p - from).sqrMagnitude < (best - from).sqrMagnitude) best = p;
            return best;
        }

        // ------------------------------------------------------------------ the basement

        /// <summary>On the stairs to the basement, landing and all.</summary>
        public static bool OnStairs(Vector2 p) => p.y < CellarLine && p.y > (StairsNear + BedFar) / 2f && p.x < StairsRight + 0.05f;
        /// <summary>In the basement itself, which lies elsewhere on the plan: see Under.</summary>
        public static bool InCellar(Vector2 p) => p.y < -Under / 2f;
        /// <summary>Either of them: past the door in the kitchen's near wall.</summary>
        public static bool Below(Vector2 p) => OnStairs(p) || InCellar(p);

        /// <summary>From the plan to the room, and back: only the basement and the treehouse aren't where the plan has them. Back from the treehouse it's Treehouse.OnPlan.</summary>
        public static Vector3 World(Vector2 p, float up = 0f) => new Vector3(InAttic(p) ? p.x - AtticOff : p.x, up, InCellar(p) ? p.y + Under : Treehouse.In(p) ? p.y - Treehouse.Over : p.y);
        public static Vector2 OnPlan(Vector3 p) => new Vector2(p.x, p.y < CellarRoof + 0.1f && p.z > CellarLine && p.x < GarageWall ? p.z - Under : p.z);

        /// <summary>Where a step from one place to another ends on the plan: over the line at the foot of the stairs it goes on in the basement, or the other way round. So it does at the foot of the treehouse's.</summary>
        public static Vector2 Crossed(Vector2 from, Vector2 to)
        {
            if (InYard(from)) return Treehouse.Crossed(from, to);
            if (InCellar(from)) { if (to.y < CellarLine - Under) to.y += Under; }
            else if (to.y > CellarLine && to.x < StairsFoot && OnStairs(from)) to.y -= Under;
            return to;
        }

        /// <summary>A place, as whoever stands at the other one would get there in a straight line: across that line it's right next to them, whatever the plan says.</summary>
        public static Vector2 From(Vector2 at, Vector2 to)
        {
            if (Treehouse.In(at) || Treehouse.In(to)) return Treehouse.From(at, to);
            if (InCellar(at) && OnStairs(to)) to.y -= Under;
            else if (OnStairs(at) && InCellar(to)) to.y += Under;
            return to;
        }

        /// <summary>How low the floor is there: down the stairs it goes from one step to the next the way feet do.</summary>
        static float Down(float x, float z)
        {
            if (z < -Under / 2f) return CellarFloor;
            float k = (StairsLip - x) / Tread + 0.5f, n = Mathf.Floor(k), t = Mathf.Clamp01((k - n - 0.15f) / 0.7f);
            return CellarFloor / Steps * Mathf.Clamp(n + t * t * (3f - 2f * t), 0f, Steps);
        }

        /// <summary>How high it is over the stairs: the ceiling comes down with them.</summary>
        public static float StairsRoof(float x) => x > StairsTip ? StairsTall : Mathf.Max(CellarRoof, StairsTall - (StairsTip - x) * (StairsTall - CellarRoof) / (StairsTip - StairsFoot));
        public const float StairsTall = 2.15f, StairsTip = -4.95f;

        /// <summary>What you walk round in the basement: the shelves, the post in the middle, the furnace and the hot water. What's piled up on its floor is in Stowed.</summary>
        public static readonly Placed[] CellarThings =
        {
            Put("ShelvesFar", -7.72f, 2.38f - Under, 180f, 1.11f, 0.29f), Put("ShelvesRight", -5.62f, 1.24f - Under, 270f, 1.11f, 0.29f), Put("Post", -7.30f, 0.05f - Under, 0f, 0.10f, 0.10f, true),
            Put("Furnace", -9.98f, 2.26f - Under, 180f, 0.32f, 0.37f), Put("Heater", -9.26f, 2.39f - Under, 180f, 0.24f, 0.24f, true),
        };
        public static Placed[] Stowed { get; private set; } = new Placed[0];
        /// <summary>What's kept down there has changed: see Storeroom.</summary>
        public static void Stow(ulong kept)
        {
            Stowed = Storeroom.Piles(kept);
            lock (ends) ends.Clear();
        }

        /// <summary>The way from one spot to another, on either side of the kitchen's near wall, goes through the door to the basement. gap: where.</summary>
        public static bool ThroughCellarDoor(Vector3 from, Vector3 to, out Vector3 gap)
        {
            gap = Vector3.Lerp(from, to, (from.z - CellarLine) / (from.z - to.z));
            return gap.y > 0f && gap.y < CellarDoorTall && gap.x > CellarDoorLeft && gap.x < CellarDoorRight;
        }

        // ------------------------------------------------------------------ the nook

        /// <summary>Along here you get by between the table and the shelf.</summary>
        const float ShelfWalk = -Deep - NookDeep + 0.515f;
        /// <summary>The bench along its back wall, where you watch: its middle, and how deep it is.</summary>
        const float BenchX = 3.04f, BenchDeep = 0.52f, BenchZ = -Deep - NookDeep + BenchDeep / 2f;

        /// <summary>How high the floor of a room is, without what lies on it: only the nook's is a step up.</summary>
        public static float Step(float x, float z) => InNook(new Vector2(x, z)) ? NookUp : Below(new Vector2(x, z)) ? Down(x, z) : x > YardWall ? Treehouse.High(new Vector2(x, z)) : 0f;

        public static bool InNook(Vector2 p, float more = 0f) => p.y < -Deep - more && p.x > NookLeft && p.x < NookRight;
        public static bool InKitchen(Vector2 p, float more = 0f) => p.x < -Wide - more && p.x > GarageWall && p.y > -Deep - 0.06f;

        // ------------------------------------------------------------------ the hallway

        /// <summary>The middle of the walls on both sides of the hallway: the one to the bedroom, and the one to the nook and the bathroom.</summary>
        public const float BedWall = (HallLeft + BedRight) / 2f, BathWall = -0.70f;

        public static bool InHall(Vector2 p, float more = 0f) => p.y < -Deep - more && p.x > BedWall && p.x < BathWall;
        public static bool InBedroom(Vector2 p, float more = 0f) => p.y < -Deep - 0.06f && p.x < BedWall - more && !Below(p);

        /// <summary>The way from one spot to another, on either side of the wall to the yard, goes through the sliding door, glass or not. gap: where.</summary>
        public static bool ThroughYardDoor(Vector3 from, Vector3 to, out Vector3 gap)
        {
            gap = Vector3.Lerp(from, to, (from.x - YardWall) / (from.x - to.x));
            return gap.y < YardTall && Mathf.Abs(gap.z - YardZ) < YardWide / 2f;
        }

        /// <summary>From one of the two spots you can see the other: nothing counts but the walls between the rooms.</summary>
        public static bool Sees(Vector3 from, Vector3 to)
        {
            Vector3 gap;
            bool low = Below(OnPlan(from)), under = Below(OnPlan(to));
            if (low && under)
            {
                if (from.z > CellarLine == to.z > CellarLine) return true;
                gap = Vector3.Lerp(from, to, (from.z - CellarLine) / (from.z - to.z)); // under the beam at the foot of the stairs
                return gap.y < CellarRoof && gap.x > StairsLeft && gap.x < StairsOpen;
            }
            if (low != under) // up the stairs and through the door
            {
                if (from.z > CellarLine == to.z > CellarLine || !ThroughCellarDoor(from, to, out gap)) return false;
                gap.z = -Deep;
                if (low) from = gap; else to = gap;
            }
            bool out_ = Upstairs(from);
            if (out_ && Upstairs(to)) return true;
            if (out_ != Upstairs(to)) // up or down the hatch, whether it's shut or not
            {
                if (!ThroughLoft(from, to, out gap)) return false;
                if (out_) from = gap; else to = gap;
            }
            out_ = from.x > YardWall;
            if (out_ && to.x > YardWall) return true;
            if (out_ != to.x > YardWall) // through the glass, or the open door
            {
                if (!ThroughYardDoor(from, to, out gap)) return false;
                if (out_) from = gap; else to = gap;
            }
            out_ = from.x < GarageWall && from.z > -Deep - 0.06f;
            bool other = to.x < GarageWall && to.z > -Deep - 0.06f;
            if (out_ && other) return true;
            if (out_ != other)
            {
                if (from.x < GarageWall == to.x < GarageWall || !ThroughGarageDoor(from, to, out gap)) return false; // or it's from the bedroom, which goes on past that wall
                if (out_) from = gap; else to = gap;
            }
            if (from.z < -Deep != to.z < -Deep) // what the nook and the hallway are behind
            {
                gap = Vector3.Lerp(from, to, (from.z + Deep) / (from.z - to.z));
                if (!(gap.x > NookLeft && gap.x < NookRight && gap.y < NookOpen || gap.x > HallLeft && gap.x < HallRight && gap.y < HallTall)) return false;
            }
            bool Through(float x) { bool is_ = from.x < x != to.x < x; gap = is_ ? Vector3.Lerp(from, to, (from.x - x) / (from.x - to.x)) : default; return is_; }
            if (Through(-Wide) && gap.z > -Deep && (gap.y > HatchTall || !(gap.z > WayNear && gap.z < WayFar || gap.y > BarTop && gap.z > HatchNear && gap.z < HatchFar))) return false;
            if (Through(BathWall) && gap.z < -Deep) return false;
            return !(Through(BedWall) && gap.z < -Deep && (gap.y > BedWayTall || gap.z < BedWayNear || gap.z > BedWayFar));
        }

        // ------------------------------------------------------------------ the kitchen

        /// <summary>
        /// The fridge, the stove and what's between them stand along the far side. They have numbers of their own: x along the counter,
        /// from right to left for whoever stands in front of it, z out from it. This is where (0, 0) of those is in the room, and which way z goes.
        /// </summary>
        public const float CounterX = -1.01f, CounterZ = -1.39f, CounterTurn = 90f;
        /// <summary>Where the worktop ends on the left. On the right it ends at the fridge.</summary>
        public const float CounterEnd = -0.22f;
        /// <summary>From the counter's own numbers to the room's.</summary>
        public static Vector3 ByCounter(Vector3 own) => new Vector3(CounterX + own.z, own.y, CounterZ - own.x);
        static Vector2 On(Vector3 p) => new Vector2(p.x, p.z);

        /// <summary>The middle of the fridge, and its door: how wide, how high it begins and ends, and how far it opens in degrees. It turns on the side by the end wall.</summary>
        public const float FridgeX = -2.61f, FridgeFront = -3.54f, FridgeWide = 0.60f, FridgeLow = 0.10f, FridgeTall = 1.55f, FridgeTurn = 84f;
        /// <summary>The top of the worktop, and the microwave on it: its middle, and what of its front opens.</summary>
        public const float WorkTop = 0.86f, MicroX = -2.045f, MicroFront = -3.64f, MicroWide = 0.44f, MicroTall = 0.26f, MicroLeaf = 0.31f, MicroTurn = 96f;
        /// <summary>Where you stand to open the fridge, at the microwave, and where you eat, and which way you look then, out over the bar. CookTurn: with your face to the fridge and the stove.</summary>
        public static Vector2 FridgeStand => On(ByCounter(new Vector3(FridgeX + 0.33f, 0f, -3.02f)));
        public static Vector2 MicroStand => On(ByCounter(new Vector3(MicroX - 0.035f, 0f, -3.27f)));
        public static readonly Vector2 EatStand = new Vector2(-4.02f, 0.60f);
        public const float EatTurn = 130f, CookTurn = CounterTurn + 180f;

        /// <summary>What the two doors turn on, by the counter's own numbers. Shut, they reach from there to the left and to the right, for whoever stands in front.</summary>
        public static readonly Vector3 FridgeHinge = new Vector3(FridgeX - FridgeWide / 2f + 0.012f, 0f, FridgeFront - 0.05f), MicroHinge = new Vector3(MicroX + MicroWide / 2f - 0.010f, WorkTop + 0.012f, MicroFront - 0.014f);

        /// <summary>The fridge's handle, with its door that far open, 0 to 1. And where you pull at the microwave's.</summary>
        public static Vector3 FridgeHandle(float open)
        {
            float a = FridgeTurn * open * Mathf.Deg2Rad, along = FridgeWide - 0.075f, out_ = 0.092f;
            return ByCounter(FridgeHinge + new Vector3(Mathf.Cos(a) * along - Mathf.Sin(a) * out_, 0.98f, Mathf.Sin(a) * along + Mathf.Cos(a) * out_));
        }
        public static readonly Vector3 MicroHandle = ByCounter(MicroHinge + new Vector3(-MicroLeaf + 0.03f, MicroTall * 0.45f, 0.03f));

        /// <summary>How high the fridge's three shelves are, and how far apart things stand on them.</summary>
        public static readonly float[] FridgeShelves = { 1.13f, 0.84f, 0.55f };
        public const float FridgeStep = 0.25f, FridgeZ = -3.76f;
        /// <summary>Where a dish stands in there: two on every shelf, the first one at the top, on the left for whoever looks in.</summary>
        public static Vector3 OnShelf(Food food) => ByCounter(Shelved(food));
        static Vector3 Shelved(Food food)
        {
            int i = Mathf.Clamp((int)food - 1, 0, 5);
            return new Vector3(FridgeX + (0.5f - i % 2) * FridgeStep, FridgeShelves[i / 2], FridgeZ);
        }
        /// <summary>Where the hand goes for it, where a plate stands in the microwave (by the counter's own numbers, and in the room), and where a hand puts something onto that.</summary>
        public static Vector3 InFridge(Food food) => ByCounter(Shelved(food) + new Vector3(0f, 0.07f, 0.06f));
        public static readonly Vector3 OwnPlate = new Vector3(MicroX + 0.055f, WorkTop + 0.045f, MicroFront - 0.15f), MicroPlate = ByCounter(OwnPlate), InMicro = ByCounter(OwnPlate + new Vector3(0f, 0.045f, 0.05f));

        /// <summary>Where they stand while they get something to eat and eat it.</summary>
        public static Vector2 Snacks(Food food, float clock)
        {
            if (clock < Kitchen.OpenAt - 0.05f) return FridgeStand;
            if (clock < Kitchen.GrabAt + 0.05f) return On(ByCounter(new Vector3(Shelved(food).x + 0.16f, 0f, -3.27f)));
            if (clock < Kitchen.ShutAt - 0.1f) return FridgeStand;
            return clock < Kitchen.EatsAt(food) - 0.1f ? MicroStand : EatStand;
        }

        /// <summary>The board for the cups, over the hatch: its middle, against the wall.</summary>
        public static readonly Vector3 CupBoard = new Vector3(-Wide, 2.13f, -0.89f);

        // ------------------------------------------------------------------ the games on the table

        /// <summary>How high the table is for whoever sits at it, and in the room, where it stands on the nook's floor; how high above it the rack's holes begin, from one hole to the next, and how big a disc is.</summary>
        public const float TableHigh = 0.54f, TableTop = NookUp + TableHigh, RackFoot = 0.034f, RackStep = 0.043f, DiscRound = 0.0195f, DiscThick = 0.0115f;

        /// <summary>A place in the rack. It stands across the table, its columns from the wall into the room.</summary>
        public static Vector3 Hole(int column, float row) => new Vector3(NookX, TableTop + RackFoot + (row + 0.5f) * RackStep, NookZ + (column - (Four.Wide - 1) * 0.5f) * RackStep);

        /// <summary>The first four boxes to pick from stand side by side on the third board of the shelf: how far apart, how high up on the shelf and in the room, where, and how large their boxes are.</summary>
        public const float BoxStep = 0.44f, BoxHigh = 0.8245f, BoxUp = NookUp + BoxHigh, BoxOut = -Deep - NookDeep + 0.16f, BoxWide = 0.38f, BoxTall = 0.27f;

        /// <summary>Where a game stands on the shelf: the middle of its underside. The first one is on the left for whoever looks at it.</summary>
        public static Vector3 Box(int toy) => new Vector3(ShelfX + (toy == ToyBox.Blocks ? -TowerOut : (1.5f - toy) * BoxStep), BoxUp, BoxOut);
        /// <summary>The Wobbly Tower's box is tall and narrow, and stands at the right end of the board: how far out, and how large it is.</summary>
        public const float TowerOut = 0.985f, TowerWide = 0.115f, TowerDeep = 0.105f, TowerTall = 0.32f;
        /// <summary>How wide, high and deep a box is.</summary>
        public static Vector3 BoxSize(int toy) => toy == ToyBox.Blocks ? new Vector3(TowerWide, TowerTall, TowerDeep) : new Vector3(BoxWide, BoxTall, 0.055f);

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

        /// <summary>How high the rug is, and half of how wide and deep. It's oval.</summary>
        public const float RugTop = 0.0150f, RugWide = 1.50f, RugDeep = 1.25f;
        static Vector2 rug = Thing("Rug").At; // see Arrange
        static float rugSin, rugCos = 1f, rugSize = 1f;

        /// <summary>How high the floor is at a place: the rug lies on the carpet, and the nook is a step up. edge: how far from there that begins to rise, for something large.</summary>
        public static float Ground(float x, float z, float edge = 0.02f)
        {
            if (x < StairsRight + 0.05f && z < CellarLine && Below(new Vector2(x, z))) return Down(x, z);
            if (x > YardWall) return Treehouse.High(new Vector2(x, z));
            if (z < -Deep + edge * 2f && x > NookLeft && x < NookRight) return z < -Deep ? NookUp : x < NookWay ? NookUp * Mathf.Clamp01((-Deep - z) / (edge * 2f) + 1f) : 0f;
            x -= rug.x; z -= rug.y;
            float a = (x * rugCos - z * rugSin) / RugWide, b = (x * rugSin + z * rugCos) / RugDeep;
            float inside = (rugSize - Mathf.Sqrt(a * a + b * b)) * RugDeep;
            return RugTop * Mathf.Clamp01(inside / edge + 1f);
        }

        /// <summary>What whoever lives here has put into the bedroom, for everybody who walks about. The way from its door to the closet is free: Nest sees to that.</summary>
        public static Placed[] Furnished { get; private set; } = new Placed[0];

        /// <summary>room: how it's been built, or null for the way it was at first.</summary>
        public static void Furnish(Placed[] all, Plan room = null)
        {
            Furnished = all;
            Room = room ?? Plan.Start;
            int i = Array.FindIndex(all, t => t.Name == Furniture.Cabinet);
            HasArcade = i >= 0;
            arcade = HasArcade ? all[i].At : Nowhere; arcadeTurn = HasArcade ? all[i].Turn : 0f;
            Spots[0] = Closet; Spots[1] = Cabinet;
            lock (ends) ends.Clear();
            Trail.Forget();
        }

        // ------------------------------------------------------------------ what the dev mode has moved

        // How it was built.
        static readonly Placed[] things0 = (Placed[])Things.Clone(), litter0 = (Placed[])Litter.Clone();
        static readonly Seat[] seats0 = (Seat[])Seats.Clone();
        static readonly Vector2[] slack0 = (Vector2[])Slack.Clone();
        static readonly Spot[] spots0 = (Spot[])Spots.Clone();
        static Placed[] stands = Things; // all that's in somebody's way outside the bedroom: the same as Things, until somebody puts something there
        /// <summary>You can't walk where you could when it was built, or the other way round.</summary>
        static bool arranged;

        /// <summary>Who sits on what, and what's to be done at it: all of that goes with it.</summary>
        static readonly (string name, int[] seats, Use what)[] uses =
        {
            ("Couch", new[] { 4, 5, 6 }, Use.None), ("Beanbag", new[] { 3 }, Use.None), ("Loveseat", new[] { 13, 14 }, Use.None), ("SofaTable", new int[0], Use.Phone), ("Shelf", new int[0], Use.Boombox),
            ("SofaTable", new int[0], Use.Lights), ("FloorLamp", new int[0], Use.Lights), // each its own lamp
        };
        public static bool Uses(string name) { foreach (var u in uses) if (u.name == name) return true; return false; }

        /// <summary>One of Things, the way it was built.</summary>
        public static bool IsThing(string name, out Placed was)
        {
            foreach (var t in things0) if (t.Name == name) { was = t; return true; }
            was = default;
            return false;
        }

        /// <summary>The lobby, the way somebody has arranged it: where everybody walks and sits, and what they walk round. Null: the way it was built.</summary>
        public static void Arrange(Decor all)
        {
            things0.CopyTo(Things, 0); litter0.CopyTo(Litter, 0); seats0.CopyTo(Seats, 0); slack0.CopyTo(Slack, 0); spots0.CopyTo(Spots, 0);
            Spots[0] = Closet; Spots[1] = Cabinet;
            rug = Thing("Rug").At; rugSin = 0f; rugCos = rugSize = 1f;
            var more = new List<Placed>();
            bool was = arranged;
            arranged = false;
            if (all != null)
                foreach (var p in all.All)
                {
                    if (!p.Own || !p.Changed) { if (!p.Own && p.InTheWay) more.Add(p.Placed); continue; }
                    string name = p.Of.Name;
                    var home = p.Of.Home;
                    float turn = Mathf.DeltaAngle(home.Turn, p.Now.Turn);
                    Vector2 There(Vector2 at) => p.Now.Spot + Turned(at - home.Spot, turn) * p.Now.Size;
                    int i = Array.FindIndex(Things, t => t.Name == name);
                    bool blocks = p.InTheWay;
                    if (i >= 0)
                    {
                        var t = Things[i];
                        arranged |= t.Half != Vector2.zero || blocks;
                        if (blocks && t.Half == Vector2.zero) t.Half = p.Placed.Half;
                        else if (!blocks) t.Half = Vector2.zero;
                        else if (p.Moved) t.Half = new Vector2(Mathf.Min(t.Half.x, p.Of.Half.x), Mathf.Min(t.Half.y, p.Of.Half.z)) * p.Now.Size; // what a thing is baked with doesn't come along
                        t.At = p.Now.Spot; t.Turn = p.Now.Turn;
                        Things[i] = t;
                    }
                    else if (blocks) more.Add(p.Placed);
                    if (name == "Rug") { rug = p.Now.Spot; rugSin = Mathf.Sin(p.Now.Turn * Mathf.Deg2Rad); rugCos = Mathf.Cos(p.Now.Turn * Mathf.Deg2Rad); rugSize = p.Gone ? -1f : p.Now.Size; }
                    // Two cans are the same soda: the second one has a 2 after its name.
                    int nth = name.EndsWith("2") ? 1 : 0;
                    for (int k = 0; k < Litter.Length; k++)
                    {
                        if (litter0[k].Name != (nth > 0 ? name.Substring(0, name.Length - 1) : name) || nth-- > 0) continue;
                        Litter[k].At = p.Gone || p.Now.At.y > 0.1f ? new Vector2(99f, 99f) : p.Now.Spot;
                        Litter[k].Turn = p.Now.Turn; Litter[k].Half *= p.Now.Size;
                        break;
                    }
                    foreach (var u in uses)
                    {
                        if (u.name != name) continue;
                        foreach (int n in u.seats)
                        {
                            Seats[n].At = There(seats0[n].At); Seats[n].From = There(seats0[n].From); Seats[n].Turn = Mathf.DeltaAngle(0f, seats0[n].Turn + turn);
                            Slack[n] = There(slack0[n]);
                        }
                        for (int n = 0; n < Spots.Length; n++) if (u.what != Use.None && Spots[n].What == u.what && (u.what != Use.Lights || Spots[n].Lamp == (name == "FloorLamp" ? Lamp.Floor : Lamp.Table))) { Spots[n].At = There(spots0[n].At); Spots[n].From = There(spots0[n].From); }
                    }
                }
            arranged |= more.Count > 0;
            stands = Things;
            if (more.Count > 0) { more.InsertRange(0, Things); stands = more.ToArray(); }
            if (arranged || was) { lock (ends) { ends.Clear(); apart = null; } Trail.Forget(); } // what was measured round the things where they stood before doesn't hold any more
            if (!arranged) return;
            // Something stands where they'd get up to: next to that will do.
            for (int i = 0; i < Seats.Length; i++) if (!Reaches(Seats[i].From) && Trail.House.Out(Seats[i].From) is var next && (next - Seats[i].From).magnitude < 0.45f) Seats[i].From = next;
        }

        /// <summary>From the front door you get to right about there.</summary>
        public static bool Reaches(Vector2 p) => Trail.House.Reaches(p);

        public static Vector2 Turned(Vector2 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return new Vector2(v.x * c + v.y * s, v.y * c - v.x * s); // clockwise from above
        }

        /// <summary>Moves p out of the walls and everything that stands around. Outdoors: may stand in the doorway.</summary>
        public static Vector2 Clear(Vector2 p, float body = Body, bool outdoors = false)
        {
            Vector2 at = p;
            bool yard = InYard(p);
            if (Below(p))
            {
                for (int round = 0; round < 4; round++)
                {
                    if (InCellar(p)) { foreach (var t in CellarThings) p = Out(p, t, body); foreach (var t in Stowed) p = Out(p, t, body); }
                    p = Inside(p, body, false, false);
                }
                return p;
            }
            if (Treehouse.In(p))
            {
                for (int round = 0; round < 4; round++)
                {
                    foreach (var t in Treehouse.Things) p = Out(p, t, body);
                    p = Treehouse.Inside(p, body);
                }
                return p;
            }
            for (int round = 0; round < 4; round++) // out of one thing can be into the next
            {
                foreach (var t in stands) p = Out(p, t, body);
                if (InBedroom(p)) foreach (var t in Furnished) p = Out(p, t, body);
                if (yard) { foreach (var t in YardThings) p = Out(p, t, body); p = Treehouse.Beside(p, body); }
                if (InGarage(p)) foreach (var t in GarageThings) p = Out(p, t, body);
                if (InAttic(p)) foreach (var t in AtticThings) p = Out(p, t, body);
                p = Inside(p, body, outdoors, yard);
            }
            // Between two things of theirs that stand close together there may be no way out by the shortest way.
            if (Furnished.Length > 0 && InBedroom(p)) return Blocked(p, body) ? Trail.Free(at) : p;
            return arranged && !outdoors && !InAttic(p) && Blocked(p, body) ? Trail.House.Out(at) : p;
        }

        /// <summary>Out of one thing.</summary>
        static Vector2 Out(Vector2 p, in Placed t, float body)
        {
            if (t.Half == Vector2.zero) return p;
            if (t.Round)
            {
                Vector2 off = p - t.At;
                float far = off.magnitude, need = t.Half.x + body;
                return far < need ? t.At + (far > 1e-4f ? off / far : Vector2.down) * need : p;
            }
            Vector2 q = Turned(p - t.At, -t.Turn), near = new Vector2(Mathf.Clamp(q.x, -t.Half.x, t.Half.x), Mathf.Clamp(q.y, -t.Half.y, t.Half.y)), away = q - near;
            float d = away.magnitude;
            if (d >= body) return p;
            if (d > 1e-4f) q = near + away / d * body;
            else // right inside it: out by the shortest way
            {
                float sx = t.Half.x - Mathf.Abs(q.x), sz = t.Half.y - Mathf.Abs(q.y);
                if (sx < sz) q.x = Mathf.Sign(q.x) * (t.Half.x + body); else q.y = Mathf.Sign(q.y) * (t.Half.y + body);
            }
            return t.At + Turned(q, t.Turn);
        }

        /// <summary>The nearest place that's in one of the rooms, or on the way from one into the next. Those ways reach into both of them. yard: they're out there, or whoever leans on the wall would end up on the other side of it.</summary>
        static Vector2 Inside(Vector2 p, float body, bool outdoors, bool yard)
        {
            Vector2 Within(float x0, float x1, float z0, float z1) => new Vector2(Mathf.Clamp(p.x, x0 + body, x1 - body), Mathf.Clamp(p.y, z0 + body, z1 - body));
            if (InAttic(p)) return Within(AtticOff + AtticMid - AtticHead, AtticOff + AtticMid + AtticHead, GarageNear, GarageFar);
            Vector2 best = yard ? Within(YardLeft, YardRight, YardNear, YardFar) : Within(-Wide, RightWall, -Deep, Deep);
            void Or(Vector2 q) { if ((q - p).sqrMagnitude < (best - p).sqrMagnitude) best = q; }
            if (InCellar(p))
            {
                best = Within(GarageLeft, GarageRight, GarageNear - Under, GarageFar - Under);
                Or(Within(StairsLeft, StairsFoot - 0.08f, StairsFar - 1f - Under, GarageNear + 0.8f - Under));
                return best;
            }
            if (OnStairs(p))
            {
                best = Within(StairsLeft, StairsRight - 0.10f, StairsNear, StairsFar);
                Or(Within(StairsLeft, StairsFoot - 0.08f, StairsNear, -Deep + 1f));
                Or(Within(CellarDoorLeft, CellarDoorRight, StairsNear, -Deep + 1f));
                return best;
            }
            Or(Within(RightWall - 0.6f, YardLeft + 0.6f, YardZ - YardWide / 2f, YardZ));
            if (yard) return best;
            Or(Within(NookLeft, NookRight, -Deep - NookDeep, -Deep + 1f));
            Or(Within(KitchenLeft, KitchenRight, KitchenNear, KitchenFar));
            Or(Within(KitchenRight - 0.6f, -Wide + 0.6f, WayNear, WayFar));
            Or(Within(GarageLeft, GarageRight, GarageNear, GarageFar));
            Or(Within(GarageRight - 0.6f, KitchenLeft + 0.6f, GarageWayNear, GarageWayFar));
            Or(Within(CellarDoorLeft, CellarDoorRight, StairsNear, -Deep + 1f));
            Or(Within(HallLeft, HallRight, HallEnd, -Deep + 1f));
            Or(Within(BedLeft, BedRight, BedNear, BedFar));
            Or(Within(BedRight - 0.6f, HallLeft + 0.6f, BedWayNear, BedWayFar));
            if (outdoors) Or(Within(DoorX - DoorWide / 2f - 0.1f, DoorX + DoorWide / 2f + 0.1f, Deep - 1f, Porch.y + body));
            return best;
        }

        /// <summary>Somebody there would be in a wall or in something that stands around.</summary>
        public static bool Blocked(Vector2 p, float body = Body)
        {
            if (Treehouse.In(p))
            {
                foreach (var t in Treehouse.Things) if (Hits(p, t, body - 0.003f)) return true;
                return (Treehouse.Inside(p, body) - p).sqrMagnitude > 1e-5f;
            }
            if ((Inside(p, body, false, InYard(p)) - p).sqrMagnitude > 1e-5f) return true;
            if (Below(p))
            {
                if (InCellar(p)) { foreach (var t in CellarThings) if (Hits(p, t, body - 0.003f)) return true; foreach (var t in Stowed) if (Hits(p, t, body - 0.003f)) return true; }
                return false;
            }
            foreach (var t in stands) if (Hits(p, t, body - 0.003f)) return true;
            if (InBedroom(p)) foreach (var t in Furnished) if (Hits(p, t, body - 0.003f)) return true;
            if (InYard(p)) { foreach (var t in YardThings) if (Hits(p, t, body - 0.003f)) return true; if ((Treehouse.Beside(p, body - 0.003f) - p).sqrMagnitude > 1e-5f) return true; }
            if (InGarage(p)) foreach (var t in GarageThings) if (Hits(p, t, body - 0.003f)) return true;
            if (InAttic(p)) foreach (var t in AtticThings) if (Hits(p, t, body - 0.003f)) return true;
            return false;
        }

        static bool Hits(Vector2 p, in Placed t, float need)
        {
            if (t.Half == Vector2.zero) return false;
            float reach = need + (t.Round ? t.Half.x : t.Half.x + t.Half.y);
            return Mathf.Abs(p.x - t.At.x) < reach && Mathf.Abs(p.y - t.At.y) < reach && t.Off(p) < need;
        }

        // ------------------------------------------------------------------ the way from one place to another

        /// <summary>Corners to turn at: with these, there's a way from everywhere to everywhere that's made of straight lines.</summary>
        static readonly Vector2[] corners = Treehouse.Corners.Concat(new[]
        {
            // Along behind the couch and the long table, from the front door to the hallway.
            new Vector2(-1.98f, 0.60f), new Vector2(-2.10f, 1.10f), new Vector2(-1.40f, -1.40f), new Vector2(-0.58f, -1.45f), new Vector2(-0.62f, 1.35f), new Vector2(-1.40f, 1.50f), new Vector2(-1.90f, -2.10f),
            // Round the couch on either side, and in between it and the round table.
            new Vector2(0.67f, -1.60f), new Vector2(1.24f, -1.55f), new Vector2(1.24f, -0.70f), new Vector2(1.52f, -0.53f), new Vector2(1.24f, 0.55f), new Vector2(1.30f, 1.45f), new Vector2(0.30f, 1.50f),
            // Round the loveseat, past the bookshelf, and on to the sliding door. In front of the fireplace and the TV.
            new Vector2(1.24f, -2.00f), new Vector2(2.40f, -2.05f), new Vector2(3.45f, -1.60f), new Vector2(3.80f, -1.40f), new Vector2(3.40f, -0.92f), new Vector2(3.07f, -0.58f), new Vector2(4.24f, -0.60f), YardIn, new Vector2(4.16f, 0.30f), new Vector2(3.30f, 0.15f), new Vector2(2.60f, -0.45f), new Vector2(2.40f, 0.60f), new Vector2(1.90f, 1.55f), new Vector2(2.60f, 1.20f), new Vector2(3.70f, 0.60f),
            // In the yard: round the picnic table, the lawn chairs and the wading pool. Round the tree and up into it: see Treehouse.
            YardOut, new Vector2(5.40f, YardZ), new Vector2(5.50f, -1.40f), new Vector2(5.55f, -2.65f), new Vector2(7.60f, -2.65f), new Vector2(7.60f, -0.20f), new Vector2(6.10f, 1.60f), new Vector2(6.40f, 2.70f), new Vector2(7.90f, 2.40f), new Vector2(8.20f, 1.20f), new Vector2(8.40f, 3.30f),
            new Vector2(9.70f, 2.10f), new Vector2(11.30f, -0.10f), new Vector2(10.30f, -0.60f), new Vector2(9.80f, -2.40f), new Vector2(8.20f, -3.20f), new Vector2(10.40f, -1.90f), new Vector2(9.70f, -3.00f),
            // Through the doorway, and along between the bar and the stove.
            new Vector2(-2.86f, 0.99f), new Vector2(-3.50f, 0.99f), new Vector2(-3.98f, 0.62f), new Vector2(-4.23f, 0.30f), new Vector2(-4.23f, -1.00f), new Vector2(-4.20f, -1.89f), new Vector2(-4.10f, -2.20f),
            // Through the door into the garage, and round the pool table.
            new Vector2(-4.86f, GarageWay), new Vector2(-5.62f, GarageWay), new Vector2(-6.34f, -1.02f), new Vector2(-6.34f, 1.08f), new Vector2(-9.20f, 1.02f), new Vector2(-9.32f, 0.72f), new Vector2(-9.32f, -0.42f), new Vector2(-9.23f, -0.67f), new Vector2(-9.22f, -0.92f), new Vector2(-7.85f, -1.02f), new Vector2(-7.85f, 1.08f), new Vector2(-6.00f, 0.90f),
            // To the stairs into the attic, and up there: past the rail, along between the boxes, and round the one in the middle.
            new Vector2(-6.30f, -1.50f), LoftFoot, new Vector2(Ladder.Right + 0.26f, -0.90f), new Vector2(Ladder.Left - 0.36f, -0.90f), new Vector2(Ladder.Left - 0.36f, -2.24f), LoftTop, OnPlan(-9.44f, -0.87f), OnPlan(-7.85f, -0.85f), OnPlan(-6.30f, -0.90f), OnPlan(-7.42f, -1.55f), OnPlan(-7.42f, -2.22f), OnPlan(-6.30f, -1.60f), OnPlan(-9.38f, 0.86f), OnPlan(-8.72f, 0.90f), OnPlan(-6.98f, 0.90f), OnPlan(-6.32f, 0.86f), OnPlan(-9.38f, 2.16f), OnPlan(-6.32f, 2.16f), OnPlan(-8.72f, 2.40f), OnPlan(-6.98f, 2.40f),
            // Round the table in the nook.
            new Vector2(0.67f, -2.20f), new Vector2(0.67f, -2.62f), new Vector2(NookLeft + 0.26f, NookZ + 0.47f), new Vector2(NookLeft + 0.26f, ShelfWalk), new Vector2(ShelfX, ShelfWalk), new Vector2(1.72f, ShelfWalk), new Vector2(2.18f, ShelfWalk + 0.2f), new Vector2(2.18f, NookZ + 0.47f), new Vector2(1.60f, -2.62f), new Vector2(BenchX, BenchZ + 0.60f), new Vector2(NookRight - 0.35f, NookZ + 0.30f),
            // Down the hallway, and into the bedroom.
            new Vector2(-1.40f, -2.12f), new Vector2(-1.40f, Doormat.y), Doormat,
            // Through the kitchen's near wall, down the stairs, and round in the basement: along the shelves, which are always there, and out of the way of what's piled up next to them.
            CellarIn, new Vector2(CellarDoor, -3.05f), CellarOut, new Vector2(-8.22f, -3.05f), new Vector2(-8.22f, -2.30f - Under), new Vector2(-8.22f, -1.50f - Under), new Vector2(-6.60f, -1.40f - Under), new Vector2(-6.40f, -0.60f - Under), new Vector2(-6.40f, 1.20f - Under), new Vector2(-7.70f, 1.55f - Under), new Vector2(-8.85f, 1.20f - Under), new Vector2(-8.85f, -0.60f - Under),
        }).ToArray();
        /// <summary>Just inside the bedroom: nothing may ever stand there.</summary>
        public static Vector2 Doormat => new Vector2(-2.40f, (BedWayNear + BedWayFar) / 2f);
        static float[][,] apart; // how far it is from one corner to another, on foot: with the attic's stairs folded up, and with them in the way
        static readonly Dictionary<(Vector2, bool), float[]> ends = new Dictionary<(Vector2, bool), float[]>(); // and from each of them to where somebody goes: that's nearly always one of the same few places

        /// <summary>You can walk straight from a to b. What's right at either end doesn't count: they may stand up close to something, and want to.</summary>
        public static bool Open(Vector2 a, Vector2 b, float body)
        {
            Vector2 way = From(a, b) - a;
            float far = way.magnitude;
            bool low = Below(a) || Below(b), tree = Treehouse.In(a) || Treehouse.In(b);
            if (far > 12f && (low || tree)) return false; // it isn't even on the same part of the plan
            Vector2 at = a;
            for (float d = 0.12f; d < far - 0.1f; d += 0.06f)
            {
                Vector2 p = a + way / far * d;
                if (low) p = at = InCellar(at) == InCellar(a) ? Crossed(at, p) : InCellar(a) ? p + new Vector2(0f, Under) : p - new Vector2(0f, Under);
                if (tree) p = at = Crossed(at, Treehouse.In(at) == Treehouse.In(a) ? p : p + new Vector2(0f, Treehouse.In(a) ? -Treehouse.Over : Treehouse.Over));
                if (Blocked(p, body) || low && InCellar(p) && !Below(b)) return false; // under the garage isn't in it
            }
            return !tree || Treehouse.In(at) == Treehouse.In(b);
        }

        static void Measure()
        {
            int n = corners.Length;
            float[,] all = new float[n, n], round = new float[n, n];
            for (int i = 0; i < n; i++)
                for (int k = 0; k < i; k++)
                {
                    all[i, k] = all[k, i] = Open(corners[i], corners[k], Body - 0.04f) && Open(corners[k], corners[i], Body - 0.04f) ? (From(corners[k], corners[i]) - corners[k]).magnitude : 1e6f;
                    round[i, k] = round[k, i] = Ladder.Crosses(corners[i], corners[k]) ? 1e6f : all[i, k];
                }
            foreach (var to in new[] { all, round }) for (int by = 0; by < n; by++) for (int i = 0; i < n; i++) for (int k = 0; k < n; k++) to[i, k] = Mathf.Min(to[i, k], to[i, by] + to[by, k]);
            apart = new[] { all, round };
        }

        /// <summary>Where to walk to first on the way to a place: straight there if nothing's in between, or else to the corner that makes for the shortest way. stairs: those to the attic are down, and in the way.</summary>
        public static Vector2 Way(Vector2 from, Vector2 to, bool stairs = false)
        {
            const float body = Body - 0.04f; // as close as they walk past something
            bool Free(Vector2 a, Vector2 b) => !(stairs && Ladder.Crosses(a, b)) && Open(a, b, body);
            if (Free(from, to)) return to;
            if (Furnished.Length > 0 && InBedroom(from) && (InBedroom(to) || !Open(from, Doormat, body))) return Trail.Next(from, InBedroom(to) ? to : Doormat); // round whatever they've put there
            if (Furnished.Length > 0 && InBedroom(to)) to = Doormat; // and the rest from there
            // Once things have been moved about up here, the corners below only do for the basement, where nothing ever is: to its door, and on from there.
            bool low = Below(from), under = Below(to);
            bool high = Treehouse.In(from), over = Treehouse.In(to);
            if (arranged && low && !under) to = CellarIn;
            if (arranged && high && !over) to = Treehouse.Below;
            if (arranged && !high && !(over && (from - Treehouse.Below).magnitude < 0.3f) && !low && !InAttic(from) && !(stairs && InGarage(from) && InGarage(to)) && !(under && from.y < CellarIn.y + 0.25f && Mathf.Abs(from.x - CellarDoor) < 0.3f)) return Trail.House.Toward(from, under ? CellarIn : over ? Treehouse.Below : to);
            float[] rest;
            lock (ends) // the tests ask from several threads
            {
                if (!ends.TryGetValue((to, stairs), out rest))
                {
                    if (apart == null) Measure();
                    if (ends.Count > 60) ends.Clear();
                    rest = new float[corners.Length];
                    for (int i = 0; i < rest.Length; i++) rest[i] = 1e6f;
                    for (int k = 0; k < rest.Length; k++)
                        if (Free(corners[k], to)) for (int i = 0; i < rest.Length; i++) rest[i] = Mathf.Min(rest[i], apart[stairs ? 1 : 0][i, k] + (From(corners[k], to) - corners[k]).magnitude);
                    ends[(to, stairs)] = rest;
                }
            }
            Vector2 best = to;
            float least = 1e5f;
            for (int i = 0; i < corners.Length; i++)
            {
                float far = (From(from, corners[i]) - from).magnitude;
                if (far < 0.06f || far + rest[i] >= least || !Free(from, corners[i])) continue;
                least = far + rest[i]; best = corners[i];
            }
            return best;
        }

        /// <summary>For Art/Den.</summary>
        public static string Json()
        {
            var s = new StringBuilder();
            string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
            string Fine(float v) => v.ToString("0.#####", CultureInfo.InvariantCulture);
            s.Append("{\n \"wide\": ").Append(N(Wide)).Append(", \"right\": ").Append(N(RightWall)).Append(", \"deep\": ").Append(N(Deep)).Append(", \"tall\": ").Append(N(Tall));
            s.Append(",\n \"door\": [").Append(N(DoorX)).Append(", ").Append(N(DoorWide)).Append(", ").Append(N(DoorTall)).Append(']');
            s.Append(",\n \"nook\": [").Append(string.Join(", ", N(NookLeft), N(NookRight), N(NookDeep), N(NookTall), N(NookOpen), N(NookUp), N(NookWay))).Append(']');
            s.Append(",\n \"kitchen\": [").Append(string.Join(", ", N(KitchenLeft), N(KitchenRight), N(KitchenNear), N(KitchenFar))).Append(']');
            s.Append(",\n \"hatch\": [").Append(string.Join(", ", N(HatchNear), N(HatchFar), N(HatchTall), N(WayNear), N(WayFar))).Append(']');
            s.Append(",\n \"hall\": [").Append(string.Join(", ", N(HallLeft), N(HallRight), N(HallEnd), N(HallTall))).Append(']');
            s.Append(",\n \"bedroom\": [").Append(string.Join(", ", N(BedLeft), N(BedRight), N(BedNear), N(BedFar), N(BedTall), N(BedWayNear), N(BedWayFar), N(BedWayTall))).Append(']');
            s.Append(",\n \"bath\": [").Append(string.Join(", ", N(BathLeft), N(BathRight), N(BathNear), N(BathFar), N(BathWayNear), N(BathWayFar), N(BathTurn))).Append(']');
            s.Append(",\n \"closet\": [").Append(string.Join(", ", N(ClosetNear), N(ClosetFar), N(ClosetTall), N(ClosetDeep), N(ClosetKnob.y))).Append(']');
            s.Append(",\n \"bar\": [").Append(string.Join(", ", N(BarLeft), N(BarRight), N(BarTop), N(BarHeight))).Append(']');
            s.Append(",\n \"counter\": [").Append(string.Join(", ", N(CounterX), N(CounterZ), N(CounterTurn), N(CounterEnd))).Append(']');
            s.Append(",\n \"table\": [").Append(string.Join(", ", N(TableWide), N(TableDeep), N(KitchenTop))).Append("],\n \"readstool\": ").Append(N(ReadHeight));
            s.Append(",\n \"cups\": [").Append(string.Join(", ", N(CupBoard.x), N(CupBoard.y), N(CupBoard.z))).Append(']');
            s.Append(",\n \"fridge\": [").Append(string.Join(", ", N(FridgeX), N(FridgeFront), N(FridgeWide), N(FridgeLow), N(FridgeTall), N(FridgeStep), N(FridgeZ), N(FridgeShelves[0]), N(FridgeShelves[1]), N(FridgeShelves[2]))).Append(']');
            s.Append(",\n \"micro\": [").Append(string.Join(", ", N(MicroX), N(MicroFront), N(MicroWide), N(MicroTall), N(MicroLeaf), N(WorkTop), N(OwnPlate.x), N(OwnPlate.y), N(OwnPlate.z))).Append(']');
            s.Append(",\n \"yard\": [").Append(string.Join(", ", N(YardLeft), N(YardRight), N(YardNear), N(YardFar), N(YardZ), N(YardWide), N(YardTall), N(PatioRight), N(PatioNear), N(PatioFar))).Append(']');
            s.Append(",\n \"garage\": [").Append(string.Join(", ", N(GarageLeft), N(GarageRight), N(GarageNear), N(GarageFar), N(GarageTall), N(GarageWayNear), N(GarageWayFar), N(GarageWayTall), N(PoolX), N(PoolZ))).Append(']');
            s.Append(",\n \"attic\": [").Append(string.Join(", ", N(AtticUp), N(AtticKnee), N(AtticRidge), N(LoftLeft), N(LoftRight), N(LoftNear), N(LoftFar), N(Ladder.Lean), N(Ladder.Long), N(Ladder.Fold))).Append(']');
            s.Append(",\n \"stands\": [");
            for (int i = 0; i < Stands; i++) { var at = StandAt(i); s.Append(i > 0 ? ", [" : "[").Append(string.Join(", ", N(at.x), N(at.z), N(at.y), N(StandTurn(i)))).Append(']'); }
            s.Append(']');
            s.Append(",\n \"garagethings\": {").Append(string.Join(",", Array.ConvertAll(GarageThings, t => $"\n  \"{t.Name}\": [{N(t.At.x)}, {N(t.At.y)}, {N(t.Turn)}]"))).Append("\n }");
            s.Append(",\n \"cellar\": [").Append(string.Join(", ", N(CellarFloor), N(CellarRoof), N(CellarDoorLeft), N(CellarDoorRight), N(CellarDoorTall), N(StairsLeft), N(StairsRight), N(StairsNear), N(StairsFar), N(StairsLip), N(Steps), N(Tread), N(StairsOpen), N(StairsTall), N(StairsTip))).Append(']');
            s.Append(",\n \"cellarthings\": {").Append(string.Join(",", Array.ConvertAll(CellarThings, t => $"\n  \"{t.Name}\": [{N(t.At.x)}, {N(t.At.y + Under)}, {N(t.Turn)}]"))).Append("\n }");
            s.Append(",\n \"storage\": ").Append(Storeroom.Json());
            s.Append(",\n \"fire\": [").Append(string.Join(", ", N(Fire.x), N(Fire.y), N(Fire.z))).Append(']');
            s.Append(",\n \"fan\": [").Append(string.Join(", ", N(Fan.x), N(Fan.z), N(Fan.y))).Append(']');
            s.Append(",\n \"outdoors\": {").Append(string.Join(",", Array.ConvertAll(YardThings, t => $"\n  \"{t.Name}\": [{N(t.At.x)}, {N(t.At.y)}, {N(t.Turn)}]"))).Append("\n }");
            s.Append(",\n \"treehouse\": [").Append(string.Join(", ", N(Treehouse.X), N(Treehouse.Z), N(Treehouse.Up), N(Treehouse.Left), N(Treehouse.Right), N(Treehouse.Near), N(Treehouse.Far), N(Treehouse.DoorNear), N(Treehouse.DoorFar), N(Treehouse.PorchLeft), N(Treehouse.PorchNear), N(Treehouse.PorchFar), N(Treehouse.Eave), N(Treehouse.Ridge), N(Treehouse.First), N(Treehouse.Round), N(Treehouse.Steps), N(Treehouse.Out))).Append(']');
            s.Append(",\n \"treethings\": {").Append(string.Join(",", Array.ConvertAll(Treehouse.Things, t => $"\n  \"{t.Name}\": [{N(t.At.x)}, {N(t.At.y - Treehouse.Over)}, {N(t.Turn)}]"))).Append("\n }");
            s.Append(",\n \"phone\": [").Append(string.Join(", ", N(spots0[2].At.x), N(spots0[2].At.y))).Append(']');
            foreach (var tv in Tvs)
                s.Append(tv.Screen == Tvs[0].Screen ? ",\n \"screen\": [" : ",\n \"screen2\": [").Append(string.Join(", ", N(tv.Screen.x), N(tv.Screen.y), N(tv.Screen.z), N(tv.Wide), N(tv.Tall), N(tv.Turn), N(tv.Console.x), N(tv.Console.y), N(tv.Console.z))).Append(']');
            s.Append(",\n \"things\": {");
            for (int i = 0; i < Things.Length; i++)
                s.Append(i > 0 ? "," : "").Append("\n  \"").Append(Things[i].Name).Append("\": [").Append(string.Join(", ", N(Things[i].At.x), N(Things[i].At.y), N(Things[i].Turn))).Append(']');
            s.Append("\n },\n \"pieces\": {");
            for (int i = 0; i < Furniture.All.Length; i++)
            {
                var p = Furniture.All[i];
                if (p.Model == null) continue;
                s.Append(i > 0 ? "," : "").Append("\n  \"").Append(p.Model).Append("\": [").Append(string.Join(", ", N(p.Half.x), N(p.Half.y), N(p.High), N(p.Up))).Append(']');
            }
            s.Append("\n },\n \"rug\": [").Append(string.Join(", ", N(RugTop), N(RugWide), N(RugDeep))).Append("],\n \"litter\": [");
            for (int i = 0; i < Litter.Length; i++)
                s.Append(i > 0 ? "," : "").Append("\n  [\"").Append(Litter[i].Name).Append("\", ").Append(string.Join(", ", N(Litter[i].At.x), N(Litter[i].At.y), N(Litter[i].Turn))).Append(']');
            s.Append("\n ],\n \"seats\": [");
            for (int i = 0; i < Seats.Length; i++)
                s.Append(i > 0 ? "," : "").Append("\n  [\"").Append(Seats[i].Kind).Append("\", ").Append(string.Join(", ", N(Seats[i].At.x), N(Seats[i].At.y), N(Seats[i].Turn))).Append(']');
            s.Append("\n ],\n \"four\": [").Append(string.Join(", ", Fine(StoolHeight), Fine(TableHigh), Fine(RackFoot), Fine(RackStep), Fine(DiscRound), Fine(DiscThick)));
            s.Append("],\n \"boards\": [").Append(string.Join(", ", Fine(BoardThick), Fine(FlipStep), Fine(FlipRound), Fine(FlipThick), Fine(ManStep), Fine(ManRound), Fine(ManThick), Fine(CardLong), Fine(CardWide)));
            s.Append("],\n \"chess\": [").Append(Fine(ChessRound));
            for (var k = PieceKind.Pawn; k <= PieceKind.King; k++) s.Append(", ").Append(Fine(High(k)));
            s.Append("],\n \"arcade\": [").Append(string.Join(", ", Fine(ArcadeSize), Fine(ArcadeMid)));
            s.Append("],\n \"boxes\": [").Append(string.Join(", ", Fine(BoxStep), Fine(BoxHigh), Fine(BoxOut))).Append("],\n \"couch\": ").Append(Fine(CouchHeight)).Append(",\n \"tower\": [").Append(string.Join(", ", Fine(Tower.Long), Fine(Tower.Wide), Fine(Tower.High), Fine(TowerOut), Fine(TowerWide), Fine(TowerDeep), Fine(TowerTall)));
            s.Append("],\n \"switches\": {");
            for (var lamp = Lamp.Nook; lamp <= Lamp.Cellar; lamp++) { var at = Switches[(int)lamp]; s.Append(lamp > Lamp.Nook ? ", \"" : "\"").Append(lamp).Append("\": [").Append(string.Join(", ", N(at.x), N(at.z), N(at.y))).Append(']'); }
            s.Append("},\n \"body\": {");
            var sizes = new List<string>();
            foreach (var (name, size) in Frame.Sizes()) sizes.Add("\"" + name + "\": " + N(size));
            s.Append(string.Join(", ", sizes)).Append("},\n \"bones\": [");
            for (int i = 0; i < Rig.Count; i++) s.Append(i > 0 ? ", \"" : "\"").Append(i < Frame.Limbs ? ((Limb)i).ToString() : ((Rig.Bone)i).ToString()).Append('"');
            s.Append("]\n}\n");
            return s.ToString();
        }
    }
}
