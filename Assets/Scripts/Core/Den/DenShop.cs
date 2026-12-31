using System.Collections.Generic;
using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// The mail-order shop as you see it in the room: the catalogue on the kitchen table with somebody's life savings next to it, envelopes on
    /// their way to the door, and the parcels that come back. The rules are in Sim/Shop.cs, the models in Art/Den/shop.py.
    /// </summary>
    public sealed class DenShop
    {
        /// <summary>One guest's: what's in their hand, and the parcel they carry or open.</summary>
        sealed class Post
        {
            public Transform Envelope;
            public Box Box;
            public DenModel Letter;
            public Vector3 At;         // where the envelope was when the wormhole took it
            public Quaternion Turn;
            public bool Lit;           // it still glows from being down there
        }

        /// <summary>A parcel, with its flaps on hinges.</summary>
        sealed class Box
        {
            public readonly Transform Root;
            readonly DenModel model;
            readonly Transform left, right, front, back;
            readonly Transform[] nuts = new Transform[Nuts];

            public Box(Transform parent, float still = 0f)
            {
                var m = model = DenLook.Add("Mail", parent, false, still);
                Root = m.Root;
                Only(m, "Parcel", "FlapL", "FlapR", "FlapF", "FlapB", "Nut");
                Vector3 size = Stance.Parcel;
                Transform Hinge(string part, float x, float z) { var j = m.Joint(part, Vector3.zero); j.localPosition = new Vector3(x, size.y, z); return j; }
                left = Hinge("FlapL", -size.x / 2f, 0f); right = Hinge("FlapR", size.x / 2f, 0f); front = Hinge("FlapF", 0f, size.z / 2f); back = Hinge("FlapB", 0f, -size.z / 2f);
                for (int i = 0; i < Nuts; i++) nuts[i] = m.Joint("Nut" + i, Vector3.zero);
                Pop(-1f);
            }

            /// <summary>Light that's on all of it.</summary>
            public void Shine(Color c) { foreach (var (_, _, r) in model.All) model.Shine(r, c); }

            /// <summary>0: taped shut, 1: wide open.</summary>
            public void Open(float lid)
            {
                float big = 215f * lid, small = 128f * Q.Ease(0.3f, 1f, lid);
                left.localRotation = Quaternion.Euler(0f, 0f, big); right.localRotation = Quaternion.Euler(0f, 0f, -big);
                front.localRotation = Quaternion.Euler(small, 0f, 0f); back.localRotation = Quaternion.Euler(-small, 0f, 0f);
            }

            /// <summary>What it was packed in flies out and comes down on the carpet. t: seconds since, below 0 for not yet.</summary>
            public void Pop(float t)
            {
                for (int i = 0; i < Nuts; i++)
                {
                    if (nuts[i].gameObject.activeSelf != t >= 0f) nuts[i].gameObject.SetActive(t >= 0f);
                    if (t < 0f) continue;
                    float way = i * 137.5f * Mathf.Deg2Rad, out_ = 0.45f + 0.35f * Mathf.Repeat(i * 0.618f, 1f), up = 1.9f + 0.9f * Mathf.Repeat(i * 0.377f, 1f), from = Stance.Parcel.y;
                    float lands = (up + Mathf.Sqrt(up * up + 2f * Fall * (from - Rest))) / Fall, k = Mathf.Min(t, lands);
                    nuts[i].localPosition = new Vector3(Mathf.Cos(way) * out_ * k, from + up * k - 0.5f * Fall * k * k, Mathf.Sin(way) * out_ * k);
                    nuts[i].localRotation = Quaternion.Euler(0f, i * 40f + k * 300f, k * 500f + i * 25f);
                }
            }
        }

        const int Nuts = 10, OnStep = 5;
        const float Fall = 7f, Rest = 0.010f;

        readonly Transform parent, leaf;
        readonly DenModel shop;
        readonly GameObject[] cash = new GameObject[4];
        readonly Box[] step = new Box[OnStep]; // on the doorstep
        readonly Post[] posts = new Post[Party.Most];

        public DenShop(Transform parent)
        {
            this.parent = parent;
            shop = DenLook.Add("Shop", parent);
            var book = Floor.Thing("Catalogue");
            shop.Root.localPosition = new Vector3(book.At.x, Floor.KitchenTop, book.At.y);
            shop.Root.localRotation = Quaternion.Euler(0f, book.Turn, 0f);
            leaf = shop.Joint("Leaf", Vector3.zero);
            leaf.gameObject.SetActive(false);
            var stash = shop.Joint("Stash", Vector3.zero);
            for (int i = 0; i < cash.Length; i++) cash[i] = shop.Joint("Cash" + i, Vector3.zero, stash).gameObject;
            var at = Floor.Thing("Stash");
            stash.SetPositionAndRotation(parent.TransformPoint(new Vector3(at.At.x, Floor.KitchenTop, at.At.y)), parent.rotation * Quaternion.Euler(0f, at.Turn, 0f));
            Savings(0);
        }

        /// <summary>The catalogue, as it lies there.</summary>
        public IEnumerable<Renderer> Book { get { foreach (var (part, _, r) in shop.All) if (part == "Book") yield return r; } }

        /// <summary>Hides every part of a new model but these. "Nut" stands for all that begin with it.</summary>
        static void Only(DenModel m, params string[] parts)
        {
            foreach (var (part, _, r) in m.All)
            {
                bool one = false;
                foreach (string p in parts) one |= part == p || p == "Nut" && part.StartsWith(p);
                r.gameObject.SetActive(one);
            }
        }

        /// <summary>How full the shoebox is.</summary>
        public void Savings(int cents)
        {
            for (int i = 0; i < cash.Length; i++)
            {
                bool on = cents >= (i == 0 ? 1 : i == 1 ? 500 : i == 2 ? 2500 : 7500);
                if (cash[i].activeSelf != on) cash[i].SetActive(on);
            }
        }

        /// <summary>eye: where the camera is. What's down the wormhole goes away from there.</summary>
        public void Step(Party party, DenKid[] kids, Vector3 eye, float dt)
        {
            // The page that whoever reads is turning, on their machine: it lies on the right, and goes up and over to the left.
            Guest turns = null;
            int doorstep = 0, lifted = 0;
            foreach (var g in party.Guests)
            {
                if (!g.Here) continue;
                if ((g.Now == Doing.Reading || g.Now == Doing.Closing) && g.Turned < Guest.FlipTime) turns = g;
                bool off = g.Boxed && !g.Worm; // what the wormhole gave them never stood there
                doorstep += Mathf.Max(0, g.Parcels - (off ? 1 : 0));
                if (off) lifted = 1;
            }
            if (leaf.gameObject.activeSelf != (turns != null)) leaf.gameObject.SetActive(turns != null);
            if (turns != null) leaf.localRotation = Quaternion.Euler(0f, 0f, 180f * (turns.Way > 0 ? Guest.Over(turns.Turned) : 1f - Guest.Over(turns.Turned)));

            // The one that's lifted was the first, in the middle: the others stay where they are.
            for (int i = 0; i < OnStep; i++)
            {
                bool on = i >= lifted && i < doorstep + lifted;
                if (step[i] == null && !on) continue;
                if (step[i] == null)
                {
                    step[i] = new Box(parent, DenLook.Leaf);
                    float beside = i == 1 ? 0.37f : i == 2 ? -0.38f : i == 3 ? 0.36f : -0.36f;
                    step[i].Root.localPosition = i == 0 ? new Vector3(Floor.Doorstep.x, 0f, Floor.Doorstep.y) : new Vector3(Floor.Doorstep.x + beside, i > 2 ? Stance.Parcel.y : 0f, Floor.Doorstep.y + 0.10f);
                    step[i].Root.localRotation = Quaternion.Euler(0f, i * 11f % 23f - (i > 0 ? 9f : 0f), 0f);
                    step[i].Open(0f);
                }
                if (step[i].Root.gameObject.activeSelf != on) step[i].Root.gameObject.SetActive(on);
            }

            for (int p = 0; p < posts.Length; p++) Carry(party.Guests[p], p, kids[p], eye);
        }

        /// <summary>What the wormhole's own light does to something so far down in it.</summary>
        static Color Lit(float t, float deep) { var c = Wormhole.Glow(t, deep); return new Color(c.x, c.y, c.z).gamma; }

        void Carry(Guest g, int p, DenKid kid, Vector3 eye)
        {
            var post = posts[p] ??= new Post();
            bool worm = g.Now == Doing.Wormhole, taken = worm && g.Clock >= Wormhole.LetGo && g.Clock < Wormhole.Swallowed;
            bool letter = g.Here && !kid.Away && (taken || g.Letter && (g.Up || g.Now == Doing.Mailing && g.Clock < Guest.MailedAt || worm && g.Clock < Wormhole.LetGo));
            if (letter && post.Envelope == null)
            {
                var m = DenLook.Add("Mail", parent);
                Only(m, "Envelope");
                post.Letter = m;
                post.Envelope = m.Root;
                post.At = parent.TransformPoint(Floor.MailSlot);
            }
            if (post.Envelope != null && post.Envelope.gameObject.activeSelf != letter) post.Envelope.gameObject.SetActive(letter);
            if (letter && taken)
            {
                Vector3 at = post.At;
                Quaternion turn = post.Turn;
                Wormhole.Taken(g.Clock, Wormhole.Down(eye), ref at, ref turn, out float size, out float deep);
                post.Envelope.SetPositionAndRotation(at, turn);
                post.Envelope.localScale = Vector3.one * size;
                post.Letter.Shine("Envelope", Lit(g.Clock, deep));
                post.Lit = true;
            }
            else if (letter)
            {
                if (post.Lit) { post.Lit = false; post.Envelope.localScale = Vector3.one; post.Letter.Shine("Envelope", Color.black); }
                var hand = kid.On(Limb.HandR);
                Vector3 at = hand.TransformPoint(new Vector3(-0.014f, -0.10f, 0.02f));
                Quaternion turn = hand.rotation * Quaternion.Euler(0f, 90f, 0f);
                if (g.Now == Doing.Mailing || worm)
                {
                    // Flat, the short side first, and through. The wormhole doesn't wait for that.
                    float t = Mathf.Min(g.Clock, Guest.MailedAt - 0.03f), flat = Q.Ease(0.12f, 0.5f, t), push = Q.Ease(0.55f, Guest.MailedAt, t);
                    Vector3 ahead = kid.Root.TransformPoint(kid.Root.InverseTransformPoint(kid.HandR) + new Vector3(0f, 0f, 0.075f + 0.05f * push));
                    ahead.y = Mathf.Lerp(ahead.y, parent.TransformPoint(Floor.MailSlot).y, flat);
                    at = Vector3.Lerp(at, ahead, flat);
                    turn = Quaternion.Slerp(turn, kid.Root.rotation * Quaternion.LookRotation(Vector3.up, Vector3.right), flat);
                }
                post.Envelope.SetPositionAndRotation(post.At = at, post.Turn = turn);
            }

            var s = kid.Stance;
            bool comes = worm && g.Clock > Wormhole.Comes && g.Clock < Wormhole.Caught, box = g.Here && !kid.Away && (comes || g.Boxed && s.BoxShown);
            if (box && post.Box == null) post.Box = new Box(parent);
            if (post.Box == null) return;
            var root = post.Box.Root;
            if (root.gameObject.activeSelf != box) root.gameObject.SetActive(box);
            if (!box) return;
            Vector3 arms = kid.Root.TransformPoint(s.Box);
            Quaternion lies = kid.Root.rotation * s.BoxTurn;
            float big = 1f, down = 0f;
            if (comes) Wormhole.Given(g.Clock, Wormhole.Down(eye), ref arms, ref lies, out big, out down);
            if (worm) post.Box.Shine(Lit(g.Clock, down));
            root.SetPositionAndRotation(arms, lies);
            // Nobody has to clear it away.
            float gone = g.Now == Doing.Unboxing ? Q.Ease(Guest.UnboxTime - 0.4f, Guest.UnboxTime - 0.05f, g.Clock) : 0f;
            root.localScale = Vector3.one * Mathf.Max(0.001f, big - gone);
            post.Box.Open(s.Lid);
            post.Box.Pop(g.Now == Doing.Unboxing ? g.Clock - Guest.OpenedAt : -1f);
        }
    }
}
