using System;
using System.Collections.Generic;
using System.Linq;
using Fair.Sim;
using NUnit.Framework;
using UnityEngine;
using Event = Fair.Sim.Event;

namespace Fair.Tests
{
    public class FairTests
    {
        static readonly Stick Still = default;

        static List<Event> Run(Game g, float seconds, Func<Game, Stick> a = null, Func<Game, Stick> b = null)
        {
            var all = new List<Event>();
            for (int i = 0; i < seconds * 60f && !g.Over; i++) { g.Step(a?.Invoke(g) ?? Still, b?.Invoke(g) ?? Still); all.AddRange(g.Events); g.Events.Clear(); }
            return all;
        }

        /// <summary>Aims at that spot and pulls the trigger once.</summary>
        static List<Event> ShootAt(Game g, int who, Vector3 at)
        {
            g.Angles(g.P[who], at, out float yaw, out float pitch);
            var s = new Stick { Yaw = yaw, Pitch = pitch, Fire = true };
            g.Events.Clear();
            g.Step(who == 0 ? s : Still, who == 1 ? s : Still);
            var all = g.Events.ToList();
            Run(g, 0.3f, _ => new Stick { Yaw = yaw, Pitch = pitch }, _ => new Stick { Yaw = yaw, Pitch = pitch });
            return all;
        }

        /// <summary>Hard mode, with everything before that stop cleared and both of them there.</summary>
        static Game AtStop(Stop stop, int seed = 3)
        {
            var g = new Game(seed, true);
            Brain a = new Brain(0.8f, seed), b = new Brain(0.8f, seed + 1);
            for (int i = 0; i < 60 * 200 && !(g.Stop == stop && g.There[0] && g.There[1] && g.P.All(p => p.Steady && p.Loaded && p.Ammo > 0)); i++) g.Step(a.Think(g, 0), b.Think(g, 1));
            Assert.That(g.Stop, Is.EqualTo(stop));
            foreach (var p in g.P) { p.Held = default; p.Cool = 0f; p.Kick = Vector2.zero; p.Ammo = 6; }
            g.Events.Clear();
            return g;
        }

        // ---------------------------------------------------------------- the booth

        [Test]
        public void EveryBalloonCanBeHitFromTheCounter()
        {
            for (int i = 0; i < Rules.Balloons; i++)
            {
                var g = new Game(4, false);
                g.Spot(i, out var at, out _);
                int score = g.P[0].Score;
                Assert.That(ShootAt(g, 0, at).Any(e => e.Kind == Ev.Pop && e.What == i), "balloon " + i);
                Assert.That(g.P[0].Score, Is.GreaterThan(score));
                Assert.That(g.Main[i].State, Is.EqualTo(2));
            }
        }

        [Test]
        public void AnOwnColourIsWorthMore()
        {
            var g = new Game(4, false);
            int red = Array.FindIndex(g.Main, t => t.State == 1 && t.Who == 0), blue = Array.FindIndex(g.Main, t => t.State == 1 && t.Who == 1), plain = Array.FindIndex(g.Main, t => t.State == 1 && t.Who < 0);
            Assert.That(ShootAt(g, 0, g.BalloonAt(red)).First(e => e.Kind == Ev.Pop).N, Is.EqualTo(Rules.Own));
            Assert.That(ShootAt(g, 0, g.BalloonAt(blue)).First(e => e.Kind == Ev.Pop).N, Is.EqualTo(Rules.Plain));
            Assert.That(ShootAt(g, 1, g.BalloonAt(plain)).First(e => e.Kind == Ev.Pop).N, Is.EqualTo(Rules.Plain));
            Assert.That(g.P[0].Score, Is.EqualTo(Rules.Own + Rules.Plain));
            Assert.That(g.P[1].Score, Is.EqualTo(Rules.Plain));
        }

        [Test]
        public void BothColoursAreDealtAlike()
        {
            int red = 0, blue = 0;
            for (int seed = 1; seed < 30; seed++)
            {
                var g = new Game(seed, false);
                Assert.That(g.Main.Count(t => t.Who == 0 && t.State == 1), Is.EqualTo(3)); Assert.That(g.Main.Count(t => t.Who == 1), Is.EqualTo(3));
                Brain a = new Brain(0.6f, seed), b = new Brain(0.6f, seed + 50);
                for (int i = 0; i < 3000; i++) { g.Step(a.Think(g, 0), b.Think(g, 1)); if (i % 300 == 0) { red += g.Main.Count(t => t.Who == 0 && t.State == 1); blue += g.Main.Count(t => t.Who == 1 && t.State == 1); } }
            }
            Assert.That(red / (float)blue, Is.InRange(0.8f, 1.25f));
        }

        [Test]
        public void AGhostRisesAndCountsAsWell()
        {
            var g = new Game(4, false);
            ShootAt(g, 0, g.BalloonAt(15));
            Assert.That(g.Ghosts.Count(x => x.On), Is.EqualTo(1));
            Run(g, 0.3f);
            var all = ShootAt(g, 1, g.Ghosts[0].At);
            Assert.That(all.Any(e => e.Kind == Ev.Ghost && e.Who == 1 && e.N == Rules.Ghost));
            Assert.That(g.Ghosts.Any(x => x.On), Is.False);
        }

        [Test]
        public void HisHatComesOffButOnlyWhenHeLooks()
        {
            var g = new Game(4, false);
            for (int i = 0; i < 1200 && g.Peek.State != 2; i++) g.Step(Still, Still);
            Assert.That(g.Peek.State, Is.EqualTo(2));
            Run(g, 0.3f);
            Assert.That(ShootAt(g, 0, g.HatAt + Vector3.up * 0.13f).First(e => e.Kind == Ev.Hat).N, Is.EqualTo(Rules.Hat));
            Assert.That(ShootAt(g, 0, g.HatAt + Vector3.up * 0.13f).Any(e => e.Kind == Ev.Hat), Is.False);
        }

        [Test]
        public void SixShotsAndThenTheyReload()
        {
            var g = new Game(4, false);
            var all = Run(g, 1.6f, _ => new Stick { Fire = true, Yaw = 29f });
            Assert.That(all.Count(e => e.Kind == Ev.Shot), Is.EqualTo(6));
            Assert.That(all.Count(e => e.Kind == Ev.Reload), Is.EqualTo(1));
            all = Run(g, 1.2f, _ => new Stick { Fire = true, Yaw = 29f });
            Assert.That(all.Count(e => e.Kind == Ev.Loaded), Is.EqualTo(1));
            Assert.That(g.P[0].Score, Is.EqualTo(0));
        }

        [Test]
        public void TheLastSecondsCountDouble()
        {
            var g = new Game(4, false);
            Assert.That(Run(g, Rules.Seconds - Rules.Hurry + 0.5f).Any(e => e.Kind == Ev.Hurry));
            int i = Array.FindIndex(g.Main, t => t.State == 1 && t.Who < 0);
            Assert.That(ShootAt(g, 0, g.BalloonAt(i)).First(e => e.Kind == Ev.Pop).N, Is.EqualTo(2 * Rules.Plain));
        }

        [Test]
        public void MostPointsWins()
        {
            var g = new Game(4, false);
            ShootAt(g, 1, g.BalloonAt(3));
            Run(g, Rules.Seconds);
            Assert.That(g.Over); Assert.That(g.Winner, Is.EqualTo(1));
        }

        [Test]
        public void ATieComesDownToOneBalloon()
        {
            var g = new Game(4, false);
            var all = Run(g, Rules.Seconds + 1f);
            Assert.That(all.Any(e => e.Kind == Ev.Sudden)); Assert.That(g.Over, Is.False);
            Assert.That(g.Main.Count(t => t.State == 1), Is.EqualTo(1));
            for (int k = 0; k < 20 && !g.Over; k++) ShootAt(g, 0, g.BalloonAt(0));
            Assert.That(g.Over); Assert.That(g.Winner, Is.EqualTo(0));
        }

        [Test]
        public void NobodyShootingIsADraw()
        {
            var g = new Game(4, false);
            Run(g, Rules.Seconds + Rules.Overtime + 1f);
            Assert.That(g.Over); Assert.That(g.Winner, Is.EqualTo(-1));
        }

        [Test]
        public void AShoveThrowsTheirAimOff()
        {
            var g = new Game(4, false);
            g.Step(new Stick { Shove = true }, Still);
            Assert.That(g.Events.Any(e => e.Kind == Ev.Shoved && e.Who == 1));
            Assert.That(g.P[1].Kick.magnitude, Is.GreaterThan(5f)); Assert.That(g.P[0].Kick.magnitude, Is.EqualTo(0f));
            g.Events.Clear(); g.Step(Still, Still); g.Step(new Stick { Shove = true }, Still);
            Assert.That(g.Events.Any(e => e.Kind == Ev.Shove), Is.False, "not again at once");
            Run(g, 2f);
            Assert.That(g.P[1].Kick.magnitude, Is.EqualTo(0f));
        }

        // ---------------------------------------------------------------- hard mode: what there is to shoot at

        [Test]
        public void CupsFallWithWhatTheyStandOn()
        {
            var g = AtStop(Stop.Cups);
            int before = g.P[0].Score, at = 7; // at the bottom of the middle stack, the second from the left
            for (int i = 0; i < Game.Most; i++) g.Main[i] = new Target { State = 1, Who = -1 };
            Assert.That(ShootAt(g, 0, Game.CupAt(at)).Any(e => e.Kind == Ev.Cup && e.What == at));
            var fell = Enumerable.Range(0, Game.Most).Where(i => g.Main[i].State == 2).ToArray();
            Assert.That(fell, Is.EquivalentTo(new[] { 7, 10, 11, 13, 14, 15 }));
            Assert.That(g.P[0].Score - before, Is.EqualTo(6 * Rules.Cup));
        }

        [Test]
        public void TheTopCupFallsAlone()
        {
            var g = AtStop(Stop.Cups);
            for (int i = 0; i < Game.Most; i++) g.Main[i] = new Target { State = 1, Who = -1 };
            ShootAt(g, 1, Game.CupAt(5));
            Assert.That(g.Main.Count(t => t.State == 2), Is.EqualTo(1));
        }

        [Test]
        public void ClownsHaveToOpenTheirMouths()
        {
            var g = AtStop(Stop.Clowns);
            int shut = 0, open = 0;
            for (int k = 0; k < 40 && (shut == 0 || open == 0); k++)
                for (int i = 0; i < 5; i++)
                {
                    if (g.Main[i].State != 1 || g.Stop != Stop.Clowns) continue;
                    g.P[0].Ammo = 6; g.P[0].Loading = g.P[0].Cool = 0f;
                    bool may = Track.Mouth(i, g.Since + Rules.Frame) > 0.35f; int score = g.P[0].Score;
                    var all = ShootAt(g, 0, Track.Clown(i));
                    if (g.P[0].Score > score) { Assert.That(may); open++; } else if (all.Any(e => e.Kind == Ev.Clunk)) { Assert.That(may, Is.False); shut++; }
                }
            Assert.That(open, Is.GreaterThan(0)); Assert.That(shut, Is.GreaterThan(0));
        }

        [Test]
        public void HolesPayWhatIsWrittenBesideThem()
        {
            var g = AtStop(Stop.Holes);
            for (int i = 0; i < 4; i++)
            {
                g.P[0].Ammo = 6; g.P[0].Loading = g.P[0].Cool = 0f; g.P[1].Pos = new Vector3(3f, 0f, 200f);
                g.Main[4 + i] = new Target { State = 2, Who = -1, N = 90 };
                Assert.That(ShootAt(g, 0, Track.Hole(4 + i)).First(e => e.Kind == Ev.Hole).N, Is.EqualTo(Rules.Holes[i]));
                Assert.That(g.Main[4 + i].State, Is.EqualTo(3));
            }
        }

        [Test]
        public void OnlyWhatGoesThroughTheHoopCounts()
        {
            var g = AtStop(Stop.Hoop);
            Assert.That(g.P[0].Act, Is.EqualTo(Act.Perch));
            bool hit = false;
            for (int k = 0; k < 60 * 30 && g.Stop == Stop.Hoop && !hit; k++)
            {
                g.Angles(g.P[0], Track.Bullseye(g.Since + Rules.Frame), out float yaw, out float pitch);
                g.P[0].Ammo = 6; g.P[0].Loading = 0f;
                int score = g.P[0].Score;
                g.Step(new Stick { Yaw = yaw, Pitch = pitch, Fire = k % 2 == 0 }, Still);
                Vector3 eye = g.Eye(g.P[0]), way = Game.Way(g.P[0]), ring = eye + way * ((eye.y - Track.Ring.y) / -way.y);
                bool through = new Vector2(ring.x - Track.Ring.x, ring.z - Track.Ring.z).magnitude < Track.RingSize;
                if (g.P[0].Score > score) { Assert.That(through); hit = true; }
            }
            Assert.That(hit);
        }

        /// <summary>Looks at the hammer's pad; and pulls the trigger, if they're to.</summary>
        static Func<Game, Stick> AtThePad(int who, bool fire) => g => { g.Angles(g.P[who], Track.Pad, out float yaw, out float pitch); return new Stick { Yaw = yaw, Pitch = pitch, Fire = fire && g.Tick % 2 == 0 }; };

        [Test]
        public void WhoeverShootsTheHammerFirstGetsTheBonus()
        {
            for (int who = 0; who < 2; who++)
            {
                var g = AtStop(Stop.Hammer);
                int[] had = { g.P[0].Score, g.P[1].Score };
                var all = ShootAt(g, who, Track.Pad);
                Assert.That(all.Count(e => e.Kind == Ev.Ding), Is.EqualTo(1));
                Assert.That(all.Single(e => e.Kind == Ev.Pad).N, Is.EqualTo(Rules.Bonus));
                // The other one is too late, however good the shot
                all = Run(g, 12f, AtThePad(0, true), AtThePad(1, true));
                Assert.That(all.Any(e => e.Kind == Ev.Pad), Is.False);
                Assert.That(g.P[who].Score, Is.EqualTo(had[who] + Rules.Bonus)); Assert.That(g.P[1 - who].Score, Is.EqualTo(had[1 - who]));
                Assert.That(g.Over);
            }
        }

        [Test]
        public void TheBonusCanTurnItRound()
        {
            var g = AtStop(Stop.Hammer);
            g.P[0].Score = 700; g.P[1].Score = 700 - Rules.Bonus + 10;
            Run(g, 10f, null, AtThePad(1, true));
            Assert.That(g.Winner, Is.EqualTo(1));
        }

        [Test]
        public void TheHammerHasToBeHit()
        {
            var g = AtStop(Stop.Hammer);
            int a = g.P[0].Score, b = g.P[1].Score;
            var all = Run(g, 14f, x => new Stick { Fire = x.Tick % 2 == 0, Yaw = -40f }, x => new Stick { Fire = x.Tick % 2 == 0, Yaw = 40f });
            // Then it goes off by itself, and nobody gets anything
            Assert.That(all.Any(e => e.Kind == Ev.Shot)); Assert.That(all.Any(e => e.Kind == Ev.Pad), Is.False); Assert.That(all.Count(e => e.Kind == Ev.Ding), Is.EqualTo(1));
            Assert.That(g.P[0].Score, Is.EqualTo(a)); Assert.That(g.P[1].Score, Is.EqualTo(b));
            Assert.That(g.Over); Assert.That(g.Winner, Is.EqualTo(a > b ? 0 : a < b ? 1 : -1));
        }

        [Test]
        public void BothAtOnceBothGetIt()
        {
            var g = AtStop(Stop.Hammer);
            g.P[0].Score = g.P[1].Score = 700;
            Run(g, 0.2f, AtThePad(0, false), AtThePad(1, false));
            Run(g, 10f, AtThePad(0, true), AtThePad(1, true));
            Assert.That(g.P[0].Score, Is.EqualTo(700 + Rules.Bonus)); Assert.That(g.P[1].Score, Is.EqualTo(700 + Rules.Bonus));
            Assert.That(g.Over); Assert.That(g.Winner, Is.EqualTo(-1));
        }

        [Test]
        public void LevelAfterTheHammerItGoesToWhoeverHitIt()
        {
            var g = AtStop(Stop.Hammer);
            g.P[0].Score = 700; g.P[1].Score = 700 - Rules.Bonus;
            Run(g, 10f, null, AtThePad(1, true));
            Assert.That(g.Winner, Is.EqualTo(1));
        }

        [Test]
        public void NeitherHasFurtherToTurnToTheHammer()
        {
            var g = AtStop(Stop.Hammer);
            for (int i = 0; i < 2; i++) { g.P[i].Pos = new Vector3(i == 0 ? -0.95f : 0.95f, 0f, 221f); g.P[i].Yaw = g.P[i].Pitch = 0f; g.P[i].Back = 2.5f; }
            g.Angles(g.P[0], Track.Pad, out float yaw, out float pitch); g.Angles(g.P[1], Track.Pad, out float yaw1, out float pitch1);
            Assert.That(yaw1, Is.EqualTo(-yaw).Within(0.01f)); Assert.That(pitch1, Is.EqualTo(pitch).Within(0.01f));
        }

        // ---------------------------------------------------------------- hard mode: on the way

        [Test]
        public void SomebodyWhoIsLateIsHandedOn()
        {
            var g = new Game(3, true);
            var b = new Brain(0.8f, 9);
            var all = Run(g, 75f, null, x => b.Think(x, 1));
            Assert.That(all.Any(e => e.Kind == Ev.Caught && e.Who == 0));
            Assert.That(g.P[0].Pos.z, Is.GreaterThan(30f));
            Assert.That(g.At, Is.GreaterThan(1));
        }

        [Test]
        public void NobodyGetsPastWhatIsntCleared()
        {
            var g = new Game(3, true);
            for (int i = 0; i < 600; i++) { g.Step(new Stick { Move = Vector2.up, Jump = i % 40 < 20 }, new Stick { Move = Vector2.up }); if (g.At == 0) Assert.That(g.P.Max(p => p.Pos.z), Is.LessThanOrEqualTo(Track.Gate[0] + 0.001f)); }
        }

        [Test]
        public void WalkingIntoTheCounterIsEnoughToGetOverIt()
        {
            var g = new Game(3, true);
            var all = Run(g, 24f, _ => new Stick { Move = Vector2.up });
            Assert.That(all.Any(e => e.Kind == Ev.Vault && e.Who == 0));
            Assert.That(g.P[0].Pos.z, Is.GreaterThan(4f));
        }

        [Test]
        public void AHeadIsQuickerThanTheGround()
        {
            var g = AtStop(Stop.Balloons);
            foreach (var t in Enumerable.Range(0, Game.Most)) g.Main[t].State = 2;
            Run(g, 0.1f);
            Assert.That(g.At, Is.EqualTo(1));
            var p = g.P[0];
            var at = Track.Person(6, g.Since, out _);
            p.Pos = at + Vector3.up * 1.05f; p.Vel = new Vector3(0f, -1f, 3f); p.Act = Act.Air;
            g.Events.Clear(); g.Step(new Stick { Move = Vector2.up }, Still);
            Assert.That(g.Events.Any(e => e.Kind == Ev.Head));
            Assert.That(p.Vel.z, Is.GreaterThan(Rules.Run));
        }

        /// <summary>The cups are cleared, and red is in the air there.</summary>
        static Game OverTheTents(Vector3 at, Vector3 vel)
        {
            var g = AtStop(Stop.Cups);
            foreach (var t in Enumerable.Range(0, Game.Most)) g.Main[t].State = 2;
            Run(g, 3f, _ => new Stick()); foreach (var t in Enumerable.Range(0, Game.Most)) g.Main[t].State = 2;
            Run(g, 0.1f);
            Assert.That(g.Stop, Is.EqualTo(Stop.Clowns));
            var p = g.P[0]; p.Pos = at; p.Vel = vel; p.Act = Act.Air; p.Yaw = 0f;
            return g;
        }

        [Test]
        public void ATentCatchesThemWithoutAJolt([Values(true, false)] bool jump, [Values(0f, 6f)] float speed)
        {
            var t = Track.Tents[3];
            var g = OverTheTents(new Vector3(t.X + 0.4f, 6.2f, t.Z - 0.9f - speed * 0.4f), new Vector3(0f, 0f, speed));
            var p = g.P[0]; var s = new Stick { Move = speed > 0f ? Vector2.up : Vector2.zero, Jump = jump };
            float high = p.Pos.y, fast = 0f, eye = g.Eye(p).y, seen = 0f, deep = 9f; bool dipped = false, thrown = false;
            for (int i = 0; i < 90 && !thrown; i++)
            {
                g.Step(s, Still);
                float now = (p.Pos.y - high) * 60f, look = (g.Eye(p).y - eye) * 60f;
                if (i > 0) { Assert.That(Mathf.Abs(now - fast), Is.LessThan(5f), "step " + i); Assert.That(Mathf.Abs(look - seen), Is.LessThan(5f), "eye, step " + i); }
                high = p.Pos.y; fast = now; eye = g.Eye(p).y; seen = look;
                dipped |= g.Events.Any(e => e.Kind == Ev.Dip && e.Who == 0); thrown = g.Events.Any(e => e.Kind == Ev.Bounce && e.Who == 0 && e.N == (jump ? 1 : 0)); g.Events.Clear();
                if (p.Act == Act.Sag) deep = Mathf.Min(deep, p.Pos.y - Track.Roof(t, p.Pos.x, p.Pos.z));
            }
            Assert.That(dipped && thrown); Assert.That(deep, Is.InRange(-1f, -0.2f));
            Assert.That(p.Vel.y, Is.EqualTo(jump ? Rules.Bound : Rules.Bounce).Within(0.01f)); Assert.That(p.Vel.z, Is.GreaterThanOrEqualTo(speed - 0.01f));
        }

        [Test]
        public void OnceTheyAreInTheCanvasTheyCanStillJump()
        {
            var t = Track.Tents[3];
            var g = OverTheTents(new Vector3(t.X, 5.5f, t.Z), Vector3.zero);
            var all = Run(g, 1f, x => new Stick { Jump = x.P[0].Act == Act.Sag && x.P[0].T > 0.05f });
            Assert.That(all.First(e => e.Kind == Ev.Bounce && e.Who == 0).N, Is.EqualTo(1));
        }

        [Test]
        public void ARoofIsntMissedByAHair()
        {
            var t = Track.Tents[3];
            List<Event> Fall(float beside, float push) => Run(OverTheTents(new Vector3(t.X + t.R + beside, 5.5f, t.Z - 3.5f), new Vector3(0f, 0f, push > 0f ? 5.5f : 0f)), 1.2f, _ => new Stick { Move = new Vector2(0f, push) });
            Assert.That(Fall(0.2f, 1f).Any(e => e.Kind == Ev.Dip && e.Who == 0 && e.What == 3));
            // By a lot is by a lot
            Assert.That(Fall(1.6f, 1f).Any(e => e.Kind == Ev.Dip && e.Who == 0 && e.What == 3), Is.False);
        }

        [Test]
        public void TheOtherMachineKnowsAboutTheCanvas()
        {
            var t = Track.Tents[3];
            var g = OverTheTents(new Vector3(t.X, 5.5f, t.Z - 1f), new Vector3(0f, 0f, 3f));
            var s = new Stick { Move = Vector2.up, Jump = true };
            for (int i = 0; i < 90 && g.P[0].Act != Act.Sag; i++) g.Step(s, Still);
            g.Step(s, Still);
            Assert.That(g.P[0].Act, Is.EqualTo(Act.Sag));
            var d = new float[Game.Size]; g.Save(d, 0);
            var h = new Game(1, false) { Judge = false }; Assert.That(h.Load(d, 0));
            for (int i = 0; i < 20; i++) { g.Step(s, Still); h.Step(s, Still); Assert.That((g.P[0].Pos - h.P[0].Pos).magnitude + (g.Eye(g.P[0]) - h.Eye(h.P[0])).magnitude, Is.LessThan(0.001f)); }
        }

        [Test]
        public void TheStreetBetweenTheTentsIsFull()
        {
            var g = OverTheTents(new Vector3(4.6f, 0.5f, 70f), Vector3.zero);
            var p = g.P[0]; p.Home = 3;
            var all = Run(g, 2.5f);
            Assert.That(all.Any(e => e.Kind == Ev.Caught && e.Who == 0)); Assert.That(all.Any(e => e.Kind == Ev.Bounce && e.Who == 0 && e.What == 3));
        }

        [Test]
        public void EveryRoofLeadsToAnother()
        {
            for (int i = 0; i < Track.Tents.Length; i++)
            {
                var t = Track.Tents[i];
                float near = Track.Tents.Where(o => o.Z > t.Z + 3f).Select(o => new Vector2(o.X - t.X, o.Z - t.Z).magnitude - o.R).DefaultIfEmpty(Track.StageFrom - t.Z).Min();
                float time = (Rules.Bound + Mathf.Sqrt(Mathf.Max(0f, Rules.Bound * Rules.Bound - 2f * Rules.Fall * 1f))) / Rules.Fall;
                Assert.That(near - t.R * 0.4f, Is.LessThan(time * Rules.Fly), "tent " + i);
            }
        }

        [Test]
        public void SomethingDriftsInTheWayButNeverAllOfIt()
        {
            foreach (var t in Track.Things)
            {
                if (t.Kind == Track.Junk.Ramp || t.Kind == Track.Junk.Log) continue;
                var row = Track.Things.Where(o => Mathf.Abs(o.Z - t.Z) < 1.5f && o.Kind != Track.Junk.Ramp && o.Kind != Track.Junk.Log).ToArray();
                bool way = Enumerable.Range(-45, 91).Any(k => row.All(o => Mathf.Abs(k * 0.1f - o.X) > o.W + 0.5f));
                Assert.That(way, "at " + t.Z);
            }
            Assert.That(Track.Things.Max(t => t.Z), Is.LessThan(Track.WaterTo - 3f));
        }

        // ---------------------------------------------------------------- all of it

        [Test]
        public void ItIsPlayedToTheEnd([Values(0f, 0.25f, 0.5f, 0.75f, 1f)] float skill, [Values(true, false)] bool hard)
        {
            for (int seed = 1; seed <= 6; seed++)
            {
                var g = new Game(seed, hard);
                Brain a = new Brain(skill, seed), b = new Brain(skill, seed + 100);
                var all = Run(g, 300f, x => a.Think(x, 0), x => b.Think(x, 1));
                Assert.That(g.Over); Assert.That(g.P[0].Score + g.P[1].Score, Is.GreaterThan(300));
                if (!hard) continue;
                Assert.That(all.Count(e => e.Kind == Ev.Cleared), Is.EqualTo(5), "seed " + seed);
                Assert.That(g.Time, Is.LessThan(Rules.HardSeconds));
                Assert.That(g.Winner, Is.EqualTo(g.Leader >= 0 ? g.Leader : g.First));
            }
        }

        [Test]
        public void ABetterBotWins([Values(true, false)] bool hard)
        {
            int won = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                var g = new Game(seed, hard);
                Brain a = new Brain(0.15f, seed), b = new Brain(0.85f, seed + 100);
                Run(g, 300f, x => a.Think(x, 0), x => b.Think(x, 1));
                if (g.Winner == 1) won++;
            }
            Assert.That(won, Is.GreaterThanOrEqualTo(10));
        }

        [Test]
        public void NobodyIsEverNowhere([Values(1, 2, 3)] int seed)
        {
            // Hands that do anything at all
            var g = new Game(seed, true);
            var any = new System.Random(seed);
            var held = new Stick[2];
            for (int i = 0; i < 60 * 240 && !g.Over; i++)
            {
                for (int k = 0; k < 2; k++) if (any.Next(20) == 0) held[k] = Stick.From(new Vector2((float)any.NextDouble() * 2f - 1f, (float)any.NextDouble() * 1.6f - 0.4f), any.Next(-80, 80), any.Next(-50, 60), any.Next(16));
                g.Step(held[0], held[1]);
                g.Events.Clear();
                foreach (var p in g.P)
                {
                    Assert.That(float.IsNaN(p.Pos.x + p.Pos.y + p.Pos.z + p.Vel.x + p.Vel.y + p.Vel.z), Is.False);
                    Assert.That(p.Pos.y, Is.InRange(-0.3f, 24f), $"{p.Act} at {p.Pos.z}"); Assert.That(Mathf.Abs(p.Pos.x), Is.LessThan(6.2f)); Assert.That(p.Pos.z, Is.InRange(-4f, 226f));
                }
            }
            Assert.That(g.At, Is.GreaterThan(1));
        }

        [Test]
        public void TheSameSticksGiveTheSameGame([Values(true, false)] bool hard)
        {
            float[] Played() { var g = new Game(9, hard); Brain a = new Brain(0.5f, 1), b = new Brain(0.7f, 2); Run(g, 50f, x => a.Think(x, 0), x => b.Think(x, 1)); var d = new float[Game.Size]; g.Save(d, 0); return d; }
            Assert.That(Played(), Is.EqualTo(Played()));
        }

        [Test]
        public void WhatIsSentIsAllThereIs([Values(6f, 14f, 27f, 41f, 60f, 74f)] float when)
        {
            var g = new Game(9, true);
            Brain a = new Brain(0.6f, 1), b = new Brain(0.7f, 2);
            Run(g, when, x => a.Think(x, 0), x => b.Think(x, 1));
            float[] d = new float[Game.Size + 5], e = new float[Game.Size + 5];
            g.Save(d, 5);
            var h = new Game(1, false) { Judge = false };
            Assert.That(h.Load(d, 5));
            h.Save(e, 5);
            Assert.That(e, Is.EqualTo(d));
            // And from there it goes on alike, but for what only the host decides
            for (int i = 0; i < 5; i++) { g.Step(g.P[0].Held, g.P[1].Held); h.Step(h.P[0].Held, h.P[1].Held); }
            for (int k = 0; k < 2; k++) if (g.P[k].Act == h.P[k].Act) Assert.That((g.P[k].Pos - h.P[k].Pos).magnitude, Is.LessThan(0.05f));
        }

        [Test]
        public void NonsenseFromTheOtherMachineIsRefused()
        {
            var g = new Game(9, true);
            var d = new float[Game.Size]; g.Save(d, 0); d[20] = float.NaN;
            Assert.That(g.Load(d, 0), Is.False); Assert.That(g.Load(new float[10], 0), Is.False);
        }
    }
}
