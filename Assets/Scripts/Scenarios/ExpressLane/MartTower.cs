using Mart.Sim;
using UnityEngine;

namespace Mart
{
    /// <summary>
    /// A tower of tins, and what's left of it. Where they roll makes no difference to the game, so each machine works that out
    /// for itself: they fall, roll, and are kicked around for the rest of the round.
    /// </summary>
    public sealed class MartTower
    {
        struct Tin { public Transform At; public Vector3 Pos, Vel, Spin, Home; public Quaternion Upright; public bool Rests; }

        static readonly int[] Rings = { 15, 14, 12, 11, 9, 8, 6, 4, 1 };
        const float Radius = 0.06f, High = 0.168f, Gravity = 12f;
        readonly Tin[] tins = new Tin[80];
        readonly int which;
        bool down, gone;
        float quiet;

        public MartTower(Transform root, int which)
        {
            this.which = which;
            var holder = new GameObject("Tower " + (which + 1)).transform;
            holder.SetParent(root, false);
            int n = 0;
            for (int level = 0; level < Rings.Length; level++)
                for (int i = 0; i < Rings[level]; i++)
                {
                    float a = (i + (level % 2) * 0.5f) / Rings[level] * Mathf.PI * 2f, r = Rings[level] == 1 ? 0f : 0.1245f / (2f * Mathf.Sin(Mathf.PI / Rings[level]));
                    var at = new GameObject("Tin").transform;
                    at.SetParent(holder, false);
                    // Two kinds, in bands.
                    MartLook.Product((level + which) % 3 == 1 ? 25 : 24, at).localPosition = new Vector3(0f, -High / 2f, 0f);
                    Vector3 pos = new Vector3(Shop.Towers[which].x + Mathf.Sin(a) * r, High * (level + 0.5f), Shop.Towers[which].y + Mathf.Cos(a) * r);
                    at.localPosition = pos;
                    at.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg + 180f, 0f);
                    tins[n++] = new Tin { At = at, Pos = pos, Home = pos, Upright = at.localRotation, Rests = true };
                }
        }

        public bool Standing => !down;

        /// <summary>How hard the loudest knock was on the way: for the sound.</summary>
        public float Update(MartState s, float dt, out Vector3 where)
        {
            where = default;
            float loud = 0f;
            if (s.Fell[which] < 0f)
            {
                if (down) Rebuild(); // the joiner's machine foresaw it, and then it didn't happen
                return 0f;
            }
            if (gone) return 0f;
            if (!down)
            {
                down = true;
                if (s.Fell[which] > 1.5f) { gone = true; foreach (var t in tins) t.At.gameObject.SetActive(false); return 0f; } // it fell before we were here
                float to = s.FellTo[which] * Mathf.Deg2Rad;
                var way = new Vector3(Mathf.Sin(to), 0f, Mathf.Cos(to));
                for (int i = 0; i < tins.Length; i++)
                {
                    Vector3 off = tins[i].Pos - new Vector3(Shop.Towers[which].x, tins[i].Pos.y, Shop.Towers[which].y);
                    float up = tins[i].Pos.y / 1.5f;
                    tins[i].Vel = way * (Random.Range(1.6f, 3.4f) * (1.1f - 0.5f * up)) + off * Random.Range(1.5f, 5f) + Vector3.up * Random.Range(0f, 2.2f) * (1f - 0.6f * up);
                    tins[i].Spin = Random.onUnitSphere * Random.Range(200f, 700f);
                    tins[i].Rests = false;
                }
            }
            if (dt <= 0f) return 0f;
            quiet -= dt;
            for (int i = 0; i < tins.Length; i++)
            {
                ref var t = ref tins[i];
                for (int p = 0; p < 2; p++) if (t.Pos.y < 0.5f) Kick(ref t, s.Shoppers[p], ref loud, ref where);
                if (t.Rests) continue;
                t.Vel.y -= Gravity * dt;
                t.Pos += t.Vel * dt;
                foreach (var b in Shop.Blocks)
                {
                    if (t.Pos.y > b.High) continue;
                    var flat = new Vector2(t.Pos.x, t.Pos.z);
                    Vector2 near = b.Nearest(flat), out_ = flat - near;
                    float d = out_.magnitude;
                    if (d >= Radius || d < 1e-5f) continue;
                    out_ /= d;
                    t.Pos.x = near.x + out_.x * Radius; t.Pos.z = near.y + out_.y * Radius;
                    float hit = t.Vel.x * out_.x + t.Vel.z * out_.y;
                    if (hit < 0f) { t.Vel.x -= out_.x * hit * 1.4f; t.Vel.z -= out_.y * hit * 1.4f; }
                }
                if (t.Pos.y > Radius) t.At.localRotation = Quaternion.AngleAxis(t.Spin.magnitude * dt, t.Spin) * t.At.localRotation;
                else
                {
                    t.Pos.y = Radius;
                    if (t.Vel.y < -loud) { loud = -t.Vel.y; where = t.Pos; }
                    t.Vel.y = t.Vel.y < -1f ? -0.35f * t.Vel.y : 0f;
                    // On its side now: it rolls easily one way, and not at all the other.
                    Vector3 axis = t.At.localRotation * Vector3.up, flat = new Vector3(axis.x, 0f, axis.z);
                    if (flat.sqrMagnitude < 0.01f) flat = new Vector3(0.1f, 0f, 0.1f);
                    flat.Normalize();
                    t.At.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(axis, flat), 1f - Mathf.Exp(-14f * dt)) * t.At.localRotation;
                    float along = t.Vel.x * flat.x + t.Vel.z * flat.z;
                    Vector3 slide = flat * along, roll = new Vector3(t.Vel.x, 0f, t.Vel.z) - slide;
                    slide *= Mathf.Exp(-7f * dt);
                    roll = Vector3.MoveTowards(roll, Vector3.zero, 0.7f * dt);
                    t.At.localRotation = Quaternion.AngleAxis(Vector3.Dot(Vector3.Cross(Vector3.up, roll), flat) / Radius * Mathf.Rad2Deg * dt, flat) * t.At.localRotation;
                    t.Vel = new Vector3(slide.x + roll.x, t.Vel.y, slide.z + roll.z);
                    if (t.Vel.sqrMagnitude < 0.0004f && Mathf.Abs(axis.y) < 0.02f) t.Rests = true;
                }
                t.At.localPosition = t.Pos;
            }
            if (loud < 0.6f || quiet > 0f) return 0f;
            quiet = 0.06f;
            return loud;
        }

        void Rebuild()
        {
            down = gone = false;
            for (int i = 0; i < tins.Length; i++)
            {
                ref var t = ref tins[i];
                t.Pos = t.Home; t.Vel = t.Spin = Vector3.zero; t.Rests = true;
                t.At.localPosition = t.Home; t.At.localRotation = t.Upright;
                t.At.gameObject.SetActive(true);
            }
        }

        void Kick(ref Tin t, Pushing c, ref float loud, ref Vector3 where)
        {
            for (int i = 0; i < 3; i++)
            {
                Vector2 at = c.At + c.Forward * (i == 0 ? Rules.ShopperAt : i == 1 ? Rules.BackAt : Rules.FrontAt), off = new Vector2(t.Pos.x, t.Pos.z) - at;
                float reach = Radius + (i == 0 ? Rules.ShopperWide * 0.7f : Rules.FrontWide), d = off.magnitude;
                if (d >= reach || d < 1e-4f) continue;
                off /= d;
                t.Pos.x = at.x + off.x * reach; t.Pos.z = at.y + off.y * reach;
                float closing = Vector2.Dot(c.Vel, off) - (t.Vel.x * off.x + t.Vel.z * off.y);
                if (closing <= 0f) { t.At.localPosition = t.Pos; continue; }
                t.Vel += new Vector3(off.x, 0f, off.y) * (closing * 1.25f) + Vector3.up * Mathf.Min(1.4f, closing * 0.25f);
                t.Spin = Random.onUnitSphere * closing * 120f;
                t.Rests = false;
                if (closing > loud) { loud = closing; where = t.Pos; }
            }
        }
    }
}
