using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Quiz.Sim
{
    public enum Sort { Choice, Truth, Number }

    public sealed class Question
    {
        public Sort Sort;
        /// <summary>1 to 3.</summary>
        public int Level = 1;
        public string Topic = "", Ask = "";
        /// <summary>Four, at Up, Left, Right and Down. Two for a true or false, at Left and Right.</summary>
        public string[] Answers = { "", "", "", "" };
        public Way Right;
        /// <summary>For a number: what it is, and what can be dialled.</summary>
        public int Exact, Low, High;
        /// <summary>Made up on the spot.</summary>
        public bool Quick;

        public string Answer(Way way) => way == Way.None ? "" : Answers[(int)way - 1];
        public string Truth => Sort == Sort.Number ? Exact.ToString(CultureInfo.InvariantCulture) : Answer(Right);
        /// <summary>The same for the same question, in every game and on every computer.</summary>
        public uint Key
        {
            get { uint h = 2166136261; foreach (char c in Ask) h = (h ^ c) * 16777619; return h; }
        }

        /// <summary>Puts four answers, the right one first, in any order.</summary>
        public void Deal(string[] four, Random dice)
        {
            Answers = (string[])four.Clone();
            int right = 0;
            for (int i = 3; i > 0; i--)
            {
                int j = dice.Next(i + 1);
                (Answers[i], Answers[j]) = (Answers[j], Answers[i]);
                if (right == i) right = j; else if (right == j) right = i;
            }
            Right = (Way)(right + 1);
        }

        public static string[] Yes(bool _ = true) => new[] { "", "TRUE", "FALSE", "" };
    }

    /// <summary>The list of questions: Resources/DropQuiz/Questions.txt, which says how to add some.</summary>
    public sealed class Bank
    {
        sealed class Line { public Question Q; public string[] Four; public uint Key; }
        readonly List<Line> lines = new List<Line>();
        /// <summary>Lines nobody could make sense of, for whoever wrote them.</summary>
        public readonly List<string> Wrong = new List<string>();
        /// <summary>What has been asked lately. It isn't asked again until most of the others have been.</summary>
        public readonly HashSet<uint> Asked = new HashSet<uint>();
        public int Count => lines.Count;
        static readonly Regex number = new Regex(@"^(-?\d+) \((-?\d+)-(-?\d+)\)$");

        public Bank(string text)
        {
            string topic = "";
            foreach (string raw in text.Split('\n'))
            {
                string s = raw.Trim();
                if (s.Length == 0 || s[0] == ';') continue;
                if (s[0] == '#') { topic = s.Substring(1).Trim(); continue; }
                var line = Read(s, topic);
                if (line == null) Wrong.Add(s); else lines.Add(line);
            }
        }

        static Line Read(string s, string topic)
        {
            int cut = s.LastIndexOf(" = ", StringComparison.Ordinal);
            if (cut < 3 || s[0] < '1' || s[0] > '3' || s[1] != ' ') return null;
            foreach (char c in s) if (c < 32 || c > 126) return null;
            string ask = s.Substring(2, cut - 2).Trim(), answer = s.Substring(cut + 3).Trim();
            var q = new Question { Topic = topic, Ask = ask, Level = s[0] - '0' };
            if (ask.Length == 0 || ask.Length > 110) return null;
            string[] four = null;
            if (answer == "true" || answer == "false") { q.Sort = Sort.Truth; q.Answers = Question.Yes(); q.Right = answer == "true" ? Way.Left : Way.Right; }
            else if (number.Match(answer) is Match m && m.Success)
            {
                q.Sort = Sort.Number;
                q.Exact = int.Parse(m.Groups[1].Value); q.Low = int.Parse(m.Groups[2].Value); q.High = int.Parse(m.Groups[3].Value);
                if (q.Exact < q.Low || q.Exact > q.High || q.High - q.Low < 4) return null;
            }
            else
            {
                four = answer.Split(new[] { " / " }, StringSplitOptions.None);
                if (four.Length != 4) return null;
                for (int i = 0; i < 4; i++)
                {
                    four[i] = four[i].Trim();
                    if (four[i].Length == 0 || four[i].Length > 26 || Array.IndexOf(four, four[i]) != i) return null;
                }
            }
            return new Line { Q = q, Four = four, Key = q.Key };
        }

        /// <summary>One that hasn't been asked lately, of that sort and as hard as that, or as near to it as there is.</summary>
        public Question Pick(Sort sort, int level, Random dice)
        {
            for (int again = 0; again < 2; again++)
            {
                for (int off = 0; off < 3; off++)
                {
                    int fresh = 0;
                    Line one = null;
                    foreach (var l in lines)
                        if (l.Q.Sort == sort && Math.Abs(l.Q.Level - level) == off && !Asked.Contains(l.Key) && dice.Next(++fresh) == 0) one = l;
                    if (one == null) continue;
                    Asked.Add(one.Key);
                    var q = one.Q;
                    var made = new Question { Sort = q.Sort, Level = q.Level, Topic = q.Topic, Ask = q.Ask, Answers = q.Answers, Right = q.Right, Exact = q.Exact, Low = q.Low, High = q.High };
                    if (one.Four != null) made.Deal(one.Four, dice);
                    return made;
                }
                // All of that sort have been asked: from the top.
                foreach (var l in lines) if (l.Q.Sort == sort) Asked.Remove(l.Key);
            }
            return null;
        }
    }

    /// <summary>Words as numbers, for what's sent to the other computer: three letters to a float, which holds 24 bits exactly.</summary>
    public static class Packed
    {
        public static int Floats(int letters) => 1 + (letters + 2) / 3;

        public static void Write(string s, List<float> to)
        {
            to.Add(s.Length);
            for (int i = 0; i < s.Length; i += 3)
            {
                int v = 0;
                for (int k = 0; k < 3; k++) v = v << 7 | (i + k < s.Length ? s[i + k] & 127 : 0);
                to.Add(v);
            }
        }

        /// <summary>null: that isn't one.</summary>
        public static string Read(float[] from, ref int at, int most = 200)
        {
            if (at >= from.Length) return null;
            float f = from[at++];
            if (!(f >= 0f && f <= most)) return null;
            int length = (int)f;
            if (at + (length + 2) / 3 > from.Length) return null;
            var s = new StringBuilder(length);
            for (int i = 0; i < length; i += 3)
            {
                float g = from[at++];
                int v = g >= 0f && g < 2097152f ? (int)g : 0;
                for (int k = 0; k < 3 && i + k < length; k++)
                {
                    char c = (char)(v >> 7 * (2 - k) & 127);
                    s.Append(c < 32 || c > 126 ? '?' : c);
                }
            }
            return s.ToString();
        }
    }
}
