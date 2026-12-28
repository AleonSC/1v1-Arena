using Belt.Sim;
using UnityEngine;

namespace Belt
{
    /// <summary>
    /// Draws the hall, both stations and everything on them, from what Sim/Stage.cs says. At the end the daylight goes, and a lamp
    /// points at the box that is being opened.
    /// </summary>
    public sealed class BeltView
    {
        readonly BeltEye[] eyes = new BeltEye[2];
        readonly Stage stage = new Stage { HighOf = BeltLook.High };
        readonly Stick[] at = new Stick[2];
        readonly BeltAudio audio;
        readonly Light sun;
        float day = 1f, time, lampX;

        // For what is written on the screen: since when, in seconds
        public readonly float[] SinceNotYet = { 99f, 99f }, SinceArrive = { 99f, 99f }, SinceHit = { 99f, 99f }, SinceTool = { 99f, 99f };
        public readonly int[] NotYet = new int[2], Hit = new int[2];
        /// <summary>Which of the four buttons each has used: a bit for each, as in Stick.</summary>
        public readonly int[] Used = new int[2];
        public float SinceSoon = 99f, SinceChange = 99f;
        public int Going, Coming;

        public BeltView(Transform parent)
        {
            for (int p = 0; p < 2; p++) eyes[p] = new BeltEye(parent, p);
            // The only lamp of Unity's: it does nothing but throw shadows (see Belt.cginc for the rest)
            sun = Make.Sun(parent, Color.white, 1f, Quaternion.LookRotation(new Vector3(0.45f, -1f, 0.35f)).eulerAngles);
            sun.shadowStrength = 0.86f; sun.shadowBias = 0.02f; sun.shadowNormalBias = 0.2f;
            RenderSettings.fog = false;
            audio = new BeltAudio(parent.gameObject);
        }

        public void Reset(bool arrived)
        {
            for (int p = 0; p < 2; p++) { eyes[p].Jump(arrived); SinceNotYet[p] = SinceArrive[p] = SinceHit[p] = SinceTool[p] = 99f; Used[p] = 0; }
            SinceSoon = SinceChange = 99f; day = 1f; lampX = 0f;
        }

        public Camera Eye(int p) => eyes[p].Camera;

        public void Happen(Sorting g, Sim.Event e)
        {
            int who = Mathf.Clamp(e.Who, 0, 1), other = 1 - who;
            switch (e.Kind)
            {
                case Ev.Grab: Used[who] |= Stick.Take; break;
                case Ev.Turn: case Ev.Unwrap: Used[who] |= Stick.Turn; break;
                case Ev.Throw: Used[who] |= Stick.Throw; break;
                case Ev.Arrive: SinceArrive[who] = 0f; eyes[who].Knock(0.7f); break;
                case Ev.NotYet: SinceNotYet[who] = 0f; NotYet[who] = e.N; break;
                case Ev.Tool: SinceTool[who] = 0f; break;
                case Ev.Swap: case Ev.Wrap: case Ev.Reverse:
                    Used[who] |= Stick.Use;
                    Hit[other] = e.Kind == Ev.Swap ? (int)Tool.Swap : e.Kind == Ev.Wrap ? (int)Tool.Wrap : (int)Tool.Reverse;
                    SinceHit[other] = 0f; eyes[other].Knock(1f);
                    break;
                case Ev.Soon: SinceSoon = 0f; Going = Mathf.Clamp(e.N, 0, Things.Words - 1); break;
                case Ev.Change: SinceChange = 0f; Going = Mathf.Clamp(e.N / 100, 0, Things.Words - 1); Coming = Mathf.Clamp(e.N % 100, 0, Things.Words - 1); break;
            }
            audio.Happen(g, e);
        }

        public void Draw(Sorting g, BeltHands[] hands, float late, bool open, float dt)
        {
            time += dt;
            for (int p = 0; p < 2; p++)
            {
                SinceNotYet[p] += dt; SinceArrive[p] += dt; SinceHit[p] += dt; SinceTool[p] += dt;
                if (hands[p].Own && open) at[p] = hands[p].Now;
                else
                {
                    // Somebody else's hand comes in steps: it glides from one to the next
                    float k = 1f - Mathf.Exp(-dt * 22f);
                    at[p].X = Mathf.Lerp(at[p].X, g.S[p].Hand.X, k); at[p].Z = Mathf.Lerp(at[p].Z, g.S[p].Hand.Z, k);
                }
                eyes[p].Draw(g, open, dt);
            }
            SinceSoon += dt; SinceChange += dt;

            day = Mathf.MoveTowards(day, g.Over ? g.Box >= Place.Outs ? 0.95f : 0.42f : 1f, dt * 0.8f);
            int box = g.Over ? g.Box : -1;
            // Both stations have the same box open, so a lamp over each: the shader folds the hall in half
            bool lit = box >= 0 && box < Place.Outs;
            lampX = Mathf.Lerp(lampX, lit ? 1f : 0f, 1f - Mathf.Exp(-dt * 6f));
            BeltLook.Set(time, day, lit ? new Vector4(Place.OutX(box) * 0.75f, Place.OutZ(box), 1.9f, 0.85f * lampX) : new Vector4(0f, 0f, 1f, 0f));

            stage.Set(g, at, open && !g.Over ? late : 0f);
            foreach (var piece in stage.All) BeltLook.Draw(piece);
            audio.Draw(g, open, dt);
        }
    }
}
