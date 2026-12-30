using System.Collections.Generic;
using Derelict.Sim;
using UnityEngine;

namespace Derelict
{
    /// <summary>
    /// Everything on screen but the HUD, drawn from a DeadAirState. The ship and all that moves in it are models from
    /// Blender (see DeadAirLook); light, steam, wind and sparks are added here.
    /// </summary>
    public sealed class DeadAirView
    {
        // Who can see what: hands only their owner, bodies everyone but theirs.
        const int Hands = 20, BoarderBody = 21, OperatorBody = 22;
        /// <summary>The hands are drawn at half size and half as far away: the same picture, and they don't poke into walls.</summary>
        const float Near = 0.5f;
        // The same as in ship.py: how high the cables hang, where the monitor's glass is (up, and out from the back wall), and how far the operator sits from it.
        const float CableHigh = 2.6f, GlassHigh = 1.13f, GlassOut = 0.62f, Seat = 0.66f, DeskHigh = 0.74f, PictureWide = 0.44f;

        /// <summary>One player's camera and what it has been through.</summary>
        public sealed class Eye
        {
            public Camera Cam;
            public PlayerView View;
            public PostFx Post;
            public float Bob, Step, Roll, Kick, End;
            public Vector2 Sway;
            public float LastYaw, LastPitch;
        }

        readonly Transform root;
        public readonly Eye Boarder, Operator;
        readonly DeadAirAudio audio;
        readonly DeadAirHud hud;

        // The ship.
        struct Leaf { public DeadAirModel Model; public Vector3 Shut, Way; }
        readonly Leaf[,] doors = new Leaf[Ship.Gaps, 2], outers = new Leaf[Ship.Rooms, 2];
        readonly DeadAirModel[] hatches = new DeadAirModel[Ship.Booths], kits = new DeadAirModel[Ship.Lockers];
        readonly Transform[] wheels = new Transform[Ship.Booths], balls = new Transform[Ship.Booths];
        readonly float[] ajar = new float[Ship.Booths];
        readonly DeadAirModel beacon;
        readonly Light beaconLight, hatchLight;

        // The monitors.
        readonly CrtPicture crt = new CrtPicture();
        readonly Texture2D picture;
        readonly Material[] glass = new Material[Ship.Booths];
        readonly bool[] revealed = new bool[Ship.Booths];
        float trouble;

        // A light runs along the ceiling from the operator to whatever they switch.
        sealed class Pulse { public GameObject Spark; public Light Lamp; public readonly List<Vector2> Way = new List<Vector2>(); public float Gone = -1f, Long; }
        readonly Pulse[] pulses = new Pulse[4];
        int nextPulse;
        const float PulseSpeed = 17f;

        // The two of them.
        DeadAirPerson boarder, operates;
        DeadAirModel left, right;
        Light lamp;
        float lift, reach, breath, puff, gust, spark;

        readonly float[] shine = new float[Ship.Rooms], alarms = new float[Ship.Rooms], fog = new float[DeadAirLook.Rooms];
        float brown;
        int heard = -1;
        bool cast;

        public DeadAirView(Transform root)
        {
            this.root = root;
            DeadAirLook.Prepare();
            Make.Atmosphere(new Color(0.12f, 0.12f, 0.13f), new Color(0.09f, 0.09f, 0.1f), new Color(0.06f, 0.06f, 0.06f), Color.black, 0f);
            DeadAirLook.Add("Ship", root, building: true);
            var outside = Make.Prim(PrimitiveType.Cube, root, Vector3.zero, Vector3.one * 130f, Color.black, "Space", collider: false);
            outside.GetComponent<Renderer>().sharedMaterial = DeadAirLook.Space();
            Make.NoShadow(outside);

            for (int i = 0; i < Ship.Gaps; i++)
            {
                var g = Ship.AllGaps[i];
                if (g.Vent) doors[i, 0] = new Leaf { Model = DeadAirLook.Add("Flap", root, Up(g.At, 0f), 90f), Shut = Up(g.At, 0f), Way = Vector3.up * (Ship.VentTall + 0.05f) };
                else for (int k = 0; k < 2; k++) doors[i, k] = Half(g.Half > 0.9f ? "LeafWide" : "Leaf", g.At, (g.Across ? 90f : 0f) + k * 180f, g.Half);
            }
            for (int i = 0; i < Ship.Rooms; i++)
                if (Ship.AllRooms[i].Airlock) for (int k = 0; k < 2; k++) outers[i, k] = Half("Outer", Ship.AllRooms[i].Trap, k * 180f, Ship.AirlockHalf);

            picture = new Texture2D(Scope.Wide, Scope.High, TextureFormat.R8, false, true) { name = "Monitor", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < Ship.Booths; i++)
            {
                var o = Ship.AllBooths[i];
                // The hinge is on the left as you come up to it.
                hatches[i] = DeadAirLook.Add("Hatch", root, Up(o.Hatch + new Vector2(-Ship.HatchHalf * o.Way, 0f), 0f), Front(o));
                wheels[i] = hatches[i].Joint("Wheel", new Vector3(-Ship.HatchHalf, 1.04f, 0.17f));
                var screen = DeadAirLook.Add("Crt", root, Up(Desk(o, GlassOut), GlassHigh), Front(o));
                foreach (var r in screen.Part("Picture")) r.sharedMaterial = glass[i] = DeadAirLook.Screen(picture);
                if (glass[i] == null) glass[i] = DeadAirLook.Screen(picture);
                glass[i].SetVector("_On", Vector4.zero);
                var keys = DeadAirLook.Add("Keyboard", root, Up(Desk(o, 0.745f), DeskHigh), Front(o));
                balls[i] = keys.Joint("Ball", new Vector3(-0.24f, 0.045f, 0f));
            }
            for (int i = 0; i < kits.Length; i++) kits[i] = DeadAirLook.Add("Kit", root, Up(Ship.AllLockers[i].At, 1.045f), Ship.AllLockers[i].Turn);
            beacon = DeadAirLook.Add("Beacon", root);
            beaconLight = Make.Lamp(root, Vector3.zero, new Color(1f, 0.45f, 0.15f), 4f, 0f);
            hatchLight = Make.Lamp(root, Vector3.zero, new Color(1f, 0.55f, 0.2f), 2.5f, 0f);
            for (int i = 0; i < pulses.Length; i++)
            {
                pulses[i] = new Pulse { Spark = Looks.Glow(root, Vector3.zero, 0.55f, new Color(1f, 0.72f, 0.3f, 1f), "Command"), Lamp = Make.Lamp(root, Vector3.zero, new Color(1f, 0.62f, 0.25f), 3.2f, 0f) };
                pulses[i].Spark.SetActive(false);
            }

            Boarder = NewEye("Intruder's eyes", ~(1 << BoarderBody));
            Operator = NewEye("Operator's eyes", ~(1 << Hands | 1 << OperatorBody));
            Boarder.Cam.fieldOfView = 76f;
            audio = new DeadAirAudio(root.gameObject);
            hud = new DeadAirHud();
        }

        static Vector3 Up(Vector2 at, float high) => new Vector3(at.x, high, at.y);
        /// <summary>Which way a hatch, a monitor or a keyboard faces: towards whoever comes in.</summary>
        static float Front(in Booth o) => o.Way > 0 ? 180f : 0f;
        /// <summary>A spot in the middle of a control room, so far out from its back wall.</summary>
        static Vector2 Desk(in Booth o, float far) => o.Hatch + new Vector2(0f, o.Way * (Ship.BoothDeep - Ship.WallHalf - far));

        Leaf Half(string name, Vector2 at, float yaw, float wide) => new Leaf { Model = DeadAirLook.Add(name, root, Up(at, 0f), yaw), Shut = Up(at, 0f), Way = Quaternion.Euler(0f, yaw, 0f) * Vector3.left * (wide - 0.03f) };

        static void Slide(in Leaf leaf, float open) { if (leaf.Model != null) leaf.Model.Root.localPosition = leaf.Shut + leaf.Way * open; }

        /// <summary>The same amount shows up far more in linear colour.</summary>
        static float Grain(float amount) => Linear ? amount * 0.15f : amount;
        static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;

        Eye NewEye(string name, int sees)
        {
            var cam = Make.Cam(root, name, Color.black);
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 150f;
            cam.cullingMask = sees;
            cam.depthTextureMode |= DepthTextureMode.Depth;
            var post = cam.GetComponent<PostFx>();
            post.Set(Linear ? 0.85f : 0.5f, Linear ? 0.8f : 0.95f, 0.42f, 1.05f, 0.22f); // without linear light, bright things glare more
            post.Occlusion = 0.35f;
            post.Grain = Grain(0.5f);
            post.Dark = new Color(0.94f, 0.98f, 1.06f);
            post.Light = new Color(1.03f, 1f, 0.96f);
            return new Eye { Cam = cam, View = cam.gameObject.AddComponent<PlayerView>(), Post = post };
        }

        /// <summary>The joiner only learns who is who from the first update.</summary>
        void Cast(DeadAirState s)
        {
            cast = true;
            Color hers = Make.PlayerColors[s.Intruder], theirs = Make.PlayerColors[1 - s.Intruder];
            Boarder.View.Player = s.Intruder;
            Operator.View.Player = 1 - s.Intruder;
            boarder = new DeadAirPerson(false, root, hers);
            operates = new DeadAirPerson(true, root, theirs);
            boarder.Model.Layer(BoarderBody);
            operates.Model.Layer(OperatorBody);
            left = Hand("HandLeft", hers);
            right = Hand("HandRight", hers);
            lamp = Make.Spot(root, Vector3.zero, new Color(1f, 0.95f, 0.86f), 17f, 62f, 1.5f);
            lamp.cullingMask = ~(1 << Hands | 1 << BoarderBody);
            lamp.cookie = Lens();
            lamp.shadowBias = 0.03f;
            lamp.shadowNearPlane = 0.12f;
            // The set in front of the operator is the only one that's on.
            glass[s.Lair].SetVector("_On", new Vector4(1f, 0f, 0f, 0f));
        }

        DeadAirModel Hand(string name, Color color)
        {
            var hand = DeadAirLook.Add(name, Boarder.Cam.transform).Layer(Hands).NoShadow().Tint(color);
            hand.Root.localScale = Vector3.one * Near;
            return hand;
        }

        static Texture2D lens;
        /// <summary>What a helmet lamp throws: a hot middle and a soft edge.</summary>
        static Texture2D Lens()
        {
            if (lens != null) return lens;
            const int size = 128;
            lens = new Texture2D(size, size, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset, name = "Helmet lamp" };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = new Vector2(x - 63.5f, y - 63.5f).magnitude / 62f;
                    byte b = (byte)(255f * Mathf.Clamp01(r >= 0.99f ? 0f : 0.75f * Mathf.Exp(-r * r * 6f) + 0.3f * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.4f, 0.98f, r))));
                    px[y * size + x] = new Color32(b, b, b, b);
                }
            lens.SetPixels32(px);
            lens.Apply(false, true);
            return lens;
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>newest: online, the joiner's own last update, for turning without delay (see DeadAirStream). Otherwise null.</summary>
        public void Update(DeadAirState s, float dt, DeadAirState newest = null)
        {
            if (!cast) Cast(s);
            while (heard < s.MomentCount)
            {
                if (heard < 0) { heard = s.Time < 1f ? 0 : s.MomentCount; continue; }
                heard = Mathf.Max(heard, s.MomentCount - ShipSim.Kept);
                var m = s.Moments[heard++ % ShipSim.Kept];
                React(s, m);
                audio.React(s, m);
                hud.React(s, m);
                crt.React(m);
            }

            var look = Mine(Operator, newest);
            var cursor = (newest ?? s).Cursor + new Vector2(look.x, -look.y) * Rules.CursorPerDegree;
            cursor = new Vector2(Mathf.Clamp(cursor.x, 4f, Scope.Wide - 4f), Mathf.Clamp(cursor.y, 4f, Scope.High - 4f));

            Lights(s, dt);
            Machinery(s, dt);
            Air(s, dt);
            Pulses(dt * s.Pace);
            Monitor(s, cursor, dt);
            boarder.Boarder(s, dt);
            var own = Ship.AllBooths[s.Lair];
            operates.Operator(s, Desk(own, GlassOut + Seat + 0.05f), Front(own) + 180f, cursor, dt);
            balls[s.Lair].localRotation = Quaternion.Euler(cursor.y * 5f, 0f, cursor.x * 5f);
            BoarderEye(s, dt, newest);
            OperatorEye(s, cursor, dt);
            audio.Update(s, dt);
        }

        /// <summary>Every room's lamps and alarm: the sets of light the ship was baked with.</summary>
        void Lights(DeadAirState s, float dt)
        {
            float now = UnityEngine.Time.time;
            brown = Mathf.MoveTowards(brown, s.Blackout > 0f ? 1f : 0f, dt * (s.Blackout > 0f ? 6f : 1.5f));
            for (int i = 0; i < Ship.Rooms; i++)
            {
                float want = s.Dark[i] > 0f ? 0f : 1f, noise = Mathf.PerlinNoise(now * 21f, i * 7.7f);
                // Going out and coming back, tubes stutter.
                if (s.Dark[i] > Rules.DarkTime - 0.5f) want = noise > 0.55f ? 0.6f : 0f;
                else if (s.Dark[i] > 0f && s.Dark[i] < 0.6f) want = noise > 0.5f ? 0.5f : 0f;
                want *= Mathf.Lerp(1f, 0.10f + (noise > 0.66f ? 0.35f : 0f), brown);
                // One tube on the spine has had enough.
                if (i == (int)Room.Aft && Mathf.PerlinNoise(now * 0.7f, 3f) > 0.62f) want *= 0.55f + 0.45f * noise;
                shine[i] = Mathf.Lerp(shine[i], want, 1f - Mathf.Exp(-30f * dt));

                float beat = now * 1.7f % 1f, pulse = Mathf.Exp(-beat * 3f) * Mathf.Clamp01(beat * 12f), alarm = 0f;
                if (s.Klaxon[i] > 0f || s.Outer[i] > 0f) alarm = 0.5f + 1.5f * pulse;
                else if (s.Air[i] < 0.65f) alarm = 0.8f * pulse;
                else if (s.Steam[i] > 0f) alarm = 0.5f * pulse;
                alarms[i] = Mathf.Lerp(alarms[i], alarm, 1f - Mathf.Exp(-16f * dt));
                // Once it's over nothing may hide how it ended.
                bool thick = s.Steaming(i) && s.Outcome == 0;
                fog[i] = Mathf.MoveTowards(fog[i], thick ? 0.34f : 0f, dt * (thick ? 0.22f : s.Outcome != 0 ? 0.9f : 0.10f));
                DeadAirLook.Light(i, shine[i], alarms[i], s.Blackout > 0f ? 0.5f + 0.5f * noise : 1f, fog[i]);
            }
            for (int b = 0; b < Ship.Booths; b++)
            {
                bool live = b == s.Lair, worried = live && s.Cranked[b] > 0f, open = DeadAirState.Has(s.Opened, b);
                float beat = now * 2.4f % 1f;
                // The operator sits in the dark, in the light of the screen.
                DeadAirLook.Light(Ship.Rooms + b, live ? (s.Outcome == 1 ? 1f : 0.14f) : open ? 0.5f : 0f, worried ? 0.4f + 1.1f * Mathf.Exp(-beat * 3f) : 0f, live ? Mathf.Lerp(1f, 0.25f, brown) * (0.95f + 0.05f * Mathf.Sin(now * 60f)) : open ? 0.8f : 0f, 0f);
            }
            DeadAirLook.Lit();
        }

        void Machinery(DeadAirState s, float dt)
        {
            for (int i = 0; i < Ship.Gaps; i++)
            {
                // Someone prising them apart: they give, and spring back.
                float open = 1f - s.Shut[i];
                if (s.Working == i) open += s.Progress * 0.22f + 0.035f * Mathf.Abs(Mathf.Sin(s.Time * 7f));
                Slide(doors[i, 0], Mathf.Clamp01(open));
                Slide(doors[i, 1], Mathf.Clamp01(open));
            }
            for (int i = 0; i < Ship.Rooms; i++) { Slide(outers[i, 0], s.Outer[i]); Slide(outers[i, 1], s.Outer[i]); }
            float glowing = 0f;
            for (int i = 0; i < Ship.Booths; i++)
            {
                bool open = DeadAirState.Has(s.Opened, i);
                ajar[i] = Mathf.Lerp(ajar[i], open ? 1f : 0f, 1f - Mathf.Exp(-(i == s.Lair ? 9f : 5f) * dt));
                hatches[i].Root.localRotation = Quaternion.Euler(0f, Front(Ship.AllBooths[i]) - 104f * ajar[i], 0f);
                wheels[i].localRotation = Quaternion.Euler(0f, 0f, s.Cranked[i] * 1080f);
                if (s.Working != Ship.Gaps + i) continue;
                glowing = 0.7f + 0.5f * Mathf.PerlinNoise(s.Time * 14f, 1f);
                hatchLight.transform.localPosition = Up(Ship.AllBooths[i].Hatch - new Vector2(0f, Ship.AllBooths[i].Way * 0.6f), 1.5f);
            }
            hatchLight.intensity = Mathf.MoveTowards(hatchLight.intensity, glowing, dt * 5f);
            for (int i = 0; i < kits.Length; i++) kits[i].Shown = !DeadAirState.Has(s.Used, i);

            beacon.Shown = s.Decoy > 0f;
            bool blink = s.Time * 3f % 1f < 0.35f;
            if (s.Decoy > 0f) { beacon.Root.localPosition = Up(s.DecoyAt, 0f); beacon.Glow("Lamp", new Color(1f, 0.5f, 0.15f), blink ? 6f : 0.5f); beaconLight.transform.localPosition = Up(s.DecoyAt, 0.35f); }
            beaconLight.intensity = s.Decoy > 0f && blink ? 1.2f : 0f;

            spark -= dt * s.Pace;
            if (s.Working < 0 || s.Working >= Ship.Gaps + Ship.Booths || spark > 0f) return;
            spark = 0.09f;
            bool hatch = s.Working >= Ship.Gaps;
            var at = hatch ? Ship.AllBooths[s.Working - Ship.Gaps].Hatch : Ship.AllGaps[s.Working].At;
            var back = (s.At - at).normalized;
            Fx.Ember(root, Up(at + back * 0.16f, hatch ? 1.04f : 0.95f), new Color(1f, 0.7f, 0.35f, 1.3f), Random.Range(0.012f, 0.03f), 0.35f, Up(back, 0.4f) * Random.Range(0.3f, 1.2f) + Random.insideUnitSphere * 0.9f, 6f);
        }

        /// <summary>Steam, and air on its way out.</summary>
        void Air(DeadAirState s, float dt)
        {
            if (s.Pace <= 0f) return;
            puff -= dt; gust -= dt; breath -= dt;
            if (puff <= 0f)
            {
                puff = 0.035f;
                for (int i = 0; i < Ship.Rooms; i++)
                {
                    if (s.Steam[i] <= 0f) continue;
                    var r = Ship.AllRooms[i];
                    float light = 0.07f + 0.36f * shine[i], a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                    var c = new Color(light + 0.3f * alarms[i], light, light, s.Steaming(i) ? 0.5f : 0.22f);
                    var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Fx.Smoke(root, Up(r.Trap, 0.1f) + way * 0.35f, c, 0.35f, s.Steaming(i) ? 2.8f : 1.1f, 1.3f, way * Random.Range(1.2f, 4.2f) + Vector3.up * Random.Range(0.8f, 3f), 1.4f);
                }
            }
            if (gust <= 0f)
            {
                gust = 0.02f;
                for (int i = 0; i < Ship.Rooms; i++)
                {
                    if (s.Outer[i] < 0.3f) continue;
                    var r = Ship.AllRooms[i];
                    var from = new Vector2(Random.Range(r.Low.x + 0.5f, r.High.x - 0.5f), Random.Range(r.Low.y + 0.5f, r.High.y - 0.5f));
                    var to = r.Trap - from;
                    float quick = 5f + 26f / Mathf.Max(1.5f, to.magnitude), light = 0.10f + 0.3f * shine[i];
                    var way = Up(to.normalized, 0f) * quick;
                    if (Random.value < 0.6f) Fx.Smoke(root, Up(from, Random.Range(0.2f, 2.2f)), new Color(light, light, light * 1.1f, 0.16f * s.Air[i] + 0.03f), 0.2f, 0.9f, 0.55f, way, 0f);
                    else Fx.Ember(root, Up(from, Random.Range(0.2f, 2f)), new Color(0.9f, 0.9f, 0.85f, 0.5f), 0.025f, 0.7f, way, 0f);
                    if (Random.value < 0.35f) Fx.Smoke(root, Up(r.Trap, Random.Range(0.4f, 1.9f)), new Color(0.6f, 0.65f, 0.7f, 0.2f), 0.4f, 3f, 1.1f, Up(new Vector2(Random.Range(-1f, 1f), Mathf.Sign(r.Trap.y) * 9f), Random.Range(-0.6f, 0.6f)), 0.3f);
                }
            }
            if (breath <= 0f && s.Choking > 0.1f && s.Outcome == 0)
            {
                breath = 0.7f;
                var ahead = Quaternion.Euler(-s.Pitch, s.Yaw, 0f);
                Fx.Smoke(root, Up(s.At, s.Eye - 0.12f) + ahead * new Vector3(0f, 0f, 0.35f), new Color(0.7f, 0.8f, 0.9f, 0.16f), 0.08f, 0.5f, 0.8f, ahead * Vector3.forward * 0.7f, 1.5f, Hands);
            }
        }

        void Send(DeadAirState s, int device)
        {
            var p = pulses[nextPulse++ % pulses.Length];
            Ship.Cable(s.Lair, device, p.Way);
            p.Long = 0f;
            for (int i = 1; i < p.Way.Count; i++) p.Long += (p.Way[i] - p.Way[i - 1]).magnitude;
            p.Gone = 0f;
        }

        void Pulses(float dt)
        {
            foreach (var p in pulses)
            {
                bool on = p.Gone >= 0f;
                p.Spark.SetActive(on);
                p.Lamp.intensity = on ? 1.1f : 0f;
                if (!on) continue;
                p.Gone += PulseSpeed * dt;
                float left = p.Gone;
                var at = p.Way[p.Way.Count - 1];
                for (int i = 1; i < p.Way.Count; i++)
                {
                    float far = (p.Way[i] - p.Way[i - 1]).magnitude;
                    if (left < far) { at = Vector2.Lerp(p.Way[i - 1], p.Way[i], left / far); break; }
                    left -= far;
                }
                p.Spark.transform.localPosition = Up(at, CableHigh);
                p.Lamp.transform.localPosition = Up(at, CableHigh - 0.35f);
                if (p.Gone < p.Long) continue;
                Fx.Sparks(root, Up(at, CableHigh - 0.05f), new Color(1f, 0.7f, 0.3f, 1.2f), 7, 1.6f, 0.03f, 0.4f, 6f);
                p.Gone = -1f;
            }
        }

        void Monitor(DeadAirState s, Vector2 cursor, float dt)
        {
            if (crt.Draw(s, cursor, dt)) { picture.LoadRawTextureData(crt.Dots); picture.Apply(false); }
            // The nearer the intruder gets, the worse it is.
            float want = s.Outcome == 1 ? 1f : s.Blackout > Rules.BlackoutTime - 0.5f ? 0.8f : s.Near * 0.75f;
            trouble = Mathf.Lerp(trouble, want, 1f - Mathf.Exp(-6f * dt));
            float roll = trouble > 0.45f ? UnityEngine.Time.time * (trouble - 0.45f) * 0.6f % 1f : 0f;
            glass[s.Lair].SetVector("_On", new Vector4(s.Outcome == 1 ? 0.6f : 1f, trouble, roll, 0f));
            for (int i = 0; i < Ship.Booths; i++)
            {
                if (revealed[i] || i == s.Lair || !DeadAirState.Has(s.Opened, i)) continue;
                revealed[i] = true;
                var away = Ship.AllBooths[i].Middle - Ship.AllBooths[s.Lair].Middle;
                var dead = new Texture2D(Scope.Wide, Scope.High, TextureFormat.R8, false, true) { name = "Dead terminal", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                dead.LoadRawTextureData(CrtPicture.Dead(i, Mathf.RoundToInt(away.magnitude / 10f) * 10));
                dead.Apply(false, true);
                glass[i].SetTexture("_Picture", dead);
                glass[i].SetVector("_On", new Vector4(1f, 0.12f, 0f, 0f));
            }
        }

        // ---------------------------------------------------------------- the eyes

        /// <summary>Places a camera and works out the small movements that make it feel carried.</summary>
        void Carry(Eye e, Vector2 at, float tall, float yaw, float pitch, Vector2 going, float fov, float roll, float dt, bool boots)
        {
            float speed = going.magnitude, length = boots ? 0.8f : 1.5f;
            e.Step += speed * dt;
            e.Bob = Mathf.Lerp(e.Bob, Mathf.Clamp01(speed / (boots ? 1.2f : 4f)), 1f - Mathf.Exp(-9f * dt));
            float phase = e.Step / length * Mathf.PI, up = Mathf.Abs(Mathf.Sin(phase)) * 0.05f * e.Bob, side = Mathf.Cos(phase) * 0.026f * e.Bob;
            float across = Vector2.Dot(going, new Vector2(Mathf.Cos(yaw * Mathf.Deg2Rad), -Mathf.Sin(yaw * Mathf.Deg2Rad)));
            e.Roll = Mathf.Lerp(e.Roll, roll - across * 0.4f, 1f - Mathf.Exp(-9f * dt));
            e.Kick = Mathf.Lerp(e.Kick, 0f, 1f - Mathf.Exp(-6f * dt));
            var turn = Quaternion.Euler(-pitch + e.Kick, yaw, e.Roll + Mathf.Cos(phase) * 0.35f * e.Bob);
            e.Cam.transform.localPosition = Up(at, tall + up) + turn * new Vector3(side, 0f, 0f);
            e.Cam.transform.localRotation = turn;
            e.Cam.fieldOfView = Mathf.Lerp(e.Cam.fieldOfView, fov, 1f - Mathf.Exp(-10f * dt));
            // The hands lag behind the eyes.
            var swing = new Vector2(Mathf.DeltaAngle(e.LastYaw, yaw), pitch - e.LastPitch) / Mathf.Max(dt, 0.004f);
            e.LastYaw = yaw; e.LastPitch = pitch;
            e.Sway = Vector2.Lerp(e.Sway, Vector2.ClampMagnitude(swing * 0.00035f, 0.06f), 1f - Mathf.Exp(-10f * dt));
        }

        /// <summary>Puts a hand somewhere in front of an eye: right, up and ahead in metres.</summary>
        static void Hold(Eye e, DeadAirModel hand, Vector3 at, Vector3 turn, float bob = 1f)
        {
            float phase = e.Step / 1.5f * Mathf.PI;
            at += new Vector3(-e.Sway.x + Mathf.Cos(phase) * 0.014f * e.Bob * bob, -e.Sway.y - Mathf.Abs(Mathf.Sin(phase)) * 0.016f * e.Bob * bob, 0f);
            hand.Root.localPosition = at * Near;
            hand.Root.localRotation = Quaternion.Euler(turn);
        }

        static Vector2 Mine(Eye e, DeadAirState newest) =>
            newest != null && e.View.Player == 1 && NetSession.Instance != null ? NetSession.Instance.LookOffset : Vector2.zero;

        void BoarderEye(DeadAirState s, float dt, DeadAirState newest)
        {
            var e = Boarder;
            var look = Mine(e, newest);
            float yaw = (newest ?? s).Yaw + look.x, pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, (newest ?? s).Pitch + look.y), -80f, 80f), tall = s.Eye, roll = 0f, fov = 76f, wind = s.Drag.magnitude, choke = s.Choking;
            if (s.Working >= 0) fov = 68f;
            if (wind > 1f && s.Outcome == 0)
            {
                float shake = Mathf.Clamp01(wind / 7f);
                fov += 14f * shake;
                roll += (Mathf.PerlinNoise(s.Time * 9f, 3f) - 0.5f) * 16f * shake;
                pitch += (Mathf.PerlinNoise(5f, s.Time * 11f) - 0.5f) * 7f * shake;
            }
            if (choke > 0f) { roll += Mathf.Sin(s.Time * 1.9f) * 6f * choke; pitch += Mathf.Sin(s.Time * 1.4f) * 3f * choke; }
            var at = s.At;
            if (s.Outcome > 1 && s.Outcome < 4) e.End += dt * Mathf.Max(0.3f, s.Pace);
            if (s.Outcome == 2)
            {
                // Out into the dark, turning over, with the ship behind them.
                float outward = s.At.y > 0f ? 0f : 180f, far = 1f - Mathf.Exp(-e.End * 0.7f);
                yaw = Mathf.LerpAngle(yaw, outward + 25f, Mathf.Clamp01(e.End * 1.4f));
                pitch = Mathf.Lerp(pitch, -6f, Mathf.Clamp01(e.End));
                roll = e.End * 38f;
                at += new Vector2(0.4f, Mathf.Sign(s.At.y)) * (1f + far * 14f);
                tall += far * 1.5f;
            }
            else if (s.Outcome == 3)
            {
                float k = Mathf.Clamp01(e.End * 1.5f);
                tall = Mathf.Lerp(tall, 0.22f, k * k);
                roll = 74f * k * k;
                pitch = Mathf.Lerp(pitch, 6f, k);
            }
            Carry(e, at, tall, yaw, pitch, s.Outcome == 0 ? s.Going : Vector2.zero, fov, roll, dt, s.Boots);

            // Left hand free, with the set on its wrist; the right has the bar, and goes to work with it.
            bool door = s.Working >= 0 && s.Working < Ship.Gaps, wheel = s.Working >= Ship.Gaps && s.Working < Ship.Gaps + Ship.Booths, grab = s.Working >= Ship.Gaps + Ship.Booths;
            lift = Mathf.MoveTowards(lift, door ? 1f : 0f, dt * 6f);
            reach = Mathf.MoveTowards(reach, wheel || grab ? 1f : 0f, dt * 6f);
            float pry = Mathf.SmoothStep(0f, 1f, lift), turn = Mathf.SmoothStep(0f, 1f, reach), run = Mathf.Sin(e.Step / 1.5f * Mathf.PI) * e.Bob, heave = Mathf.Sin(s.Time * 7f), wild = s.Outcome == 0 ? Mathf.Clamp01(wind / 6f) : 0f;
            float a = s.Time * 5f;
            Vector3 rightAt = new Vector3(0.25f, -0.27f + run * 0.03f, 0.40f + run * 0.05f), rightTurn = new Vector3(-22f, -10f, 6f);
            rightAt = Vector3.Lerp(rightAt, new Vector3(0.12f + 0.035f * heave, -0.13f, 0.50f), pry); rightTurn = Vector3.Lerp(rightTurn, new Vector3(-8f, -28f + 13f * heave, 74f), pry);
            rightAt = Vector3.Lerp(rightAt, new Vector3(0.13f * Mathf.Cos(a), -0.10f + 0.12f * Mathf.Sin(a), 0.52f), turn); rightTurn = Vector3.Lerp(rightTurn, new Vector3(-30f, -16f, 24f + 18f * Mathf.Sin(a)), turn);
            Vector3 leftAt = new Vector3(-0.24f, -0.26f - run * 0.03f, 0.40f - run * 0.05f), leftTurn = new Vector3(-20f, 16f, 6f);
            leftAt = Vector3.Lerp(leftAt, new Vector3(-0.12f + 0.02f * heave, -0.15f, 0.50f), pry); leftTurn = Vector3.Lerp(leftTurn, new Vector3(-46f, 26f, 22f), pry);
            leftAt = Vector3.Lerp(leftAt, new Vector3(-0.13f * Mathf.Cos(a), -0.10f - 0.12f * Mathf.Sin(a), 0.52f), turn); leftTurn = Vector3.Lerp(leftTurn, new Vector3(-48f, 18f, -18f * Mathf.Sin(a)), turn);
            // Reaching for something to hold on to.
            leftAt += new Vector3(-0.04f, 0.14f, 0.10f) * wild + Random.insideUnitSphere * 0.012f * wild; leftTurn += new Vector3(-34f, 0f, 14f) * wild;
            rightAt += Random.insideUnitSphere * 0.012f * wild;
            Hold(e, right, rightAt, rightTurn, 1f - pry);
            Hold(e, left, leftAt, leftTurn, 1f - pry);
            left.Shown = right.Shown = s.Outcome == 0 || s.Outcome == 1 || s.Outcome == 4;
            float well = s.Health / Rules.Health;
            left.Glow("Set", Color.Lerp(new Color(1f, 0.12f, 0.06f), new Color(0.3f, 1f, 0.5f), Mathf.InverseLerp(0.2f, 0.8f, well)), choke > 0f && s.Time * 4f % 1f < 0.5f ? 0.4f : 2.2f);

            var way = Quaternion.Euler(-pitch, yaw, 0f);
            lamp.enabled = s.Outcome != 2;
            lamp.transform.localPosition = Up(at, tall + 0.12f) + way * new Vector3(0.1f, 0f, 0.05f);
            lamp.transform.localRotation = way * Quaternion.Euler(4f, 0f, 0f);
            float dim = shine[s.Room];
            lamp.intensity = Mathf.Lerp(2.5f, 0.9f, dim);

            float hurt = Mathf.Clamp01(1f - s.Hurt * 2.2f);
            var p = e.Post;
            p.Rush = wind > 1f ? 0.5f * Mathf.Clamp01(wind / 7f) : 0f;
            p.Fringe = 0.14f + 0.8f * choke + 0.9f * hurt;
            p.Vignette = 0.42f + 0.35f * choke + 0.15f * hurt;
            p.Saturation = Mathf.Lerp(1.05f, 0.35f, choke);
            p.Dark = Color.Lerp(new Color(0.94f, 0.98f, 1.06f), new Color(0.75f, 0.92f, 1.3f), choke);
            p.Grain = Grain(0.5f + 0.4f * (1f - dim));
        }

        void OperatorEye(DeadAirState s, Vector2 cursor, float dt)
        {
            var e = Operator;
            var o = Ship.AllBooths[s.Lair];
            if (s.Outcome == 1) e.End = Mathf.MoveTowards(e.End, 1f, dt * 2.2f);
            // The picture has to fit across, too: in a narrow window that takes a wider view.
            float across = PictureWide * 0.5f * 1.13f / Seat, fov = Mathf.Max(35f, 2f * Mathf.Atan(across / Mathf.Max(0.3f, e.Cam.aspect)) * Mathf.Rad2Deg);
            float near = s.Outcome == 0 ? s.Near : 0f, shake = Mathf.Max(near * near, s.Cranked[s.Lair] > 0f && s.Outcome == 0 ? 0.6f : 0f), now = UnityEngine.Time.time;
            // They lean towards whatever they're about to do, and breathe.
            var lean = new Vector3((cursor.x - 160f) * 0.00012f, 0.055f + (120f - cursor.y) * 0.00006f + Mathf.Sin(now * 1.3f) * 0.0016f, 0f);
            float yaw = Front(o) + 180f + (cursor.x - 160f) * 0.004f + (Mathf.PerlinNoise(now * 8f, 1f) - 0.5f) * 1.1f * shake, pitch = -4.6f + (120f - cursor.y) * 0.004f + (Mathf.PerlinNoise(2f, now * 8f) - 0.5f) * 1.1f * shake;
            var at = Up(Desk(o, GlassOut + Seat), GlassHigh + lean.y) + Quaternion.Euler(0f, Front(o) + 180f, 0f) * new Vector3(lean.x, 0f, 0f);
            if (e.End > 0f)
            {
                // The hatch is open. Round to face it.
                float k = Mathf.SmoothStep(0f, 1f, e.End);
                yaw = Mathf.LerpAngle(yaw, Front(o) + 180f + 178f, k) ;
                pitch = Mathf.Lerp(pitch, 6f, k);
                fov = Mathf.Lerp(fov, 72f, k);
                at += Up(new Vector2(0f, o.Way * 0.1f), 0.08f) * k;
            }
            e.Cam.transform.localPosition = at;
            e.Cam.transform.localRotation = Quaternion.Euler(-pitch, yaw, 0f);
            e.Cam.fieldOfView = fov;
            var p = e.Post;
            p.Fringe = 0.08f + 0.35f * shake;
            p.Vignette = 0.5f;
            p.Bloom = Linear ? 0.7f : 0.42f;
            p.Occlusion = 0.25f;
        }

        // ---------------------------------------------------------------- things that happen

        void Shake(Eye e, Vector2 at, float amount, float reach, DeadAirState s)
        {
            float d = (at - (e == Boarder ? s.At : Ship.AllBooths[s.Lair].Middle)).magnitude;
            if (d < reach) Fx.Shake(e.Cam, amount * (1f - d / reach));
        }

        void React(DeadAirState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What);
            var at = Up(m.At, 0f);
            switch (m.Kind)
            {
                case Happening.DoorShut: case Happening.DoorOpen:
                    if (s.Blackout <= 0f) Send(s, n);
                    if (m.Kind == Happening.DoorShut) Shake(Boarder, m.At, 0.18f, 3.5f, s);
                    break;
                case Happening.Steam: Send(s, n); break;
                case Happening.Klaxon: Send(s, n); break;
                case Happening.LightsOut: Send(s, Ship.Gaps + n); break;
                case Happening.Crushed:
                    Fx.Shake(Boarder.Cam, 0.8f);
                    Boarder.Kick = 9f;
                    Fx.Sparks(root, at + Vector3.up * 1.1f, new Color(1f, 0.7f, 0.35f, 1.3f), 16, 2.6f, 0.04f, 0.5f);
                    break;
                case Happening.Prying: Shake(Boarder, m.At, 0.05f, 2.5f, s); break;
                case Happening.Forced:
                    Fx.Sparks(root, at + Vector3.up * 1f, new Color(1f, 0.7f, 0.35f, 1.3f), 18, 2.4f, 0.04f, 0.5f);
                    Shake(Boarder, m.At, 0.35f, 4f, s);
                    break;
                case Happening.Cranking: if (n == s.Lair) Fx.Shake(Operator.Cam, 0.05f); break;
                case Happening.Blown:
                    Shake(Boarder, m.At, 1f, 22f, s);
                    Shake(Operator, m.At, 0.12f, 40f, s);
                    Fx.Flash(root, Up(m.At - new Vector2(0f, Mathf.Sign(m.At.y) * 0.8f), 1.5f), new Color(1f, 0.3f, 0.15f), 9f, 2.4f, 0.5f);
                    for (int k = 0; k < 14; k++) Fx.Smoke(root, Up(m.At + Random.insideUnitCircle * 1.4f, Random.Range(0.2f, 2f)), new Color(0.6f, 0.62f, 0.66f, 0.35f), 0.4f, 2.2f, 0.8f, Up(new Vector2(0f, Mathf.Sign(m.At.y) * 7f), 0f), 0.4f);
                    break;
                case Happening.Sealed: Shake(Boarder, m.At, 0.5f, 14f, s); break;
                case Happening.Found:
                case Happening.WrongRoom:
                    Shake(Boarder, m.At, 0.4f, 4f, s);
                    if (m.Kind == Happening.Found) Fx.Shake(Operator.Cam, 0.5f);
                    for (int k = 0; k < 8; k++) Fx.Smoke(root, Up(m.At + Random.insideUnitCircle * 0.4f, Random.Range(0.1f, 1.6f)), new Color(0.35f, 0.34f, 0.32f, 0.3f), 0.2f, 1.2f, 0.9f, Random.insideUnitSphere * 0.6f, 1.5f);
                    break;
                case Happening.Patched: Fx.Sparks(root, Up(s.At, 1.1f), new Color(0.35f, 1f, 0.55f, 1f), 12, 1.3f, 0.035f, 0.6f, 1f); break;
                case Happening.Decoy: Fx.Sparks(root, at + Vector3.up * 0.2f, new Color(1f, 0.55f, 0.2f, 1f), 10, 1.3f, 0.03f, 0.5f, 3f); break;
                case Happening.Killed: Fx.Shake(Boarder.Cam, 0.7f); break;
                case Happening.Spaced: Fx.Shake(Boarder.Cam, 1f); break;
            }
        }

        public void DrawHud(DeadAirState s) { if (cast) hud.Draw(s); }
    }
}
