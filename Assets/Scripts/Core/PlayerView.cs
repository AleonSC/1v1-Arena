using UnityEngine;

/// <summary>
/// Put on a camera that shows one player's own view (first person). Decides whether it appears:
/// full screen for whoever plays at this machine, hidden for the bot or the remote player. The online joiner applies the same rule (see Mirror).
/// </summary>
[RequireComponent(typeof(Camera))]
public class PlayerView : MonoBehaviour
{
    public int Player;
    /// <summary>Multiplies look input: below 1 while zoomed in. Sent to the joiner, who predicts its own look.</summary>
    public float LookScale = 1f;
    /// <summary>A film with a camera of its own is on, so there's no need to draw what anybody sees.</summary>
    public static bool Shut;
    Camera cam;

    void Awake() => cam = GetComponent<Camera>();

    void LateUpdate()
    {
        var r = GameManager.ViewportFor(Player);
        cam.enabled = r.HasValue && !Shut;
        if (r.HasValue) cam.rect = r.Value;
    }
}
