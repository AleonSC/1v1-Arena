using Den;
using Den.Sim;
using Foam.Sim;
using UnityEngine;

namespace Foam
{
    /// <summary>
    /// One of the two on screen. How they stand is worked out by the rules, as that is also what a dart hits; in between two steps of
    /// the game it's worked out once more here. When they go from one thing to the next, the body follows instead of jumping.
    /// </summary>
    public sealed class FoamKid
    {
        const int Limbs = Den.Sim.Frame.Limbs;

        readonly DenKid kid;
        readonly int who;
        readonly Vector3[] last = new Vector3[Limbs], apart = new Vector3[Limbs];
        readonly Quaternion[] lastTurn = new Quaternion[Limbs], apartTurn = new Quaternion[Limbs];
        Dodger was, now;
        Vector3 from, to, slide;
        float left;
        bool changed, shown;

        /// <summary>Where they stand.</summary>
        public Vector3 Root { get; private set; }
        public Quaternion Turn { get; private set; }
        /// <summary>For whoever watches: how far they have been put right by the host's word, which has yet to wear off.</summary>
        public Vector3 Slide => slide;

        public FoamKid(Transform parent, int who)
        {
            this.who = who;
            kid = new DenKid(parent, "Player " + (who + 1));
            kid.Dress(GameManager.Dressed(who));
            kid.Hide(0);
        }

        public Transform On(Limb limb) => kid.On(limb);
        public Vector3 At(Limb limb) => Root + Turn * kid.Stance.At[(int)limb];
        public Vector3 Heart => (At(Limb.Hips) + At(Limb.Head)) * 0.5f;

        public void Reset(Game g) { was = now = g.Look(who); from = to = g.R[who].Root; slide = Vector3.zero; left = 0f; changed = shown = false; }

        public void Tick(Game g)
        {
            was = now; now = g.Look(who);
            from = to; to = g.R[who].Root;
            changed |= was.Now != now.Now || was.Holds > 0f != now.Holds > 0f;
        }

        /// <summary>The joiner's: both ends of what is drawn, and how far that still is from what was on screen.</summary>
        public void Follow(in Dodger a, Vector3 rootA, in Dodger b, Vector3 rootB, in Slip slip)
        {
            changed |= now.Now != b.Now || now.Holds > 0f != b.Holds > 0f;
            was = a; now = b; from = rootA + slip.Root; to = rootB + slip.Root;
            slip.Onto(ref was); slip.Onto(ref now);
        }

        public void Nudge(Vector3 by) { from -= by; to -= by; if (by.sqrMagnitude < 1f) slide += by; }

        /// <summary>t: how far from the last step to the next this picture is.</summary>
        public void Draw(Game g, float t, float dt)
        {
            slide *= Mathf.Exp(-dt * 11f);
            Root = Vector3.LerpUnclamped(from, to, t) + slide;
            Turn = g.R[who].Turn;
            var stance = kid.Stance;
            stance.Take(was.Now == now.Now && was.Holds > 0f == now.Holds > 0f ? Between(was, now, t) : now);
            if (changed && shown)
            {
                for (int k = 0; k < Limbs; k++) { apart[k] = last[k] - stance.At[k]; apartTurn[k] = lastTurn[k] * Quaternion.Inverse(stance.Turn[k]); }
                left = 1f;
            }
            changed = false;
            left *= Mathf.Exp(-dt * 17f);
            for (int k = 0; k < Limbs; k++)
            {
                if (left > 0.01f) { stance.At[k] += apart[k] * left; stance.Turn[k] = Quaternion.Slerp(Quaternion.identity, apartTurn[k], left) * stance.Turn[k]; }
                last[k] = stance.At[k]; lastTurn[k] = stance.Turn[k];
            }
            shown = true;
            kid.Show(Root, Turn, g.Time + who, 0.3f + 0.7f * now.Flow.magnitude);
        }

        static Dodger Between(in Dodger a, in Dodger b, float t)
        {
            float L(float x, float y) => Mathf.LerpUnclamped(x, y, t);
            var d = b;
            d.T = L(a.T, b.T); d.For = L(a.For, b.For);
            d.Lean = Vector2.LerpUnclamped(a.Lean, b.Lean, t); d.Low = L(a.Low, b.Low); d.Flow = Vector2.LerpUnclamped(a.Flow, b.Flow, t); d.Reach = L(a.Reach, b.Reach); d.Landed = L(a.Landed, b.Landed);
            d.Stride = Mathf.Repeat(L(a.Stride, b.Stride < a.Stride - 0.5f ? b.Stride + 1f : b.Stride), 1f);
            d.Aiming = L(a.Aiming, b.Aiming); d.Yaw = L(a.Yaw, b.Yaw); d.Pitch = L(a.Pitch, b.Pitch); d.Squeeze = L(a.Squeeze, b.Squeeze); d.Kick = L(a.Kick, b.Kick); d.Rock = L(a.Rock, b.Rock); d.Fill = L(a.Fill, b.Fill); d.Load = L(a.Load, b.Load);
            d.Toss = L(a.Toss, b.Toss); d.Catch = L(a.Catch, b.Catch); d.Flung = L(a.Flung, b.Flung); d.Caught = L(a.Caught, b.Caught); d.Sting = L(a.Sting, b.Sting); d.Cheer = L(a.Cheer, b.Cheer); d.Sulk = L(a.Sulk, b.Sulk);
            d.Eyes = Vector3.LerpUnclamped(a.Eyes, b.Eyes, t);
            return d;
        }
    }
}
