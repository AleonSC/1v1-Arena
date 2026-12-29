using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Foresight.Tests
{
    /// <summary>The host's machine, the joiner's, and the time that everything takes from one to the other. For the tests of every game that plays ahead.</summary>
    public sealed class Line<T>
    {
        readonly IGame host;
        readonly Hands hands;
        readonly Follower<T> joiner;
        readonly System.Random random = new System.Random(5);
        readonly List<(double at, float[] data)> down = new List<(double, float[])>(), up = new List<(double, float[])>();
        readonly double latency, jitter, hostFrame, joinerFrame;
        readonly float dt;
        readonly bool wide;
        /// <summary>One step of the host's game, with this pressed by the joiner.</summary>
        public Action<long> Step;
        /// <summary>What the joiner presses in this frame of theirs.</summary>
        public Func<long> Press = () => 0;
        /// <summary>How fast the host's clock is running, once the game has begun.</summary>
        public Func<float> Pace = () => 1f;
        /// <summary>After every frame of the joiner's, and after every step of the host's.</summary>
        public Action Seen, Stepped;
        double clock, hostNext, joinerNext = 0.003, wordNext;
        const double begins = 1;
        float leftover;
        long held;
        int stride;
        public double Clock => clock;
        /// <summary>The longest word so far, in numbers.</summary>
        public int Longest { get; private set; }

        public Line(IGame host, Hands hands, Follower<T> joiner, float dt, double latency, double jitter, double hostFps, double joinerFps, bool wide = false)
        {
            this.wide = wide;
            this.host = host; this.hands = hands; this.joiner = joiner; this.dt = dt;
            this.latency = latency; this.jitter = jitter;
            hostFrame = 1 / hostFps; joinerFrame = 1 / joinerFps;
        }

        void Send(List<(double at, float[] data)> way, float[] data)
        {
            if (data == null) return;
            double at = clock + latency + jitter * random.NextDouble();
            if (way.Count > 0) at = Math.Max(at, way[way.Count - 1].at); // nothing overtakes
            way.Add((at, (float[])data.Clone()));
        }

        static IEnumerable<float[]> Arrived(List<(double at, float[] data)> way, double now)
        {
            while (way.Count > 0 && way[0].at <= now) { var data = way[0].data; way.RemoveAt(0); yield return data; }
        }

        public void Run(double seconds)
        {
            for (double end = clock + seconds; clock < end;)
            {
                if (hostNext <= joinerNext) { clock = hostNext; hostNext += hostFrame; HostFrame(); }
                else { clock = joinerNext; joinerNext += joinerFrame; JoinerFrame(); }
            }
        }

        void HostFrame()
        {
            foreach (var d in Arrived(up, clock)) { hands.Hear(d, host.Tick); held = Hands.Read(d, 0, wide); }
            bool running = clock >= begins;
            float pace = running ? Pace() : 0f;
            if (clock >= wordNext) // taken before the game moves on, as in GameManager
            {
                wordNext = clock + 1 / 30.0;
                var word = hands.Write(host, host.Tick > 0 ? pace : 0f, leftover, stride);
                Longest = Math.Max(Longest, word.Length);
                Send(down, word);
            }
            if (!running) return;
            stride = Mathf.CeilToInt((float)hostFrame * pace / dt);
            for (leftover += (float)hostFrame * pace; leftover >= dt; leftover -= dt)
            {
                Step(hands.For(host.Tick + 1, held));
                Stepped?.Invoke();
            }
        }

        void JoinerFrame()
        {
            foreach (var d in Arrived(down, clock)) joiner.Receive(d);
            Send(up, joiner.Send());
            joiner.Run((float)joinerFrame, Press());
            Seen?.Invoke();
        }
    }

    public static class Copies
    {
        /// <summary>Lists what isn't the same in two objects, however deep down.</summary>
        /// <param name="skip">Is this field, of this class, meant to be different?</param>
        public static List<string> Compare(object a, object b, Func<FieldInfo, bool> skip)
        {
            var wrong = new List<string>();
            Compare(a, b, a.GetType().Name, skip, new HashSet<object>(), wrong);
            return wrong;
        }

        static void Compare(object a, object b, string path, Func<FieldInfo, bool> skip, HashSet<object> been, List<string> wrong)
        {
            if (ReferenceEquals(a, b)) return;
            if (a == null || b == null) { wrong.Add(path); return; }
            Type type = a.GetType();
            if (type.IsPrimitive || type.IsEnum) { if (!a.Equals(b)) wrong.Add($"{path}: {a} and {b}"); return; }
            if (a is Delegate || a is string) return;
            if (!type.IsValueType && !been.Add(a)) return;
            if (a is IList list)
            {
                if (list.Count != ((IList)b).Count) wrong.Add($"{path}: {list.Count} and {((IList)b).Count} long");
                IEnumerator one = list.GetEnumerator(), other = ((IList)b).GetEnumerator();
                for (int i = 0; one.MoveNext() && other.MoveNext(); i++) Compare(one.Current, other.Current, $"{path}[{i}]", skip, been, wrong);
                return;
            }
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (!skip(field)) Compare(field.GetValue(a), field.GetValue(b), path + "." + field.Name, skip, been, wrong);
        }
    }
}
