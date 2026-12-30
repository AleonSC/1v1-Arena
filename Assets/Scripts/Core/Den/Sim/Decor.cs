using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>Where a prop is: its foot, which way it's turned and how far it leans to its side, both in degrees, and how large it is next to how it was made.</summary>
    public struct Posed
    {
        public Vector3 At;
        public float Turn, Lean, Size;

        public Posed(Vector3 at, float turn, float lean = 0f, float size = 1f) { At = at; Turn = turn; Lean = lean; Size = size; }

        public Vector2 Spot => new Vector2(At.x, At.z);

        /// <summary>From the prop's own numbers (x to its right, y up, z ahead) to the room's, and back.</summary>
        public Vector3 Out(Vector3 own)
        {
            float a = Lean * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            Vector2 flat = Floor.Turned(new Vector2(own.x * c - own.y * s, own.z), Turn);
            return At + new Vector3(flat.x, own.x * s + own.y * c, flat.y) * Size;
        }

        public Vector3 In(Vector3 room)
        {
            Vector3 d = (room - At) / Size;
            float a = Lean * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            Vector2 flat = Floor.Turned(new Vector2(d.x, d.z), -Turn);
            return new Vector3(flat.x * c + d.y * s, d.y * c - flat.x * s, flat.y);
        }

        public bool Same(Posed o) => (At - o.At).sqrMagnitude < 1e-6f && Mathf.Abs(Mathf.DeltaAngle(Turn, o.Turn)) < 0.05f && Mathf.Abs(Mathf.DeltaAngle(Lean, o.Lean)) < 0.05f && Mathf.Abs(Size - o.Size) < 1e-3f;
    }

    /// <summary>Something that can stand about in the lobby: what it's called, and the box it fits in, by its own numbers.</summary>
    public sealed class Decoration
    {
        /// <summary>Its model. One of the room's own is the part of Room.fbx by that name, a piece from the catalogue goes by Piece.Model, and what somebody has added to the project is LobbyProps/ and the file's name.</summary>
        public string Name;
        public string Label;
        public Vector3 Mid, Half;
        /// <summary>It stood in the room from the start, there.</summary>
        public bool Own;
        public Posed Home;
        /// <summary>That's behind the near wall, in the nook or the hallway: out of the picture along with those.</summary>
        public bool Beyond;
        /// <summary>It belongs on a wall.</summary>
        public bool Hangs;
        /// <summary>How high up other things can stand on it, or 0.</summary>
        public float Top;
        /// <summary>The project had it once, and doesn't any more. Its place is kept.</summary>
        public bool Missing;

        /// <summary>Somebody sits on it, or does something at it: it stays on the floor, as large as it is, and can't be taken away.</summary>
        public bool Used => Own && Floor.Uses(Name);
        /// <summary>That, or everybody walks on it.</summary>
        public bool Low => Used || Own && Name == "Rug";
        /// <summary>Whether people walk round it, unless somebody says otherwise.</summary>
        public bool Solid => Own && Floor.IsThing(Name, out var t) ? t.Half != Vector2.zero : !Hangs && Half.y * 2f >= 0.42f && Mathf.Max(Half.x, Half.z) >= 0.15f;
    }

    /// <summary>What there is to put into the lobby.</summary>
    public static class Props
    {
        public const string Added = "LobbyProps/";
        static readonly List<Decoration> all = new List<Decoration>();
        static readonly Dictionary<string, Decoration> names = new Dictionary<string, Decoration>();
        /// <summary>The room's own first, then what's in the catalogue, then what has been added to the project.</summary>
        public static IReadOnlyList<Decoration> All => all;

        public static Decoration Find(string name) => names.TryGetValue(name, out var p) ? p : null;

        /// <summary>From the start. text: Props.txt, which Art/Den/decor.py writes.</summary>
        public static void Read(string text)
        {
            all.Clear(); names.Clear();
            foreach (var line in text.Split('\n'))
            {
                var part = line.Trim().Split('|');
                if (part.Length < 5 || !Numbers(part[2], 5, out var at) || !Numbers(part[3], 3, out var mid) || !Numbers(part[4], 3, out var half)) continue;
                var p = new Decoration { Name = part[0].Trim(), Label = part[1].Trim(), Own = true, Home = new Posed(new Vector3(at[0], at[1], at[2]), at[3], at[4]), Mid = new Vector3(mid[0], mid[1], mid[2]), Half = new Vector3(half[0], half[1], half[2]) };
                p.Beyond = part.Length > 5 && part[5].Trim() == "near";
                p.Hangs = p.Home.At.y > 0.9f && p.Half.z < 0.03f;
                p.Top = p.Name == "Couch" || p.Name == "Loveseat" ? 0.57f : p.Name == "SofaTable" ? 0.76f : p.Name == "CoffeeTable" ? 0.405f : 0f;
                Add(p);
            }
            foreach (var f in Furniture.All)
            {
                // What goes into a wall isn't anything without one, and a race or a pet is more than its model.
                if (f.Model == null || f.Goes == Goes.Built || f.Goes == Goes.Toy || f.Trick == Trick.Pet) continue;
                Add(new Decoration { Name = f.Model, Label = f.Name, Mid = Vector3.up * (f.High * 0.5f), Half = new Vector3(f.Half.x, f.High * 0.5f, f.Half.y), Hangs = f.Goes == Goes.Wall, Top = f.Holds ? f.High : 0f });
            }
        }

        /// <summary>One more, or the same again.</summary>
        public static Decoration Add(Decoration p)
        {
            if (names.TryGetValue(p.Name, out var was)) all[all.IndexOf(was)] = p; else all.Add(p);
            return names[p.Name] = p;
        }

        internal static bool Numbers(string text, int least, out float[] all)
        {
            var part = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            all = new float[part.Length];
            if (part.Length < least) return false;
            for (int i = 0; i < all.Length; i++) if (!float.TryParse(part[i], NumberStyles.Float, CultureInfo.InvariantCulture, out all[i]) || float.IsNaN(all[i]) || float.IsInfinity(all[i])) return false;
            return true;
        }
    }

    /// <summary>One prop, somewhere in the lobby.</summary>
    public sealed class Placement
    {
        public Decoration Of;
        public Posed Now;
        /// <summary>People walk round it.</summary>
        public bool Solid;
        /// <summary>One of the room's own that has been taken away. It can always come back.</summary>
        public bool Gone;
        /// <summary>One of the room's own, not one more of them.</summary>
        public bool Own;

        public bool Moved => Own && !Now.Same(Of.Home);
        public bool Changed => !Own || Gone || Moved || Solid != Of.Solid;

        /// <summary>The box it's in, along its own sides but upright, however it leans: the middle of that in the room, and half its size.</summary>
        public void Box(out Vector3 mid, out Vector3 half)
        {
            float a = Now.Lean * Mathf.Deg2Rad, s = Mathf.Abs(Mathf.Sin(a)), c = Mathf.Abs(Mathf.Cos(a));
            mid = Now.Out(Of.Mid);
            half = new Vector3(Of.Half.x * c + Of.Half.y * s, Of.Half.x * s + Of.Half.y * c, Of.Half.z) * Now.Size;
        }

        /// <summary>It's in the way of whoever walks there: not if it's over their heads, or low enough to step over.</summary>
        public bool InTheWay { get { if (Gone || !Solid) return false; Box(out var mid, out var half); return mid.y - half.y < 1.5f && mid.y + half.y > 0.12f; } }

        /// <summary>What of it you bump into.</summary>
        public Placed Placed
        {
            get
            {
                Box(out var mid, out var half);
                return new Placed { Name = Of.Name, At = new Vector2(mid.x, mid.z), Half = new Vector2(half.x, half.z), Turn = Now.Turn, High = half.y * 2f };
            }
        }
    }

    /// <summary>What can be painted another colour in the dev mode. Boards: the planks below the wallpaper.</summary>
    public enum Surface { Wallpaper, Trim, Boards }

    /// <summary>
    /// How the lobby has been arranged in the dev mode (GameManager.DenDev.cs): which of its own props have been moved or taken away, what has been put there besides, and what colour the walls are.
    /// Lobby.txt keeps it, one line for everything that isn't the way the room was built. Floor.Arrange is what it means for whoever walks and sits there.
    /// </summary>
    public sealed class Decor
    {
        /// <summary>Everything, the room's own first.</summary>
        public readonly List<Placement> All = new List<Placement>();

        /// <summary>The colours that somebody has painted the house's surfaces, by Surface: 0xrrggbb. Null: as it was built.</summary>
        public readonly uint?[] Paint = new uint?[Surfaces];
        /// <summary>How many there are.</summary>
        public const int Surfaces = 3;
        /// <summary>What Lobby.txt calls them.</summary>
        static readonly string[] Named = { "wallpaper", "trim", "boards" };
        /// <summary>What they look like as built. The wallpaper's is what its stripes come to.</summary>
        public static readonly uint[] Built = { 0xd1c29a, 0x5a371f, 0x8f5f38 };

        public Decor() { foreach (var p in Props.All) if (p.Own) All.Add(new Placement { Of = p, Own = true, Now = p.Home, Solid = p.Solid }); }

        /// <summary>Something isn't the way the room was built.</summary>
        public bool Changed { get { foreach (var p in All) if (p.Changed) return true; return Array.Exists(Paint, c => c.HasValue); } }

        public Placement Add(Decoration of, Posed at)
        {
            var p = new Placement { Of = of, Now = at, Solid = of.Solid };
            All.Add(p);
            return p;
        }

        /// <summary>False if somebody would miss it.</summary>
        public bool Remove(Placement p)
        {
            if (!p.Own) return All.Remove(p);
            if (p.Of.Used) return false;
            return p.Gone = true;
        }

        /// <summary>One of the room's own goes back to where it was.</summary>
        public static void Home(Placement p) { if (!p.Own) return; p.Now = p.Of.Home; p.Solid = p.Of.Solid; p.Gone = false; }

        // ------------------------------------------------------------------ on paper

        const string Head = "# How the lobby is arranged. The game's dev mode writes this (F2 in the living room, in the editor or a development build).\n# move, add: name | x y z turn lean size | solid or open | for your own models, the middle and half of their box\n# paint: wallpaper, trim or boards | its colour, rrggbb\n";

        public string Write()
        {
            var s = new StringBuilder(Head);
            string N(params float[] v) => string.Join(" ", Array.ConvertAll(v, x => x.ToString("0.###", CultureInfo.InvariantCulture)));
            for (int i = 0; i < Surfaces; i++) if (Paint[i] is uint c) s.Append("paint | ").Append(Named[i]).Append(" | ").Append(c.ToString("x6")).Append('\n');
            foreach (var p in All)
            {
                if (!p.Changed) continue;
                if (p.Gone) { s.Append("hide | ").Append(p.Of.Name).Append('\n'); continue; }
                s.Append(p.Own ? "move | " : "add | ").Append(p.Of.Name).Append(" | ").Append(N(p.Now.At.x, p.Now.At.y, p.Now.At.z, Mathf.Repeat(p.Now.Turn, 360f), Mathf.DeltaAngle(0f, p.Now.Lean), p.Now.Size)).Append(p.Solid ? " | solid" : " | open");
                if (p.Of.Name.StartsWith(Props.Added)) s.Append(" | ").Append(N(p.Of.Mid.x, p.Of.Mid.y, p.Of.Mid.z, p.Of.Half.x, p.Of.Half.y, p.Of.Half.z)); // the same for everybody, before the model has even been loaded
                s.Append('\n');
            }
            return s.ToString();
        }

        /// <summary>What makes no sense in there is left out.</summary>
        public static Decor Read(string text)
        {
            var all = new Decor();
            foreach (var line in (text ?? "").Split('\n'))
            {
                if (line.StartsWith("#")) continue;
                var part = Array.ConvertAll(line.Split('|'), x => x.Trim());
                if (part.Length < 2 || part[1].Length == 0) continue;
                if (part[0] == "paint")
                {
                    int of = Array.IndexOf(Named, part[1]);
                    if (of >= 0 && part.Length > 2 && part[2].Length == 6 && uint.TryParse(part[2], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint c)) all.Paint[of] = c;
                    continue;
                }
                var own = all.All.Find(x => x.Own && x.Of.Name == part[1]);
                if (part[0] == "hide") { if (own != null) all.Remove(own); continue; }
                if (part.Length < 3 || !Props.Numbers(part[2], 6, out var n) || n[5] <= 0f) continue;
                var now = new Posed(new Vector3(n[0], n[1], n[2]), n[3], n[4], Mathf.Clamp(n[5], Least, Most));
                if (part[0] == "move")
                {
                    if (own == null) continue;
                    if (own.Of.Low) now = new Posed(new Vector3(now.At.x, own.Of.Home.At.y + Floor.Step(now.At.x, now.At.z), now.At.z), now.Turn);
                    own.Now = now;
                    if (part.Length > 3) own.Solid = part[3] == "solid";
                }
                else if (part[0] == "add")
                {
                    var of = Props.Find(part[1]);
                    if (of == null)
                    {
                        if (!part[1].StartsWith(Props.Added)) continue;
                        of = new Decoration { Name = part[1], Label = part[1].Substring(Props.Added.Length), Missing = true, Mid = Vector3.up * 0.25f, Half = Vector3.one * 0.25f };
                        if (part.Length > 4 && Props.Numbers(part[4], 6, out var box)) { of.Mid = new Vector3(box[0], box[1], box[2]); of.Half = new Vector3(box[3], box[4], box[5]); }
                    }
                    var p = all.Add(of, now);
                    if (part.Length > 3) p.Solid = part[3] == "solid";
                }
            }
            return all;
        }

        // ------------------------------------------------------------------ where something can go

        /// <summary>How small and how large anything gets.</summary>
        public const float Least = 0.1f, Most = 5f;
        /// <summary>What a prop snaps to: metres, and degrees.</summary>
        public const float Step = 0.05f, TurnStep = 15f;

        /// <summary>A flat top that things can stand on.</summary>
        struct Flat { public Placed Of; public float Up; }

        /// <summary>Tops of what's built in, and of what stands there now. but: not on itself.</summary>
        List<Flat> Tops(Placement but)
        {
            var tops = new List<Flat>();
            void Built(string name, float up) => tops.Add(new Flat { Of = Floor.Thing(name), Up = up });
            Built("KitchenTable", Floor.KitchenTop); Built("Counter", Floor.WorkTop); Built("GameTable", Floor.TableTop); Built("TvStand", 0.5f);
            tops.Add(new Flat { Of = new Placed { At = new Vector2((Floor.BarLeft + Floor.BarRight) / 2f, (Floor.HatchNear + Floor.HatchFar) / 2f), Half = new Vector2((Floor.BarRight - Floor.BarLeft) / 2f, (Floor.HatchFar - Floor.HatchNear) / 2f) }, Up = Floor.BarTop });
            foreach (var p in All)
                if (p != but && !p.Gone && p.Of.Top > 0f && Mathf.Abs(p.Now.Lean) < 1f) tops.Add(new Flat { Of = p.Placed, Up = p.Now.At.y + p.Of.Top * p.Now.Size });
            return tops;
        }

        /// <summary>How high the highest top is under there, or the floor. under: only up to that high.</summary>
        public float Support(Vector2 at, Placement but, float under = 99f)
        {
            float best = Floor.Ground(at.x, at.y);
            foreach (var t in Tops(but)) if (t.Up > best && t.Up <= under + 0.02f && t.Of.Off(at) <= 0f) best = t.Up;
            return best;
        }

        struct Room { public float Left, Right, Near, Far, Tall, Skin; } // Skin: how far its wallpaper or its boards stand out from there
        static Room[] Rooms(bool all) => all
            ? new[] { In(-Floor.Wide, Floor.RightWall, -Floor.Deep, Floor.Deep, Floor.Tall), In(Floor.KitchenLeft, Floor.KitchenRight, Floor.KitchenNear, Floor.KitchenFar, Floor.Tall, 0.012f), In(Floor.NookLeft, Floor.NookRight, -Floor.Deep - Floor.NookDeep, -Floor.Deep, Floor.NookTall),
                      In(Floor.HallLeft, Floor.HallRight, Floor.HallEnd, -Floor.Deep, Floor.BedTall, 0.026f) } // the bedroom has a mode of its own
            : new[] { In(-Floor.Wide, Floor.RightWall, -Floor.Deep, Floor.Deep, Floor.Tall), In(Floor.KitchenLeft, Floor.KitchenRight, Floor.KitchenNear, Floor.KitchenFar, Floor.Tall, 0.012f) };
        static Room In(float left, float right, float near, float far, float tall, float skin = 0.006f) => new Room { Left = left, Right = right, Near = near, Far = far, Tall = tall, Skin = skin };

        /// <summary>Out of the walls of whichever room it's in, or nearest to.</summary>
        public static Posed Fit(Decoration of, Posed p)
        {
            Room best = default;
            float least = 1e9f;
            foreach (var r in Rooms(true))
            {
                float far = new Vector2(p.At.x - Mathf.Clamp(p.At.x, r.Left, r.Right), p.At.z - Mathf.Clamp(p.At.z, r.Near, r.Far)).sqrMagnitude;
                if (far < least) { least = far; best = r; }
            }
            new Placement { Of = of, Now = p }.Box(out var mid, out var half);
            float a = p.Turn * Mathf.Deg2Rad, s = Mathf.Abs(Mathf.Sin(a)), c = Mathf.Abs(Mathf.Cos(a)), wide = half.x * c + half.z * s, deep = half.x * s + half.z * c;
            float Within(float at, float by, float lo, float hi) => hi - lo < by * 2f ? (lo + hi) / 2f : Mathf.Clamp(at, lo + by, hi - by);
            p.At.x += Within(mid.x, wide, best.Left, best.Right) - mid.x;
            p.At.z += Within(mid.z, deep, best.Near, best.Far) - mid.z;
            return p;
        }

        static float Round(float v, float to) => Mathf.Round(v / to) * to;

        /// <summary>
        /// Where the pointer drags something to: along the floor and up onto what it can stand on, or along the walls if it hangs there. from, way: the ray through the pointer. off: how far
        /// its foot is from the spot where it was picked up, and that spot from the floor. lift: how high above whatever it stands on it's meant to be. walls: those of the rooms at the back are there.
        /// </summary>
        public bool Drag(Placement p, Vector3 from, Vector3 way, Vector3 off, float lift, bool snap, bool walls, out Posed to)
        {
            to = p.Now;
            if (p.Of.Hangs) return Hang(p, from, way, snap, walls, ref to);
            float best = -1f;
            bool Try(float up, ref Posed into)
            {
                float down = from.y - (up + lift + off.y);
                if (way.y > -1e-3f || down < 0.05f) return false;
                float t = down / -way.y;
                if (t > 40f) return false;
                into.At = new Vector3(from.x + way.x * t + off.x, up + lift, from.z + way.z * t + off.z);
                if (snap) { into.At.x = Round(into.At.x, Step); into.At.z = Round(into.At.z, Step); into = Fit(p.Of, into); }
                return true;
            }
            if (!p.Of.Low)
                foreach (var t in Tops(p))
                {
                    var on = to;
                    if (t.Up > best && Try(t.Up, ref on) && t.Of.Off(on.Spot) <= 0f) { best = t.Up; to = on; }
                }
            if (best >= 0f) return true;
            if (!Try(0f, ref to)) return false;
            to.At.y = p.Of.Low ? p.Of.Home.At.y + Floor.Step(to.At.x, to.At.z) : Floor.Ground(to.At.x, to.At.z) + lift;
            return true;
        }

        bool Hang(Placement p, Vector3 from, Vector3 way, bool snap, bool all, ref Posed to)
        {
            float least = 40f;
            bool got = false;
            p.Box(out _, out var half);
            float back = (p.Of.Mid.z - p.Of.Half.z) * p.Now.Size;
            foreach (var r in Rooms(all))
                for (int side = 0; side < 4; side++)
                {
                    bool across = side < 2; // the walls on the left and on the right
                    float wall = side == 0 ? r.Left : side == 1 ? r.Right : side == 2 ? r.Near : r.Far, sign = side % 2 == 0 ? -1f : 1f, speed = across ? way.x : way.z;
                    if (speed * sign < 1e-3f) continue; // it comes from behind
                    float t = (wall - (across ? from.x : from.z)) / speed;
                    if (t <= 0.05f || t >= least) continue;
                    Vector3 at = from + way * t;
                    float along = across ? at.z : at.x, lo = across ? r.Near : r.Left, hi = across ? r.Far : r.Right;
                    if (along < lo || along > hi || at.y < 0f || at.y > r.Tall) continue;
                    least = t; got = true;
                    if (snap) { along = Round(along, Step); at.y = Round(at.y, Step); }
                    along = hi - lo < half.x * 2f ? (lo + hi) / 2f : Mathf.Clamp(along, lo + half.x, hi - half.x);
                    float mid = p.Of.Mid.y * p.Now.Size; // it's held by its middle
                    at.y = Mathf.Clamp(at.y, half.y, Mathf.Max(half.y, r.Tall - half.y)) - mid;
                    to.At = across ? new Vector3(wall - sign * (r.Skin - back), at.y, along) : new Vector3(along, at.y, wall - sign * (r.Skin - back));
                    to.Turn = side == 0 ? 90f : side == 1 ? 270f : side == 2 ? 0f : 180f;
                }
            return got;
        }

        // ------------------------------------------------------------------ what it does to the guests

        /// <summary>What nobody gets to any more, in words. Call it after Floor.Arrange.</summary>
        public static List<string> Troubles()
        {
            var all = new List<string>();
            void Say(string what) { if (!all.Contains(what)) all.Add(what); }
            foreach (var s in Floor.Seats)
                if (!Floor.Reaches(s.From)) Say(Floor.InGarage(s.At) ? "a seat in the garage" : s.Kind == Rest.Couch ? "the couch" : s.Kind == Rest.Beanbag ? "a bean bag" : s.Kind == Rest.Floor ? "a seat on the rug" : s.Kind == Rest.Bar ? "a bar stool" : "the game table");
            foreach (var s in Floor.Spots)
                if (!(s.What == Use.Arcade && !Floor.HasArcade) && !Floor.InAttic(s.From) && !Floor.Reaches(s.From)) Say(s.What == Use.Wardrobe ? "the closet" : s.What == Use.Phone ? "the phone" : s.What == Use.Boombox ? "the boombox" : s.What == Use.Lights ? s.Lamp == Lamp.Floor ? "the floor lamp" : s.Lamp == Lamp.Table ? "the table lamp" : "a light switch" : s.What == Use.Door ? "the front door" : s.What == Use.Shelf ? "the games"
                    : s.What == Use.Arcade ? "the arcade" : s.What == Use.Fridge ? "the fridge" : s.What == Use.Catalogue ? "the catalogue" : s.What == Use.Pool ? "the pool table" : s.What == Use.Yard ? "the sliding door" : s.What == Use.Cellar ? "the door to the basement" : s.What == Use.Attic || s.What == Use.Climb ? "the stairs to the attic" : "the camera");
            if (!Floor.Reaches(Floor.EatStand)) Say("where they eat");
            if (!Floor.Reaches(Floor.UnboxStand)) Say("where they open parcels");
            return all;
        }
    }
}
