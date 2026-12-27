using Tiny.Sim;
using UnityEngine;

namespace Tiny
{
    /// <summary>
    /// The laser on the giant's head, for whoever looks out of it: the barrel in the corner of their eye. What there is to see in the
    /// magnifying glass they hold (TownPeople.Glass), through a small camera of its own behind it. And for both of them the beam, and what it does where it lands.
    /// </summary>
    public sealed class TownGear
    {
        /// <summary>The barrel in view: how far down and ahead, how large, and how much of it is ahead of what it turns round. The other way round for everybody else: see gear.py.</summary>
        const float LaserDown = -5.7f, LaserFar = 12f, LaserSize = 45f;
        static readonly Vector3 muzzle = new Vector3(0.030f, 0f, 0.13f);
        const int Picture = 768, Scorches = 56;

        static readonly int textureId = Shader.PropertyToID("_MainTex"), colorId = Shader.PropertyToID("_Color");
        static readonly Color soot = new Color(0.10f, 0.09f, 0.09f, 0.55f), hot = new Color(1f, 0.55f, 0.18f);

        readonly TownPeople people;
        readonly Transform root, own, barrel;
        readonly MeshRenderer mine, theirs, dot, seenIn;
        readonly LineRenderer myBeam, theirBeam;
        readonly MeshRenderer[] scorches = new MeshRenderer[Scorches];
        readonly Camera eye;
        readonly RenderTexture picture;
        readonly Mesh disc;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        float ember, smoke;
        int scorched;
        Vector2 last = Vector2.one * 999f;

        /// <summary>Where the beam is stopped, and how bright it burns there, 0 to 1.</summary>
        public Vector3 Hit { get; private set; }
        public float Heat { get; private set; }

        /// <summary>seen: what to do just before the glass is looked through.</summary>
        public TownGear(Transform root, int big, Color background, TownPeople people, System.Action seen)
        {
            this.root = root;
            this.people = people;
            theirs = people.Laser;
            own = TownLook.Joint("In the giant's eye", root);
            barrel = TownLook.Joint("Laser", own);
            barrel.localScale = Vector3.one * LaserSize;
            mine = TownLook.Part("Gear", "Laser", barrel);
            foreach (var r in own.GetComponentsInChildren<MeshRenderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }

            picture = new RenderTexture(Picture, Picture, 24, RenderTextureFormat.Default) { name = "Magnified", antiAliasing = 4, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var glass = TownLook.Joint("What's in it", people.Glass).gameObject;
            glass.transform.localScale = Vector3.one * (TownPeople.LensWide * 0.96f);
            glass.AddComponent<MeshFilter>().sharedMesh = disc = Disc();
            seenIn = glass.AddComponent<MeshRenderer>();
            seenIn.sharedMaterial = TownLook.Get("TownGlass");
            seenIn.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            TownLook.Quiet(seenIn);
            block.SetTexture(textureId, picture);
            seenIn.SetPropertyBlock(block);
            TownLook.Layer(own, Make.PrivateLayer(big));
            glass.layer = Make.PrivateLayer(big);

            eye = new GameObject("Through the glass").AddComponent<Camera>();
            eye.transform.SetParent(root, false);
            eye.enabled = false;
            eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = background;
            eye.depth = -5; eye.allowHDR = false; eye.nearClipPlane = TownPeople.LensFar + 1.5f; eye.farClipPlane = 900f; eye.aspect = 1f;
            eye.cullingMask = ~(1 << Make.PrivateLayer(1 - big) | 1 << Make.HeldLayer);
            eye.targetTexture = picture;
            eye.gameObject.AddComponent<TownLens>().Before = seen;

            myBeam = Beam("Beam, from behind it", Make.PrivateLayer(big)); theirBeam = Beam("Beam", Make.PrivateLayer(1 - big));
            dot = TownLook.Flat("Hot spot", root);
            for (int i = 0; i < Scorches; i++) { scorches[i] = TownLook.Flat("Scorch", root); scorches[i].enabled = false; }
        }

        public void Drop()
        {
            if (eye != null) eye.targetTexture = null;
            picture.Release();
            Object.Destroy(picture); Object.Destroy(disc);
        }

        /// <summary>One across from its middle, facing whoever looks along +z.</summary>
        static Mesh Disc()
        {
            const int n = 48;
            var at = new Vector3[n + 1];
            var uv = new Vector2[n + 1];
            var tris = new int[n * 3];
            uv[n] = Vector2.one * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float a = i * 2f * Mathf.PI / n;
                at[i] = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f);
                uv[i] = new Vector2(at[i].x, at[i].y) * 0.5f + Vector2.one * 0.5f;
                tris[i * 3] = n; tris[i * 3 + 1] = i; tris[i * 3 + 2] = (i + 1) % n;
            }
            return new Mesh { name = "Glass", vertices = at, uv = uv, triangles = tris, hideFlags = HideFlags.DontSave };
        }

        LineRenderer Beam(string name, int layer)
        {
            var line = TownLook.Joint(name, root).gameObject.AddComponent<LineRenderer>();
            line.gameObject.layer = layer;
            line.sharedMaterial = TownLook.Get("TownBeam");
            line.positionCount = 2; line.useWorldSpace = true;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; line.receiveShadows = false;
            line.enabled = false;
            return line;
        }

        /// <summary>view: the giant's camera, once it's where it belongs this frame. aimed: what they look at.</summary>
        public void Update(TownState s, Camera view, Vector2 aimed, float dt)
        {
            var g = s.Giant;
            bool on = s.Outcome == 0, shining = on && g.Firing;
            var ground = shining ? g.Spot : Giant.OnTable(aimed);
            var spot = new Vector3(ground.x, 0f, ground.y);
            float stop = Town.Ray(g.Eye, spot, g.Open, s.Broken, out int thing, out bool roof);
            Hit = Vector3.Lerp(g.Eye, spot, stop);
            float flicker = 0.88f + 0.12f * Mathf.Sin(s.Time * 71f) * Mathf.Sin(s.Time * 43f);
            Heat = shining ? Mathf.Lerp(0.12f, 1f, g.Warm * g.Warm * g.Warm) * flicker * (g.Glass ? 1.3f : 1f) : 0f;

            // What they see of it themselves.
            if (own.gameObject.activeSelf != on) own.gameObject.SetActive(on);
            own.SetPositionAndRotation(view.transform.position, view.transform.rotation);
            float half = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad), kick = shining && g.Warm >= 1f ? 0.04f : 0f;
            barrel.localPosition = new Vector3(Mathf.Min(8f, half * view.aspect * LaserFar - 1.2f), LaserDown * half / 0.532f, LaserFar) + new Vector3(Mathf.Sin(s.Time * 61f), Mathf.Sin(s.Time * 53f), 0f) * kick;
            barrel.rotation = Quaternion.LookRotation(Hit - barrel.position, view.transform.up);
            float lamp = shining ? 1f + 3f * g.Warm : g.Spent ? 0.15f + 0.5f * Mathf.Max(0f, Mathf.Sin(s.Time * 14f)) : 0.8f;
            TownLook.Paint(mine, Color.white, Color.white, glow: lamp);
            TownLook.Paint(theirs, Color.white, Color.white, glow: lamp);

            seenIn.enabled = eye.enabled = on && people.Worn > 0f && view.enabled;
            eye.fieldOfView = 2f * Mathf.Atan(TownPeople.LensWide * TownPeople.LensSize / TownPeople.LensFar / Rules.Zoom) * Mathf.Rad2Deg;
            eye.transform.SetPositionAndRotation(view.transform.position, view.transform.rotation);

            Draw(myBeam, barrel.TransformPoint(muzzle), shining);
            Draw(theirBeam, theirs.transform.parent.TransformPoint(muzzle), shining);
            dot.enabled = shining;
            if (!shining) { last = Vector2.one * 999f; return; }
            dot.transform.position = Hit + Vector3.up * 0.05f;
            TownLook.Mark(dot, new Color(1f, 0.42f, 0.12f, 0.35f + 0.55f * g.Warm), Vector2.one * Mathf.Lerp(0.05f, Rules.SpotWide * 0.6f, g.Warm), through: 0.25f);
            if (g.Warm < 1f || s.Pace <= 0f) return;
            Burn(s, thing, roof, dt);
        }

        void Draw(LineRenderer line, Vector3 from, bool shining)
        {
            line.enabled = shining;
            if (!shining) return;
            line.SetPosition(0, from); line.SetPosition(1, Hit);
            line.startWidth = 0.35f + 0.35f * Heat; line.endWidth = 0.25f + 0.75f * Heat;
            line.GetPropertyBlock(block);
            block.SetVector(colorId, new Vector4(1f, 0.33f, 0.10f, Heat));
            line.SetPropertyBlock(block);
        }

        /// <summary>Embers and smoke, and on bare ground a black mark.</summary>
        void Burn(TownState s, int thing, bool roof, float dt)
        {
            ember -= dt; smoke -= dt;
            if (ember <= 0f)
            {
                ember = 0.035f;
                Fx.Ember(root, Hit + Random.insideUnitSphere * 0.2f, Color.Lerp(hot, Color.yellow, Random.value * 0.6f), Random.Range(0.05f, 0.13f), Random.Range(0.3f, 0.7f), new Vector3(Random.Range(-1.4f, 1.4f), Random.Range(1.5f, 4f), Random.Range(-1.4f, 1.4f)), 5f);
            }
            if (smoke <= 0f)
            {
                smoke = 0.09f;
                Fx.Smoke(root, Hit + Vector3.up * 0.15f, soot, 0.25f, thing >= 0 ? 1.7f : 1f, 1.1f, new Vector3(Random.Range(-0.3f, 0.3f), 2f, Random.Range(-0.3f, 0.3f)));
            }
            var at = new Vector2(Hit.x, Hit.z);
            if (roof || thing >= 0 || (at - last).magnitude < 0.34f) return;
            last = at;
            var mark = scorches[scorched++ % Scorches];
            mark.enabled = true;
            mark.transform.position = new Vector3(at.x, 0.035f + 0.0004f * (scorched % 40), at.y);
            TownLook.Mark(mark, new Color(0.035f, 0.025f, 0.02f, 0.62f), Vector2.one * Random.Range(0.02f, 0.18f));
        }
    }
}
