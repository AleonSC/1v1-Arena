using System.Collections.Generic;
using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// The living room as you see it: the models, the light, the camera, and everyone in it. It does what it's told and
    /// decides nothing: see GameManager.Den.cs for that.
    /// </summary>
    public sealed class DenRoom
    {
        public enum Shot { Room, Tv, Wardrobe, Table, Shelf, Arcade, Pool, Fridge, Parcel, Door, Arrange, Track, Wormhole }

        /// <summary>Something else is all there is to see: the face-off's stage, which stands right where the room is. Then the room, with everything in it, has to be out of the way.</summary>
        public bool Covered { set { if (covered != value) { covered = value; root.SetActive(here && !covered); } } }
        bool here = true, covered;
        /// <summary>What the room's own picture shows: one of the rooms, or all of it from further away.</summary>
        enum View { Room, Nook, Kitchen, Garage, Hall, Bedroom, Yard, Tree, Attic, Cellar, Stairs, Both }

        readonly GameObject root, house; // the house is everything indoors but the people
        readonly DenModel room;
        readonly Transform door, closet;
        readonly List<Renderer> behind = new List<Renderer>(), bedroom = new List<Renderer>(), carpets = new List<Renderer>(); // the wall that the camera looks through and the hallway behind it, the bedroom, and what you walk on in both
        readonly Material[] tvs = new Material[2]; // the big one's glass and the small one's
        readonly DenModel[] cups = new DenModel[Locker.Cups.Length];
        readonly bool[] stands = new bool[Locker.Cups.Length];
        readonly DenCable[] cables = new DenCable[Party.Most];
        readonly Vector3[] plugs = new Vector3[Party.Most], outs = new Vector3[Party.Most]; // where each one is plugged in
        readonly Vector4[] balls = new Vector4[DenLook.Balls];
        readonly Camera cam;
        public readonly DenKid[] Kids = new DenKid[Party.Most];
        /// <summary>The games in the nook.</summary>
        public readonly DenGames Games;
        /// <summary>The fridge, the microwave, and what comes out of them.</summary>
        public readonly DenKitchen Kitchen;
        readonly DenTreats treats;
        /// <summary>The cabinet that they can buy for the bedroom.</summary>
        public readonly DenArcade Arcade;
        /// <summary>The catalogue, the shoebox, and what's in the mail.</summary>
        public readonly DenShop Shop;
        /// <summary>The instant camera, the album, and the favourites on the fridge.</summary>
        public readonly DenPolaroid Polaroid;
        /// <summary>The bedroom, and what's in it.</summary>
        public readonly DenNest Nest;
        /// <summary>The backyard, and the sliding door to it.</summary>
        public readonly DenYard Yard;
        /// <summary>The garage, and the table in it: pool, or air hockey.</summary>
        public readonly DenGarage Garage;
        /// <summary>The basement under it, the stairs down there, and what's kept in it.</summary>
        public readonly DenBasement Basement;
        /// <summary>What that is, a bit for each piece: see Storeroom.Of.</summary>
        public ulong Stock;
        /// <summary>The attic over it, the hatch to that, and the trophies.</summary>
        public readonly DenAttic Attic;
        /// <summary>The neighbourhood, and who goes by.</summary>
        readonly DenStreet street;
        /// <summary>For the pool table's shot: whether that's from above, and how far up it is behind the cue otherwise.</summary>
        public bool PoolAbove;
        public float PoolTilt = 0.32f;
        /// <summary>Everything in the other rooms that the dev mode can move.</summary>
        public readonly DenDecor Decor;
        /// <summary>In the dev mode the camera goes wherever it's flown to, and looks that way: degrees to the right, and down. Null the rest of the time.</summary>
        public (Vector3 at, float yaw, float pitch)? Flown;
        /// <summary>The track that they race on, for that shot.</summary>
        public Put Track;
        readonly List<Vector3> shown = new List<Vector3>(); // what mustn't be behind the furniture
        readonly DenOutline outline;
        readonly DenWormhole wormhole;
        /// <summary>Behind the bathroom's door.</summary>
        public readonly DenEgg Egg;
        readonly Camera shutter; // it only looks when somebody takes a picture
        /// <summary>The guest who is played at this machine.</summary>
        public int Me;

        Vector3 at, look, atSpeed, lookSpeed;
        readonly float[] lamps = { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f };
        readonly Transform fan;
        float fanTurn, fanPace; // in degrees, and in degrees a second
        float fov = 40f;
        readonly float[] menu = new float[2], noise = new float[2];
        bool placed, stepped; // stepped: back from the wormhole, for that shot
        int facing; // the TV that the camera is in front of, for that shot

        /// <summary>How far the room has been turned, in degrees: 0 is the picture from where the wall is missing. And how much higher the camera is than there.</summary>
        public float Yaw { get; private set; }
        float rise, turning;
        View view;
        View side;                                           // the camera is where you see that room from
        View saw;                                            // what the picture was of a frame ago
        bool beside = true;                                  // it went into the kitchen without a cut
        readonly View[] where = new View[Party.Most];        // which room they're in
        float ajar;                                          // how far the closet is open, 0 to 1
        readonly float[] ahead = new float[Party.Most];      // which way is up for whoever walks

        /// <summary>The room's picture is of the nook.</summary>
        public bool AtNook => view == View.Nook;
        /// <summary>It's of the hallway, or of the bedroom.</summary>
        public bool AtHall => view == View.Hall;
        public bool AtBedroom => view == View.Bedroom;
        /// <summary>It's of the yard.</summary>
        public bool AtYard => view == View.Yard;
        /// <summary>Up in the treehouse, or on its stairs.</summary>
        public bool AtTree => view == View.Tree;
        /// <summary>It's of the garage, or of the kitchen.</summary>
        public bool AtGarage => view == View.Garage;
        public bool AtKitchen => view == View.Kitchen;
        /// <summary>It's of the basement, or of the stairs down there.</summary>
        public bool AtCellar => view == View.Cellar;
        public bool AtStairs => view == View.Stairs;
        /// <summary>It's of the attic.</summary>
        public bool AtAttic => view == View.Attic;

        /// <summary>Turns the room for whoever looks at it, and with it all the others: a way on the screen is the same one in all of them. x, y: see Controls.LocalSwing.</summary>
        public void Swing(Vector2 by)
        {
            if (by == Vector2.zero) return;
            Yaw = Mathf.Repeat(Yaw + by.x + 180f, 360f) - 180f;
            rise = Mathf.Clamp(rise + by.y * 0.022f, -1.1f, 0.75f);
            turning = 0.5f;
        }

        /// <summary>Back to how the room is seen before anybody turns it, with a cut: all the way round everybody would get dizzy.</summary>
        public void Straighten()
        {
            if (Yaw == 0f && rise == 0f) return;
            Yaw = rise = turning = 0f;
            if (!Own) placed = false; // through their own eyes nobody has seen it turned
        }

        /// <summary>A way on the screen, up being away from the camera, as a way on the floor.</summary>
        static Vector2 Turned(Vector2 v, float yaw)
        {
            float a = yaw * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return new Vector2(v.x * c + v.y * s, v.y * c - v.x * s);
        }

        // Through their own eyes. Whoever sees the room like that turns their gaze, not the room.
        readonly Gaze[] gazes = new Gaze[Party.Most];
        readonly Vector2[] turns = new Vector2[Party.Most]; // what their player has done to it since the last frame
        readonly float[] closer = new float[Party.Most];    // how far their eyes have come from where they are to where the arcade is seen best, 0 to 1
        float into = 1f, fromFov;                           // how far the camera has got from where it was into their head, 0 to 1
        Vector3 fromAt;
        Quaternion fromTurn;

        /// <summary>The guest through whose own eyes the room is seen, or -1: it's seen from outside.</summary>
        public int Seer { get; private set; } = -1;
        public bool Own => Seer >= 0;
        /// <summary>Which way a guest looks who sees through their own eyes, for Guest.Step.</summary>
        public float? Facing(int p) => p == Seer ? gazes[p].Yaw : (float?)null;
        /// <summary>That and how far down, for whoever points the instant camera. False if they don't see the room.</summary>
        public bool Aims(int p, out float yaw, out float pitch) { yaw = gazes[p].Yaw; pitch = gazes[p].Pitch; return p == Seer; }
        readonly bool[] selfies = new bool[Party.Most], posing = new bool[Party.Most]; // it looks back at them, and somebody else's looks at them
        readonly float[] raised = new float[Party.Most];                               // how far they've got it up to their eye, 0 to 1
        /// <summary>Turns their gaze, in degrees to the right and down.</summary>
        public void Look(int p, Vector2 by) => turns[p] += by;
        /// <summary>The whole screen, in pixels.</summary>
        public static Rect Pane => new Rect(0f, 0f, Screen.width, Screen.height);

        /// <summary>
        /// Where a player's keys or stick take their guest. All rooms are turned alike, so that's the same in each of them. If the picture does jump
        /// while they walk, out of their own eyes, up stays what it was until they let go.
        /// </summary>
        public Vector2 Across(int p, Vector2 stick)
        {
            if (p == Seer) return Turned(stick, ahead[p] = gazes[p].Yaw + (selfies[p] ? 180f : 0f));
            if (stick.sqrMagnitude < 0.02f || Mathf.Abs(Mathf.DeltaAngle(Yaw, ahead[p])) < 60f) ahead[p] = Yaw;
            return Turned(stick, ahead[p]);
        }

        /// <summary>The camera is where it wants to be, or nearly.</summary>
        public bool Arrived { get; private set; }

        public DenRoom()
        {
            DenLook.Prepare();
            root = new GameObject("Living room");
            house = new GameObject("House");
            house.transform.SetParent(root.transform, false);
            Yard = new DenYard(root.transform);
            fan = DenLook.Add("Fan", root.transform, false, DenLook.Standing).Joint("Fan", Vector3.zero);
            fan.localPosition = Floor.Fan;
            Garage = new DenGarage(root.transform);
            Basement = new DenBasement(root.transform);
            Attic = new DenAttic(root.transform);
            street = new DenStreet(root.transform);
            street.Garage(Garage.Room);
            street.Attic(Attic.Sky);
            room = DenLook.Add("Room", house.transform, true);
            for (int i = 0; i < 2; i++)
            {
                tvs[i] = DenLook.Screen();
                foreach (var (part, _, r) in room.All) if (part == (i == 0 ? "Screen" : "Screen2")) r.sharedMaterial = tvs[i];
            }
            foreach (var (part, _, r) in room.All)
            {
                if (part == "Near" || part == "NearDoor") behind.Add(r);
                else if (part == "Bed") r.gameObject.SetActive(false); // it only stood in for the real one while the light was baked
                else if (part == "Hall") carpets.Add(r);
            }
            Games = new DenGames(house.transform);
            Kitchen = new DenKitchen(house.transform);
            treats = new DenTreats(root.transform);
            Shop = new DenShop(house.transform);
            Egg = new DenEgg(house.transform, room);
            Nest = new DenNest(house.transform);
            street.Windows(Nest.Fittings);
            street.Windows(Nest.Pieces);
            Arcade = new DenArcade(root.transform, Nest);
            Decor = new DenDecor(house.transform, room, Nest);
            Polaroid = new DenPolaroid(root.transform, Kitchen.Fridge);
            var leaf = DenLook.Add("Door", house.transform, false, DenLook.Leaf);
            door = leaf.Root;
            door.localPosition = new Vector3(Floor.Hinge.x, 0f, Floor.Hinge.y);
            leaf = DenLook.Add("ClosetDoor", house.transform);
            closet = leaf.Root;
            closet.localPosition = new Vector3(Floor.ClosetHinge.x, 0f, Floor.ClosetHinge.y);
            foreach (var (_, _, r) in leaf.All) bedroom.Add(r);
            for (int p = 0; p < Kids.Length; p++)
            {
                Kids[p] = new DenKid(root.transform, "Guest " + (p + 1));
                cables[p] = new DenCable(root.transform, p);
            }
            for (int i = 0; i < cups.Length; i++)
            {
                cups[i] = DenLook.Add("Trophy", house.transform);
                cups[i].Root.localPosition = Floor.CupBoard + new Vector3(0.095f, 0.013f, i * 0.21f - 0.735f);
                cups[i].Root.localRotation = Quaternion.Euler(0f, 90f, 0f);
                foreach (var (part, _, r) in cups[i].All)
                {
                    r.gameObject.SetActive(part == "Foot" || part == Locker.Cups[i].Model);
                    cups[i].Paint(r, DenLook.Rgb(Locker.Cups[i].Paint), Color.white);
                }
                cups[i].Root.gameObject.SetActive(false);
            }
            for (int p = 0; p < gazes.Length; p++) gazes[p] = new Gaze();
            cam = Eye(0);
            outline = cam.gameObject.AddComponent<DenOutline>(); // after PostFx, or that would grade it
            outline.enabled = false;
            wormhole = cam.gameObject.AddComponent<DenWormhole>();
            wormhole.Set(house.transform);
            shutter = Eye(1);
            shutter.name = "Instant camera";
            shutter.enabled = false;
            shutter.cullingMask |= 1 << Make.PrivateLayer(1); // nobody's head is missing in a picture
            shutter.nearClipPlane = 0.05f;
            shutter.aspect = 1f;
        }

        Camera Eye(int view)
        {
            var c = Make.Cam(root.transform, view == 0 ? "Living room camera" : "Second living room camera", new Color(0.02f, 0.02f, 0.04f));
            c.nearClipPlane = 0.08f;
            c.farClipPlane = 60f; // the sky over the yard
            c.cullingMask &= ~(1 << Make.PrivateLayer(view) | 1 << DenStreet.Layer); // see DenKid.Behind
            var fx = c.GetComponent<PostFx>();
            fx.Set(0.55f, 0.8f, 0.42f, 1.08f, 0.18f);
            fx.Occlusion = 0.35f;
            return c;
        }

        public bool Shown
        {
            get => here;
            set { if (here != value) { here = value; if (here) DenLook.Relight(); root.SetActive(here && !covered); placed = false; Through(-1); if (!here) street.Drop(); } }
        }

        /// <summary>The cups on the board: what this player has won.</summary>
        public void Trophies(Record of)
        {
            for (int i = 0; i < cups.Length; i++)
            {
                bool has = of.Has(Locker.Cups[i]);
                if (has == stands[i]) continue;
                stands[i] = has;
                cups[i].Root.gameObject.SetActive(has);
            }
        }

        /// <summary>One frame. tv: which one, and whom: the guest at the closet, at the table, at the shelf, at the fridge, at the arcade or with a parcel, for those shots. seer: who sees the room through their own eyes, or -1. light: how bright each of the lamps is.</summary>
        public void Step(Party party, Shot shot, int tv, int whom, int seer, float[] light, float dt)
        {
            float t = Time.unscaledTime;
            if (!Shown) return;
            outline.Step(dt);
            Watch(party);
            Yard.Step(party);
            Basement.Step(party, Stock);
            Open(party, shot == Shot.Room ? seer : -1);
            if (Flown.HasValue) Fly(party, Flown.Value.at, Quaternion.LookRotation(Gaze.To(Flown.Value.yaw, Flown.Value.pitch)));
            else if (!Own) Aim(party, shot, tv, whom, dt);
            Pose(party);
            Games.Step(party, t, dt);
            Arcade.Step(party, party.Player == Me, dt);

            Garage.Pose(party, Kids, dt);
            int bodies = 0;
            bool dressing = false;
            for (int p = 0; p < Kids.Length; p++)
            {
                var g = party.Guests[p];
                bool sits = g.Side >= 0 && g.Now == Doing.Seated;
                dressing |= g.Here && g.Now == Doing.Dressing;
                Kids[p].Stance.Lift = sits ? Games.Hands[g.Side].Lift : 0f;
                Kids[p].Stance.Low = party.Table.Kind != Toy.Four && party.Table.Kind != Toy.Tower;
                Kids[p].Stance.Stick = p == party.Player ? DenArcade.Leans(party) : Vector2.zero;
                Kids[p].Stance.Fires = p == party.Player && party.Arcade.Firing;
                if (sits) Kids[p].Stance.Disc = TableHand.Own(g.Side, Games.Hands[g.Side].At);
                // The camera has got to where their head is, or they stand between it and the shelf.
                if (shot == Shot.Pool && p == Me) Kids[p].Behind(Make.PrivateLayer(0), false, true); // the camera is where they stand
                else if ((shot == Shot.Fridge || shot == Shot.Door) && where[p] == View.Kitchen && g.Now != Doing.Snacking) Kids[p].Behind(Make.PrivateLayer(0), false, true); // they'd be all you see
                else if (p == Seer && selfies[p]) Kids[p].Behind(0);
                else if (p == Seer && g.Lens == Lens.Eye && into >= 1f) Kids[p].Behind(Make.PrivateLayer(0), false, true); // through the finder you see none of yourself
                else if (p == Seer) Kids[p].Behind(into >= 1f || (cam.transform.position - Kids[p].Face).magnitude < 0.5f ? Make.PrivateLayer(0) : 0, closer[p] < 0.5f);
                else Kids[p].Behind(sits && shot == Shot.Table && p == whom && (at - Eyes(g, party.Table)).magnitude < 0.36f || shot == Shot.Arcade && p == whom && (at - Floor.ArcadeEyes).magnitude < 0.6f || shot == Shot.Shelf && !g.Down && where[p] == View.Nook && Mathf.Abs(g.At.x - Floor.ShelfX) < 0.95f ? Make.PrivateLayer(0) : 0);
                Kids[p].Away = Basement.Hides(g.At) || party.Torn && g.At.y > Floor.Deep; // you'd see them wait out there, in the middle of space
                Kids[p].Show(g, t + p * 3.3f, dt, Looks(party, p));
                int port = party.Port(g);
                if (port >= 0)
                {
                    var set = Floor.Tvs[g.Tv];
                    bool there = g.Plug > 0.9f && outs[p] == set.Out;
                    plugs[p] = Vector3.Lerp(plugs[p], set.Port(port), there ? 1f - Mathf.Exp(-dt * 12f) : 1f); // moved over for somebody with a lower number
                    outs[p] = set.Out;
                }
                cables[p].Show(g.Here && !Kids[p].Away && Kids[p].Stance.PadShown, Kids[p], g, plugs[p], outs[p], p % 2 == 0 ? -1f : 1f, dt);
                if (g.Here) Kids[p].Balls(balls, bodies++ * DenKid.BallCount);
            }
            Garage.Step(party, Kids, shot == Shot.Pool ? Me : -1, dt);
            Attic.Step(party, Kids[Me], dt);
            Shop.Step(party, Kids, cam.transform.position, dt);
            wormhole.Step(party, Kids, dt);
            Polaroid.Step(party, Kids, party.Holder == Seer && Own, dt);
            DenLook.Shade(balls, bodies * DenKid.BallCount);
            Kitchen.Step(party, Kids, t, dt);
            treats.Step(party, Kids, t, dt);
            if (Own) See(party, Seer, dt);
            Egg.Step(cam.transform, dt);
            Outdoors(Mathf.MoveTowards(own, Own || Flown.HasValue ? 1f : 0f, dt / 0.45f));

            float open = Q.Ease(party.Door);
            door.localRotation = Quaternion.Euler(0f, Floor.DoorTurn * open, 0f);
            ajar = Mathf.MoveTowards(ajar, dressing ? 1f : 0f, dt / 0.7f);
            closet.localPosition = new Vector3(Floor.ClosetHinge.x, 0f, Floor.ClosetHinge.y + Nest.Pushed);
            closet.localRotation = Quaternion.Euler(0f, -Floor.ClosetTurn * Q.Ease(ajar), 0f);

            for (int i = 0; i < lamps.Length; i++) lamps[i] = Mathf.MoveTowards(lamps[i], light[i], dt * 5f);
            // The fan goes with its light: the brighter that is, the faster. It takes its time to get going, and longer to come to rest.
            float wind = light[(int)Lamp.Fan], pace = wind > 0f ? Mathf.Lerp(200f, 460f, wind) : 0f;
            fanPace = Mathf.MoveTowards(fanPace, pace, dt * (pace > fanPace ? 230f : 120f));
            fanTurn = Mathf.Repeat(fanTurn + fanPace * dt, 360f);
            fan.localRotation = Quaternion.Euler(0f, fanTurn, 0f);
            Vector3 big = Glow(party, 0, t, dt), small = Glow(party, 1, t, dt);
            DenLook.Light(lamps, big, small, Mathf.Clamp01(party.Door * 1.4f));
            Nest.Step(t);
            Decor.Step(t);
            // The fire in the fireplace, and what it lights up.
            float burns = 0.80f + 0.26f * Mathf.PerlinNoise(t * 5.3f, 2f) + 0.14f * Mathf.PerlinNoise(t * 13f, 7f);
            DenLook.Fire(burns);
            room.Glow("Fire", 3.1f * burns);
            street.Step();
            if (!covered) Outlook(party);
        }

        /// <summary>
        /// The golden line round what our own player can use. line: 0 for what they stand at, 1 for what they point at. toy: a piece in the bedroom, if it's one of those, or -1.
        /// What isn't a model of its own is cut out of the room by a box, in the numbers of Art/Den.
        /// </summary>
        public void Outline(int line, Use what, int seat, int toy)
        {
            var all = outline.Show(line, toy >= 0 ? 1000 + toy : what == Use.None ? -1 : what == Use.Seat ? 100 + seat : what == Use.Lights ? 90 + seat : what == Use.Trophy ? 200 + seat * 20 + Attic.Kind(seat) : (int)what);
            if (all == null) return;

            void Whole(Renderer r) => all.Add(new DenOutline.Piece { Of = r, Half = new Vector4(1e6f, 1e6f, 1e6f), Into = Matrix4x4.identity });
            void Under(Transform t) { if (t != null) foreach (var r in t.GetComponentsInChildren<Renderer>(true)) if (r is MeshRenderer) Whole(r); }
            void Prop(string name) { foreach (var (part, _, r) in room.All) if (part == name || part == name + "Rest") Whole(r); }
            // What's in a box of one of the room's parts. made: only what's of these materials.
            void Cut(DenModel from, string name, string made, Vector3 least, Vector3 most, bool round = false)
            {
                var home = Props.Find(name);
                foreach (var (part, of, r) in from.All)
                {
                    if (part != name && part != name + "Rest" || (" " + made + " ").IndexOf(" " + of + " ", System.StringComparison.Ordinal) < 0) continue;
                    // A prop may have been moved: then the box goes along.
                    var into = from == room && home != null && home.Own && !round ? Matrix4x4.TRS(home.Home.At, Quaternion.Euler(0f, home.Home.Turn, 0f) * Quaternion.Euler(0f, 0f, home.Home.Lean), Vector3.one * home.Home.Size) * r.transform.parent.worldToLocalMatrix : Matrix4x4.identity;
                    Vector3 half = (most - least) * 0.5f;
                    all.Add(new DenOutline.Piece { Of = r, Mid = (least + most) * 0.5f, Half = new Vector4(half.x, half.y, half.z, round ? 1f : 0f), Into = into });
                }
            }

            if (toy >= 0) { Under(Nest.Piece(toy)); return; }
            switch (what)
            {
                case Use.Seat:
                    var s = Floor.Seats[seat];
                    if (s.Tv < 0 && s.Kind == Rest.Couch) { var bench = Floor.Thing("Bench"); Cut(room, "Nook", "Cloth Panel", new Vector3(bench.At.x - 1.02f, Floor.NookUp + 0.004f, bench.At.y - bench.Half.y - 0.03f), new Vector3(bench.At.x + 1.02f, 1.30f, bench.At.y + bench.Half.y + 0.03f)); }
                    else if (s.Kind == Rest.Couch) Prop(seat < 7 ? "Couch" : "Loveseat");
                    else if (s.Kind == Rest.Beanbag) Prop("Beanbag");
                    else if (s.Kind == Rest.Bar) Cut(room, "Body", "Paint Panel Steel", new Vector3(s.At.x - 0.155f, 0.004f, s.At.y - 0.155f), new Vector3(s.At.x + 0.155f, 0.80f, s.At.y + 0.155f));
                    else if (s.Kind == Rest.Stool) Cut(room, "Nook", "Paint Panel", new Vector3(s.At.x - 0.145f, Floor.NookUp + 0.004f, s.At.y - 0.145f), new Vector3(s.At.x + 0.145f, Floor.NookUp + 0.56f, s.At.y + 0.145f));
                    else
                    {
                        // There's nothing there but the floor: a ring on it.
                        Vector3 least = new Vector3(s.At.x - 0.24f, -0.02f, s.At.y - 0.24f), most = new Vector3(s.At.x + 0.24f, 0.06f, s.At.y + 0.24f);
                        Cut(room, "Rug", "Cloth", least, most, true);
                        Cut(room, "Body", "Carpet", least, most, true);
                    }
                    break;
                case Use.Wardrobe: Under(closet); break;
                case Use.Phone: Cut(room, "SofaTable", "Gloss", new Vector3(-0.21f, 0.812f, -0.02f), new Vector3(-0.05f, 0.915f, 0.22f)); break;
                case Use.Boombox: Cut(room, "Shelf", "Plastic Cloth Gloss", new Vector3(4.27f, 0.832f, -2.215f), new Vector3(4.47f, 1.222f, -1.625f)); break;
                case Use.Lights:
                    if (seat == (int)Lamp.Floor) { Prop("FloorLamp"); break; }
                    if (seat == (int)Lamp.Table) { Cut(room, "SofaTable", "Gloss Steel Shade Glow", new Vector3(-0.29f, 0.762f, 0.45f), new Vector3(0.05f, 1.29f, 0.79f)); break; }
                    Vector3 knob = Floor.Switches[seat], round_ = new Vector3(0.05f, 0.07f, 0.05f);
                    foreach (string wall in new[] { "Near", "Body", "Stairs" }) Cut(seat == (int)Lamp.Bed ? Nest.Fittings : seat == (int)Lamp.Garage ? Garage.Room : seat == (int)Lamp.Cellar ? Basement.Room : room, wall, "Plastic Steel", knob - round_, knob + round_);
                    break;
                case Use.Shelf: foreach (var box in Games.OnShelf) Under(box); break;
                case Use.Arcade: Under(Nest.Place(Furniture.Cabinet)); break;
                case Use.Pool: Cut(Garage.Room, "Body", "Felt Panel Rubber Paint Steel", new Vector3(Floor.PoolX - 1.25f, 0.03f, Floor.PoolZ - 0.675f), new Vector3(Floor.PoolX + 1.25f, 0.82f, Floor.PoolZ + 0.675f)); foreach (string part in Garage.Parts) foreach (var (name, _, r) in Garage.Room.All) if (name == part) Whole(r); break;
                case Use.Fridge: Under(Kitchen.Fridge); break;
                case Use.Catalogue: foreach (var r in Shop.Book) Whole(r); break;
                case Use.Camera: Under(Polaroid.Held); break;
                case Use.Album: Under(Polaroid.Book); break;
                case Use.Door: case Use.Mail: case Use.Parcel: Under(door); break;
                case Use.Yard: Under(Yard.Leaf); break;
                case Use.Cellar: Under(Basement.Leaf); break;
                case Use.Attic: Under(Attic.Cord); if (!Attic.Ajar) Under(Attic.Lid); break;
                case Use.Climb: Under(Attic.Lid); break; // with the stairs that hang from it
                case Use.Trophy: Under(Attic.At(seat)); break;
            }
        }

        /// <summary>What a TV shows whenever its menu isn't on: one of the pictures on this sheet.</summary>
        public void Tune(int tv, Texture sheet, Rect tile)
        {
            tvs[tv].SetTexture("_Game", sheet);
            tvs[tv].SetVector("_Tile", new Vector4(tile.x, tile.y, tile.width, tile.height));
        }

        /// <summary>The channel changes, unless the menu is on.</summary>
        public void Snow(int tv) { if (menu[tv] <= 0f) noise[tv] = 1f; }

        /// <summary>What's on a TV: the menu once somebody has plugged in, otherwise a game (see Tune). Returns the light it gives.</summary>
        Vector3 Glow(Party party, int tv, float t, float dt)
        {
            bool menuOn = false;
            foreach (var g in party.Guests) menuOn |= g.Here && g.Linked && g.Tv == tv;
            menuOn &= party.Playing(tv) < 0;
            float was = menu[tv];
            menu[tv] = Mathf.MoveTowards(was, menuOn ? 1f : 0f, dt * 4f);
            if (menu[tv] != was) noise[tv] = 1f; // snow while the channel changes
            noise[tv] = Mathf.MoveTowards(noise[tv], 0f, dt * 2.5f);
            tvs[tv].SetFloat("_Show", menu[tv]);
            tvs[tv].SetVector("_On", new Vector4(1f, noise[tv], 31f * tv, 0f));
            t += 17f * tv;
            float flicker = 0.86f + 0.10f * Mathf.PerlinNoise(t * 6f, 0f) + 0.10f * Mathf.PerlinNoise(t * 1.3f, 9f);
            Color game = Color.Lerp(new Color(1f, 0.80f, 0.74f), new Color(0.72f, 0.86f, 0.92f), Mathf.PerlinNoise(t * 0.7f, 4f));
            Color c = Color.Lerp(game, new Color(1f, 0.765f, 0.88f), menu[tv]).linear; // the menu's sunset is pink
            return new Vector3(c.r, c.g, c.b) * (Mathf.Lerp(0.75f, 0.7f, menu[tv]) * flicker);
        }

        /// <summary>What a guest has their eyes on.</summary>
        Vector3 Looks(Party party, int p)
        {
            Guest g = party.Guests[p], other = party.Next(g);
            if (g.Lens != Lens.None) return Kids[p].Face + Gaze.To(g.Yaw, selfies[p] ? -g.Pitch : g.Pitch) * 3f;
            Vector3 feet = g.Feet;
            if (p == Seer) return new Vector3(feet.x, Kids[p].Face.y, feet.z) + gazes[p].Way * 3f;
            foreach (var o in party.Guests)
                if (o != g && (o.Now == Doing.Entering && party.Door > 0.5f || o.Now == Doing.Greeting)) return Kids[party.Number(o)].Face; // hello!
            if (posing[p]) return Kids[party.Holder].Face; // say cheese
            bool friend = other != null;
            Vector3 screen = Floor.Tvs[Mathf.Max(0, g.Tv)].Screen, face = friend ? Kids[party.Number(other)].Face : screen;
            if (g.Side >= 0) return AtTable(party, p, g.Side);
            if (g.Benched) return AtBench(party, p);
            if (g.Lounges) return PoolTable.At(party, 0) >= 0 || PoolTable.At(party, 1) >= 0 ? AtPool(party, p) : Pool.On(0f, 0f, 0.3f);
            switch (g.Now)
            {
                case Doing.Seated: case Doing.Unpacking: case Doing.Linked: case Doing.Sitting:
                    // A look at each other now and then.
                    return friend && other.Down && Mathf.Repeat(Time.unscaledTime * 0.13f + p * 0.37f, 1f) > 0.9f ? face : screen;
                case Doing.Greeting: return friend ? face : cam.transform.position;
                case Doing.Dressing: return cam.transform.position;
                case Doing.Arcade: return Floor.ArcadeGlass;
                case Doing.Pool: return AtPool(party, p);
                case Doing.Snacking: return g.Clock < Den.Sim.Kitchen.ShutAt ? Floor.OnShelf(g.Snack) : g.Clock < Den.Sim.Kitchen.EatsAt(g.Snack) ? Floor.InMicro : new Vector3(g.At.x, 1.0f, g.At.y) + Quaternion.Euler(0f, Floor.EatTurn, 0f) * Vector3.forward * 3f;
                case Doing.Reading: case Doing.Closing: return new Vector3(Floor.Thing("Catalogue").At.x + 0.02f, Floor.KitchenTop, Floor.Thing("Catalogue").At.y + 0.8f * g.Tip.x); // whatever their finger is on
                case Doing.Mailing when g.Clock > 0f: return Floor.MailSlot;
                case Doing.Wormhole when g.Clock > 0f: return g.Clock < Den.Sim.Wormhole.LetGo ? Floor.MailSlot : g.Boxed ? new Vector3(g.At.x, 0.9f, g.At.y + 0.4f) : Den.Sim.Wormhole.Middle;
                case Doing.Fetching when !g.Boxed && g.Clock > 0f: return new Vector3(Floor.Doorstep.x, 0.15f, Floor.Doorstep.y);
                case Doing.Unboxing:
                    Vector3 to = Quaternion.Euler(0f, g.Turn, 0f) * Vector3.forward;
                    return new Vector3(g.At.x, 0f, g.At.y) + (g.Clock < Guest.OpenedAt - 0.2f ? to * 0.38f + Vector3.up * 0.15f : to * 3f + Vector3.up * 1.2f);
                default:
                    Vector3 ahead = Quaternion.Euler(0f, g.Turn, 0f) * Vector3.forward;
                    return friend && other.Aloft == g.Aloft && Floor.Below(other.At) == Floor.Below(g.At) && Treehouse.In(other.At) == Treehouse.In(g.At) && (face - new Vector3(feet.x, face.y, feet.z)).magnitude < 1.6f ? face : feet + new Vector3(0f, 1.05f, 0f) + ahead * 3f;
            }
        }

        /// <summary>Whose picture is about to be taken: they look into the camera and grin, if they've nothing better to do.</summary>
        void Pose(Party party)
        {
            int holder = party.Holder, who = holder >= 0 ? Framed(party, holder) : 0;
            for (int p = 0; p < Kids.Length; p++)
            {
                var g = party.Guests[p];
                selfies[p] = g.Lens == Lens.Selfie;
                posing[p] = p != holder && (who >> p & 1) != 0 && g.Side < 0 && (g.Now == Doing.Free || g.Now == Doing.Seated || g.Now == Doing.Linked);
                Kids[p].Stance.Cheese = posing[p];
            }
        }

        /// <summary>Who's in the picture that this guest would take right now, a bit each.</summary>
        public int Framed(Party party, int p)
        {
            var g = party.Guests[p];
            Vector3 from = Snap.From(g.Lens, Kids[p].Neck, g.Yaw, g.Pitch), way = Snap.Way(g.Lens, g.Yaw, g.Pitch);
            int who = 0;
            for (int q = 0; q < Kids.Length; q++)
                if (party.Guests[q].Here && (q != p || g.Lens == Lens.Selfie) && Snap.Shows(from, way, Snap.Open(g.Lens), Kids[q].Face)) who |= 1 << q;
            return who;
        }

        /// <summary>Takes it: what their camera sees at this moment, by the light of its flash, the way it comes out on film.</summary>
        public Texture2D Shoot(Party party, int p)
        {
            var g = party.Guests[p];
            Vector3 from = Snap.From(g.Lens, Kids[p].Neck, g.Yaw, g.Pitch), way = Snap.Way(g.Lens, g.Yaw, g.Pitch);
            bool outside = !walled;
            float seen = own;
            root.SetActive(true);
            Walls(true);
            Outdoors(1f);
            if (g.Lens == Lens.Eye) Kids[p].Shown = false; // it looks out of their head
            Polaroid.Taking(true, from);
            shutter.transform.SetPositionAndRotation(from, Quaternion.LookRotation(way));
            shutter.fieldOfView = Snap.Open(g.Lens);
            Before(shutter, View.Room, party);
            for (int q = 0; q < Kids.Length; q++) Kids[q].Shown = party.Guests[q].Here && !Basement.Hides(party.Guests[q].At) && !(q == p && g.Lens == Lens.Eye);
            street.Draw(shutter, 1f, party.Door, Film.Size * 2, Film.Size * 2);
            // Twice as large as it has to be, which makes for clean edges.
            RenderTexture large = RenderTexture.GetTemporary(Film.Size * 2, Film.Size * 2, 24, RenderTextureFormat.ARGB32), small = RenderTexture.GetTemporary(Film.Size, Film.Size, 0, RenderTextureFormat.ARGB32), before = RenderTexture.active;
            shutter.targetTexture = large;
            shutter.Render();
            shutter.targetTexture = null;
            Graphics.Blit(large, small);
            RenderTexture.active = small;
            var picture = DenPolaroid.Empty();
            picture.ReadPixels(new Rect(0, 0, Film.Size, Film.Size), 0, 0, false);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(large);
            RenderTexture.ReleaseTemporary(small);
            byte[] pixels = picture.GetPixelData<byte>(0).ToArray();
            Film.Develop(pixels, Film.Size);
            picture.SetPixelData(pixels, 0);
            picture.Apply(true);
            Polaroid.Taking(false, from);
            if (outside) Walls(false);
            Seen(party);
            for (int q = 0; q < Kids.Length; q++) Kids[q].Shown = party.Guests[q].Here && !Basement.Hides(party.Guests[q].At);
            Outdoors(seen);
            if (here && !covered) Outlook(party);
            root.SetActive(here && !covered);
            return picture;
        }

        float own;
        /// <summary>Whether what's outside looks the way it does from right there, through somebody's own eyes, or from up where the room's camera hangs: 1 or 0, or on the way. See DenStreet.Draw.</summary>
        void Outdoors(float how) => own = how;
        /// <summary>Draws what the room's camera sees of the street.</summary>
        void Outlook(Party party) => street.Draw(cam, Q.Ease(own), party.Door, cam.pixelWidth, cam.pixelHeight);

        /// <summary>Where the picture's frame is for whoever aims, in pixels from the top left.</summary>
        public Rect Frame()
        {
            var pane = Pane;
            float side = Snap.Side(pane.width / Mathf.Max(1f, pane.height)) * pane.height;
            return new Rect(pane.center.x - side / 2f, pane.center.y - side / 2f, side, side);
        }

        /// <summary>At the table: what somebody's hand is up to, each other, and, for whoever sits there alone, the way in.</summary>
        Vector3 AtTable(Party party, int p, int side)
        {
            var table = party.Table;
            float turn = Mathf.Repeat(Time.unscaledTime * 0.11f + p * 0.37f, 1f);
            int across = GameTable.Sitting(party, 1 - side);
            Vector3 game = table.Kind == Toy.Four ? Floor.Hole(3, 2.5f) : table.Board is Tower tower ? Tower.Foot + Vector3.up * (tower.Over ? 0.03f : tower.Tall * 0.6f) : new Vector3(Floor.NookX, Floor.TableTop + 0.02f, Floor.NookZ) - Floor.Ahead(side) * 0.05f;
            if (across < 0) return turn < 0.55f ? new Vector3(Floor.NookX, 1.1f, 0.5f) : game; // is nobody coming?
            Vector3 face = Kids[across].Face;
            if (!table.On(party) || table.Pouring) return turn < 0.5f ? face : game;
            if (table.Board.Over) return face;
            bool all = table.Board.Turnless; // then there's no time to look up
            var hand = Games.Hands[all ? 1 - side : table.Board.Turn];
            return turn > (all || table.Board.Turn == side ? 0.93f : 0.72f) ? face : hand.Lift > 0.5f ? Vector3.Lerp(game, hand.At, 0.6f) : game;
        }

        /// <summary>On the bench: the game, and now and then one of the two who play it.</summary>
        Vector3 AtBench(Party party, int p)
        {
            float turn = Mathf.Repeat(Time.unscaledTime * 0.09f + p * 0.37f, 1f);
            int who = turn < 0.7f ? -1 : GameTable.Sitting(party, turn < 0.85f ? 0 : 1);
            return who >= 0 ? Kids[who].Face : new Vector3(Floor.NookX, Floor.TableTop + 0.1f, Floor.NookZ);
        }

        /// <summary>In the garage: down the cue, what rolls, or whoever's turn it is.</summary>
        Vector3 AtPool(Party party, int p)
        {
            if (!party.Axle.Rests) return new Vector3(Floor.PoolX, 0.85f, Floor.PoolZ);
            if (party.Axle.Top == Tabletop.Hockey) { var at = party.Hockey.Game.Gone ? Vector2.zero : party.Hockey.Puck; return Pool.On(at.x, at.y); }
            if (party.Axle.Top == Tabletop.Foosball) { var at = party.Foosball.Game.Gone ? Vector2.zero : party.Foosball.Ball; return Pool.On(at.x, at.y, TableFoosball.Low); }
            var table = party.Pool;
            int shooter = table.Shooter(party);
            if (table.Game.Moving) return table.Game.At[0].Gone ? Pool.On(0f, 0f) : table.Ball(0);
            if (shooter == p) return table.Ball(0) + Pool.Way(table.ShownWay) * 0.5f;
            if (shooter < 0) return Pool.On(0f, 0f);
            return Mathf.Repeat(Time.unscaledTime * 0.13f + p * 0.37f, 1f) < 0.6f ? table.Ball(0) : Kids[shooter].Face;
        }

        // ---------------------------------------------------------------- camera

        /// <summary>Where the eyes of somebody at the table are: a little lower than they really are, to look the other one in the face past the rack, or further up, to look down on a board.</summary>
        static Vector3 Eyes(Guest g, GameTable table) => table.Kind == Toy.Four ? new Vector3(g.At.x, Floor.NookUp + 0.99f, g.At.y) - Floor.Ahead(g.Side) * 0.01f : table.Board is Tower tower ? new Vector3(g.At.x, Floor.NookUp + Mathf.Lerp(1.04f, 1.17f, Grown(tower)), g.At.y) - Floor.Ahead(g.Side) * 0.08f : new Vector3(g.At.x, EyesUp, g.At.y) + Floor.Ahead(g.Side) * 0.05f;
        const float EyesUp = Floor.NookUp + 1.20f;
        /// <summary>How much higher the tower is than it was, 0 to 1. Once it's down there's no need to look up any more.</summary>
        static float Grown(Tower tower) => tower.Over ? 0f : (tower.Levels - Tower.Start0) / (float)(Tower.Most - Tower.Start0);
        const float ArcadeFov = 46f;
        static float ArcadeOpen(float aspect) => Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(ArcadeFov * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1f, 1.5f / aspect)) * Mathf.Rad2Deg, ArcadeFov, 84f);

        /// <summary>Which room this is. was: the one they were in, which takes a step more to get out of.</summary>
        static View Which(Vector2 at, View was)
        {
            if (Floor.InCellar(at)) return was == View.Stairs && at.y < Floor.CellarLine - Floor.Under + 0.15f ? View.Stairs : View.Cellar;
            if (Floor.OnStairs(at)) return was == View.Cellar && at.y > Floor.CellarLine - 0.15f ? View.Cellar : View.Stairs;
            if (was == View.Stairs && at.y < Floor.CellarLine + 0.15f && Mathf.Abs(at.x - Floor.CellarDoor) < 0.5f) return View.Stairs;
            if (Floor.InYard(at) && Treehouse.Shows(at, was == View.Tree)) return View.Tree;
            if (Floor.InYard(at, was == View.Yard ? -0.15f : 0.15f)) return View.Yard;
            if (Floor.InGarage(at, was == View.Garage ? -0.15f : 0.15f)) return View.Garage;
            if (Floor.InGarage(at)) return View.Kitchen; // in the doorway, on the way in
            if (Floor.InKitchen(at, was == View.Kitchen ? -0.15f : 0.18f)) return View.Kitchen;
            if (Floor.InBedroom(at, was == View.Bedroom ? -0.15f : 0.12f)) return View.Bedroom;
            if (at.y > (was == View.Room || was == View.Kitchen ? -Floor.Deep - 0.12f : -Floor.Deep + 0.2f)) return View.Room;
            return at.x > Floor.BathWall ? View.Nook : View.Hall;
        }

        /// <summary>Who's in which room, and what the room's picture has to show for it.</summary>
        void Watch(Party party)
        {
            View ours = View.Room;
            bool nook = false;
            for (int p = 0; p < where.Length; p++)
            {
                var g = party.Guests[p];
                where[p] = !g.Here ? View.Room : g.Aloft ? View.Attic : g.Climbs ? View.Garage : Which(g.At, where[p]);
                nook |= where[p] == View.Nook;
                if (g.Here && p == Me) ours = where[p];
            }
            for (var v = View.Nook; v < View.Both; v++) if (ours == v) { view = v; return; }
            // Over the bar you see into the kitchen from anywhere, so it only gets a picture of its own once you're in there. Where others are down the hallway is their business.
            view = nook ? View.Both : View.Room;
        }

        /// <summary>Whose eyes the room is seen through from now on, or -1.</summary>
        void Open(Party party, int seer)
        {
            if (seer == Seer) return;
            if (seer >= 0)
            {
                gazes[seer].Face(party.Guests[seer].Turn); turns[seer] = Vector2.zero; closer[seer] = party.Guests[seer].Now == Doing.Arcade ? 1f : 0f;
                // From wherever the camera is, unless the room has only just come on the screen.
                into = placed && !Own ? 0f : 1f;
                if (into >= 1f) own = 1f;
                fromAt = cam.transform.position; fromTurn = cam.transform.rotation; fromFov = cam.fieldOfView;
            }
            Through(seer);
        }

        void Through(int seer)
        {
            Seer = seer;
            cam.nearClipPlane = Own ? 0.03f : 0.08f; // their nose gets close to things
        }

        /// <summary>The room through a guest's own eyes.</summary>
        void See(Party party, int p, float dt)
        {
            Vector3 neck = Kids[p].Neck;
            var gaze = gazes[p];
            gaze.Step(party.Guests[p], turns[p], gaze.Eye(neck), dt);
            turns[p] = Vector2.zero;
            Vector3 eye = gaze.Eye(neck);
            Quaternion turn = Quaternion.LookRotation(gaze.Way);
            float open = cam.aspect < 1.1f ? 78f : 70f;
            var lens = party.Guests[p].Lens;
            raised[p] = Mathf.MoveTowards(raised[p], lens != Lens.None ? 1f : 0f, dt / 0.22f);
            open = Mathf.Lerp(open, Snap.Wide(lens, cam.aspect), Q.Ease(raised[p]));
            if (lens == Lens.Selfie)
            {
                eye = Snap.From(lens, neck, gaze.Yaw, gaze.Pitch);
                turn = Quaternion.LookRotation(Snap.Way(lens, gaze.Yaw, gaze.Pitch));
                open = Snap.Wide(lens, cam.aspect);
            }
            closer[p] = Mathf.MoveTowards(closer[p], p == party.Player ? 1f : 0f, dt / 0.45f);
            if (closer[p] > 0f)
            {
                // The same picture as in the arcade's own shot.
                float k = Q.Ease(closer[p]);
                eye = Vector3.Lerp(eye, Floor.ArcadeEyes, k); turn = Quaternion.Slerp(turn, Quaternion.LookRotation(Floor.ArcadeLook - Floor.ArcadeEyes), k); open = Mathf.Lerp(open, ArcadeOpen(cam.aspect), k);
            }
            into = Mathf.MoveTowards(into, 1f, dt / 0.45f);
            float there = Q.Ease(into);
            eye = Vector3.Lerp(fromAt, eye, there); turn = Quaternion.Slerp(fromTurn, turn, there); open = Mathf.Lerp(fromFov, open, there);
            // Where the other shots go on from.
            at = eye; look = eye + turn * Vector3.forward * 2f; fov = open;
            atSpeed = lookSpeed = Vector3.zero;
            placed = true; side = where[p]; Arrived = false;
            cam.transform.SetPositionAndRotation(eye, turn);
            cam.fieldOfView = open;
            Walls(Within(eye));
            Seen(party);
            shown.Clear();
            Nest.Clear(eye, shown);
        }

        /// <summary>Where the camera is right now, and which way it looks.</summary>
        public Posed CameraAt
        {
            get
            {
                Vector3 way = cam.transform.forward;
                return new Posed(cam.transform.position, Guest.Facing(new Vector2(way.x, way.z)), Mathf.Asin(Mathf.Clamp(-way.y, -1f, 1f)) * Mathf.Rad2Deg);
            }
        }

        void Fly(Party party, Vector3 to, Quaternion turn)
        {
            cam.transform.SetPositionAndRotation(to, turn);
            cam.fieldOfView = 58f;
            placed = false; Arrived = false; // back from there it's a cut
            side = View.Room;
            Walls(Within(to));
            Seen(party);
            shown.Clear();
            Nest.Clear(to, shown);
        }

        void Aim(Party party, Shot shot, int tv, int whom, float dt)
        {
            float aspect = Mathf.Max(0.5f, cam.aspect);
            Vector3 toAt, toLook;
            float toFov = 40f, near = 0.06f, kept = 1f;
            if (shot == Shot.Tv)
            {
                // Straight in front of the glass, which fills the picture but for a bit of the set.
                float half = Mathf.Tan(toFov * 0.5f * Mathf.Deg2Rad);
                var set = Floor.Tvs[facing = tv];
                float back = Mathf.Max(set.Tall / 2f / (TvFill * half), set.Wide / 2f / (0.96f * half * aspect));
                toAt = set.Screen + set.Out * back;
                toLook = set.Screen;
                near = back * 0.09f;
            }
            else if (shot == Shot.Table && party.Guests[whom].Side >= 0)
            {
                // Through the eyes of whoever plays: the rack, and above it who's on the other side.
                var g = party.Guests[whom];
                bool rack = party.Table.Kind == Toy.Four;
                toAt = Eyes(g, party.Table);
                toLook = rack ? new Vector3(Floor.NookX, Floor.NookUp + 0.846f, toAt.z) : new Vector3(Floor.NookX, Floor.NookUp + 0.75f, toAt.z) + Floor.Ahead(g.Side) * 0.086f;
                float least = rack ? 54f : 66f;
                if (party.Table.Board is Tower tower)
                {
                    // Closer: every block should be easy to point at. And a step back when they all lie there.
                    toLook = new Vector3(Floor.NookX, Floor.NookUp + (tower.Over ? 0.66f : Mathf.Lerp(0.70f, 0.81f, Grown(tower))), toAt.z);
                    least = tower.Over ? 52f : Mathf.Lerp(38f, 46f, Grown(tower));
                }
                toFov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(least * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1f, 1.1f / aspect)) * Mathf.Rad2Deg, least, 84f);
            }
            else if (shot == Shot.Arcade)
            {
                // Through the eyes of whoever plays it: the whole glass, and their hands on the panel. The same picture as Art/Den/look.py play.
                toAt = Floor.ArcadeEyes;
                toLook = Floor.ArcadeLook;
                toFov = ArcadeOpen(aspect);
                kept = 0f;
            }
            else if (shot == Shot.Pool)
            {
                Cueing(party, aspect, out toAt, out toLook, out toFov);
                kept = 0f;
            }
            else if (shot == Shot.Wardrobe)
            {
                // From the bedroom's far corner into the open closet, with whoever it is on the right: the list is on the left. The same picture as Art/Den/look.py closet.
                Vector2 g = party.Guests[whom].At;
                Vector3 along = new Vector3(-0.9f, 0f, 0.436f), mid = new Vector3(g.x, 0f, g.y) - new Vector3(0.436f, 0f, 0.9f) * 0.62f;
                toAt = mid - along * 2.15f + Vector3.up * 1.40f;
                toLook = mid + Vector3.up * 0.72f;
                toFov = 46f;
            }
            else if (shot == Shot.Arrange) { Lookout.Above(aspect, out toAt, out toLook, out toFov); kept = 0f; }
            else if (shot == Shot.Track)
            {
                // All of the track, from above and a little in front of it.
                kept = 0f;
                toFov = 46f;
                float a = Track.Degrees * Mathf.Deg2Rad, s = Mathf.Abs(Mathf.Sin(a)), c = Mathf.Abs(Mathf.Cos(a)), half = Mathf.Tan(toFov * 0.5f * Mathf.Deg2Rad);
                Vector2 size = Track.Of.Half, reach = new Vector2(size.x * c + size.y * s, size.x * s + size.y * c);
                float back = Mathf.Max(reach.x * 1.06f / (half * aspect), reach.y * 1.10f / half * 0.9f) + reach.y * 0.35f;
                var lean = new Vector3(0f, 0.90f, -0.44f);
                toLook = new Vector3(Track.At.x, 0.03f, Track.At.y);
                toAt = toLook + lean * back;
                if (toAt.y > 2.25f) { toFov = Mathf.Min(74f, toFov * toAt.y / 2.25f); toAt = toLook + lean * (2.22f / lean.y); }
            }
            else if (shot == Shot.Parcel)
            {
                // In front of whoever has a parcel, low enough to look into the box with them.
                Vector2 g = party.Guests[whom].At;
                Vector3 mid = new Vector3(g.x, 0f, g.y), ahead = Quaternion.Euler(0f, Floor.UnboxTurn, 0f) * Vector3.forward, side = new Vector3(ahead.z, 0f, -ahead.x);
                toAt = mid + ahead * 2.35f - side * 0.35f + Vector3.up * 1.25f;
                toLook = mid + ahead * 0.15f + Vector3.up * 0.62f;
            }
            else if (shot == Shot.Wormhole)
            {
                // Over their shoulder at the slot, and from the middle of the room once it has taken the envelope, with a cut.
                float t = party.Guests[whom].Clock, k = Q.Ease(Wormhole.Swallowed - 0.8f, Wormhole.Walks, t);
                bool far = t > Wormhole.Swallowed + 0.02f;
                if (!far) { k = Q.Ease(-1f, Wormhole.Swallowed + 0.6f, t); toAt = Vector3.Lerp(new Vector3(-0.52f, 1.30f, 0.62f), new Vector3(-0.72f, 1.24f, 0.78f), k); toLook = new Vector3(-2.24f, 1.00f, 2.42f); toFov = 46f; }
                else { toAt = Vector3.Lerp(new Vector3(0.62f, 1.66f, -1.22f), new Vector3(0.30f, 1.56f, -0.86f), k); toLook = Vector3.Lerp(new Vector3(-1.86f, 1.00f, 2.10f), new Vector3(-1.98f, 0.99f, 2.10f), k); toFov = Mathf.Lerp(52f, 48f, k); }
                if (far && !stepped) placed = false;
                stepped = far;
                kept = 0f;
            }
            else if (shot == Shot.Shelf)
            {
                // The boxes, side by side. The same picture as Art/Den/look.py games.
                toAt = new Vector3(Floor.ShelfX, Floor.NookUp + 1.35f, Floor.BoxOut + 1.37f);
                toLook = new Vector3(Floor.ShelfX, Floor.NookUp + 1.02f, Floor.BoxOut + 0.04f);
                toFov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(22f * Mathf.Deg2Rad) * Mathf.Max(1f, 2.05f / aspect)) * Mathf.Rad2Deg, 44f, 90f);
            }
            else if (shot == Shot.Fridge)
            {
                // Into the open fridge, past the microwave. The same picture as Art/Den/look.py fridge.
                toAt = Floor.ByCounter(new Vector3(Floor.FridgeX + 0.23f, 1.30f, Floor.FridgeFront + 1.02f));
                toLook = Floor.ByCounter(new Vector3(Floor.FridgeX + 0.07f, 0.93f, Floor.FridgeFront - 0.26f));
                toFov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(25f * Mathf.Deg2Rad) * Mathf.Max(1f, 1.1f / aspect)) * Mathf.Rad2Deg, 50f, 84f);
            }
            else if (shot == Shot.Door)
            {
                // In front of the fridge, with its door shut: what's on it is what this is about.
                toAt = Floor.ByCounter(new Vector3(Floor.FridgeX + 0.10f, 0.98f, Floor.FridgeFront + 1.25f));
                toLook = Floor.ByCounter(new Vector3(Floor.FridgeX, 0.88f, Floor.FridgeFront));
                toFov = 54f;
            }
            else if (AtNook)
            {
                // From the shelf, or from the living room if it has been turned that way. The first is the same picture as Art/Den/look.py nookfront.
                Lookout.Nook(aspect, out toAt, out toLook, out toFov);
                Lookout.Turn(ref toAt, ref toLook, ref toFov, aspect, 180f, mates, Mates(party, View.Nook), Yaw, rise, Lookout.InNook);
            }
            else if (view == View.Kitchen)
            {
                Lookout.Cook(aspect, out toAt, out toLook, out toFov);
                // Closer to somebody who eats.
                bool eats = false;
                for (int p = 0; p < Kids.Length; p++) eats |= where[p] == View.Kitchen && p == Me && party.Guests[p].Now == Doing.Snacking;
                if (eats) { toAt = new Vector3(-3.72f, 1.50f, -2.05f); toLook = new Vector3(-4.14f, 0.92f, 0.55f); }
                else if (Yaw != 0f || rise != 0f) Lookout.Turn(ref toAt, ref toLook, ref toFov, aspect, 0f, mates, Mates(party, View.Kitchen), Yaw, rise, Lookout.InKitchen);
            }
            else if (AtHall)
            {
                // A few steps away from you in there, down the hallway or up it. The same pictures as Art/Den/look.py hallway and hallfront.
                toAt = toLook = new Vector3((Floor.HallLeft + Floor.HallRight) / 2f, 1.70f, (Floor.HallEnd - Floor.Deep) / 2f);
                Lookout.Turn(ref toAt, ref toLook, ref toFov, aspect, null, mates, Mates(party, View.Hall), Yaw, rise, Lookout.InHall);
            }
            else if (AtBedroom)
            {
                // From where its near wall is missing.
                Lookout.Bed(aspect, out toAt, out toLook, out toFov);
                if (Yaw != 0f || rise != 0f) Lookout.Turn(ref toAt, ref toLook, ref toFov, aspect, 0f, mates, Mates(party, View.Bedroom), Yaw, rise, Lookout.InBedroom);
            }
            else if (AtGarage)
            {
                // From where its near wall is missing.
                Lookout.Garage(aspect, out toAt, out toLook, out toFov);
                if (Yaw != 0f || rise != 0f) Lookout.Turn(ref toAt, ref toLook, ref toFov, aspect, 0f, mates, Mates(party, View.Garage), Yaw, rise, Lookout.InGarage);
            }
            else if (AtCellar)
            {
                // From where its near wall is missing. These two are worked out from the basement's floor up.
                Vector2 who = Flat(party.Guests[Me].At);
                Lookout.Cellar(aspect, who, out toAt, out toLook, out toFov);
                if (Yaw != 0f || rise != 0f) Lookout.Turn(ref toAt, ref toLook, ref toFov, aspect, 0f, mates, Mates(party, View.Cellar), Yaw, rise, Lookout.InCellar);
                toAt = Lookout.Down(toAt); toLook = Lookout.Down(toLook);
            }
            else if (AtStairs)
            {
                // From where the bedroom is, without the wall between, all the way down.
                Vector2 who = Flat(party.Guests[Me].At);
                Lookout.Stairs(aspect, who, out toAt, out toLook, out toFov);
                if (Yaw != 0f || rise != 0f) Lookout.OnStairs(ref toAt, ref toLook, ref toFov, aspect, who, mates, Mates(party, View.Stairs), Yaw, rise);
                toAt = Lookout.Down(toAt); toLook = Lookout.Down(toLook);
            }
            else if (AtAttic)
            {
                // From where its near gable is missing.
                Vector3 feet = party.Guests[Me].Feet;
                Lookout.Attic(aspect, new Vector2(feet.x, feet.z), out toAt, out toLook, out toFov);
                if (Yaw != 0f || rise != 0f) Lookout.Attic(ref toAt, ref toLook, ref toFov, aspect, mates, Mates(party, View.Attic), Yaw, rise);
            }
            else if (AtYard)
            {
                // Over the near fence, leaning after you. The same picture as Art/Den/yard.py look.
                Lookout.Yard(aspect, party.Guests[Me].At, out toAt, out toLook, out toFov);
                if (Yaw != 0f || rise != 0f) Lookout.Turn(ref toAt, ref toLook, ref toFov, aspect, 0f, mates, Mates(party, View.Yard), Yaw, rise, Lookout.InYard);
                if (Yaw != 0f || rise != 0f) toAt = Treehouse.Duck(toAt);
            }
            else if (AtTree) Treehouse.Seen(aspect, party.Guests[Me].Feet, Yaw, rise, out toAt, out toLook, out toFov); // without its roof, like a doll's house
            else
            {
                // From where the fourth wall would be, leaning after whoever walks about.
                Vector2 mid = Vector2.zero;
                int n = 0;
                foreach (var g in party.Guests) if (g.Here && !Floor.InYard(g.At) && !Floor.InGarage(g.At) && !Floor.InAttic(g.At) && !Floor.Below(g.At)) { mid += new Vector2(Mathf.Clamp(g.At.x, -3.6f, 3.9f), Mathf.Clamp(g.At.y, -2f, 2f)); n++; }
                if (n > 0) mid /= n;
                float wide = Mathf.Tan(34.3f * Mathf.Deg2Rad); // what's to be seen from side to side stays the same on narrow windows
                toFov = Mathf.Clamp(2f * Mathf.Atan(wide / aspect) * Mathf.Rad2Deg, 30f, 62f);
                // The same picture as Art/Den/look.py room: high enough to see over the couch, and all of the bar.
                toAt = new Vector3(0.45f + mid.x * 0.14f, 2.35f, -5.75f + mid.y * 0.06f);
                toLook = new Vector3(0.25f + mid.x * 0.20f, 0.65f, 0.6f + mid.y * 0.06f);
                float front = -5.95f, roof = Floor.Tall - Lookout.Under;
                if (view == View.Both)
                {
                    // You in here and somebody in the nook: from behind that, like a doll's house. Not once it's turned: then there'd be nothing where the walls are missing.
                    float back = 1f - Q.Ease(10f, 35f, Mathf.Abs(Yaw));
                    toAt += new Vector3(0.40f, 0.60f, -1.70f) * back;
                    toLook += new Vector3(0.50f, -0.05f, -1.90f) * back;
                    front -= 1.7f * back;
                    roof = Mathf.Lerp(roof, Mathf.Max(3.1f, toAt.y), back);
                    kept = 1f - back;
                }
                if (Yaw != 0f || rise != 0f) Lookout.Orbit(ref toAt, ref toLook, ref toFov, mid, front, Yaw, rise, roof);
            }
            // Into the picture of another room and out of it there's a cut: on the way round everybody would get dizzy. The kitchen's is next to the living room's, unless they've been turned.
            if (view != saw)
            {
                bool apart = Mathf.Abs(Yaw) > 30f;
                if (view == View.Kitchen) beside = !apart;
                else if (saw == View.Kitchen && apart) placed = false;
                saw = view;
            }
            View there = shot == Shot.Pool ? View.Garage : shot == Shot.Table || shot == Shot.Shelf ? View.Nook : shot == Shot.Fridge || shot == Shot.Door ? View.Kitchen : shot == Shot.Wardrobe || shot == Shot.Arrange || shot == Shot.Track || shot == Shot.Arcade ? View.Bedroom
                : shot != Shot.Room || view == View.Both || view == View.Kitchen && beside ? View.Room : view;
            if (there != side) { side = there; placed = false; }
            // And so there is in those rooms, if it's from another side: to somebody who eats, arranges things or picks a game.
            float most = view == View.Kitchen || view == View.Bedroom ? 75f : view == View.Nook ? 100f : 360f;
            if (turning <= 0f && Vector2.Angle(new Vector2(look.x - at.x, look.z - at.z), new Vector2(toLook.x - toAt.x, toLook.z - toAt.z)) > most) placed = false;
            float edge = view == View.Kitchen ? Floor.KitchenLeft : -Floor.Wide;
            bool cut = !placed;
            if (cut) { own = 0f; placed = true; at = toAt; look = toLook; fov = toFov; atSpeed = lookSpeed = Vector3.zero; keep = kept; left = edge; }
            float time = shot == Shot.Room ? Mathf.Lerp(0.42f, 0.07f, Mathf.Clamp01(turning * 4f)) : shot == Shot.Pool ? cueing : 0.34f;
            turning = Mathf.Max(0f, turning - dt);
            at = Vector3.SmoothDamp(at, toAt, ref atSpeed, time, 50f, Mathf.Max(dt, 1e-4f));
            look = Vector3.SmoothDamp(look, toLook, ref lookSpeed, time * 0.8f, 50f, Mathf.Max(dt, 1e-4f));
            fov = Mathf.Lerp(fov, toFov, 1f - Mathf.Exp(-dt * 5f));
            Arrived = (at - toAt).magnitude < near;
            Vector3 eye = at, way = look;
            bool gap = there == View.Room || there == View.Kitchen;
            keep = Mathf.MoveTowards(keep, kept, dt * (gap ? 4f : 1.5f));
            if (gap)
            {
                // Never past the edges of the gap where the near wall is missing.
                left = Mathf.MoveTowards(left, edge, dt * 3f);
                float over = Lookout.Aside(at, look, fov, aspect, Lookout.Front(left), mates, Mates(party, View.Room));
                aside = cut ? over : Mathf.Lerp(aside, over, 1f - Mathf.Exp(-dt * 9f));
                eye.x += aside; way.x += aside;
                Lookout.Keep(ref eye, ref way, fov, aspect, Lookout.Front(left));
                eye = Vector3.Lerp(at, eye, keep); way = Vector3.Lerp(look, way, keep);
            }
            else if (there == View.Bedroom && keep > 0f)
            {
                // On the way there, and to the closet. Whoever arranges things sees more than the gap: there the walls go on (see Walls).
                Lookout.Keep(ref eye, ref way, fov, aspect, Lookout.Bedroom);
                eye = Vector3.Lerp(at, eye, keep); way = Vector3.Lerp(look, way, keep);
            }
            else if (there == View.Garage && keep > 0f)
            {
                Lookout.Keep(ref eye, ref way, fov, aspect, Lookout.GarageGap);
                eye = Vector3.Lerp(at, eye, keep); way = Vector3.Lerp(look, way, keep);
            }
            else if (there == View.Cellar || there == View.Stairs)
            {
                eye = Lookout.Up(eye); way = Lookout.Up(way);
                Lookout.Keep(ref eye, ref way, fov, aspect, there == View.Cellar ? Lookout.CellarGap : Lookout.StairsGap);
                eye = Lookout.Down(eye); way = Lookout.Down(way);
            }
            cam.transform.position = eye;
            if (shot == Shot.Wormhole) { float t = party.Guests[whom].Clock; way += Wormhole.Shake(t) * new Vector3(Mathf.Sin(t * 61f), Mathf.Sin(t * 77f + 1f), 0f); }
            cam.transform.rotation = Quaternion.LookRotation(way - eye);
            cam.fieldOfView = fov;
            Walls(gap ? eye.z > Lookout.Shut : there == View.Cellar || there == View.Stairs ? DenBasement.Holds(eye) : Within(eye));
            Seen(party);
            shown.Clear();
            if (there == View.Bedroom)
            {
                if (shot == Shot.Track) shown.Add(new Vector3(Track.At.x, 0.05f, Track.At.y));
                else if (shot != Shot.Arrange && shot != Shot.Arcade)
                    for (int p = 0; p < Kids.Length; p++) if (party.Guests[p].Here && p == Me && where[p] == View.Bedroom) shown.Add(new Vector3(party.Guests[p].At.x, 0.75f, party.Guests[p].At.y));
                if (shot == Shot.Wardrobe) shown.Add(Floor.ClosetKnob);
            }
            Nest.Clear(eye, shown);
        }

        Vector3 cueAt, cueLook; // where the camera was behind the cue when they shot
        float cueing = 0.42f;   // how fast it follows now

        /// <summary>At the table in the garage, and at air hockey from their own end of it, at foosball from their side. At pool, the one who shoots: behind the cue, or from above, and up a little to see how it goes. The other one: from where they stand.</summary>
        void Cueing(Party party, float aspect, out Vector3 toAt, out Vector3 toLook, out float toFov)
        {
            if (!party.Axle.Rests)
            {
                cueing = 0.30f;
                Lookout.Flip(party.Guests[Me].At, aspect, out toAt, out toLook, out toFov);
                return;
            }
            if (party.Axle.Top == Tabletop.Hockey)
            {
                cueing = 0.30f;
                if (PoolAbove) Lookout.Above(party.Pool, aspect, out toAt, out toLook, out toFov); else Lookout.Hockey(party.Guests[Me].Cue, aspect, out toAt, out toLook, out toFov);
                return;
            }
            if (party.Axle.Top == Tabletop.Foosball) { cueing = 0.30f; Lookout.Foosball(party.Guests[Me].Cue, PoolAbove, aspect, out toAt, out toLook, out toFov); return; }
            var table = party.Pool;
            bool mine = table.Shooter(party) == Me && !table.Idle;
            Lookout.Cue(table, PoolTilt, aspect, out toAt, out toLook, out toFov);
            if (PoolAbove || mine && table.Placing && table.Game.Winner < 0) { Lookout.Above(table, aspect, out toAt, out toLook, out toFov); cueing = 0.22f; cueAt = toAt; cueLook = toLook; return; }
            if (mine && !table.Game.Moving && table.Game.Winner < 0) { cueing = table.Rest < 0.9f ? 0.28f : Mathf.MoveTowards(cueing, 0.055f, Time.unscaledDeltaTime * 0.3f); cueAt = toAt; cueLook = toLook; return; }
            if (mine)
            {
                cueing = 0.42f;
                toAt = cueAt; toAt.y = Mathf.Max(toAt.y, Pool.High + 0.72f);
                Vector3 ball = table.Game.At[0].Gone ? Pool.On(0f, 0f) : table.Ball(0);
                toLook = Vector3.Lerp(Pool.On(0f, 0f), ball, 0.5f);
                return;
            }
            cueing = 0.42f;
            Lookout.Watch(table, party.Guests[Me].At, aspect, out toAt, out toLook, out toFov);
        }

        bool walled;
        float keep = 1f, left = -Floor.Wide, aside; // how much of Lookout.Keep it does, where the gap ends for it, and how far to the right it has gone to see everybody
        readonly Vector2[] mates = new Vector2[Party.Most];

        /// <summary>Where on the floor of a picture somebody is: the basement is right below, whatever the plan says.</summary>
        static Vector2 Flat(Vector2 at) { Vector3 p = Floor.World(at); return new Vector2(p.x, p.z); }

        /// <summary>Puts down in mates where you are, if it's in that room. How many there are.</summary>
        int Mates(Party party, View room)
        {
            int few = 0;
            for (int p = 0; p < Kids.Length; p++) if (party.Guests[p].Here && p == Me && where[p] == room) { var feet = party.Guests[p].Feet; mates[few++] = new Vector2(feet.x, feet.z); }
            return few;
        }

        bool garaged; // the camera's picture is one of the garage
        /// <summary>What's outside of the house is only there if the camera can see it.</summary>
        void Seen(Party party) => garaged = Before(cam, Own ? View.Room : side, party);

        /// <summary>Before a camera looks. of: what its picture is of, if it's from outside. Returns whether that's the garage.</summary>
        bool Before(Camera c, View of, Party party)
        {
            Basement.For(c, of == View.Cellar ? DenBasement.Of.Cellar : of == View.Stairs ? DenBasement.Of.Stairs : DenBasement.Of.House, party, walled);
            if (house.activeSelf == Basement.Alone) house.SetActive(!Basement.Alone);
            Yard.For(c, Basement.Alone, of == View.Tree, !Treehouse.Aloft(party.Guests[Me].At));
            // From the top of the basement's stairs, with the door open, the garage's own door may be in sight.
            Vector3 eye = c.transform.position;
            bool never = of == View.Cellar || of == View.Stairs || Basement.Alone || DenBasement.Holds(eye) && eye.y < 0.1f;
            bool up = DenAttic.Up(c, of == View.Attic), parked = Garage.For(c, of == View.Garage, up, Attic.Ajar, never);
            Attic.For(c, up, of != View.Garage, Garage.Drawn);
            return parked;
        }

        static bool Within(Vector3 at) => at.z > Lookout.Shut || DenBasement.Holds(at) || Floor.InYard(new Vector2(at.x, at.z)) || at.z > -Floor.Deep - Floor.NookDeep && at.y < Floor.NookTall && at.x > Floor.NookLeft && at.x < Floor.NookRight
            || at.y < Floor.BedTall - 0.1f && at.x < Floor.HallRight && (at.x > Floor.HallLeft ? at.z > Floor.HallEnd : at.x > Floor.BedLeft && at.z > Floor.BedNear);

        /// <summary>The near wall, and whatever is behind it, is only there for whoever is on this side of it. From outside you see the bedroom if that's what the picture is of.
        /// The bedroom's other walls go on past it then, and through its door you see the hallway.</summary>
        void Walls(bool within)
        {
            walled = within;
            bool beyond = !within && side == View.Bedroom, bed = within || beyond || AtBedroom;
            Show(behind, within || beyond); Show(Nest.Near, within); Show(Nest.Past, beyond);
            Show(bedroom, bed); Show(Nest.Inside, bed);
            Show(carpets, bed);
            Decor.Look(within, beyond, bed);
            Games.Shelved = within;
        }

        static void Show(List<Renderer> all, bool on) { foreach (var r in all) if (r.enabled != on) r.enabled = on; }

        const float TvFill = 0.88f;

        /// <summary>Where the TV's glass is on the screen, in pixels from the top left.</summary>
        public Rect Glass
        {
            get
            {
                var set = Floor.Tvs[facing];
                Vector3 corner = set.Right * (set.Wide / 2f) + Vector3.down * (set.Tall / 2f), a = cam.WorldToScreenPoint(set.Screen - corner), b = cam.WorldToScreenPoint(set.Screen + corner);
                return Rect.MinMaxRect(a.x, Screen.height - a.y, b.x, Screen.height - b.y);
            }
        }

        /// <summary>Where a pixel, from the bottom left, is on the pool table, in the game's own metres. It doesn't have to be on the cloth.</summary>
        public bool OnTable(Vector2 pixel, out Vector2 at, float up = Pool.Ball)
        {
            Ray ray = cam.ScreenPointToRay(pixel);
            at = Vector2.zero;
            if (ray.direction.y > -0.05f) return false;
            Vector3 p = ray.GetPoint((ray.origin.y - Pool.High - up) / -ray.direction.y);
            at = Pool.Off(p);
            return true;
        }

        /// <summary>Where a pixel, from the bottom left, is in the arcade's picture: its own pixels, y up, from the middle. What's next to the glass counts as its edge.</summary>
        public bool OnArcade(Vector2 pixel, out Vector2 at)
        {
            Ray ray = cam.ScreenPointToRay(pixel);
            at = Vector2.zero;
            Vector3 in_ = Quaternion.Euler(0f, Floor.ArcadeFace, 0f) * Vector3.forward, right = new Vector3(in_.z, 0f, -in_.x);
            float into = Vector3.Dot(ray.direction, in_);
            if (into < 0.05f) return false;
            Vector3 p = ray.GetPoint(Vector3.Dot(Floor.ArcadeGlass - ray.origin, in_) / into) - Floor.ArcadeGlass;
            at = new Vector2(Mathf.Clamp(Vector3.Dot(p, right) / Floor.ArcadeWide, -0.5f, 0.5f) * VectorSector.ViewWide, Mathf.Clamp(p.y / Floor.ArcadeTall, -0.5f, 0.5f) * VectorSector.ViewTall);
            return true;
        }

        /// <summary>A spot in the room on the screen, in pixels from the top left. False if it's behind the camera.</summary>
        public bool Find(Vector3 p, out Vector2 pixel)
        {
            Vector3 s = cam.WorldToScreenPoint(p);
            pixel = new Vector2(s.x, Screen.height - s.y);
            return s.z > 0.1f;
        }

        /// <summary>There's no wall between the camera and this spot. From outside there never is, but for the pictures of the hallway, the bedroom and, once it's inside, the kitchen.
        /// Between the house and the yard there's always one, with the sliding door in it.</summary>
        public bool Sees(Vector3 p)
        {
            Vector3 eye = cam.transform.position;
            bool under = DenBasement.Holds(p);
            if (!Own && (AtCellar || AtStairs) && !DenBasement.Holds(eye)) return under && Floor.OnStairs(Floor.OnPlan(p)) == AtStairs; // from outside, where a wall is missing
            if (under || DenBasement.Holds(eye)) return Floor.Sees(eye, p);
            if (Floor.InYard(new Vector2(eye.x, eye.z))) return Floor.Sees(eye, p);
            bool up = Floor.Upstairs(p);
            if (side == View.Attic && !Own) return up; // from outside, where its gable is missing
            bool inside = Floor.InGarage(new Vector2(eye.x, eye.z)), parked = Floor.InGarage(new Vector2(p.x, p.z));
            if (inside) return Floor.Sees(eye, p);
            if (garaged) return parked && !up; // from outside, where its wall is missing
            if (parked) return Floor.ThroughGarageDoor(eye, p, out _) && Floor.Sees(eye, p);
            if (Floor.InYard(new Vector2(p.x, p.z)) && !Floor.ThroughYardDoor(eye, p, out p)) return false;
            return !Own && !AtHall && !AtBedroom && !(view == View.Kitchen && walled) || Floor.Sees(eye, p);
        }

        /// <summary>The same for a lamp's switch: it's on a wall, so from outside you only get to it in the picture of its own room.</summary>
        public bool Sees(Lamp lamp, Vector3 p) => Sees(p) && (Own || lamp <= Lamp.Table || lamp == Lamp.Fan || (lamp == Lamp.Hall ? AtHall : lamp == Lamp.Bed ? AtBedroom : lamp == Lamp.Garage ? AtGarage : lamp == Lamp.Cellar ? AtStairs || AtCellar : lamp == Lamp.Nook ? view == View.Nook || view == View.Both : view == View.Kitchen));

        /// <summary>What's under this pixel, from the bottom left, of the game on the table: a column of the rack, a square, a card. -1: nothing.</summary>
        public int Cell(Vector2 pixel, GameTable table)
        {
            var kind = table.Kind;
            Ray ray = cam.ScreenPointToRay(pixel);
            if (table.Board is Tower tower) return tower.Held ? tower.Above(ray.origin, ray.direction) : tower.Under(ray.origin, ray.direction);
            if (kind > Toy.Pairs) return Games.Cards.Under(ray);
            if (kind == Toy.Four)
            {
                Vector3 low = Floor.Hole(0, -0.5f);
                if (Mathf.Abs(ray.direction.x) < 1e-3f) return -1;
                float far = (low.x - ray.origin.x) / ray.direction.x;
                if (far <= 0f || far > 2f) return -1;
                Vector3 p = ray.GetPoint(far);
                float column = (p.z - low.z) / Floor.RackStep + 0.5f;
                return p.y < low.y - 0.02f || p.y > low.y + Four.Tall * Floor.RackStep + 0.16f || column < -0.3f || column > Four.Wide + 0.3f ? -1 : Mathf.Clamp((int)Mathf.Floor(column), 0, Four.Wide - 1);
            }
            Vector3 first = Floor.Place(kind, 0);
            if (ray.direction.y > -0.05f) return -1;
            Vector3 on = ray.GetPoint((first.y - ray.origin.y) / ray.direction.y) - first;
            int wide = kind == Toy.Pairs ? Pairs.Columns : 8, long_ = kind == Toy.Pairs ? Pairs.Rows : 8;
            Vector3 next = Floor.Place(kind, wide + 1) - first; // one further along and across
            int row = Mathf.RoundToInt(on.x / next.x), col = Mathf.RoundToInt(on.z / next.z);
            if (kind == Toy.Chess || kind == Toy.FastChess)
                for (float up = 0.066f; up > 0f; up -= 0.003f) // chessmen are tall: whichever the pointer is on comes first
                {
                    Vector3 off = ray.GetPoint((first.y + up - ray.origin.y) / ray.direction.y) - first;
                    int r = Mathf.RoundToInt(off.x / next.x), c = Mathf.RoundToInt(off.z / next.z);
                    if (r < 0 || r > 7 || c < 0 || c > 7) continue;
                    var men = (Pieces)table.Board;
                    if (men.Whose(r * 8 + c) >= 0 && Floor.High(men.Kind(r * 8 + c)) >= up && new Vector2(off.x - r * next.x, off.z - c * next.z).magnitude < Floor.ChessRound * 0.8f) return r * 8 + c;
                }
            return row < 0 || row >= long_ || col < 0 || col >= wide ? -1 : row * wide + col;
        }

        /// <summary>The box on the shelf that's under this pixel, from the bottom left, or -1.</summary>
        public int Box(Vector2 pixel)
        {
            Ray ray = cam.ScreenPointToRay(pixel);
            if (ray.direction.z > -1e-3f) return -1;
            Vector3 p = ray.GetPoint((Floor.BoxOut + 0.03f - ray.origin.z) / ray.direction.z);
            for (int i = 0; i < ToyBox.Boxes; i++)
            {
                Vector3 off = p - Floor.Box(i), size = Floor.BoxSize(i);
                if (Mathf.Abs(off.x) < size.x * 0.5f + 0.03f && off.y > -0.04f && off.y < size.y + 0.06f) return i;
            }
            return -1;
        }

        /// <summary>What's under this pixel, from the bottom left, of what's in the fridge.</summary>
        public Food Dish(Vector2 pixel)
        {
            Food nearest = Food.None;
            float least = Screen.height * 0.12f;
            foreach (var d in Den.Sim.Kitchen.Menu)
            {
                Vector3 s = cam.WorldToScreenPoint(Floor.OnShelf(d.Food) + Vector3.up * 0.04f);
                float far = new Vector2(s.x - pixel.x, s.y - pixel.y).magnitude;
                if (s.z > 0f && far < least) { least = far; nearest = d.Food; }
            }
            return nearest;
        }

        /// <summary>Where on the fridge's door this pixel is, from the bottom left: along it from its hinge, and up. It's shut.</summary>
        public bool OnDoor(Vector2 pixel, out Vector2 at)
        {
            Ray ray = cam.ScreenPointToRay(pixel);
            at = Vector2.zero;
            if (ray.direction.x > -1e-3f) return false;
            Vector3 p = ray.GetPoint((DenPolaroid.On(Vector2.zero).x - ray.origin.x) / ray.direction.x) - DenPolaroid.On(Vector2.zero);
            at = new Vector2(-p.z, p.y); // it hinges on the end nearest the TV's wall
            return true;
        }

        /// <summary>From the camera through this pixel, from the bottom left.</summary>
        public Ray Through(Vector2 pixel) => cam.ScreenPointToRay(pixel);

        /// <summary>The near wall is there: the camera is on this side of it.</summary>
        public bool Walled => walled;

        /// <summary>Where a click lands on the floor. pixel: from the bottom left. tv: it was this TV, or -1.</summary>
        public bool Click(Vector2 pixel, out Vector2 floor, out int tv)
        {
            floor = Vector2.zero;
            Ray ray = cam.ScreenPointToRay(pixel);
            tv = -1;
            for (int i = 0; i < Floor.Tvs.Length; i++)
            {
                var set = Floor.Tvs[i];
                float into = -Vector3.Dot(ray.direction, set.Out);
                if (into < 1e-3f) continue;
                Vector3 on = ray.GetPoint(Vector3.Dot(ray.origin - set.Screen, set.Out) / into) - set.Screen;
                if (Mathf.Abs(Vector3.Dot(on, set.Right)) < set.Wide * 0.5f + 0.13f && Mathf.Abs(on.y) < set.Tall * 0.5f + 0.13f && Sees(set.Screen + set.Out * 0.1f)) tv = i;
            }
            if (AtCellar || AtStairs) return Basement.Under(ray, out floor);
            if ((AtTree || AtYard) && Treehouse.Clicked(ray.origin, ray.direction, AtTree && !Own, out floor)) return true;
            if (ray.direction.y > -0.01f) return tv >= 0;
            bool up = side == View.Attic;
            Vector3 p = ray.GetPoint((ray.origin.y - (up ? Floor.AtticUp : 0f)) / -ray.direction.y);
            if (up) { floor = Floor.OnPlan(p.x, p.z); return true; }
            floor = new Vector2(p.x, p.z);
            if (!Own && AtBedroom && (p.z > Floor.BedFar || !Floor.Sees(cam.transform.position, p))) floor = new Vector2(Mathf.Clamp(p.x, Floor.BedLeft, Floor.BedRight), Mathf.Clamp(p.z, Floor.BedNear, Floor.BedFar)); // that was the wall
            return true;
        }
    }
}
