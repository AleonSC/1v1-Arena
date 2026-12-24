using UnityEngine;

/// <summary>
/// A person (or robot) in the sniper and archery duels, put together from stiff parts that this class moves:
/// legs that walk and crouch by themselves, a body that folds, and arms that swing or hold something.
/// Origin: between the feet. The parts are sculpted by FigureArt.
/// </summary>
public class Figure : MonoBehaviour
{
    public enum Costume { Sniper, Archer, Robot, Squire }
    public enum Part { Torso, Head, Thigh, Shin, UpperArm, Forearm }

    public const float HipHeight = 0.92f, HipHalf = 0.1f, ThighLength = 0.42f, ShinLength = 0.42f, Ankle = 0.08f;
    public const float ShoulderHeight = 1.42f, ShoulderHalf = 0.215f, UpperArmLength = 0.29f, ForearmLength = 0.3f, NeckHeight = 1.5f;
    const float CrouchedHip = 0.36f, CrouchDrop = 0.8f, Stride = 1.5f;

    /// <summary>0 = standing, 1 = crouching.</summary>
    public float Crouch;
    /// <summary>Degrees the shoulders are turned to the right, so the left one leads: how people hold a rifle or a bow.</summary>
    public float Twist;
    /// <summary>Head and shoulders: comes down when crouching. Hang whatever the hands hold from here.</summary>
    public Transform Upper { get; private set; }
    /// <summary>Turned up and down by whoever this is.</summary>
    public Transform Head { get; private set; }
    /// <summary>What each hand reaches for (left, right). Without one, the arm swings along with the walk.</summary>
    public readonly Transform[] Grips = new Transform[2];

    readonly Transform[] thighs = new Transform[2], shins = new Transform[2], uppers = new Transform[2], forearms = new Transform[2];
    Transform torso;
    Vector3 last, pace;
    float phase;

    /// <summary>Which of FigureArt's parts this is, as an ArtModel argument.</summary>
    public static int Code(Costume costume, Part part, int player) => (int)costume << 4 | (int)part << 1 | player;

    /// <summary>
    /// owner: the player whose own camera must not see this body, or -1. Their view still shows its shadow.
    /// </summary>
    public static Figure Build(Transform body, Costume costume, int player, int owner = -1)
    {
        var f = body.gameObject.AddComponent<Figure>();
        Transform Add(Transform parent, Part part, Vector3 at)
        {
            var t = new GameObject(part.ToString()).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            Show(t, Art.Limb, Code(costume, part, player), owner);
            return t;
        }
        f.Upper = new GameObject("Upper").transform;
        f.Upper.SetParent(body, false);
        f.torso = Add(body, Part.Torso, new Vector3(0, HipHeight, 0));
        f.Head = Add(f.Upper, Part.Head, new Vector3(0, NeckHeight, 0));
        for (int s = 0; s < 2; s++)
        {
            f.thighs[s] = Add(body, Part.Thigh, Vector3.zero);
            f.shins[s] = Add(body, Part.Shin, Vector3.zero);
            f.uppers[s] = Add(f.Upper, Part.UpperArm, Vector3.zero);
            f.forearms[s] = Add(f.Upper, Part.Forearm, Vector3.zero);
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
        float hip = Mathf.Lerp(HipHeight, CrouchedHip, Crouch) - 0.025f * walking * Mathf.Abs(Mathf.Sin(phase));
        float speed = pace.magnitude, reach = Mathf.Min(0.12f + speed * 0.09f, 0.42f) * walking;
        var way = speed > 0.05f ? pace / speed : Vector3.forward;
        Upper.localPosition = Vector3.down * (CrouchDrop * Crouch + 0.02f * walking * Mathf.Abs(Mathf.Sin(phase)));
        var turn = Quaternion.Euler(0, Twist, 0);
        torso.localPosition = new Vector3(0, hip, 0);
        torso.localRotation = turn;
        float neck = NeckHeight + Upper.localPosition.y;
        torso.localScale = new Vector3(1f, Mathf.Max(0.3f, (neck - hip) / (NeckHeight - HipHeight)), 1f + 0.12f * Crouch);

        for (int s = 0; s < 2; s++)
        {
            float side = s == 0 ? -1f : 1f, t = phase + s * Mathf.PI;
            var rest = new Vector3(side * Mathf.Lerp(0.12f, 0.2f, Crouch), Ankle, side * Mathf.Lerp(-0.05f, -0.2f, Crouch) + 0.02f);
            var foot = Vector3.Lerp(rest, new Vector3(side * 0.11f, Ankle, 0f), walking) + way * (Mathf.Sin(t) * reach) + Vector3.up * (Mathf.Max(0f, Mathf.Cos(t)) * 0.13f * walking);
            Bend(thighs[s], shins[s], turn * new Vector3(side * HipHalf, 0, 0) + Vector3.up * hip, foot, new Vector3(side * (0.12f + 0.3f * Crouch), 0, 1f), ThighLength, ShinLength);

            var shoulder = turn * new Vector3(side * ShoulderHalf, ShoulderHeight, 0f);
            Vector3 hand;
            var elbow = new Vector3(side * 0.6f, -1f, -0.35f);
            if (Grips[s] != null) hand = Upper.InverseTransformPoint(Grips[s].position);
            else hand = shoulder + new Vector3(side * 0.07f, -0.53f, 0.08f - Mathf.Sin(t) * 0.24f * walking);
            Bend(uppers[s], forearms[s], shoulder, hand, elbow, UpperArmLength, ForearmLength);
        }
    }

    /// <summary>
    /// Points two parts, joined at the knee or elbow, from one place to another. Both hang down their own -Y with
    /// their front along +Z. `knee`: the way the joint sticks out. They stretch a little to reach what's too far.
    /// </summary>
    static void Bend(Transform a, Transform b, Vector3 from, Vector3 to, Vector3 knee, float la, float lb)
    {
        var d = to - from;
        float stretch = Mathf.Clamp(d.magnitude / ((la + lb) * 0.985f), 1f, 1.25f);
        a.localScale = b.localScale = new Vector3(1f, stretch, 1f);
        la *= stretch; lb *= stretch;
        float length = Mathf.Clamp(d.magnitude, Mathf.Abs(la - lb) + 0.01f, (la + lb) * 0.999f);
        var way = d.normalized;
        knee = Vector3.ProjectOnPlane(knee, way).normalized;
        float along = (la * la - lb * lb + length * length) / (2f * length), out_ = Mathf.Sqrt(Mathf.Max(0f, la * la - along * along));
        var joint = from + way * along + knee * out_;
        var end = from + way * length;
        a.localPosition = from;
        a.localRotation = Hang(joint - from, knee);
        b.localPosition = joint;
        b.localRotation = Hang(end - joint, knee);
    }

    static Quaternion Hang(Vector3 down, Vector3 front) => Quaternion.LookRotation(Vector3.ProjectOnPlane(front, down).normalized, -down);
}
