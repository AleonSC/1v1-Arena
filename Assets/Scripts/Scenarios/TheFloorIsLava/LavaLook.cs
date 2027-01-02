using System.Collections.Generic;
using Den;
using FloorIsLava.Sim;
using UnityEngine;

namespace FloorIsLava
{
    /// <summary>
    /// Brings in the models made in Blender (see Art/TheFloorIsLava), gives them their materials, and tells the shaders how hot it is.
    /// Every mesh is named Part_Material, and that is all the game goes by.
    /// </summary>
    public static class LavaLook
    {
        /// <summary>Texture, smoothness, metalness, and 1 if it's a picture (see House.shader). Many are borrowed from the living room and the museum.</summary>
        static readonly Dictionary<string, (string texture, float smooth, float metal, float sort)> Table = new Dictionary<string, (string, float, float, float)>
        {
            ["Stars"] = ("TheFloorIsLava/Stars", 0.14f, 0f, 0f), ["Leaves"] = ("TheFloorIsLava/Leaves", 0.14f, 0f, 0f), ["Wallpaper"] = ("Den/Wallpaper", 0.16f, 0f, 0f), ["Plaid"] = ("Den/Plaid", 0.06f, 0f, 0f), ["Quilt"] = ("Den/Quilt", 0.06f, 0f, 1f),
            ["Decal"] = ("Den/Decals", 0.45f, 0f, 1f), ["Screen"] = ("Den/Decals", 0.8f, 0f, 1f), ["Paper"] = ("Den/Posters", 0.3f, 0f, 1f), ["Panel"] = ("Heist/Wood", 0.42f, 0f, 0f), ["Wood"] = ("Heist/Wood", 0.55f, 0f, 0f),
            ["Steel"] = ("Heist/Metal", 0.6f, 0.85f, 0f), ["Plastic"] = ("Heist/Smooth", 0.55f, 0f, 0f), ["Gloss"] = ("Heist/Smooth", 0.9f, 0f, 0f), ["Rubber"] = ("Heist/Smooth", 0.3f, 0f, 0f), ["Paint"] = ("Heist/Smooth", 0.6f, 0f, 0f),
            ["Cloth"] = ("Heist/Fabric", 0.06f, 0f, 0f), ["Plaster"] = ("Heist/Plaster", 0.18f, 0f, 0f), ["Stone"] = ("Heist/Stone", 0.3f, 0f, 0f), ["Cardboard"] = ("Heist/Smooth", 0.12f, 0f, 0f),
            ["Glow"] = ("Heist/Smooth", 0.5f, 0f, 0f), ["Shade"] = ("Heist/Fabric", 0.05f, 0f, 0f), ["Sky"] = ("Heist/Smooth", 0f, 0f, 0f),
        };

        static readonly Dictionary<string, Material> still = new Dictionary<string, Material>(), moving = new Dictionary<string, Material>();
        static Shader solid, melt;
        static readonly int stage = Shader.PropertyToID("_DenStage"), now = Shader.PropertyToID("_LavaNow"), power = Shader.PropertyToID("_LavaPower"), feet = Shader.PropertyToID("_LavaFeet"), team = Shader.PropertyToID("_LavaTeam"),
            spouts = Shader.PropertyToID("_LavaSpouts"), things = Shader.PropertyToID("_LavaThings");

        /// <summary>How strong the light from the lava and from the lamps is, next to how it was baked.</summary>
        const float Heat = 0.36f, Lamps = 1.35f;

        static Shader Load(string name)
        {
            var s = Resources.Load<Shader>("TheFloorIsLava/" + name);
            if (s != null) return s;
            Debug.LogError("Missing shader: Resources/TheFloorIsLava/" + name);
            return Make.LitBase.shader;
        }

        /// <summary>Call when a round is set up: the light that never changes.</summary>
        public static void Prepare()
        {
            if (solid == null) { solid = Load("House"); melt = Load("Lava"); }
            foreach (string name in new[] { "Light", "Heat", "AirRoom", "AirHeat", "Map", "Flow" }) BakedLight.Set("_Lava" + name, Resources.Load<Texture2D>("TheFloorIsLava/" + name));
        }

        /// <summary>
        /// The clock, how bright the lava is in the bedroom, in the rest of the upper floor and downstairs, and what is where.
        /// While this is called, whatever the living room's shader draws stands in this house: see Off.
        /// </summary>
        public static void Now(float time, Vector3 glows, Vector4[] landings, Vector4[] colours, Vector4[] geysers, Vector4[] floating)
        {
            Shader.SetGlobalVector(stage, new Vector4(2f, 0f, 0f, 0f));
            Shader.SetGlobalVector(now, new Vector4(time, glows.x * Heat, glows.y * Heat, glows.z * Heat));
            Shader.SetGlobalVector(power, new Vector4(Lamps, Lamps, Lamps, 1f));
            Shader.SetGlobalVectorArray(feet, landings);
            Shader.SetGlobalVectorArray(team, colours);
            Shader.SetGlobalVectorArray(spouts, geysers);
            Shader.SetGlobalVectorArray(things, floating);
        }

        /// <summary>Back to the living room.</summary>
        public static void Off() => Shader.SetGlobalVector(stage, Vector4.zero);

        static void Picture(Material m, string slot, string name)
        {
            var t = Resources.Load<Texture2D>(name);
            if (t != null) m.SetTexture(slot, t); // or it keeps the shader's own
        }

        /// <summary>house: it never moves, and its light is baked.</summary>
        static Material Get(string name, bool house)
        {
            var all = house ? still : moving;
            if (all.TryGetValue(name, out var m) && m != null) return m;
            if (!Table.TryGetValue(name, out var row)) row = Table["Paint"];
            m = new Material(solid) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            Picture(m, "_Main", row.texture);
            Picture(m, "_Bumps", row.texture + "Bumps");
            m.SetVector("_Look", new Vector4(row.smooth, row.metal, row.sort, name == "Glow" ? 1f : name == "Shade" ? 2f : name == "Sky" ? 4f : 0f));
            m.SetFloat("_Still", house ? 1f : 0f);
            m.SetColor("_Glow", new Color(0f, 0f, 0f, name == "Glow" ? 2.4f : name == "Shade" ? 0.8f : 1f));
            return all[name] = m;
        }

        static Material Molten(bool spout)
        {
            string name = spout ? "Spout" : "Lava";
            if (moving.TryGetValue(name, out var m) && m != null) return m;
            m = new Material(melt) { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            Picture(m, "_Carpet", "Den/Carpet");
            m.SetFloat("_Spout", spout ? 1f : 0f);
            return moving[name] = m;
        }

        /// <summary>A new copy of a model, facing +z.</summary>
        public static DenModel Add(string name, Transform parent, bool house = false)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            var source = Resources.Load<GameObject>("TheFloorIsLava/" + name);
            var model = new DenModel(holder);
            if (source == null) { Debug.LogError("Missing model: Resources/TheFloorIsLava/" + name); return model; }
            // The file's own turn (Blender's z is up) stays on the nodes under the holder.
            Object.Instantiate(source, holder, false);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                int cut = r.name.LastIndexOf('_');
                string part = cut > 0 ? r.name.Substring(0, cut) : "Body", made = cut > 0 ? r.name.Substring(cut + 1) : "Paint";
                r.sharedMaterial = part == "Lava" || part == "Spout" ? Molten(part == "Spout") : Get(made, house);
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                model.Add(part, made, r);
            }
            return model;
        }
    }

    /// <summary>The house, and which of its rooms can be seen: one looks through the doorways, and what is behind other walls isn't drawn.</summary>
    public sealed class LavaRooms
    {
        /// <summary>Which rooms a doorway joins.</summary>
        static readonly (string door, string a, string b)[] Doors = { ("Door1", "Bedroom", "Hall"), ("Door2", "Hall", "Stairs"), ("Door3", "Stairs", "Kitchen"), ("Door4", "Kitchen", "Living") };

        readonly DenModel model;
        readonly Dictionary<string, List<Renderer>> parts = new Dictionary<string, List<Renderer>>();
        readonly HashSet<string> seen = new HashSet<string>(), shown = new HashSet<string>();
        readonly Dictionary<string, Room> rooms = new Dictionary<string, Room>();

        public LavaRooms(Transform parent)
        {
            model = LavaLook.Add("House", parent, true);
            foreach (var r in House.Rooms) rooms[r.Name] = r;
            foreach (var (part, _, r) in model.All)
            {
                string room = part.StartsWith("Burner") ? "Kitchen" : part;
                if (!parts.TryGetValue(room, out var all)) parts[room] = all = new List<Renderer>();
                all.Add(r);
                shown.Add(room);
            }
        }

        /// <summary>How hot the rings of a stove are: 0 is cold, 2 is hot.</summary>
        public void Stove(int n, float heat, float flicker) => model.Glow("Burner" + (n + 1), heat < 1f ? 0.05f + 0.9f * heat * flicker : 3.4f + 0.4f * flicker);

        public void Begin() => seen.Clear();

        public void Look(Camera cam)
        {
            Vector3 at = cam.transform.position;
            Rect all = new Rect(0f, 0f, 1f, 1f);
            bool inside = false;
            foreach (var r in House.Rooms)
            {
                if (!r.Holds(at, -0.3f)) continue;
                inside = true;
                if (!r.Name.StartsWith("Door")) { Through(cam, r.Name, null, all, 0); continue; }
                foreach (var d in Doors) if (d.door == r.Name) { Through(cam, d.a, d.door, all, 0); Through(cam, d.b, d.door, all, 0); }
            }
            if (!inside) foreach (var r in rooms.Keys) seen.Add(r);
        }

        void Through(Camera cam, string room, string from, Rect part, int depth)
        {
            seen.Add(room);
            if (depth > 4) return;
            foreach (var d in Doors)
            {
                if (d.door == from || d.a != room && d.b != room || !Gap(cam, rooms[d.door], part, out Rect left)) continue;
                Through(cam, d.a == room ? d.b : d.a, d.door, left, depth + 1);
            }
        }

        /// <summary>What part of the picture a doorway takes up.</summary>
        static bool Gap(Camera cam, Room door, Rect part, out Rect left)
        {
            float x0 = 1f, x1 = 0f, y0 = 1f, y1 = 0f;
            int behind = 0;
            left = part;
            for (int i = 0; i < 8; i++)
            {
                Vector3 v = cam.WorldToViewportPoint(new Vector3((i & 1) == 0 ? door.From.x : door.To.x, (i & 2) == 0 ? door.From.y : door.To.y, (i & 4) == 0 ? door.From.z : door.To.z));
                if (v.z < 0.05f) { behind++; continue; }
                x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y);
            }
            if (behind == 8) return false;
            if (behind > 0) return true; // right next to it
            x0 = Mathf.Max(x0, part.xMin); x1 = Mathf.Min(x1, part.xMax); y0 = Mathf.Max(y0, part.yMin); y1 = Mathf.Min(y1, part.yMax);
            left = new Rect(x0, y0, x1 - x0, y1 - y0);
            return x1 > x0 && y1 > y0;
        }

        public void End()
        {
            seen.Add("Sky");
            foreach (var p in parts)
            {
                bool on = seen.Contains(p.Key);
                if (on == shown.Contains(p.Key)) continue;
                if (on) shown.Add(p.Key); else shown.Remove(p.Key);
                foreach (var r in p.Value) r.enabled = on;
            }
        }
    }
}
