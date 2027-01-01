using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Den.Sim;
using UnityEngine;

/// <summary>
/// Writes down where every limb of a player is, in poses out of the living room, the face-off and every game that uses the same bodies:
/// Art/Den/work/poses.json, what there is to wear in items.json, and what of it is for sale in shop.json. Art/Den/people.py makes pictures of them, and clips.py looks for
/// limbs that go through each other. A name like walk.3 is the fourth moment of the same thing. masks.json has the poses that are
/// different with a mask on: hands stay out of it. shapes.json: how far out Mask.cs has each of them, all round.
/// </summary>
static class Poses
{
    static readonly Dictionary<string, string> all = new Dictionary<string, string>();
    static Mask mask; // what they have on

    static string N(float v) => v.ToString("R", CultureInfo.InvariantCulture);
    static string List(params float[] v) => "[" + string.Join(",", v.Select(N)) + "]";
    static string Spot(Vector3 p, Quaternion q) => List(p.x, p.y, p.z, q.x, q.y, q.z, q.w);
    static string Yes(bool b) => b ? "true" : "false";

    /// <summary>What bends the skin: where each bone is, how it's turned and how long it is.</summary>
    static string Bones(Stance s)
    {
        Rig.Solve(s, at, turn, size);
        return string.Join(",", Enumerable.Range(0, Rig.Count).Select(i => List(at[i].x, at[i].y, at[i].z, turn[i].x, turn[i].y, turn[i].z, turn[i].w, size[i].x, size[i].y, size[i].z)));
    }
    static readonly Vector3[] at = new Vector3[Rig.Count], size = new Vector3[Rig.Count];
    static readonly Quaternion[] turn = new Quaternion[Rig.Count];

    /// <summary>ground: how high the floor is under them, where there is one.</summary>
    static void Put(string name, Stance s, float? ground = 0f) =>
        all[name] = "{\"limbs\":{" + string.Join(",", Enumerable.Range(0, Frame.Limbs).Select(i => "\"" + (Limb)i + "\":" + Spot(s.At[i], s.Turn[i]))) + "},\"bones\":[" + Bones(s) + "],\"long\":" + List(s.ArmL, s.ArmR) + ",\"slim\":" + N(s.Slim) + ",\"eyes\":" + N(s.Eyes)
            + ",\"mouth\":\"" + s.Mouth + "\",\"angry\":" + Yes(s.Angry) + ",\"pad\":" + Yes(s.PadShown) + ",\"at\":[0,0,0],\"ground\":" + (ground.HasValue ? N(ground.Value) : "null") + (s.Treat == Food.None ? "" : ",\"" + s.Treat + "\":" + Spot(s.TreatAt, s.TreatTurn)) + (s.Spoon ? ",\"Spoon\":" + Spot(s.SpoonAt, s.SpoonTurn) : "") + (s.CamShown ? ",\"Cam\":" + Spot(s.Cam, s.CamTurn) : "") + "}";

    /// <summary>A few moments of the same thing.</summary>
    static void Many(string name, int count, float from, float to, Action<Stance, float> take, float? ground = 0f)
    {
        for (int i = 0; i < count; i++)
        {
            var s = new Stance { Mask = mask };
            take(s, count == 1 ? from : Mathf.Lerp(from, to, i / (count - 1f)));
            Put(count == 1 ? name : name + "." + i, s, ground);
        }
    }

    /// <summary>A moment at the wormhole, for Art/Den/wormhole.py: how it is by then, where they stand, and what's in their hand or in their arms. Thirty to a second.</summary>
    static string Worm(float t)
    {
        var s = new Stance();
        var g = new Guest { Now = Doing.Wormhole, Clock = t, At = Floor.MailStand - new Vector2(0f, Wormhole.Back(t)), Turn = 0f };
        s.Take(g, 2f + t, 0f, t < Wormhole.LetGo ? Floor.MailSlot : Wormhole.Middle);
        Vector3 root = new Vector3(g.At.x, 0f, g.At.y), hand = s.At[(int)Limb.HandR], inner = Wormhole.Inner(t), outer = Wormhole.Outer(t);
        // DenShop.Carry.
        Quaternion held = s.Turn[(int)Limb.HandR];
        float clock = Mathf.Min(t, Guest.MailedAt - 0.03f), flat = Q.Ease(0.12f, 0.5f, clock), push = Q.Ease(0.55f, Guest.MailedAt, clock);
        Vector3 ahead = hand + new Vector3(0f, 0f, 0.075f + 0.05f * push);
        ahead.y = Mathf.Lerp(ahead.y, Floor.MailSlot.y, flat);
        Vector3 letter = root + Vector3.Lerp(hand + held * new Vector3(-0.014f, -0.10f, 0.02f), ahead, flat);
        Quaternion lies = Q.Mix(held * Quaternion.Euler(0f, 90f, 0f), Quaternion.LookRotation(Vector3.up, Vector3.right), flat);
        Put("wormhole", s);
        string pose = all["wormhole"];
        all.Remove("wormhole");
        return pose.Substring(0, pose.Length - 1) + ",\"t\":" + N(t) + ",\"stands\":" + List(g.At.x, g.At.y, 0f) + ",\"letter\":" + Spot(letter, lies) + ",\"box\":" + Spot(root + s.Box, s.BoxTurn) + ",\"boxed\":" + Yes(s.BoxShown)
            + ",\"worm\":" + List(Wormhole.Size(t), Wormhole.Power(t) + (t < Wormhole.Opens + 0.3f ? Wormhole.Leak(t) : 0f), Wormhole.Turned(t), Wormhole.Flown(t), Wormhole.Gives(t), Wormhole.Hot(t), Wormhole.Shake(t))
            + ",\"inner\":" + List(inner.x, inner.y, inner.z) + ",\"outer\":" + List(outer.x, outer.y, outer.z) + "}";
    }

    static Vector3 Ahead(Guest g) { float a = g.Turn * Mathf.Deg2Rad; return new Vector3(g.At.x + 2f * Mathf.Sin(a), 1.05f, g.At.y + 2f * Mathf.Cos(a)); }

    static void Room()
    {
        void Doing_(string name, int count, float from, float to, Action<Guest, float> set, bool laden = false, Vector3 aside = default, float? ground = 0f) => Many(name, count, from, to, (s, v) =>
        {
            var g = new Guest { At = Vector2.zero, Turn = 0f };
            set(g, v);
            s.Laden = laden;
            s.Take(g, 2f + v, 0.6f, Ahead(g) + aside);
        }, ground);
        Doing_("stand", 1, 0f, 0f, (g, v) => g.Now = Doing.Free);
        Doing_("aside", 1, 0f, 0f, (g, v) => g.Now = Doing.Free, aside: new Vector3(4f, -0.5f, -1.5f));
        Doing_("walk", 8, 0f, 1.02f * 7f / 8f, (g, v) => { g.Now = Doing.Walking; g.Pace = Guest.Speed; g.Steps = v; });
        Doing_("wave", 5, 0.1f, 1.5f, (g, v) => { g.Now = Doing.Greeting; g.Clock = v; });
        Doing_("dress", 1, 1f, 1f, (g, v) => { g.Now = Doing.Dressing; g.Clock = v; });
        Doing_("cheer", 2, 0f, 0.2f, (g, v) => { g.Now = Doing.Free; g.Mood = 1f; });
        Doing_("sulk", 1, 0f, 0f, (g, v) => { g.Now = Doing.Free; g.Mood = -1f; });
        // Crouching, and the emotes: standing, halfway into them, and crouched.
        Doing_("duck", 5, 0f, 1f, (g, v) => { g.Now = Doing.Free; g.Low = v; });
        Doing_("duck-walk", 8, 0f, 1.02f * 7f / 8f, (g, v) => { g.Now = Doing.Free; g.Low = 1f; g.Pace = Guest.Speed * Guest.DuckPace; g.Steps = v; });
        for (int i = 1; i <= Emotes.Count; i++)
        {
            var e = (Emote)i;
            float until = Mathf.Min(Emotes.Long(e), 4f * Emotes.Beat) - Emotes.Fade;
            foreach (int low in new[] { 0, 1 }) Doing_((low > 0 ? "low-" : "emote-") + e.ToString().ToLowerInvariant(), 12, 0.05f, until, (g, v) => { g.Now = Doing.Free; g.Low = low; g.Emote = e; g.Act = v; g.Shown = Mathf.Min(1f, v / Emotes.Fade); });
        }
        // With the instant camera: straight ahead, up and down, and as far round as their body lags behind.
        void Films(string name, Lens lens, float yaw, float pitch, float since = 9f) => Many(name, 1, 0f, 0f, (s, v) =>
        {
            var g = new Guest { At = Vector2.zero, Turn = 0f, Now = Doing.Free, Lens = lens, Yaw = yaw, Pitch = pitch, Since = since };
            s.Take(g, 2f, 0.6f, new Vector3(0f, 1.05f, 0f) + Gaze.To(yaw, lens == Lens.Selfie ? -pitch : pitch) * 3f);
        });
        Films("film", Lens.Eye, 0f, 0f); Films("film-up", Lens.Eye, 0f, -45f); Films("film-down", Lens.Eye, 0f, 45f); Films("film-round", Lens.Eye, 30f, 5f);
        Films("selfie", Lens.Selfie, 0f, 0f); Films("selfie-up", Lens.Selfie, 0f, 40f); Films("selfie-down", Lens.Selfie, 0f, -40f); Films("selfie-round", Lens.Selfie, -25f, 15f);
        // In the kitchen: out of the fridge, through the microwave, and eaten.
        foreach (var dish in Kitchen.Menu)
            Doing_("eat-" + dish.Name.ToLower().Replace(" & ", "-").Replace(' ', '-'), 16, 0.1f, Kitchen.MealTime(dish.Food), (g, v) =>
            {
                g.Now = Doing.Snacking; g.Snack = dish.Food; g.Clock = v;
                g.At = Floor.Snacks(dish.Food, v); g.Turn = v < Kitchen.EatsAt(dish.Food) + 0.2f ? Floor.CookTurn : Floor.EatTurn;
            });
        // And after that.
        foreach (var dish in Kitchen.Menu) Doing_("fed-" + dish.Food.ToString().ToLower(), 4, 0.8f, 2.6f, (g, v) => { g.Now = Doing.Free; g.Fed = dish.Food; });
        Many("smell", 2, 0.5f, 1f, (s, v) => { s.Stench = v; var g = new Guest { Now = Doing.Free }; s.Take(g, 2f, 0.6f, Ahead(g)); });
        // With the catalogue, at the mail slot, and with a parcel.
        Doing_("read", 5, 0.1f, Guest.LeanTime + 2.4f, (g, v) => { g.Now = Doing.Reading; g.Clock = v; });
        Doing_("shut", 4, 0.1f, Guest.CloseTime - 0.05f, (g, v) => { g.Now = Doing.Closing; g.Clock = v; });
        Doing_("mail", 5, 0.2f, Guest.MailTime - 0.2f, (g, v) => { g.Now = Doing.Mailing; g.At = Floor.MailStand; g.Clock = v; });
        Doing_("worm", 11, 0.2f, Wormhole.Walks, (g, v) => { g.Now = Doing.Wormhole; g.At = Floor.MailStand - new Vector2(0f, Wormhole.Back(v)); g.Clock = v; });
        Doing_("fetch", 6, 0.15f, Guest.LiftTime + 0.2f, (g, v) => { g.Now = Doing.Fetching; g.At = Floor.LiftStand; g.Clock = v; g.Pace = v > Guest.LiftTime ? 1.5f : 0f; g.Steps = v; });
        Doing_("unbox", 9, 0.1f, Guest.UnboxTime - 0.3f, (g, v) => { g.Now = Doing.Unboxing; g.Clock = v; });
        // At the arcade: the stick at rest and pushed all round.
        foreach (bool own in new[] { false, true })
            Many(own ? "own-arcade" : "arcade", 9, 0f, 8f, (s, v) =>
            {
                s.Own = own; s.Fires = v > 0f;
                s.Stick = v > 0f ? VectorSector.Way(v * Mathf.PI / 4f) : Vector2.zero;
                s.Take(new Guest { Now = Doing.Arcade, Clock = 1f, At = Floor.ArcadeStand, Turn = 90f }, 2f + v, 0.6f, Floor.ArcadeGlass);
            }, own ? null : (float?)0f);
        Stance stood = null;
        string Held(string pose, Stance s) => pose.Substring(0, pose.Length - 1) + ",\"cue\":" + Spot(s.HeldTip, Quaternion.LookRotation(s.HeldWay, Mathf.Abs(s.HeldWay.y) > 0.9f ? Vector3.forward : Vector3.up)) + "}";
        // At the pool table: next to the cue, on the way down, and over it, wherever the cue ball lies.
        Many("cue", 1, 0f, 0f, (s, v) => { s.Take(new Guest { Now = Doing.Pool }, 2f, 0.6f, new Vector3(0f, 0.8f, 1f)); stood = s; });
        all["cue"] = Held(all["cue"], stood);
        foreach (var (name, x, y, way) in new[] { ("break", 0.50f, 0.05f, 180f), ("middle", 0f, 0f, 10f), ("rail", 0.93f, 0.1f, 180f), ("corner", -0.93f, -0.43f, 40f), ("long", -0.6f, 0.3f, 160f), ("end", -0.9f, -0.4f, 180f), ("end2", -0.9f, 0.4f, 185f), ("end3", -0.8f, 0.02f, 180f), ("end4", 0.85f, 0f, 0f), ("side", 0.1f, -0.45f, 95f) })
            for (int i = 0; i < 4; i++) // the last one: drawn back
            {
                var p = new Party();
                var table = p.Pool;
                var g = p.Guests[0];
                g.Arrive(); g.Set(Doing.Pool); g.Cue = 0;
                table.Step(p, 0.01f, true);
                for (int n = 1; n < Pool.Balls; n++) table.Game.At[n].Gone = true;
                table.Game.At[0].X = x; table.Game.At[0].Y = y;
                table.Placing = false; table.Way = way * Mathf.Deg2Rad; table.Power = i == 3 ? 1f : 0f;
                g.At = new Vector2(Floor.PoolX, Floor.PoolZ - 1.3f);
                g.At = table.Stand(p, g, out float face); g.Turn = face;
                table.Cue(out var tip, out var along);
                var back = Quaternion.Inverse(Quaternion.Euler(0f, face, 0f));
                var s = new Stance { Mask = mask, Aims = Mathf.Min(1f, i / 2f + 0.01f), CueTip = back * (tip - new Vector3(g.At.x, 0f, g.At.y)), CueWay = back * along, CueBack = table.Power * PoolTable.Drawn };
                s.Take(g, 2f, 0.6f, table.Ball(0) + along * 0.5f);
                Put("pool-" + name + "." + i, s);
                string pose = Held(all["pool-" + name + "." + i], s);
                all["pool-" + name + "." + i] = pose.Substring(0, pose.Length - 1) + ",\"stands\":" + List(g.At.x, g.At.y, face) + ",\"ball\":" + List(table.Ball(0).x, table.Ball(0).z) + "}";
            }
        // At the end of that table with a mallet, on the way there and wherever it is on the ice.
        foreach (var (name, side, x, y, k) in new[] { ("near", 0, 0.95f, 0f, 1f), ("on", 0, 0.75f, 0.1f, 0.5f), ("home", 0, 0.75f, 0.1f, 1f), ("left", 0, 0.6f, 0.48f, 1f), ("right", 0, 0.6f, -0.48f, 1f), ("far", 0, 0.08f, 0f, 1f), ("over", 1, 0.3f, -0.3f, 1f), ("across", 1, 0.75f, 0.1f, 1f) })
        {
            var table = new HockeyTable(1);
            var g = new Guest { Cue = side };
            g.Set(Doing.Pool);
            table.Game.Hands[side].X = TableHockey.Out(side) * x; table.Game.Hands[side].Y = y;
            g.At = table.Stand(g, out g.Turn);
            Vector2 m = table.Mallet(side);
            var s = new Stance { Mask = mask, Cued = 0f, Plays = k, Mallet = Quaternion.Inverse(Quaternion.Euler(0f, g.Turn, 0f)) * (Pool.On(m.x, m.y) - new Vector3(g.At.x, 0f, g.At.y)) };
            s.Take(g, 2f, 0.6f, Pool.On(0f, 0f));
            Put("hockey-" + name, s);
            string pose = all["hockey-" + name];
            all["hockey-" + name] = pose.Substring(0, pose.Length - 1) + ",\"stands\":" + List(g.At.x, g.At.y, g.Turn) + ",\"mallets\":[" + List(Pool.On(m.x, m.y).x, Pool.On(m.x, m.y).z) + "]}";
        }
        // Beside that table with their hands on two of the rods, wherever the ball is and however far those are pushed.
        foreach (var (name, side, x, by, k) in new[] { ("on", 0, 0f, 0f, 0.5f), ("middle", 0, 0f, 0f, 1f), ("own", 0, -0.7f, 0.4f, 1f), ("front", 0, 0.6f, -0.3f, 1f), ("pushed", 0, 0f, 1f, 1f), ("pulled", 0, 0f, -1f, 1f), ("across", 1, 0f, 0.3f, 1f), ("over", 1, -0.6f, 0f, 1f) })
        {
            var table = new FoosballTable(1);
            var g = new Guest { Cue = side };
            g.Set(Doing.Pool);
            table.Game.At.X = x;
            for (int r = 0; r < TableFoosball.Rods; r++) table.Game.Teams[side].Rods[r].Slide = by * TableFoosball.Slides[r];
            g.At = table.Stand(g, out g.Turn);
            int first = table.Grip(side);
            Vector3 Own(Vector3 p) => Quaternion.Inverse(Quaternion.Euler(0f, g.Turn, 0f)) * (p - new Vector3(g.At.x, 0f, g.At.y));
            var s = new Stance { Mask = mask, Cued = 0f, Rods = k, RodL = Own(table.Handle(side, first)), RodR = Own(table.Handle(side, first + 1)) };
            s.Take(g, 2f, 0.6f, Pool.On(x, 0f));
            Put("foosball-" + name, s);
            string pose = all["foosball-" + name];
            all["foosball-" + name] = pose.Substring(0, pose.Length - 1) + ",\"stands\":" + List(g.At.x, g.At.y, g.Turn) + ",\"rods\":" + List(side, by, x) + "}";
        }
        var seen = new HashSet<(Rest, int)>();
        for (int i = 0; i < Floor.Seats.Length; i++)
        {
            var seat = Floor.Seats[i];
            if (!seen.Add((seat.Kind, seat.Style))) continue;
            int n = i;
            string name = seat.Kind.ToString().ToLowerInvariant() + (seat.Kind == Rest.Floor ? seat.Style.ToString() : "");
            void Sit(Guest g) => g.Seat = n;
            Doing_("sit-" + name, 6, 0.1f, Guest.SitTime, (g, v) => { Sit(g); g.Now = Doing.Sitting; g.Clock = v; }, ground: null);
            Doing_("idle-" + name, 1, 0f, 0f, (g, v) => { Sit(g); g.Now = Doing.Seated; }, ground: null);
            if (seat.Kind == Rest.Stool) // no television there
            {
                foreach (int mood in new[] { 1, -1 }) Doing_((mood > 0 ? "won-" : "lost-") + name, 1, 0f, 0f, (g, v) => { Sit(g); g.Now = Doing.Seated; g.Mood = mood; }, ground: null);
                foreach (var (kind, board, spots) in new (Toy, TableGame, int[])[]
                {
                    (Toy.Four, new Four(), new[] { 0, 3, 6 }), (Toy.Flip, new Flip(), new[] { 0, 7, 27, 56, 63 }), (Toy.Pairs, new Pairs(), new[] { 0, 9, Pairs.Cards - 1 }),
                    (Toy.Blackjack, new Blackjack(), new[] { 0 }), (Toy.War, new War(), new[] { 0 }), (Toy.Fish, new Fish(), new[] { 0 }), (Toy.Eights, new Eights(), new[] { Eights.Draw }),
                    (Toy.Tower, new Tower(), new[] { Tower.Point(2, 0f), Tower.Point(21, 0f), Tower.Point(41, 0f) }),
                })
                    foreach (int spot in spots)
                        foreach (bool own in new[] { false, true }) // own: as their own camera has it
                        {
                            board.Clear(0, 1);
                            Vector3 at = TableHand.Target(board, kind, seat.Style, spot);
                            var s = new Stance { Mask = mask, Lift = 1f, Low = kind != Toy.Four && kind != Toy.Tower, Own = own, Disc = TableHand.Own(seat.Style, at) };
                            s.Take(new Guest { Seat = n, Now = Doing.Seated, At = seat.At, Turn = seat.Turn }, 2f, 0.6f, at);
                            Put((own ? "own-" : "table-") + kind.ToString().ToLowerInvariant() + spot, s, null);
                        }
                continue;
            }
            Doing_("unpack-" + name, 15, 0f, Guest.UnpackTime, (g, v) => { Sit(g); g.Now = Doing.Unpacking; g.Clock = v; }, ground: null);
            Doing_("pack-" + name, 6, 0f, Guest.PackTime, (g, v) => { Sit(g); g.Now = Doing.Packing; g.Clock = v; }, ground: null);
            Doing_("play-" + name, 3, 0f, 0.5f, (g, v) => { Sit(g); g.Now = Doing.Linked; }, ground: null);
            if (seat.Kind == Rest.Beanbag) Doing_("play-" + name + "-laden", 1, 0f, 0f, (g, v) => { Sit(g); g.Now = Doing.Linked; }, true, ground: null);
            Doing_("won-" + name, 1, 0f, 0f, (g, v) => { Sit(g); g.Now = Doing.Linked; g.Mood = 1f; }, ground: null);
            Doing_("lost-" + name, 1, 0f, 0f, (g, v) => { Sit(g); g.Now = Doing.Linked; g.Mood = -1f; }, ground: null);
        }
    }

    static void Before()
    {
        foreach (Taunt taunt in Enum.GetValues(typeof(Taunt)))
            Many(taunt.ToString().ToLowerInvariant(), 5, FaceOff.Red + 0.25f, FaceOff.Red + 1.4f, (s, t) => s.Take(0, t, taunt, new Vector3(0f, 0f, 2f)));
        foreach (Entrance e in Enum.GetValues(typeof(Entrance)))
        {
            if (e == Entrance.Classic) continue;
            for (int side = 0; side < 2; side++)
            {
                int on = side;
                Many("comes-" + e.ToString().ToLowerInvariant() + side, 24, 0f, Entrances.Long(e), (s, t) => s.Take(e, on, t, new Vector3(0f, 0f, 2f)), null);
            }
        }
        Many("stomp", 4, FaceOff.March, FaceOff.March + 0.6f, (s, t) => s.Take(0, t, Taunt.Boxer, Vector3.forward));
        Many("glare", 1, 5f, 5f, (s, t) => s.Take(0, t, Taunt.Boxer, Vector3.forward));
        Many("glare-blue", 1, 5f, 5f, (s, t) => s.Take(1, t, Taunt.Boxer, Vector3.forward));
    }

    static void Games()
    {
        Many("fold", 2, 0f, 0.4f, (s, t) => s.Take(t, new Balcony { Folds = 1f, Busy = 1f, Gone = -1f }));
        Many("draw", 3, 0f, 1f, (s, t) => s.Take(1f, new Balcony { Aims = 1f, Back = t, Gone = -1f, Pitch = 10f }));
        Many("let-go", 4, 0.03f, 1.2f, (s, t) => s.Take(1f, new Balcony { Aims = 1f, Back = 1f, Gone = t, Pitch = 10f }));

        Many("run", 8, 0f, 7f / 8f, (s, t) => s.Take(new Moves { Now = Moves.Is.Run, Speed = 5.5f, Rounds = t, Clock = 1f, Threw = 9f, Shoved = 9f }));
        Many("carry", 2, 0f, 0.5f, (s, t) => s.Take(new Moves { Now = Moves.Is.Run, Speed = 5.5f, Rounds = t, Clock = 1f, Threw = 9f, Shoved = 9f, Carries = true }));
        Many("rise", 1, 4f, 4f, (s, t) => s.Take(new Moves { Now = Moves.Is.Air, Speed = 4f, Rise = t, Clock = 1f, Threw = 9f, Shoved = 9f }), null);
        Many("fall", 2, 1f, 1.2f, (s, t) => s.Take(new Moves { Now = Moves.Is.Air, Speed = 4f, Rise = -4f, Clock = t, Threw = 9f, Shoved = 9f }), null);
        Many("climb", 3, 0.02f, 0.3f, (s, t) => s.Take(new Moves { Now = Moves.Is.Climb, For = t, Clock = 1f, Threw = 9f, Shoved = 9f }), null);
        Many("hang", 2, 1f, 1.3f, (s, t) => s.Take(new Moves { Now = Moves.Is.Hang, For = 1f, Clock = t, Threw = 9f, Shoved = 9f }), null);
        Many("surf", 1, 1f, 1f, (s, t) => s.Take(new Moves { Now = Moves.Is.Surf, For = 1f, Clock = t, Threw = 9f, Shoved = 9f }), null);
        Many("burn", 3, 1f, 1.1f, (s, t) => s.Take(new Moves { Now = Moves.Is.Burn, For = t, Clock = t, Threw = 9f, Shoved = 9f }), null);
        Many("shove", 2, 0.07f, 0.16f, (s, t) => s.Take(new Moves { Now = Moves.Is.Run, Speed = 3f, Clock = 1f, Threw = 9f, Shoved = t }));
        Many("throw", 3, 0f, 0.2f, (s, t) => s.Take(new Moves { Now = Moves.Is.Run, Speed = 3f, Clock = 1f, Threw = t, Shoved = 9f }));
        Many("stunned", 1, 1f, 1f, (s, t) => s.Take(new Moves { Now = Moves.Is.Run, Clock = 1f, Threw = 9f, Shoved = 9f, Stunned = 1f }));

        Many("push", 6, 0f, 5f / 6f, (s, t) => s.Take(new Errand { Speed = 2.5f, Step = t }, 1f));
        Many("ride", 1, 1f, 1f, (s, t) => s.Take(new Errand { Speed = 4f, Ride = 1f }, t), null);
        Many("ride-turn", 2, -1f, 1f, (s, t) => s.Take(new Errand { Speed = 4f, Ride = 1f, Turn = t }, 1f), null);
        Many("grab", 3, -0.4f, 0.4f, (s, t) => s.Take(new Errand { Grab = 1f, Goal = new Vector3(t, 1.1f, 0.4f) }, 1f));
        Many("silly", 2, 1f, 1.2f, (s, t) => s.Take(new Errand { Silly = 1f }, t));

        Vector3 button = new Vector3(0f, 0.64f, 0.34f), out_ = new Vector3(0f, 1f, 4f);
        void Quiz(string name, Quizzer q) => Many("quiz-" + name, 1, 0.7f, 0.7f, (s, t) => { q.T = t; q.Button = button; q.Eyes = out_; s.Take(q); });
        Quiz("ready", new Quizzer { Hover = 1f }); Quiz("press", new Quizzer { Press = 1f }); Quiz("think", new Quizzer { Think = 1f });
        Quiz("point", new Quizzer { Point = 1f, Side = 1f }); Quiz("point2", new Quizzer { Point = 1f, Side = -1f }); Quiz("cheer", new Quizzer { Cheer = 1f }); Quiz("panic", new Quizzer { Panic = 1f }); Quiz("sulk", new Quizzer { Sulk = 1f });

        Vector3 down = new Vector3(0f, -2f, 1.5f);
        void Fall(string name, Faller f) => Many("fly-" + name, 1, 0.9f, 0.9f, (s, t) => { f.T = t; s.Take(f); }, null);
        Fall("spread", new Faller { Eyes = down }); Fall("dive", new Faller { Dive = 1f, Eyes = down }); Fall("lunge", new Faller { Now = Faller.Way.Lunge, Since = 0.2f, Whole = 0.5f, Eyes = Vector3.forward });
        Fall("reach", new Faller { Reach = 1f, Eyes = Vector3.forward }); Fall("roll", new Faller { Now = Faller.Way.Roll, Since = 0.27f, Whole = 0.55f, Lean = Vector2.right, Eyes = down });
        Fall("tumble", new Faller { Now = Faller.Way.Tumble, Since = 0.2f, Whole = 1.1f, Eyes = down }); Fall("tug", new Faller { Now = Faller.Way.Tug, Eyes = Vector3.forward }); Fall("tug2", new Faller { Now = Faller.Way.Tug, Pull = 1f, Eyes = Vector3.forward });
        Fall("hang", new Faller { Now = Faller.Way.Hang, Since = 0.5f, Eyes = down }); Fall("wave", new Faller { Now = Faller.Way.Hang, Since = 3f, Eyes = down }); Fall("stuck", new Faller { Now = Faller.Way.Stuck, Eyes = down }); Fall("ramp", new Faller { Now = Faller.Way.Stand, Eyes = Vector3.forward });

        Many("loom", 2, 0f, 1f, (s, t) => s.Loom(1f, t, 0f, new Vector3(0f, -1f, 1f), true, false));
        Many("toasted", 1, 0.5f, 0.5f, (s, t) => s.Toasted(t));
        Many("crawl", 4, 0f, 0.62f * 0.75f, (s, t) => s.Scurry(1f, t, 1f, 1f, 0f, 0f, 0f, false, Vector3.forward));
        Many("flat", 1, 0f, 0f, (s, t) => s.Scurry(1f, 0f, 0f, 0f, 1f, 0f, 0f, false, Vector3.forward));
        Many("leap", 1, 0f, 0f, (s, t) => s.Scurry(1f, 0f, 0f, 0f, 0f, 1f, 0f, false, Vector3.forward), null);
        Many("dig", 1, 1f, 1f, (s, t) => s.Scurry(1f, 0f, 0f, 0f, 0f, 0f, 1f, false, Vector3.forward));

        void Swap(string name, Bridge.Sim.Stage stage, float until, bool red = true, bool blue = true, bool talks = false)
        {
            var deal = new Bridge.Sim.Deal(4);
            while (deal.Stage == Bridge.Sim.Stage.Walk && stage != Bridge.Sim.Stage.Walk) deal.Step(1f / 60f);
            if (stage != Bridge.Sim.Stage.Walk) { deal.Do(0, red ? Bridge.Sim.Press.Full : Bridge.Sim.Press.Empty); deal.Do(1, blue ? Bridge.Sim.Press.Full : Bridge.Sim.Press.Empty); }
            if (talks) { deal.Do(0, Bridge.Sim.Press.Promise); deal.Do(1, Bridge.Sim.Press.Doubt); }
            while (deal.Stage != stage || deal.Since < until) deal.Step(1f / 60f);
            for (int who = 0; who < 2; who++) { var s = new Stance { Mask = mask }; s.Take(Bridge.Sim.Scene.Act(deal, who, deal.Since + 5f, 1f, 0f)); Put("swap-" + name + (who == 0 ? "" : "2"), s); }
        }
        Swap("walk", Bridge.Sim.Stage.Walk, 1.5f); Swap("talk", Bridge.Sim.Stage.Talk, 0.6f, talks: true); Swap("trade", Bridge.Sim.Stage.Swap, Bridge.Sim.Rules.MeetAt + 0.35f); Swap("leave", Bridge.Sim.Stage.Swap, Bridge.Sim.Rules.LeaveAt + 0.45f); Swap("wait", Bridge.Sim.Stage.Swap, Bridge.Sim.Rules.OpenAt - 0.2f);
        Swap("trust", Bridge.Sim.Stage.Swap, Bridge.Sim.Rules.OpenAt + 1.8f); Swap("sold", Bridge.Sim.Stage.Swap, Bridge.Sim.Rules.OpenAt + 1.3f, true, false); Swap("sulk", Bridge.Sim.Stage.Swap, Bridge.Sim.Rules.OpenAt + 2.9f, true, false); Swap("none", Bridge.Sim.Stage.Swap, Bridge.Sim.Rules.OpenAt + 2.5f, false, false);

        void Cube(string name, float after, Vector2 left, Vector2 right, float lefty)
        {
            var table = new Cubes.Sim.Table(5);
            for (float t = 0f; t < after; t += 1f / 60f) table.Step(1f / 60f);
            Vector3 cube = Cubes.Sim.Body.Cube(table, 0, 3.3f, Cubes.Sim.Puzzle.Held(table.Sides[0].Hand.View), 9f, out _);
            var tip = new Vector3(right.x, Cubes.Sim.Rules.High + 0.05f, right.y);
            var s = new Stance { Mask = mask };
            s.Take(Cubes.Sim.Body.Do(table, 0, 3.3f, cube, tip, new Vector3(0f, 1.12f, 2f * Cubes.Sim.Rules.Middle - 0.1f), 9f, lefty));
            Put("cube-" + name, s);
        }
        Cube("start", 0f, default, new Vector2(0.1f, 0.27f), 0f); Cube("pick", 2.4f, default, new Vector2(0.1f, 0.27f), 0f); Cube("far", 2.4f, default, new Vector2(0.38f, 0.5f), 0f); Cube("left", 2.4f, default, new Vector2(-0.33f, 0.4f), 1f);
    }

    static string Items()
    {
        string One(Item i) => "{\"name\":\"" + i.Name + "\",\"model\":" + (i.Model == null ? "null" : "\"" + i.Model + "\"") + ",\"paint\":\"" + i.Paint.ToString("X6") + "\",\"trim\":\"" + i.Trim.ToString("X6")
            + "\",\"cloth\":" + (i.Cloth == null ? "null" : "\"" + i.Cloth + "\"") + ",\"print\":" + i.Print + ",\"bright\":" + Yes(i.Bright) + "}";
        return "{" + string.Join(",\n", Enum.GetValues(typeof(Wear)).Cast<Wear>().Select(w => "\"" + w + "\":[" + string.Join(",\n  ", Locker.All(w).Select(One)) + "]")) + "}";
    }

    /// <summary>What there is to wear in the catalogue, in its order: what kind, which one, its name and what it costs.</summary>
    static string ForSale(int place)
    {
        Catalogue.Find(Catalogue.Name(place), out Wear kind, out int number);
        return "[\"" + kind + "\"," + number + ",\"" + Catalogue.Name(place) + "\"," + Locker.All(kind)[number].Price + "]";
    }

    /// <summary>All round, evenly.</summary>
    static IEnumerable<Vector3> Ways(int n)
    {
        for (int i = 0; i < n; i++)
        {
            float y = 1f - (2f * i + 1f) / n, r = Mathf.Sqrt(1f - y * y), a = i * 2.3999632f;
            yield return new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
        }
    }

    /// <summary>layout: also what the Blender scripts read, as Unity's menu writes it.</summary>
    static void Main(string[] args)
    {
        Room(); Before(); Games();
        var plain = new Dictionary<string, string>(all);
        var masks = new List<string>();
        foreach (var m in Mask.All)
        {
            mask = m;
            Room(); Before(); Games();
            masks.Add("\"" + m.Model + "\":{" + string.Join(",\n", all.Where(s => s.Value != plain[s.Key]).Select(s => "\"" + s.Key + "\":" + s.Value)) + "}");
        }
        all.Clear();
        foreach (var s in plain) all[s.Key] = s.Value;
        string work = Path.Combine(Folder(), "..", "..", "Art", "Den", "work");
        Directory.CreateDirectory(work);
        File.WriteAllText(Path.Combine(work, "poses.json"), "{" + string.Join(",\n", all.Select(s => "\"" + s.Key + "\":" + s.Value)) + "}");
        File.WriteAllText(Path.Combine(work, "masks.json"), "{" + string.Join(",\n", masks) + "}");
        File.WriteAllText(Path.Combine(work, "shapes.json"), "{" + string.Join(",\n", Mask.All.Select(m => "\"" + m.Model + "\":[" + string.Join(",", Ways(800).Select(w => List(w.x, w.y, w.z, m.Out(Mask.Middle, w)))) + "]")) + "}");
        File.WriteAllText(Path.Combine(work, "items.json"), Items());
        File.WriteAllText(Path.Combine(work, "worm.json"), "[" + string.Join(",\n", Enumerable.Range(0, Mathf.RoundToInt((Wormhole.Walks + 0.5f) * 30f)).Select(i => Worm(i / 30f))) + "]");
        File.WriteAllText(Path.Combine(work, "shop.json"), "[" + string.Join(",\n", Enumerable.Range(0, Catalogue.Count).Where(i => Catalogue.Find(Catalogue.Name(i), out _, out _)).Select(ForSale)) + "]");
        File.WriteAllText(Path.Combine(work, "rest.json"), "[" + string.Join(",", Enumerable.Range(0, Rig.Count).Select(i => Spot(Rig.RestAt[i], Rig.RestTurn[i]))) + "]");
        if (args.Contains("layout")) File.WriteAllText(Path.Combine(work, "..", "layout.json"), Floor.Json()); // what Unity's menu does
        if (args.Contains("layout")) File.WriteAllText(Path.Combine(work, "..", "tracks.json"), Course.Json());
        Console.WriteLine(string.Join(" ", all.Keys));
    }

    static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here);
}
