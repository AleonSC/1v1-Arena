using System;
using UnityEngine;

/// <summary>
/// What menus are made of: the settings, which are the same in the living room and in a pause, and the sunset behind the champion.
/// The main menu itself is the TV in the living room: see GameManager.Den.cs and GameManager.DenTv.cs. The look is in Pixel.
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
        UI.Fill(new Rect(r.x, r.y, r.width, 494), UI.Alpha(Pixel.Ink, 0.45f));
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
        if (SliderRow(ref line, "Mouse speed", ref mouse, $"{Controls.MouseSensitivity * 100f:0}", Pixel.Gold, 1f / 19f))
        {
            Controls.MouseSensitivity = Mathf.Round(Mathf.Lerp(MouseSlowest, MouseFastest, mouse) * 100f) / 100f;
            changed = true;
        }
        if (Toggle(ref line, "Glow effects", PostFx.On)) { PostFx.On = !PostFx.On; changed = true; }
        if (Toggle(ref line, "Film flicker", NightFilm.Flicker)) { NightFilm.Flicker = !NightFilm.Flicker; changed = true; } // Until Sunrise
        if (changed) SaveSettings();
    }

    const float MouseSlowest = 0.02f, MouseFastest = 0.4f;

    static void Heading(ref Rect line, string text)
    {
        UI.Pixels(new Rect(line.x, line.y, line.width, 30), text, 28, Pixel.Gold, TextAnchor.MiddleLeft);
        line.y += 32;
    }

    static bool VolumeRow(ref Rect line, string label, ref float volume, bool muted) =>
        SliderRow(ref line, label, ref volume, volume < 0.005f ? "Off" : $"{volume * 100f:0}%", muted ? Pixel.Mist : Pixel.Gold, 0.1f);

    /// <summary>A label, a slider and its value. keyStep: how far one press of a key moves it.</summary>
    static bool SliderRow(ref Rect line, string label, ref float value, string shown, Color color, float keyStep)
    {
        const float height = 48f;
        UI.Pixels(new Rect(line.x, line.y, 170, height), label, 37, Color.white, TextAnchor.MiddleLeft);
        bool changed = UI.Slider(new Rect(line.x + 170, line.y, line.width - 250, height), ref value, color, keyStep);
        UI.Pixels(new Rect(line.xMax - 74, line.y, 74, height), shown, 37, Color.white, TextAnchor.MiddleRight);
        line.y += height + 6f;
        return changed;
    }

    static bool Toggle(ref Rect line, string label, bool on)
    {
        const float height = 48f;
        UI.Pixels(new Rect(line.x, line.y, 260, height), label, 37, Color.white, TextAnchor.MiddleLeft);
        bool clicked = Pixel.Button(new Rect(line.xMax - 120, line.y + 3, 120, height - 10), on ? "ON" : "OFF", on: on);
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

    /// <summary>A guest's colour, for lettering.</summary>
    static Color Tint(int player) => Pixel.TeamInk[player];

    /// <summary>"SumoRing" → "Sumo Ring".</summary>
    static string GameName(Type type) => System.Text.RegularExpressions.Regex.Replace(type.Name, "(?<=[a-z])(?=[A-Z])", " ");

    // ------------------------------------------------------------------ backdrop

    static Texture2D sunset;

    /// <summary>The TV's sunset, across the whole screen and in somebody's colour.</summary>
    static void DrawBackdrop(float w, float h, Color tint)
    {
        if (sunset == null) sunset = Resources.Load<Texture2D>("Den/Tv/Sky");
        Pixel.Dim(w, h, 1f);
        if (sunset != null)
        {
            // As much of it as fits, cut off at the top and bottom, or at the sides on a tall screen.
            float shape = w / h * sunset.height / sunset.width, across = Mathf.Min(1f, shape), high = Mathf.Min(1f, 1f / shape);
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, w, h), sunset, new Rect((1f - across) / 2f, (1f - high) * 0.65f, across, high));
        }
        UI.Fill(new Rect(0, 0, w, h), UI.Alpha(tint, 0.22f));
    }
}
