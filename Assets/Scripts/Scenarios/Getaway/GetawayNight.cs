using Pursuit.Sim;
using UnityEngine;

namespace Pursuit
{
    /// <summary>
    /// The light. There isn't a single Unity light in the city: what the street lamps do is a picture (Glow.png), and everything
    /// that moves or flashes is handed to the shaders here: see Getaway.cginc.
    /// </summary>
    public sealed class GetawayNight
    {
        const int Flares = 6;
        static readonly int timeId = Shader.PropertyToID("_GetTime"), glowId = Shader.PropertyToID("_GetGlow"), headId = Shader.PropertyToID("_GetHead"), headWayId = Shader.PropertyToID("_GetHeadWay"),
            headLookId = Shader.PropertyToID("_GetHeadLook"), redId = Shader.PropertyToID("_GetRed"), blueId = Shader.PropertyToID("_GetBlue"), searchId = Shader.PropertyToID("_GetSearch"),
            searchAtId = Shader.PropertyToID("_GetSearchAt"), flareId = Shader.PropertyToID("_GetFlare"), flareLookId = Shader.PropertyToID("_GetFlareLook"), mirrorId = Shader.PropertyToID("_GetMirror"),
            mirrorOnId = Shader.PropertyToID("_GetMirrorOn"), tintId = Shader.PropertyToID("_Tint"), fromId = Shader.PropertyToID("_From"), toId = Shader.PropertyToID("_To");

        static readonly Color lampWarm = new Color(1f, 0.70f, 0.38f), white = new Color(0.86f, 0.93f, 1f);

        readonly Vector4[] head = new Vector4[2], headWay = new Vector4[2], headLook = { new Vector4(1f, 0.94f, 0.82f, 0f), new Vector4(0.90f, 0.96f, 1.10f, 0f) };
        readonly Vector4[] flare = new Vector4[Flares], flareLook = new Vector4[Flares];
        int flares;
        Vector4 red, blue, search, searchAt;
        float time;

        readonly Transform ball;
        readonly Mesh sphere, cone;
        readonly MeshRenderer beam;
        readonly GetawayQuads lamps;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Camera mirror;
        readonly int[] known;
        RenderTexture picture;
        bool lit;

        /// <summary>The layer of what lies flat on the street, which the mirror picture leaves out: Unity's own "Water".</summary>
        public const int Ground = 4;

        public GetawayNight(Transform root)
        {
            Make.Atmosphere(new Color(0.10f, 0.09f, 0.14f), new Color(0.08f, 0.07f, 0.10f), new Color(0.03f, 0.03f, 0.04f), Color.black, 0f); // for whatever isn't ours
            sphere = Ball(); cone = Cone();
            ball = GetawayLook.Surface("Sky", root, sphere, "Sky").transform;
            ball.localScale = Vector3.one * 1500f;
            beam = GetawayLook.Surface("Searchlight", root, cone, "Beam");
            beam.enabled = false;
            lamps = new GetawayQuads("Lamps", root, "Glow");
            known = new int[1];
            var go = new GameObject("Mirror") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(root, false);
            mirror = go.AddComponent<Camera>();
            mirror.enabled = false; // only when asked
            var glow = Resources.Load<Texture2D>("Getaway/Glow");
            if (glow == null) Debug.LogError("Missing picture: Resources/Getaway/Glow");
            else Shader.SetGlobalTexture(glowId, glow);
        }

        public void Drop()
        {
            Object.Destroy(sphere); Object.Destroy(cone);
            lamps.Drop();
            if (picture != null) { picture.Release(); Object.Destroy(picture); }
            Shader.SetGlobalVector(mirrorOnId, Vector4.zero);
        }

        // ---------------------------------------------------------------- what shines this frame

        /// <summary>First thing every frame: nothing flares up unless it is asked for again.</summary>
        public void Begin(float seconds) { time = seconds; flares = 0; }

        /// <summary>Something that glows. Only a few fit: ask for the ones that matter first.</summary>
        public void Flare(Vector3 at, float reach, Color color, float strength)
        {
            if (flares == Flares || strength <= 0.003f) return;
            flare[flares] = new Vector4(at.x, at.y, at.z, reach);
            flareLook[flares++] = new Vector4(color.r, color.g, color.b, 0f) * strength;
        }

        /// <summary>The headlights of a player's car.</summary>
        public void Head(int car, Vector3 at, Vector3 way, float bright)
        {
            head[car] = new Vector4(at.x, at.y, at.z, bright);
            headWay[car] = new Vector4(way.x, way.y, way.z, 0f);
        }

        /// <summary>How bright the two halves of a siren are: two quick flashes each, one after the other.</summary>
        public static Vector2 Beat(float t)
        {
            float k = Mathf.Repeat(t * 1.9f, 1f);
            static float Flash(float x) => x < 0f || x > 0.5f ? 0f : Mathf.Pow(Mathf.Clamp01(1f - Mathf.Repeat(x, 0.17f) / 0.17f), 0.7f) * (x < 0.34f ? 1f : 0.45f);
            return new Vector2(Flash(k), Flash(k - 0.5f));
        }

        public void Siren(Vector3 left, Vector3 right, Vector2 beat)
        {
            red = new Vector4(left.x, left.y, left.z, beat.x);
            blue = new Vector4(right.x, right.y, right.z, beat.y);
        }

        /// <summary>The helicopter's lamp: from where, onto what, and how wide the spot is.</summary>
        public void Search(Vector3 from, Vector3 to, float wide, float bright)
        {
            search = new Vector4(from.x, from.y, from.z, bright);
            searchAt = new Vector4(to.x, to.y, to.z, wide);
            beam.enabled = bright > 0.01f;
            if (!beam.enabled) return;
            block.Clear();
            block.SetVector(tintId, new Vector4(white.r, white.g, white.b, bright));
            block.SetVector(fromId, new Vector4(from.x, from.y, from.z, 0.22f));
            block.SetVector(toId, new Vector4(to.x, to.y, to.z, wide));
            beam.SetPropertyBlock(block);
        }

        /// <summary>Last thing every frame, once everybody has said how they shine.</summary>
        public void Done(GetawayState s)
        {
            Shader.SetGlobalVectorArray(headId, head); Shader.SetGlobalVectorArray(headWayId, headWay); Shader.SetGlobalVectorArray(headLookId, headLook);
            Shader.SetGlobalVector(redId, red); Shader.SetGlobalVector(blueId, blue);
            Shader.SetGlobalVector(searchId, search); Shader.SetGlobalVector(searchAtId, searchAt);
            for (int i = flares; i < Flares; i++) { flare[i] = Vector4.zero; flareLook[i] = Vector4.zero; }
            Shader.SetGlobalVectorArray(flareId, flare); Shader.SetGlobalVectorArray(flareLookId, flareLook);
            Clock(0f);
            Lamps(s);
        }

        void Clock(float mirrored) => Shader.SetGlobalVector(timeId, new Vector4(time, 1f, 1f, mirrored));

        /// <summary>A halo round every street lamp that still stands.</summary>
        void Lamps(GetawayState s)
        {
            int sum = 17;
            foreach (int b in s.Broken) sum = unchecked(sum * 31 + b);
            if (lit && sum == known[0]) return;
            lit = true; known[0] = sum;
            lamps.Clear();
            for (int i = 0; i < City.Props.Length; i++)
            {
                var p = City.Props[i];
                if (p.What != Thing.Lamp || s.Smashed(i)) continue;
                float a = p.Yaw * Mathf.Deg2Rad;
                var at = new Vector3(p.At.x + Mathf.Sin(a) * 2.78f, City.Kerb(p.At) + 6.66f, p.At.y + Mathf.Cos(a) * 2.78f);
                lamps.Facing(at, 1.5f, 1.5f, new Color(lampWarm.r, lampWarm.g, lampWarm.b, 0.34f));
            }
            lamps.Done();
        }

        // ---------------------------------------------------------------- the wet streets

        /// <summary>Just before a camera draws: puts the sky round it, and takes the picture that the puddles show.</summary>
        public void Seen(Camera eye)
        {
            var at = eye.transform.position;
            ball.position = at;
            bool on = PostFx.On; // the same setting: for computers that have a hard enough time already
            Shader.SetGlobalVector(mirrorOnId, new Vector4(on ? 1f : 0f, 0f, 0f, 0f));
            if (!on) return;

            int wide = Mathf.Max(64, eye.pixelWidth / 2), high = Mathf.Max(64, eye.pixelHeight / 2);
            if (picture == null || picture.width != wide || picture.height != high)
            {
                if (picture != null) { picture.Release(); Object.Destroy(picture); }
                picture = new RenderTexture(wide, high, 24, RenderTextureFormat.Default) { name = "Wet streets", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            }

            // The same view from as far under the street, upside down, and nothing that is below it.
            mirror.clearFlags = CameraClearFlags.SolidColor;
            mirror.backgroundColor = Color.black;
            mirror.cullingMask = ~(1 << Ground);
            mirror.allowHDR = false;
            mirror.allowMSAA = false;
            mirror.useOcclusionCulling = false;
            mirror.nearClipPlane = eye.nearClipPlane;
            mirror.farClipPlane = eye.farClipPlane;
            mirror.targetTexture = picture;
            mirror.transform.SetPositionAndRotation(new Vector3(at.x, -at.y, at.z), eye.transform.rotation);
            var over = eye.worldToCameraMatrix * Matrix4x4.Scale(new Vector3(1f, -1f, 1f));
            mirror.worldToCameraMatrix = over;
            Vector3 street = over.MultiplyPoint(new Vector3(0f, 0.01f, 0f)), up = over.MultiplyVector(Vector3.up).normalized;
            mirror.projectionMatrix = eye.CalculateObliqueMatrix(new Vector4(up.x, up.y, up.z, -Vector3.Dot(street, up)));
            Clock(1f);
            GL.invertCulling = true;
            mirror.Render();
            GL.invertCulling = false;
            Clock(0f);
            Shader.SetGlobalTexture(mirrorId, picture);
        }

        // ---------------------------------------------------------------- shapes

        static Mesh Ball()
        {
            const int n = 16, m = 32;
            var at = new Vector3[(n + 1) * (m + 1)];
            var corners = new int[n * m * 6];
            for (int i = 0, k = 0; i <= n; i++)
                for (int j = 0; j <= m; j++)
                {
                    float a = Mathf.PI * i / n, b = Mathf.PI * 2f * j / m;
                    at[i * (m + 1) + j] = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                    if (i == n || j == m) continue;
                    int c = i * (m + 1) + j;
                    corners[k++] = c; corners[k++] = c + 1; corners[k++] = c + m + 1;
                    corners[k++] = c + 1; corners[k++] = c + m + 2; corners[k++] = c + m + 1;
                }
            return new Mesh { name = "Sky", vertices = at, triangles = corners, bounds = new Bounds(Vector3.zero, Vector3.one * 4f) };
        }

        /// <summary>One metre wide at both ends: GetawayBeam puts them where they belong.</summary>
        static Mesh Cone()
        {
            const int n = 28;
            var at = new Vector3[n * 2 + 2];
            var corners = new int[n * 12];
            at[n * 2] = Vector3.zero; at[n * 2 + 1] = Vector3.up;
            for (int i = 0, k = 0; i < n; i++)
            {
                float a = Mathf.PI * 2f * i / n;
                at[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); at[n + i] = new Vector3(Mathf.Cos(a), 1f, Mathf.Sin(a));
                int j = (i + 1) % n;
                corners[k++] = i; corners[k++] = n + i; corners[k++] = j;
                corners[k++] = j; corners[k++] = n + i; corners[k++] = n + j;
                corners[k++] = n * 2; corners[k++] = i; corners[k++] = j;
                corners[k++] = n * 2 + 1; corners[k++] = n + j; corners[k++] = n + i;
            }
            return new Mesh { name = "Beam", vertices = at, triangles = corners, bounds = new Bounds(Vector3.zero, Vector3.one * 2000f) };
        }
    }
}
