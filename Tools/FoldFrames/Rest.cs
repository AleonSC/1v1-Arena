// What Updraft's HUD needs of the rest of the game.
using UnityEngine;

public enum Sound { Click }
public class PostFx : MonoBehaviour { }
public static class Sfx { public static void PlayLocal(Sound s, float loud = 1f, float pitch = 1f) { } }
public static class NetSession { public static bool Watching; }
public static class Make
{
    public static readonly Color[] PlayerColors = { new Color(1.00f, 0.36f, 0.32f), new Color(0.28f, 0.62f, 1.00f) };
    public static string PlayerName(int p) => "Player " + (p + 1);
}
public static class Controls
{
    public static bool OnPad;
    public static string Say(string keys) => keys;
    public static string Say(string keys, string pad) => OnPad ? pad : keys;
}
namespace Den.Sim { public enum Food : byte { None } }
namespace Fold
{
    /// <summary>One camera, behind the plane that is watched.</summary>
    public sealed class FoldView
    {
        readonly Camera cam = new GameObject("Eye").AddComponent<Camera>();
        public int Watched;
        public Camera Eye(int p) => cam;
        public void Look(Sim.Game game)
        {
            var body = game.Planes[Watched].Body;
            var ahead = new Vector3(body.Vel.x, 0f, body.Vel.z);
            ahead = ahead.sqrMagnitude < 0.01f ? Vector3.forward : ahead.normalized;
            cam.fieldOfView = 62f;
            cam.transform.SetPositionAndRotation(body.At - ahead * 3f + Vector3.up * 1.2f, Quaternion.LookRotation(ahead * 5f - Vector3.up * 0.7f));
        }
    }
}
