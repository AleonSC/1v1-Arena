using UnityEngine;

namespace Den.Sim
{
    /// <summary>At the pool table: upright with the cue next to them, or bent over it to shoot.</summary>
    public sealed partial class Stance
    {
        /// <summary>How far they've bent down for their shot, 0 to 1.</summary>
        public float Aims;
        /// <summary>Where the cue lies for that shot, in their own space: its tip, which way it points, and how far back it's drawn.</summary>
        public Vector3 CueTip, CueWay = Vector3.forward;
        public float CueBack;
        /// <summary>Where it is right now: the same, once they've bent all the way.</summary>
        public Vector3 HeldTip, HeldWay = Vector3.up;

        /// <summary>How far down the cue the right hand is while it stands on the floor.</summary>
        const float Upright = 0.60f;

        /// <summary>from: how they stand or walk.</summary>
        Aim AtCue(in Aim from, float t)
        {
            float k = Q.Ease(Aims), sway = 0.004f * Mathf.Sin(t * 1.3f);
            // Next to them, its butt on the floor by their right foot.
            var a = from;
            Vector3 butt = new Vector3(0.275f, 0.012f, 0.115f), up = new Vector3(-0.05f + sway, 1f, 0.07f).normalized, tip = butt + up * PoolTable.CueLong;
            Vector3 grip = tip - up * Upright;
            a.HandTurnR = Palm(new Vector3(-0.35f, 0.10f, 0.95f), new Vector3(-0.95f, 0f, -0.30f), true);
            a.HandR = Wrist(grip + new Vector3(0.012f, 0f, 0f), a.HandTurnR, true); a.ElbowR = new Vector3(0.75f, -0.8f, -0.4f);
            HeldTip = tip; HeldWay = up;
            if (k <= 0f) return a;

            // Bent over the rail: the left hand flat on the cloth with the cue over it, the right one on its butt, and the chin low.
            var b = Stand(t);
            Vector3 way = CueWay, rest = CueTip + way * CueBack; // where the tip would be if it weren't drawn back
            float body = Vector3.Dot(rest - new Vector3(0f, rest.y, 0f), way);
            // The further away the ball is, the further they lie over the table.
            Vector3 mid = rest - way * 0.42f;
            float lies = Q.Ease(0.80f, 1.35f, Mathf.Max(body, new Vector2(mid.x, mid.z).magnitude + 0.42f));
            b.Hips = new Vector3(-0.03f, 0.545f + 0.035f * lies, -0.10f + 0.14f * lies); b.HipsTurn = Q.Euler(24f + 26f * lies, 0f, 0f); b.ChestTurn = Q.Euler(47f + 27f * lies, 10f, 0f);
            b.FootL = new Vector3(-0.11f, Frame.Ankle, 0.075f); b.FootR = new Vector3(0.13f, Frame.Ankle, -0.17f); b.FootTurnR = Q.Euler(0f, 28f, 0f); b.FootTurnL = Q.Euler(0f, -2f, 0f);
            Vector3 waist = b.Hips + b.HipsTurn * new Vector3(0f, Frame.Waist, 0f), left = waist + b.ChestTurn * new Vector3(-Frame.ShoulderOut, Frame.Shoulder, 0f), right = waist + b.ChestTurn * new Vector3(Frame.ShoulderOut, Frame.Shoulder, 0f);
            // Each hand takes hold where it can reach, the left one ahead of the other.
            float Down(Vector3 shoulder) => Vector3.Dot(rest - shoulder, way);
            float bridge = Mathf.Clamp(Down(left) - 0.30f, 0.15f, 0.90f), butt_ = Mathf.Clamp(Mathf.Max(body + 0.10f - 0.30f * lies, Down(right) - 0.12f), bridge + 0.32f, PoolTable.CueLong - 0.10f);
            Vector3 under = rest - way * bridge, hold = CueTip - way * butt_, flat = new Vector3(way.x, 0f, way.z).normalized, across = new Vector3(flat.z, 0f, -flat.x);
            b.HandTurnL = Palm(flat + across * 0.25f + Vector3.down * 0.12f, Vector3.down, false);
            b.HandL = under - (flat + across * 0.25f).normalized * 0.062f + Vector3.up * 0.004f; b.ElbowL = new Vector3(-0.9f, -0.35f, -0.2f);
            b.HandTurnR = Palm(new Vector3(-0.10f, -1f, 0.12f), new Vector3(-1f, 0f, 0f), true);
            b.HandR = Wrist(hold, b.HandTurnR, true); b.ElbowR = new Vector3(0.45f, 0.95f, -0.75f);
            float Long(Vector3 from_, Vector3 to) => Mathf.Lerp(1f, Mathf.Clamp((to - from_).magnitude / ((Frame.Arm + Frame.Fore) * 0.985f), 1f, 1.9f), k);
            LongL = Long(left, b.HandL); LongR = Long(right, b.HandR);
            HeldWay = Vector3.Lerp(up, way, k).normalized; HeldTip = Vector3.Lerp(tip, CueTip, k);
            var mix = Aim.Mix(a, b, k);
            // On the way down the cue stays in their right hand.
            float at = Mathf.Lerp(Upright, butt_, k);
            mix.HandR = Wrist(HeldTip - HeldWay * at, mix.HandTurnR, true);
            return mix;
        }
    }
}
