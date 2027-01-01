using System;
using UnityEngine;
using Split.Sim;

namespace Split
{
    /// <summary>One painted miniature: where it stands, how it leans, and what the picture knows about it, which is always a little behind the game.</summary>
    public sealed class Figure
    {
        public int Id, Side, Hp, Max, Carry;
        public Kind Kind;
        public string Name;
        public double X, Y;
        public float R, Tall;
        /// <summary>Off the board.</summary>
        public bool Gone;
        public bool Nap;
        public bool Up => Hp > 0 && !Gone;

        public readonly Transform Root;
        /// <summary>Which way it looks, in degrees.</summary>
        public float Yaw;
        /// <summary>How the miniature is off its base: moved, tipped forwards and sideways in degrees, and stretched.</summary>
        public Vector3 Off, Size = Vector3.one;
        public float Pitch, Roll;
        Piece mini, stand, vines;
        readonly Piece jelly;

        public Figure(Transform parent, Unit u)
        {
            Id = u.Id; Side = u.Side; Hp = u.Hp; Max = u.Max; Carry = u.Carry; Kind = u.Kind; Name = u.Name; X = u.X; Y = u.Y; R = (float)u.R; Nap = u.Asleep;
            Tall = Kind == Kind.Goblin ? 1.35f : Kind == Kind.Cube ? 2f : Kind == Kind.Dragon ? Nap ? 1.6f : 3.3f : Kind == Kind.Mimic ? 1f : 1.95f;
            Root = new GameObject(Name).transform;
            Root.SetParent(parent, false);
            mini = new Piece(Root, Kind == Kind.Cube ? SplitLook.Kept("lunch", Lunch) : SplitLook.Shape(Kind == Kind.Dragon && Nap ? "sleeper" : Kind.ToString().ToLowerInvariant(), Side));
            if (Kind == Kind.Cube) jelly = new Piece(mini.At, SplitLook.Kept("jelly", () => { var c = new Clay(); c.Box(1.75f, 6); return c.Form; }), SplitLook.Glow(6, 4)).Put(new Vector3(0f, 0.935f, 0f), Quaternion.identity);
            if (!Nap && Kind != Kind.Mimic) Base();
            if (Kind == Kind.Mimic) Size = Vector3.one * 1.3f;
            Yaw = Kind == Kind.Dragon ? 180f : Side == 0 ? 90f : Side == 1 ? -90f : X < 11 ? 180f + 69f : X > 11 ? 180f - 69f : 180f;
        }

        void Base()
        {
            float r = Kind == Kind.Dragon ? 1.5f : Kind == Kind.Cube ? 1.2f : 0.46f;
            stand = Stand(Root, r, Side);
        }
        /// <summary>What a miniature stands on, its rim in the colour of its side.</summary>
        public static Piece Stand(Transform parent, float r, int side) => new Piece(parent, Foot(r, side));
        public static Mesh Foot(float r, int side) => SplitLook.Kept("base" + r + side, () =>
        {
            var c = new Clay { Paint = Clay.Tinted(0x1b191c, 0.5f) };
            c.Tube(r, r * 0.94f, 0f, 0.1f, 40);
            c.Paint = Clay.Tinted(side == 0 ? 0xb32c27 : side == 1 ? 0x2b66b8 : 0x4c4850, 0.6f);
            if (side < 2) c.Paint.a = SplitLook.Lit;
            c.Place = Matrix4x4.TRS(new Vector3(0f, 0.075f, 0f), Quaternion.identity, Vector3.one);
            c.Hoop(r * 0.97f, 0.032f, 48, 8);
            return c.Form;
        });

        /// <summary>What the cube has eaten so far.</summary>
        static Form Lunch()
        {
            var c = new Clay();
            void In(string what, Vector3 at, Vector3 turn, float size = 1f) => c.Add(SplitLook.Painted(what), Matrix4x4.TRS(at, Quaternion.Euler(turn), Vector3.one * size));
            In("skull", new Vector3(0.42f, 1.02f, -0.3f), new Vector3(-20f, 150f, 34f)); In("goblet", new Vector3(-0.4f, 1.1f, -0.42f), new Vector3(-57f, 0f, 50f)); In("crown", new Vector3(0.2f, 0.55f, 0.35f), new Vector3(-45f, 0f, 22f));
            In("skeleton", new Vector3(-0.15f, 0.35f, 0.05f), new Vector3(20f, 146f, 28f), 0.72f);
            SplitBoard.Heap(c, 34, 0.6f, 0.2f, 5, new Vector3(0f, 0.16f, 0f));
            return c.Form;
        }

        /// <summary>It wakes up, and is a good deal larger.</summary>
        public void Wake()
        {
            Nap = false; Tall = 3.3f;
            mini.Mesh = SplitLook.Shape("dragon", 2);
            if (stand == null) Base();
        }

        public float Tied
        {
            set
            {
                if (value <= 0f) { if (vines != null) vines.Shown = false; return; }
                if (vines == null) vines = new Piece(Root, SplitLook.Kept("vines", Vines));
                vines.Shown = true;
                float k = Mathf.Max(1f, R * 1.7f);
                vines.At.localScale = new Vector3(k, k * value, k);
            }
        }
        static Form Vines()
        {
            var c = new Clay { Paint = Clay.Tinted(0x5f8a3a, 0.2f) };
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.698f;
                // Half a hoop each, standing up
                c.Place = Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * 0.4f, 0.05f, Mathf.Sin(a) * 0.4f), Quaternion.Euler(0f, a * Mathf.Rad2Deg + 69f, 0f) * Quaternion.Euler(-90f, 0f, 0f), Vector3.one);
                c.Hoop(0.4f, 0.035f, 12, 5, Mathf.PI);
            }
            return c.Form;
        }

        public void Lie() { Pitch = -90f; Off = new Vector3(0f, 0.18f, 0f); }
        public void Rise() { Pitch = Roll = 0f; Off = Vector3.zero; }

        public Vector3 At { get => Root.localPosition; set => Root.localPosition = value; }
        public Vector3 Top(float more = 0.55f) => At + Vector3.up * (Tall + more);
        public bool Shown { set => Root.gameObject.SetActive(value); }

        public void Tick(float now)
        {
            var size = Size;
            if (Nap) { float s = Mathf.Sin(now * 1.3f); size = Vector3.Scale(size, new Vector3(1f + 0.012f * s, 1f + 0.035f * s, 1f + 0.012f * s)); }
            Root.localRotation = Quaternion.Euler(0f, Yaw, 0f);
            mini.At.localPosition = Off + Vector3.up * (stand != null && Kind != Kind.Cube ? 0.1f : 0f);
            mini.At.localRotation = Quaternion.Euler(Pitch, 0f, Roll);
            mini.At.localScale = size;
            if (jelly != null) jelly.At.localScale = new Vector3(1f, 1f + 0.03f * Mathf.Sin(now * 2f), 1f);
        }
    }
}
