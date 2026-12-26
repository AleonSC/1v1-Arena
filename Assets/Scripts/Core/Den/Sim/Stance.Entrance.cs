using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// What a body does in the entrances that can be picked for the face-off before a match (see Entrances.cs, which has when and where).
    /// All of them are written for red, and mirrored for blue.
    /// </summary>
    public sealed partial class Stance
    {
        /// <summary>How much higher a sole is on a skateboard.</summary>
        public const float Deck = 0.066f;

        static readonly Vector3 kneeL = new Vector3(-0.15f, 0f, 1f), kneeR = new Vector3(0.15f, 0f, 1f);

        /// <summary>An ankle, on a foot that's tipped by so many degrees and turned out by so many. Its toes, or its heel, are on the floor.</summary>
        static void Plant(ref Aim a, bool right, float x, float z, float pitch = 0f, float out_ = 11f, float up = 0f)
        {
            var at = new Vector3(x, Frame.Ankle + Tipped(pitch) + up, z);
            var turn = Q.Euler(pitch, right ? out_ : -out_, 0f);
            if (right) { a.FootR = at; a.FootTurnR = turn; } else { a.FootL = at; a.FootTurnL = turn; }
        }

        /// <summary>A hand, by where its wrist is, where the fingers point and which way the palm looks.</summary>
        static void Hand(ref Aim a, bool right, Vector3 at, Vector3 fingers, Vector3 palm, Vector3 elbow)
        {
            if (right) { a.HandR = at; a.HandTurnR = Palm(fingers, palm, true); a.ElbowR = elbow; }
            else { a.HandL = at; a.HandTurnL = Palm(fingers, palm, false); a.ElbowL = elbow; }
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>The hips, the chest and the head: where, and how they're turned (ahead, to the right, over to the left).</summary>
        static Aim Body(Vector3 hips, Vector3 hipsTurn, Vector3 chest, Vector3 head)
        {
            var a = Stand(0f);
            a.Hips = hips; a.HipsTurn = Q.Euler(hipsTurn.x, hipsTurn.y, hipsTurn.z); a.ChestTurn = Q.Euler(chest.x, chest.y, chest.z); a.HeadTurn = Q.Euler(head.x, head.y, head.z);
            a.KneeL = kneeL; a.KneeR = kneeR;
            return a;
        }

        /// <summary>Their own reflection.</summary>
        static Aim Mirror(in Aim a)
        {
            Vector3 X(Vector3 v) => new Vector3(-v.x, v.y, v.z);
            return new Aim
            {
                Hips = X(a.Hips), Pad = X(a.Pad), HandL = X(a.HandR), HandR = X(a.HandL), FootL = X(a.FootR), FootR = X(a.FootL), ElbowL = X(a.ElbowR), ElbowR = X(a.ElbowL), KneeL = X(a.KneeR), KneeR = X(a.KneeL),
                HipsTurn = Entrances.Mirror(a.HipsTurn), ChestTurn = Entrances.Mirror(a.ChestTurn), HeadTurn = Entrances.Mirror(a.HeadTurn), PadTurn = Entrances.Mirror(a.PadTurn),
                HandTurnL = Entrances.Mirror(a.HandTurnR), HandTurnR = Entrances.Mirror(a.HandTurnL), FootTurnL = Entrances.Mirror(a.FootTurnR), FootTurnR = Entrances.Mirror(a.FootTurnL),
            };
        }

        /// <summary>One side's entrance. clock: seconds since they came on. eyes: which way the camera is from their head, in their own space.</summary>
        public void Take(Entrance e, int side, float clock, Vector3 eyes)
        {
            PadShown = false;
            Angry = true;
            Mouth = Mouth.Grit;
            Eyes = 0.94f;
            if (side == 1) eyes.x = -eyes.x;
            // An arm that goes past its own shoulder would swap its elbow to the other side from one frame to the next. This takes it round.
            Vector3 left = Vector3.zero, right = Vector3.zero;
            for (int i = -4; i <= 4; i++)
            {
                var near = Enters(e, clock + i * 0.018f, out _);
                float weight = 5f - Mathf.Abs(i);
                left += Bend(near, -1f, near.HandL, near.ElbowL) * weight; right += Bend(near, 1f, near.HandR, near.ElbowR) * weight;
            }
            var a = Enters(e, clock, out float looks);
            a.ElbowL = left; a.ElbowR = right;
            float yaw = Mathf.Clamp(Mathf.Atan2(eyes.x, eyes.z) * Mathf.Rad2Deg, -60f, 60f), pitch = Mathf.Clamp(-Mathf.Atan2(eyes.y, new Vector2(eyes.x, eyes.z).magnitude) * Mathf.Rad2Deg, -25f, 30f);
            a.HeadTurn = Q.Mix(a.HeadTurn, Q.Axis(yaw, 0f, 1f, 0f) * Q.Axis(pitch * 0.7f + 3f, 1f, 0f, 0f) * a.HeadTurn, looks);
            Solve(side == 0 ? a : Mirror(a));
        }

        /// <summary>looks: how much they look at the camera, rather than where the stance has them look.</summary>
        Aim Enters(Entrance e, float t, out float looks)
        {
            switch (e)
            {
                case Entrance.Landing: return Landing(t, out looks);
                case Entrance.Moonwalk: return Moonwalk(t, out looks);
                case Entrance.Kickflip: return Kickflip(t, out looks);
                case Entrance.PowerUp: return PowerUp(t, out looks);
                case Entrance.Ninja: return Ninja(t, out looks);
                default: return Encore(t, out looks);
            }
        }

        /// <summary>Which way an elbow is, seen along the line from the shoulder to the hand.</summary>
        static Vector3 Bend(in Aim a, float side, Vector3 hand, Vector3 elbow)
        {
            Vector3 way = (hand - a.Hips - a.HipsTurn * V(0f, Frame.Waist, 0f) - a.ChestTurn * V(Frame.ShoulderOut * side, Frame.Shoulder, 0f)).normalized;
            return (elbow - way * Vector3.Dot(elbow, way)).normalized;
        }

        /// <summary>Fists on the hips and a chest like a barrel.</summary>
        static Aim Hero()
        {
            var a = Body(V(0f, 0.578f, 0f), V(-5f, 0f, 0f), V(-9f, 0f, 0f), V(-6f, 0f, 0f));
            Plant(ref a, false, -0.165f, -0.02f, 0f, 16f); Plant(ref a, true, 0.165f, 0.03f, 0f, 16f);
            OnHip(ref a, false); OnHip(ref a, true);
            return a;
        }

        // ---- out of the sky

        static readonly Reel landing = new Reel(Landed());

        static (float, Aim)[] Landed()
        {
            const float hit = Entrances.Hit, up = Entrances.GetUp;
            var fall = Body(V(0f, 0.60f, 0f), V(12f, 0f, 0f), V(16f, 0f, 0f), V(24f, 0f, 0f));
            Plant(ref fall, false, -0.10f, -0.16f, 46f, 4f, 0.10f); Plant(ref fall, true, 0.10f, 0.12f, 30f, 4f, 0.22f);
            Hand(ref fall, false, V(-0.43f, 0.98f, -0.08f), V(-0.8f, 0.5f, -0.3f), V(0f, -1f, 0.2f), V(-0.4f, -1f, -0.4f)); Hand(ref fall, true, V(0.42f, 1.04f, 0.02f), V(0.8f, 0.6f, -0.1f), V(0f, -1f, 0.2f), V(0.4f, -1f, -0.4f));

            var reach = Body(V(0f, 0.56f, 0f), V(18f, 0f, 0f), V(34f, 6f, -8f), V(30f, 0f, 0f));
            Plant(ref reach, false, -0.13f, -0.20f, 40f, 4f, 0.05f); Plant(ref reach, true, 0.19f, 0.14f, 6f, 20f, 0.06f); reach.KneeR = V(0.8f, 0f, 1f);
            Hand(ref reach, false, V(-0.40f, 0.98f, -0.20f), V(-0.6f, 0.6f, -0.5f), V(0f, -1f, 0f), V(-0.4f, -0.6f, -0.8f)); Hand(ref reach, true, V(0.09f, 0.54f, 0.32f), V(0f, -1f, 0.2f), V(-0.3f, 0f, -1f), V(0.5f, 0.3f, -0.8f));

            // One knee and one fist on the ground, the other arm up behind them.
            Aim Crouch(float low, float bend, float head, float back)
            {
                var c = Body(V(0f, 0.262f - low, -0.06f), V(28f, 0f, -3f), V(bend, 9f, -24f), V(head, -8f, 4f));
                Plant(ref c, false, -0.115f, -0.33f, 62f, 6f); Plant(ref c, true, 0.245f, 0.110f, 0f, 38f);
                c.KneeL = V(-0.60f, -0.12f, 1f); c.KneeR = V(1f, 0.3f, 0.7f); // the arm goes down on the inside of it
                Hand(ref c, true, V(0.090f, 0.100f, 0.200f), V(-0.15f, -1f, 0.05f), V(-0.2f, 0f, -1f), V(0f, 0.4f, -1f));
                Hand(ref c, false, V(-0.415f, 0.600f + back, -0.235f), V(-0.65f, 0.45f, -0.6f), V(0f, -0.6f, -0.8f), V(-0.5f, 0.8f, -0.4f));
                return c;
            }

            var rise = Body(V(0f, 0.44f, 0f), V(18f, 0f, 0f), V(22f, 4f, -3f), V(4f, 0f, 0f));
            Plant(ref rise, false, -0.150f, -0.17f, 30f, 12f); Plant(ref rise, true, 0.160f, 0.07f, 0f, 18f);
            Hand(ref rise, false, V(-0.31f, 0.50f, -0.02f), V(-0.2f, -1f, 0.2f), V(1f, 0f, 0f), V(-1f, 0.2f, -0.6f)); Hand(ref rise, true, V(0.17f, 0.50f, 0.32f), V(-0.1f, -0.7f, 0.6f), V(-1f, 0f, 0f), V(1f, 0.3f, -0.5f));

            var tall = Hero(); tall.Hips.y += 0.004f; tall.ChestTurn = Q.Euler(-13f, 0f, 0f);
            return new[]
            {
                (0f, fall), (hit - 0.14f, fall), (hit - 0.045f, reach), (hit + 0.03f, Crouch(0.018f, 70f, 58f, 0.10f)), (hit + 0.20f, Crouch(0.004f, 61f, 52f, 0.02f)), (hit + 0.55f, Crouch(0f, 60f, 48f, 0f)),
                (up - 0.30f, Crouch(0f, 60f, 46f, 0f)), (up, Crouch(-0.004f, 57f, 6f, -0.02f)), (up + 0.30f, rise), (up + 0.62f, tall), (up + 0.85f, Hero()),
            };
        }

        Aim Landing(float t, out float looks)
        {
            var a = landing.At(t);
            float still = Q.Ease(Entrances.GetUp + 0.5f, Entrances.GetUp + 0.9f, t), breath = Mathf.Sin(t * 4.2f);
            a.ChestTurn = a.ChestTurn * Q.Euler(breath * (1f + 0.6f * still), 0f, 0f);
            if (t < Entrances.Hit) // the wind has hold of them
            {
                float shiver = Mathf.Sin(t * 61f) * 0.007f;
                a.HandL += V(shiver, -shiver, shiver); a.HandR += V(-shiver, shiver, -shiver); a.FootL.x += shiver; a.FootR.x -= shiver;
            }
            float over = (t - Entrances.GetUp - 0.15f) / 0.08f;
            a.HandR += V(-0.055f, 0.02f, 0.085f) * Mathf.Exp(-over * over); // round the front of the knee
            looks = 0.85f * Q.Ease(Entrances.GetUp - 0.25f, Entrances.GetUp + 0.05f, t);
            if (t > Entrances.GetUp + 0.42f) Mouth = Mouth.Grin;
            return a;
        }

        // ---- backwards

        static readonly Reel spins = new Reel(Spun());

        static (float, Aim)[] Spun()
        {
            const float spin = Entrances.Spin, toes = Entrances.Toes;
            // Tight, so that it goes round fast: on one foot, the other behind that knee.
            var wind = Body(V(0f, 0.545f, 0f), V(6f, -14f, 0f), V(8f, -26f, 0f), V(6f, -10f, 0f));
            Plant(ref wind, false, -0.10f, 0.04f, 0f, 6f); Plant(ref wind, true, 0.12f, -0.12f, 34f, 14f);
            Hand(ref wind, false, V(-0.36f, 0.78f, 0.12f), V(-0.9f, 0f, 0.3f), V(0f, -1f, 0f), V(-0.5f, -1f, -0.3f)); Hand(ref wind, true, V(0.33f, 0.70f, -0.10f), V(0.8f, -0.4f, -0.4f), V(0f, -1f, 0f), V(0.5f, -0.6f, -1f));
            var tight = Body(V(-0.030f, 0.592f, 0f), V(0f, 6f, 0f), V(2f, 10f, 0f), V(2f, 0f, 0f));
            Plant(ref tight, false, -0.040f, 0.005f, 30f, 2f); tight.FootR = V(0.055f, 0.265f, -0.120f); tight.FootTurnR = Q.Euler(52f, 10f, 0f); tight.KneeR = V(0.35f, 0f, 1f);
            Hand(ref tight, false, V(0.045f, 0.745f, 0.160f), V(0.85f, 0.35f, 0.1f), V(0f, 0f, -1f), V(-1f, -0.5f, 0.2f)); Hand(ref tight, true, V(-0.045f, 0.822f, 0.234f), V(-0.85f, 0.4f, 0.1f), V(0f, 0f, -1f), V(1f, -0.4f, 0.2f));

            // Up on both toes, the knees together and in front, a hand to the hat.
            Aim Tip(float low, float away)
            {
                var c = Body(V(0.006f, 0.560f - low, -0.030f), V(-13f, 12f, 0f), V(-5f, 6f, 5f), V(9f, 0f, 3f));
                Plant(ref c, false, -0.050f, -0.020f, 52f, 4f); Plant(ref c, true, 0.055f, 0.035f, 52f, 6f);
                c.KneeL = V(0.10f, 0f, 1f); c.KneeR = V(-0.02f, 0f, 1f);
                Brim(ref c, 0f);
                Hand(ref c, false, V(-0.400f - away, 0.690f, 0.050f), V(-0.75f, -0.50f, 0.3f), V(0.1f, -0.7f, -0.7f), V(-0.3f, -0.4f, -1f));
                return c;
            }
            // Down on flat feet, one knee out, and a finger at whoever is next.
            var end = Body(V(0.030f, 0.556f, 0f), V(2f, 14f, -5f), V(-3f, 10f, 4f), V(8f, 0f, 4f));
            Plant(ref end, false, -0.150f, 0.030f, 34f, 20f); Plant(ref end, true, 0.120f, -0.030f, 0f, 14f);
            end.KneeL = V(-0.55f, 0f, 1f);
            Brim(ref end, 1f);
            Hand(ref end, false, V(-0.330f, 0.880f, 0.250f), V(-0.62f, 0.10f, 0.78f), V(0.1f, -1f, 0f), V(-0.6f, -0.9f, -0.2f));
            return new[] { (spin - 0.12f, wind), (spin + 0.10f, tight), (toes - 0.16f, tight), (toes, Tip(0f, 0f)), (toes + 0.10f, Tip(0.012f, 0.012f)), (toes + 0.34f, Tip(0f, 0f)), (toes + 0.56f, end), (toes + 0.80f, end) };
        }

        /// <summary>The right hand at the brim of a hat, whether or not they have one. down: 0 to 1, how far they pull it.</summary>
        static void Brim(ref Aim a, float down)
        {
            Vector3 neck = a.Hips + a.HipsTurn * V(0f, Frame.Waist, 0f) + a.ChestTurn * V(0f, Frame.Neck, 0f);
            Hand(ref a, true, neck + V(0.180f, 0.205f - 0.02f * down, 0.130f), V(-0.62f, 0.45f, 0.45f), V(-0.45f, -0.2f, -0.9f), V(1f, -0.35f, 0.15f));
        }

        Aim Moonwalk(float t, out float looks)
        {
            const float spin = Entrances.Spin;
            float beat = Entrances.OnBeat(t), sway = Mathf.Sin(t / Entrances.Beat * Mathf.PI);
            // One foot is up on its toes and stays where it is, while the other slides back, flat. Then they swap.
            float gone = Entrances.Glided(t) / (4f * Slide), p = gone - Mathf.Floor(gone);
            var a = Body(V(0f, 0.548f - 0.010f * Mathf.Cos(p * 4f * Mathf.PI), -0.01f), V(7f, 6f * Mathf.Cos(p * 2f * Mathf.PI), 0f), V(13f + 3f * beat, -8f * Mathf.Cos(p * 2f * Mathf.PI), 0f), V(8f + 6f * beat, 0f, 0f));
            Glide(ref a, false, p); Glide(ref a, true, p + 0.5f);
            Brim(ref a, 0.6f);
            Hand(ref a, false, V(-0.250f, 0.640f + 0.02f * sway, 0.03f + 0.15f * Mathf.Cos(p * 2f * Mathf.PI)), V(-0.15f, -1f, 0.25f), V(1f, 0f, -0.2f), V(-0.4f, 0f, -1f));
            float winds = Q.Ease(spin - 0.20f, spin + 0.02f, t);
            a = Aim.Mix(a, spins.At(t), winds);
            a.HandR += V(0.10f, 0.03f, 0.17f) * Mathf.Sin(winds * Mathf.PI); // from the hat round the shoulder, not through it
            float posed = Q.Ease(Entrances.Toes + 0.5f, Entrances.Toes + 0.7f, t);
            a.HeadTurn = a.HeadTurn * Q.Euler(6f * beat * posed, 0f, 0f); a.Hips.y -= 0.008f * beat * posed;
            looks = 0.40f * (1f - Q.Ease(spin - 0.3f, spin, t)) + 0.85f * Q.Ease(Entrances.Toes - 0.12f, Entrances.Toes + 0.06f, t);
            Angry = t > Entrances.Toes + 0.5f;
            Mouth = Mouth.Grin;
            if (t > spin && t < Entrances.Toes) Eyes = 0.5f;
            return a;
        }

        /// <summary>How far a foot is ahead, or behind, at the end of each slide.</summary>
        const float Slide = 0.150f;

        /// <summary>One foot of a moonwalk. p: 0 to 1, first the half in which it stands on its toes.</summary>
        static void Glide(ref Aim a, bool right, float p)
        {
            p -= Mathf.Floor(p);
            float z = p < 0.5f ? Mathf.Lerp(-Slide, Slide, p * 2f) : Mathf.Lerp(Slide, -Slide, p * 2f - 1f);
            float tip = p < 0.5f ? 1f - Q.Ease(0.40f, 0.5f, p) : Q.Ease(0.90f, 1f, p); // the heel comes down just before it slides, and goes up at the back
            Plant(ref a, right, right ? 0.075f : -0.075f, z, 54f * tip, 4f);
            if (right) a.KneeR = V(0.1f, 0f, 1f); else a.KneeL = V(-0.1f, 0f, 1f);
        }

        // ---- on wheels

        static readonly Reel rides = new Reel(Ridden());

        static (float, Aim)[] Ridden()
        {
            const float pop = Entrances.Pop, land = Entrances.Land, grab = Entrances.Catch;
            // Sideways on the board, which goes to their left.
            Aim Ride(float low, float lean, float arms)
            {
                var c = Body(V(0.010f, 0.560f - low, -0.030f), V(14f, -14f, lean), V(24f, -22f, lean * 1.5f), V(6f, -52f, 0f));
                Plant(ref c, false, -0.135f, 0.010f, 0f, 18f, Deck); Plant(ref c, true, 0.145f, 0f, 0f, 4f, Deck);
                c.KneeL = V(-0.30f, 0f, 1f); c.KneeR = V(0.25f, 0f, 1f);
                Hand(ref c, false, V(-0.390f, 0.760f - low + arms, 0.120f), V(-0.85f, -0.05f, 0.3f), V(0.1f, -1f, 0f), V(-0.4f, -0.8f, -0.5f)); Hand(ref c, true, V(0.390f, 0.760f - low + arms, 0.020f), V(0.85f, 0.10f, -0.1f), V(0f, -1f, 0f), V(0.4f, -0.8f, -0.6f));
                return c;
            }
            // Knees up to the chest while the board turns over.
            Aim Air(float tuck, float arms)
            {
                var c = Body(V(0f, 0.545f, -0.010f), V(18f, -10f, 0f), V(26f, -16f, -3f), V(26f, -20f, 0f));
                Plant(ref c, false, -0.150f, 0.050f, -8f, 14f, Deck + tuck); Plant(ref c, true, 0.155f, 0.010f, 14f, 6f, Deck + tuck * 0.92f);
                c.KneeL = V(-0.45f, 0.3f, 1f); c.KneeR = V(0.45f, 0.3f, 1f);
                Hand(ref c, false, V(-0.420f, 0.860f + arms, 0.060f), V(-0.8f, 0.5f, 0.1f), V(0f, -0.8f, 0.4f), V(-0.4f, -1f, -0.4f)); Hand(ref c, true, V(0.420f, 0.880f + arms, 0f), V(0.8f, 0.5f, 0f), V(0f, -0.8f, 0.4f), V(0.4f, -1f, -0.4f));
                return c;
            }
            // It slides to a stop, across.
            var skid = Body(V(0.030f, 0.430f, -0.060f), V(16f, 0f, -8f), V(18f, 10f, -10f), V(4f, 0f, 4f));
            Plant(ref skid, false, -0.140f, 0.010f, 0f, 14f, Deck); Plant(ref skid, true, 0.150f, 0f, 0f, 8f, Deck);
            skid.KneeL = V(-0.40f, 0.1f, 1f); skid.KneeR = V(0.35f, 0.1f, 1f);
            Hand(ref skid, false, V(-0.400f, 0.700f, 0.140f), V(-0.8f, 0.3f, 0.4f), V(0f, -1f, 0.2f), V(-0.4f, -1f, -0.4f)); Hand(ref skid, true, V(0.370f, 0.470f, -0.150f), V(0.7f, -0.5f, -0.5f), V(0f, -1f, 0.2f), V(0.7f, 0f, -1f));
            // One foot off, the other stamps on the tail.
            var stamp = Body(V(-0.040f, 0.560f, -0.020f), V(6f, 6f, 3f), V(12f, 10f, -5f), V(20f, 22f, 0f));
            Plant(ref stamp, false, -0.170f, -0.030f, 0f, 14f); stamp.FootR = V(0.190f, 0.150f, 0.040f); stamp.FootTurnR = Q.Euler(14f, 12f, 0f);
            Hand(ref stamp, false, V(-0.370f, 0.560f, 0.080f), V(-0.5f, -0.3f, 0.6f), V(0.3f, -0.4f, 0.9f), V(-0.8f, -0.2f, -1f)); Hand(ref stamp, true, V(0.345f, 0.560f, 0.160f), V(0.3f, -0.7f, 0.6f), V(-0.2f, -0.6f, -0.6f), V(0.8f, -0.2f, -1f));
            // And there it is, in their hand.
            Aim Cool(float nod)
            {
                var c = Body(V(-0.030f, 0.578f, 0f), V(-3f, 4f, 3f), V(-5f, 6f, -4f), V(-4f + nod, 0f, 5f));
                Plant(ref c, false, -0.140f, -0.010f, 0f, 16f); Plant(ref c, true, 0.150f, 0.050f, 0f, 20f);
                OnHip(ref c, true);
                Hand(ref c, false, V(-0.350f, 0.655f, 0.060f), V(-0.22f, 0.95f, 0.10f), V(0f, 0f, 1f), V(-1f, -0.7f, -0.5f));
                return c;
            }
            return new[]
            {
                (0f, Ride(0.085f, 4f, 0f)), (0.34f, Ride(0.060f, -3f, 0.03f)), (pop - 0.10f, Ride(0.185f, 0f, -0.10f)), (pop + 0.02f, Ride(-0.010f, 0f, 0.14f)), (pop + 0.16f, Air(0.140f, 0.08f)), (pop + 0.32f, Air(0.120f, 0.10f)),
                (land - 0.05f, Ride(0.020f, 0f, 0.14f)), (land + 0.08f, Ride(0.200f, -2f, -0.10f)), (land + 0.22f, skid), (land + 0.32f, skid), (grab - 0.15f, stamp), (grab, Cool(0f)), (grab + 0.22f, Cool(9f)), (grab + 0.40f, Cool(0f)), (grab + 0.70f, Cool(0f)),
            };
        }

        Aim Kickflip(float t, out float looks)
        {
            var a = rides.At(t);
            float rattle = Mathf.Sin(t * 83f) * 0.0025f * (t < Entrances.Pop || t > Entrances.Land && t < 1.62f ? 1f : 0f);
            a.Hips.y += rattle; a.HandL.y -= rattle * 2f; a.HandR.y += rattle * 2f;
            a.ChestTurn = a.ChestTurn * Q.Euler(Mathf.Sin(t * 3.3f) * 1.4f, 0f, Mathf.Sin(t * 5.1f) * 1.2f);
            looks = 0.35f * Q.Ease(0f, 0.3f, t) * (1f - Q.Ease(Entrances.Pop - 0.1f, Entrances.Pop, t)) + 0.9f * Q.Ease(Entrances.Catch - 0.08f, Entrances.Catch + 0.12f, t);
            Angry = t > Entrances.Catch + 0.1f;
            Mouth = t > Entrances.Pop && t < Entrances.Land ? Mouth.Oh : Mouth.Grin;
            return a;
        }

        // ---- building up

        static readonly Reel powers = new Reel(Powered());

        static (float, Aim)[] Powered()
        {
            const float burst = Entrances.Burst;
            var stand = Body(V(0f, 0.580f, 0f), V(2f, 0f, 0f), V(4f, 0f, 0f), V(14f, 0f, 0f));
            Plant(ref stand, false, -0.110f, 0f); Plant(ref stand, true, 0.110f, 0f);
            // Knees wide, fists at the sides, and pulling.
            Aim Charge(float low, float bend, float head, float wide)
            {
                var c = Body(V(0f, 0.500f - low, -0.030f), V(12f, 0f, 0f), V(bend, 0f, 0f), V(head, 0f, 0f));
                Plant(ref c, false, -0.230f, 0f, 0f, 24f); Plant(ref c, true, 0.230f, 0f, 0f, 24f);
                c.KneeL = V(-0.55f, 0f, 1f); c.KneeR = V(0.55f, 0f, 1f);
                Hand(ref c, false, V(-0.270f - wide, 0.600f - low, 0.110f), V(0.05f, 0.25f, 1f), V(0.35f, 1f, 0f), V(-0.75f, -0.35f, -1f)); Hand(ref c, true, V(0.270f + wide, 0.600f - low, 0.110f), V(-0.05f, 0.25f, 1f), V(-0.35f, 1f, 0f), V(0.75f, -0.35f, -1f));
                return c;
            }
            // Everything in, right before it goes.
            var fold = Body(V(0f, 0.395f, -0.030f), V(20f, 0f, 0f), V(38f, 0f, 0f), V(44f, 0f, 0f));
            Plant(ref fold, false, -0.230f, 0f, 0f, 24f); Plant(ref fold, true, 0.230f, 0f, 0f, 24f); fold.KneeL = V(-0.55f, 0f, 1f); fold.KneeR = V(0.55f, 0f, 1f);
            Hand(ref fold, false, V(0.030f, 0.604f, 0.310f), V(0.75f, 0.60f, 0.1f), V(0f, 0.2f, -1f), V(-1f, -0.4f, 0.1f)); Hand(ref fold, true, V(-0.020f, 0.525f, 0.415f), V(-0.75f, 0.60f, 0.1f), V(0f, 0.2f, -1f), V(1f, -0.4f, 0.1f));
            // Out with it: arms and chest open, off the ground.
            Aim Out(float far, float head, float dangle)
            {
                var c = Body(V(0f, 0.590f, 0f), V(-10f, 0f, 0f), V(-19f, 0f, 0f), V(head, 0f, 0f));
                Plant(ref c, false, -0.150f, -0.030f, 26f * dangle, 14f, 0.02f * dangle); Plant(ref c, true, 0.140f, 0.050f, 34f * dangle, 14f, 0.05f * dangle);
                Hand(ref c, false, V(-0.410f - far, 0.690f, 0.010f), V(-0.55f, -0.75f, 0.25f), V(0.4f, 0.1f, 0.9f), V(-0.5f, 0f, -1f)); Hand(ref c, true, V(0.410f + far, 0.690f, 0.010f), V(0.55f, -0.75f, 0.25f), V(-0.4f, 0.1f, 0.9f), V(0.5f, 0f, -1f));
                return c;
            }
            // Down again, one fist up: who's first?
            var ready = Body(V(0f, 0.545f, -0.010f), V(8f, 14f, 0f), V(9f, 20f, 0f), V(6f, 0f, 0f));
            Plant(ref ready, false, -0.160f, 0.090f, 0f, 8f); Plant(ref ready, true, 0.160f, -0.100f, 0f, 30f); ready.KneeL = V(-0.3f, 0f, 1f); ready.KneeR = V(0.4f, 0f, 1f);
            Hand(ref ready, false, V(-0.150f, 0.880f, 0.300f), V(0.05f, 0.95f, 0.25f), V(0.55f, 0.1f, -0.8f), V(-0.8f, -1f, 0f)); Hand(ref ready, true, V(0.280f, 0.660f, 0.020f), V(-0.05f, 0.15f, 1f), V(-0.5f, 0.9f, 0f), V(0.6f, -0.3f, -1f));
            return new[]
            {
                (0f, stand), (0.12f, stand), (0.42f, Charge(0f, 14f, 10f, 0f)), (0.95f, Charge(0.030f, 19f, 8f, 0.02f)), (burst - 0.22f, Charge(0.055f, 23f, 14f, 0.03f)), (burst - 0.05f, fold), (burst + 0.09f, Out(0.02f, -30f, 1f)), (burst + 0.32f, Out(0f, -16f, 1f)),
                (2.06f, Out(-0.02f, -6f, 0.9f)), (2.36f, ready), (2.7f, ready),
            };
        }

        Aim PowerUp(float t, out float looks)
        {
            const float burst = Entrances.Burst;
            var a = powers.At(t);
            // The closer it gets, the harder they shake.
            float k = Q.Ease(0.3f, burst, t) * (t < burst ? 1f : 0f) + 0.35f * Mathf.Exp(-Mathf.Abs(t - burst - 0.1f) * 5f) * (t < burst ? 0f : 1f), one = Mathf.Sin(t * 71f) * k, two = Mathf.Sin(t * 57f + 1f) * k;
            a.Hips += V(one, two, 0f) * 0.0035f; a.HandL += V(two, one, two) * 0.0055f; a.HandR += V(one, two, one) * 0.0055f;
            a.ChestTurn = a.ChestTurn * Q.Euler(one * 0.7f, two * 0.7f, 0f); a.HeadTurn = a.HeadTurn * Q.Euler(two * 1.1f, 0f, one * 1.1f);
            float hangs = Q.Ease(burst + 0.2f, burst + 0.4f, t) * (1f - Q.Ease(2f, 2.2f, t));
            a.FootL.z += 0.018f * Mathf.Sin(t * 6f) * hangs; a.FootR.z -= 0.018f * Mathf.Sin(t * 6f) * hangs;
            looks = 0.5f * Q.Ease(0.3f, 0.6f, t) * (1f - Q.Ease(burst - 0.25f, burst - 0.1f, t)) + 0.9f * Q.Ease(burst + 0.35f, burst + 0.6f, t);
            Mouth = t > burst - 0.02f && t < burst + 0.62f ? Mouth.Oh : Mouth.Grit;
            Eyes = Mathf.Lerp(0.94f, 0.55f, Q.Ease(0.9f, burst - 0.1f, t) * (t < burst ? 1f : 0f));
            return a;
        }

        // ---- not there, and then they are

        static readonly Reel sneaks = new Reel(Sneaked());

        static (float, Aim)[] Sneaked()
        {
            const float gone = Entrances.Gone, back = Entrances.Back, down = Entrances.Down;
            // Hands together in front of the face, two fingers up: three signs, one after another.
            Aim Sign(float turn, float high, float low)
            {
                var c = Body(V(0f, 0.545f - low, -0.010f), V(5f, 0f, 0f), V(8f, turn * 0.15f, 0f), V(8f, 0f, 0f));
                Plant(ref c, false, -0.150f, 0.060f, 0f, 14f); Plant(ref c, true, 0.150f, -0.060f, 0f, 24f); c.KneeL = V(-0.3f, 0f, 1f); c.KneeR = V(0.3f, 0f, 1f);
                Vector3 up = Q.Axis(turn, 0f, 0f, 1f) * V(0f, 1f, 0f), at = V(0f, 0.835f + high, 0.255f);
                Hand(ref c, false, at + V(-0.028f, 0f, 0f) - up * 0.045f, up + V(0.10f, 0f, 0f), V(1f, 0f, -0.1f), V(-1f, -0.4f, -0.1f)); Hand(ref c, true, at + V(0.028f, 0f, 0f) - up * 0.030f, up + V(-0.10f, 0f, 0f), V(-1f, 0f, -0.1f), V(1f, -0.4f, -0.1f));
                return c;
            }
            // A ball that turns over in the air.
            var ball = Body(V(0f, 0.550f, 0f), V(34f, 0f, 0f), V(62f, 0f, 0f), V(70f, 0f, 0f));
            ball.FootL = V(-0.095f, 0.330f, 0.110f); ball.FootR = V(0.095f, 0.345f, 0.130f); ball.FootTurnL = Q.Euler(48f, -4f, 0f); ball.FootTurnR = Q.Euler(48f, 4f, 0f); ball.KneeL = V(-0.2f, 0.6f, 1f); ball.KneeR = V(0.2f, 0.6f, 1f);
            Hand(ref ball, false, V(-0.165f, 0.460f, 0.265f), V(0.35f, -0.9f, 0.1f), V(0.6f, 0f, -0.8f), V(-1f, 0f, 0.2f)); Hand(ref ball, true, V(0.165f, 0.470f, 0.275f), V(-0.35f, -0.9f, 0.1f), V(-0.6f, 0f, -0.8f), V(1f, 0f, 0.2f));
            // Low and wide, one arm out behind like a wing, the other hand in front of the face.
            Aim Low(float low, float wing)
            {
                var c = Body(V(-0.045f, 0.345f - low, -0.020f), V(14f, 16f, 0f), V(20f, 24f, -6f), V(4f, 0f, -4f));
                Plant(ref c, false, -0.200f, 0.130f, 0f, 22f); Plant(ref c, true, 0.330f, -0.120f, 0f, 46f);
                c.KneeL = V(-0.55f, 0.4f, 1f); c.KneeR = V(0.8f, 0.4f, 0.9f);
                Hand(ref c, false, V(-0.030f, 0.665f - low, 0.330f), V(0.10f, 1f, 0.05f), V(0.9f, 0f, -0.4f), V(-1f, -0.8f, 0.1f)); Hand(ref c, true, V(0.440f, 0.700f - low + wing, -0.190f), V(0.75f, 0.45f, -0.45f), V(0f, -0.9f, -0.3f), V(0.3f, 0.8f, -0.6f));
                return c;
            }
            return new[]
            {
                (0f, Sign(0f, 0f, 0.030f)), (0.44f, Sign(0f, 0f, 0f)), (0.55f, Sign(34f, 0.012f, 0f)), (0.64f, Sign(34f, 0.012f, 0f)), (0.73f, Sign(-34f, 0.012f, 0f)), (0.82f, Sign(-34f, 0.012f, 0f)), (0.91f, Sign(0f, 0.030f, 0.006f)), (gone + 0.02f, Sign(0f, 0.030f, 0.010f)),
                (back - 0.04f, ball), (down - 0.13f, ball), (down, Low(0f, 0.10f)), (down + 0.09f, Low(0.055f, 0.03f)), (down + 0.32f, Low(0f, 0f)), (2.6f, Low(-0.006f, 0.02f)),
            };
        }

        Aim Ninja(float t, out float looks)
        {
            var a = sneaks.At(t);
            a.ChestTurn = a.ChestTurn * Q.Euler(Mathf.Sin(t * 3.7f) * 1.2f, 0f, 0f);
            looks = 0.8f * (t < Entrances.Gone ? 1f : Q.Ease(Entrances.Down, Entrances.Down + 0.2f, t));
            Mouth = t > Entrances.Down + 0.35f ? Mouth.Grin : Mouth.Grit;
            // They narrow their eyes at you.
            Eyes = Mathf.Lerp(0.80f, 0.42f, Q.Ease(Entrances.Down + 0.25f, Entrances.Down + 0.5f, t));
            return a;
        }

        // ---- loud

        static readonly Reel rocks = new Reel(Rocked());

        static (float, Aim)[] Rocked()
        {
            const float up = Entrances.Risen, chord = Entrances.Chord;
            // On both knees, leaning back.
            Aim Knees(float back, float high)
            {
                var c = Body(V(0f, 0.330f + high, -0.030f), V(-back * 0.6f, 0f, 0f), V(-back, 0f, 0f), V(-back * 1.1f, 0f, 0f));
                c.FootL = V(-0.150f, 0.092f, -0.215f); c.FootR = V(0.150f, 0.092f, -0.215f); c.FootTurnL = Q.Euler(76f, -8f, 0f); c.FootTurnR = Q.Euler(76f, 8f, 0f);
                c.KneeL = V(-0.55f, -1f, 0.6f); c.KneeR = V(0.55f, -1f, 0.6f);
                return c;
            }
            var step = Body(V(0f, 0.430f, 0f), V(10f, 0f, 0f), V(14f, 0f, 0f), V(4f, 0f, 0f));
            Plant(ref step, false, -0.150f, 0.150f, 0f, 12f); Plant(ref step, true, 0.150f, -0.200f, 46f, 10f); step.KneeL = V(-0.25f, 0.3f, 1f); step.KneeR = V(0.25f, 0f, 1f);
            Aim Wide(float low, float lean, float head)
            {
                var c = Body(V(0f, 0.535f - low, 0f), V(lean * 0.5f, 8f, 0f), V(lean, 12f, 0f), V(head, 0f, 0f));
                Plant(ref c, false, -0.215f, 0.070f, 0f, 20f); Plant(ref c, true, 0.215f, -0.040f, 0f, 26f); c.KneeL = V(-0.45f, 0f, 1f); c.KneeR = V(0.45f, 0f, 1f);
                return c;
            }
            return new[]
            {
                (0f, Knees(30f, 0f)), (0.50f, Knees(34f, 0f)), (0.78f, Knees(8f, 0.02f)), (0.95f, step), (up, Wide(0f, 4f, 0f)), (chord - 0.15f, Wide(-0.015f, -10f, -16f)), (chord + 0.04f, Wide(0.060f, 16f, 26f)), (chord + 0.26f, Wide(0.010f, 2f, 2f)),
                (chord + 0.64f, Wide(0.010f, 2f, 2f)), (chord + 0.92f, Wide(-0.010f, -13f, -14f)), (chord + 1.23f, Wide(-0.006f, -11f, -11f)),
            };
        }

        /// <summary>The guitar, in front of their belly, its neck up to the left.</summary>
        static void Guitar(in Aim a, out Vector3 at, out Quaternion turn)
        {
            turn = a.ChestTurn * Q.Look(V(-0.86f, 0.46f, 0.10f), V(0f, 0.10f, 1f));
            at = a.Hips + a.HipsTurn * V(0f, Frame.Waist, 0f) + a.ChestTurn * V(-0.035f, 0.055f, 0.178f);
        }

        public static void Guitar(float t, out Vector3 at, out Quaternion turn) { var a = Rock(t); Guitar(a, out at, out turn); }

        static Aim Rock(float t)
        {
            const float chord = Entrances.Chord;
            var a = rocks.At(t);
            // Their hair does half of the work.
            float bang = Entrances.OnBeat(t - chord) * Q.Ease(chord + 0.25f, chord + 0.4f, t) * (1f - Q.Ease(chord + 0.66f, chord + 0.9f, t));
            a.HeadTurn = a.HeadTurn * Q.Euler(26f * bang, 0f, 0f); a.ChestTurn = a.ChestTurn * Q.Euler(5f * bang, 0f, 0f); a.Hips.y -= 0.014f * bang;
            return a;
        }

        Aim Encore(float t, out float looks)
        {
            const float up = Entrances.Risen, chord = Entrances.Chord;
            var a = Rock(t);
            Guitar(a, out Vector3 at, out Quaternion turn);
            Vector3 neck = turn * V(0f, 0f, 1f), strings = turn * V(0f, 1f, 0f), low = turn * V(1f, 0f, 0f);
            // The left hand goes up and down the neck.
            float fret = 0.205f + 0.030f * Mathf.Sin(t * 6.1f) + 0.045f * Q.Ease(chord - 0.1f, chord, t);
            Hand(ref a, false, at + neck * fret - strings * 0.030f + low * 0.050f, strings - low * 0.9f, strings * 0.4f - low + neck * 0.1f, V(-0.5f, -1f, 0f));
            // The right one strums, except when it goes all the way round first, or up in the air at the end.
            float strum = Mathf.Sin(t * 27f) * (1f - Q.Ease(0.6f, 0.8f, t)) + Mathf.Sin((t - chord) * 2f * Mathf.PI / (Entrances.Beat * 0.5f)) * 0.8f * Q.Ease(chord + 0.2f, chord + 0.3f, t);
            Vector3 pick = at - neck * 0.120f + strings * 0.052f + low * (0.045f * strum - 0.030f);
            var strums = a;
            Hand(ref strums, true, pick - neck * 0.045f, neck * 0.85f + low * 0.35f - strings * 0.15f, -strings + low * 0.2f, V(1f, -0.1f, -0.35f));
            Vector3 waist = a.Hips + a.HipsTurn * V(0f, Frame.Waist, 0f), shoulder = waist + a.ChestTurn * V(Frame.ShoulderOut, Frame.Shoulder, 0f);
            float round = Q.Ease(up + 0.02f, chord, t) * 360f - 35f, r = round * Mathf.Deg2Rad; // from the strings back, up, over and down on them again
            Vector3 way = V(0.62f, -Mathf.Cos(r), -Mathf.Sin(r)).normalized;
            var windmill = a;
            Hand(ref windmill, true, shoulder + way * 0.345f, way, V(-0.8f, 0.2f, 0.3f), V(1f, -0.2f, -0.4f));
            var horns = a;
            Hand(ref horns, true, shoulder + V(0.150f, 0.315f, 0.050f), V(0.10f, 1f, 0.05f), V(-0.2f, 0.1f, 1f), V(1f, -0.4f, -0.2f));
            a = Aim.Mix(strums, windmill, Q.Ease(up - 0.06f, up + 0.08f, t) * (1f - Q.Ease(chord - 0.05f, chord, t)));
            a = Aim.Mix(a, horns, Q.Ease(chord + 0.66f, chord + 0.88f, t));
            looks = 0.55f * Q.Ease(0.1f, 0.4f, t) * (1f - Q.Ease(chord - 0.25f, chord - 0.1f, t)) + 0.6f * Q.Ease(chord + 0.2f, chord + 0.4f, t);
            Mouth = t < 0.6f || t > chord - 0.05f && t < chord + 0.4f || t > chord + 0.7f ? Mouth.Oh : Mouth.Grin;
            return a;
        }
    }
}
