using UnityEngine;

/// <summary>
/// Bloom, light shafts, colour grade, vignette and film grain on a camera (Built-in render pipeline). Make.Cam adds it to every
/// scenario camera; tune the fields in BuildWorld. The Mirror copies them to the online joiner.
/// </summary>
[RequireComponent(typeof(Camera))]
public class PostFx : MonoBehaviour
{
    /// <summary>Player setting (menu → Settings).</summary>
    public static bool On = true;

    public float Bloom = 0.8f, Threshold = 0.65f, Vignette = 0.35f, Saturation = 1.1f, Contrast = 0.25f;
    /// <summary>Soft shade in corners and where things touch, 0 to 1. Off unless a scenario asks for it.</summary>
    public float Occlusion;
    /// <summary>Sense of speed, 0 to 1: smears the edges of the picture outwards.</summary>
    public float Rush;
    /// <summary>Tints: what the shadows and the bright parts are multiplied by. White leaves them alone.</summary>
    public Color Dark = Color.white, Light = Color.white;
    /// <summary>Film grain, and red and blue drifting apart towards the edges. Both 0 (off) to about 1.</summary>
    public float Grain, Fringe;
    /// <summary>
    /// Rays of light streaming past whatever stands in front of the sun or moon: how strong, and which way the light is.
    /// Needs the camera's depth texture (Camera.depthTextureMode).
    /// </summary>
    public float Shafts;
    public Vector3 ShaftsFrom = Vector3.up;
    /// <summary>
    /// Run over the picture before anything else: its first pass, then its second, which also gets the picture as it was in _Source.
    /// It may read the depth. Null: nothing.
    /// </summary>
    public Material Before;

    const int Levels = 5;
    static Material material;
    static bool unavailable;
    readonly RenderTexture[] chain = new RenderTexture[Levels];
    Camera cam;

    void Awake() => cam = GetComponent<Camera>();

    static bool Ready()
    {
        if (material != null) return true;
        if (unavailable) return false;
        var shader = Resources.Load<Shader>("ArenaPost");
        if (shader == null || !shader.isSupported) { unavailable = true; return false; }
        material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        return true;
    }

    /// <summary>The scenario's defaults for dark, glowing scenes / for bright daylight scenes.</summary>
    public void Set(float bloom, float threshold, float vignette, float saturation, float contrast)
    {
        Bloom = bloom; Threshold = threshold; Vignette = vignette; Saturation = saturation; Contrast = contrast;
    }

    void OnPreCull()
    {
        if (Occlusion <= 0f && Before == null || !On) return;
        cam.depthTextureMode |= DepthTextureMode.Depth;
    }

    /// <summary>A half-size picture of how shut in every spot is.</summary>
    RenderTexture Shade(RenderTexture source)
    {
        int w = Mathf.Max(1, source.width / 2), h = Mathf.Max(1, source.height / 2);
        var a = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        var b = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        float tall = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        material.SetVector("_View", new Vector4(tall * cam.aspect, tall, 1f / source.width, 1f / source.height));
        Graphics.Blit(source, a, material, 6);
        material.SetVector("_Step", new Vector4(1f / w, 0f, 0f, 0f));
        Graphics.Blit(a, b, material, 7);
        material.SetVector("_Step", new Vector4(0f, 1f / h, 0f, 0f));
        Graphics.Blit(b, a, material, 7);
        RenderTexture.ReleaseTemporary(b);
        return a;
    }

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (!On || !Ready()) { Graphics.Blit(source, destination); return; }

        material.SetFloat("_Threshold", Threshold);
        material.SetFloat("_Bloom", Bloom);
        material.SetFloat("_Vignette", Vignette);
        material.SetFloat("_Saturation", Saturation);
        material.SetFloat("_Contrast", Contrast);
        material.SetFloat("_Rush", Rush);
        var shade = Occlusion > 0f && cam != null ? Shade(source) : null;
        material.SetFloat("_Occlusion", shade != null ? Occlusion : 0f);
        material.SetTexture("_OccludeTex", shade != null ? (Texture)shade : Texture2D.whiteTexture);

        var picture = source;
        if (Before != null)
        {
            // Half floats whatever the camera has: the first pass keeps something for the second in the alpha.
            var between = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGBHalf);
            picture = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGBHalf);
            Graphics.Blit(source, between, Before, 0);
            Before.SetTexture("_Source", source);
            Graphics.Blit(between, picture, Before, 1);
            RenderTexture.ReleaseTemporary(between);
        }

        // Shrink the bright parts step by step, then add the steps back together on the way up.
        int w = source.width / 2, h = source.height / 2, used = 0;
        for (int i = 0; i < Levels && w >= 4 && h >= 4; i++, w /= 2, h /= 2)
        {
            chain[i] = RenderTexture.GetTemporary(w, h, 0, source.format);
            chain[i].filterMode = FilterMode.Bilinear;
            Graphics.Blit(i == 0 ? picture : chain[i - 1], chain[i], material, i == 0 ? 0 : 1);
            used++;
        }
        for (int i = used - 1; i > 0; i--) Graphics.Blit(chain[i], chain[i - 1], material, 2);

        material.SetTexture("_BloomTex", used > 0 ? (Texture)chain[0] : Texture2D.blackTexture);
        material.SetColor("_Dark", Dark);
        material.SetColor("_Light", Light);
        material.SetFloat("_Grain", Grain * 0.075f);
        material.SetFloat("_Fringe", Fringe);
        var rays = DrawShafts(picture);
        material.SetTexture("_ShaftTex", rays != null ? (Texture)rays : Texture2D.blackTexture);
        Graphics.Blit(picture, destination, material, 3);
        if (picture != source) RenderTexture.ReleaseTemporary(picture);
        if (rays != null) RenderTexture.ReleaseTemporary(rays);
        if (shade != null) RenderTexture.ReleaseTemporary(shade);
        for (int i = 0; i < used; i++) { RenderTexture.ReleaseTemporary(chain[i]); chain[i] = null; }
    }

    /// <summary>The light shafts on their own at a quarter of the size, or null when there are none to see.</summary>
    RenderTexture DrawShafts(RenderTexture source)
    {
        var at = Shafts > 0f && cam != null ? cam.WorldToViewportPoint(transform.position + ShaftsFrom.normalized * 100f) : Vector3.zero;
        // Fade out as the light leaves the screen.
        float off = at.z > 0f ? Mathf.Max(Mathf.Abs(at.x - 0.5f), Mathf.Abs(at.y - 0.5f)) - 0.5f : 1f;
        float strength = Shafts * Mathf.Clamp01(1f - off * 2.5f);
        material.SetVector("_ShaftFrom", new Vector4(at.x, at.y, strength, 0f));
        if (strength <= 0f || at.z <= 0f) return null;

        int w = Mathf.Max(4, source.width / 4), h = Mathf.Max(4, source.height / 4);
        RenderTexture sky = RenderTexture.GetTemporary(w, h, 0, source.format), rays = RenderTexture.GetTemporary(w, h, 0, source.format);
        sky.filterMode = rays.filterMode = FilterMode.Bilinear;
        Graphics.Blit(source, sky, material, 4);
        material.SetFloat("_ShaftStep", 0.11f);
        Graphics.Blit(sky, rays, material, 5);
        material.SetFloat("_ShaftStep", 0.018f);
        Graphics.Blit(rays, sky, material, 5);
        RenderTexture.ReleaseTemporary(rays);
        return sky;
    }
}
