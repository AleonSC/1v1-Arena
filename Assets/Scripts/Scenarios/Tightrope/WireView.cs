using UnityEngine;
using Wire.Sim;

namespace Wire
{
    /// <summary>
    /// Everything on screen but the HUD, drawn from a WireState: the gorge, the rope and both walkers are models from Blender
    /// (see WireLook), splinters, leaves and spray are added here.
    /// </summary>
    public sealed class WireView
    {
        static readonly Color Splinter = new Color(0.86f, 0.70f, 0.36f), Dust = new Color(0.95f, 0.92f, 0.84f, 0.5f), Spray = new Color(0.86f, 0.98f, 0.96f),
            Leaf = new Color(0.50f, 0.62f, 0.24f), Petal = new Color(0.95f, 0.66f, 0.62f);
        static readonly float[] MistAt = { -27f, -20f, -13f, -7.5f }, MistThick = { 0.5f, 0.42f, 0.3f, 0.16f };

        readonly Transform root;
        readonly WireRope rope = new WireRope();
        readonly WirePose[] poses = { new WirePose(), new WirePose() };
        readonly WirePerson[] people = new WirePerson[2];
        readonly WireEye[] eyes = { new WireEye(0), new WireEye(1) };
        readonly Camera[] cameras = new Camera[2];
        readonly PostFx[] posts = new PostFx[2];
        readonly WireTrail[] trails = { new WireTrail(), new WireTrail() };
        readonly Mesh[] blurs = new Mesh[2];
        readonly Renderer[] blurred = new Renderer[2];
        readonly Vector3[] feet = new Vector3[2], bodies = new Vector3[2];
        readonly float[] effort = new float[2], won = { -1f, -1f };
        readonly Vector4[] rings = { new Vector4(0f, 0f, -1f, 0f), new Vector4(0f, 0f, -1f, 0f) };
        readonly WireAudio audio;
        readonly WireHud hud;
        int heard = -1;
        float leaves, crossed = -1f;
        bool started;

        public Camera Camera(int player) => cameras[player];

        public WireView(Transform root)
        {
            this.root = root;
            // For what isn't drawn by Tightrope's own shaders: splinters, leaves, spray.
            Make.Atmosphere(new Color(0.62f, 0.70f, 0.78f), new Color(0.55f, 0.58f, 0.56f), new Color(0.36f, 0.38f, 0.32f), Color.black, 0f);
            Make.Sun(root, new Color(1f, 0.92f, 0.78f), 1f, Quaternion.LookRotation(-WireLook.Sun).eulerAngles).shadows = LightShadows.None;

            WireLook.Shape("Sky", root, WireLook.Dome(700f), WireLook.Sky());
            var river = WireLook.Shape("River", root, WireLook.Sheet(400f), WireLook.Water());
            river.transform.localPosition = new Vector3(0f, WireLook.River, 0f);
            WireLook.Add("Gorge", root);
            for (int i = 0; i < 2; i++)
            {
                var deck = WireLook.Add("Deck", root, i);
                deck.localPosition = new Vector3(0f, 0f, -WireSim.Way(i) * WireRope.Half);
                deck.localRotation = Quaternion.Euler(0f, i == 0 ? 0f : 180f, 0f);
            }
            WireLook.Add("Rope", root);
            var sheet = WireLook.Sheet(150f);
            for (int i = 0; i < MistAt.Length; i++)
            {
                var m = WireLook.Mist(i, MistAt[i], MistThick[i]);
                m.renderQueue = 2990 + i; // from the bottom up, for they are always seen from above, and before any smoke
                WireLook.Shape("Mist", root, sheet, m).transform.localPosition = new Vector3(0f, MistAt[i], 0f);
            }
            for (int i = 0; i < 2; i++)
            {
                people[i] = new WirePerson(i, root);
                blurs[i] = new Mesh { name = "Trail", vertices = trails[i].Spots, colors = trails[i].Colors, triangles = WireTrail.Triangles() };
                blurs[i].MarkDynamic();
                blurred[i] = WireLook.Shape("Trail", root, blurs[i], WireLook.Streak());
                cameras[i] = NewCamera(i);
                posts[i] = cameras[i].GetComponent<PostFx>();
            }
            audio = new WireAudio(root.gameObject);
            hud = new WireHud(this);
        }

        static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;

        Camera NewCamera(int player)
        {
            var cam = Make.Cam(root, Make.PlayerName(player) + "'s camera", new Color(0.6f, 0.75f, 0.82f));
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 900f;
            cam.gameObject.AddComponent<PlayerView>().Player = player;
            var post = cam.GetComponent<PostFx>();
            post.Set(Linear ? 0.35f : 0.22f, Linear ? 1f : 0.98f, 0.28f, 1.08f, 0.18f);
            return cam;
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>Starts listening over, after a picture that only filled the time until the host was heard. Whoever comes in halfway doesn't get everything from before at once.</summary>
        public void Forget() => heard = -1;

        public void Update(WireState s, float dt)
        {
            float moving = s.Pace > 0f ? dt : 0f;
            for (int i = 0; i < 2; i++)
            {
                effort[i] = Mathf.Lerp(effort[i], s.Walkers[i].Effort, 1f - Mathf.Exp(-11f * moving));
                won[i] = s.Outcome != i + 1 && s.Outcome != 3 || !s.Walkers[i].Up ? -1f : Mathf.Max(0f, won[i]) + moving;
            }
            rope.Update(s, started ? moving : 0f);
            Pose(s);
            started = true;

            while (heard < s.MomentCount)
            {
                if (heard < 0) { heard = s.Time < 1f ? 0 : s.MomentCount; continue; }
                heard = Mathf.Max(heard, s.MomentCount - WireSim.Kept);
                var m = s.Moments[heard++ % WireSim.Kept];
                React(s, m);
                audio.React(s, m);
                hud.React(s, m);
            }
            if (crossed >= 0f && (crossed -= moving) < 0f) Cross(s);

            var wind = new Vector3(s.Wind * 0.045f + 0.25f, 0f, 0.1f);
            for (int i = 0; i < 2; i++)
            {
                people[i].Update(poses[i], wind, moving);
                trails[i].Update(s.Walkers[i], poses[i], moving);
                if (blurred[i].enabled = trails[i].Strength > 0f) { blurs[i].vertices = trails[i].Spots; blurs[i].colors = trails[i].Colors; blurs[i].RecalculateBounds(); }
                Splash(i, moving);
            }
            Leaves(s, moving);
            WireLook.Set(rope, s.Wind);
            var water = WireLook.Water();
            water.SetVector("_Ring0", rings[0]); water.SetVector("_Ring1", rings[1]);
            for (int i = 0; i < 2; i++) Look(s, i, dt);
            audio.Update(s, rope, dt);
        }

        void Pose(WireState s)
        {
            for (int i = 0; i < 2; i++)
            {
                if (s.Walkers[i].Up || !started) feet[i] = rope.At(s.Spot(i));
                poses[i].Build(i, s, rope, new WirePose.Extra { Foot = feet[i], Effort = effort[i], Won = won[i] });
                bodies[i] = poses[i].From[(int)Bone.Chest];
            }
        }

        void Look(WireState s, int who, float dt)
        {
            var e = eyes[who];
            var cam = cameras[who];
            // Before the first picture a camera doesn't know its shape yet.
            float aspect = GameManager.ViewportFor(who) is Rect r ? r.width * Screen.width / Mathf.Max(1f, r.height * Screen.height) : 1f;
            e.Update(s, feet, bodies, won[who], aspect, dt);
            cam.transform.localPosition = e.At;
            cam.transform.localRotation = Quaternion.LookRotation(e.Look - e.At, e.Up);
            cam.fieldOfView = e.Fov;
            var w = s.Walkers[who];
            float danger = w.Up && s.Outcome == 0 ? Mathf.InverseLerp(14f, 38f, Mathf.Abs(w.Lean)) : 0f;
            posts[who].Fringe = 0.05f + 0.9f * danger;
            posts[who].Rush = w.Up ? 0f : Mathf.Clamp01(w.Fallen - 0.5f) * 0.7f;
        }

        /// <summary>What the wind carries: a leaf now and then, and many when it gets up.</summary>
        void Leaves(WireState s, float dt)
        {
            float strong = Mathf.Abs(s.Wind) / Rules.Gale;
            leaves += dt * (1.5f + 26f * strong);
            for (; leaves > 1f; leaves -= 1f)
            {
                float way = s.Wind >= 0f ? 1f : -1f, fast = 0.7f + 9f * strong * Random.Range(0.7f, 1.2f);
                var at = new Vector3(-way * Random.Range(1f, 9f), Random.Range(-1.5f, 4.5f), Random.Range(-8f, 8f));
                Fx.Mote(root, at, Random.value < 0.7f ? Leaf : Petal, new Vector3(0.045f, 0.004f, 0.026f), new Vector3(way * fast, -0.25f, Random.Range(-0.3f, 0.3f)), Mathf.Lerp(5f, 1.8f, strong), 260f);
            }
        }

        // ---------------------------------------------------------------- things that happen

        void Shake(int who, float amount) => Fx.Shake(cameras[who], amount);

        void React(WireState s, Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Step: rope.Kick(m.Who, 0f, -0.35f); break;
                case Happening.Hit:
                {
                    var w = poses[1 - m.Who];
                    int side = s.Walkers[1 - m.Who].Side;
                    var at = Vector3.Lerp(w.StickAt + w.StickWay * (side * WirePose.StickHalf * 0.9f), bodies[m.Who] + new Vector3(m.Side * 0.18f, 0.1f, 0f), 0.6f);
                    people[m.Who].Hit();
                    rope.Kick(m.Who, m.Side * -0.5f, -0.6f);
                    Fx.Burst(root, at, Splinter, 9, 2.6f, 0.016f, 0.5f, 9f);
                    for (int k = 0; k < 4; k++) Fx.Smoke(root, at, Dust, 0.06f, 0.34f, 0.35f, new Vector3(-m.Side * 0.9f, 0.2f, 0f) + Random.insideUnitSphere * 0.7f, 2.5f);
                    Shake(m.Who, 0.55f); Shake(1 - m.Who, 0.25f);
                    break;
                }
                case Happening.Clash: case Happening.Block: crossed = 0.045f; break; // when the sticks get there: see WirePose.Turned
                case Happening.Fall: Shake(m.Who, 0.5f); break;
            }
        }

        /// <summary>The two sticks meet.</summary>
        void Cross(WireState s)
        {
            // Where they come closest to each other.
            Vector3 a = poses[0].StickAt, b = poses[1].StickAt, u = poses[0].StickWay, v = poses[1].StickWay, off = a - b;
            float uv = Vector3.Dot(u, v), part = Mathf.Max(0.02f, 1f - uv * uv);
            float x = Mathf.Clamp((uv * Vector3.Dot(v, off) - Vector3.Dot(u, off)) / part, -WirePose.StickHalf, WirePose.StickHalf);
            float y = Mathf.Clamp((Vector3.Dot(v, off) - uv * Vector3.Dot(u, off)) / part, -WirePose.StickHalf, WirePose.StickHalf);
            var at = (a + u * x + b + v * y) * 0.5f;
            Fx.Burst(root, at, Splinter, 16, 3.4f, 0.017f, 0.55f, 9f);
            Fx.Sparks(root, at, new Color(1f, 0.9f, 0.6f, 1f), 7, 2.2f, 0.05f, 0.22f);
            Fx.Shockwave(root, at, new Color(1f, 0.97f, 0.88f, 0.35f), 0.05f, 0.5f, 0.16f);
            Shake(0, 0.35f); Shake(1, 0.35f);
        }

        void Splash(int who, float dt)
        {
            if (rings[who].z >= 0f) { rings[who].z += dt; return; }
            var at = bodies[who];
            if (at.y > WireLook.River) return;
            rings[who] = new Vector4(at.x, at.z, 0f, 0f);
            at.y = WireLook.River + 0.1f;
            Fx.Burst(root, at, Spray, 46, 11f, 0.13f, 1.1f, 13f, false, Vector3.up * 2f);
            for (int k = 0; k < 9; k++) Fx.Smoke(root, at, new Color(0.9f, 0.98f, 0.97f, 0.7f), 0.7f, 3.4f, 1.1f, Vector3.up * Random.Range(1f, 6f) + Random.insideUnitSphere * 1.6f, 1.6f);
            audio.Splash(who);
        }

        public void DrawHud(WireState s) { if (started) hud.Draw(s); }
    }
}
