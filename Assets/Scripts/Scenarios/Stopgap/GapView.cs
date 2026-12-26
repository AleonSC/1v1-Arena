using Gap.Sim;
using UnityEngine;

namespace Gap
{
    /// <summary>Tells the view whose camera is about to draw.</summary>
    public sealed class GapLens : MonoBehaviour
    {
        public System.Action Before;
        void OnPreCull() => Before?.Invoke();
    }

    /// <summary>Clears up what was made by hand once the round's scene goes.</summary>
    public sealed class GapEnd : MonoBehaviour
    {
        public System.Action Then;
        void OnDestroy() => Then?.Invoke();
    }

    /// <summary>
    /// Everything on screen, drawn from a GapState: the land and the outhouse in GapAir, junk in GapThings, people in GapBody, dust
    /// and guides in GapFx, words in GapHud. What it sounds like is in GapAudio.
    /// </summary>
    public sealed class GapView
    {
        readonly GapEye[] eyes = { new GapEye(), new GapEye() };
        readonly Camera[] cams = new Camera[2];
        readonly PostFx[] posts = new PostFx[2];
        readonly GapBody[] bodies = new GapBody[2];
        readonly GapAir air;
        readonly GapThings things;
        readonly GapFx fx;
        readonly GapAudio audio;
        readonly GapHud hud;
        readonly Vector3[] heads = new Vector3[2];
        readonly float[] stride = new float[2], relieved = new float[2];
        GapState last;
        int heard = -1;
        float after;
        bool started;

        static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;
        /// <summary>The players still look out of their own eyes.</summary>
        bool Inside => after < 0.3f;

        public GapView(Transform root)
        {
            air = new GapAir(root);
            things = new GapThings(root);
            fx = new GapFx(root);
            for (int i = 0; i < 2; i++) bodies[i] = new GapBody(i, root);
            for (int i = 0; i < 2; i++)
            {
                int player = i;
                var cam = cams[i] = Make.Cam(root, Make.PlayerName(i) + "'s eyes", new Color(0.85f, 0.70f, 0.58f));
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 420f;
                cam.gameObject.AddComponent<PlayerView>().Player = i;
                cam.gameObject.AddComponent<GapLens>().Before = () =>
                {
                    for (int k = 0; k < 2; k++) bodies[k].Seen(k == player && Inside);
                    fx.Seen(player);
                    if (last != null) things.Seen(last, player, Inside && last.Going);
                };
                var post = posts[i] = cam.GetComponent<PostFx>();
                post.Set(Linear ? 0.45f : 0.32f, Linear ? 1f : 0.96f, 0.22f, 1.06f, 0.10f);
                post.Occlusion = 0.6f;
                post.Grain = Linear ? 0.02f : 0.10f;
                post.ShaftsFrom = GapAir.ToSun;
                post.Shafts = 0.35f;
            }
            audio = new GapAudio(root.gameObject);
            hud = new GapHud(Seen);
            root.gameObject.AddComponent<GapEnd>().Then = () => { air.Drop(); fx.Drop(); GapLook.Drop(); };
        }

        /// <summary>Where on a player's part of the screen a spot is, from 0 to 1, y down. False if it's behind them.</summary>
        bool Seen(int player, Vector3 at, out Vector2 where)
        {
            var q = cams[player].WorldToViewportPoint(at);
            where = new Vector2(q.x, 1f - q.y);
            return q.z > 0f;
        }

        /// <summary>A player's own turning, at once: `said` is where the rules had them last, `since` what the mouse did after that.</summary>
        public static void Turn(GapState.Man m, GapState.Man said, Vector2 since)
        {
            m.Yaw = Geo.Wrap(said.Yaw + since.x);
            m.Pitch = Mathf.Clamp(said.Pitch + since.y, -Rules.LookDown, Rules.LookUp);
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>newest: online, the joiner's own last update, for turning without delay (see GapStream). Otherwise null.</summary>
        public void Update(GapState s, float dt, GapState newest = null)
        {
            last = s;
            if (newest != null && s.Going) Turn(s.Men[1], newest.Men[1], NetSession.Instance != null ? NetSession.Instance.LookOffset : Vector2.zero);
            float step = started ? dt : 0f;
            if (!s.Going) after += Mathf.Max(dt, 1e-4f);
            air.Update(s, dt);
            things.Update(s, dt);
            for (int i = 0; i < 2; i++)
            {
                relieved[i] = s.Men[i].Relieved ? relieved[i] + dt : 0f;
                bodies[i].Update(s, relieved[i] > 0.12f, step);
            }
            while (heard < s.MomentCount)
            {
                if (heard < 0) { heard = s.Clock > Rules.Seconds - 1f ? 0 : s.MomentCount; continue; }
                heard = Mathf.Max(heard, s.MomentCount - GapSim.Kept);
                var m = s.Moments[heard++ % GapSim.Kept];
                React(s, m);
                audio.React(s, m);
                hud.React(s, m);
            }
            var star = s.Men[s.Outcome == 2 ? 1 : 0];
            for (int i = 0; i < 2; i++)
            {
                var e = eyes[i];
                e.Update(s, i, step);
                if (after > 0f) e.Leave(air.Canyon, star.At, star.Relieved, after);
                cams[i].transform.SetPositionAndRotation(e.At, e.Turn);
                cams[i].fieldOfView = e.Zoom;
                heads[i] = e.At;
                bodies[i].Arms(s, e, step);
                fx.Guide(s, i, e, air.Canyon);
                posts[i].Fringe = 0.04f + 0.7f * Mathf.Clamp01(s.Men[i].Reel) + (s.Men[i].Fallen ? 1f : 0f);
                posts[i].Rush = s.Men[i].Free && s.Men[i].Going.y < -5f ? Mathf.Clamp01(-s.Men[i].Going.y * 0.05f) : 0f;
                Scuff(s, i, dt);
            }
            fx.Update(s, air, heads, dt);
            audio.Update(s, air, dt);
            started = true;
        }

        /// <summary>Sandals raise dust on the rim.</summary>
        void Scuff(GapState s, int who, float dt)
        {
            var m = s.Men[who];
            if (!m.Grounded || !m.Free) return;
            stride[who] += m.Pace * dt;
            if (stride[who] < GapPose.Step) return;
            stride[who] %= GapPose.Step;
            if (GapLand.Under(air.Canyon, m.At, out float y) && Mathf.Abs(y - m.At.y) < 0.12f) fx.Dust(m.At - Geo.Flat(m.Going) * 0.04f, m.Pace > 3.6f ? 0.1f : 0f, m.Going * 0.2f);
        }

        // ---------------------------------------------------------------- things that happen

        void Shake(int who, float amount) { if (Inside) Fx.Shake(cams[who], amount); }
        /// <summary>Everybody near enough feels it.</summary>
        void Thump(GapState s, Vector3 at, float amount) { for (int i = 0; i < 2; i++) Shake(i, amount / (1f + 0.4f * (s.Men[i].At - at).sqrMagnitude)); }

        static bool Wooden(int kind) => kind == (int)Kind.Plank || kind == (int)Kind.Ladder || kind == (int)Kind.Log || kind == (int)Kind.Pole || kind == (int)Kind.Door || kind == (int)Kind.Crate || kind == (int)Kind.Fence || kind == (int)Kind.Bookshelf || kind >= (int)Kind.HalfPlank;

        void React(GapState s, Moment m)
        {
            int who = Mathf.Clamp(m.Who, 0, 1);
            float hard = m.Way.magnitude;
            switch (m.Kind)
            {
                case Happening.Grabbed: fx.Dust(m.At, 0.05f); break;
                case Happening.Landed:
                    float mass = Junk.Of(m.What).Mass, blow = Mathf.Clamp01(hard * mass / 260f);
                    fx.Dust(m.At, blow);
                    if (hard > 4f && Wooden(m.What)) fx.Splinters(m.At, 3 + (int)(6f * blow), 2f);
                    Thump(s, m.At, 0.35f * blow);
                    break;
                case Happening.Struck:
                    fx.Knock(m.At, Mathf.Clamp01(hard * 0.25f));
                    Shake(who, Mathf.Clamp(hard * 0.16f, 0.15f, 0.6f));
                    // Whichever side it came from.
                    eyes[who].Roll += Mathf.Clamp(Vector3.Dot(m.Way, Geo.Right(s.Men[who].Yaw)) * -3f, -9f, 9f);
                    eyes[who].Kick += Mathf.Clamp(Vector3.Dot(m.Way, Geo.Ahead(s.Men[who].Yaw)) * 2.5f, -8f, 8f);
                    break;
                case Happening.Shoved: if (m.What >= 0) fx.Dust(m.At, 0.1f, m.Way); eyes[who].Kick += 2f; break;
                case Happening.Thrown: eyes[who].Kick -= 2.5f; break;
                case Happening.FeetDown:
                    float fall = -m.Way.y;
                    if (fall < 1.5f) break;
                    if (m.What < 0) fx.Dust(m.At, Mathf.Clamp01(fall * 0.08f));
                    eyes[who].Kick += Mathf.Min(6f, fall);
                    break;
                case Happening.Creaked: fx.Splinters(m.At, 5, 1.2f); Shake(who, 0.08f + 0.12f * m.Way.x); break;
                case Happening.Snapped: fx.Splinters(m.At, 34, 3.4f); fx.Dust(m.At, 0.35f); Thump(s, m.At, 0.6f); break;
                case Happening.Ripped: fx.Splinters(m.At, 8, 2f, new Color(0.75f, 0.77f, 0.8f)); break;
                case Happening.Taped: fx.Shine(m.At, new Color(0.8f, 0.9f, 1f)); break;
                case Happening.Delivered: fx.Dust(m.At, 0.7f); break;
                case Happening.Reached: if (m.What >= 0) fx.Shine(m.At + Vector3.up * 0.3f, new Color(1f, 0.82f, 0.35f)); break;
                case Happening.Relieved:
                    air.Slam();
                    fx.Dust(air.Canyon.Door + new Vector3(0f, 0.1f, 0.5f), 1f);
                    fx.Dust(air.Canyon.House + Vector3.up * 1.3f, 0.6f);
                    fx.Splinters(air.Canyon.House + Vector3.up * 1.2f, 10, 2f);
                    break;
            }
        }

        public void DrawHud(GapState s) => hud.Draw(s, air.Canyon);
    }
}
