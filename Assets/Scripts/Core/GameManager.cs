using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs the match: picks a scenario, shows an intro, plays the round, awards the point,
/// then moves on to a different scenario until someone reaches RoundsToWin.
/// Created automatically when you press Play (see Bootstrap below) — no scene setup needed.
/// </summary>
public class GameManager : MonoBehaviour
{
    // ---- Register scenarios here ----
    static readonly Type[] ScenarioTypes =
    {
        typeof(ZombieSurvival),
        typeof(CrownClimb),
        typeof(SumoRing),
    };

    public int RoundsToWin = 3;
    public float IntroSeconds = 4f;
    public float ResultSeconds = 3f;

    public static GameManager Instance { get; private set; }
    public readonly int[] Scores = new int[2];

    enum Phase { Intro, Playing, Result, MatchOver }
    Phase phase;
    float phaseTimer;
    int round;
    int lastResult;
    Scenario current;
    Type lastType;
    readonly List<Type> deck = new List<Type>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        new GameObject("GameManager").AddComponent<GameManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        // Scenarios bring their own cameras and lights; switch off whatever the scene had.
        foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None)) cam.gameObject.SetActive(false);
        foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None)) light.gameObject.SetActive(false);

        // Backdrop camera so the screen isn't empty between rounds.
        var backdrop = gameObject.AddComponent<Camera>();
        backdrop.clearFlags = CameraClearFlags.SolidColor;
        backdrop.backgroundColor = new Color(0.08f, 0.08f, 0.1f);
        backdrop.cullingMask = 0;
        backdrop.depth = -100;
        gameObject.AddComponent<AudioListener>();
    }

    void Start() => NextRound();

    void Update()
    {
        switch (phase)
        {
            case Phase.Intro:
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f) { phase = Phase.Playing; current.StartRound(); }
                break;

            case Phase.Playing:
                if (current.HasResult)
                {
                    lastResult = current.Result;
                    if (lastResult >= 0) Scores[lastResult]++;
                    phase = Phase.Result;
                    phaseTimer = ResultSeconds;
                }
                break;

            case Phase.Result:
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f)
                {
                    Destroy(current.gameObject);
                    current = null;
                    if (Mathf.Max(Scores[0], Scores[1]) >= RoundsToWin) { phase = Phase.MatchOver; phaseTimer = 1f; }
                    else NextRound();
                }
                break;

            case Phase.MatchOver:
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f && (Controls.ActionPressed(0) || Controls.ActionPressed(1)))
                {
                    Scores[0] = Scores[1] = 0;
                    round = 0;
                    NextRound();
                }
                break;
        }
    }

    void NextRound()
    {
        round++;
        var type = DrawScenario();
        lastType = type;
        var go = new GameObject("Scenario: " + type.Name);
        current = (Scenario)go.AddComponent(type);
        current.BuildWorld();
        phase = Phase.Intro;
        phaseTimer = IntroSeconds;
    }

    /// <summary>Shuffled deck: every scenario is played once before any repeats, never twice in a row.</summary>
    Type DrawScenario()
    {
        if (deck.Count == 0)
        {
            deck.AddRange(ScenarioTypes);
            for (int i = deck.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (deck[i], deck[j]) = (deck[j], deck[i]);
            }
            if (deck.Count > 1 && deck[0] == lastType) (deck[0], deck[1]) = (deck[1], deck[0]);
        }
        var t = deck[0];
        deck.RemoveAt(0);
        return t;
    }

    // ------------------------------------------------------------------ HUD

    GUIStyle big, mid, small;

    void OnGUI()
    {
        GUI.depth = -10; // draw over scenario HUDs
        if (big == null)
        {
            big = new GUIStyle(GUI.skin.label) { fontSize = 56, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true };
            mid = new GUIStyle(big) { fontSize = 30 };
            small = new GUIStyle(big) { fontSize = 22, fontStyle = FontStyle.Normal };
        }
        float w = Screen.width, h = Screen.height;

        if (phase != Phase.MatchOver)
        {
            string timer = phase == Phase.Playing && current != null ? $"   Time {Mathf.CeilToInt(current.TimeLeft)}" : "";
            Panel(new Rect(w / 2 - 260, 8, 520, 48), 0.5f);
            Shadow(new Rect(w / 2 - 260, 8, 520, 48),
                $"<color=#{Hex(0)}>P1 {Scores[0]}</color>  —  <color=#{Hex(1)}>{Scores[1]} P2</color>   Round {round}{timer}", mid);
        }

        switch (phase)
        {
            case Phase.Intro:
                Panel(new Rect(0, 0, w, h), 0.6f);
                Shadow(new Rect(0, h * 0.18f, w, 80), current.Title, big);
                Shadow(new Rect(w * 0.15f, h * 0.32f, w * 0.7f, 120), current.Instructions, small);
                Shadow(new Rect(w * 0.1f, h * 0.52f, w * 0.8f, 60), current.ControlsHint, small);
                Shadow(new Rect(0, h * 0.66f, w, 80), Mathf.CeilToInt(phaseTimer).ToString(), big);
                Shadow(new Rect(0, h * 0.82f, w, 40), $"First to {RoundsToWin} wins", small);
                break;

            case Phase.Result:
                Panel(new Rect(0, h * 0.38f, w, h * 0.24f), 0.65f);
                Shadow(new Rect(0, h * 0.4f, w, h * 0.2f),
                    lastResult < 0 ? "DRAW — no point" : $"<color=#{Hex(lastResult)}>{Make.PlayerName(lastResult).ToUpper()}</color> WINS THE ROUND", big);
                break;

            case Phase.MatchOver:
                int champ = Scores[0] > Scores[1] ? 0 : 1;
                Panel(new Rect(0, 0, w, h), 0.85f);
                Shadow(new Rect(0, h * 0.3f, w, 100), $"<color=#{Hex(champ)}>{Make.PlayerName(champ).ToUpper()}</color> WINS THE MATCH!", big);
                Shadow(new Rect(0, h * 0.45f, w, 60), $"{Scores[0]} — {Scores[1]}", mid);
                Shadow(new Rect(0, h * 0.6f, w, 60), "Press Space or Enter for a rematch", small);
                break;
        }
    }

    static string Hex(int p) => ColorUtility.ToHtmlStringRGB(Make.PlayerColors[p]);

    static void Panel(Rect r, float alpha)
    {
        var old = GUI.color;
        GUI.color = new Color(0, 0, 0, alpha);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    public static void Shadow(Rect r, string text, GUIStyle style)
    {
        var old = GUI.color;
        GUI.color = Color.black;
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), StripColor(text), style);
        GUI.color = old;
        GUI.Label(r, text, style);
    }

    static string StripColor(string s) => System.Text.RegularExpressions.Regex.Replace(s, "<.*?>", "");
}
