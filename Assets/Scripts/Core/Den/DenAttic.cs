using System.Collections.Generic;
using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// The attic over the garage (Art/Den/attic.py), the hatch with the stairs on it (Ladder.cs), and the trophies that stand up there (Trophies.cs, Art/Den/trophies.py), which fly from
    /// one place to another when they're moved. What isn't won yet is under a sheet, and that comes off when it is.
    /// Like the garage it's really there, over that. Den.cginc sees to it that from either side nothing of the other shows but through the hatch (DenDoor.cginc).
    /// </summary>
    public sealed class DenAttic
    {
        /// <summary>The hatch, for the outlines: its lid with the first part of the stairs, the other two, and its cord.</summary>
        public readonly Transform Lid, Cord;
        /// <summary>What you see through its round window, for DenStreet.</summary>
        public readonly Renderer Sky;
        readonly Transform knee, foot, shelf;
        readonly DenModel hatch;
        readonly List<Renderer> all = new List<Renderer>(), front = new List<Renderer>(), lid = new List<Renderer>(), stairs = new List<Renderer>(), seam = new List<Renderer>();
        readonly Vector3 cordAt; // its upper end, from the lid's hinge, while that is open
        float swung, sways, tug, glows; // tug: how long somebody is still pulling at the cord
        bool wanted;

        /// <summary>One of them, wherever it is by now.</summary>
        sealed class Piece
        {
            public Transform At, Body, Sheet;
            public int Place = -1;
            public bool Shows;
            public float Off = 9f, Flown = 1f; // how long its sheet has been on its way, and how far it is itself, 0 to 1
            public Vector3 From; public float Turn, Size;
        }
        readonly Piece[] pieces = new Piece[Den.Sim.Trophies.Count];
        DenKid gold;
        Outfit wears;
        bool dressed, ours, settled;
        Trophies of;

        /// <summary>The place whose trophy our own guest is carrying about, or -1.</summary>
        public int Carried = -1;
        /// <summary>The trophy whose sheet has just come off, or -1.</summary>
        public int Fresh { get; private set; } = -1;
        /// <summary>The hatch isn't shut.</summary>
        public bool Ajar { get; private set; }

        const float Pulls = 0.75f, Flies = 0.55f; // how long a sheet and a trophy take, in seconds

        public DenAttic(Transform root)
        {
            foreach (var (part, _, r) in DenLook.Add("Attic", root, false, DenLook.Aloft).All) { (part == "Front" ? front : all).Add(r); if (part == "SkyAttic") Sky = r; }
            hatch = DenLook.Add("Hatch", root);
            foreach (var (part, _, r) in hatch.All) (part == "HatchB" || part == "HatchC" ? stairs : part == "Seam" ? seam : lid).Add(r);
            // They're made the way they are when it's open. These are the hinges then.
            Vector3 hinge = Along(0f, 0f);
            Lid = hatch.Joint("HatchA", hinge);
            knee = hatch.Joint("HatchB", Along(Ladder.Long, 0.115f), Lid);
            foot = hatch.Joint("HatchC", Along(Ladder.Long + Ladder.Fold, 0.015f), knee);
            hatch.Joint("Seam", hinge, Lid);
            Vector3 end = Along(Floor.LoftRight - Floor.LoftLeft - 0.042f, -0.012f) + Vector3.back * 0.30f;
            Cord = hatch.Joint("Cord", end);
            cordAt = end - hinge;

            shelf = new GameObject("Trophies").transform;
            shelf.SetParent(root, false);
            var made = DenLook.Add("Trophies", shelf);
            for (int i = 0; i < pieces.Length; i++)
            {
                var at = new GameObject(Den.Sim.Trophies.Names[i]).transform;
                at.SetParent(shelf, false);
                pieces[i] = new Piece { At = at, Body = made.Joint("T" + i, Vector3.zero, at), Sheet = made.Joint("Sheet" + i, Vector3.zero, at) };
            }
        }

        /// <summary>A point of the open stairs: u is how far down them from the hinge, v how far out towards whoever climbs them.</summary>
        static Vector3 Along(float u, float v)
        {
            float a = Ladder.Lean * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return new Vector3(Floor.LoftLeft + u * c + v * s, Floor.GarageTall - u * s + v * c, Floor.LoftZ);
        }

        /// <summary>What stands up there, or null as long as nobody knows. mine: it's our own house. owner: how whoever it belongs to is dressed, for the one in gold.</summary>
        public void Hold(Trophies those, bool mine, in Outfit owner)
        {
            if (those == null || mine != ours) settled = false; // in another house it was like that before we came
            of = those; ours = mine;
            if (dressed && wears.Same(owner)) return;
            wears = owner;
            dressed = false;
        }

        /// <summary>What to draw a line round at one of the places.</summary>
        public Transform At(int place)
        {
            if (of == null) return null;
            var p = pieces[of.Place[place]];
            return p.Shows ? p.Body : p.Sheet;
        }

        /// <summary>A number for what At gives: another one as soon as that's something else.</summary>
        public int Kind(int place) => of == null ? 0 : of.Place[place] * 2 + (pieces[of.Place[place]].Shows ? 1 : 0);

        // ------------------------------------------------------------------ every frame

        /// <summary>After everybody has been posed. me: our own guest, who may be carrying one of them.</summary>
        public void Step(Party party, DenKid me, float dt)
        {
            Swing(party.Ladder, dt);
            Fresh = -1;
            if (of == null) { shelf.gameObject.SetActive(false); return; }
            for (int i = 0; i < pieces.Length; i++) Stand(i, me, dt);
            settled = true;
            if (dressed || !pieces[Den.Sim.Trophies.Statue].Shows) return;
            dressed = true;
            if (gold == null) gold = new DenKid(pieces[Den.Sim.Trophies.Statue].Body, "In gold");
            gold.Gild(wears, Vector3.up * 0.10f);
        }

        /// <summary>The lid, the stairs on it, and the cord, which hangs from its end whatever that does.</summary>
        void Swing(Ladder ladder, float dt)
        {
            float t = Time.unscaledTime;
            bool waits = !Ajar && ladder.Down <= 0f && of != null && of.Waiting >= 0, knocks = waits && Mathf.Repeat(t, 3.2f) < 0.5f; // something new is up there, and wants to be seen
            if (ladder.Open != wanted) { wanted = ladder.Open; tug = 0.5f; sways += 0.22f; }
            tug = Mathf.Max(0f, tug - dt);

            Ajar = ladder.Down > 0f;
            Lid.localRotation = Quaternion.Euler(0f, 0f, Ladder.Lean - ladder.Swing - (knocks ? 0.8f * Mathf.Abs(Mathf.Sin(t * 28f)) : 0f));
            knee.localRotation = Quaternion.Euler(0f, 0f, ladder.Knee);
            foot.localRotation = Quaternion.Euler(0f, 0f, -ladder.Foot);
            sways = Mathf.Min(0.35f, sways * Mathf.Exp(-dt * 1.1f) + (Mathf.Abs(ladder.Down - swung) * 0.9f + (knocks ? 0.6f * dt : 0f)));
            swung = ladder.Down;
            Cord.localPosition = Lid.localPosition + Lid.localRotation * cordAt + Vector3.down * (0.10f * Mathf.Sin(tug / 0.5f * Mathf.PI));
            Cord.localRotation = Quaternion.Euler(Mathf.Sin(t * 4.1f) * sways * 40f, 0f, Mathf.Sin(t * 4.9f + 1f) * (sways * 40f + 0.25f));

            glows = Mathf.MoveTowards(glows, waits ? 1f : 0f, dt * 3f);
            if (glows > 0f) hatch.Glow("Seam", glows * (1.9f + 1.0f * Mathf.Sin(t * 3.2f)));
        }

        static void Place(int trophy, int place, out Vector3 at, out float turn, out float size)
        {
            at = Floor.StandAt(place); turn = Floor.StandTurn(place); size = Den.Sim.Trophies.Scale(trophy, place);
        }

        void Stand(int i, DenKid me, float dt)
        {
            var p = pieces[i];
            int place = of.At(i);
            bool shows = of.Shows(i);
            if (!settled) { p.Flown = 1f; p.Off = 9f; }
            else
            {
                if (place != p.Place) { p.From = p.At.localPosition; p.Turn = p.At.localEulerAngles.y; p.Size = p.At.localScale.x; p.Flown = 0f; }
                if (shows && !p.Shows) { p.Off = 0f; Fresh = i; }
            }
            p.Place = place; p.Shows = shows;

            Place(i, place, out var at, out float turn, out float size);
            if (Carried == place && me != null)
            {
                // Out in front of whoever has picked it up. From there it flies on to where it's put.
                Vector3 ahead = me.Root.localRotation * Vector3.forward;
                float k = 1f - Mathf.Exp(-dt * 14f);
                size = i == Den.Sim.Trophies.Statue ? 0.30f : 1.12f;
                at = me.Root.localPosition + ahead * 0.44f + Vector3.up * (0.66f + 0.015f * Mathf.Sin(Time.unscaledTime * 3f));
                p.At.localPosition = Vector3.Lerp(p.At.localPosition, at, k);
                p.At.localRotation = Quaternion.Slerp(p.At.localRotation, me.Root.localRotation * Quaternion.Euler(0f, 180f, 0f), k);
                p.At.localScale = Vector3.one * Mathf.Lerp(p.At.localScale.x, size, k);
                p.From = p.At.localPosition; p.Turn = p.At.localEulerAngles.y; p.Size = p.At.localScale.x; p.Flown = 0f;
            }
            else
            {
                p.Flown = Mathf.Min(1f, p.Flown + dt / Flies);
                float k = Q.Ease(p.Flown);
                p.At.localPosition = Vector3.Lerp(p.From, at, k) + Vector3.up * (p.Flown < 1f ? 0.30f * Mathf.Sin(k * Mathf.PI) : 0f);
                p.At.localRotation = Quaternion.Euler(0f, Mathf.LerpAngle(p.Turn, turn, k), 0f);
                p.At.localScale = Vector3.one * Mathf.Lerp(p.Size, size, k);
            }

            // The sheet is pulled off upwards, and is gone before it gets anywhere.
            p.Off += dt;
            float off = Mathf.Clamp01(p.Off / Pulls), e = Q.Ease(off);
            bool on = !shows || off < 1f;
            if (p.Body.gameObject.activeSelf != shows) p.Body.gameObject.SetActive(shows);
            if (p.Sheet.gameObject.activeSelf != on) p.Sheet.gameObject.SetActive(on);
            if (!on) return;
            if (!shows) e = off = 0f;
            float gone = 1f - Q.Ease(0.45f, 1f, off) * 0.96f;
            p.Sheet.localPosition = new Vector3(0.10f, 0.72f, -0.25f) * e;
            p.Sheet.localRotation = Quaternion.Euler(-50f * e, 40f * e, 20f * e);
            p.Sheet.localScale = new Vector3(1f - 0.35f * e, 1f - 0.55f * e, 1f - 0.35f * e) * gone;
        }

        // ------------------------------------------------------------------ who sees it

        /// <summary>This camera is up there, or looks in from outside, where the near gable is missing. looks: that's what its picture is of.</summary>
        public static bool Up(Camera c, bool looks) => looks || Floor.Upstairs(c.transform.position);

        /// <summary>Before it looks. below: it would see through the open hatch, from the garage or from the kitchen through its door. garage: that is drawn.</summary>
        public void For(Camera c, bool up, bool below, bool garage)
        {
            DenLook.Attic(up);
            bool seen = up || below && garage && Ajar;
            Show(all, seen);
            Show(front, seen && !(up && c.transform.position.z < Floor.GarageNear));
            Show(lid, up || garage);
            Show(stairs, up || garage && Ajar); // folded up they're over the ceiling
            Show(seam, !up && garage && !Ajar && glows > 0f);
            if (of != null && shelf.gameObject.activeSelf != seen) shelf.gameObject.SetActive(seen);
        }

        static void Show(List<Renderer> those, bool on) { foreach (var r in those) if (r.enabled != on) r.enabled = on; }
    }
}
