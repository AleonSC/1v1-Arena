using Den.Sim;
using Rip.Sim;
using UnityEngine;

namespace Rip
{
    // What gives light, and from where it is all looked at.
    public sealed partial class RipView
    {
        readonly Shots shots = new Shots();
        Vector3 eye, look, struckAt, linesAt;
        float fov = 36f, shake, struck, back, waking, ending, tip, lines, flash, turned, cutAge, cutFor;
        int woken = -1, cutWho;
        Yell cutYell;
        Color tone = Color.white, struckColor = Color.white;
        bool placed, shooting;

        /// <summary>See Shots.Keys.</summary>
        public Vector2 Keys { set => shots.Keys = value; }

        /// <summary>Whoever is cut into the picture just now, or -1; what they shout; and for how long they have been there.</summary>
        public int Cutting => cutAge < cutFor ? cutWho : -1;
        public Yell CutYell => cutYell;
        public float CutAge => cutAge;
        public float CutLeft => cutFor - cutAge;

        void Lamps(Arena arena, float beat)
        {
            for (int p = 0; p < 2; p++)
            {
                var s = sides[p];
                bool fight = arena.Phase >= Phase.Fight, awake = fight && arena.Tops[p].Awake;
                var c = RipLook.Of(arena.Of(p));
                if (arena.Phase < Phase.Fly) RipLook.Light(p, s.BeastAt + new Vector3(0f, 0.4f, -0.5f), 2.6f, c, 0.8f * s.There);
                else RipLook.Light(p, awake ? s.Beast.Heart : s.At + Vector3.up * 0.8f, 4.6f, c, awake ? ((place == Place.Volcano ? 1.0f : 0.6f) + 1.6f * s.Bright) * s.There : 0f);
                bool shown = s.Beast.Shown;
                page.Aura[p] = new Color(c.r, c.g, c.b, shown ? Mathf.Clamp01(s.There * 1.4f - 0.3f) * (1f + 0.6f * s.Bright) : 0f);
                page.AuraFar[p] = Vector3.Dot(s.Beast.Heart - eye, (look - eye).normalized);
            }
            RipLook.Light(2, struckAt, 5f, struckColor, 1.6f * struck);
            RipLook.Light(3, Vector3.zero, 0.1f, Color.black, 0f);
            Shader.SetGlobalVectorArray(RipLook.Wave, waves); Shader.SetGlobalVectorArray(RipLook.Pool, pools); Shader.SetGlobalVectorArray(RipLook.Own, owns);
            RipLook.Set(Mathf.Repeat(time, 1000f), beat);
        }

        void Frame(Arena arena, bool held, bool live, float dt)
        {
            Vector3 at, to;
            float wide, rate = 3.2f, roll = 0f, aside = 0f;
            float narrow = Mathf.Max(1f, 1.6f / Mathf.Max(0.4f, Cam.aspect)); // a narrow window has to stand further back
            lines = Mathf.MoveTowards(lines, 0f, dt * 1.1f); flash = Mathf.MoveTowards(flash, 0f, dt * 5f);
            cutAge += dt;
            if (arena.Phase < Phase.Fly)
            {
                bool pull = arena.Phase == Phase.Pull;
                float near = pull ? Mathf.Clamp01(arena.Age * 0.35f) * 0.4f : 0f;
                to = Held(0); to.x = 0f; to.y -= pull ? 0.36f : 0.62f;
                at = to + new Vector3(Mathf.Sin(time * 0.23f) * 0.12f, 0.10f + Mathf.Sin(time * 0.31f) * 0.05f, near - 5.1f) * narrow;
                wide = 38f;
                if (!live) { at = new Vector3(Mathf.Sin(time * 0.11f) * 7f, 5.4f, -15.5f * narrow); to = new Vector3(0f, 2.6f, 1f); wide = 40f; rate = 1.4f; }
            }
            else if (arena.Phase == Phase.Fly)
            {
                // After them, down onto the floor.
                at = new Vector3(0f, 6.2f, -14.5f * narrow); to = new Vector3(0f, 2.9f, 0f); wide = 38f; rate = 5.5f;
            }
            else
            {
                Vector3 a = sides[0].At, b = sides[1].At;
                if (arena.Phase == Phase.Over)
                {
                    // The loser going down, round the winner's blade, and then whoever threw it.
                    ending += dt;
                    int won = Mathf.Max(0, arena.Winner);
                    bool fall = arena.End == Ending.SpunOut && ending < 1f, person = ending > 1.6f;
                    var w = sides[fall ? 1 - won : won].At;
                    if (person)
                    {
                        var on = ground.Stand(won);
                        float in_ = won == 0 ? 1f : -1f, k = ending - 1.6f;
                        to = on + new Vector3(0.15f * in_, 0.72f * KidSize, 0f);
                        at = on + new Vector3(in_ * (2.6f - 0.2f * k), 0.45f * KidSize, -3.9f + 0.2f * k) * narrow;
                        wide = 44f; roll = in_ * 6f; rate = 30f;
                    }
                    else
                    {
                        to = w + Vector3.up * (fall ? 0.3f : arena.Tops[won].Awake ? 1.6f : 0.6f);
                        at = Shots.Over(ground, to, (fall ? 3.8f : 7.2f) * narrow, Mathf.Sin(ending * 0.6f + 0.4f) * 30f, 16f, w, w);
                        wide = 44f; roll = fall ? 7f : 0f; rate = fall ? 6f : 2.6f;
                    }
                }
                else if (held && woken >= 0)
                {
                    // From low down, and closer all the time, on whatever is waking up.
                    waking += dt;
                    var s = sides[woken].At;
                    float left = s.x > 0f ? -1f : 1f;
                    to = s + Vector3.up * 1.75f;
                    at = Shots.Over(ground, to, (7.6f - 0.9f * waking) * narrow, left * (26f - 9f * waking), 4f, s, s);
                    wide = 44f; roll = left * 6f; rate = 9f;
                }
                else
                {
                    if (arena.Tops[0].Out) a = b; else if (arena.Tops[1].Out) b = a;
                    if (!shooting) { shooting = true; shots.From(eye, look, fov); }
                    shots.Update(ground, a, b, Mathf.Max(sides[0].There, sides[1].There), Cam.aspect, dt, held ? 0f : 1f);
                    at = shots.Eye; to = shots.Look; wide = shots.Lens; roll = shots.Roll;
                    eye = at; look = to; fov = wide; tip = roll; // it does its own gliding, and cuts
                    // Whoever is cut in takes up half of the picture: what they shout about has to fit in the other one.
                    if (cutAge < cutFor && shots.Now == Shots.Shot.Low) aside = cutWho == 1 ? 1f : -1f;
                }
                if (held && woken >= 0 || arena.Phase == Phase.Over) shooting = false;
            }
            if (!placed) { placed = true; eye = at; look = to; fov = wide; }
            eye = Vector3.Lerp(eye, at, Toward(rate, dt)); look = Vector3.Lerp(look, to, Toward(rate * 1.3f, dt)); fov = Mathf.Lerp(fov, wide, Toward(rate, dt)); tip = Mathf.Lerp(tip, roll, Toward(rate, dt));
            turned = cutAge <= dt * 1.5f && aside != 0f ? aside : Mathf.Lerp(turned, aside, Toward(5f, dt));
            float half = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * Cam.aspect;
            float x = (Mathf.PerlinNoise(time * 23f, 0.3f) - 0.5f) * 2f, y = (Mathf.PerlinNoise(0.7f, time * 23f) - 0.5f) * 2f;
            var t = Cam.transform;
            t.localPosition = eye;
            t.localRotation = Quaternion.LookRotation(look - eye) * Quaternion.Euler(y * shake * 7f, x * shake * 7f + turned * Mathf.Atan(half * 0.46f) * Mathf.Rad2Deg, tip + x * shake * 4f);
            Cam.fieldOfView = fov;

            page.Hush = new Color(tone.r, tone.g, tone.b, back);
            page.Flash = flash * flash;
            float in2 = Mathf.Clamp01(cutAge / 0.14f), out2 = Mathf.Clamp01((cutFor - cutAge) / 0.16f);
            page.Cut = cutAge < cutFor ? (1f - Mathf.Pow(1f - in2, 3f)) * out2 : 0f;
            page.CutWho = cutWho;
            if (cutAge >= cutFor) cut.Off();
            var spot = Cam.WorldToViewportPoint(lines > 0f ? linesAt : to);
            page.LinesTo = new Vector2(spot.x, spot.y);
            // While both fly, and as a beast wakes, the lines run to what is looked at.
            float rush = arena.Phase == Phase.Fly ? 0.35f * Mathf.Sin(Mathf.Clamp01(arena.Age / Rules.FlySeconds) * Mathf.PI) : held && woken >= 0 ? 0.30f : 0f;
            page.Lines = Mathf.Max(rush, 0.62f * Mathf.Clamp01(lines * 3f));
            page.LinesFrom = lines > 0f ? 430f : 560f;
            page.LineTone = place == Place.Canyon ? new Color(1f, 0.98f, 0.94f) : new Color(1f, 0.88f, 0.68f);
        }
    }
}
