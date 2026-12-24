using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace MenuArt
{
    /// <summary>One layer of a finished picture, ready to draw. area = where it goes, in canvas units from the middle.</summary>
    public sealed class Print
    {
        public Texture2D Texture;
        public Rect Area;
    }

    /// <summary>A scene and its picture, once there is one.</summary>
    public sealed class Exhibit
    {
        internal readonly Func<Scene> Make;
        /// <summary>Null until the first version is done.</summary>
        public Print[] Layers { get; internal set; }
        /// <summary>Spots that the scene marked, on the canvas.</summary>
        public Vector2[] Marks { get; internal set; }
        /// <summary>When it first appeared.</summary>
        public float Since { get; internal set; }

        public Exhibit(Func<Scene> make) { Make = make; }
    }

    /// <summary>A finished picture that is not a texture yet.</summary>
    sealed class Proof
    {
        public readonly Exhibit Of;
        public readonly List<Picture> Layers;
        public readonly Vector2[] Marks;

        public Proof(Exhibit of, int size)
        {
            Of = of;
            try
            {
                var scene = of.Make();
                Layers = scene.Render(size);
                Marks = scene.Marks();
            }
            catch (Exception e) { Debug.LogException(e); }
        }
    }

    /// <summary>
    /// Makes the menu's pictures in the background when the game starts: first small ones, which takes a moment, then sharp
    /// ones to replace them. They are kept from then on.
    /// </summary>
    public static class Gallery
    {
        const int Small = 96;

        static readonly List<Exhibit> exhibits = new List<Exhibit>();
        static readonly Queue<Proof> made = new Queue<Proof>();
        static int next, left, size;
        static bool threads;

        public static void Open(IEnumerable<Exhibit> all)
        {
            exhibits.AddRange(all);
            // A tile's picture is about a quarter of the screen's height. A bit more than that, for smooth edges.
            size = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.36f / 32f) * 32, 288, 576);
            left = exhibits.Count * 2;
            threads = Application.platform != RuntimePlatform.WebGLPlayer; // that has none
            if (!threads) { left = exhibits.Count; return; }
            int count = Mathf.Clamp(SystemInfo.processorCount - 2, 1, 6);
            for (int i = 0; i < count; i++) new Thread(Work) { IsBackground = true, Name = "Menu pictures", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
        }

        static void Work()
        {
            while (true)
            {
                int n = Interlocked.Increment(ref next) - 1;
                if (n >= exhibits.Count * 2) return;
                var proof = new Proof(exhibits[n % exhibits.Count], n < exhibits.Count ? Small : size);
                lock (made) made.Enqueue(proof);
            }
        }

        /// <summary>Hangs one finished picture, which only the main thread may do. Call every frame.</summary>
        public static void Collect()
        {
            if (left == 0) return;
            Proof one;
            if (!threads) one = new Proof(exhibits[exhibits.Count - left], Small * 2);
            else
                lock (made)
                {
                    if (made.Count == 0) return;
                    one = made.Dequeue();
                }
            left--;
            if (one.Layers == null) return;

            var old = one.Of.Layers;
            // Two threads can finish the small and the sharp one in the wrong order.
            if (old != null && old[0].Texture.width > one.Layers[0].width) return;
            var layers = new Print[one.Layers.Count];
            for (int i = 0; i < layers.Length; i++)
            {
                var p = one.Layers[i];
                var t = new Texture2D(p.width, p.height, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, mipMapBias = -0.4f };
                t.SetPixels32(p.pixels);
                t.Apply(true, true);
                t.hideFlags = HideFlags.DontUnloadUnusedAsset; // outlives the scene it was made in
                layers[i] = new Print { Texture = t, Area = p.area };
            }
            if (old == null) one.Of.Since = Time.unscaledTime;
            else foreach (var print in old) UnityEngine.Object.Destroy(print.Texture);
            one.Of.Layers = layers;
            one.Of.Marks = one.Marks;
        }
    }
}
