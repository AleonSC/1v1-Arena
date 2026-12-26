using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Den.Sim
{
    /// <summary>One picture: which file it's in, when it was taken, and what's written under it. A favourite has a place on the fridge's door too.</summary>
    public sealed class Photo
    {
        public string File, Day = "", Caption = "";
        /// <summary>On the fridge's door: its middle from the hinge along the door, and up from the floor, how crooked it hangs, in degrees, and which magnet holds it.</summary>
        public Vector2 At;
        public float Tilt;
        public int Magnet;
    }

    /// <summary>All the pictures of this machine's players, oldest first, and which of them are on the fridge.</summary>
    public sealed class Album
    {
        /// <summary>How many it holds, how many are on two open pages, how many the fridge's door has room for, how many magnets there are to choose from, and how much fits under a picture.</summary>
        public const int Most = 120, Spread = 8, OnDoor = 6, Magnets = 6, Words = 26;
        /// <summary>How large a print is, in the room, and the part of it with the picture on: that's square, and a bit above its middle.</summary>
        public const float Wide = 0.144f, Tall = 0.174f, Inner = 0.126f, Raised = 0.0145f;
        /// <summary>Where the middle of one can be on the door: clear of the handle, the name and the grille.</summary>
        public static readonly Vector2 Low = new Vector2(0.092f, 0.33f), High = new Vector2(0.436f, 1.395f);
        static readonly Vector2[] places = { new Vector2(0.362f, 1.110f), new Vector2(0.156f, 1.120f), new Vector2(0.354f, 0.912f), new Vector2(0.148f, 0.922f), new Vector2(0.364f, 0.716f), new Vector2(0.158f, 0.724f) };

        readonly List<Photo> photos = new List<Photo>(), door = new List<Photo>();
        public IReadOnlyList<Photo> Photos => photos;
        /// <summary>Those on the fridge. Whichever was put up last is on top.</summary>
        public IReadOnlyList<Photo> Door => door;

        public bool Full => photos.Count >= Most;
        public bool Up(Photo p) => door.Contains(p);
        /// <summary>How many times it opens. There's always one, if only to see that it's empty.</summary>
        public int Spreads => Math.Max(1, (photos.Count + Spread - 1) / Spread);

        public bool Add(Photo p)
        {
            if (Full || !Named(p.File) || photos.Exists(o => o.File == p.File)) return false;
            photos.Add(p);
            return true;
        }

        public void Throw(Photo p) { photos.Remove(p); door.Remove(p); }

        /// <summary>Onto the door, or to another place on it. False if there's no room for one more.</summary>
        public bool Pin(Photo p, Vector2 at)
        {
            if (!photos.Contains(p) || !door.Contains(p) && door.Count >= OnDoor) return false;
            door.Remove(p);
            door.Add(p);
            p.At = Within(at);
            return true;
        }

        public void Unpin(Photo p) => door.Remove(p);

        public static Vector2 Within(Vector2 at) => new Vector2(Mathf.Clamp(at.x, Low.x, High.x), Mathf.Clamp(at.y, Low.y, High.y));

        /// <summary>Where the next one goes if nobody minds: where it covers least of the others.</summary>
        public Vector2 Room(Photo but = null)
        {
            var best = places[0];
            float least = 1e9f;
            foreach (var place in places)
            {
                float covers = 0f;
                foreach (var o in door) if (o != but) covers += Mathf.Max(0f, Wide - Mathf.Abs(o.At.x - place.x)) * Mathf.Max(0f, Tall - Mathf.Abs(o.At.y - place.y));
                if (covers < least - 1e-6f) { least = covers; best = place; }
            }
            return best;
        }

        /// <summary>The one on top there, or null.</summary>
        public Photo Under(Vector2 at)
        {
            for (int i = door.Count - 1; i >= 0; i--)
            {
                // Straightened out first.
                float a = -door[i].Tilt * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
                Vector2 off = at - door[i].At;
                if (Mathf.Abs(off.x * c + off.y * s) < Wide * 0.5f && Mathf.Abs(off.y * c - off.x * s) < Tall * 0.5f) return door[i];
            }
            return null;
        }

        /// <summary>The next one on the door that way from this one, or itself. way: along the door and up.</summary>
        public Photo Beside(Photo from, Vector2 way)
        {
            if (from == null || !door.Contains(from)) return door.Count > 0 ? door[door.Count - 1] : null;
            Photo best = from;
            float least = 1e9f;
            foreach (var o in door)
            {
                Vector2 off = o.At - from.At;
                float along = Vector2.Dot(off, way), aside = Mathf.Abs(off.x * way.y - off.y * way.x);
                if (o == from || along < 0.02f || aside > along * 2f) continue;
                float far = along + aside * 2f;
                if (far < least) { least = far; best = o; }
            }
            return best;
        }

        /// <summary>The one next to it on the open pages, or on the next two: a page has two across and two down.</summary>
        public int Next(int from, int x, int y)
        {
            int spread = from / Spread, k = from % Spread, across = k / 4 * 2 + k % 2 + x, down = Math.Max(0, Math.Min(1, k % 4 / 2 + y));
            if (across < 0) { if (spread == 0) return from; spread--; across = 3; }
            if (across > 3) { if (spread + 1 >= Spreads) return from; spread++; across = 0; }
            return Math.Max(0, Math.Min(photos.Count - 1, spread * Spread + across / 2 * 4 + down * 2 + across % 2));
        }

        /// <summary>What somebody wrote, as far as it fits.</summary>
        public static string Written(string text)
        {
            var s = new StringBuilder();
            foreach (char c in text ?? "") if (s.Length < Words && !char.IsControl(c)) s.Append(c);
            return s.ToString();
        }

        /// <summary>A file's name, and nothing that leads anywhere else.</summary>
        static bool Named(string file)
        {
            if (string.IsNullOrEmpty(file) || file.Length > 40) return false;
            foreach (char c in file) if (!(c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '-')) return false;
            return true;
        }

        // ------------------------------------------------------------------ on disk

        /// <summary>A line for each: file, day, place on the door from the bottom one up (0: it isn't on it), where on it, tilt, magnet, and what's written on it.</summary>
        public string Save()
        {
            var s = new StringBuilder();
            string N(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);
            foreach (var p in photos) s.Append(p.File).Append('\t').Append(p.Day).Append('\t').Append(door.IndexOf(p) + 1).Append('\t').Append(N(p.At.x)).Append('\t').Append(N(p.At.y)).Append('\t').Append(N(p.Tilt)).Append('\t').Append(p.Magnet).Append('\t').Append(p.Caption).Append('\n');
            return s.ToString();
        }

        /// <summary>Leaves out whatever makes no sense, and keeps the rest.</summary>
        public static Album Load(string text)
        {
            var album = new Album();
            var up = new List<(int place, Photo photo)>();
            foreach (string line in (text ?? "").Split('\n'))
            {
                var part = line.TrimEnd('\r').Split('\t');
                if (part.Length < 8) continue;
                float N(int i) => float.TryParse(part[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float v) && !float.IsNaN(v) && !float.IsInfinity(v) ? v : 0f;
                var p = new Photo { File = part[0], Day = Written(part[1]), Caption = Written(part[7]), At = Within(new Vector2(N(3), N(4))), Tilt = Mathf.Clamp(N(5), -20f, 20f), Magnet = (int)Mathf.Clamp(N(6), 0f, Magnets - 1) };
                if (album.Add(p) && N(2) >= 1f) up.Add(((int)Mathf.Min(N(2), 1000f), p));
            }
            up.Sort((a, b) => a.place.CompareTo(b.place));
            foreach (var (_, p) in up) album.Pin(p, p.At);
            return album;
        }
    }
}
