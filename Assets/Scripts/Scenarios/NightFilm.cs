using UnityEngine;

/// <summary>
/// Makes a horror film from around 1930 of what a player's camera sees in Until Sunrise. See NightFilm.shader. It takes the
/// place of PostFx, and isn't one of the "Glow effects" a player can switch off: the game is lit for it. The words of the game
/// are printed on the film too, so they shake and fade along with the picture: draw them between Print() and Printed().
/// </summary>
[RequireComponent(typeof(Camera))]
public sealed class NightFilm : MonoBehaviour
{
    /// <summary>Player setting (menu → Settings). Off: no flicker, no jumping, no white flashes and no dirt.</summary>
    public static bool Flicker = true;

    /// <summary>Frames a second, however smoothly the game itself runs.</summary>
    public const float Rate = 18f;
    /// <summary>Which frame the projector is on. Slower with Flicker off: only the grain still moves.</summary>
    public static int Frame => (int)(Time.unscaledTime % 3600f * (Flicker ? Rate : 6f));

    /// <summary>What a player's film shows besides the picture.</summary>
    public struct Mood
    {
        /// <summary>0 to 1: how near it is, how hard the picture was just knocked, how fast you're going, and the white flash where two strips are joined.</summary>
        public float Fear, Jolt, Speed, Splice;
        /// <summary>How much light the film gets.</summary>
        public float Light;
        /// <summary>How far the night is along, 0 to 1 at sunrise.</summary>
        public float Dawn;
        /// <summary>The countdown strip: how far round its hand is. Below 0: the picture.</summary>
        public float Leader;
    }

    /// <summary>Whose eyes these are.</summary>
    public int Player;

    static readonly int film = Shader.PropertyToID("_Film"), mood = Shader.PropertyToID("_FilmMood"), part = Shader.PropertyToID("_FilmPart"), source = Shader.PropertyToID("_FilmSource"), leader = Shader.PropertyToID("_FilmLeader"), words = Shader.PropertyToID("_FilmInk");
    static readonly int[] softs = { Shader.PropertyToID("_FilmSoft1"), Shader.PropertyToID("_FilmSoft2"), Shader.PropertyToID("_FilmSoft3"), Shader.PropertyToID("_FilmSoft4") };
    static readonly Mood[] moods = new Mood[2];
    static readonly int[] told = { -10, -10 };
    static Material material;
    static bool unavailable;
    static RenderTexture ink, before;
    static int inked = -10;

    readonly RenderTexture[] chain = new RenderTexture[6];
    Camera cam;

    static readonly System.Collections.Generic.List<NightFilm> running = new System.Collections.Generic.List<NightFilm>();

    void Awake() { cam = GetComponent<Camera>(); running.Add(this); }
    void OnDestroy() => running.Remove(this);

    /// <summary>Where on a player's picture something in the graveyard is, from 0 to 1 with y down. False if it's behind them.</summary>
    public static bool Spot(int player, Vector3 at, out Vector2 where)
    {
        where = default;
        foreach (var f in running)
        {
            if (f == null || f.Player != player) continue;
            var p = f.cam.WorldToViewportPoint(at);
            where = new Vector2(p.x, 1f - p.y);
            return p.z > 0.1f;
        }
        return false;
    }

    /// <summary>False if this machine can't run it. Then there's the plain picture, and the words go straight on the screen.</summary>
    public static bool Works
    {
        get
        {
            if (material != null) return true;
            if (unavailable) return false;
            var s = Resources.Load<Shader>("NightFilm");
            if (s == null || !s.isSupported) { unavailable = true; return false; }
            material = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
            return true;
        }
    }

    /// <summary>What a player's film is to show, until it's told otherwise. Tell it every frame.</summary>
    public static void Set(int player, Mood m) { moods[player] = m; told[player] = Time.frameCount; }

    // ---------------------------------------------------------------- the words

    /// <summary>
    /// From here on, whatever is drawn lands on the film. White is white ink, green is black ink, and black takes off both.
    /// False if there's nothing to draw now. `clean`: without what's on it already.
    /// </summary>
    public static bool Print(bool clean)
    {
        if (Event.current.type != EventType.Repaint) return false;
        if (!Works) return true;
        if (ink == null || ink.width != Screen.width || ink.height != Screen.height)
        {
            if (ink != null) { ink.Release(); Destroy(ink); }
            ink = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Night film's words", hideFlags = HideFlags.HideAndDontSave };
            clean = true;
        }
        before = RenderTexture.active;
        RenderTexture.active = ink;
        if (clean) GL.Clear(false, true, Color.clear);
        inked = Time.frameCount;
        return true;
    }

    public static void Printed()
    {
        if (!Works) return;
        RenderTexture.active = before;
        before = null;
    }

    // ---------------------------------------------------------------- the picture

    void OnRenderImage(RenderTexture seen, RenderTexture shown)
    {
        if (!Works) { Graphics.Blit(seen, shown); return; }
        int me = Mathf.Clamp(Player, 0, 1);
        var m = Time.frameCount - told[me] <= 2 ? moods[me] : new Mood { Light = 1f, Leader = -1f };
        float aspect = seen.width / (float)seen.height, night = m.Dawn;

        material.SetVector(film, new Vector4(Frame, Flicker ? 1f : 0f, m.Light, aspect));
        material.SetVector(mood, new Vector4(m.Fear, Flicker ? m.Jolt : m.Jolt * 0.3f, m.Speed, Flicker ? m.Splice : 0f));
        material.SetVector(part, new Vector4(cam.rect.x, cam.rect.y, cam.rect.width, cam.rect.height));
        material.SetVector(leader, new Vector4(m.Leader >= 0f ? 1f : 0f, m.Leader, 0f, 0f));
        // Before the sun is up it's the moon that shines through the trees.
        bool sun = night > 0.5f;
        var at = cam.WorldToViewportPoint(transform.position + (sun ? Graveyard.SunAt(night) : Graveyard.MoonAt(night)) * 100f);
        float off = at.z > 0f ? Mathf.Max(Mathf.Abs(at.x - 0.5f), Mathf.Abs(at.y - 0.5f)) - 0.5f : 1f; // fades as it leaves the picture
        material.SetVector(source, new Vector4(at.x, at.y, (sun ? 1.5f * (night - 0.4f) : 0.2f * (1f - night * 2f)) * Mathf.Clamp01(1f - off * 2.5f), 0f));
        // Words that nobody has drawn for a moment are gone.
        material.SetTexture(words, ink != null && Time.frameCount - inked <= 2 ? (Texture)ink : Texture2D.blackTexture);

        for (int i = 0; i < chain.Length; i++)
        {
            int h = Mathf.Max(2, 540 >> i); // whatever the screen, or the glow would shrink on a big one
            chain[i] = RenderTexture.GetTemporary(Mathf.Max(2, Mathf.RoundToInt(h * aspect)), h, 0, RenderTextureFormat.ARGBHalf);
            chain[i].filterMode = FilterMode.Bilinear;
            chain[i].wrapMode = TextureWrapMode.Clamp;
            Graphics.Blit(i == 0 ? seen : chain[i - 1], chain[i], material, i == 0 ? 0 : 1);
        }
        material.SetTexture(softs[0], chain[0]);
        material.SetTexture(softs[1], chain[1]);
        material.SetTexture(softs[2], chain[3]);
        material.SetTexture(softs[3], chain[5]);
        Graphics.Blit(seen, shown, material, 2);
        foreach (var c in chain) RenderTexture.ReleaseTemporary(c);
    }
}
