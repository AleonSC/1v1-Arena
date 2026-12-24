using System;
using System.Collections.Generic;

/// <summary>
/// A small synthesizer that plays songs written as text (see Songs.cs). The result loops without a gap: whatever rings on
/// past the end is already there at the start. No Unity code, so songs can be made on a background thread.
/// </summary>
public sealed class Band
{
    public const int Rate = 32000;

    /// <summary>An instrument: one note as samples. `seconds` is how long the key is held; it may ring on after that.</summary>
    public delegate float[] Voice(float hz, float seconds);

    readonly int bars, perBar, step, length;
    readonly float swing;
    readonly float[] left, right, drumLeft, drumRight, echo, room;
    readonly List<int> kicks = new List<int>();
    readonly Dictionary<(Voice, float, float), float[]> played = new Dictionary<(Voice, float, float), float[]>(); // each note is only made once

    /// <param name="bpm">Beats per minute; a beat is 4 steps.</param>
    /// <param name="swing">0 = straight, 0.33 = every second eighth note comes late, like jazz.</param>
    public Band(float bpm, int bars, int stepsPerBar = 16, float swing = 0f)
    {
        this.bars = bars;
        this.swing = swing;
        perBar = stepsPerBar;
        step = (int)(Rate * 60f / bpm / 4f);
        length = step * perBar * bars;
        left = new float[length]; right = new float[length];
        drumLeft = new float[length]; drumRight = new float[length];
        echo = new float[length]; room = new float[length];
    }

    // ------------------------------------------------------------------ writing music

    /// <param name="pan">-1 = left, 1 = right.</param>
    /// <param name="echo">How much is repeated, bouncing left and right.</param>
    /// <param name="room">How much reverb.</param>
    /// <param name="wide">Spread between the speakers instead of coming from one spot.</param>
    public Part Add(Voice voice, float volume, float pan = 0f, float echo = 0f, float room = 0f, bool wide = false) =>
        new Part { band = this, voice = voice, volume = volume, pan = pan, echo = echo, room = room, wide = wide };

    /// <summary>x = hit, o = soft hit, anything else = nothing. One character per step, repeated from bar `from` up to bar `to`.</summary>
    public void Drum(Voice drum, float volume, int from, int to, string pattern, float pan = 0f, float room = 0f)
    {
        for (int s = from * perBar; s < to * perBar; s++)
        {
            char c = pattern[(s - from * perBar) % pattern.Length];
            if (c != 'x' && c != 'o') continue;
            Mix(Get(drum, 0f, 0f), At(s), volume * (c == 'x' ? 1f : 0.45f), pan, 0f, room, false, drumLeft, drumRight);
            if (drum == Kick && c == 'x') kicks.Add(At(s));
        }
    }

    public sealed class Part
    {
        internal Band band;
        internal Voice voice;
        internal float volume, pan, echo, room;
        internal bool wide;

        /// <summary>
        /// A melody from bar `from`: notes like "C4", "F#3" or "Bb5", "-" holds the last one, "." is silence. Each lasts `steps` steps.
        /// "|" is only there to make bars easier to read.
        /// </summary>
        public Part Tune(int from, int steps, string notes)
        {
            var list = notes.Split(new[] { ' ', '|', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] == "." || list[i] == "-") continue;
                int held = 1;
                while (i + held < list.Length && list[i + held] == "-") held++;
                Play(Note(list[i]), from * band.perBar + i * steps, held * steps, 1f);
            }
            return this;
        }

        /// <summary>
        /// Notes of the chords, one after another. In `pattern`, 0 is the chord's lowest note, 1 the next one up and so on.
        /// `chords` has one per bar ("Am F C G"), or several sharing a bar ("G7,C7"). `lowest` is where the lowest note may start.
        /// </summary>
        public Part Arp(int from, int to, string chords, string lowest, string pattern)
        {
            Each(from, to, pattern, (s, held, c) =>
            {
                var chord = ChordAt(chords, s, from);
                int root = Above(chord[0], Note(lowest)), i = c - '0', n = chord.Length;
                Play(root + chord[i % n] - chord[0] + 12 * (i / n), s, held, 1f);
            });
            return this;
        }

        /// <summary>Whole chords, each note in the octave above `lowest`. In `pattern`, x is a hit and - holds it.</summary>
        public Part Chords(int from, int to, string chords, string lowest, string pattern)
        {
            Each(from, to, pattern, (s, held, c) =>
            {
                foreach (int note in ChordAt(chords, s, from)) Play(Above(note, Note(lowest)), s, held, c == 'o' ? 0.5f : 1f);
            });
            return this;
        }

        void Each(int from, int to, string pattern, Action<int, int, char> play)
        {
            int start = from * band.perBar, end = to * band.perBar;
            for (int s = start; s < end; s++)
            {
                char c = pattern[(s - start) % pattern.Length];
                if (c == '.' || c == '-') continue;
                int held = 1;
                while (s + held < end && pattern[(s + held - start) % pattern.Length] == '-') held++;
                play(s, held, c);
            }
        }

        int[] ChordAt(string chords, int s, int from)
        {
            var perBar = chords.Split(' ');
            var here = perBar[(s / band.perBar - from) % perBar.Length].Split(',');
            return Chord(here[s % band.perBar * here.Length / band.perBar]);
        }

        void Play(int note, int s, int held, float loud)
        {
            int at = band.At(s);
            float seconds = (band.At(s + held) - at) / (float)Rate;
            float hz = 440f * (float)Math.Pow(2, (note - 69) / 12.0);
            band.Mix(band.Get(voice, hz, seconds), at, volume * loud, pan, echo, room, wide, band.left, band.right);
        }
    }

    // ------------------------------------------------------------------ note names

    static int Note(string name)
    {
        int at = 1, note = "C D EF G A B".IndexOf(name[0]);
        if (name[at] == '#') { note++; at++; }
        else if (name[at] == 'b') { note--; at++; }
        return note + 12 * (int.Parse(name.Substring(at)) + 1);
    }

    static int Above(int note, int lowest) => lowest + ((note - lowest) % 12 + 12) % 12;

    static int[] Chord(string name)
    {
        int at = name.Length > 1 && (name[1] == '#' || name[1] == 'b') ? 2 : 1, root = Note(name.Substring(0, at) + "0");
        int[] shape;
        switch (name.Substring(at))
        {
            case "": shape = new[] { 0, 4, 7 }; break;
            case "m": shape = new[] { 0, 3, 7 }; break;
            case "7": shape = new[] { 0, 4, 7, 10 }; break;
            case "m7": shape = new[] { 0, 3, 7, 10 }; break;
            case "maj7": shape = new[] { 0, 4, 7, 11 }; break;
            case "dim": shape = new[] { 0, 3, 6 }; break;
            case "5": shape = new[] { 0, 7 }; break;
            default: throw new ArgumentException("Unknown chord " + name);
        }
        for (int i = 0; i < shape.Length; i++) shape[i] += root;
        return shape;
    }

    // ------------------------------------------------------------------ mixing

    /// <summary>Where a step starts, in samples.</summary>
    int At(int s)
    {
        int pair = s / 4 * 4, within = s - pair;
        float late = within < 2 ? within * (1f + swing) : 2f * (1f + swing) + (within - 2) * (1f - swing);
        return (int)((pair + late) * step);
    }

    float[] Get(Voice voice, float hz, float seconds)
    {
        var key = (voice, hz, seconds);
        if (!played.TryGetValue(key, out var note)) played[key] = note = voice(hz, seconds);
        return note;
    }

    void Mix(float[] note, int at, float volume, float pan, float toEcho, float toRoom, bool wide, float[] l, float[] r)
    {
        float vl = volume * (float)Math.Sqrt((1f - pan) / 2f) * 1.414f, vr = volume * (float)Math.Sqrt((1f + pan) / 2f) * 1.414f;
        int behind = wide ? Rate / 80 : 0; // one ear hears it a moment later
        for (int i = 0; i < note.Length; i++)
        {
            int k = (at + i) % length;
            l[k] += note[i] * vl;
            r[(k + behind) % length] += note[i] * vr;
            echo[k] += note[i] * volume * toEcho;
            room[k] += note[i] * volume * toRoom;
        }
    }

    /// <summary>The finished song: left and right samples in turn.</summary>
    /// <param name="loudness">Average level; keeps the songs about as loud as each other.</param>
    /// <param name="pump">How much everything else makes way for each kick.</param>
    public float[] Finish(float loudness, float pump = 0f)
    {
        // Echoes: every 3 steps, on alternate sides, each quieter than the last.
        float fade = 0.5f;
        for (int k = 1; k <= 5; k++, fade *= 0.5f)
        {
            var side = k % 2 == 1 ? left : right;
            int late = k * 3 * step % length;
            for (int i = 0; i < length; i++)
            {
                float e = echo[i] * fade;
                side[(i + late) % length] += e;
                room[(i + late) % length] += e * 0.3f;
            }
        }
        Reverb(left, 0);
        Reverb(right, 23);

        if (pump > 0f)
        {
            var duck = new float[length];
            foreach (int at in kicks)
                for (int i = 0; i < Rate / 3; i++)
                    duck[(at + i) % length] = Math.Max(duck[(at + i) % length], pump * (float)Math.Exp(-i * 12f / Rate) * Math.Min(1f, i / 60f));
            for (int i = 0; i < length; i++) { left[i] *= 1f - duck[i]; right[i] *= 1f - duck[i]; }
        }

        double power = 0;
        for (int i = 0; i < length; i++)
        {
            left[i] += drumLeft[i];
            right[i] += drumRight[i];
            power += left[i] * left[i] + right[i] * right[i];
        }
        float gain = loudness / (float)Math.Sqrt(power / (2 * length) + 1e-9);
        var o = new float[length * 2];
        for (int i = 0; i < length; i++)
        {
            o[i * 2] = Drive(left[i] * gain);
            o[i * 2 + 1] = Drive(right[i] * gain);
        }
        return o;
    }

    static readonly int[] Combs = { 1116, 1188, 1277, 1356, 1422, 1491 }, Blurs = { 556, 341 };

    // Freeverb, slightly smaller. Goes round twice, so the end of the song is still ringing at the start.
    void Reverb(float[] into, int spread)
    {
        var wet = new float[length];
        foreach (int size in Combs)
        {
            var line = new float[(size + spread) * Rate / 44100];
            float soft = 0f;
            for (int i = 0, k = 0; i < length * 2; i++)
            {
                float v = line[k];
                soft += (v - soft) * 0.7f;
                line[k] = room[i % length] + soft * 0.84f;
                if (++k == line.Length) k = 0;
                if (i >= length) wet[i - length] += v * 0.12f;
            }
        }
        foreach (int size in Blurs)
        {
            var line = new float[(size + spread) * Rate / 44100];
            for (int i = 0, k = 0; i < length * 2; i++)
            {
                float v = line[k], x = wet[i % length];
                line[k] = x + v * 0.5f;
                if (++k == line.Length) k = 0;
                if (i >= length) wet[i - length] = v - x * 0.5f;
            }
        }
        for (int i = 0; i < length; i++) into[i] += wet[i];
    }

    // ------------------------------------------------------------------ instruments

    /// <summary>Round and punchy synth bass.</summary>
    public static float[] Bass(float hz, float seconds)
    {
        Osc saw = new Osc(), sub = new Osc();
        var filter = new Filter();
        return Make(seconds + 0.05f, t => Drive(filter.Low(0.6f * saw.Saw(hz) + 0.5f * sub.Pulse(hz, 0.5f), 180f + hz * 9f * Fall(t, 9f), 1.4f) * 1.6f) * 0.6f * Held(t, seconds, 0.004f, 0.05f));
    }

    /// <summary>Very low and smooth, felt more than heard.</summary>
    public static float[] Sub(float hz, float seconds) =>
        Make(seconds + 0.06f, t => Drive((Sin(hz * t) + 0.35f * Sin(hz * 2f * t) + 0.12f * Sin(hz * 3f * t)) * 1.5f) * 0.6f * Held(t, seconds, 0.008f, 0.06f));

    /// <summary>Double bass, plucked.</summary>
    public static float[] Upright(float hz, float seconds)
    {
        var noise = new Random(3);
        return Make(Math.Min(seconds, 0.9f) + 0.08f, t =>
            (Sin(hz * t) * Fall(t, 2.5f) + 0.5f * Sin(hz * 2f * t) * Fall(t, 5f) + 0.25f * Sin(hz * 3f * t) * Fall(t, 9f) + 0.12f * Sin(hz * 5f * t) * Fall(t, 16f)
             + 0.2f * White(noise) * Fall(t, 120f)) * 0.6f * Held(t, Math.Min(seconds, 0.9f), 0.004f, 0.08f));
    }

    /// <summary>Short bright synth note, for patterns of quick notes.</summary>
    public static float[] Pluck(float hz, float seconds)
    {
        Osc a = new Osc(), b = new Osc(0.4f);
        var filter = new Filter();
        return Make(0.4f, t => filter.Low(a.Saw(hz) + b.Saw(hz * 1.006f), 300f + 5000f * Fall(t, 14f), 1.1f) * 0.4f * Fall(t, 7f) * Held(t, 0.35f, 0.003f, 0.05f));
    }

    /// <summary>Singing synth for melodies.</summary>
    public static float[] Lead(float hz, float seconds)
    {
        Osc a = new Osc(), b = new Osc(0.3f), c = new Osc(0.7f);
        var filter = new Filter();
        return Make(seconds + 0.12f, t =>
        {
            float f = hz * (1f + 0.005f * Sin(5.4f * t) * Math.Min(1f, t * 3f)) * (1f - 0.02f * Fall(t, 50f));
            return filter.Low(a.Saw(f) + b.Saw(f * 1.005f) + 0.7f * c.Pulse(f * 0.997f, 0.4f), 1500f + 2600f * Fall(t, 5f), 0.9f) * 0.28f * Held(t, seconds, 0.012f, 0.12f);
        });
    }

    /// <summary>Old games console.</summary>
    public static float[] Chip(float hz, float seconds)
    {
        var osc = new Osc();
        return Make(seconds + 0.02f, t => osc.Pulse(hz * (1f + 0.006f * Sin(6f * t) * Math.Min(1f, t * 4f)), 0.25f) * 0.4f * (0.55f + 0.45f * Fall(t, 8f)) * Held(t, seconds * 0.92f, 0.002f, 0.02f));
    }

    /// <summary>The console's bass: a stepped triangle.</summary>
    public static float[] ChipBass(float hz, float seconds) =>
        Make(seconds, t => (float)Math.Round((4f * Math.Abs(hz * t % 1f - 0.5f) - 1f) * 8f) / 8f * 0.75f * Held(t, seconds * 0.85f, 0.002f, 0.02f));

    /// <summary>Soft wall of sound that swells in and out, for chords.</summary>
    public static float[] Pad(float hz, float seconds) => Swell(hz, seconds, 1300f, 0.18f, 0.5f);
    /// <summary>The same, dark and slow.</summary>
    public static float[] Dread(float hz, float seconds) => Swell(hz, seconds, 420f, 1.1f, 1.8f);

    static float[] Swell(float hz, float seconds, float bright, float rise, float ring)
    {
        var osc = new[] { new Osc(), new Osc(0.21f), new Osc(0.43f), new Osc(0.67f), new Osc(0.85f) };
        float[] tune = { 1f, 1.0045f, 0.9958f, 1.009f, 0.9912f };
        var filter = new Filter();
        return Make(seconds + ring, t =>
        {
            float v = 0f;
            for (int i = 0; i < osc.Length; i++) v += osc[i].Saw(hz * tune[i]);
            return filter.Low(v, bright * (1f + 0.25f * Sin(0.31f * t)), 0.8f) * 0.13f * Held(t, seconds, rise, ring);
        });
    }

    /// <summary>Trumpets, more or less.</summary>
    public static float[] Brass(float hz, float seconds)
    {
        Osc a = new Osc(), b = new Osc(0.5f), c = new Osc(0.25f);
        var filter = new Filter();
        return Make(seconds + 0.1f, t => filter.Low(a.Saw(hz) + b.Saw(hz * 1.004f) + c.Saw(hz * 0.996f), 500f + 2800f * Math.Min(1f, t * 22f) * (0.45f + 0.55f * Fall(t, 5f)), 0.9f)
            * 0.25f * Held(t, seconds, 0.02f, 0.1f));
    }

    /// <summary>Electric guitar with the amp turned up: the note, its fifth and its octave.</summary>
    public static float[] Guitar(float hz, float seconds)
    {
        Osc a = new Osc(), b = new Osc(0.3f), c = new Osc(0.6f), d = new Osc(0.8f);
        Filter before = new Filter(), box = new Filter();
        return Make(seconds + 0.04f, t =>
        {
            float v = a.Saw(hz) + b.Saw(hz * 1.4983f) + 0.7f * c.Saw(hz * 2.003f) + 0.6f * d.Saw(hz * 0.997f);
            return box.Low(Drive(before.Low(v, 1800f, 0.7f) * 3.2f * (0.4f + 0.6f * Fall(t, 3f))), 3200f, 0.9f) * 0.42f * Held(t, seconds * 0.95f, 0.003f, 0.04f);
        });
    }

    /// <summary>Clean guitar through a wobbling amp, from a spy film.</summary>
    public static float[] Twang(float hz, float seconds)
    {
        var note = Strung(hz, 2.2f, 0.62f, 0.997f);
        for (int i = 0; i < note.Length; i++) note[i] *= 0.72f + 0.28f * Sin(5.5f * i / Rate);
        return note;
    }

    public static float[] Harpsichord(float hz, float seconds) => Strung(hz, 1.1f, 0.93f, 0.992f);
    public static float[] Lute(float hz, float seconds) => Strung(hz, 1.4f, 0.6f, 0.994f);

    /// <summary>Japanese three-string lute: the pick also hits the drum-like body.</summary>
    public static float[] Shamisen(float hz, float seconds)
    {
        var note = Strung(hz, 0.6f, 0.82f, 0.975f);
        var noise = new Random(8);
        var skin = new Filter();
        for (int i = 0; i < note.Length; i++) note[i] += skin.Low(White(noise), 900f, 1.5f) * Fall((float)i / Rate, 60f) * 0.8f;
        return note;
    }

    /// <summary>A plucked string: a burst of noise going round a loop one wave long, duller each time (Karplus-Strong).</summary>
    static float[] Strung(float hz, float seconds, float bright, float ring)
    {
        var o = new float[(int)(Rate * seconds)];
        var noise = new Random(17);
        // The filter in the loop also delays the sound a little; take that off to stay in tune.
        double w = 2 * Math.PI * hz / Rate, dull = 1 - bright, late = Math.Atan2(dull * Math.Sin(w), 1 - dull * Math.Cos(w)) / w;
        float loop = (float)(Rate / hz - late), soft = 0f, pick = 0f;
        int whole = (int)loop;
        float part = loop - whole, middle = 0f;
        var burst = new float[whole + 1];
        for (int i = 0; i <= whole; i++) { burst[i] = White(noise); middle += burst[i] / burst.Length; }
        for (int i = 0; i < o.Length; i++)
        {
            pick += ((i <= whole ? burst[i] - middle : 0f) - pick) * bright; // centred, or the string would never settle at zero
            float back = i > whole ? o[i - whole] * (1f - part) + o[i - whole - 1] * part : 0f;
            soft += (back - soft) * bright;
            o[i] = pick * 0.8f + soft * ring;
        }
        int end = Rate / 20;
        for (int i = 0; i < end; i++) o[o.Length - 1 - i] *= (float)i / end;
        return o;
    }

    public static float[] Flute(float hz, float seconds)
    {
        var noise = new Random(5);
        var breath = new Filter();
        float phase = 0f;
        return Make(seconds + 0.12f, t =>
        {
            phase += hz * (1f + 0.007f * Sin(5f * t) * Math.Min(1f, Math.Max(0f, t - 0.15f) * 3f) - 0.03f * Fall(t, 35f)) / Rate;
            float air = breath.Low(White(noise), hz * 2f, 2f) * (0.07f + 0.3f * Fall(t, 25f));
            return (Sin(phase) + 0.28f * Sin(phase * 2f) + 0.1f * Sin(phase * 3f) + air) * 0.45f * Held(t, seconds, 0.05f, 0.12f);
        });
    }

    /// <summary>Music box.</summary>
    public static float[] Bell(float hz, float seconds) =>
        Make(2.4f, t => (Sin(hz * t + 0.25f * Sin(hz * 3.5f * t) * Fall(t, 7f)) * Fall(t, 2.6f) + 0.3f * Sin(hz * 4f * t) * Fall(t, 8f)) * 0.45f * Held(t, 2.2f, 0.002f, 0.2f));

    /// <summary>Electric piano.</summary>
    public static float[] Keys(float hz, float seconds) =>
        Make(Math.Min(seconds, 1.6f) + 0.2f, t => Sin(hz * t + 0.22f * Sin(hz * t) * Fall(t, 2.5f) + 0.05f * Sin(hz * 14f * t) * Fall(t, 18f)) * 0.45f * Fall(t, 1.4f) * Held(t, Math.Min(seconds, 1.6f), 0.004f, 0.2f));

    // ------------------------------------------------------------------ drums (hz and seconds are ignored)

    public static float[] Kick(float hz, float seconds) =>
        Make(0.32f, t => Drive((Sin(47f * t + 4.2f * (1f - Fall(t, 34f))) * Fall(t, 11f) + 0.25f * Fall(t, 400f)) * 1.5f) * 0.9f * Held(t, 0.27f, 0.0005f, 0.05f));

    public static float[] Snare(float hz, float seconds)
    {
        var noise = new Random(11);
        var filter = new Filter();
        return Make(0.24f, t => (filter.High(White(noise), 1300f) * Fall(t, 17f) * 0.55f + (Sin(185f * t) + 0.6f * Sin(278f * t)) * Fall(t, 26f) * 0.5f) * Held(t, 0.2f, 0.0005f, 0.04f));
    }

    public static float[] Clap(float hz, float seconds)
    {
        var noise = new Random(12);
        var filter = new Filter();
        return Make(0.26f, t =>
        {
            float hands = t < 0.03f ? Fall(t % 0.011f, 220f) : Fall(t - 0.03f, 20f); // a few hands, not quite together
            return filter.Band(White(noise), 1500f, 1.2f) * hands * 1.1f * Held(t, 0.22f, 0.0005f, 0.04f);
        });
    }

    public static float[] Hat(float hz, float seconds) => Cymbal(0.07f, 70f, 7000f, 13);
    public static float[] OpenHat(float hz, float seconds) => Cymbal(0.3f, 13f, 6500f, 14);
    public static float[] Crash(float hz, float seconds) => Cymbal(1.8f, 2.6f, 3500f, 15);
    public static float[] Shaker(float hz, float seconds)
    {
        var note = Cymbal(0.09f, 30f, 5000f, 16);
        for (int i = 0; i < 700; i++) note[i] *= i / 700f;
        return note;
    }

    static float[] Cymbal(float length, float decay, float from, int seed)
    {
        var noise = new Random(seed);
        var filter = new Filter();
        return Make(length, t => filter.High(White(noise), from) * Fall(t, decay) * 0.5f * Held(t, length * 0.8f, 0.0005f, length * 0.2f));
    }

    /// <summary>Big Japanese drum.</summary>
    public static float[] Taiko(float hz, float seconds)
    {
        var noise = new Random(18);
        var skin = new Filter();
        return Make(0.9f, t => Drive((Sin(62f * t + 1.6f * (1f - Fall(t, 22f))) * Fall(t, 5f) + 0.4f * Sin(118f * t) * Fall(t, 11f) + skin.Low(White(noise), 700f, 1f) * Fall(t, 38f) * 0.9f) * 1.3f) * 0.8f * Held(t, 0.75f, 0.001f, 0.15f));
    }

    public static float[] Tom(float hz, float seconds) =>
        Make(0.4f, t => Drive((Sin(105f * t + 1.5f * (1f - Fall(t, 20f))) * Fall(t, 9f)) * 1.4f) * 0.7f * Held(t, 0.33f, 0.001f, 0.07f));

    /// <summary>Frame drum, played with the hand.</summary>
    public static float[] HandDrum(float hz, float seconds)
    {
        var noise = new Random(19);
        var skin = new Filter();
        return Make(0.35f, t => (Sin(92f * t + 0.7f * (1f - Fall(t, 30f))) * Fall(t, 12f) + skin.Low(White(noise), 1400f, 1f) * Fall(t, 60f) * 0.5f) * 0.8f * Held(t, 0.3f, 0.001f, 0.05f));
    }

    /// <summary>Stick on the edge of a drum.</summary>
    public static float[] Rim(float hz, float seconds) =>
        Make(0.08f, t => (Sin(1720f * t) * 0.5f + Sin(830f * t) * 0.6f) * Fall(t, 70f) * Held(t, 0.06f, 0.0005f, 0.02f));

    /// <summary>A clock.</summary>
    public static float[] Tick(float hz, float seconds) =>
        Make(0.05f, t => (Sin(2900f * t) + 0.6f * Sin(4350f * t)) * 0.4f * Fall(t, 130f) * Held(t, 0.04f, 0.0003f, 0.01f));

    // ------------------------------------------------------------------ building blocks

    static float[] Make(float seconds, Func<float, float> at)
    {
        var o = new float[(int)(Rate * seconds)];
        for (int i = 0; i < o.Length; i++) o[i] = at((float)i / Rate);
        return o;
    }

    static float Sin(float turns) => (float)Math.Sin(turns * 2 * Math.PI);
    static float Fall(float t, float speed) => (float)Math.Exp(-t * speed);
    static float Drive(float v) => (float)Math.Tanh(v);
    static float White(Random r) => (float)r.NextDouble() * 2f - 1f;

    /// <summary>Fades in over `rise` seconds and, once let go after `hold`, out over `ring` seconds.</summary>
    static float Held(float t, float hold, float rise, float ring) =>
        Math.Min(1f, t / rise) * (t < hold ? 1f : Math.Max(0f, 1f - (t - hold) / ring));

    /// <summary>Waves with their corners rounded off, or high notes would sound out of tune.</summary>
    sealed class Osc
    {
        float at;
        public Osc(float start = 0f) { at = start; }

        public float Saw(float hz)
        {
            float d = hz / Rate;
            at = (at + d) % 1f;
            return 2f * at - 1f - Corner(at, d);
        }

        public float Pulse(float hz, float width)
        {
            float d = hz / Rate;
            at = (at + d) % 1f;
            return (at < width ? 1f : -1f) + Corner(at, d) - Corner((at + 1f - width) % 1f, d) - (2f * width - 1f);
        }

        static float Corner(float p, float d)
        {
            if (p < d) { p /= d; return p + p - p * p - 1f; }
            if (p > 1f - d) { p = (p - 1f) / d; return p * p + p + p + 1f; }
            return 0f;
        }
    }

    sealed class Filter
    {
        float a, b, band, low;

        void Run(float v, float hz, float q)
        {
            float g = (float)Math.Tan(Math.PI * Math.Min(hz, Rate * 0.45f) / Rate), k = 1f / q, h = 1f / (1f + g * (g + k)), x = v - b;
            band = h * a + g * h * x;
            low = b + g * band;
            a = 2f * band - a;
            b = 2f * low - b;
        }

        public float Low(float v, float hz, float q) { Run(v, hz, q); return low; }
        public float Band(float v, float hz, float q) { Run(v, hz, q); return band; }
        public float High(float v, float hz) { Run(v, hz, 0.7f); return v - band / 0.7f - low; }
    }
}
