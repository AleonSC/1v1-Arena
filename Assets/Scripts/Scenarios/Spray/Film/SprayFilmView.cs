using System.Threading.Tasks;
using UnityEngine;

namespace SprayFilming
{
    /// <summary>
    /// Puts Spray Rush's intro (SprayFilm) on screen before the round, with its sound. It has a town of its own, over the round's but on a
    /// layer that only its camera sees. All of it hangs on a thing of its own, not under the scenario, so nothing of it is sent online:
    /// each machine films for itself.
    /// </summary>
    public sealed class SprayFilmView
    {
        const float Loud = 0.85f;

        static Task<Reel> cutting;
        static Task<SprayFilmSound> mixing;
        static readonly AudioClip[] clips = new AudioClip[2];

        readonly SprayFilm film = new SprayFilm();
        GameObject set; // everything the film brought along. None until the reel is ready
        Stage stage;
        AudioSource[] sound;
        float last = -1f, stopped;

        /// <summary>Call while the briefing is up: it takes a few seconds to make, away from the main thread.</summary>
        public static void Prepare()
        {
            cutting ??= Made(() => new Reel());
            if (mixing == null && (clips[0] == null || clips[1] == null)) mixing = Made(SprayFilmSound.Make);
        }

        static Task<T> Made<T>(System.Func<T> how) => Application.platform == RuntimePlatform.WebGLPlayer ? Task.FromResult(how()) : Task.Run(how); // that has no threads

        /// <summary>Can go up while the briefing is on: nothing shows until Show.</summary>
        public void Build()
        {
            if (set != null || !Ready(cutting)) return;
            set = new GameObject("Spray Rush film");
            stage = new Stage(set.transform, cutting.Result);
            set.SetActive(false);
        }

        static bool Ready(Task made)
        {
            if (made == null || !made.IsCompleted) return false;
            if (!made.IsFaulted) return true;
            if (!told) Debug.LogException(made.Exception);
            told = true;
            return false;
        }
        static bool told;

        /// <summary>The picture and the sound `at` seconds into the film. Call every frame.</summary>
        public void Show(float at)
        {
            PlayerView.Shut = true;
            Build();
            if (set == null) return; // Draw keeps it dark
            set.SetActive(true);
            film.Show(stage, cutting.Result, at);
            Hear(at);
            last = at;
        }

        /// <summary>From OnGUI, in UI's coordinates: how it goes dark at the end, and what there is until the film is ready.</summary>
        public void Draw(float at)
        {
            if (Event.current.type != EventType.Repaint) return;
            float dark = set == null ? 1f : SprayFilm.Dark(at);
            if (dark > 0f) UI.Fill(new Rect(0f, 0f, UI.W, UI.H), new Color(0f, 0f, 0f, dark));
        }

        /// <summary>Keeps the sound in step with the picture, and stops it while that stands still.</summary>
        void Hear(float at)
        {
            if (sound == null)
            {
                if (clips[0] == null || clips[1] == null)
                {
                    if (!Ready(mixing)) return;
                    for (int i = 0; i < 2; i++)
                    {
                        var data = i == 0 ? mixing.Result.Music : mixing.Result.Sounds;
                        clips[i] = AudioClip.Create("Spray Rush film " + i, data.Length / 2, 2, SprayFilmSound.Rate, false);
                        clips[i].SetData(data, 0);
                        clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset;
                    }
                    mixing = null; // the clips have it now
                }
                sound = new AudioSource[2];
                for (int i = 0; i < 2; i++)
                {
                    var s = sound[i] = set.AddComponent<AudioSource>();
                    s.playOnAwake = false;
                    s.spatialBlend = 0f;
                    s.clip = clips[i];
                }
            }
            stopped = at > last + 1e-4f ? 0f : stopped + Time.unscaledDeltaTime;
            bool still = Time.timeScale <= 0f || stopped > 0.15f;
            for (int i = 0; i < 2; i++)
            {
                var s = sound[i];
                s.volume = Loud * (i == 0 ? Sfx.MusicVolume : Sfx.Volume);
                if (still || at >= s.clip.length - 0.05f) { if (s.isPlaying) s.Pause(); }
                else if (!s.isPlaying) { s.time = at; s.Play(); }
                else if (Mathf.Abs(s.time - at) > 0.2f) s.time = at;
            }
        }

        /// <summary>It's over, or was skipped, or the round is gone.</summary>
        public void Close()
        {
            PlayerView.Shut = false;
            if (sound != null)
                foreach (var s in sound)
                    if (s != null) s.Stop();
            stage?.Drop();
            stage = null;
            if (set != null) Object.Destroy(set);
        }
    }
}
