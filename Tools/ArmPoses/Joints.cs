using System;
using Den.Sim;
using UnityEngine;

/// <summary>What a shoulder, an elbow and a wrist are doing, in the degrees a doctor would use, and how far past what a body can do that is.</summary>
struct Joints
{
    /// <summary>How far the upper arm is rolled: above 0 outwards (as in holding a tray), below 0 inwards (as in a hand on the back).</summary>
    public float Roll;
    /// <summary>The upper arm from the chest: how far back behind the body, and how far across the chest.</summary>
    public float Back, Across;
    /// <summary>Elbow, 0 is straight.</summary>
    public float Elbow;
    /// <summary>Straight up: how far the forearm folds the wrong way. Below 0: they aren't.</summary>
    public float High;
    /// <summary>The hand on its forearm: turned (0: the thumb up), bent any way.</summary>
    public float Turn, Wrist;

    public static Vector3 Mirror(Vector3 v, int side) => side == 0 ? v : new Vector3(-v.x, v.y, v.z); // everybody as a left arm: out is -x
    static float Twist(Quaternion q, Vector3 axis) { float d = q.x * axis.x + q.y * axis.y + q.z * axis.z; float a = 2f * Mathf.Atan2(d, q.w) * Mathf.Rad2Deg; return a > 180f ? a - 360f : a < -180f ? a + 360f : a; }

    public static Joints Of(Stance s, int side)
    {
        Quaternion chest = Quaternion.Inverse(s.Turn[(int)Limb.Chest]), upper = s.Turn[(int)Limb.ArmL + side], fore = s.Turn[(int)Limb.ForeL + side], hand = s.Turn[(int)Limb.HandL + side];
        Vector3 d = Mirror(chest * (upper * Vector3.down), side), f = Mirror(chest * (upper * Vector3.forward), side);
        var j = new Joints { Back = Mathf.Asin(Mathf.Clamp(-d.z, -1f, 1f)) * Mathf.Rad2Deg, Across = Mathf.Asin(Mathf.Clamp(d.x, -1f, 1f)) * Mathf.Rad2Deg };
        // Without any roll: the shortest way there from hanging down
        Vector3 c = Vector3.Cross(Vector3.down, d); float w = 1f + Vector3.Dot(Vector3.down, d), n = Mathf.Sqrt(c.sqrMagnitude + w * w);
        Vector3 none = n < 1e-3f ? Vector3.forward : new Quaternion(c.x / n, c.y / n, c.z / n, w / n) * Vector3.forward;
        j.Roll = Mathf.Atan2(Vector3.Dot(Vector3.Cross(none, f), d), Vector3.Dot(none, f)) * Mathf.Rad2Deg;
        // Nearly straight up there are two ways to have got there, and roll says little: a forearm folds down behind the head or over it, not away from it
        j.High = d.y > 0.82f ? Mathf.Max(0f, Vector3.Angle(f, new Vector3(1f, 0f, -1f)) - 100f) : -1f;
        j.Elbow = Vector3.Angle(upper * Vector3.down, fore * Vector3.down);
        Quaternion q = Quaternion.Inverse(fore) * hand;
        j.Turn = Twist(q, Vector3.up) * (side == 0 ? 1f : -1f);
        j.Wrist = Vector3.Angle(q * Vector3.down, Vector3.down);
        return j;
    }

    static float Past(float v, float low, float high) => Mathf.Max(0f, Mathf.Max(low - v, v - high));
    public float ShoulderOff => (High >= 0f ? High : Past(Roll, -80f, 90f)) + Past(Back, -180f, 50f) + Past(Across, -180f, 45f);
    public float WristOff => Past(Turn, -85f, 85f) + Past(Wrist, 0f, 65f);
    public override string ToString() => $"roll {Roll,5:0} back {Back,4:0} across {Across,4:0} elbow {Elbow,4:0} turn {Turn,5:0} wrist {Wrist,4:0}  past: {ShoulderOff,4:0} {WristOff,4:0}";
}
