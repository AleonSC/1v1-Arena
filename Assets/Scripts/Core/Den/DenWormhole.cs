using System.Collections.Generic;
using Den.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Den
{
    /// <summary>
    /// The wormhole at the front door as you see it: the hole, the specks round it, and its light. That light is one large lamp made of four spots, each with shadows of its own,
    /// and it hangs in the air as well. What happens when is in Sim/Wormhole.cs; the shaders are Worm.cginc and DenWorm*.shader. It goes on the room's camera, like DenOutline.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class DenWormhole : MonoBehaviour
    {
        const int Spots = 4, Still = 2048, Moves = 1536, Specks = 150, Out = 90, Last = 46;
        const float Fades = 0.5f; // seconds until the slot glows as much as it does, and until it doesn't

        static readonly int at = Shader.PropertyToID("_WormAt"), inner = Shader.PropertyToID("_WormIn"), outer = Shader.PropertyToID("_WormOut"), turn = Shader.PropertyToID("_WormTurn"), hole = Shader.PropertyToID("_WormHole"),
            axis = Shader.PropertyToID("_WormAxis"), slot = Shader.PropertyToID("_WormSlot"), times = Shader.PropertyToID("_WormTimes"), spots = Shader.PropertyToID("_WormSpots"), sees = Shader.PropertyToID("_WormSees"),
            still = Shader.PropertyToID("_WormStill"), moves = Shader.PropertyToID("_WormMoves"), see = Shader.PropertyToID("_WormSee"), from = Shader.PropertyToID("_WormFrom"), back = Shader.PropertyToID("_WormBack"), ahead = Shader.PropertyToID("_WormAhead"),
            half = Shader.PropertyToID("_WormHalf"), smeared = Shader.PropertyToID("_WormSmeared");

        /// <summary>Nothing of it. The editor would keep it when the game is stopped while it's open.</summary>
        public static void Reset()
        {
            Shader.SetGlobalVector(at, Vector4.zero);
            Shader.SetGlobalVector(hole, new Vector4(0f, 1f, 1f, 0f));
            Shader.SetGlobalVector(axis, new Vector4(0f, 0f, 1f, 0f));
        }

        readonly Vector4[] lamps = new Vector4[Spots];
        readonly Matrix4x4[] look = new Matrix4x4[Spots], draw = new Matrix4x4[Spots];
        readonly List<Renderer> parts = new List<Renderer>();
        readonly List<Renderer> some = new List<Renderer>();
        Camera cam;
        Transform house;
        CommandBuffer shadows, air;
        RenderTexture stillMap, movesMap;
        Material airy;
        GameObject sheet, glow;
        Mesh sheetMesh, glowMesh;
        float leak, clock;
        bool stood, broken; // what never moves has been looked at for this one; it can't be drawn on this machine

        public void Set(Transform home)
        {
            house = home;
            cam = GetComponent<Camera>();
            // Straight ahead of the door, as wide as can be. x is turned round: it looks back at us.
            var wide = Matrix4x4.Perspective(152f, 1f, 0.04f, 14f);
            for (int i = 0; i < Spots; i++)
            {
                Vector3 p = Wormhole.Middle + new Vector3(i % 2 == 0 ? -0.15f : 0.15f, i / 2 == 0 ? -0.15f : 0.15f, -0.13f);
                var view = Matrix4x4.identity;
                view.m00 = -1f; view.m03 = p.x; view.m13 = -p.y; view.m23 = -p.z;
                lamps[i] = new Vector4(p.x, p.y, p.z, 1f);
                look[i] = wide * view;
                draw[i] = GL.GetGPUProjectionMatrix(wide, true) * view;
            }
            enabled = false;
        }

        /// <summary>One frame. A guest who tears the slot open, or stands about with something to send through it.</summary>
        public void Step(Party party, DenKid[] kids, float dt)
        {
            Guest who = null;
            bool holds = false;
            foreach (var g in party.Guests)
            {
                if (g.Tears) who = g;
                holds |= g.Here && g.Letter && g.Worm && (g.Up || g.Now == Doing.Wormhole);
            }
            clock = who != null ? who.Clock : 0f;
            leak = Mathf.MoveTowards(leak, holds && (who == null || clock < Wormhole.Opens + 0.3f) ? 1f : 0f, dt / Fades);
            float t = Time.unscaledTime, size = who != null ? Wormhole.Size(clock) : 0f, power = (who != null ? Wormhole.Power(clock) : 0f) + Wormhole.Leak(t) * leak * (1f - Mathf.Clamp01(party.Door * 4f));
            bool on = power > 0.002f && !broken && Ready();
            if (enabled != on) { enabled = on; stood = false; if (sheet != null) { sheet.SetActive(on); glow.SetActive(on); } if (!on) { Reset(); Drop(); } }
            if (!on) return;

            float gives = Wormhole.Gives(clock);
            Vector3 mid = Wormhole.Middle;
            Shader.SetGlobalVector(at, new Vector4(mid.x, mid.y, mid.z, power * (5f + 2f * gives)));
            Shader.SetGlobalVector(inner, Wormhole.Inner(clock));
            Shader.SetGlobalVector(outer, Wormhole.Outer(clock));
            Shader.SetGlobalVector(turn, new Vector4(who != null ? Wormhole.Turned(clock) : 0f, Q.Ease(0.2f, 0.9f, size), Wormhole.Flown(clock), Wormhole.Hot(clock)));
            Shader.SetGlobalVector(hole, new Vector4(size, Wormhole.Wide, Wormhole.Wide, clock));
            Shader.SetGlobalVector(slot, new Vector4(mid.x, Floor.MailSlot.y, 0.135f, 0.013f));
            Shader.SetGlobalVector(times, new Vector4(clock - Wormhole.Arrives, clock - Wormhole.Shut, 1f - 2f * gives));
            Shader.SetGlobalVectorArray(spots, lamps);
            Shader.SetGlobalMatrixArray(sees, look);
            Vector3 down = Wormhole.Down(cam.transform.position);
            Shader.SetGlobalVector(axis, new Vector4(down.x, down.y, down.z, power));

            // Who stands in its light. As long as it's shut nobody does but at the door.
            parts.Clear();
            for (int p = 0; p < kids.Length; p++)
            {
                var g = party.Guests[p];
                if (!g.Here || kids[p].Away || g.At.y > Floor.Deep || size <= 0f && (g.At - Floor.MailStand).magnitude > 1.6f) continue;
                kids[p].Root.GetComponentsInChildren(false, some);
                foreach (var r in some) if (r.enabled) parts.Add(r);
            }
        }

        bool Ready()
        {
            if (airy != null) return true;
            Shader Find(string name) { var s = Resources.Load<Shader>("Den/" + name); return s != null && s.isSupported ? s : null; }
            Shader deep = Find("DenWormHole"), round = Find("DenWormGlow"), hangs = Find("DenWormAir");
            var format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RHalf) ? RenderTextureFormat.RHalf : RenderTextureFormat.RFloat;
            if (deep == null || round == null || hangs == null || !SystemInfo.SupportsRenderTextureFormat(format)) { broken = true; return false; }
            RenderTexture Map(string name, int big)
            {
                var map = new RenderTexture(big, big, 24, format, RenderTextureReadWrite.Linear) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false, hideFlags = HideFlags.HideAndDontSave };
                map.Create();
                return map;
            }
            stillMap = Map("Wormhole shadows", Still); movesMap = Map("Wormhole shadows of guests", Moves);
            Shader.SetGlobalTexture(still, stillMap); Shader.SetGlobalTexture(moves, movesMap);
            airy = new Material(hangs) { hideFlags = HideFlags.HideAndDontSave };
            sheet = Thing("Wormhole", sheetMesh = Sheet(0.62f, 0f, 0), new Material(deep));
            glow = Thing("Wormhole glow", glowMesh = Sheet(1.7f, -0.05f, 1), new Material(round));
            return true;
        }

        GameObject Thing(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(house, false);
            go.transform.position = Wormhole.Middle;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        /// <summary>A square that far to each side, and with the specks if there are to be any: the shader knows where those are.</summary>
        static Mesh Sheet(float span, float z, int specks)
        {
            var at = new List<Vector3>(); var corner = new List<Vector2>(); var which = new List<Vector2>(); var tris = new List<int>();
            void Quad(float kind, float i, float wide)
            {
                int n = at.Count;
                for (int k = 0; k < 4; k++)
                {
                    var c = new Vector2(k == 1 || k == 2 ? 1f : -1f, k > 1 ? 1f : -1f);
                    at.Add(new Vector3(c.x * wide, c.y * wide, z)); corner.Add(c); which.Add(new Vector2(kind, i));
                }
                tris.AddRange(new[] { n, n + 2, n + 1, n, n + 3, n + 2 });
            }
            Quad(0f, 0f, span);
            if (specks > 0)
            {
                for (int i = 0; i < Specks; i++) Quad(1f, i, 0f);
                for (int i = 0; i < Out; i++) Quad(2f, i, 0f);
                for (int i = 0; i < Last; i++) Quad(3f, i, 0f);
            }
            var mesh = new Mesh { name = "Wormhole", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(at); mesh.SetUVs(0, corner); mesh.SetUVs(1, which); mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 7f);
            mesh.UploadMeshData(true);
            return mesh;
        }

        void OnEnable()
        {
            if (cam == null) return;
            if (shadows == null) { shadows = new CommandBuffer { name = "Wormhole shadows" }; air = new CommandBuffer { name = "Wormhole beams" }; }
            cam.AddCommandBuffer(CameraEvent.BeforeDepthTexture, shadows); // the depth is drawn in any case, for PostFx, and everything after that is lit by it
            cam.AddCommandBuffer(CameraEvent.BeforeImageEffects, air);
        }

        void OnDisable()
        {
            if (cam == null || shadows == null) return;
            cam.RemoveCommandBuffer(CameraEvent.BeforeDepthTexture, shadows);
            cam.RemoveCommandBuffer(CameraEvent.BeforeImageEffects, air);
        }

        void OnDestroy()
        {
            shadows?.Release(); air?.Release();
            Reset();
            Drop();
            Destroy(sheetMesh); Destroy(glowMesh);
        }

        /// <summary>The next one may be a long time off, so its shadows don't stay.</summary>
        void Drop()
        {
            if (stillMap != null) stillMap.Release();
            if (movesMap != null) movesMap.Release();
        }

        void OnPreCull() => cam.depthTextureMode |= DepthTextureMode.Depth;

        void OnPreRender()
        {
            shadows.Clear(); air.Clear();
            if (airy == null) return;
            if (!stillMap.IsCreated()) { stillMap.Create(); stood = false; }
            if (!movesMap.IsCreated()) movesMap.Create();
            if (!stood)
            {
                some.Clear();
                foreach (var r in house.GetComponentsInChildren<Renderer>(false))
                    if (r.enabled && r.sharedMaterial != null && r.gameObject != sheet && r.gameObject != glow && r.sharedMaterial.name != "Sky" && r.sharedMaterial.name != "Glass" && r.bounds.min.z < Wormhole.Middle.z) some.Add(r);
                Cast(stillMap, Still / 2, some);
                stood = true;
            }
            Cast(movesMap, Moves / 2, parts);

            Vector3 way = cam.transform.forward;
            airy.SetVector(ahead, way);
            airy.SetMatrix(back, (cam.projectionMatrix * cam.worldToCameraMatrix).inverse);
            int w = Mathf.Max(1, cam.pixelWidth / 2), h = Mathf.Max(1, cam.pixelHeight / 2);
            air.GetTemporaryRT(half, w, h, 0, FilterMode.Bilinear, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            air.GetTemporaryRT(smeared, w, h, 0, FilterMode.Bilinear, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            air.Blit(Texture2D.blackTexture, half, airy, 1);
            air.Blit(half, smeared, airy, 2);
            air.Blit(smeared, BuiltinRenderTextureType.CameraTarget, airy, 3);
            air.ReleaseTemporaryRT(half);
            air.ReleaseTemporaryRT(smeared);
            air.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
        }

        /// <summary>How far each spot can see, four pictures in one.</summary>
        void Cast(RenderTexture map, int big, List<Renderer> all)
        {
            shadows.SetRenderTarget(map);
            shadows.ClearRenderTarget(true, true, new Color(99f, 0f, 0f, 0f));
            for (int i = 0; i < Spots; i++)
            {
                shadows.SetViewport(new Rect(i % 2 * big, i / 2 * big, big, big));
                shadows.SetGlobalMatrix(see, draw[i]);
                shadows.SetGlobalVector(from, lamps[i]);
                foreach (var r in all)
                {
                    if (r == null) continue;
                    int n = r.sharedMaterials.Length;
                    for (int k = 0; k < n; k++) shadows.DrawRenderer(r, airy, k, 0);
                }
            }
        }
    }
}
