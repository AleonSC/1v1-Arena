using System.Collections.Generic;
using Toys.Sim;
using UnityEngine;

namespace Toys
{
    /// <summary>The sound of the war and of the house. Each machine makes its own from the state that it sees.</summary>
    public sealed class ToyAudio
    {
        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly AudioSource march, charge, night, heart, hoover, buzz, chuff, spray;
        readonly AudioSource[] shots = new AudioSource[20];
        readonly int viewer;
        readonly float[] last = new float[(int)ToyNoise.Count];
        int nextShot, vary, steps, paws;
        bool musicOn, raised, opened;
        float calm = 1f, hot, duck, bark, dogFar, chuffs, sprays;
        Vector2 dogWas;

        static AudioSource Add(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        /// <summary>viewer: whose machine this is, or -1 if both play on it.</summary>
        public ToyAudio(GameObject host, int viewer)
        {
            this.viewer = viewer;
            ToySounds.Prepare();
            march = Add(host, true); charge = Add(host, true); night = Add(host, true); heart = Add(host, true); hoover = Add(host, true); buzz = Add(host, true); chuff = Add(host, true); spray = Add(host, true);
            for (int i = 0; i < shots.Length; i++) shots[i] = Add(host, false);
        }

        void Shot(ToyNoise n, float volume, float pan = 0f, float pitch = 1f, float spread = 0.04f)
        {
            var clip = ToySounds.Get(n);
            if (clip == null || volume < 0.01f) return;
            // Five rockets land at once: not all have to be heard.
            if (Time.unscaledTime - last[(int)n] < 0.03f) return;
            last[(int)n] = Time.unscaledTime;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-spread, spread));
            s.panStereo = pan;
            s.Play();
        }

        /// <summary>How loud something is for whoever looks closest at it, and from which side it comes.</summary>
        float Near(ToyView view, Vector2 at, out float pan)
        {
            float best = 99f;
            pan = 0f;
            foreach (var c in view.Cameras)
            {
                if (!c.On) continue;
                var off = at - c.Focus;
                if (off.magnitude >= best) continue;
                best = off.magnitude;
                pan = viewer < 0 ? (c == view.Cameras[0] ? -0.35f : 0.35f) : Mathf.Clamp(off.x * 0.6f, -0.7f, 0.7f);
            }
            return Mathf.Lerp(1f, 0.32f, Mathf.InverseLerp(0.5f, 2.4f, best));
        }

        void At(ToyView view, Vector2 at, ToyNoise n, float volume, float pitch = 1f, float spread = 0.05f) => Shot(n, volume * Near(view, at, out float pan), pan, pitch, spread);

        /// <summary>Whether something that happened to a side is good news here: 1, bad: -1, or neither with two at one machine.</summary>
        int Ours(int side) => viewer < 0 ? 0 : side == viewer ? 1 : -1;

        public void React(ToyState s, ToyView view, Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Shot:
                    bool crawler = m.Who % Rules.PerSide / Rules.Men == (int)Kind.Crawlers;
                    At(view, m.At, crawler ? ToyNoise.Snipe : ToyNoise.Pop1 + vary++ % 3, crawler ? 0.55f : 0.38f, 1f, 0.08f);
                    if (m.What < Rules.All) At(view, m.To, ToyNoise.Tick1 + vary % 2, 0.40f, 1f, 0.1f);
                    break;
                case Happening.Rocket: At(view, m.At, ToyNoise.Rocket, 0.55f, 1f, 0.09f); break;
                case Happening.Grenade: At(view, m.At, ToyNoise.Throw, 0.45f); break;
                case Happening.Boom: At(view, m.At, m.What == 0 ? ToyNoise.Boom1 : ToyNoise.Boom2, m.What == 0 ? 0.62f : 0.9f, 1f, 0.08f); duck = Mathf.Max(duck, 0.35f); break;
                case Happening.Died: if (m.What <= (int)Death.Blast) At(view, m.At, ToyNoise.Fall1 + vary++ % 3, 0.5f, 1f, 0.1f); break;
                case Happening.Smashed: At(view, m.At, s.Map.Things[m.What].What == Prop.Weak ? ToyNoise.Crumble : ToyNoise.Tumble, 0.8f); break;
                case Happening.Mine: if (viewer < 0 || m.Who == viewer) At(view, m.At, ToyNoise.Arm, 0.6f); break;
                case Happening.MineFound: At(view, m.At, ToyNoise.Found, 0.6f, 1f, 0f); break;
                case Happening.Taken: Shot(Ours(m.Who) < 0 ? ToyNoise.Lost : ToyNoise.Taken, 0.6f, 0f, 1f, 0f); break;
                case Happening.Back: if (viewer < 0 || m.Who == viewer) At(view, s.Map.Gate(m.Who), ToyNoise.Back, 0.6f); break;
                case Happening.Froze: Shot(ToyNoise.Freeze, Ours(m.Who) < 0 ? 0.12f : 0.5f, 0f, 1f, 0f); break;
                case Happening.Thawed: Shot(ToyNoise.Thaw, Ours(m.Who) < 0 ? 0.08f : 0.4f, 0f, 1f, 0f); break;
                case Happening.MomHere: Shot(ToyNoise.Click, 0.7f, -0.3f); break;
                case Happening.TrainCalls: At(view, m.At, ToyNoise.Whistle, 0.8f, 1f, 0f); break;
                case Happening.TrainStops: At(view, m.At, ToyNoise.Brake, 0.6f); break;
                case Happening.Boarded: At(view, m.At, ToyNoise.Back, 0.55f, 1.15f); break;
                case Happening.RunOver: At(view, m.At, ToyNoise.Fall2, 0.8f, 0.85f); break;
                case Happening.WaterUp: At(view, m.At, ToyNoise.Gurgle, 0.9f, 1f, 0f); break;
                case Happening.Washed: At(view, m.At, ToyNoise.Splash, 0.75f, 1f, 0.1f); break;
                case Happening.Caught: Shot(ToyNoise.Sting, 0.8f, 0f, 1f, 0f); Shot(ToyNoise.Swoop, 0.8f); break;
                case Happening.DogUp: At(view, m.At, ToyNoise.Bark1, 0.9f); bark = 0.42f; break;
                case Happening.DogGrab: At(view, m.At, ToyNoise.Growl, 0.8f); At(view, m.At, ToyNoise.Fall2, 0.6f); break;
                case Happening.WaterOff: At(view, m.At, ToyNoise.Gurgle, 0.4f, 0.75f, 0f); break;
                case Happening.VacuumUp: At(view, m.At, ToyNoise.Whirr, 0.9f); break;
                case Happening.VacuumOff: At(view, m.At, ToyNoise.Unwhirr, 0.8f); break;
                case Happening.Sucked: At(view, m.At, ToyNoise.Thoop, 0.8f); break;
                case Happening.LampClick: At(view, s.Map.Spots[s.Map.Lit], ToyNoise.Click, 0.8f); break;
                case Happening.LampOff: At(view, s.Map.Spots[s.Map.Lit], ToyNoise.Click, 0.6f, 0.85f); break;
                case Happening.Melted: At(view, m.At, ToyNoise.Sizzle, 0.8f); break;
                case Happening.Won: Shot(m.Who == 2 ? ToyNoise.Drawn : Ours(m.Who) < 0 ? ToyNoise.Beaten : ToyNoise.Won, 0.85f, 0f, 1f, 0f); duck = 1f; break;
            }
        }

        public void Update(ToyState s, ToyView view, List<ToyHand> hands, float dt)
        {
            ToySounds.Collect();
            if (Controls.MusicPressed()) Sfx.MusicOff = !Sfx.MusicOff;
            foreach (var h in hands)
            {
                float pan = viewer < 0 ? h.Side == 0 ? -0.35f : 0.35f : 0f;
                if (h.Chose) Shot(ToyNoise.Pick, 0.45f, pan);
                if (h.Sent) Shot(ToyNoise.Go1 + vary++ % 2, 0.42f, pan);
                if (h.Refused) Shot(ToyNoise.Refuse, 0.4f, pan);
            }
            House(s, view, dt);
            Music(s, dt);
        }

        void Loop(AudioSource source, ToyNoise n, float volume, float pan, float pitch = 1f)
        {
            if (source.clip == null) source.clip = ToySounds.Get(n);
            if (source.clip == null) return;
            source.volume = Time.timeScale > 0f ? volume * Sfx.Volume : 0f;
            source.panStereo = pan;
            source.pitch = pitch;
            if (source.volume > 0.001f && !source.isPlaying) source.Play();
            else if (source.volume <= 0.001f && source.isPlaying) source.Pause();
        }

        void House(ToyState s, ToyView view, float dt)
        {
            bool over = s.Winner >= 0;
            Loop(night, s.Map.Sprinkler ? ToyNoise.Crickets : ToyNoise.Night, s.Map.Sprinkler ? 0.20f : 0.25f, 0f);
            Loop(heart, ToyNoise.Heart, s.Mom == Mom.Looking && !over ? 0.75f : 0f, 0f, 1f + 0.15f * Mathf.Clamp01(s.MomT / Rules.MomLooks));

            // Her steps come down the hall, louder and louder, and then the door opens.
            if (s.Mom == Mom.Coming && !over)
            {
                const float every = 0.46f;
                int n = Mathf.FloorToInt(s.MomT / every) + 1;
                if (n > steps) { steps = n; Shot(ToyNoise.Step1 + n % 2, Mathf.Lerp(0.40f, 1f, s.MomT / Rules.MomWarn), -0.35f); }
            }
            else if (s.Mom == Mom.Leaving && !over)
            {
                int n = Mathf.FloorToInt(s.MomT / 0.4f) + 1;
                if (s.MomT < 0.05f) steps = 0;
                if (n > steps) { steps = n; Shot(ToyNoise.Step1 + n % 2, 0.5f, -0.35f); }
            }
            else steps = 0;
            bool open = view.House.Open > 0.02f;
            if (open != opened) { opened = open; Shot(open ? ToyNoise.DoorOpen : ToyNoise.DoorShut, 0.8f, -0.4f); }
            foreach (var u in s.Units) if (u.Hand > 0.36f * Rules.HandTime && u.Hand < 0.36f * Rules.HandTime + 0.06f) Shot(ToyNoise.Scoop, 0.8f);

            // The dog: its paws, and another bark.
            if (s.Dog != Dog.Sleeps)
            {
                dogFar += Mathf.Min(0.1f, (s.DogAt - dogWas).magnitude);
                int n = Mathf.FloorToInt(dogFar / 0.085f);
                if (n != paws) { paws = n; At(view, s.DogAt, ToyNoise.Paw1 + n % 2, 0.42f, 1f, 0.1f); }
            }
            dogWas = s.DogAt;
            if (bark > 0f) { bark -= dt; if (bark <= 0f) At(view, s.DogAt, ToyNoise.Bark2, 0.8f); }

            float loud = 0f, pan = 0f;
            if (s.Vacuum >= 0f && !over) loud = 0.62f * Near(view, War.VacuumAt(s.RightFirst, s.Vacuum, out _), out pan);
            Loop(hoover, ToyNoise.Hoover, loud, pan);
            if (s.Map.Lit >= 0) Loop(buzz, ToyNoise.Buzz, 0.20f * view.House.Heat * Near(view, s.Map.Spots[s.Map.Lit], out pan), pan);
            if (s.Map.Train)
            {
                loud = s.TrainWait <= 0f && !over ? 0.60f * Near(view, Rails.At(s.TrainAt, out _), out pan) : 0f;
                chuffs = Mathf.MoveTowards(chuffs, loud, dt * 1.6f);
                Loop(chuff, ToyNoise.Chuff, chuffs, pan);
            }
            if (s.Map.Sprinkler)
            {
                loud = s.Water >= 0f && !over ? 0.55f * Near(view, new Vector2(Field.Mid, War.WaterAt(s.Water, out _)), out pan) : 0f;
                sprays = Mathf.MoveTowards(sprays, loud, dt * 0.9f);
                Loop(spray, ToyNoise.Spray, sprays, pan);
            }
        }

        void Music(ToyState s, float dt)
        {
            if (!musicOn)
            {
                march.clip = ToySounds.Get(ToyNoise.March); charge.clip = ToySounds.Get(ToyNoise.Charge);
                if (march.clip == null || charge.clip == null) return;
                musicOn = true;
            }
            if (!raised)
            {
                raised = true;
                double when = AudioSettings.dspTime + 0.05;
                march.PlayScheduled(when); charge.PlayScheduled(when);
            }
            // The band holds its breath when she comes.
            bool hush = s.Mom == Mom.Looking || s.Mom == Mom.Coming, over = s.Winner >= 0;
            bool close = s.Clock < 45f || Mathf.Max(s.Points[0], s.Points[1]) > Rules.ToWin * 0.7f;
            float want = over ? 0.3f : s.Mom == Mom.Looking ? 0f : hush ? 0.35f : 1f;
            calm = Mathf.MoveTowards(calm, want, dt * (hush ? 2.5f : 0.9f));
            hot = Mathf.MoveTowards(hot, over || s.Played <= 0f ? 0f : close ? 1f : 0.45f, dt * 0.6f);
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.9f);
            float v = 0.36f * calm * (1f - 0.6f * duck) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            march.volume = v;
            charge.volume = v * hot * 0.85f;
        }
    }
}
