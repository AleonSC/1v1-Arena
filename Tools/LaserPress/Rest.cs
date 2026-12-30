// What the view of Laser Tag needs of the rest of the game: see Stand.cs in ApexPress.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class Make
{
    public static Camera Cam(Transform parent, string name, Color back) { var go = new GameObject(name); go.transform.SetParent(parent, false); var c = go.AddComponent<Camera>(); c.backgroundColor = back; go.AddComponent<PostFx>(); return c; }
}
public sealed class PlayerView : MonoBehaviour { public int Player; }
public static class GameManager { public static int LocalPlayer; }
public static class NetSession { public static bool Watching; }
public struct FpsInput { public Vector2 Move, Look; public bool Fire, JumpHeld, Crouch, Duck; }
public static class UI { public static readonly List<object[]> Drawn = new List<object[]>(); }
namespace UnityEngine { public sealed class AudioClip : Object { public static AudioClip Create(string name, int samples, int channels, int rate, bool stream) => new AudioClip(); public void SetData(float[] v, int at) { } } }
