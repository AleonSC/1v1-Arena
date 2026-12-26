using Loops.Sim;
using UnityEngine;

namespace Loops
{
    /// <summary>
    /// Somebody, drawn. They move smoothly, but their limbs are only drawn anew 15 times a second, the older ones less often still.
    /// How much of a drawing they are depends on how old they are: see LoopsSuit.shader.
    /// </summary>
    public sealed class LoopsBody
    {
        const float Redrawn = 1f / 15f;
        static readonly int bones = Shader.PropertyToID("_Bones"), lie = Shader.PropertyToID("_Lies"), age = Shader.PropertyToID("_Age"), number = Shader.PropertyToID("_Number"), gone = Shader.PropertyToID("_Gone"), glow = Shader.PropertyToID("_Glow"), tint = Shader.PropertyToID("_Tint"), over = Shader.PropertyToID("_Over"), keep = Shader.PropertyToID("_Keep");

        readonly Renderer suit, pencil;
        readonly Material fill, line;
        readonly Matrix4x4[] bent = new Matrix4x4[Figure.Bones];
        public readonly Figure Figure = new Figure();
        public readonly int Who;
        readonly float own; // so that they don't all breathe together

        Shape now, was;
        float drawn = 99f, blend = 1f, lit;
        Act last;
        bool placed;

        /// <summary>Where they stand, and which way they face, for shadows and cameras.</summary>
        public Vector3 Root { get; private set; }
        public float Yaw { get; private set; }
        public bool Seen { get; private set; }
        public float Gone { get; private set; }

        public LoopsBody(Transform parent, int who, string name)
        {
            Who = who;
            own = (name.GetHashCode() & 1023) / 53f;
            fill = LoopsLook.New("LoopsSuit"); line = LoopsLook.New("LoopsPencil");
            fill.SetTexture("_Digits", LoopsLook.Digits);
            fill.SetColor(tint, LoopsLook.Whose(who)); line.SetColor(tint, LoopsLook.Whose(who));
            suit = LoopsLook.Body(name, parent, LoopsLook.Suit(out var lies), fill);
            pencil = LoopsLook.Body(name + ", pencil", parent, LoopsLook.Pencil(), line);
            fill.SetMatrix(lie, lies);
            var all = new Bounds(Vector3.zero, Vector3.one * 4000f); // the shader puts it where it belongs
            suit.bounds = all; pencil.bounds = all;
            Hide();
        }

        public void Free() { if (fill != null) Object.Destroy(fill); if (line != null) Object.Destroy(line); }

        /// <summary>They start anew somewhere: nothing to blend from.</summary>
        public void Jump() { placed = false; drawn = 99f; }
        public void Hide() { Seen = false; LoopsLook.Show(suit, false); LoopsLook.Show(pencil, false); }
        /// <summary>Lights up for a moment.</summary>
        public void Flash(float much = 1f) => lit = Mathf.Max(lit, much);

        /// <summary>How they look: which loop they are from, how old that is, and how much of them has been rubbed out.</summary>
        void Look(int from, float old, float rubbed, float dt)
        {
            Gone = rubbed;
            lit = Mathf.MoveTowards(lit, 0f, dt * 3.5f);
            Seen = rubbed < 1f;
            Figure.Bend(bent);
            bool drawnIn = Seen, lines = Seen && (old > 2.6f || rubbed > 0f);
            LoopsLook.Show(suit, drawnIn); LoopsLook.Show(pencil, lines);
            // The newest first: a sketch may cover a finished drawing, but not hide it
            int place = Mathf.Clamp(Mathf.RoundToInt(old * 2f), 0, 20) * 2 + Who;
            fill.SetFloat(over, old < 0.01f ? 8f : 6f); fill.SetFloat(keep, old < 0.01f ? 2f : 0f); line.SetFloat(over, old < 0.01f ? 8f : 6f); // always and replace, or not equal and keep
            fill.renderQueue = LoopsLook.SelfQueue + place; line.renderQueue = LoopsLook.PencilQueue + place;
            fill.SetFloat(age, old); fill.SetFloat(number, from); fill.SetFloat(gone, rubbed); fill.SetFloat(glow, lit); fill.SetMatrixArray(bones, bent);
            if (!lines) return;
            line.SetFloat(age, old); line.SetFloat(gone, rubbed); line.SetFloat(glow, lit); line.SetMatrixArray(bones, bent);
        }

        /// <summary>Puts them somewhere in a pose, for the ending and pictures.</summary>
        public void Pose(in Shape s, Vector3 at, float yaw, int from, float old, float rubbed, float dt)
        {
            Root = at; Yaw = yaw;
            Figure.Take(s, at, Quaternion.Euler(0f, yaw, 0f));
            Look(from, old, rubbed, dt);
        }

        /// <summary>
        /// One picture of a moment of theirs. fast: metres a second and which way; floats: how much gravity is off, 0 to 1; ship: what they
        /// have hold of is there; pale: how much of them hasn't been drawn yet.
        /// </summary>
        public void Draw(in Moment m, Vector2 fast, float floats, LoopsShip ship, int from, float old, float time, float dt, float pale = 0f)
        {
            if (!m.Here) { Hide(); return; }
            float rubbed = m.Act == Act.Gone ? Mathf.Clamp01(m.Since / 0.75f) : m.Act == Act.Drop ? Poses.Smooth(1.0f, 1.35f, m.Since) : pale;
            if (rubbed >= 1f) { Hide(); return; }
            Vector3 at = new Vector3(m.At.x, LoopsShip.Floor(m.At), m.At.y);
            float yaw = m.Yaw;

            // ---- What they do with themselves
            var act = m.Act;
            if (act != last || !placed) { was = now; blend = placed ? 0f : 1f; last = act; drawn = 99f; }
            float speed = fast.magnitude, go = Mathf.Clamp01(speed / Rules.Speed);
            float way = speed > 0.3f ? Mathf.DeltaAngle(yaw, Mathf.Atan2(fast.x, fast.y) * Mathf.Rad2Deg) : 0f;
            drawn += Mathf.Abs(dt);
            if (drawn >= Redrawn * (old > 3f ? 1.5f : 1f))
            {
                drawn = 0f;
                now = Think(m, go, way, floats, time + own);
            }
            blend = Mathf.MoveTowards(blend, 1f, Mathf.Abs(dt) * (act == Act.Shove || act == Act.Down ? 16f : 8f));
            placed = true;
            var shape = Shape.Mix(was, now, Poses.Smooth(0f, 1f, blend));

            // ---- Where that is
            Vector3 up = Vector3.zero;
            if (floats > 0f && act != Act.Hold && act != Act.Down) up.y = floats * (0.34f + 0.14f * Mathf.Sin(time * 1.3f + own * 3f));
            if (act == Act.Fall)
            {
                // Down past the edge, then a hand comes up, then the rest
                float t = m.Since;
                float edge = Deck.GapFrom + 0.24f, z = Mathf.Lerp(m.Began.y, edge, Poses.Smooth(0.55f, 1.0f, t));
                float y = t < 0.8f ? -9.5f * Mathf.Max(0f, t - 0.10f) * Mathf.Max(0f, t - 0.10f) : Mathf.Lerp(-3.6f, -1.86f, Poses.Smooth(0.85f, 1.25f, t));
                if (t > 1.45f) { float k = Poses.Smooth(1.45f, 2.15f, t); y = Mathf.Lerp(-1.86f, 0f, k); z = Mathf.Lerp(edge, Deck.GapFrom - 0.75f, Poses.Smooth(1.75f, 2.3f, t)); }
                at = new Vector3(m.Began.x, y, z);
                yaw = t > 0.8f ? 180f : yaw;
            }
            else if (act == Act.Drop)
            {
                float t = Mathf.Max(0f, m.Since - 0.62f);
                up.y -= 8.5f * t * t;
            }
            else if (act == Act.Hold && m.Station >= 0)
            {
                // Half a step back, to make room for their arms
                var kind = Deck.KindOf(m.Station);
                float step = Mathf.Clamp01(m.Since * 6f);
                if (kind == Kind.Wheel) at.z -= 0.16f * step;
                if (kind == Kind.Lever) at.x -= Deck.Sign(Deck.SideOf(m.Station)) * 0.24f * step;
            }
            else if (act == Act.Out) up.y += 0.35f * Poses.Smooth(0f, 0.3f, m.Since);
            Root = at; Yaw = yaw;
            var facing = Quaternion.Euler(0f, yaw, 0f);
            Figure.Take(shape, at + up, facing);
            if (floats > 0f && act != Act.Hold) Figure.Tilt(Quaternion.Euler(9f * floats * Mathf.Sin(time * 0.9f + own), 0f, 12f * floats * Mathf.Sin(time * 0.7f + own * 2f)), Figure.At[Figure.Hips]);

            if (act == Act.Down)
            {
                // Off their feet, along the floor on their back, and up again
                float t = m.Since, k = Poses.Smooth(0f, 0.24f, t) * (1f - Poses.Smooth(1.05f, 1.42f, t));
                Vector3 to = new Vector3(m.Way.x, 0f, m.Way.y);
                to = to.sqrMagnitude > 0.01f ? to.normalized : facing * Vector3.back;
                var over = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, to), k * 0.96f);
                Figure.Tilt(over, at);
                float hop = 0.55f * 4f * Mathf.Clamp01(t / 0.38f) * (1f - Mathf.Clamp01(t / 0.38f));
                Figure.Move(new Vector3(0f, 0.17f * k + hop + floats * 0.4f * k, 0f) - to * 0.9f * k);
            }
            else if (act == Act.Hold && m.Station >= 0) Hold(m, facing, ship);
            else if (act == Act.Fall && m.Since > 1.05f)
            {
                float hold = Poses.Smooth(1.05f, 1.2f, m.Since) * (1f - Poses.Smooth(1.95f, 2.15f, m.Since));
                for (int h = 0; h < 2; h++) Figure.Reach(h == 1, new Vector3(at.x + (h == 1 ? -0.24f : 0.24f), 0.05f, Deck.GapFrom - 0.05f), new Vector3(h == 1 ? -1f : 1f, 0.2f, 0.6f), hold);
            }
            Look(from, old, rubbed, Mathf.Abs(dt));
        }

        /// <summary>Hands go where the thing is.</summary>
        void Hold(in Moment m, Quaternion facing, LoopsShip ship)
        {
            float grip = Poses.Smooth(0f, 0.16f, m.Since);
            Vector3 right = facing * Vector3.right;
            switch (Deck.KindOf(m.Station))
            {
                case Kind.Lever:
                {
                    Vector3 bar = ship.Handle(Deck.SideOf(m.Station));
                    float side = m.Slot == 0 ? 0f : (Deck.At(m.Station, m.Slot).y - Deck.LeverZ) * 0.30f;
                    for (int h = 0; h < 2; h++) Figure.Reach(h == 1, bar + new Vector3(0f, 0f, side) + right * (h == 1 ? 0.09f : -0.09f) - Figure.Turn[Figure.Chest] * Vector3.forward * 0.05f, right * (h == 1 ? 1f : -1f) + Vector3.down, grip);
                    break;
                }
                case Kind.Shutter:
                {
                    float y = ship.Bar(Deck.SideOf(m.Station));
                    for (int h = 0; h < 2; h++) Figure.Reach(h == 1, new Vector3(m.At.x + (h == 1 ? 0.24f : -0.24f), y - 0.03f, LoopsShip.BarZ), right * (h == 1 ? 1f : -1f) + facing * Vector3.back * 0.6f, grip);
                    break;
                }
                case Kind.Wheel:
                {
                    int side = Deck.SideOf(m.Station);
                    // The one in the middle has the crank. The others push what comes by
                    for (int h = 0; h < 2; h++)
                    {
                        float off = m.Slot == 0 ? (h == 1 ? 6f : -10f) : (h == 1 ? 40f : 100f) * (m.Slot == 1 ? 1f : 1.6f);
                        Figure.Reach(h == 1, ship.Rim(side, off, m.Slot == 0), right * (h == 1 ? 1f : -1f) + Vector3.down * 0.8f, grip);
                    }
                    break;
                }
            }
        }

        static Shape Think(in Moment m, float go, float way, float floats, float time)
        {
            float t = m.Since;
            Shape s;
            switch (m.Act)
            {
                case Act.Hold:
                    if (m.Station < 0) { s = Poses.Stand; break; }
                    var kind = Deck.KindOf(m.Station);
                    if (kind == Kind.Lever) { s = Poses.Lever; s.Spine.z -= 0.05f * Mathf.Sin(time * 3f); if (m.Slot % 2 == 1) s = s.Mirrored; break; }
                    if (kind == Kind.Shutter) { s = Shape.Mix(Poses.Squat, Poses.Press, Poses.Smooth(0.1f, 0.5f, t)); s.Spine.x += t > 0.6f ? 0.03f * Mathf.Sin(time * 17f) : 0f; break; } // it's heavy
                    s = Poses.Crank; s.Spine.x += 0.16f * Mathf.Sin(time * 7f); s.Spine.z += 0.10f * Mathf.Cos(time * 7f); if (m.Slot == 2) s = s.Mirrored;
                    break;
                case Act.Shove: s = t < 0.05f ? Poses.Wound : t < 0.28f ? Poses.Shove : Shape.Mix(Poses.Shove, Poses.Run(m.Run, go, 0f), 0.6f); break;
                case Act.Down: s = t < 0.22f ? Poses.Flung : t < 1.02f ? Poses.Lying : Poses.Squat; break;
                case Act.Fall:
                    if (t < 0.85f) { s = Poses.Panic; s.ArmL.y += 0.7f * Mathf.Sin(time * 30f); s.ArmR.y -= 0.7f * Mathf.Sin(time * 30f); }
                    else s = t < 1.5f ? Poses.Hang : t < 1.95f ? Shape.Mix(Poses.Hang, Poses.Squat, 0.6f) : Poses.Squat;
                    break;
                case Act.Drop:
                    if (t < 0.42f) { s = Poses.Run(m.Run + t * 9f, 1f, 0f); break; } // it takes a moment until one notices
                    s = t < 0.66f ? Poses.Stand : Poses.Panic;
                    if (t < 0.66f) s.Head = new Vector3(0f, 0.8f, 0.7f);
                    break;
                case Act.Shrug:
                    s = t < 0.35f ? Poses.Stand : Poses.Shrug;
                    s.Head = new Vector3(0.30f * Mathf.Sign(Mathf.Sin(t * 5.5f)), 1f, 0.04f);
                    break;
                case Act.Wait:
                    s = Poses.Bored;
                    if (Mathf.Repeat(time * 2.4f, 1f) < 0.4f) s.ShinR = new Vector3(0.10f, -1f, 0.22f); // tap, tap
                    if (Mathf.Repeat(time, 5f) > 3.6f) { s.ForeL = new Vector3(-0.35f, 0.75f, 0.8f); s.Head = new Vector3(-0.20f, 1f, 0.42f); } // and a look at the watch
                    break;
                case Act.Out: s = Poses.Cheer; break;
                default:
                    s = go > 0.06f ? Shape.Mix(Poses.Idle(time), Poses.Run(m.Run, go, way), Mathf.Clamp01(go * 3f)) : Poses.Idle(time);
                    break;
            }
            if (floats > 0f && (m.Act == Act.Run || m.Act == Act.Wait || m.Act == Act.Shrug))
            {
                var f = Poses.Adrift;
                f.ThighL.z += 0.35f * Mathf.Sin(time * 2.6f); f.ThighR.z -= 0.35f * Mathf.Sin(time * 2.6f); f.ArmL.y += 0.25f * Mathf.Sin(time * 1.7f); f.ArmR.y += 0.25f * Mathf.Cos(time * 1.9f);
                s = Shape.Mix(s, f, floats);
            }
            return s;
        }
    }
}
