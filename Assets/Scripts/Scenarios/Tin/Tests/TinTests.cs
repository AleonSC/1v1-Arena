using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tin.Sim;
using UnityEngine;
using Event = Tin.Sim.Event;

namespace Tin.Tests
{
    public class TinTests
    {
        static List<Event> Run(Game g, float seconds, Func<Game, Stick> a = null, Func<Game, Stick> b = null)
        {
            var all = new List<Event>();
            for (int i = 0; i < seconds * 60f && !g.Over; i++) { g.Step(a?.Invoke(g) ?? default, b?.Invoke(g) ?? default); all.AddRange(g.Events); g.Events.Clear(); }
            return all;
        }

        /// <summary>Red right behind the can, looking at it, and Blue out of the way.</summary>
        static Game AtTheCan()
        {
            var g = new Game();
            g.P[0].Pos = new Vector2(0f, -0.7f); g.P[0].Yaw = 0f;
            g.P[1].Pos = new Vector2(-4f, -9f);
            return g;
        }
        static Func<Game, Stick> Hold(float seconds) { float t = 0f; return _ => new Stick { Kick = (t += Rules.Frame) <= seconds }; }
        static void Ready(Game g) { foreach (var p in g.P) for (int i = 0; i < 4; i++) p.Wait[i] = 0f; }
        static Func<Game, Stick> Once(Trick t) { bool done = false; return _ => { var s = done ? default : Stick.From(Vector2.zero, 2 << (int)t); done = true; return s; }; }

        [Test]
        public void ATapPokesAndHoldingBoots()
        {
            var g = AtTheCan();
            Assert.That(Run(g, 0.5f, Hold(0.03f)).Any(e => e.Kind == Ev.Poke && e.Who == 0));
            Assert.That(g.P[0].Kicks, Is.EqualTo(1));
            Run(g, 2f); float near = g.Can.z;
            g = AtTheCan();
            Assert.That(Run(g, 1f, Hold(0.8f)).Any(e => e.Kind == Ev.Boot));
            Run(g, 2f);
            Assert.That(g.Can.z, Is.GreaterThan(near + 2f));
            Assert.That(g.P[0].Kicks, Is.EqualTo(1), "a boot is one kick too");
        }

        [Test]
        public void AKickIntoNothingIsWorthNothing()
        {
            var g = AtTheCan();
            g.P[0].Yaw = 180f;
            Assert.That(Run(g, 0.5f, Hold(0.03f)).Any(e => e.Kind == Ev.Whiff));
            Assert.That(g.P[0].Kicks, Is.EqualTo(0));
        }

        [Test]
        public void ABootFloorsTheRivalAndAPokeDoesNot()
        {
            foreach (bool boot in new[] { true, false })
            {
                var g = AtTheCan();
                g.P[1].Pos = new Vector2(0f, 2.4f);
                var all = Run(g, 1.6f, Hold(boot ? 0.8f : 0.03f));
                Assert.That(all.Any(e => e.Kind == Ev.Floored && e.Who == 1), Is.EqualTo(boot));
            }
        }

        [Test]
        public void UpIsAlwaysAwayFromTheLens()
        {
            foreach (float look in new[] { 0f, 90f, -135f, 170f })
            {
                var g = new Game { Look = look, Roll = 0f };
                float a = look * Mathf.Deg2Rad;
                var way = g.Steer(Vector2.up);
                Assert.That(Vector2.Angle(way, new Vector2(Mathf.Sin(a), Mathf.Cos(a))), Is.LessThan(0.1f));
                Assert.That(g.Steer(Vector2.right).x * way.y - g.Steer(Vector2.right).y * way.x, Is.GreaterThan(0.99f), "right is to the right of it");
            }
        }

        [Test]
        public void PushUndoesSteerAlsoWhenTilted()
        {
            var g = new Game { Look = 37f, Roll = -62f };
            var v = new Vector2(0.3f, -0.8f);
            Assert.That((g.Push(g.Steer(v)) - v).magnitude, Is.LessThan(0.001f));
        }

        [Test]
        public void TheStringBringsItOver()
        {
            var g = new Game(); Ready(g);
            g.P[0].Pos = new Vector2(0f, -7f); g.P[1].Pos = new Vector2(4f, 8f);
            float before = (new Vector2(g.Can.x, g.Can.z) - g.P[0].Pos).magnitude;
            Assert.That(Run(g, 2f, Once(Trick.String)).Any(e => e.Kind == Ev.String));
            Assert.That((new Vector2(g.Can.x, g.Can.z) - g.P[0].Pos).magnitude, Is.LessThan(before * 0.55f));
            Assert.That(g.P[0].Wait[0], Is.GreaterThan(5f));
        }

        [Test]
        public void ARewindPutsItBack()
        {
            var g = AtTheCan();
            Run(g, 1.9f, Hold(0.8f)); // away it flies
            Vector3 far = g.Can;
            Ready(g);
            var all = Run(g, 1f, null, Once(Trick.Rewind));
            Assert.That(all.Any(e => e.Kind == Ev.Rewind && e.Who == 1));
            Assert.That(far.magnitude, Is.GreaterThan(3f));
            Assert.That(new Vector2(g.Can.x, g.Can.z).magnitude, Is.LessThan(0.6f));
            Assert.That(g.Winding, Is.LessThan(0f));
        }

        [Test]
        public void ABumpTiltsThePictureForThreeSeconds()
        {
            var g = new Game(); Ready(g);
            Run(g, 1f, Once(Trick.Bump));
            Assert.That(Mathf.Abs(g.Roll), Is.GreaterThan(Rules.Tilt * 0.9f));
            Run(g, 4f);
            Assert.That(Mathf.Abs(g.Roll), Is.LessThan(1f));
        }

        [Test]
        public void TheThumbCoversTheSideTheRivalIsOn()
        {
            var g = new Game(); Ready(g);
            float side = Mathf.Sign(g.Seen(g.P[1].Pos).x);
            Run(g, 0.1f, Once(Trick.Thumb));
            Assert.That(g.P[0].Thumb, Is.GreaterThan(2f));
            Assert.That(g.P[0].Side, Is.EqualTo(side));
        }

        [Test]
        public void NothingLeavesTheStreetAndThePictureKeepsUp()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                var g = new Game();
                Brain a = new Brain(0.9f, seed), b = new Brain(0.6f, seed + 50);
                int canSeen = 0, bothSeen = 0, n = 0;
                while (!g.Over && n < 60 * 120)
                {
                    float was = g.Look;
                    g.Step(a.Think(g, 0), b.Think(g, 1)); g.Events.Clear(); n++;
                    Assert.That(Mathf.Abs(g.Can.x), Is.LessThanOrEqualTo(Street.Kerb + 0.01f)); Assert.That(Mathf.Abs(g.Can.z), Is.LessThanOrEqualTo(Street.End)); Assert.That(g.Can.y, Is.InRange(0f, 9f));
                    foreach (var p in g.P) { Assert.That(Mathf.Abs(p.Pos.x), Is.LessThanOrEqualTo(Street.Walk + 0.4f)); Assert.That(Mathf.Abs(p.Pos.y), Is.LessThanOrEqualTo(Street.End)); }
                    Assert.That(Mathf.Abs(Mathf.DeltaAngle(was, g.Look)), Is.LessThan(5f), "he never jumps");
                    bool In(Vector2 at) { var v = g.Seen(at); return v.y > 0.3f && Mathf.Abs(Mathf.Atan2(v.x, v.y)) * Mathf.Rad2Deg < Rules.Wide + 6f; }
                    if (In(new Vector2(g.Can.x, g.Can.z))) canSeen++;
                    if (In(g.P[0].Pos) && In(g.P[1].Pos)) bothSeen++;
                }
                TestContext.WriteLine($"seed {seed}: can {canSeen / (float)n:0.00}, both {bothSeen / (float)n:0.00}");
                Assert.That(canSeen / (float)n, Is.GreaterThan(0.90f), "the can, seed " + seed);
                Assert.That(bothSeen / (float)n, Is.GreaterThan(0.6f), "both of them, seed " + seed);
            }
        }

        [Test]
        public void ABetterBotKicksMore()
        {
            int good = 0, bad = 0, wins = 0;
            for (int seed = 1; seed <= 10; seed++)
            {
                var g = new Game(); int me = seed & 1;
                Brain a = new Brain(0.95f, seed), b = new Brain(0.15f, seed + 90);
                while (!g.Over) { g.Step(me == 0 ? a.Think(g, 0) : b.Think(g, 0), me == 0 ? b.Think(g, 1) : a.Think(g, 1)); g.Events.Clear(); }
                good += g.P[me].Kicks; bad += g.P[1 - me].Kicks; if (g.Winner == me) wins++;
            }
            TestContext.WriteLine($"good {good / 10f} bad {bad / 10f} a round, wins {wins}/10");
            Assert.That(wins, Is.GreaterThanOrEqualTo(8));
            Assert.That(good / 10f, Is.InRange(15f, 90f));
        }

        [Test]
        public void NobodyIsBetterOffAsRed()
        {
            int red = 0, blue = 0; float tricks = 0f;
            for (int seed = 1; seed <= 30; seed++)
            {
                var g = new Game(); Brain a = new Brain(0.7f, seed), b = new Brain(0.7f, seed + 300);
                while (!g.Over) { g.Step(a.Think(g, 0), b.Think(g, 1)); tricks += g.Events.Count(e => e.Kind >= Ev.String && e.Kind <= Ev.Rewind); g.Events.Clear(); }
                red += g.P[0].Kicks; blue += g.P[1].Kicks;
            }
            TestContext.WriteLine($"red {red / 30f} blue {blue / 30f}, tricks a round {tricks / 30f}");
            Assert.That(red / (float)blue, Is.InRange(0.85f, 1.18f));
            Assert.That(tricks / 30f, Is.InRange(6f, 40f));
        }

        [Test]
        public void LevelMeansTheNextKickWins()
        {
            var g = AtTheCan();
            g.Left = 0.01f;
            Assert.That(Run(g, 0.1f).Any(e => e.Kind == Ev.Sudden));
            Assert.That(g.Over, Is.False);
            g.P[0].Pos = new Vector2(g.Can.x, g.Can.z - 0.7f);
            Run(g, 1f, Hold(0.03f));
            Assert.That(g.Over && g.Winner == 0);
        }

        [Test]
        public void ItEndsEvenIfNobodyKicks()
        {
            var g = new Game();
            Run(g, Rules.Seconds + Rules.Overtime + 1f);
            Assert.That(g.Over); Assert.That(g.Winner, Is.EqualTo(-1));
        }

        [Test]
        public void TheOtherMachinePlaysTheSameGame()
        {
            var g = new Game(); var h = new Game { Judge = false };
            Brain a = new Brain(0.8f, 3), b = new Brain(0.8f, 4);
            var d = new float[Game.Size + 5];
            for (int i = 0; i < 60 * 80; i++)
            {
                if (i % 200 == 0) { g.Save(d, 5); Assert.That(h.Load(d, 5)); }
                Stick x = a.Think(g, 0), y = b.Think(g, 1);
                g.Step(x, y); h.Step(x, y); g.Events.Clear(); h.Events.Clear();
                Assert.That((g.Can - h.Can).magnitude, Is.LessThan(0.001f), "step " + i);
                Assert.That(Mathf.Abs(g.Look - h.Look), Is.LessThan(0.01f));
                Assert.That(h.P[1].Kicks, Is.EqualTo(g.P[1].Kicks));
            }
            d[9] = float.NaN;
            Assert.That(h.Load(d, 5), Is.False);
        }
    }
}
