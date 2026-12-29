using UnityEngine;

namespace Moon.Sim
{
    public enum Weapon { Katana, Bo, Sai }
    public enum Ability { Blink, Smoke, Shadow }
    public enum Tool { Kunai, Caltrops, Firecrackers, Hook, Blowpipe, Double }

    /// <summary>What a ninja takes along. Packs into one number, for the network.</summary>
    public struct Kit
    {
        public const int Weapons = 3, Abilities = 3, Tools = 6;

        public Weapon Weapon;
        public Ability Ability;
        public Tool First, Second;

        public Tool this[int slot] => slot == 0 ? First : Second;

        public int Pack() => (int)Weapon | (int)Ability << 2 | (int)First << 4 | (int)Second << 7;

        /// <summary>Always gives something that can be played, whatever came in.</summary>
        public static Kit From(int n)
        {
            var k = new Kit
            {
                Weapon = (Weapon)Mathf.Clamp(n & 3, 0, Weapons - 1), Ability = (Ability)Mathf.Clamp(n >> 2 & 3, 0, Abilities - 1),
                First = (Tool)Mathf.Clamp(n >> 4 & 7, 0, Tools - 1), Second = (Tool)Mathf.Clamp(n >> 7 & 7, 0, Tools - 1),
            };
            if (k.First == k.Second) k.Second = (Tool)(((int)k.First + 1) % Tools);
            return k;
        }
    }

    /// <summary>One attack: how long it takes, how far it gets and what it does.</summary>
    public struct Blow
    {
        /// <summary>Seconds until it can hit, for how long it does, and until its owner is free again.</summary>
        public float Wind, Live, Rest;
        /// <summary>Reach in metres; Arc: degrees to either side.</summary>
        public float Reach, Arc;
        public float Damage, Stun, Push, Guard;
        /// <summary>How far it carries its owner forward.</summary>
        public float Lunge;
        /// <summary>How often it hits while it's live. More than one: the bo going round.</summary>
        public int Hits;

        public float Whole => Wind + Live + Rest;
    }

    /// <summary>Every number to tune. Metres, seconds, and 100 health.</summary>
    public static class Rules
    {
        public const float Seconds = 180f, PickTime = 45f, PickAgain = 25f, Reveal = 45f;
        public const float Health = 100f;

        // ---- getting about
        public const float Radius = 0.3f, Tall = 1.7f, Low = 1.05f;
        public const float Run = 6.2f, Dash = 10.6f, Sneak = 2.7f, Guarding = 2.6f, Wade = 0.6f;
        /// <summary>How much of all that is left until one of them has noticed the other; sneaking is slow enough as it is.</summary>
        public const float Creep = 0.45f, CreepSneak = 0.7f;
        /// <summary>Let go of sneak sooner than this and it was a tap: they stay down.</summary>
        public const float SneakTap = 0.25f;
        /// <summary>JumpAgain: the second jump, in the air.</summary>
        public const float Accel = 48f, Brake = 38f, AirAccel = 17f, Gravity = 21f, Jump = 7.7f, JumpAgain = 7f, Fall = 24f;
        /// <summary>Seconds of dashing in one breath, and until it's all back.</summary>
        public const float Breath = 3f, BreathBack = 3.6f, BreathWait = 0.45f, DashCost = 0.07f;
        /// <summary>What is just stepped onto, vaulted over or up to, and reached from a standing jump.</summary>
        public const float Step = 0.52f, Vault = 1.35f, Reach = 2.15f;
        /// <summary>Up a wall: quick for the first few metres, then hand over hand for as long as the arms last.</summary>
        public const float RunUp = 5.4f, RunUpFor = 0.55f, Climb = 2.1f, ClimbFor = 3.2f;
        public const float WallRunFor = 1.15f, WallRunMin = 4.5f, KickOut = 5.6f, KickUp = 6.6f;
        public const float Line = 5.2f, SlideFor = 0.75f, RollFor = 0.45f, RollFrom = 9.5f, HardFrom = 14.5f;
        public const float HookReach = 24f, HookSpeed = 19f;
        /// <summary>A dodge: a dash out of a guard. How quick, how long nothing can touch it, how soon it can strike again, and what it takes out of the breath.</summary>
        public const float DodgeSpeed = 7.4f, DodgeSafe = 0.24f, DodgeStrike = 0.26f, DodgeCost = 0.3f;

        // ---- fighting
        /// <summary>How long a guard lasts when nothing hits it, how soon it starts to come back, and how quickly.</summary>
        public const float GuardFor = 3f, GuardWait = 0.7f, GuardBack = 2.6f, GuardAngle = 105f;
        /// <summary>A block is a perfect parry this soon after the button went down, but not when it is hammered.</summary>
        public const float Parry = 0.17f, ParryAgain = 0.45f;
        public const float ParryStun = 1.25f, BreakStun = 1.3f, CatchStun = 0.95f, Downed = 0.95f, Safe = 0.5f;
        /// <summary>Two of the same kind of blow that meet stop each other. Early: how long before it would land one already counts.</summary>
        public const float ClashEarly = 0.07f, ClashStun = 0.3f, ClashPush = 4.2f;
        /// <summary>A heavy can be broken off with the guard until this much of the wind-up is over.</summary>
        public const float Feint = 0.6f;
        /// <summary>Hits that land one after the other: each makes the next heavy quicker and harder, up to three.</summary>
        public const int Flow = 3;
        public const float FlowFor = 1.1f, FlowWind = 0.2f;
        /// <summary>Nobody can be kept from moving for longer than this in one go.</summary>
        public const float MostHeld = 2f;
        /// <summary>So many clicks get them out of a stun, or out of a row of hits; and for how many seconds nothing stuns them after that.</summary>
        public const int Shakes = 4;
        public const float Firm = 2.5f;
        /// <summary>Before anybody has been noticed: from behind or above a blow kills (from how close, and how far round), from anywhere else it does this much more.</summary>
        public const float KillReach = 1.9f, KillAngle = 85f, DropFrom = 1.9f, KillTime = 1.15f, Ambush = 38f;
        /// <summary>
        /// Pointing at somebody, exactly, is noticing them: how wide a body is for that, and how much wider for each metre it is
        /// away (about one dot of the picture). Closer than Point a click is a blow first.
        /// </summary>
        public const float Wide = 0.28f, WideFar = 0.0045f, Point = 4f;
        /// <summary>When neither has had the other in view for this long, they have lost each other, and it all starts over.</summary>
        public const float Lose = 8f;

        static readonly Blow[] katana =
        {
            new Blow { Wind = 0.13f, Live = 0.08f, Rest = 0.2f, Reach = 2.05f, Arc = 68f, Damage = 6.5f, Stun = 0.38f, Push = 1.4f, Guard = 0.13f, Lunge = 0.75f, Hits = 1 },
            new Blow { Wind = 0.12f, Live = 0.08f, Rest = 0.2f, Reach = 2.05f, Arc = 68f, Damage = 6.5f, Stun = 0.38f, Push = 1.4f, Guard = 0.13f, Lunge = 0.75f, Hits = 1 },
            new Blow { Wind = 0.15f, Live = 0.09f, Rest = 0.26f, Reach = 2.1f, Arc = 60f, Damage = 9f, Stun = 0.46f, Push = 1.8f, Guard = 0.17f, Lunge = 0.9f, Hits = 1 },
        };
        static readonly Blow[] bo =
        {
            new Blow { Wind = 0.17f, Live = 0.1f, Rest = 0.23f, Reach = 2.9f, Arc = 74f, Damage = 8f, Stun = 0.46f, Push = 1.6f, Guard = 0.19f, Lunge = 0.6f, Hits = 1 },
            new Blow { Wind = 0.17f, Live = 0.1f, Rest = 0.23f, Reach = 2.9f, Arc = 74f, Damage = 8f, Stun = 0.46f, Push = 1.6f, Guard = 0.19f, Lunge = 0.6f, Hits = 1 },
            new Blow { Wind = 0.21f, Live = 0.1f, Rest = 0.28f, Reach = 3f, Arc = 30f, Damage = 11f, Stun = 0.52f, Push = 2.2f, Guard = 0.24f, Lunge = 0.7f, Hits = 1 },
        };
        static readonly Blow[] sai =
        {
            new Blow { Wind = 0.08f, Live = 0.06f, Rest = 0.17f, Reach = 1.55f, Arc = 48f, Damage = 3.5f, Stun = 0.36f, Push = 0.7f, Guard = 0.08f, Lunge = 0.6f, Hits = 1 },
            new Blow { Wind = 0.08f, Live = 0.06f, Rest = 0.17f, Reach = 1.55f, Arc = 48f, Damage = 3.5f, Stun = 0.36f, Push = 0.7f, Guard = 0.08f, Lunge = 0.6f, Hits = 1 },
            new Blow { Wind = 0.08f, Live = 0.06f, Rest = 0.17f, Reach = 1.55f, Arc = 48f, Damage = 3.5f, Stun = 0.36f, Push = 0.7f, Guard = 0.08f, Lunge = 0.6f, Hits = 1 },
            new Blow { Wind = 0.12f, Live = 0.08f, Rest = 0.26f, Reach = 1.65f, Arc = 45f, Damage = 6f, Stun = 0.4f, Push = 1.3f, Guard = 0.15f, Lunge = 0.8f, Hits = 1 },
        };
        static readonly Blow[] heavies =
        {
            // Katana: a thrust, longer than any of its cuts but narrow.
            new Blow { Wind = 0.34f, Live = 0.1f, Rest = 0.4f, Reach = 3.1f, Arc = 17f, Damage = 15f, Stun = 0.55f, Push = 4.5f, Guard = 0.42f, Lunge = 1.7f, Hits = 1 },
            // Bo: all the way round, three times.
            new Blow { Wind = 0.34f, Live = 0.54f, Rest = 0.38f, Reach = 2.9f, Arc = 180f, Damage = 8f, Stun = 0.36f, Push = 1.2f, Guard = 0.19f, Lunge = 1.1f, Hits = 3 },
            // Sai: caught between the prongs, then both of them home. See CatchFrom.
            new Blow { Wind = 0.32f, Live = 0.1f, Rest = 0.46f, Reach = 1.8f, Arc = 38f, Damage = 9f, Stun = 0.5f, Push = 4f, Guard = 0.34f, Lunge = 1.6f, Hits = 1 },
        };

        /// <summary>While the sai's heavy is being wound up, from here on, it catches any blade that comes at it.</summary>
        public const float CatchFrom = 0.08f;
        public const float HeavyPerFlow = 3f, DashDamage = 3f, DashLunge = 1.6f;

        /// <summary>How close a blow takes its owner to somebody: no closer than the weapon needs.</summary>
        public static float Near(Weapon w) => w == Weapon.Katana ? 1.3f : w == Weapon.Bo ? 1.55f : 1.05f;

        public static int Chain(Weapon w) => w == Weapon.Katana ? katana.Length : w == Weapon.Bo ? bo.Length : sai.Length;

        public static Blow Light(Weapon w, int step)
        {
            var all = w == Weapon.Katana ? katana : w == Weapon.Bo ? bo : sai;
            return all[step % all.Length];
        }

        /// <summary>flow: how many hits have just landed in a row.</summary>
        public static Blow Heavy(Weapon w, int flow)
        {
            var b = heavies[(int)w];
            b.Wind *= 1f - FlowWind * Mathf.Min(flow, Flow);
            b.Damage += HeavyPerFlow * Mathf.Min(flow, Flow) / b.Hits;
            return b;
        }

        // ---- abilities
        public const float BlinkReach = 13f;
        public const float SmokeFor = 7.5f, SmokeSize = 4.2f, SmokeGrow = 0.45f;
        public const float ShadowFor = 3.4f, ShadowSpeed = 9f;
        public static float Recharge(Ability a) => a == Ability.Blink ? 8f : a == Ability.Smoke ? 15f : 12f;

        // ---- tools
        public static int Carried(Tool t) => t == Tool.Kunai ? 5 : t == Tool.Caltrops ? 3 : t == Tool.Firecrackers ? 3 : t == Tool.Hook ? 1 : t == Tool.Blowpipe ? 3 : 2;
        /// <summary>Seconds until one more is at hand. 0: what is used is gone.</summary>
        public static float Refill(Tool t) => t == Tool.Kunai ? 7f : t == Tool.Hook ? 4.5f : t == Tool.Blowpipe ? 16f : 0f;
        public const float ThrowTime = 0.34f, ThrowAt = 0.14f, KunaiSpeed = 34f, KunaiDrop = 5f, KunaiDamage = 12f, KunaiHead = 20f;
        public const float DartSpeed = 30f, DartDrop = 3f, DartDamage = 3f, PoisonFor = 5f, PoisonRate = 2.4f, PoisonSlow = 0.72f;
        public const float SpikeSize = 1.7f, SpikeDamage = 8f, SpikeSlow = 0.45f, SpikeFor = 2.4f, SpikesLast = 60f;
        public const float FuseTime = 0.9f, BangFor = 2.6f, BangReach = 3f, BangDamage = 3f;
        public const float DoubleLasts = 45f;

        // ---- being noticed
        /// <summary>How far off somebody is heard. Sneaking makes no sound.</summary>
        public const float HearRun = 11f, HearDash = 19f, HearLand = 15f, HearLoud = 30f;
    }

    /// <summary>What a player presses, sampled for one step. Taps are true for one step only.</summary>
    public struct Pad
    {
        /// <summary>x = right, y = forward.</summary>
        public Vector2 Move;
        /// <summary>Degrees turned since the last step.</summary>
        public Vector2 Look;
        // Tapped.
        public bool Jump, Light, Heavy, Use, First, Second, Duck, Ability;
        // Held.
        public bool JumpHeld, Guard, Dash, Sneak, AbilityHeld;
        /// <summary>While choosing: what is chosen so far (Kit.Pack), and whether that is all.</summary>
        public int Kit;
        public bool Ready;
    }
}
