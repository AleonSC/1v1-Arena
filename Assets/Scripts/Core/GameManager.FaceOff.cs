using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// What a match begins with: both players step up to each other, dressed as they are in the living room, until they're nose
/// to nose under a big VS. After that comes the first round's window. Den/Sim/FaceOff.cs has the timing, DenStage.cs the picture.
/// How each of them comes on is theirs to pick, in the wardrobe: see Den/Sim/Entrances.cs.
///
/// The host keeps the clock (phaseTimer). The others run along by themselves in between what they hear, so that it's smooth
/// there too. It can be skipped with the ready button: online that takes both players, on one machine either of them.
/// </summary>
public partial class GameManager
{
    DenStage stage;
    float faceOff; // the clock, as it's shown here

    /// <summary>What they do on their own is different from match to match, and the same on every machine.</summary>
    int FaceSeed => Online ? party.Guests[Make.Seats[0]].Match * 7 + Make.Seats[0] : facings;
    int facings;

    /// <summary>How each of them comes on, and with that how long all of it takes and where we are.</summary>
    Entrance Comes(int side) => worn[Make.Seats[side]].Comes;
    float WholeFaceOff => FaceOff.Whole(Comes(0), Comes(1));
    float whole; // what that was when the host last looked
    FaceMoment Facing(float seconds) => FaceOff.When(seconds, Comes(0), Comes(1));

    void OpenFaceOff()
    {
        ready[0] = ready[1] = dares[0] = dares[1] = false;
        if (Bot.Active) ready[1] = true;
        phase = Phase.FaceOff;
        phaseTimer = whole = WholeFaceOff;
        faceOff = 0f;
        facings = Random.Range(0, 1 << 16);
    }

    // ------------------------------------------------------------------ in front of the mirror

    float rehearsal; // seconds since the entrance that's picked in the wardrobe began over
    int rehearsals;  // how often it has been shown: it's only to be heard once
    Entrance rehearsed;

    /// <summary>Whoever is at the wardrobe sees the entrance they're about to pick, again and again.</summary>
    bool Rehearsing => InDen && shot == DenRoom.Shot.Wardrobe && (Wear)wearRow == Wear.Entrance;

    void StepRehearsal(float dt)
    {
        den.Covered = Rehearsing;
        if (!Rehearsing) { rehearsals = -1; return; }
        if (stage == null) { stage = new DenStage(); dt = 0f; }
        var e = trying.Comes;
        float was = rehearsal;
        if (rehearsals < 0 || e != rehearsed) { rehearsed = e; rehearsals = 0; rehearsal = 0f; was = -1f; }
        else if ((rehearsal += Mathf.Min(dt, 0.05f)) >= Entrances.Long(e) + 0.15f) { rehearsals++; rehearsal = 0f; }
        // As the one on the right, next to the list.
        stage.Dress(1, trying);
        stage.OnTop = true;
        stage.Step(Rehearsed, rehearsals, e, e, Time.unscaledTime);
        if (rehearsals == 0) EntranceSounds(e, was, rehearsal, 1f);
    }

    FaceMoment Rehearsed => new FaceMoment { T = Mathf.Min(FaceOff.Blue + rehearsal, FaceOff.March - 0.001f), Does = rehearsed, Clock = rehearsal };

    void DrawRehearsal(float w, float h)
    {
        if (stage == null || !stage.Shown) return;
        var all = new Rect(0f, 0f, w, h);
        UI.Vignette(all, UI.Alpha(Pixel.Ink, 0.55f));
        if (stage.Flash > 0.01f) UI.Fill(all, new Color(1f, 0.98f, 0.95f, stage.Flash * 0.85f));
        if (Rehearsed.Dark > 0f) UI.Fill(all, new Color(0f, 0f, 0f, Rehearsed.Dark));
    }

    // ------------------------------------------------------------------ before a match

    void CloseFaceOff()
    {
        if (stage != null) stage.Shown = false;
    }

    /// <summary>The host's part, and that of a match on one machine.</summary>
    void TickFaceOff()
    {
        phaseTimer -= Mathf.Min(Time.deltaTime, 0.05f); // getting the stage ready takes a moment: nothing is missed by it
        if (whole != WholeFaceOff) { phaseTimer += WholeFaceOff - whole; whole = WholeFaceOff; } // word of what they picked came late
        float t = Facing(whole - phaseTimer).T;
        for (int p = 0; p < 2; p++)
        {
            if (ready[p] || t < FaceOff.Deaf || t >= FaceOff.Out || !Controls.ActionPressed(p)) continue;
            ready[p] = true;
            if (!Online) ready[1 - p] = true;
            Sfx.Play(Sound.Click, 0.6f);
        }
        if (ready[0] && ready[1] && t < FaceOff.Out) phaseTimer = FaceOff.Total - FaceOff.Out;
        if (phaseTimer > 0f) return;
        CloseFaceOff();
        NextRound(); // building its world takes a moment too, but it's dark
    }

    /// <summary>Every frame, on every machine that sees it.</summary>
    void StepFaceOff(float dt)
    {
        float was = faceOff, now = WholeFaceOff - phaseTimer;
        if (!IsClient) faceOff = now;
        else
        {
            if (!Paused && now > 0f) faceOff += dt;
            faceOff = Mathf.Abs(now - faceOff) > 0.3f ? now : Mathf.MoveTowards(faceOff, now, dt * 0.25f);
        }
        if (stage == null) stage = new DenStage();
        for (int side = 0; side < 2; side++) stage.Dress(side, worn[Make.Seats[side]]);
        stage.OnTop = false;
        stage.Step(Facing(faceOff), FaceSeed, Comes(0), Comes(1), faceOff);
        if (faceOff > was && faceOff - was < 0.3f) FaceOffSounds(was, faceOff);
    }

    /// <summary>
    /// What's to be heard between two moments. All of it goes through here, so that no two things at once are loud: the whole of it
    /// is meant to sit under what a round sounds like, not over it.
    /// </summary>
    void FaceOffSounds(float from, float to)
    {
        float blue = FaceOff.Blue + FaceOff.Extra(Comes(0)), march = blue + FaceOff.March - FaceOff.Blue + FaceOff.Extra(Comes(1)), clash = march + FaceOff.Clash - FaceOff.March;
        void At(float t, Sound s, float volume, float pitch) { if (from < t && t <= to) Sfx.PlayLocal(s, volume, pitch); }
        EntranceSounds(Comes(0), from - FaceOff.Red, to - FaceOff.Red, 1f);
        EntranceSounds(Comes(1), from - blue, to - blue, 0.92f);
        At(march, Sound.FaceWhoosh, 0.30f, 0.80f);
        for (int i = 0; i < 4; i++) At(clash - 0.80f + i * 0.255f, Sound.FaceStep, 0.22f + 0.03f * i, 0.94f + 0.04f * i);
        At(clash, Sound.FaceBoom, 0.50f, 0.85f);
        At(clash + 0.02f, Sound.Sizzle, 0.07f, 1.1f);
        for (int i = 0; i < 3; i++) At(clash + 0.85f + i * 0.62f, Sound.Heart, 0.26f, 1f + 0.06f * i);
    }

    /// <summary>The same for somebody by themselves, in seconds since they came on. pitch: the two of them aren't quite the same.</summary>
    static void EntranceSounds(Entrance e, float from, float to, float pitch)
    {
        void At(float t, Sound s, float volume, float higher = 1f) { if (from < t && t <= to) Sfx.PlayLocal(s, volume, pitch * higher); }
        switch (e)
        {
            case Entrance.Classic:
                At(0f, Sound.FaceBoom, 0.30f, 1.15f);
                At(0.03f, Sound.FaceWhoosh, 0.24f);
                break;
            case Entrance.Landing:
                At(0.02f, Sound.FaceWhoosh, 0.26f, 0.75f);
                At(Entrances.Hit, Sound.FaceBoom, 0.46f, 0.92f);
                At(Entrances.Hit + 0.02f, Sound.Crumble, 0.11f, 0.8f);
                At(Entrances.GetUp + 0.12f, Sound.FaceWhoosh, 0.12f, 1.3f);
                break;
            case Entrance.Moonwalk:
                for (int i = 0; i < 6; i++)
                {
                    float beat = i * Entrances.Beat + 0.02f;
                    At(beat, Sound.FaceKick, 0.30f);
                    At(beat + Entrances.Beat * 0.5f, Sound.FaceHat, 0.16f);
                    At(beat, Sound.FaceBass, 0.26f, i % 4 == 2 ? 1.189f : i % 4 == 3 ? 0.891f : 1f);
                    At(beat + Entrances.Beat * 0.75f, Sound.FaceBass, 0.17f, i % 4 == 1 ? 1.189f : 1f);
                }
                At(Entrances.Spin, Sound.FaceWhoosh, 0.22f, 1.35f);
                At(Entrances.Toes, Sound.FaceSpark, 0.20f);
                break;
            case Entrance.Kickflip:
                At(0f, Sound.FaceWheels, 0.24f);
                At(Entrances.Pop, Sound.FaceTock, 0.34f, 1.15f);
                At(Entrances.Pop + 0.08f, Sound.FaceWhoosh, 0.16f, 1.5f);
                At(Entrances.Land, Sound.FaceTock, 0.40f, 0.85f);
                At(Entrances.Land + 0.02f, Sound.FaceWheels, 0.18f, 1.3f);
                At(Entrances.Catch, Sound.FaceTock, 0.24f, 1.4f);
                break;
            case Entrance.PowerUp:
                At(Entrances.Burst - 1.40f, Sound.FaceCharge, 0.34f);
                At(Entrances.Burst, Sound.FaceBoom, 0.38f, 0.80f);
                At(Entrances.Burst + 0.01f, Sound.FaceWhoosh, 0.28f, 0.7f);
                At(Entrances.Burst + 0.55f, Sound.Sizzle, 0.05f, 1.3f);
                break;
            case Entrance.Ninja:
                At(Entrances.Puff, Sound.FacePuff, 0.30f);
                At(Entrances.Puff + 0.30f, Sound.FaceTock, 0.12f, 1.9f);
                At(Entrances.Gone, Sound.FacePuff, 0.28f, 1.1f);
                At(Entrances.Back, Sound.FacePuff, 0.22f, 0.9f);
                At(Entrances.Back + 0.06f, Sound.FaceWhoosh, 0.22f, 1.5f);
                At(Entrances.Down, Sound.FaceStep, 0.36f, 0.95f);
                At(Entrances.Down + 0.44f, Sound.FaceSpark, 0.16f, 1.25f);
                break;
            case Entrance.Encore:
                At(0.02f, Sound.FaceLick, 0.26f);
                At(Entrances.Risen + 0.06f, Sound.FaceWhoosh, 0.14f, 1.1f);
                At(Entrances.Chord, Sound.FaceChord, 0.36f);
                At(Entrances.Chord, Sound.FaceKick, 0.30f);
                break;
        }
    }

    void DrawFaceOff(float w, float h)
    {
        FaceOffHud.Name Side(int side) => new FaceOffHud.Name
        {
            Who = Make.PlayerName(side).ToUpper(),
            Tag = Bot.Active && side == 1 ? Difficulties[difficulty].ToUpper() : !NetSession.Watching && LocalPlayer == side ? "YOU" : null,
        };
        FaceMoment now = Facing(faceOff);
        FaceOffHud.Draw(now, stage != null ? stage.Flash : 0f, w, h, stage != null ? stage.Middle / UI.Scale : new Vector2(w / 2f, h * 0.4f), Side(0), Side(1), RoundsToWin);
        if (now.T < FaceOff.Deaf || now.T >= FaceOff.Out || NetSession.Watching || menuOpen) return;
        int me = IsClient ? 1 : 0;
        var hint = new Rect(w - 660f, h - 50f, 640f, 38f);
        if (Online && ready[me]) UI.Pixels(hint, $"Waiting for {Make.PlayerName(1 - me)} to skip too", 28, Pixel.Mist, TextAnchor.MiddleRight);
        else UI.Pixels(hint, (Online && ready[1 - me] ? Make.PlayerName(1 - me) + " wants to skip  ·  " : "") + (Controls.Pads > 0 ? "A or Space: skip" : "Space: skip"), 28, Pixel.Mist, TextAnchor.MiddleRight);
    }
}
