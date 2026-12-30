using UnityEngine;

/// <summary>
/// A person (or robot) in the sniper and archery duels, put together from stiff parts that this class moves:
/// legs that walk and crouch by themselves, a body that folds, and arms that swing or hold something.
/// In the archery duel there are no arms to see: the hands float where the arms would have them.
/// Origin: between the feet. The parts are sculpted by FigureArt.
/// </summary>
public class Figure : MonoBehaviour
{
    public enum Costume { Sniper, Archer, Robot, Squire }
    public enum Part { Torso, Head, Thigh, Shin, Foot, UpperArm, Forearm, Hand }

    public const float HipHeight = 0.94f, HipHalf = 0.095f, ThighLength = 0.45f, ShinLength = 0.43f, Ankle = 0.08f;
    public const float ShoulderHeight = 1.445f, ShoulderHalf = 0.195f, UpperArmLength = 0.31f, ForearmLength = 0.27f, NeckHeight = 1.5f;
    const float CrouchedHip = 0.27f, CrouchDrop = 0.8f, Stride = 1.5f, Trunk = NeckHeight - HipHeight;

    /// <summary>0 = standing, 1 = crouching.</summary>
    public float Crouch;
    /// <summary>Degrees the shoulders are turned to the right, so the left one leads: how people hold a rifle or a bow.</summary>
    public float Twist;
    /// <summary>Head and shoulders: comes down when crouching. Hang whatever the hands hold from here.</summary>
    public Transform Upper { get; private set; }
    /// <summary>Turned up and down by whoever this is.</summary>
    public Transform Head { get; private set; }
    /// <summary>
    /// What each hand holds (left, right): a bar through the palm along +Z, which is the thumb's side, with the
    /// knuckles towards -Y and the wrist towards +Y. Without one, the arm swings along with the walk.
    /// </summary>
    public readonly Transform[] Grips = new Transform[2];
    /// <summary>Which way each elbow points while its hand holds something.</summary>
    public readonly Vector3[] Elbows = { new Vector3(-0.6f, -1f, -0.35f), new Vector3(0.6f, -1f, -0.35f) };

    readonly Transform[] thighs = new Transform[2], shins = new Transform[2], feet = new Transform[2], uppers = new Transform[2], forearms = new Transform[2], hands = new Transform[2];
    Transform torso;
    Vector3 last, pace;
    float phase;

    /// <summary>Which of FigureArt's parts this is, as an ArtModel argument.</summary>
    public static int Code(Costume costume, Part part, int player, bool left = false) => (left ? 1 << 8 : 0) | (int)costume << 4 | (int)part << 1 | player;

    /// <summary>
    /// owner: the player whose own camera must not see this body, or -1. Their view still shows its shadow.
    /// </summary>
    public static Figure Build(Transform body, Costume costume, int player, int owner = -1)
    {
        var f = body.gameObject.AddComponent<Figure>();
        bool floats = costume == Costume.Archer || costume == Costume.Squire;
        Transform Add(Transform parent, Part part, Vector3 at, bool left = false)
        {
            var t = new GameObject(part.ToString()).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            if (!floats || part != Part.UpperArm && part != Part.Forearm) Show(t, Art.Limb, Code(costume, part, player, left), owner);
            return t;
        }
        f.Upper = new GameObject("Upper").transform;
        f.Upper.SetParent(body, false);
        f.torso = Add(body, Part.Torso, new Vector3(0, HipHeight, 0));
        f.Head = Add(f.Upper, Part.Head, new Vector3(0, NeckHeight, 0));
        for (int s = 0; s < 2; s++)
        {
            bool left = s == 0;
            f.thighs[s] = Add(body, Part.Thigh, Vector3.zero, left);
            f.shins[s] = Add(body, Part.Shin, Vector3.zero, left);
            f.feet[s] = Add(body, Part.Foot, Vector3.zero, left);
            f.uppers[s] = Add(f.Upper, Part.UpperArm, Vector3.zero, left);
            f.forearms[s] = Add(f.Upper, Part.Forearm, Vector3.zero, left);
            f.hands[s] = Add(f.Upper, Part.Hand, Vector3.zero, left);
        }
        f.last = body.position;
        f.Pose(0f);
        return f;
    }

    /// <summary>A model that everyone but `owner` sees. The owner only gets its shadow.</summary>
    public static ArtModel Show(Transform parent, Art art, int which, int owner)
    {
        if (owner < 0) return ArtModel.Add(parent, art, which);
        ArtModel.Add(parent, art, which, layer: Make.PrivateLayer(owner)).Shadows = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        return ArtModel.Add(parent, art, which, layer: Make.PrivateLayer(1 - owner));
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        var step = transform.InverseTransformDirection(transform.position - last) / dt;
        last = transform.position;
        step.y = 0f;
        if (step.magnitude > 12f) step = Vector3.zero; // moved here in one go
        pace = Vector3.Lerp(pace, step, 1f - Mathf.Exp(-14f * dt));
        phase += dt * Mathf.Max(pace.magnitude, 0.01f) * 2f * Mathf.PI / Stride;
        Pose(Mathf.Clamp01(pace.magnitude / 0.6f));
    }

    void Pose(float walking)
    {
        float bounce = walking * Mathf.Abs(Mathf.Sin(phase)), speed = pace.magnitude, reach = Mathf.Min(0.12f + speed * 0.09f, 0.42f) * walking;
        var way = speed > 0.05f ? pace / speed : Vector3.forward;
        bool holding = Grips[0] != null;
        var turn = Quaternion.Euler(0, Twist, 0);

        // The head stays above the feet. To crouch, the hips drop and move back, and the body leans over the knees.
        Upper.localPosition = Vector3.down * (CrouchDrop * Crouch + 0.02f * bounce);
        var neck = new Vector3(0, NeckHeight + Upper.localPosition.y, 0);
        float hipY = Mathf.Lerp(HipHeight - 0.012f, CrouchedHip + 0.06f * walking, Crouch) - 0.025f * bounce, rise = neck.y - hipY;
        float back = Mathf.Max(holding ? 0.045f : 0f, Mathf.Sqrt(Mathf.Max(0f, Trunk * Trunk - rise * rise)) * Mathf.Clamp01(Crouch * 4f));
        var hips = Quaternion.Euler(0, Twist * 0.35f, 0) * new Vector3(0, 0, -back) + Vector3.up * hipY;
        var spine = Quaternion.FromToRotation(Vector3.up, neck - hips);
        torso.localPosition = hips;
        torso.localRotation = spine * turn;
        torso.localScale = new Vector3(1f, Mathf.Clamp((neck - hips).magnitude / Trunk, 0.8f, 1.2f), 1f);

        for (int s = 0; s < 2; s++)
        {
            float side = s == 0 ? -1f : 1f, t = phase + s * Mathf.PI, lift = Mathf.Max(0f, Mathf.Cos(t)) * walking;

            // Standing, the feet line up with the hips. Crouched, the right knee goes down and that heel comes up.
            var stand = turn * new Vector3(side * 0.13f, 0, 0) + new Vector3(0, Ankle, side * -0.03f);
            var kneel = s == 0 ? new Vector3(-0.15f, Ankle, 0.13f) : new Vector3(0.15f, 0.165f, -0.43f);
            var under = new Vector3(side * Mathf.Lerp(0.1f, 0.13f, Crouch), Ankle, -0.12f * Crouch);
            var foot = Vector3.Lerp(Vector3.Lerp(stand, kneel, Crouch), under, walking) + way * (Mathf.Sin(t) * reach) + Vector3.up * (lift * 0.13f);
            float toes = Mathf.Lerp(Mathf.Lerp(side * 9f + Twist * (s == 0 ? 0.35f : 0.85f), side * 14f, Crouch), side * 5f + Twist * 0.2f, walking);
            float heel = Mathf.Lerp(s == 0 ? 0f : 56f * Crouch, 0f, walking) - Mathf.Sin(t) * lift * 38f * Mathf.Clamp(way.z * 1.5f, -1f, 1f);
            var knee = Quaternion.Euler(0, toes * 0.7f, 0) * new Vector3(side * 0.22f * Crouch, (s == 0 ? 0.3f : -0.35f) * Crouch * (1f - walking), 1f);
            Bend(thighs[s], shins[s], turn * new Vector3(side * HipHalf, 0, 0) + hips, foot, knee, ThighLength, ShinLength, 1f);
            feet[s].localPosition = foot;
            feet[s].localRotation = Quaternion.Euler(heel, toes, 0);

            var shoulder = new Vector3(0, NeckHeight, 0) + spine * (turn * new Vector3(side * ShoulderHalf, ShoulderHeight - NeckHeight, 0f));
            if (Grips[s] != null)
            {
                var hold = Quaternion.Inverse(Upper.rotation) * Grips[s].rotation;
                var palm = new Vector3(FigureArt.Palm.x * side, FigureArt.Palm.y, FigureArt.Palm.z);
                hands[s].localRotation = hold;
                hands[s].localPosition = Upper.InverseTransformPoint(Grips[s].position) - hold * palm;
                Bend(uppers[s], forearms[s], shoulder, hands[s].localPosition, Elbows[s], UpperArmLength, ForearmLength, -1f);
                // Cuffs turn along with the hand.
                var down = hands[s].localPosition - forearms[s].localPosition;
                forearms[s].localRotation = Hang(down, forearms[s].localRotation * Vector3.forward * 0.6f + hold * Vector3.forward);
            }
            else
            {
                var swing = turn * new Vector3(side * 0.065f, -0.565f, 0.06f - Mathf.Sin(t) * 0.24f * walking);
                Bend(uppers[s], forearms[s], shoulder, shoulder + swing, turn * new Vector3(side * 0.5f, 0f, -1f), UpperArmLength, ForearmLength, -1f);
                hands[s].localPosition = shoulder + swing;
                hands[s].localRotation = forearms[s].localRotation * Quaternion.Euler(0, side * -12f, 0);
            }
        }
    }

    /// <summary>
    /// Points two parts, joined at the knee or elbow, from one place to another. Both hang down their own -Y.
    /// `out_`: the way the joint sticks out, which is their front (+Z) for front = 1 and their back for -1.
    /// They stretch a little to reach what's too far.
    /// </summary>
    public static void Bend(Transform a, Transform b, Vector3 from, Vector3 to, Vector3 out_, float la, float lb, float front)
    {
        var d = to - from;
        float stretch = Mathf.Clamp(d.magnitude / ((la + lb) * 0.985f), 1f, 1.25f);
        a.localScale = b.localScale = new Vector3(1f, stretch, 1f);
        la *= stretch; lb *= stretch;
        float length = Mathf.Clamp(d.magnitude, Mathf.Abs(la - lb) + 0.01f, (la + lb) * 0.999f);
        var way = d.normalized;
        out_ = Vector3.ProjectOnPlane(out_, way).normalized;
        float along = (la * la - lb * lb + length * length) / (2f * length), far = Mathf.Sqrt(Mathf.Max(0f, la * la - along * along));
        var joint = from + way * along + out_ * far;
        var end = from + way * length;
        a.localPosition = from;
        a.localRotation = Hang(joint - from, out_ * front);
        b.localPosition = joint;
        b.localRotation = Hang(end - joint, out_ * front);
    }

    public static Quaternion Hang(Vector3 down, Vector3 front) => Quaternion.LookRotation(Vector3.ProjectOnPlane(front, down).normalized, -down);
}
