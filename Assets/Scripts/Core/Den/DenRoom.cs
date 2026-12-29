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
        public enum Shot { Room, Tv, Wardrobe, Table, Shelf, Arcade, Fridge, Parcel, Door, Arrange, Track }

        /// <summary>Something else is all there is to see: the face-off's stage, which stands right where the room is. Then the room, with everything in it, has to be out of the way.</summary>
        public bool Covered { set { if (covered != value) { covered = value; root.SetActive(here && !covered); } } }
        bool here = true, covered;
        /// <summary>What the room's own picture shows: one of the rooms, or all of it from further away.</summary>
        enum View { Room, Nook, Kitchen, Hall, Bedroom, Both }

        readonly GameObject root;
        readonly Transform door, closet;
        readonly List<Renderer> behind = new List<Renderer>(), bedroom = new List<Renderer>(), carpets = new List<Renderer>(); // the wall that the camera looks through and the hallway behind it, the bedroom, and what you walk on in both
        readonly Material[] tvs = new Material[2]; // the big one's glass and the small one's
        readonly DenModel[] cups = new DenModel[Locker.Cups.Length];
        readonly bool[] stands = new bool[Locker.Cups.Length];
        readonly DenCable[] cables = new DenCable[Party.Most];
        readonly Vector3[] plugs = new Vector3[Party.Most], outs = new Vector3[Party.Most]; // where each one is plugged in
        readonly Vector4[] balls = new Vector4[DenLook.Balls];
        readonly Camera cam, second; // the other one is for two at this machine who both see through their own eyes
        public readonly DenKid[] Kids = new DenKid[Party.Most];
        /// <summary>The games in the nook.</summary>
        public readonly DenGames Games;
        /// <summary>The fridge, the microwave, and what comes out of them.</summary>
        public readonly DenKitchen Kitchen;
        readonly DenTreats treats;
        /// <summary>The cabinet in the corner.</summary>
        public readonly DenArcade Arcade;
        /// <summary>The catalogue, the shoebox, and what's in the mail.</summary>
        public readonly DenShop Shop;
        /// <summary>The instant camera, the album, and the favourites on the fridge.</summary>
        public readonly DenPolaroid Polaroid;
        /// <summary>The bedroom, and what's in it.</summary>
        public readonly DenNest Nest;
        /// <summary>Everything in the other rooms that the dev mode can move.</summary>
        public readonly DenDecor Decor;
        /// <summary>In the dev mode the camera goes wherever it's flown to, and looks that way: degrees to the right, and down. Null the rest of the time.</summary>
        public (Vector3 at, float yaw, float pitch)? Flown;
        /// <summary>The track that they race on, for that shot.</summary>
        public Put Track;
        readonly List<Vector3> shown = new List<Vector3>(); // what mustn't be behind the furniture
        readonly Camera shutter; // it only looks when somebody takes a picture
        /// <summary>Which guests are played at this machine, a bit each.</summary>
        public int Ours = 1;

        Vector3 at, look, atSpeed, lookSpeed;
        float lamps = 1f, fov = 40f;
        readonly float[] menu = new float[2], noise = new float[2];
        bool placed;
        int facing; // the TV that the camera is in front of, for that shot
        int through = -1; // whose eyes it looks through at the table

        /// <summary>How far the room has been turned, in degrees: 0 is the picture from where the wall is missing. And how much higher the camera is than there.</summary>
        public float Yaw { get; private set; }
        float rise, turning;
        View view;
        View side;                                           // the camera is where you see that room from
        View saw;                                            // what the picture was of a frame ago
        bool beside = true;                                  // it went into the kitchen without a cut
        readonly View[] where = new View[Party.Most];        // which room they're in
        bool split;                                          // ours are in more than one room, down the hallway too
        float ajar;                                          // how far the closet is open, 0 to 1
        readonly float[] ahead = new float[Party.Most];      // which way is up for whoever walks

        /// <summary>The room's picture is of the nook.</summary>
        public bool AtNook => view == View.Nook;
        /// <summary>It's of the hallway, or of the bedroom.</summary>
        public bool AtHall => view == View.Hall;
        public bool AtBedroom => view == View.Bedroom;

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
            if (Views == 0) placed = false; // through their own eyes nobody has seen it turned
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
        readonly int[] seers = new int[2];                  // whose picture is on the left (or all there is) and whose on the right
        float into = 1f, fromFov;                           // how far the camera has got from where it was into their head, 0 to 1
        Vector3 fromAt;
        Quaternion fromTurn;

        /// <summary>How many pictures there are through somebody's own eyes. 0: the room is seen from outside.</summary>
        public int Views { get; private set; }
        /// <summary>Which of them is this guest's, or -1.</summary>
        public int ViewOf(int p) { for (int v = 0; v < Views; v++) if (seers[v] == p) return v; return -1; }
        /// <summary>Which way a guest looks who sees through their own eyes, for Guest.Step.</summary>
        public float? Facing(int p) => ViewOf(p) >= 0 ? gazes[p].Yaw : (float?)null;
        /// <summary>That and how far down, for whoever points the instant camera. False if they don't see the room.</summary>
        public bool Aims(int p, out float yaw, out float pitch) { yaw = gazes[p].Yaw; pitch = gazes[p].Pitch; return ViewOf(p) >= 0; }
        readonly bool[] selfies = new bool[Party.Most], posing = new bool[Party.Most]; // it looks back at them, and somebody else's looks at them
        readonly float[] raised = new float[Party.Most];                               // how far they've got it up to their eye, 0 to 1
        /// <summary>Turns their gaze, in degrees to the right and down.</summary>
        public void Look(int p, Vector2 by) => turns[p] += by;
        /// <summary>Where one of the pictures is on the screen, in pixels from the top left. They're side by side, so it doesn't matter where from.</summary>
        public Rect Pane(int view) => Views < 2 ? new Rect(0f, 0f, Screen.width, Screen.height) : new Rect(Screen.width * 0.5f * view, 0f, Screen.width * 0.5f, Screen.height);

        /// <summary>
        /// Where a player's keys or stick take their guest. All rooms are turned alike, so that's the same in each of them. If the picture does jump
        /// while they walk, out of their own eyes, up stays what it was until they let go.
        /// </summary>
        public Vector2 Across(int p, Vector2 stick)
        {
            if (ViewOf(p) >= 0) return Turned(stick, ahead[p] = gazes[p].Yaw + (selfies[p] ? 180f : 0f));
            if (stick.sqrMagnitude < 0.02f || Mathf.Abs(Mathf.DeltaAngle(Yaw, ahead[p])) < 60f) ahead[p] = Yaw;
            return Turned(stick, ahead[p]);
        }

        /// <summary>The camera is where it wants to be, or nearly.</summary>
        public bool Arrived { get; private set; }

        public DenRoom()
        {
            DenLook.Prepare();
            root = new GameObject("Living room");
            var room = DenLook.Add("Room", root.transform, true);
            for (int i = 0; i < 2; i++)
            {
                tvs[i] = DenLook.Screen();
                foreach (var (part, _, r) in room.All) if (part == (i == 0 ? "Screen" : "Screen2")) r.sharedMaterial = tvs[i];
            }
            foreach (var (part, _, r) in room.All)
            {
                if (part == "Near") behind.Add(r);
                else if (part == "Bed") r.gameObject.SetActive(false); // it only stood in for the real one while the light was baked
                else if (part == "Hall") carpets.Add(r);
            }
            Games = new DenGames(root.transform);
            Kitchen = new DenKitchen(root.transform);
            treats = new DenTreats(root.transform);
            Arcade = new DenArcade(root.transform, room);
            Shop = new DenShop(root.transform);
            Nest = new DenNest(root.transform);
            Decor = new DenDecor(root.transform, room, Nest);
            Polaroid = new DenPolaroid(root.transform, Kitchen.Fridge);
            var leaf = DenLook.Add("Door", root.transform);
            door = leaf.Root;
            door.localPosition = new Vector3(Floor.Hinge.x, 0f, Floor.Hinge.y);
            leaf = DenLook.Add("ClosetDoor", root.transform);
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
                cups[i] = DenLook.Add("Trophy", root.transform);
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
            second = Eye(1);
            second.enabled = false;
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
            c.farClipPlane = 40f;
            c.cullingMask &= ~(1 << Make.PrivateLayer(view)); // see DenKid.Behind
            var fx = c.GetComponent<PostFx>();
            fx.Set(0.55f, 0.8f, 0.42f, 1.08f, 0.18f);
            fx.Occlusion = 0.35f;
            return c;
        }

        public bool Shown
        {
            get => here;
            set { if (here != value) { here = value; root.SetActive(here && !covered); placed = false; Split(0); } }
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

        /// <summary>One frame. tv: which one, and whom: the guest at the closet, at the table, at the shelf, at the fridge, at the arcade or with a parcel, for those shots. eyes: who sees the room through their own, a bit each. light: how bright the lamps are.</summary>
        public void Step(Party party, Shot shot, int tv, int whom, int eyes, float light, float dt)
        {
            float t = Time.unscaledTime;
            if (!Shown) return;
            Watch(party);
            Open(party, shot == Shot.Room ? eyes : 0);
            if (Flown.HasValue) Fly(Flown.Value.at, Quaternion.LookRotation(Gaze.To(Flown.Value.yaw, Flown.Value.pitch)));
            else if (Views == 0) Aim(party, shot, tv, whom, dt);
            Pose(party);
            Games.Step(party, t, dt);
            Arcade.Step(party, party.Player >= 0 && (Ours >> party.Player & 1) != 0, dt);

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
                if ((shot == Shot.Fridge || shot == Shot.Door) && where[p] == View.Kitchen && g.Now != Doing.Snacking) Kids[p].Behind(Make.PrivateLayer(0), false, true); // they'd be all you see
                else if (ViewOf(p) >= 0 && selfies[p]) Kids[p].Behind(0);
                else if (ViewOf(p) >= 0 && g.Lens == Lens.Eye && into >= 1f) Kids[p].Behind(Make.PrivateLayer(ViewOf(p)), false, true); // through the finder you see none of yourself
                else if (ViewOf(p) >= 0) Kids[p].Behind(into >= 1f || ViewOf(p) > 0 || (cam.transform.position - Kids[p].Face).magnitude < 0.5f ? Make.PrivateLayer(ViewOf(p)) : 0, closer[p] < 0.5f);
                else Kids[p].Behind(sits && shot == Shot.Table && p == whom && (at - Eyes(g, party.Table)).magnitude < 0.36f || shot == Shot.Arcade && p == whom && (at - ArcadeEyes).magnitude < 0.6f || shot == Shot.Shelf && !g.Down && where[p] == View.Nook && Mathf.Abs(g.At.x - Floor.NookX) < 0.95f ? Make.PrivateLayer(0) : 0);
                Kids[p].Show(g, t + p * 3.3f, dt, Looks(party, p));
                int port = party.Port(g);
                if (port >= 0)
                {
                    var set = Floor.Tvs[g.Tv];
                    bool there = g.Plug > 0.9f && outs[p] == set.Out;
                    plugs[p] = Vector3.Lerp(plugs[p], set.Port(port), there ? 1f - Mathf.Exp(-dt * 12f) : 1f); // moved over for somebody with a lower number
                    outs[p] = set.Out;
                }
                cables[p].Show(g.Here && Kids[p].Stance.PadShown, Kids[p], g, plugs[p], outs[p], p % 2 == 0 ? -1f : 1f, dt);
                if (g.Here) Kids[p].Balls(balls, bodies++ * DenKid.BallCount);
            }
            Shop.Step(party, Kids, dt);
            Polaroid.Step(party, Kids, party.Holder >= 0 ? ViewOf(party.Holder) : -1, dt);
            DenLook.Shade(balls, bodies * DenKid.BallCount);
            Kitchen.Step(party, Kids, t, dt);
            treats.Step(party, Kids, t, dt);
            for (int v = 0; v < Views; v++) See(party, v, dt);
            Outdoors(Mathf.MoveTowards(own, Views > 0 || Flown.HasValue ? 1f : 0f, dt / 0.45f));

            float open = Q.Ease(party.Door);
            door.localRotation = Quaternion.Euler(0f, Floor.DoorTurn * open, 0f);
            ajar = Mathf.MoveTowards(ajar, dressing ? 1f : 0f, dt / 0.7f);
            closet.localPosition = new Vector3(Floor.ClosetHinge.x, 0f, Floor.ClosetHinge.y + Nest.Pushed);
            closet.localRotation = Quaternion.Euler(0f, -Floor.ClosetTurn * Q.Ease(ajar), 0f);

            lamps = Mathf.MoveTowards(lamps, light, dt * 5f);
            Vector3 big = Glow(party, 0, t, dt), small = Glow(party, 1, t, dt);
            DenLook.Light(lamps, big, small, Mathf.Clamp01(party.Door * 1.4f));
            Nest.Step(t);
            Decor.Step(t);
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
            if (ViewOf(p) >= 0) return new Vector3(g.At.x, Kids[p].Face.y, g.At.y) + gazes[p].Way * 3f;
            foreach (var o in party.Guests)
                if (o != g && (o.Now == Doing.Entering && party.Door > 0.5f || o.Now == Doing.Greeting)) return Kids[party.Number(o)].Face; // hello!
            if (posing[p]) return Kids[party.Holder].Face; // say cheese
            bool friend = other != null;
            Vector3 screen = Floor.Tvs[Mathf.Max(0, g.Tv)].Screen, face = friend ? Kids[party.Number(other)].Face : screen;
            if (g.Side >= 0) return AtTable(party, p, g.Side);
            switch (g.Now)
            {
                case Doing.Seated: case Doing.Unpacking: case Doing.Linked: case Doing.Sitting:
                    // A look at each other now and then.
                    return friend && other.Down && Mathf.Repeat(Time.unscaledTime * 0.13f + p * 0.37f, 1f) > 0.9f ? face : screen;
                case Doing.Greeting: return friend ? face : cam.transform.position;
                case Doing.Dressing: return cam.transform.position;
                case Doing.Arcade: return Floor.ArcadeGlass;
                case Doing.Snacking: return g.Clock < Den.Sim.Kitchen.ShutAt ? Floor.OnShelf(g.Snack) : g.Clock < Den.Sim.Kitchen.EatsAt(g.Snack) ? Floor.InMicro : new Vector3(g.At.x, 1.0f, g.At.y) + Quaternion.Euler(0f, Floor.EatTurn, 0f) * Vector3.forward * 3f;
                case Doing.Reading: case Doing.Closing: return new Vector3(Floor.Thing("Catalogue").At.x + 0.02f, Floor.KitchenTop, Floor.Thing("Catalogue").At.y + 0.8f * g.Tip.x); // whatever their finger is on
                case Doing.Mailing when g.Clock > 0f: return Floor.MailSlot;
                case Doing.Fetching when !g.Boxed && g.Clock > 0f: return new Vector3(Floor.Doorstep.x, 0.15f, Floor.Doorstep.y);
                case Doing.Unboxing:
                    Vector3 to = Quaternion.Euler(0f, g.Turn, 0f) * Vector3.forward;
                    return new Vector3(g.At.x, 0f, g.At.y) + (g.Clock < Guest.OpenedAt - 0.2f ? to * 0.38f + Vector3.up * 0.15f : to * 3f + Vector3.up * 1.2f);
                default:
                    Vector3 ahead = Quaternion.Euler(0f, g.Turn, 0f) * Vector3.forward;
                    return friend && (face - new Vector3(g.At.x, face.y, g.At.y)).magnitude < 1.6f ? face : new Vector3(g.At.x, 1.05f, g.At.y) + ahead * 3f;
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
            Kids[p].Shown = true;
            if (outside) Walls(false);
            Outdoors(seen);
            root.SetActive(here && !covered);
            return picture;
        }

        float own;
        /// <summary>Whether what's outside looks the way it does from right there, through somebody's own eyes, or from up where the room's camera hangs: 1 or 0, or on the way. See Yonder in Den.cginc.</summary>
        void Outdoors(float how) => Shader.SetGlobalFloat(ownEyes, Q.Ease(own = how));
        static readonly int ownEyes = Shader.PropertyToID("_DenOwn");

        /// <summary>Where the picture's frame is for whoever aims in this view, in pixels from the top left.</summary>
        public Rect Frame(int view)
        {
            var pane = Pane(view);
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

        // ---------------------------------------------------------------- camera

        /// <summary>Where the eyes of somebody at the table are: a little lower than they really are, to look the other one in the face past the rack, or further up, to look down on a board.</summary>
        static Vector3 Eyes(Guest g, GameTable table) => table.Kind == Toy.Four ? new Vector3(g.At.x, 0.99f, g.At.y) - Floor.Ahead(g.Side) * 0.01f : table.Board is Tower tower ? new Vector3(g.At.x, Mathf.Lerp(1.04f, 1.17f, Grown(tower)), g.At.y) - Floor.Ahead(g.Side) * 0.08f : new Vector3(g.At.x, EyesUp, g.At.y) + Floor.Ahead(g.Side) * 0.05f;
        const float EyesUp = 1.20f;
        /// <summary>How much higher the tower is than it was, 0 to 1. Once it's down there's no need to look up any more.</summary>
        static float Grown(Tower tower) => tower.Over ? 0f : (tower.Levels - Tower.Start0) / (float)(Tower.Most - Tower.Start0);
        /// <summary>In front of the arcade's glass, a little above it, to see the panel as well.</summary>
        static readonly Vector3 ArcadeEyes = new Vector3(1.80f, 1.20f, Floor.ArcadeZ), ArcadeLook = new Vector3(2.388f, 1.035f, Floor.ArcadeZ);
        const float ArcadeFov = 46f;
        static float ArcadeOpen(float aspect) => Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(ArcadeFov * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1f, 1.5f / aspect)) * Mathf.Rad2Deg, ArcadeFov, 84f);

        /// <summary>Which room this is. was: the one they were in, which takes a step more to get out of.</summary>
        static View Which(Vector2 at, View was)
        {
            if (Floor.InKitchen(at, was == View.Kitchen ? -0.15f : 0.18f)) return View.Kitchen;
            if (Floor.InBedroom(at, was == View.Bedroom ? -0.15f : 0.12f)) return View.Bedroom;
            if (at.y > (was == View.Room || was == View.Kitchen ? -Floor.Deep - 0.12f : -Floor.Deep + 0.2f)) return View.Room;
            return at.x > Floor.BathWall ? View.Nook : View.Hall;
        }

        /// <summary>Who's in which room, and what the room's picture has to show for it.</summary>
        void Watch(Party party)
        {
            int ours = 0; // a bit for every room that one of ours is in
            bool nook = false;
            for (int p = 0; p < where.Length; p++)
            {
                var g = party.Guests[p];
                where[p] = g.Here ? Which(g.At, where[p]) : View.Room;
                nook |= where[p] == View.Nook;
                if (g.Here && (Ours >> p & 1) != 0) ours |= 1 << (int)where[p];
            }
            split = false;
            for (var v = View.Nook; v < View.Both; v++) if (ours == 1 << (int)v) { view = v; return; } // all of ours are in there
            split = (ours & (1 << (int)View.Hall | 1 << (int)View.Bedroom)) != 0;
            // Over the bar you see into the kitchen from anywhere, so it only gets a picture of its own if there's nobody else to see. Where others are down the hallway is their business.
            view = nook || split ? View.Both : View.Room;
        }

        /// <summary>Whose eyes the room is seen through from now on.</summary>
        void Open(Party party, int eyes)
        {
            int was = Views, first = seers[0], n = 0, before = 0; // as they were
            for (int v = 0; v < was; v++) before |= 1 << seers[v];
            for (int p = 0; p < Party.Most && n < seers.Length; p++)
            {
                if ((eyes >> p & 1) == 0) continue;
                seers[n++] = p;
                if ((before >> p & 1) == 0) { gazes[p].Face(party.Guests[p].Turn); turns[p] = Vector2.zero; closer[p] = party.Guests[p].Now == Doing.Arcade ? 1f : 0f; }
            }
            if (n > 0 && was == 0)
            {
                // From wherever the camera is, unless the room has only just come on the screen.
                into = placed && n == 1 ? 0f : 1f;
                if (into >= 1f) own = 1f;
                fromAt = cam.transform.position; fromTurn = cam.transform.rotation; fromFov = cam.fieldOfView;
            }
            else if (n > 0 && (n != was || seers[0] != first)) into = 1f;
            if (n != was) Split(n);
        }

        /// <summary>The screen for that many pictures through somebody's own eyes, or for one from outside.</summary>
        void Split(int n)
        {
            Views = n;
            second.enabled = n == 2;
            cam.rect = new Rect(0f, 0f, n == 2 ? 0.5f : 1f, 1f);
            second.rect = new Rect(0.5f, 0f, 0.5f, 1f);
            cam.nearClipPlane = second.nearClipPlane = n > 0 ? 0.03f : 0.08f; // their nose gets close to things
        }

        /// <summary>One picture through a guest's own eyes.</summary>
        void See(Party party, int v, float dt)
        {
            int p = seers[v];
            Vector3 neck = Kids[p].Neck;
            var gaze = gazes[p];
            gaze.Step(party.Guests[p], turns[p], gaze.Eye(neck), dt);
            turns[p] = Vector2.zero;
            var c = v == 0 ? cam : second;
            Vector3 eye = gaze.Eye(neck);
            Quaternion turn = Quaternion.LookRotation(gaze.Way);
            float open = c.aspect < 1.1f ? 78f : 70f;
            var lens = party.Guests[p].Lens;
            raised[p] = Mathf.MoveTowards(raised[p], lens != Lens.None ? 1f : 0f, dt / 0.22f);
            open = Mathf.Lerp(open, Snap.Wide(lens, c.aspect), Q.Ease(raised[p]));
            if (lens == Lens.Selfie)
            {
                eye = Snap.From(lens, neck, gaze.Yaw, gaze.Pitch);
                turn = Quaternion.LookRotation(Snap.Way(lens, gaze.Yaw, gaze.Pitch));
                open = Snap.Wide(lens, c.aspect);
            }
            closer[p] = Mathf.MoveTowards(closer[p], p == party.Player ? 1f : 0f, dt / 0.45f);
            if (closer[p] > 0f)
            {
                // The same picture as in the arcade's own shot.
                float k = Q.Ease(closer[p]);
                eye = Vector3.Lerp(eye, ArcadeEyes, k); turn = Quaternion.Slerp(turn, Quaternion.LookRotation(ArcadeLook - ArcadeEyes), k); open = Mathf.Lerp(open, ArcadeOpen(c.aspect), k);
            }
            if (v == 0)
            {
                into = Mathf.MoveTowards(into, 1f, dt / 0.45f);
                float k = Q.Ease(into);
                eye = Vector3.Lerp(fromAt, eye, k); turn = Quaternion.Slerp(fromTurn, turn, k); open = Mathf.Lerp(fromFov, open, k);
                // Where the other shots go on from.
                at = eye; look = eye + turn * Vector3.forward * 2f; fov = open;
                atSpeed = lookSpeed = Vector3.zero;
                placed = true; side = where[p]; Arrived = false;
            }
            c.transform.SetPositionAndRotation(eye, turn);
            c.fieldOfView = open;
            if (v == 0) { Walls(Views > 1 || Within(eye)); shown.Clear(); Nest.Clear(eye, shown); }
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

        void Fly(Vector3 to, Quaternion turn)
        {
            cam.transform.SetPositionAndRotation(to, turn);
            cam.fieldOfView = 58f;
            placed = false; Arrived = false; // back from there it's a cut
            side = View.Room;
            Walls(Within(to));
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
                toLook = rack ? new Vector3(Floor.NookX, 0.846f, toAt.z) : new Vector3(Floor.NookX, 0.75f, toAt.z) + Floor.Ahead(g.Side) * 0.086f;
                float least = rack ? 54f : 66f;
                if (party.Table.Board is Tower tower)
                {
                    // Closer: every block should be easy to point at. And a step back when they all lie there.
                    toLook = new Vector3(Floor.NookX, tower.Over ? 0.66f : Mathf.Lerp(0.70f, 0.81f, Grown(tower)), toAt.z);
                    least = tower.Over ? 52f : Mathf.Lerp(38f, 46f, Grown(tower));
                }
                toFov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(least * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1f, 1.1f / aspect)) * Mathf.Rad2Deg, least, 84f);
            }
            else if (shot == Shot.Arcade)
            {
                // Through the eyes of whoever plays it: the whole glass, and their hands on the panel. The same picture as Art/Den/look.py play.
                toAt = ArcadeEyes;
                toLook = ArcadeLook;
                toFov = ArcadeOpen(aspect);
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
            else if (shot == Shot.Shelf)
            {
                // The boxes, side by side. The same picture as Art/Den/look.py games.
                toAt = new Vector3(Floor.NookX, 1.35f, -2.62f);
                toLook = new Vector3(Floor.NookX, 1.02f, -3.95f);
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
                for (int p = 0; p < Kids.Length; p++) eats |= where[p] == View.Kitchen && (Ours >> p & 1) != 0 && party.Guests[p].Now == Doing.Snacking;
                if (eats) { toAt = new Vector3(-3.72f, 1.50f, -2.05f); toLook = new Vector3(-4.14f, 0.92f, 0.55f); }
                else if (Yaw != 0f || rise != 0f) Lookout.Turn(ref toAt, ref toLook, ref toFov, aspect, 0f, mates, Mates(party, View.Kitchen), Yaw, rise, Lookout.InKitchen);
            }
            else if (AtHall)
            {
                // A few steps away from ours in there, down the hallway or up it. The same pictures as Art/Den/look.py hallway and hallfront.
                toAt = toLook = new Vector3((Floor.HallLeft + Floor.HallRight) / 2f, 1.70f, (Floor.HallEnd - Floor.Deep) / 2f);
                Lookout.Turn(ref toAt, ref toLook, ref toFov, aspect, null, mates, Mates(party, View.Hall), Yaw, rise, Lookout.InHall);
            }
            else if (AtBedroom)
            {
                // From where its near wall is missing.
                Lookout.Bed(aspect, out toAt, out toLook, out toFov);
                if (Yaw != 0f || rise != 0f) Lookout.Turn(ref toAt, ref toLook, ref toFov, aspect, 0f, mates, Mates(party, View.Bedroom), Yaw, rise, Lookout.InBedroom);
            }
            else
            {
                // From where the fourth wall would be, leaning after whoever walks about.
                Vector2 mid = Vector2.zero;
                int n = 0;
                foreach (var g in party.Guests) if (g.Here) { mid += new Vector2(Mathf.Clamp(g.At.x, -3.6f, 2.4f), Mathf.Clamp(g.At.y, -2f, 2f)); n++; }
                if (n > 0) mid /= n;
                float wide = Mathf.Tan(33f * Mathf.Deg2Rad); // what's to be seen from side to side stays the same on narrow windows
                toFov = Mathf.Clamp(2f * Mathf.Atan(wide / aspect) * Mathf.Rad2Deg, 30f, 62f);
                // The same picture as Art/Den/look.py room: high enough to see over the couch, and all of the bar.
                toAt = new Vector3(-0.70f + mid.x * 0.14f, 2.35f, -5.75f + mid.y * 0.06f);
                toLook = new Vector3(-0.95f + mid.x * 0.20f, 0.65f, 0.6f + mid.y * 0.06f);
                float front = -5.95f, roof = Floor.Tall - Lookout.Under;
                if (view == View.Both)
                {
                    // Some in here and some in the nook, or even down the hallway: from behind that, like a doll's house. Not once it's turned: then there'd be nothing where the walls are missing.
                    float back = 1f - Q.Ease(10f, 35f, Mathf.Abs(Yaw));
                    toAt += (split ? new Vector3(-0.60f, 3.30f, -4.20f) : new Vector3(0.30f, 0.60f, -1.30f)) * back;
                    toLook += (split ? new Vector3(-0.60f, -0.45f, -3.60f) : new Vector3(0.40f, -0.05f, -1.50f)) * back;
                    front -= (split ? 4.2f : 1.3f) * back;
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
            View there = shot == Shot.Table || shot == Shot.Shelf ? View.Nook : shot == Shot.Fridge || shot == Shot.Door ? View.Kitchen : shot == Shot.Wardrobe || shot == Shot.Arrange || shot == Shot.Track ? View.Bedroom
                : shot != Shot.Room || view == View.Both || view == View.Kitchen && beside ? View.Room : view;
            if (there != side) { side = there; placed = false; }
            // And so there is in those rooms, if it's from another side: to somebody who eats, arranges things or picks a game.
            float most = view == View.Kitchen || view == View.Bedroom ? 75f : view == View.Nook ? 100f : 360f;
            if (turning <= 0f && Vector2.Angle(new Vector2(look.x - at.x, look.z - at.z), new Vector2(toLook.x - toAt.x, toLook.z - toAt.z)) > most) placed = false;
            int whose = shot == Shot.Table ? whom : -1;
            if (whose >= 0 && through >= 0 && whose != through) placed = false; // two who take turns to look at their cards
            through = whose;
            float edge = view == View.Kitchen ? Floor.KitchenLeft : -Floor.Wide;
            bool cut = !placed;
            if (cut) { own = 0f; placed = true; at = toAt; look = toLook; fov = toFov; atSpeed = lookSpeed = Vector3.zero; keep = kept; left = edge; }
            float time = shot == Shot.Room ? Mathf.Lerp(0.42f, 0.07f, Mathf.Clamp01(turning * 4f)) : 0.34f;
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
            cam.transform.position = eye;
            cam.transform.rotation = Quaternion.LookRotation(way - eye);
            cam.fieldOfView = fov;
            Walls(gap ? eye.z > Lookout.Shut : Within(eye));
            shown.Clear();
            if (there == View.Bedroom)
            {
                if (shot == Shot.Track) shown.Add(new Vector3(Track.At.x, 0.05f, Track.At.y));
                else if (shot != Shot.Arrange)
                    for (int p = 0; p < Kids.Length; p++) if (party.Guests[p].Here && (Ours >> p & 1) != 0 && where[p] == View.Bedroom) shown.Add(new Vector3(party.Guests[p].At.x, 0.75f, party.Guests[p].At.y));
                if (shot == Shot.Wardrobe) shown.Add(Floor.ClosetKnob);
            }
            Nest.Clear(eye, shown);
        }

        bool walled;
        float keep = 1f, left = -Floor.Wide, aside; // how much of Lookout.Keep it does, where the gap ends for it, and how far to the right it has gone to see everybody
        readonly Vector2[] mates = new Vector2[Party.Most];

        /// <summary>Puts down in mates where ours are who are in that room. How many there are.</summary>
        int Mates(Party party, View room)
        {
            int few = 0;
            for (int p = 0; p < Kids.Length; p++) if (party.Guests[p].Here && (Ours >> p & 1) != 0 && where[p] == room) mates[few++] = party.Guests[p].At;
            return few;
        }

        static bool Within(Vector3 at) => at.z > Lookout.Shut || at.z > -Floor.Deep - Floor.NookDeep && at.y < Floor.NookTall && at.x > Floor.NookLeft && at.x < Floor.NookRight
            || at.y < Floor.BedTall - 0.1f && at.x < Floor.HallRight && (at.x > Floor.HallLeft ? at.z > Floor.HallEnd : at.x > Floor.BedLeft && at.z > Floor.BedNear);

        /// <summary>The near wall, and whatever is behind it, is only there for whoever is on this side of it. From outside you see the bedroom if that's what the picture is of, and all the carpets if it's of everything.
        /// The bedroom's other walls go on past it then, and through its door you see the hallway.</summary>
        void Walls(bool within)
        {
            walled = within;
            bool beyond = !within && side == View.Bedroom, bed = within || beyond || AtBedroom;
            Show(behind, within || beyond); Show(Nest.Near, within); Show(Nest.Past, beyond);
            Show(bedroom, bed); Show(Nest.Inside, bed);
            Show(carpets, bed || split);
            Decor.Look(within, beyond, bed, split);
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

        /// <summary>Where a pixel, from the bottom left, is in the arcade's picture: its own pixels, y up, from the middle. What's next to the glass counts as its edge.</summary>
        public bool OnArcade(Vector2 pixel, out Vector2 at)
        {
            Ray ray = cam.ScreenPointToRay(pixel);
            at = Vector2.zero;
            if (ray.direction.x < 0.05f) return false;
            Vector3 p = ray.GetPoint((Floor.ArcadeGlass.x - ray.origin.x) / ray.direction.x) - Floor.ArcadeGlass;
            at = new Vector2(Mathf.Clamp(-p.z / Floor.ArcadeWide, -0.5f, 0.5f) * VectorSector.ViewWide, Mathf.Clamp(p.y / Floor.ArcadeTall, -0.5f, 0.5f) * VectorSector.ViewTall);
            return true;
        }

        /// <summary>A spot in the room on the screen, in pixels from the top left. False if it's behind the camera, or not in this one of two pictures.</summary>
        public bool Find(Vector3 p, out Vector2 pixel, int view = 0)
        {
            Vector3 s = (view == 0 ? cam : second).WorldToScreenPoint(p);
            pixel = new Vector2(s.x, Screen.height - s.y);
            return s.z > 0.1f && (Views < 2 || Pane(view).Contains(pixel));
        }

        /// <summary>There's no wall between the camera and this spot. From outside there never is, but for the pictures of the hallway, the bedroom and, once it's inside, the kitchen.</summary>
        public bool Sees(Vector3 p) => Views == 0 && !AtHall && !AtBedroom && !(view == View.Kitchen && walled) || Floor.Sees(cam.transform.position, p);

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
            if (ray.direction.y > -0.01f) return tv >= 0;
            Vector3 p = ray.GetPoint(ray.origin.y / -ray.direction.y);
            floor = new Vector2(p.x, p.z);
            if (Views == 0 && AtBedroom && (p.z > Floor.BedFar || !Floor.Sees(cam.transform.position, p))) floor = new Vector2(Mathf.Clamp(p.x, Floor.BedLeft, Floor.BedRight), Mathf.Clamp(p.z, Floor.BedNear, Floor.BedFar)); // that was the wall
            return true;
        }
    }
}
