using UnityEngine;

namespace Den.Sim
{
    /// <summary>
    /// Where the whole room is seen from, and the kitchen, the garage, the hallway, the bedroom and the nook next to it. In front, where a wall is missing, the camera
    /// stands outside and looks in through that gap, and it never shows what's next to the gap, over it or under it: there's nothing there.
    /// </summary>
    public static class Lookout
    {
        /// <summary>How close it gets to the ceiling, and to the near wall once it's inside, where that wall is back in its place.</summary>
        public const float Under = 0.1f, Inside = 0.12f;
        /// <summary>From there on the near wall is shown.</summary>
        public const float Shut = -Floor.Deep + 0.05f;

        /// <summary>Where a wall is missing: from where to where, how high, and how far back.</summary>
        public readonly struct Gap
        {
            public readonly float Left, Right, Tall, At;

            public Gap(float left, float right, float tall, float at) { Left = left; Right = right; Tall = tall; At = at; }
        }

        /// <summary>The living room's, from there on to the right: at the kitchen's end, or at the wall between.</summary>
        public static Gap Front(float left) => new Gap(left, Floor.RightWall, Floor.Tall, -Floor.Deep);
        /// <summary>The bedroom's.</summary>
        public static Gap Bedroom => new Gap(Floor.BedLeft, Floor.BedRight, Floor.BedTall, Floor.BedNear);

        /// <summary>How wide and how deep it is next to what it was at first.</summary>
        static float Wider => (Floor.BedRight - Floor.BedLeft) / (Floor.BedRight - Sim.Plan.Start.Left);
        static float Longer => (Floor.BedFar - Floor.BedNear) / (Floor.BedFar - Sim.Plan.Start.Near);

        /// <summary>The bedroom from there: low enough that whoever stands right at the front has their feet in the picture. The same picture as Art/Den/look.py bedroom.</summary>
        public static void Bed(float aspect, out Vector3 at, out Vector3 look, out float fov)
        {
            float mid = (Floor.BedLeft + Floor.BedRight) / 2f;
            at = new Vector3(mid, 1.62f, Floor.BedNear - 2.15f * Wider);
            look = new Vector3(mid, 0.72f, Floor.BedFar - 0.85f);
            fov = Mathf.Clamp(2f * Mathf.Atan(0.76f / aspect) * Mathf.Rad2Deg, 34f, 75f);
            Keep(ref at, ref look, fov, aspect, Bedroom);
        }

        /// <summary>The bedroom for whoever arranges it: from right under the ceiling, to see the floor between the things on it. It stands further
        /// back than the gap would let it: the walls go on that far (Shell.Beyond).</summary>
        public static void Above(float aspect, out Vector3 at, out Vector3 look, out float fov)
        {
            float mid = (Floor.BedLeft + Floor.BedRight) / 2f;
            at = new Vector3(mid, Floor.BedTall - Under, Floor.BedNear - 1.45f * Wider);
            look = new Vector3(mid, 0.10f, Floor.BedNear + 1.15f * Longer);
            fov = Mathf.Clamp(2f * Mathf.Atan(0.92f / aspect) * Mathf.Rad2Deg, 48f, 78f);
        }

        /// <summary>
        /// Round the room: outside it in front, and along the other walls on the inside. yaw: how far it's been turned, in degrees. rise: how much
        /// higher it is. mid: where everybody is. front: how far back it goes. roof: how high up.
        /// </summary>
        public static void Orbit(ref Vector3 at, ref Vector3 look, ref float fov, Vector2 mid, float front, float yaw, float rise, float roof)
        {
            float round = Q.Ease(20f, 85f, Mathf.Abs(yaw));
            Vector3 away = at - look, hub = Vector3.Lerp(look, new Vector3(mid.x * 0.5f, 0.80f, mid.y * 0.5f), round);
            float a = yaw * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a), x = away.x * c + away.z * s, z = away.z * c - away.x * s;
            float k = 1f;
            if (x != 0f) k = Mathf.Min(k, ((x > 0f ? Floor.RightWall - 0.5f : -2.6f) - hub.x) / x);
            if (z != 0f) k = Mathf.Min(k, ((z > 0f ? 1.75f : front) - hub.z) / z);
            look = hub;
            at = new Vector3(hub.x + x * k, Mathf.Clamp(at.y + rise, Mathf.Lerp(0.9f, 1.85f, round), Mathf.Lerp(roof, 2.4f, round)), hub.z + z * k);
            fov = Mathf.Lerp(fov, Mathf.Min(68f, fov * 1.42f), round);
        }

        /// <summary>One of the rooms next to the living room, for whoever looks round in it: how far the camera goes there, and how high up.</summary>
        public readonly struct Space
        {
            public readonly float Left, Right, Near, Far, Roof;

            public Space(float left, float right, float near, float far, float roof) { Left = left; Right = right; Near = near; Far = far; Roof = roof; }
        }

        const float Off = 0.12f; // how far it stays from the walls
        /// <summary>The kitchen, up to the cupboards.</summary>
        public static Space InKitchen => new Space(-4.70f, Floor.KitchenRight - Off, Floor.KitchenNear + Off, Floor.KitchenFar - Off, 2.40f);
        /// <summary>The hallway, and a few steps into the living room.</summary>
        public static Space InHall => new Space(Floor.HallLeft + Off, Floor.HallRight - Off, Floor.HallEnd + Off, -1.20f, 2.25f);
        /// <summary>The nook, up to its shelf and under its beam, and as far into the living room as Nook is.</summary>
        public static Space InNook => new Space(Floor.NookLeft + Off, Floor.NookRight - Off, -Floor.Deep - Floor.NookDeep + 0.37f, -0.35f, 2.25f);
        /// <summary>The yard, between its fences.</summary>
        public static Space InYard => new Space(Floor.YardLeft + Off, Floor.YardRight - Off, Floor.YardNear + Off, Floor.YardFar - Off, 2.45f);
        public static Space InBedroom => new Space(Floor.BedLeft + Off, Floor.BedRight - Off, Floor.BedNear + Off, Floor.BedFar - Off, Floor.BedTall - 0.15f);

        /// <summary>The kitchen from outside, where its near wall is missing: along between the bar and the stove. The same picture as Art/Den/look.py kitchen.</summary>
        public static void Cook(float aspect, out Vector3 at, out Vector3 look, out float fov)
        {
            at = new Vector3(-3.90f, 1.75f, -4.35f);
            look = new Vector3(-4.02f, 0.92f, 0.6f);
            fov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(22f * Mathf.Deg2Rad) * Mathf.Max(1f, 1.5f / aspect)) * Mathf.Rad2Deg, 44f, 78f);
        }

        /// <summary>The garage, from the corner by the kitchen's door and above it, and as far as its walls let it.</summary>
        public static Space InGarage => new Space(Floor.GarageLeft + Off, Floor.GarageRight - Off, Floor.GarageNear + Off, Floor.GarageFar - Off, 2.45f);
        /// <summary>From outside, where its near wall is missing: over the pool table, out into the street. The same picture as Art/Den/garage.py look.</summary>
        public static void Garage(float aspect, out Vector3 at, out Vector3 look, out float fov)
        {
            const float mid = (Floor.GarageLeft + Floor.GarageRight) / 2f;
            at = new Vector3(mid, 1.95f, Floor.GarageNear - 2.35f);
            look = new Vector3(mid, 0.80f, Floor.PoolZ + 0.35f);
            fov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(43f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg, 44f, 78f);
        }
        /// <summary>The attic, as far as its roof lets it: how high up is from its own floor.</summary>
        public static Space InAttic => new Space(Floor.AtticMid - 1.45f, Floor.AtticMid + 1.45f, Floor.GarageNear + 0.30f, Floor.GarageFar - 0.30f, 1.50f);
        /// <summary>From outside, where its near gable is missing, leaning after you a little. who: where you really are.</summary>
        public static void Attic(float aspect, Vector2 who, out Vector3 at, out Vector3 look, out float fov)
        {
            float x = who.x - Floor.AtticMid;
            at = new Vector3(Floor.AtticMid + Mathf.Clamp(x * 0.25f, -0.6f, 0.6f), Floor.AtticUp + 1.50f, Floor.GarageNear - 2.45f);
            look = new Vector3(Floor.AtticMid + x * 0.18f, Floor.AtticUp + 1.02f, -0.10f);
            fov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(43f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg, 46f, 84f);
        }
        /// <summary>The same turned, from inside.</summary>
        public static void Attic(ref Vector3 at, ref Vector3 look, ref float fov, float aspect, Vector2[] who, int few, float yaw, float rise)
        {
            Vector3 up = Vector3.up * Floor.AtticUp;
            at -= up; look -= up;
            Turn(ref at, ref look, ref fov, aspect, 0f, who, few, yaw, rise, InAttic);
            at += up; look += up;
        }
        /// <summary>Behind the cue, for whoever shoots. tilt: how far up it is, in radians.</summary>
        public static void Cue(PoolTable table, float tilt, float aspect, out Vector3 at, out Vector3 look, out float fov)
        {
            Vector3 ball = table.Ball(0), way = Pool.Way(table.ShownWay);
            float far = 0.84f + tilt * 0.55f, over = Pool.High + 0.05f + far * Mathf.Sin(tilt);
            at = ball - way * (far * Mathf.Cos(tilt)); at.y = over;
            // Over the drums rather than through them.
            foreach (var t in Floor.GarageThings) if (t.Name == "DrumKit") at.y = Mathf.Max(at.y, Mathf.Lerp(over, 1.62f, 1f - Q.Ease(0.45f, 0.95f, (new Vector2(at.x, at.z) - t.At).magnitude)));
            at.x = Mathf.Clamp(at.x, InGarage.Left, InGarage.Right); at.z = Mathf.Clamp(at.z, InGarage.Near, InGarage.Far);
            look = ball + way * 0.42f; look.y = Pool.High;
            fov = Mathf.Lerp(62f, 46f, (aspect - 1f) / 0.4f);
        }

        /// <summary>How far that goes up and down.</summary>
        public const float Flattest = 0.16f, Highest = 1.10f;

        /// <summary>Air hockey from one's own end of the table, over their head: all of the ice, and whoever is at the other end.</summary>
        public static void Hockey(int side, float aspect, out Vector3 at, out Vector3 look, out float fov)
        {
            int s = TableHockey.Out(side);
            at = new Vector3(Floor.PoolX - s * 2.05f, 1.64f, Floor.PoolZ);
            look = new Vector3(Floor.PoolX - s * 0.12f, 0.70f, Floor.PoolZ);
            fov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(23.5f * Mathf.Deg2Rad) * Mathf.Max(1f, 1.5f / aspect)) * Mathf.Rad2Deg, 47f, 80f);
        }

        /// <summary>Foosball from one's own side of the table, right over it so that the rail hides as little as it can. above: even more so.</summary>
        public static void Foosball(int side, bool above, float aspect, out Vector3 at, out Vector3 look, out float fov)
        {
            int s = TableFoosball.Out(side);
            at = new Vector3(Floor.PoolX, above ? 2.46f : 2.36f, Floor.PoolZ - s * (above ? 0.30f : 0.80f));
            look = new Vector3(Floor.PoolX, Pool.High, Floor.PoolZ - s * (above ? 0.02f : 0.11f));
            // From end to end, whatever shape the picture has.
            float wide = above ? 0.72f : 0.70f, tall = above ? 0.50f : 0.46f;
            fov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Max(tall, wide / aspect)) * Mathf.Rad2Deg, 40f, 90f);
        }

        /// <summary>The table while it's flipped over: all of it, up in the air too, from where they stand.</summary>
        public static void Flip(Vector2 from, float aspect, out Vector3 at, out Vector3 look, out float fov)
        {
            Vector2 out_ = from - new Vector2(Floor.PoolX, Floor.PoolZ);
            out_ = out_.sqrMagnitude > 1e-4f ? out_.normalized : new Vector2(0f, -1f);
            at = new Vector3(Mathf.Clamp(from.x + out_.x * 0.55f, InGarage.Left, InGarage.Right), 1.70f, Mathf.Clamp(from.y + out_.y * 0.55f, InGarage.Near, InGarage.Far));
            look = new Vector3(Floor.PoolX, 0.82f, Floor.PoolZ);
            fov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(34f * Mathf.Deg2Rad) * Mathf.Max(1f, 1.5f / aspect)) * Mathf.Rad2Deg, 68f, 90f);
        }

        /// <summary>All of the pool table from under the ceiling: the lamp over it isn't there for that. Up is away from the near wall.</summary>
        public static void Above(PoolTable _, float aspect, out Vector3 at, out Vector3 look, out float fov)
        {
            look = Pool.On(0f, 0f) + new Vector3(0f, 0f, -0.03f);
            at = new Vector3(look.x, 2.46f, look.z - 0.34f);
            float back = (at - look).magnitude, tall = Mathf.Max((Floor.PoolDeep + 0.14f) / back, (Floor.PoolHalf + 0.10f) / back / aspect);
            fov = Mathf.Clamp(2f * Mathf.Atan(tall) * Mathf.Rad2Deg, 40f, 96f);
        }

        /// <summary>The table for whoever waits next to it: over their own shoulder. from: where they stand.</summary>
        public static void Watch(PoolTable table, Vector2 from, float aspect, out Vector3 at, out Vector3 look, out float fov)
        {
            Vector2 out_ = from - new Vector2(Floor.PoolX, Floor.PoolZ);
            out_ = out_.sqrMagnitude > 1e-4f ? out_.normalized : new Vector2(0f, -1f);
            at = new Vector3(Mathf.Clamp(from.x + out_.x * 0.22f, InGarage.Left, InGarage.Right), 1.58f, Mathf.Clamp(from.y + out_.y * 0.22f, InGarage.Near, InGarage.Far));
            Vector3 mid = Pool.On(0f, 0f), ball = table.Game.At[0].Gone ? mid : table.Ball(0);
            look = Vector3.Lerp(mid, ball, 0.35f); look.y = Pool.High + 0.02f;
            fov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(31f * Mathf.Deg2Rad) * Mathf.Max(1f, 1.5f / aspect)) * Mathf.Rad2Deg, 62f, 88f);
        }

        // The basement's numbers are from its own floor up, and so is a camera until Down has put it down there.
        public static Space InCellar => new Space(Floor.GarageLeft + Off, Floor.GarageRight - Off, Floor.GarageNear + Off, Floor.GarageFar - Off, 1.98f);
        public static Gap CellarGap => new Gap(Floor.GarageLeft, Floor.GarageRight, Floor.CellarRoof - Floor.CellarFloor, Floor.GarageNear);
        /// <summary>The stairs, all the way up to the ceiling over the landing: they're seen from where the bedroom is, without the wall between.</summary>
        public static Gap StairsGap => new Gap(Floor.StairsLeft, Floor.StairsRight, Floor.StairsTall - Floor.CellarFloor, Floor.StairsNear);
        public static Vector3 Down(Vector3 at) => at + Vector3.up * Floor.CellarFloor;
        public static Vector3 Up(Vector3 at) => at - Vector3.up * Floor.CellarFloor;

        /// <summary>The basement from outside, where its near wall is missing: the shelves at the far end, leaning after whoever walks about. The same picture as Art/Den/basement.py look.</summary>
        public static void Cellar(float aspect, Vector2 who, out Vector3 at, out Vector3 look, out float fov)
        {
            const float mid = (Floor.GarageLeft + Floor.GarageRight) / 2f;
            float x = who.x - mid;
            at = new Vector3(mid + x * 0.22f, 1.88f, Floor.GarageNear - 2.35f);
            look = new Vector3(mid + x * 0.30f, 0.72f, 0.40f);
            fov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(43f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg, 44f, 78f);
        }

        /// <summary>Down the stairs or up them, along with whoever is on them.</summary>
        public static void Stairs(float aspect, Vector2 who, out Vector3 at, out Vector3 look, out float fov)
        {
            float up = Floor.Step(who.x, who.y) - Floor.CellarFloor, x = Mathf.Clamp(who.x, -7.6f, -5.1f);
            at = new Vector3(x + 0.10f, up + 1.30f, Floor.StairsNear - 3.1f);
            look = new Vector3(x, up + 0.95f, Floor.StairsFar);
            fov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(33f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg, 36f, 66f);
        }

        /// <summary>The same once it's been turned: between the walls, over the steps and under the ceiling that goes down with them.</summary>
        public static void OnStairs(ref Vector3 at, ref Vector3 look, ref float fov, float aspect, Vector2 who, Vector2[] mates, int few, float yaw, float rise)
        {
            float up = Floor.Step(who.x, who.y) - Floor.CellarFloor;
            var room = new Space(Floor.StairsLeft + Off, Floor.StairsRight - Off, Floor.StairsNear + Off, Floor.StairsFar - Off, 2.05f);
            at.y -= up; look.y -= up;
            Turn(ref at, ref look, ref fov, aspect, 0f, mates, few, yaw, rise, room);
            at.y += up; look.y += up;
            if (at.z < Floor.StairsNear) return;
            float y = Mathf.Clamp(at.y, Floor.Step(at.x, Floor.StairsFar - 0.4f) - Floor.CellarFloor + 0.75f, Floor.StairsRoof(at.x) - Floor.CellarFloor - 0.12f);
            at.y = y;
            if (few > 0) look = Vector3.Lerp(look, new Vector3(who.x, up + 0.9f, who.y), Mathf.Clamp01((new Vector2(at.x, at.z) - who).magnitude - 0.4f));
        }

        public static Gap GarageGap => new Gap(Floor.GarageLeft, Floor.GarageRight, Floor.GarageTall, Floor.GarageNear);

        /// <summary>The yard, over its near fence. who: whoever it leans after.</summary>
        public static void Yard(float aspect, Vector2 who, out Vector3 at, out Vector3 look, out float fov)
        {
            const float mid = (Floor.YardLeft + Floor.YardRight) / 2f;
            float x = who.x - mid, z = Mathf.Clamp(who.y, -3f, 3f);
            at = new Vector3(mid + x * 0.14f, 5.6f, Floor.YardNear - 5.0f + z * 0.10f);
            look = new Vector3(mid + x * 0.24f, 1.45f, 1.0f + z * 0.14f); // with the treehouse, up to its roof
            fov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(35.7f * Mathf.Deg2Rad) / aspect) * Mathf.Rad2Deg, 36f, 66f);
        }

        /// <summary>The nook from the living room, over the couch and whoever sits on it. The same picture as Art/Den/look.py nook.</summary>
        public static void Nook(float aspect, out Vector3 at, out Vector3 look, out float fov)
        {
            const float mid = (Floor.NookLeft + Floor.NookRight) / 2f;
            at = new Vector3(mid, 2.25f, -0.35f);
            look = new Vector3(mid, 0.90f, -3.5f);
            fov = Mathf.Clamp(2f * Mathf.Atan(Mathf.Tan(28f * Mathf.Deg2Rad) * Mathf.Max(1f, 1.1f / aspect)) * Mathf.Rad2Deg, 56f, 84f);
        }

        /// <summary>
        /// One of the rooms next to the living room, turned as far as that is: whoever walks from one into the other goes on the same way on the screen.
        /// at, look and fov: the room's own picture, from outside, which it leaves once it's turned away from there, for one from inside that goes along
        /// with whoever is in there. own: how far that one is turned, 0 or 180, or null if there is none. who: the first few of these are the guests it's about.
        /// </summary>
        public static void Turn(ref Vector3 at, ref Vector3 look, ref float fov, float aspect, float? own, Vector2[] who, int few, float yaw, float rise, in Space room)
        {
            float round = own.HasValue ? Q.Ease(3f, 20f, Mathf.Abs(Mathf.DeltaAngle(own.Value, yaw))) : 1f;
            Vector2 seen = new Vector2(look.x, look.z), away = seen - new Vector2(at.x, at.z);
            float a = (yaw + (own.HasValue ? Mathf.DeltaAngle(own.Value, Mathf.Atan2(away.x, away.y) * Mathf.Rad2Deg) * (1f - round) : 0f)) * Mathf.Deg2Rad;
            Vector2 ahead = new Vector2(Mathf.Sin(a), Mathf.Cos(a)), right = new Vector2(ahead.y, -ahead.x), hub = seen;
            float deep = 0f; // from the first of them to the last
            if (few > 0)
            {
                float first = float.MaxValue, last = float.MinValue, least = float.MaxValue, most = float.MinValue;
                for (int i = 0; i < few; i++)
                {
                    float z = Vector2.Dot(who[i], ahead), x = Vector2.Dot(who[i], right);
                    first = Mathf.Min(first, z); last = Mathf.Max(last, z); least = Mathf.Min(least, x); most = Mathf.Max(most, x);
                }
                hub = ahead * first + right * ((least + most) * 0.5f);
                deep = last - first;
            }
            hub = new Vector2(Mathf.Clamp(hub.x, room.Left, room.Right), Mathf.Clamp(hub.y, room.Near, room.Far));
            Vector2 them = hub;
            hub = Vector2.Lerp(seen, hub, round);

            // Straight back from there, as far as the walls let it.
            float near = Mathf.Lerp(Mathf.Min(at.z, room.Near), room.Near, round), far = Mathf.Lerp(Mathf.Max(at.z, room.Far), room.Far, round), back = Mathf.Lerp(away.magnitude, Behind, round);
            if (ahead.x > 1e-4f) back = Mathf.Min(back, (hub.x - room.Left) / ahead.x);
            if (ahead.x < -1e-4f) back = Mathf.Min(back, (hub.x - room.Right) / ahead.x);
            if (ahead.y > 1e-4f) back = Mathf.Min(back, (hub.y - near) / ahead.y);
            if (ahead.y < -1e-4f) back = Mathf.Min(back, (hub.y - far) / ahead.y);
            back = Mathf.Max(back, 0f);

            // The closer it has to be, the more it looks down on them.
            float roof = Mathf.Lerp(Mathf.Max(at.y, room.Roof), room.Roof, round);
            float up = Mathf.Clamp(Mathf.Lerp(at.y, Mathf.Lerp(room.Roof, 1.70f, Q.Ease(0.4f, 2.4f, back)), round) + rise, 0.9f, roof);
            float down = (Mathf.Atan2(up - Waist, back) + Mathf.Atan2(up - Waist, back + deep)) * 0.5f;
            down = Mathf.Min(Mathf.Lerp(Mathf.Atan2(up - look.y, back), down, round), Steepest * Mathf.Deg2Rad);
            fov = Mathf.Lerp(fov, Mathf.Clamp(2f * Mathf.Atan(0.62f * Mathf.Max(1f, 1.3f / aspect)) * Mathf.Rad2Deg, 62f, 84f), round);
            // On the way from one picture to the other the first of them may be closer than what it looks at.
            float by = Mathf.Max(0.1f, Vector2.Dot(them - hub, ahead) + back);
            if (few > 0) down = Mathf.Lerp(down, Mathf.Clamp(Mathf.Atan2(up - Waist, by) - fov * 0.15f * Mathf.Deg2Rad, down, Steepest * Mathf.Deg2Rad), round * 8f);
            at = new Vector3(hub.x - ahead.x * back, up, hub.y - ahead.y * back);
            look = at + new Vector3(ahead.x * Mathf.Cos(down), -Mathf.Sin(down), ahead.y * Mathf.Cos(down)) * Mathf.Max(3f, back);
        }

        /// <summary>How far behind them it is if there's room, how far down it looks at most, and what it looks at.</summary>
        const float Behind = 2.8f, Steepest = 70f, Waist = 0.85f;

        /// <summary>
        /// Brings a camera in front of the gap so close to it that the gap fills the picture, and has it look down a little if it would see
        /// over the ceiling. Turned too far for that, it comes inside.
        /// </summary>
        public static void Keep(ref Vector3 at, ref Vector3 look, float fov, float aspect, in Gap gap)
        {
            if (gap.At - at.z <= -Inside) return;
            var lens = new Aim(at, look, fov, aspect);
            Vector3 to = look - at;
            at.y = Mathf.Min(at.y, gap.Tall - Under);
            at = Closer(at, lens, gap, out float down);
            look = at + (down == lens.Down ? to : new Vector3(lens.Sin * Mathf.Cos(down), -Mathf.Sin(down), lens.Cos * Mathf.Cos(down)) * to.magnitude);
        }

        /// <summary>
        /// How far to the right a camera in front of the gap has to go before that, so that whoever stands next to the gap stays in the picture.
        /// who: the first few of these are the guests it's about.
        /// </summary>
        public static float Aside(Vector3 at, Vector3 look, float fov, float aspect, in Gap gap, Vector2[] who, int few)
        {
            if (few == 0 || gap.At - at.z <= -Inside) return 0f;
            var lens = new Aim(at, look, fov, aspect);
            at.y = Mathf.Min(at.y, gap.Tall - Under);
            float x = at.x;
            for (int i = 0; i < 5; i++) // further along it may have to be closer, and the other way round
                x = Along(Closer(new Vector3(x, at.y, at.z), lens, gap, out float down), down, lens, gap, who, few, at);
            return x - at.x;
        }

        /// <summary>Which way a camera looks, how far down (in radians), and how far its picture goes up and to the side for every metre ahead.</summary>
        readonly struct Aim
        {
            public readonly float Sin, Cos, Down, Up, Side;

            public Aim(Vector3 at, Vector3 look, float fov, float aspect)
            {
                Vector3 to = look - at;
                float level = Mathf.Max(1e-4f, Mathf.Sqrt(to.x * to.x + to.z * to.z));
                Sin = to.x / level; Cos = to.z / level; Down = Mathf.Atan2(-to.y, level);
                Up = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad); Side = Up * aspect;
            }
        }

        /// <summary>The same place, as far towards the gap as it has to be. down: how far down it looks there.</summary>
        static Vector3 Closer(Vector3 at, in Aim lens, in Gap gap, out float down)
        {
            down = lens.Down;
            float back = gap.At - at.z, room = Room(at, down, lens, gap);
            if (room <= 0f) { at.z = gap.At + Inside; return at; }
            if (back <= 0f) return at;
            if (Over(at, down, lens, gap) < Mathf.Min(back, room))
            {
                float low = down;
                down = Mathf.Max(down, Mathf.Atan(lens.Up)); // there the top of the picture is level
                for (int i = 0; i < 14; i++)
                {
                    float mid = (low + down) * 0.5f;
                    if (Over(at, mid, lens, gap) < Mathf.Min(back, Room(at, mid, lens, gap))) low = mid; else down = mid;
                }
                room = Room(at, down, lens, gap);
            }
            at.z = gap.At - Mathf.Min(back, room);
            return at;
        }

        /// <summary>
        /// How far along the gap it has to be to see them all: towards them, if they're on the side it has been turned to. from: where it would be
        /// otherwise. The further that is in front of the gap, and the closer it has come since, the more it may move: once it's inside it doesn't.
        /// </summary>
        static float Along(Vector3 at, float down, in Aim lens, in Gap gap, Vector2[] who, int few, Vector3 from)
        {
            float way = lens.Sin < 0f ? 1f : -1f, c = Mathf.Cos(down), s = Mathf.Sin(down), turn = Mathf.Abs(lens.Sin), most = lens.Side * 0.86f, a = lens.Cos - most * turn * c, x = from.x * way;
            if (a < 0.05f) return from.x; // they're in it anyway
            for (int i = 0; i < few; i++)
            {
                float edge = ((who[i].y - at.z) * (turn + most * lens.Cos * c) + most * (at.y - 0.7f) * s) / a;
                x = Mathf.Min(x, who[i].x * way + Mathf.Max(edge, 2.2f)); // closer than that they'd be under the picture
            }
            float reach = (2f * (at.z - from.z) + 4f * Mathf.Max(0f, gap.At - from.z)) * Mathf.Min(1f, turn * 4f);
            return Mathf.Max(x, from.x * way - reach) * way;
        }

        /// <summary>One corner of the picture: how far to the right and how far up it goes for every metre towards the TV's wall. False if it doesn't go there.</summary>
        static bool Corner(float right, float up, float down, in Aim lens, out float x, out float y)
        {
            float s = Mathf.Sin(down), c = Mathf.Cos(down), ahead = c + up * s, z = ahead * lens.Cos - right * lens.Sin;
            x = (ahead * lens.Sin + right * lens.Cos) / z;
            y = (up * c - s) / z;
            return z > 1e-3f;
        }

        /// <summary>How far from the gap nothing next to it or under it is to be seen. 0: nowhere.</summary>
        static float Room(Vector3 at, float down, in Aim lens, in Gap gap)
        {
            float most = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                if (!Corner(i % 2 == 0 ? -lens.Side : lens.Side, i < 2 ? -lens.Up : lens.Up, down, lens, out float x, out float y)) return 0f;
                if (x < 0f) most = Mathf.Min(most, (at.x - gap.Left) / -x);
                if (x > 0f) most = Mathf.Min(most, (gap.Right - at.x) / x);
                if (y < 0f) most = Mathf.Min(most, at.y / -y);
            }
            return most;
        }

        /// <summary>And nothing over it.</summary>
        static float Over(Vector3 at, float down, in Aim lens, in Gap gap)
        {
            float most = float.MaxValue;
            for (int i = 0; i < 2; i++)
                if (Corner(i == 0 ? -lens.Side : lens.Side, lens.Up, down, lens, out _, out float y) && y > 0f) most = Mathf.Min(most, (gap.Tall - at.y) / y);
            return most;
        }
    }
}
