using Rainbow.Sim;
using UnityEngine;

namespace Rainbow
{
    /// <summary>
    /// Everything on screen but the HUD, drawn from a RainState: two courses side by side, a camera behind each carrier, and
    /// the sky round both. The models are from Blender (see RainLook).
    /// </summary>
    public sealed class RainView
    {
        /// <summary>A player's camera. It hangs behind them and looks a little towards the rival's course.</summary>
        sealed class Eye { public Camera Cam; public PostFx Post; public Vector3 Focus; public float Slope, Climb, Glance, Pour, Fast, Fall; public bool Set; }

        static readonly Color Gold = new Color(1f, 0.78f, 0.28f), Mist = new Color(0.95f, 0.96f, 1f, 0.5f);
        static readonly Color[] Bands = { Make.Hex("#ff3b30"), Make.Hex("#ff8a1f"), Make.Hex("#ffd21f"), Make.Hex("#37c54a"), Make.Hex("#2bb3f0"), Make.Hex("#3f56e8"), Make.Hex("#a045dd") };
        /// <summary>What floats by further out, on the left; the right has the same in another order. Name, then x, y, z, size.</summary>
        static readonly (string name, float x, float y, float z, float size)[] Far =
        {
            ("IsleHome", -31f, -3f, 34f, 1f), ("IsleGrove", -27f, 6f, 84f, 1.1f), ("IsleRuin", -36f, 9f, 142f, 1.2f), ("IsleHome", -48f, 16f, 205f, 1.4f), ("IsleGrove", -30f, 5f, 236f, 1f),
            ("IsleRuin", 29f, -4f, 52f, 1f), ("IsleHome", 34f, 5f, 112f, 1.1f), ("IsleGrove", 27f, 12f, 160f, 1f), ("IsleRuin", 41f, 18f, 222f, 1.4f), ("IsleGrove", 52f, -6f, 20f, 1.5f),
        };

        readonly Transform root, sky;
        readonly Eye[] eyes = new Eye[2];
        readonly RainLane[] lanes = new RainLane[2];
        readonly Transform[] drifts = new Transform[16], isles = new Transform[Far.Length], gusts = new Transform[14];
        readonly Material gust;
        readonly Vector4[] bodies = new Vector4[4], balls = new Vector4[6];
        readonly RainHud hud = new RainHud();
        readonly float[] jingle = new float[2], trail = new float[2], steps = new float[2];
        int heard = -1;
        float blowing;

        public Camera Camera(int player) => eyes[player].Cam;

        public RainView(Transform root)
        {
            this.root = root;
            RainLook.Prepare();
            // Only for sparks and dust: everything else has the light in its shaders.
            Make.Atmosphere(new Color(0.75f, 0.82f, 0.95f), new Color(0.72f, 0.7f, 0.72f), new Color(0.6f, 0.58f, 0.62f), Color.black, 0f);
            for (int p = 0; p < 2; p++) lanes[p] = new RainLane(root, p);

            var ball = Make.Shape(PrimitiveType.Sphere);
            ball.name = "Sky";
            Make.StripCollider(ball);
            sky = ball.transform;
            sky.SetParent(root, false);
            sky.localScale = Vector3.one * 1800f;
            var r = ball.GetComponent<Renderer>();
            r.sharedMaterial = RainLook.Sky;
            RainLook.Plain(r);

            for (int i = 0; i < Far.Length; i++)
            {
                isles[i] = RainLook.Put(Far[i].name, root);
                isles[i].localScale = Vector3.one * Far[i].size;
            }
            for (int i = 0; i < drifts.Length; i++)
            {
                drifts[i] = RainLook.Put("Drift", root);
                drifts[i].localScale = Vector3.one * (0.9f + 0.35f * (i * 7 % 5));
            }
            gust = RainLook.Beam(" wind", 1f, Color.white);
            for (int i = 0; i < gusts.Length; i++) gusts[i] = RainLook.Sheet("Gust", root, gust);

            for (int p = 0; p < 2; p++)
            {
                var cam = Make.Cam(root, "Camera " + (p + 1), new Color(0.6f, 0.74f, 0.88f));
                cam.nearClipPlane = 0.2f;
                cam.farClipPlane = 1300f;
                cam.gameObject.AddComponent<PlayerView>().Player = p;
                var post = cam.GetComponent<PostFx>();
                post.Set(0.5f, 0.82f, 0.2f, 1.06f, 0.16f);
                eyes[p] = new Eye { Cam = cam, Post = post };
            }
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>newest: online, the joiner's own last update, for turning without delay (see RainStream). Otherwise null.</summary>
        public void Update(RainState s, float dt, RainState newest = null)
        {
            if (newest != null && NetSession.Instance != null && s.Outcome == 0)
            {
                // The joiner's own turning, at once: the host's last word and what the mouse did since.
                var since = NetSession.Instance.LookOffset;
                s.Carriers[1].Yaw = newest.Carriers[1].Yaw + since.x;
                s.Carriers[1].Pitch = Mathf.Clamp(newest.Carriers[1].Pitch + since.y, -35f, 40f);
            }
            float moving = s.Pace > 0f ? dt : 0f;
            for (int p = 0; p < 2; p++)
            {
                Vector3 rival = lanes[1 - p].At + s.Carriers[1 - p].At - lanes[p].At - s.Carriers[p].At;
                lanes[p].Update(s.Carriers[p], s.Time, rival, moving);
                lanes[p].Shadows(s.Carriers[p], bodies, balls);
            }
            RainLook.Now(s.Time, Course.Wind(s.Time), bodies, balls);

            while (heard < s.MomentCount)
            {
                if (heard < 0) { heard = s.Time < 1f ? 0 : s.MomentCount; continue; }
                heard = Mathf.Max(heard, s.MomentCount - RainbowSim.Kept);
                var m = s.Moments[heard++ % RainbowSim.Kept];
                React(m);
                hud.React(s, m);
            }
            for (int p = 0; p < 2; p++) { Follow(s, p, dt); Little(s, p, moving); }
            Around(s, moving);
            hud.Tick(s, moving);
        }

        public void DrawHud(RainState s) => hud.Draw(s, this);

        /// <summary>Where the head of a carrier is, for the HUD.</summary>
        public Vector3 HeadOf(int p) => lanes[p].Walker.HeadAt;

        // ---------------------------------------------------------------- the cameras

        static float Ease(float now, float to, float speed, float dt) => Mathf.Lerp(now, to, 1f - Mathf.Exp(-speed * dt));

        void Follow(RainState s, int p, float dt)
        {
            var e = eyes[p];
            var c = s.Carriers[p];
            var part = GameManager.ViewportFor(p);
            bool narrow = part.HasValue && part.Value.width < 0.9f;
            float inward = p == 0 ? 1f : -1f; // the way to the rival
            bool walls = c.Doing == Doing.Climb || c.Doing == Doing.Mantle, bow = c.At.z > lanes[p].Course.BowFrom && c.At.z < lanes[p].Course.BowTo - 2f;
            Vector3 at = lanes[p].At + c.At + Vector3.up * 1.2f;
            if (!e.Set || (at - e.Focus).sqrMagnitude > 64f) { e.Focus = at; e.Set = true; e.Slope = e.Fall = 0f; }
            e.Climb = Ease(e.Climb, walls ? 1f : 0f, 2.6f, dt);
            e.Pour = Ease(e.Pour, c.Doing == Doing.Pour ? 1f : 0f, 1.8f, dt);
            e.Glance = Mathf.MoveTowards(e.Glance, c.Glance ? 1f : 0f, dt * 5f);
            e.Fast = Ease(e.Fast, c.Sliding ? Mathf.Clamp01(c.Vel.magnitude / 12f) : 0f, 3f, dt);
            e.Fall = Ease(e.Fall, c.Doing == Doing.Lost ? 1f : 0f, 3f, dt);
            float slope = bow && c.Doing == Doing.Ground && c.Vel.z > 0.8f ? Mathf.Atan2(c.Vel.y, c.Vel.z) * Mathf.Rad2Deg : bow ? e.Slope : 0f;
            e.Slope = Ease(e.Slope, slope, 3.5f, dt);

            // Along with them at once; up and down only gently, so a jump looks like one.
            e.Focus.x = Ease(e.Focus.x, at.x, 14f, dt);
            e.Focus.z = Ease(e.Focus.z, at.z, 18f, dt);
            float lag = Mathf.Clamp(Ease(e.Focus.y, at.y, c.Doing == Doing.Air && c.Vel.y > 0f ? 3.5f : bow ? 14f : 7f, dt) - at.y, -1.9f, 1.4f);
            e.Focus.y = at.y + lag;

            float down = 17f - c.Pitch * 0.85f - e.Slope * 0.72f, far = narrow ? 7.4f : 6.9f;
            down = Mathf.Lerp(down, -3f - c.Pitch * 0.85f, e.Climb);
            down = Mathf.Lerp(down, 46f, e.Fall);
            down = Mathf.Lerp(down, 24f, e.Pour);
            far = Mathf.Lerp(far, 7.6f, e.Climb) - 1.1f * e.Pour + 0.7f * e.Fast;
            float straight = Mathf.Clamp01(Mathf.Cos(c.Yaw * Mathf.Deg2Rad));
            float round = c.Yaw + inward * straight * Mathf.Lerp(5f, 17f, e.Climb) - inward * 38f * e.Pour, aside = inward * straight * (Mathf.Lerp(narrow ? 11f : 13f, narrow ? 17f : 15f, e.Climb) * (1f - e.Pour) * (1f - 0.5f * e.Fall));
            Vector3 back = Quaternion.Euler(Mathf.Clamp(down, -30f, 70f), round, 0f) * Vector3.back;
            Vector3 from = e.Focus + back * far + Vector3.up * Mathf.Lerp(0.75f, 0.35f, e.Climb);
            var look = Quaternion.LookRotation(Vector3.Lerp(e.Focus + Vector3.up * 0.55f, HeadOf(p), e.Fall) - from);
            look = Quaternion.AngleAxis(aside, Vector3.up) * look;
            float open = (narrow ? 61f : 52f) + 7f * e.Fast;
            if (e.Glance > 0f)
            {
                float g = Mathf.SmoothStep(0f, 1f, e.Glance);
                Vector3 rival = lanes[1 - p].At + s.Carriers[1 - p].At + Vector3.up * 1.3f - from;
                look = Quaternion.Slerp(look, Quaternion.LookRotation(rival), g);
                open = Mathf.Lerp(open, Mathf.Clamp(620f / Mathf.Max(8f, rival.magnitude), 9f, 40f), g);
            }
            var t = e.Cam.transform;
            t.position = from;
            t.rotation = look;
            e.Cam.fieldOfView = open;
            e.Post.Rush = 0.55f * e.Fast * (1f - e.Glance);
        }

        // ---------------------------------------------------------------- small things

        /// <summary>The coins' jingle in step, and sparks off the rainbow.</summary>
        void Little(RainState s, int p, float dt)
        {
            var c = s.Carriers[p];
            if (dt <= 0f) return;
            float speed = new Vector2(c.Vel.x, c.Vel.z).magnitude;
            jingle[p] -= dt;
            if (Mathf.Floor(c.Stride * 2f) != Mathf.Floor(steps[p] * 2f) && jingle[p] <= 0f && c.Count > 0 && (c.Doing == Doing.Ground || c.Doing == Doing.Climb))
            {
                jingle[p] = 0.12f;
                Say(p, Sound.Coins, (0.03f + 0.05f * Mathf.Clamp01(speed / Rules.Run)) * (1f - 0.7f * c.Hug), 1.35f + 0.1f * (Mathf.Floor(c.Stride * 2f) % 3f));
            }
            steps[p] = c.Stride;
            trail[p] -= dt;
            bool bow = c.Doing == Doing.Ground && c.At.z > lanes[p].Course.BowFrom && c.At.z < lanes[p].Course.BowTo;
            if (!bow || trail[p] > 0f || speed < 1f) return;
            trail[p] = Mathf.Lerp(0.07f, 0.018f, speed / 13f);
            float across = Mathf.Clamp(c.At.x / 4.6f + 0.5f + Random.Range(-0.09f, 0.09f), 0f, 0.999f);
            Vector3 at = lanes[p].At + c.At + new Vector3(Random.Range(-0.25f, 0.25f), 0.08f, -0.1f);
            Fx.Ember(root, at, Color.Lerp(Bands[(int)(across * 7f)], Color.white, 0.25f), Random.Range(0.12f, 0.3f), 0.6f, c.Vel * 0.35f + new Vector3(Random.Range(-1f, 1f), Random.Range(0.6f, 2.2f), 0f), 3f);
        }

        /// <summary>Clouds, isles and the wind.</summary>
        void Around(RainState s, float dt)
        {
            float t = s.Time, middle = (s.Carriers[0].At.z + s.Carriers[1].At.z) * 0.5f;
            sky.localPosition = new Vector3(0f, 0f, middle);
            for (int i = 0; i < isles.Length; i++) isles[i].localPosition = new Vector3(Far[i].x, Far[i].y + 0.5f * Mathf.Sin(t * 0.35f + i * 1.7f), Far[i].z);
            for (int i = 0; i < drifts.Length; i++)
            {
                // Out at both sides and down below, never between the two of them at eye level.
                float side = i % 2 == 0 ? -1f : 1f, x = i % 4 < 2 ? side * (19f + 6f * (i % 5)) : side * (4f + 3f * (i % 3));
                float y = i % 4 < 2 ? -6f + 2.3f * (i % 7) + 0.09f * (i * 17f) : -15f - 1.7f * (i % 3), z = -10f + i * 17.3f + 6f * Mathf.Sin(t * 0.03f + i);
                drifts[i].localPosition = new Vector3(x + 2.5f * Mathf.Sin(t * 0.05f + i * 2f), y, z);
            }

            float blow = Course.Wind(t);
            blowing += blow * 11f * dt;
            gust.SetColor("_Color", new Color(1f, 1f, 1f, 0.34f * Mathf.Abs(blow)));
            bool any = Mathf.Abs(blow) > 0.05f;
            var c = lanes[0].Course;
            for (int i = 0; i < gusts.Length; i++)
            {
                if (gusts[i].gameObject.activeSelf != any) gusts[i].gameObject.SetActive(any);
                if (!any) continue;
                var lane = lanes[i % 2];
                float speed = 0.8f + 0.5f * (i * 5 % 7) / 7f, x = Mathf.Repeat(blowing * speed + i * 2.9f, 11f) - 5.5f;
                gusts[i].localPosition = lane.At + new Vector3(x, 19.25f + 2.1f * (i * 3 % 7) / 7f + 0.12f * Mathf.Sin(x * 1.3f + i), Mathf.Lerp(c.WindFrom, c.WindTo, (i / 2 + 0.5f) / (gusts.Length / 2)));
                gusts[i].localRotation = Quaternion.Euler(0f, 0f, 90f + 7f * Mathf.Cos(x * 1.3f + i));
                gusts[i].localScale = new Vector3(0.045f, 2.6f * (1f - Mathf.Abs(x) / 6f), 1f);
            }
        }

        /// <summary>A sound on somebody's course: the rival's is further away. Both machines draw the race, so each makes its own.</summary>
        static void Say(int who, Sound sound, float volume, float pitch = 1f)
        {
            int me = GameManager.LocalPlayer;
            Sfx.PlayLocal(sound, volume * (me < 0 || me == who ? 1f : 0.28f), pitch);
        }

        void Puff(Vector3 at, int many, float size, float speed)
        {
            for (int i = 0; i < many; i++)
            {
                float a = (i + Random.value) / many * Mathf.PI * 2f;
                Fx.Smoke(root, at + Vector3.up * 0.05f, Mist, size * 0.4f, size, 0.55f, new Vector3(Mathf.Cos(a), 0.35f, Mathf.Sin(a)) * speed, 3f);
            }
        }

        void React(Moment m)
        {
            Vector3 at = lanes[m.Who].At + m.At;
            var cam = eyes[m.Who].Cam;
            switch (m.Kind)
            {
                case Happening.Jump: Say(m.Who, Sound.Jump, 0.3f); break;
                case Happening.Land:
                    Say(m.Who, Sound.Land, Mathf.Clamp(m.Much * 0.05f, 0.12f, 0.7f));
                    Say(m.Who, Sound.Coins, Mathf.Clamp(m.Much * 0.022f, 0.04f, 0.3f), 1.2f);
                    if (m.Much > 6f) Puff(at, 6, 0.55f, 1.6f);
                    break;
                case Happening.Bounce:
                    Say(m.Who, Sound.Spring, 0.6f, 0.9f);
                    lanes[m.Who].Squash(m.At);
                    Puff(at, 7, 0.6f, 2.2f);
                    break;
                case Happening.Bump: Say(m.Who, Sound.Bump, Mathf.Clamp(m.Much * 0.07f, 0.1f, 0.6f)); break;
                case Happening.Hit:
                    Say(m.Who, Sound.Mallet, 0.9f);
                    Say(m.Who, Sound.Hurt, 0.35f, 1.15f);
                    Fx.Sparks(root, at, new Color(1f, 0.93f, 0.75f), 14, 6f, 0.22f, 0.45f);
                    Fx.Shake(cam, 0.35f);
                    break;
                case Happening.Spill:
                    Say(m.Who, Sound.Coins, Mathf.Clamp(0.25f + m.Much * 0.1f, 0f, 1f), Random.Range(0.9f, 1.1f));
                    Fx.Sparks(root, at, Gold, 3 + 2 * (int)Mathf.Min(m.Much, 6f), 2.6f, 0.13f, 0.5f, 6f);
                    break;
                case Happening.Pick:
                    Say(m.Who, Sound.Pickup, 0.45f, 1.15f);
                    Fx.Sparks(root, at + Vector3.up * 0.3f, Gold, 6, 2f, 0.13f, 0.4f, 2f);
                    break;
                case Happening.Fall: Say(m.Who, Sound.Dash, 0.8f, 0.6f); Puff(at + Vector3.down * 9f, 10, 3.4f, 4f); break;
                case Happening.Back:
                    Say(m.Who, Sound.Blink, 0.5f, 0.9f);
                    for (int i = 0; i < 28; i++) Fx.Ember(root, at + Random.insideUnitSphere * 0.6f + Vector3.up * 1.1f, Color.Lerp(Bands[i % 7], Color.white, 0.2f), 0.22f, 0.8f, Random.insideUnitSphere * 1.6f, -1.2f);
                    break;
                case Happening.Flag:
                    Say(m.Who, Sound.Ding, 0.55f, 1f + 0.05f * m.Much);
                    Say(m.Who, Sound.Coins, 0.5f, 1.1f);
                    Fx.Sparks(root, at + new Vector3(m.Who == 0 ? 1.95f : -1.95f, 2.4f, 0.4f), Color.Lerp(Make.PlayerColors[m.Who], Color.white, 0.3f), 16, 3.4f, 0.17f, 0.7f, 4f);
                    break;
                case Happening.Grab: Say(m.Who, Sound.Creak, 0.35f, 1.4f); break;
                case Happening.Lunge: Say(m.Who, Sound.Dash, 0.4f, 1.3f); break;
                case Happening.Slip: Say(m.Who, Sound.Crumble, 0.5f, 1.3f); break;
                case Happening.Mantle: Say(m.Who, Sound.Jump, 0.25f, 0.8f); break;
                case Happening.Home:
                    Say(m.Who, Sound.Cheer, 0.9f);
                    Say(m.Who, Sound.Coins, 1f, 0.85f);
                    for (int i = 0; i < 40; i++) Fx.Ember(root, at + Vector3.up * 1.1f, Color.Lerp(Bands[i % 7], Color.white, 0.15f), 0.3f, 1.4f, new Vector3(Random.Range(-3f, 3f), Random.Range(4f, 9f), Random.Range(-3f, 3f)), 7f);
                    break;
                case Happening.Clink:
                    Say(m.Who, Sound.Coins, 0.22f, Random.Range(0.9f, 1.25f));
                    Fx.Sparks(root, at + Vector3.up * 1.1f, Gold, 2, 2.2f, 0.16f, 0.5f, 5f);
                    break;
                case Happening.LastCall: Sfx.PlayLocal(Sound.WarHorn, 0.6f, 1.2f); break;
                case Happening.Empty: Say(m.Who, Sound.Beep, 0.7f, 0.7f); break;
                case Happening.Out: Say(m.Who, Sound.PlayerDie, 0.7f, 0.9f); break;
            }
        }
    }
}
