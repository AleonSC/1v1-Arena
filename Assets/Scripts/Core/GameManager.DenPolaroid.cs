using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Den;
using Den.Sim;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// The instant camera in the living room. Whoever takes it from its ledge sees through its finder, or holds it at arm's length for a
/// selfie. Pictures go into the album next to it, which this machine keeps, and up to six favourites on the fridge, each under a magnet.
/// The rules are in Den/Sim/Snap.cs and Album.cs, and what there is to see in the room in Den/DenPolaroid.cs.
///
/// No picture is ever sent: online every machine knows where everybody is, so whoever's in one takes it again for themselves.
/// </summary>
public partial class GameManager
{
    Album album = new Album();
    readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>(); // those that are loaded, by their file. null: there's no such thing
    readonly Dictionary<string, int> pictureSeen = new Dictionary<string, int>();          // in which frame each was last needed
    int pictureLoaded = -1;

    readonly int[] shotsSeen = new int[Party.Most];
    readonly Lens[] lensWas = new Lens[Party.Most];
    int shutter;           // whose camera has just gone off, a bit each

    Photo fresh;           // the last one taken: it develops on the screen
    float freshFor;        // for how long already
    int freshBy;

    int leafer, leafed;    // who has the album open, and which picture they're at
    Photo opened;          // the one they look at from close by
    bool tossing;          // they've been asked if they're sure
    string albumSays = "";
    float albumSaid = -9f, leafHold;

    int hanger;            // who stands in front of the fridge's door
    Photo hanging, picked; // what they hold in front of it, and what's on it that they point at
    Vector2 hangAt;
    Over hangFrom;

    static string Folder => Path.Combine(Application.persistentDataPath, "Polaroids");
    static string Index => Path.Combine(Folder, "album.txt");
    static string PathOf(Photo p) => Path.Combine(Folder, p.File + ".jpg");

    // ------------------------------------------------------------------ on disk

    /// <summary>What the disk did not like. The album is still there for as long as the game runs.</summary>
    static bool Troubled(Exception e) => e is IOException || e is UnauthorizedAccessException;

    void LoadAlbum()
    {
        try
        {
            if (!File.Exists(Index)) return;
            album = Album.Load(File.ReadAllText(Index));
            foreach (var p in new List<Photo>(album.Photos)) if (!File.Exists(PathOf(p))) album.Throw(p);
        }
        catch (Exception e) when (Troubled(e)) { Debug.LogWarning("The album can't be opened: " + e.Message); }
    }

    void SaveAlbum()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            // Written next to the old one first, so that there's always a whole one.
            File.WriteAllText(Index + ".new", album.Save());
            File.Copy(Index + ".new", Index, true);
            File.Delete(Index + ".new");
        }
        catch (Exception e) when (Troubled(e)) { Debug.LogWarning("The album can't be saved: " + e.Message); }
    }

    /// <summary>What's on a picture, or null. Loading takes a moment, so there's one a frame.</summary>
    Texture PictureOf(Photo p)
    {
        pictureSeen[p.File] = Time.frameCount;
        if (pictures.TryGetValue(p.File, out var has)) return has;
        if (pictureLoaded == Time.frameCount) return null;
        pictureLoaded = Time.frameCount;
        if (pictures.Count >= 24) Forget();
        Texture2D picture = null;
        try
        {
            picture = DenPolaroid.Empty();
            if (!picture.LoadImage(File.ReadAllBytes(PathOf(p)))) { Destroy(picture); picture = null; }
        }
        catch (Exception e) when (Troubled(e)) { Destroy(picture); picture = null; }
        return pictures[p.File] = picture;
    }

    /// <summary>Lets go of the pictures that nobody looks at.</summary>
    void Forget()
    {
        foreach (string file in new List<string>(pictures.Keys))
        {
            if (pictureSeen.TryGetValue(file, out int at) && Time.frameCount - at < 3 || fresh != null && fresh.File == file) continue;
            if (pictures[file] != null) Destroy(pictures[file]);
            pictures.Remove(file);
            pictureSeen.Remove(file);
        }
    }

    // ------------------------------------------------------------------ taking pictures

    /// <summary>One of our guests has the camera at their eye.</summary>
    bool Films(int p) => Mine(p) && party.Guests[p].Here && party.Guests[p].Lens != Lens.None;
    int Filming { get { for (int p = 0; p < Party.Most; p++) if (Films(p)) return p; return -1; } }

    int awayFrame = -9;
    /// <summary>The gamepad's button for going back, once each time.</summary>
    bool BackPressed(int who)
    {
        if (!Controls.LocalAway(who)) return false;
        bool first = Time.frameCount - awayFrame > 1;
        awayFrame = Time.frameCount;
        return first;
    }

    void TakeCamera(int p)
    {
        var g = party.Guests[p];
        if (party.Snapping(g)) { Sfx.PlayLocal(Sound.Bump, 0.4f); return; }
        g.Set(Doing.Free);
        g.Lens = Lens.Eye;
        g.Yaw = g.Turn;
        g.Pitch = 0f;
        g.Since = 99f;
    }

    void CameraKeys(int p, Guest g)
    {
        int who = Devices(p);
        if (den.ViewOf(p) < 0) return; // they can't see what they're doing
        if (BackPressed(who)) { g.Lens = Lens.None; return; }
        if (Controls.TurnPressed(who)) { g.Lens = g.Lens == Lens.Eye ? Lens.Selfie : Lens.Eye; Sfx.PlayLocal(Sound.Click, 0.4f, 1.4f); }
        bool press = Controls.LocalPressed(who, Controls.Action);
        if (p == Me && Controls.LocalPointer(out _, clicks)) foreach (var e in clicks) press |= e.Down;
        if (!press) return;
        if (g.Since < Snap.ReadyAt) return; // the last one is still coming out
        if (album.Full) { Toast("The album is full", "Throw something out first", Tint(p)); Sfx.PlayLocal(Sound.Bump, 0.5f); return; }
        g.Shots = (g.Shots + 1) % 1000;
        g.Since = 0f;
    }

    /// <summary>What there is to hear of the camera, whoever has it, and when it goes off.</summary>
    void HeardCamera(int p, Guest g)
    {
        bool shot_ = g.Shots != shotsSeen[p];
        var was = lensWas[p];
        shotsSeen[p] = g.Shots;
        lensWas[p] = g.Here ? g.Lens : Lens.None;
        if (!g.Here || !InDen) return;
        float near = Mine(p) ? 1f : 0.6f;
        if ((was == Lens.None) != (g.Lens == Lens.None)) Sfx.PlayLocal(g.Lens != Lens.None ? Sound.Pickup : Sound.Land, 0.3f * near, g.Lens != Lens.None ? 1.4f : 1.5f);
        if (shot_ && g.Lens != Lens.None)
        {
            g.Since = 0f;
            shutter |= 1 << p;
            Sfx.PlayLocal(Sound.Shutter, 0.7f * near);
            whirrs[p] = Snap.SlideAt - 0.04f;
        }
        if (whirrs[p] > 0f && (whirrs[p] -= Time.unscaledDeltaTime) <= 0f) Sfx.PlayLocal(Sound.Whirr, 0.5f * near);
    }
    readonly float[] whirrs = new float[Party.Most]; // seconds until it does

    /// <summary>After the room has been drawn up for this frame: which way they point it, and every picture that has just been taken.</summary>
    void StepCamera(float dt)
    {
        for (int p = 0; p < Party.Most; p++)
        {
            var g = party.Guests[p];
            if (Films(p) && den.Aims(p, out float yaw, out float pitch)) { g.Yaw = yaw; g.Pitch = pitch; }
            if ((shutter >> p & 1) == 0 || !g.Here || g.Lens == Lens.None) continue;
            int who = den.Framed(party, p);
            if (!Mine(p) && (who & den.Ours) == 0) continue; // a picture of somebody else, by somebody else
            if (album.Full) { Toast("The album is full", $"P{p + 1} took a picture of you", Tint(p)); continue; }
            Keep(p, who, den.Shoot(party, p));
        }
        shutter = 0;
        if (fresh != null && (freshFor += dt) > FreshTime) fresh = null;
        den.Polaroid.Read = over == Over.Album;
        den.Polaroid.Hang(album.Door, over == Over.Door ? hanging : null, hangAt, PictureOf);
    }

    /// <summary>Into the album with it.</summary>
    void Keep(int p, int who, Texture2D picture)
    {
        var g = party.Guests[p];
        var now = DateTime.Now;
        string stamp = now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture), file = stamp;
        for (int n = 2; Used(file); n++) file = stamp + "-" + n;
        var photo = new Photo { File = file, Day = now.ToString("MMM d, yyyy", CultureInfo.InvariantCulture), Caption = Snap.Caption(who, g.Lens, g.At), Magnet = album.Photos.Count % Album.Magnets };
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(PathOf(photo), picture.EncodeToJPG(92));
        }
        catch (Exception e) when (Troubled(e))
        {
            Debug.LogWarning("The picture can't be saved: " + e.Message);
            Toast("The picture can't be saved", "Is the disk full?", Pixel.Rose);
            Destroy(picture);
            return;
        }
        album.Add(photo);
        SaveAlbum();
        pictures[file] = picture;
        fresh = photo; freshFor = 0f; freshBy = p;
        if (!Mine(p)) Toast($"P{p + 1} took a picture of you", "It's in your album", Tint(p));
    }

    bool Used(string file)
    {
        foreach (var p in album.Photos) if (p.File == file) return true;
        return File.Exists(Path.Combine(Folder, file + ".jpg"));
    }

    // ------------------------------------------------------------------ through the finder

    static string TurnKey(bool padded, int who) => padded ? "Y" : who == 1 ? "RIGHT SHIFT" : "V";

    /// <summary>What whoever has the camera sees over the room: what's in the picture, and what isn't.</summary>
    void DrawFinder(int view, int p)
    {
        var g = party.Guests[p];
        Rect pane = Scaled(den.Pane(view)), r = Scaled(den.Frame(view));
        Color dark = UI.Alpha(Pixel.Ink, 0.62f);
        UI.Fill(Rect.MinMaxRect(pane.x, pane.y, pane.xMax, r.y), dark);
        UI.Fill(Rect.MinMaxRect(pane.x, r.yMax, pane.xMax, pane.yMax), dark);
        UI.Fill(Rect.MinMaxRect(pane.x, r.y, r.x, r.yMax), dark);
        UI.Fill(Rect.MinMaxRect(r.xMax, r.y, pane.xMax, r.yMax), dark);
        bool ready = g.Since >= Snap.ReadyAt;
        Color line = ready ? Color.white : UI.Alpha(Color.white, 0.35f);
        const float arm = 54f, thick = 5f;
        for (int i = 0; i < 4; i++)
        {
            bool right = i % 2 == 1, low = i > 1;
            float x = right ? r.xMax : r.x, y = low ? r.yMax : r.y;
            UI.Fill(new Rect(right ? x - arm : x, low ? y - thick : y, arm, thick), line);
            UI.Fill(new Rect(right ? x - thick : x, low ? y - arm : y, thick, arm), line);
        }
        UI.Fill(new Rect(r.center.x - 14f, r.center.y - 1.5f, 28f, 3f), UI.Alpha(line, 0.6f));
        UI.Fill(new Rect(r.center.x - 1.5f, r.center.y - 14f, 3f, 28f), UI.Alpha(line, 0.6f));
        int left = Album.Most - album.Photos.Count;
        UI.Pixels(new Rect(r.x + 18f, r.y + 14f, 300f, 34f), g.Lens == Lens.Selfie ? "SELFIE" : "P" + (p + 1), 34, UI.Alpha(Color.white, 0.85f), TextAnchor.MiddleLeft);
        UI.Pixels(new Rect(r.xMax - 318f, r.y + 14f, 300f, 34f), left + " LEFT", 34, left > 10 ? UI.Alpha(Color.white, 0.85f) : Pixel.Rose, TextAnchor.MiddleRight);
        if (g.Since < Snap.FlashTime) UI.Fill(pane, UI.Alpha(Color.white, 0.92f * Snap.Flash(g.Since)));
    }

    static Rect Scaled(Rect pixels) => new Rect(pixels.x / UI.Scale, pixels.y / UI.Scale, pixels.width / UI.Scale, pixels.height / UI.Scale);

    /// <summary>For the line at the bottom of the screen.</summary>
    string HowToFilm(int p, bool selfie)
    {
        int who = Devices(p);
        bool padded = Controls.WalksOnPad(who);
        string look = padded ? "Right stick: look" : who == 1 ? "I J K L: look" : "Mouse: look", take = padded ? "A" : who == 1 ? "Enter" : "Space or click";
        return $"{look}  ·  {UI.Colored(take + ": take it", Pixel.Gold)}  ·  {TurnKey(padded, who)}: {(selfie ? "turn it round again" : "selfie")}  ·  {(padded ? "B" : "Esc")}: put it back";
    }

    // ------------------------------------------------------------------ prints

    /// <summary>Paper, the picture as far as it has come out, and what's written on it. r: as wide as it is; the height follows. tilt: in degrees, clockwise.</summary>
    static void DrawPrint(Rect r, Texture picture, string words, float there, float tilt)
    {
        var was = GUI.matrix;
        r.height = r.width * Album.Tall / Album.Wide;
        Vector3 mid = r.center;
        if (tilt != 0f) GUI.matrix = was * Matrix4x4.TRS(mid, Quaternion.Euler(0f, 0f, tilt), Vector3.one) * Matrix4x4.Translate(-mid);
        float k = r.width / Album.Wide, side = Album.Inner * k, edge = (r.width - side) / 2f, top = (Album.Tall / 2f - Album.Raised - Album.Inner / 2f) * k;
        UI.Fill(new Rect(r.x + 0.02f * r.width, r.y + 0.03f * r.width, r.width, r.height), new Color(0f, 0f, 0f, 0.28f));
        UI.Fill(r, Paper);
        var inner = new Rect(r.x + edge, r.y + top, side, side);
        UI.Fill(inner, Blank);
        if (picture != null && there > 0f)
        {
            UI.Image(inner, picture, there);
            if (there < 1f) UI.Fill(inner, UI.Alpha(Milky, 0.45f * there * (1f - there) * 4f * 0.6f));
        }
        if (!string.IsNullOrEmpty(words))
        {
            var foot = new Rect(r.x + edge, inner.yMax, side, r.yMax - inner.yMax);
            int size = Mathf.Max(8, Mathf.RoundToInt(foot.height * 0.56f));
            size = Mathf.Min(size, Mathf.FloorToInt(size * foot.width * 0.97f / Mathf.Max(1f, UI.MeasureComic(words, size))));
            UI.Comic(foot, words, size, UI.Alpha(Biro, Mathf.Clamp01(there * 3f - 2f)));
        }
        GUI.matrix = was;
    }

    static readonly Color Paper = Pixel.Hue(0xf7f3e8), Blank = Pixel.Hue(0x3c4442), Milky = Pixel.Hue(0xc9c4a4), Biro = Pixel.Hue(0x27356e);
    static readonly Color[] MagnetHues = { Pixel.Hue(0xd8321f), Pixel.Hue(0xf2b51d), Pixel.Hue(0xe4528f), Pixel.Hue(0x2f8f4a), Pixel.Hue(0xf7cf2e), Pixel.Hue(0x38b6c9) };
    /// <summary>How crooked a picture lies in the album: always the same for the same one.</summary>
    static float Crooked(Photo p) { int n = 7; foreach (char c in p.File) n = (n * 31 + c) & 0xffff; return n % 61 / 10f - 3f; }

    const float FreshTime = 5.4f;

    /// <summary>The one that has just been taken: it comes up from below, gets shaken, and is there. Then it goes into the album.</summary>
    void DrawFresh(float w, float h)
    {
        if (fresh == null || over != Over.None || freshFor < Snap.SlideAt) return;
        float right = w;
        if (den.ViewOf(freshBy) == 0 && den.Views == 2) right = w / 2f; // next to their own finder
        float there = Snap.Developed(freshFor), wide = 250f, high = wide * Album.Tall / Album.Wide;
        float up = Q.Ease(Snap.SlideAt, Snap.SlideAt + 0.55f, freshFor), gone = Q.Ease(FreshTime - 0.45f, FreshTime, freshFor);
        float shake = Mathf.Clamp01((freshFor - 1.1f) * 3f) * Mathf.Clamp01((Snap.DoneAt - 0.5f - freshFor) * 2f) * Mathf.Sin(freshFor * 19f);
        var r = new Rect(right - wide - 44f + shake * 9f + gone * (wide + 80f), h - 84f - high * up + (1f - up) * 110f, wide, high);
        DrawPrint(r, pictures.TryGetValue(fresh.File, out var t) ? t : null, fresh.Caption, there, -4f + shake * 5f + gone * 12f);
    }

    // ------------------------------------------------------------------ the album

    void OpenAlbum(int p)
    {
        leafer = p;
        opened = null; tossing = false; albumSaid = -9f;
        leafed = Mathf.Max(0, album.Photos.Count - 1);
        fresh = null;
        Show(Over.Album);
        Sfx.PlayLocal(Sound.Empty, 0.5f, 1.3f);
    }

    void CloseAlbum()
    {
        Show(Over.None);
        opened = null;
        Sfx.PlayLocal(Sound.Click, 0.5f, 0.7f);
        Forget();
    }

    void AlbumSay(string what) { albumSays = what; albumSaid = Time.unscaledTime; }

    void AlbumKeys(float dt)
    {
        if (!Mine(leafer) || !party.Guests[leafer].Here || homeward[leafer]) { UI.StopTyping(); Show(Over.None); return; } // they've gone home
        if (UI.Typing) return;
        int who = Devices(leafer);
        if (BackPressed(who)) { if (opened != null) CloseUp(); else CloseAlbum(); return; }
        if (opened != null) { FocusKeys(); return; }
        if (Controls.LocalPressed(who, Controls.Action)) { if (album.Photos.Count > 0) LookAt(leafed); return; }
        int x = (Controls.LocalHeld(who, Controls.Right) ? 1 : 0) - (Controls.LocalHeld(who, Controls.Left) ? 1 : 0), y = (Controls.LocalHeld(who, Controls.Down) ? 1 : 0) - (Controls.LocalHeld(who, Controls.Up) ? 1 : 0);
        if (Controls.LocalPressed(who, Controls.Left) || Controls.LocalPressed(who, Controls.Right) || Controls.LocalPressed(who, Controls.Up) || Controls.LocalPressed(who, Controls.Down)) { leafHold = 0.4f; Leaf(album.Next(leafed, x, y)); }
        else if (x == 0 && y == 0) leafHold = 0.4f;
        else if ((leafHold -= dt) <= 0f) { leafHold = 0.16f; Leaf(album.Next(leafed, x, y)); }
    }

    void Leaf(int to)
    {
        if (to == leafed) return;
        bool page = to / Album.Spread != leafed / Album.Spread;
        leafed = to;
        Sfx.PlayLocal(page ? Sound.Empty : Sound.Click, page ? 0.5f : 0.3f, page ? 1.6f : 1.3f);
    }

    /// <summary>One of them from close by.</summary>
    void LookAt(int number)
    {
        leafed = number;
        opened = album.Photos[number];
        tossing = false;
        UI.FocusFirst();
        Sfx.PlayLocal(Sound.Click, 0.5f, 1.1f);
    }

    void CloseUp()
    {
        UI.StopTyping();
        SaveAlbum(); // they may have written on it
        opened = null;
        Sfx.PlayLocal(Sound.Click, 0.4f, 0.9f);
    }

    void DrawAlbum()
    {
        const float page = 640f, high = 850f;
        var screen = UI.Fit(2f * page + 120f);
        float w = screen.x, h = screen.y, x = w / 2f - page, y = Mathf.Max(10f, h / 2f - high / 2f - 14f);
        Rect left = new Rect(x, y, page, high), right = new Rect(left.xMax, y, page, high);
        UI.Fill(new Rect(left.x - 14f, y - 10f, page * 2f + 28f, high + 20f), Pixel.Hue(0x7c2f3a)); // the cover sticks out
        for (int i = 3; i >= 1; i--) UI.Fill(new Rect(left.x - i * 2f, y + i * 2f, page * 2f + i * 4f, high), Pixel.Hue(i % 2 == 0 ? 0x1d1a18u : 0x3a3530u));
        UI.Fill(left, Sheet); UI.Fill(right, Sheet);
        for (int i = 0; i < 10; i++) { UI.Fill(new Rect(right.x - 40f + i * 4f, y, 4f, high), new Color(0f, 0f, 0f, 0.030f * i)); UI.Fill(new Rect(right.x + 36f - i * 4f, y, 4f, high), new Color(0f, 0f, 0f, 0.030f * i)); }

        leafed = Mathf.Clamp(leafed, 0, Mathf.Max(0, album.Photos.Count - 1));
        int spread = leafed / Album.Spread;
        var mouse = Event.current.mousePosition;
        bool moved = Event.current.type == EventType.Repaint && (mouse - leafMouse).sqrMagnitude > 1f, live = opened == null;
        if (Event.current.type == EventType.Repaint) leafMouse = mouse;
        if (album.Photos.Count == 0) UI.Comic(new Rect(left.x, y, page * 2f, high), "No pictures yet. The camera is right next to it!", 48, Pixel.Hue(0xe9e2d0));
        for (int k = 0; k < Album.Spread && spread * Album.Spread + k < album.Photos.Count; k++)
        {
            int number = spread * Album.Spread + k;
            var p = album.Photos[number];
            var cell = new Rect((k < 4 ? left : right).x + 26f + k % 2 * 294f, y + 34f + k % 4 / 2 * 396f, 294f, 390f);
            if (live && moved && cell.Contains(mouse) && number != leafed) { leafed = number; Sfx.PlayLocal(Sound.Click, 0.2f, 1.4f); }
            if (live && UI.Hit(cell, out _)) { LookAt(number); break; }
            bool on = number == leafed;
            float wide = on ? 262f : 246f, tall = wide * Album.Tall / Album.Wide;
            var r = new Rect(cell.center.x - wide / 2f, cell.y + 168f - tall / 2f, wide, tall);
            if (on) Pixel.Ring(Pixel.Grow(r, 5f), 0f, 5f, Pixel.Gold);
            DrawPrint(r, PictureOf(p), p.Caption, 1f, on ? 0f : Crooked(p));
            if (album.Up(p)) { UI.Circle(new Vector2(r.center.x + 2f, r.y + 9f), 15f, new Color(0f, 0f, 0f, 0.35f)); UI.Circle(new Vector2(r.center.x, r.y + 6f), 14f, MagnetHues[p.Magnet]); }
            UI.Note(new Rect(cell.x, cell.y + 334f, cell.width, 30f), p.Day, 20, Pixel.Hue(0xb9ad94), TextAnchor.MiddleCenter);
        }
        for (int side = 0; side < 2 && live; side++)
        {
            if (side == 0 ? spread == 0 : spread + 1 >= album.Spreads) continue;
            var corner = side == 0 ? new Rect(left.x + 10f, left.yMax - 52f, 60f, 44f) : new Rect(right.xMax - 70f, right.yMax - 52f, 60f, 44f);
            if (UI.Hit(corner, out bool hot)) Leaf(Mathf.Clamp((spread + (side == 0 ? -1 : 1)) * Album.Spread, 0, album.Photos.Count - 1));
            Pixel.Arrow(corner.center, 24f, side == 0 ? 3 : 1, hot || Pixel.Tick(1.2f) ? Pixel.Gold : Pixel.Hue(0xb9ad94));
        }
        UI.Note(new Rect(right.x, right.yMax - 46f, page - 90f, 34f), album.Photos.Count == 0 ? "" : $"{album.Photos.Count} of {Album.Most}", 20, Pixel.Hue(0x8d836e), TextAnchor.MiddleRight);
        if (opened != null) DrawCloseUp(w, h);

        bool padded = Controls.WalksOnPad(Devices(leafer)), saying = Time.unscaledTime - albumSaid < 3.4f;
        string keys = opened != null ? padded ? "B: back to the album" : "Esc: back to the album" : padded ? "A: take a closer look  ·  B: close it" : KeyName(leafer) + " or click: take a closer look  ·  Esc: close it";
        Pixel.Say(new Rect(0f, Mathf.Min(right.yMax + 18f, h - 50f), w, 44f), saying ? UI.Colored(albumSays, Pixel.Gold) : keys, 37, Color.white);
        UI.Fit(1f);
        if (opened == null && Pixel.Button(MenuButton, "CLOSE")) CloseAlbum();
    }
    Vector2 leafMouse;
    static readonly Color Sheet = Pixel.Hue(0x2b2724);

    void DrawCloseUp(float w, float h)
    {
        UI.Fill(new Rect(0f, 0f, w, h), UI.Alpha(Pixel.Ink, 0.72f));
        var p = opened;
        const float wide = 600f, side = 470f;
        float tall = wide * Album.Tall / Album.Wide, x = w / 2f - (wide + 60f + side) / 2f, y = h / 2f - tall / 2f - 20f;
        DrawPrint(new Rect(x, y, wide, tall), PictureOf(p), p.Caption, 1f, -1.5f);
        var r = new Rect(x + wide + 60f, y + 40f, side, 62f);
        UI.Pixels(new Rect(r.x, r.y - 46f, side, 40f), p.Day, 34, Pixel.Mist, TextAnchor.MiddleLeft);
        bool up = album.Up(p);
        if (Pixel.Button(r, up ? "MOVE IT ON THE FRIDGE" : "PUT IT ON THE FRIDGE", 40)) { HangUp(p); return; }
        r.y += 80f;
        if (up)
        {
            if (Pixel.Button(r, "TAKE IT OFF THE FRIDGE", 40)) { album.Unpin(p); SaveAlbum(); AlbumSay("It's off the fridge. It stays in the album."); Sfx.PlayLocal(Sound.Clack, 0.4f, 1.3f); }
            r.y += 80f;
        }
        UI.Pixels(new Rect(r.x, r.y + 4f, side, 34f), "WRITE ON IT", 34, Pixel.Gold, TextAnchor.MiddleLeft);
        var e = Event.current;
        if (UI.Typing && e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)) { UI.StopTyping(); e.Use(); }
        string wrote = UI.TextField(new Rect(r.x, r.y + 42f, side, 64f), p.Caption, "Something nice", Album.Words);
        if (wrote != p.Caption) p.Caption = Album.Written(wrote);
        r.y += 146f;
        if (Pixel.Button(r, tossing ? "SURE? IT'S GONE FOR GOOD" : "THROW IT OUT", 40, true))
        {
            if (tossing) { Toss(p); return; }
            tossing = true;
            Sfx.PlayLocal(Sound.Bump, 0.35f);
        }
        r.y += 80f;
        if (Pixel.Button(r, "BACK", 40)) CloseUp();
    }

    void Toss(Photo p)
    {
        UI.StopTyping();
        album.Throw(p);
        SaveAlbum();
        try { File.Delete(PathOf(p)); }
        catch (Exception e) when (Troubled(e)) { Debug.LogWarning("The picture can't be deleted: " + e.Message); }
        if (picked == p) picked = null;
        opened = null;
        AlbumSay("Out it goes.");
        Sfx.PlayLocal(Sound.Crumble, 0.4f, 1.7f);
    }

    // ------------------------------------------------------------------ on the fridge

    /// <summary>From the album to the fridge with it, to look for a place.</summary>
    void HangUp(Photo p)
    {
        bool up = album.Up(p);
        if (!up && album.Door.Count >= Album.OnDoor) { AlbumSay($"There's room for {Album.OnDoor}: take one off the fridge first."); Sfx.PlayLocal(Sound.Bump, 0.5f); return; }
        SaveAlbum();
        hanger = leafer;
        hangFrom = Over.Album;
        opened = null;
        Show(Over.Door);
        Lift(p, up ? p.At : album.Room());
        if (!up) p.Tilt = Random.Range(-6f, 6f);
    }

    void Lift(Photo p, Vector2 at)
    {
        hanging = p;
        hangAt = at;
        Sfx.PlayLocal(Sound.Empty, 0.4f, 1.6f);
    }

    /// <summary>Up to the fridge to look at the pictures on it.</summary>
    void OpenDoor(int p)
    {
        hanger = p;
        hangFrom = Over.None;
        hanging = null;
        if (picked == null || !album.Up(picked)) picked = album.Beside(null, Vector2.zero);
        Show(Over.Door);
        Sfx.PlayLocal(Sound.Click, 0.4f, 1.1f);
    }

    /// <summary>Whatever they hold goes back to where it was. Without anything in their hand they go away.</summary>
    void LeaveDoor()
    {
        if (hanging != null && album.Up(hanging)) { hanging = null; Sfx.PlayLocal(Sound.Clack, 0.4f); return; }
        hanging = null;
        Show(hangFrom);
        Sfx.PlayLocal(Sound.Click, 0.4f, 0.8f);
    }

    void DoorKeys(float dt)
    {
        if (!Mine(hanger) || !party.Guests[hanger].Here || homeward[hanger]) { hanging = null; Show(Over.None); return; } // they've gone home
        int who = Devices(hanger);
        if (BackPressed(who)) { LeaveDoor(); return; }
        // The door is seen from the front, so what's further from the hinge is further to the left.
        int x = (Controls.LocalHeld(who, Controls.Left) ? 1 : 0) - (Controls.LocalHeld(who, Controls.Right) ? 1 : 0), y = (Controls.LocalHeld(who, Controls.Up) ? 1 : 0) - (Controls.LocalHeld(who, Controls.Down) ? 1 : 0);
        bool pressed = Controls.LocalPressed(who, Controls.Right) || Controls.LocalPressed(who, Controls.Left) || Controls.LocalPressed(who, Controls.Up) || Controls.LocalPressed(who, Controls.Down);
        bool swap = Controls.InfoPressed(who), press = Controls.LocalPressed(who, Controls.Action), click = false, at = false;
        if (hanging != null) hangAt = Album.Within(hangAt + new Vector2(x, y) * (0.34f * dt));
        else if (pressed) Point(album.Beside(picked, new Vector2(x, y)));
        Vector2 spot = Vector2.zero;
        if (Controls.LocalPointer(out var pos, clicks))
        {
            var pixel = new Vector2(pos.x * Screen.height + Screen.width * 0.5f, (pos.y + 0.5f) * Screen.height);
            if (!MenuButton.Contains(new Vector2(pixel.x, Screen.height - pixel.y) / UI.Scale))
            {
                bool moved = (pos - mouseWas).sqrMagnitude > 1e-7f;
                foreach (var e in clicks) click |= e.Down;
                at = (moved || click) && den.OnDoor(pixel, out spot);
            }
            mouseWas = pos;
        }
        if (hanging != null)
        {
            if (at) hangAt = Album.Within(spot);
            if (swap) { hanging.Magnet = (hanging.Magnet + 1) % Album.Magnets; Sfx.PlayLocal(Sound.Click, 0.4f, 1.4f); }
            if (press || click && at) StickIt();
            return;
        }
        var under = at ? album.Under(spot) : null;
        if (under != null) Point(under);
        if (picked == null) return;
        if (swap) { album.Unpin(picked); SaveAlbum(); Sfx.PlayLocal(Sound.Clack, 0.4f, 1.3f); picked = album.Beside(null, Vector2.zero); return; }
        if (press || click && under != null) Lift(picked, picked.At);
    }

    void Point(Photo p)
    {
        if (p == picked) return;
        picked = p;
        Sfx.PlayLocal(Sound.Click, 0.3f, 1.3f);
    }

    void StickIt()
    {
        if (!album.Pin(hanging, hangAt)) { Sfx.PlayLocal(Sound.Bump, 0.5f); return; }
        SaveAlbum();
        picked = hanging;
        hanging = null;
        Sfx.PlayLocal(Sound.Clack, 0.6f);
    }

    /// <summary>What it says in front of the fridge's door.</summary>
    void DrawDoor(float w, float h)
    {
        Pixel.Title(new Rect(34, 28, 900, 50), "ON THE FRIDGE", 45, TextAnchor.MiddleLeft);
        if (Pixel.Button(MenuButton, "BACK")) { LeaveDoor(); return; }
        Pixel.Edge(MenuButton);
        int who = Devices(hanger);
        bool padded = Controls.WalksOnPad(who), second = who == 1;
        string swap = padded ? "Y" : second ? "Right Shift" : "Q", go = padded ? "Stick" : second ? "Arrows" : "Mouse or WASD", take = padded ? "A" : second ? "Enter" : "Click or Space", back = padded ? "B" : "Esc";
        string how = hanging != null ? $"{go}: where to  ·  {UI.Colored(take + ": stick it on", Pixel.Gold)}  ·  {swap}: another magnet  ·  {back}: never mind"
            : picked != null ? $"{go}: choose  ·  {UI.Colored(take + ": move it", Pixel.Gold)}  ·  {swap}: take it off  ·  {back}: go back" : $"Nothing on it. Your pictures are in the album, on the ledge by the TV  ·  {back}: go back";
        Pixel.Say(new Rect(34, h - 60, w - 68, 40), how, 34, Color.white, TextAnchor.MiddleLeft);
        if (hanging == null && picked != null && den.Find(DenPolaroid.On(picked.At + new Vector2(0f, Album.Tall * 0.5f)), out var top)) Pixel.Arrow(top / UI.Scale - new Vector2(0f, Pixel.Tick(0.6f) ? 14f : 20f), 28f, 2, Pixel.Gold);
    }
}
