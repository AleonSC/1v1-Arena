using UnityEngine;

namespace Crash.Sim
{
    public enum Stage { Ready, Windup, Thrust, Hold, Back, Recoil, Charge }

    /// <summary>One of the players: everything it takes to tell where every part of them is. Online, the joiner is sent the same.</summary>
    public sealed class Fighter
    {
        public Vector2 At, Going;
        /// <summary>Which way they face and look, and where they point, in degrees. The view trails the pointer: see Rules.HardX.</summary>
        public float Yaw, Pitch, AimYaw, AimPitch;
        /// <summary>Where the knife and the shield really point, seen from the pointer: hurt arms lag and shake.</summary>
        public Vector2 KnifeOff, ShieldOff;
        /// <summary>0 upright, 1 crouched.</summary>
        public float Low;
        public float Stamina = 1f, Stride, Lurch;
        public bool Sprinting;

        /// <summary>What's left of them (1 to 0), and how hurt each limb is (0 to 1): right arm, left arm, right leg, left leg.</summary>
        public float Vitals = 1f, ArmR, ArmL, LegR, LegL;

        // The knife. Places are seen from At, facing Yaw.
        public Stage Stage;
        /// <summary>How long this stage has gone on, and how long it takes.</summary>
        public float StageTime, StageLong = 1f;
        /// <summary>How far the body is into a jab, 0 to 1.</summary>
        public float Lunge;
        /// <summary>How much of a heavy stab it is, 0 to 1.</summary>
        public float Charge;
        public Vector3 Knife, Blade = Vector3.forward;
        /// <summary>1 the right, -1 the left.</summary>
        public int KnifeHand = 1;
        public float Swap;

        // The shield, seen the same way.
        public bool HasShield = true;
        public float Guard, Broken;
        public Vector3 Shield, Face = Vector3.forward;

        /// <summary>Just been stabbed: 1 to 0. And falling over once it's lost.</summary>
        public float Flinch, Fall;
        /// <summary>Seconds left of a stumble.</summary>
        public float Stumble;

        public float KnifeArmHurt => KnifeHand > 0 ? ArmR : ArmL;
        public bool Kneels => LegR >= 1f && LegL >= 1f;
        public bool Unarmed => ArmR >= 1f && ArmL >= 1f;
        public bool Jabbing => Stage == Stage.Windup || Stage == Stage.Charge || Stage == Stage.Thrust || Stage == Stage.Hold;

        public float Hurt(int part) => part == (int)Part.ArmR ? ArmR : part == (int)Part.ArmL ? ArmL : part == (int)Part.LegR ? LegR : part == (int)Part.LegL ? LegL : 0f;
        public void SetHurt(int part, float v)
        {
            if (part == (int)Part.ArmR) ArmR = v; else if (part == (int)Part.ArmL) ArmL = v; else if (part == (int)Part.LegR) LegR = v; else if (part == (int)Part.LegL) LegL = v;
        }

        /// <summary>A place seen from this fighter, out in the room, and back.</summary>
        public Vector3 Out(Vector3 local) => new Vector3(At.x, 0f, At.y) + Turned(local);
        public Vector3 Turned(Vector3 local)
        {
            float s = Mathf.Sin(Yaw * Mathf.Deg2Rad), c = Mathf.Cos(Yaw * Mathf.Deg2Rad);
            return new Vector3(local.x * c + local.z * s, local.y, -local.x * s + local.z * c);
        }
        public Vector3 In(Vector3 world) => Unturned(world - new Vector3(At.x, 0f, At.y));
        public Vector3 Unturned(Vector3 way)
        {
            float s = Mathf.Sin(Yaw * Mathf.Deg2Rad), c = Mathf.Cos(Yaw * Mathf.Deg2Rad);
            return new Vector3(way.x * c - way.z * s, way.y, way.x * s + way.z * c);
        }

        public void Blend(Fighter a, Fighter b, float t)
        {
            At = (b.At - a.At).sqrMagnitude > 4f ? b.At : Vector2.Lerp(a.At, b.At, t);
            Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, t); AimYaw = Mathf.LerpAngle(a.AimYaw, b.AimYaw, t);
            Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t); AimPitch = Mathf.Lerp(a.AimPitch, b.AimPitch, t);
            KnifeOff = Vector2.Lerp(a.KnifeOff, b.KnifeOff, t); ShieldOff = Vector2.Lerp(a.ShieldOff, b.ShieldOff, t);
            Low = Mathf.Lerp(a.Low, b.Low, t); Stride = Mathf.Lerp(a.Stride, b.Stride, t); Lurch = Mathf.Lerp(a.Lurch, b.Lurch, t);
            Lunge = Mathf.Lerp(a.Lunge, b.Lunge, t); Guard = Mathf.Lerp(a.Guard, b.Guard, t); Flinch = Mathf.Lerp(a.Flinch, b.Flinch, t); Fall = Mathf.Lerp(a.Fall, b.Fall, t);
            Charge = Mathf.Lerp(a.Charge, b.Charge, t); Stumble = Mathf.Lerp(a.Stumble, b.Stumble, t);
            if (a.KnifeHand == b.KnifeHand) { Knife = Vector3.Lerp(a.Knife, b.Knife, t); Blade = Vector3.Lerp(a.Blade, b.Blade, t).normalized; }
            Shield = Vector3.Lerp(a.Shield, b.Shield, t); Face = Vector3.Lerp(a.Face, b.Face, t).normalized;
        }
    }

    public enum Bone { Hips, Spine, Chest, Neck, Head, ArmL, ForeL, HandL, ArmR, ForeR, HandR, LegL, ShinL, FootL, LegR, ShinR, FootR }

    /// <summary>
    /// Where every bone of a fighter is. The knife is tested against these same bones, and the picture is made from them,
    /// so what looks like a hit is one. The lengths are the model's: see bones() in Art/CrashTest/people.py.
    /// </summary>
    public sealed class Pose
    {
        public const int Bones = 17;
        public const float UpperArm = 0.289f, LowerArm = 0.2534f, Thigh = 0.4503f, Shin = 0.4115f, HalfShoulders = 0.185f, HalfHips = 0.1f;
        /// <summary>From the wrist to the middle of what the hand holds, along it and across it.</summary>
        public const float Palm = 0.1f, PalmUp = 0.022f, ShieldPalm = 0.155f;

        public readonly Vector3[] From = new Vector3[Bones], To = new Vector3[Bones], Pole = new Vector3[Bones];
        public Vector3 Eye;
        /// <summary>The middle of the knife's grip, the way the blade points and the way its edge's back faces.</summary>
        public Vector3 Grip, Blade, BladeUp;
        /// <summary>The middle of the shield's front, the way it faces, and its top.</summary>
        public Vector3 Boss, Face, FaceUp;
        public bool HasShield;

        public void Copy(Pose p)
        {
            p.From.CopyTo(From, 0); p.To.CopyTo(To, 0); p.Pole.CopyTo(Pole, 0);
            Eye = p.Eye; Grip = p.Grip; Blade = p.Blade; BladeUp = p.BladeUp; Boss = p.Boss; Face = p.Face; FaceUp = p.FaceUp; HasShield = p.HasShield;
        }

        public Vector3 Tip => Grip + Blade * Rules.Blade;
        /// <summary>Where the blade leaves the hand.</summary>
        public Vector3 Heel => Grip + Blade * 0.06f;

        static Vector3 Tilt(Vector3 up, Vector3 way, float degrees) => up * Mathf.Cos(degrees * Mathf.Deg2Rad) + way * Mathf.Sin(degrees * Mathf.Deg2Rad);

        void Set(Bone b, Vector3 from, Vector3 to, Vector3 pole) { From[(int)b] = from; To[(int)b] = to; Pole[(int)b] = Geo.Square(pole, (to - from).normalized); }

        /// <summary>Two bones from a towards c, bending towards the pole. Gives back the joint, and where the end really gets to.</summary>
        static Vector3 Bend(Vector3 a, Vector3 c, float upper, float lower, Vector3 pole, out Vector3 end)
        {
            var d = c - a;
            float m = Mathf.Max(1e-4f, d.magnitude), reach = Mathf.Clamp(m, Mathf.Abs(upper - lower) + 0.01f, (upper + lower) * 0.998f);
            d /= m;
            end = a + d * reach;
            float along = (upper * upper - lower * lower + reach * reach) / (2f * reach), out_ = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            return a + d * along + Geo.Square(pole, d) * out_;
        }

        public void Take(Fighter f, float time)
        {
            float yaw = f.Yaw * Mathf.Deg2Rad;
            Vector3 up = Vector3.up, ahead = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw)), right = new Vector3(ahead.z, 0f, -ahead.x);
            var at = new Vector3(f.At.x, 0f, f.At.y);
            float low = Geo.Ease(f.Low), lunge = f.Lunge, hand = f.KnifeHand, fall = f.Fall;
            bool kneels = f.Kneels || fall > 0f;
            float speed = f.Going.magnitude, moving = Mathf.Clamp01(speed / 0.9f);
            var way = speed > 0.05f ? new Vector3(f.Going.x, 0f, f.Going.y) / speed : ahead;

            // Which foot carries the weight, and how badly it likes to.
            float phase = f.Stride, onRight = Mathf.Max(0f, Mathf.Cos(phase)), onLeft = Mathf.Max(0f, -Mathf.Cos(phase));
            float dip = (0.075f * (Mathf.Min(1f, f.LegR) * onRight + Mathf.Min(1f, f.LegL) * onLeft) + 0.012f * Mathf.Abs(Mathf.Sin(phase))) * moving;
            float breath = Mathf.Sin(time * 1.9f + hand) * 0.004f;

            // Trunk.
            float hipsAt = Mathf.Lerp(0.92f, 0.56f, low);
            if (kneels) hipsAt = Mathf.Min(hipsAt, Mathf.Lerp(0.5f, 0.47f, low));
            // A stumble: down on one knee nearly, and up again.
            float trip = kneels ? 0f : Geo.Ease(f.Stumble / 0.4f);
            hipsAt += breath - dip - 0.05f * lunge - 0.17f * trip * (1f - 0.6f * low);
            float lean = 5f + 13f * low + 15f * lunge + (f.Sprinting ? 6f : 0f) - 7f * f.Flinch + 17f * trip;
            // Low jabs bend the back further.
            lean += Mathf.Clamp(-f.AimPitch - 25f, 0f, 30f) * 0.55f * lunge;
            float side = (Mathf.Min(1f, f.LegR) * onRight - Mathf.Min(1f, f.LegL) * onLeft) * 7f * moving;
            float twist = Mathf.Lerp(20f, -36f, lunge) * hand + 8f * f.Guard * hand + 10f * f.Flinch;
            var hips = at + up * hipsAt + ahead * (0.13f * lunge - 0.03f + 0.02f * low - 0.05f * f.Flinch) + right * side * 0.004f;
            if (fall > 0f)
            {
                // Onto the knees, then over backwards on one side.
                float drop = Geo.Ease(fall * 2f), over = Geo.Ease(fall * 2f - 0.9f);
                hips = at + up * Mathf.Lerp(hipsAt, 0.46f, drop); hips.y = Mathf.Lerp(hips.y, 0.14f, over);
                hips -= ahead * 0.12f * over;
                lean = Mathf.Lerp(lean, 24f, drop); lean = Mathf.Lerp(lean, -84f, over);
                side = Mathf.Lerp(side, 14f, over); twist *= 1f - over;
            }
            Vector3 tilted = Tilt(up, right, side);
            Vector3 d0 = Tilt(tilted, ahead, lean * 0.5f), d1 = Tilt(tilted, ahead, lean * 0.9f), d2 = Tilt(tilted, ahead, lean * 1.12f);
            float look = Mathf.Clamp(f.Pitch, -60f, 50f) * (1f - Mathf.Clamp01(fall * 2f));
            Vector3 d3 = Tilt(tilted, ahead, lean * 0.8f - look * 0.25f), d4 = Tilt(tilted, ahead, Mathf.Lerp(-look * 0.75f, lean, Mathf.Clamp01(fall * 2f)));
            // The front of something that leans this much and has this share of the twist. Always square to it, also flat on the floor.
            var level = Vector3.Cross(tilted, ahead);
            Vector3 Facing(float bent, float part) { float a = twist * part * Mathf.Deg2Rad; return Tilt(ahead, tilted, -lean * bent) * Mathf.Cos(a) + level * Mathf.Sin(a); }
            Vector3 hipsFront = Facing(0.5f, 0.35f), chestFront = Facing(1.12f, 1f);
            Vector3 spine = hips + d0 * 0.1f, chest = spine + d1 * 0.19f, neck = chest + d2 * 0.23f, head = neck + d3 * 0.1f;
            Set(Bone.Hips, hips, spine, hipsFront); Set(Bone.Spine, spine, chest, Facing(0.9f, 0.65f)); Set(Bone.Chest, chest, neck, chestFront);
            Set(Bone.Neck, neck, head, Facing(0.8f, 0.45f)); Set(Bone.Head, head, head + d4 * 0.2f, ahead);
            var front = Pole[(int)Bone.Head];
            Eye = head + d4 * 0.085f + front * 0.085f;

            // Legs. The foot on the shield's side leads.
            var hipSide = Vector3.Cross(d0, hipsFront);
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? 1f : -1f, hurt = Mathf.Min(1f, k == 0 ? f.LegR : f.LegL), p = phase + (k == 0 ? Mathf.PI : 0f);
                bool lost = hurt >= 1f;
                var hip = hips - d0 * 0.03f + hipSide * (s * HalfHips);
                float lead = -s * hand * Mathf.Lerp(0.17f, 0.22f, low) + 0.2f * lunge * (-s * hand > 0f ? 1f : -0.2f);
                float swing = 0.3f * Mathf.Clamp01(speed / 2.2f) * (1f - 0.45f * hurt), lift = Mathf.Max(0f, Mathf.Cos(p)) * 0.09f * moving * (1f - 0.75f * hurt);
                var foot = at + right * (s * 0.135f) + ahead * (lead * (1f - 0.35f * moving)) + way * (Mathf.Sin(p) * swing * moving);
                float turned = s * 12f + (-s * hand > 0f ? 0f : s * 24f), sole = 0f;
                if (lost && !kneels) { foot = at + right * (s * 0.16f) - way * (0.22f * moving) - ahead * 0.06f + way * (Mathf.Sin(p) * 0.1f * moving); lift = 0f; turned = s * 38f; }
                sole = -28f * Mathf.Max(0f, -Mathf.Sin(p)) * moving * (1f - low);
                var ankle = foot + up * (0.09f + lift);
                var knee = ahead * 1f + right * (s * 0.22f) + up * 0.1f;
                if (kneels)
                {
                    float shuffle = Mathf.Sin(p) * 0.09f * moving;
                    ankle = at + right * (s * 0.14f) - ahead * (0.3f - shuffle) + up * 0.08f;
                    knee = ahead - up * 0.6f + right * (s * 0.12f);
                    turned = s * 8f; sole = -62f;
                    if (fall > 0.45f)
                    {
                        float over = Geo.Ease(fall * 2f - 0.9f);
                        ankle = Vector3.Lerp(ankle, hips + ahead * 0.62f + right * (s * 0.2f - 0.05f) - up * 0.06f, over);
                        knee = Vector3.Lerp(knee, up + right * s * 0.5f, over); sole = Mathf.Lerp(sole, 40f, over);
                    }
                }
                var bend = Bend(hip, ankle, Thigh, Shin, knee, out var end);
                float ty = turned * Mathf.Deg2Rad;
                Vector3 toes = ahead * Mathf.Cos(ty) + right * Mathf.Sin(ty), ball = Tilt(toes, up, -21f + sole);
                Bone leg = k == 0 ? Bone.LegR : Bone.LegL;
                Set(leg, hip, bend, Vector3.Lerp(knee, bend - (hip + end) * 0.5f, 0.98f)); Set(leg + 1, bend, end, Pole[(int)leg]); Set(leg + 2, end, end + ball * 0.18f, Tilt(up, toes, 21f));
            }

            // Arms.
            var across = Vector3.Cross(d2, chestFront);
            Vector3 yoke = chest + d2 * 0.18f - chestFront * 0.005f;
            HasShield = f.HasShield;
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? 1f : -1f;
                var shoulder = yoke + across * (s * HalfShoulders);
                bool knife = s == hand, lost = (k == 0 ? f.ArmR : f.ArmL) >= 1f;
                Bone arm = k == 0 ? Bone.ArmR : Bone.ArmL;
                Vector3 wrist, pole = Vector3.zero, along, over;
                if (fall > 0f) lost = true;
                if (lost)
                {
                    // It just hangs there.
                    var hang = (-up + right * (s * 0.16f) - new Vector3(f.Going.x, 0f, f.Going.y) * 0.07f + ahead * (0.1f * Mathf.Sin(phase + k)) * moving).normalized;
                    if (fall > 0.45f) hang = Vector3.Lerp(hang, (right * s - up * 0.25f).normalized, Geo.Ease(fall * 2f - 0.9f)).normalized;
                    wrist = shoulder + hang * 0.53f; pole = -ahead + right * s * 0.3f; along = hang; over = ahead;
                    if (knife) { Blade = along; BladeUp = over; }
                }
                else if (knife)
                {
                    Blade = f.Turned(f.Blade).normalized; BladeUp = Geo.Square(up + right * (s * 0.25f), Blade);
                    Grip = f.Out(f.Knife);
                    along = Blade; over = BladeUp;
                    wrist = Grip - Blade * Palm - BladeUp * PalmUp;
                }
                else if (f.HasShield)
                {
                    Face = f.Turned(f.Face).normalized; FaceUp = Geo.Square(up, Face);
                    Boss = f.Out(f.Shield);
                    along = Face; over = FaceUp;
                    wrist = Boss - Face * ShieldPalm;
                }
                else
                {
                    // Nothing in it: kept up in front of the chest.
                    along = Tilt(ahead, up, 48f); over = Geo.Square(up - ahead, along);
                    wrist = at + up * (hipsAt + 0.32f) + right * (s * 0.17f) + ahead * (0.3f + 0.1f * lunge);
                }
                if (!lost)
                {
                    // The elbow points down behind an arm that reaches ahead, and back behind one that reaches down: never along it.
                    var reach = (wrist - shoulder).normalized;
                    pole = right * (s * 0.55f) - up * (0.15f + 0.8f * Mathf.Max(0f, Vector3.Dot(reach, ahead))) - ahead * (0.35f + 0.9f * Mathf.Max(0f, -reach.y));
                }
                var elbow = Bend(shoulder, wrist, UpperArm, LowerArm, pole, out var end);
                Set(arm, shoulder, elbow, elbow - (shoulder + end) * 0.5f); Set(arm + 1, elbow, end, Pole[(int)arm]); Set(arm + 2, end, end + along * Palm, over);
                // An arm that is too short brings the knife or shield with it.
                if (knife) Grip = end + Blade * Palm + BladeUp * PalmUp;
                else if (f.HasShield && !lost) Boss = end + Face * ShieldPalm;
                else if (f.HasShield) { Face = along; FaceUp = over; Boss = end + Face * ShieldPalm; }
            }
        }

        /// <summary>A place on a bone, by the bone's own directions: across it, along it, and the way it bends.</summary>
        public Vector3 Local(int bone, Vector3 world)
        {
            Vector3 along = (To[bone] - From[bone]).normalized, pole = Pole[bone], across = Vector3.Cross(along, pole), d = world - From[bone];
            return new Vector3(Vector3.Dot(d, across), Vector3.Dot(d, along), Vector3.Dot(d, pole));
        }
        public Vector3 World(int bone, Vector3 local)
        {
            Vector3 along = (To[bone] - From[bone]).normalized, pole = Pole[bone];
            return From[bone] + Vector3.Cross(along, pole) * local.x + along * local.y + pole * local.z;
        }

        // ---------------------------------------------------------------- the shape a knife meets

        struct Bar { public Bone Bone; public Part Part; public float From, To, Side, R; }
        /// <summary>Round bars, on the bones. Side: they lie across the bone, this far to either side; otherwise along it.</summary>
        static readonly Bar[] Shape =
        {
            new Bar { Bone = Bone.Head, Part = Part.Head, From = 0.07f, To = 0.12f, R = 0.125f }, new Bar { Bone = Bone.Neck, Part = Part.Head, From = 0f, To = 0.1f, R = 0.062f },
            new Bar { Bone = Bone.Chest, Part = Part.Chest, From = 0.15f, Side = 0.11f, R = 0.115f }, new Bar { Bone = Bone.Chest, Part = Part.Chest, From = 0.03f, Side = 0.075f, R = 0.128f },
            new Bar { Bone = Bone.Spine, Part = Part.Belly, From = 0.1f, Side = 0.05f, R = 0.125f }, new Bar { Bone = Bone.Hips, Part = Part.Belly, From = 0.02f, Side = 0.07f, R = 0.125f },
            new Bar { Bone = Bone.ArmR, Part = Part.ArmR, From = 0.02f, To = UpperArm, R = 0.06f }, new Bar { Bone = Bone.ForeR, Part = Part.ArmR, From = 0f, To = LowerArm, R = 0.049f }, new Bar { Bone = Bone.HandR, Part = Part.ArmR, From = 0.02f, To = 0.1f, R = 0.047f },
            new Bar { Bone = Bone.ArmL, Part = Part.ArmL, From = 0.02f, To = UpperArm, R = 0.06f }, new Bar { Bone = Bone.ForeL, Part = Part.ArmL, From = 0f, To = LowerArm, R = 0.049f }, new Bar { Bone = Bone.HandL, Part = Part.ArmL, From = 0.02f, To = 0.1f, R = 0.047f },
            new Bar { Bone = Bone.LegR, Part = Part.LegR, From = 0.06f, To = Thigh, R = 0.082f }, new Bar { Bone = Bone.ShinR, Part = Part.LegR, From = 0f, To = Shin, R = 0.06f }, new Bar { Bone = Bone.FootR, Part = Part.LegR, From = 0.02f, To = 0.16f, R = 0.05f },
            new Bar { Bone = Bone.LegL, Part = Part.LegL, From = 0.06f, To = Thigh, R = 0.082f }, new Bar { Bone = Bone.ShinL, Part = Part.LegL, From = 0f, To = Shin, R = 0.06f }, new Bar { Bone = Bone.FootL, Part = Part.LegL, From = 0.02f, To = 0.16f, R = 0.05f },
        };

        /// <summary>The first part of the body a line goes into, or -1. t: how far along it is, 0 to 1. only: just this bone. slack: how far beside it still counts.</summary>
        public int Touch(Vector3 from, Vector3 to, out float t, out int bone, int only = -1, float slack = 0f)
        {
            int part = -1;
            bone = 0;
            t = 2f;
            foreach (var b in Shape)
            {
                int i = (int)b.Bone;
                if (only >= 0 && i != only) continue;
                Ends(b, out var a, out var c);
                float hit = Geo.Pierce(from, to, a, c, b.R + slack);
                if (hit > 1f || hit >= t) continue;
                t = hit; part = (int)b.Part; bone = i;
            }
            return part;
        }

        void Ends(Bar b, out Vector3 a, out Vector3 c)
        {
            int i = (int)b.Bone;
            Vector3 along = (To[i] - From[i]).normalized;
            a = c = From[i] + along * b.From;
            if (b.Side > 0f) { var across = Vector3.Cross(along, Pole[i]) * b.Side; a -= across; c += across; } else c = From[i] + along * b.To;
        }

        /// <summary>The place on a bone's skin nearest to one just beside it.</summary>
        public Vector3 Skin(int bone, Vector3 at)
        {
            var best = at;
            float least = float.MaxValue;
            foreach (var b in Shape)
            {
                if ((int)b.Bone != bone) continue;
                Ends(b, out var a, out var c);
                var d = c - a;
                var middle = a + d * Mathf.Clamp01(Vector3.Dot(at - a, d) / Mathf.Max(1e-8f, d.sqrMagnitude));
                float far = (at - middle).magnitude;
                if (far - b.R >= least) continue;
                least = far - b.R;
                best = far > b.R ? middle + (at - middle) * (b.R / far) : at;
            }
            return best;
        }

        /// <summary>Where along a line (0 to 1) it runs into the shield, or 2.</summary>
        public float TouchShield(Vector3 from, Vector3 to, float slack = 0f)
        {
            if (!HasShield) return 2f;
            var d = to - from;
            float into = Vector3.Dot(d, Face);
            if (Mathf.Abs(into) < 1e-5f) return 2f;
            float t = Vector3.Dot(Boss - from, Face) / into;
            return t >= 0f && t <= 1f && (from + d * t - Boss).magnitude <= Rules.ShieldSize + slack ? t : 2f;
        }

        /// <summary>The middle of a body part, for whoever wants to aim there.</summary>
        public Vector3 Middle(int part)
        {
            switch ((Part)part)
            {
                case Part.Head: return Vector3.Lerp(From[4], To[4], 0.5f);
                case Part.Chest: return Vector3.Lerp(From[2], To[2], 0.45f);
                case Part.Belly: return Vector3.Lerp(From[1], To[1], 0.3f);
                case Part.ArmR: return Vector3.Lerp(From[8], To[8], 0.7f);
                case Part.ArmL: return Vector3.Lerp(From[5], To[5], 0.55f);
                case Part.LegR: return Vector3.Lerp(From[14], To[14], 0.75f);
                default: return Vector3.Lerp(From[11], To[11], 0.75f);
            }
        }
    }
}
