using TrafficStop.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrafficStop
{
    /// <summary>Tells the view whose camera is about to draw.</summary>
    public sealed class CauseLens : MonoBehaviour
    {
        public System.Action Before;
        void OnPreCull() => Before?.Invoke();
    }

    /// <summary>Clears up what was made by hand once the round's scene goes.</summary>
    public sealed class CauseEnd : MonoBehaviour
    {
        public System.Action Then;
        void OnDestroy() => Then?.Invoke();
    }

    /// <summary>
    /// Everything on screen but the HUD, drawn from a CauseState: the two cars on the bridge, and the two people. The
    /// light is CauseNight's, the driver's car CauseWagon's, bodies are CauseBody's.
    /// </summary>
    public sealed class CauseView
    {
        static readonly Color dust = new Color(0.24f, 0.22f, 0.20f, 0.26f), smoke = new Color(0.30f, 0.31f, 0.34f, 0.30f);

        readonly Transform root;
        readonly int cop;
        readonly Color[] colors = Make.PlayerColors;
        readonly Camera[] cams = new Camera[2];
        readonly PostFx[] posts = new PostFx[2];
        readonly CauseEye[] eyes = { new CauseEye(), new CauseEye() };
        readonly CauseMood mood = new CauseMood();
        readonly CauseWagon wagon;
        readonly CauseRoad road;
        readonly CauseNight night;
        readonly CauseMirrors mirrors;
        readonly CauseBody driver, officer;
        readonly CauseAudio audio;
        readonly CauseHud hud;
        readonly Transform cruiser, dog, hat, notebook, ownNotebook;
        readonly MeshRenderer cruiserLook, screen;
        readonly MeshRenderer[] around, dogLook, hatLook, notes, ownNotes;
        readonly Transform[] flying = new Transform[Rules.Pieces];

        CauseState now = new CauseState();
        int heard = -1;
        float over, bark = 9f, puff, blind, dark;
        Vector3 hatWas;

        public CauseView(Transform root, int cop)
        {
            this.root = root;
            this.cop = cop;
            int d = 1 - cop;
            night = new CauseNight(root);
            road = new CauseRoad(root);
            wagon = new CauseWagon(root, colors[d]);

            cruiser = CauseLook.Joint("Cruiser", root);
            cruiserLook = CauseLook.Part("Cars", "Cruiser", cruiser);
            var terminal = CauseLook.Joint("Terminal", cruiser, new Vector3(-0.96f, 1.05f, 0.25f));
            var body = CauseLook.Part("Props", "Terminal", terminal);
            screen = CauseLook.Part("Props", "Screen", terminal);
            // It has its head out of the window on the far side, and an opinion.
            dog = CauseLook.Joint("Dog", cruiser, new Vector3(0.52f, 0.50f, -0.42f));
            var nose = CauseLook.Part("Dog", "Dog", dog);
            around = new[] { cruiserLook, body, screen };
            dogLook = new[] { nose };

            hat = CauseLook.Joint("Lost hat", root);
            var lost = CauseLook.Part("Officer", "Hat", hat);
            lost.transform.localPosition = new Vector3(0f, -0.13f, 0f);
            hatLook = new[] { lost };

            driver = new CauseBody("Driver", root, colors[d]);
            officer = new CauseBody("Officer", root, colors[cop]);
            notebook = Notes(out notes); ownNotebook = Notes(out ownNotes);
            foreach (var r in ownNotes) r.shadowCastingMode = ShadowCastingMode.Off;

            for (int i = 0; i < flying.Length; i++) { flying[i] = CauseLook.Joint("Out of the window", root); CauseLook.Part("Props", "Package", flying[i]); flying[i].gameObject.SetActive(false); }

            for (int i = 0; i < 2; i++)
            {
                int player = i;
                var cam = cams[i] = Make.Cam(root, i == cop ? "Officer's eyes" : "Driver's eyes", Color.black);
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 420f;
                cam.gameObject.AddComponent<PlayerView>().Player = i;
                cam.gameObject.AddComponent<CauseLens>().Before = () => Seen(player);
                var post = posts[i] = cam.GetComponent<PostFx>();
                post.Set(Linear ? 0.60f : 0.42f, Linear ? 1f : 0.88f, 0.32f, 1.08f, 0.12f);
                post.Occlusion = 0.4f;
                post.Grain = Linear ? 0.04f : 0.16f;
            }
            mirrors = new CauseMirrors(root, wagon);
            audio = new CauseAudio(root.gameObject);
            hud = new CauseHud(OnScreen);
            root.gameObject.AddComponent<CauseEnd>().Then = () => { night.Drop(); road.Drop(); mirrors.Drop(); };
        }

        Transform Notes(out MeshRenderer[] parts)
        {
            var j = CauseLook.Joint("Notebook", root);
            var pen = CauseLook.Joint("Pen", root);
            parts = new[] { CauseLook.Part("Props", "Notebook", j), CauseLook.Part("Props", "Pen", pen) };
            return j;
        }

        static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;
        static Vector3 V(Vector2 p, float high = 0f) => new Vector3(p.x, high, p.y);

        /// <summary>Where on a player's part of the screen a spot is, from 0 to 1, y down. False if it's behind them.</summary>
        bool OnScreen(int player, Vector3 at, out Vector2 where)
        {
            var q = cams[player].WorldToViewportPoint(at);
            where = new Vector2(q.x, 1f - q.y);
            return q.z > 0f;
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>newest: online, for the joiner, the last that came in; they turn their own head from that.</summary>
        public void Update(CauseState s, float dt, CauseState newest = null)
        {
            now = s;
            float going = dt * Mathf.Min(1f, s.Pace <= 0f ? 0f : s.Pace);
            if (s.Outcome != 0) over += going;
            mood.Shrug += going; mood.Points += going; mood.Over = over; bark += going;

            if (heard < 0 || s.MomentCount < heard) heard = s.MomentCount;
            for (int n = Mathf.Max(heard, s.MomentCount - StopSim.Kept); n < s.MomentCount; n++)
            {
                var m = s.Moments[n % StopSim.Kept];
                React(s, m);
                audio.React(s, m);
                hud.React(s, m);
            }
            heard = s.MomentCount;

            // The cruiser rolls in once somebody has been pulled over.
            float in_ = s.Phase == Phase.Stop ? Mathf.Clamp01(1f - s.Since / 1.6f) : 0f;
            cruiser.localPosition = new Vector3(Car.Cruiser.x - 2.2f * in_ * in_, 0f, Car.Cruiser.y - 24f * in_ * in_);
            cruiser.localRotation = Quaternion.Euler(0.9f * Mathf.Exp(-Mathf.Pow((s.Since - 1.45f) * 5f, 2f)) * (s.Phase == Phase.Stop ? 1f : 0f), 9f * in_, 0f);
            wagon.Update(s, over, going);
            road.Update(s, going);

            Minds(s, going);
            driver.Package = s.Driver.Holding;
            officer.Package = s.Outcome == 1; // what's this, then?
            officer.Hat = !s.Officer.HatOff;
            officer.Bar = s.Tool == Tool.Crowbar && s.Phase == Phase.Look && s.Outcome == 0;
            officer.Torch = s.Phase == Phase.Look || mood.Note < 0.5f && mood.Types < 0.5f;
            driver.Body.DriverBody(s, mood, going);
            officer.Body.OfficerBody(s, mood, going);
            Look(s, going, newest);

            bool own = eyes[cop].Inside && cams[cop].enabled && GameManager.ViewportFor(cop).HasValue && !GameManager.ViewportFor(1 - cop).HasValue;
            var held = officer.Tip(own, Quaternion.Euler(-s.Officer.Pitch, s.Officer.Yaw, 0f), s.Officer.Eye, out var way);
            bool lit = s.Phase != Phase.Hide && !(s.Phase == Phase.Stop && s.Since < 2.4f);
            night.Update(s, wagon, road, cruiser.localPosition, held, way, lit, over, going);
            Things(s, going);
            audio.Update(s, eyes, road, over, dt);
        }

        public void DrawHud(CauseState s) => hud.Draw(s, over);

        /// <summary>What the two of them are busy with, as far as their hands need to know.</summary>
        void Minds(CauseState s, float dt)
        {
            mood.Car = wagon.At; mood.CarTurn = wagon.Turn;
            mood.Cruiser = cruiser.localPosition;
            bool talks = s.Phase == Phase.Stop && s.Outcome == 0 && s.Step != Step.Papers && s.Since > Rules.GetOut && !s.Interrupted && s.Officer.LookAway <= 0f
                && (s.Step != Step.Ask || s.Reach == Reach.Ask) && s.Officer.SlapAgo > 0.6f;
            bool types = s.Outcome == 0 && s.Reach == Reach.Papers && s.Officer.Going.sqrMagnitude < 0.3f;
            mood.Note = Mathf.MoveTowards(mood.Note, talks ? 1f : 0f, dt * 4f);
            mood.Types = Mathf.MoveTowards(mood.Types, types ? 1f : 0f, dt * 5f);
            // Nobody wants to be in the way of what's about to drive off.
            if (s.Outcome != 2) return;
            float away = Mathf.SmoothStep(0f, 1f, over / 0.8f), side = s.Officer.At.x < 0f ? -1f : 1f;
            bool ahead = s.Officer.At.y > 1.5f;
            float free = ahead ? 2.3f : 1.75f;
            mood.Aside = new Vector2(side * Mathf.Max(0f, free - Mathf.Abs(s.Officer.At.x)) * away, 0f);
        }

        static Vector2 Mine(int player, CauseState newest) => newest != null && player == 1 && NetSession.Instance != null ? NetSession.Instance.LookOffset : Vector2.zero;

        void Look(CauseState s, float dt, CauseState newest)
        {
            int d = 1 - cop;
            var from = newest ?? s;
            if (s.Outcome == 0)
            {
                var look = Mine(d, newest);
                eyes[d].Driver(s, Mathf.Clamp(from.Driver.Yaw + look.x, -128f, 172f), Mathf.Clamp(from.Driver.Pitch + look.y, -84f, 48f), dt);
                look = Mine(cop, newest);
                // Somebody else has hold of their eyes for as long as these last.
                bool theirs = s.Officer.LookAway <= 0f && s.Trouble != Nuisance.Radio && !(s.Phase == Phase.Stop && s.Since < Rules.GetOut);
                var o = theirs ? from.Officer : s.Officer;
                if (!theirs) look = Vector2.zero;
                eyes[cop].Officer(s, officer.Arms, cruiser.localPosition, o.Yaw + look.x, Mathf.Clamp(o.Pitch + look.y, -80f, 70f), dt);
            }
            else
            {
                var star = s.Outcome == 1 ? driver.Body.Of(Bone.Head) + Vector3.up * 0.08f : wagon.At + new Vector3(0f, 0.9f, 0f);
                for (int i = 0; i < 2; i++) eyes[i].Leave(s, star, over, dt);
            }
            driver.Arms.DriverArms(s, mood, eyes[d].At, eyes[d].Turn, dt);
            officer.Arms.OfficerArms(s, mood, eyes[cop].At, eyes[cop].Turn, dt);
            driver.Place(true);
            officer.Place(s.Phase != Phase.Hide && !(s.Phase == Phase.Stop && s.Since < 1.7f));
            // Onto the roof with it, ahead of the rack.
            float left = s.Officer.At.x < 0f ? -1f : 1f;
            officer.Doff(new Vector3(0.45f * left, 1.398f, -0.02f), Quaternion.Euler(0f, 90f * left + 12f, 0f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.7f, officer.Body.Leaning)));

            bool on = s.Outcome == 0;
            float glare = on ? CauseRoad.Glare(s) : 0f;
            blind = Mathf.MoveTowards(blind, glare, dt * (glare > blind ? 9f : 1.5f));
            dark = Mathf.MoveTowards(dark, s.Phase == Phase.Hide ? 0.35f : 0.9f, dt);
            for (int i = 0; i < 2; i++)
            {
                cams[i].transform.SetPositionAndRotation(eyes[i].At, eyes[i].Turn);
                cams[i].fieldOfView = eyes[i].Fov;
                bool mine = i == cop;
                float fear = !on || mine ? 0f : s.Phase == Phase.Look ? 1f - s.Driver.Nerve : Mathf.Clamp01(s.Sure * 1.4f);
                posts[i].Fringe = mine ? 0.7f * blind : 0.5f * fear + (on && s.Driver.Startled > 0f ? 0.5f : 0f);
                posts[i].Vignette = 0.32f + 0.16f * fear + (mine && on && s.Trouble == Nuisance.Radio ? 0.14f : 0f);
                posts[i].Bloom = (Linear ? 0.60f : 0.42f) + (mine ? 0.7f * blind : 0f);
                posts[i].Rush = 0f;
            }
        }

        /// <summary>Just before a camera draws: what only this one sees.</summary>
        void Seen(int player)
        {
            var s = now;
            bool cops = player == cop, inside = eyes[player].Inside, parked = s.Phase == Phase.Hide;
            driver.Seen(!cops && inside);
            officer.Seen(cops && inside);
            if (cops && !inside && s.Outcome == 0) officer.Hide(); // still halfway out of the cruiser
            // While things are being hidden, the officer is a long way back, and sees nothing of it.
            bool far = cops && parked && s.Outcome == 0;
            wagon.Seen(s, !far, !cops, cops);
            if (far) driver.Hide();
            foreach (var r in around) Show(r, !parked);
            foreach (var r in dogLook) Show(r, !parked && s.Tool == Tool.Dog);
            foreach (var r in hatLook) Show(r, s.Officer.HatOff);
            bool writes = mood.Note > 0.5f && s.Outcome == 0;
            foreach (var r in notes) Show(r, writes && !(cops && inside));
            foreach (var r in ownNotes) Show(r, writes && cops && inside);
            night.Seen(eyes[player].At, dark, !(cops && inside));

            if (cops || !inside) return;
            // They see themselves in the mirror whole.
            driver.Seen(false);
            mirrors.Look(wagon);
            driver.Seen(true);
        }

        static void Show(Renderer r, bool on) { if (r.enabled != on) r.enabled = on; }

        // ---------------------------------------------------------------- small things

        static void Held(Transform book, MeshRenderer pen, CausePose p)
        {
            int l = (int)Bone.HandL, r = (int)Bone.HandR;
            // Flat on the palm, which is turned up.
            book.SetPositionAndRotation(p.At[l] + p.Turn[l] * new Vector3(0.01f, -0.040f, 0.075f), Quaternion.LookRotation(p.Turn[l] * Vector3.forward, p.Turn[l] * Vector3.down));
            pen.transform.parent.SetPositionAndRotation(p.At[r] + p.Turn[r] * new Vector3(-0.030f, -0.050f, 0.100f), p.Turn[r] * Quaternion.LookRotation(new Vector3(0.25f, 0.75f, -0.62f), Vector3.right));
        }

        void Things(CauseState s, float dt)
        {
            float t = s.Time;
            Held(notebook, notes[1], officer.Body);
            Held(ownNotebook, ownNotes[1], officer.Arms);

            CauseLook.Paint(cruiserLook, colors[cop], s.Phase == Phase.Hide ? 0f : 1f);
            CauseLook.Paint(screen, colors[cop], (s.Step == Step.Papers ? 1.1f : 0.6f) + 0.06f * Mathf.Sin(t * 40f), s.Phase == Phase.Stop && s.Step == Step.Papers && s.Outcome == 0 ? 0.35f + 0.25f * Mathf.Sin(t * 5f) : 0f);

            // The dog follows the officer with its nose, and says so when it's sure.
            var to = s.Officer.At - new Vector2(cruiser.localPosition.x, cruiser.localPosition.z);
            float turn = Mathf.Clamp(StopSim.Bearing(to), 35f, 100f), woof = bark < 1.5f ? Mathf.Max(0f, Mathf.Sin(bark * 14f)) * (1f - bark / 1.5f) : 0f;
            dog.localRotation = Quaternion.Euler(-9f * woof + 2f * Mathf.Sin(t * 1.3f), Mathf.LerpAngle(dog.localEulerAngles.y, turn, dt <= 0f ? 1f : 1f - Mathf.Exp(-3f * dt)), 3f * Mathf.Sin(t * 0.9f));
            dog.localPosition = new Vector3(0.52f + 0.03f * woof, 0.50f + 0.03f * woof + 0.004f * Mathf.Sin(t * 11f), -0.42f);

            // The hat rolls along, and never quite lies still.
            if (s.Officer.HatOff)
            {
                var want = V(s.HatAt, 0.09f);
                if (s.TroubleFor < 0.05f || hatWas == Vector3.zero) hatWas = s.Officer.Eye + Vector3.up * 0.16f;
                float far = (V(s.HatAt) - V(new Vector2(hatWas.x, hatWas.z))).magnitude;
                hatWas = Vector3.MoveTowards(Vector3.Lerp(hatWas, want, 1f - Mathf.Exp(-3.2f * dt)), want, dt * 0.5f);
                float hop = Mathf.Min(0.35f, far * 0.22f) * Mathf.Abs(Mathf.Sin(t * 8f));
                hat.SetPositionAndRotation(hatWas + Vector3.up * hop, Quaternion.Euler(14f * Mathf.Sin(t * 3.1f) + 60f * Mathf.Clamp01(far) * Mathf.Sin(t * 8f), t * 45f * (0.2f + Mathf.Min(1f, far)), 12f * Mathf.Sin(t * 2.3f)));
            }
            else hatWas = Vector3.zero;

            Falling(s);
            if (dt <= 0f) return;
            puff -= dt;
            if (puff > 0f) return;
            puff = 0.09f;
            // Cold air: a breath now and then, and what comes out of the two exhausts.
            bool leaves = s.Outcome == 2 && over > 0.9f;
            if (s.Phase != Phase.Hide || leaves) Fx.Smoke(root, wagon.At + wagon.Turn * new Vector3(0.45f, 0.30f, -2.50f), UI.Alpha(smoke, leaves ? 0.34f : 0.13f), 0.08f, leaves ? 0.9f : 0.45f, leaves ? 1.6f : 1.1f, new Vector3(Random.Range(-0.1f, 0.2f), 0.25f, -0.5f), 1.2f);
            if (leaves && wagon.Speed < 9f) { float side = Random.value < 0.5f ? -0.8f : 0.8f; Fx.Smoke(root, wagon.At + wagon.Turn * new Vector3(side, 0.08f, -1.7f), dust, 0.25f, 1.7f, 1.3f, new Vector3(side * 0.5f, 0.5f, -1.6f), 1.3f); }
            if (s.Phase == Phase.Stop && s.Since < 1.9f) { float side = Random.value < 0.5f ? -0.8f : 0.8f; Fx.Smoke(root, cruiser.localPosition + new Vector3(side, 0.08f, -1.5f), dust, 0.25f, 1.6f, 1.3f, new Vector3(side * 0.6f, 0.4f, 0.6f), 1.4f); }
            if (road.TruckComes && Mathf.Abs(road.TruckAt.z) < 22f) for (int i = 0; i < 2; i++) Fx.Smoke(root, new Vector3(-6.2f, 0.1f, road.TruckAt.z + 5f - 3f * i), UI.Alpha(dust, 0.2f), 0.4f, 2.4f, 1.3f, new Vector3(1.6f, 0.5f, -7f), 1.6f);
            // There's wind before there's no hat.
            if (s.Coming == Nuisance.Hat) for (int i = 0; i < 3; i++) Fx.Mote(root, s.Officer.Eye + new Vector3(Random.Range(-2.5f, -0.5f), Random.Range(-0.6f, 0.4f), Random.Range(-1f, 1f)), new Color(0.40f, 0.36f, 0.22f), new Vector3(0.03f, 0.004f, 0.02f), new Vector3(4.5f, 0.6f, 1.5f), 0.7f, 500f);
        }

        /// <summary>Over the railing and down into the river, end over end.</summary>
        void Falling(CauseState s)
        {
            for (int i = 0; i < flying.Length; i++)
            {
                bool on = i < s.Gone && s.Falls[i] > 0f;
                if (flying[i].gameObject.activeSelf != on) flying[i].gameObject.SetActive(on);
                if (!on) continue;
                Vector3 from = Car.FarWindow, to = Car.River + new Vector3(0f, 0f, 0.8f * (i % 3 - 1));
                float t = Rules.FallTime - s.Falls[i], up = (to.y - from.y) / Rules.FallTime + 4.905f * Rules.FallTime;
                var at = Vector3.Lerp(from, to, t / Rules.FallTime);
                at.y = from.y + up * t - 4.905f * t * t;
                flying[i].SetPositionAndRotation(at, Quaternion.Euler(300f * t + 40f * i, 20f * i, 410f * t));
            }
        }

        void Paper(Vector3 at, int count)
        {
            for (int i = 0; i < count; i++) Fx.Mote(root, at + Random.insideUnitSphere * 0.05f, Make.Vary(new Color(0.42f, 0.34f, 0.24f), 0.3f), new Vector3(0.012f, 0.003f, 0.010f) * Random.Range(0.6f, 1.6f), Random.insideUnitSphere * 0.5f + Vector3.up * 0.5f, Random.Range(0.5f, 1f), 360f);
        }

        void React(CauseState s, Moment m)
        {
            int n = Mathf.RoundToInt(m.What), d = 1 - cop;
            switch (m.Kind)
            {
                case Happening.PulledOver: Fx.Shake(cams[d], 0.15f); break;
                case Happening.Took: Paper(m.At, 3); break;
                case Happening.Stashed: Paper(m.At, 4); break;
                case Happening.Fumbled: eyes[d].Kick -= 5f; Paper(m.At, 4); break;
                case Happening.Thrown: eyes[d].Roll -= 2f; wagon.Jolt(0.1f, 0.5f); break;
                case Happening.Splash: for (int i = 0; i < 14; i++) Fx.Mote(root, m.At, new Color(0.55f, 0.65f, 0.78f), Vector3.one * Random.Range(0.05f, 0.12f), new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(3f, 6.5f), Random.Range(-1.6f, 1.6f)), 1.2f, 200f); break;
                case Happening.Warning: if (n == (int)Nuisance.Hat) wagon.Jolt(0.15f, 1.6f); break;
                case Happening.Pressed: eyes[d].Kick += 1.5f; break;
                case Happening.Honk: Fx.Shake(cams[d], 0.35f); Fx.Shake(cams[cop], 0.3f); wagon.Jolt(0.3f); break;
                case Happening.Stalled: mood.Shrug = 0f; break;
                case Happening.LookThere: mood.Points = 0f; break;
                case Happening.Slap:
                    wagon.Jolt(1f, m.At.x < 0f ? 1.5f : -1.5f);
                    Fx.Shake(cams[d], 0.9f); Fx.Shake(cams[cop], 0.25f);
                    eyes[d].Kick += 6f; eyes[d].Roll += Random.Range(-4f, 4f);
                    for (int i = 0; i < 5; i++) Fx.Smoke(root, m.At + new Vector3(Random.Range(-0.2f, 0.2f), 0.03f, Random.Range(-0.2f, 0.2f)), UI.Alpha(dust, 0.16f), 0.08f, 0.5f, 0.7f, new Vector3(Random.Range(-0.5f, 0.5f), 0.3f, Random.Range(-0.5f, 0.5f)), 2f);
                    break;
                case Happening.CarPasses:
                    // The whole bridge hums with it.
                    float big = n == (int)Nuisance.Truck ? 1f : 0.3f;
                    wagon.Jolt(1.2f * big, 2.4f * big); Fx.Shake(cams[d], 0.6f * big); Fx.Shake(cams[cop], big);
                    break;
                case Happening.CodeWrong: Fx.Shake(cams[cop], 0.2f); break;
                case Happening.LookBegins: Fx.Shake(cams[d], 0.35f); break;
                case Happening.Searching: wagon.Touch(n); break;
                case Happening.Empty: Paper(m.At, 9); wagon.Jolt(0.25f); break;
                case Happening.Found: Paper(m.At, 16); Fx.Shake(cams[d], 0.6f); Fx.Shake(cams[cop], 0.3f); break;
                case Happening.Sniff: bark = 0f; break;
                case Happening.Missed: eyes[d].Roll += Random.Range(-1.5f, 1.5f); break;
                case Happening.Flinch: Fx.Shake(cams[d], 0.5f); eyes[d].Kick -= 7f; break;
                case Happening.Step: Fx.Smoke(root, m.At + Vector3.up * 0.04f, UI.Alpha(dust, 0.08f), 0.08f, 0.4f, 0.6f, Vector3.up * 0.15f); break;
            }
        }
    }
}
