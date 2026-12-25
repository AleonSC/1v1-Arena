using System;
using Cubes.Sim;
using Den;
using Den.Sim;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Cubes
{
    /// <summary>A cube that somebody is in the middle of solving: every so often one of its layers turns. Until it is smashed.</summary>
    sealed class Scramble
    {
        const float Every = 0.36f, Takes = 0.17f;
        readonly System.Random dice;
        readonly Quaternion[] turned = new Quaternion[Puzzle.Pieces];
        int layer = -1;
        float clock, by;

        /// <summary>A layer has just begun to turn. Whoever has heard it takes it back.</summary>
        public bool Clicked;

        public Scramble(int seed)
        {
            dice = new System.Random(seed);
            for (int n = 0; n < turned.Length; n++) turned[n] = Quaternion.identity;
            for (int i = 0; i < 30; i++) { Choose(); Finish(); }
            clock = (float)dice.NextDouble() * Every;
        }

        void Choose()
        {
            int last = layer;
            while (layer == last || layer / 2 == last / 2 && last >= 0) layer = dice.Next(Puzzle.Faces);
            by = dice.Next(4) == 0 ? 180f : dice.Next(2) == 0 ? 90f : -90f;
        }

        bool In(int n) => Vector3.Dot(turned[n] * Puzzle.Cells[n], Puzzle.Way(layer)) > 0.5f;

        void Finish()
        {
            var q = Quaternion.AngleAxis(by, Puzzle.Way(layer));
            for (int n = 0; n < turned.Length; n++) if (In(n)) turned[n] = q * turned[n];
            by = 0f;
        }

        public void Run(float dt)
        {
            clock += dt;
            if (by != 0f) { if (clock > Takes * (Mathf.Abs(by) > 100f ? 1.5f : 1f)) Finish(); }
            else if (clock > Every) { clock = 0f; Choose(); Clicked = true; }
        }

        Quaternion Now => Quaternion.AngleAxis(by * Q.Ease(clock / (Takes * (Mathf.Abs(by) > 100f ? 1.5f : 1f))), Puzzle.Way(layer));

        /// <summary>Where a piece is in the cube, and how it is turned.</summary>
        public void Place(int n, out Vector3 at, out Quaternion turn)
        {
            var q = by != 0f && In(n) ? Now * turned[n] : turned[n];
            at = q * Puzzle.Cells[n] * Rules.Unit;
            turn = q * Puzzle.Turn(n, 0);
        }

        public Quaternion Cap(int face) => by != 0f && face == layer ? Now : Quaternion.identity;
    }

    /// <summary>
    /// One player's side of the table: them, their cube with everything that belongs to it, and their eyes. All of it is in a frame of
    /// their own that stands on the floor where they do: x to their right, z away from them.
    /// </summary>
    public sealed class CubeDesk
    {
        public readonly int Who;
        public readonly Transform Frame;
        public readonly DenKid Kid;
        public readonly Camera Cam;
        public readonly PostFx Fx;
        /// <summary>What their own cursor is on: a piece on the table, a slot of the cube. Or -1.</summary>
        public int OnPiece = -1, OnSlot = -1;
        /// <summary>Whether somebody on this machine plays this side.</summary>
        public bool Mine;
        public float Shake;

        /// <summary>The cube as it is on screen.</summary>
        public Vector3 CubeAt { get; private set; }
        public Quaternion CubeTurn { get; private set; } = Quaternion.identity;

        readonly Transform core, ghost;
        readonly Transform[] caps = new Transform[Puzzle.Faces], pieces = new Transform[Puzzle.Pieces];
        readonly Renderer[] capLooks = new Renderer[Puzzle.Faces], ghosts = new Renderer[2];
        readonly Renderer[][] looks = new Renderer[Puzzle.Pieces][];
        readonly Scramble scramble;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Transform[] ghostModels = new Transform[2];

        // What the picture remembers of every piece: how it came to be where it is, and how it shines.
        readonly Vector3[] from = new Vector3[Puzzle.Pieces];
        readonly Quaternion[] fromTurn = new Quaternion[Puzzle.Pieces];
        readonly (Where, int, int, float)[] was = new (Where, int, int, float)[Puzzle.Pieces];
        readonly float[] since = new float[Puzzle.Pieces], glad = new float[Puzzle.Pieces], sad = new float[Puzzle.Pieces];
        readonly Color[] shone = new Color[Puzzle.Pieces], capShone = new Color[Puzzle.Faces];
        readonly bool[] painted = new bool[Puzzle.Pieces];

        Quaternion view = Puzzle.Held(0);
        Vector3 tip = new Vector3(0.2f, Rules.High + 0.1f, 0.3f);
        Body.Gaze gaze;
        float lefty, capGlow;
        bool wantLeft, placed;

        public CubeDesk(Transform parent, int who, int seed)
        {
            Who = who;
            Frame = new GameObject(who == 0 ? "Red's side" : "Blue's side").transform;
            Frame.SetParent(parent, false);
            Frame.localPosition = new Vector3(who == 0 ? -Rules.Middle : Rules.Middle, 0f, 0f);
            Frame.localRotation = Quaternion.Euler(0f, who == 0 ? 90f : -90f, 0f);

            Kid = new DenKid(Frame, "Player " + (who + 1));
            Kid.Dress(GameManager.Dressed(who));
            Kid.Hide(Make.PrivateLayer(1 - who)); // only the other one sees more of them than their arms

            core = CubeLook.Put("Core", Frame, (r, part) =>
            {
                if (!part.StartsWith("Cap")) return;
                int f = part[3] - '0';
                capLooks[f] = r;
            });
            for (int f = 0; f < caps.Length; f++)
            {
                caps[f] = new GameObject("Cap " + f).transform;
                caps[f].SetParent(core, false);
                if (capLooks[f] != null) capLooks[f].transform.SetParent(caps[f], true);
            }
            for (int n = 0; n < pieces.Length; n++)
            {
                pieces[n] = CubeLook.Put(n < Puzzle.Corners ? "Corner" : "Edge", Frame);
                looks[n] = pieces[n].GetComponentsInChildren<Renderer>(true);
                was[n] = ((Where)(-1), 0, 0, 0f);
            }
            ghost = new GameObject("Where it would go").transform;
            ghost.SetParent(Frame, false);
            for (int k = 0; k < 2; k++)
            {
                ghostModels[k] = CubeLook.Put(k == 0 ? "Corner" : "Edge", ghost, (r, part) =>
                {
                    r.sharedMaterial = CubeLook.Ghost();
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    r.gameObject.layer = Make.PrivateLayer(who); // nobody else's business
                });
                ghosts[k] = ghostModels[k].GetComponentInChildren<Renderer>(true);
            }
            ghost.gameObject.SetActive(false);
            scramble = new Scramble(seed);

            Cam = Make.Cam(Frame, "Eyes " + (who + 1), new Color(0.80f, 0.90f, 1f));
            Cam.gameObject.AddComponent<PlayerView>().Player = who;
            Cam.gameObject.AddComponent<CubeEyes>();
            Cam.nearClipPlane = 0.03f;
            Cam.farClipPlane = 25f;
            Cam.cullingMask = ~(1 << Make.PrivateLayer(1 - who));
            Fx = Cam.GetComponent<PostFx>();
            Fx.Set(0.45f, 0.95f, 0.30f, 1.08f, 0.20f);
            Fx.Occlusion = 0.45f;
        }

        /// <summary>True once for every turn of a layer before the smash.</summary>
        public bool Clicked() { bool c = scramble.Clicked; scramble.Clicked = false; return c; }

        /// <summary>What they see, for their cursor: as it was drawn last, but without the shaking.</summary>
        public Sight Sight => new Sight { Gaze = gaze, Aspect = Cam.aspect, Cube = CubeAt, Turn = CubeTurn };
        /// <summary>A piece, in the room.</summary>
        public Vector3 PieceAt(int n) => pieces[n].position;

        // ---------------------------------------------------------------- what happens

        public void Glad(int n) => glad[n] = 1f;
        public void Sad(int n) => sad[n] = 1f;
        public void SadAll() { for (int n = 0; n < sad.Length; n++) sad[n] = Mathf.Max(sad[n], 0.5f); }

        // ---------------------------------------------------------------- a frame

        static float Toward(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);

        /// <summary>time: any clock. thumped: seconds since a fist last came down. hit: since the other's did, and they weren't holding on. face: the other's, in the room.</summary>
        public void Update(Table table, float time, float dt, float thumped, float hit, Vector3 face)
        {
            var side = table.Sides[Who];
            float t = time + Who * 1.7f;
            if (table.Clock <= 0f) scramble.Run(dt);
            view = Quaternion.Slerp(view, Puzzle.Held(side.Hand.View), Toward(15f, dt));
            CubeAt = Body.Cube(table, Who, t, view, thumped, out Quaternion turn);
            CubeTurn = turn;
            core.localPosition = CubeAt;
            core.localRotation = turn;
            for (int f = 0; f < caps.Length; f++) caps[f].localRotation = table.Phase == Phase.Smash ? scramble.Cap(f) : Quaternion.identity;

            // Their busy hand. Whichever is nearer, so that no arm lies across everything.
            var to = new Vector3(side.Hand.At.x, Rules.High + side.Hand.High, side.Hand.At.y);
            tip = Vector3.Lerp(tip, to, Toward(Mine ? 26f : 13f, dt));
            if (to.x < -0.11f) wantLeft = true; else if (to.x > 0.03f) wantLeft = false;
            lefty = Mathf.MoveTowards(lefty, wantLeft ? 1f : 0f, dt * 5.5f);
            Cuber body = Body.Do(table, Who, t, CubeAt, tip, Frame.InverseTransformPoint(face), hit, Q.Ease(lefty));
            Kid.Show(body);

            Pieces(table, side, body, dt);
            Ghost(side);
            Caps(side, time, dt);
        }

        void Pieces(Table table, Side side, in Cuber body, float dt)
        {
            for (int n = 0; n < pieces.Length; n++)
            {
                ref var p = ref side.Pieces[n];
                Vector3 at; Quaternion turn;
                switch (p.Where)
                {
                    case Where.Whole:
                        scramble.Place(n, out at, out turn);
                        at = CubeAt + CubeTurn * at; turn = CubeTurn * turn;
                        break;
                    case Where.Loose:
                        at = Table.Path(p, table.Clock, out float tumble) + Vector3.up * Rules.High;
                        turn = Puzzle.Rest(n, p.Twist, p.Yaw);
                        if (tumble > 0f) turn = Quaternion.AngleAxis(tumble * (p.Long > 0.4f ? 760f : 60f) * (n % 2 == 0 ? 1f : -1f), new Vector3(0.6f, 0.3f * (n % 3 - 1), 0.74f)) * turn;
                        break;
                    case Where.Held:
                        at = Vector3.Lerp(body.TipR, body.TipL, Q.Ease(lefty)) + new Vector3(-0.004f * (1f - 2f * lefty), -0.012f, 0.016f);
                        turn = Puzzle.Rest(n, side.Hand.Twist, 0f);
                        if (Mine && OnSlot >= 0 && table.Able(Who)) turn = CubeTurn * Puzzle.Turn(OnSlot, side.Hand.Twist);
                        // Both hands on the cube, or one in the air: the piece goes with the one that has the cube.
                        float away = Mathf.Max(body.Pound, Mathf.Min(body.Left, body.Right));
                        at = Vector3.Lerp(at, CubeAt + new Vector3(body.Pound > 0f || lefty > 0.5f ? -0.10f : 0.10f, 0.055f, -0.075f), away);
                        break;
                    default:
                        at = CubeAt + CubeTurn * (Puzzle.Cells[p.Slot] * Rules.Unit);
                        turn = CubeTurn * Puzzle.Turn(p.Slot, p.Twist);
                        if (!side.IsRight(n)) // it doesn't sit tight
                        {
                            at += CubeTurn * (Puzzle.Cells[p.Slot].normalized * 0.007f);
                            turn = CubeTurn * Quaternion.AngleAxis(6f + sad[n] * 14f * Mathf.Sin(since[n] * 38f), Puzzle.Cells[p.Slot]) * Puzzle.Turn(p.Slot, p.Twist);
                        }
                        break;
                }

                // From wherever it was to where it belongs now, without a jump.
                var now = (p.Where, p.Where == Where.Fitted ? p.Slot : 0, p.Where == Where.Fitted ? p.Twist : 0, p.Where == Where.Loose ? p.Left : 0f);
                if (now != was[n])
                {
                    if (placed) { from[n] = pieces[n].localPosition; fromTurn[n] = pieces[n].localRotation; since[n] = 0f; }
                    else since[n] = 9f;
                    was[n] = now;
                }
                since[n] += dt;
                if (p.Where == Where.Held)
                {
                    float k = placed ? Toward(24f, dt) : 1f;
                    at = Vector3.Lerp(pieces[n].localPosition, at, k); turn = Quaternion.Slerp(pieces[n].localRotation, turn, k);
                }
                else
                {
                    float k = since[n] / (p.Where == Where.Fitted ? 0.09f : 0.13f);
                    if (k < 1f) { k = Q.Ease(k); at = Vector3.Lerp(from[n], at, k); turn = Quaternion.Slerp(fromTurn[n], turn, k); }
                }
                pieces[n].localPosition = at;
                pieces[n].localRotation = turn;

                glad[n] = Mathf.MoveTowards(glad[n], 0f, dt * 2.2f);
                sad[n] = Mathf.MoveTowards(sad[n], 0f, dt * 1.8f);
                var shine = new Color(1f, 0.86f, 0.5f) * (glad[n] * glad[n] * 1.1f) + new Color(0.8f, 0.05f, 0.03f) * (sad[n] * 0.7f);
                shine.a = 1f;
                bool pointed = Mine && (n == OnPiece || p.Where == Where.Fitted && side.Held < 0 && p.Slot == OnSlot);
                if (pointed) shine += new Color(0.24f, 0.24f, 0.22f);
                if (painted[n] && (Vector4)shine == (Vector4)shone[n]) continue;
                painted[n] = true; shone[n] = shine;
                foreach (var r in looks[n]) CubeLook.Paint(r, block, n, shine);
            }
            placed = true;
        }

        /// <summary>The piece in their hand, already in the slot they point at.</summary>
        void Ghost(Side side)
        {
            bool on = Mine && side.Held >= 0 && OnSlot >= 0;
            if (ghost.gameObject.activeSelf != on) ghost.gameObject.SetActive(on);
            if (!on) return;
            ghost.localPosition = CubeAt + CubeTurn * (Puzzle.Cells[OnSlot] * Rules.Unit);
            ghost.localRotation = CubeTurn * Puzzle.Turn(OnSlot, side.Hand.Twist);
            int kind = side.Held < Puzzle.Corners ? 0 : 1;
            for (int k = 0; k < 2; k++) ghostModels[k].gameObject.SetActive(k == kind);
            if (ghosts[kind] != null) CubeLook.Paint(ghosts[kind], block, side.Held, new Color(1f, 1f, 1f, 0.42f + 0.12f * Mathf.Sin(Time.time * 7f)));
        }

        /// <summary>The middles with a colour of the piece in their hand light up: it goes where those meet.</summary>
        void Caps(Side side, float time, float dt)
        {
            capGlow = Mathf.MoveTowards(capGlow, Mine && side.Held >= 0 ? 1f : 0f, dt * 4f);
            for (int f = 0; f < caps.Length; f++)
            {
                bool one = side.Held >= 0 && Array.IndexOf(Puzzle.On[side.Held], f) >= 0;
                var shine = one ? new Color(0.5f, 0.5f, 0.46f) * (capGlow * (0.55f + 0.45f * Mathf.Sin(time * 5f))) : Color.clear;
                shine.a = 1f;
                if (capLooks[f] == null || (Vector4)shine == (Vector4)capShone[f]) continue;
                capShone[f] = shine;
                CubeLook.Paint(capLooks[f], block, -1, shine);
            }
        }

        /// <summary>Their eyes, after everything else has moved.</summary>
        public void Look(Table table, float time, float dt)
        {
            var to = Body.Eye(table, Who, Cam.aspect);
            gaze = placed && gaze.Wide > 0f ? Body.Gaze.Mix(gaze, to, Toward(13f, dt)) : to;
            Shake = Mathf.MoveTowards(Shake, 0f, dt * (0.6f + Shake * 3f));
            float N(float seed) => Mathf.PerlinNoise(time * 24f, seed) * 2f - 1f;
            float s = Shake * Shake;
            Cam.transform.localPosition = gaze.At + new Vector3(N(1.3f), N(4.7f), N(8.1f)) * (0.035f * s);
            Cam.transform.localRotation = Quaternion.Euler(gaze.Down + N(2.9f) * 5f * s, N(6.2f) * 4f * s, N(9.4f) * 5f * s);
            Cam.fieldOfView = gaze.Wide;
        }
    }
}
