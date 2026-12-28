using UnityEngine;

namespace Bmx
{
    /// <summary>What it's all made of, and the light. The shaders are in Resources/Bmx.</summary>
    public static class BmxLook
    {
        /// <summary>Alpha says which material: see BmxSolid.shader.</summary>
        public static Color Ply(Color c) => UI.Alpha(c, 0.8f);
        public static Color Concrete(Color c) => UI.Alpha(c, 0.6f);
        public static Color Steel(Color c) => UI.Alpha(c, 0.4f);
        public static Color Lit(Color c) => UI.Alpha(c, 0.2f);

        public static readonly Color Gold = new Color(1f, 0.78f, 0.22f);
        /// <summary>The four walls, in the order of Spot.</summary>
        public static readonly Color[] Walls = { new Color(0.98f, 0.55f, 0.16f), new Color(0.95f, 0.38f, 0.62f), new Color(0.30f, 0.74f, 0.42f), new Color(0.56f, 0.40f, 0.86f) };

        public static readonly Vector3 Sun = new Vector3(-0.62f, 0.42f, 0.66f);

        static Material world, still, sky;

        static Material From(string shader)
        {
            var s = Resources.Load<Shader>("Bmx/" + shader);
            return s != null && s.isSupported ? new Material(s) { hideFlags = HideFlags.HideAndDontSave } : null;
        }

        /// <summary>For the park: the grain is where it is in the world.</summary>
        public static Material World => world != null ? world : world = From("BmxSolid") ?? Make.Lit(new Color(0.75f, 0.68f, 0.6f));

        /// <summary>For whatever moves.</summary>
        public static Material Still
        {
            get
            {
                if (still != null) return still;
                still = From("BmxSolid") ?? Make.Lit(new Color(0.8f, 0.8f, 0.8f));
                still.SetFloat("_Still", 1f);
                return still;
            }
        }

        public static Material Sky => sky != null ? sky : sky = From("BmxSky");

        public static GameObject Put(Transform parent, Mesh mesh, Material material, string name, bool shadow = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            if (!shadow) Make.NoShadow(go);
            return go;
        }

        public static void Air(Transform parent)
        {
            Make.Atmosphere(new Color(0.50f, 0.58f, 0.72f), new Color(0.60f, 0.52f, 0.47f), new Color(0.36f, 0.30f, 0.27f), new Color(0.93f, 0.80f, 0.66f), 0.0035f);
            var turn = Quaternion.LookRotation(-Sun).eulerAngles;
            Make.Sun(parent, new Color(1f, 0.86f, 0.66f), 1.15f, turn);
            if (Sky == null) return;
            var dome = new Sculpt(1).Blob(Vector3.zero, Vector3.one, Color.white, null, 24, 14).Build("Bmx sky");
            dome.bounds = new Bounds(Vector3.zero, Vector3.one * 5000f);
            Put(parent, dome, Sky, "Sky", false);
        }
    }
}
