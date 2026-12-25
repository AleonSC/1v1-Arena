using System.Collections.Generic;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    public class DenTests
    {
        const float Frame60 = 1f / 60f;

        static void Run(Party p, float seconds, System.Func<Guest, Vector2> stick = null)
        {
            for (float t = 0f; t < seconds; t += Frame60)
            {
                foreach (var g in p.Guests) if (g.Here) g.Step(Frame60, stick != null ? stick(g) : Vector2.zero, p);
                p.StepDoor(Frame60);
            }
        }

        [Test]
        public void AGuestOpensTheDoorComesInAndSaysHello()
        {
            var p = new Party();
            p.Guests[0].Arrive();
            Run(p, 0.6f);
            Assert.AreEqual(Doing.Entering, p.Guests[0].Now);
            Assert.Greater(p.Door, 0.9f);
            Assert.Greater(p.Guests[0].At.y, Floor.Deep, "waits outside until the door is open");
            Run(p, 2.2f);
            Assert.AreEqual(Doing.Greeting, p.Guests[0].Now);
            Run(p, 2.5f);
            Assert.AreEqual(Doing.Free, p.Guests[0].Now);
            Assert.Less(p.Door, 0.01f);
        }

        [Test]
        public void EverySeatCanBeReachedAndLinksUp()
        {
            foreach (var from in new[] { Floor.Mat, new Vector2(0f, -2.1f), new Vector2(2.1f, 1.5f), new Vector2(-1.5f, -1.9f), new Vector2(1.9f, -0.9f) })
                for (int seat = 0; seat < Floor.Seats.Length; seat++)
                {
                    var p = new Party();
                    var g = p.Guests[0];
                    g.At = Floor.Clear(from); g.Set(Doing.Free);
                    g.Go(Use.Seat, seat);
                    Run(p, 9f);
                    Assert.AreEqual(Doing.Linked, g.Now, $"seat {seat} from {from}: at {g.At}");
                    Assert.Less((g.At - Floor.Seats[seat].At).magnitude, 0.01f);
                    Assert.IsTrue(p.AllLinked);
                    g.StandUp();
                    Run(p, 2f);
                    Assert.AreEqual(Doing.Free, g.Now);
                    Assert.IsFalse(Floor.Blocked(g.At, Floor.Body - 0.05f), $"stands up inside something at seat {seat}");
                }
        }

        [Test]
        public void EverySpotCanBeReachedOnFoot()
        {
            foreach (var s in Floor.Spots)
            {
                Assert.IsFalse(Floor.Blocked(s.From, Floor.Body - 0.02f), s.What + " can't be stood at");
                var p = new Party();
                var g = p.Guests[0];
                g.At = s.From; g.Set(Doing.Free);
                Assert.AreEqual(s.What, g.Near(p, out _), "nothing else should be nearer");
            }
        }

        [Test]
        public void NobodySitsOnSomeoneElse()
        {
            var p = new Party();
            p.Guests[0].Resume(1);
            var g = p.Guests[1];
            g.At = new Vector2(0.4f, -0.05f); g.Set(Doing.Free);
            Assert.AreEqual(Use.Seat, g.Near(p, out int seat));
            Assert.AreNotEqual(1, seat);
            g.Go(Use.Seat, 1);
            Run(p, 2f);
            Assert.AreNotEqual(1, g.Seat);
        }

        [Test]
        public void ABotFindsItsOwnWayToTheTv()
        {
            for (int taken = 0; taken < Floor.Seats.Length; taken++)
            {
                var p = new Party();
                p.Guests[0].Resume(taken);
                p.Guests[1].Arrive();
                for (float t = 0f; t < 14f; t += Frame60) { p.Lead(p.Guests[1]); p.Guests[1].Step(Frame60, Vector2.zero, p); p.StepDoor(Frame60); }
                Assert.IsTrue(p.AllLinked, $"with seat {taken} taken it got to {p.Guests[1].At} and is {p.Guests[1].Now}");
            }
        }

        [Test]
        public void WallsAndFurnitureHold()
        {
            var p = new Party();
            var g = p.Guests[0];
            g.At = new Vector2(-1f, 0.9f); g.Set(Doing.Free);
            var r = new System.Random(5);
            Vector2 way = Vector2.right;
            for (int i = 0; i < 20000; i++)
            {
                if (i % 40 == 0) { float a = (float)r.NextDouble() * 6.28f; way = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
                g.Step(Frame60, way, p);
                Assert.IsFalse(Floor.Blocked(g.At, Floor.Body - 0.05f), $"inside something at {g.At}");
            }
        }

        [Test]
        public void ArmsAndLegsStayInTheirJoints()
        {
            var pose = new Stance();
            var p = new Party();
            var g = p.Guests[0];
            void Check(string when)
            {
                for (float t = 0f; t < 8f; t += 0.21f)
                {
                    pose.Take(g, t, 0.7f, Floor.Screen);
                    Joint(Limb.ArmL, Limb.ForeL, Frame.Arm); Joint(Limb.ArmR, Limb.ForeR, Frame.Arm); Joint(Limb.ForeL, Limb.HandL, Frame.Fore); Joint(Limb.ForeR, Limb.HandR, Frame.Fore);
                    Joint(Limb.ThighL, Limb.ShinL, Frame.Thigh); Joint(Limb.ThighR, Limb.ShinR, Frame.Thigh); Joint(Limb.ShinL, Limb.FootL, Frame.Shin); Joint(Limb.ShinR, Limb.FootR, Frame.Shin);
                    for (int i = 0; i < Frame.Limbs; i++)
                    {
                        Assert.IsFalse(float.IsNaN(pose.At[i].x + pose.At[i].y + pose.Turn[i].w), $"{(Limb)i} is nowhere: {when}");
                        Assert.Greater(pose.At[i].y, 0.03f, $"{(Limb)i} is in the floor: {when}");
                    }
                }
                void Joint(Limb a, Limb b, float length)
                {
                    Vector3 end = pose.At[(int)a] + pose.Turn[(int)a] * new Vector3(0f, -length, 0f);
                    Assert.Less((end - pose.At[(int)b]).magnitude, 0.004f, $"{b} came off {a}: {when}");
                }
            }
            foreach (Doing d in System.Enum.GetValues(typeof(Doing)))
                for (int seat = 0; seat < Floor.Seats.Length; seat++)
                    for (float c = 0f; c < 2.1f; c += 0.15f)
                    {
                        g.Seat = seat; g.Now = d; g.Clock = c; g.Pace = 1.5f; g.Steps = c * 2f; g.Mood = 0f; g.At = Floor.Seats[seat].At; g.Turn = Floor.Seats[seat].Turn;
                        Check($"{d} in seat {seat} at {c:0.00}s");
                    }
            g.Now = Doing.Linked; g.Mood = 1f; Check("cheering");
            g.Mood = -1f; Check("sulking");
        }

        [Test]
        public void AMatchNeedsTheSameGamesFromBoth()
        {
            var b = new Ballot { Games = 27, Two = true };
            Assert.IsFalse(b.Agreed, "nothing picked");
            b.Flip(0, 3); b.Flip(0, 26);
            Assert.IsFalse(b.Agreed);
            b.Flip(1, 3);
            Assert.IsFalse(b.Agreed, "one game is only wanted by player 1");
            Assert.AreEqual(1, Ballot.Count(b.Apart));
            b.Flip(1, 26);
            Assert.IsTrue(b.Agreed);
            Assert.AreEqual(b.Picks[0], b.Both);
            b.Flip(1, 0);
            Assert.IsFalse(b.Agreed);
            b.Copy(1);
            Assert.IsTrue(b.Agreed);
            b.Flip(1, 5); b.Two = false;
            Assert.IsTrue(b.Agreed, "a bot has no say");
            foreach (ulong v in new[] { 0ul, 1ul, 0x7FFFFFFul, 0x5A5A5A5A5A5A5A5Aul, 1ul << 63, ulong.MaxValue })
                Assert.AreEqual(v, Ballot.Join(Ballot.Part(v, 0), Ballot.Part(v, 1), Ballot.Part(v, 2)));
        }

        static void Hold(Dimmer d, int p, float seconds)
        {
            d.Press(p);
            for (float t = 0f; t < seconds; t += Frame60) d.Step(p, true, Frame60);
            Assert.IsTrue(d.Step(p, false, Frame60));
        }

        [Test]
        public void ATapSwitchesTheLightsAndHoldingDimsThem()
        {
            var d = new Dimmer();
            d.Load(0.8f);
            Hold(d, 0, 0.1f);
            Assert.AreEqual(0f, d.Light, "off");
            Hold(d, 1, 0.1f);
            Assert.AreEqual(0.8f, d.Light, 1e-4f, "on again, as bright as before, whoever does it");
            Hold(d, 0, 0.9f);
            float dim = d.Light;
            Assert.Less(dim, 0.6f);
            Hold(d, 1, 0.7f);
            Assert.Greater(d.Light, dim + 0.1f, "the next time it goes the other way");
            Hold(d, 0, 9f);
            Assert.AreEqual(Dimmer.Least, d.Light, 1e-4f, "dimmed is never quite off");
            Hold(d, 0, 9f);
            Assert.AreEqual(1f, d.Light, 1e-4f);
            Hold(d, 0, 0.1f); Hold(d, 0, 0.6f);
            Assert.IsTrue(d.On && d.Light < 0.5f, "holding it in the dark brings the light up slowly");
        }

        [Test]
        public void WhoeverTouchedTheLightsLastHasItTheirWayOnBothMachines()
        {
            Dimmer host = new Dimmer(), guest = new Dimmer();
            host.Load(0.3f); guest.Load(1f);
            void Talk()
            {
                host.Tell(0, out float a, out float b); guest.Hear(0, a, b);
                guest.Tell(1, out a, out b); host.Hear(1, a, b);
            }
            guest.Hear(1, 0f, Dimmer.Cosy);
            Talk();
            Assert.AreEqual(0.3f, guest.Light, 1e-4f, "it's the host's room");
            Hold(guest, 1, 1f); Talk();
            Assert.AreEqual(guest.Light, host.Light, 1e-4f);
            Assert.AreNotEqual(0.3f, host.Light);
            Hold(host, 0, 0.1f); Talk();
            Assert.AreEqual(0f, guest.Light);
            Hold(guest, 1, 0.1f); Talk();
            float left = host.Light;
            Assert.Greater(left, 0f);
            host.Keep();
            Assert.AreEqual(left, host.Light, 1e-4f, "it stays that way when the guest goes home");
            host.Hear(1, float.MaxValue, -50f);
            Assert.AreEqual(0f, host.Light);
            Hold(host, 0, 0.1f);
            Assert.AreEqual(1f, host.Level, 1e-4f, "nonsense from the other end does no harm");
        }

        [Test]
        public void OutfitsSurviveSavingAndSending()
        {
            var o = new Outfit();
            for (int w = 0; w < Outfit.Parts; w++) o[(Wear)w] = Locker.All((Wear)w).Length - 1;
            Assert.IsTrue(Outfit.Parse(o.ToString(), default).Same(o));
            var sent = new List<float>();
            o.Write(sent);
            int at = 0;
            Assert.IsTrue(Outfit.Read(sent.ToArray(), ref at).Same(o));
            Assert.AreEqual(Outfit.Floats, at);
            Assert.IsTrue(Outfit.Parse("rubbish", Locker.First(0)).Same(Locker.First(0)));
            Assert.AreEqual(0, Outfit.Parse("250,0,0,0,0,0,0,0,0,0", default)[Wear.Hat], "an unknown hat comes off");
        }

        [Test]
        public void WinningUnlocksThings()
        {
            var had = new Record();
            var has = Record.Load(had.Save());
            Assert.IsEmpty(Locker.New(had, has));
            has.Round("Broadside", true);
            var fresh = Locker.New(had, has);
            Assert.IsTrue(fresh.Exists(f => Locker.All(f.Item1)[f.Item2].Name == "Pirate Hat"));
            Assert.IsTrue(fresh.Exists(f => Locker.All(f.Item1)[f.Item2].Name == "Smiley Tee"));
            for (int i = 0; i < 4; i++) has.Round("Heist", true);
            Assert.AreEqual(5, has.BestStreak);
            has.Round("Heist", false);
            Assert.AreEqual(0, has.Streak); Assert.AreEqual(5, has.BestStreak);
            has.Match(true, true, false);
            var again = Record.Load(has.Save());
            Assert.AreEqual(has.Save(), again.Save());
            Assert.AreEqual(2, again.Wins.Count); Assert.AreEqual(1, again.Hard); Assert.AreEqual(0, again.Online);
        }

        [Test]
        public void EverybodyStartsWithThingsTheyOwn()
        {
            var none = new Record();
            for (int player = 0; player < 2; player++)
            {
                var o = Locker.First(player);
                for (int w = 0; w < Outfit.Parts; w++) Assert.IsTrue(none.Has(Locker.Of(o, (Wear)w)), $"player {player + 1}'s {(Wear)w}");
            }
            for (int w = 0; w < Outfit.Parts; w++) Assert.AreEqual(Need.Free, Locker.All((Wear)w)[0].Need);
            for (int skill = 0; skill < 3; skill++)
                for (int seed = 0; seed < 200; seed++) { var o = Locker.Bot(skill, seed); Assert.IsTrue(o.Proper().Same(o)); }
        }
    }
}
