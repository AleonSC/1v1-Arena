using Den.Sim;
using UnityEngine;

namespace Den
{
    /// <summary>
    /// The Wobbly Tower on the table (Art/Den/games.py): its blocks lean the way the rules say (Tower.Shape.cs), one of them comes out and
    /// goes on top in somebody's hand, and in the end they all come down (Tumble.cs) and build themselves up again.
    /// </summary>
    public sealed class DenTower : DenBoard
    {
        const float Drop = 0.13f, Fly = 0.42f;
        const int InHand = -1;

        readonly DenModel games;
        readonly Transform[] blocks;
        readonly Renderer[] faces;
        readonly Color[] wood = new Color[Tower.Blocks], paint = new Color[Tower.Blocks];
        readonly int[] cell = new int[Tower.Blocks]; // where each of them is
        readonly int[] whose = new int[Tower.Cells]; // which one is in each cell, or -1
        readonly float[] clock = new float[Tower.Blocks];
        readonly Vector3[] from = new Vector3[Tower.Blocks];
        readonly Quaternion[] turned = new Quaternion[Tower.Blocks];
        readonly Tumble heap = new Tumble();
        readonly int[] order = new int[Tower.Blocks]; // of the blocks in the heap
        int fallen = -1, falling, grabbed = -1, creaked;
        float pulled;
        bool fresh = true, pouring;

        /// <summary>It has just begun to fall.</summary>
        public bool Crashed { get; private set; }
        /// <summary>How hard the hardest knock was since the last frame, once it's coming down: about 0 to 1.</summary>
        public float Loud { get; private set; }

        public DenTower(Transform room, DenModel games) : base(room, "Wobbly Tower")
        {
            this.games = games;
            blocks = Copies(Part(games, "Block"), Tower.Blocks);
            faces = new Renderer[blocks.Length];
            for (int i = 0; i < blocks.Length; i++)
            {
                faces[i] = blocks[i].GetComponentInChildren<Renderer>(true);
                // No two are cut from the same piece of wood.
                wood[i] = Color.Lerp(DenLook.Rgb(0xE9C48C), DenLook.Rgb(0xC9935A), Chance(i, 1)) * (0.93f + 0.12f * Chance(i, 2));
                wood[i].a = 1f;
                Paint(i, wood[i]);
                cell[i] = i;
            }
        }

        protected override void Forget() => fresh = true;

        void Paint(int i, Color c)
        {
            if (paint[i] == c) return;
            paint[i] = c;
            games.Paint(faces[i], c, c);
        }

        /// <summary>Which block is where. The one that has left its cell is the one that turns up in another.</summary>
        void Sort(Tower tower)
        {
            if (fresh) for (int i = 0; i < cell.Length; i++) cell[i] = InHand;
            for (int c = 0; c < whose.Length; c++) whose[c] = -1;
            for (int i = 0; i < cell.Length; i++)
            {
                if (cell[i] != InHand && tower.Has(cell[i]) && whose[cell[i]] < 0) { whose[cell[i]] = i; continue; }
                if (cell[i] != InHand) Leave(i);
                cell[i] = InHand;
            }
            int next = 0;
            for (int c = 0; c < whose.Length; c++)
            {
                if (whose[c] >= 0 || !tower.Has(c)) continue;
                while (next < cell.Length && cell[next] != InHand) next++;
                if (next == cell.Length) return;
                cell[next] = c; whose[c] = next;
                if (!fresh) Leave(next); else clock[next] = 9f;
            }
        }

        void Leave(int i) { from[i] = blocks[i].localPosition; turned[i] = blocks[i].localRotation; clock[i] = 0f; }

        void Set(int i, Vector3 at, Quaternion turn) { blocks[i].localPosition = at; blocks[i].localRotation = turn; }

        protected override void Move(Party party, GameTable table, TableHand[] hands, float t, float dt)
        {
            if (!(table.Board is Tower tower)) return;
            Crashed = false; Loud = 0f;
            if (table.Pouring) { Build(table.Clock); pouring = true; fresh = false; return; }
            pouring = false; // each of them stays where it has just been put
            Sort(tower);
            if (tower.Fell >= 0) Fall(tower, table, dt); else { fallen = -1; Stand(tower, party, table, t, dt); }
            fresh = false;
        }

        void Stand(Tower tower, Party party, GameTable table, float t, float dt)
        {
            bool on = table.On(party);
            int side = tower.Turn, held = on ? tower.Grabbed : -1;
            bool may = on && Helped(side) && table.Clock >= tower.Pause;
            int hover = may && !tower.Held ? Tower.Pointed(party.Guests[table.Who[side]].Hover) : -1;
            for (int i = 0; i < blocks.Length; i++)
            {
                Color c = wood[i];
                if (cell[i] == InHand)
                {
                    tower.Carried(out var at, out var turn);
                    Set(i, at, turn);
                }
                else
                {
                    Vector3 at; Quaternion turn;
                    if (cell[i] == held) tower.Slid(cell[i], side, tower.Pulled, out at, out turn); else tower.Where(cell[i], out at, out turn);
                    float was = clock[i];
                    clock[i] += dt;
                    float k = clock[i] / Drop;
                    if (k < 1f) { at = Vector3.Lerp(from[i], at, k * k); turn = Quaternion.Slerp(turned[i], turn, k * 2f); }
                    else if (was < Drop) Landed++;
                    Set(i, at, turn);
                    if (cell[i] == hover)
                    {
                        // What it's about to be done with.
                        Color can = !tower.Loose(hover) ? DenLook.Rgb(0x9A9AA8) : tower.Carries(hover) ? DenLook.Rgb(0xE8483C) : DenLook.Rgb(0xFFD34A);
                        c = Color.Lerp(c, can, tower.Tugged ? 0.75f : 0.55f + 0.2f * Mathf.Sin(t * 6f));
                    }
                }
                Paint(i, c);
            }
            // It creaks as it comes.
            if (held != grabbed || tower.Pulled < pulled) creaked = (int)(tower.Pulled * 7f);
            grabbed = held; pulled = tower.Pulled;
            if ((int)(pulled * 7f) > creaked) { creaked = (int)(pulled * 7f); Turned++; }
        }

        void Fall(Tower tower, GameTable table, float dt)
        {
            if (fallen != table.Number || fresh)
            {
                fallen = table.Number;
                Crashed = !fresh;
                int n = 0;
                for (int c = 0; c < whose.Length; c++) if (whose[c] >= 0) order[n++] = whose[c];
                heap.Begin(tower, tower.Fell, grabbed, tower.Turn, pulled);
                for (int i = 0; i < blocks.Length; i++) if (cell[i] == InHand) { heap.Put(blocks[i].localPosition, blocks[i].localRotation, Vector3.zero, Vector3.zero); order[n++] = i; } // they let go of it
                for (int k = 0; k < n; k++) if (!fresh && cell[order[k]] != InHand && clock[order[k]] <= 0f) heap.Lift(k, from[order[k]], turned[order[k]]); // it has just been put down
                falling = n;
                grabbed = -1; pulled = 0f;
                for (int i = 0; i < blocks.Length; i++) Paint(i, wood[i]);
            }
            heap.Step(table.Clock > heap.Clock + 0.4f ? 0.1f : dt); // whoever comes in late sees it in a hurry
            Landed += heap.Knocks;
            Loud = Mathf.Clamp01(heap.Loud / 1.6f);
            for (int n = 0; n < falling; n++) Set(order[n], heap.At(n), heap.Turn(n));
        }

        /// <summary>From wherever they lie, the lowest level first, and up they go.</summary>
        void Build(float now)
        {
            if (!pouring)
            {
                // Those on top of the heap go first: nothing is pulled out from under the others.
                for (int i = 0; i < blocks.Length; i++) { Leave(i); order[i] = i; Paint(i, wood[i]); }
                System.Array.Sort(order, (a, b) => from[b].y.CompareTo(from[a].y));
                for (int n = 0; n < order.Length; n++) cell[order[n]] = n;
            }
            for (int i = 0; i < blocks.Length; i++)
            {
                int c = cell[i];
                Tower.Home(c, out var at, out var turn);
                float start = (GameTable.Tidy - Fly - 0.1f) * (c / (float)Tower.Blocks), k = Mathf.Clamp01((now - start) / Fly);
                if (k <= 0f) continue;
                if (k >= 1f) { if (clock[i] < 1f) { clock[i] = 1f; if (c % 3 == 0) Landed++; } Set(i, at, turn); continue; }
                Vector3 p = Hop(from[i], at, k, 0.05f + 0.10f * Chance(i, 4));
                p.y = Mathf.Max(p.y, at.y + (1f - Q.Ease(0.75f, 1f, k)) * 0.05f * Q.Ease(0.2f, 0.5f, k)); // from above
                Set(i, p, Quaternion.Slerp(turned[i], turn, Q.Ease(k)));
            }
        }
    }
}
