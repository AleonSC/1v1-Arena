using System;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ZombieFilming
{
    /// <summary>
    /// Puts Zombie Survival's intro on screen before the round, with its sound. All of it hangs on a thing of its own, not under the scenario,
    /// so nothing of it is sent online: each machine films for itself, and both see the same.
    /// </summary>
    public sealed class ZombieFilmView
    {
        public const float Seconds = Film.End;
        const int Seed = 3; // which street. Another one is another street
        const float Loud = 0.9f;

        static Task<Film> thinking;
        static Task<Title> writing;
        static Task<float[]> mixing;
        static AudioClip clip;
        static bool told;

        GameObject set;
        FilmEye eye;
        AudioSource sound;
        float last = -1f, stopped;

        /// <summary>Call while the briefing is up: it takes a few seconds to make, most of it away from the main thread.</summary>
        public static void Prepare()
        {
            if (thinking == null) { Make.Shade(UI.Alpha(Color.white, 1f), 1f); thinking = Made(() => new Film(Seed).Rehearsed()); } // the game's colours have to be there before another thread asks for one
            writing ??= Made(() => new Title());
            if (clip == null) mixing ??= Made(ZombieFilmSound.Make);
            if (Ready(thinking)) Stage.Make(0.004f); // the meshes, a few in each frame
        }

        static Task<T> Made<T>(Func<T> how) => Application.platform == RuntimePlatform.WebGLPlayer ? Task.FromResult(how()) : Task.Run(how); // that has no threads

        static bool Ready(Task made)
        {
            if (made == null || !made.IsCompleted) return false;
            if (!made.IsFaulted) return true;
            if (!told) Debug.LogException(made.Exception);
            told = true;
            return false;
        }

        /// <summary>The picture and the sound `at` seconds into the film. Call every frame.</summary>
        public void Show(float at)
        {
            PlayerView.Shut = eye == null || eye.Works;
            Prepare();
            if (set == null && Ready(thinking) && Ready(writing) && Stage.Make(0.03f))
            {
                set = new GameObject("Zombie Survival film");
                eye = set.AddComponent<FilmEye>();
                eye.Load(thinking.Result, writing.Result);
            }
            if (set == null) return; // Draw keeps it dark
            eye.At = at;
            Hear(at);
            last = at;
        }

        /// <summary>From OnGUI: dark until the film is ready.</summary>
        public void Draw(float at)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (set == null) UI.Fill(new Rect(0f, 0f, UI.W, UI.H), Color.black);
        }

        /// <summary>Keeps the sound in step with the picture, and stops it while that stands still.</summary>
        void Hear(float at)
        {
            if (sound == null)
            {
                if (clip == null)
                {
                    if (!Ready(mixing)) return;
                    clip = AudioClip.Create("Zombie Survival film", mixing.Result.Length / 2, 2, ZombieFilmSound.Rate, false);
                    clip.SetData(mixing.Result, 0);
                    clip.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    mixing = null; // the clip has it now
                }
                sound = set.AddComponent<AudioSource>();
                sound.playOnAwake = false;
                sound.spatialBlend = 0f;
                sound.clip = clip;
            }
            stopped = at > last + 1e-4f ? 0f : stopped + Time.unscaledDeltaTime;
            sound.volume = Loud * Sfx.Volume;
            if (Time.timeScale <= 0f || stopped > 0.15f || at >= clip.length - 0.05f) { if (sound.isPlaying) sound.Pause(); }
            else if (!sound.isPlaying) { sound.time = at; sound.Play(); }
            else if (Mathf.Abs(sound.time - at) > 0.2f) sound.time = at;
        }

        /// <summary>It's over, or was skipped, or the round is gone.</summary>
        public void Close()
        {
            PlayerView.Shut = false;
            if (sound != null) sound.Stop();
            if (set != null) Object.Destroy(set);
            set = null;
        }
    }

    /// <summary>The camera that the film is seen through. It sees nothing of the scene: Painter draws all of it.</summary>
    sealed class FilmEye : MonoBehaviour
    {
        const float Shutter = 0.5f / 24f; // how long a frame of film is lit for. Whatever moves meanwhile is smeared
        const int Lines = 1080;           // on a bigger screen it's made this big and enlarged

        public float At;
        /// <summary>False on a machine that can't draw it: then there is only the sound, over the players' own pictures.</summary>
        public bool Works => painter == null || painter.Works;
        Film film;
        Painter painter;
        readonly Stage now = new Stage(), before = new Stage();
        // How big it can be, so that it still runs well on this machine.
        float share = 1f, took, was; int frames; bool settled;

        public void Load(Film f, Title title)
        {
            film = f;
            painter = new Painter(title);
            if (!painter.Works) return;
            var cam = gameObject.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = 0;
            cam.depth = 50;
            cam.allowHDR = cam.allowMSAA = false;
        }

        void OnDestroy() => painter?.Free();

        void Update()
        {
            if (settled || Time.timeScale <= 0f || Time.unscaledDeltaTime > 0.5f) return;
            took += Time.unscaledDeltaTime; frames++;
            if (took < 0.8f) return;
            float each = took / frames; took = 0f; frames = 0;
            if (was > 0f && each > was * 0.9f) { share = Mathf.Min(1f, share / 0.75f); settled = true; } // smaller didn't help: something else holds it up
            else if (each > 1f / 40f && share > 0.5f) { was = each; share *= 0.75f; }
            else was = 0f;
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (film == null) { Graphics.Blit(source, destination); return; }
            painter.Show(film, At, Shutter, now, before, source, destination, Mathf.RoundToInt(Mathf.Min(source.height, Lines) * share));
        }
    }
}
