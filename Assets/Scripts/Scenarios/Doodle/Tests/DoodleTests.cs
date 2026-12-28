using System;
using System.Collections.Generic;
using Doodle.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Doodle.Tests
{
    public class DoodleTests
    {
        static readonly Vector2 Away = new Vector2(900f, 320f);
        static Stick Run(float x, float y, bool rub = false) => new Stick { Move = new Vector2(x, y), Act = rub };
        static Stick Pen(float x, float y, bool down) => new Stick { At = new Vector2(x, y), Act = down };

        static List<Vector2> Line(Vector2 a, Vector2 b)
        {
            var p = new List<Vector2>();
            int n = Mathf.CeilToInt(Vector2.Distance(a, b) / 5f);
            for (int i = 0; i <= n; i++) p.Add(Vector2.Lerp(a, b, i / (float)n));
            return p;
        }

        static List<Vector2> Ring(Vector2 at, float r)
        {
            var p = new List<Vector2>();
            for (int i = 0; i <= 30; i++) p.Add(at + new Vector2(Mathf.Cos(i / 30f * 6.283f), Mathf.Sin(i / 30f * 6.283f)) * r);
            return p;
        }

        /// <summary>A game with that sheet on top. Number 1 has nothing between its start and x = 230.</summary>
        static Game On(int sheet)
        {
            for (int seed = 1; ; seed++) if (Sheet.Pile(seed)[0] == sheet) return new Game(seed) { Pen = Away };
        }

        static void Play(Game g, float seconds, Stick run, Stick? pen = null)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 60f); i++)
            {
                var d = pen ?? new Stick { At = Away };
                if (g.Runner == 0) g.Step(run, d); else g.Step(d, run);
            }
        }

        static void Put(Game g, Kind k, List<Vector2> p, float age = 1f, float firm = 0f) => g.Strokes.Add(new Stroke { Kind = k, Points = p, Age = age, Firm = firm });

        [Test] public void StrokesAreReadAsWallsHolesAndTangles()
        {
            Assert.AreEqual(Kind.Wall, Shape.Read(Line(new Vector2(0, 0), new Vector2(150, 40))));
            Assert.AreEqual(Kind.Hole, Shape.Read(Ring(new Vector2(100, 100), 30f)));
            var zigzag = new List<Vector2>();
            for (int i = 0; i < 10; i++) zigzag.Add(new Vector2(i % 2 * 50, i * 6));
            Assert.AreEqual(Kind.Mud, Shape.Read(zigzag));
        }

        [Test] public void EverySheetCanBeFinished()
        {
            for (int i = 0; i < Sheet.All.Length; i++) Assert.Less(Sheet.All[i].Bare.At(Sheet.All[i].Start), 2500, "sheet " + i);
        }

        [Test] public void AWallStopsYouUntilItIsRubbedOut()
        {
            var g = On(1);
            Put(g, Kind.Wall, Line(new Vector2(110, 240), new Vector2(110, 400)));
            Play(g, 1f, Run(1, 0));
            Assert.Less(g.Pos.x, 101f); Assert.IsTrue(g.Held);
            Play(g, 0.8f, Run(1, 0, true));
            Assert.Greater(g.Pos.x, 125f); Assert.Less(g.Rubber, 90f); Assert.AreEqual(2, g.Strokes.Count);
        }

        /// <summary>How long it takes to get past a wall right in front of the start, with that much eraser. Tapping: the button goes up and down all the time.</summary>
        static float Past(float firm, float rubber, bool tapping = false)
        {
            var g = On(1); g.Rubber = rubber;
            Put(g, Kind.Wall, Line(new Vector2(110, 240), new Vector2(110, 400)), 1f, firm);
            float t = 0f;
            for (; g.Pos.x < 125f && t < 12f; t += Rules.Frame) Play(g, Rules.Frame, Run(1, 0, !tapping || g.Tick % 2 == 0));
            return t;
        }

        [Test] public void ALongLineIsHarderToRubOut()
        {
            var g = On(1);
            foreach (float to in new[] { 245f, 430f })
            {
                g.Pen = new Vector2(420, 200); g.Lead = 100f;
                Play(g, 0.05f, default, Pen(420, 200, false)); Play(g, 0.5f, default, Pen(420, to, true)); Play(g, 0.05f, default, Pen(420, to, false));
            }
            Assert.AreEqual(0f, g.Strokes[0].Firm); Assert.AreEqual(1f, g.Strokes[1].Firm);
            Assert.Greater(Past(1f, 100f), Past(0f, 100f) + 0.4f);
        }

        [Test] public void AWornDownEraserIsNoUse()
        {
            Assert.Greater(Past(1f, 1f), Past(1f, 100f) + 1f);
            Assert.Greater(Past(1f, 1f, true), Past(1f, 100f) + 1f, "tapping gets round it");
        }

        [Test] public void WhatIsLeftOfALineStaysAsFirm()
        {
            var g = On(1);
            Put(g, Kind.Wall, Line(new Vector2(110, 240), new Vector2(110, 400)), 1f, 0.8f);
            Play(g, 2f, Run(1, 0, true));
            Assert.AreEqual(2, g.Strokes.Count);
            foreach (var s in g.Strokes) Assert.AreEqual(0.8f, s.Firm);
        }

        [Test] public void LittleLinesTakeMoreLead()
        {
            float Left(int strokes, float each)
            {
                var g = On(1); g.Pen = new Vector2(400, 150);
                for (int i = 0; i < strokes; i++)
                {
                    float x = 400 + i * 12;
                    Play(g, 0.1f, default, Pen(x, 150, false)); g.Lead = i == 0 ? 100f : g.Lead - Rules.LeadBack * 0.1f;
                    Play(g, 0.3f, default, Pen(x, 150 + each, true));
                }
                return g.Lead;
            }
            Assert.Less(Left(4, 40f), Left(1, 160f) - 30f);
        }

        [Test] public void AClickCostsNothing()
        {
            var g = On(1); g.Pen = new Vector2(420, 200);
            Play(g, 0.05f, default, Pen(420, 200, false)); Play(g, 0.1f, default, Pen(420, 200, true)); Play(g, 0.05f, default, Pen(420, 200, false));
            Assert.AreEqual(0, g.Strokes.Count); Assert.AreEqual(100f, g.Lead, 0.01f);
        }

        [Test] public void AWallNeedsAMomentToCount()
        {
            var g = On(1);
            Put(g, Kind.Wall, Line(new Vector2(95, 240), new Vector2(95, 400)), 0f);
            Play(g, 0.33f, Run(1, 0));
            Assert.Greater(g.Pos.x, 100f);
        }

        [Test] public void PrintStays() { var g = On(0); Play(g, 6f, Run(1, 0, true)); Assert.Less(g.Pos.x, 240f); }

        [Test] public void AHoleTakesYouBackToTheStart()
        {
            var g = On(1);
            Put(g, Kind.Hole, Ring(new Vector2(150, 320), 30f));
            Play(g, 0.6f, Run(1, 0));
            Assert.Greater(g.Falling, 0f);
            Play(g, 1.1f, default);
            Assert.AreEqual(g.Sheet.Start.x, g.Pos.x);
        }

        [Test] public void ATangleSlowsYouDown() { var g = On(1); Put(g, Kind.Mud, Line(new Vector2(70, 320), new Vector2(200, 320))); Play(g, 0.5f, Run(1, 0)); Assert.Less(g.Pos.x, 100f); }

        [Test] public void UpIsUp() { var g = On(1); float y = g.Pos.y; Play(g, 0.2f, Run(0, 1)); Assert.Less(g.Pos.y, y); }

        [Test] public void AStrokeBecomesAWallWhenThePencilComesOff()
        {
            var g = On(1); g.Pen = new Vector2(420, 200);
            Play(g, 0.05f, default, Pen(420, 200, false));
            Play(g, 0.5f, default, Pen(420, 330, true));
            Assert.IsNotNull(g.Draft); Assert.AreEqual(0, g.Strokes.Count);
            Play(g, 0.05f, default, Pen(420, 330, false));
            Assert.AreEqual(1, g.Strokes.Count); Assert.AreEqual(Kind.Wall, g.Strokes[0].Kind);
            foreach (var p in g.Strokes[0].Points) Assert.AreEqual(420f, p.x, 0.1f);
            Play(g, Rules.WallLife, default);
            Assert.AreEqual(0, g.Strokes.Count);
        }

        [Test] public void TouchingThePencilSnapsTheLead()
        {
            var g = On(1); g.Pos = new Vector2(150, 330); g.Pen = new Vector2(220, 330);
            Play(g, 0.05f, default, Pen(220, 330, false));
            Play(g, 0.02f, default, Pen(220, 330, true));
            Assert.IsNotNull(g.Draft);
            Play(g, 0.3f, default, Pen(150, 330, true));
            Assert.Greater(g.Snapped, 0f); Assert.IsNull(g.Draft); Assert.AreEqual(0, g.Strokes.Count);
        }

        [Test] public void TheStartAndTheCornerStayClear()
        {
            var g = On(1);
            foreach (var at in new[] { g.Sheet.Exit, g.Sheet.Start })
            {
                g.Pos = new Vector2(400, 330); g.Pen = at;
                Play(g, 0.05f, default, Pen(at.x, at.y, false)); Play(g, 0.1f, default, Pen(at.x, at.y, true));
                Assert.IsNull(g.Draft);
            }
        }

        [Test] public void TheLeadRunsOut()
        {
            var g = On(1); g.Pen = new Vector2(400, 200); g.Lead = 20f;
            Play(g, 0.02f, default, Pen(400, 200, false)); g.Lead = 20f;
            Play(g, 1f, default, Pen(400, 600, true));
            Assert.AreEqual(1, g.Strokes.Count); Assert.Less(Shape.Length(g.Strokes[0].Points), 140f);
        }

        [Test] public void TheySwapAndTheFirstToBeatItWins()
        {
            var g = On(1);
            Play(g, 1f, Run(1, 0)); g.Left = 0.01f; Play(g, 0.05f, default);
            Assert.AreEqual(Stage.Swap, g.Now); Assert.AreEqual(1, g.Runner); Assert.Greater(g.First, 0f);
            Assert.AreEqual(g.Sheet.Start.x, g.Pos.x); Assert.AreEqual(0, g.Page);
            Play(g, Rules.Swap + 0.1f, default); Assert.AreEqual(Stage.Run, g.Now);
            Play(g, 2.5f, Run(1, 0));
            Assert.IsTrue(g.Over); Assert.AreEqual(1, g.Winner);
        }

        [Test] public void NobodyMovingIsADraw() { var g = On(1); Play(g, 130f, default); Assert.IsTrue(g.Over); Assert.AreEqual(-1, g.Winner); }

        static float[] Saved(Game g) { var d = new float[Game.Size + 3]; g.Save(d, 3); return d; }

        [Test] public void TheOtherMachineHasTheSameGame()
        {
            var g = new Game(7); Brain a = new Brain(1f, 1), b = new Brain(1f, 2);
            var far = new Game(7);
            for (int i = 0; i < 60 * 125; i++)
            {
                g.Step(a.Think(g, 0), b.Think(g, 1)); g.Events.Clear();
                if (i % 37 != 0) continue;
                var d = Saved(g);
                Assert.IsTrue(far.Load(d, 3));
                CollectionAssert.AreEqual(d, Saved(far));
                // and it goes on the same way for a while
                var ahead = new Game(7); ahead.Load(d, 3);
                for (int k = 0; k < 5; k++) { far.Step(far.Hands[0], far.Hands[1]); ahead.Step(ahead.Hands[0], ahead.Hands[1]); }
                Assert.AreEqual(far.Pos, ahead.Pos);
            }
            Assert.IsFalse(new Game(8).Load(Saved(g), 3));
        }

        [Test] public void NonsenseFromTheLineIsLeftAlone()
        {
            var g = new Game(7); var dice = new System.Random(5);
            var good = Saved(g);
            for (int i = 0; i < 400; i++)
            {
                var d = (float[])good.Clone();
                for (int k = 0; k < 40; k++) d[4 + dice.Next(Game.Size - 1)] = (float)((dice.NextDouble() - 0.3) * Math.Pow(10, dice.Next(9)));
                if (i % 5 == 0) d[20] = float.NaN;
                Assert.DoesNotThrow(() => new Game(7).Load(d, 3));
            }
        }

        static float Turn(int seed, float runs, float draws, out float stuck)
        {
            var g = new Game(seed); Brain a = new Brain(runs, seed), b = new Brain(Mathf.Max(0f, draws), seed + 99);
            float seen = 0f, held = 0f; stuck = 0f;
            while (g.Runner == 0)
            {
                g.Step(a.Think(g, 0), draws < 0f ? new Stick { At = Away } : b.Think(g, 1)); g.Events.Clear();
                Assert.IsTrue(g.Pos.x >= 0f && g.Pos.x <= Sheet.W && g.Pos.y >= 0f && g.Pos.y <= Sheet.H);
                int points = g.Draft?.Count ?? 0; foreach (var s in g.Strokes) points += s.Points.Count;
                Assert.LessOrEqual(points, Game.MostPoints); Assert.LessOrEqual(g.Strokes.Count, Game.MostStrokes);
                float v = g.Page + g.Best; held = v > seen ? 0f : held + Rules.Frame; seen = v; stuck = Mathf.Max(stuck, held);
            }
            return g.First;
        }

        [Test] public void ThePencilMattersButNeverTooMuch()
        {
            float alone = 0f, hard = 0f, easyPen = 0f, easyRun = 0f, worst = 0f;
            const int n = 20;
            for (int s = 1; s <= n; s++)
            {
                alone += Turn(s, 1f, -1f, out _) / n;
                hard += Turn(s, 1f, 1f, out float stuck) / n; worst = Mathf.Max(worst, stuck);
                easyPen += Turn(s, 1f, 0f, out _) / n;
                easyRun += Turn(s, 0f, 1f, out stuck) / n; worst = Mathf.Max(worst, stuck);
            }
            Debug.Log($"Draw the Line: {alone:0.0} sheets alone, {hard:0.0} against a hard pencil, {easyPen:0.0} against an easy one, {easyRun:0.0} for an easy runner. Longest without progress: {worst:0} s");
            Assert.Less(hard, alone * 0.85f); Assert.Greater(hard, 2f); Assert.Greater(easyPen, hard); Assert.Less(easyRun, hard); Assert.Less(worst, 40f);
        }
    }
}
