using System.Collections.Generic;
using Dump.Sim;
using UnityEngine;

namespace Dump
{
    /// <summary>Everything that stands about and lights up: the pit from Blender, sun and sky, the incinerator with its flap and lamps, gulls.</summary>
    public sealed class DumpAir
    {
        static readonly Vector3 sunAngles = new Vector3(38f, 36f, 0f); // from behind whoever walks up to the incinerator
        public static Vector3 ToSun => Quaternion.Euler(sunAngles) * Vector3.back;
        static readonly Color Amber = new Color(1f, 0.6f, 0.16f);

        sealed class Gull { public Transform Root, Left, Right; public float Out, High, Speed, Turn; }

        readonly Transform button, flap, needle;
        readonly MeshRenderer lamp, fire, knob;
        readonly MeshRenderer[] bulbs = new MeshRenderer[6];
        readonly Gull[] gulls = new Gull[7];
        readonly Mesh sky;
        float burn, open, press, flash;
        Vector3 flashAt;
        readonly Vector3 buttonAt;

        /// <summary>How hard the fire burns, 0 to about 1.</summary>
        public float Burning => burn;

        public DumpAir(Transform root)
        {
            Make.Atmosphere(new Color(0.42f, 0.44f, 0.46f), new Color(0.4f, 0.37f, 0.33f), new Color(0.2f, 0.17f, 0.13f), Color.black, 0f);
            var sun = Make.Sun(root, Color.white, 1f, sunAngles); // only for its shadows
            sun.shadowStrength = 1f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.35f;

            DumpLook.Surface("Sky", root, sky = Ball(), "DumpSky");
            foreach (var r in DumpLook.Add("Pit", root).Values)
                if (r.name.StartsWith("Skyline")) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var oven = DumpLook.Add("Furnace", root);
            MeshRenderer Part(string name) { if (oven.TryGetValue(name, out var r)) return r; Debug.LogError("The incinerator has no " + name); return null; }
            knob = Part("Button"); fire = Part("Fire"); lamp = Part("Lamp");
            button = DumpLook.Joint(knob, root); flap = DumpLook.Joint(Part("Flap"), root); needle = DumpLook.Joint(Part("Needle"), root);
            buttonAt = button.localPosition;
            for (int i = 0; i < 6; i++) bulbs[i] = Part("Bulb" + i / 3 + i % 3);
            foreach (var r in new[] { lamp, fire, knob }) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            for (int i = 0; i < gulls.Length; i++)
            {
                var parts = DumpLook.Add("Gull", root);
                var g = gulls[i] = new Gull { Out = 9f + i * 4.5f, High = 13f + i * 3.1f % 8f, Speed = (i % 2 == 0 ? 1f : -1f) * (0.30f + 0.05f * (i % 3)), Turn = i * 1.9f };
                g.Root = parts["Bird"].transform.parent;
                while (g.Root.parent != root) g.Root = g.Root.parent;
                g.Left = DumpLook.Joint(parts["WingL"], g.Root); g.Right = DumpLook.Joint(parts["WingR"], g.Root);
                g.Root.localScale = Vector3.one * 1.25f;
            }
        }

        public void Drop() => Object.Destroy(sky);

        /// <summary>A ball round the viewer, seen from inside.</summary>
        static Mesh Ball()
        {
            const int Round = 24, High = 14;
            var at = new List<Vector3>();
            var corners = new List<int>();
            for (int y = 0; y <= High; y++)
                for (int x = 0; x <= Round; x++)
                {
                    at.Add(Geo.Way(x * 360f / Round, -90f + y * 180f / High));
                    if (y == High || x == Round) continue;
                    int i = y * (Round + 1) + x;
                    corners.AddRange(new[] { i, i + 1, i + Round + 1, i + 1, i + Round + 2, i + Round + 1 });
                }
            var m = new Mesh { name = "Sky" };
            m.SetVertices(at);
            m.SetTriangles(corners, 0);
            return m;
        }

        public void Flash(Vector3 at, float bright) { flashAt = at; flash = bright; }
        public void Press() => press = 1f;

        public void Update(DumpState s, float dt)
        {
            bool burning = s.Fire > 0f;
            float want = burning ? Mathf.Clamp01(s.Fire * 4f) * Mathf.Clamp01((Rules.FireFor - s.Fire) * 2f + 0.25f) : 0.07f;
            burn = Mathf.MoveTowards(burn, want, dt * 3f);
            open = Mathf.MoveTowards(open, burning && s.Fire > 0.25f && s.Fire < Rules.FireFor - 0.35f ? 1f : 0f, dt * 5f);
            press = Mathf.MoveTowards(press, 0f, dt * 2.6f);
            flash = Mathf.MoveTowards(flash, 0f, dt * flash * 5f + dt * 0.1f);
            float lick = 0.85f + 0.15f * Mathf.Sin(s.Time * 23f) * Mathf.Sin(s.Time * 9.7f);

            button.localPosition = buttonAt + new Vector3(0f, -0.034f, 0.012f) * Mathf.Clamp01(press * 2f);
            flap.localRotation = Quaternion.Euler(-100f * Mathf.SmoothStep(0f, 1f, open), 0f, 0f);
            needle.localRotation = Quaternion.Euler(0f, 0f, 75f - 150f * burn + 3f * Mathf.Sin(s.Time * 5f));
            DumpLook.Paint(fire, Amber, 0.25f + 2.4f * burn * lick);
            DumpLook.Paint(knob, Amber, burning ? 0.15f : 0.34f + 0.26f * Mathf.Sin(s.Time * 4f));
            DumpLook.Paint(lamp, Amber, burning ? 0.4f + 1.4f * Mathf.Max(0f, Mathf.Sin(s.Time * 16f)) : 0.25f);
            for (int i = 0; i < 6; i++)
            {
                bool lit = s.Divers[i / 3].Score > i % 3;
                Tinted(bulbs[i], Make.PlayerColors[i / 3], lit ? 1.1f : 0.02f);
            }

            var sun = ToSun;
            Shader.SetGlobalVector(sunId, new Vector4(sun.x, sun.y, sun.z, s.Time));
            // Closed, the flap lets only a glow through.
            Shader.SetGlobalVector(fireId, new Vector4(Pit.Mouth.x, Pit.Mouth.y + 0.05f, Pit.Mouth.z - 0.15f - 0.35f * open, burn * lick * (0.12f + 0.88f * open)));
            Shader.SetGlobalVector(flashId, new Vector4(flashAt.x, flashAt.y, flashAt.z, flash));

            for (int i = 0; i < gulls.Length; i++)
            {
                var g = gulls[i];
                float t = s.Time * g.Speed + g.Turn, wide = g.Out + 5f * Mathf.Sin(t * 0.37f + i);
                g.Root.localPosition = new Vector3(Mathf.Sin(t) * wide * 1.4f, g.High + 1.6f * Mathf.Sin(t * 0.9f + i * 2f), Mathf.Cos(t) * wide);
                var way = new Vector3(Mathf.Cos(t) * 1.4f, 0.12f * Mathf.Cos(t * 0.9f), -Mathf.Sin(t)) * Mathf.Sign(g.Speed);
                g.Root.localRotation = Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, -Mathf.Sign(g.Speed) * 24f);
                // A few beats, then a glide.
                float beat = Mathf.Clamp01(Mathf.Sin(s.Time * 0.6f + i * 1.7f) * 2f + 0.6f), wing = 12f + Mathf.Sin(s.Time * 9f + i) * 34f * beat;
                g.Left.localRotation = Quaternion.Euler(0f, 0f, -wing);
                g.Right.localRotation = Quaternion.Euler(0f, 0f, wing);
            }
        }

        static readonly int sunId = Shader.PropertyToID("_DumpSun"), fireId = Shader.PropertyToID("_DumpFire"), flashId = Shader.PropertyToID("_DumpFlash"), tint = Shader.PropertyToID("_Tint"), team = Shader.PropertyToID("_Team");
        static readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        static void Tinted(Renderer r, Color c, float glow)
        {
            block.Clear();
            block.SetVector(tint, new Vector4(c.r, c.g, c.b, 0f));
            block.SetVector(team, new Vector4(1f, 1f, 1f, glow));
            r.SetPropertyBlock(block);
        }
    }
}
