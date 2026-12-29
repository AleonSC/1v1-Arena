using Den.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Den
{
    /// <summary>
    /// The arcade cabinet from Pixel Clicker's studio intro, switched on: the picture on its glass, the bulbs that chase each other
    /// round its name, the START button that asks to be pressed, and the stick that goes along with whoever plays. The game on it is
    /// VectorSector, and VectorPicture turns that into triangles.
    /// </summary>
    public sealed class DenArcade
    {
        const int Wide = 1024, Tall = 576;
        const float Chase = 7f; // how many bulbs further a second, as in the intro
        const float Lit = 3.6f, Dim = 0.22f;

        readonly VectorPicture lines = new VectorPicture();
        readonly RenderTexture drawn, picture;
        readonly Material ink, glow, glass;
        readonly Camera eye;
        readonly DenModel cabinet;
        readonly Transform stick;
        Mesh mesh;
        int fits; // that many corners
        float wait;
        Vector2 leans;

        /// <summary>What's on the glass.</summary>
        public Texture Picture => picture;
        /// <summary>Where the player's mouse points, in the picture's own pixels, if they aim with one.</summary>
        public Vector2? Cross { set => lines.Cross = value; }

        /// <summary>nest: the bedroom, where the cabinet stands once they've bought it.</summary>
        public DenArcade(Transform root, DenNest nest)
        {
            cabinet = nest.Pieces;
            // Drawn in the colours as they were picked, so that glows add up the same in every project, and then turned into a picture like any other.
            drawn = new RenderTexture(Wide, Tall, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "Arcade", antiAliasing = 4, hideFlags = HideFlags.DontSave };
            picture = new RenderTexture(Wide, Tall, 0, RenderTextureFormat.ARGB32) { name = "Arcade glass", useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, anisoLevel = 4, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            ink = new Material(Resources.Load<Shader>("Den/DenVector")) { hideFlags = HideFlags.DontSave };
            glow = new Material(Resources.Load<Shader>("Den/DenVectorGlass")) { hideFlags = HideFlags.DontSave };
            glass = DenLook.Screen();
            glass.SetFloat("_Show", 2f);
            glass.SetTexture("_Menu", picture);
            glass.SetVector("_On", new Vector4(0.86f, 0f, 0f, 0f));
            foreach (var (part, made, r) in cabinet.All) if (part == Furniture.Cabinet && made == "Screen") r.sharedMaterial = glass;

            // Far below the room, where no other camera ever looks.
            var stage = new GameObject("Vector Sector").transform;
            stage.SetParent(root, false);
            stage.localPosition = new Vector3(0f, -2000f, 0f);
            Fit(24000);
            stage.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var shown = stage.gameObject.AddComponent<MeshRenderer>();
            shown.sharedMaterial = ink;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            shown.receiveShadows = false;
            eye = new GameObject("Arcade camera").AddComponent<Camera>();
            eye.transform.SetParent(stage, false);
            eye.transform.localPosition = new Vector3(0f, 0f, -5f);
            eye.enabled = false; // it is told when
            eye.orthographic = true;
            eye.orthographicSize = VectorSector.ViewTall / 2f;
            eye.nearClipPlane = 1f; eye.farClipPlane = 10f;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = Color.black;
            eye.allowHDR = false;
            eye.useOcclusionCulling = false;
            eye.targetTexture = drawn;
            eye.aspect = VectorSector.ViewWide / VectorSector.ViewTall;

            // On the cabinet, whichever way that has been turned: it looks along its own z.
            var ball = DenLook.Add("Stick", nest.Place(Furniture.Cabinet), false, DenLook.Standing);
            foreach (var (_, _, r) in ball.All) nest.Inside.Add(r);
            stick = ball.Root;
            stick.localPosition = Floor.StickOn;
        }

        /// <summary>Room for this many corners.</summary>
        void Fit(int corners)
        {
            if (mesh == null)
            {
                mesh = new Mesh { name = "Vector Sector", hideFlags = HideFlags.DontSave };
                mesh.MarkDynamic();
            }
            fits = corners;
            mesh.Clear();
            mesh.SetVertexBufferParams(corners, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 3));
            mesh.SetIndexBufferParams(corners, IndexFormat.UInt32);
            var all = new uint[corners];
            for (uint i = 0; i < all.Length; i++) all[i] = i;
            mesh.SetIndexBufferData(all, 0, 0, corners, Quietly);
            mesh.subMeshCount = 1;
        }

        const MeshUpdateFlags Quietly = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontResetBoneBounds;

        /// <summary>One frame. close: somebody at this machine plays, so every one of them counts.</summary>
        public void Step(Party party, bool close, float dt)
        {
            if (!Floor.HasArcade) return; // nobody has bought one
            var game = party.Arcade;
            bool manned = party.Player >= 0;
            float t = game.Age;
            // Twice as fast when there's something to celebrate.
            int step = (int)(t * Chase * (game.Now == VectorSector.Stage.Coin || game.Now == VectorSector.Stage.Cleared ? 2f : 1f)) % 3;
            for (int i = 0; i < 3; i++) cabinet.Glow(Bulbs[i], (i + step) % 3 == 0 ? Lit : Dim);
            cabinet.Glow(Furniture.Cabinet + "Start", manned && game.Waits && Mathf.Repeat(t * 4f, 1f) < 0.55f ? Lit : 0.35f);

            leans = Vector2.Lerp(leans, Leans(party), 1f - Mathf.Exp(-dt * 22f));
            stick.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(-leans.x * 0.34f, 1f, -leans.y * 0.34f));

            wait -= dt;
            if (!close && wait > 0f) return;
            wait = 1f / 30f;
            lines.Draw(game, manned);
            if (lines.Count > fits) Fit(lines.Corners.Length);
            mesh.SetVertexBufferData(lines.Corners, 0, 0, lines.Count, 0, Quietly);
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, lines.Count), Quietly);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(VectorSector.ViewWide, VectorSector.ViewTall, 2f)); // what's outside of the picture isn't seen
            eye.Render();
            Graphics.Blit(drawn, picture, glow);
        }

        static readonly string[] Bulbs = { Furniture.Cabinet + "Bulb0", Furniture.Cabinet + "Bulb1", Furniture.Cabinet + "Bulb2" };

        /// <summary>Which way whoever plays pushes the stick.</summary>
        public static Vector2 Leans(Party party) => party.Player >= 0 && party.Arcade.Busy ? Vector2.ClampMagnitude(party.Arcade.Speed / VectorSector.Pace, 1f) : Vector2.zero;
    }
}
