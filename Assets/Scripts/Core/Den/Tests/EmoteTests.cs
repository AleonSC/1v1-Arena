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
            g.At = new Vector2(0f, 0.4f); g.Set(Doing.Free);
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
                g.At = new Vector2(-0.6f, 0.4f); g.Lens = lens;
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

        /// <summary>From standing through an emote, crouching halfway through it, and back.</summary>
        [Test]
        public void NothingJumps([Range(1, Emotes.Count)] int i)
        {
            var p = Room(out var g);
            var body = new Stance { Flows = true };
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
                        Assert.Less(Quaternion.Angle(body.Turn[l], turn[l]), 32f, $"{(Limb)l} spins in frame {f} of {(Emote)i}");
                    }
                    at[l] = body.At[l]; turn[l] = body.Turn[l];
                }
            }
        }
    }
}
