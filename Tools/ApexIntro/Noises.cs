// The game's own sounds, as files for mix.py.
using System.IO;
using Racing.Procedural;

static class Noises
{
    public static void Write(string folder)
    {
        Directory.CreateDirectory(folder);
        void Keep(string name, Samples s)
        {
            using var w = new BinaryWriter(File.Create(Path.Combine(folder, $"{name}.{s.channels}.{s.rate}.f32")));
            foreach (float v in s.data) w.Write(v);
        }
        Keep("portal", Synth.Portal()); Keep("warpout", Synth.WarpOut()); Keep("land", Synth.Land()); Keep("squeal", Synth.Squeal()); Keep("tick", Synth.Tick()); Keep("ready", Synth.Ready()); Keep("launch", Synth.Launch());
        Keep("phasein", Synth.PhaseIn()); Keep("pulse", Synth.Pulse()); Keep("shimmer", Synth.ShieldUp()); Keep("crowd", Synth.Crowd()); Keep("wind", Synth.Wind()); Keep("bigboost", Synth.BigBoost()); Keep("charge", Synth.Charge()); Keep("passby", Synth.PassBy()); Keep("music", Soundtrack.Make()); Keep("blowoff", Synth.BlowOff());
        foreach (float r in EngineSound.Revs) Keep("pull" + (int)r, EngineSound.Pull(r));
        foreach (float r in EngineSound.Coasting) Keep("coast" + (int)r, EngineSound.Coast(r));
    }
}
