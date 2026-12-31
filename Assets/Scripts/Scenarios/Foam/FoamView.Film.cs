using System.Threading.Tasks;
using Foam.Sim;
using UnityEngine;

namespace Foam
{
    /// <summary>
    /// Puts FoamFilm on screen before the first turn, in the yard that is already there: the two of them in their own clothes, the
    /// blaster, and the camera of whoever sits at this machine. Plays its sound (FoamFilmSound), and draws the title over it.
    /// </summary>
    public sealed partial class FoamView
    {
        /// <summary>The shots are framed for a screen this wide.</summary>
        const float Framed = 16f / 9f;
        const float Loud = 0.65f;

        static Task<FoamFilmSound> mixing;
        static readonly AudioClip[] filmClips = new AudioClip[2];
        AudioSource[] filmSound;
        FoamFilm film;
        Material soften;
        float filmLast = -1f, stopped;
        int filmEye = -1;

        /// <summary>Call while the briefing is up: the sound takes a moment to make.</summary>
        public static void PrepareFilm() => mixing ??= Task.Run(FoamFilmSound.Make);

        /// <summary>Instead of Draw: the picture and the sound `at` seconds into the film. player: whose camera shows it.</summary>
        public void Film(Game g, float at, int player, float dt)
        {
            if (film == null || film.Shooter != g.First) film = new FoamFilm(g.First); // the joiner may only just have heard who begins
            if (filmEye < 0)
            {
                ClearToys();
                Tidy();
                foreach (var d in darts) d.gameObject.SetActive(false);
                if (soften == null)
                {
                    var shader = Resources.Load<Shader>("Hush/HushBlur"); // made for Hush's film, and as good here
                    if (shader != null && shader.isSupported) soften = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                }
            }
            filmEye = player;
            film.At(at);
            audio.Silence();

            clock += dt;
            FoamLook.Set(clock, 1f);
            for (int i = 0; i < 2; i++) Kids[i].Film(film.Kids[i], clock + i);

            Kids[film.Shooter].Holding(out var held, out var turn);
            gun.SetPositionAndRotation(held, turn);
            for (int k = 0; k < loaded.Length; k++)
                foreach (var r in loaded[k]) r.enabled = k < film.Darts;
            drum.localRotation = Quaternion.Euler(0f, 0f, film.Drum);
            slide.localPosition = new Vector3(0f, 0f, -0.034f * film.Slid);
            trigger.localRotation = Quaternion.identity;

            var cam = eyes[player].Camera;
            float fov = film.Fov, aspect = cam.aspect;
            // A narrower screen sees more. A wider one sees no more of the first shot, or the two could be seen before they walk in
            if (aspect < Framed || film.Shot == "walk") fov = 2f * Mathf.Atan(Mathf.Tan(fov * Mathf.Deg2Rad * 0.5f) * Framed / aspect) * Mathf.Rad2Deg;
            bool soft = film.Soft > 0f && soften != null;
            if (soft) soften.SetVector("_Sharp", new Vector4(film.Sharp, film.Soft * cam.pixelHeight));
            eyes[player].Film(film.Eye, film.Target, film.Up, fov, soft ? soften : null);

            ink.Begin();
            Yard();
            ink.End();
            for (int i = 0; i < 2; i++) { own[i].Begin(); own[i].End(); through[i].Begin(); through[i].End(); }
            Hear(at);
        }

        /// <summary>It's over, or was never on.</summary>
        public void CutFilm()
        {
            if (filmEye < 0) return;
            eyes[filmEye].FilmDone();
            filmEye = -1;
            drumTurn = slid = 0f;
            if (filmSound != null) foreach (var s in filmSound) s.Stop();
        }

        /// <summary>Keeps the music and the sounds in step with the picture, and stops them while it stands still.</summary>
        void Hear(float at)
        {
            PrepareFilm();
            if (!mixing.IsCompleted || mixing.IsFaulted) return;
            if (filmSound == null)
            {
                filmSound = new AudioSource[2];
                for (int i = 0; i < 2; i++)
                {
                    var data = i == 0 ? mixing.Result.Music : mixing.Result.Sounds;
                    if (filmClips[i] == null)
                    {
                        filmClips[i] = AudioClip.Create("Sold Separately film " + i, data.Length, 1, FoamFilmSound.Rate, false);
                        filmClips[i].SetData(data, 0);
                        filmClips[i].hideFlags = HideFlags.DontUnloadUnusedAsset;
                    }
                    var s = filmSound[i] = root.gameObject.AddComponent<AudioSource>();
                    s.playOnAwake = false; s.spatialBlend = 0f; s.clip = filmClips[i];
                }
            }
            stopped = at > filmLast + 1e-4f ? 0f : stopped + Time.unscaledDeltaTime;
            filmLast = at;
            bool still = Time.timeScale <= 0f || stopped > 0.15f;
            for (int i = 0; i < 2; i++)
            {
                var s = filmSound[i];
                s.volume = Loud * (i == 0 ? Sfx.MusicVolume : Sfx.Volume);
                if (still || at >= s.clip.length - 0.05f) { if (s.isPlaying) s.Pause(); }
                else if (!s.isPlaying) { s.time = at; s.Play(); }
                else if (Mathf.Abs(s.time - at) > 0.2f) s.time = at;
            }
        }

        /// <summary>The title and the fades. From OnGUI, in UI's coordinates.</summary>
        public void DrawFilm(float at)
        {
            if (UnityEngine.Event.current.type != EventType.Repaint || at < 0f) return;
            float w = UI.W, h = UI.H, since = at - FoamFilm.Title;
            var all = new Rect(0f, 0f, w, h);
            if (since >= 0f)
            {
                UI.Fill(all, new Color(0f, 0f, 0f, 0.22f * Mathf.Min(1f, since / 0.3f)));
                FoamHud.Logo(w, h, since);
                if (since < 0.22f) UI.Fill(all, new Color(1f, 1f, 1f, 0.6f * (1f - since / 0.22f))); // the flash of the chord
            }
            float dark = 1f - Mathf.Min(Mathf.Clamp01(at / 0.4f), Mathf.Clamp01((FoamFilm.Seconds - at) / 0.5f));
            if (dark > 0f) UI.Fill(all, new Color(0f, 0f, 0f, dark));
        }
    }
}
