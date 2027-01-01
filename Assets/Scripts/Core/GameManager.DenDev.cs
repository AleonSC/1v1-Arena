using System.Collections.Generic;
using System.IO;
using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// The lobby's dev mode: F2 in the living room, in Unity's editor or a development build, while nobody is there over the network. Fly round, click on a prop and drag it, put more of them there or take
/// them away. In the editor it's saved in Assets/Resources/Den/Lobby.txt, which is what everybody's lobby looks like from then on. A development build keeps it for itself.
///
/// PAINT gives the wallpaper, the trim and the boards another colour (Decor.Paint, and Dyed in Den.cginc).
/// Whatever is in Assets/Resources/LobbyProps can be put there too. What a layout means for whoever walks there is in Den/Sim/Decor.cs and Floor.Arrange, what it looks like in Den/DenDecor.cs.
/// The bedroom is everybody's own to arrange: see GameManager.DenBed.cs.
/// </summary>
public partial class GameManager
{
    static Decor lobby = new Decor(); // how the lobby is arranged
    bool lobbyShared;                 // it's the one that everybody has

    static bool MayDev => Application.isEditor || Debug.isDebugBuild;
    static string LobbyFile => Application.isEditor ? Path.Combine(Application.dataPath, "Resources", "Den", "Lobby.txt") : Keeper.Home("Lobby.txt");
    /// <summary>The editor's copy: a lobby that hasn't been committed is still there in a new download of the project.</summary>
    static string LobbyCopy => Path.Combine(Keeper.Folder, "Lobby.txt");

    /// <summary>The way it has been saved. shared: the way it came with the game, whatever somebody has done to it on this machine: over the network it has to be the same for everybody.</summary>
    void LoadLobby(bool shared)
    {
        lobbyShared = shared;
        string text = null;
        CopyLobby();
        if (MayDev && (Application.isEditor || !shared))
            try { if (File.Exists(LobbyFile)) text = File.ReadAllText(LobbyFile); }
            catch (System.Exception e) { Debug.LogWarning("Can't read " + LobbyFile + ": " + e.Message); }
        if (text == null && Resources.Load<TextAsset>("Den/Lobby") is TextAsset saved && saved != null) text = saved.text;
        SetLobby(Decor.Read(text));
    }

    /// <summary>The editor's lobby into the player's own folder, or back out of there if the project has none.</summary>
    static void CopyLobby()
    {
        if (!Application.isEditor) return;
        try
        {
            Directory.CreateDirectory(Keeper.Folder);
            if (File.Exists(LobbyFile)) File.Copy(LobbyFile, LobbyCopy, true);
            else if (File.Exists(LobbyCopy)) File.Copy(LobbyCopy, LobbyFile);
        }
        catch (System.Exception e) { Debug.LogWarning("Can't copy the lobby: " + e.Message); }
    }

    /// <summary>The lobby like that, for whoever sees it and whoever walks there.</summary>
    void SetLobby(Decor all)
    {
        lobby = all;
        if (den != null) den.Decor.Show(all);
        Rearranged();
    }

    /// <summary>Things stand somewhere else: nobody sits on what isn't there any more, or is stuck in the bookcase.</summary>
    void Rearranged()
    {
        var seats = (Seat[])Floor.Seats.Clone();
        Floor.Arrange(lobby);
        foreach (var g in party.Guests)
        {
            if (!g.Here) continue;
            if (g.Seat >= 0 && (seats[g.Seat].At != Floor.Seats[g.Seat].At || seats[g.Seat].Turn != Floor.Seats[g.Seat].Turn)) Upright(g);
            if (g.Now == Doing.Free && !Floor.InBedroom(g.At)) g.At = Floor.Clear(g.At);
        }
    }

    static void Upright(Guest g)
    {
        if (g.Down) g.At = Floor.Clear(Floor.Seats[g.Seat].From);
        g.Seat = -1;
        g.Set(Doing.Free);
    }

    /// <summary>A spot on one of the room's own props, wherever that is now.</summary>
    static Vector3 On(string prop, Vector3 at)
    {
        foreach (var p in lobby.All) if (p.Own && p.Of.Name == prop) return p.Moved ? p.Now.Out(p.Of.Home.In(at)) : at;
        return at;
    }

    // ------------------------------------------------------------------ in and out

    Vector3 flyAt;
    float flyYaw, flyPitch;
    bool snaps = true;
    Placement devHeld;                                        // what the mouse has picked up
    Vector3 devOff;                                           // how far its foot is from where
    float devLift;                                            // and how high above whatever it stands on
    Vector2 devFrom;                                          // where the button went down
    bool devDrags, devAgain;                                  // it's on its way; or it had been chosen before
    float devWheel;                                           // what the wheel has turned since its last whole notch: a touchpad gives a bit at a time
    float devSettles;                                         // seconds until what the keys and the wheel do to it counts as done
    readonly List<Placement> devUnder = new List<Placement>();
    readonly List<string> devPast = new List<string>();       // the layout after every change, for undo
    int devAt;                                                // which of those it is now
    string devSaved = "", devSays = "";
    float devSaid = -9f;
    List<string> devTroubles = new List<string>();
    int devTab, devPage;

    Placement Chosen { get => den.Decor.Chosen; set => den.Decor.Chosen = value; }

    bool DevReady => MayDev && !Online && !visiting && !(den != null && (den.AtYard || den.AtTree)) && over == Over.None && shot == DenRoom.Shot.Room && Filming < 0 && phase != Phase.Connecting;

    void OpenDev()
    {
        if (!DevReady) return;
        for (int p = 0; p < Party.Most; p++)
        {
            var g = party.Guests[p];
            if (g.Here && Mine(p) && g.Seat >= 0) Upright(g);
        }
        var from = den.CameraAt;
        flyAt = from.At; flyYaw = from.Turn; flyPitch = from.Lean;
        devHeld = null; devSettles = 0f; devSaid = -9f;
        devPast.Clear();
        devPast.Add(devSaved = lobby.Write());
        devAt = 0;
        devTroubles = Decor.Troubles();
        Chosen = null;
        Show(Over.Dev);
        Sfx.PlayLocal(Sound.Click, 0.5f, 0.9f);
    }

    /// <summary>Every frame. Whatever has taken them away from it, it's saved and the camera goes back.</summary>
    void StepDev()
    {
        if (over == Over.Dev) { den.Flown = (flyAt, flyYaw, flyPitch); return; }
        if (den.Flown.HasValue)
        {
            den.Flown = null;
            DropDev();
            SaveDev();
            Chosen = null;
        }
        if (!Application.isEditor && MayDev && lobbyShared != Online) LoadLobby(Online);
    }

    void CloseDev()
    {
        Show(Over.None);
        StepDev();
        Sfx.PlayLocal(Sound.Click, 0.5f, 0.7f);
    }

    void DevSay(string what) { devSays = what; devSaid = Time.unscaledTime; }

    void SaveDev()
    {
        string text = lobby.Write();
        if (text == devSaved) return;
        try
        {
            File.WriteAllText(LobbyFile, text);
            CopyLobby();
            #if UNITY_EDITOR
            UnityEditor.AssetDatabase.ImportAsset("Assets/Resources/Den/Lobby.txt");
            #endif
            devSaved = text;
            DevSay("Saved.");
            Toast("Lobby saved", Application.isEditor ? "Assets/Resources/Den/Lobby.txt" : LobbyFile, Pixel.Gold);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Can't save the lobby: " + e.Message);
            Toast("The lobby isn't saved", e.Message, Pixel.Rose);
        }
    }

    // ------------------------------------------------------------------ changing it

    /// <summary>A change is done: it can be undone from now on, and everybody walks round it.</summary>
    void Settle()
    {
        devSettles = 0f;
        string now = lobby.Write();
        if (now == devPast[devAt]) return;
        devPast.RemoveRange(devAt + 1, devPast.Count - devAt - 1);
        devPast.Add(now);
        devAt++;
        Rearranged();
        devTroubles = Decor.Troubles();
    }

    void DevUndo(int by)
    {
        if (devSettles > 0f) Settle();
        int to = devAt + by;
        if (to < 0 || to >= devPast.Count) { Sfx.PlayLocal(Sound.Bump, 0.4f); return; }
        int n = lobby.All.IndexOf(Chosen);
        string name = Chosen?.Of.Name;
        devAt = to;
        SetLobby(Decor.Read(devPast[to]));
        Chosen = n >= 0 && n < lobby.All.Count && lobby.All[n].Of.Name == name && !lobby.All[n].Gone ? lobby.All[n] : null;
        devTroubles = Decor.Troubles();
        Sfx.PlayLocal(Sound.Empty, 0.4f, by < 0 ? 0.9f : 1.2f);
    }

    /// <summary>Moves the chosen one, and settles a moment after the last of these.</summary>
    void DevChange(Posed to)
    {
        var p = Chosen;
        if (p.Of.Low && (to.At.y != p.Now.At.y || to.Size != p.Now.Size || to.Lean != p.Now.Lean)) { DevSay(p.Of.Used ? $"The {p.Of.Label.ToLowerInvariant()} stays on the floor, and as large as it is: people use it." : "The rug stays flat on the floor."); return; }
        to.Size = Mathf.Clamp(to.Size, Decor.Least, Decor.Most);
        to.At = new Vector3(Mathf.Clamp(to.At.x, Floor.KitchenLeft, Floor.RightWall), Mathf.Clamp(to.At.y, -0.5f, Floor.Tall), Mathf.Clamp(to.At.z, Floor.HallEnd, Floor.Deep));
        p.Now = to;
        den.Decor.Show(lobby);
        devSettles = 0.4f;
    }

    void DevAdd(Decoration of)
    {
        var gone = of.Own ? lobby.All.Find(p => p.Own && p.Of == of && p.Gone) : null;
        if (gone != null) { Decor.Home(gone); Chosen = gone; }
        else
        {
            // Onto the floor in the middle of the picture, or on the nearest wall there.
            Vector3 way = Gaze.To(flyYaw, flyPitch);
            float far = way.y < -0.1f ? Mathf.Min(3.5f, flyAt.y / -way.y) : 2f;
            Vector3 at = flyAt + way * far;
            var p = lobby.Add(of, Decor.Fit(of, new Posed(new Vector3(at.x, of.Hangs ? 1.5f : Floor.Ground(at.x, at.z), at.z), of.Hangs ? 180f : Mathf.Round((flyYaw + 180f) / 90f) * 90f)));
            if (of.Hangs && lobby.Drag(p, flyAt, way, Vector3.zero, 0f, true, den.Walled, out var hung)) p.Now = hung;
            Chosen = p;
        }
        den.Decor.Show(lobby);
        Settle();
        Sfx.PlayLocal(Sound.Pickup, 0.45f, 1f);
    }

    void DevCopy()
    {
        if (Chosen == null) return;
        var now = Chosen.Now;
        Vector3 right = Quaternion.Euler(0f, flyYaw, 0f) * Vector3.right;
        now.At += (Chosen.Of.Hangs ? Quaternion.Euler(0f, now.Turn, 0f) * Vector3.left : right) * (Mathf.Max(Chosen.Of.Half.x, 0.05f) * now.Size * 2f + 0.05f);
        var p = lobby.Add(Chosen.Of, Chosen.Of.Hangs ? now : Decor.Fit(Chosen.Of, now));
        p.Solid = Chosen.Solid;
        Chosen = p;
        den.Decor.Show(lobby);
        Settle();
        Sfx.PlayLocal(Sound.Pickup, 0.45f, 1.2f);
    }

    void DevRemove()
    {
        if (Chosen == null) return;
        if (!lobby.Remove(Chosen)) { DevSay($"The {Chosen.Of.Label.ToLowerInvariant()} has to stay somewhere: people use it."); Sfx.PlayLocal(Sound.Bump, 0.5f); return; }
        Chosen = null;
        den.Decor.Show(lobby);
        Settle();
        Sfx.PlayLocal(Sound.Empty, 0.6f, 0.8f);
    }

    void DevHome()
    {
        if (Chosen == null || !Chosen.Own) return;
        Decor.Home(Chosen);
        den.Decor.Show(lobby);
        Settle();
        Sfx.PlayLocal(Sound.Land, 0.4f, 1f);
    }

    void DevReset()
    {
        SetLobby(new Decor());
        Chosen = null;
        Settle();
        devTroubles = Decor.Troubles();
        DevSay("Everything is back the way it was built. Undo brings yours back.");
    }

    // ------------------------------------------------------------------ keys and mouse

    void DevKeys(float dt)
    {
        if (Controls.DevPressed()) { CloseDev(); return; }
        var d = Controls.LocalDev();
        flyYaw = Mathf.Repeat(flyYaw + d.Turn.x, 360f);
        flyPitch = Mathf.Clamp(flyPitch + d.Turn.y, -85f, 85f);
        Vector3 ahead = Gaze.To(flyYaw, flyPitch), right = Quaternion.Euler(0f, flyYaw, 0f) * Vector3.right;
        flyAt += (ahead * d.Fly.z + right * d.Fly.x + Vector3.up * d.Fly.y) * ((d.Shift ? 6f : 2.4f) * dt);

        if (d.Undo) DevUndo(-1);
        if (d.Redo) DevUndo(1);
        if (d.Save) { DropDev(); SaveDev(); }
        if (d.Snap) { snaps = !snaps; Sfx.PlayLocal(Sound.Click, 0.4f, snaps ? 1.2f : 0.9f); }
        if (d.Copy && devHeld == null) DevCopy();
        if (d.Delete && devHeld == null) DevRemove();

        devWheel = Chosen == null || devWheel * d.Wheel < 0f ? d.Wheel : devWheel + d.Wheel;
        float way = Chosen == null || Mathf.Abs(devWheel) < 0.99f ? 0f : Mathf.Sign(devWheel);
        if (way != 0f) devWheel = 0f;
        if (Chosen != null && !(way == 0f && d.Nudge == Vector2.zero))
        {
            var to = Chosen.Now;
            if (d.Ctrl) to.Size *= Mathf.Pow(snaps ? 1.05f : 1.01f, way);
            else if (d.Alt) to.Lean += way * (snaps ? 2f : 0.5f);
            else if (d.Shift) to.At.y += way * (snaps ? Decor.Step : 0.01f);
            else if (way != 0f && snaps) to.Turn = (Mathf.Round(to.Turn / Decor.TurnStep) + way) * Decor.TurnStep;
            else to.Turn += way * 2f;
            if (d.Nudge != Vector2.zero)
            {
                // The way it looks from here, along whichever wall is nearest to that. What hangs goes along its own.
                float step = snaps ? Decor.Step : 0.01f;
                Vector3 across = Chosen.Of.Hangs ? Quaternion.Euler(0f, to.Turn, 0f) * Vector3.left : Quaternion.Euler(0f, Mathf.Round(flyYaw / 90f) * 90f, 0f) * Vector3.right;
                to.At += across * (d.Nudge.x * step) + (Chosen.Of.Hangs ? Vector3.up : new Vector3(-across.z, 0f, across.x)) * (d.Nudge.y * step);
            }
            DevChange(to);
            if (devHeld != null) devLift = Mathf.Max(0f, Chosen.Now.At.y - lobby.Support(Chosen.Now.Spot, Chosen, Chosen.Now.At.y));
        }
        else if (Chosen == null) flyAt += ahead * (d.Wheel * 0.5f);
        flyAt = new Vector3(Mathf.Clamp(flyAt.x, -9f, 7f), Mathf.Clamp(flyAt.y, 0.1f, 7f), Mathf.Clamp(flyAt.z, -12f, 6f));

        DevMouse();
        if (devSettles > 0f && devHeld == null && (devSettles -= dt) <= 0f) Settle();
    }

    /// <summary>Click on something to choose it, and again for what's behind it. Drag it wherever it should go.</summary>
    void DevMouse()
    {
        if (!Controls.LocalPointer(out var pos, clicks)) { DropDev(); return; }
        var pixel = new Vector2(pos.x * Screen.height + Screen.width * 0.5f, (pos.y + 0.5f) * Screen.height);
        var top = new Vector2(pixel.x, Screen.height - pixel.y) / UI.Scale;
        bool down = false, up = !Controls.LocalPointerHeld();
        foreach (var e in clicks) if (e.Down) down = true; else up = true;
        var ray = den.Through(pixel);
        if (down && !DevCovers(top))
        {
            if (devSettles > 0f) Settle();
            den.Decor.Under(ray, devUnder);
            devAgain = Chosen != null && devUnder.Contains(Chosen);
            if (!devAgain) { Chosen = devUnder.Count > 0 ? devUnder[0] : null; if (Chosen != null) Sfx.PlayLocal(Sound.Click, 0.4f, 1.2f); }
            devHeld = Chosen;
            devFrom = pixel;
            devDrags = false;
            if (devHeld != null) Grab(ray);
        }
        if (devHeld == null) return;
        if (!devDrags && (pixel - devFrom).magnitude > 7f * UI.Scale) devDrags = true;
        if (devDrags && !up && lobby.Drag(devHeld, ray.origin, ray.direction, devOff, devLift, snaps, den.Walled, out var to) && !to.Same(devHeld.Now))
        {
            devHeld.Now = to;
            den.Decor.Show(lobby);
        }
        if (!up) return;
        if (!devDrags && devAgain && devUnder.Count > 1) { Chosen = devUnder[(devUnder.IndexOf(Chosen) + 1) % devUnder.Count]; Sfx.PlayLocal(Sound.Click, 0.4f, 1.3f); }
        DropDev();
    }

    /// <summary>Remembers where on it the mouse has got hold of it.</summary>
    void Grab(Ray ray)
    {
        devOff = Vector3.zero; devLift = 0f;
        var now = devHeld.Now;
        if (devHeld.Of.Hangs || !DenDecor.Meets(devHeld, ray, out float near, out _)) return;
        devLift = devHeld.Of.Low ? 0f : Mathf.Max(0f, now.At.y - lobby.Support(now.Spot, devHeld, now.At.y));
        // Not above what the camera can look down on.
        float up = Mathf.Clamp(ray.GetPoint(near).y - now.At.y, 0f, Mathf.Max(0f, ray.origin.y - now.At.y - 0.4f));
        if (ray.direction.y > -0.02f) return;
        Vector3 at = ray.GetPoint((ray.origin.y - now.At.y - up) / -ray.direction.y);
        devOff = new Vector3(now.At.x - at.x, up, now.At.z - at.z);
    }

    void DropDev()
    {
        if (devHeld == null && devSettles <= 0f) return;
        if (devHeld != null && devDrags) Sfx.PlayLocal(Sound.Land, 0.4f, 0.9f);
        devHeld = null; devDrags = false;
        Settle();
    }

    // ------------------------------------------------------------------ over the picture

    static Rect DevList => new Rect(34f, 150f, 434f, 790f);
    Rect DevPanel => Chosen == null ? default : new Rect(UI.W - 384f, 150f, 350f, Chosen.Own ? 372f : 312f);
    /// <summary>Next to the menu's button, or where the DEV button is in the room.</summary>
    static Rect DevButton => new Rect(34f, 88f, 150f, 44f);

    /// <summary>There's a button or a window there, so a click isn't for the room.</summary>
    bool DevCovers(Vector2 at) => at.y < 142f || at.y > 1080f - 116f || Pixel.Grow(DevList, 12f).Contains(at) || Chosen != null && Pixel.Grow(DevPanel, 12f).Contains(at);

    static readonly string[] DevTabs = { "LOBBY", "SHOP", "YOURS", "PAINT" };
    const int PaintTab = 3;
    readonly List<Decoration> devOffer = new List<Decoration>();

    void DrawDev(float w, float h)
    {
        Pixel.Title(new Rect(34, 28, 700, 50), "LOBBY EDITOR", 45, TextAnchor.MiddleLeft);
        bool Press(ref float x, float wide, string label, bool on = false, bool danger = false)
        {
            var r = new Rect(x, 88f, wide, 44f);
            x += wide + 14f;
            bool hit = Pixel.Button(r, label, 28, danger, on);
            Pixel.Edge(r);
            return hit;
        }
        float at = 34f;
        if (Press(ref at, 110f, "UNDO")) DevUndo(-1);
        if (Press(ref at, 110f, "REDO")) DevUndo(1);
        if (Press(ref at, 190f, snaps ? "G  SNAP: ON" : "G  SNAP: OFF", snaps)) snaps = !snaps;
        if (Press(ref at, 170f, "RESET ALL", false, true)) DevReset();
        if (Pixel.Button(MenuButton, "DONE")) { CloseDev(); return; }
        Pixel.Edge(MenuButton);

        DrawDevList();
        if (Chosen != null) DrawDevPanel();

        if (Time.unscaledTime - devSaid < 3.5f) Pixel.Say(new Rect(34, h - 190, w - 68, 40), devSays, 34, Pixel.Gold);
        if (devTroubles.Count > 0) Pixel.Say(new Rect(34, h - 146, w - 68, 40), "Nobody gets there any more: " + string.Join(", ", devTroubles), 34, Pixel.Rose);
        Pixel.Say(new Rect(34, h - 100, w - 68, 40), "Drag: move  ·  Wheel: turn  ·  Shift + wheel: up, down  ·  Ctrl + wheel: size  ·  Alt + wheel: lean  ·  Arrows: nudge", 34, Color.white);
        Pixel.Say(new Rect(34, h - 56, w - 68, 40), "WASD, Q, E: fly  ·  Right mouse button: look  ·  C: copy  ·  Del: remove  ·  Z, Y: undo, redo  ·  F2: done", 34, Pixel.Mist);
    }

    /// <summary>All that could be put there.</summary>
    void DrawDevList()
    {
        var r = DevList;
        Pixel.Window(r);
        for (int i = 0; i < DevTabs.Length; i++)
            if (Pixel.Button(new Rect(r.x + 14f + i * 102f, r.y + 14f, 98f, 40f), DevTabs[i], 28, false, i == devTab)) { devTab = i; devPage = 0; }
        if (devTab == PaintTab) { DrawDevPaint(new Rect(r.x + 20f, r.y + 76f, r.width - 40f, r.height - 96f)); return; }
        devOffer.Clear();
        foreach (var p in Props.All) if ((p.Own ? 0 : p.Name.StartsWith(Props.Added) ? 2 : 1) == devTab) devOffer.Add(p);
        if (devOffer.Count == 0) UI.PixelText(new Rect(r.x + 24f, r.y + 76f, r.width - 48f, 400f), "Put your own models (.fbx, .obj, .blend or prefabs) into\nAssets / Resources / LobbyProps\nand start the game again.", 34, Color.white);
        const int rows = 15;
        const float tall = 44f;
        int pages = Mathf.Max(1, (devOffer.Count + rows - 1) / rows);
        devPage = Mathf.Clamp(devPage, 0, pages - 1);
        for (int i = devPage * rows; i < Mathf.Min(devOffer.Count, (devPage + 1) * rows); i++)
        {
            var of = devOffer[i];
            bool gone = of.Own && lobby.All.Exists(p => p.Own && p.Of == of && p.Gone);
            var row = new Rect(r.x + 14f, r.y + 68f + (i - devPage * rows) * tall, r.width - 28f, tall - 8f);
            bool hit = UI.Hit(row, out bool hot);
            if (hot) UI.Fill(row, Pixel.Gold);
            UI.Pixels(new Rect(row.x + 8f, row.y, row.width - 16f, row.height), (gone ? "Bring back: " : "+ ") + of.Label, 28, hot ? Pixel.Ink : gone ? Pixel.Rose : Color.white, TextAnchor.MiddleLeft);
            if (hit) DevAdd(of);
        }
        if (pages < 2) return;
        var foot = new Rect(r.x + 14f, r.yMax - 52f, 60f, 40f);
        if (Pixel.Button(foot, "<", 28)) devPage = (devPage + pages - 1) % pages;
        UI.Pixels(new Rect(r.x, foot.y, r.width, foot.height), $"{devPage + 1} / {pages}", 28, Pixel.Mist);
        if (Pixel.Button(new Rect(r.xMax - 74f, foot.y, 60f, 40f), ">", 28)) devPage = (devPage + 1) % pages;
    }

    static readonly string[] DevSurfaces = { "WALLPAPER", "TRIM", "WOOD BOARDS" };
    static readonly uint[] DevPaints =
    {
        0xf2ecdc, 0xd9cdb0, 0xb9b4a8, 0x8a8f94, 0x4a4f5a, 0x26262b,
        0xe8b7a0, 0xd98c4a, 0xb8432f, 0x7a2f2a, 0xe0a93a, 0x6b4326,
        0xa9b89a, 0x5f7f5a, 0x2f5a45, 0x9fc4c9, 0x3f7f8c, 0x24508a,
        0x1f2c4f, 0xb7a6d6, 0x5a3f7a, 0xe6a8b8, 0xc24a72, 0xffffff,
    };
    int devSurface;
    Vector3 devTone; // the sliders: hue, how strong, how light. A grey has no hue to go back to, so they remember it

    static uint DevHex(Vector3 tone)
    {
        Color32 c = Color.HSVToRGB(tone.x, tone.y, tone.z);
        return (uint)(c.r << 16 | c.g << 8 | c.b);
    }

    void DevPaint(uint? colour)
    {
        if (lobby.Paint[devSurface] == colour) return;
        lobby.Paint[devSurface] = colour;
        DenLook.Paint(lobby);
        devSettles = 0.4f;
    }

    /// <summary>What colour the walls are.</summary>
    void DrawDevPaint(Rect r)
    {
        float y = r.y;
        for (int i = 0; i < DevSurfaces.Length; i++, y += 58f)
        {
            if (Pixel.Button(new Rect(r.x, y, r.width - 70f, 46f), DevSurfaces[i], 28, false, i == devSurface)) devSurface = i;
            var chip = new Rect(r.xMax - 54f, y + 2f, 48f, 42f);
            UI.Fill(chip, DenLook.Rgb(lobby.Paint[i] ?? Decor.Built[i]));
            Pixel.Ring(chip, 0f, 3f, Color.white);
        }
        uint now = lobby.Paint[devSurface] ?? Decor.Built[devSurface];
        y += 14f;
        const int across = 6;
        float wide = r.width / across;
        for (int i = 0; i < DevPaints.Length; i++)
        {
            var chip = new Rect(r.x + i % across * wide + 5f, y + i / across * 52f, wide - 10f, 42f);
            bool hit = UI.Hit(chip, out bool hot);
            UI.Fill(chip, DenLook.Rgb(DevPaints[i]));
            Pixel.Ring(chip, 0f, 3f, hot || DevPaints[i] == now ? Pixel.Gold : Pixel.Ink);
            if (hit) { DevPaint(DevPaints[i]); now = DevPaints[i]; }
        }
        y += (DevPaints.Length + across - 1) / across * 52f + 14f;
        if (DevHex(devTone) != now) { var c = DenLook.Rgb(now); Color.RGBToHSV(c, out devTone.x, out devTone.y, out devTone.z); }
        bool turned = false;
        void Tune(string label, ref float value, Color c)
        {
            UI.Pixels(new Rect(r.x, y, 110f, 44f), label, 28, Color.white, TextAnchor.MiddleLeft);
            turned |= UI.Slider(new Rect(r.x + 110f, y, r.width - 110f, 44f), ref value, c, 0.02f);
            y += 52f;
        }
        Tune("HUE", ref devTone.x, Color.HSVToRGB(devTone.x, 1f, 1f));
        Tune("COLOR", ref devTone.y, Color.HSVToRGB(devTone.x, devTone.y, 1f));
        Tune("LIGHT", ref devTone.z, Color.HSVToRGB(0f, 0f, devTone.z));
        if (turned) { now = DevHex(devTone); DevPaint(now); }
        UI.Pixels(new Rect(r.x, y + 8f, 150f, 46f), "#" + now.ToString("X6"), 28, Pixel.Mist, TextAnchor.MiddleLeft);
        if (lobby.Paint[devSurface].HasValue && Pixel.Button(new Rect(r.xMax - 246f, y + 8f, 240f, 46f), "AS IT WAS BUILT", 28)) DevPaint(null);
    }

    /// <summary>The chosen one, and what can be done with it.</summary>
    void DrawDevPanel()
    {
        var p = Chosen;
        var r = DevPanel;
        Pixel.Window(r);
        UI.Pixels(new Rect(r.x + 16f, r.y + 12f, r.width - 32f, 40f), p.Of.Label, 37, Pixel.Gold);
        var now = p.Now;
        UI.Pixels(new Rect(r.x + 16f, r.y + 54f, r.width - 32f, 32f), $"x {now.At.x:0.00}   y {now.At.y:0.00}   z {now.At.z:0.00}", 28, Color.white);
        UI.Pixels(new Rect(r.x + 16f, r.y + 84f, r.width - 32f, 32f), $"turn {Mathf.Repeat(now.Turn, 360f):0}   lean {Mathf.DeltaAngle(0f, now.Lean):0.#}   size {now.Size:0.00}", 28, Color.white);
        var b = new Rect(r.x + 20f, r.y + 128f, r.width - 40f, 46f);
        bool Next(string label, bool on = false, bool danger = false) { bool hit = Pixel.Button(b, label, 28, danger, on); b.y += 60f; return hit; }
        if (Next(p.Solid ? "PEOPLE WALK ROUND IT" : "PEOPLE WALK THROUGH IT", p.Solid)) { p.Solid = !p.Solid; Settle(); }
        if (Next("COPY")) { DevCopy(); return; }
        if (p.Own && Next("BACK WHERE IT WAS")) { DevHome(); return; }
        if (Next("REMOVE", false, true)) DevRemove();
    }
}
