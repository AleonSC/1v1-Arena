using System.Collections.Generic;
using Pursuit.Sim;
using UnityEngine;

namespace Pursuit
{
    /// <summary>Tells the view whose camera is about to draw.</summary>
    public sealed class GetawayLens : MonoBehaviour
    {
        public System.Action Before;
        void OnPreCull() => Before?.Invoke();
    }

    /// <summary>Clears up what was made by hand once the round's scene goes.</summary>
    public sealed class GetawayEnd : MonoBehaviour
    {
        public System.Action Then;
        void OnDestroy() => Then?.Invoke();
    }

    /// <summary>
    /// Everything on screen but the HUD, drawn from a GetawayState: the two cars and the traffic, what the gadgets do, the loot and
    /// the ways out. The light is GetawayNight's, the city GetawayCity's, smoke and sparks are GetawayBits'.
    /// </summary>
    public sealed class GetawayView
    {
        const int Cop = Rules.Cop, Robber = Rules.Robber;
        static readonly Color gold = new Color(1f, 0.70f, 0.20f), green = new Color(0.22f, 1f, 0.42f), alarm = new Color(1f, 0.16f, 0.10f), headlamp = new Color(1f, 0.90f, 0.72f), red = new Color(1f, 0.05f, 0.04f), blue = new Color(0.06f, 0.20f, 1f);
        static readonly Color steam = new Color(0.62f, 0.66f, 0.74f, 0.20f), rubber = new Color(0.72f, 0.72f, 0.75f, 0.26f), black = new Color(0.05f, 0.05f, 0.055f, 0.6f);
        /// <summary>Where warm air comes out of the ground.</summary>
        static readonly Vector2[] vents = { new Vector2(-71.5f, -30f), new Vector2(3.5f, 38f), new Vector2(64.5f, -100f), new Vector2(-139f, 60f), new Vector2(132.5f, 38f), new Vector2(30f, 71.5f), new Vector2(-100f, -64.5f), new Vector2(100f, -139.5f), new Vector2(-30f, 139.5f), new Vector2(160f, -4f) };

        readonly int cop;
        readonly Transform root;
        readonly Camera[] cams = new Camera[2];
        readonly PostFx[] posts = new PostFx[2];
        readonly GetawayEye[] eyes = { new GetawayEye(), new GetawayEye() }; // by player
        readonly GetawayNight night;
        readonly GetawayCity city;
        readonly GetawayBits bits;
        readonly GetawayGuide[] guides = new GetawayGuide[2]; // by car
        readonly GetawayAudio audio;
        readonly GetawayHud hud;

        readonly GetawayRig police, robber, mask;
        readonly GetawayRig[] others = new GetawayRig[Rules.Traffic], blocks = new GetawayRig[2];
        readonly Transform plank, heli, rotor, tail, lamp;
        readonly Transform[] strips = new Transform[ChaseSim.Strips], bags = new Transform[City.Sites.Length];
        readonly float[] slow = new float[Rules.Traffic], brakes = new float[Rules.Traffic], braking = new float[2], was = new float[2], sprayed = new float[4];

        GetawayState now = new GetawayState();
        int heard = -1, blockAt = -1;
        float clock, over, blockIn, turned, heliUp, smoking, puffs, steaming, flash;
        bool plankDown;
        Vector2 heliWas, heliGoing, heliFrom = new Vector2(-0.5f, -0.86f);
        Vector3 heliAt, flashAt;
        Color flashColor;
        readonly Vector3[] near = new Vector3[2], nearGoing = new Vector3[2];

        public GetawayView(Transform root, int cop)
        {
            this.root = root;
            this.cop = cop;
            night = new GetawayNight(root);
            city = new GetawayCity(root);
            bits = new GetawayBits(root);

            police = new GetawayRig("Police", root);
            robber = new GetawayRig("Robber", root);
            mask = new GetawayRig("Taxi", root);
            mask.Show(false);
            for (int i = 0; i < others.Length; i++) others[i] = new GetawayRig(Kind(i), root);
            for (int i = 0; i < 2; i++) { blocks[i] = new GetawayRig("Police", root); blocks[i].Show(false); }
            plank = Hold("Props", "Plank");
            for (int i = 0; i < strips.Length; i++) strips[i] = Hold("Props", "Spikes");
            for (int i = 0; i < bags.Length; i++) bags[i] = Hold("Cars", "Bag");

            heli = GetawayLook.Joint("Helicopter", root);
            GetawayLook.Part("Heli", "Heli", heli);
            rotor = GetawayLook.Joint("Rotor", heli, new Vector3(0f, 1.75f, -0.12f));
            GetawayLook.Part("Heli", "Rotor", rotor);
            tail = GetawayLook.Joint("Tail", heli, new Vector3(-0.12f, 1.2f, -5.5f));
            GetawayLook.Part("Heli", "TailRotor", tail);
            lamp = GetawayLook.Joint("Lamp", heli, new Vector3(0f, -1.05f, 1.5f));
            GetawayLook.Part("Heli", "Searchlight", lamp);
            heli.gameObject.SetActive(false);

            for (int i = 0; i < 2; i++)
            {
                guides[i] = new GetawayGuide(i, root);
                int player = i;
                var cam = cams[i] = Make.Cam(root, i == cop ? "Behind the cop" : "Behind the robber", Color.black);
                cam.nearClipPlane = 0.2f;
                cam.farClipPlane = 1700f;
                cam.gameObject.AddComponent<PlayerView>().Player = i;
                cam.gameObject.AddComponent<GetawayLens>().Before = () => Seen(player);
                var post = posts[i] = cam.GetComponent<PostFx>();
                post.Set(Linear ? 0.62f : 0.50f, Linear ? 0.75f : 0.72f, 0.30f, 1.08f, 0.10f);
            }
            audio = new GetawayAudio(root.gameObject);
            hud = new GetawayHud(OnScreen, guides);
            root.gameObject.AddComponent<GetawayEnd>().Then = () => { night.Drop(); city.Drop(); bits.Drop(); guides[0].Drop(); guides[1].Drop(); };
        }

        static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;
        static Vector3 V(Vector2 p, float high = 0f) => new Vector3(p.x, high, p.y);
        static string Kind(int i) { int look = Look(i); return look == 0 ? "Taxi" : look == 6 ? "Van" : look % 2 == 0 ? "Coupe" : "Saloon"; }
        static int Look(int i) => i < 5 ? 0 : 1 + (i - 5) % 6; // the same as in Driver

        Transform Hold(string file, string part)
        {
            var j = GetawayLook.Joint(part, root);
            GetawayLook.Part(file, part, j);
            j.gameObject.SetActive(false);
            return j;
        }

        static void Show(Transform t, bool on) { if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }

        /// <summary>Where on a player's part of the screen a spot is, from 0 to 1, y down. False if it's behind them.</summary>
        bool OnScreen(int player, Vector3 at, out Vector2 where)
        {
            var q = cams[player].WorldToViewportPoint(at);
            where = new Vector2(q.x, 1f - q.y);
            return q.z > 0f;
        }

        public void DrawHud(GetawayState s) => hud.Draw(s, over);

        // ---------------------------------------------------------------- every frame

        /// <summary>ready: the countdown has begun. far: this is the joiner's picture, whose clock doesn't know of slow motion.</summary>
        public void Update(GetawayState s, bool ready, bool far, float dt)
        {
            now = s;
            float going = s.Pace <= 0f ? 0f : far ? dt * Mathf.Min(1f, s.Pace) : dt;
            clock += dt;
            if (s.Outcome != Ending.None) over += going;

            night.Begin(clock);
            bits.Begin();
            Players(s, going);
            Traffic(s, going);
            Gadgets(s, going);
            Helicopter(s, going);
            Loot(s);

            // Only now, so that whatever flies off starts where things are.
            if (heard < 0 || s.MomentCount < heard) heard = s.MomentCount;
            for (int n = Mathf.Max(heard, s.MomentCount - ChaseSim.Kept); n < s.MomentCount; n++)
            {
                var m = s.Moments[n % ChaseSim.Kept];
                React(s, m);
                audio.React(s, m);
                hud.React(s, m);
            }
            heard = s.MomentCount;
            city.Update(s, going);
            Fumes(s, going);
            Cameras(s, ready, going, dt);

            flash = Mathf.MoveTowards(flash * Mathf.Exp(-7f * going), 0f, going * 0.2f);
            night.Flare(flashAt, 24f, flashColor, flash);
            Shining(s);

            int count = 0;
            for (int i = 0; i < 2; i++) if (GameManager.ViewportFor(i).HasValue) { near[count] = eyes[i].At; nearGoing[count++] = V(s.Rides[s.CarOf(i)].Going); }
            bits.Update(clock, dt, near, nearGoing, count);
            for (int i = 0; i < 2; i++) guides[i].Update(s, going);
            bits.Done();
            night.Done(s);
            audio.Update(s, eyes, over, ready, dt);
        }

        GetawayRig Shown(GetawayState s, int car) => car == Cop ? police : s.Disguise > 0f ? mask : robber;

        void Players(GetawayState s, float dt)
        {
            bool masked = s.Disguise > 0f;
            robber.Show(!masked);
            mask.Show(masked);
            for (int i = 0; i < 2; i++)
            {
                var r = s.Rides[i];
                // In the water it bobs, and goes down by the nose.
                float deep = r.Wet > 0f ? Mathf.Clamp01((Rules.SplashTime - r.Wet) * 1.2f) : 0f;
                var wild = new Vector2(deep * (13f + 3f * Mathf.Sin(clock * 3f)), deep * 7f * Mathf.Sin(clock * 2.3f));
                float high = r.High;
                if (i == Robber && s.Outcome == Ending.Wrecked) { high += 1.3f * Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(over / 0.7f) * Mathf.PI)); wild.y += 14f * Mathf.Sin(Mathf.Clamp01(over / 0.7f) * Mathf.PI); }
                if (i == Cop) police.Place(r.At, r.Yaw, high, r.Going, r.Rising, r.Flying, r.Wheel, r.Flat, wild, dt);
                else { robber.Place(r.At, r.Yaw, high, r.Going, r.Rising, r.Flying, r.Wheel, r.Flat, wild, dt); mask.Place(r.At, r.Yaw, high, r.Going, r.Rising, r.Flying, r.Wheel, r.Flat, wild, dt); }

                float forward = r.Forward;
                if (dt > 0f)
                {
                    bool stopping = r.Throttle < 0.05f && (was[i] - forward) / dt > 6f && forward > 1f;
                    braking[i] = Mathf.MoveTowards(braking[i], stopping || r.Drifting ? 1f : 0f, dt * 9f);
                    was[i] = Mathf.Lerp(was[i], forward, 1f - Mathf.Exp(-20f * dt));
                }
                if (r.High > -1f) bits.Shade(new Vector3(r.At.x, City.Ground(r.At) + City.Kerb(r.At) + 0.03f, r.At.y), r.Yaw, 1.75f, 3.1f, 0.80f * Mathf.Clamp01(1f - (r.High - City.Ground(r.At)) * 0.35f));
            }

            // Lamps, and the siren.
            var cops = s.Rides[Cop];
            bool dead = cops.Dead > 0f;
            Vector2 beat = dead ? Vector2.zero : GetawayNight.Beat(clock);
            float flicker = dead ? Mathf.PerlinNoise(clock * 11f, 3f) > 0.62f ? 0.5f : 0f : 1f;
            police.Paint(Color.white, new Vector4(flicker, braking[Cop], beat.x, beat.y), Make.PlayerColors[cop], 1f, dead ? 0.7f : Mathf.Clamp01(1f - cops.Health / 100f) * 0.7f);
            Vector3 left = police.Spot(-0.42f, 1.72f, 0.05f), right = police.Spot(0.42f, 1.72f, 0.05f);
            night.Siren(left + Vector3.up * 0.4f, right + Vector3.up * 0.4f, beat);
            bits.Glow.Facing(left, 2.4f, 1.5f, new Color(red.r, red.g, red.b, 0.85f * beat.x));
            bits.Glow.Facing(right, 2.4f, 1.5f, new Color(blue.r, blue.g, blue.b, 1.0f * beat.y));
            var way = police.Way;
            night.Head(Cop, police.Spot(0f, 0.68f, 2.05f), new Vector3(way.x, way.y - 0.035f, way.z).normalized, cops.Wet > 0f ? 0f : flicker);

            var them = s.Rides[Robber];
            var mine = Make.PlayerColors[1 - cop];
            float hurt = Mathf.Clamp01(1f - them.Health / 100f), burnt = s.Outcome == Ending.Wrecked ? 1f : hurt * 0.8f, on = s.Outcome == Ending.Wrecked ? 0f : them.Health < 30f && Mathf.PerlinNoise(clock * 9f, 7f) < 0.35f ? 0.25f : 1f;
            robber.Paint(Color.white, new Vector4(on, braking[Robber], 0f, 0f), mine, on * (0.8f + (them.Boosting ? 0.8f : 0f)), burnt);
            mask.Paint(Color.white, new Vector4(1f, braking[Robber], 0f, 0f));
            var rig = Shown(s, Robber);
            way = rig.Way;
            night.Head(Robber, rig.Spot(0f, 0.55f, 2.1f), new Vector3(way.x, way.y - 0.03f, way.z).normalized, them.Wet > 0f ? 0f : on);
            for (int i = 0; i < 2; i++)
            {
                var r = i == Cop ? police : rig;
                float bright = i == Cop ? flicker : on;
                float up = i == Robber && s.Disguise <= 0f ? 0.56f : 0.70f, wide = i == Robber && s.Disguise <= 0f ? 0.78f : 0.70f;
                for (int k = -1; k <= 1; k += 2)
                {
                    bits.Glow.Facing(r.Spot(k * wide, up, 2.28f), 0.62f, 0.45f, new Color(headlamp.r, headlamp.g, headlamp.b, 0.55f * bright));
                    bits.Glow.Facing(r.Spot(k * wide, up + 0.08f, -2.34f), 0.55f, 0.32f, new Color(red.r, red.g, red.b, 0.10f * bright + 0.75f * braking[i]));
                }
            }
        }

        void Traffic(GetawayState s, float dt)
        {
            for (int i = 0; i < others.Length; i++)
            {
                var o = s.Others[i];
                var rig = others[i];
                int look = Look(i);
                rig.Place(o.At, o.Yaw, o.High, Car.Nose(o.Yaw) * o.Speed, 0f, o.High > City.Ground(o.At) + 0.3f, o.Wheel, 0f, Vector2.zero, dt);
                if (dt > 0f) { brakes[i] = Mathf.MoveTowards(brakes[i], (slow[i] - o.Speed) / dt > 1.5f || o.Speed < 0.4f ? 1f : 0f, dt * 6f); slow[i] = Mathf.Lerp(slow[i], o.Speed, 1f - Mathf.Exp(-14f * dt)); }
                float blink = o.Wrecked || o.Pulled ? Mathf.Repeat(clock * 1.4f + i * 0.17f, 1f) < 0.5f ? 1f : 0f : 0f, lit = o.Wrecked ? 0.35f : 1f;
                rig.Paint(look == 0 ? Color.white : GetawayCity.Paints[(i * 5 + 2) % GetawayCity.Paints.Length], new Vector4(lit, Mathf.Max(brakes[i], blink), 0f, 0f), default, 0f, o.Wrecked ? 0.45f : 0f);
                if (o.High < -0.5f) continue;
                Vector2 nose = Car.Nose(o.Yaw);
                var front = V(nose);
                float kerb = City.Kerb(o.At) + 0.03f;
                bool van = look == 6;
                bits.Shade(V(o.At, kerb), o.Yaw, van ? 1.85f : 1.7f, van ? 3.4f : 3.0f, 0.78f);
                bits.GroundGlow.Flat(V(o.At + nose * 6.6f, 0.05f), new Vector3(nose.y, 0f, -nose.x) * 2.7f, front * 5.2f, new Color(headlamp.r, headlamp.g, headlamp.b, 0.17f * lit), 6f);
                float up = van ? 0.86f : 0.68f, end = van ? 2.55f : 2.24f;
                for (int k = -1; k <= 1; k += 2)
                {
                    bits.Glow.Facing(rig.Spot(k * 0.70f, up, end), 0.55f, 0.38f, new Color(headlamp.r, headlamp.g, headlamp.b, 0.42f * lit));
                    bits.Glow.Facing(rig.Spot(k * 0.70f, up + 0.08f, -end), 0.42f, 0.26f, new Color(red.r, red.g, red.b, 0.10f + 0.5f * brakes[i]));
                    if (blink > 0f) { bits.Glow.Facing(rig.Spot(k * 0.88f, up, end), 0.5f, 0.4f, new Color(1f, 0.5f, 0.08f, 0.7f)); bits.Glow.Facing(rig.Spot(k * 0.88f, up, -end), 0.5f, 0.4f, new Color(1f, 0.5f, 0.08f, 0.7f)); }
                }
            }
        }

        void Gadgets(GetawayState s, float dt)
        {
            // Spikes: thrown ahead, folded up, and out across the road where they land.
            for (int i = 0; i < strips.Length; i++)
            {
                var p = s.Spikes[i];
                bool on = p.Left > 0f;
                Show(strips[i], on);
                if (!on) continue;
                float t = 1f - Mathf.Clamp01(p.Flight / Rules.SpikeFlight), wide = Mathf.Lerp(0.16f, 1f, Mathf.SmoothStep(0f, 1f, (t - 0.75f) * 4f)) * Mathf.Clamp01(p.Left * 2f);
                var at = Vector2.Lerp(p.From, p.At, t);
                strips[i].localPosition = V(at, City.Ground(at) + City.Kerb(at) + 0.01f + 3.0f * Mathf.Sin(t * Mathf.PI) * (t < 1f ? 1f : 0f));
                strips[i].localRotation = Quaternion.Euler(p.Flight > 0f ? t * 360f : 0f, p.Yaw * Mathf.Rad2Deg, 0f);
                strips[i].localScale = new Vector3(Mathf.Max(wide, 0.02f), 1f, 1f);
                if (p.Flight > 0f) continue;
                float beat = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(clock * 9f), 2f);
                var across = V(Car.Right(p.Yaw));
                for (int k = -1; k <= 1; k += 2) bits.Glow.Facing(V(at, 0.22f) + across * (k * Rules.SpikeWide * wide), 0.7f, 0.5f, new Color(alarm.r, alarm.g, alarm.b, 0.9f * beat));
                bits.GroundGlow.Flat(V(at, City.Kerb(at) + 0.04f), across * (Rules.SpikeWide + 1.2f) * wide, V(Car.Nose(p.Yaw)) * 1.9f, new Color(alarm.r, alarm.g, alarm.b, 0.24f * beat), 0f);
            }

            foreach (var o in s.Oil)
            {
                if (o.Left <= 0f) continue;
                float size = Rules.OilReach * 1.12f * Mathf.SmoothStep(0.25f, 1f, (Rules.OilTime - o.Left) * 2.2f), seen = Mathf.Clamp01(o.Left * 0.7f);
                bits.GroundHaze.Flat(V(o.At, City.Kerb(o.At) + 0.035f), Vector3.right * size, Vector3.forward * size, new Color(1f, 1f, 1f, seen), 2f, Mathf.Repeat(o.At.x * 0.37f + o.At.y * 0.21f, 5f));
            }

            // The roadblock: two police cars slide in from the pavements, and out again when their time is up.
            if (s.Block >= 0) { if (s.Block != blockAt || blockIn <= 0f) { blockAt = s.Block; blockIn = 0f; plankDown = false; } blockIn = Mathf.Min(1f, blockIn + dt / Rules.BlockWarn); if (s.BlockWarn <= 0f) blockIn = 1f; }
            else blockIn = Mathf.Max(0f, blockIn - dt * 1.3f);
            bool up = blockIn > 0f && blockAt >= 0;
            foreach (var b in blocks) b.Show(up);
            Show(plank, up && !(s.BlockBroken || plankDown) && blockIn > 0.6f);
            if (up)
            {
                float k = 1f - Mathf.SmoothStep(0f, 1f, blockIn);
                var (mid, north) = Streets.Blocks[blockAt];
                Vector2 across = north ? Vector2.right : Vector2.up;
                for (int i = 0; i < 2; i++)
                {
                    ChaseSim.BlockCar(blockAt, i, out var at, out float yaw);
                    float side = i == 0 ? -1f : 1f;
                    var beat = GetawayNight.Beat(clock + 0.13f + 0.2f * i);
                    blocks[i].Place(at + across * (side * k * 7f), yaw + side * k * 0.5f, 0f, Vector2.zero, 0f, false, 0f, 0f, Vector2.zero, dt);
                    blocks[i].Paint(Color.white, new Vector4(1f, 1f, beat.x, beat.y));
                    bits.Shade(V(at + across * (side * k * 7f), 0.03f), yaw, 1.7f, 3f, 0.75f * (1f - k));
                    bits.Glow.Facing(blocks[i].Spot(-0.42f, 1.72f, 0.05f), 2.4f, 1.6f, new Color(red.r, red.g, red.b, 0.8f * beat.x * (1f - k)));
                    bits.Glow.Facing(blocks[i].Spot(0.42f, 1.72f, 0.05f), 2.4f, 1.6f, new Color(blue.r, blue.g, blue.b, 0.95f * beat.y * (1f - k)));
                }
                plank.localPosition = V(mid, 0f);
                plank.localRotation = Quaternion.Euler(0f, north ? 0f : 90f, 0f);
                var all = GetawayNight.Beat(clock + 0.13f);
                night.Flare(V(mid, 2.6f), 30f, all.x > all.y ? red : blue, 9f * Mathf.Max(all.x, all.y) * (1f - k));
            }
        }

        void Helicopter(GetawayState s, float dt)
        {
            bool on = s.HeliLeft > 0f;
            if (on && heliUp <= 0f) { heliWas = s.Heli; heliGoing = Vector2.zero; heliAt = V(s.Heli + heliFrom * 26f, 46f); }
            heliUp = Mathf.MoveTowards(heliUp, on ? 1f : 0f, dt * (on ? 0.9f : 0.28f));
            bool seen = heliUp > 0f;
            Show(heli, seen);
            if (!seen) { night.Search(Vector3.up * 100f, Vector3.zero, 9f, 0f); return; }
            if (dt > 0f) heliGoing = Vector2.Lerp(heliGoing, Vector2.ClampMagnitude((s.Heli - heliWas) / dt, 60f), 1f - Mathf.Exp(-3f * dt));
            heliWas = s.Heli;
            // It hangs back from what it lights up, so that its beam slants.
            if (heliGoing.sqrMagnitude > 60f) heliFrom = Vector2.Lerp(heliFrom, -heliGoing.normalized, 1f - Mathf.Exp(-0.9f * dt)).normalized;
            float leave = on ? 0f : 1f - heliUp;
            Vector3 want = V(s.Heli + heliFrom * 15f, 31f + 1.2f * Mathf.Sin(clock * 0.9f)) + (V(-heliFrom) * 70f + Vector3.up * 40f) * (leave * leave);
            heliAt = Vector3.Lerp(heliAt, want, 1f - Mathf.Exp(-(on ? 3.2f : 6f) * dt));
            Vector2 face = V2(V(s.Heli) - heliAt);
            float yaw = Mathf.Atan2(face.x, face.y) * Mathf.Rad2Deg;
            heli.SetPositionAndRotation(heliAt, Quaternion.Euler(Mathf.Clamp(heliGoing.magnitude * 0.42f, 0f, 18f), yaw, 3f * Mathf.Sin(clock * 1.7f)));
            turned = Mathf.Repeat(turned + dt * 1900f, 360f);
            rotor.localRotation = Quaternion.Euler(0f, turned, 0f);
            tail.localRotation = Quaternion.Euler(turned * 1.7f, 0f, 0f);
            Vector3 from = lamp.position, to = V(s.Heli, 0.1f);
            lamp.rotation = Quaternion.LookRotation(to - from);
            float bright = on ? Mathf.Clamp01((Rules.HeliTime + 0.6f - s.HeliLeft) * 1.6f) * Mathf.Clamp01(s.HeliLeft * 2f) : 0f;
            night.Search(from, to, 9f, bright);
            bits.Glow.Facing(from + (to - from).normalized * 0.4f, 1.5f, 1.5f, new Color(0.85f, 0.93f, 1f, 1.1f * bright));
            float blink = Mathf.Repeat(clock * 1.1f, 1f) < 0.12f ? 1f : 0f;
            bits.Glow.Facing(heli.TransformPoint(new Vector3(0f, 1.0f, -5.9f)), 0.9f, 0.9f, new Color(1f, 0.1f, 0.08f, 0.9f * blink));
        }

        static Vector2 V2(Vector3 p) => new Vector2(p.x, p.z);

        void Loot(GetawayState s)
        {
            float t = clock;
            for (int i = 0; i < bags.Length; i++)
            {
                bool on = !s.Has(i) && !s.Open && s.Outcome == Ending.None;
                Show(bags[i], on);
                if (!on) continue;
                var at = City.Sites[i].At;
                float foot = City.Kerb(at);
                bool mine = s.Loading == i;
                bags[i].localPosition = V(at, foot + 1.0f + 0.16f * Mathf.Sin(t * 2.1f + i));
                bags[i].localRotation = Quaternion.Euler(0f, t * 70f + i * 60f, 0f);
                bags[i].localScale = Vector3.one * 2.1f;
                bits.GroundGlow.Flat(V(at, foot + 0.04f), Vector3.right * Rules.LoadReach, Vector3.forward * Rules.LoadReach, new Color(gold.r, gold.g, gold.b, mine ? 0.95f : 0.62f), 2f, mine ? Mathf.Max(s.Loaded, 0.001f) : 0f);
                Column(V(at, foot), 1.5f, 34f, new Color(gold.r, gold.g, gold.b, 0.42f));
                bits.Glow.Facing(V(at, foot + 1.6f), 2.6f, 2.6f, new Color(gold.r, gold.g, gold.b, 0.24f));
            }
            for (int i = 0; i < City.Exits.Length; i++)
            {
                var e = City.Exits[i];
                var side = new Vector3(e.Way.y, 0f, -e.Way.x);
                var gate = V(e.Gate.Mid);
                float beat = 0.5f + 0.5f * Mathf.Sin(t * 6f);
                var c = s.Open ? green : alarm;
                for (int k = -1; k <= 1; k += 2) bits.Glow.Facing(gate + side * (k * 8.6f) + Vector3.up * 2.9f, 1.5f, 1.5f, new Color(c.r, c.g, c.b, s.Open ? 0.9f : 0.35f + 0.5f * beat));
                if (!s.Open) continue;
                bits.GroundGlow.Flat(gate - V(e.Way) * 13f + Vector3.up * 0.05f, side * 4.4f, V(e.Way) * 13f, new Color(green.r, green.g, green.b, 0.75f), 3f, 0f, 0f, 9f);
                Column(gate + side * 8.6f, 1.8f, 44f, new Color(green.r, green.g, green.b, 0.42f));
                Column(gate - side * 8.6f, 1.8f, 44f, new Color(green.r, green.g, green.b, 0.42f));
            }
        }

        /// <summary>Light that goes straight up, to be seen from streets away.</summary>
        void Column(Vector3 foot, float wide, float high, Color c)
        {
            var up = Vector3.up * high;
            for (int k = 0; k < 2; k++)
            {
                var side = (k == 0 ? new Vector3(0.7f, 0f, 0.7f) : new Vector3(0.7f, 0f, -0.7f)) * wide;
                bits.Glow.Between(foot - side, foot + side, foot - side + up, foot + side + up, c, c, 4f, 0f, 1f);
            }
        }

        // ---------------------------------------------------------------- smoke and the like

        void Fumes(GetawayState s, float dt)
        {
            if (dt <= 0f) return;
            for (int i = 0; i < 2; i++)
            {
                var r = s.Rides[i];
                var rig = Shown(s, i);
                float speed = r.Speed;
                bool down = !r.Flying && r.Wet <= 0f;
                Vector2 nose = Car.Nose(r.Yaw);
                Vector3 side = V(Car.Right(r.Yaw)), going = V(r.Going);
                float slide = down ? r.Slide * Mathf.Clamp01(speed / 9f) : 0f, stop = down ? braking[i] * Mathf.Clamp01((speed - 8f) / 14f) : 0f, dark = Mathf.Max(slide * 0.85f, stop * 0.5f);
                for (int k = 0; k < 2; k++)
                {
                    float w = k == 0 ? -0.86f : 0.86f;
                    var foot = rig.Spot(w, 0.04f, -1.36f);
                    foot.y = City.Ground(new Vector2(foot.x, foot.z)) + City.Kerb(new Vector2(foot.x, foot.z)) + 0.025f;
                    bits.Tyre(i * 2 + k, foot, side, r.High > -0.5f ? dark : 0f, clock);
                    // What the wheels throw up from the wet street, more the faster; and what a sliding tyre gives off.
                    ref float due = ref sprayed[i * 2 + k];
                    due += dt * (down ? Mathf.Clamp01((speed - 9f) / 26f) * 30f + slide * 34f : 0f);
                    for (; due > 1f; due -= 1f)
                    {
                        if (Random.value < slide * 0.75f) bits.Smoke(foot + Vector3.up * 0.15f, going * 0.25f + side * Random.Range(-1f, 1f), 1.5f, 0.45f, 1.7f, rubber);
                        else bits.Smoke(foot + Vector3.up * 0.2f - V(nose) * 0.4f, going * 0.45f + Vector3.up * 1.0f, 0.55f, 0.28f, 1.6f, steam, -0.6f);
                    }
                    if (r.Flat > 0f && down && speed > 5f && Random.value < dt * 34f) bits.Sparks(foot, -V(nose), speed * 0.7f, 1);
                }
                if (r.Boosting)
                {
                    float wild = Random.Range(0.8f, 1.25f);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        var pipe = rig.Spot(k * 0.42f, 0.36f, -2.38f);
                        var back = -rig.Way * (1.0f * wild);
                        bits.Glow.Streak(pipe + back, back * 1.05f, 0.22f, new Color(0.25f, 0.55f, 1f, 2.6f), 5f);
                        bits.Glow.Streak(pipe + back * 0.55f, back * 0.6f, 0.11f, new Color(1f, 0.95f, 0.85f, 3f), 5f);
                        bits.Glow.Facing(pipe, 0.9f, 0.9f, new Color(0.3f, 0.6f, 1f, 0.8f * wild));
                    }
                    night.Flare(rig.Spot(0f, 0.6f, -3.2f), 13f, new Color(0.25f, 0.5f, 1f), 3.2f * wild);
                }
            }

            // How much it can still take is easy to see.
            var them = s.Rides[Robber];
            smoking += dt * (s.Outcome == Ending.Wrecked ? 26f : them.Health < 25f ? 22f : them.Health < 55f ? 9f : 0f);
            for (; smoking > 1f; smoking -= 1f)
            {
                bool bad = them.Health < 25f;
                var hood = Shown(s, Robber).Spot(Random.Range(-0.4f, 0.4f), 0.85f, 1.3f);
                bits.Smoke(hood, V(them.Going) * 0.55f + Vector3.up * 1.2f, bad ? 2.2f : 1.4f, 0.35f, 1.1f, bad ? black : new Color(0.4f, 0.4f, 0.42f, 0.28f), 1.5f);
                if (bad && Random.value < 0.6f) bits.Halo(hood, 0.28f, 0.75f, 0.4f, new Color(1f, 0.42f, 0.1f, 1.3f));
            }
            if (s.Outcome == Ending.Wrecked && over > 0.05f) night.Flare(robber.Spot(0f, 1.4f, 0.8f), 20f, new Color(1f, 0.45f, 0.14f), 4f + 2f * Mathf.PerlinNoise(clock * 8f, 1f));
            else if (them.Health < 25f && them.Wet <= 0f) night.Flare(robber.Spot(0f, 1.2f, 1.3f), 8f, new Color(1f, 0.4f, 0.1f), 1.2f + Mathf.PerlinNoise(clock * 9f, 2f));
            if (s.Rides[Cop].Dead > 0f && Random.value < dt * 24f) bits.Smoke(police.Spot(Random.Range(-0.5f, 0.5f), 1f, 1.4f), Vector3.up * 2f, 1.8f, 0.4f, 1.4f, new Color(0.8f, 0.82f, 0.86f, 0.34f), 1.6f);

            // The smoke screen: a wall of it, as wide as the street.
            if (s.Smoking > 0f)
                for (puffs += dt * 34f; puffs > 1f; puffs -= 1f)
                {
                    float k = Random.Range(0.62f, 0.86f);
                    bits.Smoke(robber.Spot(Random.Range(-0.8f, 0.8f), 0.7f, -2.6f), V(Car.Right(them.Yaw)) * Random.Range(-5f, 5f) + V(them.Going) * 0.12f, Rules.SmokeLast * 0.95f, 1.2f, 0.72f, new Color(k, k, k * 1.04f, 0.62f), 0.18f);
                }

            // Out of the ground, and out of a hydrant.
            for (int i = city.Jets.Count - 1; i >= 0; i--)
            {
                var (at, until) = city.Jets[i];
                if (clock > until) { city.Jets.RemoveAt(i); continue; }
                if (Random.value < dt * 70f) { bits.Water(at + Vector3.up * 0.3f, Vector3.up * 11f, 1.2f, 2, 0.05f); bits.Smoke(at + Vector3.up * 1.4f, Vector3.up * 4f, 0.9f, 0.5f, 1.6f, new Color(0.7f, 0.78f, 0.9f, 0.22f), -4f); }
            }
            steaming += dt * 7f;
            for (; steaming > 1f; steaming -= 1f)
            {
                var v = vents[Random.Range(0, vents.Length)];
                for (int i = 0; i < 2; i++) if ((V2(eyes[i].At) - v).sqrMagnitude < 6400f) { bits.Smoke(V(v, 0.2f), new Vector3(0.5f, 1.5f, 0.2f), 3.4f, 0.6f, 0.9f, new Color(0.7f, 0.72f, 0.78f, 0.24f), 0.2f); break; }
            }
        }

        /// <summary>What else sheds light, once the important things have theirs.</summary>
        void Shining(GetawayState s)
        {
            if (s.Outcome == Ending.None && !s.Open)
            {
                // Only the ring that's nearest to anybody.
                int best = -1;
                float least = 4900f;
                for (int i = 0; i < City.Sites.Length; i++)
                {
                    if (s.Has(i)) continue;
                    float d = Mathf.Min((City.Sites[i].At - s.Rides[0].At).sqrMagnitude, (City.Sites[i].At - s.Rides[1].At).sqrMagnitude);
                    if (d < least) { least = d; best = i; }
                }
                if (best >= 0) night.Flare(V(City.Sites[best].At, 1.8f), 16f, gold, s.Loading == best ? 2.6f : 1.3f);
            }
            else if (s.Open)
                foreach (var e in City.Exits)
                    if (Mathf.Min((e.Gate.Mid - s.Rides[0].At).sqrMagnitude, (e.Gate.Mid - s.Rides[1].At).sqrMagnitude) < 6400f) { night.Flare(V(e.Gate.Mid, 3.5f), 24f, green, 2.4f); break; }
        }

        void Flash(Vector3 at, Color c, float strength) { if (strength < flash) return; flashAt = at; flashColor = c; flash = strength; }

        void React(GetawayState s, Moment m)
        {
            var at = V(m.At, 0.7f);
            bool player = m.Who == Cop || m.Who == Robber;
            var rig = m.Who == Cop ? police : m.Who == Robber ? Shown(s, Robber) : null;
            var eye = player ? eyes[s.PlayerOf(m.Who)] : null;
            Vector2 going = player ? s.Rides[m.Who].Going : Vector2.zero;
            switch (m.Kind)
            {
                case Happening.Crash:
                    bits.Sparks(at, -V(going).normalized, m.What, Mathf.Min(40, 6 + Mathf.RoundToInt(m.What * 2f)));
                    if (m.What > 7f) for (int i = 0; i < 5; i++) bits.Smoke(at, V(going) * 0.1f, 1.1f, 0.5f, 1.4f, new Color(0.5f, 0.5f, 0.52f, 0.25f));
                    eye?.Shake(m.What * 0.035f);
                    rig?.Bump(m.What * 0.12f);
                    break;
                case Happening.Ram:
                    bits.Sparks(at, Vector3.up, m.What + 6f, Mathf.Min(70, 14 + Mathf.RoundToInt(m.What * 4f)));
                    bits.Halo(at, 0.25f, 1.6f, 4f, new Color(1f, 0.8f, 0.5f, 1.2f));
                    Flash(at + Vector3.up, new Color(1f, 0.75f, 0.45f), Mathf.Min(6f, 1.5f + m.What * 0.4f));
                    foreach (var e in eyes) e.Shake(0.18f + m.What * 0.045f);
                    police.Bump(m.What * 0.2f); robber.Bump(-m.What * 0.2f);
                    break;
                case Happening.Smash:
                {
                    int i = Mathf.RoundToInt(m.What);
                    bool other = m.Who >= 2 && m.Who - 2 < s.Others.Length;
                    var by = other ? s.Others[m.Who - 2].At : m.Who >= 0 && m.Who < 2 ? s.Rides[m.Who].At : m.At;
                    city.Knock(i, by, other ? Car.Nose(s.Others[m.Who - 2].Yaw) * s.Others[m.Who - 2].Speed : m.Who >= 0 && m.Who < 2 ? going : Vector2.up * 8f, clock);
                    var what = i >= 0 && i < City.Props.Length ? City.Props[i].What : Thing.Cone;
                    if (what == Thing.Lamp || what == Thing.Signal) { bits.Sparks(at + Vector3.up * 0.4f, V(going).normalized, 12f, 22); Flash(at + Vector3.up * 2f, new Color(0.7f, 0.85f, 1f), 3f); }
                    else if (what == Thing.Fruit) { for (int k = 0; k < 26; k++) bits.Coins(at); }
                    eye?.Shake(what == Thing.Cone || what == Thing.Bin ? 0.08f : 0.2f);
                    break;
                }
                case Happening.Land: eye?.Shake(m.What * 0.045f); rig?.Bump(m.What * 0.28f); if (rig != null) bits.Sparks(rig.Spot(0f, 0.1f, -1.5f), -rig.Way, m.What, 14); break;
                case Happening.Splash:
                    bits.Water(V(m.At, City.Deep + 1.6f), Vector3.up * 9f, 4.5f, 60, 0.05f);
                    for (int i = 0; i < 16; i++) bits.Smoke(V(m.At, City.Deep + 1.6f) + new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-2f, 2f)), Vector3.up * 5f, 1.2f, 0.8f, 2f, new Color(0.72f, 0.80f, 0.92f, 0.4f), -4f);
                    eye?.Shake(0.5f);
                    break;
                case Happening.Back: bits.Halo(at, 0.4f, 3f, 4f, new Color(0.7f, 0.85f, 1f, 0.8f)); break;
                case Happening.NearMiss: break;
                case Happening.Nitro: eye?.Kick(1f); if (rig != null) bits.Halo(rig.Spot(0f, 0.5f, -2.6f), 0.3f, 1.2f, 4f, new Color(0.35f, 0.65f, 1f, 0.9f)); break;
                case Happening.Dead: bits.Sparks(at, Vector3.up, 14f, 30); eye?.Shake(0.7f); break;
                case Happening.Alive: bits.Halo(at, 0.4f, 2f, 4f, new Color(0.5f, 0.8f, 1f, 0.9f)); break;
                case Happening.SpikesDown: bits.Sparks(V(m.At, 0.1f), Vector3.up, 6f, 16); break;
                case Happening.Popped:
                    bits.Sparks(V(m.At, 0.15f), Vector3.up, 16f, 46);
                    for (int i = 0; i < 8; i++) bits.Smoke(V(m.At, 0.3f), new Vector3(Random.Range(-3f, 3f), 1f, Random.Range(-3f, 3f)), 1.2f, 0.4f, 1.8f, rubber);
                    eye?.Shake(0.55f);
                    break;
                case Happening.BlockHit:
                    plankDown = true;
                    bits.Sparks(at, V(going).normalized, 20f, 60);
                    for (int i = 0; i < 12; i++) bits.Smoke(at, V(going) * 0.3f, 1.2f, 0.6f, 1.6f, new Color(0.55f, 0.5f, 0.45f, 0.35f));
                    Flash(at + Vector3.up, new Color(1f, 0.8f, 0.5f), 5f);
                    eye?.Shake(0.8f);
                    break;
                case Happening.OilOut: bits.Water(at, Vector3.up * 2f, 2.5f, 18, 0.05f); break;
                case Happening.Slipped: eye?.Shake(0.4f); break;
                case Happening.SmokeOut: Flash(at, Color.white, 1.5f); break;
                case Happening.Disguised: case Happening.Unmasked:
                    bits.Halo(at + Vector3.up * 0.4f, 0.3f, 1.8f, 5f, m.Kind == Happening.Disguised ? new Color(1f, 0.85f, 0.3f, 0.55f) : new Color(1f, 0.4f, 0.3f, 0.5f));
                    for (int i = 0; i < 16; i++) { float a = i * 0.3927f; bits.Smoke(at + new Vector3(Mathf.Sin(a) * 1.4f, 0f, Mathf.Cos(a) * 2f), V(going) * 0.7f + new Vector3(Mathf.Sin(a), 0.4f, Mathf.Cos(a)) * 2.5f, 0.9f, 0.8f, 1.6f, new Color(0.85f, 0.85f, 0.88f, 0.42f)); }
                    break;
                case Happening.Grabbed: bits.Coins(V(m.At, 1.6f)); Flash(V(m.At, 2.5f), gold, 5f); eye?.Shake(0.2f); break;
                case Happening.ExitsOpen: break;
                case Happening.Wrecked: bits.Blast(at); Flash(at + Vector3.up * 1.5f, new Color(1f, 0.6f, 0.25f), 16f); foreach (var e in eyes) e.Shake(1f); break;
                case Happening.Busted: Flash(at + Vector3.up * 5f, new Color(0.7f, 0.8f, 1f), 0.6f); break;
            }
        }

        // ---------------------------------------------------------------- cameras

        void Cameras(GetawayState s, bool ready, float going, float dt)
        {
            for (int p = 0; p < 2; p++)
            {
                int car = s.CarOf(p);
                var r = s.Rides[car];
                var at = Shown(s, car).At;
                bool narrow = cams[p].aspect < 1.2f;
                if (s.Outcome == Ending.None || over < 0.35f) eyes[p].Follow(r, at, ready || s.Pace > 0f, narrow, dt);
                else eyes[p].Circle(Shown(s, Robber).At + Vector3.up * 0.2f, over, dt);
                cams[p].transform.SetPositionAndRotation(eyes[p].At, eyes[p].Turn);
                cams[p].fieldOfView = eyes[p].Fov;
                bool on = s.Outcome == Ending.None;
                posts[p].Rush = on ? Mathf.Clamp01((r.Speed - 31f) / 26f) * 0.30f + (r.Boosting ? 0.32f : 0f) : 0f;
                posts[p].Fringe = on ? (r.Boosting ? 0.35f : 0f) + (r.Slip > 0f ? 0.5f : 0f) + (r.Dead > 0f ? 0.6f : 0f) : 0f;
                posts[p].Vignette = 0.30f + (on && r.Dead > 0f ? 0.2f : 0f);
            }
        }

        /// <summary>Just before a camera draws: what only this one sees.</summary>
        void Seen(int player)
        {
            for (int i = 0; i < 2; i++) guides[i].Seen(now.PlayerOf(i) == player);
            night.Seen(cams[player]);
        }
    }
}
