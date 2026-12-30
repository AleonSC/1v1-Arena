using Den.Sim;
using NUnit.Framework;
using UnityEngine;
using RangeAttribute = NUnit.Framework.RangeAttribute;

namespace Den.Tests
{
    /// <summary>Crouching and the emotes.</summary>
    public class EmoteTests
    {
        const float Frame60 = 1f / 60f;

        static Party Room(out Guest g)
        {
            var p = new Party();
            g = p.Guests[0];
            g.At = new Vector2(-2.1f, 0.9f); g.Set(Doing.Free);
            return p;
        }

        static void Run(Party p, Guest g, float seconds, Vector2 stick = default) { for (float t = 0f; t < seconds; t += Frame60) g.Step(Frame60, stick, p); }

        [Test]
        public void TheWheelHasAPlaceForEveryEmote()
        {
            for (int i = 1; i <= Emotes.Count; i++)
            {
                var e = (Emote)i;
                Assert.IsNotEmpty(Emotes.Name(e));
                Assert.AreEqual(e, Emotes.At(Emotes.Way(e)));
                Assert.Greater(Emotes.Long(e), 1f);
            }
            Assert.AreEqual(Emote.Wave, Emotes.At(Vector2.up));
            Assert.AreEqual(Emote.Dance, Emotes.At(Vector2.right));
            Assert.AreEqual(Emote.Bow, Emotes.At(Vector2.down));
            Assert.AreEqual(Emote.Facepalm, Emotes.At(new Vector2(-1f, 0f)));
        }

        [Test]
        public void AMouseOnANamePicksIt()
        {
            for (int i = 1; i <= Emotes.Count; i++)
            {
                var e = (Emote)i;
                Vector2 way = Emotes.Way(e), at = new Vector2(way.x * Emotes.Across, way.y * Emotes.Upright);
                Assert.AreEqual(e, Emotes.Under(at));
                Assert.AreEqual(e, Emotes.Under(at * 3f), "beyond it");
                Assert.AreEqual(e, Emotes.Under(at * 0.6f), "on the way to it");
                Assert.AreEqual(e, Emotes.Under(Emotes.Within(at * 3f)), "no further than the ring");
                // All over the name, up to its edges, but for the corners it shares with the next one.
                for (int x = -4; x <= 4; x++) for (int y = -2; y <= 2; y++)
                {
                    var spot = at + new Vector2(x * Emotes.Wide / 9f, y * Emotes.High / 5f);
                    int names = 0;
                    for (int j = 1; j <= Emotes.Count; j++)
                    {
                        Vector2 to = Emotes.Way((Emote)j);
                        if (Mathf.Abs(spot.x - to.x * Emotes.Across) <= Emotes.Wide / 2f && Mathf.Abs(spot.y - to.y * Emotes.Upright) <= Emotes.High / 2f) names++;
                    }
                    if (names == 1) Assert.AreEqual(e, Emotes.Under(spot));
                }
            }
            Assert.AreEqual(Emote.None, Emotes.Under(Vector2.zero));
            Assert.AreEqual(Emote.None, Emotes.Under(new Vector2(40f, -30f)));
            Assert.AreEqual(new Vector2(40f, -30f), Emotes.Within(new Vector2(40f, -30f)));
        }

        [Test]
        public void CrouchingIsLowerAndSlower()
        {
            var p = Room(out var g);
            var body = new Stance();
            float Head() { body.Take(g, 2f, 0f, new Vector3(g.At.x, 1f, g.At.y + 3f)); return body.At[(int)Limb.Head].y; }
            float tall = Head();
            g.Ducks = true;
            Run(p, g, 0.5f);
            Assert.AreEqual(1f, g.Low);
            Assert.Less(Head(), tall - 0.18f);
            Vector2 from = g.At;
            Run(p, g, 0.4f, Vector2.right);
            float crept = (g.At - from).magnitude;
            Assert.Greater(crept, 0.1f);
            g.Ducks = false;
            Run(p, g, 0.5f);
            Assert.AreEqual(0f, g.Low);
            Assert.AreEqual(Guest.Speed * Guest.DuckPace, crept / 0.4f, 0.25f);
        }

        [Test]
        public void SprintingIsAQuickerWalk()
        {
            float Far(bool sprints, bool ducks = false, Lens lens = Lens.None)
            {
                var p = Room(out var g);
                g.At = new Vector2(-2.1f, 0.9f); g.Lens = lens;
                g.Ducks = ducks; Run(p, g, 0.5f);
                g.Sprints = sprints;
                Run(p, g, 0.3f, Vector2.right); // up to speed
                Vector2 from = g.At;
                Run(p, g, 0.2f, Vector2.right);
                return (g.At - from).magnitude;
            }
            Assert.AreEqual(Guest.SprintPace, Far(true) / Far(false), 0.05f);
            Assert.AreEqual(Far(false, true), Far(true, true), 0.001f);
            Assert.AreEqual(Far(false, false, Lens.Eye), Far(true, false, Lens.Eye), 0.001f);
        }

        [Test]
        public void SprintingToASeatGetsThemThereSooner()
        {
            float Takes(bool sprints)
            {
                var p = Room(out var g);
                g.At = Floor.Mat; g.Sprints = sprints;
                g.Go(Use.Seat, 0);
                float t = 0f;
                for (; g.Now == Doing.Walking && t < 8f; t += Frame60) g.Step(Frame60, Vector2.zero, p);
                Assert.AreEqual(Doing.Sitting, g.Now);
                Assert.Less((g.At - Floor.Seats[0].From).magnitude, 0.1f);
                return t;
            }
            Assert.Less(Takes(true), Takes(false) * 0.85f);
        }

        [Test]
        public void NobodySitsDownOrFilmsCrouched()
        {
            var p = Room(out var g);
            g.Ducks = true; Run(p, g, 0.5f);
            g.Lens = Lens.Eye; Run(p, g, 0.5f);
            Assert.AreEqual(0f, g.Low);
            g.Lens = Lens.None; g.Ducks = true; Run(p, g, 0.5f);
            g.Go(Use.Seat, 0); Run(p, g, 0.5f);
            Assert.AreEqual(0f, g.Low);
            Assert.IsFalse(g.Ducks);
        }

        [Test]
        public void EmotesEndByThemselvesExceptTheDance()
        {
            for (int i = 1; i <= Emotes.Count; i++)
            {
                var e = (Emote)i;
                var p = Room(out var g);
                g.Show(e);
                Run(p, g, 1f);
                Assert.AreEqual(e, g.Emote);
                Assert.AreEqual(1f, g.Shown);
                Run(p, g, 5f);
                Assert.AreEqual(e == Emote.Dance ? e : Emote.None, g.Emote);
            }
        }

        [Test]
        public void WalkingOffOrAnotherOneEndsAnEmote()
        {
            var p = Room(out var g);
            g.Show(Emote.Dance); Run(p, g, 1f);
            g.Show(Emote.Clap); Run(p, g, 0.1f);
            Assert.AreEqual(Emote.Dance, g.Emote, "it fades first");
            Run(p, g, 0.5f);
            Assert.AreEqual(Emote.Clap, g.Emote);
            Run(p, g, Emotes.Fade + 0.1f, Vector2.right);
            Assert.AreEqual(Emote.None, g.Emote);
            g.Show(Emote.Dance); Run(p, g, 1f);
            g.Go(Use.Seat, 0); Run(p, g, Emotes.Fade + 0.1f);
            Assert.AreEqual(Emote.None, g.Emote);
            g.Show(Emote.Wave);
            Assert.AreEqual(Emote.None, g.Emote, "not on the way to a seat");
        }

        /// <summary>The furthest any part of an arm turns from one frame to the next, the bones that bend its sleeve too.</summary>
        static float Wildest(Stance body, int frames, System.Action<int> take)
        {
            const int first = (int)Rig.Bone.ShoulderL, last = (int)Rig.Bone.WristR;
            var at = new Vector3[Rig.Count]; var size = new Vector3[Rig.Count]; var turn = new Quaternion[Rig.Count]; var was = new Quaternion[Rig.Count];
            float most = 0f;
            for (int f = 0; f < frames; f++)
            {
                take(f);
                Rig.Solve(body, at, turn, size);
                for (int i = 0; i < Rig.Count; i++)
                {
                    bool arm = i >= (int)Limb.ArmL && i <= (int)Limb.HandR || i >= first && i <= last;
                    if (f > 0 && arm) most = Mathf.Max(most, Quaternion.Angle(turn[i], was[i]));
                    was[i] = turn[i];
                }
            }
            return most;
        }

        static Stance Shown() => new Stance { Flows = true, Steadies = true };

        [Test]
        public void ArmsGoUpAndDownSmoothly()
        {
            var ahead = new Vector3(0f, 1.05f, 2f);
            foreach (float mood in new[] { 2f, -2f }) // all at once, as at the end of a match
            {
                var p = Room(out var g); var body = Shown();
                g.Turn = 0f;
                Assert.Less(Wildest(body, 180, f => { if (f == 5) g.Mood = mood; g.Step(Frame60, Vector2.zero, p); body.Take(g, 2f + f * Frame60, 0f, ahead); }), 20f, "mood " + mood);
            }
            foreach (var (now, seconds) in new[] { (Doing.Greeting, Guest.GreetTime), (Doing.Dressing, 8f) }) // both of them wave
            {
                var g = new Guest { Turn = 0f }; var body = Shown();
                g.Set(now);
                Assert.Less(Wildest(body, (int)(seconds / Frame60), f => { g.Clock = f * Frame60; body.Take(g, 2f + g.Clock, 0f, ahead); }), 26f, now.ToString());
            }
            foreach (Taunt taunt in System.Enum.GetValues(typeof(Taunt)))
            {
                var body = Shown();
                Assert.Less(Wildest(body, 96, f => body.Take(0, FaceOff.Red + f * Frame60, taunt, ahead)), 26f, taunt.ToString());
            }
        }

        [Test]
        public void ElbowsAndWristsGoRoundInsteadOfFlipping()
        {
            // Falling over and over is the wildest that arms get.
            float Tumbles(bool steadies)
            {
                var body = new Stance { Steadies = steadies };
                return Wildest(body, 66, f => body.Take(new Faller { Now = Faller.Way.Tumble, T = f * Frame60, Since = f * Frame60, Whole = 1.1f, Eyes = new Vector3(0f, -2f, 1.5f) }));
            }
            Assert.Greater(Tumbles(false), 150f);
            Assert.Less(Tumbles(true), 90f);
        }

        [Test]
        public void APoseThatCountsForSomethingDoesNotDependOnTheOneBefore()
        {
            Stance once = new Stance(), often = new Stance();
            for (int f = 0; f < 60; f++) often.Take(new Faller { Now = Faller.Way.Tumble, T = f * Frame60, Since = f * Frame60, Whole = 1.1f });
            once.Take(new Faller { Now = Faller.Way.Tumble, T = 59 * Frame60, Since = 59 * Frame60, Whole = 1.1f });
            for (int l = 0; l < Frame.Limbs; l++) Assert.AreEqual(0f, (once.At[l] - often.At[l]).magnitude, 1e-5f);
        }

        /// <summary>From standing through an emote, crouching halfway through it, and back.</summary>
        [Test]
        public void NothingJumps([Range(1, Emotes.Count)] int i)
        {
            var p = Room(out var g);
            var body = new Stance { Flows = true, Steadies = true };
            var at = new Vector3[Frame.Limbs]; var turn = new Quaternion[Frame.Limbs];
            for (int f = 0; f < 330; f++)
            {
                if (f == 10) g.Show((Emote)i);
                g.Ducks = f > 60 && f < 110;
                g.Step(Frame60, f > 270 ? Vector2.right * 0.5f : Vector2.zero, p);
                body.Take(g, 2f + f * Frame60, 0f, new Vector3(g.At.x, 1f, g.At.y + 3f));
                for (int l = 0; l < Frame.Limbs; l++)
                {
                    if ((Limb)l == Limb.Pad) continue;
                    if (f > 0 && f <= 270)
                    {
                        Assert.Less((body.At[l] - at[l]).magnitude, 0.08f, $"{(Limb)l} jumps in frame {f} of {(Emote)i}");
                        Assert.Less(Quaternion.Angle(body.Turn[l], turn[l]), 16f, $"{(Limb)l} spins in frame {f} of {(Emote)i}");
                    }
                    at[l] = body.At[l]; turn[l] = body.Turn[l];
                }
            }
        }
    }
}
