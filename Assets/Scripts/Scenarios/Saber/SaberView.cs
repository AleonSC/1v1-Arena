using UnityEngine;

namespace Saber
{
    /// <summary>
    /// The duel as seen and heard: the two duelists, their light, sparks, the camera and the hum of the blades.
    /// Tick follows the rules 60 times a second; Draw runs for every picture.
    /// </summary>
    public class View
    {
        public static readonly Color[] Blades = { new Color(1f, 0.1f, 0.06f), new Color(0.12f, 0.38f, 1f) };
        /// <summary>What a metre of blade throws on things around it. Deeper in colour than the blade, which looks almost white.</summary>
        static readonly Vector3[] Throws = { new Vector3(6.4f, 0.5f, 0.24f), new Vector3(0.46f, 1.95f, 6.4f) };
        static readonly Color Force = new Color(0.62f, 0.78f, 1f), Hot = new Color(1f, 0.72f, 0.36f), Fence = new Color(0.45f, 0.7f, 1f);

        /// <summary>How far the floor goes before the kerb, for sparks.</summary>
        const float Floor = 4.6f;

        struct Spark { public Vector3 At, Way; public Color Color; public float Age, Life, Size; }
        /// <summary>Things that spread and fade: 0 flare, 1 ring on the floor, 2 push, 3 pull.</summary>
        struct Wave { public int Kind; public Vector3 At, Way; public Color Color; public float Age, Life, Size, Light; }
        /// <summary>Where someone hit the floor hard: it cracks, and glows for a while.</summary>
        struct Crack { public Vector3 At; public float Age, Turn; }
        struct Scar { public Transform On; public Vector3 A, B; public float Age; }

        readonly Transform root;
        readonly Camera cam;
        readonly Glow glow;
        readonly AudioSource[] hums = new AudioSource[2];
        readonly Spark[] sparks = new Spark[360];
        readonly Wave[] waves = new Wave[24];
        readonly Scar[] scars = new Scar[2];
        readonly Crack[] cracks = new Crack[3];
        readonly float[] fence = new float[2], palm = new float[2];
        int nextSpark, nextWave, nextCrack;
        Vector3 flash;
        float flashLight, near, turned, zoom, roll, loft;
        Vector2 middle;
        bool placed;

        public readonly Duelist[] D = new Duelist[2];
        public Camera Camera => cam;

        /// <summary>What the last event was and how many seconds ago, for the words on the HUD.</summary>
        public Ev Call { get; private set; }
        public int Caller { get; private set; }
        public float Called { get; private set; } = 99f;

        public View(Transform parent)
        {
            root = new GameObject("Saber view").transform;
            root.SetParent(parent, false);
            Rig.Load(root, "Ring");
            for (int i = 0; i < 2; i++) D[i] = new Duelist(root, i);
            cam = Make.Cam(root, "Camera", new Color(0.006f, 0.007f, 0.012f));
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 1200f;
            cam.GetComponent<PostFx>().Set(0.75f, 0.72f, 0.42f, 1.06f, 0.2f);
            glow = new Glow(root);
            for (int i = 0; i < 2; i++)
            {
                var a = hums[i] = cam.gameObject.AddComponent<AudioSource>();
                a.clip = Sfx.Hum(); a.loop = true; a.playOnAwake = false; a.spatialBlend = 0f; a.volume = 0f;
                a.panStereo = i == 0 ? -0.35f : 0.35f;
            }
        }

        public void Destroy() => glow.Destroy();

        /// <summary>Forget where everyone was: another round, or a jump in time.</summary>
        public void Reset()
        {
            foreach (var d in D) d.Fresh = true;
            for (int i = 0; i < sparks.Length; i++) sparks[i].Life = 0f;
            for (int i = 0; i < waves.Length; i++) waves[i].Life = 0f;
            for (int i = 0; i < 2; i++) { scars[i].Age = 99f; fence[i] = palm[i] = 0f; }
            for (int i = 0; i < cracks.Length; i++) cracks[i].Age = 99f;
            flashLight = 0f; placed = false; Called = 99f;
        }

        // ---------------------------------------------------------------- 60 times a second

        public void Tick(Sim sim)
        {
            for (int i = 0; i < 2; i++) D[i].Tick(sim, D[1 - i]);
            for (int i = 0; i < 2; i++)
            {
                var f = sim.P[i];
                float edge = Mathf.Clamp01((f.Pos.magnitude - Sim.Ring + 0.8f) / 0.8f) * 0.16f;
                fence[i] = Mathf.Max(edge, Mathf.Lerp(fence[i], edge, 0.06f));
                scars[i].Age += 1f / 60f;
                if (f.Sweeping && f.Cutting && sim.Stop == 0) // the tip scrapes over the stone
                {
                    var tip = D[i].Past[0].High;
                    if (new Vector2(tip.x, tip.z).magnitude < Floor) Spray(new Vector3(tip.x, 0.02f, tip.z), (tip - D[i].Past[1].High) * 8f + Vector3.up * 1.2f, 7, 2.2f, 0.4f);
                }
            }
            if (sim.Locked && sim.Stop == 0)
            {
                flash = Meeting();
                flashLight = Mathf.Max(flashLight, 0.35f + 0.25f * Random.value);
                if (sim.LockT % 3 == 0) Spray(flash, Vector3.up * 0.6f, 3, 3.4f, 0.4f);
                if (sim.LockT % 14 == 1) Wave_(0, flash, default, Hot, 0.12f, 0.45f, 0.9f);
            }
        }

        /// <summary>Where the two blades are closest to each other.</summary>
        Vector3 Meeting()
        {
            Duelist.Edge a = D[0].Past[0], b = D[1].Past[0];
            Vector3 u = a.High - a.Low, v = b.High - b.Low, w = a.Low - b.Low;
            float uu = Vector3.Dot(u, u), uv = Vector3.Dot(u, v), vv = Vector3.Dot(v, v), uw = Vector3.Dot(u, w), vw = Vector3.Dot(v, w), den = uu * vv - uv * uv;
            float s = den > 1e-5f ? Mathf.Clamp01((uv * vw - vv * uw) / den) : 0.5f, t = vv > 1e-5f ? Mathf.Clamp01((uv * s + vw) / vv) : 0.5f;
            s = uu > 1e-5f ? Mathf.Clamp01((uv * t - uw) / uu) : 0.5f;
            return (a.Low + u * s + b.Low + v * t) * 0.5f;
        }

        /// <summary>Show something that happened. sound: false where the noise arrives some other way.</summary>
        public void Happen(Sim sim, Event e, bool sound = true)
        {
            var who = D[e.Who];
            var f = sim.P[e.Who];
            var away = Flat((sim.P[1].Pos - sim.P[0].Pos).normalized) * (e.Who == 0 ? -1f : 1f); // from the other one towards `who`
            void Play(Sound s, float volume = 1f, float pitch = 1f) { if (sound) Sfx.Play(s, volume, pitch); }
            void Say() { Call = e.Kind; Caller = e.Who; Called = 0f; }
            switch (e.Kind)
            {
                case Ev.Swing: Play(Sound.SaberSwing, 0.55f, e.Who == 0 ? 0.92f : 1.06f); break;
                case Ev.HeavySwing: Play(Sound.SaberHeavy, 0.75f, e.Who == 0 ? 0.92f : 1.06f); break;
                case Ev.Leap: Play(Sound.Dash, 0.6f, 0.8f); Wave_(1, Flat(f.Pos), default, Force, 0.4f, 1.3f, 0.35f); break;
                case Ev.Land: Play(Sound.Stomp, 0.5f, 0.7f); Wave_(1, Flat(f.Pos), default, Force, 0.45f, 1.9f, 0.5f); Fx.Shake(cam, 0.3f); break;
                case Ev.Dodge: Play(Sound.Dash, 0.45f, 1.1f); break;
                case Ev.Tired: Play(Sound.Empty, 0.5f, 0.7f); Say(); break;
                case Ev.Thud: Play(Sound.Stomp, 0.5f, 0.85f); Fx.Shake(cam, 0.25f); break;
                case Ev.Hit: case Ev.HeavyHit: case Ev.Trip:
                    bool heavy = e.Kind != Ev.Hit;
                    var at = Wound(e.Who, f.Cut);
                    var c = Blades[1 - e.Who];
                    Play(Sound.SaberBurn, heavy ? 0.95f : 0.7f, heavy ? 0.85f : 1.1f);
                    Spray(at, away * 2.2f + Vector3.up * 0.8f, heavy ? 34 : 18, heavy ? 5f : 3.6f, 0.6f, c);
                    Flash(at, heavy ? 1f : 0.6f);
                    Wave_(0, at, default, Color.Lerp(c, Color.white, 0.4f), 0.16f, heavy ? 0.8f : 0.5f, 1f);
                    Fx.Shake(cam, heavy ? 0.42f : 0.22f);
                    zoom = Mathf.Max(zoom, heavy ? 0.5f : 0.2f);
                    break;
                case Ev.Block: case Ev.HeavyBlock: case Ev.Parry: case Ev.Break: case Ev.Clash: case Ev.Lock:
                    bool parry = e.Kind == Ev.Parry, big = e.Kind != Ev.Block;
                    if (parry && sim.P[1 - e.Who].Forcing) { Wave_(0, who.Eyes, default, Force, 0.3f, 1.2f, 0.8f); Play(Sound.ForcePush, 0.6f, 1.4f); Say(); break; } // held off the Force
                    var x = Meeting();
                    if (e.Kind == Ev.Clash || e.Kind == Ev.Lock) x = Vector3.Lerp(x, (D[0].Torso.position + D[1].Torso.position) * 0.5f + Vector3.up * 0.5f, 0.5f);
                    D[0].Cross(x); D[1].Cross(x);
                    Play(parry ? Sound.SaberParry : Sound.SaberClash, big ? 1f : 0.75f, parry ? 1f : big ? 0.85f : 1.1f);
                    Spray(x, Vector3.up * 1.2f, parry ? 60 : big ? 46 : 26, big ? 6f : 4.4f, 0.7f);
                    Flash(x, big ? 1f : 0.7f);
                    Wave_(0, x, default, parry ? Color.white : Hot, 0.13f, big ? 0.8f : 0.55f, big ? 1.1f : 0.9f);
                    Fx.Shake(cam, big ? 0.4f : 0.2f);
                    if (big) zoom = Mathf.Max(zoom, parry ? 0.8f : 0.45f);
                    if (e.Kind != Ev.Clash && e.Kind != Ev.HeavyBlock && e.Kind != Ev.Block) Say();
                    break;
                case Ev.Strain: Play(Sound.SaberGrind, 0.6f, e.Who == 0 ? 0.92f : 1.08f); Spray(Meeting(), Vector3.up, 5, 4.2f, 0.45f); break;
                case Ev.Unlock: Play(Sound.SaberClash, 1f, 0.75f); Spray(Meeting(), Vector3.up * 1.5f, 50, 6.5f, 0.7f); Flash(Meeting(), 1.6f); Fx.Shake(cam, 0.45f); Say(); break;
                case Ev.Push:
                    var way = Flat(f.Face);
                    Play(Sound.ForcePush, 0.9f);
                    for (int i = 0; i < 3; i++) Wave_(2, Flat(f.Pos) + Vector3.up * 1.32f + way * 0.35f, way, Force, 0.38f + i * 0.09f, 5.2f, 0.75f - i * 0.17f);
                    Fx.Shake(cam, 0.25f);
                    break;
                case Ev.Pull:
                    var from = Flat(f.Face);
                    Play(Sound.ForcePull, 0.9f);
                    for (int i = 0; i < 3; i++) Wave_(3, Flat(f.Pos) + Vector3.up * 1.32f + from * 0.35f, from, Force, 0.26f + i * 0.08f, Mathf.Min(5.2f, sim.Gap + 0.4f), 0.75f - i * 0.17f);
                    Fx.Shake(cam, 0.2f);
                    break;
                case Ev.Lift: // out of the floor under the other one
                    Play(Sound.ForcePull, 0.95f, 1.2f);
                    var under = Flat(sim.P[1 - e.Who].Pos);
                    for (int i = 0; i < 3; i++) Wave_(2, under + Vector3.down * 0.3f, Vector3.up, Force, 0.42f + i * 0.1f, 3.6f, 0.75f - i * 0.17f);
                    Fx.Shake(cam, 0.2f);
                    break;
                case Ev.Slam: // down from above
                    Play(Sound.ForcePush, 1f, 0.8f);
                    var over = Flat(sim.P[1 - e.Who].Pos) + Vector3.up * 4.2f;
                    for (int i = 0; i < 3; i++) Wave_(2, over, Vector3.down, Force, 0.2f + i * 0.06f, 4f, 0.8f - i * 0.17f);
                    Fx.Shake(cam, 0.2f);
                    break;
                case Ev.Crash:
                    var spot = Flat(f.Pos - f.Face * 0.45f);
                    Play(Sound.Stomp, 1f, 0.7f); Play(Sound.Bump, 0.8f, 0.6f);
                    cracks[nextCrack++ % cracks.Length] = new Crack { At = spot, Turn = Random.value * 360f };
                    Spray(spot + Vector3.up * 0.05f, Vector3.up * 2.4f, 40, 3.4f, 0.7f, Color.Lerp(Force, Color.white, 0.3f));
                    Flash(spot + Vector3.up * 0.3f, 0.7f);
                    Wave_(1, spot, default, Force, 0.5f, 2.6f, 0.7f); Wave_(1, spot, default, Force, 0.35f, 1.5f, 0.6f);
                    Fx.Shake(cam, 0.6f);
                    zoom = Mathf.Max(zoom, 0.5f);
                    break;
                case Ev.Pushed: Wave_(0, who.Eyes + Vector3.down * 0.3f, default, Force, 0.22f, 1.1f, 0.6f); Wave_(1, Flat(f.Pos), default, Force, 0.5f, 1.8f, 0.4f); Fx.Shake(cam, 0.4f); break;
                case Ev.Wall:
                    Play(Sound.Bump, 0.9f, 0.8f); Play(Sound.SaberGrind, 0.6f, 0.7f);
                    fence[e.Who] = 1.1f;
                    Spray(Flat(f.Pos) + Vector3.up * 1.1f, -Flat(f.Pos.normalized) * 1.5f, 26, 3.6f, 0.6f, Fence);
                    Fx.Shake(cam, 0.55f);
                    break;
                case Ev.Ko: who.Lit = false; Play(Sound.SaberOff, 0.9f, e.Who == 0 ? 0.92f : 1.06f); zoom = 1f; break;
            }
        }

        static Vector3 Flat(Vector2 p) => new Vector3(p.x, 0f, p.y);

        /// <summary>Where a cut goes across the body. Leaves a line that glows for a while.</summary>
        Vector3 Wound(int i, int cut)
        {
            // Across the chest, seen from the one who was hit, along the way the blade went.
            Vector3 a, b;
            switch ((Cut)cut)
            {
                case Cut.Slash: a = new Vector3(-0.17f, 0.43f, 0.13f); b = new Vector3(0.15f, 0.12f, 0.14f); break;
                case Cut.Backhand: a = new Vector3(0.17f, 0.3f, 0.14f); b = new Vector3(-0.17f, 0.34f, 0.14f); break;
                case Cut.Spin: a = new Vector3(0.18f, 0.2f, 0.14f); b = new Vector3(-0.18f, 0.16f, 0.14f); break;
                case Cut.Lunge: a = new Vector3(0.02f, 0.36f, 0.17f); b = new Vector3(0.05f, 0.33f, 0.17f); break;
                case Cut.Sweep: a = new Vector3(-0.055f, -0.22f, 0.05f); b = new Vector3(0.055f, -0.25f, 0.05f); break; // across the shin
                default: a = new Vector3(-0.04f, 0.47f, 0.13f); b = new Vector3(0.05f, 0.05f, 0.16f); break;
            }
            var on = cut == (int)Cut.Sweep ? D[i].Shin : D[i].Torso;
            scars[i] = new Scar { On = on, A = a, B = b };
            return on.TransformPoint((a + b) * 0.5f);
        }

        // ---------------------------------------------------------------- sparks and waves

        void Flash(Vector3 at, float light) { flash = at; flashLight = Mathf.Max(flashLight, light); }

        void Wave_(int kind, Vector3 at, Vector3 way, Color c, float life, float size, float light) =>
            waves[nextWave++ % waves.Length] = new Wave { Kind = kind, At = at, Way = way, Color = c, Life = life, Size = size, Light = light };

        void Spray(Vector3 at, Vector3 way, int n, float speed, float life, Color? color = null)
        {
            for (int i = 0; i < n; i++)
            {
                var c = color ?? Color.Lerp(Hot, Random.value < 0.5f ? Blades[0] : Blades[1], Random.value * 0.35f);
                sparks[nextSpark++ % sparks.Length] = new Spark { At = at + Random.insideUnitSphere * 0.03f, Way = way + Random.onUnitSphere * speed * Mathf.Lerp(0.25f, 1f, Random.value), Color = c, Life = life * Random.Range(0.35f, 1.2f), Size = Random.Range(0.003f, 0.0065f) };
            }
        }

        void Move(float dt)
        {
            for (int i = 0; i < sparks.Length; i++)
            {
                if (sparks[i].Life <= 0f) continue;
                var s = sparks[i];
                s.Age += dt;
                if (s.Age >= s.Life) s.Life = 0f;
                s.Way.y -= 9.8f * dt;
                s.Way *= 1f / (1f + 1.6f * dt);
                s.At += s.Way * dt;
                if (s.At.y < 0.01f && s.Way.y < 0f && new Vector2(s.At.x, s.At.z).magnitude < Floor) { s.At.y = 0.01f; s.Way.y *= -0.42f; s.Way.x *= 0.7f; s.Way.z *= 0.7f; }
                sparks[i] = s;
            }
            for (int i = 0; i < waves.Length; i++) if (waves[i].Life > 0f && (waves[i].Age += dt) >= waves[i].Life) waves[i].Life = 0f;
        }

        // ---------------------------------------------------------------- every picture

        /// <summary>part: how far on from the last tick but one to the last. dt: game time since the last picture.</summary>
        public void Draw(Sim sim, float part, float dt)
        {
            foreach (var d in D) d.Draw(part);
            Move(dt);
            Called += dt;
            flashLight *= Mathf.Exp(-dt * 11f);
            if (flashLight < 0.01f) flashLight = 0f;
            Look(sim, dt);

            glow.Begin(cam.transform.position);
            for (int i = 0; i < 2; i++)
            {
                var d = D[i];
                float flicker = (0.95f + 0.05f * Mathf.Sin(Time.time * 71f + i * 2f) * Mathf.Sin(Time.time * 43f)) * (d.Power > 0.01f ? 1f : 0f);
                var c = Blades[i];
                glow.Blade(d.Low, d.High, c, flicker);
                glow.Streak(d, d.Low, d.High, part, c, Mathf.Clamp01((d.Speed - 5f) / 12f) * 0.85f);
                BladeLight.Blade(i, d.Low, d.High, Throws[i] * (flicker * d.Power));
                // Cloth where the last cut went glows and goes out.
                float heat = Mathf.Exp(-scars[i].Age * 2.2f);
                if (heat > 0.02f && scars[i].On != null)
                {
                    var t = scars[i].On;
                    glow.Spark(t.TransformPoint(scars[i].A), t.TransformPoint(scars[i].B), 0.007f, Color.Lerp(new Color(1f, 0.2f, 0.05f), Hot, heat), heat * 1.6f);
                }
                glow.Fence(sim.P[i].Pos, Sim.Ring + 0.17f, 1.5f, 0.34f, Fence, fence[i]);
                // The Force gathers in the open hand.
                var f = sim.P[i];
                palm[i] = Mathf.MoveTowards(palm[i], f.St == St.Reach || f.Forcing && f.F < Sim.PushAt ? 1f : 0f, dt * 7f);
                if (palm[i] > 0.01f)
                {
                    float beat = 1f + 0.12f * Mathf.Sin(Time.time * 23f + i);
                    glow.Ball(d.PalmAt, 0.3f * beat, Force, 0.55f * palm[i]);
                    glow.Ball(d.PalmAt, 0.12f * beat, Color.white, 0.9f * palm[i]);
                }
                hums[i].pitch = Mathf.Lerp(hums[i].pitch, (i == 0 ? 0.92f : 1.06f) * (1f + Mathf.Min(d.Speed, 24f) * 0.022f), 1f - Mathf.Exp(-dt * 24f));
                hums[i].volume = Time.timeScale > 0f ? d.Power * Sfx.Volume * (0.1f + Mathf.Min(d.Speed, 20f) * 0.012f) : 0f; // quiet while paused
                if (d.Power > 0.01f != hums[i].isPlaying) { if (d.Power > 0.01f) hums[i].Play(); else hums[i].Stop(); }
            }
            var lit = flash;
            var light = new Vector3(1.5f, 1.1f, 0.7f) * flashLight;
            foreach (var f in sim.P) // the Force lights up whoever it has thrown into the air, from below
            {
                float held = f.St == St.Lofted ? 0.75f * Mathf.Clamp01(f.High / 0.8f) : 0f;
                if (held <= flashLight) continue;
                lit = Flat(f.Pos) + Vector3.up * (f.High + 0.15f) - cam.transform.forward * 0.7f;
                light = new Vector3(Force.r, Force.g, Force.b) * held;
            }
            BladeLight.Send(lit, light, cam.transform.forward);

            foreach (var s in sparks)
            {
                if (s.Life <= 0f) continue;
                float left = 1f - s.Age / s.Life;
                glow.Spark(s.At, s.At - s.Way * 0.022f, s.Size, s.Color, 1.7f * left);
            }
            for (int i = 0; i < cracks.Length; i++)
            {
                float heat = Mathf.Exp(-cracks[i].Age * 2.4f);
                cracks[i].Age += dt;
                if (heat < 0.02f) continue;
                for (int k = 0; k < 9; k++) // jagged lines from the middle outwards
                {
                    var a = cracks[i].At + Vector3.up * 0.016f;
                    for (int n = 0; n < 4; n++)
                    {
                        float turn = cracks[i].Turn + k * 40f + 26f * Mathf.Sin(k * 7.3f + n * 2.9f), step = 0.13f + 0.1f * Mathf.Abs(Mathf.Sin(k * 3.1f + n * 5.7f));
                        var b = a + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * step;
                        glow.Spark(a, b, 0.011f * (1f - n * 0.2f), Color.Lerp(Force, Color.white, heat * 0.6f), 1.5f * heat * (1f - n * 0.2f));
                        a = b;
                    }
                }
            }
            foreach (var w in waves)
            {
                if (w.Life <= 0f) continue;
                float t = w.Age / w.Life, left = 1f - t, grown = 1f - left * left;
                if (w.Kind == 0) glow.Ball(w.At, w.Size * (0.45f + 0.55f * grown), w.Color, w.Light * left * left * 1.6f);
                else if (w.Kind == 1) glow.FloorRing(w.At, w.Size * grown, w.Color, w.Light * left);
                else if (w.Kind == 3) for (int k = 0; k < 3; k++) glow.Bow(w.At, w.Way, w.Size * (1f - t * t) + 0.3f + k * 0.17f, 34f - k * 4f, 0.16f, w.Color, w.Light * (1f - k * 0.3f) * Mathf.Clamp01(t * 7f) * Mathf.Clamp01(left * 3f)); // the same, closing in
                else for (int k = 0; k < 3; k++) glow.Bow(w.At, w.Way, w.Size * t + 0.25f - k * 0.17f, 34f - k * 4f, 0.16f, w.Color, w.Light * left * (1f - k * 0.3f) * Mathf.Clamp01(w.Size * t + 0.1f - k * 0.17f));
            }
            glow.End();
        }

        /// <summary>From the side, Player 1 on the left, as close as fits them both.</summary>
        void Look(Sim sim, float dt)
        {
            var mid = (sim.P[0].Pos + sim.P[1].Pos) * 0.5f;
            var room = Duelist.Room(sim);
            mid -= new Vector2(room.x, room.z);
            float lying = 0f; // room for whoever is on their back
            foreach (var f in sim.P) if (f.St == St.Tripped && f.F < 40) { lying = 0.6f; mid -= f.Face * 0.3f; }
            float wide = Mathf.Max(sim.Gap, 1.5f) + 2.1f + lying, tan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float far = Mathf.Max(3.9f, wide / (2f * tan * Mathf.Min(cam.aspect, 2f)));
            float high = Mathf.Max(sim.P[0].High, sim.P[1].High), swing = 0f; // back and up to follow whoever is in the air
            far += high * 0.75f;
            if (sim.Locked) { far = 3.1f; swing = 16f * Mathf.Sin(Mathf.Min(1f, sim.LockT / 60f) * Mathf.PI * 0.5f); }
            else if (sim.Over) { far = 3.9f; mid += (sim.P[sim.Winner].Pos - sim.P[1 - sim.Winner].Pos) * 0.1f; swing = -14f; }
            float angle = Mathf.Atan2(sim.Axis.y, sim.Axis.x) * Mathf.Rad2Deg;
            if (!placed) { middle = mid; near = far; turned = angle; roll = swing; zoom = loft = 0f; placed = true; }
            float soft = 1f - Mathf.Exp(-dt * 7f);
            middle = Vector2.Lerp(middle, mid, soft);
            near = Mathf.Lerp(near, far, 1f - Mathf.Exp(-dt * (far > near ? 6f : sim.Locked ? 6f : 2.4f)));
            turned = Mathf.LerpAngle(turned, angle, soft);
            roll = Mathf.Lerp(roll, swing, 1f - Mathf.Exp(-dt * 2.2f));
            zoom *= Mathf.Exp(-dt * 4.5f);
            loft = Mathf.Lerp(loft, high, soft);

            var turn = Quaternion.Euler(0f, -turned + roll, 0f);
            float back = near * (1f - 0.1f * zoom);
            var at = Flat(middle) + turn * new Vector3(0f, 1.5f + back * 0.12f + loft * 0.2f, -back);
            cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Flat(middle) + Vector3.up * (1.1f + 0.02f * back + loft * 0.5f) - at));
        }
    }
}
