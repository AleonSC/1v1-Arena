using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// What the TVs in the living room show: the end of the latest round of every game that was played on this machine, as it was
/// on the screen, only small and at ten pictures a second. Each is one JPG with ten pictures to a row, in a folder next to the
/// player's settings. For games that were never played here there may be one that came with the game: see Assets/Editor/TvMenu.cs.
/// GameManager.DenTv.cs says when to film, and what's on.
/// </summary>
public sealed class Highlights
{
    public const float Rate = 10f; // pictures a second
    const int Wide = 96, High = 72, Row = 10, Most = 100, Least = 20;

    /// <summary>Where those from this machine are, and in Resources those that came with the game.</summary>
    public static string Folder => Path.Combine(Application.persistentDataPath, "Tv");
    public const string Shipped = "Den/Tv/Clips/";

    readonly Color32[][] reel = new Color32[Most][]; // goes round: the oldest picture makes room for the newest
    int shot, take;                                  // how many there have been this round, and which round it is
    float next;

    /// <summary>To be called at the very end of every frame of a round, when all of it is on the screen.</summary>
    public void Shoot()
    {
        if (Time.unscaledTime < next || !SystemInfo.supportsAsyncGPUReadback) return;
        next = Mathf.Max(next + 1f / Rate, Time.unscaledTime + 0.5f / Rate);

        var was = RenderTexture.active;
        var from = RenderTexture.GetTemporary(Screen.width, Screen.height, 0);
        ScreenCapture.CaptureScreenshotIntoRenderTexture(from);
        // The middle of it, as wide as a TV. Where pictures begin at the top, the screen comes out upside down.
        float across = Mathf.Min(1f, Screen.height * (float)Wide / High / Screen.width), up = Mathf.Min(1f, Screen.width * (float)High / Wide / Screen.height);
        bool flip = SystemInfo.graphicsUVStartsAtTop;
        Vector2 scale = new Vector2(across, flip ? -up : up), off = new Vector2((1f - across) / 2f, flip ? (1f + up) / 2f : (1f - up) / 2f);
        // Half the size at a time, or thin things would flicker.
        for (int w = (int)(Screen.width * across) / 2, h = (int)(Screen.height * up) / 2; ; w /= 2, h /= 2)
        {
            bool last = w < Wide * 2 || h < High * 2;
            var to = RenderTexture.GetTemporary(last ? Wide : w, last ? High : h, 0);
            from.filterMode = FilterMode.Bilinear;
            Graphics.Blit(from, to, scale, off);
            RenderTexture.ReleaseTemporary(from);
            from = to;
            scale = Vector2.one;
            off = Vector2.zero;
            if (last) break;
        }
        RenderTexture.active = was;

        // It gets here a few frames later. Waiting for it would be felt in the game.
        int of = take;
        AsyncGPUReadback.Request(from, 0, TextureFormat.RGBA32, done =>
        {
            RenderTexture.ReleaseTemporary(from);
            if (done.hasError || of != take) return;
            int at = shot++ % Most;
            if (reel[at] == null) reel[at] = new Color32[Wide * High];
            done.GetData<Color32>().CopyTo(reel[at]);
        });
    }

    /// <summary>The round is over: this is what the TVs show of that game from now on. Takes a moment.</summary>
    public void Keep(string game)
    {
        int n = Mathf.Min(shot, Most) / Row * Row, first = shot - n;
        Drop();
        if (n < Least) return;
        var sheet = new Texture2D(Row * Wide, n / Row * High, TextureFormat.RGB24, false);
        for (int i = 0; i < n; i++) sheet.SetPixels32(i % Row * Wide, sheet.height - (i / Row + 1) * High, Wide, High, reel[(first + i) % Most]);
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Mine(game), sheet.EncodeToJPG(80));
        }
        catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException) { Debug.LogWarning("1v1 Arena: no highlights kept. " + e.Message); }
        Object.Destroy(sheet);
    }

    /// <summary>Forgets what was filmed since the last time.</summary>
    public void Drop()
    {
        shot = 0;
        take++;
    }

    static string Mine(string game) => Path.Combine(Folder, game + ".jpg");

    /// <summary>The highlights of a game, or null. Whoever asks has to destroy them.</summary>
    public static Texture2D Load(string game)
    {
        byte[] jpg = null;
        if (File.Exists(Mine(game)))
        {
            try { jpg = File.ReadAllBytes(Mine(game)); }
            catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException) { }
        }
        else
        {
            var asset = Resources.Load<TextAsset>(Shipped + game);
            if (asset != null) { jpg = asset.bytes; Resources.UnloadAsset(asset); }
        }
        if (jpg == null) return null;
        var sheet = new Texture2D(2, 2, TextureFormat.RGB24, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        if (sheet.LoadImage(jpg, true) && sheet.width == Row * Wide && sheet.height >= High && sheet.height % High == 0) return sheet;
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
