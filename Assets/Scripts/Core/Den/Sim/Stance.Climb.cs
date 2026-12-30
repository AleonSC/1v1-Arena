using UnityEngine;

namespace Den.Sim
{
    /// <summary>Up the stairs to the attic, and down again: they're as steep as a ladder, so the hands come along, and it's backwards on the way down.</summary>
    public sealed partial class Stance
    {
        static Aim Climb(Guest g, float t)
        {
            if (g.Clock <= 0f) return Walk(t, g.Steps, g.Pace); // the hatch isn't open yet
            bool up = g.Now == Doing.Climbing;
            float clock = up ? g.Clock : Ladder.ClimbTime - g.Clock;
            Vector3 feet = Ladder.OnStairs(clock), low = Ladder.Rung(0);
            float rise = Ladder.Rung(1).y - low.y, slope = (Ladder.Rung(0).x - Ladder.Rung(1).x) / rise;
            const float Under = 0.27f; // their weight is that much lower than the step they put a foot on
            float gait = (feet.y + Under - low.y) / rise;

            // From the room into their own space: they face the wall on the left.
            Vector3 Local(Vector3 p) => new Vector3(p.z - feet.z, p.y - feet.y, feet.x - p.x);
            Vector3 Step(int n) => n < 0 ? new Vector3(-7.43f, 0f, feet.z) : n >= Ladder.Rungs ? new Vector3(-9.40f - 0.08f * (n - Ladder.Rungs), Floor.AtticUp, feet.z) : Ladder.Rung(n);
            // The stringer at some height, where a hand goes.
            Vector3 Side(int n) { float y = low.y + n * rise + 0.53f; return new Vector3(low.x - (y - low.y) * slope + 0.045f, y, feet.z); }
            Vector3 Moves(int side, bool hand, out float over)
            {
                float w = (gait + side) * 0.5f;
                int k = Mathf.FloorToInt(w), n = 2 * k - side;
                over = Q.Ease(0.5f, 1f, w - k);
                Vector3 p = Vector3.Lerp(hand ? Side(n) : Step(n), hand ? Side(n + 2) : Step(n + 2), over);
                float arc = Mathf.Sin(over * Mathf.PI);
                return Local(p) + (hand ? new Vector3(0f, 0.02f * arc, -0.05f * arc) : new Vector3(0f, 0.05f * arc, -0.06f * arc));
            }

            var a = Stand(t);
            float sway = Mathf.Sin(gait * Mathf.PI);
            a.Hips = new Vector3(0.018f * sway, 0.572f, 0.055f);
            a.HipsTurn = Q.Euler(12f, 6f * sway, 2f * sway); a.ChestTurn = Q.Euler(27f, -5f * sway, 0f); a.HeadTurn = Q.Euler(up ? -16f : 16f, 0f, 0f);
            Vector3 foot = Moves(0, false, out float over);
            a.FootL = foot + new Vector3(-0.088f, Frame.Ankle, -0.055f); a.FootTurnL = Q.Euler(14f * Mathf.Sin(over * Mathf.PI), -4f, 0f);
            foot = Moves(1, false, out over);
            a.FootR = foot + new Vector3(0.088f, Frame.Ankle, -0.055f); a.FootTurnR = Q.Euler(14f * Mathf.Sin(over * Mathf.PI), 4f, 0f);
            a.KneeL = new Vector3(-0.25f, 0.35f, 1f); a.KneeR = new Vector3(0.25f, 0.35f, 1f);

            // At the top there's nothing left to hold on to.
            var b = a;
            b.HandL = Moves(1, true, out _) + new Vector3(-0.275f, 0f, 0f); b.HandR = Moves(0, true, out _) + new Vector3(0.275f, 0f, 0f);
            b.HandTurnL = Palm(new Vector3(0.06f, 0.55f, 0.83f), new Vector3(0.25f, -0.83f, 0.50f), false); b.HandTurnR = Palm(new Vector3(-0.06f, 0.55f, 0.83f), new Vector3(-0.25f, -0.83f, 0.50f), true);
            b.ElbowL = new Vector3(-0.8f, -0.5f, -0.3f); b.ElbowR = new Vector3(0.8f, -0.5f, -0.3f);
            a = Aim.Swing(a, b, 1f - Q.Ease(1.85f, 2.35f, feet.y));
            a = Aim.Swing(Stand(t), a, Q.Ease(0f, Ladder.StepsOn, clock));
            return Aim.Swing(a, Stand(t), Q.Ease(Ladder.StepsOff, Ladder.ClimbTime - 0.05f, clock));
        }
    }
}
