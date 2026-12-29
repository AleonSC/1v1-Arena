using UnityEngine;

namespace Den.Sim
{
    public enum Yell : byte { None, Attack, Counter, Defend, Flee, Beast }

    /// <summary>What a player does up on their ledge in Ripcord.</summary>
    public struct Blader
    {
        /// <summary>What they shouted last, and how many seconds ago.</summary>
        public Yell Yell;
        public float Since;
        /// <summary>Seconds since they pulled the cord; less than 0: they haven't. Before that, 0 to 1: how far they have it drawn.</summary>
        public float Pulled, Draws;
        /// <summary>1: arms up. -1: it went badly.</summary>
        public float Mood;
        /// <summary>Up close, cut into the picture: they hold it, and an arm comes right at whoever looks.</summary>
        public bool Close;
        /// <summary>The other way round, left for right: so that the arm is on the side that is seen.</summary>
        public bool Mirrored;
        /// <summary>What they look at, from their head, in their own space. Zero: straight on.</summary>
        public Vector3 Eyes;
    }

    public sealed partial class Stance
    {
        /// <summary>How far open a mouth is that is open, 1 as ever.</summary>
        public float Loud = 1f;

        /// <summary>A body by the way its bones point: arms seen from the chest, legs from the floor. First the left, upper and lower, then the right.</summary>
        struct Figure
        {
            public Vector3 Hips, Head; // Head: round, down, and to the side, in degrees
            public float Lean, Yaw, Tilt;
            public Vector3 ArmL, ForeL, ArmR, ForeR, ThighL, ShinL, ThighR, ShinR;
        }

        static readonly Figure
            ready = new Figure
            {
                Hips = V(0f, 0.52f, 0f), Lean = 8f, Yaw = -14f, Head = V(0f, 4f, 0f), ArmL = V(-0.42f, -0.88f, 0.1f), ForeL = V(0.1f, -0.55f, 0.8f), ArmR = V(0.42f, -0.88f, 0.1f), ForeR = V(-0.1f, -0.40f, 0.9f),
                ThighL = V(-0.28f, -0.90f, 0.30f), ShinL = V(-0.05f, -1f, -0.1f), ThighR = V(0.28f, -0.92f, -0.18f), ShinR = V(0.08f, -0.90f, -0.36f),
            },
            holds = new Figure // the launcher in the left hand, the cord in the right
            {
                Hips = V(0f, 0.50f, 0f), Lean = 10f, Yaw = 26f, Head = V(-4f, 6f, 0f), ArmL = V(-0.30f, -0.10f, 0.92f), ForeL = V(0.12f, 0.08f, 0.98f), ArmR = V(0.55f, -0.45f, 0.45f), ForeR = V(-0.65f, 0.35f, 0.72f),
                ThighL = V(-0.34f, -0.82f, 0.48f), ShinL = V(-0.06f, -1f, -0.12f), ThighR = V(0.34f, -0.86f, -0.36f), ShinR = V(0.12f, -0.82f, -0.54f),
            },
            pulled = new Figure
            {
                Hips = V(0f, 0.49f, 0.04f), Lean = 16f, Yaw = 48f, Head = V(0f, 2f, 0f), ArmL = V(-0.62f, 0.02f, 0.78f), ForeL = V(-0.52f, 0.05f, 0.85f), ArmR = V(0.80f, 0.10f, -0.58f), ForeR = V(0.45f, 0.25f, -0.86f),
                ThighL = V(-0.30f, -0.80f, 0.62f), ShinL = V(-0.05f, -1f, -0.12f), ThighR = V(0.30f, -0.86f, -0.42f), ShinR = V(0.12f, -0.72f, -0.70f),
            };

        /// <summary>What goes with each shout, up on the ledge.</summary>
        static readonly Figure[] yells =
        {
            new Figure // attack: an arm thrown out ahead
            {
                Hips = V(0f, 0.50f, 0.05f), Lean = 22f, Yaw = -30f, Head = V(4f, 2f, 0f), ArmL = V(-0.55f, -0.75f, -0.5f), ForeL = V(0.1f, 0.35f, 0.9f), ArmR = V(0.55f, 0.28f, 0.85f), ForeR = V(0.42f, 0.20f, 0.95f),
                ThighL = V(-0.30f, -0.80f, 0.62f), ShinL = V(-0.05f, -1f, -0.12f), ThighR = V(0.30f, -0.86f, -0.42f), ShinR = V(0.12f, -0.72f, -0.70f),
            },
            new Figure // counterattack: swept round
            {
                Hips = V(0f, 0.49f, 0f), Lean = 8f, Yaw = 38f, Tilt = -6f, Head = V(8f, 4f, -4f), ArmL = V(-1f, 0.06f, 0.30f), ForeL = V(-0.55f, 0.10f, 0.85f), ArmR = V(0.5f, -0.55f, 0.10f), ForeR = V(-0.45f, 0.15f, 0.85f),
                ThighL = V(-0.42f, -0.80f, 0.42f), ShinL = V(-0.12f, -1f, -0.10f), ThighR = V(0.45f, -0.84f, -0.24f), ShinR = V(0.18f, -0.90f, -0.36f),
            },
            new Figure // defend: arms crossed in front
            {
                Hips = V(0f, 0.46f, -0.02f), Lean = 4f, Head = V(0f, 6f, 0f), ArmL = V(-0.35f, -0.12f, 0.93f), ForeL = V(0.72f, 0.62f, 0.32f), ArmR = V(0.35f, -0.12f, 0.93f), ForeR = V(-0.72f, 0.62f, 0.32f),
                ThighL = V(-0.45f, -0.80f, 0.42f), ShinL = V(-0.1f, -1f, -0.15f), ThighR = V(0.45f, -0.80f, 0.42f), ShinR = V(0.1f, -1f, -0.15f),
            },
            new Figure // flee: waving it back
            {
                Hips = V(0f, 0.51f, -0.04f), Lean = -8f, Yaw = 24f, Head = V(-10f, 0f, 6f), ArmL = V(-0.8f, 0.35f, 0.35f), ForeL = V(-0.75f, 0.6f, 0.25f), ArmR = V(0.72f, -0.62f, 0.25f), ForeR = V(0.30f, 0.10f, 0.9f),
                ThighL = V(-0.38f, -0.84f, 0.38f), ShinL = V(-0.08f, -1f, -0.1f), ThighR = V(0.35f, -0.90f, -0.22f), ShinR = V(0.10f, -0.86f, -0.46f),
            },
            new Figure // a beast: a fist up at the sky
            {
                Hips = V(0f, 0.53f, 0.02f), Lean = -6f, Yaw = -18f, Tilt = 4f, Head = V(0f, -12f, 0f), ArmL = V(-0.62f, -0.70f, -0.1f), ForeL = V(-0.15f, 0.25f, 0.9f), ArmR = V(0.42f, 0.88f, 0.22f), ForeR = V(0.16f, 0.98f, 0.10f),
                ThighL = V(-0.36f, -0.84f, 0.40f), ShinL = V(-0.08f, -1f, -0.1f), ThighR = V(0.38f, -0.88f, -0.24f), ShinR = V(0.12f, -0.88f, -0.42f),
            },
        };

        /// <summary>The same up close.</summary>
        static readonly Figure[] close = Near();
        static Figure[] Near()
        {
            Figure On(int legs, float lean, float yaw, float tilt, Vector3 head, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                var f = yells[legs];
                f.Hips = V(0f, 0.52f, 0f); f.Lean = lean; f.Yaw = yaw; f.Tilt = tilt; f.Head = head; f.ArmL = a; f.ForeL = b; f.ArmR = c; f.ForeR = d;
                return f;
            }
            return new[]
            {
                On(0, 14f, -30f, 5f, V(2f, 0f, 4f), V(-0.62f, -0.10f, 0.80f), V(-0.55f, 0.05f, 0.85f), V(0.72f, -0.62f, -0.10f), V(-0.10f, 0.62f, 0.75f)),
                On(1, 10f, 24f, -4f, V(2f, 2f, -5f), V(-0.72f, -0.62f, -0.05f), V(0.10f, 0.70f, 0.70f), V(0.80f, 0.16f, 0.58f), V(0.72f, 0.20f, 0.66f)),
                On(2, 8f, 0f, 0f, V(0f, 4f, 0f), V(-0.42f, -0.30f, 0.86f), V(0.70f, 0.52f, 0.46f), V(0.42f, -0.30f, 0.86f), V(-0.70f, 0.52f, 0.46f)),
                On(3, -4f, 26f, -5f, V(-4f, 2f, 6f), V(-0.80f, 0.45f, 0.30f), V(-0.35f, 0.85f, 0.35f), V(0.88f, -0.10f, 0.40f), V(0.75f, 0.18f, 0.62f)),
                On(4, 4f, -26f, 4f, V(0f, -6f, 3f), V(-0.66f, 0.42f, 0.62f), V(-0.50f, 0.62f, 0.60f), V(0.72f, -0.62f, -0.10f), V(-0.10f, 0.62f, 0.75f)),
            };
        }

        /// <summary>From how bones point to where hands and feet are.</summary>
        static Aim Posed(in Figure f)
        {
            var a = new Aim { HipsTurn = Q.Euler(f.Lean * 0.4f, f.Yaw * 0.4f, f.Tilt * 0.4f), ChestTurn = Q.Euler(f.Lean, f.Yaw, f.Tilt), HeadTurn = Q.Euler(f.Head.y, f.Head.x, f.Head.z), PadTurn = Quaternion.identity };
            // Whichever foot is lower stands on the floor.
            Vector3 legL = a.HipsTurn * V(-Frame.HipOut, -Frame.HipDown, 0f) + f.ThighL.normalized * Frame.Thigh + f.ShinL.normalized * Frame.Shin, legR = a.HipsTurn * V(Frame.HipOut, -Frame.HipDown, 0f) + f.ThighR.normalized * Frame.Thigh + f.ShinR.normalized * Frame.Shin;
            a.Hips = V(f.Hips.x, Frame.Ankle - Mathf.Min(legL.y, legR.y), f.Hips.z);
            a.FootL = a.Hips + legL; a.FootR = a.Hips + legR;
            a.KneeL = V(-0.25f, 0f, 1f); a.KneeR = V(0.25f, 0f, 1f);
            a.FootTurnL = Q.Euler(35f * Mathf.Clamp01((a.FootL.y - 0.10f) * 6f), -14f, 0f); a.FootTurnR = Q.Euler(35f * Mathf.Clamp01((a.FootR.y - 0.10f) * 6f), 14f, 0f);
            void Arm(float side, Vector3 upper, Vector3 fore, out Vector3 hand, out Vector3 elbow, out Quaternion turn, in Aim to)
            {
                Vector3 from = to.Hips + to.HipsTurn * V(0f, Frame.Waist, 0f) + to.ChestTurn * V(side * Frame.ShoulderOut, Frame.Shoulder, 0f), u = to.ChestTurn * upper.normalized, d = to.ChestTurn * fore.normalized, joint = from + u * Frame.Arm;
                hand = joint + d * Frame.Fore;
                elbow = joint - (from + hand) * 0.5f;
                Vector3 front = d - u * Vector3.Dot(d, u);
                if (front.sqrMagnitude < 0.02f) { front = to.ChestTurn * V(0f, 0.3f, 1f); elbow = front * -1f; }
                turn = Q.Look(front - d * Vector3.Dot(front, d), d * -1f);
            }
            Arm(-1f, f.ArmL, f.ForeL, out a.HandL, out a.ElbowL, out a.HandTurnL, a); Arm(1f, f.ArmR, f.ForeR, out a.HandR, out a.ElbowR, out a.HandTurnR, a);
            return a;
        }

        /// <summary>How long an arm stays out after a shout, and until they stand as before.</summary>
        const float YellHolds = 1.35f, YellEnds = 1.85f;

        public void Take(float t, in Blader b)
        {
            PadShown = false;
            Angry = true;
            Eyes = 1f;
            Loud = 1f;
            Mouth = Mouth.Grit;
            var still = ready;
            still.Hips.y += 0.004f * Mathf.Sin(t * 5.2f);
            still.Lean += 1.5f * Mathf.Sin(t * 1.9f);
            var a = Posed(still);
            if (b.Draws > 0f && b.Pulled < 0f)
            {
                var h = holds;
                h.ForeR = Vector3.Lerp(h.ForeR, V(-0.35f, 0.30f, 0.60f), b.Draws); h.Yaw += 8f * b.Draws; h.Lean += 0.8f * b.Draws * Mathf.Sin(t * 37f);
                a = Aim.Swing(a, Posed(h), Q.Ease(b.Draws * 4f));
            }
            else if (b.Pulled >= 0f && b.Pulled < 1.6f)
            {
                a = Aim.Swing(Aim.Swing(a, Posed(holds), 1f - Q.Ease(0f, 0.10f, b.Pulled)), Posed(pulled), Q.Ease(0f, 0.12f, b.Pulled) * (1f - Q.Ease(1.0f, 1.6f, b.Pulled)));
                if (b.Pulled < 0.8f) { Mouth = Mouth.Oh; Loud = 1.5f; }
            }
            if (b.Yell != Yell.None && (b.Close || b.Since < YellEnds))
            {
                var f = (b.Close ? close : yells)[(int)b.Yell - 1];
                // First back a little, then out with it, a little too far; and it trembles as long as they shout.
                float far = b.Close ? 1f : Q.Ease(0.05f, 0.20f, b.Since) * (1f - Q.Ease(YellHolds, YellEnds, b.Since)), over = Mathf.Exp(-b.Since * 7f) * Mathf.Sin(b.Since * 26f), shake = Mathf.Clamp01(1.2f - b.Since) * Mathf.Sin(t * 47f);
                f.Lean += 5f * over + 0.5f * shake; f.Yaw += 6f * over; f.Head.y -= 3f * over; f.Tilt += 0.4f * shake;
                a = b.Close ? Posed(f) : Aim.Swing(a, Posed(f), far);
                bool shouts = b.Close || b.Since < 1.15f;
                if (shouts && far > 0.3f) { Mouth = Mouth.Oh; Loud = 1.7f + 0.10f * Mathf.Sin(t * 31f); }
            }
            if (b.Mirrored) a = Mirror(a);
            if (b.Eyes.sqrMagnitude > 1e-4f)
            {
                float yaw = Mathf.Clamp(Mathf.Atan2(b.Eyes.x, b.Eyes.z) * Mathf.Rad2Deg, -65f, 65f), pitch = Mathf.Clamp(-Mathf.Atan2(b.Eyes.y, new Vector2(b.Eyes.x, b.Eyes.z).magnitude) * Mathf.Rad2Deg, -25f, 34f);
                a.HeadTurn = Q.Axis(yaw, 0f, 1f, 0f) * Q.Axis(pitch * 0.8f, 1f, 0f, 0f) * a.HeadTurn;
            }
            if (b.Mood > 0f) { a = Cheer(a, t, Q.Ease(b.Mood)); Mouth = Mouth.Grin; Angry = false; Loud = 1f; }
            else if (b.Mood < 0f) { a = Sulk(a, t, Q.Ease(-b.Mood)); Mouth = Mouth.Oh; Angry = false; Loud = 1f; }
            float blink = Mathf.Repeat(t, 3.7f);
            if (blink < 0.12f && !b.Close) Eyes = Mathf.Abs(blink - 0.06f) / 0.06f;
            Solve(a);
        }
    }
}
