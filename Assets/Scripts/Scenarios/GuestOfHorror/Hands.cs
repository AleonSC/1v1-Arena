using Manor.Sim;
using UnityEngine;

namespace Manor
{
    /// <summary>What the hands at this machine want: of a guest who walks about, or of a house with a pointer and its cards. Presses wait until the next step of the game takes them.</summary>
    public sealed class Hands
    {
        readonly int who;
        readonly ManorHud hud;
        /// <summary>W goes where they look, and A and D turn them. Otherwise it goes by the picture.</summary>
        public static bool Steers = true;

        Stick hold;
        bool used, fired, drank, about;
        // By the picture, a cut doesn't change where you go as long as you keep going
        bool going;
        Vector2 basis, went;
        Room wentIn;

        /// <summary>On the HUD. Under it: a card, a room on the plan, or -1.</summary>
        public Vector2 Cursor { get; private set; } = new Vector2(427f, 250f);
        public int OverCard { get; private set; } = -1;
        public int OverRoom { get; private set; } = -1;
        /// <summary>The card that is about to be placed, or -1. Ready: it can go there.</summary>
        public int Picked { get; private set; } = -1;
        public bool Ready { get; private set; }
        public Ghost Ghost { get; private set; }
        /// <summary>A stick moves the pointer, so the mouse's own isn't where it is.</summary>
        public bool Pushed { get; private set; }
        /// <summary>What is written for the house, and if that is why something can't be done.</summary>
        public string Tip { get; private set; }
        public bool Bad { get; private set; }
        /// <summary>To be heard: 1 something was picked, 2 that can't be done.</summary>
        public int Heard;

        Vector2 mouse, place;
        bool pressed;
        float since = 9f, angry;
        string why;

        public Hands(int who, ManorHud hud) { this.who = who; this.hud = hud; }

        /// <summary>A visit begins: the house looks into the hall again. Its last order stays what it was.</summary>
        public void Reset(Match g)
        {
            hold = new Stick { Order = g.Held[who].Order, Card = g.Held[who].Card, At = g.Held[who].At };
            used = fired = drank = about = going = false; Picked = -1; Ghost = default; Tip = why = null; Bad = Ready = false; OverCard = OverRoom = -1;
        }

        /// <summary>Once every picture.</summary>
        public void Read(Match g, float dt)
        {
            var f = Controls.LocalManor(g.IsGuest == who);
            since += dt; angry -= dt;
            if (f.Toggle && g.IsGuest == who) { Steers = !Steers; going = false; hud.Say(Steers ? "Tank controls: left and right turn you." : "Direct controls: you go where you push."); }
            if (g.IsGuest == who) Guest(g, f); else House(g, f, dt);
        }

        void Guest(Match g, in ManorInput f)
        {
            if (f.Map) hud.Map = !hud.Map;
            hold.Run = f.Run; hold.Aim = f.Aim;
            used |= f.Use || f.Go && !f.Aim; fired |= f.Aim && (f.Fire || f.Go); drank |= f.Drink; about |= f.About;
            hold.Steer = Steers || f.Aim;
            if (hold.Steer) { going = false; hold.Move = f.Move; return; }
            if (f.Move.magnitude < 0.25f) { going = false; hold.Move = Vector2.zero; return; }
            if (!going || wentIn != g.Guest.Room || (f.Move - went).magnitude > 0.5f)
            {
                going = true; wentIn = g.Guest.Room; went = f.Move;
                basis = Sim.House.Shots[(int)g.Guest.Room][g.Guest.Cam].Floor(Vector2.up);
            }
            hold.Move = basis * f.Move.y + new Vector2(-basis.y, basis.x) * f.Move.x;
        }

        void No(string what) { why = what + "."; angry = 1.6f; Heard = 2; }

        void Look(int room, int cam) { int n = Sim.House.Shots[room].Length; hold.Room = room; hold.Cam = (cam + n) % n; }

        void Pick(Match g, int card)
        {
            angry = 0f;
            if (Rules.Deck[card].Aim != Aim.Now) { Picked = Picked == card ? -1 : card; Heard = 1; return; }
            string no = g.Why((Card)card, null);
            if (no != null) No(no); else Give(g, card, Vector2.zero);
        }

        /// <summary>An order is the next of four, so the one before has to be through first.</summary>
        void Give(Match g, int card, Vector2 at)
        {
            if (since < 0.12f || hold.Room != (int)g.Host.Room) return;
            since = 0f;
            hold.Play((Card)card, g.Host.Room, at);
            Picked = -1;
        }

        void House(Match g, in ManorInput f, float dt)
        {
            if (f.HasMouse && (f.Mouse - mouse).sqrMagnitude > 0f) { mouse = f.Mouse; Pushed = false; Cursor = new Vector2((mouse.x * UI.H + UI.W * 0.5f - place.x) / size, ((0.5f - mouse.y) * UI.H - place.y) / size); }
            if (f.Move.sqrMagnitude > 0.02f) { Pushed = true; Cursor += new Vector2(f.Move.x, -f.Move.y) * (f.Move.magnitude * 420f * dt); }
            Cursor = new Vector2(Mathf.Clamp(Cursor.x, 2f, ManorHud.Wide - 2f), Mathf.Clamp(Cursor.y, 2f, ManorHud.High - 2f));
            OverCard = OverRoom = -1; Ghost = default; Tip = null; Bad = Ready = false;
            if (g.Phase != Phase.Visit) { Picked = -1; return; }

            for (int i = 0; i < Rules.Deck.Length; i++) { var r = ManorHud.CardAt(i); r.y -= 8f; r.height += 8f; if (r.Contains(Cursor)) OverCard = i; }
            for (int i = 0; i < Sim.House.Rooms; i++) if (ManorHud.RoomAt(i).Contains(Cursor)) OverRoom = i;
            var room = (Room)Mathf.Min(hold.Room, Sim.House.Rooms - 1);
            int cam = Mathf.Min(hold.Cam, Sim.House.Shots[(int)room].Length - 1);
            bool click = f.Fire && !pressed;
            pressed = f.Fire;

            if (f.Card >= 0) Pick(g, f.Card);
            if (f.Step != 0) { int n = Rules.Deck.Length; Picked = Picked < 0 ? (f.Step > 0 ? 0 : n - 1) : (Picked + f.Step + n) % n; angry = 0f; Heard = 1; }
            if (f.Cancel) Picked = -1;
            if (f.Turn != 0) Look((int)room, cam + f.Turn);
            if (f.Go) { if (g.Host.Bell != room) Look((int)g.Host.Bell, 0); }

            var at = Sim.House.Shots[(int)room][cam].Point(room, new Vector2(Cursor.x / ManorHud.Wide * 2f - 1f, 1f - Cursor.y / ManorHud.High * 2f));
            if (OverCard >= 0) { var c = Rules.Deck[OverCard]; Tip = $"{c.Name}: {c.Says}"; if (click) Pick(g, OverCard); }
            else if (OverRoom >= 0) { Tip = "To the " + ManorHud.Lower(Sim.House.Chambers[OverRoom].Name); if (click) Look(OverRoom, OverRoom == (int)room ? cam + 1 : 0); }
            else if (Picked >= 0)
            {
                bool now = Rules.Deck[Picked].Aim == Aim.Now;
                string no = g.Host.Room != room ? "On the way" : g.Why((Card)Picked, at);
                Ready = no == null;
                if (now) Tip = $"{Rules.Deck[Picked].Name}: {Rules.Deck[Picked].Says}"; else Ghost = new Ghost { On = true, Ok = Ready, Card = (Card)Picked, At = at };
                if (!Ready) { Tip = no; Bad = true; }
                if (click) { if (no != null) No(no); else Give(g, Picked, at); }
            }
            else
            {
                var d = g.DoorNear(room, at);
                if (d != null) { int to = (int)d.Other(room); Tip = "To the " + ManorHud.Lower(Sim.House.Chambers[to].Name); if (click) Look(to, 0); }
            }
            if (angry > 0f && why != null) { Tip = why; Bad = true; }
        }

        float size = 1f;
        /// <summary>Where the picture is that it points at, 0 to 1 from the top left.</summary>
        public void Over(Rect r) { place = new Vector2(r.x * UI.W, r.y * UI.H); size = r.height * UI.H / ManorHud.High; }

        /// <summary>For one step of the game.</summary>
        public Stick Take()
        {
            var s = hold;
            s.Use = used; s.Fire = fired; s.Drink = drank; s.About = about;
            used = fired = drank = about = false;
            return Stick.Unpack(s.Pack());
        }
    }
}
