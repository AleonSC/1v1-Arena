using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Where a piece of furniture goes: on the floor, flat on the floor under everything else, on the wall, on top of something (or on the floor, if they like it there),
    /// on the floor but low enough to step over, into the left wall, or nowhere: that's work done on the room itself.
    /// </summary>
    public enum Goes { Floor, Rug, Wall, Top, Toy, Built, Work }

    /// <summary>What a piece does when somebody presses a button at it.</summary>
    public enum Trick { Nothing, Light, Play, Track, Pet }

    /// <summary>A piece of furniture out of the catalogue. Art/Den/furniture.py makes its model to these sizes (they're in layout.json).</summary>
    public sealed class Piece
    {
        public string Name, Model;
        public Goes Goes;
        /// <summary>Half of how wide and how deep it is, and how high. Something round has the same twice.</summary>
        public Vector2 Half;
        public float High;
        public bool Round;
        /// <summary>For the wall: how far up it starts.</summary>
        public float Up;
        /// <summary>Things can stand on it.</summary>
        public bool Holds;
        public Trick Trick;
        /// <summary>What it says in the catalogue. Null for the closet, which was always there.</summary>
        public Item Item;
    }

    /// <summary>A piece that stands in the bedroom. Turn: in eighths, 0 faces away from the near wall. Up: what it stands on, or where it hangs.</summary>
    public struct Put
    {
        public int Piece;
        public Vector2 At;
        public int Turn;
        public float Up;

        public Piece Of => Furniture.All[Piece];
        public float Degrees => Turn * 45f;
        public float Top => Up + Of.High;
        /// <summary>It's in the way of whoever walks there.</summary>
        public bool Solid => Of.Goes == Goes.Floor || Of.Goes == Goes.Top && Up <= 0f;
        public Placed Placed => new Placed { Name = Of.Model, At = At, Half = Of.Half, Turn = Degrees, Round = Of.Round, High = Of.High };
    }

    /// <summary>What there is to furnish the bedroom with. All of it has to be sent off for: see Catalogue.</summary>
    public static class Furniture
    {
        static Piece Make(string name, string model, Goes goes, float wide, float deep, float high, int price, int weeks, string blurb, float up = 0f, bool holds = false, bool round = false, Trick does = Trick.Nothing) => new Piece
        {
            Name = name, Model = model, Goes = goes, Half = new Vector2(wide, deep) * 0.5f, High = high, Up = up, Holds = holds, Round = round, Trick = does,
            Item = new Item { Name = name, Need = Need.Buy, Price = price, Weeks = weeks, Blurb = blurb },
        };

        /// <summary>In the order of the catalogue, and of the photos in Furniture.png. What's saved goes by name, but the room online goes by number: every machine has the same version.</summary>
        public static readonly Piece[] All =
        {
            Make("Cabin Bed", "CabinBed", Goes.Floor, 1.04f, 2.06f, 0.98f, 3495, 3, "Solid pine, with two drawers for things nobody should find. Quilt and pillow included."),
            Make("Race Car Bed", "RaceCarBed", Goes.Floor, 1.24f, 2.16f, 0.74f, 6500, 3, "Zero to asleep in four seconds. Headlights really light up!", does: Trick.Light),
            Make("Nightstand", "Nightstand", Goes.Floor, 0.48f, 0.40f, 0.55f, 1250, 2, "One drawer, one shelf. Holds one glass of water at a dangerous angle.", holds: true),
            Make("Chest of Drawers", "Drawers", Goes.Floor, 0.92f, 0.46f, 0.86f, 2695, 2, "Four drawers. The third one sticks. It always will.", holds: true),
            Make("Homework Desk", "Desk", Goes.Floor, 1.20f, 0.58f, 0.75f, 2995, 2, "Homework not included. There's a place for a computer, hint hint.", holds: true),
            Make("Swivel Chair", "SwivelChair", Goes.Floor, 0.58f, 0.58f, 0.94f, 1795, 2, "Goes up. Goes down. Goes round and round until somebody is sick.", round: true),

            Make("Bookcase", "Bookcase", Goes.Floor, 0.84f, 0.32f, 1.70f, 2450, 2, "Comes with books, so it looks as if you'd read them.", holds: true),
            Make("Toy Chest", "ToyChest", Goes.Floor, 0.84f, 0.48f, 0.50f, 1595, 2, "Tidy your whole room in ten seconds: open, shove, sit on the lid.", holds: true),
            Make("Bean Bag Chair", "BeanBagChair", Goes.Floor, 0.84f, 0.84f, 0.62f, 1495, 2, "A million little beans. Please do not count them. We did.", round: true),
            Make("Wall Shelf", "WallShelf", Goes.Wall, 0.80f, 0.20f, 0.42f, 895, 2, "For trophies, robots, and rocks that you swear are fossils.", up: 1.34f),
            Make("Shag Rug", "ShagRug", Goes.Rug, 1.64f, 1.64f, 0.03f, 1695, 2, "So deep that you'll lose a sock in it. Maybe a cat.", round: true),
            Make("Checkerboard Rug", "CheckerRug", Goes.Rug, 1.90f, 1.30f, 0.02f, 1450, 2, "Totally rad. Goes with everything that doesn't go with anything."),

            Make("Desk Lamp", "DeskLamp", Goes.Top, 0.24f, 0.36f, 0.48f, 795, 2, "Bends every way there is, and stays there. Mostly.", does: Trick.Light),
            Make("Mega Lava Lamp", "MegaLava", Goes.Top, 0.17f, 0.17f, 0.52f, 1295, 2, "Hours of entertainment for people who are easily entertained.", round: true, does: Trick.Light),
            Make("Neon Sign", "NeonSign", Goes.Wall, 0.92f, 0.10f, 0.46f, 2795, 3, "Real glass tubes! Now your room is open all night.", up: 1.40f, does: Trick.Light),
            Make("String Lights", "StringLights", Goes.Wall, 1.90f, 0.08f, 0.40f, 695, 2, "It's Christmas until you take them down. So, for good.", up: 1.92f, does: Trick.Light),
            Make("Stereo Tower", "StereoTower", Goes.Floor, 0.90f, 0.40f, 1.06f, 4995, 3, "Two tape decks, a CD player, and two speakers that the neighbors will hate.", does: Trick.Play),
            Make("Guitar and Amp", "GuitarAmp", Goes.Floor, 0.86f, 0.46f, 1.04f, 5495, 3, "Goes to eleven. Talent sold separately.", does: Trick.Play),

            Make("Home Computer", "HomeComputer", Goes.Top, 0.56f, 0.54f, 0.50f, 7995, 3, "16 megabytes of memory! You will never need another one.", does: Trick.Light),
            Make("Telescope", "Telescope", Goes.Floor, 0.84f, 0.84f, 1.36f, 3895, 2, "See the rings of Saturn, or what they're having for dinner across the street.", round: true, does: Trick.Play),
            Make("Drum Kit", "DrumKit", Goes.Floor, 1.50f, 1.16f, 1.20f, 7495, 3, "Five drums, three cymbals, and no friends on your floor.", does: Trick.Play),
            Make("Giant Teddy", "GiantTeddy", Goes.Floor, 0.84f, 0.84f, 1.02f, 2595, 2, "As big as you are. Knows all your secrets, tells nobody.", does: Trick.Play),
            Make("Monster Poster", "MonsterPoster", Goes.Wall, 0.62f, 0.02f, 0.88f, 495, 2, "Attack of the 50 Foot Hamster! In glorious color, with four free pins.", up: 1.00f),
            Make("Mini Hoop", "MiniHoop", Goes.Wall, 0.46f, 0.42f, 0.50f, 995, 2, "Every sock is a buzzer beater. Hangs on the wall, foam ball included.", up: 1.38f, does: Trick.Play),

            Make("Wider Room Kit", null, Goes.Work, 0f, 0f, 0f, 8995, 3, "One crowbar, one note for your parents. The left wall moves out four feet. Dust included."),
            Make("Deeper Room Kit", null, Goes.Work, 0f, 0f, 0f, 8995, 3, "The other wall, the same crowbar. Four more feet. The note gets harder to write."),
            Make("Window Nook", "WindowNook", Goes.Built, 1.50f, 0.06f, 2.09f, 6495, 3, "A bay window with a bench, cushions and curtains. For rain, books and dramatic staring."),
            Make("Reading Nook", "ReadingNook", Goes.Built, 1.06f, 0.06f, 2.09f, 5495, 3, "A hole in the wall, but cozy: books all round, a reading light, and nobody finds you."),
            Make("Round Window", "RoundWindow", Goes.Built, 0.86f, 0.06f, 0.86f, 2995, 2, "Like on a ship. The sea is not included, the street is.", up: 1.02f),
            Make("Closet on Wheels", null, Goes.Work, 0f, 0f, 0f, 1995, 2, "Goes under the closet you have. From now on it's wherever along the wall you want it."),

            Make("Thunder Oval", "ThunderOval", Goes.Toy, 1.50f, 0.78f, 0.14f, 3995, 2, "Electric slot cars! Two straights, two curves, no brakes. Two cars, two controllers.", does: Trick.Track),
            Make("Crazy Eight", "CrazyEight", Goes.Toy, 1.94f, 0.98f, 0.26f, 5495, 2, "The one with the bridge! Nobody has the inside lane for long. The cars never crash. Much.", does: Trick.Track),
            Make("Dog Bone 500", "DogBone", Goes.Toy, 2.10f, 0.80f, 0.14f, 5995, 3, "Two big turns and a long way between them. Hold on tight, then let go. Then hold on.", does: Trick.Track),
            Make("Grand Prix Set", "GrandPrix", Goes.Toy, 2.20f, 1.40f, 0.14f, 7995, 3, "Eleven turns, and you'll fly off in every one of them. The big one. Batteries: a lot.", does: Trick.Track),
            Make("Pocket Pet", "PocketPet", Goes.Top, 0.16f, 0.12f, 0.16f, 1795, 2, "It lives in there! Feed it, wash it, play with it. It does not forget. It never forgets.", does: Trick.Pet),
            Make("Space Egg", "SpaceEgg", Goes.Top, 0.16f, 0.12f, 0.16f, 1995, 2, "The same, but from space, and with a bigger appetite. Hatches in two minutes.", does: Trick.Pet),

            Make("Vector Sector Cabinet", "Arcade", Goes.Floor, 0.90f, 0.94f, 1.60f, 9995, 3, "The real thing, out of a real arcade! Every quarter you ever put into one of these, back in your own bedroom. No quarters needed. Shoot everything that's pink."),

            // This one was always there.
            new Piece { Name = "Closet", Model = "Closet", Goes = Goes.Built, Half = new Vector2(0.60f, 0.03f), High = 2.09f },
        };

        /// <summary>How many of them are for sale: all but the closet, which comes last.</summary>
        public static int Sold => All.Length - 1;
        public static int Closet => All.Length - 1;
        /// <summary>The model of the arcade cabinet: see Floor.HasArcade.</summary>
        public const string Cabinet = "Arcade";
        public const string Wider = "Wider Room Kit", Deeper = "Deeper Room Kit", Wheels = "Closet on Wheels";

        /// <summary>Its number, or -1 if it's something else.</summary>
        public static int Find(string name)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Name == name) return i;
            return -1;
        }
    }

    /// <summary>
    /// The bedroom the way its owner has furnished it. There's nothing in it at first. Nothing can ever stand in the doorway or in front of
    /// the closet, and there's always a way from the one to the other.
    /// </summary>
    public sealed class Nest
    {
        readonly List<Put> all = new List<Put>(); // the closet is always the first one
        /// <summary>Everything in it. The first one is the closet.</summary>
        public IReadOnlyList<Put> All => all;
        /// <summary>How many things they've put into it.</summary>
        public int Count => all.Count - 1;
        /// <summary>Where its walls are, and its closet.</summary>
        public Plan Room { get; private set; } = Plan.Start;
        /// <summary>The closet can be moved.</summary>
        public bool Wheels;
        readonly List<string> strangers = new List<string>(); // saved by a version that has more furniture: it all stays saved, for when they're back at that one

        public Nest() => all.Add(Settle(Furniture.Closet, new Vector2(0f, Plan.Middle), 0));

        /// <summary>Work on the room itself: a wall goes further out, and what's in it or hangs on it goes along. Or the closet gets its wheels.</summary>
        public void Build(string name)
        {
            float was = Room.Left;
            if (name == Furniture.Wheels) Wheels = true;
            else if (name == Furniture.Wider || name == Furniture.Deeper) Room = new Plan(Room.Side || name == Furniture.Wider, Room.Back || name == Furniture.Deeper, Room.Closet);
            for (int i = 0; i < all.Count; i++)
            {
                var p = all[i];
                if (p.Turn != 2 || p.Of.Goes != Goes.Wall && p.Of.Goes != Goes.Built) continue;
                p.At.x += Room.Left - was;
                all[i] = p;
            }
        }

        /// <summary>For everybody who walks about in it.</summary>
        public void Open() => Floor.Furnish(Solid(), Room);

        /// <summary>It can be picked up and put somewhere else.</summary>
        public bool Moves(int piece) => piece != Furniture.Closet || Wheels;

        public int Where(int piece) => all.FindIndex(p => p.Piece == piece);

        // ---- what fits where

        struct Zone { public Vector2 From, To; public bool Door; }
        static readonly Zone[] none = new Zone[0], walls =
        {
            // The doorway with its frame, and the open door.
            new Zone { From = new Vector2(Floor.BedRight - 0.6f, Floor.BedWayNear - 0.86f), To = new Vector2(Floor.BedRight, Floor.BedWayFar + 0.09f), Door = true },
        };

        /// <summary>Where nothing may stand: inside the doorway, where its door stands open, where the closet's door swings, and where you stand for it.</summary>
        static Zone[] Kept(Plan room) => new[]
        {
            new Zone { From = new Vector2(Floor.BedRight - 0.72f, Floor.BedWayNear), To = new Vector2(Floor.BedRight, Floor.BedWayFar), Door = true },
            new Zone { From = new Vector2(Floor.BedRight - 0.18f, Floor.BedWayNear - 0.84f), To = new Vector2(Floor.BedRight, Floor.BedWayNear), Door = true },
            new Zone { From = new Vector2(room.Left, room.Closet - Floor.ClosetWide / 2f - 0.04f), To = new Vector2(room.Left + 0.82f, room.Closet + Floor.ClosetWide / 2f + 0.25f) },
            new Zone { From = room.Stand - new Vector2(0.28f, 0.28f), To = room.Stand + new Vector2(0.28f, 0.28f) },
        };

        /// <summary>How far a piece reaches to the side and back once it's turned.</summary>
        static Vector2 Reach(Piece p, float degrees)
        {
            if (p.Round) return p.Half;
            float a = degrees * Mathf.Deg2Rad, s = Mathf.Abs(Mathf.Sin(a)), c = Mathf.Abs(Mathf.Cos(a));
            return new Vector2(p.Half.x * c + p.Half.y * s, p.Half.x * s + p.Half.y * c);
        }

        static Vector2 Way(float degrees) { float a = degrees * Mathf.Deg2Rad; return new Vector2(Mathf.Cos(a), -Mathf.Sin(a)); }

        /// <summary>Two footprints overlap by more than they may touch.</summary>
        static bool Cross(Vector2 a, Vector2 ha, float ta, bool ra, Vector2 b, Vector2 hb, float tb, bool rb)
        {
            const float touch = 0.008f;
            Vector2 off = b - a;
            if (ra && rb) return off.magnitude < ha.x + hb.x - touch;
            if (ra) return new Placed { At = b, Half = hb, Turn = tb }.Off(a) < ha.x - touch;
            if (rb) return new Placed { At = a, Half = ha, Turn = ta }.Off(b) < hb.x - touch;
            for (int i = 0; i < 4; i++)
            {
                Vector2 axis = Way((i < 2 ? ta : tb) + i % 2 * 90f), ax = Way(ta), ay = Way(ta + 90f), bx = Way(tb), by = Way(tb + 90f);
                float reach = Mathf.Abs(Vector2.Dot(ax, axis)) * ha.x + Mathf.Abs(Vector2.Dot(ay, axis)) * ha.y + Mathf.Abs(Vector2.Dot(bx, axis)) * hb.x + Mathf.Abs(Vector2.Dot(by, axis)) * hb.y;
                if (Mathf.Abs(Vector2.Dot(off, axis)) >= reach - touch) return false;
            }
            return true;
        }

        static bool Cross(in Put a, in Put b) => Cross(a.At, a.Of.Half, a.Degrees, a.Of.Round, b.At, b.Of.Half, b.Degrees, b.Of.Round);
        static bool Cross(in Put a, in Zone z) => Cross(a.At, a.Of.Half, a.Degrees, a.Of.Round, (z.From + z.To) * 0.5f, (z.To - z.From) * 0.5f, 0f, false);

        /// <summary>All of a's footprint is on b.</summary>
        static bool On(in Put a, in Put b)
        {
            Vector2 off = Floor.Turned(a.At - b.At, -b.Degrees), need = Reach(a.Of, a.Degrees - b.Degrees);
            return Mathf.Abs(off.x) + need.x <= b.Of.Half.x + 0.03f && Mathf.Abs(off.y) + need.y <= b.Of.Half.y + 0.03f;
        }

        /// <summary>
        /// Where a piece ends up that's put about there: inside the walls, up against one if it hangs, on top of what's under it. Whole centimetres, so that
        /// it's the same on every machine and after it's been saved.
        /// </summary>
        public Put Settle(int piece, Vector2 at, int turn)
        {
            var p = Furniture.All[piece];
            var put = new Put { Piece = piece, Turn = (turn % 8 + 8) % 8, Up = p.Up };
            if (p.Goes == Goes.Built)
            {
                // Only the left wall has nothing behind it. The closet's door needs some more room to open.
                put.Turn = 2;
                put.At = Round(new Vector2(Room.Left + p.Half.y, Mathf.Clamp(at.y, Room.Near + p.Half.x, Floor.BedFar - p.Half.x - (piece == Furniture.Closet ? 0.07f : 0f))));
                return put;
            }
            if (p.Goes == Goes.Wall)
            {
                // The nearest of the three walls that you see. The near one isn't there half the time.
                float left = at.x - Room.Left, right = Floor.BedRight - at.x, far = Floor.BedFar - at.y;
                put.Turn = far <= left && far <= right ? 4 : left <= right ? 2 : 6;
            }
            Vector2 r = Reach(p, put.Degrees);
            at = new Vector2(Mathf.Clamp(at.x, Room.Left + r.x, Floor.BedRight - r.x), Mathf.Clamp(at.y, Room.Near + r.y, Floor.BedFar - r.y));
            if (p.Goes == Goes.Wall) { if (put.Turn == 4) at.y = Floor.BedFar - r.y; else at.x = put.Turn == 2 ? Room.Left + r.x : Floor.BedRight - r.x; }
            put.At = Round(at);
            if (p.Goes == Goes.Top) foreach (var o in all) if (o.Of.Holds && o.Piece != piece && On(put, o)) put.Up = Mathf.Max(put.Up, o.Top);
            return put;
        }

        static Vector2 Round(Vector2 at) => new Vector2(Floor.BedRight - Mathf.Round((Floor.BedRight - at.x) * 100f) / 100f, Floor.BedFar - Mathf.Round((Floor.BedFar - at.y) * 100f) / 100f);

        /// <summary>Why it can't be there, or null if it can. What it is now doesn't count.</summary>
        public string WhyNot(in Put put)
        {
            var goes = put.Of.Goes;
            if (goes == Goes.Work) return "That isn't a thing";
            bool closet = put.Piece == Furniture.Closet;
            var room = closet ? Room.With(put.At.y) : Room;
            var kept = Kept(room);
            foreach (var z in goes == Goes.Wall ? walls : goes == Goes.Rug || goes == Goes.Built ? none : kept) if (Cross(put, z)) return z.Door ? "That's in the doorway" : "That's in front of the closet";
            foreach (var o in all)
            {
                if (o.Piece == put.Piece || (o.Of.Goes == Goes.Rug) != (goes == Goes.Rug)) continue;
                bool way = put.Up < o.Top - 0.005f && o.Up < put.Top - 0.005f && Cross(put, o);
                if (goes == Goes.Built || o.Of.Goes == Goes.Built)
                {
                    // What's in the wall only minds what hangs there, and what else is in it, however high up. You can stand something in front of a nook.
                    bool both = goes == o.Of.Goes;
                    way = both ? Mathf.Abs(put.At.y - o.At.y) < put.Of.Half.x + o.Of.Half.x - 0.008f : way && (goes == Goes.Wall || o.Of.Goes == Goes.Wall);
                    if (closet && !both && o.Of.Goes != Goes.Wall) for (int i = 2; i < kept.Length; i++) way |= Cross(o, kept[i]);
                }
                if (way) return "The " + o.Of.Name.ToLowerInvariant() + " is in the way";
            }
            if (!put.Solid && !closet) return null;
            int was = Where(put.Piece);
            var trail = new Trail(closet ? Solid() : Stands(was, put), Floor.Body - 0.002f, room);
            if (!trail.Reaches(room.Stand)) return "You couldn't get to the closet any more";
            // Whoever plays at the arcade cabinet stands in front of it.
            var game = put.Of.Model == Furniture.Cabinet ? put : all.Find(p => p.Of.Model == Furniture.Cabinet);
            return game.Of.Model != Furniture.Cabinet || trail.Reaches(Floor.ArcadeFrom(game.At, game.Degrees)) ? null : "You couldn't get to the arcade cabinet's front any more";
        }

        Placed[] Stands(int but, Put? and = null)
        {
            var list = new List<Placed>();
            for (int i = 0; i < all.Count; i++) if (i != but && all[i].Solid) list.Add(all[i].Placed);
            if (and != null) list.Add(and.Value.Placed);
            return list.ToArray();
        }

        /// <summary>Everything that's in the way in here, for Floor.Furnish.</summary>
        public Placed[] Solid() => Stands(-1);

        // ---- moving house

        /// <summary>Puts it there, if it fits. It's wherever it was before no longer.</summary>
        public bool Place(in Put put)
        {
            if (WhyNot(put) != null) return false;
            if (put.Piece == Furniture.Closet) { all[0] = put; Room = Room.With(put.At.y); return true; }
            int was = Where(put.Piece);
            if (was >= 0) all.RemoveAt(was);
            all.Add(put);
            return true;
        }

        /// <summary>Takes it out of the room, with whatever stands on it: that comes after it, where it was next to the middle of it.</summary>
        public List<Put> Lift(int piece)
        {
            var with = new List<Put>();
            int i = Where(piece);
            if (i < 0) return with;
            var it = all[i];
            if (i == 0) { with.Add(it); return with; } // there's always a closet: it only goes from one place to another
            all.RemoveAt(i);
            with.Add(it);
            if (!it.Of.Holds) return with;
            for (int k = all.Count - 1; k >= 0; k--)
                if (all[k].Of.Goes == Goes.Top && Mathf.Abs(all[k].Up - it.Top) < 0.01f && On(all[k], it)) { with.Add(all[k]); all.RemoveAt(k); }
            return with;
        }

        /// <summary>Puts down what Lift has taken out, somewhere else or turned another way. False if it doesn't fit: then nothing changes.</summary>
        public bool Drop(List<Put> with, Vector2 at, int turn)
        {
            Put was = with[0], now = Settle(was.Piece, at, turn);
            if (!Place(now)) return false;
            for (int i = 1; i < with.Count; i++) Place(Carried(with[i], was, now)); // they fitted before, so they do now
            return true;
        }

        /// <summary>Where something ends up that stood on a piece which has been moved.</summary>
        public static Put Carried(Put it, in Put was, in Put now)
        {
            it.At = Round(now.At + Floor.Turned(it.At - was.At, now.Degrees - was.Degrees));
            it.Turn = ((it.Turn + now.Turn - was.Turn) % 8 + 8) % 8;
            it.Up = now.Top;
            return it;
        }

        /// <summary>A place for something new: on top of something if that's where it goes, along a wall, or wherever there's room. False if there's none.</summary>
        public bool Fit(int piece, out Put put)
        {
            var p = Furniture.All[piece];
            put = default;
            if (p.Goes == Goes.Top)
                foreach (var o in all)
                    for (int i = 0; o.Of.Holds && i < 5; i++)
                    {
                        Vector2 r = o.Of.Half - Reach(p, 0f);
                        put = Settle(piece, o.At + Floor.Turned(new Vector2(r.x * (i == 0 ? 0f : i % 2 == 0 ? 1f : -1f), i < 3 ? 0f : r.y), o.Degrees), o.Turn);
                        if (put.Up > 0f && WhyNot(put) == null) return true;
                    }
            Vector2 mid = new Vector2((Room.Left + Floor.BedRight) * 0.5f, Room.Near + 1.25f);
            if (p.Goes == Goes.Work) return false;
            if (p.Goes == Goes.Rug || p.Goes == Goes.Toy) { put = Settle(piece, mid, 0); if (WhyNot(put) == null) return true; }
            float step = p.Goes == Goes.Built ? 0.02f : 0.15f;
            foreach (int turn in new[] { 4, 2, 6, 0 }) // with its back to the far wall, the left one, the right one, the near one
            {
                bool along = turn % 4 == 0;
                float from = along ? Room.Left : Room.Near, to = along ? Floor.BedRight : Floor.BedFar;
                for (float a = from; a < to + step; a += step)
                {
                    put = Settle(piece, along ? new Vector2(a, turn == 4 ? Floor.BedFar : Room.Near) : new Vector2(turn == 2 ? Room.Left : Floor.BedRight, a), turn);
                    if (WhyNot(put) == null) return true;
                }
            }
            for (float x = Room.Left; p.Goes != Goes.Wall && p.Goes != Goes.Built && x < Floor.BedRight; x += step)
                for (float z = Room.Near; z < Floor.BedFar; z += step)
                {
                    put = Settle(piece, new Vector2(x, z), 0);
                    if (WhyNot(put) == null) return true;
                }
            return false;
        }

        // ---- saved, and told to whoever visits

        /// <summary>From the corner that never moves. What has been built isn't in it: that goes by what they've bought.</summary>
        public string Save()
        {
            var s = new StringBuilder("1");
            string N(float v) => Mathf.RoundToInt(v * 100f).ToString(CultureInfo.InvariantCulture);
            foreach (var p in all) s.Append('|').Append(p.Of.Name).Append(';').Append(N(Floor.BedRight - p.At.x)).Append(';').Append(N(Floor.BedFar - p.At.y)).Append(';').Append(p.Turn.ToString(CultureInfo.InvariantCulture));
            foreach (string row in strangers) s.Append('|').Append(row);
            return s.ToString();
        }

        /// <summary>
        /// has: whether a piece is theirs. Whatever isn't is left out. What doesn't fit where it was, because an update has made it or the room another size, goes to the nearest place where it does,
        /// with whatever stands on it. Only if there's none it's left out too, and waits in the basement.
        /// </summary>
        public static Nest Load(string text, Func<string, bool> has)
        {
            var nest = new Nest();
            foreach (var p in Furniture.All) if (p.Goes == Goes.Work && has(p.Name)) nest.Build(p.Name);
            var rows = (text ?? "").Split('|');
            if (rows[0] != "1") return nest;
            var saved = new List<Put>();
            for (int i = 1; i < rows.Length; i++)
            {
                var w = rows[i].Split(';');
                int piece = Furniture.Find(w[0]);
                if (w.Length != 4 || !Number(w[1], out int x) || !Number(w[2], out int z) || !Number(w[3], out int turn)) continue;
                if (piece < 0) { if (w[0].Length > 0 && !nest.strangers.Contains(rows[i])) nest.strangers.Add(rows[i]); continue; }
                if (piece == Furniture.Closet) { nest.Place(nest.Settle(piece, From(x, z), turn)); continue; }
                if (has(w[0]) && !saved.Exists(p => p.Piece == piece)) saved.Add(new Put { Piece = piece, At = From(x, z), Turn = turn });
            }

            // Everything that still fits where it was comes first, so that nothing takes its place. Then the rest, and last what stands on something.
            var moved = new List<(Put Was, Put Now)>();
            var off = saved.FindAll(p => p.Of.Goes != Goes.Top && !nest.Place(nest.Settle(p.Piece, p.At, p.Turn)));
            foreach (var p in off) if (nest.Near(p, out var now) && nest.Place(now)) moved.Add((nest.Settle(p.Piece, p.At, p.Turn), now));
            bool same = off.Count == 0;
            foreach (var p in saved)
            {
                if (p.Of.Goes != Goes.Top) continue;
                var to = p;
                foreach (var m in moved) if (m.Was.Of.Holds && On(p, m.Was)) { to = Carried(p, m.Was, m.Now); break; }
                if (nest.Place(nest.Settle(to.Piece, to.At, to.Turn))) continue;
                same = false;
                if (nest.Near(to, out var now)) nest.Place(now);
            }
            if (same) nest.all.Sort(1, nest.all.Count - 1, Comparer<Put>.Create((a, b) => saved.FindIndex(p => p.Piece == a.Piece).CompareTo(saved.FindIndex(p => p.Piece == b.Piece))));
            return nest;
        }

        /// <summary>The nearest place where it fits, no more than a big step from where it is.</summary>
        bool Near(in Put it, out Put put)
        {
            for (int ring = 1; ring <= 30; ring++)
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI / 8f;
                    put = Settle(it.Piece, it.At + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (ring * 0.05f), it.Turn);
                    if (WhyNot(put) == null) return true;
                }
            put = default;
            return false;
        }

        static bool Number(string s, out int n) => int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out n) && n < 1000;
        static Vector2 From(int x, int z) => new Vector2(Floor.BedRight - x / 100f, Floor.BedFar - z / 100f);

        /// <summary>How many bytes Write takes: always the same.</summary>
        public static int Size => 2 + 6 * Furniture.All.Length;

        public void Write(BinaryWriter w)
        {
            w.Write((byte)all.Count);
            w.Write((byte)((Room.Side ? 1 : 0) | (Room.Back ? 2 : 0)));
            for (int i = 0; i < Furniture.All.Length; i++)
            {
                bool there = i < all.Count;
                var p = there ? all[i] : default;
                w.Write((ushort)(p.Piece << 3 | p.Turn));
                w.Write((ushort)(there ? Mathf.RoundToInt((Floor.BedRight - p.At.x) * 100f) : 0));
                w.Write((ushort)(there ? Mathf.RoundToInt((Floor.BedFar - p.At.y) * 100f) : 0));
            }
        }

        public static Nest Read(BinaryReader r)
        {
            var nest = new Nest();
            int n = r.ReadByte(), built = r.ReadByte();
            if ((built & 1) != 0) nest.Build(Furniture.Wider);
            if ((built & 2) != 0) nest.Build(Furniture.Deeper);
            for (int i = 0; i < Furniture.All.Length; i++)
            {
                int what = r.ReadUInt16(), x = r.ReadUInt16(), z = r.ReadUInt16(), piece = what >> 3;
                if (i < n && piece < Furniture.All.Length && (nest.Where(piece) < 0 || piece == Furniture.Closet)) nest.Place(nest.Settle(piece, From(x, z), what & 7));
            }
            return nest;
        }
    }

    /// <summary>
    /// The ways round the furniture in the bedroom, or round everything there is once the lobby has been rearranged. The corners in Floor.Way are for things that never move:
    /// here it's a grid of spots, five centimetres apart, where there's room for somebody.
    /// </summary>
    public sealed class Trail
    {
        const float Step = 0.05f;
        readonly float left, near;
        readonly int wide, deep;

        const float Slim = Floor.Body - 0.035f; // on a path they walk past things closer than on the stick: so wherever the stick gets them, there's a path back out
        static Trail now, house;
        public static void Forget() => now = house = null;
        static Trail Now => now ?? (now = new Trail(Floor.Furnished, Slim, Floor.Room));
        /// <summary>The same for all the rooms, once somebody has moved things about in there: see Floor.Arrange.</summary>
        internal static Trail House => house ?? (house = new Trail());

        readonly bool[] free, tight; // tight: only just, so only if there's no other way
        readonly float[] fromDoor;
        readonly int door;
        readonly Dictionary<int, float[]> fields = new Dictionary<int, float[]>(); // how far it is to where somebody goes, from everywhere

        public Trail(Placed[] all, float body, Plan room)
        {
            left = room.Left + Floor.Body; near = room.Near + Floor.Body;
            wide = (int)((Floor.BedRight - Floor.Body - left) / Step + 0.01f) + 1; deep = (int)((Floor.BedFar - Floor.Body - near) / Step + 0.01f) + 1;
            free = new bool[wide * deep]; tight = new bool[wide * deep];
            for (int i = 0; i < free.Length; i++)
            {
                var p = At(i);
                float gap = 1f;
                foreach (var t in all) gap = Mathf.Min(gap, t.Off(p));
                free[i] = gap >= body;
                tight[i] = gap < Floor.Body - 0.002f;
            }
            fromDoor = Spread(door = Cell(Floor.Doormat));
        }

        Trail()
        {
            left = Mathf.Min(Floor.GarageLeft, Floor.BedLeft) + Floor.Body; near = Mathf.Min(Floor.HallEnd, Floor.BedNear) + Floor.Body;
            wide = (int)((Floor.YardRight - Floor.Body - left) / Step + 0.01f) + 1; deep = (int)((Floor.YardFar - Floor.Body - near) / Step + 0.01f) + 1;
            free = new bool[wide * deep]; tight = new bool[wide * deep];
            for (int i = 0; i < free.Length; i++)
            {
                var p = At(i);
                free[i] = !Floor.Blocked(p, Slim);
                tight[i] = free[i] && Floor.Blocked(p, Floor.Body);
            }
            fromDoor = Spread(door = Cell(Floor.Mat));
        }

        Vector2 At(int i) => new Vector2(left + i % wide * Step, near + i / wide * Step);
        int Cell(Vector2 p) => Mathf.Clamp(Mathf.RoundToInt((p.x - left) / Step), 0, wide - 1) + wide * Mathf.Clamp(Mathf.RoundToInt((p.y - near) / Step), 0, deep - 1);

        /// <summary>You get from the door to right about there.</summary>
        public bool Reaches(Vector2 p) => (At(Nearest(p)) - p).magnitude < Step * 1.5f;

        /// <summary>The spot closest to there that you can get to.</summary>
        int Nearest(Vector2 p)
        {
            int c = Cell(p);
            if (fromDoor[c] < 1e6f) return c;
            float least = 1e9f;
            for (int i = 0; i < free.Length; i++)
            {
                if (fromDoor[i] >= 1e6f) continue;
                float far = (At(i) - p).sqrMagnitude;
                if (far < least) { least = far; c = i; }
            }
            return c;
        }

        /// <summary>How far every spot is from this one, on foot.</summary>
        float[] Spread(int from)
        {
            var far = new float[free.Length];
            for (int i = 0; i < far.Length; i++) far[i] = 1e6f;
            if (!free[from]) return far;
            // Steps are about as long as each other, so a queue that takes a spot again when there's a shorter way does it.
            var next = new Queue<int>();
            far[from] = 0f;
            next.Enqueue(from);
            while (next.Count > 0)
            {
                int i = next.Dequeue(), x = i % wide, z = i / wide;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, nz = z + dz;
                        if (dx == 0 && dz == 0 || nx < 0 || nz < 0 || nx >= wide || nz >= deep) continue;
                        int k = nz * wide + nx;
                        if (!free[k] || dx != 0 && dz != 0 && (!free[z * wide + nx] || !free[nz * wide + x])) continue; // not round a corner that sticks out
                        float d = far[i] + (dx != 0 && dz != 0 ? 1.41421f : 1f) * (tight[k] ? 40f : 1f);
                        if (d >= far[k] - 1e-3f) continue;
                        far[k] = d;
                        next.Enqueue(k);
                    }
            }
            return far;
        }

        /// <summary>For Floor.Clear: the nearest spot from where they can get out again.</summary>
        public static Vector2 Free(Vector2 p) => Now.Out(p);
        internal Vector2 Out(Vector2 p) => fromDoor[door] > 0f ? p : At(Nearest(p));

        /// <summary>For Floor.Way: where to walk to first from one place in here to another.</summary>
        public static Vector2 Next(Vector2 from, Vector2 to) => Now.Toward(from, to);

        internal Vector2 Toward(Vector2 from, Vector2 to)
        {
            int goal = Nearest(to), i = Nearest(from);
            if (!fields.TryGetValue(goal, out var field))
            {
                if (fields.Count > 24) fields.Clear();
                field = fields[goal] = Spread(goal);
            }
            if (field[i] >= 1e6f) return to;
            Vector2 best = At(i);
            bool got = (best - from).magnitude > 0.06f && field[i] > 0f;
            // Downhill, as far as they can walk straight.
            for (int steps = 0; steps < 400 && field[i] > 0f; steps++)
            {
                int down = i, x = i % wide, z = i / wide;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, nz = z + dz;
                        if (nx < 0 || nz < 0 || nx >= wide || nz >= deep) continue;
                        int k = nz * wide + nx;
                        if (field[k] < field[down] && (dx == 0 || dz == 0 || free[z * wide + nx] && free[nz * wide + x])) down = k;
                    }
                if (down == i) break;
                i = down;
                Vector2 spot = At(i);
                if ((spot - from).magnitude < 0.06f) continue;
                if (got && !Floor.Open(from, spot, Floor.Body - 0.01f)) break;
                best = spot; got = true;
            }
            return got ? best : to;
        }
    }
}
