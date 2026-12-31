using System.Collections.Generic;
using Hushed.Sim;
using UnityEngine;

namespace Hushed
{
    /// <summary>A body from Blender whose bones go where a HushPose says.</summary>
    public sealed class HushPerson
    {
        public readonly HushModel Model;
        public readonly HushPose Pose;
        readonly Transform[] bones = new Transform[HushPose.Names.Length];
        readonly Quaternion[] rest = new Quaternion[HushPose.Names.Length];
        readonly bool whole = true;

        // How they get about.
        Vector3 was;
        Vector2 going;
        bool placed;
        public Vector2 Way { get; private set; }
        public float Speed { get; private set; }
        public float Far { get; private set; }

        public Transform Root => Model.Root;

        public HushPerson(string name, Transform parent)
        {
            Model = HushLook.Add(name, parent);
            var found = new Dictionary<string, Transform>();
            foreach (var t in Root.GetComponentsInChildren<Transform>(true)) found[t.name] = t;
            var at = new Vector3[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                if (!found.TryGetValue(HushPose.Names[i], out bones[i])) { whole = false; at[i] = Vector3.up * i; continue; }
                rest[i] = Quaternion.Inverse(Root.rotation) * bones[i].rotation;
                at[i] = Root.InverseTransformPoint(bones[i].position);
            }
            if (!whole) Debug.LogError("A bone is missing from " + name);
            Pose = new HushPose(at);
        }

        /// <summary>Stands them somewhere, and works out which way they are walking from where they were.</summary>
        public void Place(Vector3 at, float yaw, float dt)
        {
            var step = Geo.Flat(at - was);
            if (!placed || step.magnitude > 1f) { step = Vector2.zero; going = Vector2.zero; }
            placed = true; was = at;
            if (dt > 1e-5f) going = Vector2.Lerp(going, step / dt, 1f - Mathf.Exp(-14f * dt));
            Speed = going.magnitude; Far = step.magnitude;
            Way = Speed > 0.12f ? new Vector2(Vector2.Dot(going, Geo.RightOf(yaw)), Vector2.Dot(going, Geo.Heading(yaw))) / Speed : Vector2.zero;
            Root.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
        }

        /// <summary>Moves the bones to where the pose has them.</summary>
        public void Apply() => Apply(Pose);

        /// <param name="pose">Somebody else's, worked out for a body like this one: see HushFilm.</param>
        public void Apply(HushPose pose)
        {
            if (!whole) return;
            var turn = Root.rotation;
            bones[0].position = Root.position + turn * pose.Joint[0];
            for (int i = 0; i < bones.Length; i++) bones[i].rotation = turn * pose.Turn[i] * rest[i];
        }

        /// <summary>Where a joint is now.</summary>
        public Vector3 At(int joint) => Root.position + Root.rotation * Pose.Joint[joint];
        /// <summary>A spot on the body as it was made, wherever that has gone.</summary>
        public Vector3 On(int joint, Vector3 made) => Root.position + Root.rotation * (Pose.Joint[joint] + Pose.Turn[joint] * (made - Pose.Rest[joint]));

        public enum Held { Gun, Knife, Phone }

        /// <summary>Puts something in the right hand for good. It turns with the hand.</summary>
        public HushModel Give(string thing, Held how)
        {
            var m = HushLook.Add(thing, null);
            Vector3 f = HushPose.Fingers(1f), p = HushPose.Palm(1f), at = Pose.Grip(HushPose.HandR);
            var turn = how == Held.Gun ? Bend.Frame(f, Vector3.forward) : how == Held.Knife ? Bend.Frame(Vector3.forward, -f) : Bend.Frame(f, p);
            if (whole)
            {
                var hand = bones[HushPose.HandR];
                // As the hand was made, whatever it is doing now.
                var made = Root.rotation * rest[HushPose.HandR];
                m.Root.SetParent(hand, false);
                m.Root.rotation = hand.rotation * Quaternion.Inverse(made) * (Root.rotation * turn);
                m.Root.position = hand.position + hand.rotation * Quaternion.Inverse(made) * (Root.rotation * (at - Pose.Rest[HushPose.HandR]));
            }
            m.Tint(Color.white, Color.white, Color.white, Color.white, Color.white);
            return m;
        }
    }

    /// <summary>Everybody who has nothing to do with it: on the platform, and packed into the carriage with them.</summary>
    public sealed class HushCrowd
    {
        static readonly string[] Kinds = { "Overcoat", "Lady", "Puffer", "Hoodie", "Trench", "Beret", "Suit", "Denim" };
        // What there is in the shops this winter. Nothing as red or as blue as the players' scarves.
        static readonly string[][] Coats =
        {
            new[] { "4a4f5c", "2f3238", "6b5a48", "7a7468", "3c4a44" }, new[] { "8a3a44", "7d6a58", "4a5048", "b08a5a", "5c4660" }, new[] { "3f6a4e", "2c3a4c", "a87a30", "5a5e66", "6a3c34" }, new[] { "8a8f98", "5a6a58", "4a4450", "a89a80", "37414c" },
            new[] { "b59b6c", "8c7c60", "56584e", "a08a70" }, new[] { "4a5a78", "8a6a50", "9a9688", "5a4a58" }, new[] { "2f3646", "4a4a4e", "5c5448", "6a6e76" }, new[] { "5878a0", "44546a", "6c7c8c", "3c3f48" },
        };
        static readonly string[] Legs = { "2b2d33", "39425a", "3a3530", "26262c", "4a4438", "33405c", "5a5c60" };
        static readonly string[] Hairs = { "3b2417", "1c1512", "5a4030", "8a8580", "c98a4a", "6a3a20", "2a2220", "b8b0a4" };
        static readonly string[] Skins = { "e8b894", "8a5a3c", "d9a47e", "f0c4a4", "6a4430", "c98a64", "f0c8a8", "a8704c" };
        static readonly string[] Extras = { "8a5a3a", "c9a23a", "4a4038", "5a3a28", "7a4a2a", "6a7a5a", "d8d8d8", "7a6a8a", "a86a4a" };

        sealed class One
        {
            public HushPerson Body;
            public HushPose.Habit Habit;
            public HushModel Case, Paper, Phone;
            public float Own;
            public Color[] Colours;
            public bool Away = true, Phoning, Reading;
        }

        readonly Transform root;
        readonly One[] all = new One[Rules.People];
        readonly HushRiders riders = new HushRiders();
        int dressed = int.MinValue;

        public HushCrowd(Transform root)
        {
            this.root = root;
            for (int i = 0; i < all.Length; i++)
            {
                bool police = i >= Rules.Sitters && i < Rules.Sitters + Rules.Police;
                all[i] = new One { Body = new HushPerson(police ? "Police" : Kinds[(i * 5 + i / 8) % Kinds.Length], root), Own = (i * 0.618034f + 0.13f) % 1f };
                all[i].Body.Model.Show(false);
            }
        }

        static Color Hex(string h) => new Color32(System.Convert.ToByte(h.Substring(0, 2), 16), System.Convert.ToByte(h.Substring(2, 2), 16), System.Convert.ToByte(h.Substring(4, 2), 16), 255);

        /// <summary>New clothes for a new round.</summary>
        void Dress(int seed)
        {
            dressed = seed;
            var luck = new System.Random(seed * 7 + 5);
            string Any(string[] from) => from[luck.Next(from.Length)];
            Color[] Clothes(int kind) => new[] { Hex(Any(Coats[kind])), Hex(Any(Legs)), Hex(Any(Hairs)), Hex(Any(Skins)), Hex(Any(Extras)) };
            for (int i = 0; i < all.Length; i++)
            {
                var o = all[i];
                bool sits = i < Rules.Sitters, police = !sits && i < Rules.Sitters + Rules.Police;
                var c = o.Colours = Clothes((i * 5 + i / 8) % Kinds.Length);
                if (police) { c[0] = Hex("1d2740"); c[1] = Hex("1b2236"); c[4] = Hex("1d2740"); }
                o.Body.Model.Tint(c[0], c[1], c[2], c[3], c[4]);
                double r = luck.NextDouble();
                o.Habit = sits ? HushPose.Habit.None : police ? HushPose.Habit.Folded : r < 0.2 ? HushPose.Habit.Case : r < 0.42 ? HushPose.Habit.Pockets : r < 0.56 ? HushPose.Habit.Folded : r < 0.7 ? HushPose.Habit.Strap : HushPose.Habit.None;
                if (o.Habit == HushPose.Habit.Case && o.Case == null) { o.Case = HushLook.Add("Case", root); o.Case.Show(false); }
                o.Case?.Tint(Color.white, Color.white, Color.white, Color.white, Color.Lerp(c[4], c[0], 0.35f));
                if (sits && i % 2 == 1 && o.Paper == null) { o.Paper = HushLook.Add("Paper", root); o.Paper.Tint(Color.white, Color.white, Color.white, Color.white, Color.white); o.Paper.Show(false); }
            }
        }

        public void Update(HushState s, HushFx fx, float dt)
        {
            if (s.Seed != dressed) Dress(s.Seed);
            if (s.Riding) { Ride(s, fx, dt); return; }
            for (int i = 0; i < all.Length; i++)
            {
                var o = all[i]; var p = s.People[i];
                if (p.Gone) { Hide(o); continue; }
                o.Away = false;
                o.Body.Model.Show(true);
                float high = p.Up > 0f ? Station.OnStairs(p.FarEnd ? 1 : -1, p.Up).y : 0f, speed = o.Body.Speed;
                o.Body.Place(Geo.Up(p.At, high), p.Yaw, dt);
                bool phone = p.Mood == Mood.Phone;
                var d = new HushPose.Doing
                {
                    Way = o.Body.Way, Speed = o.Body.Speed, Far = o.Body.Far, Look = Geo.Wrap(p.Gaze - p.Yaw), Time = s.Time, Own = o.Own, Mood = p.Mood, Habit = o.Habit, Sits = p.Sits, Reads = p.Sits && o.Paper != null, Points = p.Mood == Mood.Telling && speed < 0.4f && (i < Rules.Sitters || i >= Rules.Sitters + Rules.Police),
                    // Stairs go up towards the middle of the platform.
                    Climb = p.Up > 0f ? Station.StairsSteep * (Mathf.Abs(Geo.Wrap(p.Yaw - (p.FarEnd ? 180f : 0f))) < 90f ? 1f : -1f) : 0f,
                };
                o.Body.Pose.Person(d, dt);
                o.Body.Apply();
                if (phone && o.Phone == null) o.Phone = o.Body.Give("Phone", HushPerson.Held.Phone);
                o.Phone?.Show(o.Phoning = phone);
                if (o.Case != null) Trail(o, p, dt);
                if (o.Paper != null && i < Rules.Sitters)
                {
                    o.Paper.Show(o.Reading = !phone && p.Sits && p.Mood < Mood.Telling);
                    if (o.Reading) Read(o);
                }
                else if (o.Reading) o.Paper.Show(o.Reading = false); // left over from the train
                fx.Shadow(o.Body.Root.position, p.Sits ? 0.5f : 0.42f, 0.62f);
            }
        }

        /// <summary>Nobody to be seen: the opening film has its own people.</summary>
        public void HideAll()
        {
            foreach (var o in all) Hide(o);
        }

        static void Hide(One o)
        {
            if (o.Away) return;
            o.Away = true;
            o.Body.Model.Show(false); o.Case?.Show(false); o.Paper?.Show(false); o.Phone?.Show(false);
        }

        /// <summary>A suitcase: beside whoever stands, behind whoever walks. Dropped when they run, or have something to tell.</summary>
        static void Trail(One o, in Folk p, float dt)
        {
            if (p.Mood >= Mood.Telling) return;
            o.Case.Show(true);
            float roll = Mathf.Clamp01(o.Body.Speed / 0.5f);
            var at = o.Body.Root.TransformPoint(Vector3.Lerp(new Vector3(0.31f, 0f, 0.12f), new Vector3(0.26f, 0.02f, -0.78f), roll) * o.Body.Pose.Size);
            var turn = o.Body.Root.rotation * Quaternion.Euler(roll * 42f, 0f, 0f);
            float k = (at - o.Case.Root.position).sqrMagnitude > 4f ? 1f : 1f - Mathf.Exp(-10f * dt);
            o.Case.Root.SetPositionAndRotation(Vector3.Lerp(o.Case.Root.position, at, k), Quaternion.Slerp(o.Case.Root.rotation, turn, k));
        }

        /// <summary>The paper goes where the hands are.</summary>
        static void Read(One o)
        {
            var between = (o.Body.On(HushPose.HandL, o.Body.Pose.Grip(HushPose.HandL)) + o.Body.On(HushPose.HandR, o.Body.Pose.Grip(HushPose.HandR))) * 0.5f;
            o.Paper.Root.SetPositionAndRotation(between + o.Body.Root.rotation * new Vector3(0f, 0.02f, 0.05f), o.Body.Root.rotation * Quaternion.Euler(16f, 0f, 0f));
        }

        /// <summary>The same people as on the platform, but for the police: they stay there.</summary>
        static int Aboard(int rider) => rider < Rules.Sitters ? rider : rider + Rules.Police;

        void Ride(HushState s, HushFx fx, float dt)
        {
            riders.Update(s, dt);
            for (int i = Rules.Sitters; i < Rules.Sitters + Rules.Police; i++) Hide(all[i]);
            for (int i = Aboard(riders.All.Length); i < all.Length; i++) Hide(all[i]);
            for (int i = 0; i < riders.All.Length; i++)
            {
                var r = riders.All[i]; var o = all[Aboard(i)];
                o.Away = false;
                o.Case?.Show(false);
                o.Body.Place(Geo.Up(r.At, 0f), r.Seat.Yaw, dt);
                var d = riders.Doing(r, s.Time, o.Body.Pose.Size, o.Body.Way, o.Body.Speed, o.Body.Far);
                o.Body.Pose.Person(d, dt);
                o.Body.Apply();
                o.Phoning = d.Mood == Mood.Phone; o.Reading = d.Reads;
                if (o.Phoning && o.Phone == null) o.Phone = o.Body.Give("Phone", HushPerson.Held.Phone);
                if (o.Reading)
                {
                    if (o.Paper == null) { o.Paper = HushLook.Add("Paper", root); o.Paper.Tint(Color.white, Color.white, Color.white, Color.white, Color.white); }
                    Read(o);
                }
                fx.Shadow(o.Body.Root.position, r.Seat.Sits ? 0.5f : 0.42f, 0.7f);
            }
        }

        /// <summary>Hides whoever would fill a camera's whole picture.</summary>
        public void Clear(Vector3 eye, Vector3 player, bool riding)
        {
            var to = Geo.Flat(player); var from = Geo.Flat(eye);
            foreach (var o in all)
            {
                if (o.Away) continue;
                bool shown;
                if (riding) shown = !HushEye.InTheWay(from, Geo.Flat(o.Body.Root.position));
                else shown = !(Geo.Off(Geo.Flat(o.Body.Root.position), from, to, out float along) < 0.36f && along < 0.8f && o.Body.Root.position.y < 0.5f);
                o.Body.Model.Show(shown); o.Case?.Show(shown && !riding); o.Phone?.Show(shown && o.Phoning); o.Paper?.Show(shown && o.Reading);
            }
        }

        public Vector3 Head(int who) => all[who].Body.At(HushPose.Head);
        public Vector3 Body(int who) => all[who].Body.At(HushPose.Chest);
    }
}
