using System.Collections.Generic;
using UnityEngine;

namespace Fighting
{
    /// <summary>
    /// One player's buttons, handed to the fight as one mask per simulated frame. Every change is played in order,
    /// so quick taps count whatever the frame rate.
    /// </summary>
    public class InputQueue
    {
        readonly Queue<int> waiting = new Queue<int>();
        readonly List<int> seen = new List<int>();
        int last;

        public int Now { get; private set; }
        public bool Waiting => waiting.Count > 0;

        /// <summary>Call once per rendered frame.</summary>
        public void Read(int player)
        {
            Controls.Fight(player, seen);
            foreach (int mask in seen) if (mask != last) waiting.Enqueue(last = mask);
            if (waiting.Count > 8) { waiting.Clear(); waiting.Enqueue(last); } // piled up while paused
        }

        /// <summary>Call once per simulated frame.</summary>
        public int Take() { if (waiting.Count > 0) Now = waiting.Dequeue(); return Now; }

        /// <summary>Forget the past: buttons already down don't count as presses.</summary>
        public void Reset(int player)
        {
            Controls.Fight(player, seen);
            waiting.Clear();
            Now = last = seen[seen.Count - 1];
        }
    }

    /// <summary>
    /// What the fight is seen and heard through: one mesh with its own camera, and the sounds. It stands apart from
    /// the scenario's transform, so the Mirror leaves it alone: online, each machine has its own.
    /// </summary>
    public class Stage
    {
        public const float H = View.H;

        /// <summary>The picture's width (H is its height), pixels per unit, and where its corner is on screen.</summary>
        public float W { get; private set; } = 960;
        public float Scale { get; private set; } = 1;
        public float OffX { get; private set; }
        public float OffY { get; private set; }

        readonly Shapes g = new Shapes();
        readonly View view = new View();
        readonly Material material = new Material(Resources.Load<Shader>("VertexColor"));
        readonly GameObject root = new GameObject("Fight Stage");
        readonly Camera cam;
        readonly Sfx sfx;

        public Stage()
        {
            root.AddComponent<MeshFilter>().sharedMesh = g.Mesh;
            root.AddComponent<MeshRenderer>().sharedMaterial = material;
            var source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            sfx = new Sfx(source);

            // No PostFx: bloom would wash out the flat, bright colours.
            cam = new GameObject("Camera").AddComponent<Camera>();
            cam.transform.SetParent(root.transform, false);
            cam.transform.localPosition = new Vector3(0, 0, -10);
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Ink.Dark;
        }

        public void Dispose()
        {
            root.SetActive(false); // gone this frame, even if destroying it takes until the next
            Object.Destroy(root);
            Object.Destroy(material);
            Object.Destroy(g.Mesh);
        }

        // ---------------------------------------------------------------- one simulated frame

        public void Reset() => view.Reset();
        public void Tick(Sim sim)
        {
            foreach (var e in sim.Events) sfx.Play(e);
            view.Tick(sim, sim.Events);
        }
        /// <summary>Call instead of Tick when the fight stood still for a frame.</summary>
        public void Hold() => view.Hold();

        // ---------------------------------------------------------------- drawing

        void Begin()
        {
            W = Mathf.Clamp(H * Screen.width / Mathf.Max(1, Screen.height), 900, 1200);
            Scale = Mathf.Min(Screen.width / W, Screen.height / H);
            OffX = (Screen.width - W * Scale) / 2;
            OffY = (Screen.height - H * Scale) / 2;
            cam.orthographicSize = Screen.height / Scale / 2;
            g.Begin(W, H, 1 / Scale);
        }

        void End()
        {
            // cover anything that spilled outside the frame
            const float far = 3000;
            g.Rect(-far, -far, far, 2 * far, Ink.Dark); g.Rect(W, -far, far, 2 * far, Ink.Dark);
            g.Rect(-far, -far, 2 * far, far, Ink.Dark); g.Rect(-far, H, 2 * far, far, Ink.Dark);
            g.End();
        }

        /// <summary>An empty set, behind the intro card.</summary>
        public void DrawEmpty()
        {
            Begin();
            g.Rect(0, 0, W, H, Ink.Sun);
            End();
        }

        public const float ChipY = 414, ChipW = 90, ChipH = 34;
        public float SideX(int player) => W * (player == 0 ? 0.26f : 0.74f);
        public float ChipX(int player, int fighter) => SideX(player) - 142 + fighter * 97;

        /// <summary>Choosing fighters. SquareUp writes the text on top.</summary>
        public void DrawPick(int[] pick, bool[] locked)
        {
            Begin();
            g.Rect(0, 0, W, H, Ink.Sun);
            for (int p = 0; p < 2; p++)
            {
                View.Portrait(g, Roster.All[pick[p]], p, SideX(p), 340, 1, Time.unscaledTime * 60);
                for (int n = 0; n < Roster.All.Length; n++)
                {
                    if (n == pick[p] && locked[p]) g.RoundRect(ChipX(p, n) - 4, ChipY - 4, ChipW + 8, ChipH + 8, 9, Ink.Dark);
                    g.RoundRect(ChipX(p, n), ChipY, ChipW, ChipH, 6, n == pick[p] ? Ink.Main[p] : Ink.Paper);
                }
            }
            End();
        }

        /// <param name="blend">How far to draw between the last two frames, 1 being the latest.</param>
        public void DrawFight(Sim sim, float blend)
        {
            Begin();
            view.Draw(g, sim, W, false, blend);
            // The bars end 340 of the arena's units from the middle, clear of its scoreboard. In a squarer window the picture begins below that.
            bool below = OffY + 12 * Scale > 90 * UI.Scale;
            float w = W / 2 - 16 - (below ? 137 : 340 * UI.Scale / Scale);
            for (int i = 0; i < 2; i++)
            {
                var p = sim.P[i];
                float x0 = i == 1 ? W - 16 - w : 16, hp = (float)p.Hp / p.Char.Hp;
                void Seg(float f, float h, Color32 c) => g.Rect(i == 1 ? x0 : x0 + w * (1 - f), 16, w * f, h, c); // drains toward the centre
                g.Rect(x0 - 4, 12, w + 8, 28, Ink.Dark);
                Seg(1, 20, Ink.Plum); Seg(view.Lag[i], 20, Ink.White); Seg(hp, 20, Ink.Main[i]); Seg(hp, 5, Ink.Light[i]);
                for (int n = 0; n < Sim.MaxCounters; n++) // counters
                {
                    float full = Mathf.Clamp01(p.Meter / (float)Sim.Stock - n), cx = i == 0 ? 16 + n * 48 : W - 58 - n * 48;
                    g.Rect(cx - 2, 67, 46, 13, Ink.Dark); g.Rect(cx, 69, 42, 9, Ink.Plum);
                    g.Rect(i == 0 ? cx : cx + 42 * (1 - full), 69, 42 * full, 9, full >= 1 ? Ink.ParryBox : Ink.Light[i]);
                }
            }
            End();
        }
    }
}
