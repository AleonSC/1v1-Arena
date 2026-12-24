using UnityEngine;

/// <summary>
/// The light and air of an art-directed scenario: hands the sun, sky, haze, lamps and rooms to the Arena/Art
/// shaders. Sits on the scenario's world model, so the online joiner gets it along with the model.
/// </summary>
public class Backdrop : MonoBehaviour
{
    /// <summary>All light is in linear units: 1 lights white paint to white.</summary>
    public class Mood
    {
        /// <summary>The way the sunlight travels, as a rotation. Give Make.Sun the same one: it casts the shadows.</summary>
        public Vector3 SunAngles;
        public Vector3 Sun, Zenith, Horizon, Ground, Glow, Mist, Fill;
        /// <summary>How tight the glow round the sun is, haze per metre, exposure, and the light in far-off windows.</summary>
        public float GlowTight = 6f, Haze = 0.002f, Exposure = 0.8f, WindowLight = 1f;
        /// <summary>Mist lies below this height and thickens by this much per metre.</summary>
        public float MistTop = -1000f, MistDensity = 0.02f;
        /// <summary>Cover, size, softness, drift.</summary>
        public Vector4 Clouds = new Vector4(0.5f, 1f, 0.3f, 0.01f);
        public float Wind = 1f;
        /// <summary>How far away things still get shadows, while this scenario is on. The rest of the game uses less.</summary>
        public float ShadowDistance = 85f;
        public Lamp[] Lamps = new Lamp[0];
        public Room[] Rooms = new Room[0];
    }

    /// <summary>Storey: half the height of the storey it lights, 0 = not shut in.</summary>
    public struct Lamp { public Vector3 Pos, Light; public float Range, Storey; }

    /// <summary>A box that daylight only reaches from one side. Deep: metres for it to fade by about two thirds.</summary>
    public struct Room { public Vector3 Min, Max, Open; public float Storey, Deep; }

    public ArtModel Source;
    Mood mood;
    static float usualShadows;
    static int active;
    readonly Vector4[] lampPos = new Vector4[8], lampColor = new Vector4[8], roomMin = new Vector4[4], roomMax = new Vector4[4], roomOpen = new Vector4[4];

    void OnEnable()
    {
        if (active++ == 0) usualShadows = QualitySettings.shadowDistance;
    }

    void OnDisable()
    {
        if (--active == 0) QualitySettings.shadowDistance = usualShadows;
    }

    void LateUpdate()
    {
        if (mood == null) mood = Source.Art == Art.SniperWorld ? SniperArt.Mood(Source.Which) : Source.Art == Art.SiegeWorld ? SiegeArt.Mood(Source.Which) : ArcheryArt.Mood();
        Apply();
    }

    static Vector4 V(Vector3 v, float w = 0f) => new Vector4(v.x, v.y, v.z, w);

    void Apply()
    {
        var m = mood;
        if (QualitySettings.shadowDistance != m.ShadowDistance) QualitySettings.shadowDistance = m.ShadowDistance;
        Shader.SetGlobalVector("_ArtSunDir", V(Quaternion.Euler(m.SunAngles) * Vector3.back));
        Shader.SetGlobalVector("_ArtSun", V(m.Sun));
        Shader.SetGlobalVector("_ArtZenith", V(m.Zenith));
        Shader.SetGlobalVector("_ArtHorizon", V(m.Horizon));
        Shader.SetGlobalVector("_ArtGround", V(m.Ground));
        Shader.SetGlobalVector("_ArtGlow", V(m.Glow, m.GlowTight));
        Shader.SetGlobalVector("_ArtFog", new Vector4(m.Haze, m.MistTop, m.MistDensity, m.Exposure));
        Shader.SetGlobalVector("_ArtMist", V(m.Mist, m.WindowLight));
        Shader.SetGlobalVector("_ArtCloud", m.Clouds);
        Shader.SetGlobalVector("_ArtFill", V(m.Fill));
        Shader.SetGlobalVector("_ArtWind", new Vector4(Time.time, m.Wind, Source.Live, 0f));
        for (int i = 0; i < 8; i++)
        {
            bool on = i < m.Lamps.Length;
            lampPos[i] = on ? V(m.Lamps[i].Pos, 1f / m.Lamps[i].Range) : new Vector4(0, -9999f, 0, 1f);
            lampColor[i] = on ? V(m.Lamps[i].Light, m.Lamps[i].Storey) : Vector4.zero;
        }
        for (int i = 0; i < 4; i++)
        {
            bool on = i < m.Rooms.Length;
            roomMin[i] = on ? V(m.Rooms[i].Min, m.Rooms[i].Storey) : Vector4.zero;
            roomMax[i] = on ? V(m.Rooms[i].Max) : Vector4.zero;
            roomOpen[i] = on ? V(m.Rooms[i].Open, m.Rooms[i].Deep) : Vector4.zero;
        }
        Shader.SetGlobalVectorArray("_ArtLampPos", lampPos);
        Shader.SetGlobalVectorArray("_ArtLampColor", lampColor);
        Shader.SetGlobalVectorArray("_ArtRoomMin", roomMin);
        Shader.SetGlobalVectorArray("_ArtRoomMax", roomMax);
        Shader.SetGlobalVectorArray("_ArtRoomOpen", roomOpen);
    }
}
