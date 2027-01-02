using Cosplay.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosplay
{
    /// <summary>
    /// The hall on the screen and on the phone. There are no objects in the scene for it: both cameras are handed the hall and whoever
    /// they can see every frame, everybody with the same look at once.
    /// </summary>
    public sealed class CosplayView
    {
        const int Many = 256;     // at a time
        const float Pop = 1.5f;   // how long somebody who was photographed is happy about it
        const float Ceiling = 11f;

        static readonly int coats = Shader.PropertyToID("_Coat"), legs = Shader.PropertyToID("_Legs"), lamps = Shader.PropertyToID("_Lamp"), walks = Shader.PropertyToID("_Walk"), glow = Shader.PropertyToID("_Glow"), spot = Shader.PropertyToID("_ConSpot"), time = Shader.PropertyToID("_ConTime");
        static Color[] coat, trousers;

        readonly Camera eye, lens;
        readonly PlayerView whose;
        readonly bool many = SystemInfo.supportsInstancing;
        readonly Matrix4x4[] at = new Matrix4x4[Many], heads = new Matrix4x4[Many];
        readonly Vector4[] coatOf = new Vector4[Many], legsOf = new Vector4[Many], lampOf = new Vector4[Many], walkOf = new Vector4[Many], headOf = new Vector4[Many];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock(), one = new MaterialPropertyBlock();
        readonly float[] since = new float[Rules.List];
        Crowd crowd;
        Shoot shoot;
        RenderTexture picture;
        float clock, frozen;

        // Somebody in the crowd takes a photo as well
        struct Blink { public Vector3 At; public float Age, Size; }
        readonly Blink[] blinks = new Blink[6];
        float blink;

        public Texture Picture => picture;
        /// <summary>The picture on the phone is the one that was taken, not what is in front of it.</summary>
        public bool Frozen => frozen > 0f;

        public CosplayView(Transform parent)
        {
            if (coat == null) { coat = Dyes(Crowd.Coats); trousers = Dyes(Crowd.Trousers); }
            eye = Make.Cam(parent, "Balcony", Color.black);
            eye.nearClipPlane = 0.5f; eye.farClipPlane = 260f; eye.fieldOfView = Rules.Tall;
            var fx = eye.GetComponent<PostFx>();
            fx.Set(0.35f, 0.86f, 0.32f, 1f, 0f);
            fx.Grain = 0.35f;
            whose = eye.gameObject.AddComponent<PlayerView>();

            var go = new GameObject("Phone");
            go.transform.SetParent(parent, false);
            lens = go.AddComponent<Camera>();
            lens.clearFlags = CameraClearFlags.SolidColor; lens.backgroundColor = Color.black;
            lens.nearClipPlane = 0.5f; lens.farClipPlane = 260f; lens.depth = -5f; lens.allowHDR = false;
            lens.enabled = false;
            for (int i = 0; i < blinks.Length; i++) blinks[i].Age = 9f;
        }

        static Color[] Dyes(byte[][] from)
        {
            var c = new Color[from.Length];
            for (int i = 0; i < c.Length; i++) c[i] = new Color(from[i][0] / 255f, from[i][1] / 255f, from[i][2] / 255f);
            return c;
        }

        public void Reset(Shoot s)
        {
            shoot = s;
            if (crowd == null) crowd = new Crowd(s.Venue);
            for (int i = 0; i < since.Length; i++) since[i] = 99f;
            frozen = 0f;
        }

        public void Destroy() { if (picture != null) { lens.targetTexture = null; picture.Release(); Object.Destroy(picture); picture = null; } }

        /// <summary>The nth on the list was photographed just now, by somebody here or not.</summary>
        public void Found(int entry) { since[entry] = 0f; Flash(shoot.At(shoot.List[entry]) + new Vector3(0f, 1.5f, -0.4f), 1.6f); }

        /// <summary>The phone shows what it took for so long.</summary>
        public void Freeze(float seconds) => frozen = seconds;

        void Flash(Vector3 where, float size)
        {
            int oldest = 0;
            for (int i = 1; i < blinks.Length; i++) if (blinks[i].Age > blinks[oldest].Age) oldest = i;
            blinks[oldest] = new Blink { At = where, Size = size };
        }

        public void Tick(Gaze gaze, bool phone, float dt)
        {
            CosplayLook.Load(14);
            clock += dt;
            shoot.Life.Move(dt);
            frozen -= dt;
            for (int i = 0; i < since.Length; i++) since[i] += dt;
            for (int i = 0; i < blinks.Length; i++) blinks[i].Age += dt;
            if ((blink -= dt) < 0f)
            {
                blink = 0.15f + 0.9f * Random.value * Random.value;
                var p = shoot.People[Random.Range(0, shoot.People.Length)];
                Flash(new Vector3(p.At.x, 1.45f, p.At.y), 0.5f + p.At.magnitude * 0.008f);
            }
            whose.Player = GameManager.LocalPlayer;

            // As tall as it is drawn (see CosplayHud), so that nothing is blurred
            int high = Mathf.Clamp(Mathf.RoundToInt(CosplayHud.PictureHigh * UI.Scale), 200, 1600), wide = Mathf.RoundToInt(high * Rules.PhoneWide);
            if (picture == null || picture.height != high)
            {
                Destroy();
                picture = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32) { name = "Phone", antiAliasing = 4, hideFlags = HideFlags.DontSave };
                lens.targetTexture = picture;
                frozen = 0f;
            }

            gaze.Turn(dt);
            eye.transform.SetPositionAndRotation(shoot.Venue.Eye, Quaternion.LookRotation(Gaze.Way(gaze.ViewYaw, gaze.ViewPitch)));
            lens.transform.SetPositionAndRotation(shoot.Venue.Eye, Quaternion.LookRotation(Gaze.Way(gaze.Yaw, gaze.Pitch)));
            lens.fieldOfView = gaze.Tall;
            lens.enabled = phone && frozen <= 0f;

            Shader.SetGlobalVector(time, new Vector4(clock, 0f, 0f, 0f));
            bool lit = shoot.Called >= 0;
            shoot.Spotlight(out var where, out float round);
            Shader.SetGlobalVector(spot, lit ? new Vector4(where.x, where.z, round, 1f) : new Vector4(0f, 0f, 1f, 0f));

            Draw(eye, gaze.ViewYaw, gaze.ViewPitch, Rules.Tall, Screen.width / (float)Mathf.Max(1, Screen.height), Screen.height, lit, where, round);
            if (lens.enabled) Draw(lens, gaze.Yaw, gaze.Pitch, gaze.Tall, Rules.PhoneWide, high, lit, where, round);
        }

        // ---------------------------------------------------------------- everything, for one camera

        void Draw(Camera to, float yaw, float pitch, float tall, float aspect, float pixels, bool lit, Vector3 light, float round)
        {
            Graphics.DrawMesh(CosplayLook.Hall, Matrix4x4.identity, CosplayLook.Of("ConHall"), 0, to, 0, null, ShadowCastingMode.Off, false);
            Graphics.DrawMesh(CosplayLook.Signs, Matrix4x4.identity, CosplayLook.Of("ConSign"), 0, to, 0, null, ShadowCastingMode.Off, false);
            if (CosplayLook.Ready)
            {
                var v = shoot.Venue;
                crowd.Look(shoot, yaw, pitch, tall, aspect, pixels);
                for (int look = 0; look < v.Looks; look++)
                    for (int level = 0; level < Venue.Levels; level++)
                        for (int i = crowd.First[look * Venue.Levels + level]; i >= 0;)
                        {
                            int n = 0;
                            bool costume = look < v.Costumes;
                            float stride = v.Stride(look);
                            for (; i >= 0 && n < Many; i = crowd.Next[i], n++) Stand(i, n, costume ? v.Bodies[look % v.Bodies.Length] : null, costume && v.Heads[look / v.Bodies.Length].Closed, stride);
                            if (costume)
                            {
                                Batch(CosplayLook.Head(look / v.Bodies.Length, level), heads, headOf, n, to);
                                Batch(CosplayLook.Body(look % v.Bodies.Length, level), at, walkOf, n, to);
                            }
                            else Batch(CosplayLook.Visitor(look - v.Costumes, level), at, walkOf, n, to);
                        }
            }

            var shine = CosplayLook.Of("ConGlow");
            for (int i = 0; i < blinks.Length; i++)
            {
                const float last = 0.16f;
                if (blinks[i].Age > last) continue;
                float k = 1f - blinks[i].Age / last;
                one.SetVector(glow, new Vector4(1f, 0.97f, 0.9f, 2.2f * k));
                Graphics.DrawMesh(CosplayLook.Flash, Matrix4x4.TRS(blinks[i].At, to.transform.rotation, Vector3.one * (blinks[i].Size * (0.7f + 0.6f * k))), shine, 0, to, 0, one, ShadowCastingMode.Off, false);
            }
            if (lit)
            {
                one.SetVector(glow, new Vector4(1f, 0.95f, 0.85f, 1f));
                float face = Mathf.Atan2(light.x, light.z) * Mathf.Rad2Deg;
                Graphics.DrawMesh(CosplayLook.Beam, Matrix4x4.TRS(light, Quaternion.Euler(0f, face, 0f), new Vector3(round, Ceiling, 1f)), shine, 0, to, 0, one, ShadowCastingMode.Off, false);
            }
        }

        void Stand(int i, int n, Half body, bool bald, float stride)
        {
            var p = shoot.People[i];
            float hop = Crowd.Bob(p);
            for (int e = 0; e < since.Length; e++)
            {
                if (shoot.List[e] != i || since[e] > Pop) continue;
                float k = since[e] / Pop;
                hop += Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)) * 0.45f * (1f - k);
            }
            var m = Crowd.Place(p, hop);
            at[n] = m;
            if (body != null) heads[n] = m * body.Neck;
            Color c = coat[p.Coat], l = trousers[p.Legs];
            coatOf[n] = new Vector4(bald ? -1f : c.r, c.g, c.b, p.Home.x); // where they stood goes along: a head sways with its body
            legsOf[n] = new Vector4(l.r, l.g, l.b, p.Home.y);
            lampOf[n] = p.Lamp;
            walkOf[n] = new Vector4(p.Step, p.Going, stride, 0f);
            headOf[n] = new Vector4(-1f, p.Going, 0f, 0f);
        }

        void Batch(Mesh mesh, Matrix4x4[] where, Vector4[] walk, int n, Camera to)
        {
            var m = CosplayLook.Of("ConPeople");
            if (many)
            {
                block.SetVectorArray(coats, coatOf); block.SetVectorArray(legs, legsOf); block.SetVectorArray(lamps, lampOf); block.SetVectorArray(walks, walk);
                Graphics.DrawMeshInstanced(mesh, 0, m, where, n, block, ShadowCastingMode.Off, false, 0, to);
                return;
            }
            for (int i = 0; i < n; i++)
            {
                one.SetVector(coats, coatOf[i]); one.SetVector(legs, legsOf[i]); one.SetVector(lamps, lampOf[i]); one.SetVector(walks, walk[i]);
                Graphics.DrawMesh(mesh, where[i], m, 0, to, 0, one, ShadowCastingMode.Off, false);
            }
        }
    }
}
