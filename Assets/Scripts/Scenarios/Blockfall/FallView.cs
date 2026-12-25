using Fall.Sim;
using UnityEngine;

namespace Fall
{
    /// <summary>Clears up what was made by hand once the round's scene goes.</summary>
    public sealed class FallEnd : MonoBehaviour
    {
        public System.Action Then;
        void OnDestroy() => Then?.Invoke();
    }

    /// <summary>Everything on screen, drawn from a FallState: FallScene says what there is, FallLook draws it.</summary>
    public sealed class FallView
    {
        readonly FallEye[] eyes = { new FallEye(), new FallEye() };
        readonly FallPose[] bodies = { new FallPose(), new FallPose() }, arms = { new FallPose(), new FallPose() };
        readonly Camera[] cams = new Camera[2];
        readonly PostFx[] posts = new PostFx[2];
        readonly Vector3[] heads = new Vector3[2];
        readonly FallScene scene = new FallScene();
        readonly FallDanger danger = new FallDanger();
        readonly FallDebris debris = new FallDebris();
        readonly FallMood mood = new FallMood();
        readonly FallFx fx = new FallFx();
        readonly FallLook look;
        readonly FallAudio audio;
        readonly FallHud hud;
        int heard = -1;
        float after;
        bool started;

        static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;
        /// <summary>The players still look out of their own eyes.</summary>
        bool Inside => after < 0.4f;

        public FallView(Transform root)
        {
            Make.Atmosphere(new Color(0.5f, 0.55f, 0.62f), new Color(0.3f, 0.32f, 0.36f), new Color(0.12f, 0.12f, 0.13f), Color.black, 0f);
            var to = FallMood.ToSun;
            var sun = Make.Sun(root, Color.white, 1f, new Vector3(Mathf.Asin(to.y) * Mathf.Rad2Deg, Geo.YawOf(-to), 0f)); // only for its shadows
            sun.shadowStrength = 1f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.3f;
            look = new FallLook(root);
            for (int i = 0; i < 2; i++)
            {
                var cam = cams[i] = Make.Cam(root, Make.PlayerName(i) + "'s eyes", new Color(0.55f, 0.6f, 0.68f));
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 260f;
                cam.gameObject.AddComponent<PlayerView>().Player = i;
                var post = posts[i] = cam.GetComponent<PostFx>();
                post.Set(Linear ? 0.5f : 0.36f, Linear ? 1f : 0.96f, 0.26f, 1.08f, 0.14f);
                post.Occlusion = 0.5f;
                post.Grain = Linear ? 0.03f : 0.14f;
                post.ShaftsFrom = to;
                post.Shafts = 0.35f;
            }
            audio = new FallAudio(root.gameObject);
            hud = new FallHud(Seen, danger);
            root.gameObject.AddComponent<FallEnd>().Then = look.Drop;
        }

        /// <summary>Where on a player's part of the screen a spot of the pit is, from 0 to 1, y down. False if it's behind them.</summary>
        bool Seen(int player, Vector3 at, out Vector2 where)
        {
            var q = cams[player].WorldToViewportPoint(at);
            where = new Vector2(q.x, 1f - q.y);
            return q.z > 0f;
        }

        /// <summary>A player's own turning, at once: `said` is where the rules had them last, `since` what the mouse did after that.</summary>
        public static void Turn(Runner r, Runner said, Vector2 since)
        {
            r.Yaw = Geo.Wrap(said.Yaw + since.x);
            r.Pitch = Mathf.Clamp(said.Pitch + since.y, -Rules.LookDown, Rules.LookUp);
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>newest: online, the joiner's own last update, for turning without delay (see FallStream). Otherwise null.</summary>
        public void Update(FallState s, float dt, FallState newest = null)
        {
            if (newest != null && s.Going) Turn(s.Runners[1], newest.Runners[1], NetSession.Instance != null ? NetSession.Instance.LookOffset : Vector2.zero);
            float step = started ? dt : 0f;
            if (!s.Going) after += Mathf.Max(dt, 1e-4f);
            danger.Look(s);
            for (int i = 0; i < 2; i++)
            {
                bodies[i].Won = s.Outcome == i + 1;
                bodies[i].Body(s.Runners[i], s.Time + after, step);
            }
            while (heard < s.MomentCount)
            {
                if (heard < 0) { heard = s.Time < 1f ? 0 : s.MomentCount; continue; }
                heard = Mathf.Max(heard, s.MomentCount - FallSim.Kept);
                var m = s.Moments[heard++ % FallSim.Kept];
                FallReact.Do(s, m, fx, debris, mood);
                Knock(s, m);
                audio.React(s, m);
                hud.React(s, m);
            }
            for (int i = 0; i < 2; i++)
            {
                var e = eyes[i];
                e.Update(s, i, step);
                if (!Inside) e.Leave(s.Pit, s.Runners[s.Outcome == 2 ? 1 : 0].At, after - 0.4f);
                cams[i].transform.SetPositionAndRotation(e.At, e.Turn);
                cams[i].fieldOfView = e.Zoom;
                heads[i] = e.At;
                arms[i].Arms(s.Runners[i], e.At, e.Turn, s.Time, step);
                var r = s.Runners[i];
                posts[i].Fringe = 0.05f + 1.1f * Mathf.Clamp01(1f - r.SinceShoved * 2f) + (r.DashLeft > 0f ? 0.4f : 0f);
            }
            debris.Update(s.Pit, step);
            fx.Update(s, heads, step);
            mood.Update(s, after, step);
            look.Set(s, danger, mood, fx);
            for (int i = 0; i < 2; i++)
            {
                if (!GameManager.ViewportFor(i).HasValue) continue;
                scene.Build(s, danger, debris, bodies, arms[i], Inside ? i : -1, eyes[i].At, eyes[i].Turn);
                look.Draw(scene, cams[i]);
            }
            audio.Update(s, danger, dt);
            started = true;
        }

        // ---------------------------------------------------------------- what it does to those who are there

        void Shake(int who, float amount) { if (Inside && amount > 0.02f) Fx.Shake(cams[who], Mathf.Min(amount, 0.9f)); }

        /// <summary>Everybody feels it, the less the farther away.</summary>
        void Quake(FallState s, Vector3 at, float amount)
        {
            for (int i = 0; i < 2; i++) Shake(i, amount / (1f + (s.Runners[i].At - at).sqrMagnitude / 22f));
        }

        void Knock(FallState s, Moment m)
        {
            int who = Mathf.Min(m.Who, 1);
            switch (m.Kind)
            {
                case Happening.Landed: Quake(s, m.At, 0.12f + 0.4f * Mathf.Clamp01(-m.Way.y / 26f)); break;
                case Happening.Dropped: Quake(s, m.At, 0.12f); break;
                case Happening.Cleared: Quake(s, m.At, 0.35f + 0.1f * m.What); break;
                case Happening.Touched: eyes[who].Land(-m.Way.y); if (m.Way.y < -14f) Shake(who, 0.12f); break;
                case Happening.Kicked: eyes[who].Kick += 1.5f; break;
                case Happening.Dashed:
                    eyes[who].Roll += Vector3.Dot(m.Way.normalized, Geo.Right(s.Runners[who].Yaw)) * -3.5f;
                    break;
                case Happening.Shoved:
                    Shake(who, 0.5f); Shake(1 - who, 0.14f);
                    eyes[who].Kick += Vector3.Dot(m.Way.normalized, Geo.Ahead(s.Runners[who].Yaw)) * -9f;
                    eyes[who].Roll += Vector3.Dot(m.Way.normalized, Geo.Right(s.Runners[who].Yaw)) * -10f;
                    eyes[1 - who].Kick -= 2f;
                    break;
                case Happening.Cracked: Shake(who, 0.16f); eyes[who].Kick += 1.2f; break;
                case Happening.Broke: Quake(s, m.At, 0.4f); break;
                case Happening.Roof: Quake(s, m.At, 0.4f); break;
                case Happening.Close: Shake(who, 0.55f); eyes[who].Kick -= 3f; break;
                case Happening.Crushed: Shake(who, 0.9f); Quake(s, m.At, 0.5f); break;
            }
        }

        public void DrawHud(FallState s) => hud.Draw(s);
    }
}
