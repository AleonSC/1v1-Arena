using System.Collections.Generic;
using System.Globalization;
using Robbery;
using UnityEngine;

namespace Lair
{
    /// <summary>
    /// Somebody in the lair. The model comes with its bones; what they do comes from Moves.txt, which Art/TheMonologue/moves.py
    /// writes: rows of poses, each of them how far every bone is turned from the way the model was made, about the character's
    /// own axes. Whatever is lowest then touches the ground, unless they are in the air: then they hang by the hips. Arms and head
    /// can be in another move than the legs.
    /// </summary>
    public sealed class LairPerson
    {
        static readonly string[] Names =
        {
            "Hips", "Spine", "Chest", "Neck", "Head", "ArmL", "ForeL", "HandL", "ArmR", "ForeR", "HandR", "LegL", "ShinL", "FootL", "LegR", "ShinR", "FootR",
        };
        static readonly int[] Parent = { -1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15 };
        const int Hips = 0, Spine = 1, Chest = 2, Head = 4, HandL = 7, HandR = 10;
        const int Count = 17;

        /// <summary>What can touch the ground: a bone, a point on it as the model was made, and how thick it is there. moves.py has the same list.</summary>
        static readonly (int bone, Vector3 at, float thick)[] Low =
        {
            (13, new Vector3(0f, -0.09f, -0.07f), 0f), (16, new Vector3(0f, -0.09f, -0.07f), 0f), (13, new Vector3(0f, -0.09f, 0.2f), 0f), (16, new Vector3(0f, -0.09f, 0.2f), 0f),
            (12, Vector3.zero, 0.07f), (15, Vector3.zero, 0.07f), (Hips, Vector3.zero, 0.13f), (Chest, new Vector3(0f, 0.1f, 0f), 0.13f), (Head, new Vector3(0f, 0.12f, 0f), 0.12f),
            (HandL, Vector3.zero, 0.03f), (HandR, Vector3.zero, 0.03f),
        };

        sealed class Move { public float Long; public bool Loops; public readonly List<float> At = new List<float>(); public readonly List<Vector3[]> Turns = new List<Vector3[]>(); }

        /// <summary>Half a body: the move it is in, and how far it has got into that from the one before.</summary>
        sealed class Half
        {
            public string Playing = "";
            public float Clock;
            float faded, fade, last;
            public float Mix { get { float k = fade <= 0f ? 1f : Mathf.Clamp01(faded / fade); return k * k * (3f - 2f * k); } }
            /// <summary>Into this move, or into the same one once more, if the time in it (see Update) has gone back.</summary>
            public bool Start(string name, float time, float blend)
            {
                bool again = time >= 0f && time < last - 0.03f;
                last = time;
                if (name == Playing && !again) return false;
                fade = Playing == "" ? 0f : blend;
                Playing = name; faded = Clock = 0f;
                return true;
            }
            public void Go(float dt, float quick) { faded += dt; Clock += dt * quick; }
        }
        static Dictionary<string, Move> moves;

        public readonly HeistModel Model;
        readonly Transform holder;
        readonly Transform[] bones = new Transform[Count];
        readonly Quaternion[] rest = new Quaternion[Count], now = new Quaternion[Count], old = new Quaternion[Count], total = new Quaternion[Count];
        readonly Transform jaw, cape, browL, browR;
        readonly Quaternion jawRest, capeRest, browLRest, browRRest;
        readonly bool whole;
        readonly Half legs = new Half(), arms = new Half();
        readonly float hips; // how high they are when standing
        float hangs, sway, swayed, lastX;

        /// <summary>How far the mouth is open, and how cross the eyebrows are, 0 to 1 (less than 0: surprised).</summary>
        public float Mouth, Frown;
        /// <summary>Turns the head on top of the move: degrees to the right, and down.</summary>
        public Vector2 Gaze;
        /// <summary>In the air it isn't the lowest foot that counts, but where the hips are: legs that kick don't throw anybody about.</summary>
        public bool Air;
        /// <summary>1 as they were made; the press makes them flat.</summary>
        public float Tall = 1f;

        public LairPerson(string name, Transform parent)
        {
            holder = new GameObject(name + " (person)").transform;
            holder.SetParent(parent, false);
            Model = LairLook.Add(name, holder);
            var found = new Dictionary<string, Transform>();
            foreach (var t in Model.Root.GetComponentsInChildren<Transform>(true)) found[t.name] = t;
            Transform Find(string bone, out Quaternion was)
            {
                was = Quaternion.identity;
                if (!found.TryGetValue(bone, out var t)) return null;
                was = Quaternion.Inverse(Model.Root.rotation) * t.rotation;
                return t;
            }
            whole = true;
            for (int i = 0; i < Count; i++) { bones[i] = Find(Names[i], out rest[i]); whole &= bones[i] != null; now[i] = Quaternion.identity; }
            hips = whole ? Model.Root.InverseTransformPoint(bones[Hips].position).y : 1f;
            jaw = Find("Jaw", out jawRest); cape = Find("Cape", out capeRest); browL = Find("BrowL", out browLRest); browR = Find("BrowR", out browRRest);
            if (!whole) Debug.LogError("A bone is missing from " + name);
            foreach (var r in Model.Renderers) if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true;
            LairLook.Char(Model, 0f, 1.3f, name == "Villain" ? 0.55f : 0.3f);
            Learn();
        }

        static void Learn()
        {
            if (moves != null) return;
            moves = new Dictionary<string, Move>();
            var text = Resources.Load<TextAsset>("TheMonologue/Moves");
            if (text == null) { Debug.LogError("Missing: Resources/TheMonologue/Moves.txt"); return; }
            Move move = null;
            foreach (string line in text.text.Split('\n'))
            {
                var w = line.Split(new[] { ' ', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (w.Length == 4 && w[0] == "move") { moves[w[1]] = move = new Move { Long = Number(w[2]), Loops = w[3] == "loop" }; continue; }
                if (move == null || w.Length != 1 + Count * 3 && w.Length != 2 + Count * 3) continue;
                var turns = new Vector3[Count + 1]; // the last one: how far off the floor, in centimetres
                for (int i = 0; i < Count; i++) turns[i] = new Vector3(Number(w[1 + i * 3]), Number(w[2 + i * 3]), Number(w[3 + i * 3]));
                if (w.Length > 1 + Count * 3) turns[Count].x = Number(w[1 + Count * 3]);
                move.At.Add(Number(w[0]));
                move.Turns.Add(turns);
            }
        }
        static float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        public static float Lasts(string move) => moves != null && moves.TryGetValue(move, out var m) ? m.Long : 1f;

        public bool Shown { get => holder.gameObject.activeSelf; set { if (holder.gameObject.activeSelf == value) return; holder.gameObject.SetActive(value); legs.Playing = arms.Playing = ""; } }

        /// <summary>Fixes something to a bone, given where it is on the character as it was made.</summary>
        public HeistModel Hang(string name, string bone, Vector3 at, Quaternion turned)
        {
            var thing = LairLook.Add(name, null);
            int i = System.Array.IndexOf(Names, bone);
            if (!whole) return thing;
            thing.Root.position = Model.Root.TransformPoint(at);
            thing.Root.rotation = Model.Root.rotation * turned;
            thing.Root.SetParent(bones[i], true);
            return thing;
        }

        /// <summary>Where a bone was when the model was made, from its feet.</summary>
        public Vector3 Made(string bone) => whole ? Model.Root.InverseTransformPoint(bones[System.Array.IndexOf(Names, bone)].position) : Vector3.up;

        public Vector3 HeadAt => whole ? bones[Head].position + Model.Root.rotation * total[Head] * new Vector3(0f, 0.12f, 0f) : holder.position + Vector3.up * 1.7f;
        public Vector3 ChestAt => whole ? bones[Chest].position : holder.position + Vector3.up * 1.3f;
        public Vector3 HipsAt => whole ? bones[Hips].position : holder.position + Vector3.up;
        /// <summary>The middle of a fist.</summary>
        public Vector3 Fist(bool right)
        {
            int i = right ? HandR : HandL;
            return whole ? bones[i].position + Model.Root.rotation * total[i] * new Vector3(0f, -0.085f, 0.03f) : ChestAt;
        }
        public Vector3 Knuckles(bool right) => Model.Root.rotation * total[right ? HandR : HandL] * Vector3.forward;

        // ---------------------------------------------------------------- moving

        /// <summary>
        /// Puts them at a spot (what is lowest touches it) and in a move. time: seconds into it, or less than 0 to let it run by
        /// itself; quick: how fast it runs; blend: seconds to get from the move before into this one; above: a move for everything
        /// over the hips, and how far into that they are.
        /// </summary>
        public void Update(string name, float time, Vector3 at, float yaw, float dt, float quick = 1f, float blend = 0.12f, string above = null, float aboveTime = -1f)
        {
            if (!whole || moves == null || !moves.TryGetValue(name, out var move) || move.Turns.Count == 0) return;
            if (above == null || !moves.TryGetValue(above, out var over)) { above = name; aboveTime = time; over = move; }
            bool first = legs.Playing == "", newLegs = legs.Start(name, time, blend), newArms = arms.Start(above, aboveTime, blend);
            if (newLegs) for (int i = 0; i < Count; i++) if (Under(i)) old[i] = now[i];
            if (newArms) for (int i = 0; i < Count; i++) if (!Under(i)) old[i] = now[i];
            if (newLegs) oldLift = lift;
            legs.Go(dt, quick); arms.Go(dt, quick);
            if (above == name) arms.Clock = legs.Clock; // back in step
            float t = Along(move, time, legs), u = Along(over, aboveTime, arms), mix = legs.Mix, mixAbove = arms.Mix;
            for (int i = 0; i < Count; i++)
            {
                bool under = Under(i);
                var q = Turn(under ? At(move, i, t) : At(over, i, u));
                float k = under ? mix : mixAbove;
                now[i] = k >= 1f ? q : Quaternion.Slerp(old[i], q, k);
            }
            lift = Mathf.Lerp(oldLift, At(move, Count, t).x * 0.01f, mix);
            hangs = first ? Air ? 1f : 0f : Mathf.MoveTowards(hangs, Air ? 1f : 0f, dt * 9f);

            holder.localScale = new Vector3(1f + (1f - Tall) * 0.45f, Tall, 1f + (1f - Tall) * 0.45f);
            holder.localPosition = at;
            holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var root = holder.rotation;
            for (int i = 0; i < Count; i++)
            {
                var turn = i == Head && Gaze != Vector2.zero ? now[i] * Quaternion.Euler(Gaze.y, Gaze.x, 0f) : now[i];
                total[i] = Parent[i] < 0 ? turn : total[Parent[i]] * turn;
                bones[i].rotation = root * total[i] * rest[i];
            }
            float low = 99f;
            foreach (var (bone, p, thick) in Low) low = Mathf.Min(low, bones[bone].position.y + (root * total[bone] * p).y * Tall - thick * Tall);
            float floor = holder.parent.TransformPoint(at).y, up = floor - low + Mathf.Max(0f, lift) * Tall;
            if (hangs > 0f) up = Mathf.Max(up, Mathf.Lerp(up, floor + hips * Tall - bones[Hips].position.y, hangs * hangs * (3f - 2f * hangs)));
            holder.position += Vector3.up * up;

            if (jaw != null) jaw.rotation = root * total[Head] * Quaternion.Euler(Mathf.Clamp01(Mouth) * 21f, 0f, 0f) * jawRest;
            if (browL != null) browL.rotation = root * total[Head] * Quaternion.Euler(0f, 0f, Frown * 20f) * browLRest;
            if (browR != null) browR.rotation = root * total[Head] * Quaternion.Euler(0f, 0f, -Frown * 20f) * browRRest;
            if (cape != null)
            {
                // It hangs, and swings after him.
                float lean = now[Hips].eulerAngles.x + now[Spine].eulerAngles.x + now[Chest].eulerAngles.x;
                lean = Mathf.DeltaAngle(0f, lean);
                float x = holder.position.x, pull = dt > 0f ? Mathf.Clamp((yaw - swayed) / dt * 0.05f + (x - lastX) / dt * 4f, -25f, 25f) : 0f;
                swayed = yaw; lastX = x;
                sway = Mathf.Lerp(sway, pull, 1f - Mathf.Exp(-5f * dt));
                cape.rotation = root * total[Chest] * Quaternion.Euler(-0.85f * lean + 3f + 1.4f * Mathf.Sin(Time.time * 1.3f), 0f, sway * 0.3f) * capeRest;
            }
        }

        float lift, oldLift;

        /// <summary>The hips and what hangs from them.</summary>
        static bool Under(int bone) => bone == Hips || bone > HandR;

        /// <summary>How far along a move, 0 to 1.</summary>
        static float Along(Move m, float time, Half half)
        {
            float t = (time >= 0f ? time : half.Clock) / Mathf.Max(0.01f, m.Long);
            return m.Loops ? t - Mathf.Floor(t) : Mathf.Clamp01(t);
        }

        /// <summary>As Blender turned them: z first, then x, then y.</summary>
        static Quaternion Turn(Vector3 v) => Quaternion.Euler(v.x, v.y, v.z);

        /// <summary>How a bone is turned, t from 0 to 1 through a move: a smooth line through the poses.</summary>
        static Vector3 At(Move m, int bone, float t)
        {
            int n = m.Turns.Count, i = n - 1;
            if (n == 1) return m.Turns[0][bone];
            while (i > 0 && m.At[i] > t) i--;
            if (!m.Loops)
            {
                int j = Mathf.Min(i + 1, n - 1);
                float u = j == i ? 0f : Mathf.InverseLerp(m.At[i], m.At[j], t);
                return Vector3.Lerp(m.Turns[i][bone], m.Turns[j][bone], u * u * (3f - 2f * u));
            }
            float to = i + 1 < n ? m.At[i + 1] : 1f, k = Mathf.InverseLerp(m.At[i], to, t);
            Vector3 b = m.Turns[i][bone], c = m.Turns[(i + 1) % n][bone];
            if (n < 4) return Vector3.Lerp(b, c, k * k * (3f - 2f * k));
            Vector3 a = m.Turns[(i + n - 1) % n][bone], d = m.Turns[(i + 2) % n][bone];
            return 0.5f * (2f * b + (c - a) * k + (2f * a - 5f * b + 4f * c - d) * (k * k) + (3f * b - a - 3f * c + d) * (k * k * k));
        }
    }
}
