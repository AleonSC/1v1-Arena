using System;
using UnityEngine;

/// <summary>
/// What menus are made of: the settings, which are the same in the living room and in a pause, and the coloured backdrop.
/// The main menu itself is the TV in the living room: see GameManager.Den.cs and GameManager.DenTv.cs.
/// </summary>
public partial class GameManager
{
    string joinAddress;
    string menuMessage = ""; // why we're back here (connection lost, ...), shown by the phone
    static int difficulty = 1;
    static readonly string[] Difficulties = { "EASY", "MEDIUM", "HARD" };

    /// <summary>Arrows, W A S D or a gamepad to move the focus, Action to press what it's on.</summary>
    static void FocusKeys()
    {
        if (Controls.LocalPressed(-1, Controls.Up)) UI.MoveFocus(0, -1);
        else if (Controls.LocalPressed(-1, Controls.Down)) UI.MoveFocus(0, 1);
        else if (Controls.LocalPressed(-1, Controls.Left)) UI.MoveFocus(-1, 0);
        else if (Controls.LocalPressed(-1, Controls.Right)) UI.MoveFocus(1, 0);
        else if (Controls.LocalPressed(-1, Controls.Action)) UI.Submit();
    }

    /// <summary>Everything that can be set, 440 high. Also in the pause menu.</summary>
    static void DrawSettings(Rect r)
    {
        const float row = 60f;
        UI.Panel(new Rect(r.x, r.y, r.width, 440), new Color(UI.Mid.r, UI.Mid.g, UI.Mid.b, 0.5f));
        var line = new Rect(r.x + 26, r.y + 12, r.width - 52, row);
        bool changed = false;

        Heading(ref line, "SOUND");
        float master = Sfx.Master, effects = Sfx.Volume, music = Sfx.MusicVolume;
        if (VolumeRow(ref line, "Master", ref master, Sfx.Muted)) { Sfx.Master = master; Sfx.Muted = false; Sfx.Preview(false); changed = true; }
        if (VolumeRow(ref line, "Effects", ref effects, Sfx.Muted)) { Sfx.Volume = effects; Sfx.Preview(false); changed = true; }
        if (VolumeRow(ref line, "Music", ref music, Sfx.Muted)) { Sfx.Music = music; Sfx.MusicOff = false; Sfx.Preview(true); changed = true; }
        if (Toggle(ref line, "Mute everything", Sfx.Muted)) { Sfx.Muted = !Sfx.Muted; changed = true; }

        line.y += 4;
        Heading(ref line, "GAME");
        float mouse = Mathf.InverseLerp(MouseSlowest, MouseFastest, Controls.MouseSensitivity);
        if (SliderRow(ref line, "Mouse speed", ref mouse, $"{Controls.MouseSensitivity * 100f:0}", UI.Accent, 1f / 19f))
        {
            Controls.MouseSensitivity = Mathf.Round(Mathf.Lerp(MouseSlowest, MouseFastest, mouse) * 100f) / 100f;
            changed = true;
        }
        if (Toggle(ref line, "Glow effects", PostFx.On)) { PostFx.On = !PostFx.On; changed = true; }
        if (changed) SaveSettings();
    }

    const float MouseSlowest = 0.02f, MouseFastest = 0.4f;

    static void Heading(ref Rect line, string text)
    {
        UI.Text(new Rect(line.x, line.y, line.width, 30), text, 18, UI.Accent, TextAnchor.MiddleLeft, true, 0);
        line.y += 32;
    }

    /// <summary>A "label  −  value  +" row. min and max are counted in steps.</summary>
    static bool Stepper(Rect r, string label, string shown, float min, float max, float step, ref float value, float labelWidth = 240f)
    {
        UI.Text(new Rect(r.x, r.y, labelWidth, r.height), label, 26, Color.white, labelWidth < 240f ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, true, 0);
        float n = Mathf.Round(value / step), before = n;
        if (UI.Button(new Rect(r.xMax - 210, r.y, 60, r.height), "−", UI.Accent, false, 32, true)) n--;
        UI.Text(new Rect(r.xMax - 150, r.y, 90, r.height), shown, 30, Color.white, TextAnchor.MiddleCenter, true, 0);
        if (UI.Button(new Rect(r.xMax - 60, r.y, 60, r.height), "+", UI.Accent, false, 32, true)) n++;
        n = (int)Mathf.Clamp(n, min, max);
        if (n == before) return false;
        value = n * step;
        return true;
    }

    static bool VolumeRow(ref Rect line, string label, ref float volume, bool muted) =>
        SliderRow(ref line, label, ref volume, volume < 0.005f ? "Off" : $"{volume * 100f:0}%", muted ? UI.Muted : UI.Accent, 0.1f);

    /// <summary>A label, a slider and its value. keyStep: how far one press of a key moves it.</summary>
    static bool SliderRow(ref Rect line, string label, ref float value, string shown, Color color, float keyStep)
    {
        const float height = 48f;
        UI.Text(new Rect(line.x, line.y, 170, height), label, 25, Color.white, TextAnchor.MiddleLeft, true, 0);
        bool changed = UI.Slider(new Rect(line.x + 170, line.y, line.width - 250, height), ref value, color, keyStep);
        UI.Text(new Rect(line.xMax - 74, line.y, 74, height), shown, 24, Color.white, TextAnchor.MiddleRight, true, 0);
        line.y += height + 6f;
        return changed;
    }

    static bool Toggle(ref Rect line, string label, bool on)
    {
        const float height = 48f;
        UI.Text(new Rect(line.x, line.y, 260, height), label, 25, Color.white, TextAnchor.MiddleLeft, true, 0);
        bool clicked = UI.Button(new Rect(line.xMax - 110, line.y + 2, 110, height - 4), on ? "ON" : "OFF", UI.Accent, on, 22, true);
        line.y += height + 6f;
        return clicked;
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    static Color Tint(int player) => Color.Lerp(Make.PlayerColors[player], Color.white, 0.35f);

    static void Face(Vector2 at, float size, Color color, float looks, bool robot)
    {
        var ink = new Color(0.06f, 0.06f, 0.1f);
        if (robot)
        {
            UI.Fill(new Rect(at.x - 2, at.y - size - 9, 4, 12), color);
            UI.Circle(new Vector2(at.x, at.y - size - 10), 4.5f, UI.Accent);
            UI.Panel(new Rect(at.x - size, at.y - size, size * 2, size * 2), color);
            UI.Fill(new Rect(at.x - size * 0.68f, at.y - size * 0.45f, size * 1.36f, size * 0.62f), ink);
        }
        else UI.Circle(at, size, color);
        for (int i = -1; i <= 1; i += 2)
            UI.Circle(at + new Vector2(looks * size * 0.22f + i * size * 0.32f, -size * 0.14f), size * 0.15f, robot ? UI.Accent : ink);
    }

    /// <summary>"SumoRing" → "Sumo Ring".</summary>
    static string GameName(Type type) => System.Text.RegularExpressions.Regex.Replace(type.Name, "(?<=[a-z])(?=[A-Z])", " ");

    // ------------------------------------------------------------------ backdrop

    /// <summary>Red corner against blue corner, meeting in a bright slash around x = split.</summary>
    static void DrawBackdrop(float w, float h, float split)
    {
        float lean = h * UI.Lean / 2f; // the slash runs from split + lean at the top to split - lean at the bottom
        float t = Time.unscaledTime;
        Color red = Make.PlayerColors[0], blue = Make.PlayerColors[1];

        UI.Fill(new Rect(0, 0, w, h), new Color(0.045f, 0.085f, 0.17f, 1f));
        UI.Glow(new Vector2(split + 260, h * 0.5f), h * 0.85f, UI.Alpha(blue, 0.26f + 0.04f * Mathf.Sin(t * 0.9f)));

        // Painted back to front: the glowing edge first, then the red side over its left half.
        for (int i = 3; i >= 0; i--)
        {
            float reach = i == 0 ? 4f : i * 9f;
            var c = i == 0 ? new Color(1f, 0.95f, 0.88f, 1f) : UI.Alpha(blue, 0.16f);
            UI.Fill(new Rect(0, 0, split - lean + reach, h), c);
            UI.Slant(new Rect(split - lean + reach, 0, lean * 2f, h), c);
        }
        var redSide = new Color(0.17f, 0.05f, 0.065f, 1f);
        UI.Fill(new Rect(0, 0, split - lean - 4f, h), redSide);
        UI.Slant(new Rect(split - lean - 4f, 0, lean * 2f, h), redSide);
        UI.Glow(new Vector2(split - lean * 2f - 230, h * 0.5f), 400f, UI.Alpha(red, 0.22f + 0.04f * Mathf.Sin(t * 0.9f + 2f)));

        // Sparks fly off the slash.
        for (int i = 0; i < 28; i++)
        {
            float age = (t * (0.16f + 0.14f * (i * 0.3247f % 1f)) + i * 0.7549f) % 1f, along = i * 0.6180339f % 1f, side = i % 2 == 0 ? -1f : 1f;
            float px = split + lean * (1f - 2f * along) + side * age * (60f + 90f * (i * 0.5698f % 1f)), py = along * h - age * 80f;
            UI.Circle(new Vector2(px, py), 2f + 2.5f * (1f - age), UI.Alpha(Color.Lerp(Color.white, i % 2 == 0 ? red : blue, 0.3f + age), 0.9f * (1f - age)));
        }
        UI.Vignette(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.7f));
    }
}
