using System;
using System.Linq;
using Hockey.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hockey.Tests
{
    public class HockeyTests
    {
        static readonly Pad Still = default;
        static Pad To(float x, float y, bool use = false) => new Pad { Aim = new Vector2(x, y), Direct = true, Use = use };

        /// <summary>A game in play with the mallets out of the way and the puck where the test wants it.</summary>
        static Rink Playing(Vector2 at, Vector2 vel, int last = -1)
        {
            var r = new Rink(5);
            while (r.Phase != Phase.Play) r.Step(Still, Still);
            r.Mallet[0].At = new Vector2(-0.55f, -0.9f); r.Mallet[1].At = new Vector2(-0.55f, 0.9f);
            r.Puck[0].At = at; r.Puck[0].Vel = vel; r.Puck[0].Last = last;
            return r;
        }

        /// <summary>Steps until it has happened, or fails.</summary>
        static Moment Until(Rink r, Happening kind, float seconds = 3f, Pad one = default, Pad two = default)
        {
            for (int i = 0; i < seconds * Rules.StepsPerSecond; i++)
            {
                r.Step(one, two);
                foreach (var e in r.Events) if (e.Kind == kind) return e;
            }
            Assert.Fail(kind + " never happened");
            return default;
        }

        static void Twisted(Rink r, Twist twist, int layout = 0)
        {
            r.Now = twist; r.Layout = layout; r.TwistLeft = Rules.TwistTime - 1f;
        }

        // ------------------------------------------------------------------ the game

        [Test]
        public void APuckInTheGoalScoresForTheOther()
        {
            var r = Playing(new Vector2(0f, 0.8f), new Vector2(0f, 4f), 0);
            var goal = Until(r, Happening.Goal);
            Assert.AreEqual(0, goal.Who);
            Assert.AreEqual(new[] { 1, 0 }, r.Score);
            Assert.AreEqual(Phase.Goal, r.Phase);
            while (r.Phase != Phase.Play) r.Step(Still, Still);
            Assert.Greater(r.Puck[0].At.y, 0f, "whoever let it in gets the puck");
        }

        [Test]
        public void BesideTheGoalItBounces()
        {
            var r = Playing(new Vector2(0.4f, 0.8f), new Vector2(0f, 4f), 0);
            Until(r, Happening.Rail);
            Assert.AreEqual(0, r.Score[0]);
            Assert.Less(r.Puck[0].Vel.y, 0f);
        }

        [Test]
        public void SevenGoalsWin()
        {
            var r = Playing(new Vector2(0f, -0.8f), new Vector2(0f, -4f));
            r.Score[1] = Rules.GoalsToWin - 1;
            Assert.AreEqual(1, Until(r, Happening.Won).Who);
            Assert.AreEqual(Phase.Over, r.Phase);
            Assert.AreEqual(1, r.Winner);
        }

        [Test]
        public void WhoeverLeadsWinsWhenTheTimeIsUp()
        {
            var r = Playing(Vector2.zero, Vector2.zero);
            r.Score[0] = 2; r.Score[1] = 1; r.Clock = 0.1f;
            Assert.AreEqual(0, Until(r, Happening.Won).Who);
        }

        [Test]
        public void LevelMeansAGoldenGoalAndGoalsThatGrow()
        {
            var r = Playing(new Vector2(0.5f, 0f), Vector2.zero);
            r.Score[0] = r.Score[1] = 3; r.Clock = 0.1f;
            Until(r, Happening.Golden);
            Assert.AreEqual(Phase.Play, r.Phase);
            float gap = r.Gap;
            for (int i = 0; i < 600; i++) r.Step(Still, Still);
            Assert.Greater(r.Gap, gap + 0.01f);
            r.Puck[0] = new Puck { On = true, Last = 1, At = new Vector2(0f, -1f), Vel = new Vector2(0f, -4f) };
            Assert.AreEqual(1, Until(r, Happening.Won).Who);
        }

        [Test]
        public void NobodyLeavesTheirHalf()
        {
            var r = Playing(new Vector2(0.5f, 0.5f), Vector2.zero);
            for (int i = 0; i < 240; i++) r.Step(To(0.2f, 1f), To(3f, -1f));
            Assert.LessOrEqual(r.Mallet[0].At.y, -r.Mallet[0].Radius + 0.001f);
            Assert.GreaterOrEqual(r.Mallet[1].At.y, r.Mallet[1].Radius - 0.001f);
            Assert.LessOrEqual(r.Mallet[1].At.x, Rules.HalfWidth - r.Mallet[1].Radius + 0.001f);
        }

        [Test]
        public void AFastMalletHitsAndNeverPassesThrough()
        {
            for (int i = 0; i < 40; i++)
            {
                var r = Playing(new Vector2(0f, -0.4f), Vector2.zero);
                r.Mallet[0].At = new Vector2(0.001f * i, -1f);
                var hit = Until(r, Happening.Strike, 1f, To(0.001f * i, -0.1f));
                Assert.AreEqual(0, hit.Who);
                Assert.Greater(r.Puck[0].Vel.y, 1f);
                Assert.AreEqual(0, r.Puck[0].Last);
            }
        }

        [Test]
        public void SittingOnThePuckLosesIt()
        {
            var r = Playing(new Vector2(0.4f, -0.5f), Vector2.zero, 0);
            Assert.AreEqual(0, Until(r, Happening.Blown, Rules.SevenSeconds + 0.5f).Who);
            for (int i = 0; i < 90; i++) r.Step(Still, Still);
            Assert.Greater(r.Puck[0].At.y, 0f);
        }

        // ------------------------------------------------------------------ power-ups

        [Test]
        public void ACoinGoesToWhoeverHitThePuckLast()
        {
            var r = Playing(new Vector2(0.3f, -0.3f), new Vector2(0f, 2f), 1);
            r.Token[0] = new Token { Kind = Power.Giant, At = new Vector2(0.3f, 0f), Life = 5f };
            Assert.AreEqual(1, Until(r, Happening.Taken).Who);
            Assert.AreEqual(Power.Giant, r.Mallet[1].Hold);
            Assert.AreEqual(Power.None, r.Token[0].Kind);
        }

        [Test]
        public void HoldingTheButtonUsesOnlyOne()
        {
            var r = Playing(new Vector2(0.5f, 0f), Vector2.zero);
            r.Mallet[0].Hold = Power.Shield;
            var on = new Pad { Use = true };
            r.Step(on, Still);
            Assert.Greater(r.Mallet[0].Shield, 0f);
            r.Mallet[0].Hold = Power.Giant;
            r.Step(on, Still);
            Assert.AreEqual(Power.Giant, r.Mallet[0].Hold);
            r.Step(Still, Still); r.Step(on, Still);
            Assert.AreEqual(Power.None, r.Mallet[0].Hold);
            Assert.Greater(r.Mallet[0].Giant, 0f);
        }

        [Test]
        public void AShieldStopsOneShot()
        {
            var r = Playing(new Vector2(0f, 0.8f), new Vector2(0f, 5f), 0);
            r.Mallet[1].Shield = 5f;
            Assert.AreEqual(1, Until(r, Happening.Blocked).Who);
            Assert.AreEqual(0f, r.Mallet[1].Shield);
            Assert.AreEqual(0, r.Score[0]);
            Assert.Less(r.Puck[0].Vel.y, 0f);
        }

        [Test]
        public void AFireballKnocksTheMalletAway()
        {
            var r = Playing(new Vector2(0f, -0.4f), Vector2.zero);
            r.Mallet[0].At = new Vector2(0f, -0.7f); r.Mallet[0].Fire = 3f;
            r.Mallet[1].At = new Vector2(0f, 0.8f);
            Until(r, Happening.FireShot, 1f, To(0f, -0.2f));
            Assert.AreEqual(Rules.FireSpeed, r.Puck[0].Vel.magnitude, 0.01f);
            Assert.AreEqual(1, Until(r, Happening.FireStop).Who);
            Assert.Greater(r.Mallet[1].Stun, 0f);
            for (int i = 0; i < 12; i++) r.Step(Still, To(0f, 0.8f));
            Assert.Greater(r.Mallet[1].At.y, 0.85f);
        }

        [Test]
        public void FrozenMalletsStayPut()
        {
            var r = Playing(new Vector2(0.5f, 0f), Vector2.zero);
            r.Mallet[0].Hold = Power.Freeze;
            r.Step(new Pad { Use = true }, Still);
            var at = r.Mallet[1].At;
            for (int i = 0; i < 60; i++) r.Step(Still, To(0.4f, 0.3f));
            Assert.AreEqual(at, r.Mallet[1].At);
            Until(r, Happening.Thawed);
            for (int i = 0; i < 60; i++) r.Step(Still, To(0.4f, 0.3f));
            Assert.AreNotEqual(at, r.Mallet[1].At);
        }

        [Test]
        public void ThreePucksPlayOnAfterAGoalAndEndAsOne()
        {
            var r = Playing(new Vector2(0f, 0.2f), new Vector2(0f, 2f), 0);
            r.Mallet[0].Hold = Power.Split;
            r.Step(new Pad { Use = true }, Still);
            Assert.AreEqual(3, r.PucksOn);
            r.Puck[1].At = new Vector2(0f, 1.1f); r.Puck[1].Vel = new Vector2(0f, 4f);
            Until(r, Happening.Goal);
            Assert.AreEqual(Phase.Play, r.Phase);
            Assert.AreEqual(2, r.PucksOn);
            r.Split = 0.02f;
            for (int i = 0; i < 5; i++) r.Step(Still, Still);
            Assert.AreEqual(1, r.PucksOn);
        }

        // ------------------------------------------------------------------ twists

        [Test]
        public void EveryTwistComesUpAndGoesAway()
        {
            var seen = new System.Collections.Generic.HashSet<Twist>();
            for (int seed = 1; seed < 12; seed++)
            {
                var r = new Rink(seed);
                Twist told = Twist.None;
                while (r.Phase != Phase.Over && r.Clock > 1f)
                {
                    r.Step(Still, Still);
                    foreach (var e in r.Events)
                    {
                        if (e.Kind == Happening.Warn) told = (Twist)(int)e.What;
                        if (e.Kind == Happening.TwistOn) { Assert.AreEqual(told, (Twist)(int)e.What); seen.Add(told); }
                    }
                }
            }
            Assert.AreEqual(Rules.Twists.Length, seen.Count);
        }

        [Test]
        public void PortalsLeadToEachOther()
        {
            for (int layout = 0; layout < Rules.Layouts; layout++)
            {
                var r = Playing(Vector2.zero, Vector2.zero, 0);
                Twisted(r, Twist.Portals, layout);
                r.Puck[0].At = r.PortalAt(0) - new Vector2(0f, 0.12f); r.Puck[0].Vel = new Vector2(0f, 2f);
                Until(r, Happening.PortalIn);
                Assert.Less((r.Puck[0].At - r.PortalAt(1)).magnitude, 0.05f);
                Assert.Greater(r.Puck[0].Vel.y, 1f, "it keeps its way");
            }
        }

        [Test]
        public void TheBlackHoleSwallowsAndSpitsOut()
        {
            var r = Playing(new Vector2(0.2f, 0f), Vector2.zero, 0);
            Twisted(r, Twist.Hole);
            Until(r, Happening.HoleIn);
            Until(r, Happening.HoleOut);
            Assert.Greater(r.Puck[0].Vel.magnitude, 2f);
        }

        [Test]
        public void BumpersThrowItBack()
        {
            var r = Playing(new Vector2(0f, -0.2f), new Vector2(0f, 1f), 0);
            Twisted(r, Twist.Bumpers, 0); // one of these is in the middle
            Until(r, Happening.Bumper);
            Assert.Less(r.Puck[0].Vel.y, -2f);
        }

        [Test]
        public void GoalsWidenAndSlide()
        {
            var r = Playing(new Vector2(0.5f, 0f), Vector2.zero);
            Twisted(r, Twist.Wide);
            for (int i = 0; i < 240; i++) r.Step(Still, Still);
            Assert.AreEqual(Rules.WideGoalHalf, r.Gap, 0.001f);
            Twisted(r, Twist.Slide);
            float least = 0f, most = 0f;
            for (int i = 0; i < 900; i++)
            {
                r.Step(Still, Still);
                least = Mathf.Min(least, r.Mid[0]); most = Mathf.Max(most, r.Mid[0]);
                Assert.LessOrEqual(Mathf.Abs(r.Mid[0]) + r.Gap, Rules.GateReach + 0.001f);
            }
            Assert.Less(least, -0.15f); Assert.Greater(most, 0.15f);
        }

        // ------------------------------------------------------------------ whole games

        [Test]
        public void BotsFinishGamesInsideTheRails([Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            var r = new Rink(seed);
            Brain one = new Brain(0, 0.7f, seed), two = new Brain(1, 0.7f, seed + 50);
            while (r.Phase != Phase.Over)
            {
                r.Step(one.Think(r), two.Think(r));
                Assert.Less(r.Tick, 400 * Rules.StepsPerSecond, "it never ends");
                foreach (var p in r.Puck)
                {
                    if (!p.On) continue;
                    Assert.LessOrEqual(Mathf.Abs(p.At.x), Rules.HalfWidth);
                    Assert.LessOrEqual(Mathf.Abs(p.At.y), Rules.HalfLength + Rules.PuckRadius * 2f);
                    Assert.LessOrEqual(p.Vel.magnitude, Rules.FireSpeed + 0.01f);
                }
            }
            Assert.IsTrue(r.Winner == 0 || r.Winner == 1);
        }

        [Test]
        public void ABetterBotWinsMore()
        {
            int won = 0;
            for (int seed = 0; seed < 14; seed++)
            {
                var r = new Rink(seed + 100);
                Brain one = new Brain(0, 1f, seed), two = new Brain(1, 0f, seed + 9);
                while (r.Phase != Phase.Over) r.Step(one.Think(r), two.Think(r));
                if (r.Winner == 0) won++;
            }
            Assert.GreaterOrEqual(won, 11);
        }

        // ------------------------------------------------------------------ online

        static string Told(Rink r)
        {
            var d = new float[Rink.Size];
            r.Sync(new Tape(d).Start(true));
            return string.Join(" ", d.Select(v => v.ToString("R")));
        }

        [Test]
        public void ACopyPlaysOnExactlyTheSame()
        {
            var a = new Rink(8);
            Brain one = new Brain(0, 0.8f, 1), two = new Brain(1, 0.8f, 2);
            var b = new Rink(99);
            for (int i = 0; i < 9000 && a.Phase != Phase.Over; i++)
            {
                if (i % 1500 == 700)
                {
                    var d = new float[Rink.Size];
                    a.Sync(new Tape(d).Start(true)); b.Sync(new Tape(d).Start(false));
                }
                Pad x = one.Think(a), y = two.Think(a);
                a.Step(x, y);
                if (i < 700) continue;
                b.Step(x, y);
                if (i % 100 == 0) Assert.AreEqual(Told(a), Told(b), "step " + i);
            }
        }

        [Test]
        public void HostAndGuestAgree([Values(0, 6, 15)] int lag)
        {
            var host = new Host(4, null, true);
            var guest = new Guest();
            Brain one = new Brain(0, 0.6f, 1), two = new Brain(1, 0.6f, 2);
            var down = new System.Collections.Generic.Queue<float[]>();
            var up = new System.Collections.Generic.Queue<float[]>();
            int goals = 0, heard = 0, won = 0;
            for (int frame = 0; frame < 60 * 400 && won == 0; frame++)
            {
                if (up.Count > lag) host.Receive(up.Dequeue());
                host.Run(1f / 60f, one.Think(host.Rink), default);
                goals += host.Happened.Count(e => e.Kind == Happening.Goal);
                host.Happened.Clear();
                if (frame % 2 == 0) down.Enqueue((float[])host.Write(null, true).Clone()); else down.Enqueue(null);
                if (down.Count > lag) { var d = down.Dequeue(); if (d != null) guest.Receive(d); }
                guest.Run(1f / 60f, two.Think(guest.Rink));
                heard += guest.Happened.Count(e => e.Kind == Happening.Goal);
                won += guest.Happened.Count(e => e.Kind == Happening.Won);
                guest.Happened.Clear();
                up.Enqueue((float[])guest.Write(null).Clone());
            }
            Assert.AreEqual(1, won);
            Assert.AreEqual(goals, heard);
            Assert.AreEqual(host.Score(0), guest.Score(0));
            Assert.AreEqual(host.Score(1), guest.Score(1));
        }

        /// <summary>Someone who only watches sees both play, right behind the host, and everything that either does exactly once.</summary>
        [Test]
        public void SpectatorsSeeItAll([Values(0, 6)] int lag)
        {
            var host = new Host(4, null, true);
            Guest guest = new Guest(), watcher = new Guest(true);
            Brain one = new Brain(0, 0.6f, 1), two = new Brain(1, 0.6f, 2);
            var down = new System.Collections.Generic.Queue<float[]>();
            int[] did = new int[2], seen = new int[2];
            float far = 0f;
            for (int frame = 0; frame < 60 * 60; frame++)
            {
                host.Run(1f / 60f, one.Think(host.Rink), default);
                foreach (var e in host.Happened) if (e.Kind == Happening.Strike) did[e.Who]++;
                host.Happened.Clear();
                down.Enqueue(frame % 2 == 0 ? (float[])host.Write(null, true).Clone() : null);
                if (down.Count > lag) { var d = down.Dequeue(); if (d != null) { guest.Receive(d); watcher.Receive(d); } }
                guest.Run(1f / 60f, two.Think(guest.Rink));
                host.Receive(guest.Write(null));
                watcher.Run(1f / 60f, default);
                foreach (var e in watcher.Happened) if (e.Kind == Happening.Strike) seen[e.Who]++;
                watcher.Happened.Clear(); guest.Happened.Clear();
                if (frame > 60) for (int i = 0; i < 2; i++) far = Mathf.Max(far, (watcher.MalletAt(i) - host.MalletAt(i)).magnitude);
            }
            Assert.Greater(did[1], 20);
            for (int i = 0; i < 2; i++) Assert.That(seen[i], Is.InRange(did[i] - 2, did[i]), "strikes by player " + (i + 1)); // the last ones are still on their way
            Assert.Less(far, 0.2f + lag * 0.1f, "mallets are where the host has them");
        }

        [Test]
        public void AnotherRoundsPacketsAreLeftAlone()
        {
            var guest = new Guest();
            guest.Receive(new Host(4, null, true).Write(null, true));
            guest.Run(0.01f, default);
            var other = new Host(7, null, true).Write(null, true);
            Assert.IsTrue(guest.IsForAnother(other));
            Assert.IsFalse(guest.IsForAnother(new Host(4, null, true).Write(null, true)));
        }
    }
}
