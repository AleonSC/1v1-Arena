using Moon.Sim;
using UnityEngine;

namespace Moon
{
    /// <summary>
    /// The sound of the night. Each machine makes its own from the state. Split screen has two pairs of ears and one pair of
    /// speakers, so how far away, from which side and through how many walls a thing is heard is worked out here.
    /// </summary>
    public sealed class MoonAudio
    {
        sealed class Loop
        {
            readonly AudioSource source;
            readonly MoonNoise noise;

            public Loop(GameObject host, MoonNoise noise) { this.noise = noise; source = Source(host, true); }
            public bool Ready => source.clip != null || (source.clip = MoonSounds.Get(noise)) != null;

            public void Set(float volume, float pan = 0f)
            {
                bool heard = volume > 0.003f && Ready;
                if (heard) { source.volume = Mathf.Clamp01(volume); source.panStereo = pan; }
                if (heard == source.isPlaying) return;
                if (heard) source.Play(); else source.Pause();
            }

            /// <summary>For the music: plays on unheard, to stay in step with the other.</summary>
            public void Volume(float v) => source.volume = v;
            public void StartAt(double when) => source.PlayScheduled(when);
        }

        struct Ear { public int Who; public Vector3 At; public float Yaw, Side; }

        const float MusicPaused = 0.4f; // it plays on, quieter, while the game is paused

        readonly World world;
        readonly Loop koto, taiko, night, stream, fuse;
        readonly AudioSource[] shots = new AudioSource[22];
        readonly MoonPlace looks;
        readonly Ear[] ears = new Ear[2];
        readonly float[] heart = new float[2];
        int earCount, nextShot, turn;
        bool musicOn;
        float hot, duck;

        static float Master => Time.timeScale > 0f ? Sfx.Volume : 0f;

        static AudioSource Source(GameObject host, bool loop)
        {
            var s = host.AddComponent<AudioSource>();
            s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f; s.volume = 0f;
            return s;
        }

        public MoonAudio(GameObject host, World world, MoonPlace looks)
        {
            this.world = world;
            this.looks = looks;
            MoonSounds.Prepare();
            koto = new Loop(host, MoonNoise.Koto); taiko = new Loop(host, MoonNoise.Taiko);
            night = new Loop(host, MoonNoise.Night); stream = new Loop(host, MoonNoise.Stream); fuse = new Loop(host, MoonNoise.Fuse);
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(host, false);
        }

        // ---------------------------------------------------------------- hearing

        /// <summary>How loud something is, and from which side, for whoever hears it best.</summary>
        float Hear(Vector3 at, float reach, out float pan, bool walls = true)
        {
            float best = 0f;
            pan = 0f;
            for (int i = 0; i < earCount; i++)
            {
                Vector3 to = at - ears[i].At;
                float d = to.magnitude, v = 1f / (1f + d * d / (reach * reach)) - 0.03f;
                if (v <= best) continue;
                if (walls && d > 1.5f && !world.Clear(ears[i].At, at + Vector3.up * 0.3f, Through.Paper)) v *= 0.6f;
                if (v <= best) continue;
                best = v;
                float side = d < 0.5f ? 0f : Mathf.Sin(Mathf.DeltaAngle(ears[i].Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad) * 0.85f * Mathf.Clamp01(d / 2f);
                pan = Mathf.Clamp(side * (ears[i].Side != 0f ? 0.5f : 1f) + ears[i].Side, -1f, 1f);
            }
            return best;
        }

        void Shot(MoonNoise n, float volume, float pan = 0f, float pitch = 1f, float vary = 0.05f)
        {
            var clip = MoonSounds.Get(n);
            if (clip == null || volume < 0.008f) return;
            var s = shots[nextShot++ % shots.Length];
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * Sfx.Volume;
            s.pitch = pitch * (1f + Random.Range(-vary, vary));
            s.panStereo = pan;
            s.Play();
        }

        void At(MoonNoise n, Vector3 at, float volume, float reach = 7f, float pitch = 1f) { float v = volume * Hear(at, reach, out float pan); Shot(n, v, pan, pitch); }

        /// <summary>One of several that are the same thing.</summary>
        MoonNoise Any(MoonNoise first, int count) => first + turn++ % count;

        /// <summary>Something only one of them hears: straight to their own ears.</summary>
        void Own(int who, MoonNoise n, float volume, float pitch = 1f)
        {
            for (int i = 0; i < earCount; i++) if (ears[i].Who == who) Shot(n, volume, ears[i].Side, pitch, 0.03f);
        }

        /// <summary>Whoever sits here picks something.</summary>
        public void Card(float pitch = 1f) => Shot(MoonNoise.Card, 0.6f, 0f, pitch, 0.02f);

        void Listen(MoonState s)
        {
            earCount = 0;
            bool shared = GameManager.ViewportFor(0).HasValue && GameManager.ViewportFor(1).HasValue;
            for (int p = 0; p < 2; p++)
                if (GameManager.ViewportFor(p).HasValue)
                    ears[earCount++] = new Ear { Who = p, At = s.Ninjas[p].Pos + Vector3.up * 1.5f, Yaw = s.Ninjas[p].Yaw, Side = shared ? (p == 0 ? -0.4f : 0.4f) : 0f };
        }

        // ---------------------------------------------------------------- things that happen

        MoonNoise Foot(int stuff)
        {
            switch ((Stuff)stuff)
            {
                case Stuff.Wood: case Stuff.Paper: return Any(MoonNoise.Wood1, 3);
                case Stuff.Tile: return Any(MoonNoise.Tile1, 3);
                case Stuff.Stone: case Stuff.Plaster: return Any(MoonNoise.Stone1, 2);
                case Stuff.Straw: case Stuff.Snow: return Any(MoonNoise.Straw1, 2);
                case Stuff.Water: return Any(MoonNoise.Wade1, 2);
                default: return Any(MoonNoise.Earth1, 3);
            }
        }

        public void React(MoonState s, Cue c)
        {
            Listen(s);
            var w = c.Who >= 0 ? s.Ninjas[c.Who].Kit.Weapon : Weapon.Katana;
            var foe = c.Who >= 0 ? s.Ninjas[1 - c.Who].Kit.Weapon : Weapon.Katana;
            bool wood = w == Weapon.Bo || foe == Weapon.Bo;
            switch (c.Kind)
            {
                // Somebody else's feet are what there is to listen for: they carry further than one's own seem to.
                case CueKind.Step: At(Foot(c.Index), c.At, 0.1f + 0.62f * c.Size, 5f + 8f * c.Size, 0.95f + 0.1f * c.Size); break;
                case CueKind.Jump: At(MoonNoise.Leap, c.At, 0.4f, 7f, c.Size > 0f ? 1.25f : 1f); if (c.Size > 0f) At(MoonNoise.Cloth, c.At, 0.45f, 7f, 1.15f); break;
                case CueKind.Land: At(MoonNoise.Land, c.At, Mathf.Clamp(c.Size * 0.06f, 0.12f, 0.9f), 9f); break;
                case CueKind.Splash: At(MoonNoise.Splash, c.At, 0.8f, 11f); break;
                case CueKind.Dash: At(MoonNoise.Dash, c.At, 0.45f, 8f); break;
                case CueKind.Slide: At(MoonNoise.Slide, c.At, 0.55f, 8f); break;
                case CueKind.Roll: At(MoonNoise.Cloth, c.At, 0.6f); break;
                case CueKind.Vault: At(MoonNoise.Cloth, c.At, 0.5f); At(MoonNoise.Grab, c.At, 0.35f); break;
                case CueKind.Grab: At(MoonNoise.Grab, c.At, 0.5f); break;
                case CueKind.Kick: At(MoonNoise.Kick, c.At, 0.6f, 9f); break;
                case CueKind.Perch: At(MoonNoise.Grab, c.At, 0.25f, 5f, 1.3f); break;
                case CueKind.Swing: At(w == Weapon.Bo ? Any(MoonNoise.Staff1, 2) : Any(MoonNoise.Blade1, 3), c.At, w == Weapon.Sai ? 0.4f : 0.6f, 8f, w == Weapon.Sai ? 1.3f : 1f); break;
                case CueKind.HeavySwing:
                    if (w == Weapon.Bo) At(MoonNoise.StaffSpin, c.At, 0.85f, 9f); else At(MoonNoise.BladeBig, c.At, 0.75f, 9f, w == Weapon.Sai ? 1.2f : 1f);
                    At(Any(MoonNoise.Grunt1, 2), c.At, 0.4f);
                    break;
                case CueKind.Hit: case CueKind.HeavyHit:
                {
                    bool big = c.Kind == CueKind.HeavyHit;
                    At(foe == Weapon.Bo ? Any(MoonNoise.Thud1, 2) : big ? MoonNoise.CutBig : Any(MoonNoise.Cut1, 2), c.At, big ? 1f : 0.8f, 12f, big && foe == Weapon.Bo ? 0.8f : 1f);
                    At(Any(MoonNoise.Grunt1, 2), c.At, big ? 0.6f : 0.35f);
                    if (big) duck = Mathf.Max(duck, 0.5f);
                    break;
                }
                case CueKind.Block: At(wood ? Any(MoonNoise.Knock1, 2) : Any(MoonNoise.Steel1, 2), c.At, 0.5f + 0.4f * c.Size, 13f); break;
                case CueKind.Parry: At(MoonNoise.Parry, c.At, 1f, 18f); if (wood) At(MoonNoise.Knock1, c.At, 0.8f, 13f); duck = 0.9f; break;
                case CueKind.Clash: At(wood ? Any(MoonNoise.Knock1, 2) : Any(MoonNoise.Steel1, 2), c.At, 1f, 16f, 1.12f); At(MoonNoise.Parry, c.At, 0.3f + 0.35f * c.Size, 16f, 0.86f); duck = Mathf.Max(duck, 0.6f); break;
                case CueKind.Dodge: At(MoonNoise.Cloth, c.At, 0.7f); At(MoonNoise.Dash, c.At, 0.4f, 8f, 1.2f); break;
                case CueKind.Feint: At(MoonNoise.Cloth, c.At, 0.45f, 6f, 1.25f); break;
                case CueKind.Break: At(MoonNoise.Broken, c.At, 1f, 16f); duck = 0.7f; break;
                case CueKind.Freed: At(MoonNoise.Cloth, c.At, 0.8f); At(Any(MoonNoise.Grunt1, 2), c.At, 0.6f, 10f, 1.2f); break;
                case CueKind.Catch: At(MoonNoise.Catch, c.At, 1f, 14f); duck = 0.7f; break;
                case CueKind.Raise: At(w == Weapon.Bo ? MoonNoise.Cloth : MoonNoise.Draw, c.At, 0.3f, 5f); break;
                case CueKind.Throw: At(MoonNoise.Throw, c.At, 0.6f, 9f); break;
                case CueKind.KunaiHit: At(MoonNoise.CutBig, c.At, 0.9f, 12f, 1.25f); At(Any(MoonNoise.Grunt1, 2), c.At, 0.5f); break;
                case CueKind.KunaiStuck: At(MoonNoise.Stuck, c.At, 0.35f + 0.4f * c.Size, 10f, c.Size > 0f ? 1f : 1.7f); break;
                case CueKind.Deflect: At(MoonNoise.Steel2, c.At, 0.9f, 15f, 1.2f); break;
                case CueKind.Dart: Own(c.Who, MoonNoise.Puff, 0.45f); break; // that's what it is good for
                case CueKind.DartHit: At(MoonNoise.Cut2, c.At, 0.5f, 6f, 1.6f); break;
                case CueKind.Spikes: At(MoonNoise.Jingle, c.At, 0.4f, 6f); break;
                case CueKind.SpikesDown: At(MoonNoise.Scatter, c.At, 0.5f, 8f); break;
                case CueKind.SpikeStep: At(MoonNoise.Cut2, c.At, 0.7f, 10f, 1.3f); At(MoonNoise.Gasp, c.At, 0.6f, 10f, 1.1f); break;
                case CueKind.Fuse: At(MoonNoise.Throw, c.At, 0.35f, 6f, 0.7f); break;
                case CueKind.Bang: At(Any(MoonNoise.Bang1, 2), c.At, 0.95f, 20f, 0.9f + 0.05f * (c.Size % 5f)); break;
                case CueKind.HookOut: At(MoonNoise.Hook, c.At, 0.7f, 11f); break;
                case CueKind.Double: At(MoonNoise.Cloth, c.At, 0.4f, 5f); break;
                case CueKind.DoublePop: At(MoonNoise.Poof, c.At, 0.9f, 14f); break;
                case CueKind.Empty: Own(c.Who, MoonNoise.Tick, 0.5f); break;
                case CueKind.Blink: At(MoonNoise.Blink, c.At, 0.7f, 10f); break;
                case CueKind.BlinkIn: At(MoonNoise.BlinkIn, c.At, 0.75f, 10f); break;
                case CueKind.Smoke: At(MoonNoise.Smoke, c.At, 0.9f, 13f); break;
                case CueKind.ShadowIn: At(MoonNoise.ShadowIn, c.At, 0.7f, 9f); break;
                case CueKind.ShadowOut: At(MoonNoise.ShadowOut, c.At, 0.7f, 9f); break;
                case CueKind.LampOn: At(MoonNoise.LampOn, c.At, 0.6f, 7f); break;
                case CueKind.LampOff: At(MoonNoise.LampOff, c.At, 0.6f, 7f); break;
                case CueKind.Door: At(MoonNoise.Door, c.At, 0.7f, 11f, c.Size > 0f ? 1f : 0.93f); break;
                case CueKind.Rip: At(MoonNoise.Rip, c.At, 0.6f, 9f); break;
                case CueKind.Burst: At(MoonNoise.Burst, c.At, 1f, 16f); break;
                case CueKind.Kill: At(MoonNoise.Kill, c.At, 1f, 16f); duck = 1f; break;
                case CueKind.Die: At(MoonNoise.Gasp, c.At, 0.8f, 14f, 0.85f); Shot(MoonNoise.Gong, 0.7f, 0f, 1f, 0f); duck = 1f; break;
                case CueKind.Count: Shot(MoonNoise.Clap, 0.6f, 0f, 1f, 0f); break;
                case CueKind.Begin: Shot(MoonNoise.Drum, 0.9f, 0f, 1f, 0f); Shot(MoonNoise.Clap, 0.7f, 0f, 1.2f, 0f); break;
                case CueKind.Noticed:
                    Shot(MoonNoise.Drum, 0.9f, 0f, 1.2f, 0f);
                    if (c.Index == 0) Own(1 - c.Who, MoonNoise.Gasp, 0.5f, 1.15f);
                    break;
                case CueKind.Lost: Shot(MoonNoise.Clap, 0.5f, 0f, 0.8f, 0f); break;
                case CueKind.Ambush: At(MoonNoise.Kill, c.At, 0.7f, 14f, 1.15f); duck = 1f; break;
                case CueKind.Marked: Shot(MoonNoise.Bell, 0.85f, 0f, 1f, 0f); break;
            }
        }

        // ---------------------------------------------------------------- what goes on all the time

        public void Update(MoonState s, float dt)
        {
            MoonSounds.Collect();
            if (Controls.MusicPressed() && s.Stage != Stage.Pick) Sfx.MusicOff = !Sfx.MusicOff;
            Listen(s);
            bool picking = s.Stage == Stage.Pick;
            bool indoors = earCount > 0 && world.RoomAt(ears[0].At) >= 0;
            night.Set((indoors ? 0.12f : 0.26f) * Master * (picking ? 0.6f : 1f));
            float near = 0f, side = 0f;
            if (looks.Loud > 0f && looks.Heard == null) near = indoors ? 0.6f : 1f;
            for (int i = 0; i < earCount && looks.Heard is Vector3 where; i++)
            {
                where.x = ears[i].At.x;
                float v = Hear(where, looks.Carries, out float pan);
                if (v > near) { near = v; side = pan; }
                v = Hear(new Vector3(looks.Falls, where.y + 1f, where.z), looks.Carries, out pan);
                if (v > near) { near = v; side = pan; }
            }
            stream.Set(near * looks.Loud * 0.3f * Master * (picking ? 0.4f : 1f), side * 0.6f);
            float burns = 0f, from = 0f;
            foreach (var t in s.Things)
                if (t.On && t.Kind == ThingKind.Cracker && t.Age < Rules.FuseTime + Rules.BangFor * 0.8f) { float v = Hear(t.Pos, 6f, out float pan); if (v > burns) { burns = v; from = pan; } }
            fuse.Set(burns * 0.4f * Master, from);

            for (int p = 0; p < 2; p++)
            {
                // One's own heart, when there isn't much left
                var f = s.Ninjas[p];
                if (s.Stage != Stage.Fight || !f.Alive || f.Health > 30f) { heart[p] = 0f; continue; }
                if ((heart[p] -= dt) <= 0f && dt > 0f) { heart[p] = Mathf.Lerp(0.62f, 1f, f.Health / 30f); Own(p, MoonNoise.Heart, 0.6f); }
            }
            Music(s, dt);
        }

        /// <summary>Both layers run together. While they hunt it's strings; once one has noticed the other, drums.</summary>
        void Music(MoonState s, float dt)
        {
            if (!musicOn && koto.Ready && taiko.Ready)
            {
                musicOn = true;
                double when = AudioSettings.dspTime + 0.15;
                koto.StartAt(when); taiko.StartAt(when);
            }
            if (!musicOn) return;
            float want = s.Stage != Stage.Fight ? 0f : s.Combat ? 1f : s.Marked ? 0.6f : 0f;
            hot = Mathf.MoveTowards(hot, want, dt * (want > hot ? 1.1f : 0.25f));
            duck = Mathf.MoveTowards(duck, 0f, dt * 0.7f);
            float v = 0.3f * (1f - 0.7f * duck) * (s.Stage == Stage.End ? 0.6f : 1f) * Sfx.MusicVolume * (Time.timeScale > 0f ? 1f : MusicPaused);
            koto.Volume(v * (1f - 0.7f * hot));
            taiko.Volume(v * 1.05f * hot);
        }
    }
}
