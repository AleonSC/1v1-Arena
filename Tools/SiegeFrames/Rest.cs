// What Castle Siege's HUD and hand need of the rest of the game.
using UnityEngine;

public enum Sound { Click, Empty }
public class PostFx : MonoBehaviour { public float Occlusion; public void Set(float a, float b, float c, float d, float e) { } }
public static class Sfx { public static void PlayLocal(Sound s, float loud = 1f, float pitch = 1f) { } }
public static class NetSession { public static bool Watching; }
public static class Make
{
    public static readonly Color[] PlayerColors = { new Color(1.00f, 0.36f, 0.32f), new Color(0.28f, 0.62f, 1.00f) };
    public static string PlayerName(int p) => "Player " + (p + 1);
    public static Camera Cam(Transform root, string name, Color back) { var g = new GameObject(name); g.transform.SetParent(new GameObject("Root").transform, false); g.AddComponent<PostFx>(); var c = g.AddComponent<Camera>(); return c; }
}
public struct Ray { public Vector3 origin, direction; }
public static class Eyes
{
    public static Ray ViewportPointToRay(this Camera c, Vector3 v)
    {
        float t = Mathf.Tan(c.fieldOfView * 0.5f * Mathf.Deg2Rad);
        return new Ray { origin = c.transform.position, direction = c.transform.rotation * new Vector3((v.x * 2f - 1f) * t * c.aspect, (v.y * 2f - 1f) * t, 1f) };
    }
}
/// <summary>The same as in Core/Controls.cs.</summary>
public struct HandInput
{
    public bool HasMouse;
    public Vector2 Mouse, Nudge, Pan;
    public bool Hold, Grab, Cancel, Weapon, View;
    public int Step, Digit, Cross;
    public float Zoom;
}
public static class Controls
{
    public static bool OnPad;
    public static HandInput Next;
    public static HandInput LocalHand(bool cross = false) => Next;
    public static string Say(string keys) => keys;
    public static string Say(string keys, string pad) => OnPad ? pad : keys;
}
public static class SiegeArt { public const float Deep = 1.1f; }
public static class GameArt
{
    /// <summary>The mock-ups' pictures: this only needs to know how big they are, frames.py draws them.</summary>
    public static void SiegeIcon(int tool, Rect r, float alpha)
    {
        byte[] b = System.IO.File.ReadAllBytes(System.IO.Path.Combine(Application.dataPath, "..", "Mockups", "CastleSiege", "pictures", "icons", tool + ".png"));
        float w = b[18] << 8 | b[19], h = b[22] << 8 | b[23], k = Mathf.Min(r.width / w, r.height / h);
        UI.Image(new Rect(r.center.x - w * k / 2f, r.center.y - h * k / 2f, w * k, h * k), Resources.Load<Texture2D>("Icon" + tool), alpha);
    }
}
namespace Den.Sim { public enum Food : byte { None } }
namespace Siege
{
    public sealed class SiegeView
    {
        public readonly SiegeCamera Camera = new SiegeCamera(null);
        public void StopPointing() { }
        public void Point(int weapon, float angle) { }
    }
}
