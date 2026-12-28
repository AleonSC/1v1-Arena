using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A tour of the games, to film them for people who haven't played any yet: every game that has no shots gets a bit of a round
/// against the bot, one after another. Nobody has to touch anything, but it looks better if somebody plays along. It's no match:
/// there are no points, no money and nothing to unlock. Assets/Editor/TvMenu.cs starts it, and puts the shots into the game after.
/// </summary>
public partial class GameManager
{
    /// <summary>One is on. To leave it, leave the match.</summary>
    public static bool Touring { get; private set; }

    const float TourReads = 3f, TourPlays = 15f, TourLast = 0.7f; // seconds for the window before a round, for the round, and after somebody has won it
    readonly Queue<Type> toFilm = new Queue<Type>();
    float tourTime;

    /// <summary>Returns how many games it goes to. None if it can't begin: not from a match, nor online.</summary>
    public int StartTour()
    {
        if (Touring || !InDen || Online) return 0;
        toFilm.Clear();
        foreach (var type in ScenarioTypes) if (!Highlights.HasShots(type.Name)) toFilm.Enqueue(type);
        int games = toFilm.Count;
        if (games == 0) return 0;
        EndMatch();
        Touring = Bot.Active = true;
        Bot.Skill = 0.5f;
        NextStop();
        return games;
    }

    void NextStop()
    {
        DestroyCurrent();
        tourTime = 0f;
        if (toFilm.Count > 0) { round++; Stage(toFilm.Dequeue()); others = false; return; }
        EndMatch();
        phase = Phase.Menu; // the last film is kept at the end of this frame
    }

    /// <summary>Called every frame that nothing is paused, before the match goes on.</summary>
    void StepTour()
    {
        if (!Touring) return;
        if (InDen) { Touring = false; toFilm.Clear(); return; } // done, or they've left
        tourTime += Time.unscaledDeltaTime;
        if (phase == Phase.Briefing && tourTime > TourReads) ready[0] = true;
        if (phase != Phase.Playing) { if (phase == Phase.Countdown) tourTime = 0f; return; }
        if (current.HasResult) tourTime = Mathf.Max(tourTime, TourPlays);
        if (tourTime > TourPlays + (current.HasResult ? TourLast : 0f)) NextStop();
    }
}
