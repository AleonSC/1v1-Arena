using UnityEngine;

/// <summary>A player's body as the other one sees it. Origin between the feet.</summary>
public class SurvivorBody : MonoBehaviour
{
    const float Hip = 0.95f, Knee = 0.46f, Shin = 0.49f;
    Transform torso, head;
    readonly Transform[] thighs = new Transform[2], shins = new Transform[2];
    float phase, stride, crouch;

    public void Build(Color c)
    {
        c = Make.Shade(c, 0.75f);
        torso = Model.Add(Shape.SurvivorTorso, transform, new Vector3(0, Hip, 0), 0, c).transform;
        head = Model.Add(Shape.SurvivorHead, transform, new Vector3(0, 1.72f, 0), 0, c).transform;
        // Head torch. Too close to the player's own eyes for them to see.
        Model.Add(Shape.Halo, head, new Vector3(0, 0.09f, 0.16f), 0, new Color(0.8f, 0.88f, 1f, 0.6f)).transform.localScale = Vector3.one * 0.32f;
        for (int i = 0; i < 2; i++)
        {
            thighs[i] = Model.Add(Shape.SurvivorThigh, transform, new Vector3(i == 0 ? -0.105f : 0.105f, Hip, 0)).transform;
            shins[i] = Model.Add(Shape.SurvivorShin, thighs[i], new Vector3(0, -Knee, 0)).transform;
        }
    }

    /// <summary>Legs that keep pace with the ground, whichever way the player is going. velocity: in the body's own directions.</summary>
    public void Walk(Vector3 velocity, bool grounded, float pitch)
    {
        float dt = Time.deltaTime, speed = new Vector2(velocity.x, velocity.z).magnitude;
        stride = Mathf.Lerp(stride, grounded ? Mathf.Clamp01(speed / 6f) : 0.35f, 1f - Mathf.Exp(-12f * dt));
        crouch = Mathf.Lerp(crouch, grounded ? 0f : 1f, 1f - Mathf.Exp(-10f * dt));
        float back = velocity.z < -0.5f ? -1f : 1f;
        if (grounded) phase += dt * speed * 2.1f * back;
        float turn = speed > 0.5f ? Mathf.Clamp(Mathf.Atan2(velocity.x * back, Mathf.Abs(velocity.z)) * Mathf.Rad2Deg, -55f, 55f) : 0f, reach = 0f;
        for (int i = 0; i < 2; i++)
        {
            float p = phase + i * Mathf.PI;
            float thigh = -Mathf.Sin(p) * 38f * stride - 8f - crouch * 30f, knee = 10f + Mathf.Max(0f, Mathf.Cos(p)) * 60f * stride + crouch * 45f;
            thighs[i].localRotation = Quaternion.Euler(0, turn, 0) * Quaternion.Euler(thigh, 0, 0);
            shins[i].localRotation = Quaternion.Euler(knee, 0, 0);
            reach = Mathf.Max(reach, Knee * Mathf.Cos(thigh * Mathf.Deg2Rad) + Shin * Mathf.Cos((thigh + knee) * Mathf.Deg2Rad));
        }
        float drop = grounded ? reach - Knee - Shin : 0f; // hips low enough for the lower foot to touch the ground
        for (int i = 0; i < 2; i++) thighs[i].localPosition = new Vector3(i == 0 ? -0.105f : 0.105f, Hip + drop, 0);
        torso.localPosition = new Vector3(0, Hip + drop * 0.6f, 0);
        torso.localRotation = Quaternion.Euler(4f * stride * back - pitch * 0.12f, turn * 0.15f, 0);
        head.localRotation = Quaternion.Euler(-pitch * 0.8f, 0, 0);
    }
}
