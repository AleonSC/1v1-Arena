using System;
using System.Collections.Generic;
using System.Linq;
using MenuArt;
using UnityEngine;

/// <summary>
/// The menu's picture and one-line summary for each game. A picture is a small clay scene (see MenuArt/Scenes) whose layers
/// are moved around here, with a few live sparks on top; there are no art files, but for Masquerade's (Art/Masquerade/textures.py),
/// Rainbow's End's (Art/RainbowsEnd/menu.py), Tightrope's (Art/Tightrope/look.py), Broadside's (Art/Broadside/menu.py),
/// Thin Ice's (Art/ThinIce/menu.py), Ace High's (Art/AceHigh/menu.py), Dumpster Dive's (Art/DumpsterDive/menu.py),
/// Dead Air's (Art/DeadAir/menu.py), Blockfall's (Art/Blockfall/menu.py), Last Train's (Art/LastTrain/look.py),
/// Ripcord's (Art/Ripcord/menu.py), Cube Rage's (Art/CubeRage/menu.py), Golden Parachute's (Art/GoldenParachute/menu.py),
/// Drop Quiz's (Art/DropQuiz/menu.py), Taken's (Art/Taken/menu.py), Small Town's (Art/SmallTown/menu.py),
/// Hush's (Art/Hush/menu.py), Moonshadow's (Art/Moonshadow/menu.py), Flesh Wound's (Art/FleshWound/menu.js),
/// Redline's (Art/Redline/menu.py), You're Welcome's (Art/YoureWelcome/menu.py), Updraft's (Art/Updraft/menu.py),
/// Buzz Off's (Art/BuzzOff/menu.py), Stopgap's (Art/Stopgap/menu.py), Floor War's (Art/FloorWar/menu.py),
/// The Floor Is Lava's (Art/TheFloorIsLava/menu.py), Getaway's (Art/Getaway/menu.py),
/// Claim Jumpers' (Art/ClaimJumpers/menu.py), Express Lane's (Art/ExpressLane/menu.py), Probable Cause's (Art/ProbableCause/menu.py),
/// Loose Ends' (Art/LooseEnds/menu.py), Ricochet's (Art/Ricochet/menu.py),
/// Small Gods' (see Art/SmallGods/README.md), Again's (see Art/Again/README.md),
/// Eye Spy's (Art/EyeSpy/print.html), Sold Separately's (Art/SoldSeparately/menu.py),
/// Pushover's (Art/Pushover/menu.py), Post Haste's (Art/PostHaste/menu.py), Pop 'Em's (Art/PopEm/press.py),
/// Kick the Can's (Art/KickTheCan/press.py), Big Air's (its own models, in Resources/BigAir), Draw the Line's (Art/DrawTheLine/press.py), Spare Parts' (Art/SpareParts/README.md), Rabbit Hole's (Art/RabbitHole/menu.py),
/// Robbers and Robbers' (Art/RobbersAndRobbers/README.md), Laser Tag's (Art/LaserTag/menu.py), Run It Back's (Art/RunItBack/menu.py), Wish You Were Here's (Art/WishYouWereHere/README.md), Shotgun's (Art/Shotgun/README.md), Moon Race's (Art/MoonRace/README.md), Splash Page's (Art/SplashPage/menu.py), Pointed Out's (Art/PointedOut/menu.py), You Watch It's (Art/YouWatchIt/menu.py), Double Time's (Art/DoubleTime/menu.py), Say Cheese's (Art/SayCheese/see.html), Tin Bull's (Art/TinBull/README.md), Loose Ball's (Art/LooseBall/README.md), Hang Time's (Art/HangTime/menu.py), Quiet Please's (Art/QuietPlease/menu.py), Guest of Horror's (Art/GuestOfHorror/menu.py), Small Wheels' (Tools/WheelsPress), Last Two Standing's (Art/LastTwoStanding/menu.py), Floor Model's (Art/FloorModel/menu.py), Hard Shoulder's (Art/HardShoulder/README.md), Dress Code's (Art/DressCode/menu.py), Half Light's (Art/HalfLight/menu.py), Big Crunch's (Art/BigCrunch/menu.py), Split the Party's (Art/SplitTheParty/menu.py) and the Handoff's (Art/TheHandoff/menu.py).
/// To add one: build a scene, write a Picture method that draws its layers, and list both in `All`. Games without one get
/// a plain red-vs-blue picture. The menu on the TV shows them as pixel art: run Art/Den/tv.py after changing one.
///
/// Pictures are laid out on a 300 x 240 canvas with (0, 0) in the middle and y pointing down. The canvas always
/// fits inside the tile, but the tile may show more around it, so let skies and floors run past the edges.
/// </summary>
public static class GameArt
{
    public const float Width = 300f, Height = 240f;

    delegate void Picture(Canvas c, float t);

    class Entry
    {
        public string Tagline;
        public Exhibit Scene;
        public Picture Draw;
        /// <summary>Where the animation starts: picks a good-looking still for tiles that aren't playing.</summary>
        public float Start;
    }

    static readonly Dictionary<Type, Entry> All = new Dictionary<Type, Entry>
    {
        { typeof(ZombieSurvival), new Entry { Tagline = "Outlive your rival", Scene = new Exhibit(Scenes.Zombies), Draw = Zombies, Start = 1f } },
        { typeof(CrownClimb), new Entry { Tagline = "Grab the crown and hold it", Scene = new Exhibit(Scenes.Crown), Draw = Climb, Start = 0.2f } },
        { typeof(SumoRing), new Entry { Tagline = "Shove them off the ring", Draw = Sumo, Start = 0.62f } }, // printed by its own shaders, not made of clay
        { typeof(SniperShowdown), new Entry { Tagline = "Ten bullets each", Scene = new Exhibit(Scenes.Sniper), Draw = Snipers, Start = 2.45f } },
        { typeof(SprayRush), new Entry { Tagline = "Paint over everything", Scene = new Exhibit(Scenes.Spray), Draw = Sprayers, Start = 3f } },
        { typeof(ArcheryDuel), new Entry { Tagline = "Draw, aim high, let go", Scene = new Exhibit(Scenes.Archery), Draw = Archers, Start = 0.5f } },
        { typeof(ApexRush), new Entry { Tagline = "Neon, rockets, no manners", Scene = new Exhibit(Scenes.Race), Draw = Racers, Start = 0.4f } },
        { typeof(SquareUp), new Entry { Tagline = "Two knockouts win it", Scene = new Exhibit(Scenes.Fight), Draw = Fighters, Start = 0.08f } },
        { typeof(SaberDuel), new Entry { Tagline = "Cut, block, lock blades", Scene = new Exhibit(Scenes.Sabers), Draw = Sabers, Start = 0.55f } },
        { typeof(WizardDuel), new Entry { Tagline = "Eight spells, one winner", Scene = new Exhibit(Scenes.Wizards), Draw = Wizards, Start = 1.1f } },
        { typeof(UntilSunrise), new Entry { Tagline = "Hide from the monster", Scene = new Exhibit(Scenes.Night), Draw = Night, Start = 1.2f } },
        { typeof(Heist), new Entry { Tagline = "Rob the museum, or guard it", Scene = new Exhibit(Scenes.Museum), Draw = Robbery, Start = 0.6f } },
        { typeof(TheCurse), new Entry { Tagline = "Pass it on before it gets you", Scene = new Exhibit(Scenes.Haunting), Draw = Curse, Start = 1.05f } },
        { typeof(AirHockey), new Entry { Tagline = "The table fights back", Scene = new Exhibit(Scenes.Hockey), Draw = Pucks, Start = 0.32f } },
        { typeof(CastleSiege), new Entry { Tagline = "Build a fort, wreck theirs", Scene = new Exhibit(Scenes.Siege), Draw = Besiegers, Start = 0.55f } },
        { typeof(CrashTest), new Entry { Tagline = "Knives out, dummies watching", Scene = new Exhibit(Scenes.Crash), Draw = Stabs, Start = 0.62f } },
        { typeof(Skysunder), new Entry { Tagline = "Five forms. One sky", Scene = new Exhibit(Scenes.Sunder), Draw = Rivals, Start = 1.1f } },
        { typeof(Masquerade), new Entry { Tagline = "Which guest is your rival?", Draw = Masks, Start = 1.05f } }, // made in Blender, not of clay
        { typeof(Ripcord), new Entry { Tagline = "Pull the cord, then shout", Draw = Spinners, Start = 0.35f } }, // and this
        { typeof(CubeRage), new Entry { Tagline = "Smash it. Now fix it.", Draw = Smashers, Start = 0.75f } }, // and this
        { typeof(GoldenParachute), new Entry { Tagline = "Two divers, one parachute", Draw = Plungers, Start = 0.5f } }, // and this
        { typeof(DropQuiz), new Entry { Tagline = "Wrong answer? Down you go", Draw = Dunces, Start = 0.6f } }, // and this
        { typeof(RainbowsEnd), new Entry { Tagline = "Carry the gold. Don't spill it.", Draw = Spill, Start = 0.7f } }, // so is this
        { typeof(Tightrope), new Entry { Tagline = "Keep your balance, take theirs", Draw = Walkers, Start = 0.3f } }, // and this
        { typeof(Broadside), new Entry { Tagline = "One ship, one pair of hands", Draw = Volley, Start = 0.8f } }, // and this
        { typeof(ThinIce), new Entry { Tagline = "Left, right, left, right", Draw = Skaters, Start = 0.5f } }, // and this
        { typeof(AceHigh), new Entry { Tagline = "Two planes, one sky", Draw = Dogfight, Start = 0.9f } }, // and this
        { typeof(DumpsterDive), new Entry { Tagline = "Five bananas, one furnace", Draw = Divers, Start = 0.6f } }, // and this
        { typeof(DeadAir), new Entry { Tagline = "One dot, and it's late", Draw = Blip, Start = 0.5f } }, // and this
        { typeof(Blockfall), new Entry { Tagline = "Don't stand under it", Draw = Falling, Start = 0.35f } }, // and this
        { typeof(Monologue), new Entry { Tagline = "Finish the speech. Or stop it.", Draw = Showdown, Start = 1.2f } }, // and this
        { typeof(LastTrain), new Entry { Tagline = "Three moves, both at once", Draw = Robbers, Start = 0.62f } }, // and this
        { typeof(Taken), new Entry { Tagline = "First it flies. Then it lands.", Draw = Abductee, Start = 0.9f } }, // and this
        { typeof(SmallTown), new Entry { Tagline = "Ten gems, one giant with a laser", Draw = Shoplifter, Start = 0.5f } }, // and this
        { typeof(Hush), new Entry { Tagline = "Not a sound. Not a glance", Draw = Strollers, Start = 0.55f } }, // and this
        { typeof(Moonshadow), new Entry { Tagline = "Two ninja, one lantern too many", Draw = Stalkers, Start = 0.6f } }, // and this
        { typeof(Updraft), new Entry { Tagline = "One sheet of paper, a long way down", Draw = Gliders, Start = 0.8f } }, // and this
        { typeof(FleshWound), new Entry { Tagline = "No hit points. Just anatomy", Draw = Swordsmen, Start = 0.4f } }, // its own mockup drew this
        { typeof(Redline), new Entry { Tagline = "Shift when the beat drops", Draw = Dragsters, Start = 1.9f } }, // drawn with its own shaders
        { typeof(YoureWelcome), new Entry { Tagline = "Two cats, one proud owner", Draw = Givers, Start = 0.9f } }, // and this
        { typeof(BuzzOff), new Entry { Tagline = "Two tiny drones, one big house", Draw = Buzzing, Start = 0.7f } }, // Blender made this
        { typeof(Stopgap), new Entry { Tagline = "You really have to go", Draw = Tourists, Start = 0.4f } }, // and this
        { typeof(FloorWar), new Entry { Tagline = "Freeze when Mom comes in", Draw = Troops, Start = 1.02f } }, // and this
        { typeof(TheFloorIsLava), new Entry { Tagline = "Bed to couch, no floor", Draw = Climbers, Start = 0.5f } }, // and this
        { typeof(Getaway), new Entry { Tagline = "Cop or robber. Drive like it.", Draw = Chased, Start = 0.55f } }, // and this
        { typeof(ClaimJumpers), new Entry { Tagline = "Dig it up, or cut it loose", Draw = Prospectors, Start = 0.75f } }, // and this
        { typeof(ExpressLane), new Entry { Tagline = "Ten things. One of you pays first", Draw = Shoppers, Start = 0.4f } }, // and this
        { typeof(ProbableCause), new Entry { Tagline = "Get it off the bridge. Look innocent", Draw = PulledOver, Start = 0.55f } }, // and this
        { typeof(LooseEnds), new Entry { Tagline = "Tidy up in space. Nobody says you're wrong", Draw = Astronauts, Start = 0.4f } }, // and this
        { typeof(Ricochet), new Entry { Tagline = "Bend, or break", Draw = Dodgers, Start = 1.0f } }, // and this
        { typeof(SmallGods), new Entry { Tagline = "Raise a planet. Flick sugar at theirs", Draw = Tea, Start = 0.4f } }, // drawn by its own shaders
        { typeof(EyeSpy), new Entry { Tagline = "Same list, two pairs of eyes", Draw = Searchers, Start = 0.5f } }, // printed by the game's own press
        { typeof(SoldSeparately), new Entry { Tagline = "Ten darts each. No batteries", Draw = Shootout, Start = 0.55f } }, // and this
        { typeof(Pushover), new Entry { Tagline = "Coins do the shoving", Draw = Teetering, Start = 0.35f } }, // drawn by its own shaders
        { typeof(Again), new Entry { Tagline = "25 seconds. Nine tries. All of you", Draw = Selves, Start = 0.5f } }, // drawn by its own shaders
        { typeof(PostHaste), new Entry { Tagline = "Two old masters, four wet posts", Draw = Masters, Start = 1.35f } }, // painted by its own shaders
        { typeof(PopEm), new Entry { Tagline = "You brought guns to a dart game", Draw = Poppers, Start = 0.6f } }, // drawn with its own shaders
        { typeof(MixedSignals), new Entry { Tagline = "Everything has its slot. Until it doesn't", Draw = Sorters, Start = 0.5f } }, // drawn by its own shaders
        { typeof(KickTheCan), new Entry { Tagline = "One can. Two kids. All clay", Draw = Kicked, Start = 0.5f } }, // filmed with its own shaders
        { typeof(BigAir), new Entry { Tagline = "Land it, or lose it all", Draw = Flyers, Start = 0.3f } }, // its own models
        { typeof(DrawTheLine), new Entry { Tagline = "One sheet of paper. One of you has the pencil", Draw = Pencilled, Start = 0.4f } }, // drawn by the game itself
        { typeof(SpareParts), new Entry { Tagline = "Build a robot. Wreck theirs", Draw = Scrapped, Start = 0.4f } }, // a moment of a real fight
        { typeof(RabbitHole), new Entry { Tagline = "Down, down, down. Mind the furniture", Draw = Tumblers, Start = 0.5f } }, // drawn by its own shaders
        { typeof(RobbersAndRobbers), new Entry { Tagline = "Same mansion, same night, two sacks", Draw = Burglars, Start = 0.5f } }, // painted by its own shaders
        { typeof(LaserTag), new Entry { Tagline = "Tag them. Break their tower. Mind your battery", Draw = Taggers, Start = 0.35f } }, // drawn by its own shaders
        { typeof(RunItBack), new Entry { Tagline = "Film a run. Dare them to copy it", Draw = Copycats, Start = 0.5f } }, // moments of a real game
        { typeof(WishYouWereHere), new Entry { Tagline = "Steal the sea, one bucket at a time", Draw = Bathers, Start = 0.5f } }, // a poster by its own shaders
        { typeof(MoonRace), new Entry { Tagline = "One small step. Lots of tape", Draw = Astronomers, Start = 0.5f } }, // a moment of the game itself
        { typeof(SplashPage), new Entry { Tagline = "A manga that hits back", Draw = Panels, Start = 1f } }, // drawn by itself
        { typeof(PointedOut), new Entry { Tagline = "Find them in the crowd. Or be found", Draw = Pointers, Start = 0.6f } }, // moments of a real game
        { typeof(SayCheese), new Entry { Tagline = "Same list, five thousand people, two phones", Draw = Photographers, Start = 1.2f } }, // its own hall
        { typeof(TinBull), new Entry { Tagline = "Stay on for longer", Draw = Rodeo, Start = 0.3f } }, // a silent film by its own shaders
        { typeof(Shotgun), new Entry { Tagline = "Grab the good stuff. Run for the front seat", Draw = Runaways, Start = 0.5f } }, // a moment of the game, by its own shaders
        { typeof(LooseBall), new Entry { Tagline = "It's not a foul if you're the ball", Draw = Footballers, Start = 0.5f } }, // a scene in its own stadium
        { typeof(ShortCircuit), new Entry { Tagline = "Small cars. Large egos. Mind the cat", Draw = RemoteRacers, Start = 0.4f } }, // a moment of a real race
        { typeof(HangTime), new Entry { Tagline = "Keep swinging. It's a long way down", Draw = Swingers, Start = 0.4f } }, // drawn by its own shaders
        { typeof(QuietPlease), new Entry { Tagline = "She can't see you. She can hear you", Draw = Shushed, Start = 0.4f } }, // drawn by its own shaders
        { typeof(YouWatchIt), new Entry { Tagline = "It only moves when you don't look", Draw = Creeper, Start = 0.4f } }, // the game's own pictures
        { typeof(GuestOfHorror), new Entry { Tagline = "Dinner is served. Don't stay for it", Draw = Guests, Start = 0.4f } }, // moments of the game, by its own shaders
        { typeof(HardShoulder), new Entry { Tagline = "Don't slow down. Don't look up", Draw = Trucker, Start = 0.4f } }, // both of its films
        { typeof(SmallWheels), new Entry { Tagline = "The floor is off limits", Draw = Fingerboards, Start = 0.4f } }, // a moment of a real race
        { typeof(LastTwoStanding), new Entry { Tagline = "Two walked in. The street keeps one", Draw = Survivors, Start = 0.4f } }, // a scene in its own street
        { typeof(DoubleTime), new Entry { Tagline = "Shoot on the beat, or get zapped", Draw = Marksman, Start = 0.6f } }, // a moment of a real run
        { typeof(FloorModel), new Entry { Tagline = "Act natural. You're a chair", Draw = Furniture, Start = 0.1f } }, // drawn by its own shaders
        { typeof(DressCode), new Entry { Tagline = "Kung fu in light. Don't be there when it lands", Draw = Mannequins, Start = 0.5f } }, // drawn by its own shaders
        { typeof(HalfLight), new Entry { Tagline = "1,000 mph, and the roof is road too", Draw = Lights, Start = 0.2f } }, // moments of the game, by its own shaders
        { typeof(BigCrunch), new Entry { Tagline = "Move your galaxy. Feed theirs too much", Draw = Universe, Start = 0.2f } }, // moments of the game, by its own shaders
        { typeof(SplitTheParty), new Entry { Tagline = "Three heroes each. One dragon. Mind the chests", Draw = Dungeon, Start = 0.9f } }, // moments of the game, by its own shaders
        { typeof(NoPicnic), new Entry { Tagline = "Guard your lunch. Send ants to theirs", Draw = Thieves, Start = 0.2f } }, // drawn by its own shaders
        { typeof(Handoff), new Entry { Tagline = "Trust them. Or don't.", Draw = Dealers, Start = 0.4f } }, // drawn by its own shaders; it's the wildcard, so it isn't in the menu
    };

    static readonly Entry Plain = new Entry { Tagline = "Red against blue", Draw = Duel };
    static readonly Exhibit dice = new Exhibit(Scenes.Dice), siegeTools = new Exhibit(Scenes.SiegeTools);
    static bool opened;

    static Entry Find(Type game) => All.TryGetValue(game, out var e) ? e : Plain;

    public static string Tagline(Type game) => Find(game).Tagline;

    /// <summary>Call every frame that the menu is up: has the pictures made, and takes in what is ready.</summary>
    public static void Prepare()
    {
        if (!opened) Gallery.Open(new[] { dice }.Concat(All.Values.Select(e => e.Scene).Where(s => s != null)).Concat(new[] { siegeTools }));
        opened = true;
        Gallery.Collect();
    }

    /// <summary>Draw a game's picture into `r`; t = seconds it has been playing.</summary>
    public static void Draw(Type game, Rect r, float t)
    {
        if (Event.current.type != EventType.Repaint) return;
        var e = Find(game);
        Show(e.Scene, r, c => e.Draw(c, e.Start + t));
    }

    static void Show(Exhibit scene, Rect r, Action<Canvas> draw)
    {
        var empty = new Color(0.07f, 0.08f, 0.12f);
        if (scene != null && scene.Layers == null) { UI.Fill(r, empty); return; }
        GUI.BeginClip(r); // coordinates inside start at its corner
        var c = new Canvas(r.width, r.height, scene);
        draw(c);
        float seen = scene == null ? 1f : (Time.unscaledTime - scene.Since) / 0.35f;
        if (seen < 1f) UI.Fill(c.Area, UI.Alpha(empty, 1f - seen));
        GUI.EndClip();
    }

    /// <summary>The "all games" picture: two dice, red against blue. `turn` counts throws; `since` = seconds since the last one.</summary>
    public static void Dice(Rect r, int turn, float since)
    {
        if (Event.current.type != EventType.Repaint) return;
        Show(dice, r, c =>
        {
            const float roll = 0.7f;
            bool rolling = since < roll;
            float left = 1f - Mathf.Clamp01(since / roll), wide = Mathf.Min(c.Reach.x - 60f, 82f);
            c.Layer(0, new Shift(0f, 0f, 1.02f + 0.04f * left));
            for (int i = 0; i < 2; i++)
            {
                int face = (turn * 5 + i * 3) % 6;
                if (rolling) face = (int)(since * 16f) % 2 == 0 ? 6 + (int)(since * 8f + i) % 2 : (face + 1 + (int)(since * 14f)) % 6;
                float hop = 46f * Mathf.Abs(Mathf.Sin(since / roll * Mathf.PI * 2f + i * 0.5f)) * left, x = (i * 2 - 1) * (wide - 30f * left), y = 6f + i * 8f;
                c.Glow(x, y + 40f, 62f - hop * 0.3f, new Color(0, 0, 0, 0.62f - hop * 0.006f));
                c.Glow(x, y, 88f, UI.Alpha(Make.PlayerColors[i], 0.35f));
                c.Layer(1 + i * 8 + face, new Shift(x, y - hop, 1.12f));
            }
            float flash = rolling ? 0f : Mathf.Exp(-(since - roll) * 7f);
            if (flash > 0.02f) c.Glow(0, 0, 150f, new Color(1f, 0.93f, 0.8f, 0.45f * flash));
        });
    }

    /// <summary>A layer's movement: by x and y, and sized around a point.</summary>
    readonly struct Shift
    {
        readonly float x, y, scale, cx, cy;

        public Shift(float x, float y, float scale = 1f, float cx = 0f, float cy = 0f) { this.x = x; this.y = y; this.scale = scale; this.cx = cx; this.cy = cy; }

        /// <summary>Where a spot on the layer ends up.</summary>
        public Vector2 Of(float px, float py) => new Vector2(cx + (px - cx) * scale + x, cy + (py - cy) * scale + y);
        public float Scale => scale;
    }

    readonly struct Canvas
    {
        public readonly Rect Area;
        readonly Vector2 mid;
        readonly float k;
        readonly Exhibit scene;

        public Canvas(float width, float height, Exhibit scene)
        {
            Area = new Rect(0, 0, width, height);
            mid = Area.center;
            // Show the whole canvas; but in a very wide or tall tile, fill it rather than show the picture's edges.
            k = Mathf.Max(Mathf.Min(width / Width, height / Height), Mathf.Max(width, height) / (Scene.Size - 14f));
            this.scene = scene;
        }

        Rect At(float x, float y, float w, float h) => new Rect(mid.x + (x - w / 2f) * k, mid.y + (y - h / 2f) * k, w * k, h * k);

        /// <summary>One of the scene's layers.</summary>
        public void Layer(int i, Shift s, float alpha = 1f)
        {
            var print = scene.Layers[i];
            var a = print.Area;
            var at = s.Of(a.center.x, a.center.y);
            UI.Image(At(at.x, at.y, a.width * s.Scale, a.height * s.Scale), print.Texture, alpha);
        }

        /// <summary>A picture as big as a scene.</summary>
        public void Image(Texture picture, Shift s, float alpha = 1f)
        {
            var at = s.Of(0f, 0f);
            UI.Image(At(at.x, at.y, Scene.Size * s.Scale, Scene.Size * s.Scale), picture, alpha);
        }

        /// <summary>Where a spot that the scene marked is now.</summary>
        public Vector2 Mark(int i, Shift s) => s.Of(scene.Marks[i].x, scene.Marks[i].y);

        // x, y = the middle of the shape
        public void Box(float x, float y, float w, float h, Color c) => UI.Fill(At(x, y, w, h), c);
        public void Dot(float x, float y, float radius, Color c) => UI.Circle(At(x, y, radius * 2f, radius * 2f), c);
        public void Oval(float x, float y, float w, float h, Color c) => UI.Circle(At(x, y, w, h), c);
        public void Glow(float x, float y, float radius, Color c) => UI.Glow(At(x, y, 0, 0).center, radius * k, c);
        public void Glow(Vector2 at, float radius, Color c) => Glow(at.x, at.y, radius, c);

        public void Heart(float x, float y, float size, Color c) => UI.Heart(At(x, y, 0, 0).center, size * k, c);

        /// <summary>A soft shadow on the ground.</summary>
        public void Shade(float x, float y, float w, float h, float dark) => UI.Glow(At(x, y, w, h), new Color(0, 0, 0, dark));

        /// <summary>A four-pointed twinkle.</summary>
        public void Spark(Vector2 at, float size, Color c)
        {
            if (size <= 0f) return;
            Glow(at.x, at.y, size, UI.Alpha(c, c.a * 0.7f));
            UI.Glow(At(at.x, at.y, size * 2.6f, size * 0.22f), c);
            UI.Glow(At(at.x, at.y, size * 0.22f, size * 2.6f), c);
        }

        /// <summary>How far the visible area reaches from the middle, in canvas units.</summary>
        public Vector2 Reach => new Vector2(mid.x / k, mid.y / k);
    }

    static readonly Color Red = Make.PlayerColors[0], Blue = Make.PlayerColors[1];

    static float Sin(float v) => Mathf.Sin(v);
    /// <summary>0..1 while t goes from a to b.</summary>
    static float Ramp(float a, float b, float t) => Mathf.Clamp01((t - a) / (b - a));
    /// <summary>A number from 0 to 1 that belongs to i.</summary>
    static float Odd(int i, float seed) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + seed * 78.233f) * 43758.55f, 1f);

    // ---------------------------------------------------------------- the pictures

    /// <summary>The zombie comes closer; the crosshair stops it, again and again.</summary>
    static void Zombies(Canvas c, float t)
    {
        const float shot = 2.1f;
        float p = t % 3f, hurt = p >= shot ? Mathf.Exp(-(p - shot) * 4f) : 0f, near = Ramp(0f, shot, p) * (1f - Ramp(shot, 3f, p));
        c.Layer(0, new Shift(3f * Sin(t * 0.7f), 0f, 1.03f + 0.01f * near));
        for (int i = 0; i < 5; i++) // mist
            c.Glow(Mathf.Repeat(i * 83f + t * (9f + 3f * i), 460f) - 230f, 78f + 12f * Sin(i * 2f), 90f, new Color(0.55f, 0.72f, 0.8f, 0.16f));
        var body = new Shift(3f * Sin(t * 1.9f), 4f * Mathf.Abs(Sin(t * 1.9f)) - 7f * hurt, 0.97f + 0.09f * near, 0f, 165f);
        c.Layer(1, body);
        Vector2 left = c.Mark(0, body), right = c.Mark(1, body), head = (left + right) / 2f + new Vector2(-4f, -30f);
        float burn = 0.32f + 0.12f * Sin(t * 9f);
        c.Glow(left, 26f, new Color(1f, 0.35f, 0.1f, burn));
        c.Glow(right, 26f, new Color(1f, 0.35f, 0.1f, burn));

        float kick = p >= shot ? Mathf.Exp(-(p - shot) * 9f) : 0f, gap = 11f + 13f * kick;
        if (kick > 0.1f) c.Glow(head, 110f, new Color(1f, 0.85f, 0.5f, kick * 0.8f));
        for (int pass = 0; pass < 2; pass++) // a dark edge, then the hair
        {
            float fat = pass == 0 ? 2.2f : 0f;
            var hair = pass == 0 ? new Color(0, 0, 0, 0.55f) : Color.white;
            c.Box(head.x - gap - 8f, head.y, 16f + fat, 2.6f + fat, hair);
            c.Box(head.x + gap + 8f, head.y, 16f + fat, 2.6f + fat, hair);
            c.Box(head.x, head.y - gap - 8f, 2.6f + fat, 16f + fat, hair);
            c.Box(head.x, head.y + gap + 8f, 2.6f + fat, 16f + fat, hair);
        }
    }

    /// <summary>Red and blue take turns to jump for the crown.</summary>
    static void Climb(Canvas c, float t)
    {
        c.Layer(0, new Shift(2f * Sin(t * 0.6f), 2f * Sin(t * 0.8f), 1.03f));
        c.Glow(0, 175f, 170f, new Color(1f, 0.35f, 0.05f, 0.45f + 0.08f * Sin(t * 3f)));
        float blue = Mathf.Abs(Sin(t * 2.6f + 1.2f)), red = Mathf.Abs(Sin(t * 2.6f));
        c.Layer(1, new Shift(-5f * blue, 10f - 20f * blue));
        c.Layer(2, new Shift(5f * red, 10f - 20f * red));
        float bob = 3f * Sin(t * 2f) + 4f;
        c.Glow(3f, -108f + bob, 100f, new Color(1f, 0.85f, 0.4f, 0.3f));
        c.Layer(3, new Shift(0f, bob));
        for (int i = 0; i < 4; i++)
        {
            float life = Mathf.Repeat(t * 0.7f + i * 0.25f, 1f);
            int n = i + 4 * (int)(t * 0.7f + i * 0.25f);
            c.Spark(new Vector2(-62f + 130f * Odd(n, 1f), -140f + 65f * Odd(n, 2f) + bob), 13f * Sin(life * Mathf.PI), new Color(1f, 0.97f, 0.8f, 0.95f));
        }
        for (int i = 0; i < 9; i++) // embers from the lava
        {
            float life = Mathf.Repeat(t * (0.22f + 0.1f * Odd(i, 3f)) + Odd(i, 4f), 1f);
            c.Dot(-150f + 300f * Odd(i, 5f) + 9f * Sin(t * 2f + i), 135f - 190f * life, 2.2f * (1f - life), new Color(1f, 0.75f, 0.3f, 0.9f * (1f - life)));
        }
    }

    static readonly Texture2D[] sumo = new Texture2D[4];

    /// <summary>Sumo Ring: they charge, clash, and off blue goes. Art/SumoRing/menu.py drew each moment.</summary>
    static void Sumo(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.13f, 0.25f, 0.42f));
        for (int i = 0; i < sumo.Length; i++) if (sumo[i] == null) sumo[i] = Resources.Load<Texture2D>("SumoRing/Menu" + i);
        foreach (var p in sumo) if (p == null) return;
        const float round = 2.4f, near = 0.55f, clash = 0.8f, off = 0.98f, back = 1.9f;
        float now = Mathf.Repeat(t, round), hit = now >= clash && now < back ? Mathf.Exp(-(now - clash) * 8f) : 0f;
        int moment = now < near || now >= back ? 0 : now < clash ? 1 : now < off ? 2 : 3;
        c.Image(sumo[moment], new Shift(3f * hit * Sin(now * 70f), 2f * hit * Sin(now * 57f), 1.02f + 0.05f * hit));
    }

    /// <summary>The scope sways over a rival, whose own scope catches the sun.</summary>
    static void Snipers(Canvas c, float t)
    {
        float p = t % 4f, kick = p > 3f ? Mathf.Exp(-(p - 3f) * 7f) : 0f;
        var world = new Shift(9f * Sin(t * 0.8f), 7f * Sin(t * 1.23f) + 26f * kick, 1.1f + 0.05f * kick);
        c.Layer(0, world);
        var glass = c.Mark(0, world);
        float glint = Mathf.Pow(Mathf.Max(0f, Sin(t * 1.05f)), 3f);
        c.Glow(glass, 26f + 26f * glint, new Color(0.85f, 0.95f, 1f, 0.35f + 0.5f * glint));
        c.Spark(glass, 46f * glint, new Color(1f, 1f, 1f, 0.95f));
        if (kick > 0.05f) c.Glow(0, 60f, 170f, new Color(1f, 0.85f, 0.55f, 0.75f * kick));
        c.Layer(1, new Shift(0f, 9f * kick));
        c.Dot(0, 9f * kick, 1.6f, new Color(1f, 0.2f, 0.15f));
    }

    /// <summary>Two cans shake and spray at each other.</summary>
    static void Sprayers(Canvas c, float t)
    {
        c.Layer(0, new Shift(2f * Sin(t * 0.6f), 0f, 1.03f));
        var blue = new Shift(2f * Sin(t * 23f), 4f * Sin(t * 2.4f + 1f));
        var red = new Shift(2f * Sin(t * 21f + 2f), 4f * Sin(t * 2.4f));
        c.Layer(1, blue);
        c.Layer(2, red);
        for (int side = 0; side < 2; side++)
        {
            var from = side == 0 ? c.Mark(1, red) : c.Mark(0, blue);
            float way = side == 0 ? 1f : -1f;
            var color = side == 0 ? new Color(0.98f, 0.22f, 0.18f) : new Color(0.16f, 0.5f, 1f);
            for (int i = 0; i < 26; i++) // mist, then drops
            {
                bool drop = i >= 16;
                float life = Mathf.Repeat(t * (drop ? 0.9f : 1.3f) + i * 0.6180339f, 1f), spread = (Odd(i, side + 1f) - 0.5f) * 2f;
                float x = from.x + way * (6f + (drop ? 120f : 92f) * life), y = from.y + spread * (drop ? 46f : 34f) * life + (drop ? 130f : 16f) * life * life;
                if (drop) c.Dot(x, y, 1.6f + 3.4f * Odd(i, 7f) * (1f - 0.4f * life), UI.Alpha(color, Mathf.Clamp01(6f * (1f - life))));
                else c.Glow(x, y, 9f + 42f * life, UI.Alpha(color, 0.75f * (1f - life)));
            }
        }
    }

    /// <summary>The archer takes aim, lets go, and takes the next arrow.</summary>
    static void Archers(Canvas c, float t)
    {
        c.Layer(0, new Shift(3f * Sin(t * 0.5f), 0f, 1.03f));
        const float loose = 2.2f, ready = 2.75f;
        float p = t % 3.2f, breath = Sin(t * 1.6f), kick = p > loose ? Mathf.Exp(-(p - loose) * 6f) : 0f;
        var body = new Shift(-1.5f - 1.5f * breath + 6f * kick, 2f * breath, 1.02f, -60f, 165f);
        c.Layer(1, body);
        var tip = c.Mark(0, body);
        if (p < loose || p > ready)
        {
            c.Layer(2, body, p < loose ? 1f : Ramp(ready, 3.1f, p));
            c.Spark(tip, 19f * Ramp(loose - 0.7f, loose, p), new Color(1f, 1f, 1f, 0.95f));
        }
        else
        {
            float far = 900f * (p - loose);
            if (far < 330f) c.Layer(2, new Shift(far, -0.04f * far, 1.02f, -60f, 165f));
            for (int i = 0; i < 12; i++) c.Glow(tip.x - 120f + i * 18f, tip.y, 7f, new Color(1f, 1f, 1f, 0.35f * (1f - Ramp(loose, ready - 0.15f, p))));
        }
        for (int i = 0; i < 6; i++) // leaves
        {
            float life = Mathf.Repeat(t * (0.12f + 0.06f * Odd(i, 1f)) + Odd(i, 2f), 1f);
            c.Dot(180f - 360f * life, -60f + 160f * Odd(i, 3f) + 14f * Sin(t * 1.8f + i * 2f), 2.2f, new Color(0.62f, 0.8f, 0.25f, 0.9f));
        }
    }

    /// <summary>Flat out: flames, and lights that rush by.</summary>
    static void Racers(Canvas c, float t)
    {
        c.Layer(0, new Shift(2f * Sin(t * 0.9f), 0f, 1.03f));
        for (int i = 0; i < 16; i++) // from the far end of the road towards you
        {
            float life = Mathf.Repeat(t * 1.15f + Odd(i, 1f), 1f), near = life * life * life, side = i % 2 == 0 ? -1f : 1f, x = side * (6f + (210f + 60f * Odd(i, 2f)) * near), y = -60f + (150f * Odd(i, 3f) - 45f) * near;
            var color = i % 2 == 0 ? new Color(0.3f, 0.9f, 1f, 0.85f * life) : new Color(1f, 0.35f, 0.7f, 0.85f * life);
            for (int k = 0; k < 7; k++) c.Dot(x * (1f - 0.015f * k), -60f + (y + 60f) * (1f - 0.015f * k), (0.4f + 2.2f * near) * (1f - 0.12f * k), color);
        }
        var blue = new Shift(4f * Sin(t * 1.7f), 0.8f * Sin(t * 33f));
        var red = new Shift(5f * Sin(t * 1.3f + 1f), 0.8f * Sin(t * 29f));
        c.Layer(1, blue);
        for (int i = 0; i < 2; i++) Flame(c, c.Mark(i, blue), 14f, t + i * 0.3f);
        c.Layer(2, red);
        for (int i = 2; i < 4; i++) Flame(c, c.Mark(i, red), 20f, t + i * 0.3f);
    }

    static void Flame(Canvas c, Vector2 at, float size, float t)
    {
        float wave = 1f + 0.14f * Sin(t * 47f) + 0.1f * Sin(t * 31f);
        c.Glow(at, size * 2.6f * wave, new Color(0.15f, 0.45f, 1f, 0.55f));
        c.Glow(at, size * 1.3f * wave, new Color(0.4f, 0.8f, 1f, 0.9f));
        c.Glow(at, size * 0.8f, Color.white);
    }

    /// <summary>Fists meet, and part, and meet.</summary>
    static void Fighters(Canvas c, float t)
    {
        float beat = Mathf.Repeat(t * 1.1f, 1f), apart = 17f * Sin(Mathf.Pow(beat, 0.7f) * Mathf.PI), hit = 1f - Ramp(0f, 0.42f, beat), shake = 4f * Mathf.Exp(-beat * 12f);
        c.Layer(0, new Shift(shake * Sin(t * 70f), shake * Sin(t * 57f), 1.05f));
        c.Layer(1, new Shift(apart, 2f * Sin(beat * Mathf.PI * 2f)));
        c.Layer(2, new Shift(-apart, 2f * Sin(beat * Mathf.PI * 2f)));
        if (hit > 0f) c.Layer(3, new Shift(0f, 0f, 0.55f + 0.6f * Mathf.Sqrt(1f - hit) + 0.1f * hit, 0f, 11f), Mathf.Clamp01(hit * 3f));
    }

    /// <summary>They strike, lock blades and push each other off, lit by nothing else.</summary>
    static void Sabers(Canvas c, float t)
    {
        float p = t % 2.6f, apart = 20f * (p < 0.5f ? 1f - Ramp(0.28f, 0.5f, p) : Mathf.SmoothStep(0f, 1f, Ramp(1.9f, 2.25f, p))), hit = p < 0.5f ? 0f : Mathf.Exp(-(p - 0.5f) * 6f);
        bool locked = p >= 0.5f && p < 1.95f;
        float strain = locked ? 1.3f * Sin(t * 61f) + 5f * Sin((p - 0.5f) * 4.3f) : 0f;
        c.Layer(0, new Shift(3f * hit * Sin(t * 70f), 3f * hit * Sin(t * 57f), 1.04f));
        var blue = new Shift(apart + strain, 1.5f * Sin(t * 2.3f));
        var red = new Shift(-apart + strain, 1.5f * Sin(t * 2.1f + 1f));
        c.Layer(1, blue);
        c.Layer(2, red);
        Vector2 a = c.Mark(0, blue), b = c.Mark(1, blue), d = c.Mark(2, red), e = c.Mark(3, red);
        for (int i = 0; i <= 6; i++)
        {
            float pulse = 0.17f + 0.02f * Sin(t * 43f + i);
            c.Glow(Vector2.Lerp(a, b, i / 6f), 46f, new Color(0.12f, 0.36f, 1f, pulse));
            c.Glow(Vector2.Lerp(d, e, i / 6f), 46f, new Color(1f, 0.1f, 0.06f, pulse));
        }
        for (int i = 0; i <= 18; i++) // close to the blade
        {
            c.Glow(Vector2.Lerp(a, b, i / 18f), 12f, new Color(0.25f, 0.5f, 1f, 0.5f));
            c.Glow(Vector2.Lerp(d, e, i / 18f), 12f, new Color(1f, 0.2f, 0.14f, 0.5f));
        }
        c.Layer(3, blue);
        c.Layer(4, red);
        if (!locked) return;
        var cross = new Vector2((a.x + b.x + d.x + e.x) / 4f, 0f);
        cross.y = Mathf.Lerp(a.y, b.y, Mathf.InverseLerp(a.x, b.x, cross.x));
        c.Glow(cross, 34f + 80f * hit, new Color(1f, 0.85f, 0.6f, 0.45f + 0.5f * hit));
        c.Spark(cross, 20f + 30f * hit + 4f * Sin(t * 37f), new Color(1f, 0.97f, 0.88f, 0.95f));
        for (int i = 0; i < 10; i++) // sparks
        {
            float life = Mathf.Repeat(t * (1.5f + Odd(i, 1f)) + Odd(i, 2f), 1f), way = Odd(i + 10 * (int)(t * 2f), 3f) * 2f * Mathf.PI, far = 62f * life;
            c.Dot(cross.x + far * Mathf.Cos(way), cross.y + far * Sin(way) * 0.7f + 46f * life * life, 1.9f * (1f - life), new Color(1f, 0.8f, 0.45f, 1f - life));
        }
    }

    /// <summary>Two streams of magic push against each other.</summary>
    static void Wizards(Canvas c, float t)
    {
        Color fire = new Color(1f, 0.42f, 0.10f), ice = new Color(0.2f, 0.6f, 1f);
        float strain = Sin(t * 1.7f) + 0.4f * Sin(t * 4.1f), beat = 1f + 0.12f * Sin(t * 47f);
        c.Layer(0, new Shift(1.2f * Sin(t * 61f), 1.2f * Sin(t * 53f), 1.03f));
        var blue = new Shift(2.5f * strain + 0.6f * Sin(t * 57f), 1.2f * Sin(t * 2.3f));
        var red = new Shift(2.5f * strain + 0.6f * Sin(t * 49f), 1.2f * Sin(t * 2.1f + 1f));
        c.Layer(1, blue);
        c.Layer(2, red);
        Vector2 a = c.Mark(0, red), b = c.Mark(1, blue), x = Vector2.Lerp(a, b, 0.5f + 0.16f * strain);
        c.Glow(x, 105f * beat, new Color(0.75f, 0.6f, 1f, 0.4f));
        for (int side = 0; side < 2; side++)
        {
            var from = side == 0 ? a : b;
            var color = side == 0 ? fire : ice;
            c.Glow(from, 26f, new Color(color.r, color.g, color.b, 0.6f));
            for (int strand = 0; strand < 3; strand++)
                for (int i = 0; i <= 22; i++) // a stream that wriggles, thickest in the middle
                {
                    float k = i / 22f, wave = Mathf.Sin(k * Mathf.PI) * 7f * Sin(k * 9f + strand * 2.1f - t * (13f + 3f * strand));
                    var at = Vector2.Lerp(from, x, k) + new Vector2(0f, wave);
                    c.Glow(at, 11f, new Color(color.r, color.g, color.b, 0.34f));
                    c.Dot(at.x, at.y, 1.5f, new Color(0.6f + 0.4f * color.r, 0.6f + 0.4f * color.g, 0.6f + 0.4f * color.b, 0.9f));
                }
        }
        c.Glow(x, 34f * beat, new Color(1f, 0.95f, 1f, 0.8f));
        c.Spark(x, 27f * beat, new Color(1f, 0.97f, 1f, 0.95f));
        for (int i = 0; i < 16; i++) // sparks
        {
            float life = Mathf.Repeat(t * (1.2f + Odd(i, 1f)) + Odd(i, 2f), 1f), way = Odd(i + 16 * (int)(t * 2f), 3f) * 2f * Mathf.PI, far = 74f * life;
            var color = i % 2 == 0 ? fire : ice;
            c.Dot(x.x + far * Mathf.Cos(way), x.y + far * Sin(way) * 0.8f + 40f * life * life, 2.1f * (1f - life), new Color(0.3f + 0.7f * color.r, 0.3f + 0.7f * color.g, 0.3f + 0.7f * color.b, 1f - life));
        }
    }

    /// <summary>Fire and ice meet in the middle; now one gains, now the other.</summary>
    static void Rivals(Canvas c, float t)
    {
        const float round = 5.2f;
        float p = t % round, on = Ramp(0.35f, 0.5f, p) * (1f - Ramp(4.5f, 4.7f, p)), hit = p < 0.5f ? 0f : Mathf.Exp(-(p - 0.5f) * 5f), rise = 1f - Ramp(0f, 0.4f, p) + Ramp(4.7f, round, p);
        float shake = on * (1f + 5f * hit);
        c.Layer(0, new Shift(shake * Sin(t * 57f), shake * Sin(t * 71f), 1.04f));
        var tarn = new Shift(2f * on + 5f * hit + 2f * Sin(t * 1.3f), 4f * Sin(t * 1.7f) + 5f);
        var kiln = new Shift(-2f * on - 5f * hit + 2f * Sin(t * 1.1f + 1f), 4f * Sin(t * 1.5f + 2f) + 5f);
        Color ice = new Color(0.25f, 0.8f, 1f), fire = new Color(1f, 0.42f, 0.1f);
        float beat = 0.8f + 0.2f * Sin(t * 23f);
        c.Glow(kiln.Of(-100f, -8f), 105f, UI.Alpha(fire, (0.28f + 0.2f * on) * beat)); // auras
        c.Glow(tarn.Of(100f, -8f), 105f, UI.Alpha(ice, (0.26f + 0.2f * on) * beat));
        c.Layer(1, tarn);
        c.Layer(2, kiln);
        Vector2 a = c.Mark(1, kiln), b = c.Mark(0, tarn), mid = Vector2.Lerp(a, b, 0.5f + on * 0.16f * Sin((p - 0.5f) * 2.4f));
        float gather = Mathf.Clamp01(rise);
        c.Glow(a, 16f + 14f * gather, UI.Alpha(fire, 0.8f)); c.Glow(b, 16f + 14f * gather, UI.Alpha(ice, 0.8f));
        c.Spark(a, 9f + 9f * gather, new Color(1f, 0.9f, 0.7f, 0.9f)); c.Spark(b, 9f + 9f * gather, new Color(0.85f, 1f, 1f, 0.9f));
        if (on > 0f)
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i <= 16; i++)
                {
                    float u = i / 16f, wide = new[] { 30f, 15f, 8f }[pass] * (1f + 0.12f * Sin(t * 40f + i * 1.9f)) * on;
                    c.Glow(Vector2.Lerp(a, mid, u), wide, pass == 2 ? new Color(1f, 0.95f, 0.8f, 0.8f) : UI.Alpha(fire, pass == 0 ? 0.3f : 0.65f));
                    c.Glow(Vector2.Lerp(b, mid, u), wide, pass == 2 ? new Color(0.9f, 1f, 1f, 0.8f) : UI.Alpha(ice, pass == 0 ? 0.3f : 0.65f));
                }
        if (on <= 0f) return;
        c.Glow(mid, (44f + 80f * hit) * on * beat, new Color(1f, 0.95f, 0.9f, 0.7f));
        c.Spark(mid, (26f + 26f * hit) * on * beat, new Color(1f, 1f, 1f, 0.95f));
        for (int i = 0; i < 16; i++)
        {
            float life = Mathf.Repeat(t * (1.4f + Odd(i, 1f)) + Odd(i, 2f), 1f), way = Odd(i + 16 * (int)(t * 2f), 3f) * 2f * Mathf.PI, far = 84f * life;
            var tint = i % 2 == 0 ? fire : ice;
            c.Dot(mid.x + far * Mathf.Cos(way), mid.y + far * Sin(way) * 0.8f, 2.2f * (1f - life), new Color(tint.r * 0.6f + 0.4f, tint.g * 0.6f + 0.4f, tint.b * 0.6f + 0.4f, 1f - life));
        }
    }

    /// <summary>The monster leans in; the flashlight shakes. An old film of it, through a projector.</summary>
    static void Night(Canvas c, float t)
    {
        // 18 pictures a second, and none of them quite where the last one was.
        int tick = Mathf.FloorToInt(t * 18f);
        float f = tick / 18f, wx = 0.7f * Sin(tick * 0.9f), wy = Odd(tick, 1f) * 1.6f - 0.8f;
        c.Layer(0, new Shift(3f * Sin(f * 0.4f) + wx, wy, 1.03f));
        float loom = 0.5f + 0.5f * Sin(f * 1.1f);
        var beast = new Shift(-5f * loom + 0.6f * Sin(f * 19f) + wx, 4f * loom + wy, 1f + 0.045f * loom, 60f, 150f);
        c.Layer(1, beast);
        float burn = 0.75f + 0.2f * Sin(f * 13f) * Sin(f * 5f);
        for (int i = 0; i < 2; i++) c.Glow(c.Mark(i, beast), 20f, new Color(1f, 1f, 1f, burn));
        var small = new Shift(1.2f * Sin(f * 17f) + wx, wy);
        c.Layer(2, small);
        // The beam, as a row of ever wider glows.
        Vector2 from = c.Mark(2, small), to = c.Mark(0, beast) + new Vector2(20f, 40f);
        for (int i = 0; i < 9; i++)
        {
            float k = (i + 0.5f) / 9f;
            c.Glow(Vector2.Lerp(from, to, k), 10f + 44f * k, new Color(1f, 1f, 0.97f, 0.3f * (1f - 0.6f * k) * (0.9f + 0.1f * Sin(f * 23f))));
        }
        c.Glow(from, 15f, new Color(1f, 1f, 0.97f, 0.9f));
        for (int i = 0; i < 4; i++) // ground mist
            c.Glow(Mathf.Repeat(i * 110f + f * (7f + 3f * i), 440f) - 220f, 128f, 95f, new Color(0.8f, 0.8f, 0.78f, 0.2f));

        // Scratches run on for half a second, dirt lasts one picture.
        var r = c.Reach;
        for (int i = 0; i < 3; i++) c.Box((Odd(i + tick / 9 * 5, 2f) * 2f - 1f) * r.x + Odd(tick, 3f), 0f, 0.7f, r.y * 2f, i == 1 ? new Color(0f, 0f, 0f, 0.35f) : new Color(1f, 1f, 0.97f, 0.3f));
        for (int i = 0; i < 9; i++)
        {
            int seed = i + tick * 9 % 4001;
            c.Dot((Odd(seed, 4f) * 2f - 1f) * r.x, (Odd(seed, 5f) * 2f - 1f) * r.y, 0.4f + 1.5f * Mathf.Pow(Odd(seed, 6f), 4f), i % 3 == 0 ? new Color(0f, 0f, 0f, 0.7f) : new Color(1f, 1f, 0.97f, 0.75f));
        }
        c.Box(0f, 0f, r.x * 2f, r.y * 2f, new Color(0f, 0f, 0f, 0.13f * Odd(tick, 7f)));
        for (int i = 0; i < 4; i++) c.Shade((i % 2 * 2 - 1) * r.x, (i / 2 * 2 - 1) * r.y, r.x * 1.3f, r.y * 1.3f, 0.75f); // the lamp hardly reaches the corners
    }

    /// <summary>The thief tiptoes; the guard's torch finds them; the lasers flicker and the alarm goes round.</summary>
    static void Robbery(Canvas c, float t)
    {
        c.Layer(0, new Shift(2f * Sin(t * 0.5f), 0f, 1.03f));
        for (int i = -1; i <= 1; i += 2) c.Glow(i * c.Reach.x, -c.Reach.y, 210f, new Color(1f, 0.08f, 0.06f, 0.6f * Mathf.Max(0f, i * Sin(t * 4.2f))));
        var guard = new Shift(2.5f * Sin(t * 5f), -1.5f * Mathf.Abs(Sin(t * 5f)), 1f, -60f, 120f);
        float step = Mathf.Abs(Sin(t * 2.4f));
        var thief = new Shift(3f * Sin(t * 1.2f), -5f * step, 1f);
        c.Layer(1, guard);
        c.Layer(2, thief);
        // The torch: a row of ever wider glows, from the guard to the thief.
        Vector2 from = c.Mark(0, guard), to = c.Mark(1, thief) + new Vector2(-4f, -34f + 16f * Sin(t * 1.7f));
        for (int i = 0; i < 9; i++)
        {
            float k = (i + 0.5f) / 9f;
            c.Glow(Vector2.Lerp(from, to, k), 12f + 50f * k, new Color(1f, 0.93f, 0.7f, 0.36f * (1f - 0.6f * k)));
        }
        c.Spark(from, 20f, new Color(1f, 0.97f, 0.85f, 0.95f));
        c.Spark(c.Mark(1, thief) + new Vector2(18f, -10f), 17f * Mathf.Max(0f, Sin(t * 3.1f)), Color.white);
        c.Layer(3, new Shift(0f, 0f), 0.85f + 0.15f * Sin(t * 31f));
    }

    /// <summary>It comes closer by television light, a step at every cut, and the hand in front of it shakes. All of it on an old tape.</summary>
    static void Curse(Canvas c, float t)
    {
        // The picture on the set jumps from shot to shot, and shimmers in between.
        float round = Mathf.Repeat(t, 5.2f), shot = Mathf.Floor(round * 1.35f), tick = Mathf.Floor(t * 12f);
        float Odd(float v) => Mathf.Repeat(Sin(v * 127.1f) * 43758.55f, 1f);
        float tube = 0.62f + 0.38f * Odd(shot + 3f) + 0.06f * Sin(t * 31f), near = Mathf.Clamp01(round / 4.6f), jerk = Mathf.Floor(near * 6f) / 6f, shake = 0.3f + 1.6f * Mathf.Clamp01((near - 0.8f) * 6f);
        c.Layer(0, new Shift(2f * Sin(t * 0.6f), 0f, 1.03f));
        c.Box(0f, 0f, 700f, 700f, new Color(0.03f, 0.01f, 0.04f, 0.55f * (1f - tube)));
        var it = new Shift(shake * Sin(t * 37f), shake * Sin(t * 31f), 0.86f + 0.24f * jerk, 8f, 60f);
        c.Shade(8f, 112f, 170f, 40f, 0.7f);
        c.Layer(1, it);
        for (int i = 0; i < 2; i++) c.Glow(c.Mark(i, it), 11f, new Color(1f, 0.95f, 0.8f, 0.45f + 0.2f * Sin(t * 17f)));
        Shift set = new Shift(0f, 0f), hand = new Shift(-1.5f * Sin(t * 1.9f) + 0.7f * Sin(t * 29f), 4f * Sin(t * 1.9f + 0.6f));
        var screen = c.Mark(2, set);
        c.Glow(screen, 175f, new Color(0.22f, 0.48f, 1f, 0.34f * tube));
        c.Layer(2, set);
        c.Glow(screen, 62f, new Color(0.55f, 0.78f, 1f, 0.55f * tube));
        c.Layer(3, hand);
        // Grain, and now and then a line where the tape is worn.
        for (int i = 0; i < 90; i++)
        {
            float a = Odd(i * 1.7f + tick * 0.31f), b = Odd(i * 2.3f + tick * 0.47f), size = 1.2f + 1.3f * Odd(i * 0.9f);
            c.Box((a - 0.5f) * 2f * c.Reach.x, (b - 0.5f) * 2f * c.Reach.y, size, size * 1.5f, i % 3 == 0 ? new Color(0.05f, 0.02f, 0.06f, 0.35f) : new Color(0.75f, 0.72f, 0.9f, 0.05f + 0.16f * Odd(i + tick)));
        }
        if (Odd(Mathf.Floor(tick / 5f)) > 0.7f) c.Box((Odd(tick / 5f) - 0.5f) * c.Reach.x, 0f, 1.2f, 2f * c.Reach.y, new Color(0.8f, 0.75f, 0.95f, 0.12f));
    }

    /// <summary>A burning puck goes back and forth, and each hit lights up that side.</summary>
    static void Pucks(Canvas c, float t)
    {
        const float there = 0.62f;
        float p = Mathf.Repeat(t, there * 2f) / there, across = p < 1f ? p : 2f - p, way = p < 1f ? 1f : -1f;
        float red = Mathf.Exp(-Mathf.Repeat(t, there * 2f) * 7f), blue = Mathf.Exp(-Mathf.Repeat(t - there, there * 2f) * 7f);
        c.Layer(0, new Shift(1.5f * Sin(t * 0.7f), 0f, 1.03f));
        c.Glow(-c.Reach.x, 10f, 190f, new Color(1f, 0.12f, 0.1f, 0.15f + 0.45f * red));
        c.Glow(c.Reach.x, -10f, 190f, new Color(0.1f, 0.4f, 1f, 0.15f + 0.45f * blue));
        // Drawn back before a hit, and thrown forward by it.
        float Swing(float hit) => -7f + 17f * hit;
        Shift left = new Shift(Swing(red), 1.5f * Sin(t * 3f)), right = new Shift(-Swing(blue), 1.5f * Sin(t * 3f + 1f));
        Vector2 under = c.Mark(1, left), over = c.Mark(2, right);
        c.Shade(under.x + 6f, under.y + 6f, 150f, 74f, 0.75f);
        c.Shade(over.x + 6f, over.y + 5f, 126f, 58f, 0.75f);
        c.Layer(2, right);
        // From one mallet to the other, up and down the table as it goes.
        Shift Spot(float k) => new Shift(Mathf.Lerp(-34f, 34f, k), Mathf.Lerp(15f, -11f, k));
        for (int i = 11; i >= 1; i--)
        {
            float k = across - way * i * 0.055f;
            if (k < 0f || k > 1f) continue;
            float fresh = 1f - i / 12f;
            c.Glow(c.Mark(0, Spot(k)) + new Vector2(0f, -2.5f * i * 0.5f * Mathf.Abs(Sin(t * 23f + i))), 9f + 20f * fresh, new Color(1f, 0.25f + 0.45f * fresh, 0.08f, 0.75f * fresh));
        }
        var puck = c.Mark(0, Spot(across));
        c.Shade(puck.x + 3f, puck.y + 7f, 74f, 32f, 0.7f);
        c.Glow(puck, 44f, new Color(1f, 0.45f, 0.1f, 0.55f));
        c.Layer(3, Spot(across));
        c.Layer(1, left);
        c.Spark(c.Mark(0, Spot(0f)) + new Vector2(-14f, 0f), 34f * red, new Color(1f, 0.9f, 0.7f, red));
        c.Spark(c.Mark(0, Spot(1f)) + new Vector2(14f, 0f), 34f * blue, new Color(0.8f, 0.95f, 1f, blue));
    }

    /// <summary>Red and blue take turns to jab, the other knocks it aside, and the dummy between them shakes.</summary>
    static void Stabs(Canvas c, float t)
    {
        const float beat = 1.25f, meet = 0.55f;
        float p = Mathf.Repeat(t, beat), far = p - meet, hit = far < 0f ? 0f : Mathf.Exp(-far * 6f);
        // Drawn back, thrown forward, and thrown off again.
        float lunge = p < meet ? Mathf.Pow(p / meet, 4f) : Mathf.Exp(-far * 5f), off = far < 0f ? 0f : 13f * Sin(Mathf.Min(1f, far * 3.2f) * Mathf.PI);
        bool red = Mathf.Repeat(t, beat * 2f) < beat;
        c.Layer(0, new Shift(2f * Sin(t * 0.8f), 0f, 1.03f));
        c.Shade(0f, 112f, 170f, 50f, 0.5f);
        c.Layer(1, new Shift(5f * hit * Sin(far * 26f) * (red ? 1f : -1f), 1.5f * hit, 1.02f, 0f, 120f));
        Shift Fist(float way, bool jabs) => jabs
            ? new Shift(way * (-16f + 16f * lunge) - way * off * 0.4f, 11f - 11f * lunge + off, 1f + 0.02f * lunge)
            : new Shift(way * (-7f + 7f * lunge), 5f - 5f * lunge + 2f * Sin(t * 3f), 1f);
        Shift left = Fist(1f, red), right = Fist(-1f, !red);
        c.Layer(2, right);
        c.Layer(3, left);
        var at = (c.Mark(0, right) + c.Mark(1, left)) / 2f + new Vector2(0f, -25f);
        c.Glow(at, 95f * hit, new Color(1f, 0.85f, 0.55f, 0.5f * hit));
        c.Spark(at, 34f * hit, new Color(1f, 0.95f, 0.8f, hit));
        for (int i = 0; i < 9 && far > 0f && far < 0.45f; i++)
        {
            float a = Odd(i, 3f) * Mathf.PI * 2f, d = far * (150f + 190f * Odd(i, 7f));
            c.Glow(at + new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d + 260f * far * far), 5f * (1f - far / 0.45f), new Color(1f, 0.8f, 0.4f, 1f));
        }
    }

    static void Besiegers(Canvas c, float t)
    {
        c.Layer(0, new Shift(-2f * Sin(t * 0.5f), 0f, 1.03f));
        // One boulder after another: over to the castle, a thump, and dust.
        float u = Mathf.Repeat(t / 2.6f, 1f), fly = Mathf.Clamp01((u - 0.08f) / 0.5f), jolt = u < 0.16f ? Mathf.Sin(u / 0.16f * Mathf.PI) : 0f;
        Vector2 from = new Vector2(-78f, -18f), to = new Vector2(52f, -6f), at = c.Mark(0, new Shift(0f, 0f));
        Vector2 now = Vector2.Lerp(from, to, fly) + Vector2.down * (4f * 78f * fly * (1f - fly));
        float hit = Mathf.Clamp01((u - 0.58f) / 0.34f);
        if (fly > 0f && fly < 1f)
        {
            for (int i = 1; i < 7; i++)
            {
                float k = Mathf.Max(0f, fly - i * 0.035f);
                var p = Vector2.Lerp(from, to, k) + Vector2.down * (4f * 78f * k * (1f - k));
                c.Dot(p.x, p.y, 11f - 1.4f * i, new Color(1f, 0.95f, 0.85f, 0.16f));
            }
            c.Layer(2, new Shift(now.x - at.x, now.y - at.y, Mathf.Lerp(1.15f, 0.8f, fly)));
        }
        if (hit > 0f && hit < 1f)
            for (int i = 0; i < 8; i++)
            {
                float a = i * 0.785f + 0.3f, r = 12f + 46f * hit;
                c.Glow(to + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.7f - 8f * hit), 34f, new Color(0.95f, 0.87f, 0.75f, 0.6f * (1f - hit)));
            }
        if (hit > 0f && hit < 0.3f) c.Spark(to, 60f * (1f - hit / 0.3f), new Color(1f, 0.9f, 0.6f));
        c.Layer(1, new Shift(-5f * jolt, 2f * jolt, 1f));
    }

    /// <summary>One of the tools of Castle Siege, as large as fits in `r`.</summary>
    public static void SiegeIcon(int tool, Rect r, float alpha)
    {
        if (siegeTools.Layers == null || tool + 1 >= siegeTools.Layers.Length) return;
        var print = siegeTools.Layers[tool + 1];
        float k = Mathf.Min(r.width / print.Area.width, r.height / print.Area.height);
        var size = new Vector2(print.Area.width, print.Area.height) * k;
        UI.Image(new Rect(r.center.x - size.x / 2f, r.center.y - size.y / 2f, size.x, size.y), print.Texture, alpha);
    }

    static readonly Texture2D[] ball = new Texture2D[3];

    /// <summary>A ball: the room, three guests, and two in front. Now and then there is a red glint behind one mask, and a blue one behind the other.</summary>
    static void Masks(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.17f, 0.07f, 0.1f));
        var near = new Shift(4.5f * Sin(t * 0.45f), 0.8f * Sin(t * 1.3f), 1.02f, 0f, 165f);
        for (int i = 0; i < ball.Length; i++)
        {
            if (ball[i] == null) ball[i] = Resources.Load<Texture2D>("Masquerade/Menu" + i);
            if (ball[i] == null) continue;
            c.Image(ball[i], i == 2 ? near : new Shift((i == 1 ? 1f : -2f) * Sin(t * 0.45f), i == 1 ? 1.2f * Sin(t * 1.1f + 1f) : 0f, 1.03f));
        }
        for (int i = 0; i < 4; i++) // their eyes, as textures.py found them
        {
            bool red = i < 2;
            float glint = Mathf.Clamp01(Sin(t * 1.5f + (red ? 0f : 3.1f)) * 4f - 2.6f);
            if (glint <= 0f) continue;
            var eye = near.Of(red ? -87f + 19.5f * i : 70f + 24f * (i - 2), red ? -30.5f : -28.7f);
            c.Glow(eye, 17f, UI.Alpha(red ? Red : Blue, 0.75f * glint));
            c.Glow(eye, 6f, UI.Alpha(Color.Lerp(red ? Red : Blue, Color.white, 0.6f), 0.9f * glint));
        }
    }

    static readonly Texture2D[] tops = new Texture2D[3];

    /// <summary>Two blades that keep knocking into each other, and the beasts that go with them. menu.py says where things are.</summary>
    static void Spinners(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.95f, 0.70f, 0.40f));
        for (int i = 0; i < tops.Length; i++) if (tops[i] == null) tops[i] = Resources.Load<Texture2D>("Ripcord/Menu" + i);
        if (tops[0] == null || tops[1] == null || tops[2] == null) return;
        const float again = 1.1f;
        float since = Mathf.Repeat(t, again), hit = Mathf.Exp(-since * 7f), breath = 0.5f + 0.5f * Sin(t * 2.3f);
        int n = Mathf.FloorToInt(t / again);
        c.Image(tops[0], new Shift(-1.5f * Sin(t * 0.4f), 0.8f * hit, 1.04f));
        c.Image(tops[1], new Shift(1.5f * Sin(t * 0.7f), -2f + 3f * Sin(t * 1.4f), 1f + 0.012f * breath, 0f, -20f));
        var blades = new Shift(1.4f * Sin(t * 23f) * (0.35f + hit), 0.7f * Sin(t * 31f), 1f + 0.035f * hit, 0f, 75f);
        c.Image(tops[2], blades);

        var touch = blades.Of(-2f, 62f);
        c.Glow(touch, 26f + 40f * hit, new Color(1f, 0.85f, 0.5f, 0.95f * hit));
        c.Glow(touch, 10f + 14f * hit, new Color(1f, 1f, 0.95f, hit));
        if (since > 0.6f) return;
        for (int i = 0; i < 16; i++) // sparks, up and out and down again
        {
            float way = (Mathf.Repeat(i * 0.618f + n * 0.37f, 1f) - 0.5f) * 2.7f, fast = 90f + 110f * Mathf.Repeat(i * 0.37f + n * 0.21f, 1f), left = 1f - since / 0.6f;
            for (int k = 0; k < 3; k++)
            {
                float s = Mathf.Max(0f, since - 0.012f * k);
                c.Spark(touch + new Vector2(Mathf.Sin(way) * fast * s, -Mathf.Cos(way) * fast * s + 210f * s * s), (4.2f - k) * left, Color.Lerp(new Color(0.95f, 0.25f, 0.08f), new Color(1f, 0.95f, 0.6f), left * left));
            }
        }
    }

    static readonly Texture2D[] plunge = new Texture2D[3];

    /// <summary>Farmland a long way down, both of them pulling at the parachute, and what else is up there.</summary>
    static void Plungers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.30f, 0.52f, 0.25f));
        for (int i = 0; i < plunge.Length; i++)
        {
            if (plunge[i] == null) plunge[i] = Resources.Load<Texture2D>("GoldenParachute/Menu" + i);
            if (plunge[i] == null) continue;
            if (i == 0) c.Image(plunge[i], new Shift(2f * Sin(t * 0.5f), 1.5f * Sin(t * 0.7f), 1.05f + 0.03f * Sin(t * 0.8f - 1f)));
            else if (i == 1)
            {
                // The wind, from below: it goes by behind them.
                for (int n = 0; n < 9; n++)
                {
                    float up = Mathf.Repeat(t * (1.5f + Odd(n, 1f)) + Odd(n, 2f), 1f), long_ = 26f + 34f * Odd(n, 3f);
                    c.Box(-165f + 330f * Odd(n, 4f), 190f - 380f * up, 1.2f, long_, new Color(1f, 1f, 1f, 0.42f * Sin(up * Mathf.PI)));
                }
                // This way, that way.
                float pull = Sin(t * 5.2f) + 0.6f * Sin(t * 8.7f + 1f);
                c.Image(plunge[i], new Shift(4.5f * pull, 2f * Sin(t * 2.3f) + 0.7f * Sin(t * 31f), 1f + 0.015f * Sin(t * 1.9f)));
            }
            else c.Image(plunge[i], new Shift(3f * Sin(t * 0.9f), 5f * Sin(t * 1.3f + 0.6f), 1.02f));
        }
        c.Spark(new Vector2(6f + 4f * Sin(t * 5.2f), 60f), 13f * Mathf.Pow(Mathf.Max(0f, Sin(t * 2.1f + 0.4f)), 6f), new Color(1f, 0.95f, 0.7f, 0.95f));
    }

    static readonly Texture2D[] quizzed = new Texture2D[3];

    /// <summary>A quiz show with a trapdoor: they hang there, down they go, and the slime throws them back up.</summary>
    static void Dunces(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.22f, 0.15f, 0.42f));
        const float again = 3.4f, drop = 1.4f, wet = 1.75f, back = 2.6f;
        float now = Mathf.Repeat(t, again), since = now - wet;
        // How far down they are: 215 is right under.
        float down = now < drop ? 5f * Sin(t * 3.1f) : now < wet ? 215f * Mathf.Pow((now - drop) / (wet - drop), 2f) : now < back ? 215f : 215f * Mathf.Pow(1f - Mathf.Clamp01((now - back) / 0.45f), 2f);
        float wave = since < 0f ? 0f : 7f * Mathf.Exp(-since * 2.5f) * Sin(since * 14f);
        for (int i = 0; i < quizzed.Length; i++)
        {
            if (quizzed[i] == null) quizzed[i] = Resources.Load<Texture2D>("DropQuiz/Menu" + i);
            if (quizzed[i] == null) continue;
            if (i == 0) c.Image(quizzed[i], new Shift(0f, 0f, 1f));
            else if (i == 1) { if (down < 210f) c.Image(quizzed[i], new Shift(1.6f * Sin(t * 27f), down - 14f, 1f)); }
            else
            {
                float lift = 3f * Sin(t * 1.4f) - wave - 30f;
                c.Image(quizzed[i], new Shift(3f * Sin(t * 0.9f), lift, 1.04f));
                c.Box(0f, 320f + lift, 900f, 300f, new Color(0.67f, 0.98f, 0.43f)); // and on it goes, below the picture
            }
        }
        // What flies up when they land.
        for (int i = 0; i < 16 && since > 0f && since < 0.9f; i++)
        {
            float way = (Odd(i, 1f) - 0.5f) * 1.9f, fast = 150f + 130f * Odd(i, 2f);
            c.Dot(-68f + Mathf.Sin(way) * fast * since, 76f - Mathf.Cos(way) * fast * since + 230f * since * since, (3f + 4f * Odd(i, 3f)) * (1f - since / 0.9f), new Color(0.50f, 0.92f, 0.20f));
        }
    }

    static readonly Texture2D[] gliders = new Texture2D[3];

    /// <summary>Two paper planes over the town in the evening. The air lifts them and lets them down again, and it blows past.</summary>
    static void Gliders(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.80f, 0.47f, 0.32f));
        for (int i = 0; i < gliders.Length; i++)
        {
            if (gliders[i] == null) gliders[i] = Resources.Load<Texture2D>("Updraft/Menu" + i);
            if (gliders[i] == null) continue;
            if (i == 0) { c.Image(gliders[i], new Shift(-3f * Sin(t * 0.35f), 1.5f * Sin(t * 0.5f), 1.05f)); continue; }
            float at = t + i * 2.4f, near = i == 1 ? 1f : 0.7f;
            c.Image(gliders[i], new Shift(near * (5f * Sin(at * 0.55f) + 1.5f * Sin(at * 1.7f)), near * (6f * Sin(at * 0.9f) + 2f * Sin(at * 2.3f)), 1f + 0.03f * near * Sin(at * 0.7f), i == 1 ? -70f : 85f, i == 1 ? 55f : -30f));
        }
        for (int i = 0; i < 9; i++) // specks in the wind, brightest halfway
        {
            float way = Mathf.Repeat(t * (0.10f + 0.05f * Mathf.Repeat(i * 0.618f, 1f)) + i * 0.37f, 1f), y = -100f + 210f * Mathf.Repeat(i * 0.754f, 1f);
            c.Glow(-190f + 380f * way, y - 26f * Sin(way * 3f + i), 3.2f, new Color(1f, 0.90f, 0.70f, 0.75f * Sin(way * Mathf.PI)));
        }
    }

    static readonly Texture2D[] club = new Texture2D[3];

    /// <summary>The classroom, the two of them with what's left of their cubes, and the rest of it: out it flies, and back it goes.</summary>
    static void Smashers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.30f, 0.20f, 0.13f));
        const float again = 3.2f, back = 2.5f, away = 2.85f; // when the pieces start to come back, and when they're there
        float since = Mathf.Repeat(t, again), hit = Mathf.Exp(-since * 6f);
        // Fast at first, and then they hang in the air.
        float far = since < back ? 1f - 0.8f * Mathf.Exp(-since * 9f) + 0.02f * since : Mathf.Lerp(1.05f, 0.12f, Mathf.Pow(Mathf.Clamp01((since - back) / (away - back)), 2f));
        float jolt = hit * Sin(since * 60f);
        for (int i = 0; i < club.Length; i++)
        {
            if (club[i] == null) club[i] = Resources.Load<Texture2D>("CubeRage/Menu" + i);
            if (club[i] == null) continue;
            if (i == 0) c.Image(club[i], new Shift(-1.5f * Sin(t * 0.5f), 1.2f * jolt, 1.03f));
            else if (i == 1) c.Image(club[i], new Shift(0f, 2.4f * jolt, 1f + 0.015f * hit, 0f, 60f));
            else if (since < away) c.Image(club[i], new Shift(0.8f * Sin(t * 1.7f), 1.5f * Sin(t * 2.3f) + 5f * Mathf.Max(0f, since - 0.5f), far, 0f, 23f));
        }
        for (int side = -1; side <= 1; side += 2)
        {
            c.Glow(44f * side, 23f, 34f + 50f * hit, new Color(1f, 0.92f, 0.7f, 0.9f * hit));
            if (since > away) c.Glow(44f * side, 23f, 30f, new Color(1f, 0.9f, 0.6f, 0.5f * Mathf.Exp(-(since - away) * 9f)));
        }
    }

    static readonly Texture2D[] dealers = new Texture2D[2];

    /// <summary>Two cases, shut. And then they aren't: gold in one, a moth in the other.</summary>
    static void Dealers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.13f, 0.15f, 0.18f));
        const float again = 3.4f, open = 1.5f;
        float now = Mathf.Repeat(t, again), since = now - open;
        for (int i = 0; i < dealers.Length; i++) if (dealers[i] == null) dealers[i] = Resources.Load<Texture2D>("TheHandoff/Menu" + i);
        // It creeps closer while nobody dares to look, and jumps back when they do.
        float close = since < 0f ? 0.05f * Mathf.Pow(now / open, 2f) : 0.05f * Mathf.Exp(-since * 14f), shake = since < 0f ? 0.5f * Mathf.Max(0f, now - 0.8f) * Sin(t * 50f) : 0f;
        var picture = dealers[since < 0f ? 0 : 1];
        var at = new Shift(shake - 0.8f * Sin(t * 0.7f), 0f, 1.03f + close, 0f, 20f);
        if (picture != null) c.Image(picture, at);
        if (since < 0f) return;
        float flash = Mathf.Exp(-since * 7f);
        var gold = at.Of(Scene.Size * 0.215f, Scene.Size * 0.10f);
        c.Glow(gold, 52f + 60f * flash, new Color(1f, 0.80f, 0.36f, 0.22f + 0.05f * Sin(t * 9f) + 0.7f * flash));
        for (int k = 0; k < 9; k++) // it glitters
        {
            float life = Mathf.Repeat(since * (0.7f + 0.4f * Odd(k, 1f)) + Odd(k, 2f), 1f);
            c.Spark(gold + new Vector2(-46f * Odd(k, 3f) * life + 26f * (Odd(k, 4f) - 0.5f), -10f - 78f * life), 6f * Sin(life * Mathf.PI) * (0.5f + 0.5f * Odd(k, 5f)), new Color(1f, 0.93f, 0.68f, 0.9f));
        }
    }

    static Texture2D scrapped;

    /// <summary>Blue has just been thrown by red, and hangs in the air among the sparks.</summary>
    static void Scrapped(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.10f, 0.10f, 0.13f));
        if (scrapped == null) scrapped = Resources.Load<Texture2D>("SpareParts/Menu");
        const float again = 2.6f;
        float since = Mathf.Repeat(t, again), hit = Mathf.Exp(-since * 6f), shake = 2.6f * hit * Sin(t * 60f);
        var at = new Shift(shake, 0.6f * shake, 1.03f + 0.05f * hit, 0f, 0f);
        if (scrapped != null) c.Image(scrapped, at);
        var from = at.Of(Scene.Size * 0.02f, Scene.Size * 0.08f);
        c.Glow(from, 40f + 80f * hit, new Color(1f, 0.72f, 0.30f, 0.10f + 0.8f * hit));
        for (int k = 0; k < 22; k++)
        {
            float life = since / (0.7f + 1.1f * Odd(k, 1f)), way = Odd(k, 2f) * Mathf.PI * 2f, far = (60f + 120f * Odd(k, 3f)) * (1f - Mathf.Exp(-life * 2.2f));
            if (life >= 1f) continue;
            c.Spark(from + new Vector2(Mathf.Cos(way) * far, Mathf.Sin(way) * far * 0.7f - 30f * life + 90f * life * life), (3f + 5f * Odd(k, 4f)) * (1f - life), new Color(1f, 0.85f - 0.35f * life, 0.45f - 0.3f * life, 1f));
        }
    }

    static Texture2D bathers;

    /// <summary>Red carts a bathtub home while blue makes off with a goldfish bowl. It bobs as they run, and water flies out.</summary>
    static void Bathers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.96f, 0.62f, 0.22f));
        if (bathers == null) bathers = Resources.Load<Texture2D>("WishYouWereHere/Menu");
        var at = new Shift(2f * Sin(t * 0.9f), 2.2f * Mathf.Abs(Sin(t * 5f)), 1.05f, 0f, 0f);
        if (bathers != null) c.Image(bathers, at);
        for (int k = 0; k < 12; k++)
        {
            float life = Mathf.Repeat(t * (0.8f + 0.5f * Odd(k, 1f)) + Odd(k, 2f), 1f), side = k % 2 == 0 ? -0.20f : 0.24f;
            var spot = at.Of(Scene.Size * (side + 0.10f * Odd(k, 3f) * (0.3f + life)), Scene.Size * (0.04f - 0.55f * life + 0.75f * life * life));
            c.Dot(spot.x, spot.y, 3.2f * (1f - 0.5f * life) * Mathf.Clamp01((1f - life) * 5f), new Color(0.72f, 0.95f, 0.92f, 0.9f));
        }
    }

    static Texture2D rodeo;

    /// <summary>The bull is furious, and red still sits on it. The film jumps, and straw flies about.</summary>
    static void Rodeo(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.10f, 0.09f, 0.07f));
        if (rodeo == null) rodeo = Resources.Load<Texture2D>("TinBull/Menu");
        float hop = Mathf.Abs(Sin(t * 4.4f));
        var at = new Shift(1.2f * Sin(t * 2.2f), 3f * hop, 1.07f);
        if (rodeo != null) c.Image(rodeo, at);
        for (int k = 0; k < 14; k++)
        {
            float life = Mathf.Repeat(t * (0.7f + 0.4f * Odd(k, 1f)) + Odd(k, 2f), 1f), side = (Odd(k, 3f) - 0.5f) * (0.35f + 0.55f * life);
            c.Dot(300f * side, 24f - 150f * life + 190f * life * life, 1.9f * Mathf.Clamp01((1f - life) * 5f), new Color(0.95f, 0.88f, 0.68f, 0.9f));
        }
    }

    static Texture2D runaways;

    /// <summary>They run, and what they run from blows up behind them: the picture shakes, sparks fly up, and it rains across it.</summary>
    static void Runaways(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.02f, 0.10f, 0.14f));
        if (runaways == null) runaways = Resources.Load<Texture2D>("Shotgun/Menu");
        float hit = Mathf.Exp(-Mathf.Repeat(t - 0.5f, 2.2f) * 3f);
        var at = new Shift(2.6f * hit * Sin(t * 61f), 2.6f * hit * Sin(t * 53f + 1f) + 1.4f * Mathf.Abs(Sin(t * 5.4f)), 1.05f + 0.03f * hit, 0f, 0f);
        if (runaways != null) c.Image(runaways, at);
        c.Glow(-30f, -40f, 120f, new Color(1f, 0.55f, 0.20f, 0.35f * hit));
        for (int k = 0; k < 12; k++)
        {
            float life = Mathf.Repeat(t * (0.5f + 0.4f * Odd(k, 1f)) + Odd(k, 2f), 1f);
            var spot = at.Of(Scene.Size * (-0.12f + (Odd(k, 3f) - 0.5f) * (0.3f + life)), Scene.Size * (0.12f - 0.6f * life));
            c.Dot(spot.x, spot.y, 2.6f * (1f - 0.5f * life) * Mathf.Clamp01((1f - life) * 5f), new Color(1f, 0.62f, 0.25f, 0.95f));
        }
        for (int k = 0; k < 14; k++)
        {
            float life = Mathf.Repeat(t * 2.4f + Odd(k, 5f), 1f), x = (Odd(k, 6f) - 0.5f) * 380f;
            c.Box(x - 14f * life, -170f + 340f * life, 1.2f, 26f, new Color(0.62f, 0.86f, 0.95f, 0.30f));
        }
    }

    static Texture2D lunar;

    /// <summary>Red's cardboard lander leaves its legs behind and blue is still running. It shakes, and scraps of paper come down.</summary>
    static void Astronomers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.03f, 0.03f, 0.08f));
        if (lunar == null) lunar = Resources.Load<Texture2D>("MoonRace/Menu");
        var at = new Shift(1.1f * Sin(t * 31f), 1.1f * Sin(t * 37f + 1f), 1.05f, 0f, 0f);
        if (lunar != null) c.Image(lunar, at);
        for (int k = 0; k < 16; k++)
        {
            float life = Mathf.Repeat(t * (0.22f + 0.12f * Odd(k, 1f)) + Odd(k, 2f), 1f);
            var spot = at.Of(Scene.Size * (0.46f * Odd(k, 3f) + 0.02f * Sin(t * 3f + k)), Scene.Size * (-0.45f + 0.85f * life));
            c.Dot(spot.x, spot.y, 2.2f + 1.4f * Mathf.Abs(Sin(t * 5f + k)), k % 3 == 0 ? new Color(0.95f, 0.66f, 0.20f, 0.9f) : k % 3 == 1 ? new Color(0.80f, 0.62f, 0.40f, 0.9f) : new Color(0.84f, 0.86f, 0.92f, 0.9f));
        }
    }

    static Texture2D footballers;

    /// <summary>Blue's turn: it rolls for its life while a boot comes for it. Every step shakes the ground, and it rains.</summary>
    static void Footballers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.05f, 0.08f, 0.07f));
        if (footballers == null) footballers = Resources.Load<Texture2D>("LooseBall/Menu");
        const float again = 1.2f;
        float hit = Mathf.Exp(-Mathf.Repeat(t, again) * 6f);
        var at = new Shift(0.8f * hit * Sin(t * 60f), 27f + 3f * hit * Sin(t * 47f), 1.02f + 0.025f * hit, 0f, 0f);
        if (footballers != null) c.Image(footballers, at);
        for (int k = 0; k < 26; k++)
        {
            float life = Mathf.Repeat(t * (1.6f + 0.5f * Odd(k, 1f)) + Odd(k, 2f), 1f);
            var spot = at.Of(Scene.Size * (0.52f * Odd(k, 3f) - 0.05f * life), Scene.Size * (-0.55f + 1.1f * life));
            c.Box(spot.x, spot.y, 1.1f, 15f, new Color(0.85f, 0.93f, 1f, 0.28f));
        }
    }

    static Texture2D remoteRacers;

    /// <summary>Two remote control cars over the ramp on the road rug, red just ahead. It jolts when they land, and sparks fly off the boost.</summary>
    static void RemoteRacers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.20f, 0.50f, 0.18f));
        if (remoteRacers == null) remoteRacers = Resources.Load<Texture2D>("ShortCircuit/Menu");
        const float again = 2.4f;
        float since = Mathf.Repeat(t, again), hit = Mathf.Exp(-since * 6f), shake = 2.2f * hit * Sin(t * 70f);
        var at = new Shift(shake + 3f * Sin(t * 0.8f), 0.6f * shake, 1.05f + 0.03f * hit, 0f, 0f);
        if (remoteRacers != null) c.Image(remoteRacers, at);
        for (int k = 0; k < 14; k++)
        {
            float life = Mathf.Repeat(t * (1.1f + 0.7f * Odd(k, 1f)) + Odd(k, 2f), 1f);
            var spot = at.Of(Scene.Size * (-0.37f - 0.16f * life + 0.03f * Odd(k, 3f)), Scene.Size * (0.25f + 0.07f * (Odd(k, 4f) - 0.5f) + 0.05f * life));
            c.Spark(spot, 6f * (1f - life), new Color(1f, 0.85f - 0.35f * life, 0.35f, 0.9f * (1f - life)));
        }
    }

    static Texture2D burglars;

    /// <summary>Red shoves blue, whose sack goes everywhere, and a guard has noticed. It jolts with every shove, and the loot glitters.</summary>
    static void Burglars(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.24f, 0.15f, 0.34f));
        if (burglars == null) burglars = Resources.Load<Texture2D>("RobbersAndRobbers/Menu");
        const float again = 2.8f;
        float since = Mathf.Repeat(t, again), hit = Mathf.Exp(-since * 7f), shake = 2.4f * hit * Sin(t * 60f);
        var at = new Shift(shake, 0.5f * shake, 1.03f + 0.04f * hit, 0f, 0f);
        if (burglars != null) c.Image(burglars, at);
        for (int k = 0; k < 9; k++)
        {
            float life = Mathf.Repeat(t * (0.5f + 0.3f * Odd(k, 1f)) + Odd(k, 2f), 1f);
            var spot = at.Of(Scene.Size * (0.34f * Odd(k, 3f) + 0.06f), Scene.Size * (0.30f * Odd(k, 4f) - 0.12f));
            c.Spark(spot, 7f * Sin(life * Mathf.PI), new Color(1f, 0.95f, 0.72f, 0.85f));
        }
    }

    static readonly Texture2D[] taggers = new Texture2D[3];

    /// <summary>Laser Tag: red shoots, and a moment later blue shoots back. Art/LaserTag/menu.py drew all three.</summary>
    static void Taggers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.004f, 0.005f, 0.012f));
        for (int i = 0; i < taggers.Length; i++) if (taggers[i] == null) taggers[i] = Resources.Load<Texture2D>("LaserTag/Menu" + i);
        if (taggers[0] == null || taggers[1] == null || taggers[2] == null) return;
        const float again = 1.5f; // from one shot to the next
        float since = Mathf.Repeat(t - 0.3f, again), hit = Mathf.Exp(-since * 9f);
        int who = Mathf.FloorToInt((t - 0.3f) / again) & 1;
        var at = new Shift(1.6f * hit * Sin(t * 60f), 0.8f * hit * Sin(t * 47f), 1.03f + 0.015f * Sin(t * 0.7f));
        c.Image(taggers[0], at);
        if (t >= 0.3f) c.Image(taggers[1 + who], at, Ramp(0.55f, 0.12f, since));
    }

    static readonly Texture2D[] copycats = new Texture2D[3];

    /// <summary>Run It Back: three moves from the tape, with a jump and a line of noise at every cut. Art/RunItBack/menu.py drew them.</summary>
    static void Copycats(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.16f, 0.12f, 0.25f));
        for (int i = 0; i < copycats.Length; i++) if (copycats[i] == null) copycats[i] = Resources.Load<Texture2D>("RunItBack/Menu" + i);
        if (copycats[0] == null || copycats[1] == null || copycats[2] == null) return;
        const float shot = 2.2f;
        float since = Mathf.Repeat(t, shot), cut = t < shot ? 0f : Mathf.Max(0f, 1f - since / 0.22f);
        int now = Mathf.FloorToInt(t / shot) % 3;
        var at = new Shift(10f * cut * Sin(t * 90f), 26f * cut * cut, 1.02f + 0.03f * since / shot);
        c.Image(copycats[now], at);
        // Where the tape was cut, and now and then where it's worn
        if (cut > 0f) for (int i = 0; i < 5; i++) c.Box(0f, -150f + 300f * Mathf.Repeat(i * 0.37f + t * 1.9f, 1f), 900f, 3f + i % 3 * 3f, new Color(1f, 0.97f, 0.9f, 0.5f * cut));
        c.Box(0f, -170f + 340f * Mathf.Repeat(t * 0.13f, 1f), 900f, 2f, new Color(1f, 0.97f, 0.9f, 0.16f));
    }

    static readonly Texture2D[] panels = new Texture2D[4];

    /// <summary>Splash Page: face to face, a kick, the panels, and what they were for. Art/SplashPage/menu.py drew them.</summary>
    static void Panels(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.055f, 0.051f, 0.063f));
        for (int i = 0; i < panels.Length; i++) if (panels[i] == null) panels[i] = Resources.Load<Texture2D>("SplashPage/Menu" + i);
        foreach (var p in panels) if (p == null) return;
        // One after the other, as if somebody turned the pages
        float at = Mathf.Repeat(t, 3.7f);
        int which = at < 0.9f ? 0 : at < 1.8f ? 1 : at < 2.6f ? 2 : 3;
        float since = at - (which == 0 ? 0f : which == 1 ? 0.9f : which == 2 ? 1.8f : 2.6f), hit = which == 1 || which == 3 ? Mathf.Exp(-since * 8f) : 0f;
        c.Image(panels[which], new Shift(4f * hit * Sin(t * 60f), 2.5f * hit * Sin(t * 47f), 1.03f + 0.05f * hit + 0.02f * since));
    }

    static readonly Texture2D[] pointers = new Texture2D[4];

    /// <summary>Pointed Out: a cursor over a crowd, and then what that looks like from in there, coming closer. Art/PointedOut/menu.py drew them.</summary>
    static void Pointers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.11f, 0.09f, 0.18f));
        for (int i = 0; i < pointers.Length; i++) if (pointers[i] == null) pointers[i] = Resources.Load<Texture2D>("PointedOut/Menu" + i);
        foreach (var p in pointers) if (p == null) return;
        const float shot = 1.8f;
        float since = Mathf.Repeat(t, shot * 2f);
        if (since < shot)
        {
            c.Image(pointers[0], new Shift(0f, 0f));
            float go = Mathf.SmoothStep(0f, 1f, since / shot);
            c.Image(pointers[3], new Shift(Mathf.Lerp(46f, -34f, go), Mathf.Lerp(-22f, 52f, go) - 9f * Sin(go * Mathf.PI)));
            return;
        }
        since -= shot;
        bool near = since > shot * 0.45f;
        float shake = Mathf.Exp(-(near ? since - shot * 0.45f : since) * 9f);
        c.Image(pointers[near ? 2 : 1], new Shift(2f * shake * Sin(t * 60f), 2f * shake * Sin(t * 47f), 1.03f + 0.04f * since / shot));
    }

    static readonly Texture2D[] walkers = new Texture2D[3];

    /// <summary>The gorge, the rope with blue on it, and red. The rope sways, and they lean into each other.</summary>
    static void Walkers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.42f, 0.55f, 0.66f));
        float bob = 2.2f * Sin(t * 2.1f), jab = Mathf.Pow(Mathf.Max(0f, Sin(t * 2.1f + 0.9f)), 6f);
        for (int i = 0; i < walkers.Length; i++)
        {
            if (walkers[i] == null) walkers[i] = Resources.Load<Texture2D>("Tightrope/Menu" + i);
            if (walkers[i] == null) continue;
            c.Image(walkers[i], i == 0 ? new Shift(-2f * Sin(t * 0.45f), -6f, 1.03f) : new Shift(2f * Sin(t * 0.45f) + (i == 2 ? 3f * jab : 1.2f * jab), bob - 6f, 1.03f));
        }
    }

    static readonly Texture2D[] rainbow = new Texture2D[3];

    /// <summary>Two carriers on their way to the pot at the end of the rainbow, losing some of it as they go.</summary>
    static void Spill(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.45f, 0.67f, 0.9f));
        float sway = Sin(t * 0.4f);
        for (int i = 0; i < rainbow.Length; i++)
        {
            if (rainbow[i] == null) rainbow[i] = Resources.Load<Texture2D>("RainbowsEnd/Menu" + i);
            if (rainbow[i] == null) continue;
            var move = i == 0 ? new Shift(-2f * sway, 0f, 1.03f) : i == 1 ? new Shift(1f * sway, 1.6f * Sin(t * 1.1f + 1.4f), 1.03f) : new Shift(3.5f * sway, 2f * Sin(t * 0.9f), 1.02f);
            c.Image(rainbow[i], move);
            if (i == 0) // the gold in the pot
                for (int k = 0; k < 3; k++) c.Spark(move.Of(82f + 21f * k, -66f + 5f * (k % 2)), 9f * Mathf.Clamp01(Sin(t * 1.7f + k * 2.3f) * 3f - 2f), new Color(1f, 0.95f, 0.7f, 0.9f));
            else Coins(c, move.Of(i == 1 ? -83f : -6f, i == 1 ? -101f : -84f), i == 1 ? 0.5f : 1f, t + i * 0.37f);
        }
    }

    /// <summary>Coins that jump out of a sack, turning as they fall. `at` is its mouth, as menu.py found it.</summary>
    static void Coins(Canvas c, Vector2 at, float size, float t)
    {
        const int many = 6;
        const float each = 1.5f; // seconds in the air
        for (int i = 0; i < many; i++)
        {
            float turns = t / each + i / (float)many, s = (turns - Mathf.Floor(turns)) * each, luck = Mathf.Repeat(Mathf.Floor(turns) * 0.618f + i * 0.37f, 1f);
            float x = at.x + size * (4f + (20f + 34f * luck) * s), y = at.y + size * (-(46f + 26f * luck) * s + 108f * s * s);
            float spin = s * (7f + 5f * luck) + i, wide = 0.25f + 0.75f * Mathf.Abs(Mathf.Cos(spin)), r = 9.5f * size, seen = Mathf.Clamp01(s * 9f) * Mathf.Clamp01((each - s) * 5f);
            c.Oval(x, y, r * wide + 1.6f * size, r + 1.6f * size, UI.Alpha(new Color(0.62f, 0.36f, 0.05f), seen));
            c.Oval(x, y, r * wide, r, UI.Alpha(new Color(1f, 0.79f, 0.22f), seen));
            c.Oval(x - 0.6f * size, y - 0.8f * size, r * wide * 0.62f, r * 0.62f, UI.Alpha(new Color(1f, 0.92f, 0.55f), seen * (0.35f + 0.65f * wide)));
        }
    }

    static readonly Texture2D[] sea = new Texture2D[3];
    /// <summary>Where the guns' mouths are, as Art/Broadside/menu.py found them, and when they go off.</summary>
    static readonly Vector3[] muzzles = { new Vector3(-57f, 73f, 0.35f), new Vector3(-15f, 64f, 0.62f), new Vector3(96f, 51f, 2.5f), new Vector3(122f, 51f, 2.8f) };

    /// <summary>Two ships at sunset, riding the swell by themselves and trading shots.</summary>
    static void Volley(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.35f, 0.33f, 0.4f));
        float beat = t % 4.4f;
        var far = new Shift(1.5f * Sin(t * 0.35f), 1.3f * Sin(t * 0.9f + 1f), 1.03f, 95f, 50f);
        var near = new Shift(-2.2f * Sin(t * 0.35f) - 2f * Fade(beat - 0.35f, 5f), 2.4f * Sin(t * 0.8f), 1.04f, -90f, 90f);
        for (int i = 0; i < sea.Length; i++)
        {
            if (sea[i] == null) sea[i] = Resources.Load<Texture2D>("Broadside/Menu" + i);
            if (sea[i] != null) c.Image(sea[i], i == 0 ? new Shift(0f, 0f, 1.03f) : i == 1 ? far : near);
            if (i == 0) continue;
            for (int n = i == 1 ? 2 : 0; n < (i == 1 ? 4 : 2); n++)
            {
                float age = beat - muzzles[n].z, big = i == 1 ? 0.42f : 1f;
                if (age < 0f || age > 2.2f) continue;
                var at = (i == 1 ? far : near).Of(muzzles[n].x, muzzles[n].y);
                var way = i == 1 ? new Vector2(-0.35f, 0.25f) : new Vector2(0.8f, 0.12f);
                for (int k = 0; k < 6; k++) // smoke, going off ahead of the gun and then up
                {
                    float out_ = (1f - Mathf.Exp(-age * (2.4f + k * 0.5f))) * (8f + 6f * k) * big;
                    var puff = at + way * out_ + new Vector2(Sin(k * 2.4f + n) * 3f, -age * (3f + k)) * big;
                    c.Glow(puff, (9f + 2.5f * k + age * 16f) * big, new Color(0.95f, 0.87f, 0.82f, 0.95f * Fade(age, 1.3f)));
                }
                c.Glow(at, 60f * big, UI.Alpha(new Color(1f, 0.66f, 0.3f), Fade(age, 9f)));
                c.Glow(at, 22f * big, UI.Alpha(new Color(1f, 0.95f, 0.8f), Fade(age, 12f)));
            }
        }
    }

    /// <summary>1 as something starts, dying away after it; 0 before.</summary>
    static float Fade(float age, float quick) => age < 0f ? 0f : Mathf.Exp(-age * quick);

    static readonly Texture2D[] canal = new Texture2D[3];
    /// <summary>Thin Ice: two racers coming out from under a bridge, now one ahead and now the other, in falling snow. From menu.py.</summary>
    static void Skaters(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.12f, 0.16f, 0.25f));
        float beat = t * 1.7f;
        for (int i = 0; i < canal.Length; i++)
        {
            if (canal[i] == null) canal[i] = Resources.Load<Texture2D>("ThinIce/Menu" + i);
            if (canal[i] == null) continue;
            float phase = i == 1 ? 1.9f : 0f, near = Sin(t * 0.7f + phase);
            // Each stride carries them over to one side.
            c.Image(canal[i], i == 0 ? new Shift(-1.5f * Sin(t * 0.45f), 0f, 1.03f) : new Shift(3.5f * Sin(beat + phase), 1.2f * near, 1.02f + 0.03f * near, i == 1 ? -75f : 80f, 55f));
        }
        for (int i = 0; i < 26; i++)
        {
            float size = 0.7f + 1.1f * Mathf.Repeat(i * 0.754878f, 1f), y = Mathf.Repeat(i * 0.569840f * 300f + t * (14f + 16f * size), 300f) - 150f, x = Mathf.Repeat(i * 0.618034f, 1f) * 380f - 190f + 9f * Sin(t * 0.8f + i);
            c.Glow(new Vector2(x, y), size * 2.1f, new Color(0.92f, 0.95f, 1f, 0.75f));
        }
    }

    static readonly Texture2D[] deck = new Texture2D[3];

    /// <summary>A dot on an old monitor, and who it stands for coming up behind it. Art/DeadAir/menu.py drew them and says where the glass is.</summary>
    static void Blip(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.02f, 0.02f, 0.03f));
        for (int i = 0; i < deck.Length; i++) if (deck[i] == null) deck[i] = Resources.Load<Texture2D>("DeadAir/Menu" + i);
        if (deck[0] == null || deck[1] == null || deck[2] == null) return;
        float beat = Mathf.Repeat(t, 1.5f) / 1.5f, alarm = Mathf.Exp(-beat * 2.6f) * Mathf.Clamp01(beat * 14f), sway = Sin(t * 0.8f);
        c.Image(deck[0], new Shift(-1.5f * Sin(t * 0.4f), 0f, 1.03f));
        c.Glow(-86f, -84f, 70f, new Color(1f, 0.12f, 0.05f, 0.75f * alarm));
        c.Image(deck[1], new Shift(2.2f * sway, 1.4f * Sin(t * 1.6f), 1.02f + 0.02f * Sin(t * 0.5f), 0f, 40f));
        var desk = new Shift(3f * Sin(t * 0.4f), 0.8f * Sin(t * 0.6f), 1.03f, 0f, 80f);
        c.Image(deck[2], desk);

        // The beam comes by and finds them: a ring, a dot, and then only what is left of it.
        const float sweep = 2.6f;
        float since = Mathf.Repeat(t, sweep);
        int n = Mathf.FloorToInt(t / sweep) % 5;
        Vector2 Glass(float x, float y) => desk.Of(1f + 121f * (x - 0.5f), 58f + 86f * (y - 0.5f));
        var at = Glass(0.30f + 0.09f * n, n % 2 == 0 ? 0.49f : 0.37f);
        float left = Mathf.Exp(-since * 0.9f), line = Mathf.Repeat(t, sweep) / sweep;
        var green = new Color(0.45f, 1f, 0.6f);
        for (int k = 0; k < 5; k++) { var top = Glass(line - k * 0.008f, 0.5f); c.Box(top.x, top.y, 1.2f, 78f, UI.Alpha(green, 0.12f * (1f - k / 5f))); }
        c.Glow(at, 11f, UI.Alpha(green, 0.9f * left));
        c.Dot(at.x, at.y, 2.6f, UI.Alpha(new Color(0.85f, 1f, 0.9f), 0.25f + 0.75f * left));
        if (since < 0.6f) c.Glow(at, 10f + 40f * since, UI.Alpha(green, 0.55f * (1f - since / 0.6f)));
        c.Glow(1f, 58f, 105f, new Color(0.2f, 1f, 0.45f, 0.10f + 0.03f * Sin(t * 31f)));
    }

    static readonly Texture2D[] taken = new Texture2D[3];

    /// <summary>The farmer goes up, and so did the cow: a page of an old comic. Art/Taken/menu.py printed it and says where the ship's hatch is.</summary>
    static void Abductee(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.06f, 0.13f, 0.36f));
        for (int i = 0; i < taken.Length; i++) if (taken[i] == null) taken[i] = Resources.Load<Texture2D>("Taken/Menu" + i);
        if (taken[0] == null || taken[1] == null || taken[2] == null) return;
        Color ink = new Color(0.09f, 0.08f, 0.11f), paper = new Color(0.98f, 0.95f, 0.84f), yellow = new Color(1f, 0.86f, 0.16f);
        c.Image(taken[0], new Shift(-1.2f * Sin(t * 0.4f), 0f, 1.03f));
        var ship = new Shift(1.6f * Sin(t * 0.7f), 1.4f * Sin(t * 1.3f), 1.03f, 0f, 120f);
        c.Image(taken[1], ship);
        // What's loose on the ground goes up the beam.
        for (int i = 0; i < 11; i++)
        {
            float age = Mathf.Repeat(t * 0.34f + i * 0.618f, 1f), wide = Mathf.Lerp(46f, 13f, age), size = (3.4f - 1.8f * age) * Mathf.Min(1f, 6f * Mathf.Min(age, 1f - age));
            var at = ship.Of(-10f + wide * Sin(i * 2.4f + t * 1.5f), Mathf.Lerp(120f, -30f, age));
            c.Dot(at.x, at.y, size + 0.9f, UI.Alpha(ink, size > 0.2f ? 1f : 0f));
            c.Dot(at.x, at.y, size, i % 3 == 0 ? yellow : paper);
        }
        c.Image(taken[2], new Shift(1.6f * Sin(t * 0.7f) + 2f * Sin(t * 1.9f), 5f * Sin(t * 1.1f), 1.03f, -18f, 40f));
    }

    static readonly Texture2D[] diorama = new Texture2D[3];

    /// <summary>Small Town, from the street: off with the gem, and here comes the laser. From Art/SmallTown/menu.py, which says where that is and what it burns.</summary>
    static void Shoplifter(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.22f, 0.36f, 0.38f));
        for (int i = 0; i < diorama.Length; i++) if (diorama[i] == null) diorama[i] = Resources.Load<Texture2D>("SmallTown/Menu" + i);
        if (diorama[0] == null || diorama[1] == null || diorama[2] == null) return;
        // It lights up, comes closer over the road, and gives out.
        float beat = Mathf.Repeat(t, 2.4f) / 2.4f, on = Ramp(0.10f, 0.16f, beat) * (1f - Ramp(0.88f, 0.94f, beat)), way = Mathf.SmoothStep(0f, 1f, Ramp(0.10f, 0.88f, beat)), flicker = 0.88f + 0.12f * Sin(t * 47f) * Sin(t * 31f);
        var town = new Shift(0f, 0f, 1.03f);
        c.Image(diorama[0], town);
        Vector2 from = town.Of(-64.4f, -68.9f), spot = town.Of(-88f + 40f * way + 3f * Sin(t * 5f), 78f - 3f * way);
        c.Glow(from, 13f + 20f * on * flicker, new Color(1f, 0.45f, 0.15f, 0.5f + 0.4f * on));
        if (on > 0f)
        {
            for (int i = 0; i <= 90; i++)
            {
                float k = i / 90f;
                var at = Vector2.Lerp(from, spot, k * k * 0.4f + k * 0.6f);
                c.Glow(at, 5f + 3f * k, new Color(1f, 0.40f, 0.10f, 0.40f * on * flicker));
                c.Glow(at, 2.2f + 0.8f * k, new Color(1f, 0.92f, 0.70f, 0.75f * on * flicker));
            }
            c.Glow(spot, 34f * flicker, new Color(1f, 0.45f, 0.12f, 0.8f * on));
            c.Glow(spot, 13f, new Color(1f, 0.95f, 0.75f, on));
            for (int i = 0; i < 9; i++) // sparks
            {
                float life = Mathf.Repeat(t * 1.6f + Odd(i, 1f), 1f), a = Mathf.PI * (0.15f + 0.7f * Odd(i + 9 * (int)(t * 1.6f + Odd(i, 1f)), 2f));
                c.Dot(spot.x + Mathf.Cos(a) * 42f * life, spot.y - Mathf.Sin(a) * 46f * life + 26f * life * life, 1.7f * (1f - life), new Color(1f, 0.8f, 0.35f, on));
            }
        }
        for (int i = 0; i < 4; i++) // smoke
        {
            float life = Mathf.Repeat(t * 0.6f + i * 0.25f, 1f);
            c.Glow(spot.x + 6f * Sin(i * 2f + t) + 8f * life, spot.y - 6f - 48f * life, 9f + 15f * life, new Color(0.16f, 0.15f, 0.16f, 0.38f * Sin(life * Mathf.PI) * Mathf.Max(on, 0.4f)));
        }
        c.Image(diorama[1], new Shift(1.6f * Sin(t * 1.3f), 1.2f * Sin(t * 1.9f), 1.03f)); // the glass, held up to one eye
        float hop = Mathf.Abs(Sin(t * 7f));
        var kid = new Shift(1.5f * Sin(t * 3.5f), 1.5f - 3.5f * hop, 1.03f, 0f, 110f);
        c.Image(diorama[2], kid);
        float glint = Mathf.Repeat(t * 0.9f, 1f);
        c.Glow(kid.Of(5f, 54f), 24f, new Color(0.35f, 0.9f, 1f, 0.22f + 0.08f * Sin(t * 5f)));
        if (glint < 0.35f) c.Glow(kid.Of(-1f, 47f), 8f * Sin(glint / 0.35f * Mathf.PI), new Color(1f, 1f, 1f, 0.95f));
    }

    static readonly Texture2D[] village = new Texture2D[3];
    /// <summary>Moonshadow: one ninja's shadow on the paper, the other one outside under the moon, and petals coming down. From menu.py.</summary>
    static void Stalkers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.02f, 0.05f, 0.11f));
        float flame = 0.8f + 0.12f * Sin(t * 7.3f) * Sin(t * 3.1f) + 0.08f * Sin(t * 13f);
        for (int i = 0; i < village.Length; i++)
        {
            if (village[i] == null) village[i] = Resources.Load<Texture2D>("Moonshadow/Menu" + i);
            if (village[i] == null) continue;
            c.Image(village[i], i == 0 ? new Shift(0f, 0f, 1.03f) : i == 1 ? new Shift(2.6f * Sin(t * 0.8f), 0.7f * Sin(t * 1.6f), 1.03f) : new Shift(-1.5f + 2.4f * Sin(t * 0.5f), 0.8f * Sin(t * 1.9f) - 21f, 0.94f + 0.012f * Sin(t * 0.5f), -18f, 120f));
            if (i == 0) c.Glow(-100f, -100f, 62f, new Color(0.6f, 0.75f, 1f, 0.35f));
            if (i == 1) c.Glow(100f, 22f, 85f, new Color(1f, 0.6f, 0.25f, 0.2f * flame));
        }
        for (int i = 0; i < 16; i++)
        {
            float y = Mathf.Repeat(i * 0.569840f * 320f + t * (11f + 9f * Mathf.Repeat(i * 0.381966f, 1f)), 320f) - 160f, x = Mathf.Repeat(i * 0.618034f + t * 0.012f, 1f) * 380f - 190f + 12f * Sin(t * 0.9f + i * 2f);
            c.Box(x, y, 3f + 3f * Mathf.Round(Mathf.Abs(Sin(t * 2f + i))), 3f, new Color(0.95f, 0.78f, 0.88f));
        }
    }

    static readonly Texture2D[] garden = new Texture2D[3];

    /// <summary>You're Welcome: one cat sits by its gift, the other one comes flying for it, and the owner is overjoyed. Art/YoureWelcome/menu.py drew them and says where they are.</summary>
    static void Givers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.60f, 0.68f, 0.76f));
        for (int i = 0; i < garden.Length; i++) if (garden[i] == null) garden[i] = Resources.Load<Texture2D>("YoureWelcome/Menu" + i);
        if (garden[0] == null || garden[1] == null || garden[2] == null) return;
        // Off it goes, hangs there for a bit and falls back, over and over.
        float leap = Mathf.Repeat(t * 0.55f, 1f), far = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, leap * 1.7f)) - Mathf.SmoothStep(0f, 1f, (leap - 0.62f) / 0.38f);
        c.Image(garden[0], new Shift(1.2f * Sin(t * 0.4f), 9f, 1.03f));
        c.Oval(96f - 16f * far, 62f, 52f - 8f * far, 6f, new Color(0.05f, 0.10f, 0.02f, 0.28f - 0.08f * far));
        c.Image(garden[1], new Shift(17f - 21f * far, 22f - 22f * Sin(leap * Mathf.PI), 1.03f, 84f, 0f));
        c.Image(garden[2], new Shift(0f, 9f, 1.03f + 0.006f * Sin(t * 2.1f), -66f, 90f));
        // What the owner thinks of it.
        for (int i = 0; i < 4; i++)
        {
            float age = Mathf.Repeat(t * 0.42f + i * 0.25f, 1f);
            c.Heart(-2f + 26f * Sin(i * 2.4f) + 4f * Sin(t * 2f + i), -58f - 52f * age, 11f * Mathf.Min(1f, age * 6f), new Color(0.96f, 0.30f, 0.42f, 1f - age * age));
        }
    }

    static readonly Texture2D[] duellists = new Texture2D[3];

    /// <summary>Flesh Wound: red's sword is in blue's leg, blue's comes over the shield. Art/FleshWound/menu.js drew them and says where the wound is.</summary>
    static void Swordsmen(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.95f, 0.71f, 0.12f));
        for (int i = 0; i < duellists.Length; i++) if (duellists[i] == null) duellists[i] = Resources.Load<Texture2D>("FleshWound/Menu" + i);
        if (duellists[0] == null || duellists[1] == null || duellists[2] == null) return;
        // Red pulls and pushes; the point stays where it is, in the leg.
        float wrench = Sin(t * 2.6f) * Mathf.Max(0f, Sin(t * 0.9f));
        var blue = new Shift(0.9f * wrench, 0.6f * Sin(t * 1.4f), 1.03f, 40f, 100f);
        var tip = blue.Of(40f, 36f);
        c.Image(duellists[0], new Shift(0f, 0f, 1.03f, 40f, 100f));
        c.Image(duellists[1], blue);
        c.Image(duellists[2], new Shift(tip.x - 40f, tip.y - 36f, 1.03f + 0.012f * wrench, 40f, 36f));

        var blood = new Color(0.70f, 0.06f, 0.11f);
        for (int i = 0; i < 5; i++)
        {
            float age = Mathf.Repeat(t * 0.9f + i * 0.618f, 1.6f), y = 46f + 95f * age * age;
            if (y < 101f) c.Oval(blue.Of(33f, 45f).x - 3f * age, y, 2.6f, 3.4f, blood);
            c.Oval(26f + 13f * Mathf.Repeat(i * 0.381966f, 1f), 101f + 3f * Mathf.Repeat(i * 0.618f, 1f), 7f + 2f * i % 5, 2.4f, new Color(0.43f, 0.04f, 0.07f));
        }
        // Steel on the rim of the shield
        float hit = Mathf.Repeat(t, 2.4f);
        for (int i = 0; i < 7 && hit < 0.35f; i++)
            c.Oval(-18f + (i - 3f) * 70f * hit, -72f - (30f + 11f * (i * 3 % 7)) * hit + 160f * hit * hit, 2.6f, 2.6f, new Color(1f, 0.98f, 0.94f, 1f - hit / 0.35f));
    }

    static readonly Texture2D[] claim = new Texture2D[3];

    /// <summary>Claim Jumpers: red tows gold home, and blue burns through the line. Art/ClaimJumpers/menu.py drew them; the numbers are where it put the cutter and the line.</summary>
    static void Prospectors(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.19f, 0.15f, 0.27f));
        for (int i = 0; i < claim.Length; i++) if (claim[i] == null) claim[i] = Resources.Load<Texture2D>("ClaimJumpers/Menu" + i);
        if (claim[0] == null || claim[1] == null || claim[2] == null) return;
        const float round = 3.6f, turn = Mathf.PI * 2f / round;
        var them = new Shift(-3f + 2.5f * Sin(t * turn + 0.8f), 5f + 2.5f * Sin(t * turn + 2f), 1f);
        var me = new Shift(1f + 1.5f * Sin(t * turn), 3f * Sin(t * turn + 1f), 1f);
        c.Image(claim[0], new Shift(-2f * Sin(t * turn), 0f, 1.04f));
        c.Image(claim[2], me);
        c.Image(claim[1], them);

        float now = Mathf.Repeat(t, round);
        if (now > 2.2f) return;
        Vector2 from = them.Of(79f, 1f), to = me.Of(78f, 80f);
        var blue = new Color(0.35f, 0.68f, 1f);
        float shake = 0.88f + 0.12f * Sin(t * 61f), on = Mathf.Clamp01(now * 12f) * Mathf.Clamp01((2.2f - now) * 12f);
        for (int k = 0; k <= 26; k++) // drops of light, near enough to run into one another
        {
            var at = Vector2.Lerp(from, to, k / 26f);
            c.Glow(at, 11f * shake, UI.Alpha(blue, 0.55f * on));
            c.Glow(at, 5f * shake, new Color(0.9f, 0.97f, 1f, on));
        }
        c.Glow(from, 22f * shake, UI.Alpha(blue, 0.8f * on));
        c.Glow(to, 40f * shake, new Color(1f, 0.55f, 0.2f, 0.8f * on));
        c.Spark(to, 19f * shake, new Color(1f, 0.93f, 0.75f, on));
        for (int i = 0; i < 9; i++) // and what flies off
        {
            float f = Mathf.Repeat(t * 2.2f + i * 0.37f, 1f), way = i * 2.4f + Mathf.Floor(t * 2.2f + i * 0.37f) * 1.3f;
            c.Glow(to + new Vector2(Mathf.Cos(way) * 34f * f, Mathf.Sin(way) * 26f * f + 12f * f * f), 6f * (1f - f), new Color(1f, 0.8f, 0.4f, on));
        }
    }

    static readonly Texture2D[] strip = new Texture2D[4];

    /// <summary>Redline: two cars shiver under the start lights, and jump when they turn green. Art/Redline/menu.py drew them; the numbers are where it put their lamps.</summary>
    static void Dragsters(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.27f, 0.17f, 0.35f));
        for (int i = 0; i < strip.Length; i++) if (strip[i] == null) strip[i] = Resources.Load<Texture2D>("Redline/Menu" + i);
        if (strip[0] == null || strip[1] == null || strip[2] == null || strip[3] == null) return;
        const float round = 3.6f, green = 1.5f;
        float now = Mathf.Repeat(t, round), go = now - green, jump = go < 0f ? 0f : Mathf.SmoothStep(0f, 1f, go / 0.45f) * Mathf.SmoothStep(1f, 0f, (go - 0.8f) / 1.1f);
        var back = new Shift(-1.2f * Sin(t * Mathf.PI * 2f / round), 0f, 1.03f + 0.02f * jump, 0f, -5f);
        c.Image(strip[0], back);
        // One amber after the other, then green, which the picture has on already.
        for (int side = 0; side < 2; side++)
            for (int k = 0; k < 4; k++)
            {
                var at = back.Of(side == 0 ? -13f : 3.9f, k == 3 ? -8.3f : -34.2f + 8.5f * k);
                bool on = k == 3 ? go >= 0f : now > 0.35f * (k + 1) && now < 0.35f * (k + 2);
                if (k == 3 && !on) c.Dot(at.x, at.y, 4.3f, new Color(0.05f, 0.09f, 0.07f));
                if (!on) continue;
                var light = k == 3 ? new Color(0.25f, 1f, 0.5f) : new Color(1f, 0.72f, 0.2f);
                if (k < 3) c.Dot(at.x, at.y, 3.8f, light);
                c.Glow(at, k == 3 ? 20f : 13f, UI.Alpha(light, 0.6f));
            }
        for (int p = 1; p >= 0; p--)
        {
            float shiver = (1f - jump) * 0.35f * Sin(t * (p == 0 ? 47f : 53f)), side = p == 0 ? -1f : 1f;
            // What's left of the tyres: puffs with one line of ink around all of them.
            for (int line = 1; line >= 0; line--)
                for (int i = 0; i < 6 && go > 0f; i++)
                {
                    float age = Mathf.Clamp01((go - 0.05f * i) / 1.3f), x = p == 0 ? -26f : 30f, size = (5f + 6f * (i % 3) * 0.5f) * Mathf.Sin(Mathf.Sqrt(age) * Mathf.PI);
                    if (size > 0.4f) c.Dot(x - side * (4f + 11f * age + 4f * i), 27f - 20f * age - 1.5f * i, size + 1.1f * line, line == 1 ? new Color(0.055f, 0.03f, 0.12f) : new Color(1f, 0.93f, 0.86f));
                }
            var car = new Shift(side * 5f * jump, 0.4f * shiver + 5f * jump, 1.02f + 0.09f * jump, p == 0 ? -40f : 45f, 20f);
            c.Image(strip[p == 0 ? 2 : 1], car);
            var lamp = new Color(1f, 0.93f, 0.8f, 0.16f + 0.06f * shiver + 0.25f * jump);
            foreach (float x in p == 0 ? RedLamps : BlueLamps) c.Glow(car.Of(x, 21f), 20f + 12f * jump, lamp);
        }
        // And what that sounds like.
        float pop = Mathf.Clamp01(go / 0.12f) * Mathf.Clamp01((1.5f - go) / 0.1f);
        if (pop > 0f) c.Image(strip[3], new Shift(0f, 0f, pop * (1f + 0.12f * Sin(Mathf.Clamp01(go / 0.3f) * Mathf.PI)), 0f, -52f), Mathf.Clamp01(pop * 2f));
    }
    static readonly float[] RedLamps = { -101f, -147f }, BlueLamps = { 79f, 138f };

    static readonly Texture2D[] tumbling = new Texture2D[3];

    /// <summary>Rabbit Hole: the two of them on their way to a keyhole. Art/RabbitHole/menu.py drew them.</summary>
    static void Tumblers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.03f, 0.10f, 0.08f));
        for (int i = 0; i < tumbling.Length; i++) if (tumbling[i] == null) tumbling[i] = Resources.Load<Texture2D>("RabbitHole/Menu" + i);
        if (tumbling[0] == null || tumbling[1] == null || tumbling[2] == null) return;
        const float turn = Mathf.PI * 2f / 3.6f;
        // The hole comes a little nearer and goes back; they swim about in front of it
        c.Image(tumbling[0], new Shift(-2f * Sin(t * turn), 1.5f * Sin(t * turn + 1f), 1.07f + 0.035f * Sin(t * turn)));
        c.Image(tumbling[2], new Shift(5f * Sin(t * turn + 0.6f), 6f * Sin(t * turn + 2f), 1f + 0.03f * Sin(t * turn + 1f), 70f, -40f));
        c.Image(tumbling[1], new Shift(5f * Sin(t * turn + 2.6f), 6f * Sin(t * turn + 4.4f), 1f + 0.03f * Sin(t * turn + 3f), -66f, 42f));
        for (int i = 0; i < 22; i++) // what flies past them
        {
            float age = Mathf.Repeat(t / 1.8f + Odd(i, 1f), 1f), way = Odd(i, 2f) * Mathf.PI * 2f, far = 24f + 210f * age * age;
            c.Glow(far * Mathf.Cos(way), far * Mathf.Sin(way), 0.8f + 2.2f * age, new Color(1f, 0.95f, 0.82f, 0.8f * Sin(age * Mathf.PI)));
        }
    }

    static readonly Texture2D[] survivors = new Texture2D[3];

    /// <summary>Last Two Standing: one fires, and a moment later the other fires back. Art/LastTwoStanding/menu.py drew all three.</summary>
    static void Survivors(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.20f, 0.17f, 0.15f));
        for (int i = 0; i < survivors.Length; i++) if (survivors[i] == null) survivors[i] = Resources.Load<Texture2D>("LastTwoStanding/Menu" + i);
        if (survivors[0] == null || survivors[1] == null || survivors[2] == null) return;
        const float again = 1.5f; // from one shot to the next
        float since = Mathf.Repeat(t - 0.3f, again), hit = Mathf.Exp(-since * 9f);
        int who = Mathf.FloorToInt((t - 0.3f) / again) & 1;
        var at = new Shift(1.8f * hit * Sin(t * 60f), 0.9f * hit * Sin(t * 47f), 1.03f + 0.015f * Sin(t * 0.7f));
        c.Image(survivors[0], at);
        if (t >= 0.3f) c.Image(survivors[1 + who], at, Ramp(0.4f, 0.06f, since));
        for (int i = 0; i < 18; i++) // ash
        {
            float fall = Mathf.Repeat(t * (0.10f + 0.06f * Odd(i, 1f)) + Odd(i, 2f), 1f);
            c.Dot(-190f + 380f * Odd(i, 3f) + 9f * Sin(t * 0.8f + i), -150f + 300f * fall, 0.8f + 0.9f * Odd(i, 4f), new Color(0.85f, 0.80f, 0.74f, 0.45f * Sin(fall * Mathf.PI)));
        }
    }

    static readonly Texture2D[] trucker = new Texture2D[3];

    /// <summary>Hard Shoulder: somebody climbs along a truck, on a summer evening and then in the rain. Art/HardShoulder/README.md says how the pictures are made.</summary>
    static void Trucker(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.10f, 0.08f, 0.10f));
        for (int i = 0; i < trucker.Length; i++) if (trucker[i] == null) trucker[i] = Resources.Load<Texture2D>("HardShoulder/Menu" + i);
        if (trucker[0] == null || trucker[1] == null || trucker[2] == null) return;
        const float each = 3f; // seconds of one film
        float at = Mathf.Repeat(t, 2f * each), rain = Mathf.Clamp01((at - each) * 5f) * Mathf.Clamp01((2f * each - at) * 5f);
        float flash = at < each ? Mathf.Exp(-Mathf.Repeat(at - 1.6f, 10f) * 12f) : 0f; // a shot from the roof
        var shake = new Shift(0.9f * Sin(t * 31f) + 1.6f * flash * Sin(t * 70f), 0.7f * Sin(t * 43f), 1.05f + 0.012f * Sin(t * 0.8f));
        c.Image(trucker[0], shake);
        if (flash > 0.02f) c.Image(trucker[1], shake, flash);
        if (rain <= 0f) return;
        c.Image(trucker[2], shake, rain);
        for (int i = 0; i < 26; i++)
        {
            float fall = Mathf.Repeat(t * (1.7f + 0.8f * Odd(i, 1f)) + Odd(i, 2f), 1f);
            c.Dot(-200f + 400f * Odd(i, 3f) - 24f * fall, 150f - 300f * fall, 0.7f + 0.6f * Odd(i, 4f), new Color(0.70f, 0.85f, 1f, 0.55f * rain));
        }
    }

    static readonly Texture2D[] swinging = new Texture2D[3];

    static readonly Texture2D[] mannequins = new Texture2D[3];

    /// <summary>Dress Code: they stand ready, one strikes and the other gets under it, and then the other way round. Art/DressCode/menu.py drew all three.</summary>
    static void Mannequins(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.03f, 0.05f, 0.12f));
        for (int i = 0; i < mannequins.Length; i++) if (mannequins[i] == null) mannequins[i] = Resources.Load<Texture2D>("DressCode/Menu" + i);
        if (mannequins[0] == null || mannequins[1] == null || mannequins[2] == null) return;
        const float again = 1.4f; // from one blow to the next
        float since = Mathf.Repeat(t - 0.4f, again), hit = Mathf.Exp(-since * 8f);
        int who = Mathf.FloorToInt((t - 0.4f) / again) & 1;
        var at = new Shift(1.2f * hit * Sin(t * 55f), 4f, 1.05f + 0.03f * hit + 0.01f * Sin(t * 0.7f));
        c.Image(mannequins[0], at);
        if (t >= 0.4f) c.Image(mannequins[1 + who], at, Mathf.Clamp01(since / 0.05f) * Ramp(0.75f, 0.12f, since));
        for (int i = 0; i < 16; i++) // cubes of light
        {
            float rise = Mathf.Repeat(t * (0.10f + 0.07f * Odd(i, 1f)) + Odd(i, 2f), 1f);
            c.Box(-190f + 380f * Odd(i, 3f), 150f - 300f * rise, 1.5f + 2f * Odd(i, 4f), 1.5f + 2f * Odd(i, 4f), new Color(0.35f + 0.4f * Odd(i, 5f), 0.95f, 0.85f, 0.6f * Sin(rise * Mathf.PI)));
        }
    }

    static readonly Texture2D[] marksman = new Texture2D[3];

    /// <summary>Double Time: the ring closes on a drone, on the beat, and the shot goes off. Art/DoubleTime/menu.py drew the pictures.</summary>
    static void Marksman(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.05f, 0.03f, 0.12f));
        if (marksman[0] == null) { marksman[0] = Resources.Load<Texture2D>("DoubleTime/Menu"); marksman[1] = Resources.Load<Texture2D>("DoubleTime/MenuBand"); marksman[2] = Resources.Load<Texture2D>("DoubleTime/MenuRing"); }
        if (marksman[0] == null || marksman[1] == null || marksman[2] == null) return;
        const float beat = 60f / 108f;
        float left = 1f - Mathf.Repeat(t / beat, 1f), since = 1f - left, hit = Mathf.Exp(-since * 7f);
        bool shot = Mathf.FloorToInt(t / beat) % 4 != 0; // now and then it only closes in
        var at = new Shift(34f, -6f, 1.55f + 0.03f * hit, Scene.Size * -0.1752f, Scene.Size * 0.0140f); // close to the drone
        c.Image(marksman[0], at);
        Vector2 target = at.Of(Scene.Size * -0.1752f, Scene.Size * 0.0140f), muzzle = at.Of(Scene.Size * -0.052f, Scene.Size * 0.085f);
        if (shot && since < 0.22f)
        {
            float a = 1f - since / 0.22f;
            for (int i = 0; i <= 12; i++) { var p = Vector2.Lerp(muzzle, target, i / 12f); c.Glow(p, 9f, new Color(0.1f, 0.94f, 1f, 0.8f * a)); c.Glow(p, 4f, new Color(1f, 1f, 1f, a)); }
            c.Glow(target, 62f * (1f - 0.4f * a), new Color(1f, 0.745f, 0.1f, 0.9f * a)); c.Glow(target, 30f, new Color(1f, 1f, 1f, a));
        }
        float size = 0.17f + 0.018f * hit;
        c.Image(marksman[1], new Shift(target.x, target.y, size));
        c.Image(marksman[2], new Shift(target.x, target.y, size * (1.15f + 1.5f * left)), Mathf.Clamp01(since * 6f));
        for (int i = 0; i < 24; i++) // rain
        {
            float fall = Mathf.Repeat(t * (1.6f + 0.6f * Odd(i, 1f)) + Odd(i, 2f), 1f), x = -190f + 380f * Odd(i, 3f) + 14f * fall, y = -150f + 300f * fall;
            c.Box(x, y, 0.7f, 13f, new Color(0.7f, 0.9f, 1f, 0.22f));
        }
    }

    /// <summary>Hang Time: one on their line over the avenue, the other flies at them. Art/HangTime/menu.py drew them.</summary>
    static void Swingers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.10f, 0.10f, 0.095f));
        for (int i = 0; i < swinging.Length; i++) if (swinging[i] == null) swinging[i] = Resources.Load<Texture2D>("HangTime/Menu" + i);
        if (swinging[0] == null || swinging[1] == null || swinging[2] == null) return;
        const float turn = Mathf.PI * 2f / 3.4f;
        c.Image(swinging[0], new Shift(3f * Sin(t * turn), 0f, 1.08f + 0.03f * Sin(t * turn + 1f)));
        c.Image(swinging[2], new Shift(56f + 5f * Sin(t * turn + 0.5f), 4f + 2f * Sin(t * turn * 2f), 0.86f));
        c.Image(swinging[1], new Shift(-54f + 7f * Sin(t * turn + 3.4f), 3f * Sin(t * turn * 2f + 1f), 0.86f));
        for (int i = 0; i < 26; i++) // rain
        {
            float fall = Mathf.Repeat(t * (1.7f + 0.6f * Odd(i, 1f)) + Odd(i, 2f), 1f), x = -190f + 380f * Odd(i, 3f) - 22f * fall, y = -150f + 300f * fall;
            c.Box(x, y, 0.7f, 15f, new Color(1f, 1f, 0.95f, 0.20f));
        }
    }

    static readonly Texture2D[] shushed = new Texture2D[3];

    /// <summary>Quiet Please: a bell on the floor of the library, and who has come for it. Art/QuietPlease/menu.py took the pictures.</summary>
    static void Shushed(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.015f, 0.014f, 0.013f));
        for (int i = 0; i < shushed.Length; i++) if (shushed[i] == null) shushed[i] = Resources.Load<Texture2D>("QuietPlease/Menu" + i);
        if (shushed[0] == null || shushed[1] == null || shushed[2] == null) return;
        const float turn = Mathf.PI * 2f / 3.4f;
        c.Image(shushed[0], new Shift(2f * Sin(t * turn), 0f, 1.06f + 0.02f * Sin(t * turn + 1f)));
        c.Image(shushed[1], new Shift(4f * Sin(t * turn + 2f), 2f * Sin(t * turn * 2f), 1.06f + 0.025f * Sin(t * turn + 2f)));
        c.Image(shushed[2], new Shift(-3f * Sin(t * turn + 0.6f), 1.5f * Sin(t * turn * 2f + 1f), 1.08f));
    }

    static readonly Texture2D[] creeper = new Texture2D[4];

    /// <summary>You Watch It: the bulb blinks, and every time it's nearer. Art/YouWatchIt/menu.py took the pictures.</summary>
    static void Creeper(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.02f, 0.016f, 0.014f));
        for (int i = 0; i < creeper.Length; i++) if (creeper[i] == null) creeper[i] = Resources.Load<Texture2D>("YouWatchIt/Menu" + i);
        foreach (var p in creeper) if (p == null) return;
        const float each = 1.3f;
        float beat = Mathf.Repeat(t, each * creeper.Length), on = Mathf.Repeat(beat, each);
        if (Mathf.Min(on, each - on) < 0.07f) return; // you blinked
        float near = (int)(beat / each) / 3f, shake = near * near * 0.8f;
        c.Image(creeper[(int)(beat / each)], new Shift(shake * Sin(t * 47f), shake * Sin(t * 39f + 1f), 1.05f + 0.03f * on / each));
    }

    static readonly Texture2D[] guests = new Texture2D[4];

    /// <summary>Guest of Horror: somebody alone in a passage, until the house looks in and its candles go green. Art/GuestOfHorror/menu.py took the pictures.</summary>
    static void Guests(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.02f, 0.012f, 0.014f));
        for (int i = 0; i < guests.Length; i++) if (guests[i] == null) guests[i] = Resources.Load<Texture2D>("GuestOfHorror/Menu" + i);
        foreach (var g in guests) if (g == null) return;
        float beat = Mathf.Repeat(t, 2.4f);
        bool seen = beat > 1.2f;
        c.Image(guests[(seen ? 2 : 0) + (int)(beat / 0.3f) % 2], new Shift(0f, 0f, 1.09f));
        float snow = 1f - Mathf.Min(Mathf.Abs(beat - 1.2f), Mathf.Min(beat, 2.4f - beat)) / 0.1f; // where one turns into the other
        for (int i = 0; snow > 0f && i < 40; i++) c.Box(-170f + 340f * Odd(i, beat), -125f + i * 6.4f, 30f + 90f * Odd(i, 3f), 3f, new Color(0.75f, 0.9f, 0.8f, 0.5f * snow * Odd(i, 5f + beat)));
    }

    static Texture2D fingerboards;
    static readonly Color[] sprayed = { new Color(1f, 0.18f, 0.29f), new Color(0.12f, 0.48f, 1f), new Color(0.78f, 1f, 0.30f), new Color(1f, 0.88f, 0.29f) };

    /// <summary>Small Wheels: a kickflip over the bedroom. Tools/WheelsPress took the picture.</summary>
    static void Fingerboards(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(1f, 0.95f, 0.86f));
        if (fingerboards == null) fingerboards = Resources.Load<Texture2D>("SmallWheels/Menu");
        if (fingerboards == null) return;
        const float turn = Mathf.PI * 2f / 3.4f;
        c.Image(fingerboards, new Shift(5f * Sin(t * turn), 3f * Sin(t * turn * 2f), 1.09f + 0.03f * Sin(t * turn + 1f)));
        for (int i = 0; i < 14; i++) // paint in the air
        {
            float up = Mathf.Repeat(t * (0.35f + 0.25f * Odd(i, 1f)) + Odd(i, 2f), 1f), size = (2f + 4f * Odd(i, 4f)) * Mathf.Sin(up * Mathf.PI);
            c.Box(-150f + 300f * Odd(i, 3f) + 14f * Sin(t * 2f + i), 130f - 260f * up, size, size, sprayed[i % sprayed.Length]);
        }
    }

    static readonly Texture2D[] furniture = new Texture2D[3];

    /// <summary>Floor Model: an armchair tiptoes to the exit, and is only an armchair whenever the light comes round. Art/FloorModel/menu.py drew it.</summary>
    static void Furniture(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.11f, 0.07f, 0.05f));
        for (int i = 0; i < furniture.Length; i++) if (furniture[i] == null) furniture[i] = Resources.Load<Texture2D>("FloorModel/Menu" + i);
        foreach (var p in furniture) if (p == null) return;
        const float walk = 1.6f, still = 1.4f;
        float since = Mathf.Repeat(t, walk + still), big = 1.03f + 0.02f * Mathf.Min(1f, since / walk);
        bool stands = since > walk;
        float jump = stands ? Mathf.Exp(-(since - walk) * 10f) : 0f;
        c.Image(furniture[stands ? 2 : (int)(since / 0.2f) % 2], new Shift(0f, -2.5f * jump, big + 0.02f * jump));
    }

    static readonly Texture2D[] dungeon = new Texture2D[6];

    /// <summary>Split the Party: the dragon breathes in, and then out, six moments of it. Art/SplitTheParty/menu.py took them.</summary>
    static void Dungeon(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.03f, 0.02f, 0.02f));
        for (int i = 0; i < dungeon.Length; i++) if (dungeon[i] == null) dungeon[i] = Resources.Load<Texture2D>("SplitTheParty/Menu" + i);
        float at = Mathf.Repeat(t, 2.6f), blow = at - 0.6f;
        // It waits, the fire comes out and flickers for a while, and then it's gone
        float n = blow < 0f ? 0f : blow < 0.6f ? blow / 0.6f * 5f : 4.5f + 0.5f * Sin(blow * 17f);
        int now = Mathf.Min((int)n, 4);
        float hot = Mathf.Clamp01(blow * 3f) * Mathf.Clamp01((2.6f - at) * 2.5f);
        if (dungeon[now] == null || dungeon[now + 1] == null) return;
        var shift = new Shift(1.6f * hot * Sin(t * 57f), 1.6f * hot * Sin(t * 49f + 1f), 1.05f);
        c.Image(dungeon[0], shift);
        if (blow <= 0f) return;
        float there = Mathf.Clamp01((2.6f - at) * 2.5f);
        c.Image(dungeon[now], shift, there);
        c.Image(dungeon[now + 1], shift, (n - now) * there);
    }

    static readonly Texture2D[] thieves = new Texture2D[8];

    /// <summary>No Picnic: a raccoon makes off with lunch, and everybody else helps. Eight pictures that go round, as in a flip book. Art/NoPicnic/menu.py took them.</summary>
    static void Thieves(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.62f, 0.75f, 0.4f));
        for (int i = 0; i < thieves.Length; i++) if (thieves[i] == null) thieves[i] = Resources.Load<Texture2D>("NoPicnic/Menu" + i);
        var now = thieves[(int)Mathf.Repeat(t / 1.2f * thieves.Length, thieves.Length) % thieves.Length];
        if (now != null) c.Image(now, new Shift(0f, 0f, 1f));
    }

    static readonly Texture2D[] universe = new Texture2D[6];

    /// <summary>Big Crunch: a throw on its way, six moments of it one after the other, there and back. Art/BigCrunch/menu.py drew them.</summary>
    static void Universe(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.03f, 0.03f, 0.07f));
        float at = Mathf.PingPong(t * 2.4f, universe.Length - 1.001f);
        int now = (int)at;
        for (int i = now; i <= now + 1; i++) if (universe[i] == null) universe[i] = Resources.Load<Texture2D>("BigCrunch/Menu" + i);
        if (universe[now] == null || universe[now + 1] == null) return;
        var shift = new Shift(0f, 3f * Sin(t * 1.2f), 1.04f);
        c.Image(universe[now], shift);
        c.Image(universe[now + 1], shift, at - now);
    }

    static readonly Texture2D[] lights = new Texture2D[6];

    /// <summary>Half Light: down the pipe behind the blue one, six moments that go round. Art/HalfLight/menu.py drew them.</summary>
    static void Lights(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.36f, 0.64f, 0.94f));
        int now = (int)Mathf.Repeat(t * 15f, lights.Length);
        if (lights[now] == null) lights[now] = Resources.Load<Texture2D>("HalfLight/Menu" + now);
        if (lights[now] == null) return;
        const float turn = Mathf.PI * 2f / 2.4f;
        c.Image(lights[now], new Shift(2f * Sin(t * turn), 1.5f * Sin(t * turn * 2f), 1.10f));
    }

    static readonly Texture2D[] buzzing = new Texture2D[3];

    /// <summary>Buzz Off: the two of them between the presents, off into the tunnel. Art/BuzzOff/menu.py drew them and says where their lights are.</summary>
    static void Buzzing(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.09f, 0.05f, 0.04f));
        for (int i = 0; i < buzzing.Length; i++) if (buzzing[i] == null) buzzing[i] = Resources.Load<Texture2D>("BuzzOff/Menu" + i);
        if (buzzing[0] == null || buzzing[1] == null || buzzing[2] == null) return;
        // They never hang still: a slow swing, and a little shiver on top.
        var blue = new Shift(6f * Sin(t * 0.9f) + 0.5f * Sin(t * 23f), 4f * Sin(t * 1.5f + 1f), 1f + 0.04f * Sin(t * 0.6f), 73f, -49f);
        var red = new Shift(5f * Sin(t * 0.8f + 2f) + 0.6f * Sin(t * 21f), 5f * Sin(t * 1.3f), 1f + 0.03f * Sin(t * 0.7f + 1f), -42f, 32f);
        c.Image(buzzing[0], new Shift(-2f * Sin(t * 0.8f + 2f), 0f, 1.05f));
        c.Box(0f, 0f, 900f, 900f, new Color(0.02f, 0.03f, 0.10f, 0.62f)); // or red paper swallows the red one
        c.Glow(blue.Of(73f, -49f), 56f, new Color(0.35f, 0.65f, 1f, 0.30f + 0.05f * Sin(t * 9f)));
        c.Image(buzzing[1], blue);
        c.Glow(red.Of(-42f, 32f), 84f, new Color(1f, 0.62f, 0.35f, 0.24f + 0.05f * Sin(t * 8f)));
        c.Image(buzzing[2], red);
        // Dust in the light of the lamps
        for (int i = 0; i < 16; i++)
        {
            float age = Mathf.Repeat(t * 0.35f + i * 0.618f, 1f), reach = 20f + 190f * age * age;
            c.Glow(reach * Mathf.Cos(i * 2.4f), reach * Mathf.Sin(i * 2.4f) - 20f, 1.2f + 2.4f * age, new Color(1f, 0.92f, 0.78f, 0.75f * Sin(age * Mathf.PI)));
        }
    }

    static readonly Texture2D[] floor = new Texture2D[3];

    /// <summary>Floor War: rifles crack, and a rocket goes across the sandbox. Art/FloorWar/menu.py drew them; the numbers are where it put their muzzles.</summary>
    static void Troops(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.12f, 0.12f, 0.17f));
        for (int i = 0; i < floor.Length; i++) if (floor[i] == null) floor[i] = Resources.Load<Texture2D>("FloorWar/Menu" + i);
        if (floor[0] == null || floor[1] == null || floor[2] == null) return;
        const float round = 3.6f, fires = 0.8f, flies = 0.42f;
        float now = Mathf.Repeat(t, round), since = now - fires, hit = since - flies, sway = Sin(t * Mathf.PI * 2f / round);
        float shake = hit > 0f ? Mathf.Exp(-hit * 6f) * Sin(hit * 60f) : 0f, kick = since > 0f ? Mathf.Exp(-since * 7f) : 0f;
        var back = new Shift(-1.5f * sway + shake, 0.5f * shake, 1.03f);
        var blue = new Shift(1.2f * sway + 1.6f * shake, 1.5f * shake, 1.03f, 90f, 90f);
        var red = new Shift(1.8f * sway - 3f * kick, 0.6f * shake, 1.03f, -90f, 90f);
        c.Image(floor[0], back);
        // The moon, a window of the house, and Mom's flashlight.
        c.Glow(back.Of(88f, -152f), 62f, new Color(1f, 0.95f, 0.78f, 0.30f));
        c.Glow(back.Of(-90f, -97f), 34f, new Color(1f, 0.75f, 0.35f, 0.26f));
        c.Glow(back.Of(-157f, -160f), 58f, new Color(1f, 0.93f, 0.7f, 0.50f + 0.05f * Sin(t * 23f)));
        c.Image(floor[1], blue);
        Vector2 muzzle = red.Of(-58f, 35f), target = new Vector2(47f, 62f);
        // It lands just short of them.
        if (hit > 0f && hit < 1.5f)
        {
            for (int i = 0; i < 9; i++)
            {
                float age = Mathf.Clamp01(hit / (0.9f + 0.6f * Odd(i, 1f))), way = (Odd(i, 2f) - 0.5f) * 2.6f;
                float dust = 0.62f + 0.20f * Odd(i, 3f);
                c.Glow(target.x + Sin(way) * 34f * age, target.y - 8f - (16f + 34f * Odd(i, 4f)) * age, 13f + 22f * age, new Color(dust, dust * 0.80f, dust * 0.58f, 0.75f * (1f - age)));
            }
            float flash = Mathf.Clamp01(1f - hit / 0.30f);
            c.Glow(target.x, target.y - 6f, 66f, new Color(1f, 0.62f, 0.22f, 0.9f * flash));
            c.Glow(target.x, target.y - 6f, 30f, new Color(1f, 0.93f, 0.7f, flash));
            for (int i = 0; i < 12; i++)
            {
                float way = (Odd(i, 5f) - 0.5f) * 2.8f, speed = 50f + 60f * Odd(i, 6f), left = 1f - hit / 0.7f;
                if (left > 0f) c.Dot(target.x + Sin(way) * speed * hit, target.y - Mathf.Cos(way) * speed * 1.3f * hit + 150f * hit * hit, 1.3f * left, new Color(1f, 0.75f, 0.3f));
            }
        }
        c.Image(floor[2], red);
        if (since > 0f)
        {
            float gone = Mathf.Clamp01(since / flies);
            for (int i = 0; i < 12; i++)
            {
                float at = i / 11f, age = since - at * flies;
                if (age < 0f) continue;
                var p = Vector2.Lerp(muzzle, target, at);
                c.Glow(p.x, p.y - 7f * age, 4f + 9f * age, new Color(0.86f, 0.83f, 0.78f, 0.55f * Mathf.Clamp01(1f - age / 1.1f)));
            }
            if (gone < 1f) { var p = Vector2.Lerp(muzzle, target, gone); c.Dot(p.x, p.y, 2.2f, new Color(0.9f, 0.25f, 0.2f)); c.Glow(p, 13f, new Color(1f, 0.75f, 0.35f, 0.95f)); }
            c.Glow(muzzle, 34f, new Color(1f, 0.8f, 0.45f, kick));
        }
        // The rifles, each in his own time.
        for (int i = 0; i < TroopShots.Length; i++)
        {
            var (at, from, to, fromBlue) = TroopShots[i];
            float age = now - at;
            if (age < 0f || age > 0.13f) continue;
            var a = (fromBlue ? blue : red).Of(from.x, from.y);
            float seen = 1f - age / 0.13f;
            for (int k = 0; k < 7; k++) { var p = Vector2.Lerp(a, to, Mathf.Clamp01(age / 0.10f) * (0.55f + 0.45f * k / 6f)); c.Glow(p, 2.6f, new Color(1f, 0.9f, 0.6f, 0.8f * seen)); }
            c.Spark(a, 11f, new Color(1f, 0.85f, 0.5f, seen));
        }
    }
    static readonly (float at, Vector2 from, Vector2 to, bool blue)[] TroopShots =
    {
        (0.15f, new Vector2(62f, 43.5f), new Vector2(-40f, 54f), true), (0.45f, new Vector2(-18.6f, 61.8f), new Vector2(60f, 58f), false), (1.85f, new Vector2(53f, 10.5f), new Vector2(-70f, 22f), true),
        (2.20f, new Vector2(-18.6f, 61.8f), new Vector2(66f, 30f), false), (2.50f, new Vector2(62f, 43.5f), new Vector2(-34f, 66f), true), (3.05f, new Vector2(53f, 10.5f), new Vector2(-60f, 30f), true),
    };

    static readonly Texture2D[] house = new Texture2D[3];

    /// <summary>The Floor Is Lava: blue swings on the chandelier, red is in the air, and embers go up all over the living room. From menu.py.</summary>
    static void Climbers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.10f, 0.03f, 0.02f));
        for (int i = 0; i < house.Length; i++) if (house[i] == null) house[i] = Resources.Load<Texture2D>("TheFloorIsLava/Menu" + i);
        if (house[0] == null || house[1] == null || house[2] == null) return;
        var room = new Shift(-1.5f * Sin(t * 0.5f), -10f, 1.03f);
        c.Image(house[0], room);
        // It breathes, and bursts here and there.
        c.Glow(-70f, 128f, 120f, new Color(1f, 0.42f, 0.08f, 0.20f + 0.10f * Sin(t * 1.7f)));
        c.Glow(80f, 118f, 110f, new Color(1f, 0.42f, 0.08f, 0.20f + 0.10f * Sin(t * 1.3f + 2f)));
        for (int i = 0; i < 3; i++)
        {
            float age = Mathf.Repeat(t * 0.55f + i * 0.37f, 1f), turn = Mathf.Floor(t * 0.55f + i * 0.37f);
            float x = -125f + 250f * Mathf.Repeat(turn * 0.618f + i * 0.31f, 1f), y = 74f + 40f * Mathf.Repeat(turn * 0.382f + i * 0.17f, 1f), pop = Mathf.Clamp01((age - 0.7f) / 0.3f);
            c.Oval(x, y, (3f + 11f * age) * (1f + 0.5f * pop), (2f + 7f * age) * (1f + 0.3f * pop), new Color(1f, 0.72f, 0.25f, 0.85f * Mathf.Min(1f, age * 4f) * (1f - pop)));
        }
        c.Image(house[1], new Shift(4.5f * Sin(t * 1.9f), 1.2f * Mathf.Abs(Sin(t * 1.9f)) - 6f, 1.03f, 98f, -150f));
        float hop = Mathf.Repeat(t * 0.8f, 1f);
        c.Image(house[2], new Shift(-3f + 6f * hop - 6f * Mathf.SmoothStep(0f, 1f, (hop - 0.9f) * 10f), 1f - 34f * hop * (1f - hop), 1.03f, -95f, 30f));
        for (int i = 0; i < 26; i++)
        {
            float age = Mathf.Repeat(t * (0.22f + 0.14f * Mathf.Repeat(i * 0.382f, 1f)) + i * 0.618f, 1f);
            float x = -165f + 330f * Mathf.Repeat(i * 0.7549f, 1f) + 9f * Sin(t * 1.6f + i * 2.1f) * age, y = 135f - 215f * age;
            c.Spark(new Vector2(x, y), (1.6f + 1.6f * Mathf.Repeat(i * 0.271f, 1f)) * (1f - age * 0.6f), Color.Lerp(new Color(1f, 0.85f, 0.45f, 1f), new Color(1f, 0.32f, 0.06f, 0f), age));
        }
    }

    static readonly Texture2D[] chase = new Texture2D[3];

    /// <summary>Getaway: the robber weaves at you through the rain with the siren right behind. Art/Getaway/menu.py drew them and says where their lamps are.</summary>
    static void Chased(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.10f, 0.06f, 0.15f));
        for (int i = 0; i < chase.Length; i++) if (chase[i] == null) chase[i] = Resources.Load<Texture2D>("Getaway/Menu" + i);
        if (chase[0] == null || chase[1] == null || chase[2] == null) return;
        // Two quick flashes of the one, then two of the other.
        float k = Mathf.Repeat(t * 1.4f, 1f);
        float Flash(float x) => x < 0f || x > 0.5f ? 0f : Mathf.Clamp01(1f - Mathf.Repeat(x, 0.25f) / 0.25f);
        float red = Flash(k), blue = Flash(k - 0.5f), shake = Sin(t * 41f), gain = 0.5f + 0.5f * Sin(t * 0.9f);
        Color r = new Color(1f, 0.10f, 0.08f), b = new Color(0.15f, 0.35f, 1f), lamp = new Color(1f, 0.93f, 0.80f);
        c.Image(chase[0], new Shift(-2f * Sin(t * 0.5f), 0f, 1.04f + 0.012f * Sin(t * 0.7f), 28f, 23f));
        var cop = new Shift(2.5f * Sin(t * 1.3f), 0.5f * shake * Sin(t * 5f), 1.0f + 0.05f * gain, -60f, 40f);
        c.Glow(-70f, 70f, 95f, UI.Alpha(red > blue ? r : b, 0.30f * Mathf.Max(red, blue))); // on the wet street
        c.Image(chase[1], cop);
        c.Glow(cop.Of(-72f, -13f), 52f, UI.Alpha(r, 0.95f * red)); c.Glow(cop.Of(-72f, -13f), 16f, new Color(1f, 0.8f, 0.75f, red));
        c.Glow(cop.Of(-42f, -10f), 52f, UI.Alpha(b, 0.95f * blue)); c.Glow(cop.Of(-42f, -10f), 16f, new Color(0.8f, 0.88f, 1f, blue));
        c.Glow(cop.Of(-89f, 20f), 17f, UI.Alpha(lamp, 0.55f)); c.Glow(cop.Of(-40f, 24f), 17f, UI.Alpha(lamp, 0.55f));
        var car = new Shift(5f * Sin(t * 1.1f + 1f), 0.6f * shake * Sin(t * 3f), 1.02f + 0.02f * Sin(t * 0.8f), 20f, 50f);
        c.Image(chase[2], car);
        c.Glow(car.Of(57f, 66f), 46f, UI.Alpha(lamp, 0.62f)); c.Glow(car.Of(-43f, 52f), 38f, UI.Alpha(lamp, 0.55f));
        // Rain, faster the nearer it is.
        for (int i = 0; i < 34; i++)
        {
            float near = Mathf.Repeat(i * 0.754878f, 1f), y = Mathf.Repeat(i * 0.569840f * 340f + t * (300f + 330f * near), 340f) - 170f, x = Mathf.Repeat(i * 0.618034f + t * 0.03f, 1f) * 420f - 210f;
            c.Box(x, y, 0.7f + 0.5f * near, 9f + 15f * near, new Color(0.75f, 0.82f, 1f, 0.12f + 0.16f * near));
        }
    }

    static readonly Texture2D[] stop = new Texture2D[5];

    /// <summary>Probable Cause: the driver points at nothing at all, and the package goes the other way. Art/ProbableCause/menu.py drew them, with the game's own shaders.</summary>
    static void PulledOver(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.09f, 0.11f, 0.29f));
        for (int i = 0; i < stop.Length; i++) if (stop[i] == null) stop[i] = Resources.Load<Texture2D>("ProbableCause/Menu" + i);
        foreach (var picture in stop) if (picture == null) return;
        // The strobes take turns, as slowly as in the game: the road and the bridge once more, in the red and in the blue.
        float Flash(float x) { x = Mathf.Repeat(x, 1f); return Mathf.Clamp01(x / 0.16f) * Mathf.Clamp01((0.52f - x) / 0.18f); }
        var road = new Shift(-1.5f * Sin(t * 0.4f), 0f, 1.03f);
        c.Image(stop[0], road);
        c.Image(stop[3], road, Flash(t * 0.8f)); c.Image(stop[4], road, Flash(t * 0.8f + 0.5f));
        // The driver can't sit still.
        c.Image(stop[1], new Shift(0.6f * Sin(t * 0.9f), 0.5f * Sin(t * 7f) * Mathf.Max(0f, Sin(t * 1.7f)), 1.03f, 0f, 60f));
        // The officer goes up on their toes. Where? What?
        float look = 0.5f - 0.5f * Mathf.Cos(t * 1.6f);
        c.Image(stop[2], new Shift(3f * look, -1.6f * look, 1.03f + 0.012f * look, 80f, 150f));
    }

    static readonly Texture2D[] mart = new Texture2D[3];

    /// <summary>Express Lane: two full carts come down the shop, wobbling. Art/ExpressLane/menu.py drew them.</summary>
    static void Shoppers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.85f, 0.80f, 0.68f));
        for (int i = 0; i < mart.Length; i++) if (mart[i] == null) mart[i] = Resources.Load<Texture2D>("ExpressLane/Menu" + i);
        if (mart[0] == null || mart[1] == null || mart[2] == null) return;
        // The shop comes past, and they take turns to be ahead.
        c.Image(mart[0], new Shift(1.5f * Sin(t * 0.8f), 0f, 1.05f + 0.02f * Sin(t * 0.5f), 0f, -10f));
        float ahead = Sin(t * 0.9f);
        for (int p = 1; p >= 0; p--)
        {
            float side = p == 0 ? 1f : -1f, rattle = 0.5f * Mathf.Abs(Sin(t * (p == 0 ? 13f : 14.5f)));
            c.Image(mart[p == 0 ? 2 : 1], new Shift(2.5f * Sin(t * 1.7f + p * 2f), side * ahead * 2f - rattle, 1.03f + 0.03f * side * ahead, side * -76f, 40f));
        }
    }

    static readonly Texture2D[] ends = new Texture2D[3];

    /// <summary>Loose Ends: two of them float over the Earth, each with a bag they're sure about. Art/LooseEnds/menu.py drew them; the numbers are where it put the warning lights.</summary>
    static void Astronauts(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.62f, 0.62f, 0.60f));
        for (int i = 0; i < ends.Length; i++) if (ends[i] == null) ends[i] = Resources.Load<Texture2D>("LooseEnds/Menu" + i);
        if (ends[0] == null || ends[1] == null || ends[2] == null) return;
        const float round = 3.6f, turn = Mathf.PI * 2f / round;
        var room = new Shift(1.5f * Sin(t * turn + 1f), -1.5f * Sin(t * turn), 1.05f);
        c.Image(ends[0], room);
        // The engines are about to fire
        float on = Mathf.Clamp01(Sin(t * turn * 3f) * 3f);
        for (int s = -1; s <= 1; s += 2) c.Glow(room.Of(s * 51.5f, -105.5f), 22f, new Color(1f, 0.55f, 0.12f, 0.9f * on));
        c.Image(ends[1], new Shift(2f * Sin(t * turn), 5f * Sin(t * turn + 2.2f), 1.02f + 0.012f * Sin(t * turn + 1f)));
        c.Image(ends[2], new Shift(-2.5f * Sin(t * turn + 0.7f), 5f * Sin(t * turn), 1.02f + 0.012f * Sin(t * turn + 3f)));
    }

    static readonly Texture2D[] neon = new Texture2D[3];

    /// <summary>Where a spot in Ricochet's court is in its picture (x, y), and how far away (z). The eye is that of Art/Ricochet/menu.py.</summary>
    static Vector3 InCourt(Vector3 p)
    {
        Vector3 eye = new Vector3(2.30f, 0.58f, -4.05f), look = (new Vector3(-0.80f, 1.13f, -1.05f) - eye).normalized, right = Vector3.Cross(Vector3.up, look).normalized, up = Vector3.Cross(look, right);
        float far = Mathf.Max(0.05f, Vector3.Dot(p - eye, look)), k = 165f / 0.4663f / far; // 50 degrees
        return new Vector3(Vector3.Dot(p - eye, right) * k, -Vector3.Dot(p - eye, up) * k, far);
    }

    /// <summary>Ricochet: blue's ball comes off the wall, and red bends over backwards to let it by. Art/Ricochet/menu.py drew them.</summary>
    static void Dodgers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.05f, 0.07f, 0.11f));
        for (int i = 0; i < neon.Length; i++) if (neon[i] == null) neon[i] = Resources.Load<Texture2D>("Ricochet/Menu" + i);
        if (neon[0] == null || neon[1] == null || neon[2] == null) return;
        const float round = 2.6f, turn = Mathf.PI * 2f / round;
        var court = new Shift(0f, 0f, 1.02f);
        var me = new Shift(1.5f * Sin(t * turn), 1.5f * Sin(t * turn + 1.2f), 1.02f);
        Vector3 hand = new Vector3(-0.95f, 1.45f, 0.62f), wall = new Vector3(-4.2f, 2.55f, 1.35f), over = new Vector3(0.05f, 1.22f, -2.55f);
        // Quickly to the wall, slowly past red, and gone
        Vector3 Ball(float at) => at < 0.5f ? Vector3.Lerp(hand, wall, at / 0.5f) : wall + (over - wall) * Along((at - 0.5f) / 0.9f);
        float now = Mathf.Repeat(t, round), hit = now - 0.5f;
        var blue = new Color(0.12f, 0.71f, 1f);

        c.Image(neon[0], court);
        if (hit > 0f)
        {
            Vector2 at = court.Of(InCourt(wall).x, InCourt(wall).y);
            c.Glow(at, 62f + 50f * hit, UI.Alpha(blue, 0.75f * Mathf.Exp(-hit * 2.2f)));
            c.Spark(at, 26f * Mathf.Exp(-hit * 5f), Color.white);
        }
        c.Image(neon[1], new Shift(-1f * Sin(t * turn + 0.6f), 1f * Sin(t * turn + 2f), 1.02f));
        c.Image(neon[2], me);
        for (int k = 34; k >= 0; k--) // the ball, and what it leaves in the air
        {
            float at = now - k * (now < 0.6f ? 0.012f : 0.02f);
            if (at < 0f || at > 2.1f) continue;
            var p = InCourt(Ball(at));
            if (p.z < 0.3f) continue;
            float left = 1f - k / 35f, size = 0.17f * 354f / p.z;
            c.Glow(court.Of(p.x, p.y), size * (k == 0 ? 2.6f : 0.4f + 0.9f * left), UI.Alpha(blue, k == 0 ? 0.8f : 0.45f * left * left));
            if (k < 5) c.Glow(court.Of(p.x, p.y), size * (1.35f - 0.2f * k), new Color(0.88f, 0.97f, 1f, 1f - 0.2f * k));
        }
    }

    static readonly Texture2D[] foam = new Texture2D[3];

    /// <summary>Sold Separately: red empties the drum, and blue bends over backwards under the darts. Art/SoldSeparately/menu.py drew them; the numbers are where it put the muzzle.</summary>
    static void Shootout(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.42f, 0.62f, 0.85f));
        for (int i = 0; i < foam.Length; i++) if (foam[i] == null) foam[i] = Resources.Load<Texture2D>("SoldSeparately/Menu" + i);
        if (foam[0] == null || foam[1] == null || foam[2] == null) return;
        const float round = 2.4f, turn = Mathf.PI * 2f / round, first = 0.2f, apart = 0.2f, speed = 380f;
        const int shots = 7;
        float now = Mathf.Repeat(t, round), kick = 0f;
        for (int i = 0; i < shots; i++) if (now >= first + i * apart) kick = Mathf.Exp(-(now - first - i * apart) * 13f);
        var yard = new Shift(1.2f * Sin(t * turn), 0f, 1.03f);
        var red = new Shift(1.2f * Sin(t * turn) + 3f * kick, -1.2f * kick, 1.02f);
        var blue = new Shift(1.5f * Sin(t * turn + 2.4f), 1.6f * Sin(t * turn * 2f), 1.02f);
        Vector2 muzzle = red.Of(32f, -33f);

        c.Image(foam[0], yard);
        c.Image(foam[2], blue);
        for (int i = 0; i < shots; i++)
        {
            float gone = (now - first - i * apart) * speed;
            if (gone < 0f || gone > 270f) continue;
            float x = 32f - gone, y = -34f - 5f * Odd(i, 3f) + gone * 0.004f * (Odd(i, 7f) - 0.7f);
            for (int k = 0; k < 6; k++) c.Box(x + 16f + k * 6f, y, 6f, 4f - 0.5f * k, new Color(1f, 1f, 1f, 0.72f - 0.11f * k)); // what it leaves in the air
            c.Box(x + 5.5f, y, 15f, 5.6f, new Color(0.10f, 0.36f, 0.92f));
            c.Dot(x - 3f, y, 3.7f, new Color(1f, 0.30f, 0.06f));
        }
        c.Image(foam[1], red);
        if (kick > 0.02f)
        {
            c.Glow(muzzle, 26f * kick, new Color(1f, 1f, 1f, 0.9f * kick));
            c.Spark(muzzle, 13f * kick, new Color(1f, 0.93f, 0.6f, 1f));
        }
    }

    static readonly Texture2D[] posts = new Texture2D[4];

    /// <summary>Post Haste: they wait, red goes down, and blue's hook goes over. Art/PostHaste/menu.py drew each moment.</summary>
    static void Masters(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.89f, 0.87f, 0.81f));
        for (int i = 0; i < posts.Length; i++) if (posts[i] == null) posts[i] = Resources.Load<Texture2D>("PostHaste/Menu" + i);
        foreach (var p in posts) if (p == null) return;
        const float round = 2.4f, down = 0.95f, over = 1.15f, up = 2.2f, turn = Mathf.PI * 2f / round;
        float now = Mathf.Repeat(t, round), swing = now >= over && now < up ? Mathf.Exp(-(now - over) * 9f) : 0f;
        c.Image(posts[0], new Shift(1.5f * Sin(t * turn), 0f, 1.03f + 0.012f * swing));
        int moment = now < down ? 1 : now < over || now >= up ? 2 : 3;
        c.Image(posts[moment], new Shift(-2.5f * swing + 0.5f * Sin(t * turn + 2f), 0f, 1.03f, 0f, 165f));
    }

    /// <summary>From 0 to 1, where it nearly stands still, and then off again.</summary>
    static float Along(float u) => 1f + 0.12f * (u - 1f) + (u < 1f ? -0.88f * (u - 1f) * (u - 1f) : 3f * (u - 1f) * (u - 1f) * (u - 1f));

    static readonly Texture2D[] push = new Texture2D[3];

    /// <summary>Pushover: the statue rocks on red's edge, and coins drop past the glass. Art/Pushover/menu.py drew them; the numbers are where its rubies and bulbs are.</summary>
    static void Teetering(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.09f, 0.03f, 0.17f));
        for (int i = 0; i < push.Length; i++) if (push[i] == null) push[i] = Resources.Load<Texture2D>("Pushover/Menu" + i);
        if (push[0] == null || push[1] == null || push[2] == null) return;
        const float round = 2.4f, turn = Mathf.PI * 2f / round;
        // A shove, then it rocks until the next one
        float since = Mathf.Repeat(t, round), rock = Mathf.Exp(-since * 1.5f) * Sin(since * turn * 3f);
        var room = new Shift(-0.6f * rock, 5f, 1.03f);
        var statue = new Shift(-5f * rock, 6f + 1.6f * Mathf.Abs(rock), 1.03f + 0.012f * rock, -40f, 150f);

        c.Image(push[0], room);
        c.Glow(room.Of(94f, -84f), 105f, new Color(1f, 0.72f, 0.25f, 0.10f + 0.07f * Sin(t * turn * 2f))); // the sign
        c.Image(push[1], statue);
        float gleam = Mathf.Max(0f, Sin(t * turn + 0.6f));
        c.Glow(statue.Of(-63f, 50f), 26f, new Color(1f, 0.08f, 0.12f, 0.35f + 0.25f * gleam));
        c.Spark(statue.Of(-70f, 43f), 12f * gleam, new Color(1f, 0.92f, 0.86f, gleam));
        c.Spark(statue.Of(-49f, -98f), 13f * Mathf.Max(0f, Sin(t * turn + 3.4f)), new Color(1f, 0.95f, 0.75f));
        c.Image(push[2], new Shift(1.5f * Sin(t * turn + 1f), 5f * Sin(t * turn), 1.05f + 0.02f * Sin(t * turn + 2f)));
    }

    static readonly Texture2D[] belt = new Texture2D[3];

    /// <summary>Mixed Signals: somebody reaches for a slot, and a banana peel is on its way over. Art/MixedSignals/menu.py drew them.</summary>
    static void Sorters(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.80f, 0.82f, 0.82f));
        for (int i = 0; i < belt.Length; i++) if (belt[i] == null) belt[i] = Resources.Load<Texture2D>("MixedSignals/Menu" + i);
        if (belt[0] == null || belt[1] == null || belt[2] == null) return;
        const float round = 2.8f, turn = Mathf.PI * 2f / round;
        c.Image(belt[0], new Shift(1.2f * Sin(t * turn + 1f), 0f, 1.03f));
        float way = Sin(t * turn);
        c.Image(belt[1], new Shift(4f * way * (1.4f - 0.4f * way * way), 1.5f * Mathf.Abs(way), 1.03f));
        c.Image(belt[2], new Shift(-5f * Sin(t * turn + 0.8f), 9f * Sin(t * turn * 2f), 1.05f + 0.03f * Sin(t * turn * 2f + 1f), 80f, -60f));
    }

    static readonly Texture2D[] gods = new Texture2D[3];

    /// <summary>Small Gods: tea at the end of a hallway, and somebody's rocket is about to leave. The pictures are the game's own; the numbers are where its rocket and lamp are.</summary>
    static void Tea(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.10f, 0.08f, 0.04f));
        for (int i = 0; i < gods.Length; i++) if (gods[i] == null) gods[i] = Resources.Load<Texture2D>("SmallGods/Menu" + i);
        if (gods[0] == null || gods[1] == null || gods[2] == null) return;
        const float round = 3.6f, turn = Mathf.PI * 2f / round;
        var room = new Shift(1.2f * Sin(t * turn), 1f * Sin(t * turn + 1f), 1.04f);
        c.Image(gods[0], room);
        c.Glow(room.Of(-59f, -115f), 26f, new Color(1f, 0.62f, 0.24f, 0.22f + 0.05f * Sin(t * turn * 5f)));
        // The planet hangs over its saucer. Its rocket is warming up
        float hot = 0.5f + 0.5f * Sin(t * turn * 2f);
        var planet = new Shift(1.5f * Sin(t * turn + 2f), 3.5f * Sin(t * turn), 1.03f, 0f, 60f);
        c.Image(gods[1], planet);
        for (int s = -1; s <= 1; s++) c.Glow(planet.Of(3f + s * 6f, 64f - 2f * Mathf.Abs(s)), 9f + 5f * hot + 2f * Sin(t * turn * 9f + s), new Color(1f, 0.55f + 0.2f * hot, 0.18f, 0.35f + 0.5f * hot));
        c.Image(gods[2], new Shift(3f * Sin(t * turn + 0.6f), 3f * Sin(t * turn + 2.4f), 1.04f, 100f, 100f));
    }

    static readonly Texture2D[] spy = new Texture2D[3];

    /// <summary>Eye Spy: the whole island on a sunny page, and a glass that goes over it. There's a duck under it. Art/EyeSpy/print.html printed them.</summary>
    static void Searchers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.97f, 0.48f, 0.55f));
        for (int i = 0; i < spy.Length; i++) if (spy[i] == null) spy[i] = Resources.Load<Texture2D>("EyeSpy/Menu" + i);
        if (spy[0] == null || spy[1] == null || spy[2] == null) return;
        const float turn = Mathf.PI * 2f / 3.6f;
        c.Image(spy[0], new Shift(0f, 0f, 1.06f + 0.02f * Sin(t * turn)));
        c.Image(spy[1], new Shift(-1.5f * Sin(t * turn), 2f + 2f * Sin(t * turn + 1.4f)));
        c.Image(spy[2], new Shift(-9f + 13f * Sin(t * turn + 0.6f), -4f + 8f * Sin(t * turn * 2f)));
    }

    static readonly Texture2D[] cheese = new Texture2D[3];

    /// <summary>Say Cheese: a full hall, two of the people in it, and a phone that has found one. Every now and then it flashes. Art/SayCheese/see.html took them.</summary>
    static void Photographers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.10f, 0.08f, 0.08f));
        for (int i = 0; i < cheese.Length; i++) if (cheese[i] == null) cheese[i] = Resources.Load<Texture2D>("SayCheese/Menu" + i);
        if (cheese[0] == null || cheese[1] == null || cheese[2] == null) return;
        const float round = 3.6f, turn = Mathf.PI * 2f / round;
        float since = Mathf.Repeat(t, round), flash = Mathf.Clamp01(1f - since / 0.3f), kick = Mathf.Clamp01(1f - since / 0.2f);
        c.Image(cheese[0], new Shift(3f * Sin(t * turn), 0f, 1.10f + 0.02f * Sin(t * turn + 1f)));
        c.Image(cheese[1], new Shift(-4f * Sin(t * turn), 2f - 5f * Mathf.Abs(Sin(t * turn * 2f)), 1.02f));
        c.Image(cheese[2], new Shift(3f * Sin(t * turn + 0.8f), 3f * Sin(t * turn * 2f) + 5f * kick, 1f));
        if (flash > 0f) c.Box(0f, 0f, 900f, 900f, new Color(1f, 0.98f, 0.92f, 0.7f * flash * flash));
    }

    static readonly Texture2D[] selves = new Texture2D[3];

    /// <summary>Again: somebody runs, and so does everybody they were in the loops before. Every now and then the film jumps back a bit.</summary>
    static void Selves(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.11f, 0.08f, 0.13f));
        for (int i = 0; i < selves.Length; i++) if (selves[i] == null) selves[i] = Resources.Load<Texture2D>("Again/Menu" + i);
        if (selves[0] == null || selves[1] == null || selves[2] == null) return;
        const float round = 3.6f, step = Mathf.PI * 2f / 0.6f;
        // Run for a while, then back to where it started in no time
        float u = Mathf.Repeat(t, round) / round, k = u < 0.88f ? u / 0.88f : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.88f) / 0.12f), jump = u < 0.88f ? 0f : Sin((u - 0.88f) / 0.12f * Mathf.PI);
        c.Image(selves[0], new Shift(3f * jump * Sin(t * 90f), 0f, 1.08f + 0.05f * k, 0f, -10f));
        c.Image(selves[1], new Shift(5f * jump * Sin(t * 70f), 3f - 5f * Mathf.Abs(Sin(t * step / 2f + 0.9f)), 1.03f + 0.09f * k, 20f, -10f), 1f - 0.5f * jump);
        c.Image(selves[2], new Shift(-6f * k + 4f * jump * Sin(t * 80f), 5f - 8f * Mathf.Abs(Sin(t * step / 2f)), 1.0f + 0.16f * k, -30f, -40f));
        if (jump > 0f) for (int i = 0; i < 3; i++) c.Box(0f, -90f + 80f * i + 30f * Sin(t * 40f + i * 2f), 900f, 1.6f, new Color(1f, 0.96f, 0.85f, 0.35f * jump));
    }

    static readonly Texture2D[] fair = new Texture2D[5];

    static readonly Texture2D[] bmx = new Texture2D[3];

    /// <summary>Big Air: a superman and a backflip over the park, in ballpoint, one going up while the other comes down.</summary>
    static void Flyers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.98f, 0.97f, 0.94f));
        for (int i = 0; i < bmx.Length; i++) if (bmx[i] == null) bmx[i] = Resources.Load<Texture2D>("BigAir/Menu" + i);
        foreach (var b in bmx) if (b == null) return;
        float a = Mathf.PI * 2f * t / 2.4f;
        c.Image(bmx[0], new Shift(-5f * Sin(a), 4f + 5f * Sin(a + 1.57f), 1.1f));
        c.Image(bmx[2], new Shift(78f + 7f * Sin(a + 2.2f), 38f - 13f * Sin(a + 0.9f), 0.62f + 0.03f * Sin(a + 2f)));
        c.Image(bmx[1], new Shift(-14f + 6f * Sin(a), -22f - 11f * Sin(a), 0.86f + 0.03f * Sin(a + 1f)));
    }

    static readonly Texture2D[] paper = new Texture2D[3];

    /// <summary>Draw the Line: somebody in red ballpoint runs, and a pencil draws a line right in front of them. Art/DrawTheLine/press.py drew them.</summary>
    static void Pencilled(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.99f, 0.99f, 0.98f));
        for (int i = 0; i < paper.Length; i++) if (paper[i] == null) paper[i] = Resources.Load<Texture2D>("DrawTheLine/Menu" + i);
        foreach (var p in paper) if (p == null) return;
        const float round = 2.4f, turn = Mathf.PI * 2f / round;
        c.Image(paper[0], new Shift(0f, 0f, 1.02f));
        c.Image(paper[1], new Shift(4f * Sin(t * turn), -5f * Mathf.Abs(Sin(t * turn * 2f)), 1.45f, -46f, 28f));
        float up = Sin(t * turn + 0.6f);
        c.Image(paper[2], new Shift(-5f + 3f * Sin(t * turn * 3f), -22f + 22f * up, 1f, 28f, 8f));
    }

    /// <summary>Pop 'Em: a balloon looks from one barrel to the other, then it goes off, and what's left of it goes up. Art/PopEm/press.py drew them.</summary>
    static void Poppers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.55f, 0.52f, 0.46f));
        for (int i = 0; i < fair.Length; i++) if (fair[i] == null) fair[i] = Resources.Load<Texture2D>("PopEm/Menu" + i);
        foreach (var f in fair) if (f == null) return;
        const float round = 3f, turn = Mathf.PI * 2f / round, bang = 1.55f;
        float now = Mathf.Repeat(t, round), since = now - bang, kick = since > 0f ? Mathf.Exp(-since * 9f) : 0f;
        // An old film: twelve pictures a second
        float beat = Mathf.Floor(now * 12f) / 12f;
        c.Image(fair[0], new Shift(3f * Sin(t * turn), 1.5f * Mathf.Abs(Sin(beat * turn * 4f)), 1.04f));
        c.Image(fair[1], new Shift(0f, 1.6f * Sin(beat * turn * 2f) - 5f * kick, 1.02f + 0.03f * kick, 0f, 120f));
        // It shakes more and more
        float fear = Mathf.Clamp01(now / bang);
        if (since < 0f && now > 0.12f) c.Image(fair[2], new Shift(2.6f * fear * Sin(beat * 71f), 1.4f * fear * Sin(beat * 53f), (0.98f + 0.06f * fear) * Mathf.Min(1f, now * 3f), 0f, 60f));
        if (since > 0f) c.Image(fair[4], new Shift(7f * Sin(since * 7f), -120f * since, 0.8f + 0.1f * Sin(since * 14f), 0f, 30f));
        if (since > 0f && since < 0.5f) c.Image(fair[3], new Shift(0f, 0f, Mathf.Min(1f, 0.55f + since * 7f), 0f, 30f));
    }

    static readonly Texture2D[] tin = new Texture2D[2];

    /// <summary>Kick the Can: it comes flying at the lens, again and again, twelve pictures a second. Art/KickTheCan/press.py filmed it.</summary>
    static void Kicked(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.62f, 0.58f, 0.54f));
        for (int i = 0; i < tin.Length; i++) if (tin[i] == null) tin[i] = Resources.Load<Texture2D>("KickTheCan/Menu" + i);
        foreach (var f in tin) if (f == null) return;
        const float round = 2.5f, turn = Mathf.PI * 2f / round;
        t = Mathf.Floor(t * 12f + 0.01f) / 12f; // it's moved by hand
        float now = Mathf.Repeat(t, round), jolt = Mathf.Exp(-now * 6f), up = Sin(now / round * Mathf.PI);
        c.Image(tin[0], new Shift(3f * Sin(t * turn) + 4f * jolt * Sin(now * 60f), 2f * Sin(t * turn * 2f + 1f) + 3f * jolt * Sin(now * 47f), 1.07f));
        c.Image(tin[1], new Shift(5f * Sin(t * turn + 1f), 16f - 26f * up, 0.86f + 0.30f * up, 25f, -20f));
    }

    static readonly Texture2D[] sky = new Texture2D[3];

    static void Dogfight(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.38f, 0.58f, 0.86f));
        for (int i = 0; i < sky.Length; i++) if (sky[i] == null) sky[i] = Resources.Load<Texture2D>("AceHigh/Menu" + i);
        if (sky[0] == null || sky[1] == null || sky[2] == null) return;
        var them = new Shift(9f + 7f * Sin(t * 0.7f), 11f + 4f * Sin(t * 1.1f + 1f), 1.12f, -65f, -82f);
        var me = new Shift(-9f - 3f * Sin(t * 0.7f - 0.5f), -17f + 2f * Sin(t * 1.3f), 1f);
        c.Image(sky[0], new Shift(-2.5f * Sin(t * 0.35f), 1.5f * Sin(t * 0.5f), 1.04f));

        // A burst from the red guns every now and then; menu.py found where they are
        var aim = them.Of(-70f, -80f);
        float since = Mathf.Repeat(t, 2.4f);
        for (int i = 0; i < 9; i++)
        {
            float f = (since - i * 0.09f) / 0.42f;
            if (f <= 0f || f >= 1.35f) continue;
            var gun = i % 2 == 0 ? me.Of(28f, 85f) : me.Of(81f, 51f);
            if (f >= 1f) { c.Spark(aim + new Vector2(5f * Sin(i * 2.4f), 4f * Sin(i * 4.1f)), 11f * (1.35f - f) / 0.35f, new Color(1f, 0.85f, 0.45f)); continue; }
            for (int k = 0; k < 7; k++) // a streak, smaller and slower the further away it is
            {
                float back = 1f - (f - 0.03f * k), far = 1f - back * back;
                if (back >= 1f) break;
                var at = Vector2.Lerp(gun, aim, far);
                float size = Mathf.Lerp(10f, 3.6f, far), bright = 1f - 0.12f * k;
                c.Glow(at, size, new Color(1f, 0.5f, 0.12f, bright));
                c.Glow(at, size * 0.55f, new Color(1f, 0.95f, 0.7f, bright));
            }
        }
        c.Image(sky[1], them);
        c.Image(sky[2], me);
    }

    static readonly Texture2D[] dump = new Texture2D[3];

    /// <summary>One has a banana for the furnace, the other a telly for the one with the banana.</summary>
    static void Divers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.5f, 0.47f, 0.42f));
        for (int i = 0; i < dump.Length; i++) if (dump[i] == null) dump[i] = Resources.Load<Texture2D>("DumpsterDive/Menu" + i);
        if (dump[0] == null || dump[1] == null || dump[2] == null) return;
        var far = new Shift(-1.5f * Sin(t * 0.4f), 0f, 1.03f);
        c.Image(dump[0], far);
        // The furnace is lit; menu.py found where its mouth is.
        float lick = 0.75f + 0.25f * Sin(t * 13f) * Sin(t * 5.3f);
        c.Glow(far.Of(-34f, 39f), 62f, new Color(1f, 0.42f, 0.08f, 0.5f * lick));
        c.Glow(far.Of(-34f + 4f * Sin(t * 7f), 41f), 30f, new Color(1f, 0.75f, 0.25f, 0.75f * lick));
        for (int i = 0; i < 9; i++)
        {
            float age = Mathf.Repeat(t * 0.7f + i * 0.618f, 1f);
            c.Glow(far.Of(-34f + 34f * Sin(i * 2.4f) * (0.4f + age), 35f - 62f * age * (0.7f + 0.3f * Sin(i * 5.1f))), 2.6f * (1f - age), new Color(1f, 0.7f, 0.3f, 1f - age));
        }
        // The telly is swung, and the banana waved about.
        c.Image(dump[1], new Shift(1.5f * Sin(t * 0.4f) + 1.8f * Sin(t * 2.1f), 2.4f * Mathf.Abs(Sin(t * 2.1f)) - 1.2f, 1.02f));
        var near = new Shift(3f * Sin(t * 0.4f) + 1.5f * Sin(t * 3.1f + 1f), 3.6f * Mathf.Abs(Sin(t * 3.1f)) - 2f, 1.03f);
        c.Image(dump[2], near);
    }

    static readonly Texture2D[] gap = new Texture2D[3];

    /// <summary>One hurries over a plank under a surfboard; the other's ladder has begun to give. The outhouse waits.</summary>
    static void Tourists(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.62f, 0.33f, 0.2f));
        for (int i = 0; i < gap.Length; i++) if (gap[i] == null) gap[i] = Resources.Load<Texture2D>("Stopgap/Menu" + i);
        if (gap[0] == null || gap[1] == null || gap[2] == null) return;
        var far = new Shift(-1.2f * Sin(t * 0.5f), 0f, 1.03f);
        c.Image(gap[0], far);
        // It all but calls out to them.
        c.Glow(far.Of(117f, -53f), 74f, new Color(1f, 0.93f, 0.62f, 0.20f + 0.10f * Sin(t * 3f)));
        // The ladder sags with a jolt, twice, and springs back.
        float jolt = Mathf.Abs(Sin(t * 2.6f));
        c.Image(gap[1], new Shift(0.8f * Sin(t * 0.5f) + 0.9f * Sin(t * 15f) * (1f - jolt), 2.2f * (1f - jolt), 1.03f));
        c.Image(gap[2], new Shift(2.4f * Sin(t * 0.5f) + 1.2f * Sin(t * 4.2f), 1.7f * Mathf.Abs(Sin(t * 4.2f)), 1.05f));
    }

    static readonly Texture2D[] fall = new Texture2D[4];

    static void Falling(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.24f, 0.26f, 0.3f));
        for (int i = 0; i < fall.Length; i++) if (fall[i] == null) fall[i] = Resources.Load<Texture2D>("Blockfall/Menu" + i);
        foreach (var p in fall) if (p == null) return;
        // Down a bit with a jolt, that everybody feels, and slowly up again.
        float beat = Mathf.Repeat(t, 1.6f), down = beat < 0.16f ? beat / 0.16f : 1f - (beat - 0.16f) / 1.44f, jolt = 2.4f * Mathf.Exp(-6f * Mathf.Repeat(beat - 0.16f, 1.6f)) * Sin(t * 60f);
        down = down * down * (3f - 2f * down);
        var far = new Shift(-1.5f * Sin(t * 0.4f), jolt * 0.5f, 1.03f);
        c.Image(fall[0], far);
        // The lamps in the walls: menu.py found where they are.
        float lamp = 0.5f + 0.12f * Sin(t * 3f);
        c.Glow(far.Of(-53f, -117f), 34f, new Color(0.35f, 0.85f, 1f, lamp));
        c.Glow(far.Of(65f, -122f), 34f, new Color(0.35f, 0.85f, 1f, lamp));
        c.Image(fall[1], new Shift(1.5f * Sin(t * 0.4f) + 1.2f * Sin(t * 2.3f), jolt * 0.7f - 1.6f * Mathf.Abs(Sin(t * 2.3f)), 1.03f));
        var piece = new Shift(1f * Sin(t * 0.4f), -9f + 11f * down, 1.04f, 0f, -80f);
        c.Image(fall[2], piece);
        // Grit trickles off it.
        for (int i = 0; i < 12; i++)
        {
            float age = Mathf.Repeat(t * 0.8f + i * 0.618f, 1f);
            var at = piece.Of(-20f + 118f * Sin(i * 2.4f), -44f + 6f * Sin(i * 5.1f));
            c.Glow(new Vector2(at.x, at.y + 150f * age * age), 2.2f, new Color(0.85f, 0.78f, 0.7f, 0.8f * (1f - age)));
        }
        c.Image(fall[3], new Shift(3f * Sin(t * 0.4f) + 1.5f * Sin(t * 2.1f + 1f), 4f * Sin(t * 2.1f) + jolt, 1.03f));
    }

    static readonly Texture2D[] volcano = new Texture2D[3];
    /// <summary>The Monologue: the villain goes on and on, and the hero has had enough of it. From menu.py.</summary>
    static void Showdown(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.2f, 0.1f, 0.16f));
        for (int i = 0; i < volcano.Length; i++) if (volcano[i] == null) volcano[i] = Resources.Load<Texture2D>("TheMonologue/Menu" + i);
        if (volcano[0] == null || volcano[1] == null || volcano[2] == null) return;
        // He nods along with every word, and takes a breath now and then
        float words = Mathf.Clamp01(Sin(t * 0.9f) * 3f + 1.6f);
        var villain = new Shift(2f * Sin(t * 0.5f), 2f + words * 1.6f * Mathf.Abs(Sin(t * 5.5f)), 1.05f, 80f, 60f);
        var hero = new Shift(-3f * Sin(t * 0.5f), 3f + 1.5f * Sin(t * 1.4f), 1.2f, -100f, 165f);
        c.Image(volcano[0], new Shift(1.5f * Sin(t * 0.35f), 0f, 1.04f));
        float charge = Mathf.Repeat(t, 4.8f) / 4.8f;
        c.Glow(-62f, -40f, 60f + 90f * charge, new Color(1f, 0.12f, 0.22f, 0.45f * charge)); // the laser warms up
        c.Image(volcano[1], villain);
        foreach (var eye in new[] { new Vector2(132.5f, 134.7f), new Vector2(143.7f, 132.8f) }) c.Glow(villain.Of(eye.x, eye.y), 5f + 3f * charge, new Color(1f, 0.25f, 0.25f, 0.8f));
        c.Image(volcano[2], hero);
        // A glint on the shades
        float glint = Mathf.Repeat(t - 1f, 3.6f);
        if (glint < 0.5f) c.Spark(hero.Of(-73f, 38f), 20f * Sin(glint * 2f * Mathf.PI), Color.white);
    }

    static readonly Texture2D[] train = new Texture2D[4];

    /// <summary>Last Train, printed like the game itself: red shoots along the roofs, and blue is on the way to the other side. press.py found where the gun is.</summary>
    static void Robbers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.94f, 0.72f, 0.42f));
        for (int i = 0; i < train.Length; i++) if (train[i] == null) train[i] = Resources.Load<Texture2D>(i < 3 ? "LastTrain/Menu" + i : "LastTrain/Spark");
        if (train[0] == null || train[1] == null || train[2] == null || train[3] == null) return;
        float since = Mathf.Repeat(t, 3.2f) - 0.6f, kick = Fade(since, 6f), rattle = 0.5f * Sin(t * 23f) + 0.4f * Sin(t * 31f + 1f), sway = 1.2f * Sin(t * 0.6f);
        float hop = Mathf.Clamp01((since + 0.25f) / 0.7f), jump = 4f * hop * (1f - hop);
        var me = new Shift(-1.5f * Sin(t * 0.6f) - 2.5f * kick, rattle * 0.6f + 1f * kick, 1.03f + 0.004f * kick);
        c.Image(train[0], new Shift(sway, rattle * 0.35f, 1.03f));
        for (int k = 0; k < 9; k++) // the wind
        {
            float go = Mathf.Repeat(t * (0.8f + 0.5f * Odd(k, 1f)) + Odd(k, 2f), 1f), low = 30f + 115f * Odd(k, 3f);
            c.Box(200f - 400f * go, low, 12f + 22f * Odd(k, 4f), 0.9f, new Color(1f, 0.94f, 0.77f, 0.9f));
        }
        c.Image(train[1], new Shift(sway + 3f * Sin(since * 2f) * jump, rattle * 0.35f - 7f * jump, 1.03f));
        c.Image(train[2], me);
        if (since < 0f || since > 1.1f) return;
        var muzzle = me.Of(-52.7f, -20f);
        Color ink = new Color(0.122f, 0.106f, 0.227f), smoke = new Color(1f, 0.95f, 0.83f);
        for (int pass = 0; pass < 2; pass++) // all of it with one line round it
            for (int k = 0; k < 5; k++)
            {
                float out_ = (1f - Mathf.Exp(-since * (3f + k * 0.5f))) * (6f + 6f * k), size = (4f + 1.3f * k) * Mathf.Sqrt(Mathf.Clamp01(1.1f - since)) * Mathf.Min(1f, 0.4f + since * 5f);
                if (size > 0.6f) c.Dot(muzzle.x + 4f + out_ - since * 12f, muzzle.y - 1f - since * (6f + 3f * k) + 2.5f * Sin(k * 2.4f), size + (pass == 0 ? 1.1f : 0f), pass == 0 ? ink : smoke);
            }
        if (since < 0.16f) c.Image(train[3], new Shift(muzzle.x + 5f, muzzle.y, 0.2f - 0.5f * since));
    }

    static readonly Texture2D[] hush = new Texture2D[3];

    /// <summary>Two people in the crowd, side by side. Now and then a coat coughs.</summary>
    static void Strollers(Canvas c, float t)
    {
        c.Box(0f, 0f, 900f, 900f, new Color(0.11f, 0.12f, 0.10f));
        for (int i = 0; i < hush.Length; i++) if (hush[i] == null) hush[i] = Resources.Load<Texture2D>("Hush/Menu" + i);
        if (hush[0] == null || hush[1] == null || hush[2] == null) return;
        // They walk towards whoever is looking.
        float near = 1.03f + 0.02f * Sin(t * 0.5f);
        c.Image(hush[0], new Shift(0f, 0f, near));
        var blue = new Shift(1.2f * Sin(t * 1.5f + 0.6f), 1.6f * Mathf.Abs(Sin(t * 3f + 0.8f)), near + 0.01f);
        var red = new Shift(-1.2f * Sin(t * 1.5f), 1.8f * Mathf.Abs(Sin(t * 3f)), near + 0.015f);
        c.Image(hush[1], blue); Cough(c, blue, new Vector2(-13f, 27f), -1f, Mathf.Repeat(t, 3.2f) - 2.1f);
        c.Image(hush[2], red); Cough(c, red, new Vector2(-49f, 12f), 1f, Mathf.Repeat(t, 3.2f) - 0.5f);
    }

    /// <summary>A silenced shot: a wink of light and a breath of smoke. menu.py found where the muzzles are.</summary>
    static void Cough(Canvas c, Shift who, Vector2 at, float way, float age)
    {
        if (age < 0f || age > 1f) return;
        if (age < 0.09f) c.Glow(who.Of(at.x, at.y), 15f * (1f - age / 0.09f), new Color(1f, 0.82f, 0.5f, 0.9f));
        for (int i = 0; i < 4; i++) c.Glow(who.Of(at.x + way * (3f + (9f + 5f * i) * age), at.y - (4f + 3f * i) * age), 4f + 10f * age, new Color(0.8f, 0.8f, 0.82f, 0.16f * (1f - age)));
    }

    /// <summary>For games without a picture of their own.</summary>
    static void Duel(Canvas c, float t)
    {
        UI.Fill(c.Area, Make.Shade(Blue, 0.3f));
        UI.Slant(c.Area, Make.Shade(Red, 0.35f));
        float gap = 34 + 22 * Mathf.Abs(Sin(t * 3f));
        c.Dot(-gap, 0, 30, Red);
        c.Dot(gap, 0, 30, Blue);
    }
}
