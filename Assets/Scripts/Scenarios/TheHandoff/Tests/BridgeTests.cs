using System;
using Bridge.Sim;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Bridge.Tests
{
    public class BridgeTests
    {
        const float Dt = 1f / 60f;

        static Deal To(Stage stage, float since = 0f, bool red = true, bool blue = true)
        {
            var d = new Deal(3) { Stage = stage, Since = since };
            d.Sides[0].Full = red; d.Sides[1].Full = blue;
            return d;
        }

        static void Run(Deal d, float seconds) { for (float t = 0f; t < seconds; t += Dt) d.Step(Dt); }

        // ---------------------------------------------------------------- points

        [Test]
        public void ThePointsAreAsAgreed()
        {
            Assert.AreEqual((1, 1), (To(Stage.Swap).Gain(0), To(Stage.Swap).Gain(1)), "both trust");
            var sold = To(Stage.Swap, 0f, true, false);
            Assert.AreEqual((-1, 1), (sold.Gain(0), sold.Gain(1)), "blue sells out");
            Assert.AreEqual(1, sold.Seller);
            var other = To(Stage.Swap, 0f, false, true);
            Assert.AreEqual((1, -1), (other.Gain(0), other.Gain(1)), "red sells out");
            Assert.AreEqual(0, other.Seller);
            var both = To(Stage.Swap, 0f, false, false);
            Assert.AreEqual((0, 0), (both.Gain(0), both.Gain(1)), "both sell out");
            Assert.AreEqual(-1, both.Seller);
            Assert.IsFalse(both.Trusted);
            Assert.IsTrue(To(Stage.Swap).Trusted);
            Assert.AreEqual(0, Rules.Settle(0, -1), "never below zero");
            Assert.AreEqual(1, Rules.Settle(2, -1));
        }

        [Test]
        public void ItNeverDecidesAMatch()
        {
            for (int to = 1; to <= 10; to++)
                for (int red = 0; red < to; red++)
                    for (int blue = 0; blue < to; blue++)
                    {
                        if (!Rules.Due(5, 99, red, blue, to, 0f)) continue;
                        Assert.Less(Math.Max(red, blue), to - 1, "not at match point");
                        Assert.Less(Math.Max(red, blue) + 1, to, "and nobody wins with it");
                    }
            Assert.IsTrue(Rules.Due(1, 99, 1, 0, 3, 0f));
            Assert.IsFalse(Rules.Due(0, 99, 0, 0, 3, 0f), "not the first round");
            Assert.IsFalse(Rules.Due(5, Rules.Apart - 1, 1, 0, 5, 0f), "not so soon after the last");
            Assert.IsFalse(Rules.Due(5, 99, 1, 0, 5, Rules.Chance), "only now and then");
        }

        // ---------------------------------------------------------------- the deal

        [Test]
        public void ItTakesAsLongAsItSays()
        {
            var d = new Deal(1);
            float t = 0f;
            for (; !d.Over && t < 99f; t += Dt) d.Step(Dt);
            Assert.AreEqual(Rules.Seconds, t, 0.1f);
        }

        [Test]
        public void TheLastPickCountsAndNoPickIsAFullCase()
        {
            var d = To(Stage.Talk);
            Assert.IsTrue(d.Sides[0].Full);
            d.Do(1, Press.Empty); d.Do(1, Press.Full); d.Do(1, Press.Empty);
            Run(d, Rules.TalkTime - 0.1f);
            Assert.AreEqual(Stage.Talk, d.Stage);
            Assert.IsTrue(d.Do(0, Press.Empty), "until the very end");
            Run(d, 0.3f);
            Assert.AreEqual(Stage.Swap, d.Stage);
            Assert.IsFalse(d.Do(0, Press.Full), "and not after it");
            Assert.IsFalse(d.Sides[0].Full);
            Assert.IsFalse(d.Sides[1].Full);
            Assert.AreEqual(3, d.Sides[1].Picks);
        }

        [Test]
        public void TwoWhoAreReadyGetALastCall()
        {
            var d = To(Stage.Talk, 5f);
            d.Do(0, Press.Ready);
            Assert.AreEqual(5f, d.Since, 1e-4f);
            d.Do(0, Press.Ready); d.Do(1, Press.Ready);
            Assert.AreEqual(5f, d.Since, 1e-4f, "one of them has thought better of it");
            d.Do(0, Press.Ready);
            Assert.AreEqual(Rules.LastCall, d.Left, 1e-4f);
            Assert.IsTrue(d.LastCall);
            Assert.IsTrue(d.Do(0, Press.Empty), "you can still switch");
        }

        [Test]
        public void NobodyTalksOverThemselvesOrTwiceTheSame()
        {
            var d = To(Stage.Talk);
            int last = -1;
            for (int i = 0; i < 12; i++)
            {
                Assert.IsTrue(d.Do(0, i < 6 ? Press.Promise : Press.Doubt));
                Assert.IsFalse(d.Do(0, Press.Promise));
                int line = d.Sides[0].Line;
                Assert.AreNotEqual(last, line);
                Assert.AreEqual(i < 6, Lines.IsPromise(line));
                Assert.IsNotEmpty(Lines.Text(line));
                last = line;
                Run(d, Rules.SayEvery + 0.05f);
            }
        }

        // ---------------------------------------------------------------- online

        [Test]
        public void TheHostsPickIsASecretUntilTheCasesAreOpen()
        {
            var d = To(Stage.Talk, 1f);
            var f = new Online.Follower();
            float[] none = Online.Write(d, 1f, null);
            d.Do(0, Press.Full); var full = Online.Write(d, 1f, null);
            d.Do(0, Press.Empty); d.Sides[0].Picks = 1; var empty = Online.Write(d, 1f, null);
            CollectionAssert.AreEqual(full, empty, "nothing in it gives the pick away");
            Assert.AreEqual(none.Length, full.Length);
            f.Receive(empty);
            Assert.IsFalse(f.Deal.Sides[0].Known);
            Assert.IsTrue(f.Deal.Sides[1].Known);
            d.Stage = Stage.Swap; d.Since = Rules.OpenAt - 0.02f;
            f.Receive(Online.Write(d, 1f, null));
            Assert.IsFalse(f.Deal.Sides[0].Known);
            f.Run(0.1f);
            Assert.IsFalse(f.Deal.Open, "its lids stay down until it has heard");
            d.Since = Rules.OpenAt + 0.02f;
            f.Receive(Online.Write(d, 1f, null));
            Assert.IsTrue(f.Deal.Sides[0].Known);
            Assert.IsFalse(f.Deal.Sides[0].Full);
        }

        [Test]
        public void TheJoinerKeepsUpWithTheHost()
        {
            var d = new Deal(4);
            var f = new Online.Follower();
            var line = new System.Collections.Generic.Queue<float[]>();
            var dice = new System.Random(5);
            float was = -1f;
            Stage stage = Stage.Walk;
            for (int i = 0; i < 60 * (Rules.Seconds + 0.5f); i++)
            {
                d.Step(Dt);
                if (i == 400) d.Do(1, Press.Doubt);
                if (i % 2 == 0) line.Enqueue(Online.Write(d, 1f, null));
                if (line.Count > 3 && dice.NextDouble() < 0.8) f.Receive(line.Dequeue());
                while (line.Count > 6) line.Dequeue();
                f.Run(Dt);
                if (!f.On) continue;
                if (f.Deal.Stage == stage) Assert.GreaterOrEqual(f.Deal.Since, was - 1e-4f, "no going back");
                stage = f.Deal.Stage; was = f.Deal.Since;
                if (f.Deal.Stage == d.Stage) Assert.AreEqual(d.Since, f.Deal.Since, 0.36f);
            }
            Assert.AreEqual(d.Sides[1].Line, f.Deal.Sides[1].Line);
            f.Receive(new float[] { 1, 2 }); f.Receive(null);
        }

        // ---------------------------------------------------------------- the bot

        static float FullShare(float skill, Memory m)
        {
            int full = 0;
            for (int seed = 0; seed < 600; seed++)
            {
                var d = To(Stage.Talk);
                var b = new Brain(d, 1, skill, m, seed);
                while (d.Stage == Stage.Talk) { d.Do(1, b.Think(Dt)); d.Step(Dt); }
                if (d.Sides[1].Full) full++;
            }
            return full / 600f;
        }

        [Test]
        public void TheBotDoesUntoYouAsYouDidToIt()
        {
            foreach (float skill in new[] { 0f, 0.5f, 1f })
            {
                float fresh = FullShare(skill, new Memory()), friend = FullShare(skill, new Memory { Met = 1 }), burnt = FullShare(skill, new Memory { Met = 1, SoldOut = true }), lied = FullShare(skill, new Memory { Met = 1, SoldOut = true, Lied = true });
                Assert.AreEqual(Brain.Trust(skill, new Memory()), fresh, 0.07f, "what it means to do is what it does");
                Assert.Greater(friend, fresh + 0.08f);
                Assert.Less(burnt, fresh - 0.15f);
                Assert.LessOrEqual(lied, burnt + 0.02f);
            }
            Assert.Greater(Brain.Trust(0f, new Memory()), Brain.Trust(1f, new Memory()), "the hard one is greedier");
        }

        [Test]
        public void AnEasyBotIsABadLiar()
        {
            Assert.Greater(Brain.Promises(0f, true) - Brain.Promises(0f, false), 0.5f);
            Assert.Less(Brain.Promises(1f, true) - Brain.Promises(1f, false), 0.05f);
        }

        [Test]
        public void TheBotRemembersWhatYouGaveIt()
        {
            var m = new Memory();
            var d = To(Stage.Talk);
            d.Do(0, Press.Promise); d.Do(0, Press.Empty);
            m.Learn(d, 1);
            Assert.IsTrue(m.SoldOut && m.Lied);
            d.Do(0, Press.Full);
            m.Learn(d, 1);
            Assert.IsFalse(m.SoldOut || m.Lied);
            Assert.AreEqual(2, m.Met);
        }

        // ---------------------------------------------------------------- the picture

        static float Off(Vector3 a, Vector3 b) => (a - b).magnitude;
        static float Turned(Quaternion a, Quaternion b) => 2f * Mathf.Acos(Mathf.Min(1f, Mathf.Abs(a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w))) * Mathf.Rad2Deg;

        [Test]
        public void NothingJumps([Values(true, false)] bool red, [Values(true, false)] bool blue)
        {
            var d = To(Stage.Walk, 0f, red, blue);
            var stance = new[] { new Stance(), new Stance() };
            var at = new Vector3[2, Frame.Limbs];
            var cases = new Luggage[2];
            float cam = 0f;
            for (int i = 0; !d.Over; i++)
            {
                float time = i * Dt;
                for (int p = 0; p < 2; p++)
                {
                    stance[p].Take(Scene.Act(d, p, time, 0f, 0f));
                    for (int k = 0; k < Frame.Limbs; k++)
                    {
                        var now = Scene.World(d, p, stance[p].At[k]);
                        Assert.IsFalse(float.IsNaN(now.x + now.y + now.z));
                        if (i > 0 && k != (int)Limb.Pad) Assert.Less(Off(now, at[p, k]), 0.10f, $"player {p + 1}'s {(Limb)k} at {d.Stage} {d.Since:0.00}");
                        at[p, k] = now;
                    }
                    var c = Scene.Case(d, p, time, 0f, 0f);
                    if (i > 0)
                    {
                        Assert.Less(Off(c.At, cases[p].At), 0.08f, $"case {p + 1} at {d.Stage} {d.Since:0.00}");
                        Assert.Less(Turned(c.Turn, cases[p].Turn), 12f, $"case {p + 1} at {d.Stage} {d.Since:0.00}");
                    }
                    cases[p] = c;
                }
                float far = Scene.Eye(d, 0f, 1.78f).At.z;
                if (i > 0) Assert.AreEqual(cam, far, 0.09f, $"the camera at {d.Stage} {d.Since:0.00}");
                cam = far;
                d.Step(Dt);
            }
        }

        [Test]
        public void TheCasesAreInTheirHandsAndChangeThem()
        {
            foreach (float s in new[] { 0.1f, 0.6f, Rules.MeetAt, Rules.MeetAt + 0.3f, Rules.MeetAt + 0.6f, Rules.TradeAt - 0.02f, Rules.TradeAt + 0.02f, Rules.LeaveAt, Rules.LeaveAt + 0.4f })
            {
                var d = To(Stage.Swap, s);
                for (int whose = 0; whose < 2; whose++)
                {
                    int holder = Scene.Traded(d) ? 1 - whose : whose;
                    var body = new Stance();
                    body.Take(Scene.Act(d, holder, 2f, 0f, 0f));
                    var hand = Scene.World(d, holder, body.At[(int)(Scene.Traded(d) ? Limb.HandL : Limb.HandR)]);
                    var c = Scene.Case(d, whose, 2f, 0f, 0f);
                    var handle = c.At + c.Turn * new Vector3(0f, Stance.CaseDrop, 0f);
                    Assert.Less(Off(hand, handle), 0.09f, $"case {whose + 1} at {s}");
                }
            }
            var after = To(Stage.Swap, Rules.OpenAt);
            Assert.Greater(Scene.Case(after, 0, 0f, 0f, 0f).At.x, 0.2f, "red's is with blue");
            Assert.Less(Scene.Case(after, 1, 0f, 0f, 0f).At.x, -0.2f);
        }

        [Test]
        public void TheLidsGoUpTogetherAndTheContentsFaceTheCamera()
        {
            var d = To(Stage.Swap, Rules.OpenAt - 0.01f, true, false);
            for (int k = 0; k < 2; k++) Assert.AreEqual(0f, Scene.Case(d, k, 1f, 0f, 0f).Lid);
            d.Since = Rules.OpenAt + 0.8f;
            for (int k = 0; k < 2; k++)
            {
                var c = Scene.Case(d, k, 1f, 0f, 0f);
                Assert.Greater(c.Lid, 95f);
                Assert.Greater((c.Turn * new Vector3(0f, 0f, 1f)).y, 0.95f, "what's in it lies the right way up");
                Assert.Less((c.Turn * new Vector3(0f, 1f, 0f)).z, -0.5f, "the lid is behind it");
            }
        }

        [Test]
        public void NobodyLetsGoBeforeTheTrade()
        {
            float left = 0f, right = 0f;
            for (float s = Rules.MeetAt + 0.1f; s < Rules.TradeAt; s += Dt)
            {
                var d = To(Stage.Swap, s);
                for (int who = 0; who < 2; who++)
                {
                    var body = new Stance();
                    body.Take(Scene.Act(d, who, s, 1f, 0f));
                    foreach (var (limb, whose) in new[] { (Limb.HandR, who), (Limb.HandL, 1 - who) })
                    {
                        var c = Scene.Case(d, whose, s, 1f, 0f);
                        Assert.Less(Off(Scene.World(d, who, body.At[(int)limb]), c.At + c.Turn * new Vector3(0f, Stance.CaseDrop, 0f)), 0.09f, $"player {who + 1}'s {limb} at {s:0.00}");
                    }
                }
                float x = Scene.Case(d, 0, s, 1f, 0f).At.x;
                left = Mathf.Min(left, x); right = Mathf.Max(right, x);
            }
            Assert.Less(left, -0.02f, "red pulls"); Assert.Greater(right, 0.02f, "and so does blue");
        }

        [Test]
        public void EveryJumpAndStampIsHeardOnce()
        {
            foreach (bool blue in new[] { true, false })
            {
                int was = 0, heard = 0; float high = 0f;
                for (float s = Rules.OpenAt; s < Rules.SwapTime; s += Dt)
                {
                    var d = To(Stage.Swap, s, true, blue);
                    var c = Scene.Act(d, 0, s, 1f, 0f);
                    int now = Scene.Thuds(d, 0);
                    float up = blue ? c.Hop : c.Stomp;
                    if (now != was) { heard++; Assert.AreEqual(was + 1, now); Assert.Less(up, 0.35f * high, $"the foot is down at {s:0.00}"); high = 0f; }
                    high = Mathf.Max(high, up); was = now;
                }
                Assert.AreEqual(blue ? 5 : 2, heard);
            }
        }

        [Test]
        public void HeadsStayApartAndArmsAreNearlyLongEnough()
        {
            for (int i = 0; i < 60 * Rules.SwapTime; i++)
            {
                var d = To(Stage.Swap, i * Dt, i % 2 == 0, i % 4 < 2);
                var a = new Stance(); var b = new Stance();
                a.Take(Scene.Act(d, 0, i * Dt, 1f, 0f)); b.Take(Scene.Act(d, 1, i * Dt, 1f, 0f));
                Assert.Greater(Off(Scene.World(d, 0, a.At[(int)Limb.Head]), Scene.World(d, 1, b.At[(int)Limb.Head])), 0.5f);
                Assert.Less(Mathf.Max(Mathf.Max(a.LongL, a.LongR), Mathf.Max(b.LongL, b.LongR)), 1.25f, $"at {d.Since:0.00}");
            }
        }
    }
}
