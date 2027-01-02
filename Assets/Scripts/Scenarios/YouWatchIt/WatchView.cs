using System.Collections.Generic;
using Watch.Sim;
using UnityEngine;

namespace Watch
{
    /// <summary>How a round has ended for whoever looks.</summary>
    public enum Fate { None, Out, Left, Grabbed, Rid, Dark }

    /// <summary>
    /// What is seen by whoever plays here: the room, or with their head down the lock. Nothing in the room ever moves while one looks, so all of it
    /// is pictures (Art/YouWatchIt). It only takes its new place while it can't be seen: behind a lowered head, in the dark, or in the blink of an eye.
    /// </summary>
    public sealed class WatchView
    {
        /// <summary>Places: how many steps it is away, 1 to 19. Or none, or where it is before it's after anybody.</summary>
        const int Nowhere = 0, First = -1;
        const float Turns = 12f, Blind = 0.42f;

        public readonly Camera Camera;
        /// <summary>How the round has ended for whoever looks, and for how long.</summary>
        public Fate Fate { get; private set; }
        public float Since { get; private set; }
        /// <summary>0 looking up, 1 head down, as it's shown.</summary>
        public float Head { get; private set; }

        readonly int me;
        readonly WatchFilm film;
        readonly Material paint;
        readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        readonly Dictionary<string, RectInt> boxes;
        readonly float[] was = new float[2];

        int place = First, after = -1, lastTurn;
        string rival = "pick0", rivalWas = "pick0";
        bool shown, lit0;
        float fade, busy, next, work, kick, lid, zap, now, from;
        int stitch;
        Vector4 eye = new Vector4(0f, 0f, 0.4f, 1.78f);

        static readonly int eyeId = Shader.PropertyToID("_Eye"), areaId = Shader.PropertyToID("_Area"), rivalBoxId = Shader.PropertyToID("_RivalBox"), itBoxId = Shader.PropertyToID("_ItBox"), halfId = Shader.PropertyToID("_Half"), onId = Shader.PropertyToID("_On"), nodId = Shader.PropertyToID("_Nod"), lightId = Shader.PropertyToID("_Light"), fineId = Shader.PropertyToID("_Fine");

        /// <param name="who">Who plays here, or -1 for somebody who only watches: they see what player 1 does.</param>
        public WatchView(Transform world, Match g, int who)
        {
            me = Mathf.Max(0, who);
            boxes = WatchBoxes.All[me];
            Camera = Make.Cam(world, "Camera", Color.black);
            Camera.cullingMask = 0;
            Camera.GetComponent<PostFx>().enabled = false; // it has a film of its own
            film = Camera.gameObject.AddComponent<WatchFilm>();
            film.Paint = paint = new Material(Resources.Load<Shader>("YouWatchIt/WatchFilm")) { hideFlags = HideFlags.DontSave };
            Get("room");
            foreach (string n in boxes.Keys) Get(n);
            for (int i = 0; i < (int)Turns; i++) Get("down-w" + i);
            foreach (string n in new[] { "down-o0", "down-o1", "down-o2", "down-n1", "down-n2", "down-n3", "down-n5" }) Get(n);
            for (int i = 0; i < 8; i++) Get("grab-" + i);
            paint.SetTexture("_Room", Get("room"));
            Reset(g);
        }

        public void Destroy()
        {
            pictures.Clear();
            if (paint != null) Object.Destroy(paint);
        }

        Texture2D Get(string name)
        {
            if (!pictures.TryGetValue(name, out var t)) pictures[name] = t = Resources.Load<Texture2D>("YouWatchIt/" + me + "/" + name);
            return t;
        }

        public void Reset(Match g)
        {
            Fate = Fate.None; Since = lid = zap = kick = 0f; shown = false; lastTurn = -1;
            was[0] = g.P[0].Head; was[1] = g.P[1].Head;
        }

        /// <summary>How it was a step ago.</summary>
        public void Before(Match g) { was[0] = g.P[0].Head; was[1] = g.P[1].Head; }

        public void Happen(Match g, in Watch.Sim.Event e)
        {
            switch (e.Kind)
            {
                case Ev.Turn: lastTurn = e.N == 1 ? 1 - e.Who : -1; break;
                case Ev.Pin: if (e.Who == me) kick = 1f; break;
                case Ev.Over:
                    Since = 0f; from = g.P[me].Head; lit0 = (End)e.N != End.Bulb && g.Dark <= 0f;
                    Fate = e.Who < 0 ? Fate.Dark : (End)e.N == End.Out ? (e.Who == me ? Fate.Out : Fate.Left) : e.Who == me ? Fate.Rid : Fate.Grabbed;
                    break;
            }
        }

        /// <summary>Where it stands, in metres to the right and ahead, for somebody it's so many steps away from.</summary>
        public static Vector2 Way(int away) => WatchBoxes.Way[Mathf.Clamp(away, 0, Rules.Far)];

        static float Ramp(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        /// <param name="look">Degrees to the right and up, as far as a head turns here.</param>
        /// <param name="blend">How far it is from the step before to this one.</param>
        public void Draw(Match g, Vector2 look, float blend, bool open, float dt)
        {
            now += dt; lid = Mathf.Max(0f, lid - dt / 0.3f); zap = Mathf.Max(0f, zap - dt); kick = Mathf.Max(0f, kick - dt * 5f);
            if (Fate != Fate.None) Since += dt;
            float head = Mathf.Lerp(was[me], g.P[me].Head, blend), theirs = Mathf.Lerp(was[1 - me], g.P[1 - me].Head, blend);
            if (head >= 1f && g.P[me].Held.Down && !g.Over && open) work += dt;

            // What there should be to see
            int away = g.Away(me), wantPlace = g.After < 0 ? First : Mathf.Clamp(away, 1, Rules.Far - 1), wantAfter = g.After < 0 ? -1 : g.After == me ? 0 : 1;
            string them = theirs > 0.8f ? "pick" : theirs > 0.35f ? "lift" : "watch", plane = null;
            bool dark = g.Dark > 0f && Fate == Fate.None;
            float lit = dark ? 0.012f : 1f, all = 1f, zoom = 1f, shake = 0f, used = g.Tick * Rules.Frame;
            if (g.Dark <= 0f && !g.Over && used > Rules.First - 6f)
            {
                float worn = (used - Rules.First + 6f) / (Rules.Bulb - Rules.First);
                lit *= 1f - 0.22f * worn * Mathf.Max(0f, Mathf.Sin(now * 41f) * Mathf.Sin(now * 17.3f) + Mathf.Sin(now * 6.1f) * 0.4f);
            }
            float t = Since;
            switch (Fate)
            {
                case Fate.Out:
                    head = Mathf.Lerp(from, 1f, t / 0.25f); all = 1f - 0.72f * Ramp(0.9f, 1.8f, t);
                    if (t > 0.12f) plane = t < 0.20f ? "down-o0" : t < 0.28f ? "down-o1" : "down-o2";
                    break;
                case Fate.Left: // alone with it
                    head = from * (1f - Ramp(0f, 0.45f, t));
                    int near = t < 1.5f ? 0 : t < 2.3f ? 1 : t < 3.1f ? 2 : 3;
                    wantPlace = new[] { 10, 6, 3, 1 }[near]; wantAfter = 0; them = "out";
                    if (Mathf.Abs(t - 1.5f) < 0.16f || Mathf.Abs(t - 2.3f) < 0.16f || Mathf.Abs(t - 3.1f) < 0.16f) lit = 0.01f;
                    all = 1f - 0.55f * Ramp(3.5f, 4.1f, t);
                    break;
                case Fate.Rid: // where your rival was there's one more of them
                    head = from * (1f - Ramp(0.1f, 0.55f, t));
                    if (t > 0.2f || !lit0) { wantPlace = 14; wantAfter = 0; them = "gone"; }
                    if (t < 0.75f && (t > 0.2f || !lit0)) lit = 0.01f;
                    if (t > 0.75f && t < 1.1f) lit = Mathf.Sin(t * 90f) > 0f ? 1f : 0.2f;
                    all = 1f - 0.5f * Ramp(1.9f, 2.5f, t);
                    break;
                case Fate.Grabbed:
                    head = t < 0.1f ? Mathf.Lerp(from, 1f, t / 0.1f) : 1f;
                    if (t >= 0.1f) plane = "grab-" + Mathf.Min(7, (int)((t - 0.1f) / 0.055f));
                    zoom = 1f + Mathf.Max(0f, t - 0.5f) * 0.5f; shake = Mathf.Max(0f, 0.02f * (1.2f - t)); all = 1f - Ramp(1f, 1.5f, t);
                    if (!lit0 && t < 0.1f) lit = 0.01f;
                    break;
                case Fate.Dark: all = 1f - Ramp(0f, 0.3f, t); break;
            }

            // It only changes places while that can't be seen. Online the host may put it elsewhere: then the bulb flickers
            if (!shown || place != wantPlace || after != wantAfter)
            {
                bool blind = head > Blind || dark || lit < 0.05f || lid > 0.35f && lid < 0.75f || zap > 0f && zap < 0.12f;
                if (!shown || blind || Fate != Fate.None) { shown = true; place = wantPlace; after = wantAfter; }
                else if (lid <= 0f && zap <= 0f) { if (lastTurn == me) lid = 1f; else zap = 0.2f; }
            }
            if (zap > 0f) lit = 0.012f;
            Rival(them, dt, lit < 0.05f);
            Head = head;

            float e = Mathf.SmoothStep(0f, 1f, head), breath = Mathf.Sin(now * 1.1f) * 0.0022f, aspect = Camera.aspect;
            float fov = Mathf.Lerp(43f, 36f, e), wide = Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * aspect) * Mathf.Rad2Deg, room = Mathf.Max(0f, WatchBoxes.Side - 1.5f - wide);
            float yaw = Mathf.Clamp(1f + look.x * (1f - e) + Mathf.Sin(now * 0.53f) * 0.11f, -room, room), pitch = Mathf.Lerp(-6.5f + look.y, -27f, e) + breath * Mathf.Rad2Deg;
            float mix = plane != null ? 1f : Ramp(0.33f, 0.5f, head), blur = plane != null || head <= 0f || head >= 1f ? 0f : Mathf.Sin(Mathf.PI * head) * 0.34f;
            float sx = Random.Range(-0.5f, 0.5f) * shake, sy = Random.Range(-0.5f, 0.5f) * shake;
            paint.SetVector(eyeId, eye = new Vector4(yaw * Mathf.Deg2Rad, pitch * Mathf.Deg2Rad, Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad), aspect));
            paint.SetVector(areaId, new Vector4(WatchBoxes.Side, WatchBoxes.Low, WatchBoxes.Top - WatchBoxes.Low, -1.2f * Mathf.Deg2Rad));

            // The room
            string it = place == Nowhere ? null : place == First ? "it0-10" : $"it{after + 1}-{place:00}";
            paint.SetTexture("_Rival", Get(rivalWas)); paint.SetTexture("_Rival2", Get(rival));
            paint.SetVector(rivalBoxId, Box(rival));
            Vector4 half = new Vector4(0.5f, 0.5f, 0.5f, 0.5f);
            if (it != null) { paint.SetTexture("_It", Get(it)); paint.SetVector(itBoxId, Box(it)); Halves(boxes[it].height, out half.x, out half.y); }

            // The lock, and who stands there
            float turn = Mathf.Repeat(work / 0.667f * Turns, Turns);
            string a = plane ?? "down-w" + (int)turn, b = plane ?? "down-w" + ((int)turn + 1) % (int)Turns;
            paint.SetTexture("_Down", Get(a)); paint.SetTexture("_Down2", Get(b));
            string over = plane != null || Fate != Fate.None || g.After != me ? null : away <= 1 ? "down-n1" : away <= 2 ? "down-n2" : away <= 3 ? "down-n3" : away <= 5 ? "down-n5" : null;
            if (over != null) { paint.SetTexture("_Near", Get(over)); Halves(540, out half.z, out half.w); }
            paint.SetVector(halfId, half);
            paint.SetVector(onId, new Vector4(fade, it != null ? 1f : 0f, plane != null ? 0f : turn - (int)turn, over != null ? 1f : 0f));
            paint.SetVector(nodId, new Vector4(mix, blur, zoom * (plane != null ? 1f : Mathf.Lerp(1.2f, 1f, Ramp(0.5f, 1f, head)) + kick * 0.012f) + Mathf.Abs(sx), plane != null ? sy : (1f - head) * -0.28f + breath * 1.5f));
            float fear = g.After == me && Fate == Fate.None ? Mathf.Max(0f, 1f - away / 9f) * 0.9f : 0f;
            paint.SetVector(lightId, new Vector4(lit, all, fear, lid > 0f ? Mathf.Sin(Mathf.PI * lid) : 0f));
            float dots = Mathf.Max(1, Camera.pixelHeight);
            paint.SetVector(fineId, new Vector4(Mathf.Max(0f, Mathf.Log(WatchBoxes.High / (WatchBoxes.Top - WatchBoxes.Low) * fov / dots, 2f)), Mathf.Max(0f, Mathf.Log(1080f / dots, 2f)), dots / Mathf.Max(1f, Mathf.Round(dots / 900f)), NightFilm.Flicker ? Mathf.Floor(now * 24f) % 97f : 0f));
            film.Pass = mix <= 0f && blur <= 0f ? 0 : mix >= 1f && blur <= 0f ? 1 : 2;
        }

        /// <summary>At work, looking up, or whatever is left of them. One picture runs into the next.</summary>
        void Rival(string them, float dt, bool dark)
        {
            next -= dt;
            string to = rival;
            if (them != "pick") to = them;
            else if (next <= 0f || !rival.StartsWith("pick")) { next = 0.16f + 0.2f * Mathf.Abs(Mathf.Sin(now * 7.7f)); to = "pick" + (stitch = (stitch + 1 + (int)(now * 3.1f) % 2) % 3); }
            if (to != rival) { rivalWas = rival; rival = to; fade = 0f; }
            fade = dark ? 1f : Mathf.Min(1f, fade + dt / 0.09f);
        }

        Vector4 Box(string name)
        {
            var b = boxes[name];
            return new Vector4((float)b.x / WatchBoxes.Wide, 1f - (float)(b.y + b.height) / WatchBoxes.High, (float)b.width / WatchBoxes.Wide, (float)b.height / WatchBoxes.High);
        }

        /// <summary>For a picture whose upper half is colour and whose lower half says how much is left of what's behind.</summary>
        static void Halves(int height, out float high, out float from) { float all = height * 2 + WatchBoxes.Gap; high = height / all; from = (height + WatchBoxes.Gap) / all; }

        /// <summary>Where something in the room is on the screen, 0 to 1 from the top left.</summary>
        public Vector2 Spot(Vector2 at, float up)
        {
            var v = eye;
            float cy = Mathf.Cos(v.x), sy = Mathf.Sin(v.x), cp = Mathf.Cos(v.y), sp = Mathf.Sin(v.y), h = up - 1.56f;
            float x = at.x * cy - at.y * sy, y = at.x * sy + at.y * cy, far = Mathf.Max(0.05f, y * cp + h * sp), z = -y * sp + h * cp;
            return new Vector2(x / far / v.z / v.w * 0.5f + 0.5f, 0.5f - z / far / v.z * 0.5f);
        }
    }
}
