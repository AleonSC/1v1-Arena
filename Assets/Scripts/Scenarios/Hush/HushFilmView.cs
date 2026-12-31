using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hushed
{
    /// <summary>
    /// Puts HushFilm on screen before the round: in the station that is already there, with bodies of its own, through the camera of
    /// whoever sits at this machine. Plays its sound (HushFilmSound), and draws the bars and the title over it.
    /// </summary>
    public sealed class HushFilmView
    {
        /// <summary>How long it takes out of black at the start and into black at the end.</summary>
        const float In = 0.6f, Out = 0.8f;
        /// <summary>The shots are framed for a screen this wide, and cropped to a wider one still.</summary>
        const float Framed = 16f / 9f, Cinema = 2.39f;
        const float Loud = 0.75f;
        /// <summary>Seconds each picture takes: a passing train is smeared by as far as it gets in that. As in Tools/HushIntro/finish.py.</summary>
        const float Shutter = 0.01f;
        /// <summary>Bodies made in a frame while there is still time.</summary>
        const int AtOnce = 8;

        static readonly int cut = Shader.PropertyToID("_HushCut"), closer = Shader.PropertyToID("_HushCloser"), calm = Shader.PropertyToID("_HushCalm"), matte = Shader.PropertyToID("_HushMatte"),
            both = Shader.PropertyToID("_HushBoth"), keyAt = Shader.PropertyToID("_HushKeyAt"), key = Shader.PropertyToID("_HushKey"), sharp = Shader.PropertyToID("_Sharp"),
            smearBy = Shader.PropertyToID("_Smear"), eye = Shader.PropertyToID("_Eye"), forward = Shader.PropertyToID("_Ahead"), across = Shader.PropertyToID("_Right"), upward = Shader.PropertyToID("_Up"),
            trains = Shader.PropertyToID("_Trains"), above = Shader.PropertyToID("_Above");

        sealed class Body
        {
            public HushPerson Person;
            public HushModel Phone, Gun;
            /// <summary>Whose clothes it has on.</summary>
            public HushFilm.Actor As;
        }

        sealed class Wardrobe
        {
            public readonly List<Body> All = new List<Body>();
            public int Wanted, Used;
        }

        readonly Transform root;
        readonly HushStage stage;
        readonly HushFx fx;
        readonly Dictionary<string, Wardrobe> bodies = new Dictionary<string, Wardrobe>();
        readonly HushFilm film;
        readonly Material soften, smear;
        readonly AudioSource music, sounds;
        AudioClip musicClip, soundsClip;
        volatile HushFilmSound mixed;
        int warmed;
        float last = -1f, stopped;
        PostFx post;

        /// <summary>Whose scarf stands out in the picture being shown: 1 or 2.</summary>
        public int Whose { get; private set; } = 1;

        public HushFilmView(Transform parent, HushStage stage, HushFx fx)
        {
            this.stage = stage;
            this.fx = fx;
            root = new GameObject("Opening").transform;
            root.SetParent(parent, false);
            film = new HushFilm(name => Wear(name, 0).Person.Pose.Rest);
            var here = new Dictionary<string, int>();
            foreach (var place in film.People)
            {
                here.Clear();
                foreach (var a in place) here[a.Model] = here.TryGetValue(a.Model, out int n) ? n + 1 : 1;
                foreach (var pair in here) bodies[pair.Key].Wanted = Mathf.Max(bodies[pair.Key].Wanted, pair.Value);
            }
            soften = Effect("Hush/HushBlur");
            smear = Effect("Hush/HushSmear");
            music = Source(); sounds = Source();
            if (Application.platform == RuntimePlatform.WebGLPlayer) Mix(); // has no threads
            else new Thread(Mix) { IsBackground = true, Name = "Hush opening", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static Material Effect(string name)
        {
            var shader = Resources.Load<Shader>(name);
            return shader != null && shader.isSupported ? new Material(shader) { hideFlags = HideFlags.HideAndDontSave } : null;
        }

        void Mix()
        {
            try { mixed = HushFilmSound.Make(); }
            catch (Exception e) { Debug.LogException(e); }
        }

        AudioSource Source()
        {
            var s = root.gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.spatialBlend = 0f; s.dopplerLevel = 0f;
            return s;
        }

        // ---------------------------------------------------------------- bodies

        /// <summary>The nth body of that model, made if there isn't one yet.</summary>
        Body Wear(string model, int n)
        {
            if (!bodies.TryGetValue(model, out var w)) bodies[model] = w = new Wardrobe();
            while (w.All.Count <= n)
            {
                var b = new Body { Person = new HushPerson(model, root) };
                if (model == "Agent" || model == "Shadow")
                {
                    foreach (var r in b.Person.Model.Renderers) if (r is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = true;
                    b.Gun = b.Person.Give("Gun", HushPerson.Held.Gun);
                    b.Gun.Show(false);
                }
                b.Person.Model.Show(false);
                w.All.Add(b);
            }
            return w.All[n];
        }

        /// <summary>A little of what has to be made before it can be shown: call every frame until then.</summary>
        public void Prepare()
        {
            int made = 0;
            foreach (var pair in bodies)
            {
                var w = pair.Value;
                for (; w.All.Count < w.Wanted && made < AtOnce; made++) Wear(pair.Key, w.All.Count);
                if (made >= AtOnce) return;
            }
            if (made == 0 && warmed < HushFilm.Places) film.Warm(warmed++);
        }

        static Color Hex(string h) => new Color32(Convert.ToByte(h.Substring(0, 2), 16), Convert.ToByte(h.Substring(2, 2), 16), Convert.ToByte(h.Substring(4, 2), 16), 255);

        static void Dress(Body b, HushFilm.Actor a)
        {
            if (b.As == a) return;
            b.As = a;
            var c = a.Colours;
            b.Person.Model.Tint(Hex(c[0]), Hex(c[1]), Hex(c[2]), Hex(c[3]), a.Player > 0 ? Make.PlayerColors[a.Player - 1] : Hex(c[4]), 0f, a.Player);
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>The picture and the sound `at` seconds into it.</summary>
        public void Show(float at, Camera cam, PostFx through, float dt)
        {
            var f = film.At(at, dt);
            Whose = f.Whose;

            float aspect = cam.aspect, fov = f.Fov;
            if (aspect < Framed) fov = 2f * Mathf.Atan(Mathf.Tan(fov * Mathf.Deg2Rad * 0.5f) * Framed / aspect) * Mathf.Rad2Deg;
            var turn = Quaternion.LookRotation(f.To - f.Eye, f.Up);
            cam.transform.SetPositionAndRotation(f.Eye, turn);
            cam.fieldOfView = fov;
            cam.nearClipPlane = f.Near > 0f ? f.Near : 0.06f;

            People(f, turn, fov, aspect);
            stage.Film(f.TrainA, f.TrainB, at, f.Cut <= 0f);

            Shader.SetGlobalVector(cut, new Vector4(f.Cut, f.Lamps ? 0f : f.Cut));
            Shader.SetGlobalFloat(closer, f.Closer);
            Shader.SetGlobalFloat(calm, f.Calm);
            Shader.SetGlobalFloat(matte, f.Matte);
            Shader.SetGlobalFloat(both, f.Both ? 1f : 0f);
            Shader.SetGlobalVector(keyAt, f.KeyAt);
            Shader.SetGlobalVector(key, f.Key);

            post = through;
            post.Fringe = 0.04f;
            post.Occlusion = 0f;
            // No shot has both a soft background and a train going by.
            post.Before = f.Soft > 0f ? soften : f.TrainA.x != 0f ? smear : null;
            if (f.Soft > 0f && soften != null) soften.SetVector(sharp, new Vector4(f.Sharp, f.Soft * cam.pixelHeight));
            else if (f.TrainA.x != 0f && smear != null) Smear(f, turn, fov, aspect);

            Hear(at);
        }

        /// <summary>What HushSmear.shader needs to know about the frame: see there.</summary>
        void Smear(HushFilm.Frame f, Quaternion turn, float fov, float aspect)
        {
            float tall = Mathf.Tan(fov * Mathf.Deg2Rad * 0.5f), wide = tall * aspect;
            bool down = f.Cut > 0f; // the shots from above are the ones that cut the station open
            // How far off the side of a train that is in view.
            float off = down ? f.Eye.y - HushStage.CarRoof : Mathf.Abs(f.Eye.x) - (HushStage.Track + HushStage.CarSide);
            smear.SetFloat(smearBy, f.TrainSpeed * Shutter / (2f * off * wide));
            smear.SetVector(eye, f.Eye);
            smear.SetVector(forward, turn * Vector3.forward);
            smear.SetVector(across, turn * Vector3.right * wide);
            smear.SetVector(upward, turn * Vector3.up * tall);
            smear.SetVector(trains, new Vector4(f.TrainA.x * HushStage.Track, f.TrainA.y, f.TrainB.x != 0f ? f.TrainB.x * HushStage.Track : 1e4f, f.TrainB.y));
            smear.SetFloat(above, down ? 1f : 0f);
        }

        /// <summary>Puts bodies where the film has people, for whoever can be seen.</summary>
        void People(HushFilm.Frame f, Quaternion turn, float fov, float aspect)
        {
            foreach (var w in bodies.Values) w.Used = 0;
            Vector3 ahead = turn * Vector3.forward, right = turn * Vector3.right, up = turn * Vector3.up;
            float tall = Mathf.Tan(fov * Mathf.Deg2Rad * 0.5f), wide = tall * aspect;
            foreach (var a in film.People[f.Place])
            {
                var d = a.At + Vector3.up - f.Eye;
                float z = Vector3.Dot(d, ahead);
                if (z <= -1.2f || Mathf.Abs(Vector3.Dot(d, right)) >= z * wide + 1.4f || Mathf.Abs(Vector3.Dot(d, up)) >= z * tall + 2f) continue;
                var w = bodies[a.Model];
                var b = Wear(a.Model, w.Used++);
                Dress(b, a);
                b.Person.Model.Show(true);
                b.Person.Root.SetPositionAndRotation(a.At, Quaternion.Euler(0f, a.Yaw, 0f));
                b.Person.Apply(a.Pose);
                if (a.Mood == Sim.Mood.Phone && b.Phone == null) b.Phone = b.Person.Give("Phone", HushPerson.Held.Phone);
                b.Phone?.Show(a.Mood == Sim.Mood.Phone && !a.Armed);
                b.Gun?.Show(a.Armed);
                fx.Shadow(a.At, 0.44f, 0.65f);
            }
            foreach (var w in bodies.Values)
                for (int i = w.Used; i < w.All.Count; i++)
                {
                    var b = w.All[i];
                    b.Person.Model.Show(false); b.Phone?.Show(false); b.Gun?.Show(false);
                }
        }

        static AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length / 2, 2, HushFilmSound.Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Keeps both halves of the sound in step with the picture, and stops them while it stands still.</summary>
        void Hear(float at)
        {
            var mix = mixed;
            if (mix == null) return;
            if (musicClip == null) { music.clip = musicClip = Clip("Hush opening music", mix.Music); sounds.clip = soundsClip = Clip("Hush opening sounds", mix.Sounds); }
            stopped = at > last + 1e-4f ? 0f : stopped + Time.unscaledDeltaTime;
            last = at;
            music.volume = Loud * Sfx.MusicVolume;
            sounds.volume = Loud * Sfx.Volume;
            bool still = Time.timeScale <= 0f || stopped > 0.15f;
            Keep(music, at, still);
            Keep(sounds, at, still);
        }

        static void Keep(AudioSource s, float at, bool still)
        {
            if (still || at >= s.clip.length - 0.05f) { if (s.isPlaying) s.Pause(); return; }
            if (!s.isPlaying) { s.time = at; s.Play(); }
            else if (Mathf.Abs(s.time - at) > 0.2f) s.time = at;
        }

        // ---------------------------------------------------------------- over the picture

        /// <summary>Bars, fades and the title. From OnGUI, in UI's coordinates.</summary>
        public void Draw(float at)
        {
            if (Event.current.type != EventType.Repaint) return;
            float w = UI.W, h = UI.H, since = at - HushFilm.Title * HushFilm.Beat;
            if (since >= 0f) Title(w, h, since);
            float bar = Mathf.Max(0f, (h - w / Cinema) * 0.5f);
            UI.Fill(new Rect(0f, 0f, w, bar), Color.black);
            UI.Fill(new Rect(0f, h - bar, w, bar), Color.black);
            float dark = 1f - Mathf.Min(Mathf.Clamp01(at / In), Mathf.Clamp01((HushFilm.Seconds - at) / Out));
            if (dark > 0f) UI.Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, dark));
        }

        /// <summary>HUSH, landing on the blow.</summary>
        static void Title(float w, float h, float since)
        {
            const int size = 250;
            const string word = "HUSH";
            UI.Fill(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.42f * Mathf.Min(1f, since / 0.5f)));
            float k = Mathf.Min(1f, since / 0.18f), grow = (1.16f - 0.16f * Mathf.Sqrt(k)) * (1f + 0.012f * since), shown = Mathf.Min(1f, k * 1.4f);
            var before = GUI.matrix;
            var middle = new Vector3(w * 0.5f, h * 0.5f);
            GUI.matrix = before * Matrix4x4.Translate(middle) * Matrix4x4.Scale(new Vector3(grow, grow, 1f)) * Matrix4x4.Translate(-middle);
            float space = size * 0.16f, all = -space;
            foreach (char c in word) all += UI.MeasureHeavy(c.ToString(), size) + space;
            float x = (w - all) * 0.5f;
            foreach (char c in word)
            {
                string letter = c.ToString();
                float across = UI.MeasureHeavy(letter, size);
                var r = new Rect(x - 40f, h * 0.5f - size * 0.75f, across + 80f, size * 1.5f);
                // A warm halo: the letter again, faintly, all round itself.
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI / 8f, out_ = i % 2 == 0 ? 9f : 18f;
                    UI.Heavy(new Rect(r.x + Mathf.Cos(a) * out_, r.y + Mathf.Sin(a) * out_, r.width, r.height), letter, size, new Color(1f, 0.62f, 0.28f, 0.07f * shown));
                }
                UI.Heavy(r, letter, size, new Color(0.97f, 0.94f, 0.88f, shown));
                x += across + space;
            }
            GUI.matrix = before;
            float flash = Mathf.Max(0f, 1f - since / 0.22f) * 0.55f;
            if (flash > 0f) UI.Fill(new Rect(0f, 0f, w, h), new Color(1f, 1f, 1f, flash));
        }

        // ---------------------------------------------------------------- over

        /// <summary>Everything it changed goes back, and everything it made goes.</summary>
        public void Drop()
        {
            Shader.SetGlobalVector(cut, Vector4.zero);
            Shader.SetGlobalFloat(closer, 0f);
            Shader.SetGlobalFloat(calm, 0f);
            Shader.SetGlobalFloat(matte, 0f);
            Shader.SetGlobalFloat(both, 0f);
            Shader.SetGlobalVector(key, Vector4.zero);
            if (post != null) post.Before = null;
            stage.FilmDone();
            if (musicClip != null) Object.Destroy(musicClip);
            if (soundsClip != null) Object.Destroy(soundsClip);
            if (soften != null) Object.Destroy(soften);
            if (smear != null) Object.Destroy(smear);
            if (root != null) Object.Destroy(root.gameObject);
        }
    }
}
