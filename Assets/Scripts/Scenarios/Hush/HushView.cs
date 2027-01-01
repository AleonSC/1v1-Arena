using Hushed.Sim;
using UnityEngine;

namespace Hushed
{
    /// <summary>Tells the view whose camera is about to draw.</summary>
    public sealed class HushLens : MonoBehaviour
    {
        public System.Action Before;
        void OnPreCull() => Before?.Invoke();
    }

    /// <summary>Clears up what was made by hand once the round's scene goes.</summary>
    public sealed class HushEnd : MonoBehaviour
    {
        public System.Action Then;
        void OnDestroy() => Then?.Invoke();
    }

    /// <summary>
    /// Everything on screen but the HUD, drawn from a HushState: the place in HushStage, everybody else in HushCrowd, blood and
    /// smoke in HushFx.
    /// </summary>
    public sealed class HushView
    {
        readonly HushEye[] eyes = { new HushEye(), new HushEye() };
        readonly Camera[] cams = new Camera[2];
        readonly PostFx[] posts = new PostFx[2];
        readonly HushPerson[] people = new HushPerson[2];
        readonly HushModel[] guns = new HushModel[2], knives = new HushModel[2];
        readonly HushStage stage;
        readonly HushCrowd crowd;
        readonly HushFx fx;
        readonly HushAudio audio;
        readonly HushHud hud;
        readonly float[] drip = new float[2], face = { float.NaN, float.NaN };
        readonly Vector3[] tips = new Vector3[2];
        readonly Transform root;
        HushFilmView opening; // the film before the round: made while the briefing is up, gone once the round starts
        bool filming;
        /// <summary>How far into the film we are: see Scenario.IntroAt.</summary>
        public float IntroAt = -1f;
        int heard = -1, seed = int.MinValue;
        float after, draught;
        bool started, riding;

        static readonly int mine = Shader.PropertyToID("_HushMine");
        static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;

        public HushView(Transform root)
        {
            this.root = root;
            stage = new HushStage(root);
            fx = new HushFx(root);
            crowd = new HushCrowd(root);
            for (int i = 0; i < 2; i++)
            {
                people[i] = new HushPerson(i == 0 ? "Agent" : "Shadow", root);
                foreach (var r in people[i].Model.Renderers) if (r is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = true;
                people[i].Model.Tint(new Color32(0x24, 0x25, 0x2b, 255), new Color32(0x19, 0x1a, 0x1f, 255), i == 0 ? new Color32(0x17, 0x11, 0x0e, 255) : new Color32(0x2a, 0x16, 0x10, 255), i == 0 ? new Color32(0xe0, 0xae, 0x8a, 255) : new Color32(0xe8, 0xbc, 0x9c, 255), Make.PlayerColors[i], 0f, i + 1);
                guns[i] = people[i].Give("Gun", HushPerson.Held.Gun); guns[i].Show(false);
                knives[i] = people[i].Give("Knife", HushPerson.Held.Knife); knives[i].Show(false);

                int player = i;
                var cam = cams[i] = Make.Cam(root, Make.PlayerName(i) + "'s eyes", new Color(0.01f, 0.01f, 0.012f));
                cam.nearClipPlane = 0.06f;
                cam.farClipPlane = 80f;
                cam.gameObject.AddComponent<PlayerView>().Player = i;
                cam.gameObject.AddComponent<HushLens>().Before = () =>
                {
                    if (filming) { Shader.SetGlobalFloat(mine, opening.Whose); return; }
                    Shader.SetGlobalFloat(mine, player + 1); // whose own scarf stands out: see Hushed.shader
                    crowd.Clear(eyes[player].At, people[player].Root.position, riding);
                };
                var post = posts[i] = cam.GetComponent<PostFx>();
                // Last train at night: the colours are in the shaders (Night in Hushed.cginc), the lamps' glow and the dark edges here.
                // In linear colour the same glow and grain show up far more.
                post.Set(Linear ? 0.45f : 0.75f, Linear ? 1f : 0.85f, 0.55f, 1.06f, 0.1f);
                post.Occlusion = 0.5f;
                post.Grain = Linear ? 0.06f : 0.5f;
            }
            audio = new HushAudio(root.gameObject);
            hud = new HushHud(Seen, crowd.Head);
            root.gameObject.AddComponent<HushEnd>().Then = () => { opening?.Drop(); stage.Drop(); fx.Drop(); };
        }

        /// <summary>Where on a player's part of the screen a spot is, from 0 to 1, y down. False if it's behind them.</summary>
        bool Seen(int player, Vector3 at, out Vector2 where)
        {
            var q = cams[player].WorldToViewportPoint(at);
            where = new Vector2(q.x, 1f - q.y);
            return q.z > 0f;
        }

        /// <summary>A player's own turning, at once: `said` is where the rules had them last, `since` what the mouse did after that.</summary>
        public static void Turn(Seat s, Seat said, Vector2 since)
        {
            s.Yaw = Geo.Wrap(said.Yaw + since.x);
            s.Pitch = Mathf.Clamp(said.Pitch + since.y, -Rules.LookDown, Rules.LookUp);
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>newest: online, the joiner's own last update, for turning without delay (see HushStream). Otherwise null.</summary>
        public void Update(HushState s, float dt, HushState newest = null)
        {
            if (IntroAt >= 0f && IntroAt < HushFilm.Seconds) { Film(dt); return; }
            if (IntroAt < 0f) (opening ??= new HushFilmView(root, stage, fx)).Prepare();
            else if (opening != null) Close();
            if (newest != null && s.Going && s.Phase == Phase.Station && newest.Phase == Phase.Station) Turn(s.Seats[1], newest.Seats[1], NetSession.Instance != null ? NetSession.Instance.LookOffset : Vector2.zero);
            if (seed != s.Seed) { seed = s.Seed; fx.Clear(); after = 0f; }
            float step = started ? dt : 0f;
            if (!s.Going) after += Mathf.Max(dt, 1e-4f);
            if (riding != s.Riding) { riding = s.Riding; fx.Clear(); }

            for (int i = 0; i < 2; i++) Body(s, i, step);
            crowd.Update(s, fx, step);
            while (heard < s.MomentCount)
            {
                if (heard < 0) { heard = s.Clock > Rules.Seconds - 1f ? 0 : s.MomentCount; continue; }
                heard = Mathf.Max(heard, s.MomentCount - HushSim.Kept);
                var m = s.Moments[heard++ % HushSim.Kept];
                React(s, m);
                audio.React(s, m);
                hud.React(s, m);
            }
            Wind(s, dt);
            stage.Update(s, fx.Light, dt);
            fx.Update(dt);
            for (int i = 0; i < 2; i++)
            {
                var e = eyes[i];
                if (after > 0.35f && s.How != How.NextStop && s.Outcome != 0) e.Leave(s, people[s.Outcome == 1 ? 1 : 0].Root.position, people[s.Outcome == 1 ? 0 : 1].Root.position, after, dt); else e.Update(s, i, dt);
                cams[i].transform.SetPositionAndRotation(e.At, e.Turn);
                cams[i].fieldOfView = e.Zoom;
                float hurt = Mathf.Exp(-s.Seats[i].SinceHurt * 3f);
                posts[i].Fringe = 0.04f + 0.9f * hurt + (s.Going ? 0.25f * Mathf.Clamp01(1f - s.Seats[i].Health / 40f) : 0f);
                posts[i].Saturation = Mathf.Lerp(posts[i].Saturation, s.Going && s.Seats[i].Health < 34f ? 0.7f : 1.06f, 1f - Mathf.Exp(-3f * dt));
                if (GameManager.ViewportFor(i).HasValue) audio.Ear(i, e.At, e.Turn);
            }
            audio.Update(s, stage, dt);
            started = true;
        }

        // ---------------------------------------------------------------- the film before the round

        /// <summary>The station is the film's: nobody of the game's is in it, and nothing of its sound.</summary>
        void Film(float dt)
        {
            int me = GameManager.LocalPlayer;
            opening ??= new HushFilmView(root, stage, fx);
            if (!filming)
            {
                filming = true;
                fx.Clear();
                crowd.HideAll();
                for (int i = 0; i < 2; i++) { people[i].Model.Show(false); guns[i].Show(false); knives[i].Show(false); }
            }
            opening.Show(IntroAt, cams[me], posts[me], dt);
            fx.Update(dt);
            audio.Silence();
        }

        void Close()
        {
            opening.Drop();
            opening = null;
            if (!filming) return;
            filming = false;
            fx.Clear();
            for (int i = 0; i < 2; i++)
            {
                people[i].Model.Show(true);
                cams[i].nearClipPlane = 0.06f;
                posts[i].Occlusion = 0.5f;
            }
        }

        public void DrawOpening()
        {
            if (filming) opening.Draw(IntroAt);
        }

        bool Lost(HushState s, int i) => !s.Going && s.How != How.NextStop && (s.Outcome == 2 - i || s.Outcome == 3);

        void Body(HushState s, int i, float dt)
        {
            var seat = s.Seats[i]; var p = people[i];
            float yaw = Facing(s, i, dt);
            p.Place(Geo.Up(seat.At, 0f), yaw, dt);
            float fallen = Lost(s, i) ? Mathf.Max(after, 1e-3f) : 0f;
            if (s.Riding)
            {
                bool won = !s.Going && fallen <= 0f;
                var rock = Carriage.Rock(s.Time);
                p.Pose.Knifer(seat, p.Way, p.Speed, p.Far, s.Time, new Vector2(Vector2.Dot(rock, Geo.RightOf(yaw)), Vector2.Dot(rock, Geo.Heading(yaw))), s.RideT, won ? after : 0f, dt);
            }
            else p.Pose.Gunman(seat, Geo.Wrap(seat.Yaw - yaw), p.Way, p.Speed, p.Far, s.Time, fallen, s.How == How.Caught, dt);
            p.Apply();
            bool sneaks = !s.Riding && fallen <= 0f && seat.Act == Act.Cut, armed = !s.Riding && fallen <= 0f && !sneaks && (seat.Ready > 0.06f || seat.SinceShot < 0.75f || seat.Reload > 0f);
            guns[i].Show(armed);
            knives[i].Show(sneaks && seat.T < 1.2f || s.Riding && s.RideT > 0.45f && (s.Going || fallen <= 0f && after < 0.75f));
            fx.Shadow(p.Root.position, 0.46f, 0.7f);

            // Whoever bleeds leaves a trail.
            if (seat.Bleeding && !s.Riding && s.Going)
            {
                drip[i] += p.Far + dt * 0.12f;
                if (drip[i] > 0.55f) { drip[i] = 0f; var off = Random.insideUnitCircle * 0.16f; fx.Blood(p.Root.position + new Vector3(off.x, 0f, off.y), Random.Range(0.05f, 0.11f)); }
            }
            var tip = Tip(i);
            if (s.Riding && seat.Act == Act.Cut && Mathf.Abs(seat.T - HushSim.Lands(seat)) < 0.09f) fx.Trail(tips[i], tip);
            tips[i] = tip;
        }

        /// <summary>
        /// Which way the body faces. Strolling, they go where their feet go, like everybody else, and only the head follows the
        /// eyes; a gun or a knife brings all of them round.
        /// </summary>
        float Facing(HushState s, int i, float dt)
        {
            var seat = s.Seats[i];
            bool busy = s.Riding || !s.Going || seat.Ready > 0.05f || seat.SinceShot < 0.9f || seat.Reload > 0f || seat.Pressed > 0f || seat.Act == Act.Cut;
            float want = seat.Yaw, off = Geo.Wrap(seat.Yaw - face[i]);
            if (!busy) { if (seat.Vel.sqrMagnitude > 0.16f) want = Geo.YawOf(seat.Vel); else if (Mathf.Abs(off) < 55f) want = face[i]; }
            if (float.IsNaN(face[i]) || dt <= 0f || s.Riding) return face[i] = seat.Yaw;
            return face[i] = Geo.Wrap(face[i] + Geo.Wrap(want - face[i]) * (1f - Mathf.Exp((busy ? -26f : -9f) * dt)));
        }

        Vector3 Tip(int i) { var k = knives[i].Root; return k.position + k.rotation * new Vector3(0f, 0f, 0.2f); }
        Vector3 Muzzle(int i) { var g = guns[i].Root; return g.position + g.rotation * new Vector3(0f, 0.062f, 0.36f); }

        /// <summary>What a train pushes along in front of it.</summary>
        void Wind(HushState s, float dt)
        {
            if (s.Riding || Mathf.Abs(stage.TrainAt) > 40f || stage.TrainSpeed < 4f) return;
            for (draught += dt * 26f; draught > 1f; draught--)
                fx.Draught(new Vector3(s.TrainSide * Random.Range(4.2f, 6.6f), Random.Range(0.05f, 0.7f), Mathf.Clamp(stage.TrainAt + Random.Range(-24f, 30f) * s.TrainSide, -21f, 21f)), new Vector3(0f, 0.05f, s.TrainSide * stage.TrainSpeed * 0.4f));
        }

        // ---------------------------------------------------------------- things that happen

        void Shake(int who, float amount) { if (after < 0.4f) Fx.Shake(cams[who], amount); }
        void Both(float amount) { Shake(0, amount); Shake(1, amount); }

        static Vector3 Wall(Vector3 at, Vector3 way)
        {
            // Which side of whatever it hit: the axis on which it isn't flush with anything is a guess, but a good one.
            if (at.y < 0.06f) return Vector3.up;
            if (at.y > Station.Ceiling - 0.06f) return Vector3.down;
            float x = Station.WallHit(at - way * 0.05f + new Vector3(0f, 0f, 0.1f), way), z = Station.WallHit(at - way * 0.05f + new Vector3(0.1f, 0f, 0f), way);
            return Mathf.Abs(x - 0.05f) < Mathf.Abs(z - 0.05f) ? new Vector3(-Mathf.Sign(way.x), 0f, 0f) : new Vector3(0f, 0f, -Mathf.Sign(way.z));
        }

        void React(HushState s, Moment m)
        {
            int who = Mathf.Min(m.Who, 1);
            switch (m.Kind)
            {
                case Happening.Shot:
                    var from = Muzzle(who); var way = (m.Way - m.At).normalized;
                    fx.Shot(from, way); fx.Streak(from, m.Way);
                    eyes[who].Kick += 1.1f; Shake(who, 0.08f);
                    break;
                case Happening.HitWall: if (Mathf.Abs(m.At.x) < 9.9f && Mathf.Abs(m.At.z) < 22f) { var n = Wall(m.At, m.Way); fx.Hole(m.At, n); fx.Chips(m.At + n * 0.02f, n, 9); } break;
                case Happening.HitInnocent: fx.Bleed(m.At, m.Way, 14, 2.4f); break;
                case Happening.HitRival:
                    if (m.What == 1) { fx.Bleed(m.At, m.Way, 26, 3f); Shake(who, 0.55f); eyes[who].Kick += 4f; eyes[who].Roll += Random.value < 0.5f ? 5f : -5f; }
                    else { fx.Sparks(m.At, -m.Way, 8, 2f); Shake(who, 0.2f); }
                    break;
                case Happening.Smash:
                    if (m.What < Station.Lamps) { fx.Glass(m.At, Vector3.down * 0.4f, 34); fx.Sparks(m.At, Vector3.down * 0.5f, 26, 4f); fx.Flash(m.At + Vector3.down * 0.2f, 2.2f); }
                    else { var n = Mathf.Abs(m.At.x) > 0.5f ? new Vector3(Mathf.Sign(m.At.x), 0f, 0f) : new Vector3(0f, 0f, -Mathf.Sign(m.At.z)); fx.Glass(m.At + n * 0.1f, n, 40); fx.Sparks(m.At + n * 0.05f, n, 12, 3f); }
                    break;
                case Happening.TrainComing: case Happening.LastTrain: break;
                // Nothing anybody would look up for: a few drops, a wink of steel.
                case Happening.Cut when !s.Riding: fx.Bleed(m.At, m.Way, 18, 1.4f); Shake(who, 0.5f); Shake(1 - who, 0.1f); fx.Blood(Geo.Up(s.Seats[who].At, 0f), 0.12f); break;
                case Happening.Cut: fx.Bleed(m.At, m.Way, 6, 1.1f); Shake(who, 0.16f); Shake(1 - who, 0.03f); eyes[who].Roll += s.Seats[1 - who].Left ? 2f : -2f; Splash(s, who); break;
                case Happening.Blocked: fx.Sparks(m.At, Vector3.up * 0.3f, 5, 1.6f); fx.Flash(m.At, 0.14f); Shake(who, 0.06f); break;
                case Happening.Broken: fx.Sparks(m.At, Vector3.up * 0.3f, 8, 2f); fx.Flash(m.At, 0.2f); Shake(who, 0.18f); eyes[who].Kick += 1.5f; break;
                case Happening.Parried: fx.Sparks(m.At, Vector3.up * 0.4f, 12, 2.4f); fx.Flash(m.At, 0.3f); Shake(1 - who, 0.14f); eyes[1 - who].Roll += 2.5f; break;
                case Happening.Clash: fx.Sparks(m.At, Vector3.up * 0.3f, 8, 1.9f); fx.Flash(m.At, 0.22f); Both(0.07f); break;
                case Happening.LightsOut: for (int i = -1; i < 2; i++) fx.Sparks(new Vector3(0f, Carriage.Ceiling - 0.05f, i * 2.6f), Vector3.down, 6, 2f); Both(0.08f); break;
                case Happening.Down: if (!s.Riding) Shake(who, 0.4f); else for (int i = 0; i < 2; i++) Splash(s, who); break;
            }
        }

        /// <summary>Some of it ends up on the floor.</summary>
        void Splash(HushState s, int who)
        {
            var off = Random.insideUnitCircle * 0.2f;
            var at = Carriage.Settle(s.Seats[who].At + off);
            fx.Blood(Geo.Up(at, 0f), Random.Range(0.035f, 0.075f));
        }

        public void DrawHud(HushState s) => hud.Draw(s);
    }
}
