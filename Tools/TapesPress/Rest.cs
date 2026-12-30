// What the view of Run It Back needs of the rest of the game: see Stand.cs in ApexPress.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class Make
{
    public static Camera Cam(Transform parent, string name, Color back) { var go = new GameObject(name); go.transform.SetParent(parent, false); var c = go.AddComponent<Camera>(); c.backgroundColor = back; go.AddComponent<PostFx>(); return c; }
    public static Light Sun(Transform parent, Color color, float intensity, Vector3 euler) { var go = new GameObject("Sun"); go.transform.SetParent(parent, false); go.transform.rotation = Quaternion.Euler(euler.x, euler.y, euler.z); return go.AddComponent<Light>(); }
    public static string PlayerName(int p) => "Player " + (p + 1);
}
public sealed class PlayerView : MonoBehaviour { public int Player; }
public static class GameManager { public static int LocalPlayer; }
public static class NetSession { public static bool Watching; }
public static class Controls { public static bool OnPad; public static string Say(string keys, string pad) => OnPad ? pad : keys; }
public struct FpsInput { public Vector2 Move, Look; public bool Fire, Jump, JumpHeld, Reload, Aim, Crouch, Duck, Sprint, Extra; }
public static class UI { public static readonly List<object[]> Drawn = new List<object[]>(); }
namespace UnityEngine
{
    public struct RectInt { public int x, y, width, height; public RectInt(int x, int y, int w, int h) { this.x = x; this.y = y; width = w; height = h; } }
    public sealed class AudioClip : Object { public static AudioClip Create(string name, int samples, int channels, int rate, bool stream) => new AudioClip(); public void SetData(float[] v, int at) { } }
}
