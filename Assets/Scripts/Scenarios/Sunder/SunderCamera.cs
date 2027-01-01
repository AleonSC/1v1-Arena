using Sunder.Sim;
using UnityEngine;

namespace Sunder
{
    /// <summary>
    /// One player's eye: behind their own fighter with the other one always ahead. It cuts to its own shots when someone goes
    /// up a form or starts a finale, when beams lock, and for the end. Everything it goes by is on a spring (see Spring), so that
    /// nothing in the fight, not even someone who vanishes, can jerk it.
    /// </summary>
    public sealed class SunderCamera
    {
        enum Shot { Chase, Stage, Clash, End }

        readonly int player;
        readonly PostFx post;
        /// <summary>The picture as ink on paper, and for how many seconds more it is that.</summary>
        readonly Material drawn;
        float framed, split;
        Vector3 at, look, atSpeed, lookSpeed;
        /// <summary>Where the two of them are, as far as it knows.</summary>
        Vector3 focus, focusSpeed, rival, rivalSpeed;
        /// <summary>Which way it looks, in degrees, and how steeply; how far back it is, and beside which shoulder; and how much of that way back is free.</summary>
        float facing, facingSpeed, slope, slopeSpeed, far, farSpeed, flank = 1f, flankSpeed, room = 1f, roomSpeed;
        float open, openSpeed, rush, swap, lift;
        int shoulder = 1;
        /// <summary>How far it looks away from straight ahead, after the other one: to the right and up, in degrees.</summary>
        Vector3 glance, glanceSpeed;
        /// <summary>Coming back from another shot: how far off that one was, and how much of it is left.</summary>
        Vector3 fromAt, fromLook, aside, asideSpeed;
        float left;
        /// <summary>How far its player looks round, to the right and up, -1 to 1.</summary>
        Vector2 round;
        Shot shot = Shot.End;
        bool placed;

        public readonly Camera Camera;

        public SunderCamera(Transform parent, int player)
        {
            this.player = player;
            Camera = Make.Cam(parent, "Camera " + (player + 1), new Color(0.03f, 0.03f, 0.06f));
            Camera.nearClipPlane = 0.12f;
            Camera.farClipPlane = 1500f;
            Camera.gameObject.AddComponent<PlayerView>().Player = player;
            post = Camera.GetComponent<PostFx>();
            post.Set(0.46f, 0.88f, 0.42f, 1.12f, 0.30f);
            post.Grain = 0.10f;
            drawn = SunderLook.Frame();
        }

        public void Jump() { placed = false; framed = split = 0f; }

        /// <summary>Something big goes off: a few frames of nothing but ink and paper, and colours that come apart for a little longer.</summary>
        public void Frame() { framed = 0.07f; split = 1f; }

        static float Ease(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t) * (1f - t); }

        /// <summary>t: how far the picture is from the last step to the next.</summary>
        public void Draw(Duel d, SunderFighter[] figures, float t, float dt)
        {
            framed -= dt; split *= Mathf.Exp(-dt * 5f);
            post.Before = framed > 0f ? drawn : null;
            post.Fringe = 0.05f + 0.5f * split;
            float aspect = Mathf.Max(0.3f, Camera.aspect);
            bool narrow = aspect < 1.25f;
            var next = d.Star >= 0 ? Shot.Stage : d.Over ? Shot.End : d.Locked ? Shot.Clash : Shot.Chase;
            bool cut = !placed || next != shot && (next == Shot.Stage || shot == Shot.Stage || next == Shot.End && (figures[1 - d.Winner].Heart - at).sqrMagnitude > 121f); // too far to fly there
            bool back = !cut && next != shot && next == Shot.Chase;
            shot = next;
            float want = 52f, fast = 0f;
            Vector3 toAt, toLook, wasAt = at, wasLook = look;

            Vector3 mine = Spot(d, figures, player), theirs = Spot(d, figures, 1 - player);
            if (cut) { focus = mine; rival = theirs; focusSpeed = rivalSpeed = Vector3.zero; }
            Keep(d.P[player], ref focus, ref focusSpeed, mine, dt); Keep(d.P[1 - player], ref rival, ref rivalSpeed, theirs, dt);

            switch (shot)
            {
                case Shot.Stage: Stage(d, figures[d.Star], narrow, t, out toAt, out toLook, out want); at = toAt; look = toLook; break;
                case Shot.Clash:
                    Vector3 a = d.Mouth(0), b = d.Mouth(1), side = Vector3.Cross(b - a, Vector3.up).normalized;
                    float gap = (b - a).magnitude;
                    toLook = Vector3.Lerp((a + b) * 0.5f, d.Meeting, 0.25f);
                    toAt = Clear(d, toLook, toLook - side * Mathf.Max(6.5f, gap * (narrow ? 0.98f : 0.6f) + 2.5f) + Vector3.up * (1f + gap * 0.07f));
                    Go(toAt, toLook, cut, dt, 9f);
                    fast = 0.25f;
                    break;
                case Shot.End: End(d, figures, narrow, cut, t, dt); break;
                default:
                    Chase(d, narrow, cut, dt, ref want, ref fast);
                    if (back) { fromAt = wasAt - at; fromLook = wasLook - look; left = 1f; }
                    if (cut) left = 0f;
                    if (left > 0f)
                    {
                        float still = left * left * left * (left * (left * 6f - 15f) + 10f);
                        at += fromAt * still; look += fromLook * still;
                        left = Mathf.Max(0f, left - dt / 0.6f);
                    }
                    // The other shots fly on from here at the same speed.
                    if (cut) atSpeed = lookSpeed = Vector3.zero;
                    else if (dt > 0f) { atSpeed = (at - wasAt) / dt; lookSpeed = (look - wasLook) / dt; }
                    break;
            }
            // A picture taller than it is wide needs a taller angle to show as much to the sides.
            if (narrow) want = Mathf.Min(74f, 2f * Mathf.Atan(Mathf.Tan(want * 0.5f * Mathf.Deg2Rad) * 1.02f / Mathf.Max(aspect, 0.8f)) * Mathf.Rad2Deg);
            if (cut) { open = want; openSpeed = 0f; }
            else new Spring(13f, 1f, dt).Step(ref open, ref openSpeed, want);
            rush = Mathf.Lerp(rush, fast, 1f - Mathf.Exp(-dt * 7f));
            placed = true;

            if (at.y < 0.55f) at.y = 0.55f;
            // Out of the stone, if it was swept into some: at once, but not in a single jump.
            int stone = Basin.At(d.Standing, at, 0.35f);
            var away = Vector3.zero;
            if (stone >= 0)
            {
                var c = Basin.Columns[stone];
                var off = new Vector3(at.x - c.X, 0f, at.z - c.Z);
                away = (off.sqrMagnitude > 1e-4f ? off.normalized : Vector3.right) * (c.Radius + 0.4f) - off;
            }
            if (cut) { aside = away; asideSpeed = Vector3.zero; }
            else new Spring(stone >= 0 ? 38f : 14f, 1f, dt).Step(ref aside, ref asideSpeed, away);
            var eye = at + aside;
            Camera.fieldOfView = open;
            post.Rush = rush;
            Camera.transform.position = eye;
            var ahead = look - eye;
            if (ahead.sqrMagnitude > 1e-4f) Camera.transform.rotation = Quaternion.LookRotation(ahead);
        }

        /// <summary>Where a fighter is; one who has vanished, where they are about to appear, so that it is on its way there already.</summary>
        static Vector3 Spot(Duel d, SunderFighter[] figures, int i)
        {
            Fighter f = d.P[i], o = d.P[1 - i];
            return f.Hidden ? Duel.Ambush(f, o) + Vector3.up * Rules.Middle : figures[i].Heart;
        }

        /// <summary>Keeps an eye on one of them. The further it falls behind the harder it tries, but it glides after one who has vanished.</summary>
        static void Keep(Fighter f, ref Vector3 on, ref Vector3 speed, Vector3 to, float dt)
        {
            float behind = f.St == St.Chase ? 0f : Mathf.Clamp((to - on).magnitude - 1f, 0f, 3f);
            new Spring(27f + 13f * behind, 1f, dt).Step(ref on, ref speed, to);
        }

        void Go(Vector3 toAt, Vector3 toLook, bool cut, float dt, float quick)
        {
            if (cut) { at = toAt; look = toLook; atSpeed = lookSpeed = Vector3.zero; return; }
            var fly = new Spring(quick, 1f, dt);
            fly.Step(ref at, ref atSpeed, toAt); fly.Step(ref look, ref lookSpeed, toLook);
        }

        void Chase(Duel d, bool narrow, bool cut, float dt, ref float want, ref float fast)
        {
            Fighter me = d.P[player];
            Vector3 to = rival - focus;
            float gap = to.magnitude;
            var flat = new Vector3(to.x, 0f, to.z);
            float speed = me.Vel.magnitude, close = Mathf.Clamp01(1f - gap / 6f), home = (player == 0 ? 1f : -1f) * (narrow ? 1f : 1.5f);
            // Straight above or below, "ahead" would mean nothing: it stays as it is, and never looks up or down by more than so much.
            float steady = Duel.Steady(new Vector3(to.x, to.y / 3f, to.z)); // it turns more slowly than a fighter, so it may go on for longer
            var aim = flat.sqrMagnitude > 0.05f ? flat.normalized : me.Face;
            float steep = Mathf.Clamp(to.y / Mathf.Max(1f, flat.magnitude), -1.5f, 1.5f) * 0.8f;
            if (cut) { facing = Turn(aim); slope = steep; far = 5f; shoulder = 1; flank = room = 1f; swap = lift = 0f; facingSpeed = slopeSpeed = farSpeed = flankSpeed = roomSpeed = 0f; }
            // Toe to toe it looks at them from the side, whichever is nearer, or its own fighter would hide the other one.
            // It only follows once they have turned too far, so that slipping past each other doesn't spin the world round.
            float beside = Mathf.Atan2(home * flank, far) * Mathf.Rad2Deg, ahead = Turn(aim), slant = Mathf.DeltaAngle(ahead, facing) - beside;
            slant = Mathf.Clamp(Mathf.Abs(slant), 44f, 54f) * (slant * home > 12f ? Mathf.Sign(home) : -Mathf.Sign(home));
            var turn = new Spring(1.9f * Mathf.Lerp(3.2f, 8f, Mathf.InverseLerp(1.5f, 10f, gap)), 1f, dt);
            turn.Step(ref facing, ref facingSpeed, facing + steady * Mathf.DeltaAngle(facing, ahead + (slant + beside) * Mathf.Clamp01(close * 1.7f)));
            turn.Step(ref slope, ref slopeSpeed, steep);
            var way = (Quaternion.AngleAxis(facing, Vector3.up) * Vector3.forward + Vector3.up * slope).normalized;

            fast = Mathf.InverseLerp(22f, 50f, speed) * 0.55f;
            want = 52f + 9f * Mathf.InverseLerp(18f, 48f, speed);
            float back = Mathf.Lerp(4.1f, 5.1f, Mathf.InverseLerp(4f, 30f, gap)) + close * 1.1f + (narrow ? 0.5f : 0f);
            bool fires = me.St == St.Beam || me.St == St.Aim && me.Charge > 0f;
            if (fires) back += 0.9f;
            if (me.Helpless) back += d.Beaming(1 - player) ? 2.6f : 1.1f;
            var ease = new Spring(9f, 1f, dt);
            ease.Step(ref far, ref farSpeed, back);
            var right = Vector3.Cross(Vector3.up, way).normalized;
            float over = 1.05f + 0.5f * close;
            // A column in the way? Then over the other shoulder, if that is any better, and back again a good while later.
            bool Blocked(int which) => Hides(d, focus - way * far + right * (home * which) + Vector3.up * over, focus, rival, gap);
            swap -= dt;
            if (swap <= 0f && Blocked(shoulder) && !Blocked(-shoulder)) { shoulder = -shoulder; swap = 0.6f; }
            else if (swap <= -1.5f && shoulder < 0 && !Blocked(1)) { shoulder = 1; swap = 0.6f; }
            ease.Step(ref flank, ref flankSpeed, fires ? shoulder * 1.7f : shoulder); // from further to the side a beam is a line, and not just a disc
            // Its back against the stone: up, and look down past its own head.
            Vector3 eye = focus - way * far + right * (home * flank) + Vector3.up * over, behind = eye - focus;
            bool tight = Basin.Along(d.Standing, focus, behind.normalized, behind.magnitude, 0.45f, out _) < 3.4f;
            lift = Mathf.MoveTowards(lift, tight ? 1f : 0f, dt * (tight ? 5f : 1.4f));
            float up = Mathf.SmoothStep(0f, 1f, lift);
            eye += way * (far * 0.62f * up) + Vector3.up * (far * 0.72f * up);
            // In quickly when there is stone behind it, and more slowly out again.
            float free = (Clear(d, focus, eye) - focus).magnitude / Mathf.Max(0.1f, (eye - focus).magnitude);
            new Spring(free < room ? 40f : 14f, 1f, dt).Step(ref room, ref roomSpeed, free);
            at = focus + (eye - focus) * room;
            look = focus + way * Mathf.Min(gap * 0.5f, 10f) + Vector3.up * 0.15f;
            // The other one has to stay in the picture, whatever the camera is busy with.
            Vector3 straight = Ahead(look - at), there = Ahead(rival - at);
            float after = 0.85f * Mathf.Clamp01((Vector3.Angle(Way(there), Way(straight)) - (narrow ? 12f : 19f)) / 40f);
            Vector3 wide = (there - straight) * after;
            // It stands to one side of the two, but looks some of the way back to where its fighter does: ahead should be ahead on the screen too.
            float most = narrow ? 8f : 16f;
            if (me.St != St.Chase && me.St != St.Flung) wide.x += Mathf.Clamp(Mathf.DeltaAngle(facing + straight.x + wide.x, ahead), -most, most) * Mathf.Clamp01(close * 1.7f) * steady;
            if (cut) { glance = wide; glanceSpeed = Vector3.zero; }
            else new Spring(12f, 1f, dt).Step(ref glance, ref glanceSpeed, wide); // one who shoots past it doesn't whip it round
            look = at + Way(straight + glance) * (look - at).magnitude;
            // Unless its player looks round. It comes back by itself.
            round = cut ? Vector2.zero : Vector2.Lerp(round, Controls.FightLook(player), 1f - Mathf.Exp(-dt * 7f));
            if (round.sqrMagnitude < 1e-4f) return;
            var by = Quaternion.AngleAxis(round.x * 110f, Vector3.up) * Quaternion.AngleAxis(-round.y * 32f, right);
            at = Clear(d, focus, focus + by * (at - focus));
            at.y = Mathf.Max(at.y, 0.35f);
            look = focus + by * (look - focus);
        }

        /// <summary>Close on whoever has the stage, from low in front; then away from it as it bursts.</summary>
        void Stage(Duel d, SunderFighter star, bool narrow, float part, out Vector3 toAt, out Vector3 toLook, out float want)
        {
            var f = d.P[d.Star];
            float now = f.F - 1f + part;
            Vector3 heart = f.Heart + Vector3.up * 0.2f, front = f.Face;
            float side = d.Star == 0 ? 1f : -1f;
            Vector3 From(float turn, float up, float away) => heart + Quaternion.AngleAxis(turn * side, Vector3.up) * front * away + Vector3.up * up;
            want = 40f;
            float wide = narrow ? 1.25f : 1f;
            if (f.St == St.Unleash)
            {
                float t = now / Rules.UnleashShow;
                toAt = From(Mathf.Lerp(38f, 12f, Ease(t)), Mathf.Lerp(-0.7f, 0.1f, t), Mathf.Lerp(3.4f, 4.9f, Ease((t - 0.65f) * 3f)) * wide);
                toLook = heart + Vector3.up * 0.15f;
            }
            else if (f.F < Rules.AscendAt)
            {
                float t = now / Rules.AscendAt;
                toAt = From(Mathf.Lerp(-46f, 14f, t), Mathf.Lerp(-0.45f, 0.1f, t), Mathf.Lerp(3.1f, 2.1f, t) * wide);
                toLook = heart + Vector3.up * (0.1f + 0.18f * t);
                want = Mathf.Lerp(42f, 34f, t);
            }
            else
            {
                float t = Ease((now - Rules.AscendAt) / 26f), slow = (now - Rules.AscendAt) / 80f;
                toAt = From(Mathf.Lerp(14f, 26f, slow), Mathf.Lerp(0f, -0.75f, t), Mathf.Lerp(2.6f, 4.7f, t) * wide + slow * 0.6f);
                toLook = heart + Vector3.up * 0.22f;
                want = 46f;
            }
            toAt = Clear(d, heart, toAt);
        }

        void End(Duel d, SunderFighter[] figures, bool narrow, bool cut, float part, float dt)
        {
            Fighter lost = d.P[1 - d.Winner], won = d.P[d.Winner];
            float wide = narrow ? 1.35f : 1f;
            if (lost.F < 78)
            {
                Vector3 there = figures[1 - d.Winner].Heart, dir = new Vector3(lost.Way.x, 0f, lost.Way.z);
                if (dir.sqrMagnitude < 0.05f) dir = won.Face; // straight up
                var side = Vector3.Cross(Vector3.up, dir.normalized);
                Go(Clear(d, there, there - dir.normalized * 3.6f * wide + side * 4.4f * wide + Vector3.up * 1.5f), there, cut, dt, 8f);
                return;
            }
            bool fresh = lost.F < 80;
            Vector3 heart = figures[d.Winner].Heart + Vector3.up * 0.25f, eye = heart + Quaternion.AngleAxis(26f - (lost.F - 79f + part) * 0.12f, Vector3.up) * won.Face * 4.2f * wide - Vector3.up * 0.75f;
            Go(Clear(d, heart, eye), heart, fresh || cut, dt, 11f);
        }

        /// <summary>How far to the right of where it faces this is, and how far up, in degrees. Never quite straight up or down, nor back over its own shoulder: there the picture would flip.</summary>
        Vector3 Ahead(Vector3 way)
        {
            var seen = Quaternion.AngleAxis(-facing, Vector3.up) * way.normalized;
            float z = Mathf.Max(seen.z, 0.3f);
            return new Vector3(Mathf.Atan2(seen.x, z), Mathf.Atan2(seen.y, Mathf.Sqrt(seen.x * seen.x + z * z)), 0f) * Mathf.Rad2Deg;
        }

        Vector3 Way(Vector3 seen) => Quaternion.AngleAxis(facing + seen.x, Vector3.up) * Quaternion.AngleAxis(-seen.y, Vector3.right) * Vector3.forward;

        static float Turn(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;

        /// <summary>Whether a column stands between this eye and either of the two. Far off, only its own fighter counts.</summary>
        static bool Hides(Duel d, Vector3 eye, Vector3 mine, Vector3 theirs, float gap)
        {
            bool Cut(Vector3 to) { Vector3 way = to - eye; float far = way.magnitude; return far > 0.1f && Basin.Along(d.Standing, eye, way / far, far, 0.5f, out _) < far - 0.7f; }
            return Basin.At(d.Standing, eye, 0.5f) >= 0 || Cut(mine) || gap < 14f && Cut(theirs);
        }

        /// <summary>Out of the stone, and never with a column between it and what it looks at.</summary>
        static Vector3 Clear(Duel d, Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            float far = way.magnitude;
            if (far < 0.01f) return to;
            way /= far;
            far = Mathf.Max(1.6f, Basin.Along(d.Standing, from, way, far, 0.45f, out _));
            return from + way * far;
        }
    }
}
