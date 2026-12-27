using UnityEngine;
using Wire.Sim;

namespace Wire
{
    /// <summary>The bones of the model: see skeleton() in Art/Tightrope/walker.py. They have these names there too.</summary>
    public enum Bone { Hips, Spine, Chest, Neck, Head, ArmL, ForeL, HandL, ArmR, ForeR, HandR, LegL, ShinL, FootL, LegR, ShinR, FootR }

    /// <summary>
    /// Where every bone of a walker is, and their stick, worked out from the numbers in a Walker: feet that step along the
    /// rope, hips that go the other way from the shoulders, both hands always on the stick. Only sums in here, no scene objects.
    /// It's done as if the walker looked along +z, and turned to where they are at the very end.
    /// </summary>
    public sealed class WirePose
    {
        public const int Bones = 17;
        const int Hips = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4, ArmL = 5, ForeL = 6, HandL = 7, ArmR = 8, ForeR = 9, HandR = 10, LegL = 11, ShinL = 12, FootL = 13, LegR = 14, ShinR = 15, FootR = 16;

        public readonly Vector3[] From = new Vector3[Bones], To = new Vector3[Bones], Pole = new Vector3[Bones];
        /// <summary>The middle of the stick, the way from its left to its right end, and half its length.</summary>
        public Vector3 StickAt, StickWay;
        public const float StickHalf = 1.42f;

        // Lengths, as in walker.py.
        const float Arm = 0.2795f, Fore = 0.245f, Thigh = 0.4355f, Shin = 0.3982f, Shoulder = 0.172f, Hip = 0.088f;
        const float Grip = 0.078f, Sink = 0.022f, Hold = 0.28f; // where the stick runs through a fist, and how far each is from the middle
        const float Ankle = 0.0935f;

        /// <summary>What isn't in the rules, only in the picture.</summary>
        public struct Extra
        {
            /// <summary>Where the rope is under them, or was when they fell.</summary>
            public Vector3 Foot;
            /// <summary>How they lean into it, smoothed out, and seconds since they won, or less than 0.</summary>
            public float Effort, Won;
        }

        /// <summary>Three directions and a place: x to the right, y up, z ahead.</summary>
        struct Frame
        {
            public Vector3 O, X, Y, Z;
            /// <summary>In degrees. roll: over to the right. yaw: round to the right. pitch: bent forwards.</summary>
            public Frame(Vector3 at, float roll, float yaw, float pitch)
            {
                O = at;
                X = Over(Round(Vector3.right, yaw), roll);
                Y = Over(Round(Bow(Vector3.up, pitch), yaw), roll);
                Z = Over(Round(Bow(Vector3.forward, pitch), yaw), roll);
            }
            public Vector3 At(float x, float y, float z) => O + X * x + Y * y + Z * z;
            public Vector3 At(Vector3 v) => At(v.x, v.y, v.z);
        }

        static Vector3 Over(Vector3 v, float a) { float c = Mathf.Cos(a * Mathf.Deg2Rad), s = Mathf.Sin(a * Mathf.Deg2Rad); return new Vector3(v.x * c + v.y * s, v.y * c - v.x * s, v.z); }
        static Vector3 Round(Vector3 v, float a) { float c = Mathf.Cos(a * Mathf.Deg2Rad), s = Mathf.Sin(a * Mathf.Deg2Rad); return new Vector3(v.x * c + v.z * s, v.y, v.z * c - v.x * s); }
        static Vector3 Bow(Vector3 v, float a) { float c = Mathf.Cos(a * Mathf.Deg2Rad), s = Mathf.Sin(a * Mathf.Deg2Rad); return new Vector3(v.x, v.y * c - v.z * s, v.z * c + v.y * s); }

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        /// <summary>Up quickly and down slowly.</summary>
        static float Jolt(float t, float up, float down) => t < 0f || t > up + down ? 0f : t < up ? Smooth(t / up) : 1f - Smooth((t - up) / down);
        /// <summary>The part of v that is square to n, as a direction.</summary>
        public static Vector3 Square(Vector3 v, Vector3 n)
        {
            v -= n * Vector3.Dot(v, n);
            if (v.sqrMagnitude > 1e-8f) return v.normalized;
            var other = Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.forward;
            return (other - n * Vector3.Dot(other, n)).normalized;
        }

        // ---------------------------------------------------------------- the stick's swing

        const float Drawn = 0.19f, Off = 0.235f; // drawn back by then, held until then
        const float Back = -44f, Crossed = 50f;
        const float Aside = 0.2f, Upright = 62f, Before = 0.38f; // blocking: how far to that side the stick is held, how steep, and how far ahead

        /// <summary>How far round the stick is, in degrees: less than 0 is drawn back, 90 is straight ahead. lands: where it hits. crossed: where another stick stops it.</summary>
        static float Turned(Walker w, float lands, float crossed)
        {
            if (w.Side == 0) return 0f;
            float since = w.Since;
            switch (w.Blow)
            {
                case Blow.Clash: case Blow.Blocked:
                    if (since < 0.05f) return Mathf.Lerp(Coming(w.Swing - since, lands), crossed, Smooth(since / 0.05f));
                    return since < 0.2f ? Mathf.Lerp(crossed, -18f, Smooth((since - 0.05f) / 0.15f)) : Mathf.Lerp(-18f, 0f, Smooth((since - 0.2f) / (Rules.ClashTime - 0.2f)));
                case Blow.Hit:
                    return since < 0.09f ? Mathf.Lerp(lands, lands - 24f, Smooth(since / 0.09f)) : Mathf.Lerp(lands - 24f, 0f, Smooth((since - 0.09f) / (Rules.SwingTime - Rules.Contact - 0.09f)));
                case Blow.Miss:
                    return since < 0.13f ? lands + (122f - lands) * (1f - (1f - since / 0.13f) * (1f - since / 0.13f)) : Mathf.Lerp(122f, 0f, Smooth((since - 0.13f) / (Rules.SwingTime - Rules.Contact - 0.13f)));
            }
            return Coming(w.Swing, lands);
        }
        static float Coming(float t, float lands) => t < Off ? Back * Smooth(t / Drawn) : Mathf.Lerp(Back, lands, Mathf.Pow(Mathf.Clamp01((t - Off) / (Rules.Contact - Off)), 1.7f));

        /// <summary>How far they have thrown themselves into it, 0 to 1.</summary>
        static float Lunge(Walker w)
        {
            if (w.Side == 0) return 0f;
            float into = Smooth((w.Swing - Drawn) / (Rules.Contact - Drawn));
            return w.Stopped ? into * (1f - Smooth(w.Since / 0.25f)) : into * (1f - Smooth((w.Swing - Rules.Contact - 0.05f) / (Rules.SwingTime - Rules.Contact - 0.05f)));
        }

        // ---------------------------------------------------------------- the whole of it

        public void Build(int who, WireState s, WireRope rope, Extra e)
        {
            Walker w = s.Walkers[who], rival = s.Walkers[1 - who];
            int way = WireSim.Way(who);
            float lean = w.Lean, off = Mathf.Abs(lean), time = s.Time + who * 1.7f;
            float shaky = Mathf.InverseLerp(9f, 34f, off), lunge = Lunge(w), gap = s.Gap;
            float hurt = w.Up ? Jolt(w.Hurt, 0.06f, 0.38f) * w.HurtSide : 0f, won = Smooth((e.Won - 0.35f) / 0.7f);
            float breath = Mathf.Sin(time * 2.1f), shiver = (Mathf.Sin(time * 27f) + Mathf.Sin(time * 19f + 1f)) * 0.5f * shaky;
            float down = w.Up ? 0f : Smooth(w.Fallen / 0.28f); // how far they've let go of everything
            float guard = Smooth(w.Raised) * (1f - won) * (1f - down), jar = Jolt(w.Jarred, 0.04f, 0.3f) * guard;
            // Two sticks that swing meet halfway; one that's held up waits in front of the other one.
            float crossed = w.Blow == Blow.Blocked ? Mathf.Atan2(Mathf.Max(0.3f, gap - Before - 0.35f), 0.43f) * Mathf.Rad2Deg : Crossed;

            // Feet: one stays where it is while the other passes it. See Rules.Lands.
            float along = w.Along / Rules.Pace, part = along - Mathf.Floor(along);
            int step = Mathf.FloorToInt(along);
            float passing = Smooth((part - 0.08f) / (1f - Rules.Lands - 0.08f)), lifted = Mathf.Sin(passing * Mathf.PI);
            Vector3 left = default, right = default;
            for (int k = 0; k < 2; k++)
            {
                bool rights = (step + k) % 2 == 0;
                float z = k == 0 ? 0.5f - part : Mathf.Lerp(-0.5f, 1.5f, passing) - part, own = rights ? 1f : -1f;
                z = z * Rules.Pace - 0.06f;
                var at = rope.At(s.Spot(who) + z * way) - e.Foot;
                var foot = new Vector3(at.x * way, at.y + WireRope.Radius + Ankle, z);
                if (k == 1) foot += new Vector3(own * 0.12f, 0.055f, 0f) * lifted;
                // A leg goes out on the other side when it gets close.
                float kick = own * lean < 0f ? Smooth((off - 13f) / 17f) : 0f;
                foot += new Vector3(own * (0.44f + 0.05f * Mathf.Sin(time * 7f)), 0.24f, -0.05f + 0.06f * Mathf.Sin(time * 5f)) * kick;
                if (rights) right = foot; else left = foot;
            }

            // Hips and shoulders.
            float twist = Turned(w, 78f, crossed) * -w.Side, reach = 0f;
            float body = lean + e.Effort * 10f - hurt * 17f + shiver * 2f - w.Guard * 5f * jar;
            float sink = 0.055f + 0.055f * shaky + 0.05f * Mathf.Abs(hurt) + 0.045f * lunge + (0.03f + 0.03f * jar) * guard - 0.03f * won - 0.004f * breath;
            float low = lean * 0.84f - e.Effort * 5f + hurt * 6f;
            var hip = Over(new Vector3(0f, WireRope.Radius + Ankle + 0.86f - sink, -0.015f - 0.02f * lunge), low);
            float tilted = Mathf.Lerp(low, lean * 0.5f, 0.5f) + shiver * 2f;
            var hips = new Frame(hip, tilted, twist * 0.14f, 3f + 5f * lunge);
            var chest = new Frame(default, body, Mathf.Clamp(twist * 0.62f, -60f, 60f) + hurt * 14f + w.Guard * guard * (24f - 8f * jar), 7f + 9f * lunge + 5f * shaky + 8f * Mathf.Abs(hurt) - 14f * won);
            var spine = new Frame(hips.At(0f, 0.097f, 0f), Mathf.Lerp(tilted, body, 0.5f), twist * 0.36f, 5f + 8f * lunge);
            chest.O = spine.At(0f, 0.1837f, 0f);
            var neck = chest.At(0f, 0.2223f, -0.01f);
            // The head stays as level as it can, and looks at the other one, or at the river when it comes to that.
            var head = new Frame(neck, body * 0.45f - hurt * 10f, Mathf.Clamp(twist * 0.1f, -12f, 12f) + hurt * 10f, Mathf.Lerp(9f, 20f, shaky) - 26f * won);

            // The stick. It tips the way they fall, and they throw it over that way to come back up.
            float lands = 78f, up = 0f;
            var hold = new Vector3(0f, -0.115f + 0.012f * breath, 0.40f);
            if (w.Side != 0)
            {
                // Lay it along the other one's flank.
                float target = -Mathf.Sin(rival.Lean * Mathf.Deg2Rad) * 1.1f + w.Side * 0.17f, mid = -w.Side * 0.13f + chest.O.x;
                lands = 90f - Mathf.Clamp(Mathf.Atan2((target - mid) * w.Side, Mathf.Max(0.5f, gap - 0.4f)) * Mathf.Rad2Deg, 1f, 34f);
                float turned = Turned(w, lands, crossed), round = Mathf.Clamp01(turned / 60f);
                twist = -w.Side * turned;
                hold += new Vector3(-w.Side * 0.13f * round, 0.15f * round + 0.04f * lunge, -0.05f * round - 0.05f * Mathf.Clamp01(-turned / 40f));
                up = -w.Side * 6f * round; // the end that hits goes in over their stick
                reach = Mathf.Clamp(gap - 0.4f + 0.12f - StickHalf, 0f, 0.36f) * round;
            }
            if (guard > 0f)
            {
                // Upright on the side they block, that end up, and knocked back a little by what it stops.
                hold = Vector3.Lerp(hold, new Vector3(w.Guard * (Aside - 0.05f * jar), 0.03f, Before - 0.09f * jar), guard);
                up = Mathf.Lerp(up, -w.Guard * (Upright - 7f * jar), guard);
            }
            hold = Vector3.Lerp(hold, new Vector3(0f, 0.70f, 0.06f), won);
            float tip = lean * 0.6f + e.Effort * 9f + shiver * 3f + 1.5f * Mathf.Sin(time * 1.3f) + won * 9f * Mathf.Sin(e.Won * 5f);
            var bar = Over(Round(Over(Vector3.right, up), twist), tip);
            // Held out from the chest, but level with the world rather than with a twisted chest.
            var level = new Frame(chest.O, body * 0.9f, twist * 0.12f, 0f);
            var middle = level.At(hold);
            StickWay = bar;
            StickAt = middle + bar * (w.Side * reach);

            // Bones of the trunk.
            Set(Hips, hips.O, hips.At(0f, 0.097f, 0f), hips.Z);
            Set(Spine, spine.O, chest.O, spine.Z);
            Set(Chest, chest.O, neck, chest.Z);
            Set(Neck, neck, head.At(0f, 0.0967f, 0.02f), Vector3.Lerp(chest.Z, head.Z, 0.5f));
            Set(Head, To[Neck], To[Neck] + head.Y * 0.193f, head.Z);

            for (int k = -1; k <= 1; k += 2)
            {
                bool rights = k > 0;
                // Arms, to the stick, or to nothing.
                int arm = rights ? ArmR : ArmL;
                var shoulder = chest.At(k * Shoulder, 0.174f, -0.005f);
                var fist = middle + bar * (k * Hold);
                var knuckles = Square((fist - shoulder).normalized + Vector3.down * 0.25f + Vector3.forward * 0.35f, bar); // from the wrist
                var back = Vector3.Cross(knuckles, bar); // of the hand
                if (back.y < 0f) back = -back;
                var wrist = fist - knuckles * Grip + back * Sink;
                float whirl = w.Fallen * 10f + k * 0.9f;
                if (down > 0f)
                {
                    var loose = shoulder + chest.X * (k * (0.33f + 0.1f * Mathf.Sin(whirl))) + chest.Y * (0.24f + 0.2f * Mathf.Sin(whirl * 1.1f + 1f)) + chest.Z * (0.22f * Mathf.Cos(whirl));
                    wrist = Vector3.Lerp(wrist, loose, down);
                    knuckles = Vector3.Lerp(knuckles, (loose - shoulder).normalized, down).normalized;
                    back = Square(Vector3.Lerp(back, chest.Y, down), knuckles);
                }
                var elbow = Bend(shoulder, wrist, Arm, Fore, chest.X * (k * 0.75f) - chest.Y * 0.8f - chest.Z * 0.35f, out var hinge);
                Set(arm, shoulder, elbow, hinge);
                Set(arm + 1, elbow, wrist, hinge);
                Set(arm + 2, wrist, wrist + knuckles * 0.14f, back);

                // Legs. The knees go over the toes and out a little.
                int leg = rights ? LegR : LegL;
                var joint = hips.At(k * Hip, -0.029f, 0f);
                var ankle = rights ? right : left;
                float outwards = Mathf.Abs(ankle.x - joint.x);
                var toes = new Vector3(k * (0.12f + outwards * 0.5f), -0.10f - outwards * 0.5f, 1f).normalized;
                if (down > 0f)
                {
                    var loose = joint + hips.X * (k * 0.2f) - hips.Y * (0.60f + 0.12f * Mathf.Sin(whirl + 2f)) + hips.Z * (0.30f * Mathf.Cos(whirl * 0.9f + 1f) * k);
                    ankle = Vector3.Lerp(ankle, loose, down);
                    toes = Vector3.Lerp(toes, (hips.Z - hips.Y).normalized, down).normalized;
                }
                var knee = Bend(joint, ankle, Thigh, Shin, new Vector3(k * 0.32f, 0f, 1f), out hinge);
                Set(leg, joint, knee, hinge);
                Set(leg + 1, knee, ankle, hinge);
                Set(leg + 2, ankle, ankle + toes * 0.17f, Square(Vector3.up, toes));
            }

            if (!w.Up) Drop(w, lean < 0f ? -1f : 1f, hip);
            for (int i = 0; i < Bones; i++)
            {
                From[i] = Turn(From[i], way) + e.Foot; To[i] = Turn(To[i], way) + e.Foot;
                Pole[i] = Turn(Pole[i], way);
            }
            StickAt = Turn(StickAt, way) + e.Foot;
            StickWay = Turn(StickWay, way);
        }

        static Vector3 Turn(Vector3 v, int way) => new Vector3(v.x * way, v.y, v.z * way);

        /// <summary>A place on a bone: to its right, along it, and out the way it faces.</summary>
        public Vector3 Spot(Bone bone, float right, float along, float ahead)
        {
            var y = (To[(int)bone] - From[(int)bone]).normalized;
            var z = Pole[(int)bone];
            return From[(int)bone] + Vector3.Cross(y, z) * right + y * along + z * ahead;
        }

        void Set(int bone, Vector3 from, Vector3 to, Vector3 pole)
        {
            From[bone] = from; To[bone] = to;
            Pole[bone] = Square(pole, (to - from).normalized);
        }

        /// <summary>Two bones from a to b: where they meet, bent towards `to`. hinge: the way the joint sticks out, for both.</summary>
        static Vector3 Bend(Vector3 a, Vector3 b, float one, float two, Vector3 to, out Vector3 hinge)
        {
            var line = b - a;
            float far = Mathf.Max(line.magnitude, 0.001f), d = Mathf.Clamp(far, Mathf.Abs(one - two) + 0.01f, one + two - 0.002f);
            line /= far;
            float first = (one * one - two * two + d * d) / (2f * d);
            hinge = Square(to, line);
            // If it's too far, both are drawn out a little rather than letting go.
            return a + line * (first * far / d) + hinge * Mathf.Sqrt(Mathf.Max(0f, one * one - first * first));
        }

        public const float Gravity = 9.8f;
        /// <summary>How far a fall has come after t seconds: held up by the air in the end.</summary>
        public static float Fell(float t) => t < 1.6f ? 0.5f * Gravity * t * t : 0.5f * Gravity * 1.6f * 1.6f + Gravity * 1.6f * (t - 1.6f);

        /// <summary>Everything turns over sideways round the hips, and falls. The stick goes its own way.</summary>
        void Drop(Walker w, float side, Vector3 hip)
        {
            float t = w.Fallen, over = side * (105f * t + 45f * t * t) / (1f + 0.25f * t), bow = 26f * t * t;
            var gone = new Vector3(side * 1.25f * t, 0.45f * t - Fell(t), -0.25f * t);
            for (int i = 0; i < Bones; i++)
            {
                From[i] = Bow(Over(From[i] - hip, over), bow) + hip + gone;
                To[i] = Bow(Over(To[i] - hip, over), bow) + hip + gone;
                Pole[i] = Bow(Over(Pole[i], over), bow);
            }
            StickWay = Round(Over(StickWay, side * 70f * t), 210f * t * side);
            StickAt += new Vector3(side * 0.5f * t, 1.9f * t - Fell(t), 0.7f * t);
        }
    }
}
