using System;

/// <summary>
/// The built-in music, written as text and played by Band. There's one song for the menu and one per game, named after the
/// game's class. These are only used where there's no file of your own in Assets/Resources/Music (see Music.cs).
/// </summary>
public static class Songs
{
    public sealed class Recording
    {
        public float[] Samples; // left and right in turn, if there are two channels
        public int Channels, Rate;
    }

    /// <summary>The song for a game, or null if it has none. Takes a moment, so call it on another thread.</summary>
    public static Recording Make(string name)
    {
        switch (name)
        {
            case "Menu": return Stereo(Menu());
            case "ZombieSurvival": return Stereo(ZombieSurvival());
            case "CrownClimb": return Stereo(CrownClimb());
            case "SumoRing": return Stereo(SumoRing());
            case "SpeedChess": return Stereo(SpeedChess());
            case "SpeedCheckers": return Stereo(SpeedCheckers());
            case "SniperShowdown": return Stereo(SniperShowdown());
            case "SprayRush": return Stereo(SprayRush());
            case "ArcheryDuel": return Stereo(ArcheryDuel());
            case "SquareUp": return Stereo(SquareUp());
            case "UntilSunrise": return Stereo(UntilSunrise());
            case "ApexRush": return new Recording { Samples = Racing.Procedural.Synth.Music(), Channels = 1, Rate = Racing.Procedural.Synth.Rate / 2 };
            default: return null;
        }
    }

    static Recording Stereo(float[] samples) => new Recording { Samples = samples, Channels = 2, Rate = Band.Rate };

    // Heroic synths: two rivals walk out.
    static float[] Menu()
    {
        var b = new Band(110, 16);
        const string chords = "Dm Bb F C";
        b.Add(Band.Pad, 0.5f, room: 0.35f, wide: true).Chords(0, 16, chords, "A3", "x---------------");
        b.Add(Band.Bass, 0.75f).Arp(0, 16, chords, "A1", "0..0..0.0..0..3.");
        b.Add(Band.Pluck, 0.42f, pan: 0.3f, echo: 0.35f, room: 0.2f).Arp(0, 16, chords, "D4", "0.2.3.2.4.2.3.1.");
        b.Add(Band.Lead, 0.5f, echo: 0.3f, room: 0.25f).Tune(8, 2, @"
            D5 - . A4 D5 - E5 - | F5 - - D5 - - Bb4 - | C5 - . A4 C5 - D5 - | E5 - - C5 - - G4 -
            D5 - . A4 D5 - E5 - | F5 - - G5 - - F5 -  | A5 - G5 - F5 - C5 - | E5 - - - G5 - E5 -");
        b.Drum(Band.Kick, 0.85f, 0, 16, "x...x...x...x...");
        b.Drum(Band.Clap, 0.8f, 2, 16, "....x.......x...", room: 0.25f);
        b.Drum(Band.Hat, 0.7f, 0, 16, "o.x.o.x.o.x.o.xo", pan: -0.25f);
        b.Drum(Band.Snare, 0.4f, 7, 8, "..........x.xxxx", room: 0.2f);
        b.Drum(Band.Snare, 0.4f, 15, 16, "..........x.xxxx", room: 0.2f);
        b.Drum(Band.Crash, 0.35f, 8, 9, "x...............", pan: 0.2f, room: 0.2f);
        return b.Finish(0.11f, pump: 0.45f);
    }

    // A pounding low riff that never lets up, with strings that don't quite fit.
    static float[] ZombieSurvival()
    {
        var b = new Band(124, 16);
        var bass = b.Add(Band.Bass, 0.8f);
        for (int bar = 0; bar < 16; bar += 2) bass.Tune(bar, 1, "E2 . E1 E2 . E1 E2 . E1 . E2 E1 F2 . D2 . | E2 . E1 E2 . E1 E2 . E1 . Bb1 . B1 . D2 .");
        b.Add(Band.Dread, 0.5f, room: 0.4f, wide: true).Chords(0, 16, "Em Em F Em Em Em C B", "E3", "x---------------");
        b.Add(Band.Pad, 0.3f, pan: -0.2f, room: 0.5f, wide: true).Tune(8, 4, "B4 - C5 - | B4 - Bb4 - | A4 - C5 - | B4 - - - | E5 - F5 - | E5 - D5 - | C5 - E5 - | D#5 - - -");
        b.Add(Band.Bell, 0.28f, pan: 0.35f, echo: 0.4f, room: 0.5f).Tune(4, 2, @"
            E5 . . B5 . . Bb5 . | . . G5 . . . F#5 . | . . . . . . . . | E5 . . B5 . . . .
            E5 . . B5 . . Bb5 . | . . G5 . . . F#5 . | F5 . . C6 . . A5 . | . . G5 . . . F#5 .
            E5 . . B5 . . Bb5 . | . . G5 . . . F#5 . | E5 . . C6 . . G5 . | . . F#5 . . . D#5 .");
        b.Drum(Band.Kick, 0.9f, 0, 16, "x..x..x...x..x..");
        b.Drum(Band.Snare, 0.7f, 0, 16, "....x.......x...", room: 0.3f);
        b.Drum(Band.Hat, 0.6f, 4, 16, "x.oox.oox.oox.oo", pan: 0.2f);
        b.Drum(Band.Tom, 0.5f, 7, 8, "........x.x.xxxx", pan: -0.3f, room: 0.3f);
        b.Drum(Band.Tom, 0.5f, 15, 16, "....x..x..x.xxxx", pan: 0.3f, room: 0.3f);
        return b.Finish(0.12f, pump: 0.3f);
    }

    // Jumping up a tower on an old games console.
    static float[] CrownClimb()
    {
        var b = new Band(156, 16);
        const string first = "C G Am F C G F G", second = "F G Em Am F G C G";
        b.Add(Band.Chip, 0.42f, echo: 0.18f, room: 0.08f).Tune(0, 2, @"
            E5 . G5 . C6 . G5 E5 | D5 . G5 . B5 . G5 D5 | C5 . E5 . A5 . E5 C5 | F5 - E5 F5 A5 - G5 -
            E5 . G5 . C6 . G5 E5 | D5 . G5 . B5 . D6 -  | C6 - A5 - F5 - A5 -  | G5 - - . G5 A5 B5 -
            A5 - - C6 - - A5 -   | B5 - - D6 - - B5 -   | G5 - - B5 - - G5 -   | A5 - - - E5 - A5 -
            F5 - A5 - C6 - A5 -  | G5 - B5 - D6 - B5 -  | C6 - - - G5 - E5 -   | D5 - G5 - B5 - G5 -");
        b.Add(Band.Chip, 0.13f, pan: 0.45f, echo: 0.2f).Arp(0, 8, first, "G3", "0123212301232123").Arp(8, 16, second, "G3", "0123212301232123");
        b.Add(Band.ChipBass, 0.55f).Arp(0, 8, first, "F2", "0.3.0.3.0.3.0.3.").Arp(8, 16, second, "F2", "0..00.3.0..02.3.");
        b.Drum(Band.Kick, 0.6f, 0, 16, "x.....x.x.......");
        b.Drum(Band.Snare, 0.55f, 0, 16, "....x.......x..o");
        b.Drum(Band.Hat, 0.55f, 0, 16, "x.x.x.x.x.x.x.x.", pan: -0.3f);
        b.Drum(Band.Snare, 0.5f, 7, 8, "........x.x.xxx.");
        b.Drum(Band.Snare, 0.5f, 15, 16, "........x.x.xxx.");
        return b.Finish(0.108f);
    }

    // Big drums, a shamisen, and a bamboo flute over the second half. Only five notes: D Eb G A Bb.
    static float[] SumoRing()
    {
        var b = new Band(104, 16);
        var shamisen = b.Add(Band.Shamisen, 1.5f, pan: -0.2f, room: 0.25f);
        for (int bar = 0; bar < 16; bar += 8)
            shamisen.Tune(bar, 2, @"
                D4 . D4 Eb4 D4 . A3 .  | Bb3 . A3 . G3 . A3 .  | D4 . Eb4 . G4 . A4 . | G4 Eb4 D4 . D4 . . .
                A4 . A4 Bb4 A4 . G4 .  | Eb4 . G4 . Eb4 . D4 . | A3 . Bb3 . D4 . Eb4 . | D4 . A3 D4 D4 . . .");
        b.Add(Band.Flute, 0.42f, pan: 0.2f, echo: 0.12f, room: 0.6f).Tune(8, 2, @"
            D5 - - - - - Eb5 - | D5 - - - A4 - - - | Bb4 - - - A4 - G4 - | A4 - - - - - . .
            D5 - - - G5 - - -  | A5 - - - G5 - Eb5 - | D5 - - - Eb5 - D5 - | A4 - - - - - . .");
        b.Add(Band.Dread, 0.5f, room: 0.3f, wide: true).Chords(0, 16, "D5", "D2", "x-------------------------------");
        b.Drum(Band.Taiko, 0.95f, 0, 16, "x.....x.x...x...x.....x.x..xx.x.", room: 0.3f);
        b.Drum(Band.Tom, 0.5f, 4, 16, "..o.x..o..o.x.oo", pan: 0.4f, room: 0.25f);
        b.Drum(Band.Rim, 0.5f, 0, 16, "x.x.x.x.x.x.xxx.", pan: -0.45f, room: 0.2f);
        b.Drum(Band.Taiko, 0.7f, 7, 8, "........x.x.xxxx", room: 0.3f);
        b.Drum(Band.Taiko, 0.7f, 15, 16, "........x.x.xxxx", room: 0.3f);
        return b.Finish(0.125f);
    }

    // A harpsichord in a hurry, against the clock.
    static float[] SpeedChess()
    {
        var b = new Band(126, 16);
        const string chords = "Dm Gm C F Bb Edim A7 Dm";
        b.Add(Band.Harpsichord, 0.6f, pan: 0.15f, room: 0.25f).Arp(0, 16, chords, "D4", "0123432101234321");
        b.Add(Band.Harpsichord, 0.6f, pan: -0.2f, room: 0.2f).Arp(0, 16, chords, "A2", "0...2...0...2...");
        b.Add(Band.Upright, 0.6f).Arp(0, 16, chords, "E1", "0.......0...2...");
        b.Add(Band.Pad, 0.3f, room: 0.35f, wide: true).Chords(8, 16, chords, "F3", "x---------------");
        b.Add(Band.Flute, 0.3f, echo: 0.1f, room: 0.35f).Tune(8, 2, @"
            A5 - - - F5 - - - | G5 - - - Bb5 - - - | G5 - - - E5 - - -    | F5 - - - A5 - - -
            F5 - - - D5 - - - | E5 - - - G5 - - -  | E5 - C#5 - A4 - C#5 - | D5 - - - - - . .");
        b.Drum(Band.Tick, 0.8f, 0, 16, "x...o...x...o...", pan: 0.3f, room: 0.1f);
        b.Drum(Band.Kick, 0.45f, 4, 16, "x.......x.......");
        b.Drum(Band.Rim, 0.45f, 4, 16, "....x.......x..o", pan: -0.3f, room: 0.2f);
        b.Drum(Band.Shaker, 0.4f, 8, 16, "x.oox.oox.oox.oo", pan: 0.4f);
        return b.Finish(0.085f);
    }

    // Ragtime, swung.
    static float[] SpeedCheckers()
    {
        var b = new Band(138, 16, swing: 0.3f);
        const string first = "F D7 G7 C7 F D7 G7,C7 F", second = "F F7 Bb Bdim F D7 G7,C7 F";
        b.Add(Band.Upright, 0.75f).Arp(0, 8, first, "F1", "0.......2.......").Arp(8, 16, second, "F1", "0...1...2...1...");
        b.Add(Band.Keys, 0.24f, pan: -0.3f, room: 0.15f).Chords(0, 8, first, "A3", "....x.......x...").Chords(8, 16, second, "A3", "....x.......x.o.");
        b.Add(Band.Keys, 0.55f, pan: 0.15f, echo: 0.06f, room: 0.15f).Tune(0, 2, @"
            A4 . C5 A4 . C5 D5 . | C5 - A4 . F#4 . A4 . | B4 . D5 B4 . D5 F5 . | E5 - D5 . C5 . Bb4 .
            A4 . C5 A4 . C5 D5 . | F#5 - D5 . C5 . A4 . | G4 B4 D5 F5 E5 C5 Bb4 G4 | F4 . A4 C5 F5 . . .
            F5 - - C5 . A4 . C5  | Eb5 - - C5 . A4 . C5 | D5 - - Bb4 . F4 . Bb4 | D5 - - B4 . Ab4 . B4
            C5 . A4 . F4 . A4 .  | A4 . F#4 . D4 . F#4 . | G4 . B4 . C5 . E5 .  | F5 . C5 . F4 . . .");
        b.Drum(Band.Kick, 0.45f, 0, 16, "x.......x.......");
        b.Drum(Band.Rim, 0.5f, 0, 16, "....x.......x...", pan: 0.3f, room: 0.15f);
        b.Drum(Band.Shaker, 0.5f, 0, 16, "x...x.o.x...x.o.", pan: -0.35f);
        b.Drum(Band.Snare, 0.35f, 7, 8, "........x.o.x.o.");
        return b.Finish(0.105f);
    }

    // Nobody moves. A spy's guitar, a double bass and a lot of empty space.
    static float[] SniperShowdown()
    {
        var b = new Band(88, 16);
        const string chords = "Cm Cm Ab G Fm Cm Ab G";
        b.Add(Band.Upright, 0.8f, room: 0.1f).Arp(0, 16, chords, "G1", "0.....0...2...0.");
        b.Add(Band.Dread, 0.4f, room: 0.4f, wide: true).Chords(0, 16, chords, "G2", "x---------------");
        b.Add(Band.Twang, 1.4f, pan: -0.15f, echo: 0.2f, room: 0.4f).Tune(4, 2, @"
            Ab4 - - - C5 - Ab4 - | G4 - - - Eb4 - C4 - | Ab4 - G4 - Eb4 - C4 - | D4 - - - B3 - - -
            C4 - - - G4 - - -    | F#4 - G4 - Eb4 - - - | C4 - - - Eb4 - D4 -  | B3 - - - - - - -
            C5 - - - Ab4 - F4 -  | G4 - - - Eb4 - - -  | C4 - Eb4 - Ab4 - - -  | G4 - - - - - - -");
        b.Add(Band.Pluck, 0.24f, pan: 0.4f, echo: 0.4f, room: 0.3f).Arp(8, 16, chords, "C4", "0.2.3.2.0.2.3.2.");
        b.Drum(Band.Kick, 0.6f, 0, 16, "x.....o.........");
        b.Drum(Band.Rim, 0.6f, 0, 16, "........x.......", pan: 0.15f, room: 0.5f);
        b.Drum(Band.Hat, 0.5f, 0, 16, "x.o.x.o.x.o.x.oo", pan: 0.35f);
        return b.Finish(0.1f);
    }

    // Drum and bass for running along walls.
    static float[] SprayRush()
    {
        var b = new Band(172, 32);
        const string chords = "Fmaj7 G Am7 Em7";
        b.Add(Band.Keys, 0.34f, pan: -0.15f, echo: 0.2f, room: 0.3f, wide: true).Chords(0, 32, chords, "E4", "x--..x--..x-....");
        b.Add(Band.Pad, 0.35f, room: 0.3f, wide: true).Chords(8, 32, chords, "C4", "x---------------");
        b.Add(Band.Sub, 0.75f).Arp(4, 32, chords, "E1", "0----.0-..0--.2-");
        var lead = b.Add(Band.Pluck, 0.6f, pan: 0.1f, echo: 0.3f, room: 0.2f);
        for (int bar = 8; bar < 32; bar += 8)
            lead.Tune(bar, 2, @"
                E5 . G5 . A5 . G5 E5 | D5 . B4 . . . D5 . | C5 . D5 . E5 . G5 . | E5 - - - B4 - - .
                E5 . G5 . A5 . C6 .  | B5 . G5 . . . D5 . | A5 . G5 . E5 . C5 . | D5 - - - E5 - - .");
        b.Add(Band.Lead, 0.28f, echo: 0.25f, room: 0.3f).Tune(24, 4, "A5 - C6 - | B5 - G5 - | E5 - G5 - | B5 - - - | C6 - A5 - | B5 - D6 - | C6 - E5 - | G5 - - -");
        b.Drum(Band.Kick, 0.9f, 0, 32, "x.........x.....");
        b.Drum(Band.Snare, 0.85f, 0, 32, "....x..o.o..x..o", room: 0.12f);
        b.Drum(Band.Hat, 0.6f, 0, 32, "x.x.x.x.x.x.x.x.", pan: 0.25f);
        b.Drum(Band.Shaker, 0.35f, 8, 32, "oxoxoxoxoxoxoxox", pan: -0.35f);
        for (int bar = 7; bar < 32; bar += 8) b.Drum(Band.Snare, 0.5f, bar, bar + 1, "..........x.xoxx", room: 0.12f);
        for (int bar = 8; bar < 32; bar += 8) b.Drum(Band.Crash, 0.3f, bar, bar + 1, "x...............", pan: -0.2f);
        return b.Finish(0.125f, pump: 0.35f);
    }

    // A dance at the castle fair, in six: 12 steps to the bar.
    static float[] ArcheryDuel()
    {
        var b = new Band(118, 24, stepsPerBar: 12);
        const string dance = "Dm Dm C Dm Dm F C Dm", high = "F C Dm Am F C Am Dm";
        var lute = b.Add(Band.Lute, 1.1f, pan: -0.15f, echo: 0.05f, room: 0.25f);
        for (int bar = 0; bar < 16; bar += 8)
            lute.Tune(bar, 2, @"
                D5 - A4 D5 - E5 | F5 - E5 D5 - A4 | C5 - G4 C5 - D5    | E5 D5 C5 D5 - -
                D5 - A4 D5 - E5 | F5 - G5 A5 - F5 | G5 E5 C5 E5 D5 C5 | D5 - - D5 - -");
        b.Add(Band.Flute, 0.28f, pan: 0.25f, room: 0.45f).Tune(8, 2, @"
            D5 - - - - -    | F5 - - D5 - -   | E5 - - C5 - -   | D5 - - - - -
            D5 - - - - -    | C5 - - F5 - -   | G5 - - E5 - -   | D5 - - - - -
            A5 - - G5 F5 -  | G5 - - E5 - C5  | F5 - E5 D5 - E5 | E5 - - - - -
            A5 - - C6 - A5  | G5 - - E5 - G5  | E5 - C5 B4 - C5 | D5 - - - - -");
        b.Add(Band.Lute, 0.65f, pan: 0.3f, room: 0.2f).Arp(0, 16, dance, "C3", "0...2.3...2.").Arp(16, 24, high, "C3", "0.2.3.4.3.2.");
        b.Add(Band.Dread, 0.35f, room: 0.3f, wide: true).Chords(0, 16, "D5", "D2", "x-----------------------").Chords(16, 24, high, "C3", "x-----------");
        b.Drum(Band.HandDrum, 0.85f, 0, 24, "x.....o.x.o.x...o.x.....", room: 0.2f);
        b.Drum(Band.Shaker, 0.55f, 8, 24, "x.o.o.x.o.o.", pan: -0.35f);
        b.Drum(Band.HandDrum, 0.6f, 15, 16, "x.x.x.xoxoxo", pan: 0.2f, room: 0.2f);
        return b.Finish(0.09f);
    }

    // Loud guitars.
    static float[] SquareUp()
    {
        var b = new Band(140, 16);
        const string high = "Em C G D Em C G B";
        b.Add(Band.Guitar, 0.5f, room: 0.08f, wide: true).Tune(0, 1, @"
            E2 . E2 E2 . E2 E2 . G2 - - . A2 - - . | E2 . E2 E2 . E2 E2 . D3 - - . B2 - - .
            E2 . E2 E2 . E2 E2 . G2 - - . A2 - - . | C3 - - - - - - . D3 - - - - - - .
            E2 . E2 E2 . E2 E2 . G2 - - . A2 - - . | E2 . E2 E2 . E2 E2 . D3 - - . B2 - - .
            E2 . E2 E2 . E2 E2 . G2 - - . A2 - - . | C3 - - . D3 - - . D#3 - - . B2 - - .")
            .Arp(8, 16, high, "D2", "0--.0-0-0--.0-0-");
        b.Add(Band.Bass, 0.75f).Arp(0, 3, "E5", "E1", "0.00.00.0.0.0.0.").Arp(3, 4, "C5,D5", "C2", "0.0.0.0.").Arp(4, 7, "E5", "E1", "0.00.00.0.0.0.0.").Arp(7, 8, "C5,B5", "B1", "0.0.0.0.")
            .Arp(8, 16, high, "D1", "0.0.0.0.0.0.0.0.");
        b.Add(Band.Lead, 0.5f, echo: 0.22f, room: 0.2f).Tune(8, 2, @"
            E5 - - - B4 - E5 - | G5 - - - E5 - C5 - | D5 - - - B4 - D5 - | F#5 - - - A5 - F#5 -
            G5 - - F#5 - - E5 - | E5 - - D5 - - C5 - | B4 - D5 - G5 - - - | F#5 - - - D#5 - - -");
        b.Add(Band.Brass, 0.3f, room: 0.25f, wide: true).Chords(4, 8, "Em Em Em C,D", "G3", "x-......x-......").Chords(8, 16, high, "G3", "x-----..........");
        b.Drum(Band.Kick, 0.9f, 0, 8, "x.xx..x.x.xx..x.");
        b.Drum(Band.Kick, 0.9f, 8, 16, "x...x.x.x...x.xx");
        b.Drum(Band.Snare, 0.7f, 0, 16, "....x.......x...", room: 0.18f);
        b.Drum(Band.Hat, 0.65f, 0, 8, "x.x.x.x.x.x.x.x.", pan: 0.3f);
        b.Drum(Band.OpenHat, 0.4f, 8, 16, "x...x...x...x...", pan: 0.3f);
        b.Drum(Band.Snare, 0.5f, 7, 8, "........x.xxx.xx", room: 0.18f);
        b.Drum(Band.Tom, 0.6f, 15, 16, "......x.x.x.xxxx", pan: -0.3f, room: 0.18f);
        for (int bar = 0; bar < 16; bar += 8) b.Drum(Band.Crash, 0.4f, bar, bar + 1, "x...............", pan: -0.25f, room: 0.1f);
        return b.Finish(0.127f, pump: 0.15f);
    }

    // Hardly there: a drone and a broken music box. Quiet, because this game is played by ear.
    static float[] UntilSunrise()
    {
        var b = new Band(66, 12);
        const string chords = "Am Am F Dm Am E";
        b.Add(Band.Dread, 0.8f, room: 0.5f, wide: true).Chords(0, 12, chords, "A2", "x---------------");
        b.Add(Band.Dread, 0.5f, room: 0.2f).Chords(0, 12, "A5 A5 F5 D5 A5 E5", "A1", "x---------------");
        b.Add(Band.Bell, 0.6f, pan: 0.25f, echo: 0.3f, room: 0.8f).Tune(0, 2, @"
            A5 . . . E5 . . . | . . C6 . . . B5 . | A5 . . . . . F5 . | . . . . D5 . . .
            E5 . . . A5 . . . | G#5 . . . . . . . | A5 . . . E5 . . . | . . C6 . . . E6 .
            C6 . . . . . A5 . | . . F5 . . . . .  | E5 . . . C5 . . . | B4 . . . . . . .");
        b.Drum(Band.Taiko, 0.3f, 0, 12, "x.x.............................", room: 0.8f);
        return b.Finish(0.058f);
    }
}
