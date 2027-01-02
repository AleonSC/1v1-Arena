using System;
using System.Collections.Generic;
using Racing.Procedural;

namespace Den
{
    /// <summary>One thing the boombox can play.</summary>
    public sealed class Tape
    {
        /// <summary>The game it's from, by its type's name, or null: a tape that everybody has.</summary>
        public readonly string Game;
        /// <summary>The name of the song, or null where the game has only the one and it has no name.</summary>
        public readonly string Title;
        /// <summary>Works it out. Takes a moment: not on the main thread.</summary>
        public readonly Func<Samples> Make;
        /// <summary>Or a recording, out of Resources.</summary>
        public readonly string File;

        public Tape(string game, string title, Func<Samples> make) { Game = game; Title = title; Make = make; }
        public Tape(string game, string title, string file) { Game = game; Title = title; File = file; }

        /// <summary>What it's remembered by. Its number changes when a game is added.</summary>
        public string Key => Game + "/" + Title;
    }

    /// <summary>
    /// The boombox's tapes: two mixtapes, and the music of every game that has any, played as it is when that game is at its fiercest.
    /// Whoever wins a round of a game for the first time gets its music (Den/Sim/TapeBook.cs). A new game with music gets a line in All.
    /// </summary>
    public static class Soundtracks
    {
        /// <summary>In the order of the album. Off comes after the last.</summary>
        public static readonly Tape[] List =
        {
            new Tape(null, "Mixtape: Side A", () => Raw(DenTune.Mixtape()[0], DenTune.MixRate)),
            new Tape(null, "Mixtape: Side B", () => Raw(DenTune.Mixtape()[1], DenTune.MixRate)),
            new Tape("ApexRush", null, Racing.Procedural.Soundtrack.Make),
            new Tape("Heist", null, Mix((() => Robbery.HeistSynth.Make(Robbery.HeistNoise.Sneak), 0.4f), (() => Robbery.HeistSynth.Make(Robbery.HeistNoise.Chase), 0.95f))),
            new Tape("TheCurse", "The Curse: Dread", () => Cursed.CurseSynth.Make(Cursed.CurseNoise.Dread)),
            new Tape("TheCurse", "The Curse: Chase", () => Cursed.CurseSynth.Make(Cursed.CurseNoise.Chase)),
            new Tape("AirHockey", null, Mix((() => Hockey.HockeySynth.Make(Hockey.HockeyNoise.Cool), 0.8f), (() => Hockey.HockeySynth.Make(Hockey.HockeyNoise.Hot), 1f), (() => Hockey.HockeySynth.Make(Hockey.HockeyNoise.Gold), 0.8f))),
            new Tape("CrashTest", null, Mix((() => Crash.CrashSynth.Make(Crash.CrashNoise.Pulse), 1f), (() => Crash.CrashSynth.Make(Crash.CrashNoise.Heat), 1f))),
            new Tape("Skysunder", null, All(() => Sunder.SunderMusic.Make(), 32000, 1f, 1f)),
            new Tape("Ripcord", null, Mix((() => Rip.RipSynth.Make(Rip.RipNoise.Calm), 0.5f), (() => Rip.RipSynth.Make(Rip.RipNoise.Drums), 1f), (() => Rip.RipSynth.Make(Rip.RipNoise.Fury), 0.85f))),
            new Tape("CubeRage", null, Mix((() => Cubes.CubeSynth.Make(Cubes.CubeNoise.Think), 1.25f), (() => Cubes.CubeSynth.Make(Cubes.CubeNoise.Rush), 0.75f))),
            new Tape("GoldenParachute", null, Mix((() => Chute.ChuteSynth.Make(Chute.ChuteNoise.Music), 1f))),
            new Tape("DropQuiz", null, Mix((() => Quiz.QuizSynth.Make(Quiz.QuizNoise.Music), 1f))),
            new Tape("Tightrope", null, Mix((() => Wire.WireSynth.Make(Wire.WireNoise.Strings), 1f), (() => Wire.WireSynth.Make(Wire.WireNoise.Drums), 1f))),
            new Tape("Broadside", null, Mix((() => Ships.ShipSynth.Make(Ships.ShipNoise.Shanty), 0.65f), (() => Ships.ShipSynth.Make(Ships.ShipNoise.Battle), 1f))),
            new Tape("ThinIce", null, Skate.SkateTune.Make),
            new Tape("AceHigh", null, All(() => Aces.AcesMusic.Make(), 32000, 1f, 1f)),
            new Tape("DumpsterDive", null, Mix((() => Dump.DumpSynth.Make(Dump.DumpNoise.Stroll), 1f), (() => Dump.DumpSynth.Make(Dump.DumpNoise.Scramble), 0.9f))),
            new Tape("DeadAir", null, Mix((() => Derelict.ShipSynth.Make(Derelict.ShipNoise.Drift), 0.5f), (() => Derelict.ShipSynth.Make(Derelict.ShipNoise.Hunt), 1f))),
            new Tape("Blockfall", null, Mix((() => Fall.FallSynth.Make(Fall.FallNoise.Drive), 1f), (() => Fall.FallSynth.Make(Fall.FallNoise.Panic), 0.85f))),
            new Tape("Monologue", null, Mix((() => Lair.LairSynth.Make(Lair.LairNoise.Sneak), 1f), (() => Lair.LairSynth.Make(Lair.LairNoise.Action), 1f), (() => Lair.LairSynth.Make(Lair.LairNoise.Organ), 0.8f))),
            new Tape("LastTrain", null, Mix((() => Train.TrainSynth.Make(Train.TrainNoise.Guitar), 1f), (() => Train.TrainSynth.Make(Train.TrainNoise.Drums), 0.9f))),
            new Tape("Taken", null, Mix((() => Abduction.FarmSynth.Make(Abduction.FarmNoise.Night), 0.5f), (() => Abduction.FarmSynth.Make(Abduction.FarmNoise.Chase), 1f))),
            new Tape("SmallTown", null, Mix((() => Tiny.TownSynth.Make(Tiny.Noise.Sneak), 0.35f), (() => Tiny.TownSynth.Make(Tiny.Noise.Chase), 1f))),
            new Tape("Hush", null, Mix((() => Hushed.HushSynth.Make(Hushed.HushNoise.Prowl), 1f), (() => Hushed.HushSynth.Make(Hushed.HushNoise.Nerves), 0.75f))),
            new Tape("Moonshadow", null, Mix((() => Moon.MoonSynth.Make(Moon.MoonNoise.Koto), 1f), (() => Moon.MoonSynth.Make(Moon.MoonNoise.Taiko), 0.7f))),
            new Tape("Redline", "Gasoline Sermon", All(() => Strip.StripSongs.Make(Strip.Sim.Chart.Of(0, Strip.Sim.Tour.Desert)), Strip.StripSongs.Rate, 1f, 1f)),
            new Tape("Redline", "Neon Heartbeat", All(() => Strip.StripSongs.Make(Strip.Sim.Chart.Of(0, Strip.Sim.Tour.City)), Strip.StripSongs.Rate, 1f, 1f)),
            new Tape("Redline", "Surf the Gearbox", All(() => Strip.StripSongs.Make(Strip.Sim.Chart.Of(0, Strip.Sim.Tour.Beach)), Strip.StripSongs.Rate, 1f, 1f)),
            new Tape("Redline", "Black Ice", All(() => Strip.StripSongs.Make(Strip.Sim.Chart.Of(0, Strip.Sim.Tour.Lake)), Strip.StripSongs.Rate, 1f, 1f)),
            new Tape("Redline", "Petal to the Metal", All(() => Strip.StripSongs.Make(Strip.Sim.Chart.Of(0, Strip.Sim.Tour.Blossom)), Strip.StripSongs.Rate, 1f, 1f)),
            new Tape("YoureWelcome", null, Mix((() => Cats.CatSynth.Make(Cats.CatNoise.Stroll), 0.75f), (() => Cats.CatSynth.Make(Cats.CatNoise.Hunt), 0.9f))),
            new Tape("Updraft", null, Mix((() => Fold.FoldSynth.Make(Fold.FoldNoise.Evening), 0.7f), (() => Fold.FoldSynth.Make(Fold.FoldNoise.Soaring), 0.95f))),
            new Tape("BuzzOff", "Buzz Off: House", Mix((() => Buzz.BuzzSynth.Make(Buzz.BuzzNoise.Bells), 0.34f), (() => Buzz.BuzzSynth.Make(Buzz.BuzzNoise.Strings), 0.36f), (() => Buzz.BuzzSynth.Make(Buzz.BuzzNoise.Drums), 0.34f))),
            new Tape("BuzzOff", "Buzz Off: Garden", Mix((() => Buzz.BuzzSynth.Make(Buzz.BuzzNoise.Whistle), 0.34f), (() => Buzz.BuzzSynth.Make(Buzz.BuzzNoise.Strum), 0.36f), (() => Buzz.BuzzSynth.Make(Buzz.BuzzNoise.Shaker), 0.34f))),
            new Tape("BuzzOff", "Buzz Off: Arcade", Mix((() => Buzz.BuzzSynth.Make(Buzz.BuzzNoise.Chip), 0.34f), (() => Buzz.BuzzSynth.Make(Buzz.BuzzNoise.Synths), 0.36f), (() => Buzz.BuzzSynth.Make(Buzz.BuzzNoise.Beat), 0.34f))),
            new Tape("BuzzOff", "Buzz Off: Garage", Mix((() => Buzz.BuzzSynth.Make(Buzz.BuzzNoise.Twang), 0.34f), (() => Buzz.BuzzSynth.Make(Buzz.BuzzNoise.Walk), 0.36f), (() => Buzz.BuzzSynth.Make(Buzz.BuzzNoise.Kit), 0.34f))),
            new Tape("Stopgap", null, Mix((() => Gap.GapSynth.Make(Gap.GapNoise.Amble), 1f), (() => Gap.GapSynth.Make(Gap.GapNoise.Hurry), 0.9f))),
            new Tape("FloorWar", null, Mix((() => Toys.ToySynth.Make(Toys.ToyNoise.March), 1f), (() => Toys.ToySynth.Make(Toys.ToyNoise.Charge), 0.85f))),
            new Tape("Getaway", null, Mix((() => Pursuit.CitySynth.Make(Pursuit.CityNoise.Cruise), 0.9f), (() => Pursuit.CitySynth.Make(Pursuit.CityNoise.Chase), 0.95f))),
            new Tape("ClaimJumpers", null, All(() => Claim.ClaimMusic.Make(), 32000, 1f, 1f)),
            new Tape("ExpressLane", null, Mix((() => Mart.MartSynth.Make(Mart.MartNoise.Muzak), 1f))),
            new Tape("ProbableCause", null, Mix((() => TrafficStop.StopSynth.Make(TrafficStop.StopNoise.Cool), 0.55f), (() => TrafficStop.StopSynth.Make(TrafficStop.StopNoise.Sweat), 1f))),
            new Tape("LooseEnds", null, Mix((() => Ends.EndsSynth.Make(Ends.EndsNoise.Music), 1f))),
            new Tape("Ricochet", null, Mix((() => Raw(Neon.NeonMusic.Wide(), 32000), 1f), (() => Raw(Neon.NeonMusic.Drive(), 32000), 1f), (() => Raw(Neon.NeonMusic.High(), 32000), 1f))),
            new Tape("SmallGods", null, Mix((() => Gods.GodsSynth.Make(Gods.GodsNoise.Music), 1f))),
            new Tape("EyeSpy", null, Mix((() => Spy.SpySynth.Make(Spy.SpyNoise.Music), 1f))),
            new Tape("SoldSeparately", null, Mix((() => Raw(Foam.FoamMusic.Groove(), Foam.FoamSounds.Rate), 1f), (() => Raw(Foam.FoamMusic.Band(), Foam.FoamSounds.Rate), 1f), (() => Raw(Foam.FoamMusic.Solo(), Foam.FoamSounds.Rate), 1f))),
            new Tape("Pushover", null, Mix((() => Raw(Push.PushMusic.Ground(), Push.PushSounds.Rate), 1f), (() => Raw(Push.PushMusic.Song(), Push.PushSounds.Rate), 0.9f), (() => Raw(Push.PushMusic.Bells(), Push.PushSounds.Rate), 0.8f))),
            new Tape("Again", null, Mix((() => Loops.LoopsSynth.Make(Loops.LoopsNoise.Clock), 1f), (() => Loops.LoopsSynth.Make(Loops.LoopsNoise.Brushes), 1f), (() => Loops.LoopsSynth.Make(Loops.LoopsNoise.Vibes), 1f), (() => Loops.LoopsSynth.Make(Loops.LoopsNoise.Whistle), 1f), (() => Loops.LoopsSynth.Make(Loops.LoopsNoise.Strings), 1f), (() => Loops.LoopsSynth.Make(Loops.LoopsNoise.Brass), 1f))),
            new Tape("PostHaste", null, Mix((() => Raw(Posts.PostsMusic.Layer(0), 32000), 0.75f), (() => Raw(Posts.PostsMusic.Layer(1), 32000), 1f), (() => Raw(Posts.PostsMusic.Layer(2), 32000), 1f))),
            new Tape("PopEm", null, Mix((() => Raw(Fair.FairMusic.Piano(), 22050), 1f), (() => Raw(Fair.FairMusic.Band(), 22050), 0.9f), (() => Raw(Fair.FairMusic.Bars_(), 22050), 0.75f))),
            new Tape("MixedSignals", null, Mix((() => Raw(Belt.BeltSounds.Make(Belt.Noise.Muzak), 32000), 1f))),
            new Tape("KickTheCan", null, Mix((() => Raw(Tin.TinSounds.Make(Tin.Noise.Tune), 32000), 1f))),
            new Tape("BigAir", null, Mix((() => Bmx.BmxSynth.Make(Bmx.BmxNoise.Music), 1f))),
            new Tape("DrawTheLine", null, Mix((() => Doodle.DoodleSynth.Make(Doodle.DoodleNoise.Music), 1f))),
            new Tape("SpareParts", null, Mix((() => Scrap.ScrapSynth.Make(Scrap.ScrapNoise.Music), 1f))),
            new Tape("RabbitHole", null, Mix((() => Rabbit.RabbitSynth.Make(Rabbit.RabbitNoise.Box), 0.36f), (() => Rabbit.RabbitSynth.Make(Rabbit.RabbitNoise.Band), 0.4f))),
            new Tape("RobbersAndRobbers", null, All(() => Robbers.RobbersMusic.All(), 32000, 1f, 0.7f, 1f)),
            new Tape("LaserTag", null, Mix((() => Raw(Laser.LaserSounds.Make(Laser.Snd.Music), 32000), 1f))),
            new Tape("RunItBack", null, Mix((() => Raw(Tapes.TapesSounds.Make(Tapes.Snd.Music), Tapes.TapesSounds.Rate), 1f))),
            new Tape("WishYouWereHere", null, All(() => Beach.BeachMusic.All(), 32000, 1f, 0.9f, 1f)),
            new Tape("SayCheese", null, Mix((() => Cosplay.CosplaySynth.Make(Cosplay.CosplayNoise.Music), 1f))),
            new Tape("MoonRace", null, All(() => Lunar.LunarMusic.All(), 32000, 1f, 0.9f, 1f)),
            new Tape("SplashPage", null, Mix((() => Raw(Splash.SplashMusic.Layer(0), Splash.SplashMusic.Rate), 1.15f), (() => Raw(Splash.SplashMusic.Layer(1), Splash.SplashMusic.Rate), 0.72f), (() => Raw(Splash.SplashMusic.Layer(2), Splash.SplashMusic.Rate), 0.85f))),
            new Tape("PointedOut", null, Mix((() => Raw(Pointed.PointSounds.Make(Pointed.Snd.Tune), 32000), 1f))),
            new Tape("TinBull", null, All(() => Bull.BullMusic.All(), 32000, 1f, 1f, 0.8f)),
            new Tape("Shotgun", "Shotgun: The shop", All(() => Dibs.DibsMusic.All(), 32000, 1f, 0f, 0f)),
            new Tape("Shotgun", "Shotgun: The dash", All(() => Dibs.DibsMusic.All(), 32000, 0f, 0.34f, 0.38f)),
            new Tape("LooseBall", null, All(() => Giants.GiantsMusic.All(), 32000, 1f, 1f, 1f)),
            new Tape("ShortCircuit", null, All(() => Rc.RcMusic.All(), 32000, 1f, 0.85f, 1f)),
            new Tape("HangTime", null, Mix((() => Hang.HangSynth.Make(Hang.HangNoise.Bass), 0.42f), (() => Hang.HangSynth.Make(Hang.HangNoise.Horn), 0.3f))),
            new Tape("SmallWheels", null, Mix((() => Wheels.WheelsSynth.Make(Wheels.WheelsNoise.Music), 1f))),
            new Tape("DoubleTime", "Sector 7 Loop", "DoubleTime/Sector7Loop"),
            new Tape("FloorModel", null, Mix((() => Showroom.ShowSynth.Make(Showroom.ShowNoise.Tiptoe), 1f), (() => Showroom.ShowSynth.Make(Showroom.ShowNoise.Vibes), 0.8f))),
            new Tape("DressCode", null, Mix((() => Raw(Robed.DressMusic.Layer(0), 32000), 1f), (() => Raw(Robed.DressMusic.Layer(1), 32000), 1f), (() => Raw(Robed.DressMusic.Layer(2), 32000), 0.8f))),
            new Tape("HardShoulder", "Hard Shoulder: Sun", Mix((() => Shoulder.ShoulderSynth.Make(Shoulder.ShoulderNoise.Sun), 0.38f), (() => Shoulder.ShoulderSynth.Make(Shoulder.ShoulderNoise.SunClose), 0.34f))),
            new Tape("HardShoulder", "Hard Shoulder: Rain", Mix((() => Shoulder.ShoulderSynth.Make(Shoulder.ShoulderNoise.Rain), 0.38f), (() => Shoulder.ShoulderSynth.Make(Shoulder.ShoulderNoise.RainClose), 0.34f))),
        };

        /// <summary>The number of a tape by its Key, or -1.</summary>
        public static int Find(string key) => Array.FindIndex(List, t => t.Key == key);

        /// <summary>The games that have music, by their types' names. One with several songs is in it several times.</summary>
        public static IEnumerable<string> Games { get { foreach (var t in List) if (t.Game != null) yield return t.Game; } }

        /// <summary>A tape as it's played: they're all about as loud as the mixtapes. Any thread but the main one.</summary>
        public static Samples Render(Tape t) => Level(t.Make());

        // ---------------------------------------------------------------- another thread: nothing of Unity's below here

        /// <summary>How loud a tape is on average, 0 to 1. A quiet one with a few loud moments may stay below it.</summary>
        const float Loud = 0.2f;

        public static Samples Level(Samples s)
        {
            double sum = 0; float peak = 1e-4f;
            foreach (float v in s.data) { sum += v * v; peak = Math.Max(peak, Math.Abs(v)); }
            float by = Math.Min(Loud / (float)Math.Max(1e-4, Math.Sqrt(sum / s.data.Length)), 0.98f / peak);
            var o = new float[s.data.Length]; // what comes in may be somebody else's
            for (int i = 0; i < o.Length; i++) o[i] = s.data[i] * by;
            return new Samples(o, s.channels, s.rate);
        }

        /// <summary>Double Time's recording without the click before it, and with an end that runs into its start.</summary>
        public static Samples Trimmed(float[] data, int channels, int rate)
        {
            int all = data.Length / channels, from = (int)((Sector.Sim.Song.Before + Sector.Sim.Reel.Late(data, channels, rate)) * rate);
            // Whole bars, and what's left over fades out over the beginning.
            double bar = 4 * 60.0 / Sector.Sim.Song.Tempo;
            int length = (int)(Math.Floor((all - from) / (bar * rate) + 0.01) * bar * rate), over = Math.Min(rate / 20, all - from - length);
            if (length > all - from) length = all - from;
            var o = new float[length * channels];
            Array.Copy(data, from * channels, o, 0, o.Length);
            for (int i = 0; i < over; i++) for (int c = 0; c < channels; c++) { float k = (float)i / over; o[i * channels + c] = o[i * channels + c] * k + data[(from + length + i) * channels + c] * (1f - k); }
            return new Samples(o, channels, rate);
        }

        static Samples Raw(float[] mono, int rate) => new Samples(mono, 1, rate);

        /// <summary>The layers of a game's music on top of each other, and how loud each of them is. They have to be as long as each other.</summary>
        static Func<Samples> Mix(params (Func<Samples> make, float loud)[] layers) => () => Together(Array.ConvertAll(layers, l => (l.make(), l.loud)));

        /// <summary>The same for a game that makes them all at once. 0: without that one.</summary>
        static Func<Samples> All(Func<float[][]> make, int rate, params float[] loud) => () =>
        {
            var made = make(); var layers = new List<(Samples, float)>();
            for (int i = 0; i < made.Length; i++) if (loud[i] > 0f) layers.Add((Raw(made[i], rate), loud[i]));
            return Together(layers.ToArray());
        };

        static Samples Together((Samples s, float loud)[] layers)
        {
            int length = 0, channels = 1, rate = layers[0].s.rate;
            foreach (var (s, _) in layers) { length = Math.Max(length, s.data.Length / s.channels); channels = Math.Max(channels, s.channels); }
            var o = new float[length * channels];
            foreach (var (s, loud) in layers)
            {
                int n = s.data.Length / s.channels;
                for (int i = 0; i < length; i++) for (int c = 0; c < channels; c++) o[i * channels + c] += s.data[i % n * s.channels + c % s.channels] * loud;
            }
            return new Samples(o, channels, rate);
        }
    }
}
