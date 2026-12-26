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
        public enum Shot { Room, Tv, Wardrobe, Table, Shelf, Arcade }
        /// <summary>What the room's own picture shows: the room, the nook, or both from further away.</summary>
        enum View { Room, Nook, Both }

        readonly GameObject root;
        readonly Transform door;
        readonly List<Renderer> behind = new List<Renderer>(); // the wall that the camera looks through
        readonly Material[] tvs = new Material[2]; // the big one's glass and the small one's
        readonly DenModel[] cups = new DenModel[Locker.Cups.Length];
        readonly bool[] stands = new bool[Locker.Cups.Length];
        readonly DenCable[] cables = new DenCable[Party.Most];
        readonly Vector3[] plugs = new Vector3[Party.Most], outs = new Vector3[Party.Most]; // where each one is plugged in
        readonly Vector4[] balls = new Vector4[DenLook.Balls];
        readonly Camera cam;
        readonly PostFx fx;
        public readonly DenKid[] Kids = new DenKid[Party.Most];
        /// <summary>The games in the nook.</summary>
        public readonly DenGames Games;
        /// <summary>The cabinet in the corner.</summary>
        public readonly DenArcade Arcade;
        /// <summary>Which guests are played at this machine, a bit each.</summary>
        public int Ours = 1;

        Vector3 at, look, atSpeed, lookSpeed;
        float lamps = 1f, fov = 40f;
        readonly float[] menu = new float[2], noise = new float[2];
        bool placed;
        int facing; // the TV that the camera is in front of, for that shot

        /// <summary>How far the room has been turned, in degrees: 0 is the picture from where the wall is missing. And how much higher the camera is than there.</summary>
        public float Yaw { get; private set; }
        float rise, turning;
        View view;
        bool nookside;                                       // the camera is where you see the nook from
        readonly bool[] inside = new bool[Party.Most];       // they're in the nook
        readonly float[] ahead = new float[Party.Most];      // which way is up for whoever walks

        /// <summary>The room's picture is of the nook, where nothing turns it.</summary>
        public bool AtNook => view == View.Nook;

        /// <summary>Turns the room for whoever looks at it. x, y: see Controls.LocalSwing.</summary>
        public void Swing(Vector2 by)
        {
            if (by == Vector2.zero) return;
            Yaw = Mathf.Repeat(Yaw + by.x + 180f, 360f) - 180f;
            rise = Mathf.Clamp(rise + by.y * 0.022f, -1.1f, 0.38f);
            turning = 0.5f;
        }

        /// <summary>A way on the screen, up being away from the camera, as a way on the floor.</summary>
        static Vector2 Turned(Vector2 v, float yaw)
        {
            float a = yaw * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return new Vector2(v.x * c + v.y * s, v.y * c - v.x * s);
        }

        /// <summary>
        /// Where a player's keys or stick take their guest. If the picture jumps while they walk, up stays what it was until they let go:
        /// otherwise they'd walk right back out of the nook, and in, and out.
        /// </summary>
        public Vector2 Across(int p, Vector2 stick)
        {
            float now = view == View.Nook ? 180f : Yaw;
            if (stick.sqrMagnitude < 0.02f || Mathf.Abs(Mathf.DeltaAngle(now, ahead[p])) < 60f) ahead[p] = now;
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
            foreach (var (part, _, r) in room.All) if (part == "Near") behind.Add(r);
            Games = new DenGames(root.transform);
            Arcade = new DenArcade(root.transform, room);
            var leaf = DenLook.Add("Door", root.transform);
            door = leaf.Root;
            door.localPosition = new Vector3(Floor.Hinge.x, 0f, Floor.Hinge.y);
            for (int p = 0; p < Kids.Length; p++)
            {
                Kids[p] = new DenKid(root.transform, "Guest " + (p + 1));
                cables[p] = new DenCable(root.transform, p);
            }
            for (int i = 0; i < cups.Length; i++)
            {
                cups[i] = DenLook.Add("Trophy", root.transform);
                cups[i].Root.localPosition = new Vector3(-Floor.Wide + 0.17f - 0.075f, 1.533f, Floor.Thing("Couch").At.y - 0.735f + i * 0.21f);
                cups[i].Root.localRotation = Quaternion.Euler(0f, 90f, 0f);
                foreach (var (part, _, r) in cups[i].All)
                {
                    r.gameObject.SetActive(part == "Foot" || part == Locker.Cups[i].Model);
                    cups[i].Paint(r, DenLook.Rgb(Locker.Cups[i].Paint), Color.white);
                }
                cups[i].Root.gameObject.SetActive(false);
            }
            cam = Make.Cam(root.transform, "Living room camera", new Color(0.02f, 0.02f, 0.04f));
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 40f;
            cam.cullingMask &= ~(1 << Make.PrivateLayer(0)); // see DenKid.Behind
            fx = cam.GetComponent<PostFx>();
            fx.Set(0.55f, 0.8f, 0.42f, 1.08f, 0.18f);
            fx.Occlusion = 0.35f;
        }

        public bool Shown
        {
            get => root.activeSelf;
            set { if (root.activeSelf != value) { root.SetActive(value); placed = false; } }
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

        /// <summary>One frame. tv: which one, and whom: the guest at the wardrobe, at the table, at the shelf or at the arcade, for those shots. light: how bright the lamps are.</summary>
        public void Step(Party party, Shot shot, int tv, int whom, float light, float dt)
        {
            float t = Time.unscaledTime;
            if (!Shown) return;
            Watch(party);
            Aim(party, shot, tv, whom, dt);
            Games.Step(party, t, dt);
            Arcade.Step(party, party.Player >= 0 && (Ours >> party.Player & 1) != 0, dt);

            int bodies = 0;
            for (int p = 0; p < Kids.Length; p++)
            {
                var g = party.Guests[p];
                bool sits = g.Side >= 0 && g.Now == Doing.Seated;
                Kids[p].Stance.Lift = sits ? Games.Hands[g.Side].Lift : 0f;
                Kids[p].Stance.Low = party.Table.Kind != Toy.Four;
                Kids[p].Stance.Stick = p == party.Player ? DenArcade.Leans(party) : Vector2.zero;
                Kids[p].Stance.Fires = p == party.Player && party.Arcade.Firing;
                if (sits) Kids[p].Stance.Disc = TableHand.Own(g.Side, Games.Hands[g.Side].At);
                // The camera has got to where their head is, or they stand between it and the shelf.
                Kids[p].Behind(sits && shot == Shot.Table && p == whom && (at - Eyes(g, party.Table.Kind)).magnitude < 0.36f || shot == Shot.Arcade && p == whom && (at - ArcadeEyes).magnitude < 0.6f || shot == Shot.Shelf && !g.Down && inside[p] && Mathf.Abs(g.At.x - Floor.NookX) < 0.95f);
                Kids[p].Show(g, t + p * 3.3f, dt, Looks(party, p));
                int port = party.Port(g);
                if (port >= 0)
                {
                    var set = Floor.Tvs[g.Tv];
                    bool there = g.Plug > 0.9f && outs[p] == set.Out;
                    plugs[p] = Vector3.Lerp(plugs[p], set.Port(port), there ? 1f - Mathf.Exp(-dt * 12f) : 1f); // moved over for somebody with a lower number
                    outs[p] = set.Out;
                }
                cables[p].Show(g.Here && (g.Plug > 0f || Kids[p].Stance.PadShown), Kids[p].CableEnd, Kids[p].CableWay, plugs[p], outs[p], g.Plug, p % 2 == 0 ? -1f : 1f, Kids[p].Held, g.Seat);
                if (g.Here) Kids[p].Balls(balls, bodies++ * DenKid.BallCount);
            }
            DenLook.Shade(balls, bodies * DenKid.BallCount);

            float open = Q.Ease(party.Door);
            door.localRotation = Quaternion.Euler(0f, Floor.DoorTurn * open, 0f);

            lamps = Mathf.MoveTowards(lamps, light, dt * 5f);
            Vector3 big = Glow(party, 0, t, dt), small = Glow(party, 1, t, dt);
            DenLook.Light(lamps, big, small, Mathf.Clamp01(party.Door * 1.4f));
        }

        /// <summary>What's on a TV: the menu once somebody has plugged in, otherwise a game. Returns the light it gives.</summary>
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
            Color race = Color.Lerp(new Color(1f, 0.80f, 0.74f), new Color(0.72f, 0.86f, 0.92f), Mathf.PerlinNoise(t * 0.7f, 4f));
            Color c = Color.Lerp(race, new Color(1f, 0.765f, 0.88f), menu[tv]).linear; // the menu's sunset is pink
            return new Vector3(c.r, c.g, c.b) * (Mathf.Lerp(0.75f, 0.7f, menu[tv]) * flicker);
        }

        /// <summary>What a guest has their eyes on.</summary>
        Vector3 Looks(Party party, int p)
        {
            Guest g = party.Guests[p], other = party.Next(g);
            foreach (var o in party.Guests)
                if (o != g && (o.Now == Doing.Entering && party.Door > 0.5f || o.Now == Doing.Greeting)) return Kids[party.Number(o)].Face; // hello!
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
                default:
                    Vector3 ahead = Quaternion.Euler(0f, g.Turn, 0f) * Vector3.forward;
                    return friend && (face - new Vector3(g.At.x, face.y, g.At.y)).magnitude < 1.6f ? face : new Vector3(g.At.x, 1.05f, g.At.y) + ahead * 3f;
            }
        }

        /// <summary>At the table: what somebody's hand is up to, each other, and, for whoever sits there alone, the way in.</summary>
        Vector3 AtTable(Party party, int p, int side)
        {
            var table = party.Table;
            float turn = Mathf.Repeat(Time.unscaledTime * 0.11f + p * 0.37f, 1f);
            int across = GameTable.Sitting(party, 1 - side);
            Vector3 game = table.Kind == Toy.Four ? Floor.Hole(3, 2.5f) : new Vector3(Floor.NookX, Floor.TableTop + 0.02f, Floor.NookZ) - Floor.Ahead(side) * 0.05f;
            if (across < 0) return turn < 0.55f ? new Vector3(Floor.NookX, 1.1f, 0.5f) : game; // is nobody coming?
            Vector3 face = Kids[across].Face;
            if (!table.On(party) || table.Pouring) return turn < 0.5f ? face : game;
            if (table.Board.Over) return face;
            var hand = Games.Hands[table.Board.Turn];
            return turn > (table.Board.Turn == side ? 0.93f : 0.72f) ? face : hand.Lift > 0.5f ? Vector3.Lerp(game, hand.At, 0.6f) : game;
        }

        // ---------------------------------------------------------------- camera

        /// <summary>Where the eyes of somebody at the table are: a little lower than they really are, to look the other one in the face past the rack, or further up, to look down on a board.</summary>
        static Vector3 Eyes(Guest g, Toy kind) => kind == Toy.Four ? new Vector3(g.At.x, 0.99f, g.At.y) - Floor.Ahead(g.Side) * 0.01f : new Vector3(g.At.x, EyesUp, g.At.y) + Floor.Ahead(g.Side) * 0.05f;
        const float EyesUp = 1.20f;
        /// <summary>In front of the arcade's glass, a little above it, to see the panel as well.</summary>
        static readonly Vector3 ArcadeEyes = new Vector3(1.80f, 1.20f, Floor.ArcadeZ), ArcadeLook = new Vector3(2.388f, 1.035f, Floor.ArcadeZ);
        const float ArcadeFov = 46f;

        /// <summary>Who's in the nook, and what the room's picture has to show for it.</summary>
        void Watch(Party party)
        {
            bool out_ = false, in_ = false, any = false; // ours
            for (int p = 0; p < inside.Length; p++)
            {
                var g = party.Guests[p];
                inside[p] = g.Here && g.At.y < (inside[p] ? -Floor.Deep + 0.2f : -Floor.Deep - 0.12f);
                any |= inside[p];
                if (!g.Here || (Ours >> p & 1) == 0) continue;
                if (inside[p]) in_ = true; else out_ = true;
            }
            view = !any ? View.Room : in_ && !out_ ? View.Nook : View.Both;
        }

        void Aim(Party party, Shot shot, int tv, int whom, float dt)
        {
            float aspect = Mathf.Max(0.5f, cam.aspect);
            Vector3 toAt, toLook;
            float toFov = 40f, near = 0.06f;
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
                toAt = Eyes(g, party.Table.Kind);
                toLook = rack ? new Vector3(Floor.NookX, 0.846f, toAt.z) : new Vector3(Floor.NookX, 0.75f, toAt.z) + Floor.Ahead(g.Side) * 0.086f;
                float least = rack ? 54f : 66f;
                toFov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(least * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1f, 1.1f / aspect)) * Mathf.Rad2Deg, least, 84f);
            }
            else if (shot == Shot.Arcade)
            {
                // Through the eyes of whoever plays it: the whole glass, and their hands on the panel. The same picture as Art/Den/look.py play.
                toAt = ArcadeEyes;
                toLook = ArcadeLook;
                toFov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(ArcadeFov * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1f, 1.5f / aspect)) * Mathf.Rad2Deg, ArcadeFov, 84f);
            }
            else if (shot == Shot.Wardrobe)
            {
                // Past the bean bag, with whoever it is on the right: the list is on the left.
                Vector2 g = party.Guests[whom].At;
                Vector3 along = new Vector3(0.6f, 0f, 0.8f), mid = new Vector3(g.x, 0f, g.y) - new Vector3(0.8f, 0f, -0.6f) * 0.62f;
                toAt = mid - along * 2.5f + Vector3.up * 1.40f;
                toLook = mid + Vector3.up * 0.72f;
            }
            else if (shot == Shot.Shelf)
            {
                // The four boxes, side by side. The same picture as Art/Den/look.py games.
                toAt = new Vector3(Floor.NookX, 1.35f, -2.62f);
                toLook = new Vector3(Floor.NookX, 1.02f, -3.95f);
                toFov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(22f * Mathf.Deg2Rad) * Mathf.Max(1f, 1.45f / aspect)) * Mathf.Rad2Deg, 44f, 90f);
            }
            else if (view == View.Nook)
            {
                // From the middle of the room. The same picture as Art/Den/look.py nook.
                toAt = new Vector3(Floor.NookX, 1.70f, 0.1f);
                toLook = new Vector3(Floor.NookX, 1.05f, -3.5f);
                toFov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(28f * Mathf.Deg2Rad) * Mathf.Max(1f, 1.1f / aspect)) * Mathf.Rad2Deg, 56f, 84f);
            }
            else
            {
                // From where the fourth wall would be, leaning after whoever walks about.
                Vector2 mid = Vector2.zero;
                int n = 0;
                foreach (var g in party.Guests) if (g.Here) { mid += new Vector2(Mathf.Clamp(g.At.x, -2.4f, 2.4f), Mathf.Clamp(g.At.y, -2f, 2f)); n++; }
                if (n > 0) mid /= n;
                float wide = Mathf.Tan(33f * Mathf.Deg2Rad); // what's to be seen from side to side stays the same on narrow windows
                toFov = Mathf.Clamp(2f * Mathf.Atan(wide / aspect) * Mathf.Rad2Deg, 30f, 62f);
                // The same picture as Art/Den/look.py room.
                toAt = new Vector3(0.15f + mid.x * 0.22f, 2.05f, -5.0f + mid.y * 0.10f);
                toLook = new Vector3(0.05f + mid.x * 0.30f, 0.92f, 0.6f + mid.y * 0.10f);
                float front = -5.2f;
                if (view == View.Both)
                {
                    // Some in here and some in there: from behind the nook, like a doll's house.
                    float back = 1f - Q.Ease(40f, 90f, Mathf.Abs(Yaw));
                    toAt += new Vector3(0.15f, 0.85f, -1.9f) * back;
                    toLook += new Vector3(0.15f, -0.22f, -1.5f) * back;
                    front -= 1.9f * back;
                }
                if (Yaw != 0f || rise != 0f) Orbit(ref toAt, ref toLook, ref toFov, mid, front);
            }
            // Into the nook's picture and out of it there's a cut: on the way round everybody would get dizzy.
            bool there = shot == Shot.Table || shot == Shot.Shelf || shot == Shot.Room && view == View.Nook;
            if (there != nookside) { nookside = there; placed = false; }
            if (!placed) { placed = true; at = toAt; look = toLook; fov = toFov; atSpeed = lookSpeed = Vector3.zero; }
            float time = shot == Shot.Room ? Mathf.Lerp(0.42f, 0.07f, Mathf.Clamp01(turning * 4f)) : 0.34f;
            turning = Mathf.Max(0f, turning - dt);
            at = Vector3.SmoothDamp(at, toAt, ref atSpeed, time, 50f, Mathf.Max(dt, 1e-4f));
            look = Vector3.SmoothDamp(look, toLook, ref lookSpeed, time * 0.8f, 50f, Mathf.Max(dt, 1e-4f));
            fov = Mathf.Lerp(fov, toFov, 1f - Mathf.Exp(-dt * 5f));
            Arrived = (at - toAt).magnitude < near;
            cam.transform.position = at;
            cam.transform.rotation = Quaternion.LookRotation(look - at);
            cam.fieldOfView = fov;
            bool within = at.z > -Floor.Deep + 0.05f || at.z > -Floor.Deep - Floor.NookDeep && at.y < Floor.NookTall && at.x > Floor.NookLeft && at.x < Floor.NookRight;
            foreach (var r in behind) if (r.enabled != within) r.enabled = within;
            Games.Shelved = within;
        }

        /// <summary>Round the room: outside it in front, where a wall is missing, and along the other walls on the inside.</summary>
        void Orbit(ref Vector3 toAt, ref Vector3 toLook, ref float toFov, Vector2 mid, float front)
        {
            float round = Q.Ease(20f, 85f, Mathf.Abs(Yaw));
            Vector3 away = toAt - toLook, hub = Vector3.Lerp(toLook, new Vector3(mid.x * 0.5f, 0.80f, mid.y * 0.5f), round);
            Vector2 to = Turned(new Vector2(away.x, away.z), Yaw);
            float k = 1f;
            if (to.x != 0f) k = Mathf.Min(k, ((to.x > 0f ? 2.6f : -2.6f) - hub.x) / to.x);
            if (to.y != 0f) k = Mathf.Min(k, ((to.y > 0f ? 1.75f : front) - hub.z) / to.y);
            toLook = hub;
            toAt = new Vector3(hub.x + to.x * k, Mathf.Clamp(toAt.y + rise, Mathf.Lerp(0.9f, 1.85f, round), Mathf.Lerp(Mathf.Max(2.4f, toAt.y), 2.4f, round)), hub.z + to.y * k);
            toFov = Mathf.Lerp(toFov, Mathf.Min(68f, toFov * 1.42f), round);
        }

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

        /// <summary>A spot in the room on the screen, in pixels from the top left. False if it's behind the camera.</summary>
        public bool Find(Vector3 p, out Vector2 pixel)
        {
            Vector3 s = cam.WorldToScreenPoint(p);
            pixel = new Vector2(s.x, Screen.height - s.y);
            return s.z > 0.1f;
        }

        /// <summary>What's under this pixel, from the bottom left, of the game on the table: a column of the rack, a square, a card. -1: nothing.</summary>
        public int Cell(Vector2 pixel, Toy kind)
        {
            Ray ray = cam.ScreenPointToRay(pixel);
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
            return row < 0 || row >= long_ || col < 0 || col >= wide ? -1 : row * wide + col;
        }

        /// <summary>The box on the shelf that's under this pixel, from the bottom left, or -1.</summary>
        public int Box(Vector2 pixel)
        {
            Ray ray = cam.ScreenPointToRay(pixel);
            if (ray.direction.z > -1e-3f) return -1;
            Vector3 p = ray.GetPoint((Floor.BoxOut + 0.03f - ray.origin.z) / ray.direction.z);
            for (int i = 0; i < 4; i++)
            {
                Vector3 off = p - Floor.Box(i);
                if (Mathf.Abs(off.x) < Floor.BoxStep * 0.5f && off.y > -0.04f && off.y < Floor.BoxTall + 0.06f) return i;
            }
            return -1;
        }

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
                if (Mathf.Abs(Vector3.Dot(on, set.Right)) < set.Wide * 0.5f + 0.13f && Mathf.Abs(on.y) < set.Tall * 0.5f + 0.13f) tv = i;
            }
            if (ray.direction.y > -0.01f) return tv >= 0;
            Vector3 p = ray.GetPoint(ray.origin.y / -ray.direction.y);
            floor = new Vector2(p.x, p.z);
            return true;
        }
    }
}
