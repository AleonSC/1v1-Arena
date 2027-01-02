using UnityEngine;

namespace Neon.Sim
{
    /// <summary>
    /// Plays Ricochet with the same two buttons as everybody else. It fetches a ball, picks a wall, winds up and lets go when the
    /// other one is busy. When a ball comes, it works out where that will pass, and gets out of the way or catches it: the better
    /// it is, the later and the surer.
    /// </summary>
    public sealed class Brain
    {
        enum Plan { None, Catch, Dodge, Late }

        readonly float skill;
        readonly System.Random dice;
        float yaw, pitch, wantYaw, wantPitch, hold, strafe = 1f, turnAt, wait, think, release;
        bool throwing;
        // What it makes of the ball that is coming
        Plan plan;
        int about = -1, hits = -1;
        float when, letGo;
        Vector2 lean;

        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); }

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        bool Chance(float c) => dice.NextDouble() < c;
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public Stick Think(Game g, int who)
        {
            const float dt = Rules.Frame;
            var me = g.R[who]; var foe = g.R[1 - who];
            var s = new Stick();
            wait -= dt; hold -= dt; think -= dt;

            var own = me.Mine(me.Pos); // y: how far up its own half, x: to its right
            float home = -4.6f;
            Vector2 go = Vector2.zero;

            // Side to side, never quite the same
            if ((turnAt -= dt) <= 0f || Mathf.Abs(own.x) > 3f && own.x * strafe > 0f) { strafe = Mathf.Abs(own.x) > 2.4f ? -Mathf.Sign(own.x) : Chance(0.5f) ? 1f : -1f; turnAt = Any(0.5f, 1.5f); }

            int ball = me.Ball < 0 ? Fetch(g, who) : -1;
            if (me.Ball < 0 && ball >= 0)
            {
                throwing = false;
                var to = me.Mine(new Vector2(g.Balls[ball].Pos.x, g.Balls[ball].Pos.z) + new Vector2(g.Balls[ball].Vel.x, g.Balls[ball].Vel.z) * 0.25f - me.Pos);
                go = to.magnitude > 0.2f ? to.normalized * By(0.8f, 1f) : Vector2.zero;
            }
            else go = new Vector2(strafe * By(0.45f, 0.8f), Mathf.Clamp((home - own.y) * 0.8f, -1f, 1f));

            // With a ball: pick a way, wind up, wait for the moment
            if (me.Ball >= 0)
            {
                if (!throwing) { throwing = true; wait = Any(0.1f, By(1.4f, 0.5f)); think = 0f; hold = 0f; release = -1f; }
                if (wait <= 0f)
                {
                    if (think <= 0f) { Aim(g, who); think = By(0.5f, 0.28f); }
                    s.Throw = true;
                    if (release < 0f) release = Any(0.25f, By(0.8f, 1.15f));
                    release -= dt;
                    bool busy = foe.Dodging || foe.Winding || foe.Act == Act.Down && foe.T > 0.8f || foe.Rest > 0f, pressed = g.Balls[me.Ball].Stay > Rules.Keep - 1.6f;
                    if (release <= 0f || busy && me.Charge > 0.35f && Chance(By(0.02f, 0.10f)) || pressed)
                        if (Mathf.Abs(Mathf.DeltaAngle(yaw, wantYaw)) + Mathf.Abs(pitch - wantPitch) < 4f) { s.Throw = false; throwing = false; }
                    if (me.Swing > 0f) s.Throw = false;
                }
                go *= 0.8f;
            }

            Defend(g, who, me, ref s, ref go);

            yaw = Mathf.MoveTowards(yaw, wantYaw, dt * By(150f, 380f));
            pitch = Mathf.MoveTowards(pitch, wantPitch, dt * By(120f, 300f));
            s.Yaw = yaw; s.Pitch = pitch;
            s.Move = Vector2.ClampMagnitude(go, 1f);
            return s;
        }

        /// <summary>The nearest one it can have, on its own side of the line.</summary>
        static int Fetch(Game g, int who)
        {
            var me = g.R[who];
            int best = -1;
            float least = float.MaxValue;
            for (int k = 0; k < g.Balls.Length; k++)
            {
                var b = g.Balls[k];
                if (b.State != Is.Loose || b.Pos.z * me.Face > 0.5f && b.Vel.z * me.Face > -0.5f) continue;
                float far = (new Vector2(b.Pos.x, b.Pos.z) - me.Pos).magnitude;
                if (far < least) { least = far; best = k; }
            }
            return best;
        }

        void Aim(Game g, int who)
        {
            var foe = g.R[1 - who];
            var from = g.Muzzle(who);
            var pose = g.Poses[1 - who];
            float speed = g.Speed(1f);
            Vector3 spot = Vector3.Lerp(pose.At[Stance.Hips], pose.Heart, Any(0f, 1f)), to = spot;
            // Off a wall it's harder to catch: the better it is, the more often it tries
            int wall = Chance(By(0.25f, 0.62f)) ? dice.Next(4) : -1;
            if (wall == 2 && Chance(0.5f)) wall = dice.Next(2);
            if (wall >= 0) to = Court.Mirrored(spot, wall);
            float flight = (to - from).magnitude / speed;
            var ahead = Vector2.ClampMagnitude(foe.Vel, Rules.Run) * flight * By(0.1f, 0.75f);
            spot += new Vector3(ahead.x, 0f, ahead.y);
            spot.x = Mathf.Clamp(spot.x, -Rules.HalfWide + 0.4f, Rules.HalfWide - 0.4f);
            to = wall >= 0 ? Court.Mirrored(spot, wall) : spot;
            Court.Angles(who, to - from, out wantYaw, out wantPitch);
            float miss = By(9f, 1.4f);
            wantYaw = Mathf.Clamp(wantYaw + Any(-miss, miss), -Rules.WidestYaw, Rules.WidestYaw);
            wantPitch = Mathf.Clamp(wantPitch + Any(-miss, miss) * 0.6f, Rules.Lowest, Rules.Highest);
        }

        /// <summary>Is one of theirs going to hit? Then what, and when.</summary>
        void Defend(Game g, int who, Runner me, ref Stick s, ref Vector2 go)
        {
            var pose = g.Poses[who];
            Vector3 heart = pose.Heart;
            int first = -1;
            float soon = float.MaxValue, off = 0f;
            Vector3 where = default;
            for (int k = 0; k < g.Balls.Length; k++)
            {
                var b = g.Balls[k];
                if (b.State != Is.Live || b.Who == who) continue;
                float speed = b.Vel.magnitude;
                // Standing up, wherever the body is just now
                Vector3 mid = me.Root + Vector3.up * 1.05f;
                float near = Court.Near(b.Pos, b.Vel / Mathf.Max(speed, 0.1f), Mathf.Min(b.Left, By(0f, 2f) > 0.9f ? 2 : 1), mid, out int walls, out float along), t = along / Mathf.Max(speed, 0.1f);
                if (near > 1.15f || t > 1.1f || t >= soon) continue;
                soon = t; first = k; off = near;
                where = Spot(b.Pos, b.Vel / Mathf.Max(speed, 0.1f), along);
            }
            if (first < 0) { if (plan != Plan.None && (letGo -= Rules.Frame) <= 0f) { plan = Plan.None; about = -1; } if (plan == Plan.Dodge && me.Act == Act.Plant) { s.Dodge = true; go = lean; } return; }

            var ball = g.Balls[first];
            if (about != first || hits != ball.Hits)
            {
                // A new one, or it has come off a wall: think again, unless already on the way out of it
                about = first;
                hits = ball.Hits;
                if (plan != Plan.Dodge || me.Act != Act.Plant)
                {
                    float hard = Mathf.InverseLerp(14f, 30f, ball.Vel.magnitude) * 0.25f + Mathf.Min(ball.Hits, 3) * 0.09f;
                    float sees = By(0.62f, 1f) - hard * By(1.1f, 0.35f), catches = By(0.16f, 0.46f) - hard * 0.6f;
                    plan = !Chance(sees) ? Plan.Late : Chance(catches) ? Plan.Catch : Plan.Dodge;
                    when = plan == Plan.Catch ? 0.09f + Any(-1f, 1f) * By(0.15f, 0.055f) : plan == Plan.Dodge ? By(0.22f, 0.30f) + Any(-1f, 1f) * By(0.12f, 0.05f) : -1f;
                    letGo = 0.22f;
                    var side = me.Mine(new Vector2(where.x - me.Pos.x, 0f)).x;
                    float away = Mathf.Abs(side) > 0.08f ? -Mathf.Sign(side) : Chance(0.5f) ? 1f : -1f;
                    var own = me.Mine(me.Pos);
                    if (own.x * away > 3f) away = -away;
                    if (where.y > 1.15f && Chance(0.42f)) lean = new Vector2(Any(-0.3f, 0.3f), -1f); // under it
                    else if (where.y < 0.55f && Chance(0.7f)) lean = new Vector2(0f, 1f); // over it
                    else lean = new Vector2(away, Any(-0.4f, 0.1f));
                }
            }
            switch (plan)
            {
                case Plan.Catch:
                    if (soon < when && soon > -0.05f) { s.Dodge = me.SincePress > 0.3f || me.Held.Dodge && me.SincePress < 0.12f; go = Vector2.zero; }
                    break;
                case Plan.Dodge:
                    if (soon > when) { if (off < 0.8f && soon < when + 0.2f && me.Act == Act.Stand) go *= 0.2f; break; }
                    letGo = 0.22f;
                    // At a run it throws itself aside, standing it bends
                    bool planted = me.Act == Act.Plant || me.Vel.magnitude < 2.6f || Chance(0.02f);
                    s.Dodge = me.Act != Act.Stand || !me.Held.Dodge;
                    go = me.Act == Act.Stand && planted ? Vector2.zero : lean;
                    break;
            }
        }

        static Vector3 Spot(Vector3 from, Vector3 way, float along)
        {
            for (int k = 0; k < 5; k++)
            {
                float far = Court.Next(from, way, out var n);
                if (far >= along) return from + way * along;
                from += way * far; along -= far;
                way = Vector3.Reflect(way, n);
            }
            return from;
        }
    }
}
