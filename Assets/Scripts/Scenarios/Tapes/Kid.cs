using Tapes.Sim;
using UnityEngine;

namespace Tapes
{
    /// <summary>
    /// One of the two kids, moving. Every picture their skin is put anew over the bones, which go where KidPose says; what is left of the
    /// last thing they did fades out of it, so that nothing jumps. Landings, hair and shirt tails swing on springs.
    /// </summary>
    public sealed class Kid
    {
        const int Hips = (int)Bone.Hips, Chest = (int)Bone.Chest, Head = (int)Bone.Head, TailA = (int)Bone.TailA, TailB = (int)Bone.TailB, Bones = (int)Bone.Count;

        readonly KidLook.Body body;
        readonly Mesh mesh;
        readonly MeshRenderer skin;
        readonly Material paint;
        readonly Vector3[] at, normals, places = new Vector3[Bones];
        readonly Quaternion[] turns = new Quaternion[Bones];
        public readonly int Who;
        public readonly bool Ghost;

        KidPose shown, left;     // how they stood last, and what is left of that
        float leftFor, leftK;
        int key = -1, odd, face;
        bool started;
        Quaternion over = Quaternion.identity;
        float tumble, tumbleLeft; // degrees round, and how much of it is to be undone after a landing
        Vector3 axis = Vector3.right;
        Frame last;
        float time, lean, squash, squashing, blink = 2f, grin;
        // What hangs off them
        Vector3 a, b, wasA, wasB; bool hangs;

        /// <summary>Where their eyes are, for a camera held in front of them.</summary>
        public Vector3 Eye { get; private set; }
        public Vector3 Top { get; private set; }
        public Vector3 Middle { get; private set; }
        public Vector3 Place(Bone bone) => places[(int)bone];
        public Quaternion Turn(Bone bone) => turns[(int)bone];

        public Kid(Transform parent, int who, bool ghost)
        {
            Who = who; Ghost = ghost; body = KidLook.Of(who); time = who * 3.7f;
            mesh = new Mesh { name = "Kid " + who, hideFlags = HideFlags.DontSave }; mesh.MarkDynamic();
            at = new Vector3[body.Corners.Length]; normals = new Vector3[at.Length];
            for (int i = 0; i < Bones; i++) { places[i] = body.Rest[i]; turns[i] = Quaternion.identity; }
            Skin();
            mesh.SetColors(body.Colors); mesh.SetUVs(0, body.Uv); mesh.SetTriangles(body.Triangles, 0);
            paint = TapesLook.Paint(ghost ? "TapeGhost" : "TapeSolid"); paint.SetTexture(TapesLook.Main, body.Paint);
            if (ghost) { paint.SetFloat(TapesLook.Test, (float)UnityEngine.Rendering.CompareFunction.LessEqual); paint.SetVector(TapesLook.Tint, TapesLook.Team[who]); }
            skin = Shape.Hang(parent, (ghost ? "Ghost " : "Kid ") + who, mesh, paint, !ghost);
        }

        public void Destroy() { Object.Destroy(mesh); Object.Destroy(paint); }

        /// <summary>How much of them there is, 0 to 1.</summary>
        public float Seen
        {
            set
            {
                bool on = value > 0.02f;
                if (skin.enabled != on) skin.enabled = on;
                if (Ghost) { var c = TapesLook.Team[Who]; paint.SetVector(TapesLook.Tint, new Vector4(c.r, c.g, c.b, value)); }
                else there = value;
            }
        }
        float there = 1f;

        /// <summary>They are somewhere else all of a sudden: nothing of before is left.</summary>
        public void Forget() { started = false; hangs = false; key = -1; }

        /// <summary>Something nice happened.</summary>
        public void Grin(float seconds) => grin = Mathf.Max(grin, seconds);

        static int KeyOf(in Frame f, Act act) => act != Act.None ? 100 + (int)act : f.Flip >= 0f && f.Mode != Mode.Roll ? 50 + (int)f.FlipKind : (int)f.Mode;

        public void Move(in Frame f, Act act, float dt)
        {
            time += dt; grin -= dt;
            if (started && (f.At - last.At).sqrMagnitude > 9f) Forget();
            if (!started) last = f;

            // Into the bend, by how fast they turn
            float bend = dt > 0.0001f ? Mathf.DeltaAngle(last.Yaw * Mathf.Rad2Deg, f.Yaw * Mathf.Rad2Deg) / dt : 0f;
            lean += (Mathf.Clamp(bend * f.Speed * 0.012f, -20f, 20f) - lean) * (1f - Mathf.Exp(-9f * dt));

            // A new thing: what they looked like is put on top of it and fades
            int now = KeyOf(f, act);
            if (now != key && started) { odd++; }
            var want = KidPose.Of(f, act, time, lean, odd);
            if (now != key)
            {
                if (started) { left = KidPose.Less(shown, want); leftFor = 0f; leftK = Haste(now); }
                else leftFor = 99f;
                if (started && last.Mode == Mode.Air && (f.Mode == Mode.Run || f.Mode == Mode.Roll) && act == Act.None) squashing -= Mathf.Clamp(-last.Vel.y * 0.16f, 0.3f, 1.9f);
                key = now;
            }
            leftFor += dt;
            float k = leftFor * leftK, rest = leftFor > 1.5f ? 0f : (1f + k) * Mathf.Exp(-k); // no jolt at the start of it
            shown = rest > 0.001f ? KidPose.Plus(want, left, rest) : want;

            // Knees give on a landing, and push back
            for (float t = dt; t > 0f; t -= 0.008f) { float h = Mathf.Min(t, 0.008f); squashing += (-squash * 420f - squashing * 24f) * h; squash += squashing * h; }
            squash = Mathf.Clamp(squash, -0.26f, 0.06f);
            shown.Hips.y += squash; shown.ChestTurn.x -= squash * 95f; shown.HeadTurn.x += squash * 50f;

            // Head over heels
            float round = 0f;
            if (f.Mode == Mode.Roll) { float q = Mathf.Clamp01(f.Since / Rules.RollFor); round = 360f * (q * 0.35f + 0.65f * q * q * (3f - 2f * q)); axis = new Vector3(1f, 0f, f.Side < 0 ? 0.35f : -0.35f).normalized; }
            else if (f.Flip >= 0f && f.Mode != Mode.Bail)
            {
                float q = Mathf.Clamp01(f.Flip); round = 360f * (q * 0.45f + 0.55f * q * q * (3f - 2f * q));
                if (f.FlipKind == Kind.SideFlip) axis = new Vector3(0f, 0f, f.Side < 0 ? 1f : -1f); else { axis = Vector3.right; if (f.FlipKind != Kind.FrontFlip) round = -round; }
            }
            if (round != 0f) { tumble = round; tumbleLeft = 1f; }
            else if (tumbleLeft > 0f) { tumbleLeft = Mathf.Max(0f, tumbleLeft - dt * 6f); round = Mathf.DeltaAngle(0f, tumble) * tumbleLeft * tumbleLeft; }
            over = Quaternion.AngleAxis(round, axis);

            Bend(f, f.Mode == Mode.Roll);
            Hang(f, dt);
            Skin();
            Look(f, act, dt);
            last = f; started = true;
        }

        /// <summary>How quickly they get into it.</summary>
        static float Haste(int key) => key >= 100 ? 9f : key >= 50 ? 26f : (Mode)key switch { Mode.Run => 17f, Mode.Air => 20f, Mode.Slide => 22f, Mode.Vault => 34f, Mode.Mantle => 30f, Mode.Up => 26f, Mode.Wall => 24f, Mode.Rail => 18f, Mode.Roll => 34f, _ => 26f };

        void Look(in Frame f, Act act, float dt)
        {
            if ((blink -= dt) < -0.11f) blink = 1.4f + 2.6f * Mathf.Repeat(time * 7.31f, 1f);
            int want = shown.Face; if (grin > 0f && want != 4) want = 3;
            if (want == 0 && blink < 0f) want = 1;
            face = want;
            if (!Ghost) paint.SetVector(TapesLook.Face, new Vector4(face * KidLook.NextFace, there, 0f, 0f));
        }

        // ================================================================ bones

        /// <summary>Two bones from one place to another. pole: where the joint between them goes. ahead: which way the front of the bones looks, seen from the joint.</summary>
        void Limb(int first, Vector3 from, Vector3 to, float one, float two, Vector3 pole, float ahead)
        {
            Vector3 way = to - from; float far = Mathf.Clamp(way.magnitude, 0.05f, (one + two) * 0.9995f); way = way.sqrMagnitude > 1e-8f ? way.normalized : Vector3.down; to = from + way * far;
            pole -= way * Vector3.Dot(pole, way); pole = pole.sqrMagnitude > 1e-6f ? pole.normalized : Vector3.Cross(way, Vector3.right).normalized;
            float x = (one * one - two * two + far * far) / (2f * far), y = Mathf.Sqrt(Mathf.Max(0f, one * one - x * x));
            Vector3 joint = from + way * x + pole * y;
            places[first] = from; places[first + 1] = joint; places[first + 2] = to;
            turns[first] = Along(joint - from, pole * ahead); turns[first + 1] = Along(to - joint, pole * ahead);
        }
        /// <summary>Hanging down that way, with the front to there.</summary>
        static Quaternion Along(Vector3 down, Vector3 front) { down = down.normalized; front -= down * Vector3.Dot(front, down); return Quaternion.LookRotation(front.sqrMagnitude > 1e-8f ? front.normalized : Vector3.forward, -down); }

        void Bend(in Frame f, bool low)
        {
            var root = Quaternion.Euler(0f, f.Yaw * Mathf.Rad2Deg, 0f);
            ref var p = ref shown;
            places[Hips] = p.Hips; turns[Hips] = Quaternion.Euler(p.HipsTurn);
            places[Chest] = p.Hips + turns[Hips] * new Vector3(0f, body.Rest[Chest].y - body.Rest[Hips].y, 0f); turns[Chest] = turns[Hips] * Quaternion.Euler(p.ChestTurn);
            places[Head] = places[Chest] + turns[Chest] * new Vector3(0f, body.Rest[Head].y - body.Rest[Chest].y, 0f); turns[Head] = turns[Chest] * Quaternion.Euler(p.HeadTurn);
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? 1f : -1f; int arm = (int)Bone.ArmR + s * 3, leg = (int)Bone.LegR + s * 3;
                ref var hand = ref (s == 0 ? ref p.HandR : ref p.HandL); ref var foot = ref (s == 0 ? ref p.FootR : ref p.FootL);
                Vector3 shoulder = places[Chest] + turns[Chest] * (body.Rest[arm] - body.Rest[Chest]), want = shoulder + turns[Chest] * hand.At;
                if (hand.Fixed > 0f) want = Vector3.Lerp(want, hand.At, hand.Fixed);
                Limb(arm, shoulder, want, KidLook.Upper, KidLook.Lower, turns[Chest] * new Vector3(side * hand.Out, -0.45f, -0.75f), -1f);
                turns[arm + 2] = turns[arm + 1] * Quaternion.Euler(hand.Pitch, 0f, hand.Roll * 0.3f);
                Vector3 hip = places[Hips] + turns[Hips] * (body.Rest[leg] - body.Rest[Hips]);
                Limb(leg, hip, foot.At, KidLook.Thigh, KidLook.Shin, turns[Hips] * new Vector3(side * foot.Out, 0.05f, 1f), 1f);
                turns[leg + 2] = Quaternion.Euler(0f, p.HipsTurn.y * 0.6f + side * 6f, 0f) * Quaternion.Euler(foot.Pitch, 0f, foot.Roll);
            }
            // And all of it round, and to where they are
            var about = new Vector3(0f, low ? 0.40f : 0.82f, 0f); var all = root * over;
            for (int i = 0; i < Bones; i++) { places[i] = f.At + root * (about + over * (places[i] - about)); turns[i] = all * turns[i]; }
            Eye = places[Head] + turns[Head] * new Vector3(0f, 0.17f, 0.24f); Top = places[Head] + turns[Head] * new Vector3(0f, 0.5f, 0f); Middle = places[Chest];
        }

        /// <summary>The shirt round the waist, or the ponytail: two short pieces that swing.</summary>
        void Hang(in Frame f, float dt)
        {
            int holds = Who == 0 ? Hips : Head;
            Vector3 one = body.Rest[TailB] - body.Rest[TailA], two = Who == 0 ? new Vector3(0f, -0.15f, -0.01f) : new Vector3(0f, -0.17f, 0f);
            Vector3 root = places[holds] + turns[holds] * (body.Rest[TailA] - body.Rest[holds]), stillA = root + turns[holds] * one, stillB = stillA + turns[holds] * two;
            if (!hangs || (a - root).sqrMagnitude > 4f) { a = wasA = stillA; b = wasB = stillB; hangs = true; }
            float left = Mathf.Min(dt, 0.1f), wind = f.Speed * 0.35f;
            while (left > 1e-5f)
            {
                float h = Mathf.Min(left, 1f / 120f); left -= h;
                Vector3 blow = new Vector3(Mathf.Sin(time * 23f) * wind, -7f + Mathf.Sin(time * 31f + 1f) * wind, Mathf.Cos(time * 19f) * wind); // cloth is light: it falls slowly and flutters
                Vector3 va = (a - wasA) * (1f - 5.5f * h), vb = (b - wasB) * (1f - 4.5f * h);
                wasA = a; wasB = b;
                a += va + blow * (h * h) + (stillA - a) * (70f * h * h); b += vb + blow * (h * h) + (stillB - b) * (26f * h * h);
                a = root + (a - root).normalized * one.magnitude;
                Out(ref a, holds, root); b = a + (b - a).normalized * two.magnitude; Out(ref b, holds, root);
                b = a + (b - a).normalized * two.magnitude;
            }
            places[TailA] = root; places[TailB] = a;
            turns[TailA] = Quaternion.FromToRotation(turns[holds] * one, a - root) * turns[holds];
            turns[TailB] = Quaternion.FromToRotation(turns[holds] * two, b - a) * turns[holds];
        }
        /// <summary>Not into whoever wears it.</summary>
        void Out(ref Vector3 p, int holds, Vector3 root) { Vector3 back = turns[holds] * Vector3.back; float d = Vector3.Dot(p - root, back); float least = Who == 0 ? 0f : -0.01f; if (d < least) p += back * (least - d); }

        // ================================================================ skin

        void Skin()
        {
            var corners = body.Corners;
            Vector3 low = Vector3.one * 1e9f, high = -low;
            for (int i = 0; i < corners.Length; i++)
            {
                ref var c = ref corners[i];
                Vector3 p = places[c.A] + turns[c.A] * c.AtA, n = turns[c.A] * c.Normal;
                if (c.W > 0f) { p = Vector3.LerpUnclamped(p, places[c.B] + turns[c.B] * c.AtB, c.W); n = Vector3.LerpUnclamped(n, turns[c.B] * c.Normal, c.W); }
                at[i] = p; normals[i] = n;
                low = Vector3.Min(low, p); high = Vector3.Max(high, p);
            }
            mesh.SetVertices(at); mesh.SetNormals(normals);
            mesh.bounds = new Bounds((low + high) * 0.5f, high - low + Vector3.one * 0.6f);
        }
    }
}
