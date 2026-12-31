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

        /// <summary>As the film before the first turn has them: see FoamFilm.</summary>
        public void Film(FoamFilm.Kid k, float time)
        {
            Root = k.Root; Turn = k.Turn;
            var stance = kid.Stance;
            stance.Take(k.Does);
            if (k.Faces) { stance.Eyes = k.Open; stance.Mouth = k.Mouth; stance.Angry = k.Angry; }
            changed = shown = false; // whatever comes after starts as it is
            left = 0f;
            kid.Show(Root, Turn, time, 0.3f + 0.7f * k.Does.Flow.magnitude);
        }

        /// <summary>Where the blaster is in their hands.</summary>
        public void Holding(out Vector3 at, out Quaternion turn) { at = Root + Turn * kid.Stance.Gun; turn = Turn * kid.Stance.GunTurn; }

        /// <summary>t: how far from the last step to the next this picture is.</summary>
        public void Draw(Game g, float t, float dt)
        {
            slide *= Mathf.Exp(-dt * 11f);
            Root = Vector3.LerpUnclamped(from, to, t) + slide;
            Turn = g.R[who].Turn;
            var stance = kid.Stance;
            stance.Take(was.Now == now.Now && was.Holds > 0f == now.Holds > 0f ? Still.Between(was, now, t) : now);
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
    }
}
