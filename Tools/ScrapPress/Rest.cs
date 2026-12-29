// What the view of Spare Parts needs of the rest of the game: see Stand.cs in ApexPress.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class Make
{
    public static readonly Color[] PlayerColors = { new Color(1.00f, 0.36f, 0.32f), new Color(0.28f, 0.62f, 1.00f) };
    public static string PlayerName(int player) => player == 0 ? "Red" : "Blue";
    public static Light Sun(Transform parent, Color c, float strength, Vector3 euler) { var go = new GameObject("Sun"); go.transform.SetParent(parent, false); go.transform.localRotation = Quaternion.Euler(euler); return go.AddComponent<Light>(); }
    public static Camera Cam(Transform parent, string name, Color back) { var go = new GameObject(name); go.transform.SetParent(parent, false); var c = go.AddComponent<Camera>(); c.backgroundColor = back; go.AddComponent<PostFx>(); return c; }
}
public static class GameManager { public static int Who; public static int Dressed(int p) => p; }
public static class Controls { public static bool OnPad(int player) => false; public static string Say(int player, string a, string b, string c) => Who(player) ? a : b; static bool Who(int p) => GameManager.Who >= 0 || p == 0; }

/// <summary>What the HUD draws: lettering, plates and rings, roughly where they are.</summary>
public static class UI
{
    public static readonly List<object[]> Drawn = new List<object[]>();
    public static float W => Screen.width / (Screen.height / 1080f);
    public const float H = 1080f;
    public static readonly Color Ink = new Color(0.05f, 0.06f, 0.09f);
    static void Put(string what, Rect r, Color c, params object[] more) { if (c.a > 0.002f) Drawn.Add(new object[] { what, r.x, r.y, r.width, r.height, c.r, c.g, c.b, c.a }.Concat(more).ToArray()); }
    public static void Fill(Rect r, Color c) => Put("fill", r, c);
    public static void Panel(Rect r, Color c, bool tight = false) => Put("fill", r, c);
    public static void Circle(Vector2 at, float radius, Color c) => Put("circle", new Rect(at.x - radius, at.y - radius, radius * 2f, radius * 2f), c);
    public static void Text(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter, bool bold = true, int outline = 2) => Put("text", r, c, size, (int)align, outline, text);
    public static void Title(Rect r, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleCenter) => Put("text", r, c, size, (int)align, 5, text);
    public static float Measure(string text, int size, bool bold) => text.Length * size * 0.46f;
    public static int Fits(string text, float width, int size) => Mathf.Min(size, (int)(width / Mathf.Max(1f, text.Length * 0.46f)));
    public static string Colored(string text, Color c) => text;
    public static Color Alpha(Color c, float a) { c.a = a; return c; }
    public static float Pulse(float speed) => 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed);
}

namespace Den.Sim
{
    public struct Driver { public float T, Steer, Go, Fire, Flinch, Cheer, Sulk; public Vector3 Eyes; }
    public static class Q { public static float Ease(float a, float b, float t) { t = Mathf.Clamp01((t - a) / (b - a)); return t * t * (3f - 2f * t); } }
}
namespace Den
{
    public static class DenLook { public static void Prepare() { } }
    /// <summary>About as big as a player, with a controller.</summary>
    public sealed class DenKid
    {
        public readonly Transform Root;
        public DenKid(Transform parent, string name)
        {
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            var shop = new Scrap.Shop();
            var cloth = Scrap.Stuff.Paint(new Color(0.62f, 0.64f, 0.70f), 0.8f);
            for (int s = -1; s <= 1; s += 2) { shop.Rod(new Vector3(s * 0.09f, 0f, 0f), new Vector3(s * 0.08f, 0.55f, 0f), 0.06f, 0.07f, cloth); shop.Rod(new Vector3(s * 0.17f, 0.88f, 0f), new Vector3(s * 0.09f, 0.6f, 0.2f), 0.045f, 0.04f, cloth); }
            shop.Rod(new Vector3(0f, 0.55f, 0f), new Vector3(0f, 0.92f, 0f), 0.13f, 0.16f, cloth);
            shop.Rod(new Vector3(0f, 0.95f, 0f), new Vector3(0f, 1.24f, 0f), 0.12f, 0.12f, cloth);
            shop.Box(new Vector3(0f, 0.6f, 0.235f), new Vector3(0.09f, 0.02f, 0.05f), Scrap.Stuff.Black);
            Scrap.Shop.Hang(Root, name, shop.Bake(name), Scrap.Shop.Metal());
        }
        public void Dress(int o) { }
        public bool Shown { set => Root.gameObject.SetActive(value); }
        public void Show(in Sim.Driver d) { }
    }
}
