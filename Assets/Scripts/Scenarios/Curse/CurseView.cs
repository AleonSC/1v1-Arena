using Cursed.Sim;
using UnityEngine;

namespace Cursed
{
    /// <summary>Everything on screen but the HUD, drawn from a CurseState.</summary>
    public sealed class CurseView
    {
        // Who can see what: their own hands (and it) only one of them, their body only the other.
        const int Own = 20, Body = 22;
        /// <summary>The hands are drawn at half size and half as far away: the same picture, and they don't poke into walls.</summary>
        const float Near = 0.5f;
        const float Stride = 1.75f;

        /// <summary>One player: their camera, their hands, and themselves as the other one sees them.</summary>
        public sealed class Person
        {
            public Camera Cam;
            public PlayerView View;
            public PostFx Post;
            internal CurseModels.Puppet Hands, Body;
            internal Transform OwnFlame, Flame;
            internal float Step, Bob, Roll, Kick, LastYaw, LastPitch, Creep, Held, Lunge, Shock, Push, Arm = 1f, Spark;
            internal Vector2 Sway;
            /// <summary>Where the flame of their candle is.</summary>
            public Vector3 Candle;
            /// <summary>0 to 1: how close it is, for whoever is cursed.</summary>
            public float Dread;
        }

        readonly Transform root;
        public readonly Person[] People = { new Person(), new Person() };
        readonly CurseModels.Puppet it;
        readonly Transform[] leaves = new Transform[House.Doors.Length * 2];
        readonly Mood mood = new Mood();
        readonly CurseAudio audio;
        readonly CurseHud hud;

        Figure.Mood walk;
        float itSteps, shown, over;
        int heard = -1;
        Vector3 watchFrom;
        bool watching;

        /// <summary>Seconds since it ended, in real time: the game's own runs slow just then.</summary>
        public float Over => over;

        public CurseView(Transform root)
        {
            this.root = root;
            CurseModels.Prepare();
            Make.Atmosphere(Color.black, Color.black, Color.black, Color.black, 0f);

            var paint = CurseModels.Paint();
            var house = new GameObject("House").transform;
            house.SetParent(root, false);
            foreach (var room in CurseModels.Rooms) CurseModels.Add(room, house, paint);
            for (int i = 0; i < leaves.Length; i++) leaves[i] = CurseModels.Add(CurseModels.Leaf, house, paint);

            it = CurseModels.Puppet.Figure(root);
            var held = CurseModels.Paint(new Vector4(0f, 0f, 0f, 1f));
            for (int i = 0; i < 2; i++)
            {
                var p = People[i];
                NewEye(p, i);
                p.Body = CurseModels.Puppet.Visitor(i, root);
                p.Body.Layer = Body + i;
                p.Flame = CurseModels.Add(CurseModels.Flames[i], root, paint, Body + i);
                p.Hands = CurseModels.Puppet.Hands(i, p.Cam.transform);
                p.Hands.Layer = Own + i;
                p.Hands.Root.localScale = Vector3.one * Near;
                p.OwnFlame = CurseModels.Add(CurseModels.Flames[i], p.Hands.Root, held, Own + i);
            }
            audio = new CurseAudio(root.gameObject);
            hud = new CurseHud(this);
        }

        /// <summary>The same amount shows up far more in linear colour.</summary>
        static float Grain(float amount) => Linear ? amount * 0.15f : amount;
        static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;

        void NewEye(Person p, int who)
        {
            var cam = p.Cam = Make.Cam(root, "Player " + (who + 1) + "'s eyes", Color.black);
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 60f;
            cam.fieldOfView = 74f;
            cam.cullingMask = Mask(who);
            cam.depthTextureMode |= DepthTextureMode.Depth;
            p.Post = cam.GetComponent<PostFx>();
            p.Post.Set(Linear ? 0.8f : 0.5f, Linear ? 0.8f : 0.95f, 0.45f, 1f, 0.2f); // without linear light, bright things glare more
            p.Post.Occlusion = 0.4f;
            p.Post.Grain = Grain(0.6f);
            p.View = cam.gameObject.AddComponent<PlayerView>();
            p.View.Player = who;
        }

        static int Mask(int who) => ~(1 << Own + (1 - who) | 1 << Body + who);

        // ---------------------------------------------------------------- every frame

        /// <summary>newest: online, the joiner's own last update, for turning without delay (see CurseStream). Otherwise null.</summary>
        public void Update(CurseState s, float dt, CurseState newest = null)
        {
            over = s.Outcome == 0 ? 0f : over + (UnityEngine.Time.timeScale > 0f ? Mathf.Min(UnityEngine.Time.unscaledDeltaTime, 0.1f) : 0f);
            while (heard < s.MomentCount)
            {
                if (heard < 0) { heard = s.Time < 1f ? 0 : s.MomentCount; continue; }
                heard = Mathf.Max(heard, s.MomentCount - CurseSim.Kept);
                if (heard == s.MomentCount) break;
                var m = s.Moments[heard++ % CurseSim.Kept];
                React(s, m);
                audio.React(s, m);
                hud.React(s, m);
            }

            Doors(s);
            for (int i = 0; i < 2; i++) Ease(s, i, dt);
            mood.Set(s, People[0].Candle, People[1].Candle);
            CurseModels.Light(mood, s.Outcome == 0 ? 1.25f : 1.7f);
            It(s, dt);
            for (int i = 0; i < 2; i++)
            {
                Look(s, i, dt, newest);
                Stand(s, i);
            }
            audio.Update(s, this, dt);
        }

        /// <summary>Whatever takes a moment to come and go.</summary>
        void Ease(CurseState s, int i, float dt)
        {
            var p = People[i];
            var b = s.Bodies[i];
            bool cursed = s.Holder == i;
            float Go(float from, float to, float up, float down) => Mathf.MoveTowards(from, to, dt * (to > from ? up : down));
            p.Creep = Go(p.Creep, cursed ? 1f : 0f, s.Passes == 0 ? 0.8f : 0.45f, 2.2f);
            float gap = (s.Bodies[1 - i].At - b.At).magnitude;
            p.Held = Go(p.Held, cursed && s.Bodies[1 - i].Safe <= 0f ? Mathf.InverseLerp(4.5f, 2f, gap) : 0f, 4f, 4f);
            p.Lunge = Go(p.Lunge, b.Lunge > 0f ? 1f : 0f, 11f, 4f);
            p.Shock = Go(p.Shock, b.Shock > 0f || s.Outcome != 0 && cursed ? 1f : 0f, 12f, 3f);
            p.Push = Go(p.Push, b.Push > 0f ? 1f : 0f, 8f, 5f);
            p.Dread = Mathf.Lerp(p.Dread, cursed ? Mathf.InverseLerp(9f, 1.4f, s.Gap) : 0f, 1f - Mathf.Exp(-5f * dt));
            p.Step += Mathf.Min(b.Going.magnitude, 8f) * dt;

            // At arm's length, unless there's a wall there.
            Vector2 ahead = CurseSim.Heading(b.Yaw), off = ahead * 0.42f - new Vector2(ahead.y, -ahead.x) * 0.22f;
            float room = 1f;
            while (room > 0.15f && !House.Sees(b.At, b.At + off * (room + 0.3f), s.Shut)) room -= 0.12f;
            p.Arm = room < p.Arm ? room : Mathf.MoveTowards(p.Arm, room, dt * 3f);
            float bob = Mathf.Abs(Mathf.Sin(p.Step / Stride * Mathf.PI)) * 0.03f * p.Bob;
            p.Candle = CurseSim.Up(b.At + off * Mathf.Max(0f, p.Arm), 1.38f + bob - 0.12f * p.Shock);
        }

        void Doors(CurseState s)
        {
            for (int d = 0; d < House.Doors.Length; d++)
            {
                float shut = s.Shut[d];
                foreach (var b in s.Bodies) if (b.Door == d && b.Push > 0f && shut > 0.9f) shut -= 0.05f * Mathf.Abs(Mathf.Sin(s.Time * 31f)) * (0.4f + b.Push);
                for (int side = 0; side < 2; side++)
                {
                    Shade.Leaf(d, side * 2 - 1, shut, out var hinge, out var edge);
                    var way = CurseSim.Up((edge - hinge).normalized, 0f);
                    var leaf = leaves[d * 2 + side];
                    leaf.localPosition = CurseSim.Up(hinge, 0f);
                    leaf.localRotation = Quaternion.LookRotation(Vector3.Cross(way, Vector3.up), Vector3.up);
                }
            }
        }

        // ---------------------------------------------------------------- it

        void It(CurseState s, float dt)
        {
            float speed = s.ItGoing.magnitude, gap = s.Gap, blend = 1f - Mathf.Exp(-4f * dt);
            if (s.Outcome != 0) speed = 0f;
            itSteps += speed * dt / 0.95f;
            Vector2 ahead = CurseSim.Heading(s.ItYaw), right = new Vector2(ahead.y, -ahead.x);
            var going = new Vector2(Vector2.Dot(s.ItGoing, right), Vector2.Dot(s.ItGoing, ahead)) * (s.Outcome != 0 ? 0f : 1f);
            walk.Time = s.Time + over;
            walk.Steps = itSteps;
            walk.Going = Vector2.Lerp(walk.Going, going, 1f - Mathf.Exp(-8f * dt));
            walk.Trail = Vector2.Lerp(walk.Trail, going, blend);
            bool ended = s.Outcome != 0;
            walk.Reach = ended ? 1f : Mathf.Lerp(walk.Reach, s.Pause > 0f ? 0f : Mathf.InverseLerp(5.5f, 1.8f, gap), blend);
            walk.Scream = ended ? Mathf.SmoothStep(0f, 1f, (over - 0.05f) / 0.16f) : Mathf.Lerp(walk.Scream, 0.22f * Mathf.InverseLerp(3f, 1.2f, gap), blend);
            walk.Height = 1.45f;
            walk.Up = ended ? 0f : Mathf.Clamp(Mathf.Atan2(Rules.Eye - 2.08f, Mathf.Max(gap, 0.5f)) * Mathf.Rad2Deg, -25f, 0f);
            CurseModels.It.Set(walk);
            it.Follow();
            it.Root.localPosition = CurseSim.Up(s.It, 0f);
            it.Root.localRotation = Quaternion.Euler(0f, s.ItYaw, 0f);
            // Only its victim sees it, unless lightning strikes. A new one sees it take shape.
            shown = Mathf.MoveTowards(shown, 1f, dt * 0.9f);
            it.Haunt = new Vector4(0f, ended ? 0f : 1f - shown, 1f, 0f);
            it.Layer = ended || Mood.Bolt(s.Flash) > 0.12f ? 0 : Own + s.Holder;
        }

        // ---------------------------------------------------------------- the two of them

        /// <summary>A flame leans away from where it's carried. A cursed one leans towards the other player as well.</summary>
        static Quaternion Lean(CurseState s, int i)
        {
            var b = s.Bodies[i];
            var way = -b.Going * 0.07f + new Vector2(Mood.Waver(s.Time * 3f, i), Mood.Waver(s.Time * 3f, i + 4f)) * 0.07f;
            if (s.Holder == i) way += (s.Bodies[1 - i].At - b.At).normalized * 0.75f;
            return Quaternion.FromToRotation(Vector3.up, new Vector3(way.x, 1f, way.y));
        }

        /// <summary>A player as the other one sees them.</summary>
        void Stand(CurseState s, int i)
        {
            var p = People[i];
            var b = s.Bodies[i];
            Vector2 ahead = CurseSim.Heading(b.Yaw), right = new Vector2(ahead.y, -ahead.x);
            var off = p.Candle - CurseSim.Up(b.At, 0f);
            bool lost = s.Outcome != 0 && s.Holder == i;
            float dead = lost ? Mathf.SmoothStep(0f, 1f, (over - 0.55f) / 0.9f) : 0f;
            var candle = new Vector3(off.x * right.x + off.z * right.y, off.y - 0.75f * dead, off.x * ahead.x + off.z * ahead.y);
            CurseModels.Visitors[i].Set(new Visitor.Mood
            {
                Time = s.Time, Steps = p.Step / Stride, Pitch = lost ? -14f : b.Pitch, Going = s.Outcome != 0 ? Vector2.zero : new Vector2(Vector2.Dot(b.Going, right), Vector2.Dot(b.Going, ahead)),
                Cursed = p.Creep, Held = p.Held, Lunge = p.Lunge, Shock = p.Shock * (1f - dead), Push = p.Push, Dead = dead, Candle = candle,
            });
            p.Body.Follow();
            p.Body.Haunt = new Vector4(p.Creep * 0.8f, 0f, 0f, 0f);
            p.Body.Root.localPosition = CurseSim.Up(b.At, 0f);
            p.Body.Root.localRotation = Quaternion.Euler(0f, lost ? CurseSim.Bearing(s.It - b.At) : b.Yaw, 0f);
            p.Flame.localPosition = p.Body.Root.TransformPoint(candle);
            p.Flame.localRotation = Lean(s, i);
            p.Flame.localScale = Vector3.one * (dead > 0.5f ? 0f : Mathf.Clamp(mood.CandleLights[i].w, 0.25f, 1.6f));

            // Green sparks drift from a cursed candle, so that it's seen from across a room.
            if (s.Holder != i || s.Outcome != 0 || (p.Spark -= s.Pace * UnityEngine.Time.deltaTime) > 0f) return;
            p.Spark = 0.09f;
            Fx.Ember(root, p.Flame.position + Vector3.up * 0.05f + Random.insideUnitSphere * 0.03f, Ghostly(0.9f), Random.Range(0.02f, 0.045f), 0.9f, Vector3.up * 0.5f + Random.insideUnitSphere * 0.35f, 0f, Body + i);
        }

        static Color Ghostly(float a) => new Color(0.3f, 1f, 0.42f, a);

        static Vector2 Mine(int i, CurseState newest) => newest != null && i == 1 && NetSession.Instance != null ? NetSession.Instance.LookOffset : Vector2.zero;

        void Look(CurseState s, int i, float dt, CurseState newest)
        {
            var p = People[i];
            var b = s.Bodies[i];
            bool cursed = s.Holder == i;
            p.Cam.backgroundColor = new Color(mood.Air.x, mood.Air.y, mood.Air.z);
            if (s.Outcome != 0) { if (cursed) Taken(s, p, b); else Watch(s, p, i); return; }

            var look = Mine(i, newest);
            var own = (newest ?? s).Bodies[i];
            float yaw = own.Yaw + look.x, pitch = Mathf.Clamp(own.Pitch + look.y, -80f, 80f), tall = Rules.Eye, roll = 0f, fov = 74f;
            if (b.Lunge > 0f) { fov = 86f; tall -= 0.12f; }
            else if (b.Rush > 0.3f) fov = 81f;
            if (b.Miss > 0f) tall -= 0.18f * Mathf.Sin(Mathf.Clamp01(b.Miss / Rules.MissTime) * Mathf.PI);
            if (b.Shock > 0f)
            {
                roll = (Mathf.PerlinNoise(s.Time * 13f, 3f) - 0.5f) * 16f;
                pitch += (Mathf.PerlinNoise(5f, s.Time * 15f) - 0.5f) * 8f;
            }

            float speed = b.Going.magnitude;
            p.Bob = Mathf.Lerp(p.Bob, Mathf.Clamp01(speed / 5f), 1f - Mathf.Exp(-9f * dt));
            float phase = p.Step / Stride * Mathf.PI, up = Mathf.Abs(Mathf.Sin(phase)) * 0.045f * p.Bob, side = Mathf.Cos(phase) * 0.026f * p.Bob;
            float across = Vector2.Dot(b.Going, new Vector2(Mathf.Cos(yaw * Mathf.Deg2Rad), -Mathf.Sin(yaw * Mathf.Deg2Rad)));
            p.Roll = Mathf.Lerp(p.Roll, roll - across * 0.3f, 1f - Mathf.Exp(-9f * dt));
            p.Kick = Mathf.Lerp(p.Kick, 0f, 1f - Mathf.Exp(-6f * dt));
            var turn = Quaternion.Euler(-pitch + p.Kick, yaw, p.Roll + Mathf.Cos(phase) * 0.35f * p.Bob);
            p.Cam.transform.localPosition = CurseSim.Up(b.At, tall + up) + turn * new Vector3(side, 0f, 0f);
            p.Cam.transform.localRotation = turn;
            p.Cam.fieldOfView = Mathf.Lerp(p.Cam.fieldOfView, fov, 1f - Mathf.Exp(-10f * dt));

            // The hands lag behind the eyes.
            var swing = new Vector2(Mathf.DeltaAngle(p.LastYaw, yaw), pitch - p.LastPitch) / Mathf.Max(dt, 0.004f);
            p.LastYaw = yaw; p.LastPitch = pitch;
            p.Sway = Vector2.Lerp(p.Sway, Vector2.ClampMagnitude(swing * 0.00035f, 0.06f), 1f - Mathf.Exp(-10f * dt));
            var bob = new Vector2(-p.Sway.x + Mathf.Cos(phase) * 0.014f * p.Bob, -p.Sway.y - Mathf.Abs(Mathf.Sin(phase)) * 0.016f * p.Bob);
            var hands = CurseModels.Hands[i];
            hands.Set(s.Time, bob, p.Creep, p.Held, Mathf.Max(p.Lunge, p.Push * 0.55f), p.Shock);
            p.Hands.Follow();
            p.Hands.Haunt = new Vector4(p.Creep * 0.8f, 0f, 0f, 1f);
            p.OwnFlame.localPosition = hands.Wick.At;
            p.OwnFlame.rotation = Lean(s, i);
            p.OwnFlame.localScale = Vector3.one * Mathf.Clamp(mood.CandleLights[i].w, 0.25f, 1.6f);

            // Its victim's sight goes: no colour, and shapes that come apart.
            float beat = p.Dread * (0.75f + 0.25f * Mathf.Sin(s.Time * (7f + 5f * p.Dread)));
            var post = p.Post;
            post.Rush = b.Lunge > 0f ? 0.6f : b.Rush > 0f ? 0.3f * Mathf.Clamp01(b.Rush) : 0f;
            post.Fringe = 0.12f + 0.12f * p.Creep + 0.9f * beat * beat + 1.2f * p.Shock;
            post.Vignette = 0.45f + 0.12f * p.Creep + 0.25f * beat;
            post.Saturation = 1f - 0.22f * p.Creep - 0.35f * p.Dread;
            post.Dark = Color.Lerp(new Color(0.94f, 0.97f, 1.08f), new Color(0.80f, 1.08f, 0.92f), p.Creep);
            post.Light = Color.Lerp(new Color(1.03f, 1f, 0.96f), new Color(0.95f, 1.03f, 0.95f), p.Creep);
            post.Grain = Grain(0.6f + 0.5f * p.Creep + 1.2f * p.Dread);
        }

        /// <summary>The last thing they see: its face.</summary>
        void Taken(CurseState s, Person p, CurseState.Body b)
        {
            Hide(p);
            var from = b.At - s.It;
            var way = from.sqrMagnitude > 1e-4f ? from.normalized : CurseSim.Heading(s.ItYaw);
            float turn = Mathf.SmoothStep(0f, 1f, over / 0.13f), closer = Mathf.Lerp(1.02f, 0.62f, Mathf.Clamp01(over / 1.1f)), shake = 1.6f * Mathf.Exp(-over * 1.5f);
            var at = Vector3.Lerp(CurseSim.Up(b.At, Rules.Eye), CurseSim.Up(s.It + way * closer, 1.60f), turn);
            var look = Quaternion.LookRotation(CurseSim.Up(-way, 0.02f));
            var seen = Quaternion.Euler(-b.Pitch, b.Yaw, 0f);
            float t = over * 22f;
            var tremble = Quaternion.Euler((Mathf.PerlinNoise(t, 1f) - 0.5f) * 5f * shake, (Mathf.PerlinNoise(2f, t) - 0.5f) * 5f * shake, (Mathf.PerlinNoise(t, 7f) - 0.5f) * 16f * shake);
            p.Cam.transform.localPosition = at;
            p.Cam.transform.localRotation = Quaternion.Slerp(seen, look, turn) * tremble;
            p.Cam.fieldOfView = Mathf.Lerp(p.Cam.fieldOfView, 66f, turn);
            p.Post.Fringe = 0.4f + 1.4f * shake;
            p.Post.Vignette = 0.6f;
            p.Post.Rush = 0.3f * shake;
            p.Post.Grain = Grain(1.6f);
        }

        /// <summary>The other one gets to see it happen.</summary>
        void Watch(CurseState s, Person p, int i)
        {
            Hide(p);
            Vector2 victim = s.Cursed.At, way = (victim - s.It).sqrMagnitude > 1e-4f ? (victim - s.It).normalized : Vector2.up, mid = (victim + s.It) / 2f;
            if (!watching)
            {
                // From over the victim's shoulder, so that its face shows, as far back as the room allows.
                watching = true;
                float best = -1f;
                for (int k = 0; k < 24; k++)
                    for (float far = 1.5f; far < 2.9f; far += 0.35f)
                    {
                        float yaw = CurseSim.Bearing(way) + k * 15f, off = Mathf.Abs(Mathf.DeltaAngle(k * 15f, 0f));
                        var spot = mid + CurseSim.Heading(yaw) * far;
                        if (!House.Sees(mid, spot, s.Shut) || (House.Settle(spot, 0.22f, s.Shut) - spot).sqrMagnitude > 1e-4f || BehindLeaf(s, spot, victim) || BehindLeaf(s, spot, s.It)) continue;
                        float worth = far - Mathf.Abs(off - 65f) / 40f;
                        if (worth <= best && best >= -0.5f) continue;
                        best = Mathf.Max(worth, 0f);
                        watchFrom = CurseSim.Up(spot, 1.45f);
                    }
                if (best < 0f) watchFrom = CurseSim.Up(mid + new Vector2(way.y, -way.x) * 1.2f, 1.9f);
            }
            var at = CurseSim.Up(mid, 1.38f - 0.12f * Mathf.Clamp01(over / 2f));
            p.Cam.transform.localPosition = Vector3.Lerp(watchFrom, at, 0.05f * over);
            p.Cam.transform.localRotation = Quaternion.LookRotation(at - p.Cam.transform.localPosition) * Quaternion.Euler(0f, 0f, 3f * Mathf.Sin(over * 0.8f));
            p.Cam.fieldOfView = 58f;
            p.Cam.cullingMask = ~(1 << Own | 1 << Own + 1);
            p.Post.Rush = 0f; p.Post.Fringe = 0.3f; p.Post.Saturation = 0.75f; p.Post.Vignette = 0.6f; p.Post.Grain = Grain(1f);
        }

        /// <summary>Whether an open door hangs between two points.</summary>
        static bool BehindLeaf(CurseState s, Vector2 a, Vector2 b)
        {
            float Side(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
            for (int d = 0; d < House.Doors.Length; d++)
                for (int side = -1; side <= 1; side += 2)
                {
                    Shade.Leaf(d, side, s.Shut[d], out var hinge, out var edge);
                    if (Side(a, b, hinge) * Side(a, b, edge) < 0f && Side(hinge, edge, a) * Side(hinge, edge, b) < 0f) return true;
                }
            return false;
        }

        static void Hide(Person p)
        {
            p.Hands.Shown = false;
            if (p.OwnFlame.gameObject.activeSelf) p.OwnFlame.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- things that happen

        void React(CurseState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What);
            var at = CurseSim.Up(m.At, 0f);
            switch (m.Kind)
            {
                case Happening.Missed: People[n].Kick += 7f; break;
                case Happening.Lunge: People[n].Kick -= 2f; break;
                case Happening.Passed:
                    shown = 0f;
                    Fx.Shake(People[n].Cam, 0.75f);
                    Fx.Shake(People[1 - n].Cam, 0.25f);
                    // It crosses over from one to the other.
                    var from = CurseSim.Up(s.Bodies[1 - n].At, 1.25f);
                    for (int k = 0; k < 34; k++)
                    {
                        var start = Vector3.Lerp(from, at + Vector3.up * 1.25f, Random.value) + Random.insideUnitSphere * 0.22f;
                        Fx.Ember(root, start, Ghostly(1f), Random.Range(0.02f, 0.06f), Random.Range(0.5f, 1.4f), (at + Vector3.up * 1.25f - start) * 1.6f + Random.insideUnitSphere * 1.1f, -0.6f);
                    }
                    break;
                case Happening.Slam: Knock(at, 0.45f); Dust(n); break;
                case Happening.Burst: Knock(at, 0.35f); Dust(n); break;
                case Happening.Rattle: Knock(at, 0.12f); break;
                case Happening.ItStep:
                    if (s.Outcome == 0) Fx.Shake(People[s.Holder].Cam, 0.24f * Mathf.InverseLerp(5f, 1.5f, s.Gap));
                    break;
                case Happening.Caught: case Happening.Midnight: Fx.Shake(People[n].Cam, 1f); break;
            }
        }

        /// <summary>Shakes everyone near.</summary>
        void Knock(Vector3 at, float hard)
        {
            foreach (var p in People) Fx.Shake(p.Cam, hard * Mathf.InverseLerp(6f, 1f, (p.Cam.transform.position - at).magnitude));
        }

        void Dust(int door)
        {
            var d = House.Doors[door];
            var along = d.Across ? Vector3.forward : Vector3.right;
            for (int k = 0; k < 7; k++)
                Fx.Smoke(root, CurseSim.Up(d.At, Random.Range(0.05f, 2.3f)) + along * Random.Range(-0.7f, 0.7f), new Color(0.10f, 0.09f, 0.08f, 0.22f), 0.25f, 0.9f, Random.Range(0.6f, 1.3f), Random.insideUnitSphere * 0.5f + Vector3.down * 0.2f);
        }

        public void DrawHud(CurseState s) => hud.Draw(s);
    }
}
