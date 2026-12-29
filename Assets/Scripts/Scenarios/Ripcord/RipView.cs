using Den.Sim;
using Rip.Sim;
using UnityEngine;

namespace Rip
{
    /// <summary>
    /// Everything on screen but the writing. It only reads the Arena and what happened in it, so it is the same for the host and the
    /// joiner, who both look through the same camera. This part has what there is and what becomes of what happens; RipView.Blades,
    /// .Beasts and .Camera do the rest.
    /// </summary>
    public sealed partial class RipView : Foresight.IPicture<Arena>
    {
        /// <summary>How far a blade can lean before its rim is on the ground.</summary>
        const float MostLean = 0.35f;
        /// <summary>How large they are drawn, next to how they were made.</summary>
        const float BladeSize = 1.04f, BeastSize = 1.5f, KidSize = 1.77f;
        static readonly Color Hot = new Color(1f, 0.91f, 0.54f), Lava = new Color(1f, 0.45f, 0.12f);

        /// <summary>What the picture remembers of one player and their blade.</summary>
        sealed class Side
        {
            public RipBlade Blade;
            public RipBeast Beast;
            public RipKid Kid;
            public Foresight.Slip Slip;
            public Vector3 At, Up = Vector3.up, Held, BeastAt;
            public Quaternion Facing = Quaternion.identity, Pose = Quaternion.identity;
            public float Turn, Kick, Flash, There, Power = 9f, Pulled = -1f, Shook, Struck, Fallen, Net, Bright, Grip, Big = 0.62f, Dust;
            public int Row = -1;
            public bool Sunk;
            public Beast Shown;
            public Yell Yell;
            public float Since = 9f, Mood;
            public readonly Vector3[] Path = new Vector3[Trail];
            public int Steps;
            public float Clock;
        }

        public readonly Camera Cam;
        readonly RipPage page;
        readonly RipCut cut;
        readonly Transform root;
        readonly RipGlow glow;
        readonly RipPuffs puffs;
        readonly Light sun;
        readonly Side[] sides = new Side[2];
        readonly Vector4[] waves = new Vector4[2], pools = new Vector4[2], owns = new Vector4[2];
        readonly float[] stirred = new float[2];
        Transform stage;
        RipAir air;
        Place place;
        Ground ground;
        Color dust;
        float time, blend = 1f;

        public RipView(Transform parent, Place place)
        {
            root = new GameObject("Ripcord").transform;
            root.SetParent(parent, false);
            for (int p = 0; p < 2; p++)
            {
                sides[p] = new Side { Blade = new RipBlade(root, Make.PlayerColors[p]), Beast = new RipBeast(root, p), Kid = new RipKid(root, "Player " + (p + 1)), Shown = (Beast)255 };
                sides[p].Held = Held(p);
                sides[p].Kid.Dress(GameManager.Dressed(p));
            }
            glow = new RipGlow(root);
            puffs = new RipPuffs(root, "Dust", RipLook.Puff(), true);
            sun = Make.Sun(root, Color.white, 1f, Vector3.zero);
            sun.shadowStrength = 1f; sun.shadowBias = 0.04f; sun.shadowNormalBias = 0.35f;

            Cam = Make.Cam(root, "Camera", Color.black);
            Cam.nearClipPlane = 0.25f; Cam.farClipPlane = 1000f;
            Cam.cullingMask &= ~(1 << Make.HeldLayer); // whoever is cut in has a camera of their own
            page = RipPage.On(Cam);
            cut = new RipCut(root);
            Enter(place);
        }

        public void Destroy() { glow.Destroy(); cut.Destroy(); }

        /// <summary>Puts up the place they fight in. The joiner only gets to know which one with the host's first word.</summary>
        void Enter(Place to)
        {
            if (stage != null) Object.Destroy(stage.gameObject);
            place = to; ground = Ground.Of(to); dust = RipLook.Dust(to);
            stage = new GameObject(to.ToString()).transform;
            stage.SetParent(root, false);
            RipLook.Put(to.ToString(), stage);
            air = new RipAir(stage, to);
            RipLook.Tones(to);
            sun.transform.localRotation = Quaternion.LookRotation(RipLook.Sunlight(to));
            page.Corners = to == Place.Canyon ? 0.30f : 0.38f;
            page.Colourful = to == Place.Canyon ? 1.06f : 1.08f;
        }

        /// <summary>Another game: nothing of the last one is left.</summary>
        public void Reset(Arena arena)
        {
            glow.Clear(); puffs.Clear();
            foreach (var s in sides) { s.Pulled = -1f; s.Row = -1; s.Steps = 0; s.Fallen = 0f; s.Sunk = false; s.Yell = Yell.None; s.Since = 9f; s.There = 0f; s.Mood = 0f; }
            woken = -1; cutFor = 0f; ending = 0f; placed = shooting = false;
            if (arena.Place != place) Enter(arena.Place);
        }

        static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
        /// <summary>The part of the way to go in this frame: the same however many frames there are.</summary>
        static float Toward(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);

        // ---------------------------------------------------------------- the host's word: see Foresight.IPicture

        static float Floor(Vector2 at) => Ground.Height(Mathf.Min(at.magnitude, Ground.Edge));
        /// <summary>Where a blade is between two steps.</summary>
        static Vector3 Spot(Arena a, int p, float t)
        {
            ref var top = ref a.Tops[p];
            float back = a.Hold > 0f || a.Phase < Phase.Fight ? 0f : (t - 1f) * Rules.Dt;
            var at = top.At + top.Vel * back;
            return new Vector3(at.x, Floor(at) + (top.Up == 0f ? 0f : top.Up + top.UpVel * back), at.y);
        }

        void Foresight.IPicture<Arena>.Mark(Arena before, Arena now, float t) { for (int p = 0; p < 2; p++) sides[p].Slip.Mark(Spot(now, p, t)); }
        void Foresight.IPicture<Arena>.Settle(Arena before, Arena now, float t) { for (int p = 0; p < 2; p++) sides[p].Slip.Settle(Spot(now, p, t), 4f); }
        void Foresight.IPicture<Arena>.Fade(float left) { foreach (var s in sides) s.Slip.Fade(left); }

        // ---------------------------------------------------------------- what happens

        static Yell Of(Shout s) => s switch { Shout.Attack => Yell.Attack, Shout.Counter => Yell.Counter, Shout.Defend => Yell.Defend, Shout.Flee => Yell.Flee, _ => Yell.None };

        public void React(Arena arena, Moment m)
        {
            Side s = m.Who >= 0 ? sides[m.Who] : null;
            var at = new Vector3(m.At.x, Floor(m.At), m.At.y);
            switch (m.Kind)
            {
                case Happening.Moved: s.Kick = Mathf.Max(s.Kick, 5f); break;
                case Happening.Locked: s.Kick = 26f; s.Flash = 0.45f; break;
                case Happening.Swing: foreach (var o in sides) { o.Shook = Mathf.Max(o.Shook, 0.4f); o.Blade.Nudge(2f); } break;
                case Happening.Pulled:
                    s.Pulled = 0f; s.Kick = 60f + 60f * m.What; s.Shook = 1f; s.Power = 9f;
                    shake = Mathf.Max(shake, 0.10f + 0.16f * m.What);
                    glow.Sparks(s.At + s.Up * 0.9f, s.Pose * Vector3.forward, 10 + (int)(26 * m.What), 5f, 0.5f, Hot, 1f, 0.45f);
                    if (arena.Seats[m.Who].Clean) glow.Mote(s.At + s.Up * 0.5f + Vector3.back * 0.6f, default, 1.5f, 1f, 0.18f, Hot, RipGlow.Star);
                    break;
                case Happening.Launched: foreach (var o in sides) { o.Steps = 0; o.Fallen = 0f; o.Sunk = false; } break;
                case Happening.Landed:
                    glow.Sparks(at + Vector3.up * 0.06f, Vector3.up * 0.3f, (int)(12 * m.What), 3f, 1.4f, Hot, 0.9f, 0.4f);
                    puffs.Burst(at + Vector3.up * 0.1f, 6, 2.2f * m.What, 0.24f + 0.12f * m.What, 0.6f, dust);
                    shake = Mathf.Max(shake, 0.10f * m.What);
                    break;
                case Happening.Hit: Hit(arena, m, at); break;
                case Happening.Wall:
                    var in_ = -new Vector3(at.x, 0f, at.z).normalized;
                    glow.Sparks(at + Vector3.up * 0.3f, in_ * 0.6f, 3 + (int)(m.What * 2f), 3.4f, 0.9f, Hot, 0.8f, 0.35f);
                    if (m.What > 2.5f) { puffs.Burst(at + Vector3.up * 0.25f, 4, 1.4f, 0.24f, 0.6f, dust); glow.Mote(at + Vector3.up * 0.35f + (eye - at).normalized * 0.4f, default, 0.25f + 0.07f * m.What, 0f, 0.12f, Hot, RipGlow.Star); }
                    shake = Mathf.Max(shake, 0.012f * m.What);
                    break;
                case Happening.Woke: Wake(arena, m.Who); break;
                case Happening.Shouted: s.Yell = Of((Shout)(int)m.What); s.Since = 0f; break;
                case Happening.Read: Read(arena, m, at); break;
                case Happening.Called:
                    s.Yell = Yell.Beast; s.Since = 0f;
                    CutIn(m.Who, Yell.Beast, Rules.CallHold + 0.1f);
                    shots.Strike();
                    s.Bright = 1f;
                    break;
                case Happening.Power: Use(arena, m.Who); break;
                case Happening.Reached: Reached(arena, m.Who, at); break;
                case Happening.Saved: s.Net = 1f; s.Flash = 0.8f; shake = Mathf.Max(shake, 0.2f); break;
                case Happening.Out: shake = Mathf.Max(shake, 0.32f); glow.Sparks(at + Vector3.up * 0.3f, new Vector3(at.x, 1f, at.z).normalized, 40, 6f, 0.6f, Hot, 1.2f, 0.7f); break;
                case Happening.Won:
                    var c = Make.PlayerColors[m.Who];
                    Vector3 stand = ground.Stand(m.Who);
                    for (int i = 0; i < 110; i++) // paper, over whoever has won, and over their blade
                    {
                        var by = i % 2 == 0 ? stand + new Vector3(0f, 2.5f, 0f) : sides[m.Who].At + Vector3.up * 2f;
                        glow.Mote(by + new Vector3(Random.Range(-3f, 3f), Random.Range(0f, 3.5f), Random.Range(-3f, 2f)), new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1.5f), Random.Range(-1f, 1f)), Random.Range(0.035f, 0.07f), 0f, Random.Range(2.4f, 4.5f), i % 3 == 0 ? Hot : Color.Lerp(c, Color.white, Random.value * 0.4f), RipGlow.Speck, 1.6f, 1.4f);
                    }
                    break;
            }
        }

        void Hit(Arena arena, Moment m, Vector3 at)
        {
            float hard = Mathf.Clamp01(m.What / 11f);
            at.y = (sides[0].At.y + sides[1].At.y) * 0.5f + 0.33f;
            var way = (sides[1].At - sides[0].At).normalized;
            var side = Vector3.Cross(Vector3.up, way) * (arena.Specs[0].Way * (Random.value < 0.5f ? 1f : -1f));
            struckColor = Color.Lerp(new Color(1f, 0.70f, 0.18f), Hot, hard);
            glow.Sparks(at, side, 8 + (int)(46 * hard), 4f + 8f * hard, 0.55f, struckColor, 1f + 1.2f * hard, 0.35f + 0.3f * hard);
            glow.Sparks(at, -side, 4 + (int)(20 * hard), 3f + 7f * hard, 0.6f, struckColor, 0.9f + 1.2f * hard, 0.3f + 0.3f * hard);
            var front = at + (eye - at).normalized * 0.8f; // in front of both of them
            glow.Mote(front, default, 0.35f + 0.9f * hard, 0.6f, 0.10f + 0.08f * hard, struckColor, RipGlow.Star);
            glow.Mote(front + (eye - at).normalized * 0.02f, default, 0.2f + 0.55f * hard, 0.4f, 0.09f + 0.07f * hard, Color.white, RipGlow.Star);
            if (hard > 0.3f) { glow.Mote(at, default, 0.2f, 3f + 5f * hard, 0.24f, Color.white, RipGlow.Ring); puffs.Burst(at - Vector3.up * 0.2f, 3 + (int)(6 * hard), 1.6f + 1.8f * hard, 0.18f + 0.16f * hard, 0.55f, dust); }
            struckAt = at + Vector3.up * 0.25f; struck = Mathf.Max(struck, 0.4f + 0.9f * hard);
            foreach (var s in sides) { s.Flash = Mathf.Max(s.Flash, 0.12f + 0.4f * hard); s.Struck = 1f; }
            shake = Mathf.Max(shake, 0.02f + 0.24f * hard * hard);
            if (arena.Phase == Phase.Fight) shots.Hit(hard);
        }

        /// <summary>A shout has decided it, or both had the same idea.</summary>
        void Read(Arena arena, Moment m, Vector3 at)
        {
            var what = (Outcome)(int)m.What;
            if (what == Outcome.Slipped || what == Outcome.Braced) { sides[m.Who].Bright = 1f; return; }
            at.y += 0.35f;
            var tone = m.Who >= 0 ? RipLook.Of(arena.Tops[m.Who].Shout) : new Color(1f, 0.71f, 0.18f);
            var front = at + (eye - at).normalized * 0.9f;
            glow.Mote(front, default, 1.25f, 0.35f, 0.6f, tone, RipGlow.Star); glow.Mote(front + (eye - at).normalized * 0.03f, default, 0.85f, 0.3f, 0.55f, Hot, RipGlow.Star); glow.Mote(front + (eye - at).normalized * 0.06f, default, 0.5f, 0.2f, 0.5f, Color.white, RipGlow.Star);
            glow.Mote(at, default, 0.4f, 9f, 0.3f, Color.white, RipGlow.Ring);
            glow.Sparks(at, Vector3.up * 0.2f, 60, 10f, 1.2f, Hot, 1.8f, 0.8f);
            puffs.Burst(at - Vector3.up * 0.2f, 10, 4f, 0.36f, 0.9f, dust, 1.2f);
            struckAt = at; struck = 1.5f; struckColor = Hot;
            shake = Mathf.Max(shake, 0.30f);
            linesAt = at; lines = 1f; flash = 0.5f;
            shots.Strike();
            if (m.Who >= 0) CutIn(m.Who, Of(arena.Tops[m.Who].Shout), Rules.ReadHold + 0.35f);
        }

        void CutIn(int who, Yell yell, float seconds) { cutWho = who; cutYell = yell; cutAge = 0f; cutFor = seconds; }

        // ---------------------------------------------------------------- one frame

        /// <summary>between: how far it is from the step before to the latest, 0 to 1. live: the round is about to begin or has. beat: 0..1 of the music's.</summary>
        public void Update(Arena arena, float between, bool live, float beat, float dt)
        {
            if (arena.Place != place) Enter(arena.Place);
            time += dt; blend = between;
            shake = Mathf.MoveTowards(shake, 0f, dt * (0.35f + shake * 3f));
            struck = Mathf.MoveTowards(struck, 0f, dt * 5f);
            bool fight = arena.Phase >= Phase.Fight, held = fight && arena.Hold > 0f;
            if (!held) woken = -1;
            back = Mathf.MoveTowards(back, held && woken >= 0 ? 0.72f : held && cutYell == Yell.Beast && cutAge < cutFor ? 0.45f : 0f, dt * (held ? 5f : 2.6f));

            glow.Begin();
            for (int p = 0; p < 2; p++)
            {
                var s = sides[p];
                s.Flash = Mathf.MoveTowards(s.Flash, 0f, dt * 4.5f);
                s.Struck = Mathf.MoveTowards(s.Struck, 0f, dt * 2f);
                s.Bright = Mathf.MoveTowards(s.Bright, 0f, dt * 1.2f);
                s.Power += dt; s.Since += dt;
                if (arena.Phase < Phase.Fly) Hold(arena, p, live, dt); else Fight(arena, p, held, dt);
            }
            float slow = held ? dt * 0.3f : dt;
            glow.Fly(slow, ground.Below); puffs.Fly(slow); puffs.Draw();
            Frame(arena, held, live, dt);
            for (int p = 0; p < 2; p++) Person(arena, p, dt);
            Lamps(arena, beat);
            air.Update(glow, time, dt);
            glow.End();
        }

        /// <summary>Whoever is up on the ledge.</summary>
        void Person(Arena arena, int p, float dt)
        {
            var s = sides[p];
            float mood = arena.Phase != Phase.Over ? 0f : arena.Winner == p ? 1f : -1f;
            s.Mood = Mathf.MoveTowards(s.Mood, mood, dt * 3f);
            if (cutAge < cutFor && cutWho == p) { cut.Show(s.Kid, p, cutYell, cutAge, time + p * 5f, RipLook.Sunlight(place), page); return; }
            // Turned to the middle, and a little to whoever looks on.
            var at = ground.Stand(p);
            var turn = Quaternion.Euler(0f, p == 0 ? 138f : -138f, 0f);
            float draws = 0f;
            if (arena.Phase == Phase.Pull && !arena.Seats[p].Pulled && Arena.Needle(arena.Age, out _, out _, out float tight)) draws = 0.35f + 0.65f * tight;
            var look = arena.Phase < Phase.Fly ? eye : arena.Phase == Phase.Over && ending > 1.6f ? eye : s.At + Vector3.up * 0.5f;
            var kid = new Blader
            {
                Yell = s.Yell, Since = s.Since, Pulled = s.Pulled, Draws = draws, Mood = s.Mood, Mirrored = p == 1,
                Eyes = s.Since < 1.5f ? default : Quaternion.Inverse(turn) * (look - at - Vector3.up * (1.05f * KidSize)),
            };
            s.Kid.Show(at, turn, KidSize, time + p * 5f, kid);
        }

        /// <summary>Where a player's mouth is in the picture, 0 to 1 each way from its lower left corner. False: it isn't in it.</summary>
        public bool Mouth(int p, out Vector2 at)
        {
            var v = Cam.WorldToViewportPoint(sides[p].Kid.Mouth);
            at = new Vector2(v.x, v.y);
            return v.z > 0f && v.x > -0.05f && v.x < 1.05f && v.y > 0f && v.y < 1f && !(cutAge < cutFor);
        }
    }
}
