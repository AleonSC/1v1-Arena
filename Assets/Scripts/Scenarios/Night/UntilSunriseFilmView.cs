using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Puts UntilSunriseFilm on screen before the round: in the graveyard that is already there, with doubles of the two, a bear trap and a
/// camera of its own. Throws the lightning, thins the mist high up, plays its sound (UntilSunriseFilmSound) and paints the name of the
/// game. All of it hangs on a thing of its own, not under the scenario, so nothing of it is sent online: each machine films for itself.
/// </summary>
public sealed class UntilSunriseFilmView
{
    /// <summary>The shots are framed for a screen this wide.</summary>
    const float Framed = 16f / 9f;
    const float Loud = 0.85f;
    const int Tracks = 24;

    static Task<UntilSunriseFilmSound> mixing;
    static readonly AudioClip[] clips = new AudioClip[2];

    readonly GameObject set; // everything the film brought along
    readonly int me;
    readonly Camera cam;
    readonly Survivor prey;
    readonly NightMonster hunter;
    readonly Transform holds, dropped, trap, jawA, jawB;
    readonly Light torchlight, bolt, lamp;
    readonly GameObject[] tracks = new GameObject[Tracks];
    readonly Material[] glow = new Material[Tracks];
    AudioSource[] sound;
    float last = -1f, stopped, thick, light = 1f;

    /// <summary>Call while the briefing is up: the sound takes a moment to make.</summary>
    public static void Prepare() => mixing ??= Task.Run(UntilSunriseFilmSound.Make);

    /// <param name="survivor">Which player is the survivor this round: the other one is the monster.</param>
    /// <param name="viewer">Who sits at this machine.</param>
    /// <param name="turn">Degrees the yard is turned.</param>
    public UntilSunriseFilmView(int survivor, int viewer, float turn)
    {
        Prepare();
        me = viewer;
        set = new GameObject("Until Sunrise film");
        var root = set.transform;
        root.localRotation = Quaternion.Euler(0f, turn, 0f);

        prey = Survivor.Double(root, survivor);
        hunter = NightMonster.Double(root, 1 - survivor);

        cam = Make.Cam(root, "Film camera", Graveyard.NightSky);
        var glass = cam.GetComponent<PostFx>(); // it's all seen as an old film, like the game itself
        glass.enabled = false;
        Object.Destroy(glass);
        cam.gameObject.AddComponent<NightFilm>().Player = me;
        cam.depth = 5f;
        cam.nearClipPlane = 0.1f;
        cam.depthTextureMode = DepthTextureMode.Depth;
        cam.cullingMask = ~(1 << Make.PrivateLayer(0) | 1 << Make.PrivateLayer(1)); // nobody's secrets

        holds = NightActor.Pivot(root, Vector3.zero, "Torch"); // the survivor's flashlight goes with them when the camera leaves their eyes
        torchlight = Make.Spot(holds, new Vector3(0.25f, -0.18f, 0.35f), Color.white, 40f, 60f, 1.3f);
        dropped = NightModels.Add(NightModels.Id.DroppedTorch, root, Vector3.zero, Color.white, 0.4f).transform; // all that's left of them
        Looks.Glow(dropped, new Vector3(0f, 0f, 0.25f), 0.5f, Color.white, "TorchGlow");
        dropped.gameObject.SetActive(false);
        bolt = Make.Sun(root, Color.white, 0f, Vector3.zero);
        bolt.transform.localRotation = Quaternion.Euler(58f, 25f, 0f);
        bolt.enabled = false;
        lamp = Make.Lamp(root, Vector3.zero, Color.white, 6f, 0f);

        trap = NightActor.Pivot(root, UntilSunriseFilm.TrapAt, "Film trap");
        trap.localRotation = Quaternion.Euler(0f, 90f, 0f);
        NightTrap.BearModel(trap, out jawA, out jawB);
        NightModels.Add(NightModels.Id.BearChain, trap, Vector3.zero, Color.white, 0.5f, 0.55f);
        trap.gameObject.SetActive(false);

        for (int i = 0; i < Tracks; i++)
        {
            var go = tracks[i] = NightModels.Add(NightModels.Id.Footprint, root, Vector3.zero, Color.white, look: Looks.Kind.Unlit);
            go.transform.localScale = Vector3.one * 0.46f;
            go.transform.localRotation = Quaternion.Euler(0f, -90f, 0f); // the way they run
            glow[i] = go.GetComponent<Renderer>().material;
            go.SetActive(false);
        }
    }

    /// <summary>The picture and the sound `at` seconds into the film. Call every frame.</summary>
    public void Show(float at, float dt)
    {
        var p = UntilSunriseFilm.Prey(at);
        var h = UntilSunriseFilm.Hunter(at);
        var shot = UntilSunriseFilm.Filmed(at);

        if (last >= 0f && last < UntilSunriseFilm.Pull && at >= UntilSunriseFilm.Pull) // nothing of the leap hangs on in the air
            foreach (var spark in set.GetComponentsInChildren<FxParticle>()) spark.Recycle();

        bool gone = at >= UntilSunriseFilm.Pull; // it got them
        prey.gameObject.SetActive(!gone);
        prey.Act(p.At, p.Yaw, p.Run, UntilSunriseFilm.Strides(false, at));
        prey.LookBack(UntilSunriseFilm.LookBack(at));
        if (!gone) prey.Breathe(dt, at >= UntilSunriseFilm.Hunt && at < UntilSunriseFilm.Trap ? 0.8f : 0.2f, set.transform, 0);

        bool caught = at >= UntilSunriseFilm.Snap, lunging = UntilSunriseFilm.Lunging(at); // out of the trap, for that one shot
        float swipe = at - UntilSunriseFilm.Swipe;
        hunter.Act(h.At, h.Yaw, h.Run, UntilSunriseFilm.Strides(true, at), caught && !lunging, UntilSunriseFilm.Snarl(at), swipe < 0f ? 9f : swipe, 7f, lunging && at >= UntilSunriseFilm.Pounce);
        var eyes = hunter.Sight(shot.Inside);
        float howl = UntilSunriseFilm.Howl(at);
        if (howl > 0f) hunter.Howl(howl, Mathf.Sin(at * 31f));
        hunter.Haunt(dt, 0f, 0f, set.transform, 0);

        var turned = prey.transform.localRotation;
        holds.localPosition = p.At + Vector3.up * 0.55f + turned * Vector3.forward * 0.25f;
        holds.localRotation = turned * Quaternion.Euler(8f, 0f, 0f);
        if (lunging) holds.localRotation = turned * Quaternion.Euler(-5f, UntilSunriseFilm.LookBack(at), 0f); // on what's coming
        bool lurking = lunging && at < UntilSunriseFilm.Pounce; // nearly out, until it leaps: only its eyes to be seen
        torchlight.intensity = lurking ? 0.1f : lunging ? 0.9f : 1.3f;
        hunter.Glow(lurking ? 0.15f : 1f);
        dropped.gameObject.SetActive(gone);
        if (gone)
        {
            // Still on, on the ground where they stood, rocking to a stop.
            float since = at - UntilSunriseFilm.Pull, rock = Mathf.Exp(-since * 2.2f) * Mathf.Cos(since * 7f);
            dropped.localPosition = p.At + new Vector3(0.1f, -0.95f, 0.1f);
            dropped.localRotation = Quaternion.Euler(0f, -40f + 30f * rock, 0f);
            holds.localRotation = dropped.localRotation * Quaternion.Euler(14f, 0f, 0f); // the beam, lifted a little so that it shows on the ground
            holds.localPosition = dropped.localPosition + dropped.localRotation * new Vector3(0f, 0.35f, 0.23f) - holds.localRotation * torchlight.transform.localPosition;
        }

        // Its flashlight shows from in front, and flares as the camera comes down on it.
        var torch = prey.TorchGlow;
        torch.gameObject.SetActive(at < UntilSunriseFilm.Face);
        float flare = at >= UntilSunriseFilm.Build - 1f && at < UntilSunriseFilm.Face ? 1f - UntilSunriseFilm.Through(UntilSunriseFilm.Face - 1.2f, UntilSunriseFilm.Face - 0.2f, at) : 0f;
        torch.localScale = Vector3.one * (1.1f + 2.6f * flare);

        trap.gameObject.SetActive(at >= UntilSunriseFilm.Trap && at < UntilSunriseFilm.Far);
        float shut = UntilSunriseFilm.Through(UntilSunriseFilm.Snap, UntilSunriseFilm.Snap + 0.06f, at);
        jawA.localRotation = Quaternion.Euler(-82f * shut, 0f, 0f);
        jawB.localRotation = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(-82f * shut, 0f, 0f);
        if (last >= 0f && last < UntilSunriseFilm.Snap && caught) Snap();

        for (int i = 0; i < Tracks; i++)
        {
            float bright = UntilSunriseFilm.Track(i, at, out var where);
            tracks[i].SetActive(bright > 0f);
            tracks[i].transform.localPosition = where;
            glow[i].color = UI.Alpha(Color.white, bright);
        }

        Point(shot, eyes);
        Air(at, shot);
        Hear(at);
        last = at;
    }

    /// <summary>The camera.</summary>
    void Point(UntilSunriseFilm.Shot shot, Transform eyes)
    {
        float fov = shot.Fov, aspect = cam.aspect;
        if (aspect < Framed) fov = 2f * Mathf.Atan(Mathf.Tan(fov * Mathf.Deg2Rad * 0.5f) * Framed / aspect) * Mathf.Rad2Deg; // a narrower screen sees more
        cam.fieldOfView = fov;
        var roll = Quaternion.Euler(0f, 0f, shot.Roll);
        if (shot.Inside) cam.transform.SetPositionAndRotation(eyes.position + set.transform.rotation * shot.Eye, eyes.rotation * roll);
        else
        {
            cam.transform.localPosition = shot.Eye;
            cam.transform.localRotation = Quaternion.LookRotation(shot.To - shot.Eye) * roll;
        }
    }

    /// <summary>The sky, the lamps and the film itself.</summary>
    void Air(float at, UntilSunriseFilm.Shot shot)
    {
        float high = Mathf.Clamp01((cam.transform.position.y - 2.5f) / 22f), flash = UntilSunriseFilm.Flash(at, !NightFilm.Flicker);
        // High up there has to be less mist, or there's nothing but mist.
        thick = Mathf.Lerp(0.045f, 0.0075f, Mathf.Sqrt(high));
        Graveyard.Air(0f, 1f + flash * 0.9f + high * 0.25f, at < UntilSunriseFilm.Face ? Mathf.Lerp(0.45f, 1.3f, flash) : 1f, thick);
        cam.backgroundColor = RenderSettings.fogColor;

        bolt.intensity = Mathf.Max(2.3f * flash, at >= UntilSunriseFilm.Pull ? 0.55f * high : 0f); // and a little more moon over the whole yard at the end
        bolt.enabled = bolt.intensity > 0.02f;
        lamp.transform.localPosition = shot.LightAt;
        lamp.range = shot.Range;
        lamp.intensity = shot.Power;
        lamp.enabled = shot.Power > 0f;

        var mood = UntilSunriseFilm.Mood(at, flash, high);
        light = mood.Light;
        NightFilm.Set(me, mood);
    }

    /// <summary>Sparks and dirt where the jaws meet. (Not NightTrap's: those are made to be seen from much further off.)</summary>
    void Snap()
    {
        var root = set.transform;
        var at = root.TransformPoint(UntilSunriseFilm.TrapAt + Vector3.up * 0.25f);
        Fx.Sparks(root, at, Color.white, 26, 4.5f, 0.035f, 0.45f, 10f);
        for (int i = 0; i < 8; i++)
            Fx.Smoke(root, at, new Color(0.3f, 0.28f, 0.25f, 0.3f), 0.22f, 0.8f, 0.9f, Quaternion.Euler(0f, i * 45f, 0f) * new Vector3(1.8f, 0.35f, 0f), 3f);
    }

    /// <summary>Keeps the sound in step with the picture, and stops it while that stands still.</summary>
    void Hear(float at)
    {
        if (!mixing.IsCompleted || mixing.IsFaulted) return;
        if (sound == null)
        {
            sound = new AudioSource[2];
            for (int i = 0; i < 2; i++)
            {
                var data = i == 0 ? mixing.Result.Music : mixing.Result.Sounds;
                if (clips[i] == null)
                {
                    clips[i] = AudioClip.Create("Until Sunrise film " + i, data.Length / 2, 2, UntilSunriseFilmSound.Rate, false);
                    clips[i].SetData(data, 0);
                    clips[i].hideFlags = HideFlags.DontUnloadUnusedAsset;
                }
                var s = sound[i] = set.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                s.clip = clips[i];
            }
        }
        stopped = at > last + 1e-4f ? 0f : stopped + Time.unscaledDeltaTime;
        bool still = Time.timeScale <= 0f || stopped > 0.15f;
        for (int i = 0; i < 2; i++)
        {
            var s = sound[i];
            s.volume = Loud * (i == 0 ? Sfx.MusicVolume : Sfx.Volume);
            if (still || at >= s.clip.length - 0.05f) { if (s.isPlaying) s.Pause(); }
            else if (!s.isPlaying) { s.time = at; s.Play(); }
            else if (Mathf.Abs(s.time - at) > 0.2f) s.time = at;
        }
    }

    /// <summary>The name of the game. From OnGUI, in UI's coordinates.</summary>
    public void Draw(float at)
    {
        if (Event.current.type != EventType.Repaint) return;
        // On a machine that can't run the film, the dark is painted on.
        if (!NightFilm.Works && light < 1f) UI.Fill(new Rect(0f, 0f, UI.W, UI.H), new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(light)));
        const float title = UntilSunriseFilm.Title, end = UntilSunriseFilm.Seconds;
        float on = UntilSunriseFilm.Through(title, title + 0.12f, at) * (1f - UntilSunriseFilm.Through(end - 0.8f, end - 0.15f, at));
        if (on <= 0f || !NightFilm.Print(true)) return;
        // Slammed on with the last bolt, and then ever so slowly nearer.
        NightHud.Title("Until Sunrise", 215f * (1f + 0.12f * Mathf.Exp(-(at - title) * 9f) + 0.012f * (at - title)), on);
        NightFilm.Printed();
    }

    /// <summary>It's over, or was skipped, or the round is gone.</summary>
    public void Close()
    {
        if (sound != null)
            foreach (var s in sound)
                if (s != null) s.Stop();
        // The night as it was, unless somebody else has since set their own.
        if (Mathf.Approximately(RenderSettings.fogDensity, thick)) Graveyard.Air(0f);
        if (set != null) Object.Destroy(set);
    }
}
