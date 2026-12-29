using Moon.Sim;
using UnityEngine;

namespace Moon
{
    /// <summary>
    /// What the shaders have to know about the lamps, the rooms they stand in and who is in their light: see Moon.cginc. A room
    /// is a box, and of each metre of its walls a texture says what comes through it.
    /// </summary>
    public sealed class MoonLight
    {
        public const int Rods = 14, Bodies = 4, Flares = 3;
        /// <summary>What Moon.cginc has room for: the shaders get this many of each, whatever the village has.</summary>
        public const int Lamps = 25, Rooms = 16;
        const int Wide = 56, Deep = 44, Along = 16;
        /// <summary>How much of a lamp's light comes through a sheet of paper.</summary>
        const float Paper = 0.3f;

        static readonly int way = Shader.PropertyToID("_MoonWay"), mood = Shader.PropertyToID("_MoonMood"), lampAt = Shader.PropertyToID("_MoonLampAt"), lampIn = Shader.PropertyToID("_MoonLampIn"),
            roomLo = Shader.PropertyToID("_MoonRoomLo"), roomHi = Shader.PropertyToID("_MoonRoomHi"), roof = Shader.PropertyToID("_MoonRoof"), roomMap = Shader.PropertyToID("_MoonRooms"), wallMap = Shader.PropertyToID("_MoonWalls"),
            storey = Shader.PropertyToID("_MoonStorey"), body = Shader.PropertyToID("_MoonBody"), rodA = Shader.PropertyToID("_MoonRodA"), rodB = Shader.PropertyToID("_MoonRodB");

        readonly Village place;
        readonly bool snows;
        readonly Texture2D rooms, walls;
        readonly Color32[] wall;
        readonly Vector4[] at = new Vector4[Lamps + Flares], inside = new Vector4[Lamps + Flares], lo = new Vector4[Rooms], hi = new Vector4[Rooms], roofs = new Vector4[Rooms];
        readonly Vector4[] bodies = new Vector4[Bodies], a = new Vector4[Bodies * Rods], b = new Vector4[Bodies * Rods];
        /// <summary>How strongly each lamp burns right now.</summary>
        public readonly float[] Burns;
        readonly float[] shown, warm = new float[Rooms];
        readonly float[] flare = new float[Flares], flareFor = new float[Flares], flareLeft = new float[Flares];
        int nextFlare;
        /// <summary>For each leaf: the places in `wall` it is part of, or -1.</summary>
        readonly int[,] cells;
        bool changed = true;

        public MoonLight(Village place, bool snows)
        {
            this.place = place;
            this.snows = snows;
            if (place.Lamps.Count > Lamps || place.Rooms.Count > Rooms) Debug.LogError(place.Name + " has more lamps or rooms than Moon.cginc has room for");
            rooms = new Texture2D(Wide, Deep, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Moon rooms" };
            walls = new Texture2D(Along, Rooms * 4, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Moon walls" };
            var map = new Color32[Wide * Deep];
            for (int z = 0; z < Deep; z++)
                for (int x = 0; x < Wide; x++)
                {
                    // Whatever has nothing over it counts for upstairs too: some have no ceiling, and some stand high up on a slope.
                    byte low = 0, high = 0;
                    for (int r = 0; r < place.Rooms.Count; r++)
                    {
                        var room = place.Rooms[r];
                        float px = x - Village.X + 0.5f, pz = z - Village.Z + 0.5f;
                        if (px < room.Min.x || px > room.Max.x || pz < room.Min.z || pz > room.Max.z) continue;
                        if (room.Min.y < place.Storey - 0.3f) { low = (byte)(r + 1); if (high == 0) high = low; }
                        else high = (byte)(r + 1);
                    }
                    map[z * Wide + x] = new Color32(low, high, 0, 255);
                }
            rooms.SetPixels32(map);
            rooms.Apply(false);

            Burns = new float[place.Lamps.Count];
            for (int i = 0; i < Burns.Length; i++)
            {
                var l = place.Lamps[i];
                at[i] = l.At;
                inside[i] = new Vector4(l.Room, l.Reach * 1.15f, 0f, 0f);
            }
            for (int i = 0; i < place.Rooms.Count; i++)
            {
                lo[i] = place.Rooms[i].Min; hi[i] = place.Rooms[i].Max;
                var h = place.Houses[place.Rooms[i].House];
                if (!h.Lofty) continue;
                // Its roof is its ceiling. The ridge runs the long way.
                bool x = h.Wide >= h.Deep;
                float half = (x ? h.Deep : h.Wide) * 0.5f;
                roofs[i] = new Vector4((x ? h.Z : h.X) + half, half, h.Top + 0.16f, h.Pitch);
                hi[i].y = roofs[i].z + half * h.Pitch;
                hi[i].w = x ? 1f : 2f;
            }

            // What is in the walls for good: lattice. The rest is leaves.
            wall = new Color32[Along * Rooms * 4];
            foreach (var h in place.Houses)
            {
                Bays(h, h.South, true, h.Z, h.X); Bays(h, h.North, true, h.Z + h.Deep, h.X);
                Bays(h, h.West, false, h.X, h.Z); Bays(h, h.East, false, h.X + h.Wide, h.Z);
                foreach (var w in h.Inner) Bays(h, w.Bays, w.AlongX, (w.AlongX ? h.Z : h.X) + w.At, (w.AlongX ? h.X : h.Z) + w.From);
            }
            shown = new float[place.Panels.Count];
            cells = new int[place.Panels.Count, 2];
            for (int i = 0; i < shown.Length; i++)
            {
                var p = place.Panels[i];
                shown[i] = -1f;
                Cells(p.Foot.y, p.AlongX, p.AlongX ? p.Foot.z : p.Foot.x, p.AlongX ? p.Foot.x : p.Foot.z, out cells[i, 0], out cells[i, 1]);
            }
        }

        /// <summary>The metre of wall at `along`, as the rooms on either side of it have it.</summary>
        void Cells(float floor, bool alongX, float line, float along, out int one, out int two)
        {
            one = two = -1;
            for (int r = 0; r < place.Rooms.Count; r++)
            {
                var room = place.Rooms[r];
                if (Mathf.Abs(room.Min.y - floor) > 0.4f) continue;
                float from = alongX ? room.Min.x : room.Min.z, to = alongX ? room.Max.x : room.Max.z, near = alongX ? room.Min.z : room.Min.x, far = alongX ? room.Max.z : room.Max.x;
                if (along < from || along > to) continue;
                int side = Mathf.Abs(near - line) < 0.1f ? 0 : Mathf.Abs(far - line) < 0.1f ? 1 : -1;
                if (side < 0) continue;
                int cell = (r * 4 + (alongX ? 2 : 0) + side) * Along + Mathf.Clamp((int)(along - from), 0, Along - 1);
                if (one < 0) one = cell; else two = cell;
            }
        }

        void Bays(House h, string bays, bool alongX, float line, float from)
        {
            for (int i = 0; i < bays.Length; i++)
            {
                if (bays[i] != 'L' && bays[i] != '.') continue;
                Cells(h.Floor, alongX, line, from + i + 0.5f, out int one, out int two);
                var c = bays[i] == 'L' ? new Color32(0, 0, 0, 255) : new Color32(0, 255, 0, 0);
                if (one >= 0) wall[one] = c;
                if (two >= 0) wall[two] = c;
            }
        }

        /// <summary>Doors that have moved or come down.</summary>
        void Walls(MoonState s)
        {
            for (int i = 0; i < shown.Length; i++)
            {
                float open = s.Burst[i] ? 1f : Mathf.Clamp01(s.Open[i]);
                if (open == shown[i]) continue;
                shown[i] = open;
                var c = new Color32((byte)(place.Panels[i].Wood ? 0 : Mathf.RoundToInt(255f * Paper * (1f - open))), (byte)Mathf.RoundToInt(open * 255f), (byte)Mathf.RoundToInt(0.335f * 0.5f * 255f), 0);
                for (int k = 0; k < 2; k++) if (cells[i, k] >= 0) wall[cells[i, k]] = c;
                changed = true;
            }
            if (!changed) return;
            changed = false;
            walls.SetPixels32(wall);
            walls.Apply(false);
        }

        /// <summary>Somebody who throws a shadow: `Rods` lines with a thickness. r: how far the furthest is from the middle. 0: nobody.</summary>
        public void Body(int i, Vector3 middle, float r, Vector4[] from, Vector4[] to)
        {
            bodies[i] = new Vector4(middle.x, middle.y, middle.z, r);
            if (r <= 0f) return;
            for (int k = 0; k < Rods; k++) { a[i * Rods + k] = from[k]; b[i * Rods + k] = to[k]; }
        }

        /// <summary>Light for a moment: sparks, a firecracker. room: where it is, -1 for outside.</summary>
        public void Flare(Vector3 where, int room, float power, float life)
        {
            int i = nextFlare++ % Flares, k = Lamps + i;
            at[k] = where;
            inside[k] = new Vector4(room, 9f, 0f, 0f);
            flare[i] = power; flareFor[i] = flareLeft[i] = life;
        }

        /// <summary>Light for as long as this is called every frame. i: 0 or 1.</summary>
        public void Hold(int i, Vector3 where, int room, float power)
        {
            nextFlare = 2; // and no spark takes its place
            at[Lamps + i] = where;
            inside[Lamps + i] = new Vector4(room, 9f, 0f, 0f);
            flare[i] = power; flareFor[i] = flareLeft[i] = 0.1f;
        }

        public void Update(MoonState s, float dt, float exposure)
        {
            Walls(s);
            for (int i = 0; i < Flares; i++)
            {
                flareLeft[i] = Mathf.Max(0f, flareLeft[i] - dt);
                float k = flareFor[i] > 0f ? flareLeft[i] / flareFor[i] : 0f;
                at[Lamps + i].w = flare[i] * k * k;
            }
            System.Array.Clear(warm, 0, warm.Length);
            for (int i = 0; i < Burns.Length; i++)
            {
                // Lit, it flares up a little too far; put out, it's gone at once. A flame is never quite still.
                float to = s.Lit[i] ? 1f : 0f, t = s.Time * 1.3f + i * 7.3f;
                Burns[i] = dt <= 0f ? to : Mathf.MoveTowards(Burns[i], to, dt * (to > 0f ? 3.2f : 9f));
                float flame = 0.93f + 0.05f * Mathf.Sin(t * 5.1f) * Mathf.Sin(t * 2.3f + 1f) + 0.04f * Mathf.PerlinNoise(t * 1.7f, i * 3.1f);
                var l = place.Lamps[i];
                float power = l.Kind == LampKind.Hanging ? 2.5f : l.Kind == LampKind.Stone ? 0.8f : l.Kind == LampKind.Afloat ? 0.6f : 2.1f;
                if (l.Room < 0 && l.Kind == LampKind.Hanging) power = 1.35f;
                at[i].w = power * Burns[i] * flame;
                if (l.Room < 0) continue;
                Vector3 size = place.Rooms[l.Room].Max - place.Rooms[l.Room].Min;
                warm[l.Room] += at[i].w * 1.5f / (2f * (size.x * size.z + size.x * size.y + size.z * size.y));
            }
            for (int i = 0; i < lo.Length; i++) lo[i].w = warm[i];
            // A little of it gets through to the room next door.
            for (int i = 0; i < place.Rooms.Count; i++)
                for (int k = 0; k < place.Rooms.Count; k++)
                    if (i != k && place.Rooms[i].House == place.Rooms[k].House && Touch(place.Rooms[i], place.Rooms[k])) lo[i].w += warm[k] * 0.16f;

            Shader.SetGlobalVector(way, new Vector4(World.Moon.x, World.Moon.y, World.Moon.z, s.Time));
            Shader.SetGlobalVector(mood, new Vector4(exposure, 1f, (place.Water < -50f ? 0f : place.Water) + 0.03f, snows ? 1f : 0f));
            Shader.SetGlobalFloat(storey, place.Storey);
            Shader.SetGlobalVectorArray(lampAt, at);
            Shader.SetGlobalVectorArray(lampIn, inside);
            Shader.SetGlobalVectorArray(roomLo, lo);
            Shader.SetGlobalVectorArray(roomHi, hi);
            Shader.SetGlobalVectorArray(roof, roofs);
            Shader.SetGlobalTexture(roomMap, rooms);
            Shader.SetGlobalTexture(wallMap, walls);
            Shader.SetGlobalVectorArray(body, bodies);
            Shader.SetGlobalVectorArray(rodA, a);
            Shader.SetGlobalVectorArray(rodB, b);
        }

        static bool Touch(Room a, Room b) => a.Min.x <= b.Max.x && a.Max.x >= b.Min.x && a.Min.z <= b.Max.z && a.Max.z >= b.Min.z && Mathf.Abs(a.Min.y - b.Min.y) < 1f;

        public void Drop() { Object.Destroy(rooms); Object.Destroy(walls); }
    }
}
