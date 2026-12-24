using UnityEngine;

/// <summary>
/// Bloom, colour grade and vignette on a camera (Built-in render pipeline). Make.Cam adds it to every
/// scenario camera; tune the fields in BuildWorld. The Mirror copies them to the online joiner.
/// </summary>
[RequireComponent(typeof(Camera))]
public class PostFx : MonoBehaviour
{
    /// <summary>Player setting (menu → Settings).</summary>
    public static bool On = true;

    public float Bloom = 0.8f, Threshold = 0.65f, Vignette = 0.35f, Saturation = 1.1f, Contrast = 0.25f;
    /// <summary>Film look, each 0 to 1 and off by default. Grain: noise in the dark. Fringe: colours split towards the corners. Night: cold shadows, warm lights.</summary>
    public float Grain, Fringe, Night;
    /// <summary>Sense of speed, 0 to 1: smears the edges of the picture outwards. Not sent by the Mirror.</summary>
    public float Rush;

    const int Levels = 5;
    static Material material;
    static bool unavailable;
    readonly RenderTexture[] chain = new RenderTexture[Levels];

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

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (!On || !Ready()) { Graphics.Blit(source, destination); return; }

        material.SetFloat("_Threshold", Threshold);
        material.SetFloat("_Bloom", Bloom);
        material.SetFloat("_Vignette", Vignette);
        material.SetFloat("_Saturation", Saturation);
        material.SetFloat("_Contrast", Contrast);
        material.SetFloat("_Rush", Rush);
        material.SetFloat("_Grain", Grain);
        material.SetFloat("_Fringe", Fringe);
        material.SetFloat("_Night", Night);

        // Shrink the bright parts step by step, then add the steps back together on the way up.
        int w = source.width / 2, h = source.height / 2, used = 0;
        for (int i = 0; i < Levels && w >= 4 && h >= 4; i++, w /= 2, h /= 2)
        {
            chain[i] = RenderTexture.GetTemporary(w, h, 0, source.format);
            chain[i].filterMode = FilterMode.Bilinear;
            Graphics.Blit(i == 0 ? source : chain[i - 1], chain[i], material, i == 0 ? 0 : 1);
            used++;
        }
        for (int i = used - 1; i > 0; i--) Graphics.Blit(chain[i], chain[i - 1], material, 2);

        material.SetTexture("_BloomTex", used > 0 ? (Texture)chain[0] : Texture2D.blackTexture);
        Graphics.Blit(source, destination, material, 3);
        for (int i = 0; i < used; i++) { RenderTexture.ReleaseTemporary(chain[i]); chain[i] = null; }
    }
}
