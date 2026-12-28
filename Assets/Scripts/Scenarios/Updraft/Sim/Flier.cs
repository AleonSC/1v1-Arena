using System.Collections.Generic;
using UnityEngine;

namespace Fold.Sim
{
    public enum State : byte { Hand, Fly, Slide, Down }
    public enum Ground : byte { None, Balcony, Street, Roof, Water }

    /// <summary>One player's plane on its way, and what it has done so far.</summary>
    public struct Plane
    {
        public State State;
        public Body Body;
        public Vector3 From;
        /// <summary>Seconds in the air, and since it touched down.</summary>
        public float Time, Rest;
        public Ground Ground;
        /// <summary>The block it lies on, from 1. 0: none.</summary>
        public int On;
        public int Loops, Rolls, Shaves, Bumps;
        /// <summary>Metres won from rising air.</summary>
        public float Climbed;

        // For keeping count of all that.
        public float LoopTurn, RollTurn, Low, Hurt;
        public bool Over;
        public int Beside, Shaved;

        public float Distance => new Vector2(Body.At.x - From.x, Body.At.z - From.z).magnitude;
    }

    /// <summary>What it is worth.</summary>
    public struct Score
    {
        public int Distance, Air, Landing, Tricks;
        /// <summary>In the ring of a marked roof; and which one it is, from 1.</summary>
        public bool Ring;
        public int Mark;
        public int Total => Distance + Air + Landing + Tricks;
        public int this[int row] => row switch { 0 => Distance, 1 => Air, 2 => Landing, _ => Tricks };
        public const int Rows = 4;

        public static Score Of(in Plane p, City city)
        {
            var s = new Score();
            if (p.State == State.Hand) return s;
            s.Distance = Mathf.RoundToInt(p.Distance * Rules.PerMetre);
            s.Air = Mathf.RoundToInt(p.Time * Rules.PerSecond);
            s.Tricks = Mathf.Min(Rules.MostTricks, Mathf.Min(p.Loops, Rules.MostLoops) * Rules.Loop + p.Rolls * Rules.Roll + p.Shaves * Rules.Shave + Mathf.RoundToInt(p.Climbed * Rules.PerClimb));
            if (p.Ground != Ground.Roof || p.On == 0 || city == null) return s;
            var b = city.Blocks[p.On - 1];
            s.Mark = b.Mark;
            s.Landing = b.Mark == 0 ? Rules.RoofPoints : Rules.Marked[b.Mark - 1];
            s.Ring = b.Mark > 0 && (new Vector2(p.Body.At.x, p.Body.At.z) - b.Middle).magnitude < Rules.Ring;
            if (s.Ring) s.Landing *= Rules.Bullseye;
            return s;
        }
    }

    public enum Happening : byte { Moved, Changed, Done, Undone, Opened, Winding, Thrown, Bumped, Landed, Loop, Roll, Shave, Counted, Won, Blown, Breathless }

    /// <summary>Something that is heard or seen once. Who: the player.</summary>
    public struct Moment
    {
        public Happening Kind;
        public int Who;
        public Vector3 At;
        public float What;
    }

    /// <summary>Takes a plane through the air, into walls and onto roofs, and counts its tricks. Without a city: still air and no ground.</summary>
    public static class Flier
    {
        const float Thick = 0.2f;

        /// <summary>Out of the hand. Angles in degrees: yaw to the right, pitch up. Power: 0 to 1.</summary>
        public static Plane Throw(Vector3 from, float yaw, float pitch, float power)
        {
            var turn = Quaternion.Euler(-pitch, yaw, 0f);
            var p = new Plane { State = State.Fly, From = from, Body = new Body { At = from, Turn = turn } };
            p.Body.Vel = p.Body.Ahead * (Mathf.Lerp(Rules.Softest, Rules.Hardest, power) * Rules.Big);
            p.Low = Height(p.Body);
            return p;
        }

        /// <summary>How high it is, and how high its speed could still take it.</summary>
        static float Height(in Body b) => b.At.y + b.Vel.sqrMagnitude / (2f * Rules.Gravity * Rules.Big);

        /// <summary>One step of dt seconds of the game. time: of the wind, in the planes' own time. puff: what the player blows on top of that.</summary>
        public static void Step(ref Plane p, Craft craft, City city, Wind wind, float time, float dt, bool gusts, int who, List<Moment> moments, in Air puff = default)
        {
            if (p.State == State.Hand || p.State == State.Down) return;
            if (p.State == State.Slide) { Slide(ref p, city, dt); return; }
            var was = p.Body;
            var air = wind == null ? default : wind.Feel(p.Body.At, time, gusts);
            bool blown = puff.Move != Vector3.zero;
            if (blown) { air.Move += puff.Move; air.X += puff.X; air.Y += puff.Y; air.Z += puff.Z; }
            Flight.Step(ref p.Body, craft, air, dt * Rules.Pace);
            // Height that the player gave it isn't won from the air.
            if (blown) p.Low += Mathf.Max(0f, Height(p.Body) - Height(was));
            p.Time += dt;
            p.Hurt -= dt;
            Tricks(ref p, air, dt * Rules.Pace, who, moments);
            if (city != null) Hit(ref p, was.At, city, who, moments);
        }

        static void Say(List<Moment> moments, Happening kind, int who, Vector3 at, float what) => moments?.Add(new Moment { Kind = kind, Who = who, At = at, What = what });

        static void Tricks(ref Plane p, in Air air, float dt, int who, List<Moment> moments)
        {
            // Round and round only counts while it flies nose first. A plane that tumbles is no artist.
            Vector3 through = p.Body.Vel - air.Move;
            bool flies = Vector3.Dot(through, p.Body.Ahead) > 0.72f * through.magnitude;
            float keep = flies ? 1f - dt * 0.12f : 1f - Mathf.Min(1f, dt * 6f);
            p.LoopTurn = p.LoopTurn * keep - (flies ? p.Body.Spin.x * dt : 0f);
            p.RollTurn = p.RollTurn * keep + (flies ? p.Body.Spin.z * dt : 0f);
            if (p.Body.Over.y < -0.35f) p.Over = true;
            else if (p.Body.Over.y > 0.6f)
            {
                if (p.Over && Mathf.Abs(p.LoopTurn) > 4.4f && Mathf.Abs(p.LoopTurn) > Mathf.Abs(p.RollTurn)) { p.Loops++; p.LoopTurn = p.RollTurn = 0f; Say(moments, Happening.Loop, who, p.Body.At, p.Loops); }
                else if (p.Over && Mathf.Abs(p.RollTurn) > 4.4f) { p.Rolls++; p.LoopTurn = p.RollTurn = 0f; Say(moments, Happening.Roll, who, p.Body.At, p.Rolls); }
                if (p.Over && Mathf.Max(Mathf.Abs(p.LoopTurn), Mathf.Abs(p.RollTurn)) < 3f) p.LoopTurn = p.RollTurn = 0f;
                p.Over = false;
            }
            // What it gains in height that doesn't come out of its own speed, it has from the air. Small ups and downs don't count.
            float high = Height(p.Body);
            if (high < p.Low) p.Low = high;
            else if (high > p.Low + 1.5f) { if (flies && p.Body.Spin.sqrMagnitude < 60f) p.Climbed += high - p.Low - 1.5f; p.Low = high - 1.5f; }
        }

        static void Hit(ref Plane p, Vector3 was, City city, int who, List<Moment> moments)
        {
            Vector3 at = p.Body.At;
            var near = city.Near(at.x, at.z);
            int beside = 0;
            float gap = Rules.ShaveNear;
            for (int n = 0; n < near.Count; n++)
            {
                int i = near[n];
                var b = city.Blocks[i];
                if (at.y > b.Max.y + Rules.Edge + Thick || at.y < b.Min.y) continue;
                if (!b.Over(at.x, at.z, Thick))
                {
                    if (at.y > b.Max.y - 0.5f || i == 0) continue;
                    float dx = Mathf.Max(b.Min.x - at.x, at.x - b.Max.x, 0f), dz = Mathf.Max(b.Min.z - at.z, at.z - b.Max.z, 0f), far = Mathf.Sqrt(dx * dx + dz * dz);
                    if (far < gap) { gap = far; beside = i + 1; }
                    continue;
                }
                bool from = b.Over(was.x, was.z, Thick);
                if (from && was.y >= b.Max.y)
                {
                    if (at.y > b.Max.y + 0.06f) continue;
                    at.y = b.Max.y + 0.06f;
                    p.Body.At = at;
                    Land(ref p, Ground.Roof, i + 1, who, moments);
                    return;
                }
                Bump(ref p, b, was, who, moments);
                return;
            }
            // Close to a wall and away again without touching it.
            if (beside > 0) p.Beside = beside;
            else if (p.Beside > 0)
            {
                if (p.Beside != p.Shaved && p.Time > 1f) { p.Shaves++; p.Shaved = p.Beside; Say(moments, Happening.Shave, who, at, p.Shaves); }
                p.Beside = 0;
            }

            if (Mathf.Abs(at.x) < Rules.BalconyHalf && at.z > -0.5f && at.z < Rules.Rail && at.y < Rules.Floor + 0.06f && was.y >= Rules.Floor)
            {
                p.Body.At = new Vector3(at.x, Rules.Floor + 0.06f, Mathf.Max(at.z, 0.4f));
                Land(ref p, Ground.Balcony, 0, who, moments);
            }
            else if (at.z > City.Shore ? at.y < -Rules.Water : at.y < 0.06f)
            {
                bool wet = at.z > City.Shore;
                p.Body.At = new Vector3(at.x, wet ? -Rules.Water : 0.06f, at.z);
                Land(ref p, wet ? Ground.Water : Ground.Street, 0, who, moments);
            }
        }

        /// <summary>Into a wall: it drops most of its speed, and goes on however it can.</summary>
        static void Bump(ref Plane p, in Block b, Vector3 was, int who, List<Moment> moments)
        {
            Vector3 at = p.Body.At, face;
            float left = Mathf.Abs(was.x - (b.Min.x - Thick)), right = Mathf.Abs(was.x - (b.Max.x + Thick)), front = Mathf.Abs(was.z - (b.Min.z - Thick)), back = Mathf.Abs(was.z - (b.Max.z + Thick));
            bool inX = was.x > b.Min.x - Thick && was.x < b.Max.x + Thick;
            bool sideways = inX ? was.z > b.Min.z - Thick && was.z < b.Max.z + Thick && Mathf.Min(left, right) < Mathf.Min(front, back) : true;
            if (sideways) { bool low = left < right; face = low ? Vector3.left : Vector3.right; at.x = low ? b.Min.x - Thick - 0.02f : b.Max.x + Thick + 0.02f; }
            else { bool low = front < back; face = low ? Vector3.back : Vector3.forward; at.z = low ? b.Min.z - Thick - 0.02f : b.Max.z + Thick + 0.02f; }
            float into = -Vector3.Dot(p.Body.Vel, face);
            p.Body.At = at;
            if (into <= 0f) return;
            p.Body.Vel = (p.Body.Vel + face * (into * 1.25f)) * 0.55f + face * 0.8f;
            // The nose is stopped first, so the rest of it swings round.
            Vector3 swing = Vector3.Cross(p.Body.Ahead, face) * (2.5f + into * 1.1f);
            p.Body.Spin += Quaternion.Inverse(p.Body.Turn) * swing;
            if (p.Hurt <= 0f) p.Bumps++;
            p.Body.Bent = Mathf.Min(1f, p.Body.Bent + Mathf.Clamp(into * 0.07f, 0.12f, 0.5f));
            p.Beside = 0; p.Shaved = 0;
            if (p.Hurt <= 0f) Say(moments, Happening.Bumped, who, at, into);
            p.Hurt = 0.4f;
        }

        static void Land(ref Plane p, Ground on, int block, int who, List<Moment> moments)
        {
            p.State = State.Slide;
            p.Ground = on; p.On = block; p.Rest = 0f;
            float down = Mathf.Max(0f, -p.Body.Vel.y);
            p.Body.Vel = new Vector3(p.Body.Vel.x, 0f, p.Body.Vel.z) * (on == Ground.Water ? 0.3f : 0.62f);
            p.Body.Spin = Vector3.zero;
            Say(moments, Happening.Landed, who, p.Body.At, down);
        }

        static void Slide(ref Plane p, City city, float dt)
        {
            p.Rest += dt;
            float speed = p.Body.Vel.magnitude, slow = (p.Ground == Ground.Water ? 1.2f : 9f) * dt;
            p.Body.Vel = speed <= slow ? Vector3.zero : p.Body.Vel * ((speed - slow) / speed);
            Vector3 was = p.Body.At, at = was + p.Body.Vel * dt;
            if (p.Ground == Ground.Roof)
            {
                // The edge around the roof keeps it up there.
                var b = city.Blocks[p.On - 1];
                at.x = Mathf.Clamp(at.x, b.Min.x + 0.6f, b.Max.x - 0.6f);
                at.z = Mathf.Clamp(at.z, b.Min.z + 0.6f, b.Max.z - 0.6f);
            }
            else if (p.Ground == Ground.Balcony) at = new Vector3(Mathf.Clamp(at.x, -Rules.BalconyHalf + 0.4f, Rules.BalconyHalf - 0.4f), at.y, Mathf.Clamp(at.z, 0.4f, Rules.Rail - 0.4f));
            var near = city.Near(at.x, at.z);
            for (int n = 0; n < near.Count; n++)
            {
                var b = city.Blocks[near[n]];
                if (at.y > b.Min.y - 0.1f && at.y < b.Max.y && b.Over(at.x, at.z, Thick)) { at = was; p.Body.Vel = Vector3.zero; break; }
            }
            p.Body.At = at;
            // Flat on its belly, leaning on one wing.
            Vector3 ahead = Vector3.ProjectOnPlane(p.Body.Ahead, Vector3.up);
            if (ahead.sqrMagnitude < 1e-4f) ahead = Vector3.ProjectOnPlane(p.Body.Over, Vector3.up);
            var flat = Quaternion.LookRotation(ahead.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, p.Ground == Ground.Water ? 0f : 14f);
            p.Body.Turn = Quaternion.Slerp(p.Body.Turn, flat, 1f - Mathf.Exp(-dt * 9f));
            if (p.Rest > 1.2f && p.Body.Vel == Vector3.zero) { p.Body.Turn = flat; p.State = State.Down; }
        }
    }
}
