using System.Collections.Generic;
using UnityEngine;

namespace FloorIsLava.Sim
{
    /// <summary>A room, or a doorway between two: the air in it. x and z on the floor plan, y from its floor to its ceiling.</summary>
    public struct Room
    {
        public string Name;
        public Vector3 From, To;
        public bool Holds(Vector3 p, float in_ = 0f) => p.x > From.x + in_ && p.x < To.x - in_ && p.y > From.y + in_ && p.y < To.y - in_ && p.z > From.z + in_ && p.z < To.z - in_;
    }

    /// <summary>A piece of furniture: which model, where its foot is, which way it faces (0 is +z, 90 is +x), how large.</summary>
    public struct Thing
    {
        public string Name, Model;
        public Vector3 At;
        public float Turn, Size;
        /// <summary>It moves, so the game draws it by itself. Everything else is part of the house, light and all.</summary>
        public bool Moves;
    }

    /// <summary>Something to hang from: a lamp on its cord, a toy plane, a blade of the ceiling fan.</summary>
    public sealed class Grip
    {
        public string Name;
        public Vector3 Anchor;
        public float Length;
        /// <summary>Which blade of the fan, or -1 for whatever swings.</summary>
        public int Blade = -1;
        /// <summary>How far the end of the cord is from straight below, over its length, and how fast that changes.</summary>
        public Vector2 Lean, Swing;
        /// <summary>Who hangs from it: 0, 1, or -1.</summary>
        public int By = -1;
        public Vector3 At, Vel;

        public void Place()
        {
            if (Blade >= 0) return;
            float down = Mathf.Sqrt(Mathf.Max(0.05f, 1f - Lean.sqrMagnitude));
            At = Anchor + new Vector3(Lean.x, -down, Lean.y) * Length;
        }
    }

    /// <summary>A banister: down it goes from A to B.</summary>
    public struct Rail { public string Name; public Vector3 A, B; public float Length => (B - A).magnitude; public Vector3 Way => (B - A).normalized; }

    /// <summary>Where the lava spouts up now and then.</summary>
    public struct Geyser
    {
        public Vector3 At;
        public float Phase;
        /// <summary>Less than 0: quiet. 0 to 1: bubbling. More than 1: out it comes, up to 2.</summary>
        public float State(float time)
        {
            float t = Mathf.Repeat(time + Phase * Rules.GeyserEvery, Rules.GeyserEvery) - (Rules.GeyserEvery - Rules.GeyserWarns - Rules.GeyserLasts);
            return t < 0f ? -1f : t < Rules.GeyserWarns ? t / Rules.GeyserWarns : 1f + (t - Rules.GeyserWarns) / Rules.GeyserLasts;
        }
    }

    /// <summary>
    /// The house: two storeys, five rooms, and what's in them. This is the plan that everything goes by: the rules, the bot, and
    /// through Art/TheFloorIsLava/layout.json the models and their light (a test writes that file and checks that it is up to date).
    /// The course is a spiral: up the bedroom (+z), along the hall (+x), down the stairs into the kitchen (-z), and through the
    /// living room (-x) to the couch, which is right under the bedroom.
    /// </summary>
    public sealed class House
    {
        /// <summary>The upper floor, and how high rooms are. It's a children's game: ceilings are out of reach.</summary>
        public const float Upper = 5.2f, Tall = 4.6f;
        public const float StairFrom = 24.8f, StairTo = 17f, StairLeft = 15.5f, StairRight = 18.3f;

        public static readonly Room[] Rooms =
        {
            R("Bedroom", -5f, 5f, 0f, 22f, Upper), R("Door1", -1.2f, 1.2f, 21.9f, 22.4f, Upper, 3.5f),
            R("Hall", -5f, 13f, 22.3f, 28.3f, Upper), R("Door2", 12.9f, 13.4f, 24.2f, 27.6f, Upper, 3.7f),
            new Room { Name = "Stairs", From = new Vector3(13.3f, 0f, 15f), To = new Vector3(21f, Upper + Tall, 28.3f) }, R("Door3", 14.3f, 19.5f, 14.6f, 15.1f, 0f, 3.8f),
            R("Kitchen", 11.5f, 22.3f, -4f, 14.7f, 0f), R("Door4", 11.1f, 11.6f, -2.3f, 0.3f, 0f, 3.5f),
            R("Living", -15f, 11.2f, -6.5f, 6f, 0f),
        };
        static Room R(string name, float x0, float x1, float z0, float z1, float y, float tall = Tall) => new Room { Name = name, From = new Vector3(x0, y, z0), To = new Vector3(x1, y + tall, z1) };

        /// <summary>The middle of the course, for who is ahead and which way the view turns by itself.</summary>
        public static readonly Vector3[] Path =
        {
            new Vector3(0f, Upper, 1f), new Vector3(0f, Upper, 23.4f), new Vector3(1.6f, Upper, 25.6f), new Vector3(14.4f, Upper, 26f), new Vector3(16.9f, Upper, 25.4f),
            new Vector3(16.9f, 0f, 17f), new Vector3(16.9f, 0f, 2.6f), new Vector3(14.6f, 0f, -0.6f), new Vector3(9.6f, 0f, -1f), new Vector3(-13f, 0f, -0.6f),
        };

        public readonly List<Solid> Solids = new List<Solid>();
        public readonly List<Thing> Things = new List<Thing>();
        public readonly List<Grip> Grips = new List<Grip>();
        public readonly List<Rail> Rails = new List<Rail>();
        public readonly List<Geyser> Geysers = new List<Geyser>();
        /// <summary>Where cushions lie at the start.</summary>
        public readonly List<Vector3> CushionHomes = new List<Vector3>();
        public readonly List<Solid> Floats = new List<Solid>(), Wagons = new List<Solid>(), Burners = new List<Solid>();
        public Solid Roller, Shelf, Vacuum;
        /// <summary>The desk chair on its wheels: how fast it rolls.</summary>
        public float Rolling;
        /// <summary>The bookcase: how far it has tipped (radians, up to Flat), and how fast it does.</summary>
        public float Toppled, Tipping;
        public bool Fallen;

        // ---------------------------------------------------------------- what the furniture is made of, to stand on

        struct Part
        {
            public float X, Z, W, D, Foot, Top, Bounce;
            public bool Round;
            public Part(float w, float d, float top, float x = 0f, float z = 0f, float foot = 0f, float bounce = 0f, bool round = false) { W = w; D = d; Top = top; X = x; Z = z; Foot = foot; Bounce = bounce; Round = round; }
        }

        /// <summary>Seen from behind: x is to the right, z to the front. The first one is what you're meant to stand on.</summary>
        static readonly Dictionary<string, Part[]> Bodies = new Dictionary<string, Part[]>
        {
            ["Bed"] = new[] { new Part(1.5f, 2.1f, 0.57f, z: 0.05f, bounce: 9.2f), new Part(1.5f, 0.12f, 1.1f, z: -1.05f) },
            ["ToyChest"] = new[] { new Part(1.2f, 0.7f, 0.55f) }, ["Desk"] = new[] { new Part(1.5f, 0.72f, 0.77f) },
            ["Chair"] = new[] { new Part(0.48f, 0.48f, 0.49f), new Part(0.46f, 0.05f, 1f, z: -0.215f, foot: 0.5f) },
            ["BeanBag"] = new[] { new Part(0.8f, 0.8f, 0.5f, bounce: 9f, round: true) }, ["Wardrobe"] = new[] { new Part(1.42f, 0.7f, 2.14f) }, ["Drawers"] = new[] { new Part(1.08f, 0.56f, 0.97f) },
            ["Block"] = new[] { new Part(0.64f, 0.64f, 0.64f) }, ["Teddy"] = new[] { new Part(0.36f, 0.36f, 0.48f, bounce: 9.4f, round: true) }, ["Pouf"] = new[] { new Part(1.1f, 1.1f, 0.48f, bounce: 7.6f, round: true) },
            ["Dressing"] = new[] { new Part(1.2f, 0.5f, 0.77f, z: -0.28f), new Part(0.4f, 0.4f, 0.48f, z: 0.33f, round: true) }, ["Sill"] = new[] { new Part(2.4f, 1.3f, 0.12f) },
            ["Bench"] = new[] { new Part(1.8f, 0.6f, 0.5f) }, ["LongBench"] = new[] { new Part(3.6f, 0.6f, 0.5f) }, ["Table"] = new[] { new Part(1.6f, 0.9f, 0.78f) }, ["Crate"] = new[] { new Part(0.92f, 0.92f, 0.91f) },
            ["Laundry"] = new[] { new Part(4.4f, 2.4f, 0.5f, bounce: 0.1f) }, ["RoundTable"] = new[] { new Part(1.2f, 1.2f, 0.78f, round: true) }, ["Stool"] = new[] { new Part(0.56f, 0.56f, 0.66f, round: true) },
            ["Washer"] = new[] { new Part(0.7f, 0.72f, 0.9f) }, ["Sink"] = new[] { new Part(1.8f, 0.66f, 0.92f) }, ["Stove"] = new[] { new Part(0.72f, 0.6f, 0.93f, z: 0.04f), new Part(0.72f, 0.08f, 1.13f, z: -0.3f) },
            ["Counter"] = new[] { new Part(1.5f, 0.66f, 0.92f) }, ["Toaster"] = new[] { new Part(0.56f, 0.4f, 0.36f, bounce: 8.8f) }, ["Fridge"] = new[] { new Part(0.78f, 0.74f, 1.86f) },
            ["TealChair"] = new[] { new Part(0.63f, 0.72f, 0.47f, z: 0.08f, bounce: 7.6f), new Part(0.2f, 0.72f, 0.67f, x: 0.415f, z: 0.08f), new Part(0.2f, 0.72f, 0.67f, x: -0.415f, z: 0.08f), new Part(1.03f, 0.18f, 0.89f, z: -0.355f) },
            ["Lounge"] = new[] { new Part(1.16f, 1.16f, 0.44f, round: true) },
            ["Piano"] = new[] { new Part(1.5f, 0.9f, 0.97f, z: 0.05f), new Part(1.1f, 1f, 0.97f, x: -0.2f, z: -0.9f), new Part(1.5f, 0.36f, 0.75f, z: 0.68f), new Part(0.72f, 0.4f, 0.53f, z: 1.2f) },
            ["Pool"] = new[] { new Part(2.5f, 1.41f, 0.87f, x: 0.14f) },
            ["Armchair"] = new[] { new Part(0.64f, 0.66f, 0.57f, z: 0.12f, bounce: 7.6f), new Part(0.2f, 0.7f, 0.71f, x: 0.42f, z: 0.12f), new Part(0.2f, 0.7f, 0.71f, x: -0.42f, z: 0.12f), new Part(1.04f, 0.24f, 1.1f, z: -0.355f) },
            ["RedSofa"] = new[] { new Part(1.85f, 0.7f, 0.47f, z: 0.09f, bounce: 7.6f), new Part(0.2f, 0.72f, 0.67f, x: 1.02f, z: 0.08f), new Part(0.2f, 0.72f, 0.67f, x: -1.02f, z: 0.08f), new Part(2.25f, 0.18f, 0.89f, z: -0.355f) },
            ["GlassTable"] = new[] { new Part(1.3f, 0.75f, 0.42f) },
            ["Couch"] = new[] { new Part(1.8f, 0.68f, 0.57f, z: 0.14f, bounce: 0.1f), new Part(0.2f, 0.75f, 0.72f, x: 0.99f, z: 0.1f), new Part(0.2f, 0.75f, 0.72f, x: -0.99f, z: 0.1f), new Part(2.18f, 0.26f, 1f, z: -0.34f) },
            ["OldTv"] = new[] { new Part(1.6f, 0.44f, 1.3f) }, ["Fireplace"] = new[] { new Part(2.1f, 0.74f, 1.69f), new Part(1.3f, 0.6f, 3.1f, z: -0.07f) }, ["Clock"] = new[] { new Part(0.56f, 0.43f, 2.18f) }, ["Arcade"] = new[] { new Part(0.73f, 0.84f, 1.76f) },
            ["Shelves"] = new[] { new Part(1.21f, 0.38f, 1.98f) }, ["Plant"] = new[] { new Part(0.5f, 0.5f, 0.5f, round: true) }, ["FloorLamp"] = new[] { new Part(0.36f, 0.36f, 0.06f, round: true) },
        };

        Solid Put(string name, string model, float x, float z, float floor, float turn = 0f, float size = 1f, Way way = Way.Still)
        {
            Things.Add(new Thing { Name = name, Model = model, At = new Vector3(x, floor, z), Turn = turn, Size = size });
            Solid first = null;
            if (!Bodies.TryGetValue(model, out var parts)) return null;
            float a = turn * Mathf.Deg2Rad, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
            foreach (var p in parts)
            {
                float px = p.X * size, pz = p.Z * size, h = (p.Top - p.Foot) * size;
                var s = new Solid
                {
                    Name = name, Way = way, Shape = p.Round ? Shape.Drum : Shape.Box, Turn = turn, Bounce = p.Bounce < 1f ? 0f : p.Bounce, Soft = p.Bounce > 0f,
                    At = new Vector3(x + px * cos + pz * sin, floor + p.Foot * size + h / 2f, z - px * sin + pz * cos), Half = new Vector3(p.W * size / 2f, h / 2f, p.D * size / 2f),
                };
                s.Home = s.At;
                s.Settle();
                Solids.Add(s);
                first ??= s;
            }
            return first;
        }

        /// <summary>Something the game draws by itself.</summary>
        Solid Move(string name, string model, Way way, Shape shape, Vector3 foot, Vector3 size, float turn = 0f, float scale = 1f)
        {
            Things.Add(new Thing { Name = name, Model = model, At = foot, Turn = turn, Size = scale, Moves = true });
            var s = new Solid { Name = name, Way = way, Shape = shape, Turn = turn, At = foot + Vector3.up * size.y / 2f, Half = shape == Shape.Drum ? new Vector3(size.x / 2f, size.y / 2f, size.x / 2f) : size / 2f };
            s.Home = s.At;
            s.Settle();
            Solids.Add(s);
            return s;
        }

        void Afloat(string name, string model, float x, float z, float floor, float wide, float rest, float turn, float bounce = 0f)
        {
            const float deep = 0.6f; // most of it is under
            var s = Move(name, model, Way.Float, Shape.Box, new Vector3(x, floor + rest - deep, z), new Vector3(wide, deep, wide), turn);
            s.Rest = rest; s.Index = Floats.Count; s.Bounce = bounce; s.Soft = bounce > 0f;
            Floats.Add(s);
        }

        void Lamp(string name, string model, float x, float z, float floor, float hangs)
        {
            float length = Tall - hangs;
            Grips.Add(new Grip { Name = name, Anchor = new Vector3(x, floor + Tall, z), Length = length, At = new Vector3(x, floor + hangs, z) });
            Things.Add(new Thing { Name = name, Model = model, At = new Vector3(x, floor + hangs, z), Size = 1f, Moves = true });
        }

        // ---------------------------------------------------------------- the plan

        public const int Trains = 2, Cars = 3;
        /// <summary>The toy railway: a long loop round this spot.</summary>
        public static readonly Vector3 Track = new Vector3(0.4f, Upper, 12.6f);
        public const float TrackHalf = 1.5f, TrackRound = 1.5f, TrainSpeed = 2.3f, CarApart = 1.12f;
        public const float TrackLength = 4f * TrackHalf + 2f * Mathf.PI * TrackRound;
        public static readonly Vector3 Hub = new Vector3(-2.4f, 2.95f, -0.6f);
        public const float BladeLong = 1.65f, FanSpeed = 1.35f;
        public const float RollFrom = 5.2f, RollTo = 0.5f;
        public const float VacuumFrom = -9.4f, VacuumTo = -11.9f, VacuumEvery = 7f;
        public static readonly Vector3 Start = new Vector3(1.1f, Upper, 1.3f);

        public House()
        {
            Walls();
            const float U = Upper;

            // The bedroom. Left: bed, wardrobe, toy plane, teddy. Middle: bean bag and railway. Right: desk, drawers, blocks.
            Put("Bed", "Bed", -3.85f, 4.9f, U, 90f);
            Put("Wardrobe", "Wardrobe", -4.63f, 8.9f, U, 90f);
            Lamp("Plane", "Plane", -3.5f, 12.3f, U, 3.0f);
            Put("Teddy", "Teddy", -3.6f, 16.7f, U, 160f, 2.6f);
            Put("Chest", "ToyChest", 0.6f, 4.8f, U);
            Put("BeanBag", "BeanBag", -0.5f, 7.6f, U, 200f, 1.3f);
            Put("Pouf", "Pouf", 0.2f, 17.7f, U);
            Put("DeskChair", "Chair", 3.4f, 4.6f, U, 200f, 1.1f);
            Put("Desk", "Desk", 4.62f, 6.0f, U, -90f);
            Put("Drawers", "Drawers", 4.68f, 9.4f, U, -90f);
            Put("Block1", "Block", 3.9f, 11.9f, U, 12f);
            Put("Block2", "Block", 4.2f, 14.3f, U, -20f);
            Put("Block3", "Block", 3.7f, 16.6f, U, 33f);
            Put("Dresser", "Dressing", 4.4f, 19f, U, -90f);
            Put("Toybox", "ToyChest", 0.7f, 19.8f, U, 180f);
            Put("Sill1", "Sill", 0f, 22.15f, U);
            for (int i = 0; i < Trains * Cars; i++)
            {
                var car = Move("Train", i % Cars == 0 ? "Engine" : "Wagon", Way.Wagon, Shape.Box, Track, new Vector3(0.62f, 0.5f, 1.0f));
                car.Index = i;
                Wagons.Add(car);
            }

            // The hall. Boxes that sink, lamps to swing on, or along the wall.
            Put("Bench1", "Bench", 1.2f, 25.6f, U);
            for (int i = 0; i < 3; i++) Afloat("Box" + (i + 1), "Box", 4.4f + 2.8f * i, 24.1f + 0.3f * (i % 2), U, 0.95f, 0.42f, 8f - 13f * i);
            Lamp("Lamp1", "Lamp", 4.7f, 26.3f, U, 2.65f);
            Lamp("Lamp2", "Lamp", 8.3f, 26.3f, U, 2.65f);
            Put("Drawers2", "Drawers", 3.9f, 27.98f, U, 180f);
            Put("Sideboard", "Table", 7.3f, 27.8f, U);
            Put("Crate1", "Crate", 10.4f, 27.4f, U, 10f);
            Put("Sill2", "Sill", 13.15f, 25.9f, U, 90f, 1.15f);
            Put("Bench2", "LongBench", 16.9f, 26.7f, U);
            Rails.Add(new Rail { Name = "RailL", A = new Vector3(StairLeft, U + 1f, StairFrom + 0.4f), B = new Vector3(StairLeft, 1f, StairTo + 0.1f) });
            Rails.Add(new Rail { Name = "RailR", A = new Vector3(StairRight, U + 1f, StairFrom + 0.4f), B = new Vector3(StairRight, 1f, StairTo + 0.1f) });

            // The kitchen. Over the table, or along the counter, where the stove is on.
            Put("Laundry", "Laundry", 16.9f, 11.9f, 0f);
            Put("Chair2", "Chair", 17.4f, 8.6f, 0f, -80f, 1.1f);
            Put("Table", "Table", 17.2f, 6f, 0f, 90f);
            Lamp("Lamp3", "Lamp", 16.1f, 3.9f, 0f, 2.65f);
            Geysers.Add(new Geyser { At = new Vector3(17f, 0f, 4.05f) });
            Put("RoundTable", "RoundTable", 16.6f, 2.3f, 0f);
            Put("Stool", "Stool", 14.4f, 0.2f, 0f);
            Put("Washer", "Washer", 11.88f, 10.4f, 0f, 90f);
            Put("Sink", "Sink", 11.85f, 9.13f, 0f, 90f);
            for (int i = 0; i < 2; i++)
            {
                var stove = Put("Stove" + (i + 1), "Stove", 11.86f, 7.85f - 0.74f * i, 0f, 90f, 1f, Way.Burner);
                stove.Index = i;
                Burners.Add(stove);
            }
            Put("Counter", "Counter", 11.85f, 5.97f, 0f, 90f);
            Put("Toaster", "Toaster", 11.85f, 5.75f, 0.92f, 90f, 1f, Way.Popper);
            Put("Fridge", "Fridge", 11.88f, 4.8f, 0f, 90f);
            Put("Sill3", "Sill", 11.35f, -1f, 0f, 90f, 1.08f);

            // The living room. Left: over the pool table. Middle: desk chair on wheels and the fan. Right: piano and bookcase.
            Put("Lounge", "Lounge", 7.8f, -0.5f, 0f);
            Put("TealChair", "TealChair", 8.45f, -3.4f, 0f, -75f, 1.15f);
            Put("Crate2", "Crate", 5.5f, -4.2f, 0f, -14f);
            Put("Pool", "Pool", 2f, -4.4f, 0f);
            Put("Ottoman", "Pouf", -2f, -4.1f, 0f);
            Geysers.Add(new Geyser { At = new Vector3(-3.6f, 0f, -3.8f), Phase = 0.5f });
            Put("Armchair", "Armchair", -5.4f, -3.8f, 0f, -34f, 1.1f);
            Roller = Move("Roller", "OfficeChair", Way.Roller, Shape.Drum, new Vector3(RollFrom, 0f, -0.6f), new Vector3(0.74f, 0.6f, 0.74f), 0f, 1.18f);
            for (int i = 0; i < 3; i++) Grips.Add(new Grip { Name = "Fan", Anchor = Hub, Length = BladeLong, Blade = i });
            Things.Add(new Thing { Name = "Fan", Model = "Fan", At = Hub, Size = 1f, Moves = true });
            Put("Pouf2", "Pouf", 8f, 1.9f, 0f, 0f, 0.9f);
            Put("Piano", "Piano", 4.7f, 3.1f, 0f, 90f);
            foreach (var s in Solids) if (s.Name == "Piano" && s.Top > 0.6f && s.Top < 0.9f) s.Way = Way.Keys;
            Shelf = Move("Shelf", "Bookcase", Way.Tipper, Shape.Box, new Vector3(2.88f, 0f, 3.1f), new Vector3(1.8f, 3f, 0.57f), -90f, 1.5f);
            Put("Chest3", "Drawers", -3f, 3.2f, 0f);
            Put("RedSofa", "RedSofa", -6.7f, 2.9f, 0f, 180f);
            Afloat("Raft1", "Seat", -5.3f, -0.6f, 0f, 0.95f, 0.26f, 14f);
            Put("GlassTable", "GlassTable", -7.6f, -0.6f, 0f, 0f, 1.2f);
            Lamp("Chandelier", "Chandelier", -10.7f, -0.6f, 0f, 2.6f);
            Vacuum = Move("Vacuum", "Vacuum", Way.Vacuum, Shape.Drum, new Vector3(VacuumFrom, 0f, -0.6f), new Vector3(1.1f, 0.26f, 1.1f));
            Afloat("Raft2", "Seat", -10f, 1.5f, 0f, 0.95f, 0.26f, -10f);
            Afloat("Raft3", "Seat", -11.9f, 1.0f, 0f, 0.95f, 0.26f, 21f);
            Put("Couch", "Couch", -13.7f, -0.6f, 0f, 90f, 1.25f, Way.Couch);

            // Along the walls, for the looks of it.
            Put("", "Shelves", -4.8f, 20f, U, 90f);
            Put("", "Arcade", -4.5f, 14.2f, U, 90f);
            Put("", "Shelves", -2.2f, 28.1f, U, 180f);
            Put("", "Clock", -4.6f, 25.4f, U, 90f);
            Put("", "Plant", 12.3f, 22.9f, U);
            Put("", "Plant", 20.4f, 27.7f, U, 40f);
            Put("", "OldTv", 1.2f, -6.2f, 0f);
            Put("", "Fireplace", -2.6f, 5.62f, 0f, 180f);
            Put("", "Shelves", 7.6f, 5.78f, 0f, 180f);
            Put("", "Shelves", 9.0f, 5.78f, 0f, 180f);
            Put("", "Plant", 10.6f, -5.9f, 0f);
            Put("", "FloorLamp", -14.2f, 1.7f, 0f);
            Put("", "FloorLamp", -14.2f, -2.9f, 0f);
            Put("", "Shelves", -9.4f, 5.78f, 0f, 180f);
            Put("", "Plant", -12.8f, 5.2f, 0f);
            for (int i = 0; i < 3; i++) Put("", "Counter", 21.95f, 9.4f - 1.5f * i, 0f, -90f);
            Put("", "Shelves", 22.1f, 1.2f, 0f, -90f);
            Put("", "Wardrobe", 19.6f, -3.62f, 0f);
            Put("", "Plant", 21.6f, 13.9f, 0f, 70f);
            Put("", "Plant", 20.4f, 15.6f, 0f, 20f);

            foreach (string on in new[] { "Chest", "Toybox", "Bench1", "Bench2", "Laundry", "Crate2", "Lounge", "Ottoman" })
            {
                var s = Named(on);
                CushionHomes.Add(new Vector3(s.At.x + (s.Half.x > 1f ? 0.5f : 0.22f), s.Top, s.At.z));
            }
            Step(0f, 0f, null);
        }

        public Solid Named(string name) => Solids.Find(s => s.Name == name);

        void Wall(float x0, float x1, float y0, float y1, float z0, float z1)
        {
            var s = new Solid { Name = "Wall", Way = Way.Wall, At = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), Half = new Vector3((x1 - x0) / 2f, (y1 - y0) / 2f, (z1 - z0) / 2f) };
            s.Home = s.At;
            s.Settle();
            Solids.Add(s);
        }

        /// <summary>A wall right across, with a doorway in it. along: true if it runs along x.</summary>
        void Pierced(bool along, float a0, float a1, float t0, float t1, float y0, float y1, float d0, float d1, float high)
        {
            void W(float a, float b, float lo, float hi) { if (along) Wall(a, b, lo, hi, t0, t1); else Wall(t0, t1, lo, hi, a, b); }
            W(a0, d0, y0, y1); W(d1, a1, y0, y1); W(d0, d1, y0 + high, y1);
        }

        void Walls()
        {
            const float U = Upper, T = Upper + Tall, W = 0.3f;
            // Upstairs
            Wall(-5f - W, 5f + W, U - 0.6f, T, -W, 0f); Wall(-5f - W, -5f, U - 0.6f, T, 0f, 28.6f); Wall(5f, 5f + W, U - 0.6f, T, 0f, 22f);
            Pierced(true, -5f, 13f, 22f, 22.3f, U, T, -1.2f, 1.2f, 3.5f);
            Wall(-5f, 21f, U - 0.6f, T, 28.3f, 28.6f);
            Pierced(false, 22.3f, 28.3f, 13f, 13.3f, U, T, 24.2f, 27.6f, 3.7f);
            // Round the stairs, both storeys
            Wall(13f, 13.3f, 0f, U, 15f, 28.3f); Wall(13f, 13.3f, U, T, 14.7f, 22.3f); Wall(21f, 21f + W, 0f, T, 14.7f, 28.6f); Wall(13.3f, 21f, 0f, U - 0.6f, 28.3f, 28.6f);
            Pierced(true, 13.3f, 21f, 14.7f, 15f, 0f, T, 14.3f, 19.5f, 3.8f);
            // Downstairs
            Wall(11.5f, 13.3f, 0f, Tall, 14.7f, 15f); Wall(21f, 22.6f, 0f, Tall, 14.7f, 15f);
            Wall(22.3f, 22.6f, 0f, Tall, -4.3f, 14.7f); Wall(11.5f, 22.3f, 0f, Tall, -4.3f, -4f);
            Pierced(false, -6.5f, 14.7f, 11.2f, 11.5f, 0f, Tall, -2.3f, 0.3f, 3.5f);
            Wall(-15f - W, 11.5f, 0f, Tall, -6.5f - W, -6.5f); Wall(-15f - W, 11.5f, 0f, Tall, 6f, 6f + W); Wall(-15f - W, -15f, 0f, Tall, -6.5f, 6f);
            // Floors and ceilings: what's in between is thick enough that nobody looks through it
            Wall(-5.3f, 13.3f, U - 0.6f, U - 0.03f, 0f, 28.3f); Wall(13.3f, 21f, U - 0.6f, U - 0.03f, StairFrom, 28.3f);
            Wall(-15.3f, 11.5f, Tall, Tall + 0.6f, -6.8f, 0f); Wall(-15.3f, -5.3f, Tall, Tall + 0.6f, 0f, 6.3f); Wall(5.3f, 11.5f, Tall, Tall + 0.6f, 0f, 6.3f); Wall(11.5f, 22.6f, Tall, Tall + 0.6f, -4.3f, 14.7f);
            Wall(-5.3f, 21.3f, T, T + 0.3f, -0.3f, 28.6f);
        }

        // ---------------------------------------------------------------- what moves

        /// <summary>A spot on the railway, `s` metres along it, and which way that goes in degrees.</summary>
        public static Vector3 OnTrack(float s, out float turn)
        {
            const float straight = 2f * TrackHalf, bend = Mathf.PI * TrackRound;
            s = Mathf.Repeat(s, TrackLength);
            if (s < straight) { turn = 0f; return Track + new Vector3(-TrackRound, 0f, s - TrackHalf); }
            s -= straight;
            if (s < bend) { float a = s / TrackRound; turn = a * Mathf.Rad2Deg; return Track + new Vector3(-Mathf.Cos(a) * TrackRound, 0f, TrackHalf + Mathf.Sin(a) * TrackRound); }
            s -= bend;
            if (s < straight) { turn = 180f; return Track + new Vector3(TrackRound, 0f, TrackHalf - s); }
            s -= straight;
            float b = s / TrackRound; turn = 180f + b * Mathf.Rad2Deg;
            return Track + new Vector3(Mathf.Cos(b) * TrackRound, 0f, -TrackHalf - Mathf.Sin(b) * TrackRound);
        }

        public static float CarAlong(int car, float time) => time * TrainSpeed + car / Cars * TrackLength / Trains - car % Cars * CarApart;

        /// <summary>0 is cold, 1 is about to be hot, 2 is hot.</summary>
        public static float Burning(int stove, float time)
        {
            float t = Mathf.Repeat(time / Rules.BurnerEvery + 0.5f * stove, 1f);
            return t < Rules.BurnerOn ? 2f : t > 1f - Rules.BurnerWarns ? (t - 1f + Rules.BurnerWarns) / Rules.BurnerWarns : 0f;
        }

        public static float VacuumAt(float time, out float vel)
        {
            float w = 2f * Mathf.PI / VacuumEvery, half = (VacuumFrom - VacuumTo) / 2f;
            vel = -half * w * Mathf.Sin(w * time);
            return VacuumFrom - half + half * Mathf.Cos(w * time);
        }

        public static Vector3 BladeAt(int blade, float time)
        {
            float a = time * FanSpeed + blade * 2f * Mathf.PI / 3f;
            return Hub + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * BladeLong;
        }

        /// <summary>When this spot of carpet turns to lava. Only the bedroom's hasn't yet when they come in.</summary>
        public static float MeltsAt(Vector3 p)
        {
            if (p.y < Upper - 1f || p.z > 22f) return 0f;
            return p.z < 2.6f ? Rules.MeltStart : Mathf.Lerp(Rules.MeltNear, Rules.MeltFar, (p.z - 2.6f) / 12f);
        }

        /// <summary>How high the lava is here.</summary>
        public static float LavaAt(Vector3 p)
        {
            if (p.y > Upper - 0.9f && (p.x < 13.4f || p.z > StairFrom)) return Upper;
            if (p.x < StairLeft || p.x > StairRight || p.z < StairTo || p.z > StairFrom) return 0f;
            return Mathf.Lerp(0f, Upper, (p.z - StairTo) / (StairFrom - StairTo));
        }

        /// <summary>Everything one step on. kids: where they stand, for what gives way under them.</summary>
        public void Step(float time, float dt, Kid[] kids)
        {
            foreach (var w in Wagons)
            {
                float s = CarAlong(w.Index, time);
                Vector3 at = OnTrack(s, out float turn), next = OnTrack(s + 0.05f, out float then);
                w.At = at + Vector3.up * 0.33f;
                w.Vel = (next - at) * (TrainSpeed / 0.05f);
                w.Spin = Mathf.DeltaAngle(turn, then) * Mathf.Deg2Rad * TrainSpeed / 0.05f;
                w.Turn = turn;
                w.Settle();
            }
            foreach (var f in Floats) Bob(f, time, dt, Stands(kids, f));
            foreach (var b in Burners) b.Hot = Burning(b.Index, time) >= 2f;
            Vacuum.At.x = VacuumAt(time, out float speed);
            Vacuum.Vel.x = speed;
            Roll(dt, kids);
            Tip(dt);
            foreach (var g in Grips) Hangs(g, time, dt, kids);
        }

        public static bool Stands(Kid[] kids, Solid on)
        {
            if (kids != null) foreach (var k in kids) if (k.Ground == on && k.Doing == Doing.Ground) return true;
            return false;
        }

        public static void Bob(Solid f, float time, float dt, bool loaded)
        {
            float was = f.At.y;
            f.Sunk = Mathf.Clamp01(f.Sunk + dt * (loaded ? 1f / Rules.SinkTime : -1f / Rules.RiseTime));
            float up = f.Rest * (1f - 1.05f * f.Sunk * f.Sunk) + 0.02f * Mathf.Sin(time * 1.7f + f.Index * 2.1f);
            f.At.y = f.Home.y - f.Rest + up;
            f.Vel.y = dt > 0f ? (f.At.y - was) / dt : 0f;
            f.Settle();
        }

        void Roll(float dt, Kid[] kids)
        {
            if (dt <= 0f) return;
            Kid on = null;
            if (kids != null) foreach (var k in kids) if (k.Ground == Roller && k.Doing == Doing.Ground) on = k;
            float push = on != null ? Mathf.Clamp(on.Wish.x, -1f, 1f) * 4.2f : Mathf.Clamp((RollFrom - Roller.At.x) * 1.5f, 0f, 2.2f) - Rolling * 1.2f;
            Rolling += push * dt;
            Rolling *= Mathf.Exp(-(on != null ? 0.25f : 0.9f) * dt);
            float x = Roller.At.x + Rolling * dt;
            if (x < RollTo || x > RollFrom) { x = Mathf.Clamp(x, RollTo, RollFrom); Rolling *= -0.25f; }
            Roller.Vel.x = (x - Roller.At.x) / dt;
            Roller.At.x = x;
        }

        public const float Flat = Mathf.PI / 2f;

        void Tip(float dt)
        {
            if (Fallen || Toppled <= 0f && Tipping <= 0f) return;
            Tipping += (1.2f + 6.5f * Mathf.Sin(Toppled)) * dt;
            Toppled = Mathf.Min(Flat, Toppled + Tipping * dt);
            Topple(Toppled);
        }

        /// <summary>The bookcase, leaning so far. Once it's down it is a bridge like any other box.</summary>
        void Topple(float lean)
        {
            Shelf.Lean = lean;
            Shelf.Settle();
            if (lean < Flat) return;
            Fallen = true;
            Shelf.Half = new Vector3(Shelf.Half.x, Shelf.Half.z, Shelf.Half.y);
            Shelf.Lean = 0f;
            Shelf.Home = Shelf.At;
            Shelf.Settle();
        }

        void Hangs(Grip g, float time, float dt, Kid[] kids)
        {
            Vector3 was = g.At;
            if (g.Blade >= 0) { g.At = BladeAt(g.Blade, time); Vector3 d = g.At - Hub; g.Vel = new Vector3(-d.z, 0f, d.x) * FanSpeed; return; }
            float length = g.Length + (g.By >= 0 ? 0.75f : 0f);
            Vector2 pull = -g.Lean * (Rules.Gravity / length) - g.Swing * (g.By >= 0 ? 0.12f : 0.8f);
            if (g.By >= 0 && kids != null)
            {
                // Legs out at the right moment: only pushing the way it already goes gets it higher.
                Vector2 wish = new Vector2(kids[g.By].Wish.x, kids[g.By].Wish.z);
                pull += wish * 2.6f / length * (g.Lean.sqrMagnitude > 0.45f ? 0.2f : 1f);
            }
            g.Swing += pull * dt;
            g.Lean += g.Swing * dt;
            if (g.Lean.sqrMagnitude > 0.64f) { g.Lean = g.Lean.normalized * 0.8f; g.Swing *= 0.6f; }
            g.Place();
            if (dt > 0f) g.Vel = (g.At - was) / dt;
        }

        // ---------------------------------------------------------------- how far

        public static readonly float[] Mark = Marks();
        static float[] Marks()
        {
            var m = new float[Path.Length];
            for (int i = 1; i < m.Length; i++) m[i] = m[i - 1] + (Path[i] - Path[i - 1]).magnitude;
            return m;
        }
        public static float Length => Mark[Mark.Length - 1];

        /// <summary>How many metres along the course somebody is who was at `last` a moment ago, and which way it goes from there (degrees).</summary>
        public static float Along(Vector3 at, float last, out float way)
        {
            float best = float.MaxValue, along = last;
            int on = 0;
            for (int i = 0; i + 1 < Path.Length; i++)
            {
                if (Mark[i + 1] < last - 12f || Mark[i] > last + 12f) continue;
                Vector3 a = Path[i], d = Path[i + 1] - a;
                float t = Mathf.Clamp01(Vector3.Dot(at - a, d) / d.sqrMagnitude), far = (a + d * t - at).sqrMagnitude;
                if (far < best) { best = far; along = Mark[i] + t * (Mark[i + 1] - Mark[i]); on = i; }
            }
            // Looks round the corner a little early.
            float ahead = along + 2.2f;
            while (on + 2 < Path.Length && ahead > Mark[on + 1]) on++;
            Vector3 w = Path[on + 1] - Path[on];
            way = Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg;
            return along;
        }
    }
}
