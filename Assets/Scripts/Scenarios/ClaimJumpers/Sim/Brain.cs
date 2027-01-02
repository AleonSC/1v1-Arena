using UnityEngine;

namespace Claim.Sim
{
    /// <summary>
    /// The computer's miner. It only turns its head and pushes the buttons a person has, is a moment late and aims a little wide. What it
    /// wants is one job at a time: dig, fetch, bring home, cut the rival's line, burn open their silo, or chase them off its own.
    /// </summary>
    public sealed class Brain
    {
        public enum Job { Dig, Fetch, Home, Raid, Burgle, Guard, Trap }

        readonly System.Random luck;
        readonly float turn, wobble, patience, malice, greed, slow, mines, eyes;
        float yaw, pitch, think, spite, chargeIn, stuck, dodge, bored;
        Vector3 off, offTo, lastAt;
        float offIn;
        int vein = -1, piece = -1, gift = -1;
        int seen, spotted; // of every charge, as bits: whether it has looked at the ore that is on, and whether it saw it
        bool started;

        public Job Now { get; private set; }

        /// <summary>skill: 0 = easy, 1 = hard.</summary>
        public Brain(float skill, int seed)
        {
            luck = new System.Random(seed);
            float By(float easy, float hard) => easy + (hard - easy) * skill;
            turn = By(95f, 260f);       // degrees a second it turns its head
            wobble = By(3.4f, 0.7f);    // degrees it aims wide by
            patience = By(0.9f, 0.25f); // seconds between two thoughts
            malice = By(0.2f, 0.75f);   // how gladly it goes for the rival
            greed = By(0.55f, 1f);      // how full it wants its line
            slow = By(0.62f, 1f);       // how hard it pushes its jets
            mines = By(0.12f, 0.5f);    // how often it leaves a charge behind
            eyes = By(0.35f, 0.85f);    // how often it sees one that is stuck to a piece of ore
            chargeIn = 8f;
        }

        float Any(float from, float to) => from + (to - from) * (float)luck.NextDouble();
        bool Yes(float p) => luck.NextDouble() < p;

        public Stick Think(Dig d, int i)
        {
            const float dt = Rules.Frame;
            var me = d.M[i];
            var o = d.M[1 - i];
            if (!started) { started = true; yaw = me.Yaw; pitch = me.Pitch; lastAt = me.Pos; think = Any(0.2f, 0.8f); }
            var s = new Stick { Yaw = yaw, Pitch = pitch };
            if (d.Over || !me.Awake) { think = 0.3f; return s; }

            think -= dt; spite -= dt; chargeIn -= dt; dodge -= dt; bored += dt;
            if (think <= 0f) { think = patience * Any(0.6f, 1.4f); Choose(d, i); }
            if ((offIn -= dt) <= 0f) { offIn = Any(0.25f, 0.7f); offTo = new Vector3(Any(-1f, 1f), Any(-1f, 1f), 0f) * wobble; }
            off += (offTo - off) * Mathf.Min(1f, 4f * dt);

            // Where to be, how near, and what to look at once it is there
            Vector3 goal = me.Pos, look = me.Pos + me.Fwd * 20f;
            float near = 2f;
            bool work = false; // it wants to look at `look` instead of where it goes
            switch (Now)
            {
                case Job.Dig:
                    if (vein < 0 || d.Left[vein] <= 0f)
                    {
                        // A parting gift, for whoever comes when it has grown back
                        if (vein >= 0 && me.Charges > 0 && chargeIn <= 0f && me.Target == Aim.Rock && (me.Spot - me.Pos).magnitude < 25f) { if (Yes(mines)) s.Throw = true; chargeIn = Any(8f, 20f); }
                        think = 0f; break;
                    }
                    var at = d.Field.Spot(vein, d.Time);
                    var outward = d.Field.OutOf(vein, d.Time);
                    goal = at + outward * 11f; look = at; near = 5f;
                    work = (me.Pos - at).magnitude < Rules.Reach * 0.72f && Vector3.Dot(me.Pos - at, outward) > 3f && d.Field.Clear(me.Pos, at + outward * 1.4f, d.Time);
                    if (work) { s.Cut = me.Target == Aim.Vein; if ((me.Pos - at).magnitude < 14f) near = 40f; }
                    break;
                case Job.Fetch:
                    if (piece < 0 || !d.Pieces[piece].There || d.Pieces[piece].On >= 0 || d.Pieces[piece].Into >= 0) { think = 0f; break; }
                    goal = look = d.Pieces[piece].Pos;
                    near = 0.5f;
                    work = (goal - me.Pos).magnitude < Rules.PullReach * 0.8f;
                    s.Pull = work && Vector3.Angle(me.Fwd, look - d.Eye(me)) < Rules.PullAngle * 0.8f;
                    break;
                case Job.Home:
                    goal = look = d.Ships[i].Intake + d.Ships[i].Ahead * 4f;
                    near = 2.5f;
                    if (d.Ships[i].Jam > 0f) near = 9f;
                    break;
                case Job.Raid:
                    look = o.Count > 0 ? (Dig.Belt(o) + d.Pieces[o.Line[0]].Pos) * 0.5f : o.Pos;
                    look += (o.Vel - me.Vel) * (0.05f * (1f - malice));
                    goal = o.Pos; near = 13f;
                    work = (o.Pos - me.Pos).magnitude < Rules.Reach * 0.95f && d.Field.Clear(me.Pos, o.Pos, d.Time);
                    if (work)
                    {
                        s.Cut = me.Target == Aim.Line || me.Target == Aim.Rival || me.Target == Aim.Loose && o.Count > 0 || Vector3.Angle(me.Fwd, look - d.Eye(me)) < 5f;
                        if (chargeIn <= 0f && me.Charges > 0 && (o.Pos - me.Pos).magnitude < 20f && Vector3.Angle(me.Fwd, look - d.Eye(me)) < 4f) { s.Throw = true; chargeIn = Any(5f, 12f) / (0.4f + malice); }
                    }
                    break;
                case Job.Burgle:
                    var theirs = d.Ships[1 - i];
                    look = theirs.HatchAt; goal = theirs.HatchAt - theirs.Ahead * 13f; near = 5f;
                    work = (me.Pos - look).magnitude < Rules.Reach * 0.85f && Vector3.Dot(me.Pos - look, -theirs.Ahead) > 2f;
                    s.Cut = work && me.Target == Aim.Hatch;
                    if (theirs.HatchIn > 0f || theirs.Score < 3) think = 0f;
                    break;
                case Job.Trap:
                    // A charge, onto something it leaves behind
                    if (gift < 0 || !d.Pieces[gift].There || d.Pieces[gift].On >= 0 || d.Pieces[gift].Into >= 0 || me.Charges == 0 || bored > 4f) { gift = -1; think = 0f; break; }
                    goal = look = d.Pieces[gift].Pos; near = 16f;
                    work = (goal - me.Pos).magnitude < 34f && d.Field.Clear(me.Pos, goal, d.Time);
                    if (work && me.Target == Aim.Loose && me.Which == gift) { s.Throw = true; chargeIn = Any(8f, 16f) / (0.4f + malice); gift = -1; think = 0f; }
                    break;
                case Job.Guard:
                    look = goal = o.Pos; near = 10f;
                    work = (o.Pos - me.Pos).magnitude < Rules.Reach && d.Field.Clear(me.Pos, o.Pos, d.Time);
                    s.Cut = work && (me.Target == Aim.Rival || me.Target == Aim.Line);
                    break;
            }

            // A charge on something of its own line, or a booby trap in front of it: off with it
            for (int k = 0; k < Dig.MaxCharges; k++)
            {
                var c = d.Charges[k];
                if (c.State == Stuck.Piece && c.Who != i && d.Pieces[c.On].On == i && Sees(k)) { s.Drop = me.Before == 0 || (me.Before & 16) == 0; break; }
                if (c.State != Stuck.Rock || c.Who == i || malice < 0.3f) continue;
                var spot = d.Spot(k);
                float far = (spot - me.Pos).magnitude;
                if (far > Rules.ChargeNear + 9f || far < 1f) continue;
                look = spot; work = true; s.Cut = me.Target == Aim.Charge && far > Rules.Blast * 0.9f;
                goal = me.Pos + (me.Pos - spot); near = 0f;
                break;
            }

            // Flying: round the rocks that are in the way
            var to = goal - me.Pos;
            float left = to.magnitude;
            var way = Around(d, me, Dig.Unit(to, me.Fwd), left);
            // Somebody shoots at it: it doesn't keep still
            if (me.Peace > 0f && malice > 0.25f && dodge <= 0f) dodge = Any(0.3f, 0.7f);
            stuck = left > near + 1f && (me.Pos - lastAt).magnitude < 0.02f ? stuck + dt : Mathf.Max(0f, stuck - dt);
            lastAt = me.Pos;
            if (stuck > 1.2f) { way = Dig.Unit(way + new Vector3(Any(-1f, 1f), Any(-1f, 1f), Any(-1f, 1f)) * 2f, Vector3.up); if (stuck > 2f) { stuck = 0f; think = 0f; } }

            Vector3 eye = d.Eye(me), face = work ? look - eye : way * 30f + me.Pos - eye;
            Turn(face, dt, work ? 1f : 0.25f);
            s.Yaw = yaw; s.Pitch = pitch;

            var view = Miner.Look(yaw, pitch);
            Vector3 right = view * Vector3.right, fwd = view * Vector3.forward;
            // Brakes in time: it knows how far it will drift
            var want = left > near ? way * Mathf.Min(1f, (left - near) / 5f) : Vector3.zero;
            if (left < near + 6f) want -= me.Vel * (left > near ? 0.03f : 0.09f);
            if (dodge > 0f) want += right * (Mathf.Sin(d.Time * 5f) > 0f ? 1f : -1f);
            s.Move = Vector2.ClampMagnitude(new Vector2(Vector3.Dot(want, right), Vector3.Dot(want, fwd)), 1f) * slow;
            bool hurry = Now == Job.Raid || Now == Job.Guard || Now == Job.Burgle || Now == Job.Home || Now == Job.Fetch;
            s.Boost = left > 26f && Vector3.Dot(fwd, way) > 0.8f && (hurry || left > 45f) && me.Fuel > (me.Boosting ? 5f : 55f);
            return s;
        }

        /// <summary>Whether it has noticed a charge on a piece of ore. It gets one look at each.</summary>
        bool Sees(int charge)
        {
            int bit = 1 << charge;
            if ((seen & bit) == 0) { seen |= bit; if (Yes(eyes)) spotted |= bit; else spotted &= ~bit; }
            return (spotted & bit) != 0;
        }

        void Turn(Vector3 to, float dt, float shaky)
        {
            if (to.sqrMagnitude < 0.01f) return;
            float y = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + off.x * shaky, p = Mathf.Atan2(to.y, Mathf.Sqrt(to.x * to.x + to.z * to.z)) * Mathf.Rad2Deg + off.y * shaky;
            // Quicker the further it has to go, like a hand on a mouse
            float dy = Mathf.DeltaAngle(yaw, y), dp = Mathf.Clamp(p, -80f, 80f) - pitch, far = Mathf.Sqrt(dy * dy + dp * dp);
            if (far < 0.001f) return;
            float step = Mathf.Min(far, Mathf.Min(turn, far * 9f + 6f) * dt);
            yaw += dy / far * step; pitch += dp / far * step;
        }

        static Vector3 Around(Dig d, Miner me, Vector3 way, float left)
        {
            float ahead = Mathf.Min(left, 38f), first = 1e9f;
            var turned = way;
            void Round(Vector3 middle, float size)
            {
                var to = middle - me.Pos;
                float along = Vector3.Dot(to, way);
                if (along < -size * 0.3f || along - size > ahead) return;
                var side = way * along - to; // from its middle to where the way goes by
                float off = side.magnitude;
                if (off > size || along > first) return;
                first = along;
                side = off > 0.5f ? side / off : Dig.Unit(Vector3.Cross(way, Vector3.up), Vector3.right);
                float close = Mathf.Clamp01(1.4f - (to.magnitude - size) / 22f);
                turned = Dig.Unit(way + side * (1.5f * close * (1.25f - off / size * 0.6f)), way);
            }
            foreach (var r in d.Field.Rocks) if (left > (r.Pos - me.Pos).magnitude - r.Size * 1.6f) Round(r.Pos, r.Size * 1.22f + 3.2f);
            foreach (var s in d.Ships)
                if (left > (s.Pos - me.Pos).magnitude) Round((s.Stern + s.Bow) * 0.5f, 11.5f);
            return turned;
        }

        // ---------------------------------------------------------------- what to do next

        void Choose(Dig d, int i)
        {
            var me = d.M[i];
            var o = d.M[1 - i];
            var home = d.Ships[i];
            var theirs = d.Ships[1 - i];
            int haul = d.Haul(i), prey = d.Haul(1 - i);
            var was = Now;
            float gap = (o.Pos - me.Pos).magnitude, left = Rules.Seconds - d.Time;

            for (int c = 0; c < Dig.MaxCharges; c++) if (d.Charges[c].State != Stuck.Piece) seen &= ~(1 << c);

            // Its own silo first
            if (home.Alarm > 0f && Yes(0.35f + malice)) { Now = Job.Guard; return; }

            float full = Mathf.Lerp(3.5f, 8f, greed);
            // What it can't take along, or has just cut off the rival's line, gets a charge
            if (was == Job.Trap && gift >= 0) return;
            if (me.Charges > 0 && chargeIn <= 0f && !d.Over && haul >= 2)
            {
                for (int k = 0; k < Dig.MaxPieces; k++)
                {
                    var p = d.Pieces[k];
                    if (!p.There || p.On >= 0 || p.Into >= 0 || p.Home > 0f || (p.Pos - me.Pos).magnitude > 32f || me.Count < Rules.Most - 1 && p.Worth > 1) continue;
                    if (gift < 0 || (p.Pos - me.Pos).sqrMagnitude < (d.Pieces[gift].Pos - me.Pos).sqrMagnitude) gift = k;
                }
                if (gift >= 0 && Yes(mines)) { Now = Job.Trap; bored = 0f; return; }
                if (gift >= 0) chargeIn = 3f;
                gift = -1;
            }

            bool enough = me.Count >= Rules.Most || haul >= full || haul > 0 && (home.Score + haul >= Rules.Goal || left < 14f || (home.Intake - me.Pos).magnitude < 16f);
            if (enough && home.Jam <= 3f) { Now = Job.Home; return; }

            // Somebody comes by with a full line, and nobody is looking
            bool safe = o.Safe > 0f || !o.Awake;
            if (prey >= 3 && !safe && gap < 24f + 40f * malice && haul < 5 && spite <= 0f)
            {
                if (was == Job.Raid || Yes(malice)) { if (was != Job.Raid) bored = 0f; Now = Job.Raid; if (bored > 6f) spite = Any(6f, 14f); return; }
                spite = Any(1.5f, 4f);
            }
            // Behind, or just mean: their silo
            if (theirs.HatchIn <= 0f && theirs.Score >= 6 && haul == 0 && (was == Job.Burgle && bored < 14f || Yes(malice * (theirs.Score > home.Score ? 0.16f : 0.05f)))) { if (was != Job.Burgle) bored = 0f; Now = Job.Burgle; return; }

            // What lies about
            if (me.Count < Rules.Most)
            {
                float best = 0f;
                int which = -1;
                for (int k = 0; k < Dig.MaxPieces; k++)
                {
                    var p = d.Pieces[k];
                    if (!p.There || p.On >= 0 || p.Into >= 0 || p.Home > 0f && p.By == i) continue;
                    float far = (p.Pos - me.Pos).magnitude, good = p.Worth / (6f + far * 0.9f);
                    if (p.Kind == Ore.Nugget) good *= 2f;
                    // Not one with somebody else's lamp blinking on it, if it notices
                    for (int c = 0; c < Dig.MaxCharges; c++) if (d.Charges[c].State == Stuck.Piece && d.Charges[c].On == k && (d.Charges[c].Who == i || Sees(c))) good = 0f;
                    if (good > best && far < 95f) { best = good; which = k; }
                }
                if (which >= 0 && best > 0.05f) { piece = which; Now = Job.Fetch; return; }
            }
            if (haul > 0 && home.Jam <= 0f && left < 30f && haul >= 4) { Now = Job.Home; return; }

            // Dig
            if (was != Job.Dig || vein < 0 || d.Left[vein] <= 0f || Yes(0.06f))
            {
                float best = -1f;
                for (int k = 0; k < d.Left.Length; k++)
                {
                    if (d.Left[k] <= 0f) continue;
                    int kind = (int)d.Field.Veins[k].Kind;
                    var at = d.Field.Spot(k, d.Time) + d.Field.OutOf(k, d.Time) * 9f;
                    float pieces = Mathf.Min(Mathf.Floor(d.Left[k]), Rules.Most - me.Count), dig = pieces * (Rules.Hard[kind] + 0.5f);
                    float trip = ((at - me.Pos).magnitude + 0.35f * (at - home.Intake).magnitude) / 15f;
                    // Crystals take a steady hand
                    float worth = pieces * Rules.Worth[kind] * (kind == 2 ? 0.6f + 0.5f * malice : 1f), good = worth / (1.2f + trip + dig) * Any(0.85f, 1.15f);
                    if (good > best) { best = good; vein = k; }
                }
            }
            Now = Job.Dig;
        }
    }
}
