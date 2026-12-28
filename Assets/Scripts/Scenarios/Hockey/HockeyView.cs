using Hockey.Sim;
using UnityEngine;

namespace Hockey
{
    /// <summary>
    /// Everything on screen but the HUD, drawn from a Runner. The arcade, the table and all that moves on it are models from
    /// Blender (see HockeyLook); sparks, trails and the show the lights put on are added here.
    /// </summary>
    public sealed class HockeyView
    {
        const int Pools = 14, Marks = 6, Trail = 26, Bumpers = 6;
        const float TrailTime = 0.22f;
        static readonly int goals = Shader.PropertyToID("_HockeyGoals"), pools = Shader.PropertyToID("_HockeyPools"), poolColors = Shader.PropertyToID("_HockeyPoolColors"),
            marks = Shader.PropertyToID("_HockeyMarks"), markColor = Shader.PropertyToID("_HockeyMarkColor"), warp = Shader.PropertyToID("_HockeyWarp"),
            wave = Shader.PropertyToID("_HockeyWave"), waveColor = Shader.PropertyToID("_HockeyWaveColor");
        static readonly Color[] PortalColors = { new Color(1f, 0.42f, 0.05f), new Color(0.1f, 0.9f, 0.75f) };

        public readonly Camera Cam;
        public readonly HockeyBoard Board = new HockeyBoard();
        readonly HockeyFx fx;
        readonly PostFx post;
        /// <summary>Whose end it's seen from; -1: from the side, for two at one screen.</summary>
        readonly int viewer;
        readonly float yaw;

        readonly HockeyModel[] pucks = new HockeyModel[Rink.Pucks], mallets = new HockeyModel[2], frosts = new HockeyModel[2], shields = new HockeyModel[2],
            gates = new HockeyModel[4], posts = new HockeyModel[4], bumpers = new HockeyModel[Bumpers], portals = new HockeyModel[2], tokens = new HockeyModel[7];
        readonly HockeyModel hole, mill;

        struct Path { public Vector2 At; public float Age; public bool Break; }
        readonly Path[][] paths = new Path[Rink.Pucks][];
        readonly float[] turn = new float[Rink.Pucks], spin = new float[Rink.Pucks], seen = new float[Rink.Pucks], punch = new float[Bumpers], portalPunch = new float[2],
            tokenAge = new float[Rink.Tokens], flash = new float[2], sparks = new float[Rink.Pucks], shieldUp = new float[2];
        readonly Vector4[] poolAt = new Vector4[Pools], poolColor = new Vector4[Pools], markAt = new Vector4[Marks];
        int poolsUsed;

        float time, intro, room = 1f, lamps = 1f, strobe, strobeFor, waveLeft, waveAge, warning, kick, won, party;
        int strobeOf;
        Vector2 waveFrom;
        Color waveTint, strobeTint;
        Vector3 lean;

        public HockeyView(Transform root, int viewer)
        {
            this.viewer = viewer;
            yaw = viewer == 0 ? 0f : viewer == 1 ? 180f : -90f;
            HockeyLook.Prepare();
            Make.Atmosphere(new Color(0.1f, 0.08f, 0.14f), new Color(0.08f, 0.07f, 0.12f), new Color(0.05f, 0.04f, 0.08f), Color.black, 0f);

            HockeyLook.Add("Arcade", root, true);
            HockeyLook.Add("Ice", root);
            HockeyModel New(string name) { var m = HockeyLook.Add(name, root); m.Shown = false; return m; }
            for (int i = 0; i < 4; i++) { gates[i] = HockeyLook.Add("Gate", root); posts[i] = HockeyLook.Add("Post", root); }
            for (int i = 0; i < 2; i++)
            {
                mallets[i] = HockeyLook.Add("Mallet", root);
                frosts[i] = New("Frost"); shields[i] = New("Shield"); portals[i] = New("Portal");
            }
            for (int i = 0; i < Rink.Pucks; i++) { pucks[i] = New("Puck"); paths[i] = new Path[Trail]; }
            for (int i = 0; i < Bumpers; i++) bumpers[i] = New("Bumper");
            foreach (var p in Rules.Powers) tokens[(int)p] = New("Token" + p);
            hole = New("Hole"); mill = New("Mill");
            fx = new HockeyFx(root);

            Cam = Make.Cam(root, "Camera", new Color(0.008f, 0.006f, 0.014f));
            Cam.nearClipPlane = 0.15f; Cam.farClipPlane = 14f;
            post = Cam.GetComponent<PostFx>();
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            post.Set(linear ? 0.6f : 0.4f, linear ? 0.9f : 0.95f, 0.3f, 1.08f, 0.3f);
        }

        public void Destroy() { fx.Destroy(); Board.Destroy(); }

        // ---------------------------------------------------------------- where the mouse points

        /// <summary>The spot on the ice under a point of the screen, given in screen heights from its middle (see Controls.Pointer).</summary>
        public Vector2 OnIce(Vector2 pointer)
        {
            // From where the camera belongs, not where a shake has put it.
            Pose(1f, out var eye, out var aim, out float fov);
            var way = aim * new Vector3(pointer.x, pointer.y, 0.5f / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad));
            float t = way.y < -0.01f ? (eye.y - 0.03f) / -way.y : 100f;
            return new Vector2(eye.x + way.x * t, eye.z + way.z * t);
        }

        void Pose(float t, out Vector3 eye, out Quaternion aim, out float fov)
        {
            Vector3 at, to;
            if (viewer < 0) { at = new Vector3(2.40f, 2.01f, 0f); to = new Vector3(-0.03f, 0f, 0f); fov = 48f; }
            else { float s = viewer == 0 ? 1f : -1f; at = new Vector3(0f, 1.69f, -2.34f * s); to = new Vector3(0f, 0f, -0.31f * s); fov = 52f; }
            // A narrow window still has to show the whole table.
            float shape = Cam.aspect, needs = viewer < 0 ? 1.7f : 1.25f;
            if (shape < needs) fov = 2f * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * needs / Mathf.Max(0.3f, shape));
            if (t < 1f)
            {
                // Before the round it drifts round the table.
                float a = (yaw + 180f - 62f + 14f * Mathf.Sin(time * 0.21f)) * Mathf.Deg2Rad;
                var start = new Vector3(Mathf.Sin(a) * 2.38f, 0.90f, Mathf.Cos(a) * 2.84f);
                float k = Mathf.SmoothStep(0f, 1f, t);
                at = Vector3.Lerp(start, at, k) + Vector3.up * (0.25f * Mathf.Sin(k * Mathf.PI));
                to = Vector3.Lerp(new Vector3(0f, 0.12f, 0f), to, k);
                fov = Mathf.Lerp(42f, fov, k);
            }
            eye = at;
            aim = Quaternion.LookRotation(to - at);
        }

        // ---------------------------------------------------------------- one frame

        /// <summary>live: the round is about to begin or has. beat: 0..1, how hard the music hits right now.</summary>
        public void Update(Runner run, bool live, float beat, float dt)
        {
            time += dt;
            var rink = run.Rink;
            intro = Mathf.MoveTowards(intro, live ? 1f : 0f, dt / 1.6f);
            poolsUsed = 0;
            fx.Begin(Cam.transform);
            foreach (var e in run.Happened) React(run, e);
            Goals(rink, dt);
            Mallets(run, dt);
            Pucks(run, dt);
            Tokens(rink, dt);
            Twists(run, dt);
            Party(rink, dt);
            Lights(rink, beat, dt);
            fx.End(dt);
            Board.Update(run, live, dt);
            Camera(run, dt);
        }

        static Vector3 On(Vector2 p, float y = 0f) => new Vector3(p.x, y, p.y);
        static float Side(int player) => player == 0 ? -1f : 1f;

        /// <summary>Light on the ice, and with shade > 0 the dark right under what throws it.</summary>
        void Pool(Vector2 at, Color c, float strength, float wide, float shade = 0f)
        {
            if (poolsUsed >= Pools) return;
            poolAt[poolsUsed] = new Vector4(at.x, at.y, wide, shade);
            poolColor[poolsUsed++] = HockeyLook.Linear(c, strength);
        }

        // ---------------------------------------------------------------- things on the table

        void Goals(Rink rink, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                float z = Rules.HalfLength * Side(p), left = rink.Mid[p] - rink.Gap, right = rink.Mid[p] + rink.Gap, around = p == 0 ? 0f : 180f;
                for (int s = 0; s < 2; s++)
                {
                    float from = s == 0 ? -Rules.GateReach : right, to = s == 0 ? left : Rules.GateReach;
                    var g = gates[p * 2 + s];
                    // The piece runs against its own x, which at the far end points the other way.
                    g.Put(new Vector2(p == 0 ? to : from, z), 0f, around);
                    g.Root.localScale = new Vector3(Mathf.Max(0.001f, to - from), 1f, 1f);
                    posts[p * 2 + s].Put(new Vector2(s == 0 ? left : right, z), 0f, around);
                    g.Tint(EndColor(p), 1.15f * Feed(p));
                    posts[p * 2 + s].Tint(EndColor(p), 1.5f * Feed(p));
                }
                ref var m = ref rink.Mallet[p];
                shieldUp[p] = Mathf.MoveTowards(shieldUp[p], m.Shield > 0f ? 1f : 0f, dt * 5f);
                var shield = shields[p];
                shield.Shown = shieldUp[p] > 0f;
                if (shield.Shown)
                {
                    bool ending = m.Shield > 0f && m.Shield < 3f;
                    float strength = 0.5f + 0.12f * Mathf.Sin(time * 11f) - (ending && Mathf.Repeat(m.Shield, 0.4f) < 0.15f ? 0.4f : 0f);
                    shield.Put(new Vector2(rink.Mid[p], z), -0.05f * (1f - shieldUp[p]));
                    shield.Root.localScale = new Vector3(rink.Gap * 2f - 0.02f, 1f, 1f);
                    shield.Tint(HockeyLook.Of(Power.Shield), strength);
                    for (int i = 0; i < 3; i++) fx.Beam(On(new Vector2(rink.Mid[p] + (i - 1) * rink.Gap * 0.6f, z)), rink.Gap * 0.42f, 0.16f, HockeyFx.Bright(HockeyLook.Of(Power.Shield), 0.35f * strength * shieldUp[p]));
                }
            }
        }

        void Mallets(Runner run, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                ref var m = ref run.Rink.Mallet[p];
                var at = run.MalletAt(p);
                float size = m.Radius / Rules.MalletRadius;
                flash[p] = Mathf.MoveTowards(flash[p], 0f, dt * 5f);
                var own = HockeyLook.End(p);
                bool frozen = m.Frozen > 0f, armed = m.Hold != Power.None, hot = m.Fire > 0f;
                float pulse = armed ? 0.5f + 0.5f * Mathf.Sin(time * 9f) : 0f;
                var body = Color.Lerp(own, new Color(1f, 1f, 1f), 0.06f);
                if (frozen) body = Color.Lerp(body, new Color(0.7f, 0.9f, 1f), 0.65f);
                var model = mallets[p];
                float shiver = m.Stun > 0f ? 0.006f * Mathf.Sin(time * 90f) : 0f;
                model.Put(at + new Vector2(shiver, 0f));
                model.Root.localScale = new Vector3(size, 1f + (size - 1f) * 0.45f, size);
                model.Tint(body, 0.9f + 0.9f * pulse + 2.5f * flash[p], hot ? HockeyFx.Bright(HockeyLook.Of(Power.Fire), 0.16f + 0.05f * Mathf.Sin(time * 31f)) : HockeyFx.Bright(own, 0.25f * flash[p]));
                Pool(at, hot ? HockeyLook.Of(Power.Fire) : own, 0.34f + 0.3f * pulse + 0.8f * flash[p] + (hot ? 0.7f : 0f), 0.15f * size, m.Radius);

                var frost = frosts[p];
                frost.Shown = frozen;
                if (frozen)
                {
                    frost.Put(at, 0f, p * 40f);
                    float grow = Mathf.Min(1f, (Rules.FreezeTime - m.Frozen) * 9f);
                    frost.Root.localScale = new Vector3(size, 1f, size) * Mathf.Lerp(0.4f, 1f, grow);
                    if (Random.value < dt * 14f) fx.Glow(On(at + Random.insideUnitCircle * 0.1f, 0.05f), new Vector3(0f, 0.12f, 0f), new Color(0.7f, 0.92f, 1f, 0.3f), 0.02f, 0.05f, 0.7f);
                }
                if (armed)
                {
                    // What's held goes round and round the mallet, for both to see.
                    var c = HockeyLook.Of(m.Hold);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = time * 4.2f + i * Mathf.PI * 2f / 3f;
                        fx.Dot(On(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (m.Radius + 0.028f), 0.03f + 0.012f * Mathf.Sin(time * 6f + i)), 0.034f, HockeyFx.Bright(c, 1.1f));
                    }
                }
                if (hot && Random.value < dt * 70f)
                    fx.Glow(On(at + Random.insideUnitCircle.normalized * m.Radius, 0.03f), new Vector3(Random.Range(-0.1f, 0.1f), Random.Range(0.25f, 0.6f), Random.Range(-0.1f, 0.1f)), new Color(1f, 0.45f, 0.1f, 0.8f), 0.045f, 0.01f, 0.38f, 0.5f);
            }
        }

        Color PuckColor(in Puck p) => p.Fire > 0f ? HockeyLook.Of(Power.Fire) : p.Last < 0 ? new Color(0.85f, 0.95f, 1f) : HockeyLook.End(p.Last);

        void Pucks(Runner run, float dt)
        {
            var rink = run.Rink;
            for (int i = 0; i < Rink.Pucks; i++)
            {
                ref var p = ref rink.Puck[i];
                var model = pucks[i];
                bool inside = p.Held > 0f, ghost = rink.Ghost > 0f;
                seen[i] = Mathf.MoveTowards(seen[i], 0f, dt * 3.2f);
                model.Shown = p.On && !inside && (!ghost || seen[i] > 0.35f);
                if (!p.On) { Forget(i); continue; }
                var at = run.PuckAt(i);
                spin[i] *= Mathf.Exp(-0.5f * dt);
                turn[i] += spin[i] * dt;
                float up = 0f;
                if (rink.Phase == Phase.Drop)
                {
                    up = Mathf.Max(0f, rink.PhaseTime - 0.12f) * 0.9f;
                    fx.Flat(On(at, 0.002f), Rules.PuckRadius * 1.4f + up * 0.25f, HockeyFx.Shape.Ring, new Color(1f, 1f, 1f, 0.5f), 0.07f);
                }
                if (rink.Now == Twist.Hole && !inside && p.Safe <= 0f)
                {
                    // It leans in, and goes down.
                    float far = at.magnitude;
                    up -= 0.03f * Mathf.Clamp01(1f - far / 0.12f);
                }
                model.Put(at, up, turn[i]);
                var c = PuckColor(p);
                float speed = p.Vel.magnitude, fast = Mathf.Clamp01(speed / 5f);
                bool fire = p.Fire > 0f;
                model.Tint(c, 1.6f + 1.6f * fast + 2f * seen[i], fire ? HockeyFx.Bright(HockeyLook.Of(Power.Fire), 0.7f) : default);
                float show = ghost ? Mathf.Clamp01(seen[i] * 1.6f) : 1f;
                if (inside) { Forget(i); fx.Dot(On(Vector2.zero, 0.02f), 0.09f * (1f + 0.3f * Mathf.Sin(time * 40f)), HockeyFx.Bright(HockeyLook.Of(Twist.Hole), 1.5f)); continue; }
                if (up < 0.1f) Pool(at, c, (0.3f + 0.5f * fast + (fire ? 1.4f : 0f)) * show, Rules.PuckRadius * (fire ? 4.4f : 2.4f), ghost && seen[i] <= 0.35f ? 0f : Rules.PuckRadius);
                if (ghost)
                {
                    // Not quite gone: a breath of violet for those who look closely.
                    float hint = 0.05f + 0.05f * Mathf.Sin(time * 5f + i);
                    fx.Flat(On(at, 0.012f), Rules.PuckRadius * 1.16f, HockeyFx.Shape.Ring, new Color(0.75f, 0.55f, 1f, hint + seen[i] * 0.6f), 0.09f);
                }
                Remember(i, at, dt);
                Tail(i, c, show * Mathf.Clamp01((speed - 0.5f) / 3f), fire);
                if (fire)
                {
                    sparks[i] += dt * 130f;
                    for (; sparks[i] > 1f; sparks[i] -= 1f)
                        fx.Glow(On(at + Random.insideUnitCircle * 0.04f, 0.015f), On(-p.Vel * 0.12f) + Random.insideUnitSphere * 0.35f + Vector3.up * 0.3f, new Color(1f, Random.Range(0.25f, 0.6f), 0.08f, 0.9f), Random.Range(0.035f, 0.075f), 0.01f, Random.Range(0.18f, 0.42f), 2f);
                    fx.Dot(On(at, 0.025f), Rules.PuckRadius * 3.2f, HockeyFx.Bright(new Color(1f, 0.5f, 0.12f), 1.6f));
                }
            }
        }

        void Forget(int i) { for (int k = 0; k < Trail; k++) paths[i][k].Age = 9f; }

        void Remember(int i, Vector2 at, float dt)
        {
            var path = paths[i];
            for (int k = 0; k < Trail; k++) path[k].Age += dt;
            if (path[0].Age < 1f && (path[0].At - at).sqrMagnitude < 0.0002f && path[0].Age < 0.03f) return;
            bool jumped = path[0].Age > 1f || (path[0].At - at).sqrMagnitude > 0.09f;
            for (int k = Trail - 1; k > 0; k--) path[k] = path[k - 1];
            path[0] = new Path { At = at, Break = jumped };
        }

        void Tail(int i, Color c, float strength, bool fire)
        {
            if (strength <= 0.01f) return;
            var path = paths[i];
            float life = fire ? TrailTime * 1.5f : TrailTime;
            for (int k = 0; k < Trail - 1; k++)
            {
                if (path[k].Break || path[k + 1].Age > life) break;
                Vector2 a = path[k].At, b = path[k + 1].At, d = a - b;
                if (d.sqrMagnitude < 1e-8f) continue;
                Vector2 Across(int n)
                {
                    var from = path[Mathf.Min(n + 1, Trail - 1)].Break && n > k ? path[n].At : path[Mathf.Min(n + 1, Trail - 1)].At;
                    var way = (n > 0 ? path[n - 1].At : path[n].At) - from;
                    if (way.sqrMagnitude < 1e-8f) way = d;
                    return new Vector2(-way.y, way.x).normalized;
                }
                float ta = 1f - path[k].Age / life, tb = 1f - path[k + 1].Age / life, wide = Rules.PuckRadius * (fire ? 1.5f : 0.92f);
                Color Shade(float t) { var s = HockeyFx.Bright(c, fire ? 2.4f : 1.5f); s.a = strength * t * t * 0.75f; return s; }
                fx.Ribbon(On(a, 0.006f), On(b, 0.006f), On(Across(k) * wide * (0.35f + 0.65f * ta)), On(Across(k + 1) * wide * (0.35f + 0.65f * tb)), Shade(ta), Shade(tb));
            }
        }

        void Tokens(Rink rink, float dt)
        {
            foreach (var p in Rules.Powers) if (rink.Token[0].Kind != p && rink.Token[1].Kind != p) tokens[(int)p].Shown = false;
            for (int i = 0; i < Rink.Tokens; i++)
            {
                ref var k = ref rink.Token[i];
                if (k.Kind == Power.None) { tokenAge[i] = 0f; continue; }
                tokenAge[i] += dt;
                var model = tokens[(int)k.Kind];
                var c = HockeyLook.Of(k.Kind);
                bool blink = k.Life < 3f && Mathf.Repeat(k.Life, 0.36f) < 0.13f;
                model.Shown = !blink;
                float grow = Mathf.Min(1f, tokenAge[i] * 4f), size = 1.12f * (grow + 0.35f * Mathf.Sin(grow * Mathf.PI));
                model.Put(k.At, 0.062f + 0.012f * Mathf.Sin(time * 3f + i * 2f));
                // Leaning towards whoever looks, with the sign the right way up.
                model.Root.localRotation = Quaternion.Euler(0f, yaw + 16f * Mathf.Sin(time * 2.1f + i), 0f) * Quaternion.Euler(-48f, 0f, 0f) * Quaternion.Euler(0f, 180f, 0f);
                model.Root.localScale = Vector3.one * size;
                model.Tint(c, 0.62f + 0.2f * Mathf.Sin(time * 5f), HockeyFx.Bright(c, 0.05f));
                Pool(k.At, c, 0.3f + 0.1f * Mathf.Sin(time * 5f), 0.10f, 0.035f);
                fx.Flat(On(k.At, 0.003f), 0.075f, HockeyFx.Shape.Ring, new Color(c.r, c.g, c.b, 0.4f), 0.06f);
                fx.Beam(On(k.At), 0.05f, 0.2f, new Color(c.r, c.g, c.b, 0.10f));
            }
        }

        void Twists(Runner run, float dt)
        {
            var rink = run.Rink;
            float rise = rink.Rise, spring = rise + 0.22f * Mathf.Sin(Mathf.Clamp01(rise) * Mathf.PI);
            var spots = Rules.BumperSpots[rink.Layout];
            for (int i = 0; i < Bumpers; i++)
            {
                var b = bumpers[i];
                b.Shown = rink.Now == Twist.Bumpers && i < spots.Length && rise > 0f;
                punch[i] = Mathf.MoveTowards(punch[i], 0f, dt * 6f);
                if (!b.Shown) continue;
                b.Put(spots[i], -0.09f * (1f - spring) - 0.008f * punch[i], i * 23f);
                float s = 1f + 0.10f * punch[i];
                b.Root.localScale = new Vector3(s, 1f, s);
                var c = HockeyLook.Of(Twist.Bumpers);
                b.Tint(c, 0.55f + 0.2f * Mathf.Sin(time * 4f + i * 1.7f) + 1.2f * punch[i], HockeyFx.Bright(c, 0.3f * punch[i]));
                Pool(spots[i], c, (0.22f + 0.7f * punch[i]) * rise, 0.13f, 0.062f * rise);
            }
            for (int e = 0; e < 2; e++)
            {
                var q = portals[e];
                q.Shown = rink.Now == Twist.Portals && rise > 0f;
                portalPunch[e] = Mathf.MoveTowards(portalPunch[e], 0f, dt * 3.5f);
                if (!q.Shown) continue;
                var at = rink.PortalAt(e);
                q.Put(at, 0f, time * 30f);
                q.Root.localScale = Vector3.one * Mathf.Max(0.05f, spring) * (1f + 0.12f * portalPunch[e]);
                q.Tint(PortalColors[e], 0.65f + 0.15f * Mathf.Sin(time * 6f + e * 3f) + 1.2f * portalPunch[e], default, rise);
                Pool(at, PortalColors[e], (0.35f + 0.6f * portalPunch[e]) * rise, 0.17f);
                fx.Beam(On(at), 0.075f, 0.16f + 0.5f * portalPunch[e], HockeyFx.Bright(new Color(PortalColors[e].r, PortalColors[e].g, PortalColors[e].b, 0.4f * rise), 1f + portalPunch[e]));
            }
            hole.Shown = rink.Now == Twist.Hole && rise > 0f;
            if (hole.Shown)
            {
                hole.Put(Vector2.zero);
                hole.Root.localScale = Vector3.one * Mathf.Max(0.05f, spring);
                hole.Tint(HockeyLook.Of(Twist.Hole), 1.2f + 0.3f * Mathf.Sin(time * 5f), default, rise);
                Pool(Vector2.zero, HockeyLook.Of(Twist.Hole), 0.5f * rise, 0.34f);
                if (Random.value < dt * 40f * rise)
                {
                    // Dust, drawn in along a curve.
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    fx.Glow(out_ * 0.5f + Vector3.up * Random.Range(0.01f, 0.08f), -out_ * 0.75f + new Vector3(-out_.z, 0f, out_.x) * 0.5f, new Color(0.75f, 0.5f, 1f, 0.6f), 0.018f, 0.006f, 0.5f, 0f);
                }
            }
            mill.Shown = rink.Now == Twist.Mill && rise > 0f;
            if (mill.Shown)
            {
                mill.Put(Vector2.zero, -0.07f * (1f - spring), -rink.MillAngle * Mathf.Rad2Deg);
                mill.Tint(HockeyLook.Of(Twist.Mill), 1.3f);
                Pool(Vector2.zero, HockeyLook.Of(Twist.Mill), 0.4f * rise, 0.32f, 0.05f);
            }

            // Where something is about to come up.
            warning = Mathf.MoveTowards(warning, rink.Next != Twist.None ? 1f : 0f, dt * 4f);
            float on = warning * (0.65f + 0.35f * Mathf.Sin(time * 13f));
            for (int i = 0; i < Marks; i++) markAt[i] = Vector4.zero;
            switch (rink.Next)
            {
                case Twist.Bumpers: for (int i = 0; i < spots.Length; i++) markAt[i] = new Vector4(spots[i].x, spots[i].y, Rules.BumperRadius, on); break;
                case Twist.Portals: for (int e = 0; e < 2; e++) { var at = rink.PortalAt(e); markAt[e] = new Vector4(at.x, at.y, Rules.PortalRadius, on); } break;
                case Twist.Hole: markAt[0] = new Vector4(0f, 0f, Rules.HoleRadius, on); break;
                case Twist.Mill: markAt[0] = new Vector4(0f, 0f, Rules.MillReach, on); break;
            }
            Shader.SetGlobalVectorArray(marks, markAt);
            if (rink.Next != Twist.None) Shader.SetGlobalVector(markColor, HockeyLook.Of(rink.Next));
            Shader.SetGlobalVector(warp, new Vector4(rink.Now == Twist.Hole ? rise : 0f, 0f, 0f, 0f));
            bool mouths = rink.Next == Twist.Slide || rink.Next == Twist.Wide;
            Shader.SetGlobalVector(goals, new Vector4(rink.Mid[0], rink.Mid[1], rink.Gap, 1f + (mouths ? 2.5f * on : 0f) + (rink.Golden ? 0.8f : 0f)));
        }

        // ---------------------------------------------------------------- lights

        Color EndColor(int p) => strobe > 0f ? strobeTint : HockeyLook.End(p);

        float Feed(int p)
        {
            float f = 1f + pulse;
            if (strobe > 0f) f = (Mathf.Repeat(strobeFor * 9f, 1f) < 0.55f ? 2.6f : 0.25f) * (strobeOf < 0 || strobeOf == p ? 1f : 0.7f);
            return f;
        }
        float pulse;

        void Lights(Rink rink, float beat, float dt)
        {
            strobe -= dt; strobeFor += dt;
            float roomTo = 1f, lampsTo = 1f;
            if (rink.Next != Twist.None) { roomTo = 0.4f; lampsTo = 0.55f; }
            if (rink.Now == Twist.Hole) { roomTo = 0.3f; lampsTo = 0.35f; }
            if (rink.Ghost > 0f) lampsTo *= 0.6f;
            if (rink.Golden) { roomTo = 0.45f; lampsTo = 0.8f; }
            if (strobe > 0f) { roomTo = 0.5f; lampsTo = 0.6f; }
            room = Mathf.Lerp(room, roomTo, 1f - Mathf.Exp(-5f * dt));
            lamps = Mathf.Lerp(lamps, lampsTo, 1f - Mathf.Exp(-7f * dt));
            bool rush = rink.Phase == Phase.Play && !rink.Golden && rink.Clock < 10f;
            pulse = 0.35f * beat + (rush ? 0.8f * Mathf.Pow(Mathf.Repeat(rink.Clock, 1f), 3f) : 0f) + (rink.Golden ? 0.3f + 0.3f * Mathf.Sin(time * 6f) : 0f);
            HockeyLook.Shine(room, Feed(0), Feed(1), lamps, EndColor(0), EndColor(1));

            for (int i = poolsUsed; i < Pools; i++) { poolAt[i] = new Vector4(0f, 0f, 0.001f, 0f); poolColor[i] = Vector4.zero; }
            Shader.SetGlobalVectorArray(pools, poolAt);
            Shader.SetGlobalVectorArray(poolColors, poolColor);
            waveLeft -= dt; waveAge += dt;
            Shader.SetGlobalVector(wave, new Vector4(waveFrom.x, waveFrom.y, waveAge * 2.6f, waveLeft > 0f ? Mathf.Clamp01(waveLeft * 1.4f) : 0f));
            Shader.SetGlobalVector(waveColor, waveTint);
        }

        void Wave(Vector2 from, Color c) { waveFrom = from; waveTint = c; waveAge = 0f; waveLeft = 1.2f; }
        void Strobe(Color c, float seconds, int of) { strobe = seconds; strobeFor = 0f; strobeTint = c; strobeOf = of; }

        // ---------------------------------------------------------------- what happens

        /// <summary>By about a quarter of so many metres.</summary>
        void Shake(float amount) => Fx.Shake(Cam, Mathf.Sqrt(amount * 0.7f));

        int Nearest(Vector2 at, Rink rink)
        {
            int best = 0;
            for (int i = 1; i < Rink.Pucks; i++) if (rink.Puck[i].On && (!rink.Puck[best].On || (rink.Puck[i].At - at).sqrMagnitude < (rink.Puck[best].At - at).sqrMagnitude)) best = i;
            return best;
        }

        void React(Runner run, Moment e)
        {
            var rink = run.Rink;
            var at = On(e.At, 0.02f);
            var own = e.Who >= 0 ? HockeyLook.End(e.Who) : Color.white;
            int near;
            switch (e.Kind)
            {
                case Happening.Rail:
                case Happening.Post:
                    seen[Nearest(e.At, rink)] = 1f;
                    var inwards = On(-new Vector2(Mathf.Abs(e.At.x) > Rules.HalfWidth - 0.05f ? Mathf.Sign(e.At.x) : 0f, Mathf.Abs(e.At.y) > Rules.HalfLength - 0.05f ? Mathf.Sign(e.At.y) : 0f));
                    fx.Sparks(at, inwards, 1f, HockeyFx.Bright(HockeyLook.End(e.At.y < 0f ? 0 : 1), 1.6f), 2 + (int)(e.What * 9f), 0.6f + e.What * 1.7f, 0.006f, 0.3f);
                    fx.Flash(at, HockeyFx.Bright(new Color(1f, 1f, 1f, 0.2f + 0.6f * e.What), 1f), 0.05f + 0.09f * e.What);
                    break;
                case Happening.Strike:
                    near = Nearest(e.At, rink);
                    seen[near] = 1f; spin[near] += Random.Range(-1200f, 1200f) * e.What;
                    flash[e.Who] = Mathf.Max(flash[e.Who], e.What);
                    fx.Ring(On(e.At, 0.004f), HockeyFx.Bright(new Color(own.r, own.g, own.b, 0.35f + 0.6f * e.What), 1.4f), 0.05f, 0.10f + 0.20f * e.What, 0.28f, 0.1f);
                    fx.Sparks(at, On(rink.Puck[near].Vel.normalized), 1.2f, HockeyFx.Bright(Color.Lerp(own, Color.white, 0.4f), 1.6f), (int)(e.What * 16f), 0.8f + e.What * 2.4f, 0.007f, 0.32f);
                    if (e.What > 0.55f) { Shake((e.What - 0.5f) * 0.05f); fx.Flash(at, new Color(1f, 1f, 1f, e.What), 0.12f); }
                    break;
                case Happening.Bumper:
                    seen[Nearest(e.At, rink)] = 1f;
                    for (int i = 0; i < Rules.BumperSpots[rink.Layout].Length; i++) if ((Rules.BumperSpots[rink.Layout][i] - e.At).sqrMagnitude < 0.001f) punch[i] = 1f;
                    fx.Ring(On(e.At, 0.005f), HockeyFx.Bright(HockeyLook.Of(Twist.Bumpers), 1.5f), 0.07f, 0.24f, 0.3f, 0.09f);
                    fx.Sparks(On(e.At, 0.05f), Vector3.zero, 0f, HockeyFx.Bright(HockeyLook.Of(Twist.Bumpers), 1.7f), 9, 1.7f, 0.007f, 0.35f);
                    Shake(0.012f);
                    break;
                case Happening.PortalIn:
                case Happening.PortalOut:
                    int which = Mathf.Clamp((int)e.What, 0, 1);
                    portalPunch[which] = 1f; seen[Nearest(e.At, rink)] = 1f;
                    fx.Ring(On(e.At, 0.005f), HockeyFx.Bright(PortalColors[which], 1.8f), e.Kind == Happening.PortalIn ? 0.2f : 0.06f, e.Kind == Happening.PortalIn ? 0.05f : 0.24f, 0.3f);
                    fx.Pillar(On(e.At), HockeyFx.Bright(PortalColors[which], 1.4f), 0.07f, 0.55f, 0.35f);
                    fx.Sparks(at, Vector3.up, 0.6f, HockeyFx.Bright(PortalColors[which], 1.7f), 12, 1.6f, 0.007f, 0.4f);
                    break;
                case Happening.HoleIn: Wave(Vector2.zero, HockeyFx.Bright(HockeyLook.Of(Twist.Hole), 0.5f)); fx.Ring(On(Vector2.zero, 0.006f), HockeyFx.Bright(HockeyLook.Of(Twist.Hole), 1.6f), 0.32f, 0.04f, 0.35f); break;
                case Happening.HoleOut:
                    fx.Pillar(Vector3.zero, HockeyFx.Bright(HockeyLook.Of(Twist.Hole), 1.6f), 0.1f, 0.9f, 0.45f);
                    fx.Ring(On(Vector2.zero, 0.006f), HockeyFx.Bright(HockeyLook.Of(Twist.Hole), 1.8f), 0.05f, 0.42f, 0.4f);
                    fx.Sparks(at, Vector3.zero, 0f, new Color(1f, 0.8f, 0.5f, 1f), 18, 2.4f, 0.008f, 0.45f);
                    Shake(0.03f);
                    break;
                case Happening.Mill:
                    seen[Nearest(e.At, rink)] = 1f;
                    fx.Sparks(at, Vector3.zero, 0f, HockeyFx.Bright(HockeyLook.Of(Twist.Mill), 1.6f), 7, 1.3f, 0.006f, 0.3f);
                    break;
                case Happening.Goal: Goal(e, own); break;
                case Happening.Dropped:
                    fx.Ring(On(e.At, 0.004f), new Color(1f, 1f, 1f, 0.8f), 0.04f, 0.26f, 0.35f, 0.07f);
                    break;
                case Happening.TokenOut:
                    var tc = HockeyLook.Of((Power)(int)e.What);
                    fx.Pillar(On(e.At), HockeyFx.Bright(tc, 1.6f), 0.06f, 1f, 0.6f);
                    fx.Ring(On(e.At, 0.004f), HockeyFx.Bright(tc, 1.5f), 0.03f, 0.2f, 0.45f);
                    break;
                case Happening.TokenGone:
                    fx.Ring(On(e.At, 0.004f), new Color(1f, 1f, 1f, 0.4f), 0.07f, 0.02f, 0.3f);
                    break;
                case Happening.Taken:
                    var pc = HockeyLook.Of((Power)(int)e.What);
                    var to = On(run.MalletAt(e.Who), 0.05f);
                    fx.Ring(On(e.At, 0.004f), HockeyFx.Bright(pc, 1.8f), 0.05f, 0.3f, 0.4f);
                    fx.Sparks(On(e.At, 0.06f), Vector3.zero, 0f, HockeyFx.Bright(pc, 1.7f), 14, 1.6f, 0.007f, 0.4f);
                    for (int i = 0; i < 12; i++)
                    {
                        // It flies over to whoever won it.
                        float life = 0.28f + i * 0.022f;
                        fx.Glow(On(e.At, 0.06f) + Random.insideUnitSphere * 0.03f, (to - On(e.At, 0.06f)) / life, HockeyFx.Bright(pc, 1.6f), 0.05f, 0.03f, life, 0f);
                    }
                    flash[e.Who] = 1f;
                    break;
                case Happening.Used: Used(run, e, own); break;
                case Happening.Blocked:
                    fx.Ring(at, HockeyFx.Bright(HockeyLook.Of(Power.Shield), 2f), 0.05f, 0.4f, 0.4f);
                    fx.Sparks(at, On(new Vector2(0f, -Side(e.Who))), 0.8f, HockeyFx.Bright(HockeyLook.Of(Power.Shield), 1.8f), 34, 2.6f, 0.009f, 0.6f);
                    Wave(e.At, HockeyFx.Bright(HockeyLook.Of(Power.Shield), 0.6f));
                    Shake(0.05f);
                    break;
                case Happening.FireShot:
                    fx.Flash(at, HockeyFx.Bright(HockeyLook.Of(Power.Fire), 1.8f), 0.34f, 0.2f);
                    fx.Ring(On(e.At, 0.006f), HockeyFx.Bright(HockeyLook.Of(Power.Fire), 2f), 0.06f, 0.42f, 0.35f);
                    fx.Sparks(at, On(rink.Puck[Nearest(e.At, rink)].Vel.normalized), 1.4f, new Color(1.7f, 0.9f, 0.25f, 1f), 30, 3.4f, 0.009f, 0.5f);
                    flash[e.Who] = 1f; Shake(0.06f); kick = 1f;
                    break;
                case Happening.FireStop:
                    fx.Flash(at, HockeyFx.Bright(HockeyLook.Of(Power.Fire), 2.4f), 0.5f, 0.25f);
                    fx.Ring(On(e.At, 0.006f), HockeyFx.Bright(HockeyLook.Of(Power.Fire), 2f), 0.06f, 0.5f, 0.4f);
                    fx.Sparks(at, Vector3.zero, 0f, new Color(1.7f, 0.9f, 0.25f, 1f), 40, 3f, 0.009f, 0.6f);
                    flash[e.Who] = 1f; Shake(0.09f);
                    break;
                case Happening.Thawed:
                    fx.Sparks(On(e.At, 0.04f), Vector3.zero, 0f, new Color(1.2f, 1.6f, 1.8f, 1f), 26, 1.8f, 0.009f, 0.55f, 7f);
                    fx.Ring(On(e.At, 0.004f), new Color(0.6f, 0.9f, 1f, 0.8f), 0.08f, 0.24f, 0.35f);
                    break;
                case Happening.Blown:
                    // The air holes blow it over.
                    for (int i = 0; i < 26; i++)
                    {
                        var from = On(e.At + new Vector2(Random.Range(-0.12f, 0.12f), Side(e.Who) * Random.Range(-0.05f, 0.15f)), 0.01f);
                        fx.Glow(from, new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.1f, 0.5f), -Side(e.Who) * Random.Range(1f, 2.6f)), new Color(0.8f, 0.95f, 1f, 0.35f), 0.02f, 0.09f, Random.Range(0.3f, 0.6f));
                    }
                    break;
                case Happening.Warn: Board.Say(Rules.Name((Twist)(int)e.What), HockeyLook.Of((Twist)(int)e.What), Rules.WarnTime + 0.6f); break;
                case Happening.TwistOn:
                    Wave(Vector2.zero, HockeyFx.Bright(HockeyLook.Of((Twist)(int)e.What), 0.7f));
                    Shake(0.03f);
                    break;
                case Happening.TwistOff: Wave(Vector2.zero, new Color(0.25f, 0.3f, 0.35f)); break;
                case Happening.Golden:
                    Board.Say("GOLDEN GOAL", new Color(1f, 0.72f, 0.15f), 2.2f);
                    Strobe(new Color(1f, 0.6f, 0.08f), 1.4f, -1);
                    Wave(Vector2.zero, new Color(1f, 0.6f, 0.1f));
                    break;
                case Happening.Won:
                    won = 0.0001f; party = 0f; strobeOf = e.Who;
                    Strobe(own, 5f, -1);
                    Board.Say(e.Who == 0 ? "RED WINS" : "BLUE WINS", own, 8f);
                    break;
            }
        }

        void Used(Runner run, Moment e, Color own)
        {
            var kind = (Power)(int)e.What;
            var c = HockeyLook.Of(kind);
            var me = run.MalletAt(e.Who);
            fx.Ring(On(me, 0.005f), HockeyFx.Bright(c, 1.9f), 0.06f, 0.42f, 0.45f);
            fx.Pillar(On(me), HockeyFx.Bright(c, 1.5f), 0.1f, 0.9f, 0.5f);
            fx.Sparks(On(me, 0.05f), Vector3.up, 0.5f, HockeyFx.Bright(c, 1.7f), 18, 1.9f, 0.007f, 0.5f);
            flash[e.Who] = 1f;
            Wave(me, HockeyFx.Bright(c, 0.35f));
            if (kind != Power.Freeze) return;
            // A bolt of cold across the table.
            var from = On(me, 0.06f);
            var hit = On(e.At, 0.05f);
            for (int i = 0; i < 26; i++) fx.Glow(Vector3.Lerp(from, hit, i / 25f) + Random.insideUnitSphere * 0.03f, Random.insideUnitSphere * 0.15f, new Color(0.9f, 1.5f, 1.9f, 0.8f), 0.05f, 0.015f, 0.25f + i * 0.012f);
            fx.Flash(hit, new Color(1f, 1.7f, 2f, 1f), 0.36f, 0.25f);
            fx.Ring(On(e.At, 0.005f), new Color(0.8f, 1.6f, 2f, 1f), 0.06f, 0.34f, 0.4f);
            Shake(0.04f);
        }

        void Goal(Moment e, Color own)
        {
            float hard = Mathf.Clamp01(e.What / 6f), end = e.At.y < 0f ? -1f : 1f;
            var at = On(e.At, 0.03f);
            var out_ = On(new Vector2(0f, -end));
            fx.Flash(at, HockeyFx.Bright(own, 2.4f), 0.6f, 0.3f);
            fx.Pillar(On(e.At), HockeyFx.Bright(own, 1.8f), 0.22f, 1.5f, 0.8f);
            fx.Ring(at, HockeyFx.Bright(own, 2f), 0.08f, 0.75f, 0.6f, 0.06f);
            fx.Sparks(at, out_, 0.9f, HockeyFx.Bright(own, 1.8f), 40, 2.4f + 2f * hard, 0.009f, 0.7f);
            fx.Confetti(at + Vector3.up * 0.06f, out_, own, 70);
            Wave(e.At, own);
            Strobe(own, 1.35f, end < 0f ? 0 : 1);
            Shake(0.06f + 0.10f * hard);
            kick = 1f;
            Board.Say("GOAL!", own, 1.3f);
            Board.Pop(e.Who);
        }

        /// <summary>After the last goal: paper from the ceiling.</summary>
        void Party(Rink rink, float dt)
        {
            if (won <= 0f) return;
            won += dt;
            party += dt * 60f;
            for (; party > 1f; party -= 1f)
                if (won < 4f) fx.Confetti(new Vector3(Random.Range(-1f, 1f), 1.9f, Random.Range(-1.3f, 1.3f)), Vector3.down * 0.5f, HockeyLook.End(Mathf.Max(0, rink.Winner)), 1);
        }

        void Camera(Runner run, float dt)
        {
            Pose(intro, out var eye, out var aim, out float fov);
            kick = Mathf.MoveTowards(kick, 0f, dt * 2.4f);
            // It leans a little with the puck, less than would throw off anyone's aim.
            var rink = run.Rink;
            var to = Vector3.zero;
            if (intro >= 1f) for (int i = 0; i < Rink.Pucks; i++) if (rink.Puck[i].On) { to = On(run.PuckAt(i)); break; }
            lean = Vector3.Lerp(lean, to, 1f - Mathf.Exp(-3f * dt));
            var look = Quaternion.Inverse(aim) * lean;
            aim *= Quaternion.Euler(-look.y * 0.5f, look.x * 0.8f, 0f);
            if (won > 0f)
            {
                // Closer to where it was lost.
                float k = Mathf.SmoothStep(0f, 1f, won / 1.6f);
                fov = Mathf.Lerp(fov, fov * 0.8f, k);
                aim = Quaternion.Slerp(aim, Quaternion.LookRotation(new Vector3(0f, 0.1f, Rules.HalfLength * 0.55f * -Side(Mathf.Max(0, rink.Winner))) - eye), k * 0.7f);
            }
            Cam.fieldOfView = fov * (1f - 0.05f * kick * kick);
            Cam.transform.localPosition = eye;
            Cam.transform.localRotation = aim;
        }
    }
}
