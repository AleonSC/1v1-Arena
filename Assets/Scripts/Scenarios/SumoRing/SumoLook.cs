using System.Threading.Tasks;
using UnityEngine;

namespace Sumo
{
    /// <summary>What Sumo Ring is printed with: the shaders and the shapes. Loaded the first time it is played, then kept.</summary>
    public static class SumoLook
    {
        public enum Part { Red, Blue, Ring, Still, Floats, Rice }
        static readonly string[] files = { "Wrestler0", "Wrestler1", "Ring", "Still", "Floats", "Rice" };

        static Material solid, paint, marks;
        static readonly Mesh[] meshes = new Mesh[files.Length];
        static readonly Task<Solid>[] solids = new Task<Solid>[files.Length];

        /// <summary>Its passes: 0 whatever has bones, 1 what stands still, 2 the ring; 3 and 4 the shadows of the first and of the last.</summary>
        public static Material Solid => solid != null ? solid : (solid = New("SumoRing/SumoSolid"));
        /// <summary>0: the lake and the outlines. 1: onto paper.</summary>
        public static Material Paint => paint != null ? paint : (paint = New("SumoRing/SumoPaint"));
        public static Material Marks => marks != null ? marks : (marks = New("SumoRing/SumoMarks"));
        /// <summary>The same as in Post Haste: ink on paper is ink on paper.</summary>
        public static Texture2D Noise => Posts.PostsLook.Noise;

        static Material New(string shader) => new Material(Resources.Load<Shader>(shader)) { hideFlags = HideFlags.HideAndDontSave };

        /// <summary>Starts on what takes a moment, on other threads: that is what the briefing is for.</summary>
        public static void Prepare()
        {
            bool threads = Application.platform != RuntimePlatform.WebGLPlayer;
            for (int i = 0; i < files.Length; i++)
            {
                if (meshes[i] != null || solids[i] != null) continue;
                var bytes = Resources.Load<TextAsset>("SumoRing/" + files[i]).bytes;
                solids[i] = threads ? Task.Run(() => SumoShapes.Read(bytes)) : Task.FromResult(SumoShapes.Read(bytes));
            }
            Posts.PostsLook.Prepare();
        }

        public static Mesh Shape(Part part)
        {
            int i = (int)part;
            if (meshes[i] != null) return meshes[i];
            Prepare();
            var s = solids[i].Result;
            solids[i] = null;
            var m = new Mesh { name = "Sumo " + part, hideFlags = HideFlags.HideAndDontSave };
            m.vertices = s.At; m.normals = s.Facing; m.colors32 = s.Color;
            m.SetUVs(0, s.More); m.SetUVs(1, s.Bone); m.SetUVs(2, s.Much);
            m.triangles = s.Triangles;
            m.UploadMeshData(true);
            return meshes[i] = m;
        }
    }
}
