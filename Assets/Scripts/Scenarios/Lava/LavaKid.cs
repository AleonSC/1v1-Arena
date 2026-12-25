using Den;
using Den.Sim;
using FloorIsLava.Sim;
using UnityEngine;
using Doing = FloorIsLava.Sim.Doing;

namespace FloorIsLava
{
    /// <summary>One of the two, out of the living room and dressed as they were there, with the cushion they carry.</summary>
    public sealed class LavaKid
    {
        readonly DenKid body;
        readonly int who;
        readonly Transform parent;
        float smoke, warm;

        /// <summary>Where a cushion under the arm is.</summary>
        public Vector3 ArmAt { get; private set; }
        public Quaternion ArmTurn { get; private set; }
        public Vector3 Head => body.Face;

        public LavaKid(Transform parent, int who)
        {
            this.who = who; this.parent = parent;
            body = new DenKid(parent, "Kid " + (who + 1));
            body.Dress(GameManager.Dressed(who));
        }

        public void Update(Racer r, LavaState s, House plan, float dt)
        {
            float flat = new Vector2(r.Vel.x, r.Vel.z).magnitude, clock = s.Time + who * 3.7f;
            var m = new Moves
            {
                Now = Moves.Is.Run, For = r.DoingFor, Clock = clock, Rounds = r.Stride, Speed = flat, Rise = r.Vel.y, Threw = r.Threw, Shoved = r.Shoved, Stunned = r.Stunned,
                Carries = r.Holds >= 0, Panics = r.Sinks, LookYaw = Mathf.DeltaAngle(r.Face, r.Yaw), LookPitch = -r.Pitch * 0.6f,
            };
            if (Mathf.Abs(m.LookYaw) > 110f) m.LookYaw = 0f; // not over the shoulder
            Vector3 at = r.At;
            Quaternion turn = Quaternion.Euler(0f, r.Face, 0f);
            switch (r.Doing)
            {
                case Doing.Ground:
                    if (r.Rolls) { m.Now = Moves.Is.Surf; turn = Quaternion.Euler(0f, r.Vel.x > 0.4f ? 90f : -90f, 4f * Mathf.Sin(clock * 5f)); }
                    else if (r.Sinks && flat < 1.5f) m.Speed = 0f;
                    break;
                case Doing.Air: m.Now = Moves.Is.Air; break;
                case Doing.Mantle: m.Now = Moves.Is.Climb; break;
                case Doing.Hang:
                {
                    m.Now = Moves.Is.Hang;
                    Vector2 lean = r.Grip >= 0 && plan.Grips[r.Grip].Blade < 0 ? s.Lean[r.Grip] : Vector2.zero;
                    Vector3 hands = r.At + Vector3.up * Rules.Hang - new Vector3(lean.x, 0f, lean.y) * 0.25f, out_ = lean == Vector2.zero ? r.Vel * 0.05f : new Vector3(lean.x, 0f, lean.y);
                    turn = Quaternion.FromToRotation(Vector3.down, (Vector3.down + out_ * 1.1f).normalized) * turn;
                    at = hands - turn * (Vector3.up * Stance.Hands);
                    break;
                }
                case Doing.Rail:
                    m.Now = Moves.Is.Surf;
                    if (r.Rail >= 0) { Vector3 way = plan.Rails[r.Rail].Way; m.Slope = Mathf.Atan2(-way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg; }
                    break;
                case Doing.Burn: m.Now = Moves.Is.Burn; turn *= Quaternion.Euler(18f * Mathf.Sin(r.DoingFor * 9f), 0f, 14f * Mathf.Sin(r.DoingFor * 7f)); m.LookYaw = m.LookPitch = 0f; break;
                case Doing.Safe: m.Now = Moves.Is.Win; m.LookYaw = m.LookPitch = 0f; break;
            }
            if (s.Outcome != 0 && s.Outcome != 3 && s.Outcome != who + 1) m.Mood = -1f;
            body.Show(m, at, turn);
            // Whoever has just been burnt flickers: nothing can hurt them yet.
            body.Shown = r.Ghost <= 0f || r.Doing == Doing.Burn || Mathf.Repeat(s.Time * 9f, 1f) > 0.35f;
            ArmAt = at + turn * new Vector3(-0.30f, 0.70f, 0.07f);
            ArmTurn = turn * Quaternion.Euler(0f, 8f, 82f);
            Smoulder(r, dt);
        }

        /// <summary>Pants on fire, and a while after that they still smoke.</summary>
        void Smoulder(Racer r, float dt)
        {
            if (dt <= 0f) return;
            warm = r.Doing == Doing.Burn ? 1.6f : Mathf.Max(0f, warm - dt);
            if (warm <= 0f || (smoke -= dt) > 0f) return;
            bool fire = r.Doing == Doing.Burn;
            smoke = fire ? 0.016f : 0.09f;
            Vector3 seat = body.Seat + Random.insideUnitSphere * 0.07f;
            if (fire)
            {
                Fx.Ember(parent, seat, Color.Lerp(new Color(1f, 0.32f, 0.04f), new Color(1f, 0.8f, 0.3f), Random.value), Random.Range(0.16f, 0.36f), 0.42f, r.Vel * 0.3f + Random.insideUnitSphere * 0.7f + Vector3.up * 1.2f, -2.5f);
                if (Random.value < 0.35f) Fx.Smoke(parent, seat, new Color(0.10f, 0.08f, 0.08f, 0.55f), 0.16f, 0.65f, 0.9f, Vector3.up * 0.9f + Random.insideUnitSphere * 0.3f);
            }
            else Fx.Smoke(parent, seat, new Color(0.35f, 0.33f, 0.34f, 0.4f), 0.10f, 0.42f, 0.8f, Vector3.up * 0.8f + Random.insideUnitSphere * 0.2f);
        }

        public void Balls(Vector4[] into, int from) => body.Balls(into, from);
    }
}
