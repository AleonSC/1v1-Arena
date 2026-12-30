using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cubes.Sim
{
    /// <summary>
    /// How a game goes over the line. The host sends all of it; the joiner sends what it did, and does that to its own copy at once,
    /// so that pieces come along without waiting for an answer. Until the host has heard of it, the joiner's half stays as it is there.
    /// </summary>
    public static class Online
    {
        const int Recent = 12, Head = 7 + Recent, PerPiece = 5, PerSide = 15 + Puzzle.Pieces * PerPiece;
        public const int Size = Head + 2 * PerSide;
        const int Queue = 6, PerOrder = 5;
        public const int SentSize = 8 + Queue * PerOrder;

        // ---- two numbers in one: a float holds 24 bits exactly
        static float Pack(float a, float b, float from, float to) => Level(a, from, to) * 4096f + Level(b, from, to);
        static int Level(float v, float from, float to) => Mathf.RoundToInt(Mathf.Clamp01((v - from) / (to - from)) * 4095f);
        static Vector2 Unpack(float f, float from, float to)
        {
            int v = (int)f;
            return new Vector2(from + (to - from) * (v / 4096) / 4095f, from + (to - from) * (v % 4096) / 4095f);
        }

        // ---------------------------------------------------------------- host to joiner

        /// <summary>The latest things that happened, numbered, so that the joiner misses none and hears none twice.</summary>
        public sealed class Log
        {
            public int Count;
            public readonly float[] Last = new float[Recent];
            public void Add(Moment m) { Last[Count % Recent] = (int)m.Kind + 32 * (m.Who + 1) + 128 * (m.What + 1); Count++; }
        }

        /// <summary>soon: the round is about to begin. on: it has.</summary>
        public static float[] Write(Table t, Log log, bool soon, bool on, float[] into)
        {
            if (into == null || into.Length != Size) into = new float[Size];
            int i = 0;
            into[i++] = t.Seed; into[i++] = t.Clock; into[i++] = (int)t.Phase; into[i++] = t.Winner; into[i++] = t.OverAt;
            into[i++] = (soon ? 1 : 0) + (on ? 2 : 0); into[i++] = log.Count;
            for (int k = 0; k < Recent; k++) into[i++] = log.Last[k];
            foreach (var s in t.Sides)
            {
                into[i++] = s.Hand.At.x; into[i++] = s.Hand.At.y; into[i++] = s.Hand.High; into[i++] = s.Hand.Twist; into[i++] = s.Hand.View;
                into[i++] = s.Held; into[i++] = s.Right; into[i++] = s.RightAt; into[i++] = s.Last; into[i++] = s.Charge; into[i++] = s.Fist; into[i++] = s.Busy;
                into[i++] = s.Braced ? 1f : 0f; into[i++] = s.Heard; into[i++] = s.Numb;
                foreach (var p in s.Pieces)
                {
                    into[i++] = (int)p.Where + 4 * p.Slot + 80 * p.Twist + 240 * Mathf.RoundToInt(Mathf.Clamp(p.Yaw + 32f, 0f, 64f) * 4f);
                    into[i++] = Pack(p.At.x, p.At.y, -0.7f, 0.9f); into[i++] = Pack(p.From.x, p.From.y, -0.7f, 0.9f);
                    into[i++] = p.Left; into[i++] = Pack(p.Start, p.Long, 0f, 2f);
                }
            }
            return into;
        }

        static void Read(float[] d, int i, Side s)
        {
            s.Hand.At = new Vector2(d[i], d[i + 1]); s.Hand.High = d[i + 2]; s.Hand.Twist = (int)d[i + 3]; s.Hand.View = Mathf.Clamp((int)d[i + 4], 0, Puzzle.Views - 1);
            s.Held = (int)d[i + 5]; s.Right = (int)d[i + 6]; s.RightAt = d[i + 7]; s.Last = (int)d[i + 8]; s.Charge = d[i + 9]; s.Fist = d[i + 10]; s.Busy = d[i + 11];
            s.Braced = d[i + 12] > 0.5f; s.Heard = (int)d[i + 13]; s.Numb = d[i + 14];
            i += 15;
            for (int n = 0; n < Puzzle.Pieces; n++, i += PerPiece)
            {
                int v = (int)d[i];
                Vector2 more = Unpack(d[i + 4], 0f, 2f);
                s.Pieces[n] = new Piece
                {
                    Where = (Where)(v % 4), Slot = v / 4 % 20, Twist = v / 80 % 3, Yaw = v / 240 / 4f - 32f,
                    At = Unpack(d[i + 1], -0.7f, 0.9f), From = Unpack(d[i + 2], -0.7f, 0.9f), Left = d[i + 3], Start = more.x, Long = more.y,
                };
            }
        }

        // ---------------------------------------------------------------- the joiner

        /// <summary>The joiner's copy of the game. Spectators have one as well, and give no orders.</summary>
        public sealed class Follower
        {
            public Table Table = new Table(0);
            /// <summary>What happened since the last frame. Whoever shows it empties it.</summary>
            public readonly List<Moment> Happened = new List<Moment>();
            public bool Soon, On;
            readonly bool watching;
            readonly float[] queue = new float[Queue * PerOrder];
            int sent, seen = -1;
            float unheard;

            public Follower(bool watching) => this.watching = watching;

            /// <summary>Does it here at once, and tells the host.</summary>
            public bool Do(Order o)
            {
                // The fist is down already, here too. The host waits to hear just that: see Table.Judged.
                if (o.Verb == Verb.Act && Table.Threatened(1) && Table.TimeToHold(1) <= 0f) return false;
                if (watching || !Table.Do(1, o)) return false; // it can't be done: no need to ask
                // When that was, and whether it was too early here.
                if (o.Verb == Verb.Act) { o.At = new Vector2(Table.Clock, 0f); foreach (var m in Table.Moments) if (m.Kind == Happening.Early) o.What = Table.TooSoon; }
                int k = sent % Queue * PerOrder;
                queue[k] = (int)o.Verb; queue[k + 1] = o.What; queue[k + 2] = o.Twist; queue[k + 3] = o.At.x; queue[k + 4] = o.At.y;
                sent++;
                unheard = 0f;
                foreach (var m in Table.Moments) if (m.Kind != Happening.Won) Happened.Add(m);
                Table.Moments.Clear();
                if (Table.Phase == Phase.Over) { Table.Phase = Phase.Build; Table.Winner = -1; } // that's for the host to say
                return true;
            }

            static bool Mine(Happening k) => k == Happening.Took || k == Happening.Put || k == Happening.Fitted || k == Happening.Loose || k == Happening.Pulled || k == Happening.FistUp || k == Happening.Braced || k == Happening.Early || k == Happening.Close;

            public void Receive(float[] d)
            {
                if (d == null || d.Length != Size) return;
                int seed = (int)d[0];
                if (seed != Table.Seed) { Table = new Table(seed) { Clock = d[1] }; seen = -1; sent = 0; Happened.Clear(); }
                var t = Table;
                float off = d[1] - t.Clock;
                t.Clock = Mathf.Abs(off) > 0.25f ? d[1] : t.Clock + off * 0.15f;
                t.Phase = (Phase)(int)d[2]; t.Winner = (int)d[3]; t.OverAt = d[4];
                Soon = ((int)d[5] & 1) != 0; On = ((int)d[5] & 2) != 0;

                int count = (int)d[6];
                if (seen < 0) seen = Mathf.Max(0, count - 2);
                for (int k = Mathf.Max(seen, count - Recent); k < count; k++)
                {
                    int v = (int)d[7 + k % Recent];
                    var m = new Moment { Kind = (Happening)(v % 32), Who = v / 32 % 4 - 1, What = v / 128 - 1 };
                    if (watching || m.Who != 1 || !Mine(m.Kind)) Happened.Add(m);
                }
                seen = count;

                Read(d, Head, t.Sides[0]);
                // Our own half: once the host has done what we did. If it never says so, the line was cut in between.
                if (watching || (int)d[Head + PerSide + 13] >= sent || unheard > 1f)
                {
                    var hand = t.Sides[1].Hand;
                    Read(d, Head + PerSide, t.Sides[1]);
                    if (!watching) t.Sides[1].Hand = hand; // nobody knows that better
                }
            }

            public void Run(float dt)
            {
                if (On) Table.Clock += dt;
                unheard += dt;
            }

            /// <summary>What to send the host: the last few orders, and where the hand is.</summary>
            public float[] Send()
            {
                if (watching) return null;
                var d = new float[SentSize]; // handed over, so a new one each time
                var h = Table.Sides[1].Hand;
                d[0] = Table.Seed; d[1] = sent; d[2] = h.At.x; d[3] = h.At.y; d[4] = h.High; d[5] = h.Twist; d[6] = h.View; d[7] = Table.Clock;
                Array.Copy(queue, 0, d, 8, queue.Length);
                return d;
            }
        }

        /// <summary>The host's side of that.</summary>
        public static void Hear(Table t, float[] d)
        {
            if (d == null || d.Length != SentSize || (int)d[0] != t.Seed) return; // still from the round before
            foreach (float v in d) if (float.IsNaN(v) || float.IsInfinity(v)) return;
            var s = t.Sides[1];
            int sent = (int)d[1];
            for (int k = Mathf.Max(s.Heard, sent - Queue); k < sent; k++)
            {
                int i = 8 + k % Queue * PerOrder;
                t.Do(1, new Order { Verb = (Verb)(int)d[i], What = (int)d[i + 1], Twist = (int)d[i + 2], At = new Vector2(d[i + 3], d[i + 4]) });
            }
            s.Heard = Mathf.Max(s.Heard, sent);
            s.Sees = Mathf.Max(0f, d[7]);
            t.Steer(1, new Hand { At = new Vector2(d[2], d[3]), High = d[4], Twist = (int)d[5], View = (int)d[6] });
        }
    }
}
