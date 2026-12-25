using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// The living room as you see it: the models, the light, the camera, and both guests in it. It does what it's told and
    /// decides nothing: see GameManager.Den.cs for that.
    /// </summary>
    public sealed class DenRoom
    {
        public enum Shot { Room, Tv, Wardrobe }

        readonly GameObject root;
        readonly Transform door;
        readonly Material tv;
        readonly DenModel[] cups = new DenModel[Locker.Cups.Length];
        readonly bool[] stands = new bool[Locker.Cups.Length];
        readonly DenCable[] cables = new DenCable[2];
        readonly Vector4[] balls = new Vector4[20];
        readonly Camera cam;
        readonly PostFx fx;
        public readonly DenKid[] Kids = new DenKid[2];

        Vector3 at, look, atSpeed, lookSpeed;
        float lamps = 1f, menu, noise, fov = 40f;
        bool placed;

        /// <summary>How close the camera is to where it wants to be, in metres.</summary>
        public float Off { get; private set; }

        public DenRoom()
        {
            DenLook.Prepare();
            root = new GameObject("Living room");
            var room = DenLook.Add("Room", root.transform, true);
            tv = DenLook.Screen();
            foreach (var (part, _, r) in room.All) if (part == "Screen") r.sharedMaterial = tv;
            var leaf = DenLook.Add("Door", root.transform);
            door = leaf.Root;
            door.localPosition = new Vector3(Floor.DoorX - Floor.DoorWide / 2f + 0.015f, 0f, Floor.Deep + 0.04f);
            for (int p = 0; p < 2; p++)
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

        /// <summary>One frame. whom: the guest at the wardrobe, for that shot. light: how bright the lamps are. menuOn: the TV shows the menu instead of the game that plays by itself.</summary>
        public void Step(Party party, Shot shot, int whom, float light, bool menuOn, float dt)
        {
            float t = Time.unscaledTime;
            if (!Shown) return;
            Aim(party, shot, whom, dt);

            for (int p = 0; p < 2; p++)
            {
                var g = party.Guests[p];
                Kids[p].Show(g, t + p * 3.3f, dt, Looks(party, p));
                cables[p].Show(g.Here && (g.Plug > 0f || Kids[p].Stance.PadShown), Kids[p].CableEnd, Kids[p].CableWay, Floor.Port(p), g.Plug, p == 0 ? -1f : 1f, Kids[p].Held, g.Seat);
                if (g.Here) Kids[p].Balls(balls, p * DenKid.BallCount);
                else for (int i = 0; i < DenKid.BallCount; i++) balls[p * DenKid.BallCount + i] = new Vector4(0f, -50f, 0f, 0.001f);
            }
            for (int i = DenKid.BallCount * 2; i < balls.Length; i++) balls[i] = new Vector4(0f, -50f, 0f, 0.001f);
            DenLook.Balls(balls);

            float open = Q.Ease(party.Door);
            door.localRotation = Quaternion.Euler(0f, 98f * open, 0f);

            lamps = Mathf.MoveTowards(lamps, light, dt * 5f);
            float was = menu;
            menu = Mathf.MoveTowards(menu, menuOn ? 1f : 0f, dt * 4f);
            if (menu != was) noise = 1f; // snow while the channel changes
            noise = Mathf.MoveTowards(noise, 0f, dt * 2.5f);
            tv.SetFloat("_Show", menu);
            tv.SetVector("_On", new Vector4(1f, noise, 0f, 0f));
            float flicker = 0.86f + 0.10f * Mathf.PerlinNoise(t * 6f, 0f) + 0.10f * Mathf.PerlinNoise(t * 1.3f, 9f);
            Color race = Color.Lerp(new Color(1f, 0.80f, 0.74f), new Color(0.72f, 0.86f, 0.92f), Mathf.PerlinNoise(t * 0.7f, 4f));
            DenLook.Light(lamps, Mathf.Lerp(0.75f, 0.9f, menu) * flicker, Mathf.Clamp01(party.Door * 1.4f), Color.Lerp(race, new Color(0.45f, 0.55f, 1f), menu));
        }

        /// <summary>What a guest has their eyes on.</summary>
        Vector3 Looks(Party party, int p)
        {
            Guest g = party.Guests[p], other = party.Guests[1 - p];
            bool friend = other.Here;
            Vector3 face = friend ? Kids[1 - p].Face : Floor.Screen;
            if (friend && (other.Now == Doing.Entering && party.Door > 0.5f || other.Now == Doing.Greeting)) return face; // hello!
            switch (g.Now)
            {
                case Doing.Seated: case Doing.Unpacking: case Doing.Linked: case Doing.Sitting:
                    // A look at each other now and then.
                    return friend && other.Down && Mathf.Repeat(Time.unscaledTime * 0.13f + p * 0.37f, 1f) > 0.9f ? face : Floor.Screen;
                case Doing.Greeting: return friend ? face : cam.transform.position;
                case Doing.Dressing: return cam.transform.position;
                default:
                    Vector3 ahead = Quaternion.Euler(0f, g.Turn, 0f) * Vector3.forward;
                    return friend && (face - new Vector3(g.At.x, face.y, g.At.y)).magnitude < 1.6f ? face : new Vector3(g.At.x, 1.05f, g.At.y) + ahead * 3f;
            }
        }

        // ---------------------------------------------------------------- camera

        void Aim(Party party, Shot shot, int whom, float dt)
        {
            float aspect = Mathf.Max(0.5f, cam.aspect);
            Vector3 toAt, toLook;
            float toFov = 40f;
            if (shot == Shot.Tv)
            {
                // Straight in front of the glass, which fills the picture but for a bit of the set.
                float half = Mathf.Tan(toFov * 0.5f * Mathf.Deg2Rad);
                float back = Mathf.Max(Floor.ScreenTall / 2f / (TvFill * half), Floor.ScreenWide / 2f / (0.96f * half * aspect));
                toAt = Floor.Screen + Vector3.back * back;
                toLook = Floor.Screen;
            }
            else if (shot == Shot.Wardrobe)
            {
                // Past the bean bag, with whoever it is on the right: the list is on the left.
                Vector2 g = party.Guests[whom].At;
                Vector3 along = new Vector3(0.6f, 0f, 0.8f), mid = new Vector3(g.x, 0f, g.y) - new Vector3(0.8f, 0f, -0.6f) * 0.62f;
                toAt = mid - along * 2.5f + Vector3.up * 1.40f;
                toLook = mid + Vector3.up * 0.72f;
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
            }
            if (!placed) { placed = true; at = toAt; look = toLook; fov = toFov; atSpeed = lookSpeed = Vector3.zero; }
            float time = shot == Shot.Room ? 0.42f : 0.34f;
            at = Vector3.SmoothDamp(at, toAt, ref atSpeed, time, 50f, Mathf.Max(dt, 1e-4f));
            look = Vector3.SmoothDamp(look, toLook, ref lookSpeed, time * 0.8f, 50f, Mathf.Max(dt, 1e-4f));
            fov = Mathf.Lerp(fov, toFov, 1f - Mathf.Exp(-dt * 5f));
            Off = (at - toAt).magnitude;
            cam.transform.position = at;
            cam.transform.rotation = Quaternion.LookRotation(look - at);
            cam.fieldOfView = fov;
        }

        const float TvFill = 0.88f;

        /// <summary>Where the TV's glass is on the screen, in pixels from the top left.</summary>
        public Rect Glass
        {
            get
            {
                Vector3 a = cam.WorldToScreenPoint(Floor.Screen + new Vector3(-Floor.ScreenWide / 2f, Floor.ScreenTall / 2f, 0f)), b = cam.WorldToScreenPoint(Floor.Screen + new Vector3(Floor.ScreenWide / 2f, -Floor.ScreenTall / 2f, 0f));
                return Rect.MinMaxRect(a.x, Screen.height - a.y, b.x, Screen.height - b.y);
            }
        }

        /// <summary>A spot in the room on the screen, in pixels from the top left. False if it's behind the camera.</summary>
        public bool Find(Vector3 p, out Vector2 pixel)
        {
            Vector3 s = cam.WorldToScreenPoint(p);
            pixel = new Vector2(s.x, Screen.height - s.y);
            return s.z > 0.1f;
        }

        /// <summary>Where a click lands on the floor. pixel: from the bottom left. tv: it was the TV.</summary>
        public bool Click(Vector2 pixel, out Vector2 floor, out bool tv)
        {
            floor = Vector2.zero;
            Ray ray = cam.ScreenPointToRay(pixel);
            float wall = (Floor.Screen.z - ray.origin.z) / Mathf.Max(ray.direction.z, 1e-4f);
            Vector3 on = ray.GetPoint(wall) - Floor.Screen;
            tv = Mathf.Abs(on.x) < 0.42f && Mathf.Abs(on.y) < 0.36f;
            if (ray.direction.y > -0.01f) return tv;
            Vector3 p = ray.GetPoint(ray.origin.y / -ray.direction.y);
            floor = new Vector2(p.x, p.z);
            return true;
        }
    }
}
