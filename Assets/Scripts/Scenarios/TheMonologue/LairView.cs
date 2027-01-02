using Lair.Sim;
using Robbery;
using UnityEngine;

namespace Lair
{
    /// <summary>
    /// Everything on screen but the HUD, drawn from a LairState: the lair, its owner and its visitor are models from Blender
    /// (see LairLook), sparks, smoke and explosions are added here.
    /// </summary>
    public sealed class LairView
    {
        const float Top = 4 * Plan.Pitch;
        /// <summary>How long the mountain is shown first, and when the lift music may start.</summary>
        const float Opening = 2.2f;
        static readonly Color Spark = new Color(1f, 0.78f, 0.38f), Dust = new Color(0.62f, 0.60f, 0.58f, 0.3f), Fire = new Color(1f, 0.52f, 0.16f);
        // Where the villain's face hangs from the ceiling, floor by floor.
        static readonly Vector2[] Screens = { new Vector2(0f, 4.6f), new Vector2(1f, 2.6f), new Vector2(2f, 3.6f), new Vector2(3f, -5.5f) };

        readonly Transform root;
        readonly HeistModel shades, cat, cap, moonFace, dusk;
        readonly LairPerson hero, villain;
        readonly LairPerson[] goons = new LairPerson[Rules.Goons];
        readonly HeistModel[] guns = new HeistModel[Rules.Goons];
        readonly float[] deep = new float[Rules.Goons], shot = new float[Rules.Goons], turned = new float[Rules.Goons], ran = new float[Rules.Goons];
        readonly Renderer heroShade, villainShade, ray, rayHalo, strikeRay;
        readonly Renderer[] goonShades = new Renderer[Rules.Goons];
        readonly LairTraps traps;
        readonly LairEye[] eyes = new LairEye[2];
        readonly Camera[] cameras = new Camera[2];
        readonly PostFx[] posts = new PostFx[2];
        readonly Camera portrait; // what the screens all over the lair show
        readonly RenderTexture face;
        readonly Texture2D logo;
        readonly Material[] pictures = new Material[Screens.Length];
        readonly Transform catHead, catTail;
        readonly float[] alarms = new float[Plan.Floors];
        readonly LairAudio audio;
        readonly LairHud hud;
        int heroIs = -1; // the joiner only learns it from the first state

        LairEye.Cast where;
        int heard = -1, frame;
        float opening = Opening, heroYaw = 120f, villainYaw = 190f, wearing, burnt, sprung = 9f, startled, boom, blast;
        bool faceOn, fell;
        Doing did;

        public Camera Camera(int player) => cameras[player];
        public LairEye Eye(int player) => eyes[player];
        public LairEye.Cast Where => where;
        public float OpeningLeft => opening;

        public LairView(Transform root)
        {
            this.root = root;
            // For what isn't drawn by the lair's own shaders: debris, dust, smoke.
            Make.Atmosphere(new Color(0.62f, 0.58f, 0.66f), new Color(0.55f, 0.50f, 0.52f), new Color(0.36f, 0.32f, 0.36f), Color.black, 0f);
            LairLook.Prepare();

            LairLook.Add("Lair", root, default, 0f, true);
            LairLook.Add("Clear", root, default, 0f, true); // the tubes' glass, and the water
            traps = new LairTraps(root);
            LairLook.Add("Button", root, new Vector3(Plan.Button, Top, 0f));
            cap = LairLook.Add("ButtonCap", root, new Vector3(Plan.Button, Top + 0.96f, 0f));
            LairLook.Add("Podium", root, new Vector3(Plan.Villain, Top + Plan.Stage, 1.24f), 4f);
            LairLook.Add("Moon", root, LairEye.Moon, 0f);
            moonFace = LairLook.Add("MoonFace", root, LairEye.Moon + Vector3.back * 0.3f, 0f);
            dusk = LairLook.Add("Dusk", root);
            dusk.Shown = moonFace.Shown = false;

            hero = new LairPerson("Hero", root);
            shades = hero.Hang("Shades", "Head", hero.Made("Head") + new Vector3(0f, 1.72f * 1.84f / 1.8f - hero.Made("Head").y, 0f), Quaternion.identity);
            villain = new LairPerson("Villain", root);
            var hand = villain.Made("HandL");
            villain.Hang("Cards", "HandL", hand + new Vector3(-0.02f, -0.10f, 0.05f), Quaternion.Euler(78f, 0f, 0f));
            cat = LairLook.Add("Cat", root, new Vector3(Plan.Villain - 0.27f, Top + Plan.Stage + 1.055f, 1.2f), 168f);
            LairLook.Char(cat, 0f, 1.6f, 0.3f);
            catHead = cat.Joint("Head", new Vector3(0f, 0.27f, 0.04f));
            catTail = cat.Joint("Tail", new Vector3(-0.05f, 0.06f, -0.16f));
            for (int i = 0; i < goons.Length; i++)
            {
                goons[i] = new LairPerson("Henchman", root) { Shown = false };
                guns[i] = LairLook.Add("Gun", root);
                guns[i].Shown = false;
                goonShades[i] = LairLook.Shadow(root);
            }
            heroShade = LairLook.Shadow(root); villainShade = LairLook.Shadow(root);
            ray = LairLook.Beam(root, new Color(1f, 0.16f, 0.32f), 1f, 1.4f); strikeRay = LairLook.Beam(root, new Color(1f, 0.16f, 0.32f), 1f, 1.4f);
            rayHalo = LairLook.Halo(root, new Color(1f, 0.25f, 0.4f), 1f);
            LairLook.Shine(ray, 0f); LairLook.Shine(strikeRay, 0f); LairLook.Shine(rayHalo, 0f);

            // Screens on every floor but the last, which has a big one of its own.
            face = new RenderTexture(384, 256, 16) { name = "The villain's face", hideFlags = HideFlags.DontSave };
            logo = Resources.Load<Texture2D>("TheMonologue/Logo");
            for (int i = 0; i < Screens.Length; i++)
            {
                var m = LairLook.Add("Monitor", root, new Vector3(Screens[i].y, Screens[i].x * Plan.Pitch + 3.05f, 2.9f), Screens[i].y > 0f ? -6f : 6f);
                pictures[i] = LairLook.Picture(logo, 1.1f);
                foreach (var r in m.Renderers) if (r.name.EndsWith("_Screen")) r.sharedMaterial = pictures[i];
            }
            portrait = new GameObject("Portrait").AddComponent<Camera>();
            portrait.transform.SetParent(root, false);
            portrait.enabled = false; // it is told when: see Screen()
            portrait.targetTexture = face;
            portrait.fieldOfView = 24f; portrait.nearClipPlane = 0.1f; portrait.farClipPlane = 40f;
            portrait.clearFlags = CameraClearFlags.SolidColor; portrait.backgroundColor = Color.black;

            for (int p = 0; p < 2; p++)
            {
                cameras[p] = NewCamera(p);
                posts[p] = cameras[p].GetComponent<PostFx>();
            }
            audio = new LairAudio(root.gameObject);
            hud = new LairHud(this);
        }

        /// <summary>What was made by hand and isn't part of the scene.</summary>
        public void Dispose() { if (portrait != null) portrait.targetTexture = null; face.Release(); Object.Destroy(face); }

        static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;

        Camera NewCamera(int player)
        {
            var cam = Make.Cam(root, Make.PlayerName(player) + "'s camera", new Color(0.03f, 0.03f, 0.08f));
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 260f;
            cam.gameObject.AddComponent<PlayerView>().Player = player;
            return cam;
        }

        /// <summary>Whose colours the two wear, and who sees what.</summary>
        void Cast(int hero)
        {
            if (hero == heroIs) return;
            heroIs = hero;
            this.hero.Model.Tint(Make.PlayerColors[hero]);
            villain.Model.Tint(Make.PlayerColors[1 - hero]);
            for (int p = 0; p < 2; p++) eyes[p] = new LairEye(p == hero);
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>Starts listening over, after a picture that only filled the time until the host was heard. Whoever comes in halfway doesn't get everything from before at once.</summary>
        public void Forget() => heard = -1;

        public void Update(LairState s, float dt)
        {
            Cast(s.HeroIs);
            float moving = s.Pace > 0f ? dt : 0f;
            frame++;
            opening = s.Time > 0f || s.Outcome != 0 ? 0f : Mathf.Max(0f, opening - dt);
            sprung += moving; startled = Mathf.Max(0f, startled - moving); blast = Mathf.Max(0f, blast - moving * 1.6f);

            while (heard < s.MomentCount)
            {
                if (heard < 0) { heard = s.Time < 1f ? 0 : s.MomentCount; continue; }
                heard = Mathf.Max(heard, s.MomentCount - LairSim.Kept);
                var m = s.Moments[heard++ % LairSim.Kept];
                React(s, m);
                audio.React(s, m);
                hud.React(s, m);
            }

            traps.Update(s, moving);
            Hero(s, moving);
            Villain(s, moving);
            for (int i = 0; i < goons.Length; i++) Goon(s, i, moving);
            Cat(s);
            End(s, moving);
            Lamps(s, moving);
            Portrait(s);
            for (int p = 0; p < 2; p++) Look(s, p, dt);
            audio.Update(s, dt);
        }

        public void DrawHud(LairState s) => hud.Draw(s);

        void Look(LairState s, int who, float dt)
        {
            var e = eyes[who];
            var cam = cameras[who];
            // Before the first picture a camera doesn't know its shape yet.
            float aspect = GameManager.ViewportFor(who) is Rect r ? r.width * UnityEngine.Screen.width / Mathf.Max(1f, r.height * UnityEngine.Screen.height) : 1f;
            e.Update(s, where, opening, aspect, dt);
            cam.transform.localPosition = e.At;
            cam.transform.localRotation = Quaternion.LookRotation(e.Look - e.At) * Quaternion.Euler(0f, 0f, e.Roll);
            cam.fieldOfView = e.Fov;
            if (e.Spying) posts[who].Set(Linear ? 0.5f : 0.3f, 0.95f, 0.5f, 0.62f, 0.3f);
            else if (e.Film) posts[who].Set(Linear ? 0.8f : 0.5f, Linear ? 0.85f : 0.95f, 0.45f, 1.12f, 0.3f);
            else posts[who].Set(Linear ? 0.7f : 0.42f, Linear ? 0.85f : 0.95f, 0.3f, 1.1f, 0.2f);
            if (GameManager.ViewportFor(who).HasValue) { traps.Face(cam.transform.rotation); rayHalo.transform.rotation = cam.transform.rotation; }
        }

        // ---------------------------------------------------------------- the hero

        /// <summary>How far up a tube he is after so many seconds, 0 to 1.</summary>
        static float Ride(float t) { t = Mathf.Clamp01((t - 0.25f) / (Rules.TubeTime - 0.4f)); return t * t * (3f - 2f * t); }
        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        void Hero(LairState s, float dt)
        {
            var h = s.Hero;
            var at = new Vector3(h.X, s.Height, 0f);
            string move = "stand", above = null;
            float time = -1f, aboveTime = -1f, quick = 1f, blend = 0.1f, want = h.Facing * 120f, tall = 1f;
            bool air = !h.Grounded, runs = Mathf.Abs(h.Speed) > 0.8f;
            if (h.Doing != did) { fell = did == Doing.Falling || did == Doing.Thrown; did = h.Doing; }
            switch (h.Doing)
            {
                case Doing.Free: case Doing.Punch:
                    if (air) { move = "jump"; time = Mathf.Clamp01(0.5f - 0.5f * h.Rise / Rules.Leap) * LairPerson.Lasts("jump"); }
                    else if (runs) { move = "run"; quick = Mathf.Max(0.55f, Mathf.Abs(h.Speed) / Rules.Pace); want = h.Facing * 110f; }
                    if (h.Doing == Doing.Free) break;
                    // With his legs still running, or in the air.
                    want = h.Facing * 105f; blend = 0.06f;
                    if (air || runs) { above = "punch"; aboveTime = h.Since; } else { move = "punch"; time = h.Since; }
                    break;
                case Doing.Slide: move = "slide"; time = h.Since; blend = 0.06f; want = h.Facing * 105f; break;
                case Doing.Tube: move = "up"; at.y = (h.Floor + Ride(h.Since)) * Plan.Pitch; want = 180f + 25f * Mathf.Sin(h.Since * 5f); break;
                case Doing.Falling: case Doing.Thrown: move = "flail"; quick = 1.3f; break;
                case Doing.Down: move = fell ? "getup" : "floored"; time = h.Since / Rules.GetUp * LairPerson.Lasts(move); blend = fell ? 0.1f : 0.05f; want = h.Facing * 135f; break; // out of the air, or off his feet
                case Doing.Flat:
                    // Rolled out like pastry, until he pops up again.
                    float up = (h.Since - 1.75f) / 0.4f;
                    tall = up <= 0f ? 0.055f : Mathf.LerpUnclamped(0.055f, 1f, 1f - Mathf.Exp(-6f * up) * Mathf.Cos(up * 11f));
                    want = 180f;
                    break;
                case Doing.Hot: move = "hot"; blend = 0.05f; want = h.Facing * 110f; break;
                case Doing.Cool: move = "cool"; time = h.Since / Rules.CoolTime * LairPerson.Lasts("cool"); want = h.Facing * 160f; break;
                case Doing.Slam: move = "slam"; time = h.Since * 1.5f; want = 95f; break;
            }
            hero.Gaze = Vector2.zero; hero.Mouth = 0f;
            if (s.Outcome == 2) { move = "nooo"; time = -1f; at.y = h.Floor * Plan.Pitch; want = 180f; tall = 1f; hero.Mouth = 1f; }
            else if (s.Outcome == 1 && !s.Late && s.Over > LairEye.Cut2)
            {
                // Cool people don't look at explosions.
                move = "strut"; time = -1f;
                at = new Vector3(Plan.Button - 1.1f - 1.3f * (s.Over - LairEye.Cut2), Top, -0.15f);
                want = -90f; heroYaw = -90f; wearing = 1f;
            }
            else if (s.Late && s.Over > 1.5f) { move = "cool"; time = (s.Over - 1.5f) * 1.2f; want = 165f; at.y = h.Floor * Plan.Pitch; if (s.Over > 2f) wearing = 1f; tall = 1f; }

            float turn = Mathf.DeltaAngle(0f, want);
            // Always round by the front: nobody wants to see his back.
            float a = Mathf.Repeat(heroYaw, 360f), b = Mathf.Repeat(turn, 360f);
            heroYaw = Mathf.MoveTowards(a, b, dt * 1300f);
            hero.Tall = tall;
            if (h.Doing == Doing.Cool && h.Since > 0.42f && h.Since < 0.85f) hero.Mouth = 0.35f + 0.35f * Mathf.Sin(h.Since * 40f);
            hero.Air = air || move == "flail" || move == "up";
            hero.Update(move, time, at, heroYaw, dt, quick, blend, above, aboveTime);

            // The glasses stay on until something happens to his face.
            if (h.Doing == Doing.Cool && h.Since > 0.3f) wearing = 3.5f;
            else if (h.Busy && h.Doing != Doing.Tube && h.Doing != Doing.Slam && s.Outcome == 0) wearing = 0f;
            wearing = Mathf.Max(0f, wearing - (s.Outcome == 0 ? dt : 0f));
            shades.Shown = wearing > 0f;

            burnt = h.Doing == Doing.Hot ? 0.75f : Mathf.Max(0f, burnt - dt * 0.3f);
            LairLook.Char(hero.Model, burnt * 0.8f, h.Safe > 0f && !h.Busy && s.Outcome == 0 ? 1.4f + 1.6f * Mathf.Abs(Mathf.Sin(s.Time * 14f)) : 1.4f, 0.35f);
            if (h.Doing == Doing.Hot && s.Outcome == 0 && dt > 0f)
            {
                var seat = hero.HipsAt + new Vector3(-h.Facing * 0.12f, -0.05f, 0f);
                for (int i = 0; i < 3; i++) Fx.Ember(root, seat + Random.insideUnitSphere * 0.12f, Random.value < 0.5f ? Fire : new Color(1f, 0.82f, 0.3f), Random.Range(0.12f, 0.3f), 0.35f, new Vector3(-h.Speed * 0.1f, 1.6f, 0f) + Random.insideUnitSphere * 0.5f, -3f);
                if (frame % 3 == 0) Fx.Smoke(root, seat, new Color(0.13f, 0.12f, 0.12f, 0.5f), 0.15f, 0.8f, 0.9f, new Vector3(0f, 1.2f, 0f));
            }
            else if (h.Doing == Doing.Slide && dt > 0f && frame % 2 == 0) Fx.Smoke(root, root.position + at + new Vector3(-h.Facing * 0.2f, 0.06f, -0.1f), Dust, 0.12f, 0.5f, 0.4f, new Vector3(-h.Facing * 0.6f, 0.4f, 0f));

            float over = h.Doing == Doing.Tube ? 9f : at.y - Mathf.Round((at.y - 0.01f) / Plan.Pitch) * Plan.Pitch;
            LairLook.Lay(heroShade, new Vector3(at.x, Mathf.Floor(at.y / Plan.Pitch + 0.02f) * Plan.Pitch, 0f), Mathf.Max(0f, over), 1.05f / Mathf.Max(0.6f, tall), h.Doing != Doing.Falling);
            where.Hero = at; where.HeroHead = root.InverseTransformPoint(hero.HeadAt);
        }

        // ---------------------------------------------------------------- the villain

        static readonly string[] Moods = { "read", "grand", "fist", "point", "scheme", "cackle" };
        static readonly float[] Frowns = { 0.1f, -0.4f, 1f, 0.8f, 0.6f, -0.7f };

        /// <summary>How far he is into a sentence, in syllables. The mouth and the voice go by it.</summary>
        public static float Syllables(LairState s) => s.Villain.Into * (s.Line.Mood == Mood.Cackle && s.Villain.Into > 0.7f ? 6.4f : 5.4f);

        void Villain(LairState s, float dt)
        {
            var v = s.Villain;
            string move = "look";
            float time = -1f, want = 196f, frown = 0.3f, mouth = 0f;
            villain.Gaze = Vector2.zero;
            if (s.Outcome == 2) { move = "triumph"; frown = -0.8f; mouth = 0.8f; want = 185f; }
            else if (s.Outcome == 1) { move = s.Late && s.Over < 0.8f ? "lost" : "doom"; frown = -1f; mouth = 1f; want = s.Over < LairEye.Cut1 && !s.Late ? 225f : 184f; }
            else if (v.Lost > 0f) { move = "lost"; frown = -0.8f; mouth = 0.25f + 0.25f * Mathf.Sin(s.Time * 21f); want = 186f; }
            else if (v.Talking)
            {
                int mood = (int)s.Line.Mood;
                move = Moods[mood]; frown = Frowns[mood];
                want = mood == (int)Mood.Scheme ? 176f : 188f;
                if (v.Talk > Rules.Lead) { float k = Syllables(s) % 1f; mouth = (mood == (int)Mood.Cackle ? 1f : mood == (int)Mood.Read ? 0.55f : 0.8f) * Mathf.Sin(Mathf.PI * k); }
            }
            else if (sprung < 0.42f) { move = "spring"; time = sprung; want = 206f; }
            else villain.Gaze = new Vector2(0f, 10f);
            villainYaw = Mathf.Lerp(villainYaw, want, 1f - Mathf.Exp(-7f * dt));
            villain.Mouth = Mathf.Lerp(villain.Mouth, mouth, 1f - Mathf.Exp(-30f * Mathf.Max(dt, 0.001f)));
            villain.Frown = Mathf.Lerp(villain.Frown, frown, 1f - Mathf.Exp(-9f * dt));
            var at = new Vector3(Plan.Villain, Top + Plan.Stage, Plan.VillainZ + 0.05f);
            villain.Update(move, time, at, villainYaw, dt, 1f, 0.22f);
            LairLook.Lay(villainShade, at, 0f, 1.2f, true);
            where.Villain = at; where.VillainHead = root.InverseTransformPoint(villain.HeadAt);
        }

        /// <summary>Fluffy. She has heard it all before.</summary>
        void Cat(LairState s)
        {
            float t = Time.time, slow = Mathf.Sin(t * 0.37f) + Mathf.Sin(t * 0.23f + 2f);
            float yaw = Mathf.Clamp(slow * 30f, -45f, 45f), nod = 4f * Mathf.Sin(t * 0.5f);
            if (startled > 0f) { yaw = Mathf.Lerp(yaw, 150f, Smooth(Mathf.Min(startled, 1.8f - startled) * 5f)); nod = -14f; } // and looks at him
            catHead.localRotation = Quaternion.Euler(nod, yaw, 0f);
            catTail.localRotation = Quaternion.Euler(0f, 9f * Mathf.Sin(t * 1.9f) * Mathf.Sin(t * 0.7f), 0f);
        }

        // ---------------------------------------------------------------- the henchmen

        void Goon(LairState s, int i, float dt)
        {
            var g = s.Goons[i];
            var p = goons[i];
            bool here = g.Doing != GoonDoing.Gone && !(g.Doing == GoonDoing.Enter && g.Since < 0f);
            if (p.Shown && !here)
            {
                for (int k = 0; k < 7; k++) Fx.Smoke(root, p.HipsAt + Random.insideUnitSphere * 0.3f, new Color(0.85f, 0.85f, 0.9f, 0.35f), 0.3f, 1f, 0.5f, Random.insideUnitSphere);
            }
            if (!p.Shown && here) { deep[i] = 4.9f; turned[i] = 180f; ran[i] = g.X; }
            p.Shown = here;
            guns[i].Shown = here;
            LairLook.Lay(goonShades[i], new Vector3(g.X, g.Floor * Plan.Pitch, deep[i]), 0f, 1.05f, here && deep[i] < 4f);
            if (!here) return;
            shot[i] += dt;
            float lane = i % 2 * 0.5f - 0.05f;
            deep[i] = Mathf.MoveTowards(deep[i], lane, dt * (g.Doing == GoonDoing.Out ? 0f : 5f));
            var at = new Vector3(g.X, g.Floor * Plan.Pitch, deep[i]);
            string move = "aim";
            float time = -1f, yaw = g.Facing * 118f, blend = 0.1f, quick = 1f;
            bool coming = deep[i] > lane + 0.4f;
            if (g.Doing == GoonDoing.Out)
            {
                // Off his feet, and backwards.
                float t = Mathf.Clamp01(g.Since / 0.45f);
                move = "ko"; time = g.Since; blend = 0.04f;
                at.x -= g.Facing * 1.5f * (1f - (1f - t) * (1f - t)); at.y += 0.9f * 4f * t * (1f - t) * 0.6f;
            }
            else if (s.Outcome != 0) { move = s.Outcome == 1 ? "panic" : "bored"; if (s.Outcome == 1) { at.x += (Mathf.Sin(s.Over * 2.2f + i * 2f) - Mathf.Sin(i * 2f)) * 1.6f; yaw = Mathf.Cos(s.Over * 2.2f + i * 2f) > 0f ? 110f : -110f; } }
            else if (g.Doing == GoonDoing.Bash) { move = "bash"; time = g.Since; blend = 0.05f; }
            else if (coming || g.Doing == GoonDoing.Walk || g.Doing == GoonDoing.Enter) { move = "charge"; if (coming) yaw = 180f - g.Facing * 25f; }
            else if (s.Hero.Floor != g.Floor || s.Hero.Doing == Doing.Tube) move = "bored";
            else if (shot[i] < 0.18f) { move = "shoot"; blend = 0.02f; }
            // As fast as their feet go; and round by the front, as he does.
            if (move == "charge" && dt > 0f) quick = coming ? 1.6f : Mathf.Clamp(Mathf.Abs(at.x - ran[i]) / dt / Rules.GoonPace, 0.5f, 1.6f);
            ran[i] = at.x;
            turned[i] = Mathf.MoveTowards(turned[i], Mathf.Repeat(yaw, 360f), dt * 900f);
            p.Update(move, time, at, turned[i], dt, quick, blend);
            Vector3 right = p.Fist(true), left = p.Fist(false);
            var way = move == "ko" || move == "panic" ? p.Knuckles(true) : left - right;
            if (way.sqrMagnitude < 1e-4f) way = Vector3.right;
            guns[i].Root.SetPositionAndRotation(right, Quaternion.LookRotation(way, Vector3.up));
        }

        // ---------------------------------------------------------------- light

        void Lamps(LairState s, float dt)
        {
            for (int f = 0; f < alarms.Length; f++)
            {
                float want = 0f;
                for (int k = 0; k < Plan.PerFloor; k++)
                {
                    var t = s.Traps[f * Plan.PerFloor + k];
                    if (t.Phase == Phase.Warn || t.Phase == Phase.Strike && t.Since < 0.8f) want = 1f;
                }
                if (s.Outcome == 1 && !s.Late) want = 1f;
                alarms[f] = Mathf.MoveTowards(alarms[f], want, dt * (want > alarms[f] ? 7f : 1.6f));
            }
            var fire = Fire * (blast * blast * (0.8f + 0.2f * Mathf.Sin(s.Time * 47f)));
            if (s.Late) fire = Mathf.Repeat(s.Over * 2.6f, 1f) < 0.5f ? new Color(0.05f, 0.12f, 0.9f) : new Color(0.8f, 0.04f, 0.04f); // they brought their own lamps
            else if (s.Outcome == 2) fire = new Color(1.1f, 0.12f, 0.3f) * Mathf.Clamp01((s.Over - LairEye.Shot2) * 3f);
            float lamps = s.Outcome == 1 && !s.Late ? 0.75f + 0.25f * Mathf.Sin(s.Over * 31f) * Mathf.Sin(s.Over * 13f) : s.Outcome == 2 ? 1f - 0.6f * Mathf.Clamp01(s.Over * 0.6f) : 1f;
            LairLook.Light(lamps, fire, alarms);
        }

        /// <summary>His face on every screen in the building, while he talks.</summary>
        void Portrait(LairState s)
        {
            bool on = s.Outcome == 0 && (s.Villain.Talking || s.Villain.Lost > 0f);
            if (on != faceOn)
            {
                faceOn = on;
                foreach (var m in pictures) m.SetTexture("_Main", on ? (Texture)face : logo);
                frame = 0;
            }
            if (!on || frame % 3 != 0) return;
            var head = new Vector3(Plan.Villain, Top + Plan.Stage + 1.80f, Plan.VillainZ);
            portrait.transform.localPosition = head + new Vector3(0.25f, -0.1f, -1.9f);
            portrait.transform.localRotation = Quaternion.LookRotation(Vector3.Lerp(head, where.VillainHead, 0.5f) - portrait.transform.localPosition + Vector3.down * 0.03f);
            portrait.Render();
        }

        // ---------------------------------------------------------------- how it ends

        void End(LairState s, float dt)
        {
            float t = s.Over;
            cap.Root.localPosition = new Vector3(Plan.Button, Top + 0.96f - (s.Outcome == 1 && !s.Late && s.Hero.Since > 0.18f ? 0.075f : 0f), 0f);
            if (s.Outcome == 1 && !s.Late && t > LairEye.Cut2 - 0.05f && dt > 0f && t < 9f)
            {
                boom -= dt;
                if (boom <= 0f)
                {
                    boom = Random.Range(0.16f, 0.42f);
                    Explode(new Vector3(Random.Range(9.8f, 14.6f), Top + Random.Range(0.6f, 3.6f), Random.Range(0.8f, 3f)), Random.Range(0.8f, 1.5f));
                }
            }
            bool fires = s.Outcome == 2 && t > LairEye.Shot2 - 0.1f;
            float power = fires ? Mathf.Clamp01((t - LairEye.Shot2) * 5f) * (1.5f + 0.25f * Mathf.Sin(t * 40f)) : 0f;
            LairLook.Shine(ray, power);
            if (fires) LairLook.Stretch(ray, LairEye.Muzzle, LairEye.Muzzle + Vector3.up * 130f, 2.4f);
            // Off a satellite, and down on the moon.
            float down = fires ? Mathf.Clamp01((t - LairEye.Shot2 - 0.55f) * 6f) : 0f, carved = t - LairEye.Shot2 - 1.1f;
            LairLook.Shine(strikeRay, power * down * (carved > 1.2f ? Mathf.Clamp01(1f - (carved - 1.2f) * 3f) : 1f));
            if (down > 0f)
            {
                // The point draws the picture.
                var point = LairEye.Moon + new Vector3(Mathf.Sin(t * 23f), Mathf.Cos(t * 17f), 0f) * 2.4f;
                var sky = LairEye.Moon + new Vector3(-26f, 70f, -10f);
                LairLook.Stretch(strikeRay, sky, Vector3.Lerp(sky, point, down), 1.6f);
                rayHalo.transform.localPosition = point + Vector3.back;
                rayHalo.transform.localScale = Vector3.one * (5f + Mathf.Sin(t * 50f));
            }
            LairLook.Shine(rayHalo, power * down * (carved > 1.2f ? 0f : 1f));
            dusk.Shown = fires;
            moonFace.Shown = fires && carved > 0.3f;
            if (fires && carved > 0.3f) moonFace.Glow("Body", Color.Lerp(new Color(1f, 0.45f, 0.4f), new Color(0.33f, 0.2f, 0.3f), Mathf.Clamp01((carved - 0.3f) / 1.4f)), 1f);
        }

        void Explode(Vector3 at, float big)
        {
            at = root.TransformPoint(at);
            Fx.Fireball(root, at, new Color(1f, 0.78f, 0.35f, 0.9f), 0.25f * big, 1.5f * big, 0.28f);
            for (int i = 0; i < 6; i++) Fx.Smoke(root, at + Random.insideUnitSphere * 0.4f * big, i < 3 ? new Color(1f, 0.45f, 0.1f, 0.75f) : new Color(0.12f, 0.1f, 0.1f, 0.7f), 0.6f * big, 2.3f * big, i < 3 ? 0.4f : 1.1f, Random.insideUnitSphere * 2f + Vector3.up * 1.4f);
            Fx.Sparks(root, at, Spark, 14, 9f * big, 0.12f, 0.8f);
            Fx.Burst(root, at, new Color(0.3f, 0.28f, 0.34f), 7, 8f * big, 0.16f, 1.1f);
            Fx.Flash(root, at, new Color(1f, 0.6f, 0.25f), 9f, 2.4f, 0.3f);
            blast = 1f;
            audio.Boom(big);
            Shake(0.28f * big);
        }

        // ---------------------------------------------------------------- the news

        void Shake(float much, int floor = -1)
        {
            for (int p = 0; p < 2; p++)
            {
                if (!GameManager.ViewportFor(p).HasValue) continue;
                bool close = floor < 0 || p == heroIs || eyes[p].Spying;
                Fx.Shake(cameras[p], close ? much : much * 0.3f); // the villain only feels a tremor in his lectern
            }
        }

        void React(LairState s, Moment m)
        {
            var at = root.position + new Vector3(m.X, m.Floor * Plan.Pitch, 0f);
            switch (m.Kind)
            {
                case Happening.Jump: for (int i = 0; i < 3; i++) Fx.Smoke(root, at + Vector3.up * 0.05f, Dust, 0.12f, 0.45f, 0.35f, new Vector3(Random.Range(-1f, 1f), 0.4f, 0f)); break;
                case Happening.Land:
                    int puffs = m.What == 1 ? 12 : 4;
                    for (int i = 0; i < puffs; i++) Fx.Smoke(root, at + Vector3.up * 0.06f, Dust, 0.2f, m.What == 1 ? 1f : 0.5f, 0.5f, new Vector3(Random.Range(-1f, 1f) * (m.What == 1 ? 3f : 1.4f), 0.5f, Random.Range(-1f, 0f)), 2.5f);
                    if (m.What == 1) Shake(0.35f, m.Floor);
                    break;
                case Happening.Spring: sprung = 0f; break;
                case Happening.Strike:
                    var kind = Plan.Kind(m.What);
                    traps.Struck(kind, m.X, m.Floor);
                    Shake(kind == Trap.Press ? 0.42f : kind == Trap.Henchmen ? 0f : 0.14f, m.Floor);
                    break;
                case Happening.Caught:
                    var kindly = (Trap)m.What;
                    if (kindly == Trap.Sharks) traps.Splash(root.position + new Vector3(m.X, -0.8f, 0f), 1.3f);
                    if (kindly == Trap.Laser) { Fx.Sparks(root, hero.HipsAt, Fire, 18, 5f, 0.14f); Fx.Flash(root, hero.HipsAt, Fire, 5f, 2f, 0.3f); }
                    if (kindly == Trap.Henchmen) Fx.Sparks(root, hero.ChestAt, new Color(1f, 0.9f, 0.6f), 9, 4f, 0.1f);
                    Shake(0.3f, m.Floor);
                    break;
                case Happening.Knock:
                    var chest = goons[m.What].ChestAt;
                    Fx.Sparks(root, chest, new Color(1f, 0.92f, 0.55f), 12, 5f, 0.13f, 0.4f, 4f);
                    Fx.Shockwave(root, chest, new Color(1f, 1f, 1f, 0.4f), 0.1f, 0.8f, 0.18f);
                    Shake(0.2f, m.Floor);
                    break;
                case Happening.Shot:
                {
                    int g = m.What >> 1;
                    shot[g] = 0f;
                    var gun = guns[g].Root;
                    var muzzle = gun.position + gun.forward * 0.5f + gun.up * 0.055f;
                    bool struck = (m.What & 1) != 0;
                    var aim = hero.ChestAt - muzzle;
                    // Over his head, past his ears, into the furniture.
                    var end = struck ? hero.ChestAt : hero.ChestAt + aim.normalized * Random.Range(1.5f, 4f) + new Vector3(0f, Random.Range(0.35f, 1.5f) * (Random.value < 0.75f ? 1f : -0.6f), Random.Range(-0.3f, 1.2f));
                    Fx.Tracer(root, muzzle, end, new Color(1f, 0.86f, 0.5f), 0.035f, 0.07f);
                    Fx.Ember(root, muzzle, new Color(1f, 0.8f, 0.4f), 0.4f, 0.07f, gun.forward);
                    Fx.Sparks(root, end, Spark, 5, 3.5f, 0.07f, 0.35f);
                    break;
                }
                case Happening.Bash: if (m.What == 1) Fx.Sparks(root, hero.HeadAt, new Color(1f, 0.95f, 0.7f), 10, 4f, 0.12f); break;
                case Happening.Tube: for (int i = 0; i < 8; i++) Fx.Smoke(root, at + new Vector3(Random.Range(-0.5f, 0.5f), 0.1f, 0f), new Color(0.8f, 0.95f, 1f, 0.3f), 0.2f, 0.9f, 0.7f, new Vector3(0f, Random.Range(3f, 8f), 0f), 1.5f); break;
                case Happening.Quip: startled = 1.8f; break;
                case Happening.Stopped:
                    if (m.What == 1) break;
                    Fx.Sparks(root, root.position + new Vector3(Plan.Button, Top + 1.05f, 0f), new Color(1f, 0.4f, 0.3f), 16, 4f, 0.1f);
                    Shake(0.35f);
                    break;
                case Happening.Fired: Shake(0.5f); break;
            }
        }
    }
}
