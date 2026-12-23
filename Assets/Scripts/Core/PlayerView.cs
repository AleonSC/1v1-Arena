using UnityEngine;

/// <summary>
/// Put on a camera that shows one player's own view (first person). Decides where it appears:
/// split screen when both players share this machine, full screen for this machine's only human,
/// hidden for the bot or the remote player. The online joiner applies the same rule (see Mirror).
/// </summary>
[RequireComponent(typeof(Camera))]
public class PlayerView : MonoBehaviour
{
    public int Player;
    /// <summary>Multiplies look input: below 1 while zoomed in. Sent to the joiner, who predicts its own look.</summary>
    public float LookScale = 1f;
    Camera cam;

    void Awake() => cam = GetComponent<Camera>();

    void LateUpdate()
    {
        var r = GameManager.ViewportFor(Player);
        cam.enabled = r.HasValue;
        if (r.HasValue) cam.rect = r.Value;
    }
}
