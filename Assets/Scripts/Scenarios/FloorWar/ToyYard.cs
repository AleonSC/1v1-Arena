using Toys.Sim;
using UnityEngine;

namespace Toys
{
    /// <summary>What only one of the maps has: the bedroom's toy train, and the sprinkler by the sandbox. See Sim/War.Yard.cs.</summary>
    public sealed class ToyYard
    {
        /// <summary>How high the floor of a wagon is, for whoever stands on it.</summary>
        public const float Deck = 0.1065f;
        const float Track = 0.004f; // the rails stand on the mat
        const int Strips = 45, Jets = 34;
        const float Strip = 0.06f, First = 0.97f, Dries = 12f;
        static readonly Color warn = new Color(1f, 0.30f, 0.12f), gold = new Color(1f, 0.8f, 0.36f), water = new Color(0.78f, 0.90f, 1f);

        readonly ToyBits bits;
        readonly Map map;
        readonly ToyModel engine;
        readonly ToyModel[] wagons = new ToyModel[Rails.Wagons];
        readonly Transform arm;
        readonly float[] damp = new float[Strips];
        float puff, rolled, last, eyes, spray, turn;

        /// <summary>The engine's headlight: where it comes from and how strong it is, and what it shines on.</summary>
        public Vector4 From { get; private set; }
        public Vector4 Pool { get; private set; }
        public static readonly Color Lamp = new Color(1f, 0.86f, 0.58f);

        public ToyYard(Map map, Transform root, ToyBits bits)
        {
            this.map = map;
            this.bits = bits;
            if (map.Train)
            {
                engine = ToyLook.Add("Engine", root);
                for (int i = 0; i < wagons.Length; i++) wagons[i] = ToyLook.Add("Wagon", root);
            }
            if (!map.Sprinkler) return;
            var at = new Vector3(War.Tap.x, -0.05f, War.Tap.y);
            ToyLook.Add("Sprinkler", root).Root.localPosition = at;
            arm = ToyLook.Add("SprinklerArm", root).Joint(new Vector3(0f, 0.115f, 0f), null, "");
            arm.parent.localPosition = at;
        }

        static Vector3 On(Vector2 p, float high = 0f) => new Vector3(p.x, high, p.y);

        public void Update(ToyState s, float dt, float time, ToyMarks marks, ToyMarks light, ToyCamera by)
        {
            if (map.Train) Train(s, dt, time, marks, light, by);
            if (map.Sprinkler) Sprinkler(s, dt, time, marks, by);
        }

        // ---------------------------------------------------------------- the train

        void Train(ToyState s, float dt, float time, ToyMarks marks, ToyMarks light, ToyCamera by)
        {
            bool runs = s.TrainWait <= 0f, calls = !runs && s.TrainWait < Rules.TrainWarn;
            float went = Mathf.Repeat(s.TrainAt - last + Rails.Length * 0.5f, Rails.Length) - Rails.Length * 0.5f;
            last = s.TrainAt;
            if (went > 0f && went < 0.2f) rolled += went;
            float shudder = calls ? 0.0016f * (1f - s.TrainWait / Rules.TrainWarn) : runs ? 0.0008f : 0f;
            Vector2 nose = Rails.At(s.TrainAt, out float yaw), ahead = Field.Way(yaw);
            for (int i = 0; i <= wagons.Length; i++)
            {
                var m = i == 0 ? engine : wagons[i - 1];
                var at = i == 0 ? nose : Rails.At(s.TrainAt - Rails.Coupling - (i - 1) * Rails.Between, out yaw);
                float rock = runs ? Mathf.Sin(rolled * 46f + i * 1.9f) * 0.7f : 0f;
                m.Root.SetPositionAndRotation(On(at, Track + Mathf.Abs(Mathf.Sin(time * 61f + i)) * shudder), Quaternion.Euler(0f, yaw, rock));
                marks.Floor(Shape.Box, at, new Vector2(Rails.Wide + 0.030f, (i == 0 ? Rails.EngineLong : Rails.WagonLong) + 0.030f), yaw, new Color(0f, 0f, 0f, 0.62f), 0.55f);
            }

            // Smoke: a puff for every turn of its wheels, and steam when it's about to leave.
            eyes = Mathf.MoveTowards(eyes, runs ? 1f : calls ? Mathf.Repeat(s.TrainWait * 3f, 1f) < 0.6f ? 1f : 0.3f : 0.12f, dt * 7f);
            engine.Glow("", 0.5f + 5f * eyes);
            var top = On(nose + ahead * 0.082f, 0.152f);
            puff += runs ? Mathf.Max(0f, went) / 0.055f : calls ? dt * 5f : dt * 0.9f;
            for (; puff >= 1f; puff -= 1f)
                bits.Smoke(top, 0.014f, runs || calls ? 0.052f : 0.026f, runs ? 1.3f : 1f, new Color(0.86f, 0.86f, 0.88f, runs || calls ? 0.55f : 0.25f), new Vector3(Random.Range(-0.02f, 0.02f), runs || calls ? 0.26f : 0.12f, Random.Range(-0.02f, 0.02f)), 1.2f);
            if (calls && Random.value < dt * 14f)
            {
                Vector2 side = Field.Way(yaw + (Random.value < 0.5f ? 90f : -90f));
                bits.Smoke(On(nose + side * 0.06f, 0.035f), 0.010f, 0.04f, 0.6f, new Color(0.9f, 0.9f, 0.92f, 0.4f), On(side * 0.25f, 0.04f), 2.5f);
            }

            // Its headlight, on the rails in front of it.
            var lens = nose + ahead * 0.115f;
            From = new Vector4(lens.x, 0.088f, lens.y, 0.75f * eyes);
            var lit = nose + ahead * 0.40f;
            Pool = new Vector4(lit.x, lit.y, 0.24f, 0f);
            Rails.At(s.TrainAt, out yaw);
            light.Floor(Shape.Spot, lit, new Vector2(0.17f, 0.30f), yaw, UI.Alpha(Lamp, 1.0f * eyes), 0f, false, ToyMarks.Top);

            if (!runs && !calls)
            {
                // How long it still stands there, over the wagons that wait for somebody.
                var middle = Rails.At(s.TrainAt - Rails.Coupling - Rails.Between * 0.5f, out _);
                marks.Facing(Shape.Fill, On(middle, 0.20f), by.Right * 0.026f, by.Up * 0.026f, UI.Alpha(gold, 0.75f), Mathf.Clamp01(s.TrainWait / Rules.TrainWaits));
                return;
            }
            // Where it's going to be: up to the next stop, or as far as anybody has to care.
            float left = Mathf.Repeat(Next(s.TrainAt) - s.TrainAt, Rails.Length), pulse = 0.36f + 0.16f * Mathf.Sin(time * 9f);
            const float step = 0.055f;
            for (float far = Rails.EngineLong; far < Mathf.Min(left + Rails.EngineLong, 1.05f); far += step)
                marks.Along(Shape.Danger, Rails.At(s.TrainAt + far, out _), Rails.At(s.TrainAt + far + step, out _), Rails.Wide, UI.Alpha(warn, pulse * Mathf.InverseLerp(1.1f, 0.5f, far)), time * 1.6f, far);
        }

        /// <summary>The next of its two stops from here.</summary>
        static float Next(float at)
        {
            float a = Rails.Stop(0), b = Rails.Stop(1);
            return Mathf.Repeat(a - at - 0.02f, Rails.Length) < Mathf.Repeat(b - at - 0.02f, Rails.Length) ? a : b;
        }

        // ---------------------------------------------------------------- the sprinkler

        static float Hash(float n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.5453f, 1f);

        void Sprinkler(ToyState s, float dt, float time, ToyMarks marks, ToyCamera by)
        {
            bool on = s.Water >= 0f, wakes = s.WaterWakes > 0f;
            float line = on ? War.WaterAt(s.Water, out int way) : Edge(out way);
            spray = Mathf.MoveTowards(spray, on ? 1f : 0f, dt * 2.5f);

            // Its arm leans back for the far end of the box, and over for the near one.
            float lean = on ? Mathf.Lerp(38f, 6f, Mathf.InverseLerp(-1.7f, 0.95f, line)) : 0f;
            turn = Mathf.Lerp(turn, -lean, 1f - Mathf.Exp(-6f * dt));
            arm.localRotation = Quaternion.Euler(turn + (wakes ? Mathf.Sin(time * 40f) * 2f : 0f), 0f, 0f);

            // Wet sand is darker, and stays so for a while.
            for (int i = 0; i < Strips; i++)
            {
                float z = First - i * Strip;
                if (on && Mathf.Abs(z - line) < Rules.WaterDeep) damp[i] = 1f;
                else damp[i] = Mathf.MoveTowards(damp[i], 0f, dt / Dries);
                if (damp[i] <= 0f) continue;
                float wide = Rules.WaterWide - 0.03f + 0.05f * Hash(i * 3.1f), off = 0.03f * (Hash(i * 7.7f) - 0.5f);
                marks.Along(Shape.Line, new Vector2(Field.Mid - wide + off, z), new Vector2(Field.Mid + wide + off, z), Strip * 0.5f / 0.9f, new Color(0.05f, 0.03f, 0.015f, 0.40f * Mathf.SmoothStep(0f, 1f, damp[i])));
            }

            var from = new Vector2(Field.Mid - Rules.WaterWide, line);
            var to = new Vector2(Field.Mid + Rules.WaterWide, line);
            if (wakes)
            {
                // It gurgles, and shows where it's going to start.
                marks.Along(Shape.Danger, from, to, Rules.WaterDeep, UI.Alpha(warn, 0.40f + 0.18f * Mathf.Sin(time * 9f)), time * 1.6f);
                if (Random.value < dt * 16f) Drop(On(War.Tap, 0.07f), new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.3f, 0.7f), Random.Range(-0.5f, 0.1f)), 0.5f);
            }
            if (spray <= 0f || !on) return;

            // The line itself, and the strip that it comes to next.
            marks.Along(Shape.Danger, from, to, Rules.WaterDeep, UI.Alpha(warn, 0.26f), time * 1.6f);
            float next = line + way * 0.17f;
            marks.Along(Shape.Line, new Vector2(from.x, next), new Vector2(to.x, next), 0.055f, UI.Alpha(warn, 0.12f + 0.06f * Mathf.Sin(time * 9f)));

            float reach = Mathf.Abs(War.Tap.y - line), arc = 0.16f + 0.24f * reach;
            for (int j = 0; j < Jets; j++)
            {
                float side = 2f * j / (Jets - 1f) - 1f;
                Vector3 a = On(War.Tap + new Vector2(side * 0.05f, 0f), 0.072f), b = On(new Vector2(Field.Mid + side * Rules.WaterWide, line + (Hash(j) - 0.5f) * 0.07f), ToyMarks.Top);
                for (int k = 0; k < 6; k++)
                {
                    float t = Mathf.Repeat(time * 1.05f + k / 6f + Hash(j * 5.3f), 1f), u = Mathf.Max(0f, t - 0.055f);
                    marks.Through(Shape.Streak, Arc(a, b, arc, u), Arc(a, b, arc, t), 0.0015f, 0.0034f, by.Eye, UI.Alpha(water, 0.85f * spray), true, -1f);
                }
                // Where they come down: a ring that spreads, and a crown of drops now and then.
                float beat = Mathf.Repeat(time * 2.1f + Hash(j * 2.7f), 1f), nth = Mathf.Floor(time * 2.1f + Hash(j * 2.7f));
                var hit = new Vector2(b.x + (Hash(nth + j) - 0.5f) * 0.05f, line + (Hash(nth * 3f + j) - 0.5f) * 0.10f);
                marks.Round(Shape.Ring, hit, 0.006f + 0.026f * beat, UI.Alpha(water, 0.55f * (1f - beat) * spray), 0.20f);
            }
            for (float n = dt * 60f; n > 0f; n -= 1f)
                if (Random.value < n) Drop(On(new Vector2(Field.Mid + Random.Range(-1f, 1f) * Rules.WaterWide, line + Random.Range(-0.05f, 0.05f)), 0.01f), new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(0.25f, 0.55f), Random.Range(-0.12f, 0.12f)), 0.35f);
            if (Random.value < dt * 22f)
                bits.Smoke(On(new Vector2(Field.Mid + Random.Range(-1f, 1f) * Rules.WaterWide, line), 0.03f), 0.04f, 0.06f, 0.7f, new Color(0.80f, 0.88f, 1f, 0.13f), new Vector3(0f, 0.07f, 0f));
        }

        static float Edge(out int way) { way = -1; return War.WaterAt(0f, out _); }
        void Drop(Vector3 at, Vector3 speed, float life) => bits.Glow(at, 0.0035f, 0f, life, UI.Alpha(water, 0.9f), speed, 2.8f);
        static Vector3 Arc(Vector3 a, Vector3 b, float high, float t) => Vector3.Lerp(a, b, t) + Vector3.up * (4f * high * t * (1f - t));
    }
}
