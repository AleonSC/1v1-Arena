using UnityEngine;

/// <summary>Smoke, flashes and debris. ArtFx moves them.</summary>
public static class EffectArt
{
    public static void Sculpt(Art art, int which, Sculptor s)
    {
        switch (art)
        {
            case Art.Smoke: s.Puff(Vector3.zero, 0.5f, 0.5f, new Color(1f, 1f, 1f, 1f), 0, 1f, which * 0.37f); break;
            case Art.Flash:
                s.Puff(Vector3.zero, 0.5f, 0.5f, new Color(1f, 0.78f, 0.42f, 1f), 1, 1.3f, which * 0.29f);
                s.Puff(Vector3.zero, 1.1f, 1.1f, new Color(1f, 0.55f, 0.2f, 1f), 2, 0.9f);
                break;
            case Art.Glow: s.Puff(Vector3.zero, 0.5f, 0.5f, Color.white, which == 1 ? 3 : 2, 1f); break;
            case Art.Shard: // a splinter of glass
                var p = new Vector2[3 + which % 2];
                for (int i = 0; i < p.Length; i++) { float a = (i + Random.Range(-0.3f, 0.3f)) * 2f * Mathf.PI / p.Length; p[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(0.25f, 0.6f); }
                s.Use(Skin.Plain, new Color(0.62f, 0.76f, 0.78f), 1f).Cutout(-0.02f, 0.02f, p);
                break;
            case Art.Chip: // stone, plaster or wood
                s.Use(which == 0 ? Skin.Rock : Skin.Wood, which == 0 ? new Color(0.7f, 0.67f, 0.62f) : new Color(0.6f, 0.44f, 0.28f));
                if (which == 0) s.Push(Vector3.zero, new Vector3(20, 40, 10)).Block(Vector3.zero, new Vector3(0.9f, 0.6f, 0.7f), 0.2f).Pop();
                else s.Block(Vector3.zero, new Vector3(0.3f, 0.2f, 1.5f), 0.08f);
                break;
            case Art.Hole: // where a bullet went in, facing +Z
                s.Push(Vector3.zero, new Vector3(90f, 0f, 0f));
                s.Use(Skin.Rock, new Color(0.42f, 0.4f, 0.37f), 0.2f).Lathe(9, 0.07f, 0.001f, 0.045f, 0.006f, 0.03f, 0.002f);
                s.Use(Skin.Plain, new Color(0.02f, 0.02f, 0.02f), 0.1f).Lathe(9, 0.032f, 0.0025f, 0f, 0.0015f);
                s.Pop();
                break;
        }
    }
}
