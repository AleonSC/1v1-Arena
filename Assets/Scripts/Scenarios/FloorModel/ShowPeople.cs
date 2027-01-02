using System;
using Showroom.Sim;
using UnityEngine;

namespace Showroom
{
    /// <summary>Two legs that walk: hips, knees and feet, worked out from where the feet are.</summary>
    public sealed class ShowLegs
    {
        readonly Transform[] thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2];
        readonly float upper, lower, ankle;
        float swing;

        public ShowLegs(ShowView view, Model thighs, Model shins, Model feet, float upper, float lower, float ankle)
        {
            this.upper = upper; this.lower = lower; this.ankle = ankle;
            for (int i = 0; i < 2; i++) { thigh[i] = view.Put("Thigh", view.Of(thighs)); shin[i] = view.Put("Shin", view.Of(shins)); foot[i] = view.Put("Foot", view.Of(feet)); }
        }

        public void Show(bool on) { for (int i = 0; i < 2; i++) { thigh[i].gameObject.SetActive(on); shin[i].gameObject.SetActive(on); foot[i].gameObject.SetActive(on); } }

        /// <param name="hips">Between the two. apart: from there to each.</param>
        /// <param name="gone">How far they have walked, in steps of two feet. way: in which direction, fast: how much of a stride it is.</param>
        public void Draw(Vector3 hips, Quaternion turn, float apart, float gone, Vector3 way, float stride, float size, float dt)
        {
            swing = Mathf.Lerp(swing, stride, 1f - Mathf.Exp(-12f * dt));
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f, t = Mathf.Repeat(gone + i * 0.5f, 1f);
                float along = t < 0.6f ? 0.5f - t / 0.6f : Mathf.SmoothStep(-0.5f, 0.5f, (t - 0.6f) / 0.4f), lift = t < 0.6f ? 0f : Mathf.Sin((t - 0.6f) / 0.4f * Mathf.PI);
                Vector3 right = turn * Vector3.right, hip = hips + right * (side * apart);
                var at = new Vector3(hip.x, ankle * size, hip.z) + right * (side * 0.01f) + way * (along * swing) + Vector3.up * (lift * 0.32f * swing);
                float roll = (t < 0.6f ? Mathf.Max(0f, t - 0.42f) * 170f : lift * 38f * (1f - (t - 0.6f) / 0.4f)) * Mathf.Clamp01(swing * 2.5f);
                Vector3 d = at - hip;
                float a = upper * size, b = lower * size, far = Mathf.Clamp(d.magnitude, 0.02f, (a + b) * 0.999f);
                at = hip + d.normalized * far;
                float x = (a * a - b * b + far * far) / (2f * far), h = Mathf.Sqrt(Mathf.Max(0f, a * a - x * x));
                var bend = Vector3.Cross(right, d).normalized; // knees go forwards
                if (Vector3.Dot(bend, turn * Vector3.forward) < 0f) bend = -bend;
                var knee = hip + d.normalized * x + bend * h;
                thigh[i].localPosition = hip; thigh[i].localRotation = ShowView.Hang(knee - hip, right); thigh[i].localScale = Vector3.one * size;
                shin[i].localPosition = knee; shin[i].localRotation = ShowView.Hang(at - knee, right); shin[i].localScale = Vector3.one * size;
                foot[i].localPosition = at; foot[i].localRotation = turn * Quaternion.Euler(roll, side * 5f, 0f); foot[i].localScale = Vector3.one * size;
            }
        }
    }

    /// <summary>The piece of furniture that is a player: still it is like all the others, walking it has legs.</summary>
    public sealed class ShowBody
    {
        readonly Kind kind;
        readonly Transform body, feet;
        readonly Transform[] fingers = new Transform[2];
        readonly ShowLegs legs;
        readonly Mesh plain, own;
        readonly float rise, bottom, apart;
        Vector3 was, way = Vector3.forward;
        float lean, roll;

        /// <summary>For whoever plays it, it is made of brighter wood than the others.</summary>
        static byte Bright(byte role)
        {
            switch (role)
            {
                case ShowWoods.Chair: case ShowWoods.Wood: case ShowWoods.WoodB: case ShowWoods.Pot: case ShowWoods.ShadeA: return ShowWoods.You;
                case ShowWoods.ChairTrim: case ShowWoods.Brass: return ShowWoods.YouTrim;
                default: return role;
            }
        }

        public ShowBody(ShowView view, Kind kind, bool mine, Func<Mesh, Mesh> keep)
        {
            this.kind = kind;
            var model = (Model)((int)kind * 2);
            plain = keep(new ShowForm().Add(model, Vector3.zero, 0f, 59).Mesh("Theirs"));
            own = keep(new ShowForm().Add(model, Vector3.zero, 0f, 59, 1f, Bright).Mesh("Own"));
            body = view.Put("Furniture", mine ? own : plain);
            feet = view.Put("Legs of wood", keep(new ShowForm().Add(model + 1, Vector3.zero, 0f, 59, 1f, mine ? Bright : (Func<byte, byte>)null).Mesh("Feet")));
            legs = new ShowLegs(view, Model.LegThigh, Model.LegShin, Model.LegShoe, 0.28f, 0.30f, 0.105f);
            bottom = kind == Kind.Armchair ? 0.17f : kind == Kind.Diner ? 0.42f : 0.02f;
            rise = 0.55f - bottom;
            apart = kind == Kind.Armchair ? 0.17f : 0.1f;
            for (int i = 0; i < 2; i++) fingers[i] = view.Put("Fingers", view.Of(Model.LegFingers));
        }

        public void Draw(Match g, Vector3 at, float yaw, float up, float over, float dt)
        {
            if (over > 0f) body.GetComponent<MeshFilter>().sharedMesh = own; // now everybody may know
            bool leaves = g.End == End.Out && over > 0f, caught = g.End == End.Caught && over > 0f;
            float gone = g.Walked, speed = g.Speed;
            if (leaves)
            {
                var door = g.Store.Doors[Mathf.Max(0, g.AtDoor())];
                at += new Vector3(-door.In.x, 0f, -door.In.y) * Mathf.Min(over * 1.9f, 2.2f);
                at.x = Mathf.Lerp(at.x, door.At.x, Mathf.Clamp01(over * 2f));
                yaw = Mathf.Atan2(-door.In.x, -door.In.y) * Mathf.Rad2Deg; up = kind == Kind.Clock ? 0.3f : 1f; gone += over * 1.9f; speed = over < 1.15f ? 1.9f : 0f;
            }
            if (caught) { up = 1f; at.y += Mathf.Abs(Mathf.Sin(over * 9f)) * 0.22f * Mathf.Exp(-over * 1.6f); }
            var turn = Quaternion.Euler(0f, yaw, 0f);
            var moved = at - was;
            was = at; moved.y = 0f;
            if (moved.sqrMagnitude > 1e-7f && moved.sqrMagnitude < 1f) way = Vector3.Slerp(way, moved.normalized, 1f - Mathf.Exp(-14f * dt)).normalized;
            bool runs = speed > 2f;
            float steps = gone / (runs ? 1.25f : 0.72f), go = Mathf.Clamp01(speed / 0.9f);
            lean = Mathf.Lerp(lean, (runs ? 9f : 3.5f) * go, 1f - Mathf.Exp(-8f * dt));
            roll = Mathf.Sin(steps * 2f * Mathf.PI) * (runs ? 5f : 3f) * go;
            float ease = Mathf.SmoothStep(0f, 1f, up), lift = rise * ease + Mathf.Abs(Mathf.Cos(steps * 2f * Mathf.PI)) * (runs ? 0.05f : 0.02f) * go * up;
            var tilt = turn * Quaternion.Euler(lean * up, 0f, roll * up);
            body.localPosition = at + Vector3.up * (lift + 0.02f); body.localRotation = tilt;
            feet.gameObject.SetActive(up < 0.7f);
            feet.localPosition = at + Vector3.up * (lift + 0.02f); feet.localRotation = tilt;
            feet.localScale = new Vector3(1f, Mathf.Max(0.02f, 1f - up * 1.4f), 1f);
            bool stands = up > 0.12f;
            legs.Show(stands);
            if (stands) legs.Draw(at + Vector3.up * (lift + bottom + 0.05f), turn, apart, steps, way, go * (runs ? 0.6f : 0.42f), Mathf.Lerp(0.55f, 1f, ease), dt);
            for (int i = 0; i < 2; i++)
            {
                fingers[i].gameObject.SetActive(stands && kind == Kind.Armchair);
                fingers[i].localPosition = body.localPosition + tilt * new Vector3(i == 0 ? -0.475f : 0.475f, 0.42f, -0.08f); fingers[i].localRotation = tilt * Quaternion.Euler(18f, 0f, 0f);
            }
        }
    }

    /// <summary>The night guard, as the other one sees them. All of it is stiff pieces of wood that hang on each other.</summary>
    public sealed class ShowGuard
    {
        const float Hips = 0.93f;
        readonly Transform torso, head, torch;
        readonly Transform[] arm = new Transform[2], fore = new Transform[2];
        readonly ShowLegs legs;
        Vector3 was, way = Vector3.forward;
        float body, go;
        bool begun;

        public ShowGuard(ShowView view)
        {
            torso = view.Put("Torso", view.Of(Model.GuardTorso)); head = view.Put("Head", view.Of(Model.GuardHead)); torch = view.Put("Flashlight", view.Of(Model.GuardTorch), null, ShowView.Held);
            for (int i = 0; i < 2; i++) { arm[i] = view.Put("Arm", view.Of(Model.GuardArm), null, i == 1 ? ShowView.Held : 0); fore[i] = view.Put("Forearm", view.Of(Model.GuardForearm), null, i == 1 ? ShowView.Held : 0); }
            legs = new ShowLegs(view, Model.GuardThigh, Model.GuardShin, Model.GuardBoot, 0.42f, 0.40f, 0.10f);
        }

        public void Draw(Match g, Vector3 at, float look, float pitch, bool seen, float over, float dt)
        {
            legs.Show(seen);
            foreach (var t in new[] { torso, head, torch, arm[0], arm[1], fore[0], fore[1] }) t.gameObject.SetActive(seen);
            var moved = at - was;
            was = at; moved.y = 0f;
            if (!begun) { begun = true; body = look; }
            if (!seen) return;
            if (moved.sqrMagnitude > 1e-7f && moved.sqrMagnitude < 1f) way = Vector3.Slerp(way, moved.normalized, 1f - Mathf.Exp(-12f * dt)).normalized;
            go = Mathf.Lerp(go, Mathf.Clamp01(g.Pace / 2f), 1f - Mathf.Exp(-10f * dt));
            bool runs = g.Pace > 3.2f;
            body += Mathf.DeltaAngle(body, look) * (1f - Mathf.Exp(-9f * dt));
            float steps = g.Paced / (runs ? 1.9f : 1.35f), beat = steps * 2f * Mathf.PI;
            var turn = Quaternion.Euler(0f, body, 0f);
            var hips = at + Vector3.up * (Hips - 0.03f * go + Mathf.Abs(Mathf.Cos(beat)) * 0.035f * go);
            legs.Draw(hips + Vector3.down * 0.05f, turn, 0.095f, steps, way, go * (runs ? 0.95f : 0.68f), 1f, dt);
            var chest = turn * Quaternion.Euler(4f * go + (runs ? 7f : 0f), Mathf.Sin(beat) * 5f * go, 0f);
            torso.localPosition = hips; torso.localRotation = chest;
            bool shrugs = over > 0f && g.Winner != g.Guards;
            head.localPosition = hips + chest * new Vector3(0f, 0.55f, 0.01f); head.localRotation = Quaternion.Euler(shrugs ? 18f : Mathf.Clamp(-pitch, -35f, 40f), look, 0f);

            // The right hand holds the flashlight to where they look, the left one swings
            var aim = Quaternion.Euler(-pitch, look, 0f);
            var grip = Match.TorchAt(new Vector2(at.x, at.z), look) - aim * new Vector3(0f, 0f, 0.22f);
            torch.localPosition = grip; torch.localRotation = aim;
            Bend(1, hips + chest * new Vector3(0.235f, 0.49f, 0f), grip - Vector3.up * 0.01f, turn * new Vector3(0.5f, -1f, -0.35f));
            var low = hips + chest * new Vector3(-0.27f, 0.49f, 0f);
            Bend(0, low, low + turn * new Vector3(-0.09f, -0.50f, 0.08f + Mathf.Sin(beat) * 0.24f * go), turn * new Vector3(-0.4f, 0f, -1f));
        }

        void Bend(int i, Vector3 shoulder, Vector3 hand, Vector3 elbowTo)
        {
            const float a = 0.28f, b = 0.325f;
            var d = hand - shoulder;
            float far = Mathf.Clamp(d.magnitude, 0.08f, (a + b) * 0.998f), x = (a * a - b * b + far * far) / (2f * far), h = Mathf.Sqrt(Mathf.Max(0f, a * a - x * x));
            d = d.normalized;
            var side = elbowTo - d * Vector3.Dot(elbowTo, d);
            var elbow = shoulder + d * x + side.normalized * h;
            var right = Vector3.Cross(d, side.normalized);
            arm[i].localPosition = shoulder; arm[i].localRotation = ShowView.Hang(elbow - shoulder, right);
            fore[i].localPosition = elbow; fore[i].localRotation = ShowView.Hang(shoulder + d * far - elbow, right);
        }
    }
}
