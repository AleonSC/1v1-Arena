using System.Collections.Generic;
using Flesh.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Flesh
{
    /// <summary>What a label says, and where it belongs.</summary>
    public sealed class Note
    {
        public int Who = -1, Number; // a wound, or -1: something that happened at a spot
        public Vector2 At;
        public string[] Lines;
        public bool Bad;
        public float Age, Lasts;
        /// <summary>Where a wound's label is on the screen. The HUD finds out how wide it has to be.</summary>
        public Rect Box;
        public float Wide = 300f;
        public float Alpha => Mathf.Clamp01((Lasts - Age) * 3f);
    }

    /// <summary>Everything on screen, and what is heard. Knows nothing but the state it's given, so it works the same on both machines.</summary>
    public sealed class FleshView
    {
        const float LineTall = 23f;

        readonly Camera cam;
        readonly Mesh mesh;
        readonly Pen pen = new Pen();
        readonly FleshArt art = new FleshArt();
        readonly FleshHud hud;
        readonly FleshAudio sound;
        readonly bool[] mine = new bool[2];

        public readonly List<Note> Notes = new List<Note>();
        FleshState state;
        int heard = -1, bout;
        float wide = 1920f;

        /// <summary>Is this one played by somebody at this machine?</summary>
        public bool Mine(int who) => mine[who];
        public FleshState State => state;

        public FleshView(Transform root)
        {
            cam = Make.Cam(root, "Camera", FleshArt.Ink);
            cam.orthographic = true;
            cam.transform.localPosition = new Vector3(0f, 1f, -10f);
            cam.nearClipPlane = 1f; cam.farClipPlane = 20f;
            cam.GetComponent<PostFx>().Set(0f, 2f, 0.1f, 1f, 0f); // ink and paper don't glow

            mesh = new Mesh { name = "Flesh Wound", indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            var go = new GameObject("Picture");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Make.Unlit(Color.white);
            Make.NoShadow(go);
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) pen.Tone = c => c.linear;

            hud = new FleshHud(this);
            sound = new FleshAudio(root.gameObject);
            for (int i = 0; i < 2; i++) mine[i] = !NetSession.Watching && (!Controls.SoloMachine || i == GameManager.LocalPlayer);
        }

        public void Drop() => Object.Destroy(mesh);

        /// <summary>What comes next is a fight that was going on already: nothing in it is news.</summary>
        public void Arrive() { heard = -1; bout = 0; }

        /// <summary>Where a spot in the world is on the screen, in the units of the UI.</summary>
        public Vector2 Screen(Vector2 at) => new Vector2(wide / 2f + (at.x - art.Middle) / art.Unit, (art.High - at.y) / art.Unit);
        Vector2 World(Vector2 at) => new Vector2(art.Middle + (at.x - wide / 2f) * art.Unit, art.High - at.y * art.Unit);

        /// <summary>aims: where the players at this machine point, or null.</summary>
        public void Update(FleshState s, float dt, Vector2?[] aims)
        {
            state = s;
            wide = UI.W;
            if (bout != s.Bout) { bout = s.Bout; art.Clear(); Notes.Clear(); Frame(s, 1f); sound.Begin(); }
            if (heard < 0 || heard > s.MomentCount) heard = s.MomentCount; // whatever happened before we were looking
            for (heard = Mathf.Max(heard, s.MomentCount - Match.Kept); heard < s.MomentCount; heard++) Happen(s, s.Moments[heard % Match.Kept]);

            Frame(s, 1f - Mathf.Exp(-dt * 5f));
            art.Move(s, dt * s.Pace, dt);
            for (int i = Notes.Count - 1; i >= 0; i--) if ((Notes[i].Age += dt) >= Notes[i].Lasts) Notes.RemoveAt(i);
            Place(s);

            pen.Begin(art.Unit * UI.H / Mathf.Max(1, UnityEngine.Screen.height));
            art.Draw(pen, s, mine);
            foreach (var n in Notes)
            {
                if (n.Who < 0) continue;
                var from = Screen(n.At);
                art.Lead(n.At, World(new Vector2(from.x < n.Box.x ? n.Box.x : from.x > n.Box.xMax ? n.Box.xMax : from.x, Mathf.Clamp(from.y, n.Box.y + 14f, n.Box.yMax - 4f))));
            }
            bool both = mine[0] && mine[1];
            for (int i = 0; i < 2; i++) if (aims[i].HasValue && s.Called == 0) art.Cursor(aims[i].Value, both ? FleshArt.Trim[i] : FleshArt.Ink);
            if (s.Fade > 0f) art.Cover(s.Fade);
            pen.Fill(mesh);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100f);
            hud.Update(s);
            sound.Update(s, dt, art.Middle, mine);
        }

        /// <summary>Keeps both of them on the screen, and as big as there's room for.</summary>
        void Frame(FleshState s, float ease)
        {
            float a = s.Figures[0].X, b = s.Figures[1].X;
            float unit = Mathf.Max((Mathf.Abs(b - a) + 2.9f) / wide, 1f / 362f);
            art.Unit = Mathf.Lerp(art.Unit, unit, ease);
            art.Middle = Mathf.Lerp(art.Middle, (a + b) / 2f, ease);
            art.Low = -0.16f * UI.H * art.Unit; art.High = 0.84f * UI.H * art.Unit; art.Half = wide / 2f * art.Unit;
            cam.orthographicSize = UI.H / 2f * art.Unit;
            cam.transform.localPosition = new Vector3(art.Middle, (art.Low + art.High) / 2f, -10f);
        }

        // ---------------------------------------------------------------- what happens

        static string Cap(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);

        void Happen(FleshState s, Moment m)
        {
            var at = new Vector2((float)m.X, (float)m.Y);
            float force = (float)m.Force;
            sound.Happen(m, (at.x - art.Middle) / art.Half);
            switch (m.Kind)
            {
                case Happening.Wound:
                    var f = s.Figures[m.On];
                    Scar w = null;
                    for (int i = 0; i < f.ScarCount; i++) if (f.Scars[i].Number == m.What) w = f.Scars[i];
                    if (w == null) break;
                    art.Bleed(at, w.Depth);
                    if (m.Flag) sound.Hit(w.Thrust, w.Depth, (at.x - art.Middle) / art.Half);
                    if (!w.Bad && w.Depth <= 0.012f) break;
                    var note = Notes.Find(n => n.Who == m.On && n.Number == w.Number);
                    if (note == null)
                    {
                        Notes.RemoveAll(n => n.Who == m.On && !n.Bad); // a new one matters more than an old scratch
                        while (Notes.Count > 5) Notes.RemoveAt(0);
                        Notes.Add(note = new Note { Who = m.On, Number = w.Number, Lasts = 3.6f });
                    }
                    note.Age = 0f; note.Bad = w.Bad;
                    note.Lines = Describe(w);
                    break;
                case Happening.Clash:
                    art.Scatter(at, force);
                    if (force > 6f) Say(at, m.Flag ? "Shield" : m.At < 0.45 ? "Near the hilt: holds" : m.At > 0.72 ? "Near the tip: gives way" : "Blocked", 0.9f, false);
                    break;
                case Happening.Snap:
                    Say(at, Cap(Bones.Bends[Mathf.Clamp(m.What, 0, 3)].Name) + " broken: bent the wrong way", 2.4f, true);
                    break;
            }
        }

        void Say(Vector2 at, string text, float lasts, bool bad)
        {
            Notes.RemoveAll(n => n.Who < 0);
            Notes.Add(new Note { At = at, Lines = new[] { text }, Lasts = lasts, Bad = bad });
        }

        static string[] Describe(Scar w)
        {
            var part = Part.All[w.Part];
            var all = new List<string> { (w.Thrust ? "Thrust, " : "Cut, ") + part.Label, $"{w.Speed:0.0} m/s, {w.Depth * 100f:0.0} cm deep" };
            for (int k = 0; k < part.Of.Inside.Length; k++) if ((w.Found & 1 << k) != 0) all.Add(Cap(part.Of.Inside[k].Say));
            if (w.Broken) all.Add("Bone broken");
            return all.ToArray();
        }

        /// <summary>Labels stay with their wounds, one under the other beside the fighter.</summary>
        void Place(FleshState s)
        {
            float left = 0f, right = 0f;
            foreach (var n in Notes)
            {
                if (n.Who < 0) continue;
                var f = s.Figures[n.Who];
                for (int i = 0; i < f.ScarCount; i++) if (f.Scars[i].Number == n.Number) n.At = f.At(f.Scars[i]);
                float tall = n.Lines.Length * LineTall + 14f, x = Screen(new Vector2(f.X, 0f)).x, y = Screen(new Vector2(0f, 1.62f)).y;
                bool on = n.Who == 1;
                n.Box = new Rect(on ? Mathf.Min(wide - n.Wide - 12f, x + 0.42f / art.Unit) : Mathf.Max(12f, x - 0.42f / art.Unit - n.Wide), y + (on ? right : left), n.Wide, tall);
                if (on) right += tall + 8f; else left += tall + 8f;
            }
        }

        public void DrawHud(FleshState s) { if (state != null) hud.Draw(s); }
    }
}
