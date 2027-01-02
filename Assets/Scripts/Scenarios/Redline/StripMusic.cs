using System.Collections.Generic;
using System.Threading.Tasks;
using Strip.Sim;
using UnityEngine;

namespace Strip
{
    /// <summary>
    /// The recordings of the songs (StripSongs.cs), as clips: the band and the player's part of a run in one of the places. They're made in the
    /// background while the run before is on, and thrown away once they aren't needed: five songs at five speeds would fill the memory.
    /// </summary>
    public static class StripMusic
    {
        public const int Rate = StripSongs.Rate;

        sealed class Recording { public Chart Chart; public Task<float[][]> Work; public AudioClip[] Clips; }
        static readonly List<Recording> all = new List<Recording>();

        /// <summary>The band (0) or the player's part (1), or null as long as it is still being recorded. Main thread only.</summary>
        public static AudioClip Get(Chart chart, int part)
        {
            var r = Prepare(chart);
            if (r.Clips != null) return r.Clips[part];
            if (!r.Work.IsCompleted) return null;
            float[][] song;
            if (r.Work.IsFaulted) { Debug.LogException(r.Work.Exception); song = new[] { new float[Rate], new float[Rate] }; }
            else song = r.Work.Result;
            r.Clips = new AudioClip[2];
            for (int i = 0; i < 2; i++)
            {
                var clip = r.Clips[i] = AudioClip.Create($"Strip song {chart.Song}.{chart.Run + 1}.{i}", song[i].Length, 1, Rate, false);
                clip.SetData(song[i], 0);
                clip.hideFlags = HideFlags.DontUnloadUnusedAsset; // outlives the scene it was made in
            }
            r.Work = null; // the clips have it now
            return r.Clips[part];
        }

        static Recording Find(Chart chart) { foreach (var r in all) if (r.Chart == chart) return r; return null; }

        /// <summary>Has a song recorded in the background. Call it before the run is on.</summary>
        public static void Record(Chart chart) => Prepare(chart);

        static Recording Prepare(Chart chart)
        {
            var r = Find(chart);
            if (r != null) return r;
            r = new Recording { Chart = chart, Work = Application.platform == RuntimePlatform.WebGLPlayer ? Task.FromResult(StripSongs.Make(chart)) : Task.Run(() => StripSongs.Make(chart)) }; // that one has no threads
            all.Add(r);
            return r;
        }

        /// <summary>Lets go of every song but these.</summary>
        public static void Only(Chart one, Chart other)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var r = all[i];
                if (r.Chart == one || r.Chart == other) continue;
                if (r.Clips != null) foreach (var clip in r.Clips) if (clip != null) UnityEngine.Object.Destroy(clip);
                all.RemoveAt(i);
            }
        }
    }
}
