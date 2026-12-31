using UnityEngine;

namespace Standing.Sim
{
    /// <summary>Every number of Last Two Standing. Metres, seconds, degrees.</summary>
    public static class Rules
    {
        public const float Frame = 1f / 60f;

        // ---- a round
        public const float Hp = 100f;
        /// <summary>The intro before the first round. Each of them can skip it, and has more time for their kit then.</summary>
        public const float Film = 18f;
        /// <summary>To choose a kit: in the first round, and in the ones after it.</summary>
        public const float KitFirst = 45f, KitNext = 20f;
        /// <summary>The 3-2-1, once both have their kit. Both can look, but not move yet.</summary>
        public const float Count = 2.4f;
        /// <summary>From here on both see where the other one is. At the end, whoever has more health wins.</summary>
        public const float Flare = 80f, Seconds = 150f;
        public const float OverFor = 3.4f;

        // ---- on foot
        public const float Sprint = 8.8f, Run = 5.6f, Aiming = 3.4f, Shielded = 4.6f, Crouched = 0.5f, Loading = 0.92f;
        /// <summary>How fast somebody still is with hardly any health left. In between it goes evenly: every hit costs some speed.</summary>
        public const float Slowest = 0.62f;
        public const float Climb = 0.8f, Step = 0.46f, Gravity = 19f, Wide = 0.34f;
        public const float Tall = 1.8f, Low = 1.2f;

        // ---- gadgets
        public const float Lob = 17f, LobGravity = 15f, Smoke = 9f, SmokeWide = 3.6f, FragFor = 2f, FlashFor = 1.25f, SmokeFor = 1f;
        public const float FragReach = 6.6f, HookReach = 27f, ShieldHp = 130f, DecoyFor = 9f;
        /// <summary>The medkit: how long it has to be held, what it gives back, and how fast one walks with it. A hit stops it, and it starts over.</summary>
        public const float HealFor = 3f, Heal = 50f, Healing = 2.3f;

        public static readonly Gun[] Guns =
        {
            new Gun { Name = "Assault rifle", Say = "Good at any range", Mag = 24, Spare = 24, Damage = 16f, Rate = 0.095f, Auto = true, Spread = 0.022f, Aim = 0.0035f, Kick = 0.0095f, Reload = 1.6f, Near = 24f, Far = 48f, Left = 0.6f, Speed = 1f, Loud = 1f, Pin = 0.13f },
            new Gun { Name = "SMG", Say = "Close up, and you run faster", Mag = 30, Spare = 30, Damage = 11.5f, Rate = 0.063f, Auto = true, Spread = 0.03f, Aim = 0.013f, Kick = 0.0065f, Reload = 1.3f, Near = 11f, Far = 26f, Left = 0.4f, Speed = 1.08f, Loud = 0.8f, Pin = 0.085f },
            new Gun { Name = "Sniper rifle", Say = "One head shot is enough", Mag = 4, Spare = 4, Damage = 80f, Rate = 1.15f, Spread = 0.055f, Aim = 0f, Kick = 0.05f, Reload = 2.2f, Speed = 0.95f, Loud = 1.3f, Head = 2f, Scope = true, Pin = 0.6f },
            new Gun { Name = "Pistol", Say = "Quick and accurate", Mag = 10, Spare = 10, Damage = 24f, Rate = 0.15f, Spread = 0.014f, Aim = 0.004f, Kick = 0.016f, Reload = 1.1f, Near = 15f, Far = 32f, Left = 0.55f, Speed = 1.06f, Loud = 0.8f, Pin = 0.17f },
            new Gun { Name = "Shotgun", Say = "Two shells, very close", Mag = 2, Spare = 6, Damage = 12f, Pellets = 8, Rate = 0.32f, Spread = 0.062f, Aim = 0.048f, Kick = 0.045f, Reload = 1.35f, Near = 5f, Far = 13f, Left = 0.15f, Speed = 1.03f, Loud = 1.2f, Pin = 0.07f },
            new Gun { Name = "Crossbow", Say = "Silent. Pick your bolts back up", Mag = 1, Spare = 4, Damage = 72f, Rate = 0.3f, Spread = 0.008f, Aim = 0f, Kick = 0.012f, Reload = 0.95f, Bolt = 62f, Speed = 1.04f, Loud = 0f, Pin = 0.22f },
            new Gun { Name = "Fists", Rate = 0.36f, Speed = 1.12f },
        };

        public static readonly Gadget[] Gadgets =
        {
            new Gadget { Name = "Flashbang", Say = "Blinds anyone looking at it", Uses = 2, Lob = true },
            new Gadget { Name = "Smoke", Say = "Nine seconds of cover", Uses = 2, Lob = true },
            new Gadget { Name = "Frag grenade", Say = "Goes off after two seconds", Uses = 2, Lob = true },
            new Gadget { Name = "Grappling hook", Say = "Pulls you to a wall or roof", Uses = 3 },
            new Gadget { Name = "Decoy clone", Say = "Runs, shoots blanks, shows who hits it", Uses = 2 },
            new Gadget { Name = "Arm shield", Say = "Stops bullets in front. Sidearm only", Uses = 1 },
            new Gadget { Name = "Medkit", Say = "Hold 3 s for 50 health. A hit stops it", Uses = 2 },
        };
    }

    public enum GunId { Rifle, Smg, Sniper, Pistol, Shotgun, Crossbow, Fists }
    public enum GadgetId { Flash, Smoke, Frag, Hook, Decoy, Shield, Medkit }

    public sealed class Gun
    {
        public string Name, Say = "";
        public int Mag, Spare, Pellets = 1;
        public float Damage, Rate, Reload, Speed;
        public bool Auto, Scope;
        /// <summary>How far off a shot goes, from the hip and aimed. In radians, like Kick.</summary>
        public float Spread, Aim, Kick;
        /// <summary>Full damage up to Near. From Far on only this much is Left.</summary>
        public float Near = 99f, Far = 100f, Left = 1f;
        /// <summary>How much more a head shot does.</summary>
        public float Head = 1.7f;
        /// <summary>It shoots something that flies this fast, instead of hitting at once.</summary>
        public float Bolt;
        public float Loud;
        /// <summary>How much each shot that goes past closely keeps heads down.</summary>
        public float Pin;
    }

    public sealed class Gadget
    {
        public string Name, Say;
        public int Uses;
        /// <summary>Hold it to see where it goes, let go to throw.</summary>
        public bool Lob;
    }

    /// <summary>What somebody takes with them.</summary>
    public struct Kit
    {
        /// <summary>0 to 2 each: a rifle, SMG or sniper; a pistol, shotgun or crossbow.</summary>
        public int Main, Side;
        /// <summary>Two different ones: see GadgetId.</summary>
        public int A, B;

        public static readonly Kit First = new Kit { Main = 0, Side = 0, A = (int)GadgetId.Frag, B = (int)GadgetId.Medkit };

        /// <summary>The same, if it can be: two guns and two different gadgets that there are.</summary>
        public Kit Fair()
        {
            int n = Rules.Gadgets.Length;
            var k = new Kit { Main = Mathf.Clamp(Main, 0, 2), Side = Mathf.Clamp(Side, 0, 2), A = Mathf.Clamp(A, 0, n - 1), B = Mathf.Clamp(B, 0, n - 1) };
            if (k.A == k.B) k.B = (k.A + 1) % n;
            return k;
        }

        /// <summary>With this gadget as well. The one that was chosen first goes.</summary>
        public Kit With(int gadget) => gadget == A || gadget == B ? this : new Kit { Main = Main, Side = Side, A = B, B = gadget };

        /// <summary>All of it in one number, to save it.</summary>
        public int Number { get => Main | Side << 2 | A << 4 | B << 7; }
        public static Kit Of(int n) => n <= 0 ? First : new Kit { Main = n & 3, Side = n >> 2 & 3, A = n >> 4 & 7, B = n >> 7 & 7 }.Fair();
    }
}
