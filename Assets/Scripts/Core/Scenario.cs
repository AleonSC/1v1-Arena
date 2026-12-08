using UnityEngine;

/// <summary>
/// Base class for every 1v1 scenario (one round of the match).
///
/// To add a new scenario:
///   1. Create a class that inherits Scenario.
///   2. Build its world (cameras, lights, players...) in BuildWorld(), parented under `transform`
///      so everything is cleaned up automatically when the round ends.
///   3. Only let players act while IsPlaying is true.
///   4. Call DeclareWinner(0 or 1) when someone wins, or DeclareWinner(-1) for a draw.
///   5. Add the type to GameManager.ScenarioTypes.
/// </summary>
public abstract class Scenario : MonoBehaviour
{
    public abstract string Title { get; }
    public abstract string Instructions { get; }
    public abstract string ControlsHint { get; }
    public virtual float TimeLimit => 60f;

    public bool IsPlaying { get; private set; }
    public float TimeLeft { get; private set; }
    public float Elapsed => TimeLimit - TimeLeft;
    /// <summary>0..1 progress through the round's time limit.</summary>
    public float Progress => Mathf.Clamp01(Elapsed / TimeLimit);

    public bool HasResult { get; private set; }
    /// <summary>0 = Player 1, 1 = Player 2, -1 = draw.</summary>
    public int Result { get; private set; } = -1;

    /// <summary>Create the scenario's world. Called once, before the intro countdown.</summary>
    public abstract void BuildWorld();

    /// <summary>Called every frame while the round is live.</summary>
    protected virtual void Tick() { }

    /// <summary>Who wins when the timer runs out. Default: draw.</summary>
    protected virtual int DecideOnTimeout() => -1;

    public void StartRound()
    {
        TimeLeft = TimeLimit;
        IsPlaying = true;
    }

    protected void DeclareWinner(int player)
    {
        if (!IsPlaying) return;
        IsPlaying = false;
        Result = player;
        HasResult = true;
    }

    protected virtual void Update()
    {
        if (!IsPlaying) return;
        TimeLeft = Mathf.Max(0f, TimeLeft - Time.deltaTime);
        Tick();
        if (IsPlaying && TimeLeft <= 0f) DeclareWinner(DecideOnTimeout());
    }
}
