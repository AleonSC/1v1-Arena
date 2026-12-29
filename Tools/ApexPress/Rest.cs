// What Apex Rush's view needs of the rest of the game: see Stand.cs.
using System.Collections.Generic;
using System.Linq;

public static class Make
{
    public static UnityEngine.Light Sun(UnityEngine.Transform parent, UnityEngine.Color c, float strength, UnityEngine.Vector3 euler) { var go = new UnityEngine.GameObject("Sun"); go.transform.SetParent(parent, false); return go.AddComponent<UnityEngine.Light>(); }
    public static UnityEngine.Camera Cam(UnityEngine.Transform parent, string name, UnityEngine.Color back) { var go = new UnityEngine.GameObject(name); go.transform.SetParent(parent, false); var c = go.AddComponent<UnityEngine.Camera>(); go.AddComponent<PostFx>(); return c; }
    public static readonly UnityEngine.Color[] PlayerColors = { new UnityEngine.Color(1.00f, 0.36f, 0.32f), new UnityEngine.Color(0.28f, 0.62f, 1.00f) };
    public static string PlayerName(int player) => "PLAYER " + (player + 1);
    public static UnityEngine.Material Unlit(UnityEngine.Color c) => new UnityEngine.Material(new UnityEngine.Shader { name = "" });
    public static int PrivateLayer(int player) => player == 0 ? 2 : 4;
}
public class PlayerView : UnityEngine.MonoBehaviour { public int Player; }
public static class GameManager
{
    /// <summary>Who is looking: 0, 1, or -1 for both on one screen.</summary>
    public static int Who;
    public static UnityEngine.Rect? ViewportFor(int p) => Who < 0 ? new UnityEngine.Rect(p * 0.5f, 0f, 0.5f, 1f) : p == Who ? new UnityEngine.Rect(0f, 0f, 1f, 1f) : (UnityEngine.Rect?)null;
}
public class NetSession { public enum Role { Off, Host, Client } public static Role Mode; public static bool Watching; }
public static class Bot { public static bool Active = true; public static float BySkill(float a, float b) => b; }
public struct DriveInput { public float Steer, Gas, Brake; public bool Drift, Boost, Item, Phase; public int Scroll; }
public static class Controls { public static bool DriftLeft; public static DriveInput Drive(int player) => default; public static string Say(int player, string a, string b, string c) => a; }

public sealed class Briefing
{
    public string View, Goal, TimeUp;
    public (string, string)[] Rules;
    public Binding[] Controls;
    public sealed class Binding { public Binding(string what, string a, string b, string pad) { } }
}
public abstract class Scenario : UnityEngine.MonoBehaviour
{
    public abstract string Title { get; }
    public abstract Briefing Briefing { get; }
    public virtual float TimeLimit => 60f;
    public bool IsPlaying = true, HasResult;
    public abstract void BuildWorld();
    public virtual float[] HudData() => null;
    public virtual bool BuiltByJoiner => false;
    public virtual float ShadowDistance => 60f;
    public virtual void DrawHud(float[] data) { }
    public virtual void Mirrored(float[] data) { }
    public virtual float[] JoinerData() => null;
    public virtual void JoinerSent(float[] data) { }
    protected virtual int DecideOnTimeout() => -1;
    protected void DeclareWinner(int who) => HasResult = true;
    protected virtual void Update() { }
}

/// <summary>What the HUD draws: lettering, plates and rings, roughly where they are.</summary>
public static class UI
{
    public static readonly List<object[]> Drawn = new List<object[]>();
    public static float W => UnityEngine.Screen.width / (UnityEngine.Screen.height / 1080f);
    public const float H = 1080f;
    public static readonly UnityEngine.Color Muted = new UnityEngine.Color(0.72f, 0.75f, 0.82f), Accent = new UnityEngine.Color(1f, 0.78f, 0.25f), Danger = new UnityEngine.Color(1f, 0.32f, 0.27f);
    static void Put(string what, UnityEngine.Rect r, UnityEngine.Color c, params object[] more) { if (c.a > 0.002f) Drawn.Add(new object[] { what, r.x, r.y, r.width, r.height, c.r, c.g, c.b, c.a }.Concat(more).ToArray()); }
    public static void Fill(UnityEngine.Rect r, UnityEngine.Color c) => Put("fill", r, c);
    public static void Panel(UnityEngine.Rect r, UnityEngine.Color c, bool tight = false) => Put("fill", r, c);
    public static void Circle(UnityEngine.Rect r, UnityEngine.Color c) => Put("circle", r, c);
    public static void Circle(UnityEngine.Vector2 at, float radius, UnityEngine.Color c) => Put("circle", new UnityEngine.Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c);
    public static void Glow(UnityEngine.Vector2 at, float radius, UnityEngine.Color c) => Put("glow", new UnityEngine.Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c);
    public static void Glow(UnityEngine.Rect r, UnityEngine.Color c) => Put("glow", r, c);
    public static void Vignette(UnityEngine.Rect r, UnityEngine.Color c) { }
    public static void Triangle(UnityEngine.Rect r, UnityEngine.Color c) { }
    public static void Image(UnityEngine.Rect r, UnityEngine.Texture t, UnityEngine.Color c) => Put("circle", r, new UnityEngine.Color(c.r, c.g, c.b, c.a * 0.3f));
    public static void Text(UnityEngine.Rect r, string text, int size, UnityEngine.Color c, UnityEngine.TextAnchor align = UnityEngine.TextAnchor.MiddleCenter, bool bold = true, int outline = 2) => Put("text", r, c, size, (int)align, outline, text);
    public static UnityEngine.Color Alpha(UnityEngine.Color c, float a) { c.a = a; return c; }
    public static float Pulse(float speed) => 0.5f + 0.5f * UnityEngine.Mathf.Sin(UnityEngine.Time.unscaledTime * speed);
}
namespace Racing
{
    public sealed class RaceAudio
    {
        public RaceAudio(UnityEngine.GameObject host) { }
        public bool Shifted(int car) => false;
        public void Crash(int p, float v) { } public void Bump(int p, float v) { } public void Land(int p, float v) { } public void Boost(int p) { } public void Charged(int p, int l) { } public void Sling(int p, int s) { }
        public void Used(int p, Sim.Item i) { } public void Warp(int p, bool into) { } public void Happened(Sim.Happening w, float v, float pan) { } public void Lap(int p, bool a, bool b, bool c) { } public void Reset() { }
        public void Update(Sim.Track t, RaceState s, bool[] shown, float dt) { }
    }
}
