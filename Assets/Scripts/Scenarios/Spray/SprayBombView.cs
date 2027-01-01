using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What the paint bombs of Spray Rush (SprayBombs) look like: a dark ball with a band in each player's colour, floating under a thin
/// beam that shows from afar, all in the thrower's colour once it's in the air, and a splash where it goes off.
/// </summary>
public sealed class SprayBombView
{
    static readonly Color Shell = Make.Hex("#2a2644"), Steel = Make.Hex("#4a4a66");
    const float Trail = 0.02f; // seconds between drops

    readonly Transform root;
    readonly SprayBombs bombs;
    readonly Transform[] lying;
    readonly Dictionary<SprayBombs.Thrown, Transform> thrown = new Dictionary<SprayBombs.Thrown, Transform>();
    readonly List<SprayBombs.Thrown> gone = new List<SprayBombs.Thrown>();
    float drop;

    public SprayBombView(Transform root, SprayBombs bombs)
    {
        this.root = root; this.bombs = bombs;
        lying = new Transform[bombs.Places.Count];
        for (int i = 0; i < lying.Length; i++) lying[i] = Lying(bombs.Places[i].At);
        bombs.Taken += Take;
        bombs.Burst += Splash;
        Show(0f);
    }

    static Transform Ball(Transform parent, Vector3 at, Color low, Color high)
    {
        var t = new GameObject("Bomb").transform;
        t.SetParent(parent, false);
        t.localPosition = at;
        Make.Look(Make.NoShadow(Make.Prim(PrimitiveType.Sphere, t, Vector3.zero, Vector3.one * 0.5f, Shell, "Shell", collider: false)), 0.7f);
        Make.Glow(PrimitiveType.Cylinder, t, new Vector3(0f, -0.08f, 0f), new Vector3(0.492f, 0.04f, 0.492f), low, "Band");
        Make.Glow(PrimitiveType.Cylinder, t, new Vector3(0f, 0.08f, 0f), new Vector3(0.492f, 0.04f, 0.492f), high, "Band");
        Make.Look(Make.NoShadow(Make.Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0.26f, 0f), new Vector3(0.16f, 0.04f, 0.16f), Steel, "Cap", collider: false)), 0.7f);
        Make.Glow(PrimitiveType.Sphere, t, new Vector3(0f, 0.34f, 0f), Vector3.one * 0.1f, Color.white, "Fuse");
        return t;
    }

    Transform Lying(Vector3 at)
    {
        var t = new GameObject("Paint bomb").transform;
        t.SetParent(root, false);
        t.localPosition = at;
        Ball(t, Vector3.up * 0.75f, SprayNight.Paint[0], SprayNight.Paint[1]);
        Looks.Glow(t, Vector3.up * 0.75f, 1.9f, new Color(1f, 1f, 1f, 0.3f));
        Make.Glow(PrimitiveType.Cylinder, t, Vector3.up * 0.03f, new Vector3(1.3f, 0.01f, 1.3f), new Color(1f, 1f, 1f, 0.16f), "Spot");
        Make.Glow(PrimitiveType.Cylinder, t, Vector3.up * 3.6f, new Vector3(0.05f, 2.4f, 0.05f), new Color(1f, 1f, 1f, 0.28f), "Beam");
        return t;
    }

    /// <summary>Everything where it is now.</summary>
    public void Show(float dt)
    {
        for (int i = 0; i < lying.Length; i++)
        {
            bool there = bombs.Places[i].There;
            if (lying[i].gameObject.activeSelf != there) lying[i].gameObject.SetActive(there);
            if (!there) continue;
            var ball = lying[i].GetChild(0);
            ball.localPosition = Vector3.up * (0.75f + Mathf.Sin(Time.time * 2.4f + i * 1.7f) * 0.1f);
            ball.localRotation = Quaternion.Euler(18f, Time.time * 90f + i * 50f, 0f);
        }

        gone.Clear();
        foreach (var t in thrown.Keys) if (!bombs.InAir.Contains(t)) gone.Add(t);
        foreach (var t in gone) { Object.Destroy(thrown[t].gameObject); thrown.Remove(t); }

        drop -= dt;
        bool drip = drop <= 0f;
        if (drip) drop = Trail;
        foreach (var t in bombs.InAir)
        {
            var paint = SprayNight.Paint[t.Player];
            if (!thrown.TryGetValue(t, out var ball))
            {
                thrown[t] = ball = Ball(root, t.At, paint, paint);
                Looks.Glow(ball, Vector3.zero, 1.6f, UI.Alpha(paint, 0.5f));
            }
            ball.localPosition = t.At;
            ball.localRotation = Quaternion.Euler(t.Age * 620f, Mathf.Atan2(t.Speed.x, t.Speed.z) * Mathf.Rad2Deg, 0f);
            if (drip && t.Age > 0.05f) Fx.Ember(root, t.At, Color.Lerp(paint, SprayNight.Neon[t.Player], Random.value), Random.Range(0.1f, 0.2f), 0.4f, Random.insideUnitSphere * 0.8f, 5f);
        }
    }

    void Take(int player, SprayBombs.Place place)
    {
        Sfx.Play(Sound.Pickup, 0.6f);
        Fx.Burst(root, place.At + Vector3.up * 0.75f, SprayNight.Neon[player], 10, 4f, 0.05f, 0.45f, 6f, glow: true);
        Fx.Shockwave(root, place.At + Vector3.up * 0.05f, UI.Alpha(SprayNight.Paint[player], 0.5f), 0.4f, 1.6f);
    }

    void Splash(SprayBombs.Thrown t, int painted)
    {
        Color paint = SprayNight.Paint[t.Player], hot = SprayNight.Hot[t.Player];
        Sfx.Play(Sound.Splat, 1f, 0.65f);
        Sfx.Play(Sound.Explode, 0.3f, 1.5f);
        Fx.Fireball(root, t.At, UI.Alpha(paint, 0.55f), 0.4f, SprayBombs.Radius * 0.8f, 0.28f);
        Fx.Burst(root, t.At, paint, 26, 11f, 0.13f, 0.8f, 16f, glow: true);
        Fx.Burst(root, t.At, hot, 12, 8f, 0.07f, 0.6f, 14f, glow: true);
        Fx.Flash(root, t.At, paint, 9f, 3f, 0.35f);
    }
}
