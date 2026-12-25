using Fall.Sim;
using UnityEngine;

namespace Fall
{
    /// <summary>What there is to see when something happens, wherever anybody stands: dust, sparks, lumps, light.</summary>
    public static class FallReact
    {
        public static void Do(FallState s, Moment m, FallFx fx, FallDebris debris, FallMood mood)
        {
            var color = FallScene.Of(m.What);
            switch (m.Kind)
            {
                case Happening.Landed:
                    float hard = Mathf.Clamp01(-m.Way.y / 24f);
                    fx.Slam(m.At, 1.7f, 0.25f + 0.75f * hard);
                    if (m.Who < 2) { fx.Ring(m.At + Vector3.up * 0.3f, FallScene.Teams[m.Who], 4f, 0.4f); fx.Sparks(m.At, Vector3.up, 26); debris.Break(m.At, Vector3.up * 2f, m.What, 10, 1.4f, 4f, 0.22f); mood.Light(m.At + Vector3.up, FallScene.Teams[m.Who], 3f); }
                    break;
                case Happening.Dropped: fx.Slam(m.At, 1f, 0.2f); break;
                case Happening.Filled: mood.Light(m.At, Color.white, 2f); break;
                case Happening.Cleared: mood.Light(m.At, new Color(1f, 0.95f, 0.8f), 7f); break;
                case Happening.Touched: if (m.Way.y < -8f) fx.Slam(m.At, 0.3f, Mathf.Clamp01(-m.Way.y / 26f) * 0.6f); break;
                case Happening.Jumped: fx.Cloud(m.At + Vector3.up * 0.1f, 0.05f); break;
                case Happening.Kicked: fx.Cloud(m.At, 0.1f); break;
                case Happening.Climbed: fx.Cloud(m.At, 0.03f); break;
                case Happening.Dashed: fx.Cloud(m.At + Vector3.up * 0.3f, 0.2f, m.Way * -0.2f); break;
                case Happening.Shoved: fx.Ring(m.At, Color.white, 0.75f, 0.22f, 0.8f); fx.Sparks(m.At, m.Way * 0.3f, 12); fx.Cloud(m.At, 0.25f, m.Way * 0.3f); break;
                case Happening.Cracked: fx.Sparks(m.At, -m.Way, 9); fx.Cloud(m.At, 0.12f); debris.Break(m.At - m.Way * 0.2f, m.Way * -1.5f, Pit.Rubble, 4, 0.1f, 1.6f, 0.14f); break;
                case Happening.Broke: fx.Cloud(m.At, 1f, m.Way * 2f); fx.Sparks(m.At, m.Way, 16); debris.Break(m.At, m.Way * 3f, m.What, 34, 0.8f, 3.2f, 0.42f); break;
                case Happening.Roof: fx.Cloud(m.At, 0.7f, Vector3.down); debris.Break(m.At + Vector3.down * 0.3f, Vector3.down, Pit.Rubble, 14, 0.7f, 1.5f, 0.2f); break;
                case Happening.Gold: fx.Shine(m.At + Vector3.up * 0.7f, FallScene.GoldColor); mood.Light(m.At + Vector3.up * 1.2f, FallScene.GoldColor, 2.5f); break;
                case Happening.Taken: fx.Shine(m.At + Vector3.up * 0.7f, FallScene.GoldColor, 1.2f); fx.Ring(m.At + Vector3.up * 0.7f, FallScene.GoldColor, 2f); mood.Light(m.At + Vector3.up * 1.2f, FallScene.GoldColor, 3f); break;
                case Happening.Squashed: fx.Sparks(m.At + Vector3.up * 0.3f, Vector3.up, 24, FallScene.GoldColor); break;
                case Happening.Called: fx.Ring(m.At + Vector3.up * 0.2f, FallScene.Teams[Mathf.Min(m.Who, 1)], 3.4f, 0.5f); mood.Light(m.At + Vector3.up * 2f, FallScene.Teams[Mathf.Min(m.Who, 1)], 3f); break;
                case Happening.Close: fx.Sparks(m.At + Vector3.up, Vector3.up, 10); fx.Cloud(m.At + Vector3.up * 0.4f, 0.4f); break;
                case Happening.Crushed:
                    fx.Slam(m.At, 1.2f, 1f); fx.Cloud(m.At + Vector3.up * 0.5f, 1f, Vector3.up * 2f); fx.Ring(m.At + Vector3.up * 0.4f, FallScene.Teams[Mathf.Min(m.Who, 1)], 5f, 0.5f, 2f);
                    debris.Break(m.At + Vector3.up * 0.4f, Vector3.up * 3f, Pit.Rubble, 24, 0.9f, 4.5f, 0.24f);
                    debris.Pop(s.Pit, m.At, Mathf.Min(m.Who, 1));
                    mood.Light(m.At + Vector3.up, FallScene.Teams[Mathf.Min(m.Who, 1)], 5f);
                    break;
            }
        }
    }
}
