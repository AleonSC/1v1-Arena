using System.Collections.Generic;
using Abduction.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Abduction
{
    /// <summary>Tells the view whose camera is about to draw.</summary>
    public sealed class TakenLens : MonoBehaviour
    {
        public System.Action Before;
        void OnPreCull() => Before?.Invoke();
    }

    /// <summary>Clears up what was made by hand once the round's scene goes.</summary>
    public sealed class TakenEnd : MonoBehaviour
    {
        public System.Action Then;
        void OnDestroy() => Then?.Invoke();
    }

    /// <summary>
    /// Everything on screen but the HUD, drawn from a TakenState: the farm and what the beam takes from it, the ship, cows, and the
    /// two of them. The light is TakenNight's, corn and grass are TakenFields', bodies are TakenBody's.
    /// </summary>
    public sealed class TakenView
    {
        const float Belly = 2.32f, FanHigh = 7.86f;
        // In quarters of ink, like everything in this game: see Taken.cginc.
        static readonly Color straw = new Color(1f, 0.75f, 0f), dust = new Color(1f, 1f, 0.75f), wood = new Color(0.75f, 0.5f, 0.25f), smoke = new Color(0.75f, 0.75f, 0.75f), soot = new Color(0.25f, 0.25f, 0.5f), leaf = new Color(0.5f, 1f, 0.25f), fire = new Color(1f, 0.75f, 0f), alarm = new Color(1f, 0.25f, 0.25f);

        readonly Transform root;
        readonly int pilot;
        readonly Color[] colors = Make.PlayerColors;
        readonly Camera[] cams = new Camera[2];
        readonly TakenPage[] pages = new TakenPage[2];
        readonly TakenEye[] eyes = { new TakenEye(), new TakenEye() };
        readonly TakenBody farmer, alien;
        readonly TakenNight night;
        readonly TakenFields fields;
        readonly TakenFx fx;
        readonly TakenAudio audio;
        readonly TakenHud hud;

        /// <summary>Something the beam can take: a piece of roof, a hideout, a cow. All have a joint to move by.</summary>
        sealed class Loose
        {
            public Transform Joint;
            public Vector3 Home;
            public Quaternion Rest = Quaternion.identity;
            public MeshRenderer[] Parts;
            /// <summary>Seconds since it came loose and went up, or -1; how much it has just been knocked; where it was.</summary>
            public float Going = -1f, Knock;
            public Vector3 From;
            public Quaternion FromTurn;
            public int Which;
        }
        readonly Loose[] loose = new Loose[Farm.Roofs.Length + Farm.Hideouts.Length + Farm.CowStarts.Length];
        static int FirstHideout => Farm.Roofs.Length;
        static int FirstCow => Farm.Roofs.Length + Farm.Hideouts.Length;

        sealed class Beast { public Transform Head, Tail; public readonly Transform[] Legs = new Transform[4]; public float Step, Low, Speed; }
        readonly Beast[] beasts = new Beast[Farm.CowStarts.Length];

        readonly Transform ship, ring, fan, gun;
        readonly Transform[] legs = new Transform[3];
        readonly MeshRenderer[] hull;
        readonly MeshRenderer lens, dome, inside;
        readonly MeshRenderer[] ghosts = new MeshRenderer[Farm.Hideouts.Length];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        TakenState now = new TakenState();
        int heard = -1;
        float over, shot = 9f, bang = 9f, puff, mote, fly, spark, heat, dark, lit, turned;
        Vector2 lean;
        Vector3 shipAt;

        public TakenView(Transform root, int pilot)
        {
            this.root = root;
            this.pilot = pilot;
            night = new TakenNight(root, colors[pilot]);
            foreach (string part in new[] { "Ground", "Far", "Barn", "BarnThings", "House", "HouseThings", "Shed", "ShedThings", "Trees", "Yard" })
            {
                var r = TakenLook.Part("Farm", part, root);
                if (part == "Ground" || part == "Far") r.shadowCastingMode = ShadowCastingMode.Off;
            }
            fields = new TakenFields(root);

            for (int i = 0; i < Farm.Roofs.Length; i++)
            {
                var at = TakenLook.Pivot("Farm", "Roof" + i);
                var j = TakenLook.Joint("Roof " + i, root, at);
                loose[i] = new Loose { Joint = j, Home = at, Which = i, Parts = new[] { TakenLook.Part("Farm", "Roof" + i, j) } };
                loose[i].Parts[0].shadowCastingMode = ShadowCastingMode.TwoSided;
            }
            for (int i = 0; i < Farm.Hideouts.Length; i++)
            {
                var h = Farm.Hideouts[i];
                var j = TakenLook.Joint(h.What.ToString(), root, new Vector3(h.At.x, 0f, h.At.y));
                j.localRotation = Quaternion.Euler(0f, h.Turn, 0f);
                loose[FirstHideout + i] = new Loose { Joint = j, Home = j.localPosition, Rest = j.localRotation, Which = i, Parts = new[] { TakenLook.Part("Props", h.What.ToString(), j) } };
                var g = ghosts[i] = TakenLook.Part("Props", h.What.ToString(), j, "TakenGhost");
                g.shadowCastingMode = ShadowCastingMode.Off;
                g.receiveShadows = false;
                g.enabled = false;
            }
            for (int i = 0; i < beasts.Length; i++) loose[FirstCow + i] = Cow(i);

            var pump = System.Array.Find(Farm.Things, t => t.What == Thing.Pump);
            fan = TakenLook.Joint("Fan", root, new Vector3(pump.At.x, FanHigh, pump.At.y) + Quaternion.Euler(0f, pump.Turn + 40f, 0f) * Vector3.forward * 0.36f);
            fan.localRotation = Quaternion.Euler(0f, pump.Turn + 40f, 0f);
            TakenLook.Part("Props", "Tail", fan);
            fan = TakenLook.Joint("Wheel", fan);
            TakenLook.Part("Props", "Fan", fan);
            gun = TakenLook.Joint("Shotgun", root);
            TakenLook.Part("Props", "Gun", gun);

            // The ship. Its lamps are in the colour of whoever flies it.
            ship = TakenLook.Joint("Ship", root);
            ring = TakenLook.Joint("Ring", ship);
            var all = new List<MeshRenderer> { TakenLook.Part("Ship", "Hull", ship), TakenLook.Part("Ship", "Pod", ship), TakenLook.Part("Ship", "Ring", ring) };
            for (int i = 0; i < 3; i++)
            {
                var turn = TakenLook.Joint("Leg " + i, ship);
                turn.localRotation = Quaternion.Euler(0f, 60f + 120f * i, 0f);
                legs[i] = TakenLook.Joint("Hinge", turn, TakenLook.Pivot("Ship", "Leg"));
                all.Add(TakenLook.Part("Ship", "Leg", legs[i]));
            }
            all.Add(inside = TakenLook.Part("Ship", "Pilot", ship));
            hull = all.ToArray();
            lens = TakenLook.Part("Ship", "Emitter", ship);
            lens.shadowCastingMode = ShadowCastingMode.Off;
            dome = TakenLook.Part("Ship", "Dome", ship, "TakenGlass");
            dome.shadowCastingMode = ShadowCastingMode.Off;

            var own = colors[pilot];
            farmer = new TakenBody("Farmer", root, colors[1 - pilot], TakenPose.Farmer);
            alien = new TakenBody("Alien", root, own, TakenPose.Alien);

            for (int i = 0; i < 2; i++)
            {
                int player = i;
                var cam = cams[i] = Make.Cam(root, i == pilot ? "Alien's eyes" : "Farmer's eyes", Color.black);
                cam.nearClipPlane = 0.06f;
                cam.farClipPlane = 420f;
                cam.gameObject.AddComponent<PlayerView>().Player = i;
                cam.gameObject.AddComponent<TakenLens>().Before = () => Seen(player);
                pages[i] = TakenPage.On(cam);
            }
            fx = new TakenFx(root);
            audio = new TakenAudio(root.gameObject);
            hud = new TakenHud(OnScreen);
            root.gameObject.AddComponent<TakenEnd>().Then = () => { night.Drop(); fields.Drop(); fx.Drop(); };
        }

        static Vector3 V(Vector2 p, float high = 0f) => new Vector3(p.x, high, p.y);

        Loose Cow(int i)
        {
            var j = TakenLook.Joint("Cow " + i, root, V(Farm.CowStarts[i]));
            var b = beasts[i] = new Beast();
            var parts = new List<MeshRenderer> { TakenLook.Part("Cow", "Body", j) };
            Transform Hang(string part, float side = 0f)
            {
                var t = TakenLook.Joint(part, j, TakenLook.Pivot("Cow", part) + Vector3.right * side);
                parts.Add(TakenLook.Part("Cow", part, t));
                return t;
            }
            b.Head = Hang("Head"); b.Tail = Hang("Tail");
            for (int k = 0; k < 4; k++) b.Legs[k] = Hang(k < 2 ? "LegF" : "LegB", (k % 2 == 0 ? -1f : 1f) * (k < 2 ? 0.18f : 0.19f));
            foreach (var r in parts) TakenLook.Paint(r, Color.white, 1f, 0.92f, 0f, i + 1);
            return new Loose { Joint = j, Parts = parts.ToArray(), Which = i };
        }

        /// <summary>Where on a player's part of the screen a spot is, from 0 to 1, y down. False if it's behind them.</summary>
        bool OnScreen(int player, Vector3 at, out Vector2 where)
        {
            var q = cams[player].WorldToViewportPoint(at);
            where = new Vector2(q.x, 1f - q.y);
            return q.z > 0f;
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>newest: online, for the joiner, the last that came in; they turn their own head from that.</summary>
        public void Update(TakenState s, float dt, TakenState newest = null)
        {
            now = s;
            float going = dt * Mathf.Min(1f, s.Pace <= 0f ? 0f : s.Pace);
            if (s.Outcome != 0) over += going;
            shot += going; bang += going;

            if (heard < 0 || s.MomentCount < heard) heard = s.MomentCount;
            for (int n = Mathf.Max(heard, s.MomentCount - TakenSim.Kept); n < s.MomentCount; n++)
            {
                var m = s.Moments[n % TakenSim.Kept];
                React(s, m);
                audio.React(s, m);
                hud.React(s, m);
            }
            heard = s.MomentCount;

            Fly(s, going);
            Take(s, going);
            Herd(s, going);
            People(s, going);
            Look(s, going, newest);

            var held = farmer.Tip(eyes[1 - pilot].Inside && cams[1 - pilot].enabled, true, out var way);
            night.Update(s, shipAt, held, way, over, going);
            Little(s, going);
            if (bang < 0.07f) // stays with the gun, which jumps
            {
                bool own_ = eyes[1 - pilot].Inside && cams[1 - pilot].enabled;
                fx.Flash(farmer.Tip(own_, false, out var gun) + gun * 0.22f, fire, own_ ? 0.5f : 1.1f, -1f);
            }
            fx.Update(going);
            audio.Update(s, eyes, shipAt, over, dt);
        }

        public void DrawHud(TakenState s) => hud.Draw(s, over);

        void Fly(TakenState s, float dt)
        {
            float t = s.Time, down = s.Ship.Landed, high = s.Ship.High, away = 0f, wobble = 0f;
            Vector2 off = Vector2.zero, going = s.Ship.Going;
            if (s.Outcome == 1) { high = Mathf.Max(high, 5.6f * Mathf.SmoothStep(0f, 1f, (over - 0.05f) / 1.1f)); away = Mathf.Max(0f, over - 2.15f); off = new Vector2(-0.9f, 0.45f); }
            else if (s.Outcome == 2) { high = Mathf.Max(high, 4.4f * Mathf.SmoothStep(0f, 1f, (over - 0.15f) / 1.2f)); away = Mathf.Max(0f, over - 1.8f); off = new Vector2(0.35f, 0.95f); wobble = 1f; }
            else if (s.Outcome == 3 && s.Ship.State == ShipPhase.Parked) { high = 7f * Mathf.SmoothStep(0f, 1f, (over - 0.3f) / 1.2f); away = Mathf.Max(0f, over - 1.1f); off = new Vector2(-0.95f, 0.3f); }
            if (s.Outcome != 0) down = Mathf.Min(down, 1f - Mathf.Clamp01(high / 2.5f));
            high += away * away * 5f;
            off *= away * away * 11f;
            going += off.normalized * (away * 9f);

            float air = 1f - down, bob = air * (0.16f * Mathf.Sin(t * 1.3f) + 0.07f * Mathf.Sin(t * 2.9f));
            shipAt = V(s.Ship.At + off, high + bob);
            lean = Vector2.Lerp(lean, going * (1.5f * air), dt <= 0f ? 0f : 1f - Mathf.Exp(-3.5f * dt));
            var tilt = Quaternion.Euler(lean.y + air * 1.6f * Mathf.Sin(t * 0.9f) + wobble * 13f * Mathf.Sin(over * 5.3f), 0f, -lean.x + air * 1.6f * Mathf.Cos(t * 1.1f) + wobble * 15f * Mathf.Sin(over * 4.1f));
            ship.SetPositionAndRotation(shipAt, tilt * Quaternion.Euler(0f, s.Ship.Yaw, 0f));
            // The legs slide out of the hull as it comes down.
            float leg = Mathf.Lerp(0.09f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.7f, down)));
            foreach (var l in legs) l.localScale = new Vector3(1f, leg, 1f);
            turned += dt * (30f + 190f * air + (s.Ship.Beam ? 220f : 0f));
            ring.localRotation = Quaternion.Euler(0f, turned, 0f);

            bool flown = s.Ship.State != ShipPhase.Parked || s.Outcome == 1 || s.Outcome == 3 && over > 0.3f;
            if (inside.enabled != flown) inside.enabled = flown;
            lit = Mathf.MoveTowards(lit, s.Ship.Beam && s.Ship.State == ShipPhase.Flying || s.Outcome == 1 && over < 2.1f ? 1f : 0f, dt * 7f);
            float low = s.Ship.State == ShipPhase.Flying && s.Ship.Battery < 20f && Mathf.PerlinNoise(t * 11f, 1f) < 0.45f ? 0.35f : 1f, bright = (s.Ship.State == ShipPhase.Parked && s.Outcome == 0 ? 0.55f + 0.12f * Mathf.Sin(t * 2.2f) : 1f) * low;
            if (s.Ship.Wired > 0f && s.Outcome == 0 && s.Farmer.Doing == Job.Wire) bright *= 0.5f + Mathf.PerlinNoise(t * 19f, 5f);
            foreach (var r in hull) TakenLook.Paint(r, colors[pilot], bright, 0.30f);
            TakenLook.Paint(lens, colors[pilot], bright, 0.4f, Mathf.Max(lit, 0.12f * air));
            block.Clear();
            block.SetVector("_Team", new Vector4(colors[pilot].r, colors[pilot].g, colors[pilot].b, bright));
            dome.SetPropertyBlock(block);
        }

        /// <summary>What the beam pulls at, and what it has already taken.</summary>
        void Take(TakenState s, float dt)
        {
            float t = s.Time;
            for (int i = 0; i < FirstCow; i++)
            {
                var o = loose[i];
                bool roof = i < FirstHideout, gone = TakenState.Has(roof ? s.Ripped : s.Gone, o.Which);
                if (gone) { Gone(o, roof ? 0.75f : 0.55f, dt); continue; }
                if (!o.Joint.gameObject.activeSelf) o.Joint.gameObject.SetActive(true);
                o.Knock = Mathf.MoveTowards(o.Knock, 0f, dt * 2.2f);
                float lift = s.Ship.Lifting == i ? s.Ship.Lift : 0f, tug = Mathf.Clamp01(lift * 5f), k = o.Knock * o.Knock;
                float high = roof ? 1.7f * lift * lift * lift : 3.4f * lift * lift;
                var turn = Quaternion.Euler((roof ? 3f : 8f) * tug * Mathf.Sin(t * 27f + i) + 4f * k * Mathf.Sin(t * 41f), (roof ? 0f : 40f * lift * lift), (roof ? 3f : 8f) * tug * Mathf.Sin(t * 23f + i * 2f) + 5f * k * Mathf.Sin(t * 35f));
                if (lift > 0f || o.Knock > 0f || o.Going != -1f) { o.Joint.localPosition = o.Home + Vector3.up * high; o.Joint.localRotation = o.Rest * turn; }
                o.Going = lift > 0f || o.Knock > 0f ? -2f : -1f; // -2: it still has to be put back
            }

            bool free = s.Gun >= 0;
            if (gun.gameObject.activeSelf != free) gun.gameObject.SetActive(free);
            if (free) Lean(s);
        }

        /// <summary>The shotgun stands against a wall, or the truck for as long as that's there.</summary>
        void Lean(TakenState s)
        {
            var at = Farm.GunSpots[s.Gun];
            var way = s.Gun == 0 ? new Vector2(0f, 1f) : s.Gun == 1 ? new Vector2(1f, 0f) : s.Gun == 2 ? new Vector2(0f, -1f) : new Vector2(1f, 0f);
            bool flat = s.Gun == 3 && TakenState.Has(s.Gone, 10);
            float far = s.Gun == 0 ? 0.36f : s.Gun == 1 ? 0.46f : s.Gun == 2 ? 0.36f : 0.42f;
            if (flat) { gun.localPosition = V(at, 0.05f); gun.localRotation = Quaternion.Euler(0f, 35f, 90f); return; }
            // Muzzle up, and resting on what's behind it.
            gun.localPosition = V(at + way * (far - 0.22f), 0.30f);
            gun.localRotation = Quaternion.LookRotation(Vector3.up + V(way) * 0.22f, -V(way));
        }

        /// <summary>Up into the ship it goes, smaller and smaller.</summary>
        void Gone(Loose o, float time, float dt)
        {
            if (!o.Joint.gameObject.activeSelf) return;
            if (o.Going < 0f) { o.Joint.gameObject.SetActive(false); return; } // it was gone before we got to see it
            o.Going += dt;
            float k = Mathf.Clamp01(o.Going / time);
            o.Joint.localPosition = Vector3.Lerp(o.From, shipAt + Vector3.up * Belly, k * k);
            o.Joint.localRotation = o.FromTurn * Quaternion.Euler(120f * k * k, 200f * k * k, 60f * k);
            o.Joint.localScale = Vector3.one * Mathf.Lerp(1f, 0.06f, k * k * k);
            if (k >= 1f) { o.Joint.gameObject.SetActive(false); o.Joint.localScale = Vector3.one; o.Going = -1f; }
        }

        void Herd(TakenState s, float dt)
        {
            float t = s.Time;
            for (int i = 0; i < beasts.Length; i++)
            {
                var o = loose[FirstCow + i];
                var b = beasts[i];
                var c = s.Cows[i];
                if (c.Gone) { Gone(o, 0.55f, dt); continue; }
                bool up = s.Ship.Lifting == FirstCow + i;
                float lift = up ? s.Ship.Lift : 0f;
                b.Speed = Mathf.Lerp(b.Speed, c.Speed, 1f - Mathf.Exp(-6f * dt));
                b.Step += b.Speed * dt;
                float walk = Mathf.Clamp01(b.Speed / 0.8f), beat = b.Step * (b.Speed > 2f ? 1.9f : 3.1f);
                o.Joint.localPosition = V(c.At, 3.4f * lift * lift + 0.03f * walk * Mathf.Abs(Mathf.Sin(beat)));
                o.Joint.localRotation = Quaternion.Euler(6f * lift * Mathf.Sin(t * 9f) - 14f * lift, c.Yaw + 50f * lift * lift, 10f * lift * Mathf.Sin(t * 7f));
                for (int k = 0; k < 4; k++)
                {
                    float phase = beat + (k == 0 || k == 3 ? 0f : Mathf.PI) + (k > 1 ? 0.5f : 0f);
                    b.Legs[k].localRotation = Quaternion.Euler((b.Speed > 2f ? 34f : 20f) * walk * Mathf.Sin(phase) + lift * (30f * Mathf.Sin(t * 15f + k * 1.9f)), 0f, 0f);
                }
                // Chewing at the grass, unless something is up.
                bool calm = c.Fear <= 0f && b.Speed < 0.15f && !up && Mathf.PerlinNoise(t * 0.06f, i * 5.3f) > 0.38f;
                b.Low = Mathf.MoveTowards(b.Low, calm ? 1f : 0f, dt * (calm ? 0.7f : 2.5f));
                float low = Mathf.SmoothStep(0f, 1f, b.Low);
                b.Head.localRotation = Quaternion.Euler(50f * low + 3f * low * Mathf.Sin(t * 5.1f + i) + 5f * walk * Mathf.Sin(beat) - 24f * lift, (1f - low) * 24f * Mathf.Sin(t * 0.37f + i * 2f), (1f - low) * 4f * Mathf.Sin(t * 0.9f + i));
                b.Tail.localRotation = Quaternion.Euler(lift * -70f, 0f, 24f * Mathf.Sin(t * 1.9f + i * 1.3f) * Mathf.PerlinNoise(t * 0.5f, i));
                o.Going = up ? -2f : -1f;
            }
        }

        void People(TakenState s, float dt)
        {
            Vector3 raise = Vector3.zero;
            if (s.Outcome == 1)
            {
                // Up the beam, and out of sight inside.
                float k = Mathf.SmoothStep(0f, 1f, (over - 0.45f) / 1.5f);
                raise = V(s.Ship.At - s.Farmer.At) * Mathf.SmoothStep(0f, 1f, over / 0.7f) + Vector3.up * (k * (shipAt.y + Belly - 1.0f));
            }
            else if (s.Outcome == 2) raise = V(s.Ship.At - s.Farmer.At) + shipAt - V(s.Ship.At) + Vector3.up * 3.25f;
            farmer.Body.Raise = raise;
            farmer.Body.FarmerBody(s, over, dt);
            alien.Body.AlienBody(s, shot, over, dt);
            bool hidden = s.Farmer.Hidden >= 0 && s.Farmer.In > 0.5f || s.Outcome == 1 && over > 1.95f;
            farmer.Place(!hidden, s.Farmer.TorchOn, s.Farmer.Shells > 0 || bang < 0.8f);
            alien.Place(s.Alien.Out && !(s.Outcome == 1) && !(s.Outcome == 3 && over > 0.3f));
        }

        /// <summary>The alien's colour as ink has it, with less of it on the paper.</summary>
        Color Pale(float white) => Color.Lerp(TakenLook.Hue(colors[pilot]), Color.white, white);

        /// <summary>What a player's page shows of how they are: danger creeps in from the edges, a blow sends the colours beside the lines.</summary>
        void Mood(TakenState s, int i, bool on)
        {
            var page = pages[i];
            bool flying = s.Ship.State == ShipPhase.Flying;
            page.Rush = page.Slip = page.Blind = 0f;
            page.Dark = 0.42f;
            page.Edge = Color.clear;
            if (!on)
            {
                bool good = (i == pilot) == (s.Outcome == 1);
                page.Edge = UI.Alpha(good ? new Color(1f, 1f, 0.25f) : new Color(1f, 0f, 0f), 0.35f * Mathf.Clamp01(over * 2f));
                return;
            }
            float beat = UI.Pulse(14f);
            if (i == pilot)
            {
                if (flying) { page.Edge = s.Ship.Heat ? new Color(0.5f, 0f, 0.75f, 0.5f) : Color.clear; return; }
                float blind = Mathf.Clamp01(s.Alien.Dazzled * 1.5f);
                page.Rush = Mathf.Clamp01(s.Alien.Leaping * 5f) * 0.8f;
                page.Slip = Mathf.Max(blind * 0.7f, s.Alien.Down > 0f ? 0.6f : 0f);
                page.Blind = blind;
                page.Edge = s.Alien.Down > 0f ? new Color(1f, 0f, 0f, 0.7f) : new Color(1f, 1f, 0.5f, 0.9f * Mathf.Clamp01(s.Glare / Rules.GlareTime));
                return;
            }
            var me = s.Farmer;
            var team = TakenLook.Hue(colors[pilot]);
            float near = s.Alien.Out ? Mathf.Clamp01(1.2f - (s.Alien.At - me.At).magnitude / 9f) : 0f;
            page.Rush = me.Sprinting ? 0.22f : 0f;
            page.Slip = me.Stun > 0f ? 0.9f : me.InBeam > 0f ? 0.45f : 0f;
            page.Dark = 0.42f + 0.5f * (me.Hidden >= 0 ? me.In : 0f) + (me.Held ? 0.3f : 0f);
            if (me.InBeam > 0f) page.Edge = UI.Alpha(team, 0.65f + 0.25f * beat);
            else if (me.Stun > 0f) page.Edge = UI.Alpha(team, 0.7f);
            else if (me.Held) page.Edge = new Color(1f, 0f, 0f, 0.6f);
            else if (near > 0f) page.Edge = new Color(1f, 0f, 0f, 0.5f * near * (0.6f + 0.4f * UI.Pulse(7f)));
            else if (me.Shown > 0f) page.Edge = new Color(1f, 0.25f, 0f, 0.35f * Mathf.Clamp01(me.Shown * 2f));
        }

        static Vector2 Mine(int player, TakenState newest) => newest != null && player == 1 && NetSession.Instance != null ? NetSession.Instance.LookOffset : Vector2.zero;

        void Look(TakenState s, float dt, TakenState newest)
        {
            int f = 1 - pilot;
            var from = newest ?? s;
            if (s.Outcome == 0)
            {
                var look = Mine(f, newest);
                eyes[f].Farmer(s, farmer.Body, from.Farmer.Yaw + look.x, Mathf.Clamp(from.Farmer.Pitch + look.y, -80f, 80f), dt);
                look = Mine(pilot, newest);
                if (s.Ship.State == ShipPhase.Parked) eyes[pilot].Alien(s, alien.Body, from.Alien.Yaw + look.x * from.Alien.Turning, Mathf.Clamp(from.Alien.Pitch + look.y * from.Alien.Turning, -80f, 80f), 0f, dt);
                else eyes[pilot].Alien(s, alien.Body, from.Ship.View + look.x, Mathf.Clamp(from.Ship.Pitch - look.y, Rules.PilotLow, Rules.PilotSteep), 0f, dt);
            }
            else
            {
                var hips = farmer.Body.Of(Bone.Torso);
                var star = s.Outcome == 1 ? Vector3.Lerp(hips + Vector3.up * 0.3f, shipAt + Vector3.up * 2.6f, 0.25f + 0.45f * Mathf.SmoothStep(0f, 1f, (over - 0.7f) / 1.4f)) : s.Outcome == 2 ? Vector3.Lerp(V(s.Ship.At, 2f), shipAt + Vector3.up * 2f, 0.62f) : V(s.Farmer.At, 1.42f);
                for (int i = 0; i < 2; i++) eyes[i].Leave(s, star, over, dt);
            }
            farmer.Arms.FarmerArms(s, eyes[f].At, eyes[f].Turn, Mathf.Clamp01(1f - bang * 3f), dt);
            alien.Arms.AlienArms(s, eyes[pilot].At, eyes[pilot].Turn, shot, dt);
            farmer.Place(farmer.Shown, s.Farmer.TorchOn, s.Farmer.Shells > 0 || bang < 0.8f);
            alien.Place(alien.Shown);

            bool on = s.Outcome == 0;
            heat = Mathf.MoveTowards(heat, s.Ship.Heat && s.Ship.State == ShipPhase.Flying && on ? 1f : 0f, dt * 5f);
            dark = Mathf.MoveTowards(dark, !on ? 0f : s.Ship.State == ShipPhase.Parked ? 1f : 0.35f, dt * 1.5f);
            for (int i = 0; i < 2; i++)
            {
                cams[i].transform.SetPositionAndRotation(eyes[i].At, eyes[i].Turn);
                cams[i].fieldOfView = eyes[i].Fov;
                Mood(s, i, on);
            }
        }

        /// <summary>Just before a camera draws: what only this one sees.</summary>
        void Seen(int player)
        {
            var s = now;
            bool aliens = player == pilot, on = s.Outcome == 0, inside_ = eyes[player].Inside;
            farmer.Seen(!aliens && inside_, aliens && on && s.Farmer.Hidden < 0 ? Mathf.Clamp01(s.Farmer.Shown * 2.5f) : 0f);
            alien.Seen(aliens && inside_);
            night.Seen(eyes[player].At, aliens ? dark : 0f, aliens ? heat : 0f, aliens ? 1f : 0.35f);

            // What the pulse found, through walls and all.
            float since = s.Alien.PulseAge;
            for (int i = 0; i < ghosts.Length; i++)
            {
                bool hot = aliens && on && !TakenState.Has(s.Gone, i) && s.Warm[i] >= Rules.WarmShows && s.Ship.State == ShipPhase.Parked && since < Rules.PulseShows + 1.3f && since * Rules.PulseSpeed > (Farm.Hideouts[i].At - s.Alien.PulseAt).magnitude && (Farm.Hideouts[i].At - s.Alien.PulseAt).magnitude < Rules.PulseRange;
                ghosts[i].enabled = hot;
                if (!hot) continue;
                block.Clear();
                block.SetVector("_Color", new Vector4(1f, 0.42f, 0.30f, 0.7f * s.Warm[i] * Mathf.Clamp01((Rules.PulseShows + 1.3f - since) * 1.5f)));
                ghosts[i].SetPropertyBlock(block);
            }

            // What they could get their hands on.
            float beat = 0.55f + 0.25f * Mathf.Sin(s.Time * 5f);
            for (int i = 0; i < FirstCow; i++)
            {
                bool roof = i < FirstHideout;
                int h = i - FirstHideout;
                float mine = !on ? 0f : aliens ? (s.Ship.State == ShipPhase.Flying ? (s.Grip == i ? 0.30f * beat : 0f) : !roof && s.Searchable == h ? 0.32f * beat : 0f) : 0f;
                float hand = !on || aliens || roof ? 0f : s.Reach == Job.Hide && s.ReachWhich == h ? 0.24f * beat : 0f;
                foreach (var r in loose[i].Parts) TakenLook.Paint(r, colors[player], 1f, roof ? 0f : 0.9f * s.Warm[h], 0f, 0f, hand, mine);
            }
            for (int i = FirstCow; i < loose.Length; i++)
            {
                float mine = on && aliens && s.Grip == i ? 0.30f * beat : 0f;
                foreach (var r in loose[i].Parts) TakenLook.Paint(r, colors[player], 1f, 0.92f, 0f, i - FirstCow + 1, 0f, mine);
            }
        }

        // ---------------------------------------------------------------- small things

        void Little(TakenState s, float dt)
        {
            float t = s.Time;
            fan.localRotation = Quaternion.Euler(0f, 0f, t * 70f + 22f * Mathf.Sin(t * 0.4f));

            if (s.Alien.RayOn && s.Outcome == 0)
            {
                var bolt = V(s.Alien.RayAt, 1.35f);
                fx.Orb(bolt, Pale(0.2f), 1.15f + 0.12f * Mathf.Sin(t * 40f));
                spark -= dt;
                if (spark <= 0f && dt > 0f) { spark = 0.03f; fx.Sparks(bolt + Random.insideUnitSphere * 0.15f, Pale(0.2f), 1, 0.6f, 0.16f, 0.3f, 0f); }
            }

            if (s.Farmer.Calls > 0 && s.Farmer.Hidden < 0 && s.Outcome == 0 && Mathf.Repeat(t, 0.8f) < 0.2f) fx.Light(farmer.Body.Of(Bone.Torso) + farmer.Body.Turn[(int)Bone.Torso] * new Vector3(0.05f, 0.34f, -0.19f), alarm, 0.16f);
            if (dt <= 0f) return;

            // The wind the ship makes, and what rises in its beam.
            var under = new Vector2(shipAt.x, shipAt.z);
            puff -= dt; mote -= dt; fly -= dt;
            bool blows = shipAt.y > 0.3f && shipAt.y < 15f && s.Ship.State != ShipPhase.Parked || s.Outcome != 0 && shipAt.y > 0.3f && shipAt.y < 12f;
            if (blows && puff <= 0f)
            {
                float near = Mathf.Clamp01(1.25f - shipAt.y / 14f);
                puff = Mathf.Lerp(0.22f, 0.07f, near);
                float a = Random.value * 2f * Mathf.PI;
                var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                if (Farm.RoofOver(under + way * 2f) < 0) fx.Puff(V(under + way * Random.Range(1.6f, 3.0f), 0.2f), dust, 0.2f, 0.7f + 0.6f * near, 0.9f, V(way * (2.2f + 4f * near), 0.3f), 1.2f);
            }
            if (lit > 0.5f && mote <= 0f)
            {
                mote = 0.05f;
                var at = under + Random.insideUnitCircle * 1.9f;
                float floor = Farm.RoofOver(at) is int r && r >= 0 && !TakenState.Has(s.Ripped, r) ? 4.5f : 0.1f;
                fx.Ember(V(at, floor + Random.value * 2f), Pale(0.5f), Random.Range(0.08f, 0.2f), 1.1f, Vector3.up * Random.Range(4f, 9f), -3f);
            }
            // Fireflies over the pasture and along the corn, as long as nobody frightens them.
            if (fly <= 0f && s.Morning < 0.25f && s.Outcome == 0)
            {
                fly = 0.22f;
                var at = new Vector2(Random.Range(-34f, 34f), Random.Range(-29f, 29f));
                if (Farm.RoofOver(at) < 0 && (at - under).sqrMagnitude > 90f) fx.Ember(V(at, Random.Range(0.4f, 1.8f)), new Color(1f, 1f, 0.25f), 0.10f, 2.6f, Random.insideUnitSphere * 0.5f);
            }

            if (Random.value < dt * 9f)
            {
                if (s.Loud((int)Racket.Tractor)) fx.Puff(new Vector3(19.75f, 2.15f, 11.85f), soot, 0.14f, 0.7f, 1.4f, new Vector3(-0.2f, 1.3f, 0f), 0.6f);
                if (s.Farmer.Stun > 0f && s.Outcome == 0) fx.Sparks(farmer.Body.Of(Bone.Torso) + Random.insideUnitSphere * 0.5f, Pale(0.3f), 1, 1f, 0.24f, 0.3f, 0f);
                if (s.Farmer.Held && s.Outcome == 0 && s.Alien.Going.sqrMagnitude > 0.5f) fx.Puff(V(s.Farmer.At, 0.1f), dust, 0.12f, 0.45f, 0.7f, Vector3.up * 0.3f);
                if (s.Outcome == 2 && over < 4f) fx.Puff(shipAt + Vector3.up * 2.4f + Random.insideUnitSphere, smoke, 0.3f, 1.3f, 1.4f, Vector3.down * 0.6f);
            }
        }

        /// <summary>Every camera near enough feels it.</summary>
        void Shake(Vector2 at, float amount, float reach)
        {
            for (int i = 0; i < 2; i++)
            {
                float far = (new Vector2(cams[i].transform.position.x, cams[i].transform.position.z) - at).magnitude;
                if (far < reach) Fx.Shake(cams[i], amount * (1f - far / reach));
            }
        }

        void Bits(Vector3 at, Color color, int count, float size, float speed, float wide)
        {
            for (int i = 0; i < count; i++)
            {
                var v = Random.insideUnitSphere;
                fx.Chip(at + new Vector3(v.x * wide, Mathf.Abs(v.y) * wide * 0.4f, v.z * wide), color, size * Random.Range(0.8f, 1.8f), new Vector3(v.x, Mathf.Abs(v.y) + 0.4f, v.z) * speed, Random.Range(0.7f, 1.4f), Random.Range(-9f, 9f));
            }
        }

        void Dust(Vector2 at, int count, float wide, float high, float size)
        {
            for (int i = 0; i < count; i++) { var v = Random.insideUnitCircle; fx.Puff(V(at + v * wide, Random.Range(0.1f, high)), dust, size * 0.25f, size * Random.Range(0.5f, 1f), Random.Range(0.6f, 1.1f), V(v * 1.6f, 0.4f), 1.6f); }
        }

        void Sent(int which)
        {
            var o = loose[which];
            if (!o.Joint.gameObject.activeSelf) return;
            o.Going = 0f; o.From = o.Joint.localPosition; o.FromTurn = o.Joint.localRotation;
        }

        void React(TakenState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What), f = 1 - pilot;
            var at = V(m.At);
            var own = Pale(0.2f);
            switch (m.Kind)
            {
                case Happening.Ripped:
                    Sent(n);
                    float tall = loose[n].Home.y;
                    Bits(V(m.At, tall), wood, 26, 0.34f, 4.2f, 2.2f);
                    for (int i = 0; i < 12; i++) fx.Puff(V(m.At + Random.insideUnitCircle * 2.2f, tall - 0.6f), smoke, 0.5f, Random.Range(1f, 2.2f), 1.3f, new Vector3(Random.Range(-1f, 1f), 1.2f, Random.Range(-1f, 1f)), 1f);
                    Shake(m.At, 0.55f, 26f);
                    break;
                case Happening.Taken:
                    Sent(n);
                    if (n < FirstCow) { Bits(at + Vector3.up * 0.4f, Farm.Hideouts[n - FirstHideout].What == Cover.Hay || Farm.Hideouts[n - FirstHideout].What == Cover.Stack ? straw : wood, 22, 0.16f, 3.4f, 1.1f); Dust(m.At, 8, 1.2f, 0.6f, 1.2f); }
                    Shake(m.At, 0.28f, 18f);
                    break;
                case Happening.Tagged: fx.Sparks(V(m.At, 1.3f), alarm, 10, 2f, 0.2f); break;
                case Happening.Spilled: Bits(V(m.At, 1f), straw, 14, 0.14f, 2.5f, 0.6f); eyes[f].Kick -= 9f; Fx.Shake(cams[f], 0.6f); break;
                case Happening.Landed:
                    for (int i = 0; i < 22; i++) { float a = i * 0.2856f; var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); fx.Puff(V(m.At + way * 2f, 0.3f), dust, 0.6f, Random.Range(1.4f, 2.4f), 1.4f, V(way * 6f, 0.4f), 2f); }
                    Shake(m.At, 0.75f, 30f);
                    break;

                case Happening.Step: if (n == 2) fx.Puff(V(m.At, 0.08f), dust, 0.08f, 0.3f, 0.45f, Vector3.up * 0.3f); break;
                case Happening.Rustle: Bits(V(m.At, 1.2f), leaf, 3, 0.16f, 0.8f, 0.5f); break;
                case Happening.HideIn: case Happening.HideOut: if (n >= 0 && n < Farm.Hideouts.Length) { loose[FirstHideout + n].Knock = 0.8f; Straw(n, 7); } break;
                case Happening.Searching: loose[FirstHideout + n].Knock = 1f; Straw(n, 9); break;
                case Happening.Empty: case Happening.Found: if (n >= 0 && n < Farm.Hideouts.Length && m.Kind == Happening.Empty) { loose[FirstHideout + n].Knock = 1f; Straw(n, 14); } break;
                case Happening.Shot:
                    bang = 0f;
                    var muzzle = farmer.Tip(eyes[f].Inside && cams[f].enabled, false, out _);
                    var ahead = Quaternion.Euler(-s.Farmer.Pitch, s.Farmer.Yaw, 0f) * Vector3.forward;
                    night.Flash(muzzle + ahead * 0.4f, new Color(1f, 0.66f, 0.30f), 9f);
                    for (int i = 0; i < 9; i++) fx.Streak(muzzle + ahead * 0.3f, muzzle + (ahead + Random.insideUnitSphere * 0.13f).normalized * Rules.GunRange, fire, 0.02f, 0.08f);
                    for (int i = 0; i < 7; i++) fx.Puff(muzzle + ahead * (0.12f * i + 0.1f), smoke, 0.08f, Random.Range(0.3f, 0.6f), 1.0f, ahead * (2.6f - 0.25f * i) + Vector3.up * 0.4f, 2f);
                    eyes[f].Kick += 11f; eyes[f].Roll += Random.Range(-3f, 3f);
                    Fx.Shake(cams[f], 0.8f);
                    break;
                case Happening.GotGun: fx.Sparks(V(m.At, 0.9f), fire, 8, 1.2f, 0.16f); break;
                case Happening.Wiring:
                    var pod = shipAt + ship.rotation * new Vector3(Random.Range(-0.2f, 0.2f), 1.95f, 1.0f);
                    fx.Sparks(pod, fire, 12, 2.4f, 0.16f, 0.5f); fx.Flash(pod, fire, 0.7f, 0.1f);
                    night.Flash(pod, new Color(0.8f, 0.9f, 1f), 1.6f);
                    break;
                case Happening.Struggle: eyes[f].Roll += Random.Range(-5f, 5f); eyes[pilot].Roll += Random.Range(-2.5f, 2.5f); break;
                case Happening.Free: Dust(m.At, 7, 0.5f, 0.8f, 0.9f); Fx.Shake(cams[pilot], 0.7f); eyes[pilot].Kick += 8f; break;
                case Happening.Tumble: Dust(m.At, 5, 0.5f, 0.6f, 0.8f); eyes[f].Kick -= 6f; break;

                case Happening.Leap: Dust(m.At, 5, 0.4f, 0.3f, 0.9f); break;
                case Happening.Stumble: Dust(m.At, 4, 0.5f, 0.3f, 0.8f); Fx.Shake(cams[pilot], 0.35f); eyes[pilot].Kick -= 8f; break;
                case Happening.Ray: shot = 0f; night.Flash(V(m.At, 1.6f), own, 2.4f); eyes[pilot].Kick += 2.5f; break;
                case Happening.RayHit:
                    fx.Sparks(V(m.At, 1.2f), own, 22, 4f, 0.26f, 0.6f); fx.Flash(V(m.At, 1.2f), own, 2.6f, 0.14f);
                    fx.Ring(V(m.At, 1.2f), own, 0.2f, 1.6f);
                    night.Flash(V(m.At, 1.4f), own, 4f);
                    Fx.Shake(cams[f], 0.9f);
                    break;
                case Happening.RayMiss: fx.Sparks(V(m.At, 1.35f), own, 12, 2.6f, 0.2f, 0.4f); fx.Flash(V(m.At, 1.35f), own, 1.2f, 0.1f); night.Flash(V(m.At, 1.35f), own, 2f); break;
                case Happening.Grabbed: Dust(m.At, 7, 0.5f, 0.6f, 1f); Fx.Shake(cams[f], 1f); Fx.Shake(cams[pilot], 0.4f); eyes[f].Kick -= 14f; break;
                case Happening.Dazzled: Fx.Shake(cams[pilot], 0.5f); eyes[pilot].Kick += 7f; break;
                case Happening.Downed:
                    fx.Sparks(V(m.At, 1.3f), own, 16, 3f, 0.2f, 0.6f); fx.Flash(V(m.At, 1.3f), fire, 1.6f, 0.12f);
                    Dust(m.At, 9, 0.7f, 0.5f, 1.1f);
                    Fx.Shake(cams[pilot], 1.2f);
                    eyes[pilot].Kick += 22f;
                    break;
                case Happening.Startled: if (n < 0) { Fx.Shake(cams[pilot], 0.6f); eyes[pilot].Kick += 8f; } break;
                case Happening.Tracker: fx.Ring(V(m.At, 1.1f), alarm, 0.2f, 2.4f, 0.6f); break;
                case Happening.Abducted: Shake(m.At, 0.5f, 20f); break;
            }
        }

        void Straw(int hideout, int count)
        {
            var h = Farm.Hideouts[hideout];
            bool hay = h.What == Cover.Hay || h.What == Cover.Stack || h.What == Cover.Truck;
            Bits(V(Vector2.Lerp(h.At, h.Door, 0.75f), h.High * 0.5f), hay ? straw : smoke, hay ? count : count / 3, 0.12f, 1.6f, 0.45f);
        }
    }
}
