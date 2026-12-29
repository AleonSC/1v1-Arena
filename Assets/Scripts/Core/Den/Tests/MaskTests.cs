using System;
using System.Collections.Generic;
using System.Linq;
using Den.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Den.Tests
{
    /// <summary>A mask is a head of its own, bigger than theirs. Whether anything goes through the real models: Art/Den/maskcheck.py.</summary>
    public class MaskTests
    {
        static readonly string[] models = Mask.All.Select(m => m.Model).ToArray();
        const float Frame30 = 1f / 30f, Frame60 = 1f / 60f;

        [Test]
        public void EveryMaskInTheWardrobeHasAShape()
        {
            var hats = Locker.All(Wear.Hat);
            CollectionAssert.AreEquivalent(models, hats.Where(h => h.Model != null && h.Model.StartsWith("Mask")).Select(h => h.Model));
            Assert.IsNull(Mask.Of(null)); Assert.IsNull(Mask.Of("Cap"));
            foreach (var h in hats) Assert.AreEqual(models.Contains(h.Model), Mask.Of(h.Model) != null, h.Name);
            // Outfits are saved and sent by number: these stay where they are, and what's new goes after them.
            Assert.AreEqual("Arrow", hats[19].Model); Assert.AreEqual("MaskBag", hats[20].Model); Assert.AreEqual("MaskBurger", hats[31].Model);
        }

        [Test]
        public void SomebodyNewHasOneMaskAndWinsTheOthers()
        {
            var had = new Record();
            var masks = Locker.All(Wear.Hat).Where(h => Mask.Of(h.Model) != null).ToList();
            CollectionAssert.AreEqual(new[] { "Paper Bag" }, masks.Where(had.Has).Select(h => h.Name));
            foreach (var m in masks)
            {
                if (m.Need == Need.Free) continue;
                var has = new Record();
                for (int i = 0; i < Math.Max(1, m.Count); i++) { Assert.IsFalse(has.Has(m), m.Name); has.Round(m.Game, true); }
                Assert.IsTrue(has.Has(m), m.Name);
            }
        }

        [Test]
        public void ShapesKnowInsideFromOutside()
        {
            foreach (var m in Mask.All)
            {
                Assert.Less(m.Off(Mask.Middle), -0.08f, m.Model);
                Assert.Greater(m.Side, 0.10f, m.Model); Assert.Greater(m.Ahead, 0.125f, m.Model); Assert.Less(m.Ahead, 0.31f, m.Model);
                Assert.GreaterOrEqual(m.Tip, m.Top - 0.002f, m.Model);
                for (int i = 0; i < 200; i++)
                {
                    float y = 1f - (2f * i + 1f) / 200f, r = Mathf.Sqrt(1f - y * y), a = i * 2.3999632f;
                    var way = new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
                    float far = m.Out(Mask.Middle, way);
                    Assert.Greater(far, 0.05f, $"{m.Model} {way}"); Assert.LessOrEqual(far, m.Far + 0.001f, $"{m.Model} {way}");
                    for (float d = far + 0.004f; d < 0.5f; d += 0.02f) Assert.Greater(m.Off(Mask.Middle + way * d), 0f, $"{m.Model} goes on at {d} in {way}");
                    // Whatever is in it finds a way out.
                    Vector3 p = Mask.Middle + way * (far * 0.9f);
                    for (int k = 0; k < 40 && m.Off(p) < 0f; k++) p += (p - m.Core(p)).normalized * (0.0005f - m.Off(p));
                    Assert.Greater(m.Off(p), -0.002f, $"{m.Model} keeps what's at {way}");
                }
            }
        }

        [Test]
        public void TheGiantsHeadsetGoesRoundAnyOfThem()
        {
            var half = new Vector3(0.175f, 0.128f, 0.171f); // Art/SmallTown/gear.py
            foreach (var m in Mask.All)
            {
                m.Strap(0.25f, half, out Vector3 larger, out float ahead);
                for (int a = 0; a < 360; a += 5)
                {
                    float c = Mathf.Cos(a * Mathf.Deg2Rad), s = Mathf.Sin(a * Mathf.Deg2Rad);
                    Assert.Greater(m.Off(new Vector3(c * half.x * larger.x, 0.25f + 0.012f * s, ahead + s * half.z * larger.z)), 0.008f, $"{m.Model}: the band, at {a}");
                    if (a <= 180) Assert.Greater(m.Off(new Vector3(c * half.x * larger.x, 0.25f + s * half.y * larger.y, ahead - 0.02f)), 0.008f, $"{m.Model}: over the top, at {a}");
                }
            }
        }

        // ---------------------------------------------------------------- hands

        /// <summary>Everything they do near their face, as it goes on: what it's called, how long it takes, and how to take it.</summary>
        static IEnumerable<(string name, float from, float to, Action<Stance, float> take)> Moments()
        {
            Vector3 Ahead(Guest g) { float a = g.Turn * Mathf.Deg2Rad; return new Vector3(g.At.x + 2f * Mathf.Sin(a), 1.05f, g.At.y + 2f * Mathf.Cos(a)); }
            void Take(Stance s, Guest g, float t) => s.Take(g, 2f + t, 0.6f, Ahead(g));
            for (int i = 1; i <= Emotes.Count; i++)
                foreach (int low in new[] { 0, 1 })
                {
                    var e = (Emote)i;
                    yield return ($"{e}{(low > 0 ? ", crouching" : "")}", 0f, Mathf.Min(Emotes.Long(e), 4f * Emotes.Beat) - Emotes.Fade, (s, t) => Take(s, new Guest { Now = Doing.Free, Low = low, Emote = e, Act = t, Shown = Mathf.Min(1f, t / Emotes.Fade) }, t));
                }
            foreach (var dish in Kitchen.Menu)
                yield return (dish.Name, 0f, Kitchen.MealTime(dish.Food), (s, t) => Take(s, new Guest { Now = Doing.Snacking, Snack = dish.Food, Clock = t, At = Floor.Snacks(dish.Food, t), Turn = t < Kitchen.EatsAt(dish.Food) + 0.2f ? Floor.CookTurn : Floor.EatTurn }, t));
            foreach (Taunt taunt in Enum.GetValues(typeof(Taunt))) yield return (taunt.ToString(), 0f, FaceOff.Total, (s, t) => s.Take(0, t, taunt, new Vector3(0f, 0f, 2f)));
            foreach (Entrance e in Enum.GetValues(typeof(Entrance)))
                if (e != Entrance.Classic) yield return (e.ToString(), 0f, Entrances.Long(e), (s, t) => s.Take(e, 1, t, new Vector3(0f, 0f, 2f)));
            yield return ("smelling garlic", 0f, 1f, (s, t) => { s.Stench = t; Take(s, new Guest { Now = Doing.Free }, t); });
            yield return ("cheering", 0f, 1f, (s, t) => Take(s, new Guest { Now = Doing.Free, Mood = 1f }, t));
            yield return ("filming up and down", 0f, 2f, (s, t) => Take(s, new Guest { At = Vector2.zero, Turn = 0f, Now = Doing.Free, Lens = Lens.Eye, Pitch = 45f * Mathf.Sin(t * 3f), Yaw = 25f * Mathf.Sin(t * 2f), Since = 9f }, t));
            yield return ("a selfie", 0f, 2f, (s, t) => Take(s, new Guest { At = Vector2.zero, Turn = 0f, Now = Doing.Free, Lens = Lens.Selfie, Pitch = 35f * Mathf.Sin(t * 3f), Yaw = 20f * Mathf.Sin(t * 2f), Since = 9f }, t));
            yield return ("hanging", 0f, 1f, (s, t) => s.Take(new Moves { Now = t < 0.3f ? Moves.Is.Air : Moves.Is.Hang, Speed = 2f, For = t, Clock = 1f + t, Threw = 9f, Shoved = 9f }));
        }

        // Of a right hand, from its wrist: a little less than there really is of it. See Stance.Mask.cs.
        static readonly (Vector3 at, float size)[] hand = { (Vector3.zero, 0.022f), (new Vector3(-0.003f, -0.045f, -0.014f), 0.017f), (new Vector3(-0.003f, -0.045f, 0.028f), 0.017f), (new Vector3(-0.010f, -0.082f, 0f), 0.017f) };

        /// <summary>How deep the hands and arms are in it, at worst.</summary>
        static float Deep(Stance s, Mask m)
        {
            Vector3 neck = s.At[(int)Limb.Head];
            Quaternion back = Quaternion.Inverse(s.Turn[(int)Limb.Head]);
            float worst = 0f;
            void Ball(Vector3 p, float size) => worst = Mathf.Max(worst, size - m.Off(back * (p - neck)));
            for (int side = 0; side < 2; side++)
            {
                int h = (int)Limb.HandL + side, f = (int)Limb.ForeL + side, a = (int)Limb.ArmL + side;
                foreach (var (at, size) in hand) Ball(s.At[h] + s.Turn[h] * new Vector3(side == 0 ? -at.x : at.x, at.y, at.z), size);
                for (int i = 0; i < 4; i++) Ball(Vector3.Lerp(s.At[f], s.At[h], i / 4f), 0.032f);
                Ball(Vector3.Lerp(s.At[a], s.At[f], 0.7f), 0.032f);
            }
            return worst;
        }

        [Test]
        public void NoHandGoesIntoAMask([ValueSource(nameof(models))] string model)
        {
            var m = Mask.Of(model);
            var s = new Stance { Mask = m };
            float bare = 0f;
            foreach (var (name, from, to, take) in Moments())
                for (float t = from; t < to; t += Frame30)
                {
                    s.Mask = m;
                    take(s, t);
                    Assert.Less(Deep(s, m), 0.012f, $"{name} at {t:0.00}s");
                    if (bare > 0.02f) continue;
                    s.Mask = null;
                    take(s, t);
                    bare = Mathf.Max(bare, Deep(s, m));
                }
            if (model != "MaskLuchador") Assert.Greater(bare, 0.012f, "there's nothing to it: they'd stay out by themselves");
        }

        [Test]
        public void AndNoneJumpsBecauseOfIt([ValueSource(nameof(models))] string model)
        {
            var m = Mask.Of(model);
            foreach (var (name, from, to, take) in Moments())
            {
                Stance with = new Stance { Mask = m }, without = new Stance();
                var last = new Vector3[8];
                for (float t = from; t < to; t += Frame60)
                {
                    take(with, t); take(without, t);
                    for (int i = 0; i < 4; i++)
                    {
                        int limb = (int)(i < 2 ? Limb.HandL : Limb.ForeL) + i % 2;
                        Vector3 a = with.At[limb], b = without.At[limb];
                        if (t > from) Assert.Less((a - last[i]).magnitude, (b - last[4 + i]).magnitude * 1.6f + (i < 2 ? 0.035f : 0.075f), $"{(Limb)limb}, {name} at {t:0.000}s");
                        last[i] = a; last[4 + i] = b;
                    }
                }
            }
        }

        [Test]
        public void AwayFromTheFaceItChangesNothing()
        {
            foreach (var m in Mask.All)
            {
                Stance with = new Stance { Mask = m }, without = new Stance();
                for (float t = 0f; t < 1f; t += 0.05f)
                {
                    foreach (var s in new[] { with, without }) s.Take(new Guest { Now = Doing.Walking, Pace = Guest.Speed, Steps = t }, t, 0.6f, new Vector3(0f, 1f, 2f));
                    Same(with, without, $"{m.Model}, walking");
                    foreach (var s in new[] { with, without }) s.Take(new Moves { Now = Moves.Is.Run, Speed = 4f, Rounds = t, Clock = t, Threw = 9f, Shoved = 9f });
                    Same(with, without, $"{m.Model}, running");
                }
                // And whoever looks out of it has their own hands where they always are.
                with.Own = without.Own = true;
                foreach (var (name, from, to, take) in Moments())
                    if (name != "hanging") // that's lower in any case
                        for (float t = from; t < to; t += 0.31f) { take(with, t); take(without, t); if (name.StartsWith("film") || name.Contains("selfie") || name.Contains("cheer")) Same(with, without, $"{m.Model}, {name}, their own"); }
            }

            void Same(Stance a, Stance b, string why)
            {
                for (int i = 0; i < Frame.Limbs; i++) Assert.Less((a.At[i] - b.At[i]).magnitude, 1e-4f, $"{why}: {(Limb)i}");
            }
        }

        [Test]
        public void AHandAtTheTableStaysOnItsDisc()
        {
            int seat = Array.FindIndex(Floor.Seats, x => x.Kind == Rest.Stool);
            var place = Floor.Seats[seat];
            foreach (var m in Mask.All)
            {
                var s = new Stance { Mask = m, Lift = 1f };
                for (float column = 0f; column < Four.Wide - 0.99f; column += 0.25f)
                {
                    Vector3 at = Vector3.Lerp(TableHand.Over((int)column), TableHand.Over((int)column + 1), Mathf.Repeat(column, 1f));
                    s.Disc = TableHand.Own(place.Style, at);
                    s.Take(new Guest { Seat = seat, Now = Doing.Seated, At = place.At, Turn = place.Turn }, 2f, 0.6f, at);
                    Vector3 wrist = s.At[(int)Limb.HandR];
                    Assert.Less(Mathf.Abs((wrist - s.Disc).magnitude - 0.088f), 0.032f, $"{m.Model} lets go of it over column {column}");
                    Assert.Less(s.ArmR, 1.45f, $"{m.Model} has a very long arm over column {column}");
                    Vector3 end = s.At[(int)Limb.ForeR] + s.Turn[(int)Limb.ForeR] * new Vector3(0f, -Frame.Fore * s.ArmR, 0f);
                    Assert.Less((end - wrist).magnitude, 0.004f, $"{m.Model}: the hand came off");
                }
            }
        }

        [Test]
        public void TheCameraIsInFrontOfIt()
        {
            foreach (var m in Mask.All)
                for (float pitch = -45f; pitch <= 45f; pitch += 15f)
                {
                    var s = new Stance { Mask = m };
                    s.Take(new Guest { At = Vector2.zero, Turn = 0f, Now = Doing.Free, Lens = Lens.Eye, Pitch = pitch, Since = 9f }, 2f, 0.6f, new Vector3(0f, 1.05f, 0f) + Gaze.To(0f, pitch) * 3f);
                    Vector3 p = Quaternion.Inverse(s.Turn[(int)Limb.Head]) * (s.Cam - s.At[(int)Limb.Head]);
                    Assert.Greater(m.Off(p), 0.035f, $"{m.Model}, {pitch} degrees");
                    Assert.Less((s.At[(int)Limb.HandR] - s.Cam).magnitude, 0.16f, $"{m.Model}, {pitch} degrees: and in their hands");
                    Assert.Less((s.At[(int)Limb.HandL] - s.Cam).magnitude, 0.16f, $"{m.Model}, {pitch} degrees: and in their hands");
                }
        }
    }
}
