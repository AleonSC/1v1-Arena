using System;
using System.Collections.Generic;
using UnityEngine;

namespace Buzz.Sim
{
    /// <summary>What comes off the things in a place when a drone scrapes along them.</summary>
    public enum Dust { Plain, Fluff, Needles, Crumbs, Wood, Sparks, Leaves, Earth }

    /// <summary>One of the places that a course goes through.</summary>
    public readonly struct Place
    {
        /// <summary>What Art/BuzzOff calls it; and what the players read when they come there, if anything.</summary>
        public readonly string Key, Name, Hint;
        public readonly Dust Dust;
        public Place(string key, string name, string hint, Dust dust = Dust.Plain) { Key = key; Name = name; Hint = hint; Dust = dust; }
    }

    /// <summary>
    /// Whoever lies in wait beside the course and reaches for the drones: the cat, or what a map has instead. It reaches from the
    /// shoulder: back a little to one side, across the course, and home again.
    /// </summary>
    public sealed class Reach
    {
        public Vector3 Shoulder, Rest;
        /// <summary>Where it draws back to and where it strikes, in the middle of both sides; and how far to the side that is.</summary>
        public Vector3 Ready, End, Aside, Beyond;
        /// <summary>How far out of the straight line from one to the other it swings.</summary>
        public Vector3 Bulge;
        /// <summary>How thick what it strikes with is, and what that hangs on; and how close they have to come.</summary>
        public float Big, Arm, Sees = 6.6f;
        /// <summary>How far along the course it strikes.</summary>
        public float S;

        /// <summary>The middle of what it strikes with.</summary>
        public Vector3 Paw(in Cat cat)
        {
            if (!cat.Busy) return Rest;
            float t = cat.T, side = cat.Side;
            Vector3 ready = Ready - Aside * side, end = End + Beyond * side;
            if (t < Cat.Strike) return Vector3.Lerp(Rest, ready, Smooth(t / (Cat.Strike * 0.8f)));
            if (t < Cat.Through)
            {
                float k = Smooth((t - Cat.Strike) / (Cat.Through - Cat.Strike));
                return Vector3.Lerp(ready, end, k) + Bulge * Mathf.Sin(k * Mathf.PI);
            }
            return Vector3.Lerp(end, Rest, Smooth((t - Cat.Through) / (Cat.Over - Cat.Through)));
        }

        public void Near(Vector3 p, in Cat cat, List<Thing> list)
        {
            if (!cat.Busy || (p - Shoulder).sqrMagnitude > 150f) return;
            var now = Paw(cat); var soon = cat; soon.T += 0.01f;
            var going = (Paw(soon) - now) * 100f;
            list.Add(new Thing { Kind = Kind.Paw, A = Vector3.Lerp(now, Shoulder, 0.18f), B = now, Half = new Vector3(Big, 0f, 0f), Going = going });
            list.Add(new Thing { Kind = Kind.Paw, A = Shoulder, B = now, Half = new Vector3(Arm, 0f, 0f), Going = going * 0.5f });
        }

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    }

    /// <summary>
    /// Something that moves by the clock alone, for the maps that came after the house: one model, where it is at any moment, and what
    /// of it is solid. The picture and the race both go by this.
    /// </summary>
    public sealed class Mover
    {
        public Kind Kind;
        /// <summary>Resources/BuzzOff/&lt;map&gt;/&lt;Model&gt;; null for drops and spray, which BuzzView draws itself.</summary>
        public string Model;
        public Func<float, Vector3> At;
        /// <summary>Null: it never turns.</summary>
        public Func<float, Quaternion> Turn;
        /// <summary>Its solid pieces, in its own axes round At.</summary>
        public Thing[] Solid = new Thing[0];
        /// <summary>How far from At any of it gets.</summary>
        public float Reach = 3f;
        /// <summary>How big a ball would keep about as much light off the things round it; 0: none worth telling.</summary>
        public float Shade;

        /// <summary>Faster than anything goes.</summary>
        const float Jump = 80f;

        public Quaternion TurnAt(float t) => Turn == null ? Quaternion.identity : Turn(t);

        public void Near(Vector3 p, float t, List<Thing> list)
        {
            var at = At(t);
            float far = Reach + 1.5f;
            if ((p - at).sqrMagnitude > far * far) return;
            float bit = 0.004f;
            var turn = TurnAt(t);
            var going = (At(t + bit) - at) / bit;
            if (going.sqrMagnitude > Jump * Jump) { bit = -bit; going = (At(t + bit) - at) / bit; } // about to start over somewhere else: as fast as it was
            var spin = Vector3.zero;
            if (Turn != null)
            {
                // How it turns: from where its own axes will be in a moment
                var next = TurnAt(t + bit);
                for (int i = 0; i < 3; i++)
                {
                    var axis = i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;
                    var a = turn * axis;
                    spin += Vector3.Cross(a, (next * axis - a) / bit) * 0.5f;
                }
            }
            foreach (var s in Solid)
            {
                var o = s;
                o.Kind = Kind; o.A = at + turn * s.A; o.B = at + turn * s.B;
                o.X = turn * s.X; o.Y = turn * s.Y; o.Z = turn * s.Z;
                o.Going = going; o.Spin = spin; o.Pivot = at;
                list.Add(o);
            }
        }
    }

    /// <summary>
    /// Somewhere to race: the way through it, what moves about in it, and who lies in wait there. Everything that stands still comes
    /// from Art/BuzzOff, in Resources/BuzzOff/Folder. The host picks one, and its number goes to the joiner with the race.
    /// </summary>
    public abstract class Map
    {
        public static readonly Map[] All = { new House(), new Garden(), new Arcade(), new Garage() };
        /// <summary>Never throws: the number may come from the other machine.</summary>
        public static Map Of(int which) => All[which >= 0 && which < All.Length ? which : 0];

        /// <summary>Any map but the one from last time; roll: 0 to 1, last: -1 if there was none.</summary>
        public static int Another(int last, float roll)
        {
            int n = Mathf.Min((int)(roll * (last < 0 ? All.Length : All.Length - 1)), All.Length - 1);
            return last >= 0 && n >= last && All.Length > 1 ? n + 1 : n;
        }

        public int Which => Array.IndexOf(All, this);
        public readonly string Name, Folder;
        public readonly Course Course;
        public readonly Place[] Places;
        public readonly Reach Reach;
        /// <summary>What moves in it; the house does that its own way, in Things.cs.</summary>
        public readonly Mover[] Movers;

        protected Map(string name, string folder, Course course, Place[] places, Reach reach, Mover[] movers)
        {
            Name = name; Folder = folder; Course = course; Places = places; Reach = reach; Movers = movers;
        }

        public Place Place(float s) => Places[Course.Area(s)];

        /// <summary>The first that moves with this model.</summary>
        public Mover Mover(string model) => Array.Find(Movers, m => m.Model == model);

        /// <summary>Adds every piece of what moves that could be within reach of p at that moment.</summary>
        public virtual void Near(Vector3 p, float t, in Cat cat, List<Thing> list)
        {
            foreach (var m in Movers) m.Near(p, t, list);
            Reach.Near(p, cat, list);
        }

        /// <summary>In among leaves, where nobody was meant to fly.</summary>
        public virtual bool Thick(Vector3 p, float s) => false;
    }
}
