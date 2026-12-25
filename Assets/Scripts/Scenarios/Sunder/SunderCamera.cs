using Sunder.Sim;
using UnityEngine;

namespace Sunder
{
    /// <summary>
    /// One player's eye: behind their own fighter with the other one always ahead. It cuts to its own shots when someone goes
    /// up a form or starts a finale, when beams lock, and for the end.
    /// </summary>
    public sealed class SunderCamera
    {
        enum Shot { Chase, Stage, Clash, End }

        readonly int player;
        readonly PostFx post;
        Vector3 focus, way, at, look;
        float open, rush, far, flank = 1f, swap, lift;
        int shoulder = 1;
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
            post.Set(0.62f, 0.92f, 0.3f, 1.08f, 0.16f);
            post.Grain = 0.12f;
        }

        public void Jump() => placed = false;

        static float Ease(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t) * (1f - t); }

        public void Draw(Duel d, SunderFighter[] figures, float dt)
        {
            float aspect = Mathf.Max(0.3f, Camera.aspect);
            bool narrow = aspect < 1.25f;
            var next = d.Star >= 0 ? Shot.Stage : d.Over ? Shot.End : d.Locked ? Shot.Clash : Shot.Chase;
            bool cut = !placed || next != shot && (next == Shot.Stage || shot == Shot.Stage || next == Shot.End && (figures[1 - d.Winner].Heart - at).sqrMagnitude > 121f); // too far to fly there
            shot = next;
            float want = 52f, fast = 0f;
            Vector3 toAt, toLook;
            switch (shot)
            {
                case Shot.Stage: Stage(d, figures[d.Star], narrow, out toAt, out toLook, out want); at = toAt; look = toLook; break;
                case Shot.Clash:
                    Vector3 a = d.Mouth(0), b = d.Mouth(1), side = Vector3.Cross(b - a, Vector3.up).normalized;
                    float gap = (b - a).magnitude;
                    toLook = Vector3.Lerp((a + b) * 0.5f, d.Meeting, 0.25f);
                    toAt = Clear(d, toLook, toLook - side * Mathf.Max(6.5f, gap * (narrow ? 0.98f : 0.6f) + 2.5f) + Vector3.up * (1f + gap * 0.07f));
                    Go(toAt, toLook, cut, dt, 6f);
                    fast = 0.25f;
                    break;
                case Shot.End: End(d, figures, narrow, cut, dt); break;
                default: Chase(d, figures, narrow, cut, dt, ref want, ref fast); break;
            }
            // A picture taller than it is wide needs a taller angle to show as much to the sides.
            if (narrow) want = Mathf.Min(74f, 2f * Mathf.Atan(Mathf.Tan(want * 0.5f * Mathf.Deg2Rad) * 1.02f / Mathf.Max(aspect, 0.8f)) * Mathf.Rad2Deg);
            open = cut ? want : Mathf.Lerp(open, want, 1f - Mathf.Exp(-dt * 9f));
            rush = Mathf.Lerp(rush, fast, 1f - Mathf.Exp(-dt * 10f));
            placed = true;

            if (at.y < 0.55f) at.y = 0.55f;
            int stone = Basin.At(d.Standing, at, 0.35f);
            if (stone >= 0) // never inside one
            {
                var c = Basin.Columns[stone];
                var off = new Vector3(at.x - c.X, 0f, at.z - c.Z);
                off = (off.sqrMagnitude > 1e-4f ? off.normalized : Vector3.right) * (c.Radius + 0.4f);
                at = new Vector3(c.X + off.x, at.y, c.Z + off.z);
            }
            Camera.fieldOfView = open;
            post.Rush = rush;
            Camera.transform.position = at;
            var ahead = look - at;
            if (ahead.sqrMagnitude > 1e-4f) Camera.transform.rotation = Quaternion.LookRotation(ahead);
        }

        void Go(Vector3 toAt, Vector3 toLook, bool cut, float dt, float quick)
        {
            float t = cut ? 1f : 1f - Mathf.Exp(-dt * quick);
            at = Vector3.Lerp(at, toAt, t); look = Vector3.Lerp(look, toLook, t);
        }

        void Chase(Duel d, SunderFighter[] figures, bool narrow, bool cut, float dt, ref float want, ref float fast)
        {
            Fighter me = d.P[player], other = d.P[1 - player];
            Vector3 mine = figures[player].Heart, theirs = figures[1 - player].Heart, to = theirs - mine;
            float gap = to.magnitude;
            var flat = new Vector3(to.x, 0f, to.z);
            float speed = me.Vel.magnitude, close = Mathf.Clamp01(1f - gap / 6f), home = (player == 0 ? 1f : -1f) * (narrow ? 1f : 1.5f);
            // Straight above or below, "ahead" would mean nothing: it never looks up or down by more than so much.
            var aim = flat.sqrMagnitude > 0.05f ? flat.normalized : me.Face;
            float steep = Mathf.Clamp(to.y / Mathf.Max(1f, flat.magnitude), -1.1f, 1.1f) * 0.8f;
            if (cut) { focus = mine; way = (aim + Vector3.up * steep).normalized; far = 5f; shoulder = 1; flank = 1f; swap = lift = 0f; }
            focus = Vector3.Lerp(focus, mine, 1f - Mathf.Exp(-dt * 16f));
            // Toe to toe it looks at them from the side, whichever is nearer, or its own fighter would hide the other one.
            // It only follows once they have turned too far, so that slipping past each other doesn't spin the world round.
            float beside = Mathf.Atan2(home * flank, far) * Mathf.Rad2Deg, ahead = Turn(aim), slant = Mathf.DeltaAngle(ahead, Turn(way)) - beside;
            slant = Mathf.Clamp(Mathf.Abs(slant), 40f, 72f) * (slant * home > 12f ? Mathf.Sign(home) : -Mathf.Sign(home));
            aim = Quaternion.AngleAxis((slant + beside) * Mathf.Clamp01(close * 1.7f), Vector3.up) * aim;
            way = Vector3.Slerp(way, (aim + Vector3.up * steep).normalized, 1f - Mathf.Exp(-dt * Mathf.Lerp(3.2f, 8f, Mathf.InverseLerp(1.5f, 10f, gap)))).normalized;

            fast = Mathf.InverseLerp(22f, 50f, speed) * 0.55f;
            want = 52f + 9f * Mathf.InverseLerp(18f, 48f, speed);
            float back = Mathf.Lerp(4.1f, 5.1f, Mathf.InverseLerp(4f, 30f, gap)) + close * 1.1f + (narrow ? 0.5f : 0f);
            if (me.St == St.Beam || me.St == St.Aim && me.Charge > 0f) back += 0.9f;
            if (me.Helpless) back += d.Beaming(1 - player) ? 2.6f : 1.1f;
            far = Mathf.Lerp(far, back, 1f - Mathf.Exp(-dt * 5f));
            var right = Vector3.Cross(Vector3.up, way).normalized;
            float over = 1.05f + 0.35f * close;
            // A column in the way? Then over the other shoulder, if that is any better, and back again a good while later.
            bool Blocked(int which) => Hides(d, focus - way * far + right * (home * which) + Vector3.up * over, focus, theirs, gap);
            swap -= dt;
            if (swap <= 0f && Blocked(shoulder) && !Blocked(-shoulder)) { shoulder = -shoulder; swap = 0.6f; }
            else if (swap <= -1.5f && shoulder < 0 && !Blocked(1)) { shoulder = 1; swap = 0.6f; }
            flank = Mathf.MoveTowards(flank, shoulder, dt * 5f);
            // Its back against the stone: up, and look down past its own head.
            Vector3 eye = focus - way * far + right * (home * flank) + Vector3.up * over, room = eye - focus;
            bool tight = Basin.Along(d.Standing, focus, room.normalized, room.magnitude, 0.45f, out _) < 3.4f;
            lift = Mathf.MoveTowards(lift, tight ? 1f : 0f, dt * (tight ? 5f : 1.4f));
            float up = Mathf.SmoothStep(0f, 1f, lift);
            at = Clear(d, focus, eye + way * (far * 0.62f * up) + Vector3.up * (far * 0.72f * up));
            look = focus + way * Mathf.Min(gap * 0.5f, 10f) + Vector3.up * 0.15f;
            // The other one has to stay in the picture, whatever the camera is busy with.
            var there = Vector3.Lerp(look, theirs, Mathf.Clamp01((Vector3.Angle(theirs - at, look - at) - (narrow ? 12f : 19f)) / 40f));
            look = Vector3.Lerp(look, there, 0.85f);
        }

        /// <summary>Close on whoever has the stage, from low in front; then away from it as it bursts.</summary>
        void Stage(Duel d, SunderFighter star, bool narrow, out Vector3 toAt, out Vector3 toLook, out float want)
        {
            var f = d.P[d.Star];
            Vector3 heart = f.Heart + Vector3.up * 0.2f, front = f.Face;
            float side = d.Star == 0 ? 1f : -1f;
            Vector3 From(float turn, float up, float away) => heart + Quaternion.AngleAxis(turn * side, Vector3.up) * front * away + Vector3.up * up;
            want = 40f;
            float wide = narrow ? 1.25f : 1f;
            if (f.St == St.Unleash)
            {
                float t = f.F / (float)Rules.UnleashShow;
                toAt = From(Mathf.Lerp(38f, 12f, Ease(t)), Mathf.Lerp(-0.7f, 0.1f, t), Mathf.Lerp(3.4f, 4.9f, Ease((t - 0.65f) * 3f)) * wide);
                toLook = heart + Vector3.up * 0.15f;
            }
            else if (f.F < Rules.AscendAt)
            {
                float t = f.F / (float)Rules.AscendAt;
                toAt = From(Mathf.Lerp(-46f, 14f, t), Mathf.Lerp(-0.45f, 0.1f, t), Mathf.Lerp(3.1f, 2.1f, t) * wide);
                toLook = heart + Vector3.up * (0.1f + 0.18f * t);
                want = Mathf.Lerp(42f, 34f, t);
            }
            else
            {
                float t = Ease((f.F - Rules.AscendAt) / 26f), slow = (f.F - Rules.AscendAt) / 80f;
                toAt = From(Mathf.Lerp(14f, 26f, slow), Mathf.Lerp(0f, -0.75f, t), Mathf.Lerp(2.6f, 4.7f, t) * wide + slow * 0.6f);
                toLook = heart + Vector3.up * 0.22f;
                want = 46f;
            }
            toAt = Clear(d, heart, toAt);
        }

        void End(Duel d, SunderFighter[] figures, bool narrow, bool cut, float dt)
        {
            Fighter lost = d.P[1 - d.Winner], won = d.P[d.Winner];
            float wide = narrow ? 1.35f : 1f;
            if (lost.F < 78)
            {
                Vector3 there = figures[1 - d.Winner].Heart, dir = new Vector3(lost.Way.x, 0f, lost.Way.z);
                if (dir.sqrMagnitude < 0.05f) dir = won.Face; // straight up
                var side = Vector3.Cross(Vector3.up, dir.normalized);
                Go(Clear(d, there, there - dir.normalized * 3.6f * wide + side * 4.4f * wide + Vector3.up * 1.5f), there, cut, dt, 5f);
                return;
            }
            bool fresh = lost.F < 80;
            Vector3 heart = figures[d.Winner].Heart + Vector3.up * 0.25f, eye = heart + Quaternion.AngleAxis(26f - (lost.F - 78) * 0.12f, Vector3.up) * won.Face * 4.2f * wide - Vector3.up * 0.75f;
            Go(Clear(d, heart, eye), heart, fresh || cut, dt, 6f);
        }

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
