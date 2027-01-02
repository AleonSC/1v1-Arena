using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Quiz.Sim;
using UnityEngine;

namespace Quiz.Tests
{
    /// <summary>The rules of Drop Quiz, and its list of questions. See README "Tests".</summary>
    public class QuizTests
    {
        const float Dt = 1f / 60f;
        static string Text => File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "DropQuiz", "Questions.txt"));
        static readonly Pad Go = new Pad { Go = true };
        static Pad Pick(Way way) => new Pad { Pick = way };
        static Way Bad(Question q) => q.Right == Way.Left ? Way.Right : Way.Left;

        static Question Four(int level = 1) => new Question { Sort = Sort.Choice, Level = level, Ask = "What is the right answer to this one?", Answers = new[] { "a", "b", "c", "d" }, Right = Way.Down };
        static Question Dial(int exact = 50) => new Question { Sort = Sort.Number, Ask = "How many?", Exact = exact, Low = 0, High = 100 };

        static QuizSim Asking(Question q = null, int seed = 1)
        {
            var sim = new QuizSim(new Bank(Text), seed);
            sim.Step(default, default, Dt);
            sim.Begin(q ?? Four());
            Until(sim, Phase.Ask);
            return sim;
        }

        static void Run(QuizSim sim, float seconds, Pad a = default, Pad b = default) { for (int n = Mathf.RoundToInt(seconds * 60f); n > 0; n--) sim.Step(a, b, Dt); }
        static void Until(QuizSim sim, Phase phase) { for (int n = 0; sim.Phase != phase; n++) { Assert.Less(n, 60 * 60, "never got to " + phase); sim.Step(default, default, Dt); } }
        static bool Told(QuizSim sim, Happening what) => sim.Moments.Take(Math.Min(sim.MomentCount, QuizSim.Kept)).Any(m => m.Kind == what);

        // ---------------------------------------------------------------- the list

        [Test]
        public void EveryLineOfTheListIsAQuestion()
        {
            var bank = new Bank(Text);
            Assert.IsEmpty(bank.Wrong);
            Assert.GreaterOrEqual(bank.Count, 380);
        }

        [Test]
        public void ItHasEnoughOfEverySortAndLevel()
        {
            var bank = new Bank(Text);
            var dice = new System.Random(1);
            foreach (Sort sort in Enum.GetValues(typeof(Sort)))
                for (int level = 1; level <= 3; level++)
                {
                    var q = bank.Pick(sort, level, dice);
                    Assert.IsNotNull(q); Assert.AreEqual(sort, q.Sort); Assert.AreEqual(level, q.Level);
                }
        }

        [Test]
        public void NothingIsAskedTwiceUntilAllHaveBeen()
        {
            var bank = new Bank(Text);
            var dice = new System.Random(2);
            var seen = new HashSet<string>();
            for (int i = 0; i < 250; i++) Assert.IsTrue(seen.Add(bank.Pick(Sort.Choice, 1 + i % 3, dice).Ask));
            for (int i = 0; i < 400; i++) Assert.IsNotNull(bank.Pick(Sort.Choice, 1 + i % 3, dice));
        }

        [Test]
        public void TheRightAnswerIsDealtToEveryPlace()
        {
            var dice = new System.Random(3);
            var places = new int[5];
            for (int i = 0; i < 400; i++)
            {
                var q = new Question();
                q.Deal(new[] { "right", "x", "y", "z" }, dice);
                Assert.AreEqual("right", q.Truth);
                CollectionAssert.AreEquivalent(new[] { "right", "x", "y", "z" }, q.Answers);
                places[(int)q.Right]++;
            }
            for (int i = 1; i < 5; i++) Assert.Greater(places[i], 60);
        }

        [Test]
        public void BadLinesAreLeftOutAndTold()
        {
            var bank = new Bank("# X\n1 Good? = a / b / c / d\n1 Three? = a / b / c\n4 Level? = true\n1 Twice? = a / a / b / c\n1 Out of range? = 9 (1-5)\nnonsense\n2 Fine. = false\n");
            Assert.AreEqual(2, bank.Count);
            Assert.AreEqual(5, bank.Wrong.Count);
        }

        [Test]
        public void QuestionsMadeUpOnTheSpotHaveOneRightAnswer()
        {
            var dice = new System.Random(4);
            var bank = new Bank(Text);
            var asked = Enumerable.Range(0, 5).Select(i => bank.Pick(Sort.Choice, 1, dice)).ToList();
            for (int i = 0; i < 3000; i++)
            {
                var q = Maker.Make(1 + i % 3, dice, i % 2 == 0 ? asked : new List<Question>());
                Assert.AreEqual(4, q.Answers.Distinct().Count(), q.Ask);
                Assert.IsTrue(q.Answers.All(a => a.Length > 0 && a.Length < 23 && a.All(c => c >= 32 && c < 127)), q.Ask);
                Assert.LessOrEqual(q.Ask.Length, 100);
                var w = q.Ask.Split(' ', '?');
                if (q.Ask.Contains(" plus ")) Assert.AreEqual(int.Parse(w[2]) + int.Parse(w[4]), int.Parse(q.Truth));
                if (q.Ask.Contains(" minus ")) Assert.AreEqual(int.Parse(w[2]) - int.Parse(w[4]), int.Parse(q.Truth));
                if (q.Ask.Contains(" times ") && q.Topic == "Sums") Assert.AreEqual(int.Parse(w[2]) * int.Parse(w[4]), int.Parse(q.Truth));
                if (q.Ask.StartsWith("Which is the"))
                {
                    int Worth(string s) { var p = s.Split(' '); return p[1] == "+" ? int.Parse(p[0]) + int.Parse(p[2]) : int.Parse(p[0]) - int.Parse(p[2]); }
                    var all = q.Answers.Select(Worth).ToList();
                    Assert.AreEqual(4, all.Distinct().Count());
                    Assert.AreEqual(q.Ask.Contains("biggest") ? all.Max() : all.Min(), Worth(q.Truth));
                }
            }
        }

        [Test]
        public void WordsSurviveBeingSentAsNumbers()
        {
            foreach (string s in new[] { "", "a", "ab", "What is 2 + 2?", "\"Quotes\", (brackets) & ~all~ the rest" })
            {
                var sent = new List<float> { 7f };
                Packed.Write(s, sent);
                Assert.AreEqual(1 + Packed.Floats(s.Length), sent.Count);
                int at = 1;
                Assert.AreEqual(s, Packed.Read(sent.ToArray(), ref at));
                Assert.AreEqual(sent.Count, at);
            }
            int from = 0;
            Assert.IsNull(Packed.Read(new[] { 90f, 1f }, ref from), "cut off");
            from = 0;
            Assert.IsNull(Packed.Read(new[] { float.NaN }, ref from));
        }

        // ---------------------------------------------------------------- the buzzer

        [Test]
        public void BuzzingEarlyHidesTheRest()
        {
            var sim = Asking();
            Run(sim, 0.5f);
            sim.Step(default, Go, Dt);
            Assert.AreEqual(Phase.Answer, sim.Phase);
            Assert.AreEqual(1, sim.Turn);
            int shown = QuizSim.Shown(sim.Q, sim.Clock);
            Assert.Less(shown, sim.Q.Ask.Length);
            Run(sim, 1f);
            Assert.AreEqual(shown, QuizSim.Shown(sim.Q, sim.Clock));
        }

        [Test]
        public void OnlineTheEarlierBuzzWinsEvenIfItArrivesLater()
        {
            var sim = Asking();
            sim.Grace = 0.15f;
            Run(sim, 1f);
            sim.Step(Go, default, Dt);
            Assert.AreEqual(Phase.Close, sim.Phase);
            Run(sim, 0.05f);
            sim.Buzz(1, sim.Clock - 0.1f);
            Until(sim, Phase.Answer);
            Assert.AreEqual(1, sim.Turn);

            sim = Asking();
            sim.Grace = 0.15f;
            Run(sim, 1f);
            sim.Step(Go, default, Dt);
            sim.Buzz(1, sim.Clock + 0.05f);
            Until(sim, Phase.Answer);
            Assert.AreEqual(0, sim.Turn);
        }

        [Test]
        public void BothAtOnceIsACoinToss()
        {
            int first = 0;
            for (int seed = 0; seed < 200; seed++) { var sim = Asking(seed: seed); Run(sim, 0.5f); sim.Step(Go, Go, Dt); if (sim.Turn == 0) first++; }
            Assert.That(first, Is.InRange(70, 130));
        }

        // ---------------------------------------------------------------- answers

        [Test]
        public void ARightAnswerCostsTheOtherABolt()
        {
            var sim = Asking();
            sim.Step(Go, default, Dt);
            sim.Step(Pick(sim.Q.Right), default, Dt);
            Assert.AreEqual(Rules.Bolts, sim.Bolts[1], "not before the drums are over");
            Until(sim, Phase.Reveal);
            Assert.AreEqual(Rules.Bolts, sim.Bolts[0]);
            Assert.AreEqual(Rules.Bolts - 1, sim.Bolts[1]);
        }

        [Test]
        public void AWrongAnswerOrNoneCostsYourOwn()
        {
            var sim = Asking();
            sim.Step(Go, default, Dt);
            sim.Step(Pick(Bad(sim.Q)), default, Dt);
            Until(sim, Phase.Reveal);
            Assert.AreEqual(Rules.Bolts - 1, sim.Bolts[0]);
            sim = Asking();
            sim.Step(default, Go, Dt);
            Until(sim, Phase.Reveal);
            Assert.AreEqual(Rules.Bolts - 1, sim.Bolts[1]);
            Assert.IsTrue(Told(sim, Happening.Silent));
        }

        [Test]
        public void ADareHandsItOver()
        {
            var sim = Asking();
            sim.Step(Go, default, Dt);
            Run(sim, 0.4f);
            sim.Step(Go, default, Dt);
            Assert.AreEqual(Phase.Dared, sim.Phase);
            Assert.AreEqual(1, sim.Turn);
            Assert.AreEqual(Rules.Dares - 1, sim.Dares[0]);
            Assert.AreEqual(sim.Q.Ask.Length, QuizSim.Shown(sim.Q, sim.Clock), "they get to read all of it");
            sim.Step(Pick(Way.Up), default, Dt);
            Assert.AreEqual(Way.None, sim.Picks[0], "it's not theirs any more");
            sim.Step(default, Pick(sim.Q.Right), Dt);
            Until(sim, Phase.Reveal);
            Assert.AreEqual(Rules.Bolts - 1, sim.Bolts[0], "that was a mistake");
        }

        [Test]
        public void NoDaresLeftNoDare()
        {
            var sim = Asking();
            sim.Dares[0] = 0;
            sim.Step(Go, default, Dt);
            Run(sim, 0.5f);
            sim.Step(Go, default, Dt);
            Assert.AreEqual(Phase.Answer, sim.Phase);
        }

        [Test]
        public void IfNobodyBuzzesBothAnswer()
        {
            var sim = Asking();
            Until(sim, Phase.Everyone);
            sim.Step(Pick(sim.Q.Right), default, Dt);
            sim.Step(Pick(Bad(sim.Q)), Pick(Bad(sim.Q)), Dt);
            Assert.AreEqual(sim.Q.Right, sim.Picks[0], "no second thoughts");
            Until(sim, Phase.Reveal);
            Assert.AreEqual(Rules.Bolts, sim.Bolts[0]);
            Assert.AreEqual(Rules.Bolts - 1, sim.Bolts[1]);
        }

        [Test]
        public void TheyNeverBothDropAtOnce()
        {
            var sim = Asking();
            sim.Bolts[0] = sim.Bolts[1] = 1;
            Until(sim, Phase.Reveal);
            Assert.AreEqual(1, sim.Bolts[0]); Assert.AreEqual(1, sim.Bolts[1]);
            Assert.IsTrue(Told(sim, Happening.Mercy));
        }

        [Test]
        public void TrueOrFalseTakesOnlyLeftOrRight()
        {
            var sim = Asking(new Question { Sort = Sort.Truth, Ask = "Fish swim.", Answers = Question.Yes(), Right = Way.Left });
            sim.Step(Go, default, Dt);
            sim.Step(Pick(Way.Up), default, Dt);
            Assert.AreEqual(Phase.Answer, sim.Phase);
            sim.Step(Pick(Way.Left), default, Dt);
            Until(sim, Phase.Reveal);
            Assert.AreEqual(1, sim.Verdict[0]);
        }

        // ---------------------------------------------------------------- the dials

        [Test]
        public void ATapIsOneAndHoldingRuns()
        {
            var sim = Asking(Dial());
            Until(sim, Phase.Dial);
            sim.Dials[0] = sim.Dials[1] = 50f;
            sim.Step(new Pad { Turn = 1 }, new Pad { Turn = -1 }, Dt);
            Run(sim, 0.1f);
            Assert.AreEqual(51, QuizSim.Reads(sim.Dials[0])); Assert.AreEqual(49, QuizSim.Reads(sim.Dials[1]));
            Run(sim, 5f, new Pad { Turn = 1 });
            Assert.AreEqual(100, QuizSim.Reads(sim.Dials[0]));
        }

        [Test]
        public void TheNearestWins()
        {
            var sim = Asking(Dial(70));
            Until(sim, Phase.Dial);
            sim.Dials[0] = 60f; sim.Dials[1] = 81f;
            Until(sim, Phase.Reveal);
            Assert.AreEqual(Rules.Bolts, sim.Bolts[0]); Assert.AreEqual(Rules.Bolts - 1, sim.Bolts[1]);
        }

        [Test]
        public void EquallyFarOffCostsNobodyAnything()
        {
            var sim = Asking(Dial(70));
            Until(sim, Phase.Dial);
            sim.Dials[0] = 60f; sim.Dials[1] = 80f;
            Until(sim, Phase.Reveal);
            Assert.AreEqual(Rules.Bolts * 2, sim.Bolts[0] + sim.Bolts[1]);
            Assert.IsTrue(Told(sim, Happening.DeadHeat));
        }

        [Test]
        public void ExactlyRightPutsABoltBack()
        {
            var sim = Asking(Dial(70));
            sim.Bolts[0] = 2;
            Until(sim, Phase.Dial);
            sim.Dials[0] = 70f; sim.Dials[1] = 71f;
            Until(sim, Phase.Reveal);
            Assert.AreEqual(3, sim.Bolts[0]);
            Assert.IsTrue(Told(sim, Happening.Bullseye));
        }

        // ---------------------------------------------------------------- the end

        [Test]
        public void WithoutBoltsTheTrapdoorOpens()
        {
            var sim = Asking();
            sim.Bolts[1] = 1;
            sim.Step(Go, default, Dt);
            sim.Step(Pick(sim.Q.Right), default, Dt);
            Until(sim, Phase.Fall);
            Assert.AreEqual(0, sim.Winner);
            Until(sim, Phase.Done);
        }

        static QuizSim Play(Bank bank, int seed, float a, float b, out float time)
        {
            var sim = new QuizSim(bank, seed);
            Brain x = new Brain(sim, 0, a, seed * 2 + 1), y = new Brain(sim, 1, b, seed * 2 + 2);
            for (time = 0f; time < 600f && sim.Phase != Phase.Done; time += Dt) sim.Step(x.Think(Dt), y.Think(Dt), Dt);
            return sim;
        }

        [Test]
        public void EveryGameEndsInTimeAndNeitherSideIsBetter()
        {
            var bank = new Bank(Text);
            int first = 0, late = 0, games = 200;
            for (int seed = 0; seed < games; seed++)
            {
                var sim = Play(bank, seed, 0.5f, 0.5f, out float time);
                Assert.AreEqual(Phase.Done, sim.Phase);
                if (sim.Winner == 0) first++;
                if (time > 240f) late++;
            }
            Assert.That(first, Is.InRange(games * 0.37f, games * 0.63f));
            Assert.AreEqual(0, late);
        }

        [Test]
        public void KnowingMoreWins()
        {
            var bank = new Bank(Text);
            int won = 0;
            for (int seed = 0; seed < 40; seed++) if (Play(bank, seed, seed % 2 == 0 ? 1f : 0f, seed % 2 == 0 ? 0f : 1f, out _).Winner == seed % 2) won++;
            Assert.GreaterOrEqual(won, 34);
        }

        // ---------------------------------------------------------------- online

        static QuizState Snap(QuizSim sim, float total) { var s = new QuizState(); s.Take(sim, 5, total, 1f); return s; }

        [Test]
        public void TheJoinerGetsTheWholeShow()
        {
            var sim = new QuizSim(new Bank(Text), 21);
            Brain a = new Brain(sim, 0, 0.7f, 1), b = new Brain(sim, 1, 0.7f, 2);
            QuizState last = null;
            float total = 0f; int sent = 0, most = 0;
            for (int n = 0; sim.Phase != Phase.Done && n < 60 * 300; n++, total += Dt)
            {
                sim.Step(a.Think(Dt), b.Think(Dt), Dt);
                if (n % 5 != 0) continue;
                var here = Snap(sim, total);
                var line = here.Write(null);
                var there = new QuizState();
                Assert.IsTrue(there.Read(line, last));
                last = there; sent++; most = Math.Max(most, line.Length);
                Assert.AreEqual((here.Phase, here.Round, here.Buzzer, here.Turn, here.Winner, here.Time, here.Clock, here.MomentCount), (there.Phase, there.Round, there.Buzzer, there.Turn, there.Winner, there.Time, there.Clock, there.MomentCount));
                Assert.AreEqual((here.Q.Ask, here.Q.Topic, here.Q.Sort, here.Q.Right, here.Q.Exact, here.Q.Low, here.Q.High), (there.Q.Ask, there.Q.Topic, there.Q.Sort, there.Q.Right, there.Q.Exact, there.Q.Low, there.Q.High));
                CollectionAssert.AreEqual(here.Q.Answers, there.Q.Answers);
                CollectionAssert.AreEqual(here.Bolts, there.Bolts); CollectionAssert.AreEqual(here.Dares, there.Dares); CollectionAssert.AreEqual(here.Verdict, there.Verdict);
                CollectionAssert.AreEqual(here.Picks, there.Picks); CollectionAssert.AreEqual(here.Dials, there.Dials);
                for (int i = Math.Max(0, here.MomentCount - QuizSim.Kept); i < here.MomentCount; i++)
                    Assert.AreEqual((here.Moments[i % QuizSim.Kept].Kind, here.Moments[i % QuizSim.Kept].Who, here.Moments[i % QuizSim.Kept].What), (there.Moments[i % QuizSim.Kept].Kind, there.Moments[i % QuizSim.Kept].Who, there.Moments[i % QuizSim.Kept].What));
            }
            Assert.Greater(sent, 200);
            Assert.Less(most, 256);
        }

        [Test]
        public void SomebodyWhoComesInHalfwayStillGetsTheQuestion()
        {
            var sim = Asking();
            var state = new QuizState();
            Assert.IsTrue(state.Read(Snap(sim, 3f).Write(null), null));
            Assert.AreEqual(sim.Q.Ask, state.Q.Ask);
            CollectionAssert.AreEqual(sim.Q.Answers, state.Q.Answers);
        }

        [Test]
        public void HalfAnUpdateOrNonsenseIsLeftAlone()
        {
            var line = Snap(Asking(), 1f).Write(null);
            var state = new QuizState();
            Assert.IsFalse(state.Read(null, null));
            Assert.IsFalse(state.Read(line.Take(20).ToArray(), null));
            line[3] = float.NaN;
            Assert.IsFalse(state.Read(line, null));
        }

        [Test]
        public void TheOthersPickStaysASecretUntilTheReveal()
        {
            var sim = Asking();
            Until(sim, Phase.Everyone);
            Run(sim, 0.1f, Pick(Way.Up));
            Assert.AreEqual(Way.Up, sim.Picks[0]);
            Assert.IsFalse(Snap(sim, 1f).Open);
            Until(sim, Phase.Drums);
            Assert.IsFalse(Snap(sim, 1f).Open);
            Until(sim, Phase.Reveal);
            Assert.IsTrue(Snap(sim, 1f).Open);
        }
    }
}
