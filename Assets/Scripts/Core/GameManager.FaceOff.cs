using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// What a match begins with: both players step up to each other, dressed as they are in the living room, until they're nose
/// to nose under a big VS. After that comes the first round's window. Den/Sim/FaceOff.cs has the timing, DenStage.cs the picture.
///
/// The host keeps the clock (phaseTimer). The others run along by themselves in between what they hear, so that it's smooth
/// there too. It can be skipped with the ready button: online that takes both players, on one machine either of them.
/// </summary>
public partial class GameManager
{
    DenStage stage;
    float faceOff; // the clock, as it's shown here

    /// <summary>What a player of this match has on, for games in which they play themselves.</summary>
    public static Outfit Wearing(int player) => Instance != null ? Instance.worn[Make.Seats[player]] : Locker.First(player);

    /// <summary>What they do on their own is different from match to match, and the same on every machine.</summary>
    int FaceSeed => Online ? party.Guests[Make.Seats[0]].Match * 7 + Make.Seats[0] : facings;
    int facings;

    void OpenFaceOff()
    {
        ready[0] = ready[1] = dares[0] = dares[1] = false;
        if (Bot.Active) ready[1] = true;
        phase = Phase.FaceOff;
        phaseTimer = FaceOff.Total;
        faceOff = 0f;
        facings = Random.Range(0, 1 << 16);
    }

    void CloseFaceOff()
    {
        if (stage != null) stage.Shown = false;
    }

    /// <summary>The host's part, and that of a match on one machine.</summary>
    void TickFaceOff()
    {
        phaseTimer -= Mathf.Min(Time.deltaTime, 0.05f); // getting the stage ready takes a moment: nothing is missed by it
        float t = FaceOff.Total - phaseTimer;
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
        float was = faceOff, now = FaceOff.Total - phaseTimer;
        if (!IsClient) faceOff = now;
        else
        {
            if (!Paused && now > 0f) faceOff += dt;
            faceOff = Mathf.Abs(now - faceOff) > 0.3f ? now : Mathf.MoveTowards(faceOff, now, dt * 0.25f);
        }
        if (stage == null) stage = new DenStage();
        for (int side = 0; side < 2; side++) stage.Dress(side, worn[Make.Seats[side]]);
        stage.Step(faceOff, FaceSeed);
        if (faceOff > was && faceOff - was < 0.3f) FaceOffSounds(was, faceOff);
    }

    /// <summary>What's to be heard between two moments.</summary>
    static void FaceOffSounds(float from, float to)
    {
        void At(float t, Sound s, float volume, float pitch) { if (from < t && t <= to) Sfx.PlayLocal(s, volume, pitch); }
        At(FaceOff.Red, Sound.Cannon, 0.7f, 1.25f);
        At(FaceOff.Red + 0.03f, Sound.Dash, 0.6f, 0.8f);
        At(FaceOff.Blue, Sound.Cannon, 0.7f, 1.1f);
        At(FaceOff.Blue + 0.03f, Sound.Dash, 0.6f, 0.7f);
        At(FaceOff.March, Sound.Dash, 0.7f, 0.6f);
        At(FaceOff.Clash - 0.86f, Sound.SunderRise, 0.8f, 1f); // it's this long
        for (int i = 0; i < 4; i++) At(FaceOff.Clash - 0.80f + i * 0.255f, Sound.StoneHit, 0.45f, 0.8f + 0.05f * i);
        At(FaceOff.Clash, Sound.Thunder, 1f, 0.9f);
        At(FaceOff.Clash, Sound.Cannon, 1f, 0.75f);
        At(FaceOff.Clash + 0.10f, Sound.Clash, 0.9f, 0.7f);
        for (int i = 0; i < 3; i++) At(FaceOff.Clash + 0.85f + i * 0.62f, Sound.Heart, 0.9f, 1f + 0.06f * i);
        At(FaceOff.Clash + 0.5f, Sound.Sizzle, 0.25f, 1.1f);
    }

    void DrawFaceOff(float w, float h)
    {
        FaceOffHud.Name Side(int side) => new FaceOffHud.Name
        {
            Who = Make.PlayerName(side).ToUpper(),
            Tag = Bot.Active && side == 1 ? Difficulties[difficulty].ToUpper() : !NetSession.Watching && LocalPlayer == side ? "YOU" : null,
        };
        FaceOffHud.Draw(faceOff, w, h, stage != null ? stage.Middle / UI.Scale : new Vector2(w / 2f, h * 0.4f), Side(0), Side(1), RoundsToWin);
        if (faceOff < FaceOff.Deaf || faceOff >= FaceOff.Out || NetSession.Watching || menuOpen) return;
        int me = IsClient ? 1 : 0;
        var hint = new Rect(w - 660f, h - 50f, 640f, 38f);
        if (Online && ready[me]) UI.Pixels(hint, $"Waiting for {Make.PlayerName(1 - me)} to skip too", 28, Pixel.Mist, TextAnchor.MiddleRight);
        else UI.Pixels(hint, (Online && ready[1 - me] ? Make.PlayerName(1 - me) + " wants to skip  ·  " : "") + (Controls.Pads > 0 ? "A or Space: skip" : "Space: skip"), 28, Pixel.Mist, TextAnchor.MiddleRight);
    }
}
