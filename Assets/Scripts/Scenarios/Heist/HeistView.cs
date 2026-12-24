using System.Collections.Generic;
using Robbery.Sim;
using UnityEngine;

namespace Robbery
{
    /// <summary>Tells the shaders how much light there is just before this camera draws: the thief's goggles are theirs alone.</summary>
    public sealed class HeistEye : MonoBehaviour
    {
        public Vector3 Light = Vector3.one;
        public float Goggles;
        void OnPreRender() => HeistLook.Power(Light, Goggles);
    }

    /// <summary>
    /// Everything on screen but the HUD, drawn from a HeistState. The museum and all that moves in it are models from
    /// Blender (see HeistLook); light, smoke, sparks and beams are added here.
    /// </summary>
    public sealed class HeistView
    {
        // Who can see what: hands only their owner, bodies everyone but theirs.
        const int ThiefHands = 20, GuardHands = 21, ThiefBody = 22, GuardBody = 23;
        /// <summary>The hands are drawn at half size and half as far away: the same picture, and they don't poke into walls.</summary>
        const float Near = 0.5f;

        /// <summary>One player's camera and what it has been through.</summary>
        public sealed class Eye
        {
            public Camera Cam;
            public PlayerView View;
            public PostFx Post;
            public HeistEye Light;
            public float Bob, Step, Roll, Kick, Fall;
            public Vector2 Sway;
            public float LastYaw, LastPitch;
        }

        readonly Transform root;
        public readonly Eye Thief, Guard;
        readonly HeistAudio audio;
        readonly HeistHud hud;

        // The building.
        readonly HeistModel[] grilles = new HeistModel[Museum.Doors], watchers = new HeistModel[Museum.Watchers.Length], glass = new HeistModel[Museum.Cases.Length], loot = new HeistModel[Museum.Cases.Length], exits = new HeistModel[Museum.Exits.Length];
        readonly Transform[] heads = new Transform[Museum.Watchers.Length], leavesL = new Transform[Museum.Exits.Length], leavesR = new Transform[Museum.Exits.Length];
        readonly Light[] ways = new Light[Museum.Exits.Length];
        readonly GameObject[] dawn = new GameObject[Museum.Exits.Length];
        readonly List<GameObject> beams = new List<GameObject>();
        readonly Vector2[] cutSide = new Vector2[Museum.Cases.Length];
        readonly GameObject fallenGlow;

        // The two of them.
        HeistPerson thief, guard;
        Transform leftHand, cutHand, torchHand, gunHand;
        HeistModel torch, gun, dart;
        Light torchLight, tip;
        GameObject torchBeam;
        float lift, aim, trail, back;

        // Smoke.
        sealed class Puffs { public Transform[] All; public Vector3[] From; public float[] Size; public Material Paint; public HeistModel Can; }
        readonly Puffs[] clouds = new Puffs[HeistState.Clouds];

        float lamps = 1f, alarm, flicker, wasDark, goggles, stop, spark;
        int heard = -1;
        bool cast;

        public HeistView(Transform root)
        {
            this.root = root;
            HeistLook.Prepare();
            Make.Atmosphere(new Color(0.16f, 0.17f, 0.2f), new Color(0.13f, 0.13f, 0.15f), new Color(0.08f, 0.08f, 0.09f), Color.black, 0f);
            HeistLook.Add("Museum", root, building: true);
            Skylights();

            for (int i = 0; i < grilles.Length; i++)
            {
                var d = Museum.AllDoors[i];
                grilles[i] = HeistLook.Add("Grille", root, HeistSim.Up(d.At, Museum.DoorTall), d.Across ? 90f : 0f);
            }
            for (int i = 0; i < watchers.Length; i++)
            {
                var w = Museum.Watchers[i];
                watchers[i] = HeistLook.Add("Watcher", root, HeistSim.Up(w.At, Museum.WatcherTall));
                heads[i] = watchers[i].Joint(new[] { "Head", "Light" }, Vector3.zero);
            }
            for (int i = 0; i < glass.Length; i++)
            {
                glass[i] = HeistLook.Add("Glass", root, HeistSim.Up(Museum.Cases[i], 0f)).NoShadow();
                loot[i] = HeistLook.Add(((Loot)i).ToString(), root);
                cutSide[i] = Vector2.up;
            }
            for (int i = 0; i < exits.Length; i++)
            {
                var e = Museum.Exits[i];
                var inside = HeistSim.Heading(e.In);
                exits[i] = HeistLook.Add("Exit", root, HeistSim.Up(e.At + inside * 0.2f, 0f), e.In);
                leavesL[i] = exits[i].Joint("LeafL", new Vector3(-1.27f, 0f, 0f));
                leavesR[i] = exits[i].Joint("LeafR", new Vector3(1.27f, 0f, 0f));
                ways[i] = Make.Lamp(root, HeistSim.Up(e.At + inside * 1.1f, 2.4f), new Color(0.25f, 1f, 0.45f), 7f, 0f);
                dawn[i] = Looks.Glow(root, HeistSim.Up(e.At + inside * 0.35f, 1.3f), 5f, new Color(0.45f, 0.65f, 1f, 0f), "Outside");
            }
            Lasers();
            Fires();
            fallenGlow = Looks.Glow(root, Vector3.zero, 1.6f, new Color(1f, 0.75f, 0.3f, 0.5f), "Fallen");
            for (int i = 0; i < clouds.Length; i++) clouds[i] = NewCloud();

            Thief = NewEye("Thief's eyes", ~(1 << GuardHands | 1 << ThiefBody));
            Guard = NewEye("Guard's eyes", ~(1 << ThiefHands | 1 << GuardBody));
            audio = new HeistAudio(root.gameObject);
            hud = new HeistHud(this);
        }

        /// <summary>The same amount shows up far more in linear colour.</summary>
        static float Grain(float amount) => Linear ? amount * 0.15f : amount;
        static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;

        Eye NewEye(string name, int sees)
        {
            var cam = Make.Cam(root, name, new Color(0.004f, 0.006f, 0.012f));
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 70f;
            cam.fieldOfView = 74f;
            cam.cullingMask = sees;
            cam.depthTextureMode |= DepthTextureMode.Depth;
            var post = cam.GetComponent<PostFx>();
            post.Set(Linear ? 0.85f : 0.5f, Linear ? 0.8f : 0.95f, 0.4f, 1.08f, 0.2f); // without linear light, bright things glare more
            post.Occlusion = 0.35f;
            post.Grain = Grain(0.45f);
            return new Eye { Cam = cam, View = cam.gameObject.AddComponent<PlayerView>(), Post = post, Light = cam.gameObject.AddComponent<HeistEye>() };
        }

        // ---------------------------------------------------------------- setting up

        /// <summary>Moonlight standing in the air. x, z, half width, half depth, height, and the room it belongs to.</summary>
        void Skylights()
        {
            // The same as SKY in museum.py, and the eye of the dome. Moonlight leans this far for each metre down.
            float[,] all = { { 0f, -8.2f, 2.6f, 1.1f, 5f }, { 13.5f, -11f, 4.2f, 1.3f, 5f }, { -13.4f, 0f, 1.6f, 3.6f, 5f }, { 13.5f, 0f, 1.5f, 1f, 5f }, { 0f, 11f, 3.6f, 2.4f, 5f }, { 15.6f, 11f, 1.2f, 2.6f, 5f }, { 0f, 0f, 0.8f, 0.8f, 8.2f } };
            for (int i = 0; i < all.GetLength(0); i++)
            {
                float x = all[i, 0], z = all[i, 1], a = all[i, 2], b = all[i, 3], tall = all[i, 4];
                bool dome = tall > 6f;
                Vector2 lean = dome ? Vector2.zero : new Vector2(0.42f, 0.5f);
                var room = HeistSim.RoomMiddle(Museum.RoomAt(new Vector2(x, z)));
                float wide = Mathf.Abs(room.x) > 1f ? 7.25f : 5.75f, deep = Mathf.Abs(room.y) > 1f ? 4.75f : 5.75f;
                float x0 = Mathf.Max(x - a, room.x - wide), x1 = Mathf.Min(x + a + lean.x * tall, room.x + wide), z0 = Mathf.Max(z - b, room.y - deep), z1 = Mathf.Min(z + b + lean.y * tall, room.y + deep);
                var go = Make.Prim(PrimitiveType.Cube, root, new Vector3((x0 + x1) / 2f, tall / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, tall, z1 - z0), Color.white, "Moonlight", collider: false);
                go.GetComponent<Renderer>().sharedMaterial = HeistLook.Shaft(new Vector4(x, z, a, b), new Vector4(lean.x, lean.y, tall, dome ? 0.05f : 0.035f), new Vector4(x0, z0, x1, z1));
                Make.NoShadow(go);
            }
        }

        /// <summary>The fires in the Egyptian room's braziers, which stand where museum.py puts them.</summary>
        void Fires()
        {
            var burning = HeistLook.Flame();
            foreach (var at in new[] { new Vector2(-20.2f, 12.5f), new Vector2(-16.2f, 6.7f), new Vector2(-7f, 15.2f), new Vector2(-12f, 15.2f), new Vector2(-7f, 7.4f) })
            {
                var go = Make.Prim(PrimitiveType.Cube, root, HeistSim.Up(at, 1.56f), new Vector3(0.62f, 0.9f, 0.62f), Color.white, "Fire", collider: false);
                go.GetComponent<Renderer>().sharedMaterial = burning;
                Make.NoShadow(go);
            }
        }

        /// <summary>A post on either side of each of the rotunda's doors, and the beams between them.</summary>
        void Lasers()
        {
            var red = HeistLook.Lamp(new Color(1f, 0.05f, 0.04f), 5f);
            float thick = Linear ? 0.012f : 0.022f; // they glow less there
            foreach (int i in Rules.LaserDoors)
            {
                var d = Museum.AllDoors[i];
                // On the rotunda's side of the grille.
                Vector2 along = d.Across ? new Vector2(0f, 1f) : new Vector2(1f, 0f), at = d.At - d.At.normalized * 0.17f;
                for (int side = -1; side <= 1; side += 2)
                    HeistLook.Add("Emitter", root, HeistSim.Up(at + along * side * (Museum.DoorHalf - 0.04f), 0f), HeistSim.Bearing(along * side) - 90f);
                foreach (float h in Rules.LaserHeights)
                {
                    var beam = Make.Prim(PrimitiveType.Cube, root, HeistSim.Up(at, h), new Vector3(thick, thick, Museum.DoorHalf * 2f - 0.2f), Color.red, "Laser", collider: false);
                    beam.transform.localRotation = Quaternion.LookRotation(HeistSim.Up(along, 0f));
                    Looks.WhiteVertices(beam);
                    beam.GetComponent<Renderer>().sharedMaterial = red;
                    beams.Add(Make.NoShadow(beam));
                }
            }
        }

        Puffs NewCloud()
        {
            const int count = 15;
            var p = new Puffs { All = new Transform[count], From = new Vector3[count], Size = new float[count], Can = HeistLook.Add("Smoke", root) };
            for (int k = 0; k < count; k++)
            {
                var go = Looks.Effect(Looks.Kind.Smoke, root, Vector3.zero, Vector3.one, Color.grey, "Smoke");
                var r = go.GetComponent<Renderer>();
                if (p.Paint == null) p.Paint = r.sharedMaterial; else r.sharedMaterial = p.Paint;
                float a = k * 2.4f, far = Mathf.Sqrt((k + 0.5f) / count) * Rules.SmokeRadius * 0.8f;
                p.From[k] = new Vector3(Mathf.Sin(a) * far, 0.45f + k * 0.618f % 1f * 1.7f, Mathf.Cos(a) * far);
                p.Size[k] = 2.7f + k * 0.37f % 1f * 1.3f;
                go.transform.localRotation = Quaternion.Euler(0f, k * 67f, 0f); // ragged in its own way
                p.All[k] = go.transform;
                go.SetActive(false);
            }
            p.Can.Shown = false;
            return p;
        }

        /// <summary>The joiner only learns who is who from the first update.</summary>
        void Cast(HeistState s)
        {
            cast = true;
            Color thiefs = Make.PlayerColors[s.Thief], guards = Make.PlayerColors[1 - s.Thief];
            Thief.View.Player = s.Thief;
            Guard.View.Player = 1 - s.Thief;
            thief = new HeistPerson(false, root, thiefs);
            guard = new HeistPerson(true, root, guards);
            thief.Model.Layer(ThiefBody);
            guard.Model.Layer(GuardBody);

            leftHand = Hand("HandFree", Thief, ThiefHands, thiefs, out _);
            cutHand = Hand("HandCutter", Thief, ThiefHands, thiefs, out _, "Cutter");
            torchHand = Hand("HandTorch", Guard, GuardHands, guards, out torch, "Torch");
            gunHand = Hand("HandPistol", Guard, GuardHands, guards, out gun, "Pistol");
            dart = HeistLook.Add("Dart", root).Tint(guards);

            torchLight = Make.Spot(root, Vector3.zero, new Color(1f, 0.93f, 0.8f), 21f, 50f, 2.6f);
            torchLight.cullingMask = ~(1 << GuardHands | 1 << GuardBody);
            torchLight.cookie = Lens();
            torchLight.shadowBias = 0.03f;
            torchLight.shadowNearPlane = 0.12f;
            torchBeam = Looks.Effect(Looks.Kind.Beam, root, Vector3.zero, Vector3.one, new Color(1f, 0.92f, 0.78f, 0.55f), "Beam");
            torchBeam.layer = GuardBody;
            tip = Make.Lamp(root, Vector3.zero, new Color(1f, 0.62f, 0.3f), 2.4f, 0f);
        }

        Transform Hand(string name, Eye eye, int layer, Color color, out HeistModel held, string holds = null)
        {
            var hand = HeistLook.Add(name, eye.Cam.transform).Layer(layer).NoShadow().Tint(color);
            hand.Root.localScale = Vector3.one * Near;
            held = holds == null ? null : HeistLook.Add(holds, hand.Root).Layer(layer).NoShadow().Tint(color);
            return hand.Root;
        }

        static Texture2D lens;
        /// <summary>What a torch's reflector throws: a hot middle, a dimmer ring and a faint edge.</summary>
        static Texture2D Lens()
        {
            if (lens != null) return lens;
            const int size = 128;
            lens = new Texture2D(size, size, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset, name = "Torch lens" };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = new Vector2(x - 63.5f, y - 63.5f).magnitude / 62f, a = Mathf.Atan2(y - 63.5f, x - 63.5f);
                    float v = 0.95f * Mathf.Exp(-r * r * 7f) + 0.32f * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.62f, 0.98f, r)) + 0.10f * Mathf.Exp(-Mathf.Pow((r - 0.55f) * 11f, 2f)) + 0.02f * Mathf.Sin(a * 9f) * r;
                    byte b = (byte)(255f * Mathf.Clamp01(r >= 0.99f ? 0f : v));
                    px[y * size + x] = new Color32(b, b, b, b);
                }
            lens.SetPixels32(px);
            lens.Apply(false, true);
            return lens;
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>newest: online, the joiner's own last update, for turning without delay (see HeistStream). Otherwise null.</summary>
        public void Update(HeistState s, float dt, HeistState newest = null)
        {
            if (!cast) Cast(s);
            stop = s.Pace <= 0f ? stop + dt : 0f;
            while (heard < s.MomentCount)
            {
                if (heard < 0) { heard = s.Time < 1f ? 0 : s.MomentCount; continue; }
                heard = Mathf.Max(heard, s.MomentCount - HeistSim.Kept);
                var m = s.Moments[heard++ % HeistSim.Kept];
                React(s, m);
                audio.React(s, m);
                hud.React(s, m);
            }

            Power(s, dt);
            Building(s, dt);
            Smoke(s, dt);
            thief.Thief(s, dt);
            guard.Guard(s, dt);
            ThiefEye(s, dt, newest);
            GuardEye(s, dt, newest);
            Torch(s);
            FlyingDart(s, dt);
            audio.Update(s, dt);
        }

        /// <summary>Lamps, alarm and moon: the three sets of light the museum was baked with.</summary>
        void Power(HeistState s, float dt)
        {
            flicker = Mathf.Max(0f, flicker - dt);
            if (s.Dark > 0f != wasDark > 0f) flicker = s.Dark > 0f ? 0.35f : 0.75f;
            wasDark = s.Dark;
            float want = s.Dark > 0f ? 0f : s.Locked ? 0.4f : 1f;
            lamps = flicker > 0f ? want + (Mathf.PerlinNoise(UnityEngine.Time.time * 23f, 0.5f) > 0.52f ? 0.55f : 0f) * (s.Dark > 0f ? 1f : -1f) : Mathf.MoveTowards(lamps, want, dt * 1.6f);
            lamps = Mathf.Max(0f, lamps);
            HeistLook.Firelight(0.8f + 0.4f * Mathf.PerlinNoise(UnityEngine.Time.time * 3.1f, 7.3f) + 0.14f * Mathf.PerlinNoise(UnityEngine.Time.time * 11f, 2.9f));
            float beat = s.Time * 1.25f % 1f, pulse = Mathf.Exp(-beat * 3.2f) * Mathf.Clamp01(beat * 14f);
            float bells = s.Dark > 0f ? 0f : s.Outcome == 3 ? 1.5f : s.Locked ? 0.5f + 1.3f * pulse : s.Alert > 0f ? 0.8f * pulse * Mathf.Clamp01(s.Alert) : 0f;
            alarm = Mathf.Lerp(alarm, bells, 1f - Mathf.Exp(-20f * dt));
            // The police: red and blue through every window.
            HeistLook.Alarm(s.Outcome == 3 && UnityEngine.Time.time * 3f % 1f < 0.5f);
            Thief.Light.Light = Guard.Light.Light = new Vector3(s.Dark > 0f ? 1.2f : 1f, lamps, alarm);
            goggles = Mathf.MoveTowards(goggles, s.Dark > 0f && s.Outcome == 0 ? 1f : 0f, dt * 3f);
        }

        void Building(HeistState s, float dt)
        {
            bool dark = s.Dark > 0f;
            for (int i = 0; i < grilles.Length; i++)
            {
                float shut = s.Shut[i], shake = shut > 0f && shut < 1f ? Mathf.Sin(s.Time * 90f + i) * 0.006f : 0f;
                var at = HeistSim.Up(Museum.AllDoors[i].At, Museum.DoorTall + (1f - shut) * 2.56f);
                grilles[i].Root.localPosition = at + new Vector3(shake, 0f, shake);
                grilles[i].Shown = shut > 0.001f;
                bool falling = HeistState.Has(s.Falling, i);
                grilles[i].Glow("Light", new Color(1f, 0.12f, 0.06f), dark ? 0f : HeistState.Has(s.Sealed, i) || shut >= 1f ? 3f : falling && s.Time * 6f % 1f < 0.5f ? 5f : 0.4f);
            }

            for (int i = 0; i < watchers.Length; i++)
            {
                bool sees = HeistState.Has(s.InView, i), sure = s.SeenBy == i;
                heads[i].localRotation = Quaternion.Euler(24f, s.WatcherYaw[i], 0f);
                var c = dark ? Color.black : sure ? new Color(1f, 0.08f, 0.05f) : sees ? Color.Lerp(new Color(1f, 0.75f, 0.1f), new Color(1f, 0.2f, 0.05f), s.Seen) : new Color(0.12f, 0.5f, 1f);
                watchers[i].Glow("Light", c, dark ? 0f : sure ? 6f : 3f);
                float strength = dark ? 0f : sure ? 1.1f + 0.5f * Mathf.Sin(s.Time * 18f) : sees ? 0.9f : 0.30f;
                HeistLook.Watch(Museum.Watchers[i].Room, Museum.Watchers[i].At, s.WatcherYaw[i], new Color(c.r * strength, c.g * strength, c.b * strength, sees ? 0.55f : 1f));
            }
            HeistLook.Watching();

            for (int i = 0; i < glass.Length; i++)
            {
                if (s.Cutting == i && s.Cut[i] < 0.95f)
                {
                    // The hole is on the side the thief works from.
                    var to = s.At - Museum.Cases[i];
                    cutSide[i] = Mathf.Abs(to.x) > Mathf.Abs(to.y) ? new Vector2(Mathf.Sign(to.x), 0f) : new Vector2(0f, Mathf.Sign(to.y));
                }
                glass[i].Cut(s.Cut[i], cutSide[i]);
                bool fallen = s.Fallen == i;
                loot[i].Shown = fallen || HeistState.Has(s.OnShow, i) && !HeistState.Has(s.Gone, i);
                if (!loot[i].Shown) continue;
                float turn = i == Museum.Star ? s.Time * 24f : i == (int)Loot.Painting ? 0f : 180f + 10f * Mathf.Sin(i);
                if (fallen) loot[i].Root.localPosition = HeistSim.Up(s.FallenAt, 0.22f + 0.06f * Mathf.Sin(s.Time * 4f));
                else loot[i].Root.localPosition = HeistSim.Up(Museum.Cases[i], Museum.CaseTall);
                loot[i].Root.localRotation = Quaternion.Euler(0f, fallen ? s.Time * 90f : turn, 0f);
                if (i == Museum.Star) loot[i].Glow("Core", Color.white, 2.2f + 0.8f * Mathf.Sin(s.Time * 2.1f));
            }
            fallenGlow.SetActive(s.Fallen >= 0);
            if (s.Fallen >= 0) fallenGlow.transform.localPosition = HeistSim.Up(s.FallenAt, 0.45f);

            for (int i = 0; i < exits.Length; i++)
            {
                bool open = s.Locked && HeistState.Has(s.Usable, i), gone = s.Outcome == 1 && s.Forced[i] >= 1f;
                float pulse = 0.6f + 0.4f * Mathf.Sin(s.Time * 5f);
                exits[i].Glow("Light", open ? new Color(0.15f, 1f, 0.35f) : s.Locked ? new Color(1f, 0.1f, 0.05f) : new Color(0.25f, 0.9f, 0.45f), dark && !open ? 0.15f : open ? 3.5f + 2f * pulse : 1f);
                ways[i].intensity = Mathf.MoveTowards(ways[i].intensity, open ? 1.5f + 0.8f * pulse : 0f, dt * 4f);
                float jolt = s.Forcing == i ? Mathf.Abs(Mathf.Sin(s.Time * 21f)) * 4f : 0f, ajar = gone ? 100f : s.Forced[i] * 7f + jolt;
                leavesL[i].localRotation = Quaternion.Slerp(leavesL[i].localRotation, Quaternion.Euler(0f, -ajar, 0f), 1f - Mathf.Exp(-(gone ? 9f : 30f) * dt));
                leavesR[i].localRotation = Quaternion.Slerp(leavesR[i].localRotation, Quaternion.Euler(0f, ajar, 0f), 1f - Mathf.Exp(-(gone ? 9f : 30f) * dt));
                var glow = dawn[i].GetComponent<Renderer>().sharedMaterial;
                glow.color = UI.Alpha(glow.color, Mathf.MoveTowards(glow.color.a, gone ? 1.6f : s.Forced[i] * 0.03f, dt * 5f));
                dawn[i].SetActive(glow.color.a > 0.004f);
            }
            foreach (var b in beams) b.SetActive(s.Lasers && flicker <= 0f);

            // Sparks where someone is working.
            spark -= dt * s.Pace;
            bool cutting = s.Cutting >= 0, forcing = s.Forcing >= 0;
            var where = cutting ? Ring(s.Cutting, s.Cut[s.Cutting]) : forcing ? ExitCrack(s.Forcing) : Vector3.zero;
            tip.intensity = cutting ? 0.6f + 0.4f * Mathf.PerlinNoise(s.Time * 20f, 0f) : 0f;
            tip.transform.localPosition = where + (cutting ? HeistSim.Up(cutSide[s.Cutting], 0f) * 0.12f : Vector3.zero);
            if ((cutting || forcing) && spark <= 0f)
            {
                spark = 0.05f;
                var away = cutting ? HeistSim.Up(cutSide[s.Cutting], 0f) : HeistSim.Up(HeistSim.Heading(Museum.Exits[s.Forcing].In), 0f);
                Fx.Ember(root, where, new Color(1f, 0.7f, 0.35f, 1.3f), Random.Range(0.012f, 0.03f), 0.35f, away * Random.Range(0.4f, 1.4f) + Random.insideUnitSphere * 0.9f, 6f);
            }
        }

        /// <summary>Where the cutter is on its way round the hole. The shader draws the same circle.</summary>
        Vector3 Ring(int c, float round)
        {
            var side = cutSide[c];
            float a = round * Mathf.PI * 2f, across = Mathf.Sin(a) * 0.17f;
            return HeistSim.Up(Museum.Cases[c] + side * 0.41f + new Vector2(side.y, -side.x) * across, 1.42f + Mathf.Cos(a) * 0.17f);
        }

        static Vector3 ExitCrack(int e) => HeistSim.Up(Museum.Exits[e].At + HeistSim.Heading(Museum.Exits[e].In) * 0.3f, 1.1f);

        void Smoke(HeistState s, float dt)
        {
            float light = 0.10f + 0.30f * lamps, red = 0.5f * alarm;
            for (int i = 0; i < clouds.Length; i++)
            {
                var c = clouds[i];
                float left = s.CloudLeft[i], age = Rules.SmokeTime - left;
                c.Can.Shown = left > 0f;
                if (left > 0f) c.Can.Root.localPosition = HeistSim.Up(s.CloudAt[i], 0.03f);
                if (left > 0f) c.Can.Root.localRotation = Quaternion.Euler(90f, i * 70f, 0f);
                float thick = left <= 0f ? 0f : Mathf.Clamp01(age * 4f) * Mathf.Clamp01(left / 1.4f), grown = 1f - Mathf.Exp(-age * 3.4f);
                c.Paint.color = new Color(light * 0.95f + red, light, light * 1.04f + (s.Dark > 0f ? 0.05f : 0f), thick * 0.95f);
                for (int k = 0; k < c.All.Length; k++)
                {
                    c.All[k].gameObject.SetActive(thick > 0.004f);
                    if (thick <= 0.004f) continue;
                    var from = Quaternion.Euler(0f, age * 7f * (k % 2 == 0 ? 1f : -1f), 0f) * c.From[k];
                    c.All[k].localPosition = HeistSim.Up(s.CloudAt[i], 0f) + new Vector3(from.x * grown, 0.25f + (from.y - 0.25f) * grown + 0.05f * Mathf.Sin(s.Time + k), from.z * grown);
                    c.All[k].localScale = Vector3.one * c.Size[k] * (0.25f + 0.75f * grown);
                }
            }
        }

        void FlyingDart(HeistState s, float dt)
        {
            dart.Shown = s.DartInAir;
            if (!s.DartInAir) return;
            dart.Root.localPosition = s.DartAt;
            dart.Root.localRotation = Quaternion.LookRotation(s.DartWay);
            if ((trail -= dt) > 0f) return;
            trail = 0.012f;
            Fx.Ember(root, s.DartAt, new Color(0.5f, 0.8f, 1f, 0.8f), 0.07f, 0.25f, Vector3.zero);
        }

        // ---------------------------------------------------------------- the eyes

        /// <summary>Places a camera and works out the small movements that make it feel carried.</summary>
        void Carry(Eye e, Vector2 at, float tall, float yaw, float pitch, Vector2 going, float fov, float roll, float dt)
        {
            float speed = going.magnitude;
            e.Step += speed * dt;
            e.Bob = Mathf.Lerp(e.Bob, Mathf.Clamp01(speed / 5f), 1f - Mathf.Exp(-9f * dt));
            float phase = e.Step / 1.75f * Mathf.PI, up = Mathf.Abs(Mathf.Sin(phase)) * 0.05f * e.Bob, side = Mathf.Cos(phase) * 0.028f * e.Bob;
            float across = Vector2.Dot(going, new Vector2(Mathf.Cos(yaw * Mathf.Deg2Rad), -Mathf.Sin(yaw * Mathf.Deg2Rad)));
            e.Roll = Mathf.Lerp(e.Roll, roll - across * 0.35f, 1f - Mathf.Exp(-9f * dt));
            e.Kick = Mathf.Lerp(e.Kick, 0f, 1f - Mathf.Exp(-6f * dt));
            var turn = Quaternion.Euler(-pitch + e.Kick, yaw, e.Roll + Mathf.Cos(phase) * 0.35f * e.Bob);
            e.Cam.transform.localPosition = HeistSim.Up(at, tall + up) + turn * new Vector3(side, 0f, 0f);
            e.Cam.transform.localRotation = turn;
            e.Cam.fieldOfView = Mathf.Lerp(e.Cam.fieldOfView, fov, 1f - Mathf.Exp(-10f * dt));
            // The hands lag behind the eyes.
            var swing = new Vector2(Mathf.DeltaAngle(e.LastYaw, yaw), pitch - e.LastPitch) / Mathf.Max(dt, 0.004f);
            e.LastYaw = yaw; e.LastPitch = pitch;
            e.Sway = Vector2.Lerp(e.Sway, Vector2.ClampMagnitude(swing * 0.00035f, 0.06f), 1f - Mathf.Exp(-10f * dt));
        }

        /// <summary>Puts a hand somewhere in front of an eye: right, up and ahead in metres.</summary>
        static void Hold(Eye e, Transform hand, Vector3 at, Vector3 turn, float bob = 1f)
        {
            float phase = e.Step / 1.75f * Mathf.PI;
            at += new Vector3(-e.Sway.x + Mathf.Cos(phase) * 0.014f * e.Bob * bob, -e.Sway.y - Mathf.Abs(Mathf.Sin(phase)) * 0.016f * e.Bob * bob, 0f);
            hand.localPosition = at * Near;
            hand.localRotation = Quaternion.Euler(turn);
        }

        static Vector2 Mine(Eye e, HeistState newest) =>
            newest != null && e.View.Player == 1 && NetSession.Instance != null ? NetSession.Instance.LookOffset : Vector2.zero;

        void ThiefEye(HeistState s, float dt, HeistState newest)
        {
            var e = Thief;
            var look = Mine(e, newest);
            float yaw = (newest ?? s).Yaw + look.x, pitch = Mathf.Clamp((newest ?? s).Pitch + look.y, -80f, 80f), tall = s.Eye, roll = 0f, fov = 74f;
            if (s.Slide > 0f) { roll = 7f; fov = 88f; }
            else if (s.Cutting >= 0) fov = 64f;
            else if (s.Rush > 0f) fov = 83f;
            if (s.Stun > 0f)
            {
                roll += (Mathf.PerlinNoise(s.Time * 17f, 3f) - 0.5f) * 22f;
                pitch += (Mathf.PerlinNoise(5f, s.Time * 19f) - 0.5f) * 9f;
            }
            if (s.Outcome == 2)
            {
                // On their knees, turned round to face the torch.
                e.Fall = Mathf.MoveTowards(e.Fall, 1f, dt * 1.7f);
                float k = Mathf.SmoothStep(0f, 1f, e.Fall);
                tall = Mathf.Lerp(tall, 1.02f, e.Fall * e.Fall);
                yaw = Mathf.LerpAngle(yaw, HeistSim.Bearing(s.GuardAt - s.At), k);
                pitch = Mathf.Lerp(pitch, 20f, k);
                roll = 16f * Mathf.Sin(k * Mathf.PI) + 5f * k;
            }
            // Forcing a door, they lean back on it.
            back = Mathf.MoveTowards(back, s.Forcing >= 0 ? 0.5f : 0f, dt * 2.5f);
            Carry(e, s.At - HeistSim.Heading(yaw) * back, tall, yaw, pitch, s.Slide > 0f ? Vector2.zero : s.Going, fov, roll, dt);

            // One hand free, the other with the cutter: it follows the hole round.
            bool busy = s.Cutting >= 0;
            lift = Mathf.MoveTowards(lift, busy ? 1f : 0f, dt * 5f);
            float smooth = Mathf.SmoothStep(0f, 1f, lift), run = Mathf.Sin(e.Step / 1.75f * Mathf.PI) * e.Bob;
            Vector3 rest = new Vector3(0.24f, -0.29f + run * 0.03f, 0.40f + run * 0.05f), at = rest;
            if (busy || lift > 0f)
            {
                int c = busy ? s.Cutting : lastCut;
                lastCut = c;
                // The tip of the cutter is 0.11 to the right of the hand.
                var tipAt = e.Cam.transform.InverseTransformPoint(Ring(c, s.Cut[c]));
                at = Vector3.Lerp(rest, tipAt + new Vector3(-0.11f, 0f, -0.03f), smooth);
            }
            Hold(e, cutHand, at, Vector3.Lerp(new Vector3(-24f, -14f, 0f), new Vector3(0f, 0f, 0f), smooth), 1f - smooth);
            bool prying = s.Forcing >= 0;
            if (prying) Hold(e, cutHand, new Vector3(0.12f, -0.16f, 0.46f + 0.03f * Mathf.Sin(s.Time * 21f)), new Vector3(-10f, -10f, 20f));
            Hold(e, leftHand, prying ? new Vector3(-0.14f, -0.15f, 0.48f + 0.03f * Mathf.Sin(s.Time * 21f + 1f)) : busy ? new Vector3(-0.26f, -0.20f, 0.44f) : new Vector3(-0.25f, -0.30f - run * 0.03f, 0.38f - run * 0.05f), new Vector3(busy || prying ? -42f : -18f, 16f, 8f));
            bool hands = s.Outcome != 2;
            cutHand.gameObject.SetActive(hands);
            leftHand.gameObject.SetActive(hands);

            e.Light.Goggles = goggles * 1.25f;
            float fear = Mathf.InverseLerp(9f, 2f, (s.At - s.GuardAt).magnitude);
            var p = e.Post;
            p.Rush = s.Slide > 0f ? 0.6f : s.Rush > 0f ? 0.35f : 0f;
            p.Fringe = 0.12f + 0.5f * fear + (s.Stun > 0f ? 1f : 0f);
            p.Vignette = 0.4f + 0.2f * goggles + 0.15f * fear;
            p.Dark = Color.Lerp(new Color(0.92f, 0.96f, 1.1f), new Color(0.5f, 1.15f, 0.7f), goggles);
            p.Light = Color.Lerp(new Color(1.03f, 1f, 0.97f), new Color(0.72f, 1.1f, 0.8f), goggles);
            p.Saturation = Mathf.Lerp(1.08f, 0.5f, goggles);
            p.Grain = Grain(0.45f + 0.5f * goggles);
        }
        int lastCut;

        void GuardEye(HeistState s, float dt, HeistState newest)
        {
            var e = Guard;
            var look = Mine(e, newest);
            var p = e.Post;
            bool screens = s.OnScreens;
            e.Cam.cullingMask = screens ? ~(1 << ThiefHands | 1 << GuardHands) : ~(1 << ThiefHands | 1 << GuardBody);
            p.Rush = s.Lunge > 0f ? 0.7f : 0f;
            p.Fringe = screens ? 0.7f : s.Dazed > 0f ? 1.2f : 0.12f;
            p.Vignette = screens ? 0.6f : 0.4f;
            p.Saturation = screens ? 0.12f : 1.08f;
            p.Grain = Grain(screens ? 1.1f : 0.45f);
            p.Dark = screens ? new Color(0.75f, 1f, 0.95f) : new Color(0.92f, 0.96f, 1.1f);
            p.Light = screens ? new Color(0.9f, 1.04f, 1f) : new Color(1.03f, 1f, 0.97f);
            e.Light.Goggles = screens ? 0.8f : 0f;
            if (screens)
            {
                var w = Museum.Watchers[s.Screen];
                float middle = w.Turn, limit = w.Swing + 14f;
                float yaw = middle + Mathf.Clamp(Mathf.DeltaAngle(middle, (newest ?? s).WatcherYaw[s.Screen] + look.x), -limit, limit);
                var turn = Quaternion.Euler(24f, yaw, 0f);
                e.Cam.transform.localPosition = HeistSim.Up(w.At, Museum.WatcherTall) + turn * new Vector3(0f, 0f, 0.36f);
                e.Cam.transform.localRotation = turn;
                e.Cam.fieldOfView = 62f;
                e.LastYaw = s.GuardYaw; e.LastPitch = s.GuardPitch;
                return;
            }
            float own = (newest ?? s).GuardYaw + look.x, pitch = Mathf.Clamp((newest ?? s).GuardPitch + look.y, -80f, 80f), fov = 74f, roll = 0f, tall = Rules.GuardEye;
            if (s.Lunge > 0f) { fov = 90f; tall -= 0.25f; }
            else if (s.Stumble > 0f) { tall -= 0.3f * Mathf.Clamp01(s.Stumble * 2f); roll = 6f; }
            if (s.Dazed > 0f)
            {
                float k = Mathf.Clamp01(s.Dazed);
                roll += Mathf.Sin(s.Time * 3.1f) * 11f * k;
                pitch += Mathf.Sin(s.Time * 2.3f) * 7f * k;
            }
            Carry(e, s.GuardAt, tall, own, pitch, s.Lunge > 0f ? Vector2.zero : s.GuardGoing, fov, roll, dt);

            float since = Rules.DartWait - s.DartWait;
            aim = Mathf.MoveTowards(aim, s.DartWait > 0f && since < 0.45f ? 1f : 0f, dt * 7f);
            float reload = s.DartWait > 0f && since >= 0.45f ? 0.09f * Mathf.Clamp01(s.DartWait) : 0f, grab = s.Lunge > 0f ? 1f : 0f, lower = s.Dazed > 0f ? 0.25f : 0f;
            Hold(e, torchHand, new Vector3(-0.25f + 0.1f * grab, -0.21f - lower + 0.08f * grab, 0.46f + 0.16f * grab), new Vector3(-3f - 25f * grab, 4f, 0f));
            Hold(e, gunHand, new Vector3(0.23f - 0.1f * grab, -0.22f - reload - lower + 0.03f * aim + 0.08f * grab, 0.47f - 0.07f * aim + 0.16f * grab), new Vector3(-2f - 14f * aim - 25f * grab + reload * 200f, -3f, 0f));
            torch.Glow("Light", Color.white, s.Torch ? 7f : 0f);
        }

        /// <summary>One light for both of them: it leaves the torch in the hand of the body, a little ahead of the guard's eyes.</summary>
        void Torch(HeistState s)
        {
            var turn = Quaternion.Euler(-s.GuardPitch, s.GuardYaw, 0f);
            var way = turn * Vector3.forward;
            var at = HeistSim.Up(s.GuardAt, Rules.GuardEye - 0.2f) + turn * new Vector3(-0.16f, 0f, 0.12f);
            bool on = s.Torch && !s.OnScreens;
            torchLight.enabled = on;
            torchLight.transform.localPosition = at;
            torchLight.transform.localRotation = Quaternion.LookRotation(way + turn * new Vector3(0.02f, 0.01f, 0f));
            float beam = 9f;
            torchBeam.SetActive(on);
            torchBeam.transform.localScale = new Vector3(beam * 0.62f, beam * 0.62f, beam);
            torchBeam.transform.localRotation = turn;
            torchBeam.transform.localPosition = at + way * beam * 0.5f;
        }

        // ---------------------------------------------------------------- things that happen

        void Shake(Eye e, Vector2 at, float amount, float reach, HeistState s)
        {
            float d = (at - (e == Thief ? s.At : s.GuardAt)).magnitude;
            if (d < reach) Fx.Shake(e.Cam, amount * (1f - d / reach));
        }

        void React(HeistState s, Moment m)
        {
            var at = HeistSim.Up(m.At, 0f);
            int n = Mathf.RoundToInt(m.What);
            switch (m.Kind)
            {
                case Happening.GlassCut:
                {
                    var hole = HeistSim.Up(Museum.Cases[n] + cutSide[n] * 0.42f, 1.42f);
                    Fx.Burst(root, hole, new Color(0.7f, 0.9f, 1f, 0.8f), 14, 1.6f, 0.02f, 0.7f, 9f, true, HeistSim.Up(cutSide[n], 0f) * 0.7f);
                    Fx.Flash(root, hole, new Color(1f, 0.85f, 0.6f), 4f, 1.4f, 0.3f);
                    break;
                }
                case Happening.Taken: Fx.Sparks(root, at + Vector3.up * 1.2f, new Color(1f, 0.8f, 0.35f, 1f), 16, 1.4f, 0.06f, 0.7f, -0.6f); break;
                case Happening.Spotted: Shake(Thief, s.At, 0.35f, 5f, s); break;
                case Happening.LaserTrip:
                    Fx.Flash(root, HeistSim.Up(Museum.AllDoors[n].At, 1.5f), new Color(1f, 0.1f, 0.08f), 9f, 3f, 0.6f);
                    Shake(Thief, m.At, 0.3f, 5f, s);
                    break;
                case Happening.GrilleShut:
                {
                    var foot = HeistSim.Up(Museum.AllDoors[n].At, 0.08f);
                    var along = Museum.AllDoors[n].Across ? Vector3.forward : Vector3.right;
                    for (int k = -2; k <= 2; k++) Fx.Smoke(root, foot + along * k * 0.5f, new Color(0.3f, 0.29f, 0.27f, 0.3f), 0.3f, 1.1f, 0.8f, Random.insideUnitSphere * 0.4f);
                    for (int k = -1; k <= 1; k += 2) Fx.Sparks(root, foot + along * k * 1.2f, new Color(1f, 0.7f, 0.35f, 1.2f), 7, 3f, 0.04f);
                    Shake(Thief, m.At, 0.5f, 8f, s); Shake(Guard, m.At, 0.5f, 8f, s);
                    break;
                }
                case Happening.Blackout:
                    Fx.Shake(Thief.Cam, 0.3f); Fx.Shake(Guard.Cam, 0.45f);
                    for (int k = 0; k < 2; k++) Fx.Sparks(root, HeistSim.Up(k == 0 ? s.At : s.GuardAt, 4.6f) + Random.insideUnitSphere, new Color(1f, 0.8f, 0.5f, 1.3f), 22, 2.2f, 0.06f, 1.2f, 7f);
                    break;
                case Happening.DartFired:
                    Guard.Kick -= 4f;
                    Fx.Smoke(root, HeistSim.Up(s.GuardAt, 1.55f) + HeistSim.Up(HeistSim.Heading(s.GuardYaw), 0f) * 0.7f, new Color(0.7f, 0.75f, 0.8f, 0.3f), 0.08f, 0.5f, 0.3f, Vector3.up * 0.3f);
                    break;
                case Happening.DartHit:
                    Fx.Sparks(root, at + Vector3.up * 1.1f, new Color(0.5f, 0.8f, 1f, 1.4f), 26, 3f, 0.07f, 0.6f);
                    Fx.Flash(root, at + Vector3.up * 1.1f, new Color(0.45f, 0.75f, 1f), 7f, 3f, 0.7f);
                    Fx.Shake(Thief.Cam, 0.8f);
                    break;
                case Happening.DartMissed: Fx.Sparks(root, HeistSim.Up(m.At, Mathf.Max(0.05f, m.What)), new Color(0.6f, 0.85f, 1f, 1f), 8, 2f, 0.04f); break;
                case Happening.Lunge: Shake(Guard, m.At, 0.25f, 3f, s); break;
                case Happening.Stumble:
                    Shake(Guard, m.At, 0.6f, 3f, s);
                    Fx.Smoke(root, at + Vector3.up * 0.15f, new Color(0.3f, 0.29f, 0.27f, 0.3f), 0.3f, 1.2f, 0.7f, Vector3.up * 0.2f);
                    break;
                case Happening.Flashbang:
                {
                    var c = at + Vector3.up * 1.1f;
                    Fx.Flash(root, c, Color.white, 18f, 7f, 0.9f);
                    Fx.Sparks(root, c, new Color(1f, 0.95f, 0.8f, 1.5f), 34, 6f, 0.08f, 0.6f);
                    for (int k = 0; k < 8; k++) Fx.Smoke(root, c, new Color(0.75f, 0.75f, 0.78f, 0.4f), 0.4f, 2.2f, 1.1f, Random.insideUnitSphere * 2.2f, 2f);
                    Fx.Shake(Thief.Cam, 0.8f); Fx.Shake(Guard.Cam, 1f);
                    break;
                }
                case Happening.Dropped: case Happening.PickedUp: case Happening.Recovered:
                    Fx.Sparks(root, at + Vector3.up * 0.4f, new Color(1f, 0.8f, 0.35f, 1f), 12, 1.6f, 0.05f, 0.6f, 2f); break;
                case Happening.Lockdown: Fx.Shake(Thief.Cam, 0.6f); Fx.Shake(Guard.Cam, 0.6f); break;
                case Happening.ExitForced: Shake(Thief, m.At, 0.4f, 4f, s); break;
                case Happening.Escaped: Fx.Shake(Thief.Cam, 0.7f); Fx.Flash(root, HeistSim.Up(Museum.Exits[n].At, 1.5f), new Color(0.6f, 0.75f, 1f), 14f, 4f, 1.6f); break;
                case Happening.Busted: Fx.Shake(Thief.Cam, 1f); Fx.Shake(Guard.Cam, 0.5f); break;
                case Happening.Slide: Shake(Thief, m.At, 0.15f, 2f, s); break;
            }
        }

        public void DrawHud(HeistState s) { if (cast) hud.Draw(s); }
    }
}
