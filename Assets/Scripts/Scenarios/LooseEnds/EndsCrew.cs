using Den;
using Den.Sim;
using Ends.Sim;
using UnityEngine;

namespace Ends
{
    /// <summary>
    /// One of the two, twice: as everybody else sees them, somewhere behind their own eyes, and as they see themselves, which is a
    /// pair of arms. The game only knows where the eyes are. The rest of them goes wherever there is room.
    /// </summary>
    public sealed class EndsCrew
    {
        readonly int who;
        readonly DenKid body, arms;
        Vector3 down = Vector3.down, was, vel;
        Vector3 goalL, goalR; // for their own arms, as the eyes see it
        float tuck, silly, doesL, doesR, stroke, look, tilt, since = 9f, shoved = 9f;
        Vector2 trail;
        bool placed;

        /// <summary>Where their middle is.</summary>
        public Vector3 Middle { get; private set; }

        public EndsCrew(Transform parent, int who)
        {
            this.who = who;
            body = new DenKid(parent, Make.PlayerName(who));
            arms = new DenKid(parent, Make.PlayerName(who) + "'s arms");
            var worn = GameManager.Dressed(who);
            body.Dress(worn); arms.Dress(worn);
            // Each camera leaves out what is on the other player's own layer: nobody sees their own body, and only they see their arms
            body.Put(Make.PrivateLayer(1 - who));
            arms.Put(Make.PrivateLayer(who));
            arms.Hide(Limb.Hips, Limb.Chest, Limb.Head, Limb.ThighL, Limb.ThighR, Limb.ShinL, Limb.ShinR, Limb.FootL, Limb.FootR, Limb.Pad);
        }

        public void Jump() { placed = false; since = shoved = 9f; }
        public void Threw() => since = 0f;
        public void Shoved() => shoved = 0f;

        static float K(float speed, float dt) => 1f - Mathf.Exp(-speed * dt);

        /// <summary>Every picture. at, yaw, pitch: their eyes. held: where what's in their hand is.</summary>
        public void Draw(Cleanup c, Vector3 at, float yaw, float pitch, Vector3 held, float clock, float dt, bool seen = true)
        {
            var me = c.C[who];
            Quaternion eyes = Crew.Facing(yaw, pitch);
            float t = clock + who * 7.3f;
            if (!placed) { was = at; vel = Vector3.zero; down = Down(at, eyes, Vector3.zero); }
            if (dt > 0f) { vel = Vector3.Lerp(vel, Vector3.ClampMagnitude((at - was) / dt, 8f), K(8f, dt)); was = at; }
            since += dt; shoved += dt;
            silly = Mathf.MoveTowards(silly, me.Dazed > 0f ? 1f : 0f, dt * (me.Dazed > 0f ? 9f : 3f));
            stroke += Mathf.Clamp(vel.magnitude, 0f, 3f) * dt * 1.5f;

            Hands(c, me, at, eyes, held, dt);

            // ---- the body: hanging below the eyes if it can, trailing behind when they fly
            Vector3 want = Down(at, eyes, vel);
            down = placed ? Vector3.Slerp(down, want, K(4f, dt)).normalized : want;
            float room = Room(at, down, 1.12f);
            tuck = placed ? Mathf.Lerp(tuck, Mathf.InverseLerp(1.10f, 0.74f, room), K(6f, dt)) : Mathf.InverseLerp(1.10f, 0.74f, room);
            Vector3 ahead = eyes * Vector3.forward, face = ahead - down * Vector3.Dot(ahead, down);
            if (face.sqrMagnitude < 0.02f) face = Vector3.Dot(ahead, down) > 0f ? eyes * Vector3.up : eyes * Vector3.down;
            Quaternion turn = Quaternion.LookRotation(face, -down);
            Vector3 feet = at - turn * Stance.FloatingEye, way = Quaternion.Inverse(turn) * ahead, moves = Quaternion.Inverse(turn) * vel;
            trail = Vector2.Lerp(trail, Vector2.ClampMagnitude(new Vector2(-moves.x, -moves.z) * 0.6f, 1f), K(5f, dt));
            look = Mathf.Lerp(look, Mathf.Atan2(way.x, Mathf.Max(0.2f, way.z)) * Mathf.Rad2Deg, K(10f, dt));
            tilt = Mathf.Lerp(tilt, -Mathf.Asin(Mathf.Clamp(way.y, -1f, 1f)) * Mathf.Rad2Deg, K(10f, dt));
            Middle = feet + turn * new Vector3(0f, 0.72f, 0f);
            placed = true;

            var f = new Floater { T = t, Tuck = tuck, Trail = trail, Silly = silly, LookYaw = look, LookPitch = tilt, Strains = me.Busy && me.Done > 0.3f, DoesL = doesL, DoesR = doesR };
            Vector3 Own(Vector3 seen) => Quaternion.Inverse(turn) * (at + eyes * seen - feet);
            f.GoalL = Own(goalL); f.GoalR = Own(goalR);
            body.Shown = seen;
            body.Show(f, feet, turn);

            // ---- and what they see of themselves: the shoulders a little forward, so that the arms needn't be too long
            f.Tuck = 0f; f.Trail = Vector2.zero; f.LookYaw = f.LookPitch = 0f;
            Vector3 low = Stance.FloatingEye + new Vector3(0f, 0.09f, -0.14f);
            f.GoalL = goalL + low; f.GoalR = goalR + low;
            if (doesL < 0.98f) f.GoalL = Vector3.Lerp(new Vector3(-0.34f, -0.42f, 0.30f) + low, f.GoalL, doesL);
            if (doesR < 0.98f) f.GoalR = Vector3.Lerp(new Vector3(0.34f, -0.42f, 0.30f) + low, f.GoalR, doesR);
            f.DoesL = f.DoesR = 1f; f.T = 0f;
            bool own = GameManager.ViewportFor(who).HasValue && !c.Over;
            arms.Shown = own;
            if (own) arms.Show(f, at - eyes * low, eyes);
        }

        /// <summary>What both hands are at, as the eyes see it.</summary>
        void Hands(Cleanup c, Crew me, Vector3 at, Quaternion eyes, Vector3 held, float dt)
        {
            Vector3 See(Vector3 p) => Quaternion.Inverse(eyes) * (p - at);
            Vector3 toL = new Vector3(-0.30f, -0.34f, 0.36f), toR = new Vector3(0.30f, -0.34f, 0.36f);
            float wantL = 0f, wantR = 0f, quick = 14f;
            if (me.Busy)
            {
                // One hand holds it down, the other draws the strap through, a bit at a time
                var slot = Station.All[me.At];
                float wide = slot.Kind == Kind.Bag ? 0.36f : slot.Kind == Kind.Plug ? 0.12f : 0.17f, pull = Mathf.Repeat(me.Done * 2.6f, 1f);
                pull = pull < 0.35f ? pull / 0.35f : 1f - (pull - 0.35f) / 0.65f; // out quickly, back slowly
                Vector3 mid = See(slot.Pos + slot.Out * (slot.Kind == Kind.Plug ? 0.09f : 0.20f)), across = eyes * Vector3.right;
                across = Quaternion.Inverse(eyes) * (across - slot.Out * Vector3.Dot(across, slot.Out)).normalized;
                Vector3 off = Quaternion.Inverse(eyes) * slot.Out;
                toL = mid - across * wide; toR = mid + across * (wide + 0.02f + 0.16f * pull) + off * (0.05f + 0.10f * pull);
                wantL = wantR = 1f;
            }
            else if (me.Hand >= 0)
            {
                Vector3 it = See(held);
                bool bag = c.T[me.Hand].Kind == Kind.Bag;
                toR = it + (bag ? new Vector3(0.33f, -0.02f, -0.08f) : new Vector3(0.05f, -0.10f, -0.03f));
                toL = it + new Vector3(-0.33f, -0.02f, -0.08f);
                wantR = 1f; wantL = bag ? 1f : 0f;
            }
            if (!me.Busy && me.Awake && wantL == 0f)
            {
                float wall = Station.Wall(at);
                if (me.Grip > Rules.Tap && wall < Station.Grab)
                {
                    // On to the nearest handrail
                    toL = Vector3.ClampMagnitude(See(at + Rail(at, wall)), 0.72f); wantL = 1f;
                    toL = new Vector3(Mathf.Min(toL.x, -0.26f), Mathf.Clamp(toL.y, -0.45f, 0.06f), Mathf.Max(toL.z, 0.42f)); // where it doesn't block the view
                }
                else if (me.Held.Move.sqrMagnitude > 0.05f && wall < 1.1f)
                {
                    // Hand over hand along whatever there is
                    float a = stroke, b = stroke + 0.5f;
                    Vector3 Pull(float k, float side) { k = Mathf.Repeat(k, 1f); float s = k < 0.4f ? Q.Ease(k / 0.4f) : 1f - Q.Ease((k - 0.4f) / 0.6f); return new Vector3(side * (0.30f - 0.06f * s), -0.36f + 0.12f * s, 0.26f + 0.34f * s); }
                    toL = Pull(a, -1f); wantL = 0.9f;
                    if (wantR == 0f) { toR = Pull(b, 1f); wantR = 0.9f; }
                }
            }
            if (since < 0.32f) { toR = new Vector3(0.12f, -0.10f, 0.72f); wantR = 1f; quick = 30f; } // what they threw has left the hand
            if (shoved < 0.34f) { float s = Mathf.Sin(Mathf.Clamp01(shoved / 0.34f) * Mathf.PI); toL = new Vector3(-0.15f, -0.18f, 0.34f + 0.44f * s); toR = new Vector3(0.15f, -0.18f, 0.34f + 0.44f * s); wantL = wantR = 1f; quick = 34f; }
            if (!me.Awake) wantL = wantR = 0f;
            float k_ = placed ? K(quick, dt) : 1f;
            goalL = Vector3.Lerp(goalL, toL, k_); goalR = Vector3.Lerp(goalR, toR, me.Hand >= 0 && doesR > 0.9f && since > 0.32f ? 1f : k_);
            doesL = Mathf.MoveTowards(doesL, wantL, dt * 7f); doesR = Mathf.MoveTowards(doesR, wantR, dt * 8f);
        }

        /// <summary>From there to the wall that's nearest.</summary>
        static Vector3 Rail(Vector3 at, float wall)
        {
            Vector3 best = Vector3.down;
            float least = 9f;
            foreach (var way in ways)
            {
                if (way.sqrMagnitude > 1.01f) continue; // straight on to one
                float far = Room(at, way, 1.4f);
                if (far < least) { least = far; best = way; }
            }
            return best * wall;
        }

        static readonly Vector3[] ways = Ways();
        static Vector3[] Ways()
        {
            var all = new Vector3[26]; int n = 0;
            for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) if (x != 0 || y != 0 || z != 0) all[n++] = new Vector3(x, y, z);
            return all;
        }

        /// <summary>How far a body can reach from there before it's in a wall.</summary>
        static float Room(Vector3 at, Vector3 way, float most)
        {
            way = way.normalized;
            float far = 0.2f;
            while (far < most && Station.Free(at + way * far, 0.06f)) far += 0.1f;
            return Mathf.Min(far, most);
        }

        /// <summary>Which way their feet want to be: under them, or behind, and in no wall.</summary>
        static Vector3 Down(Vector3 at, Quaternion eyes, Vector3 vel)
        {
            Vector3 like = eyes * new Vector3(0f, -1f, -0.25f) + Vector3.down * 0.7f - vel * 0.55f, best = Vector3.down, ahead = eyes * Vector3.forward;
            like = like.normalized;
            float most = -9f;
            void Try(Vector3 way)
            {
                way = way.normalized;
                float good = Vector3.Dot(way, like) + 1.7f * Mathf.InverseLerp(0.55f, 1.12f, Room(at, way, 1.12f)) - 1.4f * Mathf.Max(0f, Vector3.Dot(way, ahead) - 0.2f);
                if (good > most) { most = good; best = way; }
            }
            Try(like);
            foreach (var way in ways) Try(way);
            return best;
        }

        /// <summary>After the verdict: in front of the camera, wherever the game thinks they are.</summary>
        public void Pose(Vector3 at, Quaternion turn, float mood, float clock)
        {
            arms.Shown = false;
            body.Shown = true;
            body.Show(new Floater { T = clock + who * 7.3f, Mood = mood, Tuck = mood < 0f ? 0.5f : 0f }, at - turn * new Vector3(0f, 0.72f, 0f), turn);
        }
    }
}
