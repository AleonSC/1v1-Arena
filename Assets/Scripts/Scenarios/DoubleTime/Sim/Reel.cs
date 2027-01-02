using System;

namespace Sector.Sim
{
    /// <summary>
    /// Plays a recording so that it keeps to somebody's legs, without its pitch changing. It plays on at its own speed, and once in every sixteenth,
    /// between two hits, it skips or repeats a few milliseconds where the two ends fit together best, so that the next hit comes when it should.
    /// The game says where in the song it is (Say), and the sound's own thread asks for what is to be heard (Render).
    /// </summary>
    public sealed class Reel
    {
        const float Jump = 0.09f, Reach = 0.008f, Window = 0.024f, Brake = 0.6f, Finger = 0.5f;
        const int Step = 64;

        readonly float[] data, rough;
        readonly int channels, rate, thin;
        readonly double shift;
        readonly object gate = new object();

        double at, where, speed = 1;
        float bright = 1f, loud;
        bool on, stop, press;

        double here, other;
        float mix = 1f, mixing, gain, tone = 18000f, brake = -1f, finger = -1f;
        long joined = long.MinValue;
        bool playing;
        readonly float[] low = new float[2], band = new float[2];

        /// <summary>Seconds into the recording that are being heard, for the tests.</summary>
        public double Here => here;

        /// <param name="shift">Seconds that this copy of the recording is late: see Late.</param>
        public Reel(float[] data, int channels, int rate, double shift = 0)
        {
            this.data = data; this.channels = channels; this.rate = rate; this.shift = shift;
            thin = Math.Max(1, (int)Math.Round(rate / 8000.0));
            rough = new float[data.Length / channels / thin];
            for (int i = 0; i < rough.Length; i++) { float v = 0f; for (int k = 0; k < thin * channels; k++) v += data[i * thin * channels + k]; rough[i] = v; }
        }

        /// <summary>How many seconds later than it should the click at the start comes. Some packers put silence in front.</summary>
        public static double Late(float[] data, int channels, int rate)
        {
            int best = 0, end = Math.Min(data.Length, (int)(rate * (Song.Before - 0.02f + 0.1f)) * channels); float most = 0.3f;
            for (int i = 0; i < end; i++) if (Math.Abs(data[i]) > most) { most = Math.Abs(data[i]); best = i; }
            return most > 0.3f ? (double)(best / channels) / rate - Song.Click : 0;
        }

        /// <summary>At this moment the song is this many seconds into the recording, and goes on at this speed. bright: 0 is next door, 1 is all of it.</summary>
        public void Say(double at, double where, double speed, float bright, float loud, bool on)
        {
            lock (gate) { this.at = at; this.where = where; this.speed = Math.Max(0.05, speed); this.bright = bright; this.loud = loud; this.on = on; }
        }

        /// <summary>The motor stops: the pitch sinks to nothing. Quiet until it is told to go on.</summary>
        public void Halt() { lock (gate) stop = true; }
        /// <summary>A finger on the reel for a moment.</summary>
        public void Sag() { lock (gate) press = true; }

        float Sample(double seconds, int c)
        {
            double p = (seconds + shift) * rate; int i = (int)Math.Floor(p), k = i * channels + (channels > 1 ? c : 0);
            if (i < 0 || k + channels >= data.Length) return 0f;
            float f = (float)(p - i); return data[k] * (1f - f) + data[k + channels] * f;
        }

        /// <summary>The best place to go on within a few milliseconds of to, coming from a place.</summary>
        double Fit(double from, double to)
        {
            double r = (double)rate / thin; int n = (int)(r * Window), i = (int)Math.Round((from + shift) * r) - n / 2, j = (int)Math.Round((to + shift) * r) - n / 2, reach = (int)Math.Round(r * Reach), best = 0;
            double most = -9;
            if (i < 0 || j - reach < 0 || i + n >= rough.Length || j + reach + n >= rough.Length) return to;
            for (int o = -reach; o <= reach; o++)
            {
                double xy = 0, xx = 1e-6, yy = 1e-6;
                for (int k = 0; k < n; k++) { float u = rough[i + k], v = rough[j + o + k]; xy += u * v; xx += u * u; yy += v * v; }
                double q = xy / Math.Sqrt(xx * yy) - Math.Abs(o) / (double)reach * 0.12;
                if (q > most) { most = q; best = o; }
            }
            return to + best / r;
        }

        void Go(double to, float seconds) { other = here; here = to; mix = playing ? 0f : 1f; mixing = 1f / seconds; playing = true; }

        /// <summary>Fills a buffer. t: the moment its first sample is heard.</summary>
        public void Render(float[] o, int across, double t, int pace)
        {
            double at, where, speed; float bright, loud; bool on;
            lock (gate)
            {
                at = this.at; where = this.where; speed = this.speed; bright = this.bright; loud = this.loud; on = this.on;
                if (stop) { stop = false; if (playing && brake < 0f) brake = 0f; }
                if (press) { press = false; finger = 0f; }
            }
            int frames = o.Length / across; float dt = 1f / pace;
            double sixteenth = 15.0 / Song.Tempo;
            for (int begin = 0; begin < frames; begin += Step)
            {
                if (on && brake < 0f)
                {
                    double want = where + (t + (double)begin / pace - at) * speed;
                    if (!playing || Math.Abs(want - here) > Jump) { Go(want, 0.005f); joined = long.MinValue; }
                    else
                    {
                        double q = (here - Song.Before) / sixteenth; long cell = (long)Math.Floor(q);
                        if (q - cell >= (speed < 0.85 ? 0.82 : 0.55) && // far enough on that what is repeated doesn't have the hit in it
                            cell != joined)
                        {
                            joined = cell;
                            double next = (cell + 1) * sixteenth + Song.Before, miss = next - here - (next - want) / speed;
                            if (Math.Abs(miss) > 0.002) Go(Fit(here, here + miss), 0.014f);
                        }
                    }
                }
                tone += (350f * (float)Math.Pow(52, Math.Min(1f, Math.Max(0f, bright))) - tone) * (1f - (float)Math.Exp(-Step * dt / 0.12f));
                float g = (float)Math.Tan(Math.PI * Math.Min(tone, pace * 0.45f) / pace), a1 = 1f / (1f + g * (g + 1.5f)), aim = on || brake >= 0f ? loud : 0f;
                for (int i = begin; i < Math.Min(frames, begin + Step); i++)
                {
                    float run = 1f, fade = 1f; double bend = 0;
                    if (brake >= 0f)
                    {
                        float u = (brake += dt) / Brake; run = Math.Max(0f, 1f - u); fade = Math.Min(1f, Math.Max(0f, (1f - u) / 0.3f));
                        if (u >= 1f) { brake = -1f; playing = false; gain = 0f; lock (gate) this.on = on = false; aim = 0f; }
                    }
                    if (finger >= 0f) { float u = (finger += dt) / Finger; if (u >= 1f) finger = -1f; else { bend = Math.Sin(u * Math.PI); bend *= bend * 0.045; } }
                    gain += (aim - gain) * Math.Min(1f, dt * 90f);
                    if (!on && brake < 0f && gain < 0.0005f) playing = false;
                    if (mix < 1f) mix = Math.Min(1f, mix + dt * mixing);
                    for (int c = 0; c < across; c++)
                    {
                        float v = 0f;
                        if (playing && c < 2)
                        {
                            v = Sample(here - bend, c); if (mix < 1f) v = v * mix + Sample(other - bend, c) * (1f - mix);
                            float high = v - low[c], b = a1 * (band[c] + g * high), l = low[c] + g * b; // a low-pass that can be turned while it plays
                            band[c] = 2f * b - band[c]; low[c] = 2f * l - low[c]; v = l * gain * fade;
                        }
                        o[i * across + c] = v;
                    }
                    here += dt * run; other += dt * run;
                }
            }
        }
    }
}
