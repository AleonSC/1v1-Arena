using Buzz.Sim;
using UnityEngine;

namespace Buzz
{
    /// <summary>Something that can be heard all the time, or again and again by the race's clock.</summary>
    public struct Hum
    {
        public BuzzNoise Noise;
        /// <summary>Where it comes from, by the race's clock.</summary>
        public System.Func<float, Vector3> At;
        /// <summary>How loud right beside it, and how far away it is half as loud.</summary>
        public float Loud, Half;
        /// <summary>Seconds from one to the next, and when the first is; 0: it never stops.</summary>
        public float Every, From;
        /// <summary>It can be heard while the rules are read, too.</summary>
        public bool Always;
    }

    /// <summary>How a map looks and sounds, apart from what Art/BuzzOff made of it.</summary>
    public sealed class BuzzSetting
    {
        /// <summary>How much haze there is, how bright the drones' lamps seem, and how far one can see.</summary>
        public float Haze = 1f, Lamps = 1f, Far = 130f;
        /// <summary>By day the lights along the way are balls of colour: light on light can't be seen.</summary>
        public bool Day;
        public Color Guide = new Color(0.72f, 1f, 0.86f);
        /// <summary>The models of what lies in wait: the end of it, and what that hangs on, one long.</summary>
        public string Paw = "Paw", Arm = "Arm";
        /// <summary>What the players read when it reaches for them, when it gets them, and when something drips on them.</summary>
        public string Reached = "CAT!", Swatted = "BAD KITTY!", Wet = "COFFEE!";
        public Color WetColor = new Color(0.17f, 0.08f, 0.03f);
        public BuzzNoise Call = BuzzNoise.Meow, Hit = BuzzNoise.Swat;
        public BuzzNoise Tune = BuzzNoise.Bells;
        public Hum[] Hums = new Hum[0];

        static System.Func<float, Vector3> Still(Vector3 at) => _ => at;
        static System.Func<float, Vector3> Still(float x, float y, float z) => Still(new Vector3(x, y, z));

        public static BuzzSetting Of(Map map)
        {
            switch (map.Folder)
            {
                case "Garden":
                    return new BuzzSetting
                    {
                        Haze = 0f, Lamps = 0.35f, Far = 260f, Day = true, Guide = new Color(1f, 0.62f, 0.12f), Paw = "Tongue", Arm = "TongueArm",
                        Reached = "FROG!", Swatted = "TASTES LIKE FLY!", Wet = "SOAKED!", WetColor = new Color(0.62f, 0.82f, 0.95f),
                        Call = BuzzNoise.Croak, Hit = BuzzNoise.Slurp, Tune = BuzzNoise.Whistle,
                        Hums = new[]
                        {
                            new Hum { Noise = BuzzNoise.Birds, At = Still(60f, 30f, 20f), Loud = 0.5f, Half = 30f, Always = true },
                            new Hum { Noise = BuzzNoise.Mower, At = t => map.Movers[0].At(t), Loud = 0.7f, Half = 6f },
                            new Hum { Noise = BuzzNoise.Spray, At = Still(30.6f, 1.5f, 38.8f), Loud = 0.5f, Half = 5f },
                            new Hum { Noise = BuzzNoise.Bee, At = Still(94f, 2.9f, 18.2f), Loud = 0.55f, Half = 3.2f },
                            new Hum { Noise = BuzzNoise.Bee, At = Still(81f, 3f, 17.9f), Loud = 0.55f, Half = 3.2f },
                            new Hum { Noise = BuzzNoise.Sizzle, At = Still(15.2f, 8.2f, 45.4f), Loud = 0.6f, Half = 5f },
                            new Hum { Noise = BuzzNoise.Water, At = Still(16f, 0f, 9f), Loud = 0.6f, Half = 7f },
                            // The rope complains at both ends of its swing
                            new Hum { Noise = BuzzNoise.Creak, At = Still(47f, 23f, 33.5f), Loud = 0.7f, Half = 9f, Every = Mathf.PI / 1.1f, From = Mathf.PI / 2.2f },
                            new Hum { Noise = BuzzNoise.Croak, At = Still(20.4f, 1f, 15f), Loud = 0.35f, Half = 5f, Every = 7.3f, From = 3f },
                        },
                    };
                case "Arcade":
                    return new BuzzSetting
                    {
                        Haze = 0.7f, Lamps = 1f, Far = 150f, Guide = new Color(0.45f, 0.95f, 1f), Paw = "Grab", Arm = "ClawArm",
                        Reached = "THE CLAW!", Swatted = "WINNER!", Wet = "SODA!",
                        Call = BuzzNoise.Claw, Hit = BuzzNoise.Clamp, Tune = BuzzNoise.Chip,
                        Hums = new[]
                        {
                            new Hum { Noise = BuzzNoise.Cabinets, At = Still(48f, 7f, 58f), Loud = 0.45f, Half = 16f, Always = true },
                            new Hum { Noise = BuzzNoise.Neon, At = Still(50f, 20f, 3f), Loud = 0.3f, Half = 12f },
                            new Hum { Noise = BuzzNoise.Fan, At = Still(map.Mover("Blades").At(0f)), Loud = 0.6f, Half = 3.4f },
                            new Hum { Noise = BuzzNoise.Air, At = Still(52f, 8f, 24.4f), Loud = 0.45f, Half = 6f },
                            new Hum { Noise = BuzzNoise.Roll, At = map.Mover("SkeeBall").At, Loud = 0.6f, Half = 4f },
                            new Hum { Noise = BuzzNoise.Whack, At = Still(map.Mover("Mole").At(0f)), Loud = 0.5f, Half = 5f, Every = 2.6f, From = 1.3f },
                            // Whenever the steel ball turns round, left or right
                            new Hum { Noise = BuzzNoise.Bumper, At = map.Mover("Steel").At, Loud = 0.7f, Half = 6f, Every = 1f / 0.9f, From = 0.8f / 0.9f },
                            new Hum { Noise = BuzzNoise.Coins, At = Still(24f, 4f, 56f), Loud = 0.45f, Half = 8f, Every = 9.3f, From = 5f },
                        },
                    };
                case "Garage":
                    return new BuzzSetting
                    {
                        Haze = 0.08f, Lamps = 0.6f, Far = 340f, Day = true, Guide = new Color(1f, 0.80f, 0.20f), Paw = "Glove", Arm = "GloveArm",
                        Reached = "BOING!", Swatted = "KNOCKOUT!", Wet = "OILED!", WetColor = new Color(0.05f, 0.04f, 0.03f),
                        Call = BuzzNoise.Boing, Hit = BuzzNoise.Hammer, Tune = BuzzNoise.Twang,
                        Hums = new[]
                        {
                            new Hum { Noise = BuzzNoise.Saw, At = map.Mover("Saw").At, Loud = 0.55f, Half = 5f },
                            new Hum { Noise = BuzzNoise.Whir, At = map.Mover("Drill").At, Loud = 0.5f, Half = 4f },
                            new Hum { Noise = BuzzNoise.Grind, At = Still(73.4f, 11f, 59.4f), Loud = 0.4f, Half = 3.4f },
                            new Hum { Noise = BuzzNoise.Engine, At = Still(67f, 6f, 31f), Loud = 0.6f, Half = 6f, Always = true },
                            new Hum { Noise = BuzzNoise.Fan, At = Still(map.Mover("CarFan").At(0f)), Loud = 0.5f, Half = 3.4f },
                            new Hum { Noise = BuzzNoise.Door, At = _ => new Vector3(-0.9f, 18f, 23f), Loud = 0.5f, Half = 8f },
                            new Hum { Noise = BuzzNoise.Creak, At = Still(72f, 28f, 6.4f), Loud = 0.6f, Half = 7f, Every = Mathf.PI / 1.25f, From = Mathf.PI / 2.5f },
                            new Hum { Noise = BuzzNoise.Ratchet, At = Still(28f, 1f, 57f), Loud = 0.45f, Half = 7f, Every = 6.7f, From = 2f },
                            new Hum { Noise = BuzzNoise.Birds, At = Still(-20f, 14f, 24f), Loud = 0.5f, Half = 14f, Always = true },
                        },
                    };
                default:
                    return new BuzzSetting
                    {
                        Hums = new[]
                        {
                            new Hum { Noise = BuzzNoise.Train, At = t => Things.Car(0, t, out _), Loud = 0.55f, Half = 3.2f },
                            new Hum { Noise = BuzzNoise.Fire, At = Still(-1f, 3f, 20f), Loud = 0.5f, Half = 9f, Always = true },
                            new Hum { Noise = BuzzNoise.Fan, At = Still(Things.Fan), Loud = 0.6f, Half = 3.4f },
                            new Hum { Noise = BuzzNoise.Purr, At = Still(Things.Shoulder), Loud = 0.7f, Half = 4.2f },
                            // The pendulum's ends are when it ticks
                            new Hum { Noise = BuzzNoise.Tick, At = Still(Things.PendulumFrom + Vector3.down * 4f), Loud = 0.8f, Half = 5.5f, Every = Things.PendulumEvery, From = Things.PendulumEvery * 0.75f },
                            new Hum { Noise = BuzzNoise.Tock, At = Still(Things.PendulumFrom + Vector3.down * 4f), Loud = 0.8f, Half = 5.5f, Every = Things.PendulumEvery, From = Things.PendulumEvery * 0.25f },
                            new Hum { Noise = BuzzNoise.Pop, At = Still(Things.Toaster), Loud = 0.7f, Half = 4.5f, Every = Things.ToastEvery },
                            new Hum { Noise = BuzzNoise.Toot, At = t => Things.Car(0, t, out _), Loud = 0.3f, Half = 3.2f, Every = 11f, From = 9f },
                        },
                    };
            }
        }
    }
}
