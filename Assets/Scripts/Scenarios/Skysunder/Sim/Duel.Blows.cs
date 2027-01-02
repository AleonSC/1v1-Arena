using UnityEngine;

namespace Sunder.Sim
{
    /// <summary>Everything that hurts: fists, bolts, beams and the two finales. And going up a form.</summary>
    public sealed partial class Duel
    {
        // ---------------------------------------------------------------- being hurt

        /// <summary>Takes health off, less and less the longer it goes on, and fills both surges.</summary>
        void Hurt(int i, float damage, int by, bool counts = true)
        {
            var f = P[i];
            if (Over) return;
            damage *= Mathf.Max(0.35f, 1f - 0.055f * f.Chain);
            if (f.St == St.Gather) damage *= 1.2f;
            if (counts) f.Chain++;
            float before = f.Hp;
            f.Hp = Mathf.Max(0f, f.Hp - damage);
            Fill(i, (before - f.Hp) * Rules.SurgeTaken);
            Fill(by, (before - f.Hp) * Rules.SurgeDealt);
        }

        void Fling(int i, Vector3 way, float speed)
        {
            var f = P[i];
            f.Go(St.Flung);
            f.Way = way; f.Vel = way * speed;
            f.Fumble = 0; f.Next = 0;
        }

        void Stun(int i, int frames, Vector3 push)
        {
            var f = P[i];
            if (f.St != St.Stagger) f.Fumble = 0;
            f.Go(St.Stagger, frames);
            f.Vel = push;
        }

        bool Safe(int i) => P[i].Safe > 0 || P[i].Hidden || P[i].St == St.Ascend || P[i].St == St.Down || P[i].St == St.Ko;
        bool Guarding(int i) => P[i].St == St.Guard;
        bool Sensing(int i) => P[i].St == St.Sense && P[i].F >= Rules.SenseAt;
        /// <summary>Ahead and Strike, pressed in the middle of a beating just as the next blow lands.</summary>
        static bool Supers(Fighter f) => f.St == St.Stagger && f.Dur < Rules.BreakStun && f.Fumble > Rules.SuperLock - Rules.SuperWindow;

        /// <summary>The stance turns a blow aside, and at the last moment for nothing.</summary>
        bool Turns(int i)
        {
            var f = P[i];
            if (Supers(f)) { f.Go(St.Fly); f.Fumble = 0; return true; }
            if (!Sensing(i)) return false;
            if (f.F <= Rules.SenseAt + Rules.ParryWindow) return true;
            if (f.Energy < Rules.SenseBlow) return false;
            f.Energy -= Rules.SenseBlow; f.Rest = 24;
            return true;
        }

        /// <summary>White Heat takes a few light blows without flinching.</summary>
        bool Shrugs(int i)
        {
            var f = P[i];
            if (i != 0 || f.Form < Rules.Top || f.Shell <= 0 || f.Helpless) return false;
            f.Shell--; f.ShellIn = 0;
            Say(Ev.Shell, i, f.Heart);
            return true;
        }

        // ---------------------------------------------------------------- fists

        void Blows(int i)
        {
            Fighter f = P[i], o = P[1 - i];
            if (f.Met || o.Hidden) return;
            Vector3 d = o.Pos - f.Pos, way = Unit(d, f.Face), at = Vector3.Lerp(f.Heart, o.Heart, 0.6f);
            float gap = d.magnitude;
            if (f.St == St.Strike)
            {
                int n = f.Combo;
                if (f.F < Rules.StrikeAt[n] || f.F > Rules.StrikeAt[n] + 2 || gap > Rules.Reach) return;
                if (Safe(1 - i)) return;
                f.Met = true;
                bool last = n == Rules.Combo - 1;
                if (Turns(1 - i)) { Parry(1 - i, at); return; }
                if (Guarding(1 - i))
                {
                    if (o.F <= Rules.ParryWindow && Slip(1 - i)) return;
                    Wear(1 - i, Rules.GuardStrike * (last ? 2f : 1f), Rules.StrikeDamage[n] * Hurts(i, f) * Rules.GuardLets, i, way, at);
                    return;
                }
                Hurt(1 - i, Rules.StrikeDamage[n] * Hurts(i, f), i);
                if (i == 0 && f.Form == Rules.Top) o.Burning = Rules.BurnTime;
                Say(last ? Ev.BigHit : Ev.Hit, 1 - i, at);
                Stop = last ? 6 : 3;
                if (last) Fling(1 - i, (way + Vector3.up * 0.15f).normalized, 30f);
                else if (o.St == St.Flung) { o.F = 0; o.Vel = way * 5f + Vector3.up * 3f; }
                else if (!Shrugs(1 - i)) { Drop(1 - i); Stun(1 - i, Rules.StrikeStun, way * 6f); }
            }
            else if (f.St == St.Smash && f.Dur != 0)
            {
                if (f.F < Rules.SmashAt || f.F > Rules.SmashAt + 3 || gap > Rules.SmashReach) return;
                if (Safe(1 - i)) return;
                f.Met = true;
                float damage = (Rules.SmashDamage + Rules.SmashMore * f.Charge) * Hurts(i, f);
                if (f.Charge < 0.98f && Turns(1 - i)) { Parry(1 - i, at); return; } // a full one goes through the stance
                if (Guarding(1 - i))
                {
                    if (o.F <= Rules.ParryWindow && Slip(1 - i)) return;
                    if (f.Charge >= 0.98f) { Shatter(1 - i, way, at); return; }
                    Wear(1 - i, Rules.GuardSmash * (1f + f.Charge), damage * Rules.GuardLets, i, way, at);
                    return;
                }
                // Two smashes at once: both are thrown back.
                if (o.St == St.Smash && o.Dur != 0 && !o.Met && Mathf.Abs(o.F - f.F) < 5)
                {
                    o.Met = true;
                    Stun(i, 26, way * -17f); Stun(1 - i, 26, way * 17f);
                    Stop = 8;
                    Say(Ev.ClashPush, i, at);
                    return;
                }
                Drop(1 - i);
                Hurt(1 - i, damage, i);
                if (i == 0 && f.Form == Rules.Top) o.Burning = Rules.BurnTime * 2;
                Fling(1 - i, Aimed(i, way), Rules.FlingSpeed + Rules.FlingMore * f.Charge);
                Stop = 7 + (int)(5f * f.Charge);
                Say(Ev.BigHit, 1 - i, at);
            }
        }

        /// <summary>Whatever it was winding up is lost.</summary>
        void Drop(int i)
        {
            if (P[i].St == St.Unleash && Zone == i && ZoneT < (i == 0 ? Rules.EruptAt : Rules.SwirlAt)) Zone = -1;
        }

        void Parry(int i, Vector3 at)
        {
            Fighter f = P[i], o = P[1 - i];
            Stun(1 - i, Rules.ParryStun, Unit(o.Pos - f.Pos, -f.Face) * 11f);
            f.F = Rules.SenseAt + Rules.ParryWindow + 1;
            Fill(i, 7f);
            Stop = 8;
            Say(Ev.Parry, i, at);
        }

        /// <summary>A blow on a raised guard: most of it is stopped, but it costs energy, and without that the guard breaks.</summary>
        void Wear(int i, float cost, float damage, int by, Vector3 way, Vector3 at)
        {
            var f = P[i];
            f.Hp = Mathf.Max(1f, f.Hp - damage);
            Fill(by, damage * Rules.SurgeDealt);
            f.Energy -= cost; f.Rest = 40;
            f.Vel = way * 9f;
            Stop = Mathf.Max(Stop, 3);
            if (f.Energy <= 0f) { f.Energy = 0f; Shatter(i, way, at); return; }
            Say(Ev.Block, i, at);
        }

        void Shatter(int i, Vector3 way, Vector3 at)
        {
            Stun(i, Rules.BreakStun, way * 8f);
            Stop = 10;
            Say(Ev.Break, i, at);
        }

        // ---------------------------------------------------------------- bolts

        /// <summary>Where blasts leave from.</summary>
        public Vector3 Mouth(int i) => P[i].Pos + Vector3.up * 1.3f + P[i].Face * 0.9f;

        /// <summary>Holding the button winds it up. A beam comes when it is let go of; so does a heavy bolt, or light ones if that was soon.</summary>
        void Aim(int i)
        {
            Fighter f = P[i], o = P[1 - i];
            f.Charge = Mathf.Clamp01((f.F - Rules.TapTime) / (float)(f.Quick ? Rules.AimTime : Rules.BallTime));
            if (Press(f, Btn.Dash)) { Leave(i); return; }
            if (Press(f, Btn.Guard)) { f.Go(St.Guard); return; }
            if (Down(f, f.Quick ? Btn.Blast | Btn.Strike : Btn.Blast)) return;
            if (f.Quick)
            {
                if (f.F < Rules.TapTime) return;
                if (f.Energy < Rules.BeamCost) { Say(Ev.Tired, i, f.Heart); f.Go(St.Fly); return; }
                f.Charge = Mathf.Min(f.Charge, (f.Energy - Rules.BeamCost) / Rules.BeamCostMore); // as big as there is energy for
                Spend(i, Rules.BeamCost + Rules.BeamCostMore * f.Charge);
                f.Go(St.Beam, Rules.BeamTime + (int)(Rules.BeamMore * f.Charge));
                f.Beam = 0f;
                f.Way = Unit(o.Heart - Mouth(i), f.Face);
                return;
            }
            bool ball = f.F > Rules.TapTime && f.Energy >= Rules.BallCost + Rules.BallCostMore * f.Charge;
            if (!Spend(i, ball ? Rules.BallCost + Rules.BallCostMore * f.Charge : Rules.BoltCost)) { f.Go(St.Fly); return; }
            f.Go(St.Cast);
            f.Combo = (f.Combo + 1) % 2; // the other hand each time
            var n = Rules.Natures[i];
            Vector3 to = Unit(o.Heart - Mouth(i), f.Face), side = new Vector3(f.Face.z, 0f, -f.Face.x);
            if (ball) Shoot(i, Mouth(i), to * Rules.BoltSpeed, (Rules.BallDamage + Rules.BallDamageMore * f.Charge) * Hurts(i, f), Rules.BallRadius + Rules.BallRadiusMore * f.Charge);
            else for (int k = 0; k < n.Bolts; k++)
            {
                float fan = n.Bolts == 1 ? 0f : k * 2f - 1f;
                Shoot(i, Mouth(i) + side * (fan * 0.5f + (f.Combo == 0 ? 0.4f : -0.4f)), (to + side * fan * Rules.BoltFan).normalized * Rules.BoltSpeed, n.BoltDamage * Rules.FormHurts[f.Form]);
            }
            Say(Ev.Bolt, i, Mouth(i));
        }

        void Shoot(int who, Vector3 at, Vector3 vel, float damage, float big = 0f)
        {
            int slot = 0;
            for (int k = 0; k < Bolts; k++) { if (!Bolt[k].On) { slot = k; break; } if (Bolt[k].Left < Bolt[slot].Left) slot = k; }
            Bolt[slot] = new Bolt { Pos = at, Vel = vel, Owner = who, Left = Rules.BoltLife, Damage = damage, Big = big };
        }

        void Fly()
        {
            for (int k = 0; k < Bolts; k++)
            {
                if (!Bolt[k].On) continue;
                var b = Bolt[k];
                int i = 1 - b.Owner;
                var o = P[i];
                b.Left--;
                Vector3 to = o.Heart - b.Pos, way = b.Vel / Rules.BoltSpeed;
                float gap = to.magnitude;
                if (!o.Hidden && Vector3.Dot(way, to) > 0f) way = Unit(way + to / Mathf.Max(gap, 0.1f) * (Rules.Natures[b.Owner].Homing * Rules.Frame * 2f), way);
                b.Vel = way * Rules.BoltSpeed;
                float run = Rules.BoltSpeed * Rules.Frame, clear = Stage.Along(Standing, b.Pos, way, run, 0f, out int stone, out var off);
                b.Pos += way * clear;
                if (stone >= 0 && Stage.Twist == Twist.Mirrors)
                {
                    b.Vel = Vector3.Reflect(b.Vel, off); b.Pos += off * 0.05f;
                    b.Left -= Rules.BounceCost;
                    Say(Ev.Bounce, b.Owner, b.Pos);
                }
                else if (stone >= 0) { Say(Ev.BoltHit, b.Owner, b.Pos); b.Left = 0; }
                else if ((o.Heart - b.Pos).magnitude < Rules.BoltRadius + b.Big + 0.95f && !Safe(i))
                {
                    bool senses = Sensing(i) && o.Energy >= Rules.SenseBolt;
                    if (senses || Guarding(i) && o.F <= Rules.ParryWindow || Mirrors(i, false))
                    {
                        if (senses) { o.Energy -= Rules.SenseBolt; o.Rest = 24; }
                        b.Owner = i; b.Left = Rules.BoltLife; b.Damage *= 1.5f;
                        b.Vel = Unit(P[1 - i].Heart - b.Pos, -way) * Rules.BoltSpeed;
                        Say(Ev.Return, i, b.Pos);
                    }
                    else
                    {
                        b.Left = 0;
                        Say(Ev.BoltHit, i, b.Pos);
                        if (Guarding(i)) { o.Hp = Mathf.Max(1f, o.Hp - b.Damage * Rules.GuardLets); o.Energy = Mathf.Max(0f, o.Energy - (b.Big > 0f ? 9f : 1.5f)); }
                        else
                        {
                            Hurt(i, b.Damage, b.Owner);
                            if (b.Big > 0f) { Drop(i); Fling(i, (way + Vector3.up * 0.12f).normalized, 26f + 12f * b.Big); Stop = Mathf.Max(Stop, 5); Say(Ev.BigHit, i, b.Pos); }
                            else if (o.St == St.Flung) { }
                            else if (!Shrugs(i)) { Drop(i); Stun(i, 11, way * 4f); }
                        }
                    }
                }
                Bolt[k] = b;
            }
        }

        /// <summary>The Deep turns away one blast every few seconds.</summary>
        bool Mirrors(int i, bool beam)
        {
            var f = P[i];
            if (i != 1 || f.Form < Rules.Top) return false;
            if (beam && f.MirrorOn > 0) return true;
            if (f.MirrorIn > 0) return false;
            f.MirrorIn = Rules.MirrorBack;
            f.MirrorOn = beam ? Rules.MirrorHold : 0;
            if (beam) Say(Ev.Return, i, f.Heart);
            return true;
        }

        // ---------------------------------------------------------------- beams

        public float Width(int i) => Rules.BeamRadius + Rules.BeamRadiusMore * P[i].Charge;
        public bool Beaming(int i) => P[i].St == St.Beam && P[i].F >= Rules.BeamAt || P[i].St == St.Clash;

        void Beams()
        {
            if (Locked) return;
            for (int i = 0; i < 2; i++)
            {
                if (!Beaming(i)) continue;
                Fighter f = P[i], o = P[1 - i];
                Vector3 from = Mouth(i), to = o.Heart - from;
                f.Way = Unit(f.Way + Unit(to, f.Way) * Rules.BeamTurn, f.Way);
                f.Face = Unit(Vector3.Lerp(f.Face, Flat(f.Way), 0.2f), f.Face);
                f.Beam = Mathf.Min(f.Beam + Rules.BeamSpeed * Rules.Frame, Rules.BeamLong);
                float far = Stage.Along(Standing, from, f.Way, f.Beam, 0f, out int c, out _);
                if (c < 0) continue;
                if (Bend(i, out var at, out var way, out _)) { f.Beam = far + Stage.Along(Standing, at, way, f.Beam - far, 0f); continue; }
                if (c < Stage.Breaks && ++Worn[c] > 9) Fell(c, from + f.Way * far);
                f.Beam = far;
            }
            // Head on, they lock.
            if (Beaming(0) && Beaming(1) && Vector3.Dot(P[0].Way, P[1].Way) < -0.85f && Straight(0) + Straight(1) >= (Mouth(1) - Mouth(0)).magnitude)
            {
                Locked = true; LockT = 0;
                LockV = Mathf.Clamp((P[0].Charge * Rules.FormHurts[P[0].Form] - P[1].Charge * Rules.FormHurts[P[1].Form]) * 0.25f, -0.4f, 0.4f);
                for (int i = 0; i < 2; i++) { P[i].Go(St.Clash); P[i].Next = 0; }
                Say(Ev.Clash, 0, Meeting);
                return;
            }
            for (int i = 0; i < 2; i++)
            {
                if (!Beaming(i)) continue;
                Fighter f = P[i], o = P[1 - i];
                Vector3 from = Mouth(i), to = o.Heart - from;
                if (Safe(1 - i)) continue;
                float wide = Width(i) + 0.65f, first = 0f;
                var way = f.Way;
                if (!On(to, way, Straight(i), wide, out float along))
                {
                    if (!Bend(i, out var at, out way, out first) || !On(o.Heart - at, way, f.Beam - first, wide, out along)) continue;
                }
                f.Beam = Mathf.Min(f.Beam, first + along + 0.6f); // stops at whoever it hits
                if (Mirrors(1 - i, true)) continue;
                if (Sensing(1 - i) && o.Energy > Rules.SenseBeam) // turned aside for as long as the energy lasts
                {
                    o.Energy -= Rules.SenseBeam; o.Rest = 40;
                    if (f.F % 9 == 0) Say(Ev.Return, 1 - i, o.Heart);
                    continue;
                }
                float damage = (Rules.BeamDamage + Rules.BeamDamageMore * f.Charge) * Hurts(i, f);
                bool ends = f.F >= f.Dur - 1;
                if (Guarding(1 - i))
                {
                    o.Energy -= Rules.GuardBeam; o.Rest = 40;
                    o.Hp = Mathf.Max(1f, o.Hp - damage * Rules.GuardLets);
                    o.Vel = way * 7f;
                    if (o.Energy <= 0f) { o.Energy = 0f; Shatter(1 - i, way, o.Heart); }
                    else if (f.F % 6 == 0) Say(Ev.Block, 1 - i, o.Heart);
                    continue;
                }
                Drop(1 - i);
                int chain = o.Chain;
                o.Chain = Mathf.Min(chain, 4); // a beam is one long hit
                Hurt(1 - i, damage, i, false);
                o.Chain = chain;
                if (Over) return;
                if (ends) { o.Chain += 3; Fling(1 - i, (way + Vector3.up * 0.15f).normalized, 34f); Say(Ev.BigHit, 1 - i, o.Heart); }
                else { if (o.St != St.Stagger) Stun(1 - i, 12, Vector3.zero); o.F = 0; o.Dur = 12; o.Vel = way * 11f; if (f.F % 5 == 0) Say(Ev.BeamHit, 1 - i, o.Heart); }
            }
        }

        /// <summary>Whether someone over there is on a line that long.</summary>
        static bool On(Vector3 to, Vector3 way, float far, float wide, out float along)
        {
            along = Vector3.Dot(to, way);
            return along >= 0f && along <= far + 1f && (to - way * along).magnitude <= wide;
        }

        /// <summary>How far a beam goes before it bounces off anything.</summary>
        float Straight(int i) => Bend(i, out _, out _, out float first) ? first : P[i].Beam;

        /// <summary>Crystals turn a beam aside, once: where, which way it goes on, and how much of it is before that. P.Beam is all of it.</summary>
        public bool Bend(int i, out Vector3 at, out Vector3 way, out float first)
        {
            var f = P[i];
            at = way = Vector3.zero; first = f.Beam;
            if (Stage.Twist != Twist.Mirrors || f.St != St.Beam || f.F < Rules.BeamAt) return false;
            first = Stage.Along(Standing, Mouth(i), f.Way, f.Beam, 0f, out int c, out var off);
            if (c < 0) return false;
            at = Mouth(i) + f.Way * first + off * 0.05f; way = Vector3.Reflect(f.Way, off);
            return true;
        }

        /// <summary>Where two locked beams meet.</summary>
        public Vector3 Meeting => Vector3.Lerp(Mouth(0), Mouth(1), 0.5f + 0.42f * Mathf.Clamp(LockV, -1f, 1f));

        /// <summary>Both hammer their buttons, and the meeting point creeps towards the slower one.</summary>
        void Wrestle()
        {
            LockT++;
            for (int i = 0; i < 2; i++)
            {
                Fighter f = P[i], o = P[1 - i];
                f.Way = Unit(o.Heart - f.Heart, f.Way);
                f.Beam = (Meeting - Mouth(i)).magnitude;
                if (LockT <= Rules.ClashReady || !Press(f, Btn.Strike | Btn.Blast | Btn.Sense)) continue;
                LockV += Rules.ClashPush * Rules.FormHurts[f.Form] / Rules.FormHurts[o.Form] * (i == 0 ? 1f : -1f);
                Say(Ev.ClashPush, i, Meeting);
            }
            if (Mathf.Abs(LockV) < 1f && LockT < Rules.ClashTime) return;
            Locked = false;
            int winner = LockV >= 0f ? 0 : 1, loser = 1 - winner;
            var way = Unit(P[loser].Pos - P[winner].Pos, P[winner].Face);
            P[winner].Go(St.Fly); P[winner].Rest = 40;
            Hurt(loser, Rules.ClashDamage * (Mathf.Abs(LockV) >= 1f ? 1f : 0.6f), winner);
            Fling(loser, (way + Vector3.up * 0.2f).normalized, 50f);
            Stop = 12;
            Say(Ev.ClashWon, winner, P[loser].Heart);
        }

        // ---------------------------------------------------------------- the stage: going up a form, starting a finale

        void Shine(int i)
        {
            Fighter f = P[i], o = P[1 - i];
            f.F++;
            f.Next = o.Next = 0;
            if (f.St == St.Unleash)
            {
                if (f.F < Rules.UnleashShow) return;
                Star = -1; Zone = i; ZoneT = f.F;
                ZoneAt = o.Pos + Vector3.down * (i == 0 ? Under(o.Pos, Rules.EruptUnder) : 0f);
                return;
            }
            if (f.F == Rules.AscendAt)
            {
                f.Form++; f.Surge = 0f; f.Energy = Rules.Full; f.Burning = 0;
                f.Hp = Mathf.Min(Rules.Health, f.Hp + Rules.AscendHeals); f.Shown = Mathf.Max(f.Shown, f.Hp);
                f.Shell = Rules.Shell; f.MirrorIn = 0;
                Say(Ev.Ascended, i, f.Heart);
            }
            if (f.F < f.Dur) return;
            Star = -1;
            f.Go(St.Fly); f.Safe = 20;
            // Whoever stands too close is thrown back.
            Vector3 d = o.Pos - f.Pos;
            if (d.magnitude < Rules.AscendReach && !Safe(1 - i)) { Drop(1 - i); Locked = false; Fling(1 - i, (Unit(d, f.Face) + Vector3.up * 0.2f).normalized, 30f); }
        }

        // ---------------------------------------------------------------- finales

        void Finales()
        {
            if (Zone < 0) return;
            int i = Zone;
            Fighter f = P[i], o = P[1 - i];
            ZoneT++;
            if (i == 0) // Eruption: a ring under the other one that follows, stops, and goes off, however high they are by then
            {
                if (ZoneT <= Rules.EruptFollow)
                {
                    Vector3 to = new Vector3(o.Pos.x - ZoneAt.x, 0f, o.Pos.z - ZoneAt.z);
                    ZoneAt += Vector3.ClampMagnitude(to, Rules.EruptSpeed * Rules.Frame);
                    ZoneAt.y = Mathf.Lerp(ZoneAt.y, o.Pos.y - Under(o.Pos, Rules.EruptUnder), 0.2f);
                }
                if (ZoneT == Rules.EruptAt)
                {
                    Say(Ev.Erupt, i, ZoneAt);
                    for (int c = 0; c < Stage.Breaks; c++) if (Stage.Pierced(c, ZoneAt, Rules.EruptRadius * 0.6f)) Fell(c, ZoneAt + Vector3.up * 2f);
                }
                if (ZoneT >= Rules.EruptAt && ZoneT < Rules.EruptAt + 8 && Flat(o.Pos - ZoneAt).magnitude < Rules.EruptRadius && !Safe(1 - i))
                {
                    Burst(1 - i, Rules.EruptDamage * Hurts(i, f), Vector3.up, 46f, i);
                    ZoneT = Rules.EruptAt + 8; // once is enough
                }
                if (ZoneT >= Rules.EruptEnd) Zone = -1;
                return;
            }
            // Maelstrom: cold that drags everything in, then shuts.
            if (ZoneT == Rules.SwirlAt) Say(Ev.Swirl, i, ZoneAt);
            if (ZoneT < Rules.SwirlAt) { ZoneAt = Vector3.Lerp(ZoneAt, o.Pos, 0.12f); return; }
            Vector3 pull = ZoneAt - o.Pos;
            float gap = pull.magnitude;
            if (gap < Rules.SwirlRadius && !Safe(1 - i) && !o.Hidden)
            {
                var way = Unit(pull, Vector3.up);
                o.Pos = Inside(o.Pos + way * Mathf.Min(gap, Rules.SwirlPull * (0.35f + 0.3f * gap / Rules.SwirlRadius) * Rules.Frame));
                if (gap < Rules.SwirlCore)
                {
                    Hurt(1 - i, Rules.SwirlDamage * Hurts(i, f) * (Guarding(1 - i) ? 0.4f : 1f), i, false);
                    if (Over) return;
                }
            }
            if (ZoneT < Rules.SwirlEnd) return;
            Say(Ev.Burst, i, ZoneAt);
            if (gap < Rules.SwirlBurstRadius && !Safe(1 - i)) Burst(1 - i, Rules.SwirlBurst * Hurts(i, f), Unit(-pull + Vector3.up * 0.8f, Vector3.up), 42f, i);
            Zone = -1;
        }

        /// <summary>The blow of a finale. A guard stops more than half of it.</summary>
        void Burst(int i, float damage, Vector3 way, float speed, int by)
        {
            var f = P[i];
            f.Chain = Mathf.Min(f.Chain, 2);
            Stop = 10;
            if (Guarding(i))
            {
                f.Hp = Mathf.Max(1f, f.Hp - damage * 0.4f);
                Fill(by, damage * 0.4f * Rules.SurgeDealt);
                Shatter(i, way, f.Heart);
                return;
            }
            Hurt(i, damage, by);
            Fling(i, way, speed);
            Say(Ev.BigHit, i, f.Heart);
        }
    }
}
