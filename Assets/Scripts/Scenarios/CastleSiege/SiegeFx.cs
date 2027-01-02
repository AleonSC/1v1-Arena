using Siege.Sim;
using UnityEngine;

namespace Siege
{
    /// <summary>What happens, as seen and heard: dust, sparks, smoke and noise. Each machine makes its own.</summary>
    public sealed partial class SiegeView
    {
        static readonly Color stoneDust = new Color(0.78f, 0.73f, 0.66f), woodDust = new Color(0.62f, 0.5f, 0.38f), earth = new Color(0.46f, 0.36f, 0.27f), gunSmoke = new Color(0.88f, 0.87f, 0.86f);

        int shown; // how many moments have had their effect
        readonly float[] quiet = new float[64]; // when each sound may be heard again

        void Happenings()
        {
            if (now.MomentCount < shown) shown = now.MomentCount;
            for (shown = Mathf.Max(shown, now.MomentCount - SiegeState.Kept); shown < now.MomentCount; shown++) Show(now.Moments[shown % SiegeState.Kept]);
        }

        /// <summary>Quieter the further off screen it is. The same sound doesn't stack up.</summary>
        void Hear(Sound sound, Vector2 at, float volume, float pitch = 1f, float gap = 0.05f)
        {
            int slot = (int)sound % quiet.Length;
            if (Time.time < quiet[slot] && Time.time > quiet[slot] - 2f) return;
            quiet[slot] = Time.time + gap;
            float off = Mathf.Max(0f, Mathf.Abs(at.x - Camera.Focus.x) - Camera.Wide / 2f);
            Sfx.PlayLocal(sound, volume / (1f + off * 0.05f), pitch * Random.Range(0.94f, 1.06f));
        }

        static Vector3 In(Vector2 p, float z = -1.4f) => new Vector3(p.x, p.y, z);
        static Color Thick(Color c, float a) => new Color(c.r, c.g, c.b, a);

        void Dust(Vector2 at, Color c, int puffs, float size, float spread, float life = 1.4f)
        {
            for (int i = 0; i < puffs; i++)
            {
                var way = Random.insideUnitCircle;
                ArtFx.Smoke(Root, In(at + way * spread * 0.4f, Random.Range(-1.8f, 0.4f)), new Vector3(way.x * spread * 1.6f + now.Wind * 0.5f, Mathf.Abs(way.y) * spread + 0.4f, 0f), size * 0.35f, size * Random.Range(0.8f, 1.4f), life * Random.Range(0.7f, 1.3f), Thick(c, 0.6f));
            }
        }

        void Scraps(Vector2 at, int count, float force, float size, bool wood, Vector2 way = default)
        {
            for (int i = 0; i < count; i++)
            {
                var v = Random.insideUnitCircle * force + way * force * 0.7f + Vector2.up * force * 0.45f;
                ArtFx.Scrap(Root, In(at + Random.insideUnitCircle * 0.5f, Random.Range(-1.6f, 0.6f)), new Vector3(v.x, v.y, Random.Range(-2f, 1f)), size * Random.Range(0.5f, 1.3f), Random.Range(0.8f, 1.5f), wood);
            }
        }

        void Show(Moment m)
        {
            int way = Field.Way(m.Side);
            switch (m.What)
            {
                case Happening.Horn:
                    Sfx.PlayLocal(Sound.WarHorn, 0.9f);
                    break;

                case Happening.Hammer:
                    Hear(m.Size == 1f ? Sound.Hammer : Sound.Mallet, m.At, 0.4f, 1f, 0.09f);
                    Dust(m.At, m.Size == 1f ? stoneDust : woodDust, 3, 1f, 0.9f, 0.8f);
                    break;

                case Happening.Fired:
                    Fired((Kind)(int)m.Size, m.At, way);
                    break;

                case Happening.Struck:
                case Happening.Shatter:
                    Struck((Shot)((int)m.Size / 8), (int)m.Size % 8, m.At, way);
                    break;

                case Happening.Broken:
                {
                    bool stone = m.Size == 1f;
                    Hear(stone ? Sound.Crumble : Sound.Snap, m.At, 0.75f, stone ? 0.75f : 0.6f);
                    Dust(m.At, stone ? stoneDust : woodDust, stone ? 9 : 5, 2.2f, 1.6f, 1.8f);
                    Scraps(m.At, stone ? 12 : 9, 5f, stone ? 0.42f : 0.34f, !stone);
                    Camera.Shake(0.12f);
                    break;
                }

                case Happening.Crash:
                {
                    float k = Mathf.Clamp01(m.Size / 14f);
                    Hear(Sound.Collapse, m.At, 0.3f + 0.6f * k, Mathf.Lerp(1.25f, 0.8f, k), 0.25f);
                    Dust(m.At, stoneDust, 5 + (int)(7f * k), 1.6f + 2f * k, 1.6f + 2f * k, 2.2f);
                    Scraps(m.At, 4 + (int)(6f * k), 4f + 3f * k, 0.3f, false);
                    Camera.Shake(0.1f + 0.3f * k);
                    break;
                }

                case Happening.Lost:
                    if (m.Size == 0f) break; // the king: that's the end of the game
                    Hear(Sound.Clash, m.At, 0.7f, 0.8f);
                    Dust(m.At, woodDust, 8, 2f, 1.6f);
                    Scraps(m.At, 14, 6f, 0.36f, true);
                    Camera.Shake(0.2f);
                    break;

                case Happening.Blast:
                    Hear(Sound.Explode, m.At, 0.95f, 0.85f);
                    ArtFx.Glow(Root, In(m.At, -2f), new Color(1f, 0.72f, 0.32f, 1f), m.Size * 3.4f, 0.28f);
                    ArtFx.Glow(Root, In(m.At, -2f), new Color(1f, 0.45f, 0.12f, 1f), m.Size * 2.2f, 0.7f);
                    Dust(m.At, new Color(0.2f, 0.18f, 0.17f), 14, m.Size, m.Size * 1.2f, 2.4f);
                    Dust(m.At, earth, 8, m.Size * 0.8f, m.Size, 1.6f);
                    Scraps(m.At, 16, 10f, 0.36f, false);
                    Camera.Shake(0.7f);
                    break;

                case Happening.Ignite:
                    Hear(Sound.Ignite, m.At, 0.5f, 1f, 0.3f);
                    ArtFx.Glow(Root, In(m.At, -1.6f), new Color(1f, 0.5f, 0.15f, 0.9f), 3f, 0.4f);
                    break;

                case Happening.Pour:
                {
                    Hear(Sound.Sizzle, m.At, 0.7f, 0.9f);
                    // It comes down from the floor of the cauldron to the ground, and steams.
                    float ground = Field.Ground(map, m.At.x);
                    for (int i = 0; i < 16; i++)
                    {
                        float t = i / 15f;
                        ArtFx.Smoke(Root, new Vector3(m.At.x + Random.Range(-0.3f, 0.3f), Mathf.Lerp(m.Size + 1f, ground, t), -1.2f), new Vector3(way * 0.6f, -7f, 0f), 0.35f, 0.7f, 0.5f + 0.4f * t, new Color(0.24f, 0.14f, 0.05f, 0.95f));
                    }
                    for (int i = 0; i < 12; i++) ArtFx.Smoke(Root, new Vector3(m.At.x + Random.Range(-Rules.OilReach, Rules.OilReach), ground + 0.4f, -1.4f), new Vector3(0f, 1.6f, 0f), 0.6f, 2f, 1.8f, new Color(0.85f, 0.83f, 0.78f, 0.45f));
                    break;
                }

                case Happening.Clash:
                    if (m.Size == 0f) { Hear(Sound.Swords, m.At, 0.4f, 1f, 0.12f); Sparks(m.At, 4); }
                    else if (m.Size == 1f + (int)Troop.Ram) { Hear(Sound.StoneHit, m.At, 0.75f, 0.8f); Dust(m.At, stoneDust, 5, 1.4f, 1.2f); Scraps(m.At, 6, 4f, 0.26f, false, new Vector2(-way, 0.3f)); Camera.Shake(0.14f); }
                    else { Hear(Sound.Hammer, m.At, 0.3f, 1.2f, 0.14f); Sparks(m.At, 3); Scraps(m.At, 2, 3f, 0.14f, false, new Vector2(-way, 0.3f)); }
                    break;

                case Happening.KingHurt:
                    hurt[m.Side] = 1f;
                    Hear(Sound.Hurt, m.At, 0.6f, 0.8f, 0.3f);
                    break;

                case Happening.Down:
                    Hear(m.Size == (int)Troop.Ram ? Sound.Clash : Sound.Bump, m.At, 0.4f, 1.1f, 0.08f);
                    Dust(m.At + Vector2.up * 0.7f, m.Size == (int)Troop.Ram ? woodDust : earth, m.Size == (int)Troop.Ram ? 9 : 4, 1.5f, 1f, 1f);
                    if (m.Size == (int)Troop.Ram) Scraps(m.At + Vector2.up, 14, 5f, 0.34f, true);
                    break;

                case Happening.March:
                    Hear(Sound.Go, m.At, 0.35f, 0.5f, 0.3f);
                    Dust(m.At + Vector2.down * 0.6f, earth, 4, 1.2f, 1.2f);
                    break;

                case Happening.Creak:
                    Hear(Sound.Creak, m.At, Mathf.Clamp01(m.Size - 0.4f) * 0.8f, 1f, 0.35f);
                    if (m.Size > 0.9f) Scraps(m.At, 2, 1f, 0.14f, false, Vector2.down);
                    break;

                case Happening.Razed:
                    Hear(m.Size == 1f ? Sound.Crumble : Sound.Bump, m.At, 0.5f);
                    Hear(Sound.Coins, m.At, 0.3f);
                    Dust(m.At, m.Size == 1f ? stoneDust : woodDust, 7, 1.7f, 1.3f);
                    break;
            }
        }

        void Fired(Kind kind, Vector2 at, int way)
        {
            switch (kind)
            {
                case Kind.Archers:
                    Hear(Sound.BowShot, at, 0.28f, 1.25f, 0.07f);
                    break;
                case Kind.Ballista:
                    Hear(Sound.Ballista, at, 0.7f);
                    Dust(at, woodDust, 2, 0.7f, 0.5f, 0.6f);
                    break;
                case Kind.Cannon:
                    Hear(Sound.Cannon, at, 0.95f);
                    ArtFx.Glow(Root, In(at, -1.2f), new Color(1f, 0.75f, 0.4f, 1f), 3.6f, 0.16f);
                    for (int i = 0; i < 14; i++)
                        ArtFx.Smoke(Root, In(at + new Vector2(way * i * 0.12f, 0f), -0.8f), new Vector3(way * Random.Range(2f, 11f), Random.Range(-0.4f, 1.6f), Random.Range(-0.6f, 0.6f)), 0.5f, Random.Range(1.4f, 2.8f), Random.Range(1f, 2.2f), Thick(gunSmoke, 0.65f));
                    Camera.Shake(0.22f);
                    break;
                default:
                    Hear(Sound.Catapult, at, 0.75f, kind == Kind.FirePot ? 1.1f : 1f);
                    if (kind == Kind.FirePot) Hear(Sound.Ignite, at, 0.4f);
                    Dust(at + Vector2.down * 2f, woodDust, 3, 1f, 0.8f, 0.8f);
                    break;
            }
        }

        void Sparks(Vector2 at, int count) =>
            Fx.Burst(Root, In(at, -1.6f), new Color(1f, 0.8f, 0.4f), count, 4f, 0.07f, 0.35f, 10f, true);

        /// <summary>what: 0 ground, 1 stone, 2 timber, 3 a machine, 4 a soldier.</summary>
        void Struck(Shot shot, int what, Vector2 at, int way)
        {
            bool wood = what == 2 || what == 3;
            var dust = what == 0 ? earth : what == 1 ? stoneDust : woodDust;
            var back = new Vector2(-way, 0.4f);
            switch (shot)
            {
                case Shot.Arrow:
                    Hear(what == 1 ? Sound.Hammer : Sound.ArrowHit, at, 0.22f, 1.5f, 0.1f);
                    if (what > 0) Dust(at, dust, 1, 0.5f, 0.3f, 0.5f);
                    break;
                case Shot.Bolt:
                    Hear(what == 1 ? Sound.StoneHit : Sound.ArrowHit, at, 0.65f, what == 1 ? 1.3f : 0.75f);
                    Dust(at, dust, 4, 1.1f, 0.9f);
                    Scraps(at, 7, 5f, 0.24f, wood, back);
                    Camera.Shake(0.08f);
                    break;
                case Shot.Boulder:
                    Hear(what == 0 ? Sound.Stomp : Sound.StoneHit, at, 0.9f, 0.85f);
                    Dust(at, dust, 10, 2.2f, 2f, 1.7f);
                    Dust(at, stoneDust, 4, 1.4f, 1.6f);
                    Scraps(at, 14, 7f, 0.4f, false, back);
                    if (wood) Scraps(at, 8, 6f, 0.32f, true, back);
                    Camera.Shake(0.26f);
                    break;
                case Shot.Ball:
                    Hear(Sound.StoneHit, at, 0.95f, 1.05f);
                    ArtFx.Glow(Root, In(at, -1.6f), new Color(1f, 0.8f, 0.5f, 0.8f), 1.8f, 0.14f);
                    Dust(at, dust, 8, 1.8f, 1.8f, 1.5f);
                    Scraps(at, 13, 9f, 0.32f, wood, back);
                    Camera.Shake(0.24f);
                    break;
                default: // a fire pot bursts
                    Hear(Sound.Glass, at, 0.35f, 0.6f);
                    Hear(Sound.Ignite, at, 0.9f, 0.85f);
                    ArtFx.Glow(Root, In(at, -1.9f), new Color(1f, 0.55f, 0.18f, 1f), 6.5f, 0.5f);
                    for (int i = 0; i < 12; i++)
                    {
                        var v = Random.insideUnitCircle * 5f + Vector2.up * 2.5f;
                        ArtFx.Glow(Root, In(at + v * 0.18f, -1.5f), new Color(1f, 0.5f, 0.15f, 0.8f), Random.Range(0.6f, 1.6f), Random.Range(0.3f, 0.7f));
                    }
                    Fx.Burst(Root, In(at, -1.6f), new Color(1f, 0.6f, 0.2f), 16, 8f, 0.12f, 0.7f, 12f, true);
                    Dust(at, new Color(0.16f, 0.14f, 0.13f), 6, 2f, 1.8f, 1.8f);
                    Camera.Shake(0.15f);
                    break;
            }
        }
    }
}
