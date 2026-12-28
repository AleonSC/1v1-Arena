using UnityEngine;

namespace Fold.Sim
{
    /// <summary>A gust that a player blows at their own plane.</summary>
    public struct Puff
    {
        /// <summary>The step it begins with. 0: there is none.</summary>
        public int Tick;
        /// <summary>Where it blows to, in the town. No longer than 1.</summary>
        public Vector3 Way;

        /// <summary>
        /// The air of a gust that began so many seconds ago. It comes and goes softly. One from the side is stronger under the wing
        /// it reaches first, so the plane leans over and turns away from it. What the plane makes of that is up to Flight.cs, like
        /// with any other wind: a heavy one takes longer to turn.
        /// </summary>
        public static Air Blows(Vector3 way, float since)
        {
            var air = new Air();
            if (since <= 0f || since >= Rules.GustSeconds) return air;
            float k = Mathf.Sin(since / Rules.GustSeconds * Mathf.PI);
            k *= k;
            air.Move = new Vector3(way.x * Rules.GustSide, way.y * (way.y > 0f ? Rules.GustLift : Rules.GustSink), way.z * Rules.GustSide) * k;
            air.X.y = -way.x * Rules.GustLean * k;
            air.Z.y = -way.z * Rules.GustLean * k;
            return air;
        }

        /// <summary>In the step that begins at this tick.</summary>
        public Air At(int tick) => Tick == 0 ? default : Blows(Way, (tick + 1 - Tick) * Rules.Dt);

        /// <summary>From how the player sees it, right and up from behind their plane, to a way in the town.</summary>
        public static Vector3 Seen(Vector2 push, in Body from)
        {
            push = Vector2.ClampMagnitude(push, 1f);
            var ahead = new Vector3(from.Vel.x, 0f, from.Vel.z);
            if (ahead.sqrMagnitude < 0.25f) ahead = new Vector3(from.Ahead.x, 0f, from.Ahead.z);
            ahead = ahead.sqrMagnitude < 1e-4f ? Vector3.forward : ahead.normalized;
            return Vector3.Cross(Vector3.up, ahead) * push.x + Vector3.up * push.y;
        }
    }

    /// <summary>How much a player can still blow, and the gusts that may still be in the air. It all follows from when they blew.</summary>
    public struct Breath
    {
        public int Blown;
        /// <summary>What was left right after the last gust began.</summary>
        public float Left;
        public Puff Last, Before;

        /// <summary>How many gusts there are in it at this moment: Rules.Gusts at most.</summary>
        public float Now(int tick) => Blown == 0 ? Rules.Gusts : Mathf.Clamp(Left + (tick - Last.Tick) * Rules.Dt / Rules.GustRefill, 0f, Rules.Gusts);

        /// <summary>One straight after the other doesn't work: the last one has to be nearly over.</summary>
        public bool Waits(int tick) => Blown > 0 && (tick - Last.Tick) * Rules.Dt < Rules.GustGap;

        /// <summary>False, and nothing happens, if they can't.</summary>
        public bool Blow(int tick, Vector3 way)
        {
            float has = Now(tick);
            if (has < 0.999f || Waits(tick)) return false;
            Before = Last;
            Last = new Puff { Tick = tick, Way = way };
            Left = has - 1f;
            Blown++;
            return true;
        }

        public Air At(int tick)
        {
            Air a = Last.At(tick), b = Before.At(tick);
            a.Move += b.Move; a.X += b.X; a.Y += b.Y; a.Z += b.Z;
            return a;
        }

        public void Sync(Tape t) { t.Do(ref Blown); t.Do(ref Left); t.Do(ref Last.Tick); t.Do(ref Last.Way); t.Do(ref Before.Tick); t.Do(ref Before.Way); }
    }
}
