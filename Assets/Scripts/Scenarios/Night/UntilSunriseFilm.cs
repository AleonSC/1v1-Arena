using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The cutscene before a round of Until Sunrise, made like a horror film: lightning over the whole graveyard, the build down to the one
/// light that moves, the survivor's face as they run, the hunt through the monster's eyes, the bear trap, the howl from far off, the
/// leap out of the chapel door when they turn to look, and up and away from the torch they dropped to the name of the game. When each shot begins, where the two are and what they do, where the camera is and how the sky
/// flashes, at any moment. No scene objects: UntilSunriseFilmView puts it on screen, UntilSunriseFilmSound is what it sounds like, and
/// Tools/NightIntro films it without Unity.
///
/// All of it is worked out in the yard as Graveyard draws it, before it's turned.
/// </summary>
public static class UntilSunriseFilm
{
    /// <summary>When each shot begins, in seconds. Snap: when the trap's jaws shut.</summary>
    public const float Strike = 1f, Build = 4.8f, Face = 9f, Hunt = 13f, Trap = 16.4f, Far = 19.6f, Lunge = Far + 2.9f, Pull = Lunge + 1.5f, Title = Pull + 3.4f, Seconds = Title + 3.9f;
    public const float Snap = Trap + 0.8f;
    /// <summary>In the lunge: when it leaps, and when it's on them and all goes black.</summary>
    public const float Pounce = Lunge + 0.45f, Bite = Lunge + 1.1f;
    /// <summary>When the claws swipe and come up short.</summary>
    public const float Swipe = Trap - 0.6f;

    public struct Bolt { public float At, Power, Fades; }

    /// <summary>The lightning: when, how bright, and how fast it goes.</summary>
    public static readonly Bolt[] Bolts =
    {
        new Bolt { At = Strike, Power = 1f, Fades = 9f }, new Bolt { At = Strike + 0.21f, Power = 0.7f, Fades = 3.2f },
        new Bolt { At = 2.9f, Power = 1f, Fades = 9f }, new Bolt { At = 3.06f, Power = 0.55f, Fades = 9f }, new Bolt { At = 3.2f, Power = 0.95f, Fades = 2.6f },
        new Bolt { At = 6.9f, Power = 0.45f, Fades = 9f }, new Bolt { At = Pounce, Power = 0.8f, Fades = 5f }, new Bolt { At = Title, Power = 1f, Fades = 9f }, new Bolt { At = Title + 0.17f, Power = 0.6f, Fades = 2.6f },
    };

    /// <summary>How much of the lightning is in the air. `calm` (the player turned film flicker off): it swells and dies away, with nothing sudden.</summary>
    public static float Flash(float t, bool calm = false)
    {
        float f = 0f;
        foreach (var bolt in Bolts)
        {
            float since = t - bolt.At;
            if (since < -0.001f) continue;
            f = Mathf.Max(f, calm ? 0.55f * bolt.Power * Mathf.Clamp01(since / 0.5f) * Mathf.Exp(-Mathf.Max(0f, since - 0.5f) * 1.2f) : bolt.Power * Mathf.Exp(-since * bolt.Fades));
        }
        return f;
    }

    // ---------------------------------------------------------------- where the two are

    /// <summary>The row north of the chapel is the longest straight run in the yard; the chase is on it.</summary>
    const float Row = 6.6f, TrapX = -1.5f;

    /// <summary>Where the trap waits.</summary>
    public static Vector3 TrapAt => new Vector3(TrapX - 0.05f, 0f, Row + 0.17f);

    /// <summary>Somebody's place (their middle, a metre up), which way they face, and how fast they're running (1: flat out).</summary>
    public struct Spot { public Vector3 At; public float Yaw, Run; }

    static Spot At(float x, float z, float yaw, float run) => new Spot { At = new Vector3(x, 1f, z), Yaw = yaw, Run = run };

    public static Spot Prey(float t)
    {
        if (t < Face) return At(7f - 1.7f * Mathf.Max(0f, t - Strike), -7.6f, -90f, 0.55f); // where the chapel doesn't hide them
        if (t < Hunt) return At(7f - 4.6f * (t - Face), Row, -90f, 0.9f);
        if (t < Trap) return At(Hunter(t).At.x - Mathf.Lerp(5.6f, 2.7f, Through(Hunt, Trap, t)), Row + 0.3f * Mathf.Sin((t - Hunt) * 2.3f), -90f, 1f);
        if (t < Far) return At(-12f, -12f, 0f, 0f);
        // South of the chapel, far from it: running, the howl, and pulling up to look back.
        const float from = -8.2f, speed = 4.8f, hears = Far + 1.15f, stops = 0.9f;
        float u = t - Far, k = Mathf.Clamp(t - hears, 0f, stops);
        float x = from + speed * Mathf.Min(u, hears - Far) + speed * (k - k * k / (2f * stops));
        return At(x, -7.6f, 90f, t < hears ? 0.9f : 0.9f * (1f - k / stops));
    }

    /// <summary>The shot of it coming out of the chapel at them, black and all.</summary>
    public static bool Lunging(float t) => t >= Lunge && t < Pull;

    public static Spot Hunter(float t)
    {
        if (Lunging(t))
        {
            // Out of the chapel's front door: a moment in the dark of it, and then one leap.
            float k = Through(Pounce, Bite, t);
            var lurks = Vector3.Lerp(new Vector3(0.45f, 1f, -2.9f), new Vector3(0.35f, 1f, -3.6f), Through(Lunge, Pounce, t));
            var on = new Vector3(-0.05f, 1f, -7.2f);
            return new Spot { At = Vector3.Lerp(lurks, on, k * (0.4f + 0.6f * k)) + Vector3.up * (0.8f * Mathf.Sin(Mathf.PI * 0.85f * k)), Yaw = 192f };
        }
        if (t < Face) return At(13.6f, -15f + 1.5f * Mathf.Max(0f, t - Strike), 0f, 0.3f); // among the graves
        if (t < Hunt) return At(Prey(t).At.x + Mathf.Lerp(10.5f, 7f, Through(Face, Hunt, t)), Row + 0.2f, -90f, 1f);
        if (t < Trap) return At(9.3f - 5.2f * (t - Hunt), Row, -90f, 1f);
        return At(TrapX + 5.4f * Mathf.Max(0f, Snap - t), Row, -90f, t < Snap ? 0.95f : 0f);
    }

    // ---------------------------------------------------------------- their legs

    const float Tick = 1f / 120f;
    static float[][] legs; // the survivor's and the monster's

    /// <summary>How far their legs have gone round by then, as their own pose counts it.</summary>
    public static float Strides(bool monster, float t)
    {
        var one = (legs ??= Walk())[monster ? 1 : 0]; // the sound's thread may get here too: it works out the same
        float at = Mathf.Clamp(t / Tick, 0f, one.Length - 1.001f);
        int i = (int)at;
        return Mathf.Lerp(one[i], one[i + 1], at - i);
    }

    static float[][] Walk()
    {
        int n = Mathf.CeilToInt(Seconds / Tick) + 2;
        var both = new[] { new float[n], new float[n] };
        for (int i = 1; i < n; i++)
        {
            float t = i * Tick;
            both[0][i] = both[0][i - 1] + Tick * Survivor.StrideRate * Prey(t).Run;
            both[1][i] = both[1][i - 1] + Tick * NightMonster.StrideRate * Hunter(t).Run;
        }
        return both;
    }

    /// <summary>Every time a foot comes down, and whose.</summary>
    public static IEnumerable<(float At, bool Monster)> Footfalls()
    {
        for (float t = Tick; t < Seconds; t += Tick)
            for (int who = 0; who < 2; who++)
                if (Mathf.FloorToInt(Strides(who == 1, t) / Mathf.PI) != Mathf.FloorToInt(Strides(who == 1, t - Tick) / Mathf.PI)) yield return (t, who == 1);
    }

    // ---------------------------------------------------------------- their tracks

    const float Apart = 1.15f; // as far between prints as the survivor leaves them

    /// <summary>The glowing tracks the monster follows in its own shot: the i-th along the survivor's way, and how bright. 0: not there.</summary>
    public static float Track(int i, float t, out Vector3 at)
    {
        float x = Prey(Hunt).At.x + 6f - i * Apart, past = x - Prey(t).At.x;
        at = new Vector3(x, 0.03f, Row + (i % 2 == 0 ? -0.16f : 0.16f));
        return t >= Hunt && t < Trap && past > 0.2f ? 0.75f * Mathf.Clamp01(1f - past / Survivor.RunSpeed / 7f) : 0f;
    }

    // ---------------------------------------------------------------- what they do

    /// <summary>Degrees the survivor is twisted round at the waist, looking behind.</summary>
    public static float LookBack(float t)
    {
        if (t >= Face && t < Hunt) return 68f * (Ease(Through(Face + 1.9f, Face + 2.4f, t)) - Ease(Through(Face + 3f, Face + 3.45f, t)));
        if (t >= Hunt && t < Trap) return -72f * (Ease(Through(Hunt + 1.5f, Hunt + 1.85f, t)) - Ease(Through(Hunt + 2.4f, Hunt + 2.75f, t)));
        if (t < Far) return 0f;
        return -105f * Ease(Through(Far + 1.45f, Far + 2.2f, t)) + 18f * Mathf.Sin((t - Pull) * 1.1f) * Through(Pull, Pull + 1f, t);
    }

    /// <summary>How wide the monster snarls, 0 to 1: as the hunt starts, as it swipes, and as the jaws shut on it.</summary>
    public static float Snarl(float t)
    {
        if (Lunging(t)) return t < Pounce ? 0.25f : 1f;
        float One(float since, float much) => since < 0f ? 0f : Mathf.Max(0f, much - since * 1.4f);
        return Mathf.Max(One(t - Hunt, 0.8f), Mathf.Max(One(t - Swipe, 0.7f), One(t - Snap, 1f)));
    }

    /// <summary>Head back, jaws wide: how far into the howl, 0 to 1.</summary>
    public static float Howl(float t) => Lunging(t) ? 0f : Ease(Through(Snap + 0.55f, Snap + 1.15f, t));

    // ---------------------------------------------------------------- the camera

    /// <summary>One moment of the camera. Inside: through the monster's eyes, Eye being only how they're shaken.</summary>
    public struct Shot
    {
        public Vector3 Eye, To;
        public float Fov, Roll;
        public bool Inside;
        /// <summary>A light of its own on whoever is filmed. Power 0: none.</summary>
        public Vector3 LightAt;
        public float Power, Range;
    }

    static readonly Vector3 High = new Vector3(1.5f, 43f, -28f), Lower = new Vector3(0.5f, 39f, -26f);

    /// <summary>A hand that isn't quite steady, or a blow to the camera.</summary>
    static Vector3 Shake(float t, float much) => new Vector3(Mathf.Sin(t * 23.1f) + 0.5f * Mathf.Sin(t * 57f), Mathf.Sin(t * 31.7f + 1f) + 0.5f * Mathf.Sin(t * 49f), Mathf.Sin(t * 19f + 2f)) * much;

    public static Shot Filmed(float t)
    {
        var v = new Shot { Range = 6f };
        var prey = Prey(t);
        Vector3 feet = prey.At - Vector3.up, ahead = Quaternion.Euler(0f, prey.Yaw, 0f) * Vector3.forward;
        // Seen from far up, their light is what finds them.
        void Lantern(float much) { v.LightAt = feet + ahead * 1.2f + Vector3.up * 2.4f; v.Range = 8f; v.Power = much; }

        if (t < Build)
        {
            v.Eye = Vector3.Lerp(High, Lower, Through(0f, Build, t)); v.To = Vector3.zero; v.Fov = 50f;
            Lantern(1.6f);
        }
        else if (t < Face)
        {
            // Down towards the only light that moves, slowly and then all at once.
            float k = Through(Build, Face, t), dive = k * k * k;
            var near = feet + new Vector3(7f, 4.2f, 0.4f); // from behind them, down the row
            v.Eye = Vector3.Lerp(Lower, near, 0.28f * k + 0.72f * dive);
            v.To = Vector3.Lerp(Vector3.zero, feet + Vector3.up * 1.2f, Ease(k * 1.25f));
            v.Fov = Mathf.Lerp(50f, 36f, dive);
            Lantern(Mathf.Lerp(3.2f, 0.8f, dive));
        }
        else if (t < Hunt)
        {
            // Backing away in front of the face.
            float k = Ease(Through(Face, Hunt, t));
            var face = feet + new Vector3(-0.16f, 1.68f, 0f);
            v.Eye = face + new Vector3(-Mathf.Lerp(1.75f, 1.2f, k), 0.02f, Mathf.Lerp(-0.45f, 0.28f, k)) + Shake(t, 0.008f) + Vector3.up * (0.018f * Mathf.Sin(t * 11f));
            v.To = face + Vector3.down * 0.025f + Shake(t + 5f, 0.006f);
            v.Fov = 30f; v.Roll = Mathf.Sin(t * 1.7f) * 2.5f;
            v.LightAt = v.Eye + new Vector3(0.1f, 0.5f, -0.6f); v.Power = 0.75f;
        }
        else if (t < Trap)
        {
            v.Inside = true;
            v.Eye = Shake(t, 0.018f);
            v.Roll = 2.4f * Mathf.Sin(t * 8.5f);
            v.Fov = 76f - 8f * Ease(Through(Hunt, Trap, t));
            // It sees them pale as a ghost.
            v.LightAt = feet + ahead * 0.2f + new Vector3(1.3f, 2.1f, 0.3f); v.Range = 3.6f; v.Power = 1.1f;
        }
        else if (t < Far)
        {
            float k = Ease(Through(Snap + 0.45f, Snap + 1.3f, t)), hit = t >= Snap ? Mathf.Exp(-(t - Snap) * 7f) : 0f;
            var jaws = new Vector3(TrapX, 0.22f, Row + 0.15f);
            var low = new Vector3(TrapX - 1.55f, 0.5f, Row + 1.35f);
            var wide = new Vector3(TrapX - 3.3f, 0.8f, Row + 1.75f);
            v.Eye = Vector3.Lerp(low, wide, k) + new Vector3(-0.12f, 0f, 0.05f) * Through(Snap + 1.3f, Far, t) + Shake(t, 0.07f * hit + 0.006f);
            v.To = Vector3.Lerp(jaws, new Vector3(TrapX, 1.75f, Row), k) + Shake(t + 3f, 0.05f * hit);
            v.Fov = Mathf.Lerp(40f, 52f, k); v.Roll = 6f * (1f - k) - 3f * k;
            v.LightAt = new Vector3(TrapX - 1f, 1.1f, Row + 1.2f); v.Power = Mathf.Lerp(0.7f, 0.45f, k);
        }
        else if (Lunging(t))
        {
            // Over their shoulder at the chapel door, and then up with it as it comes down on them.
            float come = Through(Pounce, Bite, t);
            v.Eye = new Vector3(0.9f, 1.45f, -9.7f) + Vector3.forward * (0.3f * Through(Lunge, Pounce, t)) + Shake(t, 0.004f + 0.05f * come * come);
            v.To = Vector3.Lerp(new Vector3(-0.2f, 1.9f, -5.2f), Hunter(t).At + Vector3.up * 0.75f, Ease(come * 1.3f)) + Shake(t + 3f, 0.04f * come);
            v.Fov = Mathf.Lerp(40f, 50f, come); v.Roll = -7f * come;
            v.LightAt = new Vector3(1f, 0.5f, -7.4f); v.Power = 1.2f * Ease(come * 2f);
        }
        else
        {
            // Ahead of them, on the chapel side; then up and away until it's all there is.
            float since = Mathf.Min(t, Pull) - Far;
            var stands = Prey(Mathf.Min(t, Pull)).At - Vector3.up;
            var near = stands + new Vector3(Mathf.Lerp(3.1f, 2.3f, Ease(since / (Pull - Far))), 1.6f, 1.75f);
            float k = Through(Pull, Title + 0.6f, t), drift = Through(Pull, Seconds, t);
            float rise = Ease(k), along = Ease(Mathf.Clamp01((k - 0.08f) / 0.92f));
            var far = new Vector3(0f, 44f, -28.5f) + new Vector3(0f, 2.2f, -1.6f) * drift;
            v.Eye = new Vector3(Mathf.Lerp(near.x, far.x, along), Mathf.Lerp(near.y, far.y, rise), Mathf.Lerp(near.z, far.z, along)) + Shake(t, 0.006f * (1f - k));
            v.To = Vector3.Lerp(stands + Vector3.up * 0.4f, new Vector3(0f, 0f, 4.5f), Ease(Mathf.Clamp01(k * 1.1f))); // nobody there
            v.Fov = Mathf.Lerp(44f, 52f, rise);
            if (rise < 0.5f) { v.LightAt = near + new Vector3(-0.4f, 0.5f, 0.2f); v.Power = 0.6f * (1f - 2f * rise); }
            else Lantern(1.8f * (2f * rise - 1f));
        }
        return v;
    }

    /// <summary>What the film itself does at that moment (see NightFilm). `high`: 0 on the ground, 1 high above it.</summary>
    public static NightFilm.Mood Mood(float t, float flash, float high)
    {
        var m = new NightFilm.Mood { Leader = -1f, Light = 1.1f + 0.45f * high };
        if (t < Strike) m.Light = 0f;
        else if (t < Build) m.Light = 0.05f + 1.35f * flash + 0.28f * Through(3.5f, Build, t);
        else if (t < Face) { m.Light = Mathf.Lerp(0.8f, 1.2f, Through(Build, Face, t)) + 0.8f * flash; m.Fear = 0.7f * Through(Build + 1f, Face, t); m.Speed = 0.8f * Through(Face - 0.7f, Face, t); }
        else if (t < Hunt) { m.Light = 1.15f; m.Fear = 0.45f; m.Splice = Mathf.Max(0f, 0.55f - (t - Face) * 5f); }
        else if (t < Trap) { m.Light = 1.3f; m.Fear = 0.75f; m.Speed = 0.2f; m.Splice = Mathf.Max(0f, 0.35f - (t - Hunt) * 4f); }
        else if (t < Far) { m.Light = 1.2f; m.Fear = 0.25f; m.Jolt = t >= Snap ? Mathf.Exp(-(t - Snap) * 4f) : 0f; m.Splice = t >= Snap ? Mathf.Max(0f, 0.7f - (t - Snap) * 5f) : 0f; }
        else if (Lunging(t))
        {
            m.Light = t < Pounce ? 0.7f : t < Bite ? 1.1f + 0.35f * flash : 0f;
            m.Fear = t < Pounce ? 0.6f : 1f; m.Speed = 0.3f * Through(Pounce, Bite, t);
            m.Jolt = t >= Pounce ? Mathf.Exp(-(t - Pounce) * 5f) : 0f;
            m.Splice = Mathf.Max(0f, 0.4f - (t - Lunge) * 5f);
        }
        else
        {
            m.Light += 0.55f * flash; m.Splice = t >= Title ? Mathf.Max(0f, 0.45f - (t - Title) * 3f) : 0f;
            if (t >= Pull) m.Light *= Through(Pull, Pull + 0.35f, t); // up out of the black
        }
        m.Light *= 1f - Through(Seconds - 0.9f, Seconds - 0.1f, t); // and out to black
        return m;
    }

    /// <summary>0 to 1: how far from `from` to `till` t is.</summary>
    public static float Through(float from, float till, float t) => Mathf.Clamp01((t - from) / (till - from));
    static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (t * 6f - 15f) + 10f); }
}
