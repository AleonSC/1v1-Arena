using Train;
using Train.Sim;
using UnityEngine;

/// <summary>
/// The intro: when everything happens, where the camera is, and what the train, the tumbleweed and the two do. The things in it are
/// the game's own, put together like TrainView does. The track stands still in the first shot and the train comes to it; from then on
/// the train stands still and the desert goes by, as in the game.
/// </summary>
sealed class Film
{
    // ---------------------------------------------------------------- when, in seconds. Sound.cs goes by these too.

    public const float
        Hop = 2.35f, Sit = 2.75f, Gust = 4.75f,             // the tumbleweed meets a rail, sits down between the two, and is blown on
        Called = 3.7f,                                      // the train's whistle, far away
        Pass = 6.5f, Tail = Pass + Long / TrainLine.Speed,  // the engine gets to the camera, and the last carriage has gone by
        Red = Tail - 0.10f, Whip = Red + 3.0f, Blue = Whip, Above = Blue + 2.8f, // the shots
        Beat = 4286f * 4f / 32000f,                         // of the game's music, which starts here with the last shot
        Set = Above + 5f * Beat, Words = Set - 0.95f,       // the words are there; they began to roll in
        Last = Above + 8f * Beat, End = Last + 2.3f;        // the last chord
    const float Front = 43.4f, Long = 72.6f;                // the engine's nose, and all of the train with the two carriages it has more here

    /// <summary>When a letter of LAST (0) or TRAIN (1) comes to a stop; n counts from the one that's first. film.py has the same.</summary>
    public static float Stops(int word, int n) => Words + 0.30f + n * (Set - Words - 0.30f) / (word == 0 ? 3f : 4f);

    public string Shot;
    /// <summary>How fast the train goes past the camera, for the smear, and where its end is.</summary>
    public float Rush, EndZ;

    readonly Transform root, trainAt, folk;
    readonly Transform[] grounds = new Transform[TrainLand.Grounds], tracks = new Transform[TrainLand.Tracks], near = new Transform[TrainLand.Near.Length], far = new Transform[TrainLand.Far.Length], rods = new Transform[2];
    readonly System.Collections.Generic.List<(Transform What, float Radius)> wheels = new System.Collections.Generic.List<(Transform, float)>();
    readonly Transform weed;
    readonly TrainReel reel;
    readonly TrainBits bits = new TrainBits();
    readonly TrainPose[] poses = { new TrainPose(), new TrainPose() };
    readonly TrainPerson[] people = new TrainPerson[2];
    readonly Stand[] stands = new Stand[2];
    readonly Vector4[] bodies = new Vector4[24];
    readonly TrainState state = new TrainState();
    readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
    float ride = 151f, puffs, motes, dust;

    public Film(Transform root)
    {
        this.root = root;
        TrainLook.Shape("Beyond", root, TrainLook.Sheet(2400f), TrainLook.Solid("Sand", TrainLook.Goes.Land)).transform.localPosition = new Vector3(0f, TrainLine.Rail - 1.6f, 0f);
        for (int i = 0; i < grounds.Length; i++) grounds[i] = TrainLook.Add("Desert", root, TrainLook.Goes.Land);
        for (int i = 0; i < tracks.Length; i++) tracks[i] = TrainLook.Add("Track", root, TrainLook.Goes.Land);
        for (int i = 0; i < near.Length; i++) near[i] = Plant(TrainLand.Near[i]);
        for (int i = 0; i < far.Length; i++) far[i] = Plant(TrainLand.Far[i]);
        weed = TrainLook.Add("Weed", root, TrainLook.Goes.Self);
        foreach (var r in weed.GetComponentsInChildren<Renderer>()) r.sharedMaterial = TrainLook.Solid("Wood", TrainLook.Goes.Self); // this close it isn't only a shadow

        trainAt = new GameObject("Train").transform; trainAt.SetParent(root, false);
        for (int c = 0; c < Rules.Carriages; c++) Carriage(c, TrainLine.Middle[c]);
        Carriage(1, -11.9f); Carriage(2, -23.2f); // it's longer than in the game
        var engine = TrainLook.Add("Engine", trainAt, TrainLook.Goes.Train);
        engine.localPosition = new Vector3(0f, 0f, TrainLine.EngineAt);
        foreach (float z in TrainLand.Tender) Wheel("Wheels", engine, z, TrainLand.Small, 1f);
        foreach (float z in TrainLand.Leads) Wheel("Wheels", engine, z, TrainLand.Lead, TrainLand.Lead / TrainLand.Small);
        foreach (float z in TrainLand.Drivers) Wheel("BigWheel", engine, z, TrainLand.Big, 1f);
        for (int i = 0; i < 2; i++) rods[i] = TrainLook.Add("Rod", engine, TrainLook.Goes.Train);

        folk = new GameObject("The two").transform; folk.SetParent(root, false);
        for (int i = 0; i < 2; i++) people[i] = new TrainPerson(i, folk);
        reel = new TrainReel(root, "The intro's camera", 0);
        reel.Show(new Rect(0f, 0f, 1f, 1f));
    }

    Transform Plant(in TrainLand.Prop p)
    {
        var t = TrainLook.Add(p.Name, root, TrainLook.Goes.Land);
        t.localRotation = Quaternion.Euler(0f, p.Turn, 0f);
        t.localScale = Vector3.one * p.Size;
        return t;
    }

    void Carriage(int c, float z)
    {
        var car = TrainLook.Add(TrainLine.Names[c], trainAt, TrainLook.Goes.Train);
        car.localPosition = new Vector3(0f, 0f, z);
        for (int n = 0; n < 4; n++) Wheel("Wheels", car, TrainLand.Axle(c, n), TrainLand.Small, 1f);
    }

    void Wheel(string name, Transform on, float z, float radius, float size)
    {
        var t = TrainLook.Add(name, on, TrainLook.Goes.Self);
        t.localPosition = new Vector3(0f, TrainLine.Rail + radius, z);
        t.localScale = Vector3.one * size;
        wheels.Add((t, radius));
    }

    // ---------------------------------------------------------------- every frame

    static float Smooth(float t) => TrainLine.Smooth(t);
    static float Part(float a, float b, float t) => TrainLine.Part(a, b, t);
    static float Mix(float a, float b, float t) => a + (b - a) * t;

    /// <summary>What there is to see at t. shot: which of the two there is while one is wiped away by the other.</summary>
    public void Update(float t, float dt)
    {
        bool track = t < Red;
        folk.gameObject.SetActive(!track); weed.gameObject.SetActive(track);
        Shot = track ? "track" : t < Whip ? "red" : t < Above ? "blue" : "above";
        Rush = 0f; EndZ = 0f;
        if (track) Track(t, dt); else Duel(t, dt);
        bits.Update(dt); bits.Draw(root);
    }

    /// <summary>The first shot once more, for the frames in which its last carriage still wipes it away.</summary>
    public void Leaving(float t) { folk.gameObject.SetActive(false); weed.gameObject.SetActive(false); Shot = "track"; Track(t, 0f); }

    void Land(float at)
    {
        float slip = TrainLand.Slip(at);
        for (int i = 0; i < grounds.Length; i++) grounds[i].localPosition = new Vector3(0f, TrainLine.Rail, TrainLand.GroundFrom + i * TrainLand.Tile + slip);
        for (int i = 0; i < tracks.Length; i++) tracks[i].localPosition = new Vector3(0f, TrainLine.Rail, TrainLand.TrackFrom + i * TrainLand.Tile + slip);
        for (int i = 0; i < near.Length; i++) { near[i].localPosition = TrainLand.Where(TrainLand.Near[i], at, out float size); near[i].localScale = Vector3.one * Mathf.Max(0.001f, size); }
        for (int i = 0; i < far.Length; i++) far[i].localPosition = TrainLand.WhereFar(TrainLand.Far[i], at);
    }

    void Roll(float gone)
    {
        foreach (var w in wheels) w.What.localRotation = Quaternion.Euler(TrainLand.Rolled(gone, w.Radius), 0f, 0f);
        for (int i = 0; i < 2; i++) rods[i].localPosition = TrainLand.Rod(i * 2 - 1, gone);
    }

    // ---------------------------------------------------------------- 1: beside the track

    /// <summary>How high the ground is beside and between the rails: see Track() in desert.py.</summary>
    static float Floor(float x)
    {
        x = Mathf.Abs(x);
        return TrainLine.Rail + (x < 1.3f ? -0.13f : x < 1.75f ? Mix(-0.17f, -0.22f, Part(1.3f, 1.75f, x)) : x < 2.5f ? Mix(-0.22f, -0.50f, Part(1.75f, 2.5f, x)) : Mix(-0.50f, -0.66f, Part(2.5f, 3.1f, x)));
    }

    void Track(float t, float dt)
    {
        const float stood = 151f;
        Land(stood);
        float gone = (t - Pass) * TrainLine.Speed;
        float risen = Smooth(Part(Called - 0.45f, Called + 0.65f, t));
        trainAt.localPosition = new Vector3(0f, -7f * (1f - risen), gone - Front); // up over the horizon, once the tumbleweed sits there
        Roll(gone + 200f);
        Rush = TrainLine.Speed; EndZ = gone - Long + 0.9f;

        // The tumbleweed: in from the left, over one rail, a rest, and on over the other
        const float big = 1.15f, r = 0.36f * big;
        float x, hop = 0f, spin;
        if (t < Hop) { float k = Part(0.2f, Hop, t); x = Mix(4.9f, 0.98f, k); spin = (4.9f - x) / r; hop = 0.26f * Mathf.Abs(Mathf.Sin(k * Mathf.PI * 2.5f)) * (1.1f - k); }
        else if (t < Sit) { float k = Part(Hop, Sit, t); x = Mix(0.98f, 0.16f, k); spin = 3.92f / r + k * 2f; hop = 0.34f * 4f * k * (1f - k); }
        else if (t < Gust)
        {
            float s = t - Sit;
            x = 0.16f - 0.10f * (1f - Mathf.Exp(-3f * s) * Mathf.Cos(7f * s)); spin = 3.92f / r + 2f + (0.16f - x) / r;
            float fear = Part(Called + 0.2f, Gust, t); x += 0.012f * fear * Mathf.Sin(t * 61f); hop = 0.018f * fear * Mathf.Abs(Mathf.Sin(t * 47f)); // it has heard the train as well
        }
        else { float s = t - Gust; x = 0.06f - 0.9f * s - 3.4f * s * s; spin = 3.92f / r + 2f + 0.10f / r + (0.06f - x) / r * 1.3f; hop = 0.62f * Mathf.Abs(Mathf.Sin(Mathf.Min(s * 3.4f, 40f))) + 0.1f * s; }
        weed.localPosition = new Vector3(x, Floor(x) + r + hop, -4.9f + 0.18f * (4.9f - x));
        weed.localScale = Vector3.one * big;
        weed.localRotation = Quaternion.Euler(0f, 0f, spin * Mathf.Rad2Deg) * Quaternion.Euler(20f, 35f, 0f);

        if (dt > 0f)
        {
            if (t < Hop && t > 0.3f || t > Gust && x > -7f) for (dust += dt * 9f; dust > 1f; dust -= 1f) bits.Puff(new Vector3(x + 0.1f, Floor(x) + 0.05f, weed.localPosition.z), "Dust", 0.05f, 0.24f, 0.7f, new Vector3(-0.5f, 0.25f, 0f), 1.5f);
            // Sand in the wind, and more of it once the train is here
            float near = Part(Pass - 1.2f, Pass, t);
            for (motes += dt * Mix(5f, 40f, near); motes > 1f; motes -= 1f)
                bits.Mote(new Vector3(Random.Range(1.6f, 3.2f) + (near > 0.5f ? 0f : 2.5f), TrainLine.Rail + Random.Range(-0.35f, 1.3f), Random.Range(-9f, -2f)), "Streak", Random.Range(0.006f, 0.014f), near > 0.5f ? new Vector3(0.6f, 0.4f, 17f) : new Vector3(-6.5f, 0.1f, 0.6f), 0.7f);
            if (risen > 0f) for (puffs += dt * 11f; puffs > 1f; puffs -= 1f)
                bits.Puff(trainAt.localPosition + new Vector3(0f, 0.15f, TrainLine.EngineAt + 12.03f), "Smoke", 0.7f, Random.Range(3.6f, 5.2f), 2.6f, new Vector3(Random.Range(-0.7f, 0.2f), Random.Range(3.4f, 4.6f), 13f), 0.25f);
            if (t > Pass - 0.1f && gone < Long + 2f && Random.value < dt * 30f) bits.Puff(new Vector3(Random.Range(0.9f, 1.35f), TrainLine.Rail - 0.12f, Random.Range(-3.4f, 0.2f)), "Dust", 0.04f, Random.Range(0.12f, 0.30f), 0.5f, new Vector3(0.2f, 0.7f, 8f), 1f);
        }

        // The camera lies in the stones. The engine turns its head as it goes by.
        float shake = 0.004f * Part(Called + 1f, Pass - 0.6f, t) + 0.030f * Smooth(Part(Pass - 0.6f, Pass, t)), turned = Smooth(Part(Pass - 0.28f, Pass + 0.42f, t));
        float a = Mix(27f - 2.5f * Part(0f, Pass, t), 90f, turned) * Mathf.Deg2Rad, up = Mix(-0.055f, 0.40f, turned);
        var eye = new Vector3(2.55f, TrainLine.Rail + Mix(0.40f, 0.12f, turned), 0f) + TrainEye.Rattle(t * 3.1f, shake);
        reel.Point(eye, eye + new Vector3(-Mathf.Sin(a), up, -Mathf.Cos(a)) + TrainEye.Rattle(t * 3.7f + 5f, shake * 0.8f), Mix(44f, 60f, turned), new Vector3(-0.13f, 0.055f, -1f).normalized, t);
        for (int i = 0; i < bodies.Length; i++) bodies[i] = new Vector4(0f, -500f, 0f, 0f);
        TrainLook.Set(t, stood, false, new Vector2(99999f, 100000f), Vector4.zero, bodies);
    }

    // ---------------------------------------------------------------- 2 to 4: on the roof

    static readonly int lookX = Shader.PropertyToID("_LookX"), lookY = Shader.PropertyToID("_LookY"), squint = Shader.PropertyToID("_Squint"), blink = Shader.PropertyToID("_Blink"), sun = Shader.PropertyToID("_TrainSun");

    void Duel(float t, float dt)
    {
        ride += dt * TrainLine.Speed;
        Land(ride); Roll(ride);
        trainAt.localPosition = Vector3.zero;
        if (t >= Above) for (int i = 0; i < near.Length; i++) if (near[i].name != "Brush" && near[i].name != "Pole" && Mathf.Abs(near[i].localPosition.x) < 9f) near[i].localScale = Vector3.one * 0.001f; // nothing large under the words
        state.Time = t;
        const float apart = 2.15f;
        stands[0] = new Stand { At = new Vector3(0.10f, 0f, -apart), Face = 0f };
        stands[1] = new Stand { At = new Vector3(-0.10f, 0f, apart), Face = 180f };
        for (int i = 0; i < 2; i++)
        {
            poses[i].Build(i, state, stands[i], stands[1 - i], -1f);
            people[i].Update(poses[i], true, new Vector3(0f, 0f, -6.5f), dt);
            int n = i * 12; var p = poses[i];
            void Stick(Bone a, Bone b, bool whole, float thick) { Vector3 from = p.From[(int)a], to = whole ? p.To[(int)b] : p.From[(int)b]; bodies[n++] = new Vector4(from.x, from.y, from.z, thick); bodies[n++] = new Vector4(to.x, to.y, to.z, 0f); }
            Stick(Bone.Hips, Bone.Neck, false, 0.17f); Stick(Bone.Head, Bone.Head, true, 0.15f);
            Stick(Bone.LegL, Bone.LegL, true, 0.10f); Stick(Bone.ShinL, Bone.FootL, true, 0.08f);
            Stick(Bone.LegR, Bone.LegR, true, 0.10f); Stick(Bone.ShinR, Bone.FootR, true, 0.08f);
        }
        TrainLook.Set(t, ride, false, new Vector2(99999f, 100000f), Vector4.zero, bodies);
        if (t < Above) Eyes(t); else FromAbove(t, dt);
    }

    /// <summary>Eyes, and nothing else. They look, then narrow.</summary>
    void Eyes(float t)
    {
        int who = t < Whip ? 0 : 1;
        float s = t - (who == 0 ? Red : Blue), all = who == 0 ? Whip - Red : Above - Blue;
        var p = poses[who];
        Vector3 up = p.HatTurn * Vector3.up, front = p.HatTurn * Vector3.forward, right = p.HatTurn * Vector3.right, at = p.HatAt + up * 0.021f + front * 0.09f;
        float tight = Smooth(Part(all * 0.36f, all * 0.62f, s)), away = who == 0 ? Smooth(Part(0.35f, 0.5f, s)) * (1f - Smooth(Part(0.85f, 0.98f, s))) : 0f;
        float shut = who == 1 ? Smooth(Part(0.42f, 0.50f, s)) * (1f - Smooth(Part(0.54f, 0.64f, s))) : 0f;
        foreach (var r in folk.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            bool his = r.transform.parent == Body(who);
            r.GetPropertyBlock(block);
            block.SetFloat(lookX, his ? 0.8f * away : 0f); block.SetFloat(lookY, his ? -0.12f * tight : 0f); block.SetFloat(squint, his ? tight : 0f); block.SetFloat(blink, his ? shut : 0f);
            r.SetPropertyBlock(block);
        }
        // A light in each eye
        if (shut < 0.3f)
            foreach (float side in new[] { -1f, 1f })
            {
                var spot = p.HatAt + up * (0.0204f - 0.0038f * tight) + right * (side * 0.0364f + 0.0060f * 0.8f * away + 0.0024f) + front * 0.1060f;
                TrainLook.Draw(Shape.Puff, "Streak", folk, spot, p.HatTurn, Vector3.one * 0.0034f);
            }
        float zoom = Mix(1f, 0.80f, Smooth(s / all)) - 0.05f * tight;
        var eye = at + front * 1.10f + right * (who == 0 ? 0.10f : -0.10f) - up * 0.03f + TrainEye.Rattle(t, 0.0012f);
        reel.Point(eye, at + TrainEye.Rattle(t + 3f, 0.0008f) + up * 0.004f, 6.0f * zoom, (at - eye).normalized, t);
        // Lit from the side, whoever it is
        Shader.SetGlobalVector(sun, (Vector4)((front * 0.55f + right * (who == 0 ? 0.62f : -0.62f) + up * 0.50f).normalized) + new Vector4(0f, 0f, 0f, t));
    }

    Transform Body(int who)
    {
        foreach (Transform k in folk) if (k.name == (who == 0 ? "GunmanRed" : "GunmanBlue")) return k.GetComponentInChildren<SkinnedMeshRenderer>().transform.parent;
        return null;
    }

    /// <summary>Both of them, from the side and up until the camera looks straight down. The train is across the middle of the picture then, with room for a word on each side.</summary>
    void FromAbove(float t, float dt)
    {
        float k = Smooth(Part(Above - 0.5f, Set - 0.1f, t)), on = t - Set;
        float high = Mix(42f, 84f, k) * Mathf.Deg2Rad, off = Mix(6.6f, 12.4f, k) + (on > 0f ? on * 0.10f : 0f);
        var look = new Vector3(Mix(0f, 0.10f, k), Mix(0.7f, 0f, k), 0f);
        float jolt = on > 0f ? 0.05f * Mathf.Exp(-on * 7f) : 0f;
        var eye = look + new Vector3(Mathf.Cos(high), Mathf.Sin(high), 0f) * off + TrainEye.Rattle(t, 0.006f) + TrainEye.Rattle(t * 4f, jolt);
        reel.Point(eye, look + TrainEye.Rattle(t * 4f + 2f, jolt), 40f, new Vector3(-1f, 0f, 0f), t);
        for (motes += dt * 9f; motes > 1f; motes -= 1f)
            bits.Mote(new Vector3(Random.Range(-6f, 6f), Random.Range(-1.5f, 3.0f), Random.Range(9f, 14f)), "Streak", Random.Range(0.012f, 0.026f), new Vector3(Random.Range(-0.6f, 0.3f), 0f, -TrainLine.Speed * 0.85f), 1.1f);
    }
}
