using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// What the TVs in the living room show: the end of the latest round of every game that was played on this machine, as it was
/// on the screen, only small and at ten pictures a second. Each is one JPG with ten pictures to a row, in a folder next to the
/// player's settings. Next to it goes one with four larger shots from all through the round, for the list of games on the TV.
/// For games that were never played here there may be one that came with the game: see Assets/Editor/TvMenu.cs.
/// GameManager.DenTv.cs says when to film, and what's on.
/// </summary>
public sealed class Highlights
{
    public const float Rate = 10f; // pictures a second
    const int Wide = 96, High = 72, Row = 10, Most = 100, Least = 20;
    /// <summary>How many shots there are of a game, two to a row, and how large they are.</summary>
    public const int Shots = 4, ShotWide = 512, ShotHigh = 320;

    /// <summary>Where those from this machine are, and in Resources those that came with the game.</summary>
    public static string Folder => Path.Combine(Application.persistentDataPath, "Tv");
    public const string Shipped = "Den/Tv/Clips/";

    readonly Color32[][] reel = new Color32[Most][]; // goes round: the oldest picture makes room for the newest
    int shot, take;                                  // how many there have been this round, and which round it is
    float next;
    readonly List<Color32[]> stills = new List<Color32[]>(); // larger ones, evenly over the round so far
    float gap = 1f, nextStill;                       // seconds between two of them

    /// <summary>To be called at the very end of every frame of a round, when all of it is on the screen.</summary>
    public void Shoot()
    {
        if (Time.unscaledTime < next || !SystemInfo.supportsAsyncGPUReadback) return;
        next = Mathf.Max(next + 1f / Rate, Time.unscaledTime + 0.5f / Rate);

        var was = RenderTexture.active;
        var screen = RenderTexture.GetTemporary(Screen.width, Screen.height, 0);
        ScreenCapture.CaptureScreenshotIntoRenderTexture(screen);
        bool still = shot > 0 && Time.unscaledTime >= nextStill;
        var large = still ? Middle(screen, ShotWide, ShotHigh) : null;
        var small = Middle(screen, Wide, High);
        RenderTexture.ReleaseTemporary(screen);
        RenderTexture.active = was;

        // They get here a few frames later. Waiting for them would be felt in the game.
        int of = take;
        AsyncGPUReadback.Request(small, 0, TextureFormat.RGBA32, done =>
        {
            RenderTexture.ReleaseTemporary(small);
            if (done.hasError || of != take) return;
            int at = shot++ % Most;
            if (reel[at] == null) reel[at] = new Color32[Wide * High];
            done.GetData<Color32>().CopyTo(reel[at]);
        });
        if (!still) return;
        nextStill = Time.unscaledTime + gap;
        AsyncGPUReadback.Request(large, 0, TextureFormat.RGBA32, done =>
        {
            RenderTexture.ReleaseTemporary(large);
            if (done.hasError || of != take) return;
            stills.Add(done.GetData<Color32>().ToArray());
            if (stills.Count < Shots * 2) return;
            for (int i = Shots - 1; i >= 0; i--) stills.RemoveAt(i * 2); // enough: only every other one, and half as often from now on
            gap *= 2f;
        });
    }

    /// <summary>The middle of the screen in that size, as much of it as has the same shape. Whoever asks has to release it.</summary>
    static RenderTexture Middle(RenderTexture screen, int wide, int high)
    {
        // Where pictures begin at the top, the screen comes out upside down.
        float across = Mathf.Min(1f, Screen.height * (float)wide / high / Screen.width), up = Mathf.Min(1f, Screen.width * (float)high / wide / Screen.height);
        bool flip = SystemInfo.graphicsUVStartsAtTop;
        Vector2 scale = new Vector2(across, flip ? -up : up), off = new Vector2((1f - across) / 2f, flip ? (1f + up) / 2f : (1f - up) / 2f);
        var from = screen;
        // Half the size at a time, or thin things would flicker.
        for (int w = (int)(Screen.width * across) / 2, h = (int)(Screen.height * up) / 2; ; w /= 2, h /= 2)
        {
            bool last = w < wide * 2 || h < high * 2;
            var to = RenderTexture.GetTemporary(last ? wide : w, last ? high : h, 0);
            from.filterMode = FilterMode.Bilinear;
            Graphics.Blit(from, to, scale, off);
            if (from != screen) RenderTexture.ReleaseTemporary(from);
            from = to;
            scale = Vector2.one;
            off = Vector2.zero;
            if (last) return to;
        }
    }

    /// <summary>The round is over: this is what the TVs show of that game from now on. Takes a moment.</summary>
    public void Keep(string game)
    {
        int n = Mathf.Min(shot, Most) / Row * Row, first = shot - n;
        var larger = stills.ToArray();
        Drop();
        if (n < Least) return;
        var sheet = new Texture2D(Row * Wide, n / Row * High, TextureFormat.RGB24, false);
        for (int i = 0; i < n; i++) sheet.SetPixels32(i % Row * Wide, sheet.height - (i / Row + 1) * High, Wide, High, reel[(first + i) % Most]);
        Write(game, sheet);
        if (larger.Length < Shots) return;
        sheet = new Texture2D(2 * ShotWide, Shots / 2 * ShotHigh, TextureFormat.RGB24, false);
        for (int i = 0; i < Shots; i++) sheet.SetPixels32(i % 2 * ShotWide, sheet.height - (i / 2 + 1) * ShotHigh, ShotWide, ShotHigh, larger[(2 * i + 1) * larger.Length / (2 * Shots)]);
        Write(game + ShotsOf, sheet);
    }

    static void Write(string name, Texture2D sheet)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Mine(name), sheet.EncodeToJPG(80));
        }
        catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException) { Debug.LogWarning("1v1 Arena: no highlights kept. " + e.Message); }
        Object.Destroy(sheet);
    }

    /// <summary>Forgets what was filmed since the last time.</summary>
    public void Drop()
    {
        shot = 0;
        stills.Clear();
        gap = 1f;
        nextStill = 0f;
        take++;
    }

    /// <summary>What the file with the larger shots has after the game's name.</summary>
    public const string ShotsOf = "-shots";

    static string Mine(string name) => Path.Combine(Folder, name + ".jpg");

    /// <summary>The highlights of a game, or null. Whoever asks has to destroy them.</summary>
    public static Texture2D Load(string game)
    {
        var sheet = Read(game, FilterMode.Point);
        if (sheet == null || sheet.width == Row * Wide && sheet.height >= High && sheet.height % High == 0) return sheet;
        Object.Destroy(sheet);
        return null;
    }

    /// <summary>The larger shots of a game, two to a row, or null. Whoever asks has to destroy them.</summary>
    public static Texture2D LoadShots(string game)
    {
        var sheet = Read(game + ShotsOf, FilterMode.Bilinear);
        if (sheet == null || sheet.width == 2 * ShotWide && sheet.height == Shots / 2 * ShotHigh) return sheet;
        Object.Destroy(sheet);
        return null;
    }

    /// <summary>Whether there are any, from this machine or with the game.</summary>
    public static bool HasShots(string game) => File.Exists(Mine(game + ShotsOf)) || Resources.Load<TextAsset>(Shipped + game + ShotsOf) != null;

    static Texture2D Read(string name, FilterMode filter)
    {
        byte[] jpg = null;
        if (File.Exists(Mine(name)))
        {
            try { jpg = File.ReadAllBytes(Mine(name)); }
            catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException) { }
        }
        else
        {
            var asset = Resources.Load<TextAsset>(Shipped + name);
            if (asset != null) { jpg = asset.bytes; Resources.UnloadAsset(asset); }
        }
        if (jpg == null) return null;
        var sheet = new Texture2D(2, 2, TextureFormat.RGB24, false) { filterMode = filter, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        if (sheet.LoadImage(jpg, true)) return sheet;
        Object.Destroy(sheet);
        return null;
    }

    /// <summary>How long they are, in seconds.</summary>
    public static float Long(Texture2D sheet) => sheet.height / High * Row / Rate;

    /// <summary>Where on them the picture is that shows after so many seconds. They start over at the end.</summary>
    public static Rect At(Texture2D sheet, float seconds)
    {
        const float In = 0.05f; // so that nothing of the next one shows
        int rows = sheet.height / High, n = (int)(seconds * Rate) % (rows * Row);
        return new Rect((n % Row * Wide + In) / sheet.width, ((rows - 1 - n / Row) * High + In) / sheet.height, (Wide - In * 2f) / sheet.width, (High - In * 2f) / sheet.height);
    }
}
