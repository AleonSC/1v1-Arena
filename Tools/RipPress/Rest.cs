// Of the rest of the game: what stands in for it here.
using System.Collections.Generic;
using UnityEngine;

/// <summary>Numbers and names, as they go into the file.</summary>
public static class Written
{
    public static float[] Of(Vector4 v) => new[] { v.x, v.y, v.z, v.w };
    public static float[] Of(Vector3 v) => new[] { v.x, v.y, v.z };
    public static float[] Of(Matrix4x4 m) => new[] { m.m00, m.m01, m.m02, m.m03, m.m10, m.m11, m.m12, m.m13, m.m20, m.m21, m.m22, m.m23 };
    public static string Name(Texture t) => t is Texture2D p ? p.Name : ((RenderTexture)t).Name;
}

public static class Make
{
    public const int HeldLayer = 1;
    public static readonly Color[] PlayerColors = { new Color(1.00f, 0.36f, 0.32f), new Color(0.28f, 0.62f, 1.00f) };
    public static readonly int[] Seats = { 0, 1 };
    public static readonly Material LitBase = new Material(new Shader { name = "none" });
    public static string PlayerName(int p) => p == 1 && Bot.Active ? "Bot" : "Player " + (p + 1);
    public static Light Sun(Transform parent, Color c, float strength, Vector3 euler)
    {
        var go = new GameObject("Sun"); go.transform.SetParent(parent, false); go.transform.rotation = Quaternion.Euler(euler);
        var l = go.AddComponent<Light>(); l.type = LightType.Directional; l.color = c; l.intensity = strength; l.shadows = LightShadows.Soft; l.shadowStrength = 0.8f;
        return l;
    }
    public static Camera Cam(Transform parent, string name, Color back)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        var c = go.AddComponent<Camera>(); c.backgroundColor = back; c.allowHDR = true; go.AddComponent<PostFx>();
        return c;
    }
}
public class PostFx : MonoBehaviour { public static bool On = true; }
public static class Bot { public static bool Active; public static float Skill = 0.8f; }
public static class GameManager
{
    public static readonly Den.Sim.Outfit[] Worn = { Den.Sim.Locker.First(0), Den.Sim.Locker.First(1) };
    public static Den.Sim.Outfit Dressed(int player) => Worn[player];
    public static int LocalPlayer => 0;
}
public enum Sound { Click }
public static class Sfx { public static void PlayLocal(Sound s, float a = 1f, float b = 1f) { } }
public static class Controls
{
    public static bool OnPad;
    public static string Say(string keys) => keys;
    public static string Say(string keys, string pad) => OnPad ? pad : keys;
}
namespace Den { public static class DenWormhole { public static void Reset() { } } }
