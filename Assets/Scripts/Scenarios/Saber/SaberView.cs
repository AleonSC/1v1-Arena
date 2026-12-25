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
        static readonly Color Force = new Color(0.62f, 0.78f, 1f), Hot = new Color(1f, 0.72f, 0.36f), Gold = new Color(1f, 0.76f, 0.3f), Fence = new Color(0.45f, 0.7f, 1f);

        /// <summary>How steeply the line of light through whoever is hit goes up, in degrees, for each Cut.</summary>
        static readonly float[] Slants = { -40f, 32f, -14f, 0f, -76f, -76f, 6f, -60f };

        /// <summary>How far the floor goes before the kerb, for sparks.</summary>
        const float Floor = 4.6f;

        struct Spark { public Vector3 At, Way; public Color Color; public float Age, Life, Size; }
        /// <summary>Things that spread and fade: 0 flare, 1 ring on the floor, 2 push, 3 pull, 4 ring in the air, 5 star, 6 a cut through someone.</summary>
        struct Wave { public int Kind; public Vector3 At, Way; public Color Color; public float Age, Life, Size, Light; }
        /// <summary>Where someone hit the floor hard: it cracks, and glows for a while.</summary>
        struct Crack { public Vector3 At; public float Age, Turn; }
        struct Scar { public Transform On; public Vector3 A, B; public float Age; public Vector3 Middle => On.TransformPoint((A + B) * 0.5f); }

        readonly Transform root;
        readonly Camera cam;
        readonly Glow glow;
        /// <summary>Hard mode only: limbs and blood. And how long someone has been short of something it hasn't shown.</summary>
        Gore gore;
        readonly int[] unseen = new int[2];
        readonly AudioSource[] hums = new AudioSource[2];
        readonly Spark[] sparks = new Spark[360];
        readonly Wave[] waves = new Wave[24];
        readonly Scar[] scars = new Scar[2];
        readonly Crack[] cracks = new Crack[3];
        readonly float[] fence = new float[2], palm = new float[2], braced = new float[2], surge = new float[2];
        int nextSpark, nextWave, nextCrack;
        Vector3 flash;
        float flashLight, near, turned, zoom, roll, loft;
        readonly float[] charge = new float[2];
        /// <summary>Their health when last looked at, and what they flare up in when some of it goes.</summary>
        readonly float[] health = { Sim.Full, Sim.Full };
        readonly Color[] burn = new Color[2];
        /// <summary>The picture lurches the way a blow went.</summary>
        Vector3 kick;
        readonly PostFx fx;
        int shot = -1;
        Vector3 aim;
        /// <summary>The special move has the camera to itself.</summary>
        public bool Staged => shot >= 0;
        Vector2 middle;
        bool placed;

        public readonly Duelist[] D = new Duelist[2];
        public Camera Camera => cam;

        /// <summary>What the last event was and how many seconds ago, for the words on the HUD.</summary>
        public Ev Call { get; private set; }
        public int Caller { get; private set; }
        public float Called { get; private set; } = 99f;
        /// <summary>What came off last (see Part).</summary>
        public int Took { get; private set; }

        /// <summary>Per duelist: seconds since they last lost health, how much that was (0..1), and what the whole string of blows has cost them.</summary>
        public readonly float[] Ached = { 99f, 99f }, Sore = new float[2], Lost = new float[2];
        /// <summary>How much it still hurts: 1 right after the worst of blows, and gone within half a second.</summary>
        public float Ache(int i) => Sore[i] * Mathf.Exp(-Ached[i] * 6f);
        /// <summary>Just over their head, in the picture: 0..1 both ways, from the bottom left.</summary>
        public Vector2 Over(int i) => cam.WorldToViewportPoint(D[i].Eyes + Vector3.up * 0.28f);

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
            fx = cam.GetComponent<PostFx>();
            fx.Set(0.75f, 0.72f, 0.42f, 1.06f, 0.2f);
            glow = new Glow(root);
            for (int i = 0; i < 2; i++)
            {
                var a = hums[i] = cam.gameObject.AddComponent<AudioSource>();
                a.clip = Sfx.Hum(); a.loop = true; a.playOnAwake = false; a.spatialBlend = 0f; a.volume = 0f;
                a.panStereo = i == 0 ? -0.35f : 0.35f;
            }
        }

        public void Destroy()
        {
            gore?.Destroy();
            glow.Destroy();
        }

        /// <summary>Forget where everyone was: another round, or a jump in time.</summary>
        public void Reset(Sim sim)
        {
            foreach (var d in D) d.Fresh = true;
            for (int i = 0; i < sparks.Length; i++) sparks[i].Life = 0f;
            for (int i = 0; i < waves.Length; i++) waves[i].Life = 0f;
            for (int i = 0; i < 2; i++) { health[i] = sim.P[i].Hp; Ached[i] = 99f; Sore[i] = Lost[i] = 0f; }
            for (int i = 0; i < 2; i++) { scars[i].Age = 99f; fence[i] = palm[i] = charge[i] = braced[i] = surge[i] = 0f; }
            for (int i = 0; i < cracks.Length; i++) cracks[i].Age = 99f;
            flashLight = 0f; placed = false; Called = 99f; kick = Vector3.zero;
            if (gore == null) return;
            gore.Reset(sim);
            if (sim.Maims) return;
            gore.Destroy(); // an ordinary round after a hard one
            gore = null;
        }

        // ---------------------------------------------------------------- 60 times a second

        public void Tick(Sim sim)
        {
            if (sim.Maims && gore == null)
            {
                gore = new Gore(root, D);
                gore.Reset(sim);
            }
            for (int i = 0; i < 2; i++) D[i].Tick(sim, D[1 - i]);
            Duelist.Meet(sim, D);
            gore?.Tick(sim.Stop > 0);
            for (int i = 0; i < 2; i++)
            {
                var f = sim.P[i];
                float edge = Mathf.Clamp01((f.Pos.magnitude - Sim.Ring + 0.8f) / 0.8f) * 0.16f;
                fence[i] = Mathf.Max(edge, Mathf.Lerp(fence[i], edge, 0.06f));
                scars[i].Age += 1f / 60f;
                if (f.Bleed > 0 && sim.Stop == 0) health[i] = Mathf.Max(f.Hp, health[i] - Sim.BleedRate / 60f); // not a blow
                unseen[i] = f.Lost == D[i].Lost ? 0 : unseen[i] + 1;
                if (unseen[i] > 20 && gore != null) gore.Settle(i, f.Lost); // joined in the middle, or took back a guess
                if (scars[i].On != null && scars[i].Age < 1f && sim.Stop == 0 && sim.Tick % 3 == 0) Spray(scars[i].Middle, Vector3.up * 0.7f, 1, 0.6f, 0.6f, Hot); // embers fall out of the cut
                if (f.Sweeping && f.Cutting && sim.Stop == 0) // the tip scrapes over the stone
                {
                    var tip = D[i].Past[0].High;
                    if (new Vector2(tip.x, tip.z).magnitude < Floor) Spray(new Vector3(tip.x, 0.02f, tip.z), (tip - D[i].Past[1].High) * 8f + Vector3.up * 1.2f, 7, 2.2f, 0.4f);
                }
            }
            for (int i = 0; i < 2; i++) // blade grinds on blade for as long as a guard holds one off
            {
                Fighter f = sim.P[i], o = sim.P[1 - i];
                bool parry = f.St == St.Guard && f.F <= f.Window && o.St == St.Stagger && o.F == 0 && sim.Stop > 0;
                if (!parry && !(f.St == St.Blocked && f.F <= 3 && o.Met == 2 && (o.St == St.Attack || o.St == St.Unleash))) continue;
                var x = Meeting();
                Spray(x, Flat(o.Pos - f.Pos).normalized * 1.6f + Vector3.up * 1.4f, parry ? 5 : 4, 2.6f, 0.45f);
                Flash(x, 0.5f);
            }
            int star = sim.Star;
            if (star >= 0) // it rises all around them
            {
                float turn = Random.value * 6.283f;
                Spray(Flat(sim.P[star].Pos) + new Vector3(Mathf.Cos(turn), 0.03f, Mathf.Sin(turn)) * Random.Range(0.35f, 0.8f), Vector3.up * 3.2f, 3, 0.5f, 0.7f, Color.Lerp(Gold, Blades[star], Random.value * 0.6f));
                if (sim.P[star].F % 11 == 4) Wave_(1, Flat(sim.P[star].Pos), default, Gold, 0.4f, 1.3f, 0.6f);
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
                case Ev.Toss: Play(Sound.SaberHeavy, 0.95f, e.Who == 0 ? 1.1f : 1.24f); Play(Sound.Dash, 0.6f, 0.85f); Wave_(0, (who.Low + who.High) * 0.5f, default, Blades[e.Who], 0.16f, 0.9f, 0.5f); break;
                case Ev.Catch: Play(Sound.SaberSwing, 0.6f, e.Who == 0 ? 1.25f : 1.4f); Wave_(0, who.Low, default, Color.Lerp(Force, Blades[e.Who], 0.4f), 0.16f, 0.45f, 0.7f); break;
                case Ev.Tired: Play(Sound.Empty, 0.5f, 0.7f); Say(); break;
                case Ev.Thud: Play(Sound.Stomp, 0.5f, 0.85f); Fx.Shake(cam, 0.25f); break;
                case Ev.Hit: case Ev.HeavyHit: case Ev.Trip:
                    bool heavy = e.Kind != Ev.Hit;
                    int off = gore != null ? f.Lost & ~who.Lost : 0; // see Ev.Sever, which comes right after
                    if (gore != null) who.Draw(1f);
                    var at = off != 0 && gore.Where(e.Who, off) is Vector3 end ? end : Wound(e.Who, f.Cut);
                    if (gore != null && off == 0) gore.Gash(e.Who, Resting(e.Who, scars[e.Who].A), Resting(e.Who, scars[e.Who].B), at, scars[e.Who].On.TransformVector(scars[e.Who].B - scars[e.Who].A), away, Swing(1 - e.Who), heavy ? 1.3f : 0.9f);
                    var c = Blades[1 - e.Who];
                    Play(Sound.SaberBurn, heavy ? 1f : 0.85f, heavy ? 0.85f : 1.1f);
                    Spray(at, away * 2.2f + Vector3.up * 0.8f, heavy ? 48 : 26, heavy ? 5.6f : 4.2f, 0.6f, c);
                    Flash(at, heavy ? 1.5f : 0.95f);
                    Wave_(0, at, default, Color.Lerp(c, Color.white, 0.4f), heavy ? 0.22f : 0.18f, heavy ? 1f : 0.65f, heavy ? 1.3f : 1.1f);
                    float slant = Slants[f.Cut] * Mathf.Deg2Rad;
                    Vector3 across = cam.transform.right * Mathf.Sign(Vector3.Dot(away, cam.transform.right)); // flat in the picture: most cuts go towards the camera or away from it
                    Wave_(6, at, across * Mathf.Cos(slant) + cam.transform.up * Mathf.Sin(slant), c, heavy ? 0.28f : 0.2f, heavy ? 1.15f : 0.8f, heavy ? 1.9f : 1.5f);
                    Fx.Shake(cam, heavy ? 0.6f : 0.38f);
                    zoom = Mathf.Max(zoom, heavy ? 0.8f : 0.35f);
                    Pain(sim, e.Who, away, c, sound);
                    break;
                case Ev.Sever:
                    if (gore == null) break;
                    int part = f.Lost & ~who.Lost;
                    if (part == 0) break;
                    who.Draw(1f);
                    for (int bit = 1; bit <= part; bit <<= 1) if ((part & bit) != 0) gore.Sever(e.Who, bit, away, Swing(1 - e.Who));
                    Took = part;
                    Play(Sound.Sever, 1f, e.Who == 0 ? 0.94f : 1.04f);
                    Fx.Shake(cam, 0.8f);
                    zoom = 1.6f;
                    Say();
                    break;
                case Ev.Block: case Ev.HeavyBlock: case Ev.Parry: case Ev.Break: case Ev.Clash: case Ev.Lock:
                    bool parry = e.Kind == Ev.Parry, big = e.Kind != Ev.Block;
                    if (parry && sim.P[1 - e.Who].Forcing) { Wave_(0, who.Eyes, default, Force, 0.3f, 1.2f, 0.8f); Play(Sound.ForcePush, 0.6f, 1.4f); Say(); break; } // held off the Force
                    var x = Meeting();
                    bool guarded = e.Kind == Ev.Block || e.Kind == Ev.HeavyBlock || parry;
                    Play(parry ? Sound.SaberParry : Sound.SaberClash, big ? 1f : 0.75f, parry ? 1f : big ? 0.85f : 1.1f);
                    Spray(x, Vector3.up * 1.2f, parry ? 60 : big ? 46 : 26, big ? 6f : 4.4f, 0.7f);
                    Flash(x, big ? 1f : 0.7f);
                    Wave_(0, x, default, parry ? Color.white : Hot, 0.13f, big ? 0.8f : 0.55f, big ? 1.1f : 0.9f);
                    surge[e.Who] = 1f;
                    if (guarded) // a hit burns in the colour of the blade; a guard that holds rings out white
                    {
                        Wave_(4, x, default, Color.Lerp(Color.white, Blades[e.Who], parry ? 0.1f : 0.35f), parry ? 0.3f : 0.2f, parry ? 0.95f : big ? 0.62f : 0.42f, parry ? 1f : 0.7f);
                        Wave_(5, x, default, parry ? Color.white : Color.Lerp(Hot, Color.white, 0.6f), parry ? 0.26f : 0.17f, parry ? 0.95f : big ? 0.75f : 0.48f, parry ? 1.4f : 1.1f);
                    }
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
                    Pain(sim, e.Who, Vector3.down, Force, sound);
                    break;
                case Ev.Charged: Play(Sound.Power, 0.6f, 1.2f); Wave_(1, Flat(f.Pos), default, Gold, 0.6f, 1.7f, 0.8f); Say(); break;
                case Ev.Unleash:
                    Play(Sound.SaberStorm, 1f, e.Who == 0 ? 0.94f : 1.06f);
                    Wave_(1, Flat(f.Pos), default, Gold, 0.6f, 3.4f, 1f); Wave_(0, who.Eyes + Vector3.down * 0.5f, default, Gold, 0.25f, 1.2f, 0.35f);
                    Say();
                    break;
                case Ev.Rush:
                    Play(Sound.Dash, 0.9f, 0.7f);
                    for (int i = 0; i < 3; i++) Wave_(2, Flat(f.Pos) + Vector3.up * 1.1f - Flat(f.Face) * 0.2f, -Flat(f.Face), Gold, 0.3f + i * 0.08f, 2.6f, 0.7f - i * 0.17f);
                    Wave_(1, Flat(f.Pos), default, Gold, 0.4f, 2f, 0.8f);
                    break;
                case Ev.Pushed: Wave_(0, who.Eyes + Vector3.down * 0.3f, default, Force, 0.22f, 1.1f, 0.6f); Wave_(1, Flat(f.Pos), default, Force, 0.5f, 1.8f, 0.4f); Fx.Shake(cam, 0.4f); Pain(sim, e.Who, f.Vel.sqrMagnitude > 1f ? Flat(f.Vel.normalized) : Vector3.down, Force, sound); break;
                case Ev.Wall:
                    Play(Sound.Bump, 0.9f, 0.8f); Play(Sound.SaberGrind, 0.6f, 0.7f);
                    fence[e.Who] = 1.1f;
                    Spray(Flat(f.Pos) + Vector3.up * 1.1f, -Flat(f.Pos.normalized) * 1.5f, 26, 3.6f, 0.6f, Fence);
                    Fx.Shake(cam, 0.55f);
                    Pain(sim, e.Who, Flat(f.Pos.normalized), Fence, sound);
                    break;
                case Ev.Ko: who.Lit = false; Play(Sound.SaberOff, 0.9f, e.Who == 0 ? 0.92f : 1.06f); zoom = 1f; break;
            }
        }

        /// <summary>Whatever it was, if it cost them health: they flare up, their blade gutters and the picture lurches `way`. Nothing of the kind when a guard holds.</summary>
        void Pain(Sim sim, int i, Vector3 way, Color c, bool sound)
        {
            float lost = health[i] - sim.P[i].Hp;
            health[i] = sim.P[i].Hp;
            if (lost < 0.01f) return;
            Lost[i] = Ached[i] < 1f || sim.Finisher == 1 - i ? Lost[i] + lost : lost;
            Ached[i] = 0f;
            Sore[i] = Mathf.Clamp01(0.3f + lost / 22f);
            burn[i] = c;
            kick -= way * (0.13f * Sore[i]); // the camera goes the other way
            if (!sound) return;
            Sfx.Play(Sound.SunderPunch, 0.45f + 0.5f * Sore[i], 1.1f - 0.35f * Sore[i]);
            Sfx.Play(Sound.Hurt, 0.35f + 0.4f * Sore[i], i == 0 ? 0.8f : 1f);
        }

        static Vector3 Flat(Vector2 p) => new Vector3(p.x, 0f, p.y);

        /// <summary>How the tip of a blade is going, in m/s.</summary>
        Vector3 Swing(int i) => (D[i].Past[0].High - D[i].Past[3].High) * 20f;

        /// <summary>From where a scar is on the joint it hangs from to where that is on the model at rest.</summary>
        Vector3 Resting(int i, Vector3 p) => p + (scars[i].On == D[i].Torso ? Vector3.up * Figure.HipHeight : D[i].Model.Rest(scars[i].On == D[i].Shins[0] ? "Shin_L" : "Shin_R"));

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
            return scars[i].Middle;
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
            float blur = 0f;
            int me = GameManager.LocalPlayer;
            for (int i = 0; i < 2; i++)
            {
                Ached[i] += sim.Stop > 0 ? dt * 0.3f : dt; // holds while the blow does
                D[i].Flare(Color.Lerp(burn[i], Color.white, 0.6f * Mathf.Exp(-Ached[i] * 24f)), Sore[i] * Mathf.Exp(-Ached[i] * 8f));
                blur = Mathf.Max(blur, Ache(i) * (me < 0 || me == i ? 1.6f : 0.6f));
            }
            fx.Fringe = blur > 0.02f ? blur : 0f;
            kick *= Mathf.Exp(-dt * 10f);
            flashLight *= Mathf.Exp(-dt * 11f);
            if (flashLight < 0.01f) flashLight = 0f;
            Look(sim, dt);

            glow.Begin(cam.transform.position);
            for (int i = 0; i < 2; i++)
            {
                var d = D[i];
                float flicker = (0.95f + 0.05f * Mathf.Sin(Time.time * 71f + i * 2f) * Mathf.Sin(Time.time * 43f)) * (d.Power > 0.01f ? 1f : 0f);
                float ache = Ache(i);
                flicker *= 1f - ache * (Mathf.PerlinNoise(Time.time * 31f, i * 5f) > 0.45f ? 0.85f : 0.3f); // it gutters when they are hit
                var c = Blades[i];
                var now = sim.P[i];
                bool storm = now.St == St.Unleash && (now.F <= Sim.RushTo && now.Met == 0) || now.St == St.Finish && now.F < Sim.DownAt;
                charge[i] = Mathf.MoveTowards(charge[i], storm ? 1f : now.Meter >= Sim.Full ? 0.22f : 0f, dt * (storm ? 2.6f : 1.5f));
                if (charge[i] > 0.01f) // gold runs up the blade
                {
                    float beat = 0.85f + 0.15f * Mathf.Sin(Time.time * 27f + i);
                    var up = d.High - d.Low;
                    for (int k = 0; k < 5; k++) glow.Ball(d.Low + up * Mathf.Repeat(k * 0.2f + Time.time * 1.7f, 1f), 0.12f * beat, Gold, 0.38f * charge[i] * d.Power);
                }
                braced[i] = Mathf.MoveTowards(braced[i], now.Guarding ? 1f : 0f, dt * 9f);
                surge[i] *= Mathf.Exp(-dt * 7f);
                float strong = 0.16f * braced[i] + 0.55f * surge[i]; // a blade that stands guard burns brighter, and flares up when it is hit
                glow.Blade(d.Low, d.High, c, flicker * (1f + 0.12f * charge[i] + strong));
                glow.Streak(d, d.Low, d.High, part, Color.Lerp(c, Gold, storm ? 0.35f : 0f), storm ? 1.15f : 0.85f);
                BladeLight.Blade(i, d.Low, d.High, Throws[i] * (flicker * d.Power * (shot == 0 ? 0.6f : 1f + 0.35f * charge[i] + strong)));
                // Cloth where the last cut went glows and goes out.
                float heat = Mathf.Exp(-scars[i].Age * 2.2f);
                if (heat > 0.02f && scars[i].On != null)
                {
                    var t = scars[i].On;
                    glow.Spark(t.TransformPoint(scars[i].A), t.TransformPoint(scars[i].B), 0.01f, Color.Lerp(new Color(1f, 0.2f, 0.05f), Hot, heat), heat * 2.2f);
                    glow.Ball(scars[i].Middle, 0.24f, new Color(1f, 0.3f, 0.08f), heat * 0.55f);
                }
                glow.Fence(sim.P[i].Pos, Sim.Ring + 0.17f, 1.5f, 0.34f, Fence, fence[i]);
                // The Force gathers in the open hand.
                var f = sim.P[i];
                palm[i] = Mathf.MoveTowards(palm[i], f.St == St.Reach || f.St == St.Toss && f.Aloft != 0 || f.Forcing && f.F < Sim.PushAt ? 1f : 0f, dt * 7f);
                if (palm[i] > 0.01f)
                {
                    float beat = 1f + 0.12f * Mathf.Sin(Time.time * 23f + i);
                    glow.Ball(d.PalmAt, 0.3f * beat, Force, 0.55f * palm[i]);
                    glow.Ball(d.PalmAt, 0.12f * beat, Color.white, 0.9f * palm[i]);
                }
                hums[i].pitch = Mathf.Lerp(hums[i].pitch, (i == 0 ? 0.92f : 1.06f) * (1f + Mathf.Min(d.Speed, 24f) * 0.022f) * (1f - 0.3f * ache), 1f - Mathf.Exp(-dt * 24f));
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
            if (Staged && flashLight < 0.4f) // a lamp of its own, up beside the camera
            {
                int who = Mathf.Max(sim.Star, sim.Finisher);
                var on = who < 0 ? aim : sim.Finisher < 0 || shot == 6 ? D[who].Eyes : (D[0].Torso.position + D[1].Torso.position) * 0.5f + Vector3.up * 0.4f;
                lit = on + (cam.transform.position - on).normalized * 1.1f + cam.transform.right * 0.5f + Vector3.up * 0.7f;
                light = new Vector3(1f, 0.86f, 0.66f) * (shot == 0 ? 0.3f : shot == 4 ? 1.1f : shot == 5 ? 1.7f : 0.6f);
            }
            BladeLight.Send(lit, light, cam.transform.forward);
            gore?.Draw(part, cam.transform.position);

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
                else if (w.Kind == 4) glow.Ring(w.At, w.Size * (0.15f + 0.85f * grown), 0.02f + 0.07f * left, w.Color, w.Light * left);
                else if (w.Kind == 5) glow.Star(w.At, w.Size * (0.5f + 0.5f * grown), 18f, w.Color, w.Light * left);
                else if (w.Kind == 6) glow.Slit(w.At, w.Way, w.Size * (0.6f + 0.4f * grown), w.Color, w.Light * left);
                else if (w.Kind == 3) for (int k = 0; k < 3; k++) glow.Bow(w.At, w.Way, w.Size * (1f - t * t) + 0.3f + k * 0.17f, 34f - k * 4f, 0.16f, w.Color, w.Light * (1f - k * 0.3f) * Mathf.Clamp01(t * 7f) * Mathf.Clamp01(left * 3f)); // the same, closing in
                else for (int k = 0; k < 3; k++) glow.Bow(w.At, w.Way, w.Size * t + 0.25f - k * 0.17f, 34f - k * 4f, 0.16f, w.Color, w.Light * left * (1f - k * 0.3f) * Mathf.Clamp01(w.Size * t + 0.1f - k * 0.17f));
            }
            glow.End();
        }

        /// <summary>The cameras of the special move: a close-up while it gathers, and a cut for each part of it once it lands.</summary>
        bool Stage(Sim sim, float dt)
        {
            int who = Mathf.Max(sim.Star, sim.Finisher), t = who < 0 ? 0 : sim.P[who].F, n = who < 0 ? -1 : sim.Star >= 0 ? 0 : t < 42 ? 1 : t < 78 ? 2 : t < 121 ? 3 : t < 160 ? 4 : t < Sim.DownAt - 1 ? 5 : 6;
            bool cut = n != shot;
            shot = n;
            fx.Rush = Mathf.MoveTowards(fx.Rush, n == 0 && t > 26 || who < 0 && (Rushing(sim.P[0]) || Rushing(sim.P[1])) ? 0.5f : 0f, dt * 5f);
            if (n < 0) { cam.fieldOfView = 38f; return false; }
            Vector3 a = D[who].Torso.position, v = D[1 - who].Torso.position, up = Vector3.up;
            float high = v.y - 0.95f;
            a.y = v.y = 0f;
            var ahead = (v - a).normalized;
            var side = Vector3.Cross(up, ahead);
            if (Vector3.Dot(side, Flat(sim.Deep)) > 0f) side = -side; // never over to the other side of them
            var mid = (a + v) * 0.5f;
            Vector3 at, look;
            float wide;
            float On(float from, float to) => Mathf.SmoothStep(0f, 1f, (t - from) / (to - from));
            switch (n)
            {
                case 0: // to one side, with room for the name of the move on the other
                    at = a + ahead * Mathf.Lerp(0.95f, 0.75f, On(0f, 36f)) + side * Mathf.Lerp(2f, 1.6f, On(0f, 36f)) + up * 1.3f;
                    look = a + up * 1.42f;
                    look += Vector3.Cross(up, look - at).normalized * (who == 0 ? 0.42f : -0.42f);
                    wide = 36f;
                    break;
                case 1: at = mid + side * 2.7f - ahead * Mathf.Lerp(0.7f, -0.1f, On(0f, 42f)) + up * 0.75f; look = mid + up * 1.12f; wide = 40f; break;
                case 2: at = v + ahead * 1.25f + side * Mathf.Lerp(0.95f, 1.35f, On(42f, 78f)) + up * 1.5f; look = a + ahead * 0.3f + up * 1.12f; wide = 42f; break;
                case 3: // over the raised left hand, clear of the blade
                    at = a - ahead * 1.5f - Vector3.Cross(up, ahead) * 0.95f + up * 0.5f; look = Vector3.Lerp(a, v, 0.65f) + up * (1.3f + 0.5f * Mathf.Max(0f, high)); wide = 50f; break;
                case 4: at = mid + Quaternion.AngleAxis(Mathf.Lerp(-32f, 28f, On(119f, 162f)) * Mathf.Sign(Vector3.Dot(Vector3.Cross(side, ahead), up)), up) * side * 2.9f + up * 2.6f; look = mid + up * (1.15f + Mathf.Max(0f, high) * 0.92f); wide = 42f; break;
                case 5: at = v + side * 2.15f + ahead * 0.8f + up * 0.75f; look = Vector3.Lerp(v, a, 0.35f) + up * Mathf.Max(0.5f, 0.95f + high * 0.9f); wide = 48f; break;
                default: at = v + ahead * Mathf.Lerp(1.7f, 1.45f, On(180f, 222f)) + side * 1.25f + up * Mathf.Lerp(0.5f, 0.62f, On(180f, 222f)); look = a + ahead * 0.35f + up * 0.72f; wide = 40f; break;
            }
            aim = cut ? look : Vector3.Lerp(aim, look, 1f - Mathf.Exp(-dt * (n == 5 ? 45f : 16f)));
            cam.fieldOfView = wide;
            cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(aim - at));
            return true;
        }

        static bool Rushing(Fighter f) => f.St == St.Unleash && f.F >= Sim.FlashTime && f.F <= Sim.RushTo && f.Met == 0;

        /// <summary>From the side, Player 1 on the left, as close as fits them both.</summary>
        void Look(Sim sim, float dt)
        {
            bool before = Staged;
            if (Stage(sim, dt)) return;
            if (before) placed = false; // straight back to the usual place
            var mid = (sim.P[0].Pos + sim.P[1].Pos) * 0.5f;
            var room = Duelist.Room(sim);
            mid -= new Vector2(room.x, room.z);
            float lying = 0f; // room for whoever is on their back
            foreach (var f in sim.P) if (f.St == St.Tripped && f.F < 40) { lying = 0.6f; mid -= f.Face * 0.3f; }
            float from = -sim.Gap * 0.5f, to = -from;
            foreach (var f in sim.P)
                if (f.Aloft != 0 && !sim.Over) // a thrown blade stays in the picture
                {
                    float out_ = Mathf.Clamp(Vector2.Dot(f.Blade - mid, sim.Axis), -sim.Gap * 0.5f - 3.8f, sim.Gap * 0.5f + 3.8f);
                    from = Mathf.Min(from, out_); to = Mathf.Max(to, out_);
                }
            mid += sim.Axis * ((from + to) * 0.5f);
            float wide = Mathf.Max(to - from, 1.5f) + 2.1f + lying, tan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float far = Mathf.Max(3.9f, wide / (2f * tan * Mathf.Min(cam.aspect, 2f)));
            float high = Mathf.Max(sim.P[0].High, sim.P[1].High), swing = 0f; // back and up to follow whoever is in the air
            far += high * 0.75f;
            if (sim.Locked) { far = 3.1f; swing = 16f * Mathf.Sin(Mathf.Min(1f, sim.LockT / 60f) * Mathf.PI * 0.5f); }
            else if (sim.Over)
            {
                // Closer, unless the loser was struck down from afar: then back, with room for them to fall.
                float afar = Mathf.InverseLerp(2.2f, 3.4f, sim.Gap);
                far = Mathf.Lerp(3.9f, Mathf.Max(3.9f, far * (sim.Gap + 3.4f) / wide), afar);
                if (sim.Winner != Sim.Draw) mid += (sim.P[sim.Winner].Pos - sim.P[1 - sim.Winner].Pos) * Mathf.Lerp(0.1f, -0.12f, afar);
                swing = -14f;
            }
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
            var on = Flat(middle) + kick;
            var at = on + turn * new Vector3(0f, 1.5f + back * 0.12f + loft * 0.2f, -back);
            cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(on + Vector3.up * (1.1f + 0.02f * back + loft * 0.5f) - at));
        }
    }
}
