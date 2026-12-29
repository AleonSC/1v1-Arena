using System;
using System.Collections.Generic;
using Den;
using Den.Sim;
using UnityEngine;

/// <summary>
/// What in the bedroom does something: lamps, instruments, the slot-car sets and the pets in their plastic eggs. How the cars and the pets work is in Den/Sim/SlotCars.cs
/// and Den/Sim/Pet.cs, and buying and arranging it all is in GameManager.DenBed.cs.
///
/// A race has two lanes. Whoever opens the set gets the first one, and the other is for the next who does, or for player 2 at the same machine, or else for the computer.
/// Online everybody works out their own car and tells the others. Visitors can race and make noise, but the lamps and the pets are their owner's.
/// </summary>
public partial class GameManager
{
    // ------------------------------------------------------------------ what's in reach

    /// <summary>The piece with something to it that they stand at, or -1.</summary>
    int ToyNear(int p)
    {
        var g = party.Guests[p];
        if (g.Now != Doing.Free || !Floor.InBedroom(g.At) || g.Near(party, out _) != Use.None) return -1;
        int best = -1;
        float least = 1f, turn = g.Turn * Mathf.Deg2Rad;
        var ahead = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn));
        foreach (var put in Bedroom.All)
        {
            if (!Usable(put.Piece)) continue;
            // The nearest, but what they look at counts for more. What's on a table can be reached across it.
            float off = put.Placed.Off(g.At) / (put.Of.Goes == Goes.Top ? 0.95f : 0.70f);
            if (off >= 1f) continue;
            float d = off + 0.35f * (1f - Vector2.Dot((put.At - g.At).normalized, ahead)) * 0.5f;
            if (d < least + 0.35f && (best < 0 || d < least)) { least = d; best = put.Piece; }
        }
        return best;
    }

    bool Usable(int piece)
    {
        var trick = Furniture.All[piece].Trick;
        return trick == Trick.Play || trick == Trick.Track || OurBedroom && (trick == Trick.Light || trick == Trick.Pet);
    }

    string ToyDoes(int piece)
    {
        var of = Furniture.All[piece];
        switch (of.Trick)
        {
            case Trick.Light: return (LampsOff >> piece & 1ul) != 0 ? "Turn it on" : "Turn it off";
            case Trick.Track: return Racer(piece, 0) >= 0 && !Mine(Racer(piece, 0)) ? "Race against P" + (Racer(piece, 0) + 1) : "Race the cars";
            case Trick.Pet: return "Look after " + (PetOf(piece).Age == Age.Egg ? "the egg" : PetOf(piece).Name);
        }
        switch (of.Model)
        {
            case "StereoTower": return "Crank it up";
            case "GuitarAmp": return "Play a riff";
            case "Telescope": return "Look through it";
            case "DrumKit": return "Play a solo";
            case "GiantTeddy": return "Hug it";
            case "MiniHoop": return "Take a shot";
            default: return "Use it";
        }
    }

    void UseToy(int p, int piece)
    {
        if (piece < 0 || !Usable(piece) || Bedroom.Where(piece) < 0) return;
        switch (Furniture.All[piece].Trick)
        {
            case Trick.Light:
                var of = profiles[0];
                of.LampsOff ^= 1ul << piece;
                of.SaveNest();
                ShowNest();
                Sfx.PlayLocal(Sound.Click, 0.8f, (of.LampsOff >> piece & 1ul) != 0 ? 0.6f : 0.75f);
                break;
            case Trick.Track: OpenTrack(p, piece); break;
            case Trick.Pet: OpenPet(p, piece); break;
            case Trick.Play: PlayWith(p, Furniture.All[piece].Model); break;
        }
    }

    // ------------------------------------------------------------------ making noise

    readonly List<(float at, Sound what, float volume, float pitch)> tones = new List<(float, Sound, float, float)>();
    float playedAt = -9f;

    static readonly string[] Sights =
    {
        "Saturn! It really does have rings.", "The moon. Somebody left a flag there.", "A satellite. It's looking back.", "The neighbors are having meatloaf again.",
        "A comet! Make a wish.", "It's a fly. On the lens.", "Jupiter, and four of its moons.", "Another kid with a telescope. They wave.",
    };

    void PlayWith(int p, string model)
    {
        if (Time.unscaledTime - playedAt < 0.5f) return;
        playedAt = Time.unscaledTime;
        void Note(float at, Sound what, float volume, float pitch = 1f) => tones.Add((Time.unscaledTime + at, what, volume, pitch));
        float Step(int halves) => Mathf.Pow(2f, halves / 12f);
        tones.Clear();
        switch (model)
        {
            case "StereoTower":
                for (int bar = 0; bar < 4; bar++)
                    for (int k = 0; k < 8; k++)
                    {
                        float at = 0.15f + (bar * 8 + k) * 0.21f;
                        if (k == 0 || k == 3 || k == 4) Note(at, Sound.FaceBass, 0.55f, Step(bar == 2 ? 5 : bar == 3 ? 7 : 0));
                        if (k == 2 || k == 6) Note(at, Sound.FaceTock, 0.5f);
                        Note(at, Sound.FaceHat, k % 2 == 0 ? 0.35f : 0.2f);
                    }
                break;
            case "GuitarAmp":
                int[] riff = { 0, 0, 5, 3, 0, 7, 5 };
                float[] when = { 0f, 0.28f, 0.56f, 0.84f, 1.26f, 1.68f, 1.96f };
                int up = UnityEngine.Random.Range(0, 3) * 2;
                for (int i = 0; i < riff.Length; i++) Note(when[i], Sound.FaceChord, 0.55f, 0.8f * Step(riff[i] + up));
                break;
            case "DrumKit":
                for (int k = 0; k < 16; k++) Note(k * 0.11f, k % 4 == 0 ? Sound.FaceBass : Sound.FaceTock, 0.55f, k % 4 == 0 ? 1f : 1.5f - 0.06f * k);
                Note(16 * 0.11f, Sound.FaceBass, 0.6f); Note(16 * 0.11f, Sound.FaceHat, 0.7f, 0.6f); Note(17 * 0.11f, Sound.AceClang, 0.12f, 1.9f);
                break;
            case "Telescope":
                Note(0f, Sound.Whirr, 0.3f, 1.4f);
                Toast("Through the telescope", Sights[UnityEngine.Random.Range(0, Sights.Length)], Tint(p));
                break;
            case "GiantTeddy":
                Note(0f, Sound.Heart, 0.6f); Note(0.35f, Sound.Heart, 0.4f, 1.1f);
                party.Guests[p].Mood = 2.5f;
                break;
            case "MiniHoop":
                bool goesIn = UnityEngine.Random.value < 0.55f;
                Note(0f, Sound.Jump, 0.3f, 1.3f);
                if (goesIn) { Note(0.55f, Sound.Snap, 0.5f, 0.7f); Note(0.65f, Sound.Cheer, 0.45f); party.Guests[p].Mood = 2f; }
                else { Note(0.5f, Sound.Bump, 0.5f, 1.3f); Note(0.85f, Sound.Land, 0.35f, 1.3f); Note(1.1f, Sound.Land, 0.2f, 1.4f); }
                Toast(goesIn ? "Nothing but net!" : "Off the rim", goesIn ? "The crowd goes wild" : "Nobody saw that", Tint(p));
                break;
        }
    }

    // ------------------------------------------------------------------ slot cars

    readonly int[] racing = { -1, -1, -1, -1 }, lanes = new int[Party.Most]; // which set each guest is at, and which car is theirs
    readonly SlotRace[] races = new SlotRace[Furniture.All.Length];           // one for every set that anybody has raced on
    readonly int[] rivalWas = new int[Furniture.All.Length];
    readonly System.Random dice = new System.Random();
    int trackAt = -1;      // the set our own guests are at
    AudioSource engine;

    /// <summary>Who has that lane, or -1.</summary>
    int Racer(int piece, int lane, int but = -1)
    {
        for (int p = 0; p < Party.Most; p++) if (p != but && racing[p] == piece && lanes[p] == lane && party.Guests[p].Here) return p;
        return -1;
    }

    SlotRace RaceOn(int piece) => races[piece] ??= new SlotRace(Course.Of(piece));

    void OpenTrack(int p, int piece)
    {
        int lane = Racer(piece, 0) < 0 ? 0 : Racer(piece, 1) < 0 ? 1 : -1;
        if (lane < 0) { Toast("Both controllers are taken", "Wait for the next race", Tint(p)); return; }
        trackAt = piece;
        racing[p] = piece; lanes[p] = lane;
        // Player 2 gets the other one, wherever they are in the room.
        if (rival == Rival.Friend && party.Guests[1 - p].Now == Doing.Free && !homeward[1]) { racing[1 - p] = piece; lanes[1 - p] = 1 - lane; }
        RaceOn(piece).Again();
        rivalWas[piece] = Racer(piece, 1);
        var put = Bedroom.All[Bedroom.Where(piece)];
        den.Track = put;
        var g = party.Guests[p];
        if ((put.At - g.At).sqrMagnitude > 0.01f) g.Turn = Guest.Facing(put.At - g.At);
        Show(Over.Track);
        Sfx.PlayLocal(Sound.Bolt, 0.4f, 1.4f);
    }

    void CloseTrack()
    {
        if (over == Over.Track) Show(Over.None);
        for (int p = 0; p < Party.Most; p++) if (Mine(p)) racing[p] = -1;
        trackAt = -1;
        Sfx.PlayLocal(Sound.Click, 0.5f, 0.7f);
    }

    float Trigger(int p)
    {
        int who = Devices(p);
        float gas = Mathf.Max(Controls.LocalDrive(who).Gas, Controls.LocalHeld(who, Controls.Action) || Controls.LocalHeld(who, Controls.Up) ? 1f : 0f);
        return p == Me && who != 1 && Controls.LocalPointerHeld() ? 1f : gas;
    }

    void TrackKeys()
    {
        if (trackAt < 0 || Bedroom.Where(trackAt) < 0) { CloseTrack(); return; }
        var race = RaceOn(trackAt);
        for (int p = 0; p < Party.Most; p++)
        {
            if (!Mine(p) || racing[p] < 0) continue;
            if (Controls.LocalAway(Devices(p)) || homeward[p] || !party.Guests[p].Here) { CloseTrack(); return; }
            if (race.Over && lanes[p] == 0 && Controls.LocalPressed(Devices(p), Controls.Action)) { race.Again(); Sfx.PlayLocal(Sound.Click, 0.5f, 1.2f); }
        }
    }

    /// <summary>Every set in the room, whoever races on it.</summary>
    void StepRaces(float dt)
    {
        if (trackAt >= 0 && over != Over.Track) CloseTrack(); // a match has begun, or they've gone
        float loud = 0f, pitch = 1f;
        for (int piece = 0; piece < races.Length; piece++)
        {
            if (Furniture.All[piece].Trick != Trick.Track) continue;
            // Two took the same lane at the same moment: the lower number has it.
            for (int p = 1; p < Party.Most; p++)
            {
                if (!Mine(p) || racing[p] != piece || Racer(piece, lanes[p], p) is var other && (other < 0 || other > p)) continue;
                if (Racer(piece, 1 - lanes[p], p) >= 0) { CloseTrack(); break; }
                lanes[p] = 1 - lanes[p];
            }
            int one = Racer(piece, 0), two = Racer(piece, 1);
            // Whoever stays when the other one goes says when it starts.
            if (one < 0 && two >= 0 && Mine(two)) { lanes[two] = 0; one = two; two = -1; RaceOn(piece).Again(); rivalWas[piece] = -1; }
            var race = races[piece];
            if (race == null) continue;
            if (one < 0 && two < 0)
            {
                if (race.Clock <= -SlotRace.Count) continue;
                race.Again(); // they've put the cars back
                if (den != null) den.Nest.Race(piece, race);
                continue;
            }
            race.Bots[0] = false;
            race.Bots[1] = two < 0;
            race.Skill = difficulty / 2f;
            if (one >= 0 && Mine(one) && rivalWas[piece] != two) race.Again();
            rivalWas[piece] = two;

            bool ours = piece == trackAt && over == Over.Track;
            float was = race.Clock;
            int winner = race.Winner;
            race.Tick(dt);
            if (ours && race.Clock < 0.2f && Mathf.CeilToInt(-race.Clock) != Mathf.CeilToInt(-was) && was < 0f)
            {
                if (race.Clock >= 0f) Sfx.PlayLocal(Sound.Go, 0.6f); else if (race.Clock > -3f) Sfx.PlayLocal(Sound.Beep, 0.5f);
            }
            for (int lane = 0; lane < Course.Lanes; lane++)
            {
                int who = lane == 0 ? one : two;
                ref var car = ref race.Cars[lane];
                bool flew = false;
                if (who < 0 && lane == 1 || who >= 0 && Mine(who)) race.Drive(lane, who >= 0 ? Trigger(who) : 0f, dt, dice, out flew);
                else if (car.Off > 0f) car.Off = Mathf.Max(0f, car.Off - dt);
                else car.Dist += car.Speed * dt * (lane == 1 ? race.Course.Even : 1f); // until we hear more
                if (flew) { Sfx.PlayLocal(Sound.Bump, 0.5f, 1.4f); Sfx.PlayLocal(Sound.Crumble, 0.3f, 1.8f); }
                if (den != null && (ours || den.AtBedroom) && car.Speed > 0.05f && car.Off <= 0f)
                {
                    float v = Mathf.Clamp01(car.Speed / 2.4f) * (ours ? 0.16f : 0.05f);
                    if (v > loud) { loud = v; pitch = 1.2f + car.Speed * 0.9f; }
                    if (car.Slip > 0.55f && UnityEngine.Random.value < dt * 8f) Sfx.PlayLocal(Sound.AceScrape, 0.10f, 2f);
                }
            }
            if (ours && winner < 0 && race.Winner >= 0)
            {
                int who = race.Winner == 0 ? one : two;
                Sfx.PlayLocal(who >= 0 && Mine(who) ? Sound.Win : Sound.Empty, 0.6f);
                if (who >= 0) party.Guests[who].Mood = 3f;
            }
            if (den != null) den.Nest.Race(piece, race);
        }
        Motor(InDen ? loud : 0f, pitch);
    }

    void Motor(float loud, float pitch)
    {
        if (engine == null)
        {
            if (loud <= 0f) return;
            engine = gameObject.AddComponent<AudioSource>();
            engine.clip = Sfx.Hum(); engine.loop = true; engine.playOnAwake = false; engine.volume = 0f;
        }
        float dt = Time.unscaledDeltaTime;
        engine.volume = Mathf.MoveTowards(engine.volume, loud * Sfx.Volume, dt * 1.2f);
        engine.pitch = Mathf.Lerp(engine.pitch, pitch, 1f - Mathf.Exp(-dt * 14f));
        if (engine.volume > 0f && !engine.isPlaying) engine.Play();
        else if (engine.volume <= 0f && engine.isPlaying) engine.Stop();
    }

    void DrawTrack(float w, float h)
    {
        if (trackAt < 0) return;
        var race = RaceOn(trackAt);
        int one = Racer(trackAt, 0), two = Racer(trackAt, 1);
        Pixel.Title(new Rect(34, 28, 900, 50), Furniture.All[trackAt].Name.ToUpper(), 45, TextAnchor.MiddleLeft);
        if (Pixel.Button(MenuButton, "GET UP")) { CloseTrack(); return; }
        Pixel.Edge(MenuButton);
        for (int lane = 0; lane < Course.Lanes; lane++)
        {
            int who = lane == 0 ? one : two;
            var car = race.Cars[lane];
            var r = new Rect(lane == 0 ? 34f : w - 354f, 96f, 320f, 96f);
            Color ink = who >= 0 ? Tint(who) : Pixel.Mist;
            Pixel.Box(r, Pixel.Navy, race.Ahead == lane && race.Runs ? Pixel.Gold : Color.white);
            UI.Pixels(new Rect(r.x + 18f, r.y + 8f, 120f, 44f), who < 0 ? "BOT" : Mine(who) && rival != Rival.Friend ? "YOU" : "P" + (who + 1), 37, ink, TextAnchor.MiddleLeft);
            UI.Pixels(new Rect(r.x + 100f, r.y + 8f, r.width - 118f, 44f), car.Done > 0f ? car.Done.ToString("0.00") + " s" : $"LAP {Mathf.Min(race.Lap(lane) + 1, race.Course.Laps)}/{race.Course.Laps}", 37, Color.white, TextAnchor.MiddleRight);
            // How close it is to flying off.
            Pixel.Bar(new Rect(r.x + 18f, r.y + 60f, r.width - 36f, 18f), car.Off > 0f ? 1f : car.Slip, car.Off > 0f || car.Slip > 0.6f ? Pixel.Red : Pixel.Green);
            if (car.Off > 0f) UI.Pixels(new Rect(r.x, r.yMax + 6f, r.width, 36f), "OFF THE TRACK!", 34, Pixel.Tick(0.2f) ? Color.white : Pixel.Gold);
        }
        if (race.Clock < 0f) { if (race.Clock > -3f) Pixel.Title(new Rect(0f, h * 0.30f, w, 160f), Mathf.CeilToInt(-race.Clock).ToString(), 148); }
        else if (race.Clock < 0.8f) Pixel.Title(new Rect(0f, h * 0.30f, w, 160f), "GO!", 148);
        else if (race.Winner >= 0)
        {
            int who = race.Winner == 0 ? one : two;
            string says = who < 0 ? "THE BOT WINS" : Mine(who) && rival != Rival.Friend ? "YOU WIN!" : $"P{who + 1} WINS!";
            Pixel.Title(new Rect(0f, h * 0.30f, w, 120f), says, 111);
        }
        bool mine = one >= 0 && Mine(one);
        int me = mine ? one : Me;
        bool padded = Controls.OnPadAs(Devices(me));
        string Gas(int p) => Controls.OnPadAs(Devices(p)) ? "A or RT" : p == 0 ? "Space" : "Enter";
        string keys = race.Over ? mine ? $"{KeyName(one)}: once more  ·  {(padded ? "B" : "Esc")}: get up" : "The other one says when there's another race"
            : $"Hold {(rival == Rival.Friend ? $"{Gas(0)} (player 2: {Gas(1)})" : padded ? "A or RT" : "Space or the mouse button")}: faster. Let go before the curves!  ·  {(padded ? "B" : "Esc")}: get up";
        Pixel.Say(new Rect(34, h - 60, w - 68, 40), keys, 34, Color.white);
    }

    // ---- told to everybody

    const int RaceSize = 2 + SlotRace.Size;
    static readonly float[] raceHeard = new float[SlotRace.Size];

    void TellRace(int p, List<float> to)
    {
        int piece = racing[p];
        to.Add(piece + 1); to.Add(lanes[p]);
        if (piece >= 0) RaceOn(piece).Tell(lanes[p], to);
        else for (int i = 0; i < SlotRace.Size; i++) to.Add(0f);
    }

    void HearRace(int p, float[] d, ref int at)
    {
        int piece = Mathf.Clamp((int)d[at++], 0, Furniture.All.Length) - 1, lane = d[at++] > 0.5f ? 1 : 0;
        for (int i = 0; i < raceHeard.Length; i++) raceHeard[i] = d[at++];
        if (Course.Of(piece) == null) piece = -1;
        racing[p] = piece; lanes[p] = lane;
        if (piece < 0) return;
        int other = Racer(piece, lane, p);
        if (other >= 0 && other < p) return; // they'll notice in a moment
        var race = RaceOn(piece);
        if (lane == 0 && raceHeard[0] < 0f && race.Clock >= 0f) race.Again();
        race.Hear(lane, raceHeard, lane == 0);
    }

    // ------------------------------------------------------------------ pets

    int petAt = -1, petter;                      // the one that's being looked after, and by whom
    Pet.Act petDoes; float petSince, petFor;     // what it's up to in there
    string petSays = "";
    int guessed = -1, guessedRight; bool guessing;
    readonly bool[] petDots = new bool[Pet.Wide * Pet.Tall];
    readonly Want[] wanted = new Want[2];
    readonly Pet[] strangers = new Pet[2];       // what we see of the host's: they aren't told about
    float petTimer, petSaved, petDrawn;

    static double PetNow => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
    static float PetZone => (float)DateTimeOffset.Now.Offset.TotalHours;
    static float PetHour => (float)DateTime.Now.TimeOfDay.TotalHours;
    static int Breed(int piece) => Furniture.All[piece].Model == "SpaceEgg" ? 1 : 0;

    Pet PetOf(int piece)
    {
        int i = Breed(piece);
        if (visiting) return strangers[i] ??= new Pet(i == 1, PetNow - Pet.HatchTime - Pet.BabyTime - 60.0) { Seen = PetNow };
        return MyPet(i);
    }

    static Pet MyPet(int breed)
    {
        var pets = profiles[0].Pets;
        if (pets[breed] == null) { pets[breed] = new Pet(breed == 1, PetNow); profiles[0].SavePets(); }
        return pets[breed];
    }

    /// <summary>Life goes on for them, whoever is looking.</summary>
    void StepPets(float dt)
    {
        petSaved += dt;
        petTimer -= dt;
        petDrawn -= dt;
        if (petTimer <= 0f)
        {
            petTimer = 2f;
            for (int i = 0; i < 2; i++)
            {
                var pet = profiles[0].Pets[i];
                if (pet == null) continue;
                var was = pet.Age;
                pet.Live(PetNow, PetZone);
                if (pet.Age != was && !visiting)
                {
                    Toast(was == Age.Egg ? $"{pet.Name} has hatched!" : $"It's {pet.Name} now", was == Age.Egg ? "Say hello. It's in your bedroom" : "They grow up so fast", Pixel.Gold);
                    Sfx.PlayLocal(Sound.Win, 0.4f, 1.6f);
                }
                var want = pet.Wants(PetHour);
                if (want != wanted[i] && want != Want.Nothing && over == Over.None && !visiting)
                {
                    Toast($"Beep beep! {pet.Name}", WantSays(want), Pixel.Gold);
                    tones.Add((Time.unscaledTime, Sound.Beep, 0.35f, 1.9f)); tones.Add((Time.unscaledTime + 0.16f, Sound.Beep, 0.35f, 1.9f));
                    wanted[i] = want;
                }
                else if (want == Want.Nothing) wanted[i] = want;
            }
            if (petSaved > 30f) { petSaved = 0f; profiles[0].SavePets(); }
        }
        if (petAt >= 0 && over != Over.Pet) { petAt = -1; guessing = false; profiles[0].SavePets(); }
        if (petFor > 0f && Time.unscaledTime - petSince > petFor) PetDone();
        if (petDrawn > 0f || den == null || !den.AtBedroom && over != Over.Pet) return;
        petDrawn = 0.08f;
        foreach (var put in Bedroom.All)
        {
            if (put.Of.Trick != Trick.Pet) continue;
            bool busy = put.Piece == petAt && petFor > 0f;
            PetOf(put.Piece).Draw(petDots, Time.unscaledTime, PetHour, busy ? petDoes : Pet.Act.Idle, busy ? Mathf.Clamp01((Time.unscaledTime - petSince) / petFor) : 0f);
            den.Nest.Draw(put.Piece, petDots);
        }
    }

    static string WantSays(Want want)
    {
        switch (want)
        {
            case Want.Food: return "It's hungry";
            case Want.Bath: return "Somebody has to clean that up";
            case Want.Fun: return "It's bored. Play with it";
            case Want.Medicine: return "It's ill! It needs its medicine";
            case Want.Dark: return "It wants to sleep, but the light is on";
            default: return "";
        }
    }

    void OpenPet(int p, int piece)
    {
        petter = p; petAt = piece; guessing = false; petFor = 0f;
        var pet = PetOf(piece);
        pet.Live(PetNow, PetZone);
        petSays = pet.Age == Age.Egg ? "It wobbles. Something's in there." : pet.Wants(PetHour) is var want && want != Want.Nothing ? WantSays(want) + "." : pet.Sleeps(PetHour) ? "Shh. It's asleep." : pet.Mood > 0.7f ? "It's happy to see you!" : "It looks up at you.";
        Show(Over.Pet);
        Sfx.PlayLocal(Sound.Beep, 0.3f, 1.6f);
    }

    void PetActs(Pet.Act what, float seconds) { petDoes = what; petSince = Time.unscaledTime; petFor = seconds; }

    /// <summary>What it did is over. If that was a round of the game, there's another one.</summary>
    void PetDone()
    {
        petFor = 0f;
        if (!guessing) return;
        if (guessed < 5) { petSays = $"Which way will it go?  {guessed + 1} of 5"; return; }
        guessing = false;
        var pet = PetOf(petAt);
        pet.Played(guessedRight);
        profiles[0].SavePets();
        bool won = guessedRight >= 3;
        petSays = won ? $"{guessedRight} out of 5! It wants to go again." : $"{guessedRight} out of 5. It thinks you weren't trying.";
        PetActs(won ? Pet.Act.Cheers : Pet.Act.Sulks, 1.8f);
        Sfx.PlayLocal(won ? Sound.Win : Sound.Empty, 0.4f, won ? 1.6f : 1f);
    }

    void Guess(bool right)
    {
        if (petFor > 0f) return;
        bool goes = UnityEngine.Random.value < 0.5f, yes = goes == right;
        guessed++;
        if (yes) guessedRight++;
        petSays = yes ? "Right!" : "Nope!";
        PetActs(goes ? Pet.Act.Right : Pet.Act.Left, 1f);
        Sfx.PlayLocal(Sound.Beep, 0.4f, yes ? 2f : 1f);
    }

    void DrawPet(float w, float h)
    {
        if (petAt < 0) return;
        var pet = PetOf(petAt);
        const float dot = 14f, wide = Pet.Wide * dot, high = Pet.Tall * dot;
        var r = Card(w, h, wide + 120f, 850f, pet.Name.ToUpper());
        var glass = new Rect(r.center.x - wide / 2f, r.y, wide, high);
        UI.Fill(Pixel.Grow(glass, 8f), Pixel.Ink);
        if (den.Nest.Screen(petAt) is Texture picture) UI.Image(glass, picture);
        float y = glass.yMax + 16f;
        UI.Pixels(new Rect(r.x, y, r.width, 40f), petSays, Pixel.Fitting(petSays, r.width * 2f, 34), Pixel.Gold);
        y += 48f;
        string[] what = { "FOOD", "FUN", "CLEAN" };
        float[] much = { pet.Food, pet.Fun, pet.Clean };
        float third = (r.width - 32f) / 3f;
        for (int i = 0; i < 3; i++)
        {
            float x = r.x + i * (third + 16f);
            UI.Pixels(new Rect(x, y, third, 28f), what[i], 28, Pixel.Mist, TextAnchor.MiddleLeft);
            Pixel.Bar(new Rect(x, y + 32f, third, 18f), much[i], much[i] < 0.25f ? Pixel.Red : Pixel.Green);
        }
        y += 66f;
        bool busy = petFor > 0f;
        if (guessing)
        {
            float half = (r.width - 16f) / 2f;
            if (Pixel.Button(new Rect(r.x, y, half, 126f), "LEFT", 47) && !busy) Guess(false);
            if (Pixel.Button(new Rect(r.x + half + 16f, y, half, 126f), "RIGHT", 47) && !busy) Guess(true);
        }
        else
        {
            string[] names = { "MEAL", "CANDY", "PLAY", "WASH", "MEDICINE", pet.Dark ? "LIGHT ON" : "LIGHT OFF" };
            for (int i = 0; i < names.Length; i++)
                if (Pixel.Button(new Rect(r.x + i % 3 * (third + 16f), y + i / 3 * 66f, third, 58f), names[i], 34) && !busy) Tend(pet, i);
        }
        y += 138f;
        string about = pet.Age == Age.Egg ? "It hatches soon" : $"{(pet.Days == 0 ? "Hatched today" : pet.Days == 1 ? "1 day old" : pet.Days + " days old")}  ·  {(pet.Care > 0.7f ? "very well looked after" : pet.Care > 0.45f ? "looked after all right" : "neglected")}{(pet.Wins > 0 ? $"  ·  {pet.Wins} games won" : "")}";
        UI.Pixels(new Rect(r.x, y, r.width, 34f), about, 28, Pixel.Mist);
    }

    void Tend(Pet pet, int what)
    {
        float hour = PetHour;
        bool did;
        switch (what)
        {
            case 0: did = pet.Meal(hour, out petSays); if (did) { PetActs(Pet.Act.Eats, 1.8f); Sfx.PlayLocal(Sound.Munch, 0.5f, 1.4f); } break;
            case 1: did = pet.Treat(hour, out petSays); if (did) { PetActs(Pet.Act.Candy, 1.2f); Sfx.PlayLocal(Sound.Munch, 0.4f, 1.8f); } break;
            case 2:
                did = pet.Ready(hour, out petSays);
                if (did) { guessing = true; guessed = guessedRight = 0; petSays = "Which way will it go?  1 of 5"; Sfx.PlayLocal(Sound.Beep, 0.4f, 1.5f); UI.FocusFirst(); }
                break;
            case 3: did = pet.Wash(out petSays); if (did) { PetActs(Pet.Act.Washes, 1.6f); Sfx.PlayLocal(Sound.Splash, 0.5f, 1.4f); } break;
            case 4: did = pet.Heal(out petSays); if (did) { PetActs(Pet.Act.Heals, 1.4f); Sfx.PlayLocal(Sound.Heal, 0.5f, 1.3f); } break;
            default: did = pet.Switch(hour, out petSays); Sfx.PlayLocal(Sound.Click, 0.6f, 0.8f); break;
        }
        if (!did) { Sfx.PlayLocal(Sound.Beep, 0.35f, 0.6f); if (what != 5) PetActs(Pet.Act.Sulks, 0.6f); return; }
        profiles[0].SavePets();
    }

    // ------------------------------------------------------------------ every frame

    void StepToys(float dt)
    {
        StepArrange();
        StepRaces(dt);
        if (!InDen) return;
        StepPets(dt);
        for (int i = tones.Count - 1; i >= 0; i--)
        {
            if (Time.unscaledTime < tones[i].at) continue;
            Sfx.PlayLocal(tones[i].what, tones[i].volume, tones[i].pitch);
            tones.RemoveAt(i);
        }
    }
}
