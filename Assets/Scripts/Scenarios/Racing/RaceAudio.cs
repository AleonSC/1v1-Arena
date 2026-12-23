using Racing.Procedural;
using Racing.Sim;
using UnityEngine;

namespace Racing
{
    /// <summary>
    /// Engines, wind, tyres, one-shots and music, all synthesised. Each machine makes its own from the race state.
    /// Split screen has two pairs of ears and one pair of speakers, so distance and direction are worked out here.
    /// </summary>
    public sealed class RaceAudio
    {
        static readonly float[] Gears = { 0f, 17f, 33f, 51f, 73f, 100f, 145f };
        static AudioClip engine, windLoop, tyreLoop, song, whoosh, crash, chime; // kept between rounds
        static bool musicOff;

        readonly AudioSource[] engines = new AudioSource[Race.CarCount];
        readonly AudioSource[] tyres = new AudioSource[Race.CarCount];
        readonly AudioSource wind, music, shots;
        readonly float[] revs = new float[Race.CarCount];

        public RaceAudio(GameObject host)
        {
            if (engine == null)
            {
                engine = Clip("Engine", Synth.Engine());
                windLoop = Clip("Wind", Synth.Noise(0.06f, 1));
                tyreLoop = Clip("Tyres", Synth.Noise(0.5f, 2));
                song = Clip("Music", Synth.Music(), Synth.Rate / 2);
                whoosh = Clip("Whoosh", Synth.Whoosh());
                crash = Clip("Crash", Synth.Crash());
                chime = Clip("Chime", Synth.Beep(1320, 0.35f));
            }
            for (int i = 0; i < engines.Length; i++)
            {
                engines[i] = Source(host, engine, true);
                tyres[i] = Source(host, tyreLoop, true);
            }
            wind = Source(host, windLoop, true);
            music = Source(host, song, true);
            shots = Source(host, null, false);
        }

        static AudioClip Clip(string name, float[] samples, int rate = Synth.Rate)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static AudioSource Source(GameObject host, AudioClip clip, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.clip = clip;
            s.loop = loop;
            s.volume = 0;
            s.spatialBlend = 0;
            if (loop) s.Play();
            else s.volume = 1;
            return s;
        }

        public void Boost() => Shot(whoosh, 0.75f);
        public void Crash(float strength) => Shot(crash, Mathf.Clamp01(strength));
        public void Chime() => Shot(chime, 0.5f);
        static float Master => Time.timeScale > 0 ? Sfx.Volume : 0;
        void Shot(AudioClip clip, float volume) => shots.PlayOneShot(clip, volume * Sfx.Volume);

        /// <param name="shown">The players whose views are on this machine.</param>
        public void Update(Track track, RaceState state, bool[] shown, float dt)
        {
            if (Controls.MusicPressed()) musicOff = !musicOff;
            music.volume = musicOff ? 0 : 0.26f * Master;

            bool shared = shown[0] && shown[1];
            float fastest = 0;
            for (int i = 0; i < engines.Length; i++)
            {
                CarState car = state.cars[i];
                bool mine = i < shown.Length && shown[i];
                float loud = 1, pan = 0, doppler = 1;
                if (mine)
                {
                    pan = shared ? (i == 0 ? -0.5f : 0.5f) : 0;
                    fastest = Mathf.Max(fastest, car.along);
                }
                else
                {
                    loud = 0;
                    for (int p = 0; p < shown.Length; p++)
                    {
                        if (!shown[p]) continue;
                        CarState me = state.cars[p];
                        float gap = track.Gap(me.pose.progress, car.pose.progress), dx = car.pose.x - me.pose.x;
                        float away = Mathf.Sqrt(gap * gap + dx * dx), near = 1 - Mathf.Clamp01((away - 4f) / 86f);
                        if (near <= loud) continue;
                        loud = near;
                        pan = 0.7f * dx / Mathf.Max(away, 4f);
                        doppler = 340f / (340f + 0.5f * (car.along - me.along) * Mathf.Clamp(gap / 4f, -1, 1));
                    }
                }

                int gear = 1;
                while (gear < Gears.Length - 1 && car.along > Gears[gear]) gear++;
                float t = Mathf.InverseLerp(Gears[gear - 1], Gears[gear], car.along);
                float target = (gear == 1 ? 0.25f : 0.5f) + t * (gear == 1 ? 0.75f : 0.5f);
                // Wheels that have let go, or are off the ground, spin up.
                if (car.airborne) target += 0.12f;
                target += 0.15f * car.rearSlide * car.throttle;
                revs[i] = CarView.Damp(revs[i], target, 14f, dt);
                engines[i].pitch = (0.65f + revs[i] * 1.5f + (car.boosting ? 0.18f : 0f) + gear * 0.03f) * doppler;
                engines[i].volume = (mine ? (0.20f + 0.14f * car.throttle) * (shared ? 0.75f : 1f) : 0.45f * loud * loud) * Master;
                engines[i].panStereo = pan;

                // Tyres: louder and lower the further they are past their limit.
                float slide = car.scraping ? 0.22f : car.Slide * 0.45f;
                tyres[i].volume = CarView.Damp(tyres[i].volume, slide * loud * Master, 12f, dt);
                tyres[i].pitch = car.scraping ? 0.6f : 1.1f - 0.3f * car.Slide + 0.3f * Mathf.Clamp01(car.Speed / Car.BoostSpeed);
                tyres[i].panStereo = pan;
            }
            float speed = Mathf.Clamp01(fastest / Car.BoostSpeed);
            wind.volume = speed * speed * 0.55f * Master;
            wind.pitch = 0.7f + speed * 0.9f;
        }
    }
}
