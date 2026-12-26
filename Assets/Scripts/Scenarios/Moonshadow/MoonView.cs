using Moon.Sim;
using UnityEngine;

namespace Moon
{
    /// <summary>
    /// Everything on screen but what's written over it, drawn from a MoonState: the village, the two in it, a camera over the
    /// shoulder of each, and what flies and flashes. The models are from Blender (see MoonLook).
    /// </summary>
    public sealed class MoonView
    {
        /// <summary>A player's camera, and the ghosts only they can see.</summary>
        sealed class Eye
        {
            public Camera Cam;
            public PostFx Post;
            public bool Set;
            public Vector3 Focus, Was;
            public float Far, Side, Roll, Wide, Kill, Dark, Rush, Hurt, Turn, Fog, Behind;
            public MeshRenderer Ghost, Mark, Ring;
            public readonly MoonBody GhostBody = new MoonBody();
            public readonly MoonPose GhostPose = new MoonPose();
            public readonly Figure Stands = new Figure();
        }

        static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;
        /// <summary>How dark it is where things meet.</summary>
        static float Corners => Linear ? 0.8f : 0.55f;
        /// <summary>How far the camera is to the right of a ninja.</summary>
        const float Beside = 0.58f;
        static readonly int color = Shader.PropertyToID("_Color");
        static readonly Color Dust = new Color(0.16f, 0.18f, 0.24f, 0.42f), Spark = new Color(1f, 0.72f, 0.36f), Pale = new Color(0.62f, 0.78f, 1f), Red = new Color(0.32f, 0.015f, 0.02f), Violet = new Color(0.34f, 0.2f, 0.62f, 0.5f);

        readonly Transform root;
        readonly World world = new World(Village.Place);
        readonly MoonLight light = new MoonLight();
        readonly MoonVillage village;
        readonly MoonNinja[] ninjas = new MoonNinja[2];
        readonly Eye[] eyes = new Eye[2];
        readonly MoonAudio audio;
        public readonly MoonHud Hud;
        /// <summary>Light that flashes up and is gone: glints on steel (3 in MoonGlow.shader) and rings (4).</summary>
        struct Flash { public MeshRenderer On; public Vector4 Color; public float Age, For, From, To; }
        readonly Flash[] flashes = new Flash[8];
        int nextFlash;
        /// <summary>Where each of them was a moment ago, when it dodged; and whether its heavy has given itself away yet.</summary>
        readonly MeshRenderer[] left = new MeshRenderer[2];
        readonly float[] leftFor = new float[2];
        readonly bool[] glinted = new bool[2];
        static readonly MaterialPropertyBlock paint = new MaterialPropertyBlock();
        int heard = -1, round = -1;
        float wisps;

        public MoonView(Transform root)
        {
            this.root = root;
            // Only for sparks and dust: everything else has the light in its shaders.
            Make.Atmosphere(new Color(0.09f, 0.13f, 0.22f), new Color(0.05f, 0.07f, 0.12f), new Color(0.02f, 0.03f, 0.05f), Color.black, 0f);
            village = new MoonVillage(root, world);
            audio = new MoonAudio(root.gameObject, world);
            Hud = new MoonHud(audio);
            for (int p = 0; p < 2; p++)
            {
                ninjas[p] = new MoonNinja(root, p);
                ninjas[p].Tint(Make.PlayerColors[p]);
                var was = MoonLook.New("Ghost left " + p, "MoonGhost");
                was.SetFloat("_Test", 4f);
                was.SetFloat("_Body", 0.2f);
                left[p] = MoonNinja.Skin(root, was, false);
                left[p].enabled = false;
            }
            for (int i = 0; i < flashes.Length; i++)
            {
                bool star = i % 2 == 0;
                var glow = MoonLook.New(star ? "Glint" : "Wave", "MoonGlow");
                glow.SetFloat("_Shape", star ? 3f : 4f);
                flashes[i].On = MoonLook.Surface("Flash", root, MoonLook.Sheet, glow);
                flashes[i].On.enabled = false;
            }
            for (int p = 0; p < 2; p++)
            {
                var cam = Make.Cam(root, "Camera " + (p + 1), new Color(0.01f, 0.014f, 0.025f));
                cam.nearClipPlane = 0.08f;
                cam.farClipPlane = 1200f;
                cam.cullingMask &= ~(1 << Make.PrivateLayer(1 - p));
                cam.gameObject.AddComponent<PlayerView>().Player = p;
                var post = cam.GetComponent<PostFx>();
                // In linear colour the same amounts do less to what is bright, and grain far more to what is dark.
                if (Linear) post.Set(1.1f, 0.52f, 0.62f, 1.03f, 0.25f); else post.Set(0.85f, 0.74f, 0.4f, 1.04f, 0.2f);
                post.Occlusion = Corners;
                cam.depthTextureMode |= DepthTextureMode.Depth; // the smoke needs it
                post.Grain = Linear ? 0.03f : 0.3f;
                post.Dark = new Color(0.94f, 0.98f, 1.08f);
                var e = eyes[p] = new Eye { Cam = cam, Post = post, Far = 3.2f, Side = 1f, Wide = 60f };
                var blink = MoonLook.New("Ghost blink", "MoonGhost");
                blink.SetFloat("_Test", 4f);
                e.Ghost = Private(MoonNinja.Skin(root, blink, false), p);
                var through = MoonLook.New("Ghost marked", "MoonGhost");
                through.SetFloat("_Test", 5f);
                through.SetFloat("_Body", 0.3f);
                through.SetVector(color, new Vector4(1f, 0.16f, 0.1f, 0.8f));
                e.Mark = Private(MoonNinja.Skin(root, through, false), p);
                var ring = MoonLook.New("Ring", "MoonGlow");
                ring.SetFloat("_Shape", 2f);
                e.Ring = Private(MoonLook.Surface("Ring", root, MoonLook.Sheet, ring), p);
                e.Ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                e.Ring.transform.localScale = Vector3.one * 1.5f;
            }
        }

        static MeshRenderer Private(MeshRenderer r, int viewer)
        {
            r.gameObject.layer = Make.PrivateLayer(viewer);
            r.enabled = false;
            return r;
        }

        public Camera Camera(int player) => eyes[player].Cam;
        /// <summary>How deep a player's camera is in somebody else's smoke, 0 to 1.</summary>
        public float Fog(int player) => eyes[player].Fog;
        /// <summary>Where a ninja's head is on screen right now, for what the HUD writes over it.</summary>
        public Vector3 HeadOf(int p) => ninjas[p].Head;

        // ---------------------------------------------------------------- every frame

        /// <summary>Starts listening over, after a picture that only filled the time until the host was heard. Whoever comes in halfway doesn't get everything from before at once.</summary>
        public void Forget() => heard = -1;

        /// <summary>newest: online, the joiner's own last update, for turning without delay (see MoonStream). Otherwise null.</summary>
        public void Update(MoonState s, float dt, MoonState newest = null)
        {
            if (newest != null && NetSession.Instance != null && (s.Stage == Stage.Fight || s.Stage == Stage.Count) && s.Ninjas[1].Act != Act.Kill)
            {
                // The joiner's own turning, at once: the host's last word and what the mouse did since.
                var since = NetSession.Instance.LookOffset;
                s.Ninjas[1].Yaw = newest.Ninjas[1].Yaw + since.x;
                s.Ninjas[1].Pitch = Mathf.Clamp(newest.Ninjas[1].Pitch + since.y, -78f, 78f);
            }
            s.Open.CopyTo(world.Open, 0);
            s.Burst.CopyTo(world.Burst, 0);
            s.Lit.CopyTo(world.Lit, 0);
            float moving = s.Pace > 0f ? dt : 0f;
            if (round != s.Round) { round = s.Round; village.Mend(); }

            while (heard < s.CueCount)
            {
                if (heard < 0) { heard = s.Time < 1f ? 0 : s.CueCount; continue; }
                heard = Mathf.Max(heard, s.CueCount - MoonSim.Kept);
                var c = s.Cues[heard++ % MoonSim.Kept];
                React(s, c);
                audio.React(s, c);
                Hud.React(s, c);
            }
            for (int p = 0; p < 2; p++)
            {
                var f = s.Ninjas[p];
                ninjas[p].Update(f, world, moving);
                ninjas[p].Shade(light, p, f);
            }
            village.Update(s, light, moving);
            light.Update(s, moving, 1f);
            Little(s, moving);
            Flashes(s, moving);
            for (int p = 0; p < 2; p++) { Follow(s, p, dt); Ghosts(s, p, moving); }
            audio.Update(s, dt);
            Hud.Tick(s, dt);
        }

        public void DrawHud(MoonState s) => Hud.Draw(s, this);

        public void Drop() => light.Drop();

        // ---------------------------------------------------------------- the cameras

        static float Ease(float now, float to, float speed, float dt) => Mathf.Lerp(now, to, 1f - Mathf.Exp(-speed * dt));

        /// <summary>How far one can go from a towards b before something is in the way, with room for a lens.</summary>
        float Room(Vector3 a, Vector3 way, float far)
        {
            const float lens = 0.17f;
            Vector3 x = Vector3.Cross(Vector3.up, way).normalized, y = Vector3.Cross(way, x);
            float best = far;
            for (int i = 0; i < 5; i++)
            {
                Vector3 off = i == 0 ? Vector3.zero : (i < 3 ? x : y) * (i % 2 == 0 ? lens : -lens);
                if (world.Ray(a + off * 0.6f, a + off + way * (far + 0.12f), Through.Nothing, out var h)) best = Mathf.Min(best, h.Far * (far + 0.12f) - 0.14f);
            }
            return Mathf.Max(best, 0f);
        }

        void Follow(MoonState s, int p, float dt)
        {
            var e = eyes[p];
            var f = s.Ninjas[p];
            var o = s.Ninjas[1 - p];
            var part = GameManager.ViewportFor(p);
            bool narrow = part.HasValue && part.Value.width < 0.9f;
            var t = e.Cam.transform;
            bool jumped = !e.Set || (f.Pos - e.Was).sqrMagnitude > 4f;
            e.Was = f.Pos;

            float yaw = f.Yaw, pitch = f.Pitch, far = narrow ? 3.5f : 3.15f, wide = narrow ? 68f : 60f, roll = 0f, rush = 0f;
            Vector3 body = f.Pos + Vector3.up * 1.6f;
            if (s.Stage == Stage.Pick || s.Stage == Stage.Count && s.Clock > 0f)
            {
                // Its owner picks what it takes along: from the front. Then the camera goes round behind it.
                float back = s.Stage == Stage.Pick ? 0f : Mathf.SmoothStep(0f, 1f, (3f - s.Clock) / 1.6f);
                e.Behind = back;
                Vector3 ahead = Solid.Dir(f.Yaw), side = Solid.Dir(f.Yaw + 90f);
                float drift = Mathf.Sin(Time.unscaledTime * 0.35f) * 0.12f;
                Vector3 show = f.Pos + ahead * (narrow ? 3.1f : 2.75f) + side * ((narrow ? 0.55f : 1.1f) + drift) + Vector3.up * 1.35f;
                Vector3 toward = f.Pos + Vector3.up * (narrow ? 0.62f : 0.98f) + side * (narrow ? 0f : 0.95f);
                Vector3 pivot = f.Eye, over = pivot - f.Look * far;
                Vector3 round = Vector3.Slerp(show - body, over - body, back) + body;
                Quaternion turn = Quaternion.Slerp(Quaternion.LookRotation(toward - show), Quaternion.LookRotation(f.Look), back);
                t.SetPositionAndRotation(round, turn);
                e.Cam.fieldOfView = Mathf.Lerp(narrow ? 58f : 44f, wide, back);
                e.Focus = pivot; e.Far = far; e.Set = true; e.Side = 1f; e.Wide = wide;
                Look(e, 0f, 0f, 0f, dt);
                light.Hold(p, f.Pos + ahead * 1.5f + side * 1.1f + Vector3.up * 1.9f, world.RoomAt(f.Pos + Vector3.up), 1.5f * (1f - back)); // somebody holds up a lantern
                return;
            }

            bool kills = f.Act == Act.Kill || f.Act == Act.Killed, over_ = s.Stage == Stage.End;
            e.Kill = Mathf.MoveTowards(e.Kill, kills || !f.Alive || over_ ? 1f : 0f, dt * (kills ? 5f : 1.6f));
            float fast = new Vector2(f.Vel.x, f.Vel.z).magnitude;
            if (f.Dashing || f.Mode == Mode.Hook || f.IsShadow || fast > Rules.Run * 1.2f) { wide += 7f; rush = 0.32f; far += 0.25f; }
            if (f.IsShadow) far += 0.6f;
            if (f.Aiming) { wide -= 5f; far -= 0.35f; }
            if (f.Sneaking) far -= 0.35f;
            if (f.Mode == Mode.WallRun) roll = -7f * Mathf.Sign(Vector3.Dot(-f.Wall, Solid.Dir(f.Yaw + 90f)));
            float high = f.IsShadow ? -0.75f : f.Mode == Mode.Slide || f.Mode == Mode.Roll ? -0.5f : f.Sneaking ? -0.32f : 0f;
            // Up and down only gently, or steps and landings jolt.
            Vector3 want = body + Vector3.up * high;
            if (jumped) { e.Focus = want; e.Set = true; e.Far = far; }
            e.Focus.x = want.x; e.Focus.z = want.z;
            e.Focus.y = Mathf.Clamp(Ease(e.Focus.y, want.y, f.Mode == Mode.Air ? 16f : 11f, dt), want.y - 0.7f, want.y + 0.7f);

            Vector3 side2 = Solid.Dir(yaw + 90f), look = Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward;
            // Over its right shoulder. In a doorway there's less room for that.
            float beside = Room(e.Focus, side2, Beside);
            e.Side = beside < e.Side * Beside ? beside / Beside : Ease(e.Side, beside / Beside, 6f, dt);
            Vector3 from = e.Focus + side2 * (Beside * e.Side);
            float clear = Room(from, -look, far);
            e.Far = clear < e.Far ? Mathf.Max(clear, Ease(e.Far, clear, 30f, dt)) : Ease(e.Far, clear, 5f, dt);
            Vector3 at = from - look * e.Far;
            Quaternion turned = Quaternion.LookRotation(look);

            if (e.Kill > 0f)
            {
                // Round to the side, to see it done
                float k = Mathf.SmoothStep(0f, 1f, e.Kill);
                e.Turn += dt * 11f;
                bool mine = f.Act == Act.Kill || f.Act == Act.Killed;
                Vector3 middle = mine ? (f.Pos + o.Pos) * 0.5f + Vector3.up * 1.15f : (f.Alive ? f.Pos : ninjas[p].ChestAt + Vector3.down * 0.3f) + Vector3.up * (f.Alive ? 1.2f : 0.5f);
                Vector3 round = Quaternion.Euler(mine ? 6f : 16f, f.Face + (mine ? 72f * (f.Act == Act.Kill ? 1f : -1f) : 150f) + e.Turn * (mine ? 0.6f : 1f), 0f) * Vector3.back;
                float gap = Room(middle, round, mine ? 2.3f : 3.6f);
                Vector3 there = middle + round * gap;
                at = Vector3.Lerp(at, there, k);
                turned = Quaternion.Slerp(turned, Quaternion.LookRotation(middle - there), k);
                wide = Mathf.Lerp(wide, mine ? 50f : 55f, k);
                rush *= 1f - k;
            }
            else e.Turn = 0f;
            e.Roll = Ease(e.Roll, roll, 7f, dt);
            e.Wide = Ease(e.Wide, wide, 7f, dt);
            t.SetPositionAndRotation(at, turned * Quaternion.Euler(0f, 0f, e.Roll));
            e.Cam.fieldOfView = e.Wide;
            // The camera ends up in its own head: then it's better not there. Its shadow stays.
            bool close = e.Far < 0.75f && e.Kill <= 0f && f.Alive;
            ninjas[p].HideFrom(close ? Make.PrivateLayer(1 - p) : 0);

            float inside = 0f;
            bool smoke = false;
            foreach (var x in s.Things)
                if (x.On && x.Kind == ThingKind.Smoke && x.Owner != p)
                {
                    smoke = true;
                    inside = Mathf.Max(inside, Mathf.Clamp01((Rules.SmokeSize * 0.95f * Mathf.Clamp01(x.Age / Rules.SmokeGrow) - Vector3.Distance(at, x.Pos + Vector3.up * 1.1f)) / 1.1f) * Mathf.Clamp01((Rules.SmokeFor - x.Age) / 1.2f));
                }
            // The dark in corners is put over the finished picture, smoke and all: it would give away whoever is in there.
            e.Post.Occlusion = Ease(e.Post.Occlusion, smoke ? 0f : Corners, 9f, dt);
            e.Fog = Ease(e.Fog, inside, 12f, dt);
            Look(e, f.IsShadow ? 1f : 0f, rush * Mathf.Clamp01(fast / Rules.Dash), f.Alive ? 1f - Mathf.Clamp01(f.Health / 35f) : 0.6f, dt);
        }

        /// <summary>What the whole picture goes through: grey and violet as a shadow, narrower and paler when there's little life left.</summary>
        static void Look(Eye e, float dark, float rush, float hurt, float dt)
        {
            e.Dark = Ease(e.Dark, dark, 6f, dt);
            e.Rush = Ease(e.Rush, rush, 5f, dt);
            e.Hurt = Ease(e.Hurt, hurt, 3f, dt);
            e.Post.Rush = e.Rush;
            e.Post.Saturation = Mathf.Lerp(1.04f, 0.35f, Mathf.Max(e.Dark * 0.9f, e.Hurt * 0.5f));
            e.Post.Vignette = 0.4f + 0.35f * e.Dark + 0.2f * e.Hurt;
            e.Post.Fringe = 0.5f * e.Dark;
            e.Post.Dark = Color.Lerp(new Color(0.94f, 0.98f, 1.08f), new Color(0.86f, 0.78f, 1.3f), e.Dark);
        }

        /// <summary>Where a blink would end; and the rival through the walls, once time runs out.</summary>
        void Ghosts(MoonState s, int p, float dt)
        {
            var e = eyes[p];
            var f = s.Ninjas[p];
            var o = s.Ninjas[1 - p];
            bool aims = f.Aiming && s.Stage == Stage.Fight;
            e.Ghost.enabled = e.Ring.enabled = aims;
            if (aims)
            {
                var g = e.Stands;
                g.Kit = f.Kit; g.Pos = f.Spot; g.Face = g.Yaw = f.Yaw; g.Sneaking = true;
                e.GhostPose.Update(g, world, dt);
                e.GhostBody.Solve(e.GhostPose.Now, g.Pos, g.Face, MoonNinja.Lies);
                MoonNinja.Wear(e.Ghost, e.GhostBody, g.Pos, Vector4.zero);
                Vector4 c = f.SpotGood ? new Vector4(0.35f, 0.75f, 1f, 0.95f) : new Vector4(1f, 0.2f, 0.15f, 0.8f);
                e.Ghost.sharedMaterial.SetVector(color, c);
                e.Ring.sharedMaterial.SetVector(color, new Vector4(c.x, c.y, c.z, 0.5f));
                e.Ring.transform.localPosition = f.Spot + Vector3.up * 0.04f;
            }
            bool shows = s.Marked && s.Stage == Stage.Fight && o.Alive && !o.IsShadow;
            e.Mark.enabled = shows;
            if (shows) MoonNinja.Wear(e.Mark, ninjas[1 - p].Body, o.Pos, Vector4.zero);
        }

        // ---------------------------------------------------------------- small things

        /// <summary>A star of light, or a ring that opens.</summary>
        void Shine(Vector3 at, bool star, Color c, float from, float to, float seconds)
        {
            int i = nextFlash = (nextFlash + 2) % flashes.Length;
            if (!star) i++;
            ref var f = ref flashes[i];
            f.On.transform.localPosition = at;
            f.On.enabled = true;
            f.Color = c; f.From = from; f.To = to; f.For = seconds; f.Age = 0f;
            Show(ref f);
        }

        static void Show(ref Flash f)
        {
            float t = f.Age / f.For;
            f.On.transform.localScale = Vector3.one * Mathf.Lerp(f.From, f.To, 1f - (1f - t) * (1f - t));
            var c = f.Color;
            c.w *= (1f - t) * (1f - t);
            paint.Clear();
            paint.SetVector(color, c);
            f.On.SetPropertyBlock(paint);
        }

        void Flashes(MoonState s, float dt)
        {
            for (int i = 0; i < flashes.Length; i++)
            {
                if (!flashes[i].On.enabled || dt <= 0f) continue;
                if ((flashes[i].Age += dt) >= flashes[i].For) flashes[i].On.enabled = false; else Show(ref flashes[i]);
            }
            for (int p = 0; p < 2; p++)
            {
                var f = s.Ninjas[p];
                if (left[p].enabled)
                {
                    if ((leftFor[p] -= dt) <= 0f) left[p].enabled = false;
                    else { var c = Color.Lerp(Make.PlayerColors[p], Pale, 0.6f); left[p].sharedMaterial.SetVector(color, new Vector4(c.r, c.g, c.b, 0.55f * leftFor[p] / Left)); }
                }
                // The moon catches the blade of a heavy once there's no way back from it: that's when to parry or get away.
                bool sure = f.Act == Act.Heavy && f.ActFor >= f.Blow.Wind * Rules.Feint;
                if (sure && !glinted[p] && f.ActFor < f.Blow.Wind + 0.05f)
                    Shine(ninjas[p].Blade(f.Kit.Weapon == Weapon.Sai ? 0.4f : 0.75f), true, f.Kit.Weapon == Weapon.Bo ? new Color(1f, 0.82f, 0.55f, 0.8f) : new Color(0.85f, 0.93f, 1f, 1.2f), 0.75f, 0.35f, 0.2f);
                glinted[p] = sure;
            }
        }

        const float Left = 0.32f;

        /// <summary>The picture jumps a little closer, and slides back.</summary>
        void Kick(int p, float by) => eyes[p].Wide -= by;

        void Puff(Vector3 at, int many, float size, float speed, Color c)
        {
            for (int i = 0; i < many; i++)
            {
                float a = (i + Random.value) / many * Mathf.PI * 2f;
                Fx.Smoke(root, at + Vector3.up * 0.06f, c, size * 0.4f, size, 0.6f, new Vector3(Mathf.Cos(a), 0.35f, Mathf.Sin(a)) * speed, 3f);
            }
        }

        /// <summary>What goes on and on: wisps off a shadow, sparks off a fuse, spray in the stream.</summary>
        void Little(MoonState s, float dt)
        {
            if (dt <= 0f || (wisps += dt) < 0.04f) return;
            wisps = 0f;
            for (int p = 0; p < 2; p++)
            {
                var f = s.Ninjas[p];
                if (f.IsShadow) Fx.Smoke(root, f.Pos + new Vector3(Random.Range(-0.4f, 0.4f), 0.08f, Random.Range(-0.4f, 0.4f)), new Color(0.05f, 0.03f, 0.1f, 0.5f), 0.25f, 0.6f, 0.7f, Vector3.up * 0.5f);
                if (f.Poison > 0f && Random.value < 0.35f) Fx.Ember(root, f.Pos + Vector3.up * Random.Range(0.6f, 1.6f) + Random.insideUnitSphere * 0.25f, new Color(0.35f, 0.8f, 0.2f), 0.05f, 0.6f, Vector3.up * 0.5f);
                if (f.Wading && new Vector2(f.Vel.x, f.Vel.z).magnitude > 1.5f) Fx.Sparks(root, new Vector3(f.Pos.x, Village.Water + 0.03f, f.Pos.z), new Color(0.4f, 0.5f, 0.65f), 2, 1.8f, 0.05f, 0.4f);
                if (f.Mode == Mode.Slide || f.Mode == Mode.WallSlide) Fx.Smoke(root, (f.Mode == Mode.Slide ? f.Pos : f.Pos + Vector3.up * 1.5f - f.Wall * 0.3f) + Vector3.up * 0.08f, Dust, 0.15f, 0.55f, 0.5f, Vector3.up * 0.4f);
            }
            foreach (var t in s.Things)
                if (t.On && t.Kind == ThingKind.Cracker && t.Age < Rules.FuseTime) Fx.Ember(root, t.Pos + Vector3.up * 0.1f, Spark, 0.09f, 0.25f, Random.insideUnitSphere * 1.4f, 3f);
        }

        void Shake(int who, float much)
        {
            if (who >= 0 && GameManager.ViewportFor(who).HasValue) Fx.Shake(eyes[who].Cam, much);
        }

        void Sparks(Vector3 at, int many, float speed, float power)
        {
            Fx.Sparks(root, at, Spark, many, speed, 0.075f, 0.38f);
            light.Flare(at, world.RoomAt(at), power, 0.22f);
        }

        void Blood(Vector3 at, Vector3 way, int many) => Fx.Burst(root, at, Red, many, 4.2f, 0.035f, 0.55f, 13f, false, way * 1.4f);

        void React(MoonState s, Cue c)
        {
            switch (c.Kind)
            {
                case CueKind.Land: if (c.Size > 6f) { Puff(c.At, 7, 0.7f, 1.9f, Dust); Shake(c.Who, Mathf.Clamp01(c.Size * 0.022f)); } break;
                case CueKind.Splash: for (int i = 0; i < 3; i++) Fx.Sparks(root, new Vector3(c.At.x, Village.Water, c.At.z), new Color(0.42f, 0.52f, 0.68f), 7, 3.4f, 0.07f, 0.55f); break;
                case CueKind.Dash: Puff(c.At, 5, 0.6f, 1.5f, Dust); break;
                case CueKind.Kick: Puff(c.At, 5, 0.5f, 1.3f, Dust); if (Random.value < 0.65f) ninjas[c.Who].Pose.Flip(); break;
                case CueKind.Jump: if (s.Ninjas[c.Who].Dashing && Random.value < 0.5f) ninjas[c.Who].Pose.Flip(); break;
                case CueKind.Hit:
                case CueKind.HeavyHit:
                {
                    bool big = c.Kind == CueKind.HeavyHit;
                    ninjas[c.Who].Hit(s.Ninjas[c.Who], c.Dir, big ? 1f : 0.55f, big ? 1f : 0.7f);
                    if (s.Ninjas[1 - c.Who].Kit.Weapon == Weapon.Bo) Puff(c.At, 4, 0.4f, 1.5f, Dust); else Blood(c.At, c.Dir, big ? 14 : 7);
                    Fx.Sparks(root, c.At, new Color(1f, 0.9f, 0.8f), big ? 9 : 4, 3.5f, 0.06f, 0.22f, 2f);
                    if (big) { Shine(c.At, true, new Color(1f, 0.9f, 0.78f, 1f), 0.5f, 1.2f, 0.16f); Kick(0, 3f); Kick(1, 3f); }
                    Shake(c.Who, big ? 0.55f : 0.3f);
                    Shake(1 - c.Who, big ? 0.3f : 0.12f);
                    break;
                }
                case CueKind.KunaiHit: ninjas[c.Who].Hit(s.Ninjas[c.Who], c.Dir, 0.7f, 0.9f); Blood(c.At, c.Dir, 9); Shake(c.Who, 0.4f); break;
                case CueKind.DartHit: ninjas[c.Who].Hit(s.Ninjas[c.Who], c.Dir, 0.25f, 0.4f); break;
                case CueKind.SpikeStep: ninjas[c.Who].Hit(s.Ninjas[c.Who], Vector3.zero, 0.3f, 0.6f); Shake(c.Who, 0.3f); break;
                case CueKind.Block: Sparks(c.At, 6 + (int)(8 * c.Size), 4f, 0.7f); ninjas[c.Who].Hit(s.Ninjas[c.Who], -c.Dir, 0.25f, 0f); Shake(c.Who, 0.2f); break;
                case CueKind.Parry:
                    Sparks(c.At, 34, 7.5f, 3.2f);
                    Fx.Ember(root, c.At, new Color(1f, 0.93f, 0.75f), 0.75f, 0.2f, Vector3.zero);
                    Shine(c.At, true, new Color(1f, 0.86f, 0.6f, 1.6f), 1.1f, 2.6f, 0.24f);
                    Shine(c.At, false, new Color(1f, 0.8f, 0.5f, 0.7f), 0.3f, 2.8f, 0.34f);
                    Kick(0, 6f); Kick(1, 6f);
                    Shake(0, 0.35f); Shake(1, 0.35f);
                    break;
                case CueKind.Clash:
                    Sparks(c.At, 14 + (int)(14 * c.Size), 6f, 1.6f + 1.2f * c.Size);
                    Shine(c.At, true, new Color(0.95f, 0.95f, 1f, 0.9f + 0.6f * c.Size), 0.7f, 1.3f + 0.8f * c.Size, 0.18f);
                    if (c.Size > 0.8f) Shine(c.At, false, new Color(0.7f, 0.82f, 1f, 0.5f), 0.3f, 2.2f, 0.3f);
                    Kick(0, 2f + 2f * c.Size); Kick(1, 2f + 2f * c.Size);
                    for (int p = 0; p < 2; p++) { ninjas[p].Hit(s.Ninjas[p], p == c.Who ? -c.Dir : c.Dir, 0.35f, 0f); Shake(p, 0.2f + 0.2f * c.Size); }
                    break;
                case CueKind.Dodge:
                    Puff(c.At, 6, 0.6f, 1.7f, Dust);
                    MoonNinja.Wear(left[c.Who], ninjas[c.Who].Body, s.Ninjas[c.Who].Pos, Vector4.zero);
                    left[c.Who].enabled = true;
                    leftFor[c.Who] = Left;
                    break;
                case CueKind.Catch: Sparks(c.At, 24, 5f, 2.4f); Shake(0, 0.35f); Shake(1, 0.35f); break;
                case CueKind.Break: Shine(c.At, false, new Color(1f, 0.35f, 0.25f, 0.6f), 0.3f, 2.4f, 0.34f); Sparks(c.At, 18, 6f, 1.6f); Puff(c.At, 6, 0.6f, 2f, Dust); Shake(c.Who, 0.6f); break;
                case CueKind.Deflect: Sparks(c.At, 14, 6f, 1.6f); break;
                case CueKind.KunaiStuck: if (c.Size > 0f) Fx.Sparks(root, c.At, Spark, 5, 2.6f, 0.05f, 0.25f); break;
                case CueKind.Bang:
                    Fx.Sparks(root, c.At + Vector3.up * 0.12f, new Color(1f, 0.62f, 0.28f), 9, 5f, 0.09f, 0.4f);
                    Fx.Smoke(root, c.At + Vector3.up * 0.2f, new Color(0.3f, 0.28f, 0.28f, 0.35f), 0.2f, 0.9f, 1f, Vector3.up * 0.8f);
                    light.Flare(c.At + Vector3.up * 0.25f, world.RoomAt(c.At + Vector3.up * 0.25f), 3.4f, 0.12f);
                    break;
                case CueKind.HookOut: ninjas[c.Who].ThrowHook(c.Dir); break;
                case CueKind.Double: Puff(c.At, 6, 0.8f, 1.2f, Dust); break;
                case CueKind.DoublePop:
                    for (int i = 0; i < 12; i++) Fx.Smoke(root, c.At + Random.insideUnitSphere * 0.5f, new Color(0.42f, 0.44f, 0.5f, 0.6f), 0.4f, 1.4f, 0.9f, Random.insideUnitSphere * 1.4f + Vector3.up * 0.5f, 2f);
                    village.Timber(c.At + Vector3.down * 0.9f);
                    break;
                case CueKind.Blink:
                case CueKind.BlinkIn:
                    for (int i = 0; i < 8; i++) Fx.Smoke(root, c.At + new Vector3(Random.Range(-0.3f, 0.3f), 0.2f * i, Random.Range(-0.3f, 0.3f)), new Color(0.08f, 0.1f, 0.18f, 0.6f), 0.35f, 0.95f, 0.6f, Random.insideUnitSphere * 0.7f, 2f);
                    for (int i = 0; i < 14; i++) Fx.Ember(root, c.At + Vector3.up * Random.Range(0.1f, 1.7f) + Random.insideUnitSphere * 0.3f, Pale, 0.07f, 0.5f, Random.insideUnitSphere * 1.6f);
                    light.Flare(c.At + Vector3.up, world.RoomAt(c.At + Vector3.up), 0.8f, 0.2f);
                    break;
                case CueKind.Smoke: Sparks(c.At + Vector3.up * 0.2f, 10, 4f, 2f); break;
                case CueKind.ShadowIn:
                case CueKind.ShadowOut: for (int i = 0; i < 10; i++) Fx.Smoke(root, c.At + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.05f, 1.2f), Random.Range(-0.4f, 0.4f)), Violet, 0.3f, 0.8f, 0.6f, Vector3.down * 0.6f, 2f); break;
                case CueKind.LampOn: village.Touch(c.Index); Fx.Sparks(root, c.At, Spark, 5, 1.2f, 0.05f, 0.3f, 1f); break;
                case CueKind.LampOff: village.Touch(c.Index); for (int i = 0; i < 4; i++) Fx.Smoke(root, c.At, new Color(0.3f, 0.32f, 0.38f, 0.3f), 0.06f, 0.35f, 1.2f, new Vector3(Random.Range(-0.1f, 0.1f), 0.5f, Random.Range(-0.1f, 0.1f))); break;
                case CueKind.Rip: village.Rip(c.Index, c.At, c.Size); break;
                case CueKind.Burst: village.Burst(c.Index, c.Dir, 4.5f); Puff(c.At, 4, 0.6f, 1.2f, Dust); Shake(c.Who, 0.25f); break;
                case CueKind.Kill:
                    ninjas[1 - c.Who].Pose.Knock(Vector3.forward, 0.4f);
                    break;
                case CueKind.Die: Blood(c.At, Vector3.up, 16); break;
            }
        }
    }
}
