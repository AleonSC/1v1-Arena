using Scrap.Sim;
using UnityEngine;

namespace Scrap
{
    /// <summary>The sound of the workshop and of the fight. Each machine makes its own, from what happens in its Box.</summary>
    public sealed class ScrapAudio
    {
        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly AudioSource music, crowd;
        readonly AudioSource[] motor = new AudioSource[2], weapon = new AudioSource[2], work = new AudioSource[2], shots = new AudioSource[18];
        readonly float[] cutting = new float[2], drive = new float[2];
        readonly int viewer;
        int nextShot;
        float excited, hush, lastHit;

        static AudioSource Add(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        /// <summary>viewer: whose machine this is, or less than 0.</summary>
        public ScrapAudio(GameObject host, int viewer)
        {
            this.viewer = viewer;
            ScrapSounds.Prepare();
            music = Add(host, true); crowd = Add(host, true);
            for (int p = 0; p < 2; p++) { motor[p] = Add(host, true); weapon[p] = Add(host, true); work[p] = Add(host, true); }
            for (int i = 0; i < shots.Length; i++) shots[i] = Add(host, false);
        }

        void Shot(ScrapNoise n, float volume, float pan = 0f, float pitch = 1f, float spread = 0.05f)
        {
            var clip = ScrapSounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-spread, spread));
            s.panStereo = pan;
            s.Play();
        }

        /// <summary>Left or right of the middle of the picture.</summary>
        static float Pan(ScrapView view, Vector3 at)
        {
            Vector3 v = view.Camera.WorldToViewportPoint(at);
            return v.z < 0.1f ? 0f : Mathf.Clamp((v.x - 0.5f) * 1.3f, -0.8f, 0.8f);
        }

        public void Happen(Box box, ScrapView view, in Moment e)
        {
            float pan = box.Phase == Phase.Build ? viewer < 0 ? e.Who == 0 ? -0.5f : 0.5f : 0f : Pan(view, e.At);
            bool mine = viewer < 0 || e.Who == viewer;
            switch (e.Kind)
            {
                case Happening.Row: if (mine) Shot(ScrapNoise.Move, 0.35f, pan); break;
                case Happening.Choice: if (mine) Shot(ScrapNoise.Change, 0.6f, pan, 1f, 0.08f); break;
                case Happening.Ready: Shot(ScrapNoise.Ratchet, mine ? 0.75f : 0.35f, pan); break;
                case Happening.Unready: Shot(ScrapNoise.Change, mine ? 0.5f : 0.2f, pan, 0.8f); break;
                case Happening.Heavy: if (mine) Shot(ScrapNoise.No, 0.6f, pan, 1f, 0f); break;
                case Happening.Set: Shot(ScrapNoise.Set, 0.8f, 0f, 1f, 0f); Shot(ScrapNoise.Cheer, 0.5f); break;
                case Happening.Begin: Shot(ScrapNoise.Buzzer, 0.7f, 0f, 1f, 0f); Shot(ScrapNoise.Cheer, 0.6f); excited = 1f; break;
                case Happening.Strike:
                {
                    float hard = Mathf.Clamp01(e.Power / 6000f), loud = 0.22f + 0.78f * Mathf.Sqrt(hard);
                    if (hard < 0.06f) { Shot(Random.value < 0.5f ? ScrapNoise.Tick1 : ScrapNoise.Tick2, loud, pan, 1f, 0.12f); break; }
                    Shot(ScrapNoise.Hit1 + Random.Range(0, 3), loud, pan, 1.12f - 0.24f * hard, 0.07f);
                    if (hard > 0.55f) { Shot(ScrapNoise.Huge, hard * 0.9f, pan); if (lastHit > 1.2f) { Shot(ScrapNoise.Gasp, 0.35f + 0.3f * hard); lastHit = 0f; } excited = 1f; }
                    break;
                }
                case Happening.Bump: Shot(e.What == 0 ? ScrapNoise.Thud : e.What == 1 ? ScrapNoise.Clang : ScrapNoise.Thud, Mathf.Clamp01(0.15f + e.Power * 0.7f) * (e.What == 1 ? 0.6f : 1f), pan, 1f, 0.1f); break;
                case Happening.Cut:
                    if (e.Who >= 0) cutting[e.Who] = 0.18f;
                    if (e.What == 2) Shot(ScrapNoise.Bend, 0.55f, pan, 1f, 0.12f);
                    break;
                case Happening.Toll: if (e.What == 1) { float hard = Mathf.Clamp01(0.4f + e.Power * 4f); Shot(ScrapNoise.Thud, hard, pan, 0.62f); Shot(ScrapNoise.Clang, 0.7f * hard, pan, 0.72f); excited = 1f; } break;
                case Happening.Hole: Shot(ScrapNoise.Tear, 0.4f, pan, 1.25f, 0.1f); break;
                case Happening.Plate: Shot(ScrapNoise.Tear, 0.75f, pan); Shot(ScrapNoise.Clang, 0.6f, pan); excited = 1f; break;
                case Happening.Wheel: Shot(ScrapNoise.Tear, 0.6f, pan, 0.85f); Shot(ScrapNoise.Clang, 0.65f, pan, 1.2f); Shot(ScrapNoise.Cheer, 0.4f); excited = 1f; break;
                case Happening.Disarmed: Shot(ScrapNoise.Huge, 0.8f, pan); Shot(ScrapNoise.Clang, 0.8f, pan, 0.85f); Shot(ScrapNoise.Cheer, 0.65f); excited = 1f; break;
                case Happening.Part: Shot(ScrapNoise.Zap, 0.6f, pan); break;
                case Happening.Flip: Shot(ScrapNoise.Flip, 0.85f, pan); break;
                case Happening.Swing: Shot(ScrapNoise.Swing, 0.6f, pan); break;
                case Happening.Bite: Shot(ScrapNoise.Bite, 0.8f, pan); break;
                case Happening.Loose: Shot(ScrapNoise.Tick1, 0.4f, pan, 0.7f); break;
                case Happening.Righted: Shot(ScrapNoise.Servo, 0.55f, pan); break;
                case Happening.Fire: Shot(ScrapNoise.Whoosh, 0.7f, pan); break;
                case Happening.Doused: Shot(ScrapNoise.Extinguish, 0.4f, pan); break;
                case Happening.SawsSoon: Shot(ScrapNoise.Alarm, 0.30f, 0f, 1.3f, 0f); break;
                case Happening.FloorSaw: Shot(ScrapNoise.Hit3, 0.8f, pan, 1.2f); break;
                case Happening.Pit: Shot(ScrapNoise.Alarm, 0.5f, 0f, 1f, 0f); Shot(ScrapNoise.Pit, 0.85f, 0f, 1f, 0f); excited = 1f; break;
                case Happening.Count: Shot(ScrapNoise.Count, 0.65f, 0f, e.What <= 3 ? 1.26f : 1f, 0f); break;
                case Happening.Out: Shot(ScrapNoise.Boom, 0.95f, pan); Shot(ScrapNoise.Clang, 0.6f, pan, 0.8f); break;
                case Happening.Won: Shot(ScrapNoise.Buzzer, 0.7f, 0f, 0.84f, 0f); Shot(ScrapNoise.Cheer, 0.95f); excited = 1f; hush = 1f; break;
                case Happening.Apart: Shot(ScrapNoise.Buzzer, 0.35f, 0f, 1.4f, 0f); break;
            }
        }

        static bool Loop(AudioSource s, ScrapNoise n)
        {
            var clip = ScrapSounds.Get(n);
            if (clip == null) return false;
            if (s.clip != clip) { s.Stop(); s.clip = clip; }
            if (!s.isPlaying) s.Play();
            return true;
        }

        public void Update(Box box, ScrapView view, float dt)
        {
            ScrapSounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            bool running = Time.timeScale > 0f, fight = box.Phase >= Phase.Fight;
            float on = running ? Sfx.Volume : 0f, slow = Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(Time.timeScale));
            lastHit += dt;
            excited = Mathf.MoveTowards(excited, 0f, dt * 0.35f);
            for (int p = 0; p < 2; p++)
            {
                var r = box.Robots[p];
                float pan = fight ? Pan(view, view.At(p)) : 0f, near = fight ? 1f : 0f;
                float pushed = r.Dead ? 0f : Mathf.Clamp01(Mathf.Abs(box.Drove(p).Go) + 0.7f * Mathf.Abs(box.Drove(p).Turn) + 0.7f * Mathf.Abs(box.Drove(p).Side));
                drive[p] = Mathf.MoveTowards(drive[p], pushed, dt * 5f);
                bool hover = r.Build.Drive == Drive.Hover;
                if (Loop(motor[p], hover ? ScrapNoise.Hover : ScrapNoise.Motor))
                {
                    motor[p].volume = near * on * (hover ? r.Dead ? 0f : 0.16f + 0.12f * drive[p] : 0.17f * drive[p]);
                    motor[p].pitch = slow * (hover ? 0.9f + 0.3f * drive[p] : (0.45f + 0.75f * drive[p]) * (r.Build.Drive == Drive.Tracks ? 0.75f : r.Build.Drive == Drive.Legs ? 0.6f : 1f));
                    motor[p].panStereo = pan;
                }
                if (r.Spec.Weapon.Spins && Loop(weapon[p], ScrapNoise.Spin))
                {
                    float fast = Mathf.Clamp01(Mathf.Abs(r.Rate) / r.Spec.Weapon.Rate);
                    weapon[p].volume = near * on * 0.42f * Mathf.Sqrt(fast) * (r.Armed ? 1f : 0f);
                    weapon[p].pitch = slow * (0.25f + 1.45f * fast);
                    weapon[p].panStereo = pan;
                }
                else if (!r.Spec.Weapon.Spins) weapon[p].volume = 0f;
                cutting[p] = Mathf.MoveTowards(cutting[p], 0f, dt);
                bool flame = r.Build.Weapon == Weapon.Flame;
                bool busy = flame ? fight && r.Held && r.WeaponWorks && r.Gas > 0f : cutting[p] > 0f;
                if (busy || work[p].volume > 0.001f)
                    if (Loop(work[p], flame ? ScrapNoise.Flame : ScrapNoise.Grind))
                    {
                        work[p].volume = Mathf.MoveTowards(work[p].volume, busy ? near * on * (flame ? 0.6f : 0.45f) : 0f, Time.unscaledDeltaTime * 6f);
                        work[p].pitch = slow;
                        work[p].panStereo = pan;
                    }
            }
            if (Loop(crowd, ScrapNoise.Crowd)) crowd.volume = on * (box.Phase == Phase.Build ? 0.03f : 0.13f + 0.20f * excited);
            if (Loop(music, ScrapNoise.Music))
            {
                hush = box.Phase == Phase.Over ? 1f : 0f;
                float want = box.Phase == Phase.Build ? 0.26f : hush > 0f ? 0.10f : 0.34f;
                music.volume = Mathf.MoveTowards(music.volume, want * Sfx.MusicVolume * (running ? 1f : MusicPaused), Time.unscaledDeltaTime * 0.6f);
            }
        }
    }
}
