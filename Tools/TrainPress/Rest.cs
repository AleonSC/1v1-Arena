// What Last Train needs of the rest of the game.
using System.Collections.Generic;
using Train.Sim;
using UnityEngine;

public static class Make
{
    public static readonly Color[] PlayerColors = { new Color(1f, 0.36f, 0.32f), new Color(0.28f, 0.62f, 1f) };
    public static readonly Material LitBase = new Material(new Shader());
    public static Color Hex(string hex) { int c = System.Convert.ToInt32(hex.Substring(1), 16); return new Color((c >> 16) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f); }
    public static string PlayerName(int p) => p == 1 && Bot.Active ? "Bot" : "Player " + (p + 1);
    public static Camera Cam(Transform parent, string name, Color sky) { var go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<PostFx>(); return go.AddComponent<Camera>(); }
}
public sealed class PostFx : MonoBehaviour { }
public static class Fx { public static void Shake(Camera c, float amount) { } }
public static class Bot { public static bool Active; }
public static class GameManager
{
    public static bool Split;
    public static int LocalPlayer = 0;
    public static Rect? ViewportFor(int p) => Split ? new Rect(p * 0.5f, 0f, 0.5f, 1f) : p == LocalPlayer ? new Rect(0f, 0f, 1f, 1f) : (Rect?)null;
}
public static class Controls
{
    public static bool SoloMachine = true, Pad;
    public static bool OnPad(int player) => Pad;
    public static readonly Dictionary<string, string> Moved = new Dictionary<string, string>();
    public static string Say(string keys) => Moved.TryGetValue(keys, out string now) ? now : keys;
}
public static class UI
{
    public static float Scale => Screen.height / 1080f;
    public static float W => Screen.width / Scale;
    public const float H = 1080f;
    public static readonly Color Muted = new Color(0.72f, 0.75f, 0.83f), Ink = new Color(0.07f, 0.08f, 0.11f);
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
    public static float Pulse(float speed = 4f) => 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed);
    public static void Fill(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }
}

namespace Train
{
    public sealed class TrainAudio { public TrainAudio(GameObject on) { } public void React(TrainState s, Moment m) { } public void Update(TrainState s, float dark, float dt) { } }
}
