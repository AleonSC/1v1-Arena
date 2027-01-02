using Saber;
using UnityEngine;
using Pose = Saber.Pose;

namespace Wizardry
{
    /// <summary>
    /// The choreography of casting: Saber's Pose, with a wand for a blade and the left hand always free. Every spell has a
    /// track that begins when the wand goes up; the frame it leaves the wand on is its Windup in Spells.cs.
    /// </summary>
    public static class Moves
    {
        /// <summary>Wand hand x, y, z, where the wand points x, y, z, left palm x, y, z; then as in Pose.</summary>
        static Pose P(float gx, float gy, float gz, float bx, float by, float bz, float px, float py, float pz, float twist = -12f, float lean = 3f, float drop = 0.05f, float fore = 0f, float side = 0f,
            float stance = 0.34f, float tuck = 0f, float lift = 0f, float tip = 0f, float spin = 0f)
        {
            var b = new Vector3(bx, by, bz).normalized;
            return new Pose { Hilt = new Vector4(gx, gy, gz, twist), Blade = new Vector4(b.x, b.y, b.z, lean), Hand = new Vector4(px, py, pz, 1f), Trunk = new Vector4(drop, fore, side, spin), Legs = new Vector4(stance, tuck, lift, tip) };
        }

        /// <summary>Waiting. The old one holds his wand up and forward, the other low and level.</summary>
        public static readonly Pose[] Ready =
        {
            P(0.27f, 1.22f, 0.36f, -0.12f, 0.62f, 0.78f, -0.33f, 1.06f, 0.24f),
            P(0.30f, 1.08f, 0.34f, -0.16f, 0.30f, 0.94f, -0.38f, 1.16f, 0.14f, -16f, 5f, 0.07f),
        };

        static Pose Rest => P(0.28f, 1.17f, 0.36f, -0.12f, 0.5f, 0.85f, -0.35f, 1.1f, 0.2f);

        static readonly Track[] casts =
        {
            // Spark: a flick of the wrist.
            new Track((0, Rest),
                (3, P(0.25f, 1.36f, 0.22f, 0.12f, 0.95f, 0.1f, -0.36f, 1.04f, 0.14f, -4f, 0f)),
                (5, P(0.18f, 1.38f, 0.50f, -0.02f, 0.06f, 1f, -0.38f, 1.02f, 0.06f, -24f, 6f, 0.07f, 0.02f)),
                (9, P(0.17f, 1.33f, 0.52f, -0.06f, -0.12f, 1f, -0.38f, 1.02f, 0.04f, -26f, 7f, 0.07f, 0.02f)),
                (24, Rest)),
            // Fireball: gathered behind the shoulder, thrown overarm.
            new Track((0, Rest),
                (7, P(0.36f, 1.30f, 0.06f, 0.35f, 0.75f, -0.4f, -0.22f, 1.28f, 0.44f, 22f, -3f, 0.08f, -0.05f, stance: -0.1f)),
                (13, P(0.36f, 1.58f, -0.10f, 0.2f, 0.7f, -0.7f, -0.16f, 1.42f, 0.50f, 38f, -9f, 0.09f, -0.08f, stance: -0.3f)),
                (18, P(0.17f, 1.50f, 0.50f, -0.02f, 0.18f, 1f, -0.36f, 1.12f, 0.06f, -30f, 12f, 0.1f, 0.06f, stance: 0.5f)),
                (24, P(-0.04f, 1.08f, 0.50f, -0.35f, -0.55f, 0.75f, -0.42f, 1.02f, -0.14f, -42f, 20f, 0.15f, 0.08f, stance: 0.55f)),
                (34, P(0.0f, 1.04f, 0.44f, -0.3f, -0.3f, 0.9f, -0.4f, 1.02f, -0.06f, -34f, 14f, 0.12f, 0.05f, stance: 0.5f)),
                (50, Rest)),
            // Freeze: drawn back to the hip, then a stab.
            new Track((0, Rest),
                (8, P(0.34f, 1.12f, -0.04f, -0.1f, 0.12f, 1f, -0.12f, 1.30f, 0.46f, 26f, 0f, 0.12f, -0.06f, stance: -0.15f)),
                (14, P(0.10f, 1.39f, 0.60f, -0.02f, 0.02f, 1f, -0.42f, 1.12f, -0.10f, -40f, 13f, 0.14f, 0.09f, stance: 0.62f)),
                (24, P(0.10f, 1.38f, 0.59f, -0.02f, 0.05f, 1f, -0.42f, 1.10f, -0.10f, -38f, 12f, 0.14f, 0.08f, stance: 0.62f)),
                (42, Rest)),
            // Barrier: thrown up from below, both hands behind it.
            new Track((0, Rest),
                (4, P(0.10f, 1.30f, 0.46f, -0.5f, 0.75f, 0.5f, -0.10f, 1.26f, 0.44f, -4f, 0f, 0.08f, -0.03f, stance: 0.4f)),
                (10, P(0.24f, 1.60f, 0.42f, 0.1f, 1f, 0.15f, -0.24f, 1.46f, 0.50f, 0f, -4f, 0.10f, -0.05f, stance: 0.45f)),
                (24, P(0.24f, 1.56f, 0.42f, 0.05f, 1f, 0.2f, -0.24f, 1.44f, 0.50f, 0f, -2f, 0.10f, -0.04f, stance: 0.45f)),
                (42, Rest)),
            // Lightning: called down from above, let go with everything.
            new Track((0, Rest),
                (12, P(0.30f, 1.78f, 0.10f, 0.05f, 1f, -0.12f, -0.36f, 1.66f, 0.16f, 14f, -8f, 0.03f, -0.04f, stance: 0.2f)),
                (24, P(0.30f, 1.86f, 0.02f, 0.0f, 1f, -0.25f, -0.40f, 1.74f, 0.08f, 22f, -13f, 0.02f, -0.06f, stance: 0.1f)),
                (30, P(0.13f, 1.40f, 0.56f, -0.02f, 0.02f, 1f, -0.12f, 1.24f, 0.42f, -18f, 13f, 0.13f, 0.07f, stance: 0.6f)),
                (46, P(0.13f, 1.40f, 0.54f, -0.02f, 0.06f, 1f, -0.14f, 1.24f, 0.40f, -18f, 10f, 0.13f, 0.05f, stance: 0.6f)),
                (64, Rest)),
            // Levitation: scooped up off the floor.
            new Track((0, Rest),
                (7, P(0.26f, 0.86f, 0.38f, -0.1f, -0.45f, 0.9f, -0.26f, 0.84f, 0.38f, -8f, 16f, 0.18f, 0.03f, stance: 0.45f)),
                (14, P(0.22f, 1.16f, 0.50f, -0.05f, 0.05f, 1f, -0.24f, 1.10f, 0.48f, -8f, 7f, 0.1f, 0.03f, stance: 0.42f)),
                (26, P(0.26f, 1.62f, 0.40f, 0.05f, 0.95f, 0.3f, -0.30f, 1.58f, 0.36f, -4f, -6f, 0.04f, -0.02f, stance: 0.35f)),
                (34, P(0.26f, 1.60f, 0.40f, 0.05f, 0.95f, 0.3f, -0.30f, 1.56f, 0.36f, -4f, -5f, 0.04f, -0.02f, stance: 0.35f)),
                (54, Rest)),
            // Vortex: stirred, then pushed away.
            new Track((0, Rest),
                (5, P(0.34f, 1.56f, 0.34f, 0.35f, 0.75f, 0.55f, -0.30f, 1.24f, 0.36f, -2f, 0f)),
                (10, P(0.06f, 1.60f, 0.42f, -0.5f, 0.6f, 0.6f, -0.24f, 1.20f, 0.40f, -18f, 0f)),
                (15, P(0.12f, 1.10f, 0.40f, -0.2f, -0.4f, 0.9f, -0.20f, 1.18f, 0.40f, -10f, 6f, 0.1f)),
                (20, P(0.16f, 1.36f, 0.56f, -0.02f, 0.05f, 1f, -0.18f, 1.30f, 0.52f, -14f, 11f, 0.12f, 0.06f, stance: 0.5f)),
                (32, P(0.16f, 1.36f, 0.54f, -0.02f, 0.08f, 1f, -0.18f, 1.30f, 0.50f, -14f, 9f, 0.11f, 0.05f, stance: 0.5f)),
                (50, Rest)),
            // Blink: gathers the cloak round and comes out of it turning.
            new Track((0, Rest),
                (2, P(0.10f, 1.22f, 0.26f, -0.6f, 0.7f, 0.2f, -0.12f, 1.20f, 0.28f, -20f, 12f, 0.16f, spin: -60f)),
                (10, P(0.10f, 1.18f, 0.24f, -0.7f, 0.6f, 0.2f, -0.12f, 1.16f, 0.26f, -26f, 14f, 0.2f, spin: -40f)),
                (18, P(0.38f, 1.16f, 0.24f, 0.7f, 0.2f, 0.7f, -0.48f, 1.16f, 0.12f, 6f, 6f, 0.12f, stance: 0.5f)),
                (32, Rest)),
        };

        public static Track Of(Spell s) => casts[(int)s];

        /// <summary>Wands locked: everything behind it.</summary>
        public static readonly Pose Lock = P(0.13f, 1.40f, 0.54f, -0.02f, 0.02f, 1f, 0.02f, 1.26f, 0.40f, -10f, 15f, 0.17f, 0.05f, stance: 0.7f);

        /// <summary>Hanging in the air, feet dangling.</summary>
        public static readonly Pose Aloft = P(0.42f, 1.30f, 0.24f, 0.35f, 0.35f, 0.85f, -0.50f, 1.34f, 0.12f, -6f, 8f, 0f, 0f, 0f, 0.3f, 0.34f);

        /// <summary>Stopped dead by the ice, arms up against it.</summary>
        public static readonly Pose Frozen = P(0.22f, 1.40f, 0.34f, -0.45f, 0.8f, 0.3f, -0.20f, 1.42f, 0.36f, 10f, -5f, 0.09f, -0.03f, 2f, 0.3f);

        public static readonly Track Stagger = new Track(
            (0, Rest),
            (6, P(0.44f, 1.30f, 0.06f, 0.8f, 0.5f, -0.2f, -0.50f, 1.28f, 0.10f, 18f, -17f, 0.1f, -0.13f, 5f, 0.1f)),
            (18, P(0.40f, 1.06f, 0.16f, 0.7f, -0.1f, 0.6f, -0.46f, 1.10f, 0.10f, 10f, -4f, 0.14f, -0.08f, -4f, 0.3f)),
            (36, Rest));

        /// <summary>Knees go, then over backwards, and lying still.</summary>
        public static readonly Track Down = new Track(
            (0, Rest),
            (7, P(0.42f, 1.34f, 0.06f, 0.6f, 0.75f, -0.1f, -0.46f, 1.34f, 0.12f, 14f, -20f, 0.12f, -0.1f, 5f, 0.2f, tip: -4f)),
            (20, P(0.52f, 1.22f, 0.12f, 0.85f, 0.4f, 0.3f, -0.54f, 1.26f, 0.18f, 8f, -12f, 0.34f, 0.02f, 4f, 0.3f, 0.2f, 0.03f, -36f)),
            (33, P(0.62f, 1.18f, -0.05f, 0.95f, 0.25f, 0.05f, -0.60f, 1.32f, -0.02f, 4f, -3f, 0.16f, 0.02f, 2f, 0.2f, 0.12f, 0.15f, -88f)),
            (38, P(0.62f, 1.16f, 0.01f, 0.95f, 0.25f, 0.1f, -0.60f, 1.30f, 0.04f, 4f, 4f, 0.16f, 0.02f, 2f, 0.2f, 0.16f, 0.19f, -85f)),
            (46, P(0.62f, 1.16f, -0.05f, 0.95f, 0.25f, 0.05f, -0.60f, 1.30f, -0.03f, 4f, -2f, 0.14f, 0.02f, 2f, 0.16f, 0.08f, 0.15f, -89f)));

        /// <summary>The wand goes up, and stays there for a while.</summary>
        public static readonly Track Won = new Track(
            (0, Rest),
            (26, P(0.30f, 1.80f, 0.14f, 0.05f, 1f, 0.05f, -0.30f, 1.02f, 0.10f, 6f, -5f, 0f, stance: 0.14f)),
            (110, P(0.30f, 1.80f, 0.14f, 0.05f, 1f, 0.05f, -0.30f, 1.02f, 0.10f, 6f, -5f, 0f, stance: 0.14f)),
            (140, P(0.30f, 1.02f, 0.26f, -0.1f, 0.5f, 0.8f, -0.32f, 1.0f, 0.16f, -4f, 2f, 0.02f, stance: 0.16f)));
    }
}
