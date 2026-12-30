// Apex Rush without its sound: for pictures.
namespace Racing
{
    public sealed class RaceAudio
    {
        public RaceAudio(UnityEngine.GameObject host) { }
        public bool Shifted(int car) => false;
        public void Crash(int p, float v) { } public void Bump(int p, float v) { } public void Land(int p, float v) { } public void Boost(int p) { } public void Charged(int p, int l) { } public void Sling(int p, int s) { }
        public void Used(int p, Sim.Item i) { } public void Warp(int p, bool into) { } public void Happened(Sim.Happening w, float v, float pan) { } public void Lap(int p, bool a, bool b, bool c) { } public void Reset() { }
        public void Update(Sim.Track t, RaceState s, bool[] shown, float dt, bool tune = true) { }
        public void Opening(Sim.Intro intro, RaceState s, CarView[] cars, UnityEngine.Transform ear, float dt) { }
    }
}
