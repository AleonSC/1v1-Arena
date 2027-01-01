using Cursed.Sim;
using UnityEngine;

namespace Cursed
{
    /// <summary>Everything on screen but the HUD, drawn from a CurseState.</summary>
    public sealed class CurseView
    {
        // Who can see what: their own hand (and it) only one of them, their body only the other.
        const int Own = 20, Body = 22;
        /// <summary>The hand is drawn at half size and half as far away: the same picture, and it doesn't poke into walls.</summary>
        const float Near = 0.5f;
        const float Stride = 1.75f;
        /// <summary>What a pulse shows glows in the colours of the arrows: the rival, and it.</summary>
        static readonly Vector4 RivalGlow = new Vector4(0.42f, 0.95f, 2.5f, 1f), ItGlow = new Vector4(1.7f, 0.20f, 0.14f, 1f);

        /// <summary>One player: their camera, their hand, and themselves as the other one sees them.</summary>
        public sealed class Person
        {
            public Camera Cam;
            public PlayerView View;
            internal CurseTape Tape;
            internal CurseModels.Puppet Hands, Body;
            internal float Step, Bob, Roll, Kick, LastYaw, LastPitch, Creep, Held, Lunge, Shock, Push, Arm = 1f, Spark;
            internal Vector2 Sway;
            /// <summary>Where the light of their camera falls from.</summary>
            internal Vector3 Light;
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
        float itSteps, itTime, shown, over;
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
            for (int i = 0; i < 2; i++)
            {
                var p = People[i];
                NewEye(p, i);
                p.Body = CurseModels.Puppet.Visitor(i, root);
                p.Body.Layer = Body + i;
                p.Hands = CurseModels.Puppet.Hands(i, p.Cam.transform);
                p.Hands.Layer = Own + i;
                p.Hands.Root.localScale = Vector3.one * Near;
            }
            audio = new CurseAudio(root.gameObject);
            hud = new CurseHud(this);
        }

        void NewEye(Person p, int who)
        {
            var cam = p.Cam = Make.Cam(root, "Player " + (who + 1) + "'s eyes", Mood.Air);
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 60f;
            cam.fieldOfView = 74f;
            cam.cullingMask = Mask(who);
            cam.allowMSAA = false; // it gets blurred anyway
            cam.GetComponent<PostFx>().enabled = false;
            p.Tape = cam.gameObject.AddComponent<CurseTape>();
            p.Tape.Self = who;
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
            mood.Set(s, People[0].Light, People[1].Light);
            CurseModels.Light(mood);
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

            // Low and a little ahead, so that things throw long shadows, unless there's something there.
            var off = CurseSim.Heading(b.Yaw) * 0.55f;
            float room = 1f, high = Mathf.Lerp(0.9f, 0.62f, p.Creep);
            while (room > 0.15f && !House.Sees(b.At, b.At + off * (room + 0.3f), s.Shut, high - 0.1f)) room -= 0.12f;
            p.Arm = room < p.Arm ? room : Mathf.MoveTowards(p.Arm, room, dt * 3f);
            p.Light = CurseSim.Up(b.At + off * Mathf.Max(0f, p.Arm), high);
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
            if (s.Frozen <= 0f) itTime = s.Time; // not a twitch while it's frozen
            walk.Time = itTime + over;
            walk.Steps = itSteps;
            walk.Going = Vector2.Lerp(walk.Going, going, 1f - Mathf.Exp(-8f * dt));
            walk.Trail = Vector2.Lerp(walk.Trail, going, blend);
            bool ended = s.Outcome != 0;
            if (s.Frozen <= 0f || ended) walk.Reach = ended ? 1f : Mathf.Lerp(walk.Reach, s.Pause > 0f ? 0f : Mathf.InverseLerp(5.5f, 1.8f, gap), blend);
            if (s.Frozen <= 0f || ended) walk.Scream = ended ? Mathf.SmoothStep(0f, 1f, (over - 0.05f) / 0.16f) : Mathf.Lerp(walk.Scream, 0.22f * Mathf.InverseLerp(3f, 1.2f, gap), blend);
            walk.Height = 1.45f;
            walk.Up = ended ? 0f : Mathf.Clamp(Mathf.Atan2(Rules.Eye - 2.08f, Mathf.Max(gap, 0.5f)) * Mathf.Rad2Deg, -25f, 0f);
            CurseModels.It.Set(walk);
            it.Follow();
            it.Root.localPosition = CurseSim.Up(s.It, 0f);
            it.Root.localRotation = Quaternion.Euler(0f, s.ItYaw, 0f);
            // Only its victim sees it, unless lightning strikes. A new one sees it take shape.
            shown = Mathf.MoveTowards(shown, 1f, dt * 0.9f);
            it.Haunt = new Vector4(0f, ended ? 0f : 1f - shown, ended ? 2.6f : 3.2f, 0f);
            it.Layer = ended || Mood.Bolt(s.Flash) > 0.12f ? 0 : Own + s.Holder;
            float first = s.Shows(0, s.It), second = s.Shows(1, s.It);
            it.Echo(Glow(ItGlow, Mathf.Max(first, second)), first > 0f && second > 0f ? 0 : first > 0f ? Own : Own + 1);
        }

        // ---------------------------------------------------------------- the two of them

        static Vector4 Glow(Vector4 c, float much) => new Vector4(c.x, c.y, c.z, much);

        /// <summary>A player as the other one sees them.</summary>
        void Stand(CurseState s, int i)
        {
            var p = People[i];
            var b = s.Bodies[i];
            Vector2 ahead = CurseSim.Heading(b.Yaw), right = new Vector2(ahead.y, -ahead.x);
            bool lost = s.Outcome != 0 && s.Holder == i;
            float dead = lost ? Mathf.SmoothStep(0f, 1f, (over - 0.55f) / 0.9f) : 0f;
            CurseModels.Visitors[i].Set(new Visitor.Mood
            {
                Time = s.Time, Steps = p.Step / Stride, Pitch = lost ? -14f : b.Pitch, Going = s.Outcome != 0 ? Vector2.zero : new Vector2(Vector2.Dot(b.Going, right), Vector2.Dot(b.Going, ahead)),
                Cursed = p.Creep, Held = p.Held, Lunge = p.Lunge, Shock = p.Shock * (1f - dead), Push = p.Push, Dead = dead,
            });
            p.Body.Follow();
            p.Body.Haunt = new Vector4(p.Creep * 0.8f, 0f, 0f, 0f);
            p.Body.Echo(Glow(RivalGlow, s.Shows(1 - i, b.At)), Own + 1 - i);
            p.Body.Root.localPosition = CurseSim.Up(b.At, 0f);
            p.Body.Root.localRotation = Quaternion.Euler(0f, lost ? CurseSim.Bearing(s.It - b.At) : b.Yaw, 0f);

            // Static crackles off a cursed camera, so that it's seen from across a room.
            if (s.Holder != i || s.Outcome != 0 || (p.Spark -= s.Pace * UnityEngine.Time.deltaTime) > 0f) return;
            p.Spark = 0.09f;
            Fx.Ember(root, p.Body.Root.TransformPoint(CurseModels.Visitors[i].Lamp) + Random.insideUnitSphere * 0.08f, Static(0.9f), Random.Range(0.012f, 0.03f), 0.35f, Random.insideUnitSphere * 0.5f, 0f, Body + i);
        }

        static Color Static(float a) => new Color(0.35f, 0.6f, 1f, a);

        static Vector2 Mine(int i, CurseState newest) => newest != null && i == 1 && NetSession.Instance != null ? NetSession.Instance.LookOffset : Vector2.zero;

        void Look(CurseState s, int i, float dt, CurseState newest)
        {
            var p = People[i];
            var b = s.Bodies[i];
            bool cursed = s.Holder == i;
            if (s.Outcome != 0) { if (cursed) Taken(s, p, b); else Watch(s, p, i); return; }

            var look = Mine(i, newest);
            var own = (newest ?? s).Bodies[i];
            float yaw = own.Yaw + look.x, pitch = Mathf.Clamp(own.Pitch + look.y, -80f, 80f), tall = Rules.Eye, roll = 0f, fov = 74f;
            if (b.Lunge > 0f) { fov = 86f; tall -= 0.12f; }
            else if (b.Sprint > 0.2f) fov = 84f;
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

            // The hand lags behind the eyes.
            var swing = new Vector2(Mathf.DeltaAngle(p.LastYaw, yaw), pitch - p.LastPitch) / Mathf.Max(dt, 0.004f);
            p.LastYaw = yaw; p.LastPitch = pitch;
            p.Sway = Vector2.Lerp(p.Sway, Vector2.ClampMagnitude(swing * 0.00035f, 0.06f), 1f - Mathf.Exp(-10f * dt));
            var bob = new Vector2(-p.Sway.x + Mathf.Cos(phase) * 0.014f * p.Bob, -p.Sway.y - Mathf.Abs(Mathf.Sin(phase)) * 0.016f * p.Bob);
            var hands = CurseModels.Hands[i];
            hands.Set(s.Time, bob, p.Creep, p.Held, Mathf.Max(p.Lunge, p.Push * 0.55f), p.Shock);
            p.Hands.Follow();
            p.Hands.Haunt = new Vector4(p.Creep * 0.8f, 0f, 0f, 1f);
            p.Tape.Near = p.Dread;
            p.Tape.Jolt = p.Shock;
        }

        /// <summary>The last thing they see: its face.</summary>
        void Taken(CurseState s, Person p, CurseState.Body b)
        {
            p.Hands.Shown = false;
            var from = b.At - s.It;
            var way = from.sqrMagnitude > 1e-4f ? from.normalized : CurseSim.Heading(s.ItYaw);
            float turn = Mathf.SmoothStep(0f, 1f, over / 0.13f), closer = Mathf.Lerp(0.86f, 0.66f, Mathf.Clamp01(over / 1.4f)), shake = 1.6f * Mathf.Exp(-over * 1.5f);
            var at = Vector3.Lerp(CurseSim.Up(b.At, Rules.Eye), CurseSim.Up(s.It + way * closer, 1.63f), turn);
            var look = Quaternion.LookRotation(CurseSim.Up(-way, 0.05f));
            var seen = Quaternion.Euler(-b.Pitch, b.Yaw, 0f);
            float t = over * 22f;
            var tremble = Quaternion.Euler((Mathf.PerlinNoise(t, 1f) - 0.5f) * 5f * shake, (Mathf.PerlinNoise(2f, t) - 0.5f) * 5f * shake, (Mathf.PerlinNoise(t, 7f) - 0.5f) * 16f * shake);
            p.Cam.transform.localPosition = at;
            p.Cam.transform.localRotation = Quaternion.Slerp(seen, look, turn) * tremble;
            p.Cam.fieldOfView = Mathf.Lerp(p.Cam.fieldOfView, 66f, turn);
            p.Tape.Near = 1f;
            p.Tape.Jolt = Mathf.Clamp01(shake) * 0.5f;
            p.Tape.Black = Mathf.InverseLerp(1.15f, 1.5f, over);
        }

        /// <summary>The other one gets to see it happen.</summary>
        void Watch(CurseState s, Person p, int i)
        {
            p.Hands.Shown = false;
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
            p.Tape.Near = p.Tape.Jolt = 0f;
            p.Tape.Self = -1;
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
                        Fx.Ember(root, start, Static(1f), Random.Range(0.02f, 0.06f), Random.Range(0.5f, 1.4f), (at + Vector3.up * 1.25f - start) * 1.6f + Random.insideUnitSphere * 1.1f, -0.6f);
                    }
                    break;
                case Happening.Pulse: Fx.Shake(People[n].Cam, 0.18f); break;
                case Happening.Freeze:
                    Fx.Shake(People[n].Cam, 0.35f);
                    for (int k = 0; k < 26; k++)
                        Fx.Ember(root, at + Vector3.up * Random.Range(0.2f, 2.1f) + Random.insideUnitSphere * 0.35f, Static(1f), Random.Range(0.02f, 0.05f), Random.Range(0.6f, 1.8f), Random.insideUnitSphere * 0.5f, 0.2f, Own + n);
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
