using UnityEngine;

namespace Den.Sim
{
    /// <summary>What somebody has with them for as long as their entrance takes.</summary>
    public enum Prop { None, Board, Guitar }

    /// <summary>One frame of an entrance: where everything is, and what the shaders need to know (DenActs.cginc has the same numbers).</summary>
    public struct Act
    {
        /// <summary>They're to be seen. Only a ninja isn't always.</summary>
        public bool Here;
        public Vector3 At;
        public Quaternion Turn;
        /// <summary>Where what they have with them is, next to their own feet. Its z is along it. Its y is away from the wheels, or where the strings are.</summary>
        public Prop Prop;
        public Vector3 PropAt;
        public Quaternion PropTurn;
        /// <summary>The camera.</summary>
        public Vector3 Eye, Look;
        public float Fov, Roll;
        /// <summary>How hard it all shakes, and a flash over everything, 0 to 1.</summary>
        public float Shake, Flash;
        /// <summary>Four numbers that mean something else for every entrance.</summary>
        public Vector4 Cue;
        /// <summary>The light in front, and the ones behind on either side.</summary>
        public Vector3 Key, Left, Right;
        /// <summary>How much wind there is, for capes. 1 is what there always is.</summary>
        public float Wind;
    }

    /// <summary>
    /// The entrances to pick from for the face-off before a match: how long each takes, who's where in it, and what the camera does. The
    /// bodies are in Stance.Entrance.cs, what's around them in DenActs.cginc. Everything is written for red, who stands on the left of the
    /// picture with their name next to them. Blue's is the same in a mirror.
    /// </summary>
    public static class Entrances
    {
        public const int Count = 7;

        // ---- when things happen, in seconds

        /// <summary>The landing: when they hit the ground, and when they get up.</summary>
        public const float Hit = 0.50f, GetUp = 1.40f;
        /// <summary>The moonwalk: the spin, and up on their toes.</summary>
        public const float Spin = 1.34f, Toes = 1.92f;
        /// <summary>The kickflip: off the ground, on it again, and the board jumps into their hand.</summary>
        public const float Pop = 0.78f, Land = 1.28f, Catch = 1.86f;
        /// <summary>Powering up: when it bursts out of them.</summary>
        public const float Burst = 1.46f;
        /// <summary>The ninja: there, gone again, back in the air, and down.</summary>
        public const float Puff = 0.24f, Gone = 1.10f, Back = 1.24f, Down = 1.62f;
        /// <summary>The rock star: on their feet, and the big chord.</summary>
        public const float Risen = 1.12f, Chord = 1.52f;
        /// <summary>How long a beat is, for those with music.</summary>
        public const float Beat = 0.46f;

        /// <summary>How long it takes.</summary>
        public static float Long(Entrance e)
        {
            switch (e)
            {
                case Entrance.Landing: return 2.55f;
                case Entrance.Moonwalk: return 2.80f;
                case Entrance.Kickflip: return 2.60f;
                case Entrance.PowerUp: return 2.70f;
                case Entrance.Ninja: return 2.60f;
                case Entrance.Encore: return 2.75f;
                default: return FaceOff.Blue - FaceOff.Red;
            }
        }

        /// <summary>When their name comes in.</summary>
        public static float Named(Entrance e)
        {
            switch (e)
            {
                case Entrance.Landing: return Hit + 0.10f;
                case Entrance.Moonwalk: return 0.55f;
                case Entrance.Kickflip: return Land + 0.05f;
                case Entrance.PowerUp: return Burst + 0.05f;
                case Entrance.Ninja: return Down + 0.02f;
                case Entrance.Encore: return Chord;
                default: return 0f;
            }
        }

        /// <summary>What to say about it in the wardrobe.</summary>
        public static string About(Entrance e)
        {
            switch (e)
            {
                case Entrance.Landing: return "Out of the sky, one fist first";
                case Entrance.Moonwalk: return "Backwards, a spin, up on the toes";
                case Entrance.Kickflip: return "Rolls in, flips it, catches it";
                case Entrance.PowerUp: return "It has been building up for a while";
                case Entrance.Ninja: return "Here. Gone. Behind you.";
                case Entrance.Encore: return "On their knees, then the big chord";
                default: return "Straight to the point, never the same twice";
            }
        }

        // ---- who's where. Seconds, and then x, y, z in metres and which way they face in degrees: 180 is at the camera

        static readonly Track
            falls = new Track(4, -0.1f, 0f, 6.4f, 0f, 160f, 0.12f, 0f, 3.9f, 0f, 160f, Hit, 0f, 0f, 0f, 158f, GetUp, 0f, 0f, 0f, 158f, 2.0f, 0f, 0f, 0f, 156f),
            glides = new Track(4, -0.2f, -1.72f, 0f, 0.10f, -90f, 0f, -1.42f, 0f, 0.10f, -90f, 1.16f, -0.06f, 0f, 0.02f, -90f, Spin, 0f, 0f, 0f, -100f, Spin + 0.12f, 0f, 0f, 0f, -190f, Toes - 0.10f, 0f, 0f, 0f, -520f, Toes + 0.02f, 0f, 0f, 0f, -562f, 2.6f, 0f, 0f, 0f, -564f),
            rolls = new Track(4, -0.3f, -3.2f, 0f, 0.05f, 180f, 0f, -2.55f, 0f, 0.05f, 180f, Pop, -0.86f, 0f, 0.02f, 180f, Land, 0.10f, 0f, 0f, 180f, 1.62f, 0.02f, 0f, 0f, 118f, Catch, 0f, 0f, 0f, 132f, 2.2f, 0f, 0f, 0f, 156f),
            slides = new Track(4, -0.3f, -3.0f, 0f, 0.5f, 128f, 0f, -2.05f, 0f, 0.34f, 130f, 0.72f, -0.05f, 0f, 0.02f, 152f, 0.95f, 0f, 0f, 0f, 156f, 2.4f, 0f, 0f, 0f, 156f);

        /// <summary>How many metres they've gone in the moonwalk.</summary>
        public static float Glided(float t) => glides.At(t) + 1.72f;

        /// <summary>How high a jump is, `t` of the way through it.</summary>
        static float Arc(float t) { t = Mathf.Clamp01(t); return 4f * t * (1f - t); }
        /// <summary>What's left of something that began at `at` and fades: 1 there, 0 before.</summary>
        static float Fades(float t, float at, float time) => t < at ? 0f : Mathf.Exp((at - t) / time);

        static void Place(Entrance e, float t, ref Act a)
        {
            float yaw = 156f;
            switch (e)
            {
                case Entrance.Landing: a.At = falls.Spot(t); yaw = falls.At(t, 3); break;
                case Entrance.Moonwalk: a.At = glides.Spot(t); yaw = glides.At(t, 3); break;
                case Entrance.Kickflip:
                    a.At = rolls.Spot(t); yaw = rolls.At(t, 3);
                    a.At.y = 0.36f * Arc((t - Pop) / (Land - Pop));
                    break;
                case Entrance.PowerUp:
                    // Off the ground for as long as it lasts.
                    a.At = new Vector3(0f, (0.15f + 0.016f * Mathf.Sin(t * 5f)) * Q.Ease(Burst - 0.02f, Burst + 0.22f, t) * (1f - Q.Ease(2.12f, 2.36f, t)), 0f);
                    yaw = 162f;
                    break;
                case Entrance.Ninja:
                    if (t < (Gone + Back) * 0.5f) { a.At = new Vector3(-0.42f, 0f, 1.15f); yaw = 150f; }
                    else
                    {
                        // Out of the smoke, over their own head, and down.
                        float k = Mathf.Clamp01((t - Back + 0.06f) / (Down - Back + 0.06f)), over = -360f * (1f - Mathf.Pow(1f - k, 1.5f));
                        a.At = new Vector3(-0.10f * (1f - k), 0.44f * (1f - k) + 0.40f * Arc(k * 0.86f + 0.14f) * (1f - Q.Ease(0.9f, 1f, k)), 0.10f * (1f - k));
                        yaw = Mathf.Lerp(150f, 142f, k);
                        if (k < 1f)
                        {
                            Quaternion straight = Q.Axis(yaw, 0f, 1f, 0f), tumbled = straight * Q.Axis(over, 1f, 0f, 0f);
                            Vector3 middle = new Vector3(0f, 0.55f, 0f); // they turn round this
                            a.At += straight * middle - tumbled * middle;
                            a.Turn = tumbled;
                            return;
                        }
                    }
                    break;
                case Entrance.Encore: a.At = slides.Spot(t); yaw = slides.At(t, 3); break;
            }
            a.Turn = Q.Axis(yaw, 0f, 1f, 0f);
        }

        // ---- the camera. Seconds; where it is; what it looks at; half of what's to be seen from side to side a metre ahead; its roll

        static readonly Track
            fallsCam = new Track(8, -0.1f, 0.62f, 0.30f, -2.30f, 0.40f, 0.90f, 0f, 0.74f, 9f, 0.30f, 0.62f, 0.30f, -2.16f, 0.42f, 0.98f, 0f, 0.72f, 8f, 0.43f, 0.56f, 0.32f, -1.96f, 0.46f, 1.00f, 0f, 0.70f, 6f, Hit + 0.03f, 0.50f, 0.34f, -1.62f, 0.52f, 0.54f, 0f, 0.64f, 4f,
                1.2f, 0.34f, 0.32f, -1.56f, 0.44f, 0.64f, 0f, 0.62f, 3f, 1.85f, 0.36f, 0.50f, -1.64f, 0.56f, 0.94f, 0f, 0.61f, 5f, 2.6f, 0.30f, 0.54f, -1.57f, 0.55f, 0.96f, 0f, 0.61f, 6f),
            glidesCam = new Track(8, -0.1f, 0.10f, 0.72f, -2.50f, 0.02f, 0.76f, 0f, 0.62f, -3f, 0.9f, 0.34f, 0.62f, -2.20f, 0.44f, 0.76f, 0f, 0.62f, 0f, Spin + 0.1f, 0.42f, 0.56f, -1.95f, 0.54f, 0.80f, 0f, 0.62f, 3f,
                Toes, 0.40f, 0.42f, -1.78f, 0.56f, 0.90f, 0f, 0.61f, 5f, 2.8f, 0.30f, 0.48f, -1.62f, 0.55f, 0.95f, 0f, 0.61f, 5f),
            rollsCam = new Track(8, -0.1f, -1.70f, 0.34f, -1.95f, -1.75f, 0.62f, 0f, 0.66f, -4f, 0.4f, -0.90f, 0.32f, -1.98f, -1.00f, 0.62f, 0f, 0.67f, -4f, Pop - 0.04f, -0.28f, 0.26f, -2.02f, -0.30f, 0.68f, 0f, 0.70f, -1f, Pop + 0.24f, 0.10f, 0.24f, -2.06f, 0.16f, 1.00f, 0f, 0.76f, 4f,
                Land + 0.1f, 0.40f, 0.34f, -1.98f, 0.52f, 0.71f, 0f, 0.70f, 6f, Catch - 0.1f, 0.42f, 0.46f, -1.92f, 0.60f, 0.78f, 0f, 0.65f, 5f, 2.6f, 0.32f, 0.56f, -1.66f, 0.57f, 0.93f, 0f, 0.62f, 5f),
            powerCam = new Track(8, -0.1f, 0.40f, 0.46f, -1.98f, 0.50f, 0.80f, 0f, 0.63f, 2f, 0.4f, 0.42f, 0.34f, -1.92f, 0.52f, 0.77f, 0f, 0.63f, 3f, Burst - 0.06f, 0.36f, 0.28f, -1.54f, 0.46f, 0.89f, 0f, 0.61f, 5f,
                Burst + 0.14f, 0.46f, 0.30f, -2.06f, 0.62f, 1.02f, 0f, 0.68f, 7f, 2.7f, 0.34f, 0.44f, -1.64f, 0.56f, 0.98f, 0f, 0.61f, 5f),
            ninjaCam = new Track(8, -0.1f, 0.36f, 0.52f, -1.95f, 0.10f, 0.78f, 1f, 0.62f, -2f, 0.95f, 0.30f, 0.52f, -1.62f, 0.06f, 0.80f, 1f, 0.60f, -3f, Back, 0.46f, 0.42f, -1.92f, 0.48f, 1.04f, 0f, 0.64f, 3f,
                Down, 0.50f, 0.32f, -1.72f, 0.58f, 0.70f, 0f, 0.62f, 6f, 2.6f, 0.36f, 0.40f, -1.52f, 0.54f, 0.81f, 0f, 0.61f, 6f),
            slidesCam = new Track(8, -0.1f, -0.50f, 0.26f, -2.20f, -0.90f, 0.52f, 0f, 0.66f, -5f, 0.5f, 0.24f, 0.24f, -1.90f, 0.20f, 0.54f, 0f, 0.64f, 0f, 0.85f, 0.44f, 0.26f, -1.80f, 0.54f, 0.70f, 0f, 0.63f, 4f,
                Risen + 0.1f, 0.44f, 0.36f, -1.86f, 0.58f, 0.90f, 0f, 0.62f, 5f, Chord, 0.40f, 0.42f, -1.90f, 0.60f, 0.92f, 0f, 0.62f, 5f, 2.75f, 0.30f, 0.52f, -1.66f, 0.56f, 0.94f, 0f, 0.60f, 5f);

        static void Shoot(Entrance e, float t, float aspect, float tall, ref Act a)
        {
            Track cam;
            switch (e)
            {
                case Entrance.Landing: cam = fallsCam; break;
                case Entrance.Moonwalk: cam = glidesCam; break;
                case Entrance.Kickflip: cam = rollsCam; break;
                case Entrance.PowerUp: cam = powerCam; break;
                case Entrance.Ninja: cam = ninjaCam; break;
                default: cam = slidesCam; break;
            }
            // Back, and up, for a tall hat. Whoever's still falling is followed down.
            a.Eye = cam.Spot(t) - new Vector3(0f, 0f, tall * 0.95f);
            a.Look = cam.Spot(t, 3) + new Vector3(0f, tall * 0.42f + (e == Entrance.Landing ? a.At.y * 0.94f : 0f), 0f);
            a.Fov = Mathf.Clamp(2f * Mathf.Atan(cam.At(t, 6) / Mathf.Clamp(aspect, 0.5f, 1.85f)) * Mathf.Rad2Deg, 24f, 74f);
            a.Roll = cam.At(t, 7);
        }

        // ---- what the shaders need, and the light

        /// <summary>How much of a beat there is just now: hard at first, and all but gone before the next one comes up.</summary>
        public static float OnBeat(float t)
        {
            const float rise = 0.16f;
            float k = Mathf.Repeat(t, Beat) / Beat;
            return k < 1f - rise ? Mathf.Exp(-k * 3.4f) : Mathf.Lerp(Mathf.Exp((rise - 1f) * 3.4f), 1f, Q.Ease(1f - rise, 1f, k));
        }

        static void Light(Entrance e, int side, float t, ref Act a)
        {
            Vector3 own = side == 0 ? new Vector3(2.60f, 0.09f, 0.04f) : new Vector3(0.06f, 0.46f, 2.60f), other = side == 0 ? new Vector3(1.10f, 0.29f, 0.056f) : new Vector3(0.19f, 0.76f, 1.10f);
            a.Key = new Vector3(1f, 0.90f, 0.79f); a.Left = own; a.Right = other; // the same as when they taunt
            a.Wind = 1f;
            switch (e)
            {
                case Entrance.Landing:
                {
                    float since = t - Hit, glow = Fades(t, Hit, 0.55f);
                    a.Cue = new Vector4(since, a.At.y, glow, 0f);
                    a.Key *= Mathf.Lerp(0.62f, 1f, Q.Ease(Hit, Hit + 0.5f, t)); a.Right += new Vector3(0.40f, 0.55f, 0.80f) * 0.9f; // the moon
                    a.Shake = 0.62f * Fades(t, Hit, 0.13f); a.Flash = 0.22f * Fades(t, Hit, 0.07f);
                    a.Wind = 1f + 3.4f * (1f - Q.Ease(Hit, Hit + 0.35f, t)) + 1.2f * Fades(t, Hit, 0.4f);
                    break;
                }
                case Entrance.Moonwalk:
                {
                    float beat = OnBeat(t);
                    a.Cue = new Vector4(t / Beat, beat, Q.Ease(Spin, Spin + 0.2f, t) * (1f - Q.Ease(Toes, Toes + 0.4f, t)), Fades(t, Toes, 0.5f));
                    a.Key = new Vector3(1.05f, 0.96f, 0.90f) * (0.92f + 0.16f * beat);
                    a.Right = Vector3.Lerp(new Vector3(1.9f, 0.25f, 1.5f), new Vector3(1.7f, 1.1f, 0.25f), 0.5f + 0.5f * Mathf.Sin(t * 2.6f)) * (0.7f + 0.5f * beat);
                    a.Wind = 0.6f + 2.2f * a.Cue.z;
                    break;
                }
                case Entrance.Kickflip:
                {
                    float fast = 1f - Q.Ease(Land + 0.02f, 1.62f, t), skid = Q.Ease(Land + 0.03f, Land + 0.10f, t) * (1f - Q.Ease(1.48f, 1.66f, t));
                    a.Cue = new Vector4(fast, t - Land, skid, Fades(t, Catch, 0.25f));
                    a.Right = new Vector3(1.9f, 0.62f, 0.95f); // the sun
                    a.Shake = 0.20f * Fades(t, Land, 0.10f) + 0.05f * skid; a.Wind = 0.8f + 1.8f * fast;
                    break;
                }
                case Entrance.PowerUp:
                {
                    float charge = Q.Ease(0.15f, Burst, t), since = t - Burst, burst = Fades(t, Burst, 0.34f), on = t < Burst ? charge : 1f, flicker = 0.86f + 0.14f * Mathf.Sin(t * 43f) * Mathf.Sin(t * 27f);
                    a.Cue = new Vector4(charge, since, burst, a.At.y);
                    a.Key *= Mathf.Lerp(1f, 0.70f, charge) + 0.22f * burst;
                    a.Left = own * (0.7f + 0.75f * on * flicker + 0.7f * burst); a.Right = Vector3.Lerp(other, own * 0.75f + new Vector3(0.35f, 0.35f, 0.35f), on) * (0.6f + 0.6f * on * flicker + 0.7f * burst);
                    a.Shake = 0.13f * charge * (t < Burst ? 1f : 0f) + 0.55f * Fades(t, Burst, 0.15f) + (t < Burst ? 0f : 0.025f); a.Flash = 0.18f * Fades(t, Burst, 0.09f);
                    a.Wind = 1f + 2.6f * on;
                    break;
                }
                case Entrance.Ninja:
                    a.Cue = new Vector4(t - Puff, t - Gone, t - Back, t - Down);
                    a.Key *= Mathf.Lerp(0.66f, 0.95f, Q.Ease(Down, Down + 0.5f, t)); a.Right = new Vector3(0.85f, 1.05f, 1.35f) * 1.2f; // the moon
                    a.Shake = 0.10f * Fades(t, Down, 0.09f); a.Wind = t < Down ? 1.6f : 1f + 1.2f * Fades(t, Down, 0.3f);
                    break;
                case Entrance.Encore:
                {
                    float beat = OnBeat(t - Chord), sliding = 1f - Q.Ease(0.5f, 0.86f, t);
                    a.Cue = new Vector4(sliding, t - Chord, beat, Fades(t, Chord, 0.6f));
                    a.Key = new Vector3(1.05f, 0.96f, 0.86f) * (0.9f + 0.2f * beat) + new Vector3(0.34f, 0.20f, 0.08f) * a.Cue.w;
                    a.Right = new Vector3(1.7f, 0.55f, 1.6f) * (0.7f + 0.4f * beat) + new Vector3(1.4f, 0.8f, 0.28f) * a.Cue.w;
                    a.Shake = 0.30f * Fades(t, Chord, 0.14f); a.Flash = 0.14f * Fades(t, Chord, 0.07f); a.Wind = 1f + 1.4f * sliding;
                    break;
                }
            }
        }

        // ---- what they have with them

        static readonly Quaternion across = Q.Look(Vector3.right, Vector3.up), kicked = Q.Look(new Vector3(0.16f, -1f, 0.02f), new Vector3(0.12f, 0f, -1f));

        /// <summary>The board, next to where they stand. They ride it sideways, so its nose is at their left hand.</summary>
        public static void Board(float t, out Vector3 at, out Quaternion turn)
        {
            const float high = Stance.Deck - 0.006f;
            float air = (t - Pop) / (Land - Pop), nose = 34f * Q.Ease(Pop - 0.05f, Pop + 0.03f, t) * (1f - Q.Ease(Pop + 0.07f, Pop + 0.22f, t)), flip = 360f * Q.Ease(Pop + 0.05f, Pop + 0.33f, t);
            at = new Vector3(0f, high, 0f);
            if (air > 0f && air < 1f) at.y += 0.13f * Mathf.Sin(air * Mathf.PI) - 0.10f * Mathf.Sin(Mathf.Clamp01((t - Pop - 0.03f) / 0.36f) * Mathf.PI); // it spins under their feet, not in them
            turn = Q.Axis(-nose, 0f, 0f, 1f) * across * Q.Axis(flip, 0f, 0f, 1f); // the nose points along -x
            at.y += Mathf.Sin(nose * Mathf.Deg2Rad) * 0.13f;
            if (t < Catch - 0.24f) return;
            // A foot on the tail, and it jumps into their hand.
            float up = Q.Ease(Catch - 0.22f, Catch, t);
            turn = Q.Mix(turn, kicked, up);
            at = Vector3.Lerp(at, new Vector3(-0.375f, 0.720f, 0.105f), up) + new Vector3(-0.06f, 0.06f, 0.16f) * Mathf.Sin(up * Mathf.PI);
        }

        /// <summary>How far behind them, and in front of them, there's a pane with what's in the air.</summary>
        public const float Behind = 0.42f, Before = -0.55f;

        // How the models lie: they were made to hang on a back (Art/Den/wear.py). The middle, which way is along, and which way is up.
        static readonly Quaternion board = Q.Look(new Vector3(0.6165f, 0.7873f, 0f), new Vector3(0f, 0f, 1f)), guitar = Q.Look(new Vector3(-0.4f, 0.901f, 0.168f), new Vector3(-0.068f, 0.154f, -0.986f));

        /// <summary>From how the model of what they have with them was made to how Act.PropAt and PropTurn have it.</summary>
        public static void Held(Prop p, out Vector3 at, out Quaternion turn)
        {
            turn = Quaternion.Inverse(p == Prop.Board ? board : guitar);
            at = turn * -(p == Prop.Board ? new Vector3(0f, 0.085f, -0.142f) : new Vector3(-0.2008f, 0.1191f, -0.1792f));
        }

        /// <summary>The model's name in Art/Den/wear.py. It's also what can be worn on the back.</summary>
        public static string Model(Prop p) => p == Prop.Board ? "Board" : p == Prop.Guitar ? "Axe" : null;

        /// <summary>All of a frame. side: 0 is red. clock: seconds since they came on. aspect and tall: see FaceOff.Camera.</summary>
        public static Act Show(Entrance e, int side, float clock, float aspect, float tall)
        {
            var a = new Act { Here = true, Turn = Quaternion.identity, PropTurn = Quaternion.identity };
            Place(e, clock, ref a);
            Shoot(e, clock, aspect, tall, ref a);
            Light(e, side, clock, ref a);
            if (e == Entrance.Ninja) a.Here = clock > Puff + 0.07f && clock < Gone + 0.06f || clock > Back + 0.02f; // there's smoke first
            if (e == Entrance.Kickflip) { a.Prop = Prop.Board; Board(clock, out a.PropAt, out a.PropTurn); }
            if (e == Entrance.Encore) { a.Prop = Prop.Guitar; Stance.Guitar(clock, out a.PropAt, out a.PropTurn); }
            if (side == 0) return a;
            a.At.x = -a.At.x; a.Turn = Mirror(a.Turn);
            a.PropAt.x = -a.PropAt.x; a.PropTurn = Mirror(a.PropTurn);
            a.Eye.x = -a.Eye.x; a.Look.x = -a.Look.x; a.Roll = -a.Roll;
            (a.Left, a.Right) = (a.Right, a.Left);
            return a;
        }

        /// <summary>The same turn in a mirror that swaps left and right.</summary>
        public static Quaternion Mirror(Quaternion q) => new Quaternion(q.x, -q.y, -q.z, q.w);
    }
}
