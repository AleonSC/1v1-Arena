using Dump.Sim;
using UnityEngine;

namespace Dump
{
    /// <summary>Tells the view whose camera is about to draw.</summary>
    public sealed class DumpLens : MonoBehaviour
    {
        public System.Action Before;
        void OnPreCull() => Before?.Invoke();
    }

    /// <summary>Clears up what was made by hand once the round's scene goes.</summary>
    public sealed class DumpEnd : MonoBehaviour
    {
        public System.Action Then;
        void OnDestroy() => Then?.Invoke();
    }

    /// <summary>
    /// Everything on screen but the HUD, drawn from a DumpState: the pit in DumpAir, loose rubbish in DumpJunk, divers in DumpBody,
    /// dust and flies in DumpFx.
    /// </summary>
    public sealed class DumpView
    {
        readonly DumpEye[] eyes = { new DumpEye(), new DumpEye() };
        readonly Camera[] cams = new Camera[2];
        readonly PostFx[] posts = new PostFx[2];
        readonly DumpBody[] bodies = new DumpBody[2];
        readonly DumpAir air;
        readonly DumpJunk junk;
        readonly DumpFx fx;
        readonly DumpAudio audio;
        readonly DumpHud hud;
        readonly Vector3[] heads = new Vector3[2];
        readonly float[] rustle = new float[2];
        int heard = -1;
        float after;
        bool started;

        static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;
        /// <summary>The players still look out of their own eyes.</summary>
        bool Inside => after < 0.4f;

        public DumpView(Transform root)
        {
            air = new DumpAir(root);
            junk = new DumpJunk();
            fx = new DumpFx(root);
            for (int i = 0; i < 2; i++) bodies[i] = new DumpBody(i, root);
            for (int i = 0; i < 2; i++)
            {
                int player = i;
                var cam = cams[i] = Make.Cam(root, Make.PlayerName(i) + "'s eyes", new Color(0.55f, 0.5f, 0.44f));
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 420f;
                cam.gameObject.AddComponent<PlayerView>().Player = i;
                cam.gameObject.AddComponent<DumpLens>().Before = () =>
                {
                    for (int k = 0; k < 2; k++) bodies[k].Seen(k == player && Inside);
                    fx.Seen(player);
                };
                var post = posts[i] = cam.GetComponent<PostFx>();
                post.Set(Linear ? 0.5f : 0.36f, Linear ? 1f : 0.96f, 0.26f, 1.08f, 0.12f);
                post.Occlusion = 0.55f;
                post.Grain = Linear ? 0.03f : 0.14f;
                post.ShaftsFrom = DumpAir.ToSun;
                post.Shafts = 0.4f;
            }
            audio = new DumpAudio(root.gameObject);
            hud = new DumpHud(Seen);
            root.gameObject.AddComponent<DumpEnd>().Then = () => { air.Drop(); fx.Drop(); };
        }

        /// <summary>Where on a player's part of the screen a spot of the pit is, from 0 to 1, y down. False if it's behind them.</summary>
        bool Seen(int player, Vector3 at, out Vector2 where)
        {
            var q = cams[player].WorldToViewportPoint(at);
            where = new Vector2(q.x, 1f - q.y);
            return q.z > 0f;
        }

        /// <summary>A player's own turning, at once: `said` is where the rules had them last, `since` what the mouse did after that.</summary>
        public static void Turn(Diver d, Diver said, Vector2 since)
        {
            d.Yaw = Geo.Wrap(said.Yaw + since.x);
            d.Pitch = Mathf.Clamp(said.Pitch + since.y, -Rules.LookDown, Rules.LookUp);
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>newest: online, the joiner's own last update, for turning without delay (see DumpStream). Otherwise null.</summary>
        public void Update(DumpState s, float dt, DumpState newest = null)
        {
            if (newest != null && s.Going) Turn(s.Divers[1], newest.Divers[1], NetSession.Instance != null ? NetSession.Instance.LookOffset : Vector2.zero);
            float step = started ? dt : 0f;
            if (!s.Going) after += Mathf.Max(dt, 1e-4f);
            air.Update(s, dt);
            for (int i = 0; i < 2; i++) bodies[i].Update(s, step);
            while (heard < s.MomentCount)
            {
                if (heard < 0) { heard = s.Clock > Rules.Seconds - 1f ? 0 : s.MomentCount; continue; }
                heard = Mathf.Max(heard, s.MomentCount - DumpSim.Kept);
                var m = s.Moments[heard++ % DumpSim.Kept];
                React(s, m);
                audio.React(s, m);
                hud.React(s, m);
            }
            for (int i = 0; i < 2; i++)
            {
                var e = eyes[i];
                e.Update(s, i, step);
                if (after > 0f) e.Leave(DumpLook.Pit, s.Divers[s.Outcome == 2 ? 1 : 0].At, after);
                cams[i].transform.SetPositionAndRotation(e.At, e.Turn);
                cams[i].fieldOfView = e.Zoom;
                heads[i] = e.At;
                bodies[i].Arms(s, e, step);
                fx.Aim(s, i, e);
                posts[i].Fringe = 0.05f + 1.2f * Mathf.Clamp01(s.Divers[i].Down) + 0.5f * Mathf.Clamp01(0.5f - s.Divers[i].Balance);
                Stir(s, i, dt);
            }
            fx.Update(s, air, heads, dt);
            junk.Update(s);
            for (int i = 0; i < 2; i++) if (GameManager.ViewportFor(i).HasValue) junk.Draw(s, i, cams[i], eyes[i], Inside);
            audio.Update(s, dt);
            started = true;
        }

        /// <summary>Wading raises dust.</summary>
        void Stir(DumpState s, int who, float dt)
        {
            var d = s.Divers[who];
            float much = d.Grounded ? Geo.Flat(d.Going).magnitude * Mathf.Clamp01(d.Load * 0.12f) : 0f;
            for (rustle[who] += much * dt * 1.6f; rustle[who] > 1f; rustle[who]--)
            {
                var p = d.At + Vector3.up * 0.3f + Geo.Flat(d.Going).normalized * 0.35f;
                fx.Cloud(p, 0.1f, d.Going);
                if (Random.value < 0.35f) fx.Litter(p, 1, 2.2f);
            }
        }

        // ---------------------------------------------------------------- things that happen

        void Shake(int who, float amount) { if (Inside) Fx.Shake(cams[who], amount); }

        void React(DumpState s, Moment m)
        {
            int who = Mathf.Min(m.Who, 1);
            switch (m.Kind)
            {
                case Happening.Grabbed: fx.Cloud(m.At, 0.15f); fx.Litter(m.At, 3, 1.8f); break;
                case Happening.Landed: if (m.Way.magnitude > 3.5f) { fx.Cloud(m.At, 0.12f); fx.Litter(m.At, 2, 1.6f); } break;
                case Happening.Struck:
                    fx.Knock(m.At, 1f); fx.Cloud(m.At, 0.4f, m.Way * 0.2f); fx.Litter(m.At, 7, 3f);
                    Shake(who, 0.5f);
                    eyes[who].Kick += 7f; eyes[who].Roll += Random.value < 0.5f ? -6f : 6f;
                    break;
                case Happening.Punched:
                    fx.Knock(m.At, 0.4f); fx.Cloud(m.At, 0.1f);
                    Shake(who, 0.32f); Shake(1 - who, 0.08f);
                    var limb = (Limb)m.What;
                    eyes[who].Kick += limb == Limb.Head ? 6f : limb == Limb.LeftLeg || limb == Limb.RightLeg ? -6f : 2f;
                    eyes[who].Roll += limb == Limb.LeftArm || limb == Limb.LeftLeg ? 5f : -5f;
                    break;
                case Happening.Swatted: fx.Litter(m.At, 5, 2.6f); fx.Cloud(m.At, 0.15f); break;
                case Happening.Thrown: eyes[who].Kick -= 2.2f; break;
                case Happening.Held: Shake(who, 0.25f); eyes[who].Roll += 5f; break;
                case Happening.Freed: if (m.What == 1) { fx.Knock(m.At, 0.2f); Shake(1 - who, 0.3f); } break;
                case Happening.Slipped: eyes[who].Kick += 16f; fx.Litter(m.At, 6, 3f); break;
                case Happening.Floored: fx.Cloud(m.At + Vector3.up * 0.3f, 1f); fx.Litter(m.At + Vector3.up * 0.3f, 16, 4f); Shake(who, 0.6f); break;
                case Happening.Splashed:
                    fx.Cloud(m.At + Vector3.up * 0.2f, m.What == 1 ? 1.6f : 0.6f, Vector3.up); fx.Litter(m.At + Vector3.up * 0.4f, m.What == 1 ? 40 : 10, m.What == 1 ? 6f : 3f);
                    Shake(who, m.What == 1 ? 0.8f : 0.3f); eyes[who].Kick -= m.What == 1 ? 12f : 4f;
                    break;
                case Happening.Pressed: case Happening.NothingIn: air.Press(); break;
                case Happening.Burnt: fx.Sparks(m.At, Vector3.back, 12); break;
                case Happening.Scored:
                    fx.Sparks(m.At + Vector3.back * 0.4f, Vector3.back + Vector3.up, 60);
                    fx.Shine(m.At + Vector3.back * 0.3f, new Color(1f, 0.8f, 0.25f));
                    air.Flash(m.At + new Vector3(0f, 0.6f, -1.2f), 5f);
                    break;
                case Happening.Found: fx.Shine(m.At, new Color(1f, 0.85f, 0.25f)); air.Flash(m.At + Vector3.up * 0.7f, 0.9f); break;
            }
        }

        public void DrawHud(DumpState s) => hud.Draw(s);
    }
}
