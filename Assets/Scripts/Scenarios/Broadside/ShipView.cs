using Ships.Sim;
using UnityEngine;

namespace Ships
{
    /// <summary>Tells the view whose camera is about to draw: nobody sees their own body, and nobody else sees their hands.</summary>
    public sealed class ShipEyes : MonoBehaviour
    {
        public System.Action Before;
        void OnPreCull() => Before?.Invoke();
    }

    /// <summary>
    /// Everything on screen but the HUD, drawn from a ShipState. All models are from Blender (see ShipLook); sea, sky and rain are
    /// in ShipAir, a ship in ShipBody, its sailor in ShipCrew, and smoke and spray in ShipFx.
    /// </summary>
    public sealed class ShipView
    {
        /// <summary>One player's camera and what it has been through.</summary>
        sealed class Eye { public Camera Cam; public PostFx Post; public float Gun, Helm, Dip, Down, Kick, KickRoll; public Vector3 Behind; }

        const float Fov = 64f;

        readonly Transform root;
        readonly Eye[] eyes = new Eye[2];
        readonly ShipBody[] ships = new ShipBody[2];
        readonly ShipCrew[] crew = new ShipCrew[2];
        readonly ShipAir air;
        readonly ShipFx fx;
        readonly ShipAudio audio;
        readonly ShipHud hud;
        readonly float[] drip = new float[2];
        int heard = -1;
        float after, orbit;
        int loser;
        bool started;

        public Camera Camera(int player) => eyes[player].Cam;
        static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;

        public ShipView(Transform root)
        {
            this.root = root;
            air = new ShipAir(root);
            foreach (var r in Sea.Rocks) ShipLook.Add(r.Look == 0 ? "Island" : "Rock" + r.Look, root, new Vector3(r.At.x, 0f, r.At.y), r.Turn, ShipLook.RockWet, r.Look == 0 ? "Rock" : "");
            for (int i = 0; i < 2; i++)
            {
                ships[i] = new ShipBody(i, root);
                crew[i] = new ShipCrew(i, root, ships[i]);
            }
            fx = new ShipFx(root, air);
            for (int i = 0; i < 2; i++) eyes[i] = NewEye(i);
            audio = new ShipAudio(root.gameObject);
            hud = new ShipHud(this);
            root.gameObject.AddComponent<ShipEnd>().Then = () => { air.Drop(); fx.Drop(); foreach (var s in ships) s.Drop(); };
        }

        Eye NewEye(int player)
        {
            var cam = Make.Cam(root, Make.PlayerName(player) + "'s eyes", new Color(0.5f, 0.55f, 0.6f));
            cam.nearClipPlane = 0.06f;
            cam.farClipPlane = 1500f;
            cam.fieldOfView = Fov;
            cam.gameObject.AddComponent<PlayerView>().Player = player;
            cam.gameObject.AddComponent<ShipEyes>().Before = () => { for (int i = 0; i < 2; i++) crew[i].Seen(i == player && after < 0.35f); };
            var post = cam.GetComponent<PostFx>();
            post.Set(Linear ? 0.45f : 0.32f, Linear ? 1f : 0.98f, 0.24f, 1.06f, 0.1f);
            post.Occlusion = 0.4f;
            post.Grain = Linear ? 0.03f : 0.15f;
            post.ShaftsFrom = ShipAir.ToSun;
            return new Eye { Cam = cam, Post = post };
        }

        /// <summary>A player's own turning, at once: `said` is where the rules had them last, `since` what the mouse did after that.</summary>
        public static void Turn(Ship s, Ship said, Vector2 since)
        {
            s.LookYaw = Geo.Wrap(said.LookYaw + since.x);
            s.LookPitch = Mathf.Clamp(said.LookPitch + since.y, -Rules.LookDown, Rules.LookUp);
            if (!Hull.IsGun(said.Post)) return;
            // At a gun they look along it, as far as it turns. Coming from elsewhere they are still being swung round to it.
            float abeam = Hull.Abeam(said.Post - Post.PortAft), was = Geo.Wrap(said.LookYaw - abeam), most = Mathf.Max(Rules.GunSwing, Mathf.Abs(was));
            s.LookYaw = Geo.Wrap(abeam + Mathf.Clamp(was + since.x, -most, most));
            s.LookPitch = Mathf.Clamp(s.LookPitch, Mathf.Min(-Rules.GunDown, said.LookPitch), Mathf.Max(Rules.GunUp, said.LookPitch));
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>newest: online, the joiner's own last update, for turning without delay (see ShipStream). Otherwise null.</summary>
        public void Update(ShipState s, float dt, ShipState newest = null)
        {
            if (newest != null && s.Outcome == 0) Turn(s.Ships[1], newest.Ships[1], NetSession.Instance != null ? NetSession.Instance.LookOffset : Vector2.zero);
            s.Settle();
            if (s.Outcome != 0)
            {
                if (after <= 0f) { loser = s.Ships[0].Sinking > 0f ? 0 : s.Ships[1].Sinking > 0f ? 1 : s.Outcome == 1 ? 0 : 1; orbit = Geo.YawOf(s.Ships[1 - loser].At - s.Ships[loser].At); }
                after += Mathf.Max(dt, 1e-4f);
            }
            air.Update(s, dt);
            for (int i = 0; i < 2; i++)
            {
                ships[i].Update(s.Ships[i], s.Lies[i], started ? dt : 0f);
                crew[i].Update(s.Ships[i], s.Lies[i], started ? dt : 0f);
            }
            while (heard < s.MomentCount)
            {
                if (heard < 0) { heard = s.Clock > Rules.Seconds - 1f ? 0 : s.MomentCount; continue; }
                heard = Mathf.Max(heard, s.MomentCount - ShipSim.Kept);
                var m = s.Moments[heard++ % ShipSim.Kept];
                React(s, m);
                audio.React(s, m);
                hud.React(s, m);
            }
            for (int i = 0; i < 2; i++) Leaks(s, i, dt);
            fx.Update(s, dt);
            for (int i = 0; i < 2; i++)
            {
                Look(s, i, started ? dt : 0f);
                crew[i].Hands(s.Ships[i], eyes[i].Cam.transform, started ? dt : 0f);
            }
            audio.Update(s, air, dt);
            started = true;
        }

        void Look(ShipState s, int who, float dt)
        {
            var e = eyes[who];
            var ship = s.Ships[who];
            var lie = s.Lies[who];
            bool gun = Hull.IsGun(ship.Post);
            float quick(float k) => dt <= 0f ? 1f : 1f - Mathf.Exp(-k * dt);
            e.Gun = Mathf.Lerp(e.Gun, gun ? 1f : 0f, quick(9f));
            e.Helm = Mathf.Lerp(e.Helm, ship.Post == Post.Wheel ? 1f : 0f, quick(7f));
            e.Dip = Mathf.Lerp(e.Dip, ship.Dip > 0f ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(ship.Dip * 0.9f)) : 0f, quick(14f));
            e.Down = ShipCrew.Down(ship);
            e.Kick = Mathf.Lerp(e.Kick, 0f, dt <= 0f ? 0f : quick(6.5f));
            e.KickRoll = Mathf.Lerp(e.KickRoll, 0f, dt <= 0f ? 0f : quick(5f));

            var at = ship.Eye;
            float moving = Mathf.Clamp01(ship.Going.magnitude / Rules.Walk);
            at.y += -0.34f * e.Dip - 1.15f * e.Down + 0.035f * moving * Mathf.Abs(Mathf.Sin(ship.Stride * 0.5f)) - 0.02f;
            at += new Vector3(0f, -0.05f, -0.28f) * e.Helm; // at the wheel they lean back, and see their hands
            if (gun)
            {
                // Behind a gun they look along it, and go round with it: it keeps its place in the picture, whatever the deck does.
                // Aiming up they crouch, so that the barrel isn't lost from sight.
                int n = ship.Post - Post.PortAft;
                float abeam = Hull.Abeam(n), yaw = abeam + Mathf.Clamp(Geo.Wrap(ship.LookYaw - abeam), -Rules.GunSwing, Rules.GunSwing), rise = Mathf.Clamp(ship.LookPitch, -Rules.GunDown, Rules.GunUp);
                e.Behind = lie.In(lie.Out(Hull.GunAt(n, ship.Manned.Swing)) - Geo.Way(ship.Yaw + yaw, 0f) * 1.4f + Vector3.up * (0.7f - 0.7f * Mathf.Sin(rise * Mathf.Deg2Rad)));
            }
            at = Vector3.Lerp(at, e.Behind, e.Gun * (1f - e.Down));
            var p = lie.Out(at);

            // The head stays nearly level, whatever the deck does; along a gun it is quite level.
            var up = Vector3.Slerp(Vector3.up, lie.Up, 0.42f * (1f - e.Gun));
            var level = Quaternion.FromToRotation(Vector3.up, up);
            var turn = level * Quaternion.Euler(-ship.LookPitch + 13f * e.Dip - e.Kick - 34f * e.Down, ship.Yaw + ship.LookYaw, e.KickRoll + 16f * e.Down);

            float fov = Fov - 5f * e.Gun;
            if (after > 0f)
            {
                // It's over: from outside, going slowly round the ship that lost.
                float k = Mathf.SmoothStep(0f, 1f, after / 1.3f);
                var mid = new Vector3(s.Ships[loser].At.x, Mathf.Max(-0.5f, 2.2f + Mathf.Min(0f, s.Lies[loser].At.y) * 0.6f), s.Ships[loser].At.y);
                var way = Geo.Way(orbit + 38f + after * 7f, 0f);
                var out_ = mid + way * 17f + Vector3.up * 5.5f;
                out_.y = Mathf.Max(out_.y, Sea.Height(Geo.Flat(out_), s.Time, s.Swell) + 1.5f);
                p = Vector3.Lerp(p, out_, k);
                p.y = Mathf.Max(p.y, Sea.Height(Geo.Flat(p), s.Time, s.Swell) + 0.6f);
                turn = Quaternion.Slerp(turn, Quaternion.LookRotation(mid - p), k);
                fov = Mathf.Lerp(fov, 52f, k);
            }
            e.Cam.transform.SetPositionAndRotation(p, turn);
            e.Cam.fieldOfView = Mathf.Lerp(e.Cam.fieldOfView, fov, quick(9f));
            float wet = Mathf.InverseLerp(0.55f, 1f, ship.Flood);
            e.Post.Fringe = 0.05f + 1.4f * e.Down;
            e.Post.Saturation = Mathf.Lerp(1.06f, 0.9f, Mathf.Max(s.Squall, wet * 0.6f));
            e.Post.Shafts = 0.35f * (1f - s.Squall);
        }

        /// <summary>Water welling up through the grating, from the holes below the waist's floor, and what the jets stir up.</summary>
        void Leaks(ShipState s, int who, float dt)
        {
            var ship = s.Ships[who];
            if (ship.HoleCount == 0 || dt <= 0f || ship.Sinking > 5f) return;
            float below = 0f, deep = ship.Flood * Hull.FullDepth;
            for (int i = 0; i < ship.HoleCount; i++)
            {
                var h = ship.Holes[i];
                bool seen = h.Side != 0f && h.Z > Hull.WaistAft && h.Z < Hull.WaistFore && h.Y > deep - 0.05f;
                if (!seen) { below += h.Flow; continue; }
                if (Random.value < h.Flow * dt * 26f) fx.Bubbles(s.Lies[who].Out(new Vector3(h.X - h.Side * Random.Range(0.4f, 0.95f), deep, h.Z)), 0.12f, 0.55f + 0.4f * h.Flow);
            }
            for (drip[who] += below * dt * 16f; drip[who] > 1f; drip[who]--) fx.Bubbles(s.Lies[who].Out(ShipBody.Grating + Vector3.up * deep), 0.42f, 0.5f + 0.25f * Mathf.Min(3f, below));
            if (ship.Sinking > 0f) for (int i = 0; i < 3; i++) fx.Bubbles(Sea3(s, ship.At + Random.insideUnitCircle * 4.5f), 1f, 2.4f);
        }

        static Vector3 Sea3(ShipState s, Vector2 p) => new Vector3(p.x, Sea.Height(p, s.Time, s.Swell), p.y);

        // ---------------------------------------------------------------- things that happen

        void Shake(int who, float amount) { if (after < 0.35f) Fx.Shake(eyes[who].Cam, amount); }

        void React(ShipState s, Moment m)
        {
            int who = Mathf.Min(m.Who, 1);
            switch (m.Kind)
            {
                case Happening.Shot:
                    fx.Muzzle(m.At, m.Way);
                    Shake(who, 0.24f);
                    eyes[who].Kick += 3.2f;
                    eyes[who].KickRoll += m.What < 2 ? -1.6f : 1.6f;
                    break;
                case Happening.Holed:
                    fx.Crash(m.At, m.Way, 1f);
                    if (m.At.y < Sea.Height(Geo.Flat(m.At), s.Time, s.Swell) + 0.8f) fx.Spray(m.At, (m.Way + Vector3.up * 1.5f).normalized, 22, 6f, 1.8f, 0.2f);
                    Shake(who, 0.5f);
                    eyes[who].KickRoll += Random.value < 0.5f ? -4f : 4f;
                    break;
                case Happening.Rammed: case Happening.Aground:
                    fx.Crash(m.At, Vector3.up, 1.6f);
                    Shake(who, 0.8f);
                    eyes[who].Kick -= 5f;
                    break;
                case Happening.Splash: fx.Splash(m.At, 1f); break;
                case Happening.OnRock: fx.Crash(m.At, -m.Way, 1f, true); break;
                case Happening.Ripped: fx.Threads(m.At); break;
                case Happening.Floored: Shake(who, 0.7f); break;
                case Happening.Scoop: fx.Spray(m.At, Vector3.up, 5, 1.6f, 0.7f, 0.07f, 0.5f); break;
                case Happening.Thrown:
                    if (m.What < 12) break;
                    var from = s.Lies[who].Out(s.Ships[who].Eye + new Vector3(0f, -0.35f, 0f)) + m.Way * 0.7f;
                    fx.Spray(from, m.Way, 14 + m.What / 5, 5.4f, 0.8f, 0.14f, 0.9f, 0.8f);
                    break;
                case Happening.Sunk:
                    fx.Splash(m.At, 1.6f);
                    break;
            }
        }

        public void DrawHud(ShipState s) => hud.Draw(s);
    }

    /// <summary>Clears up what was made by hand once the round's scene goes.</summary>
    public sealed class ShipEnd : MonoBehaviour
    {
        public System.Action Then;
        void OnDestroy() => Then?.Invoke();
    }
}
