using Crash.Sim;
using UnityEngine;
using Pose = Crash.Sim.Pose;

namespace Crash
{
    /// <summary>Tells the shader whose eyes this camera is just before it draws: their own head is left out.</summary>
    public sealed class CrashEyes : MonoBehaviour
    {
        public int Player = -1;
        void OnPreRender() => CrashLook.Eyes(Player);
        void OnPostRender() => CrashLook.Eyes(-1);
    }

    /// <summary>
    /// Everything on screen but the HUD, drawn from a CrashState. The lab, the dummies and both fighters are models from
    /// Blender (see CrashLook); blood, foam and sparks are added here.
    /// </summary>
    public sealed class CrashView
    {
        /// <summary>One player's camera and what it has been through.</summary>
        sealed class Eye { public Camera Cam; public PostFx Post; public float Roll, Kick; }

        /// <summary>A dummy on its spring. It leans as far as `Lean` says, in radians, on the floor's x and z.</summary>
        sealed class Dummy
        {
            public Transform Foot, Sway;
            public CrashModel Body;
            public Vector2 Lean, Going, Was, Speed;
            public readonly Vector4[] At = new Vector4[CrashModel.MostWounds], Ways = new Vector4[CrashModel.MostWounds];
            public int Wounds;
        }

        static readonly Color Foam = new Color(0.95f, 0.86f, 0.6f, 0f), Red = new Color(0.42f, 0.015f, 0.012f), Spark = new Color(1f, 0.8f, 0.45f, 1.4f);
        /// <summary>The spring under a dummy's post, from between its feet.</summary>
        static readonly Vector3 Spring = new Vector3(0f, 0.085f, -0.24f);

        readonly Transform root;
        readonly Eye[] eyes = new Eye[2];
        readonly CrashPerson[] people = new CrashPerson[2];
        readonly CrashEase[] ease = { new CrashEase(), new CrashEase() };
        readonly Dummy[] dummies = new Dummy[Lab.Dummies.Length];
        readonly CrashModel[] plugs = new CrashModel[18];
        readonly Dropped[] plugFalls = new Dropped[18];
        readonly float[] drip = new float[2];
        readonly CrashModel sled;
        readonly CrashModel[] gates = new CrashModel[2], beacons = new CrashModel[4];
        readonly Light[] alarms = new Light[2];
        float spray;
        readonly CrashAudio audio;
        readonly CrashHud hud;
        int heard = -1, nextPlug;
        bool started, turned;
        float ownYaw, ownPitch;

        public Camera Camera(int player) => eyes[player].Cam;

        public CrashView(Transform root)
        {
            this.root = root;
            CrashLook.Prepare();
            Make.Atmosphere(new Color(0.55f, 0.56f, 0.57f), new Color(0.42f, 0.43f, 0.44f), new Color(0.3f, 0.3f, 0.3f), Color.black, 0f);
            // The panels are everywhere overhead; this one stands for all of them, so that people and dummies throw shadows.
            var sun = Make.Sun(root, new Color(1f, 0.98f, 0.95f), 0.8f, new Vector3(64f, 38f, 0f));
            sun.shadowStrength = 1f;
            sun.shadowBias = 0.02f;
            sun.shadowNormalBias = 0.25f;
            CrashLook.Add("Lab", root, building: true);

            for (int i = 0; i < dummies.Length; i++)
            {
                var d = Lab.Dummies[i];
                var foot = new GameObject("Dummy " + (i + 1)).transform;
                foot.SetParent(root, false);
                foot.localRotation = Quaternion.Euler(0f, d.Yaw, 0f);
                CrashLook.Add(d.Lap > 0f ? "Carriage" : "Stand", foot);
                var sway = new GameObject("Spring").transform;
                sway.SetParent(foot, false);
                sway.localPosition = Spring;
                var body = CrashLook.Add("Dummy", sway, -Spring).Tint(new Color(0.867f, 0.604f, 0.18f));
                var plate = CrashLook.Add("Numbers", body.Root, new Vector3(0f, 1.262f, 0.11f));
                for (int k = 0; k < dummies.Length; k++) plate.Show("N" + (k + 1), k == i);
                dummies[i] = new Dummy { Foot = foot, Sway = sway, Body = body, Was = d.At };
            }
            for (int i = 0; i < plugs.Length; i++)
            {
                plugs[i] = CrashLook.Add("Plug", root);
                plugs[i].Root.localScale = Vector3.one * Random.Range(0.8f, 1.7f);
                plugs[i].Shown = false;
                plugFalls[i] = new Dropped(plugs[i].Root, 0.008f, Random.rotation);
            }
            // The sled, and what's at either end of its rails.
            sled = CrashLook.Add("Sled", root, new Vector3(-Lab.SledPark, 0f, 0f), 90f);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                gates[i] = CrashLook.Add("Gate", root, new Vector3(side * Lab.Wide, 0f, 0f), -90f * side);
                for (int k = 0; k < 2; k++) beacons[i * 2 + k] = CrashLook.Add("Beacon", root, new Vector3(side * (Lab.Wide + 0.45f), 0f, k == 0 ? -0.87f : 0.87f));
                alarms[i] = Make.Lamp(root, new Vector3(side * (Lab.Wide + 0.1f), 1.3f, 0f), new Color(1f, 0.12f, 0.05f), 5f, 0f);
                alarms[i].enabled = false;
            }
            for (int i = 0; i < 2; i++)
            {
                people[i] = new CrashPerson(i, root, Make.PlayerColors[i]);
                eyes[i] = NewEye(i);
            }
            audio = new CrashAudio(root.gameObject);
            hud = new CrashHud(this);
        }

        static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;

        Eye NewEye(int player)
        {
            var cam = Make.Cam(root, Make.PlayerName(player) + "'s eyes", new Color(0.1f, 0.1f, 0.11f));
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 40f;
            cam.fieldOfView = Fov;
            cam.gameObject.AddComponent<PlayerView>().Player = player;
            cam.gameObject.AddComponent<CrashEyes>().Player = player;
            var post = cam.GetComponent<PostFx>();
            post.Set(Linear ? 0.5f : 0.3f, Linear ? 1f : 0.98f, 0.3f, 1.05f, 0.12f);
            post.Occlusion = 0.45f;
            post.Grain = Linear ? 0.03f : 0.2f;
            return new Eye { Cam = cam, Post = post };
        }
        const float Fov = 66f;

        // ---------------------------------------------------------------- every frame

        /// <summary>newest: online, the joiner's own last update, for turning without delay (see CrashStream). Otherwise null.</summary>
        public void Update(CrashState s, float dt, CrashState newest = null)
        {
            if (newest != null) Turn(s, newest.Fighters[1], dt);
            s.Stand();
            for (int i = 0; i < 2; i++) ease[i].Update(s.Fighters[i], s.Poses[i], s.Pace > 0f ? dt : 0f);
            started = true;
            while (heard < s.MomentCount)
            {
                if (heard < 0) { heard = s.Time < 1f ? 0 : s.MomentCount; continue; }
                heard = Mathf.Max(heard, s.MomentCount - CrashSim.Kept);
                var m = s.Moments[heard++ % CrashSim.Kept];
                React(s, m);
                audio.React(s, m);
                hud.React(s, m);
            }
            float moving = dt * (s.Pace > 0f ? 1f : 0f);
            Sway(s, moving);
            Sled(s, moving);
            for (int i = 0; i < 2; i++)
            {
                people[i].Update(s.Fighters[i], s.Poses[i], moving);
                Drip(s, i, moving);
                Look(s, i, dt);
            }
            for (int i = 0; i < plugs.Length; i++) if (plugs[i].Shown) plugFalls[i].Update(moving);
            audio.Update(s, dt);
        }

        /// <summary>
        /// The joiner's own turning, at once: where they point is the host's last word and what the mouse did since. Their
        /// view trails it here the way it does in the rules, and settles on what the host says.
        /// </summary>
        void Turn(CrashState s, Fighter said, float dt)
        {
            var f = s.Fighters[1];
            var since = NetSession.Instance != null ? NetSession.Instance.LookOffset : Vector2.zero;
            if (s.Outcome != 0) since = Vector2.zero;
            f.AimYaw = said.AimYaw + since.x;
            f.AimPitch = Mathf.Clamp(said.AimPitch + since.y, -Rules.LookDown, Rules.LookUp);
            if (!turned) { turned = true; ownYaw = said.Yaw; ownPitch = said.Pitch; }
            float settle = 1f - Mathf.Exp(-2f * dt), follow = 1f - Mathf.Exp(-Rules.Follow * dt);
            ownYaw = Mathf.LerpAngle(ownYaw, said.Yaw, settle);
            ownPitch = Mathf.Lerp(ownPitch, said.Pitch, settle);
            ownYaw += CrashSim.Trail(Mathf.DeltaAngle(ownYaw, f.AimYaw), Rules.SoftX, Rules.HardX, follow);
            ownPitch += CrashSim.Trail(f.AimPitch - ownPitch, Rules.SoftY, Rules.HardY, follow);
            f.Yaw = ownYaw;
            f.Pitch = ownPitch;
        }

        void Look(CrashState s, int who, float dt)
        {
            var e = eyes[who];
            var f = s.Fighters[who];
            var p = s.Poses[who];
            float phase = f.Stride, moving = Mathf.Clamp01(f.Going.magnitude / 0.9f);
            // Limping rolls the view onto the bad leg.
            float limp = (Mathf.Min(1f, f.LegR) * Mathf.Max(0f, Mathf.Cos(phase)) - Mathf.Min(1f, f.LegL) * Mathf.Max(0f, -Mathf.Cos(phase))) * moving;
            e.Roll = Mathf.Lerp(e.Roll, -limp * 3.2f - f.Lunge * f.KnifeHand * 1.2f, 1f - Mathf.Exp(-12f * dt));
            e.Kick = Mathf.Lerp(e.Kick, 0f, 1f - Mathf.Exp(-7f * dt));
            var turn = Quaternion.Euler(-f.Pitch + e.Kick, f.Yaw, e.Roll + e.Kick * 0.6f);
            if (f.Fall > 0f)
            {
                // Down they go, looking wherever the head does.
                const int head = (int)Bone.Head;
                turn = Quaternion.Slerp(turn, Quaternion.LookRotation(p.Pole[head], p.To[head] - p.From[head]), Mathf.SmoothStep(0f, 1f, f.Fall * 1.6f));
            }
            // A jab throws the head a long way forward; the view goes along with most of it.
            e.Cam.transform.localPosition = p.Eye - Geo.Heading(f.Yaw) * (0.12f * Mathf.Clamp01(f.Lunge) * (1f - Mathf.Clamp01(f.Fall * 2f)));
            e.Cam.transform.localRotation = turn;
            e.Cam.fieldOfView = Mathf.Lerp(e.Cam.fieldOfView, Fov + (f.Sprinting ? 5f : 0f) - 2f * Mathf.Max(0f, f.Lunge) - (f.Stage == Stage.Charge ? 4f * f.Charge : 0f), 1f - Mathf.Exp(-9f * dt));
            float weak = Mathf.InverseLerp(0.45f, 0.1f, f.Vitals);
            e.Post.Saturation = Mathf.Lerp(1.05f, 0.45f, weak);
            e.Post.Vignette = 0.3f + 0.25f * weak;
            e.Post.Fringe = 0.08f + 1.1f * f.Flinch + 0.25f * weak;
            e.Post.Rush = f.Sprinting ? 0.25f : 0f;
        }

        /// <summary>Whoever is hurt leaves a trail.</summary>
        void Drip(CrashState s, int who, float dt)
        {
            var f = s.Fighters[who];
            float hurt = f.ArmR + f.ArmL + f.LegR + f.LegL;
            if (hurt <= 0f || f.Going.magnitude < 0.3f || (drip[who] -= dt) > 0f) return;
            drip[who] = Mathf.Lerp(1.1f, 0.35f, hurt / 3f) * Random.Range(0.7f, 1.3f);
            var off = Random.insideUnitCircle * 0.16f;
            Fx.Stain(root, new Vector3(f.At.x + off.x, 0.004f, f.At.y + off.y), Red, Random.Range(0.012f, 0.032f), 40f);
        }

        void Sway(CrashState s, float dt)
        {
            for (int i = 0; i < dummies.Length; i++)
            {
                var d = dummies[i];
                Vector2 at = Lab.DummyAt(i, s.Time);
                d.Foot.localPosition = new Vector3(at.x, 0f, at.y);
                if (dt > 0f)
                {
                    // Riding a rail, it hangs back at the ends.
                    var speed = Vector2.ClampMagnitude((at - d.Was) / dt, 3f);
                    d.Going -= Vector2.ClampMagnitude(speed - d.Speed, 0.2f) * 0.5f;
                    d.Speed = speed;
                    d.Was = at;
                    for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.01f)
                    {
                        float step = Mathf.Min(left, 0.01f);
                        d.Going -= (d.Lean * 95f + d.Going * 2.1f) * step;
                        d.Lean += d.Going * step;
                    }
                    d.Lean = Vector2.ClampMagnitude(d.Lean, 0.35f);
                }
                float m = d.Lean.magnitude;
                var tip = m < 1e-4f ? Quaternion.identity : Quaternion.AngleAxis(m * Mathf.Rad2Deg, new Vector3(d.Lean.y, 0f, -d.Lean.x) / m);
                d.Sway.localRotation = Quaternion.Inverse(d.Foot.localRotation) * tip * d.Foot.localRotation;
            }
        }

        /// <summary>Everything about it follows from the time: see Lab.</summary>
        void Sled(CrashState s, float dt)
        {
            float at = Lab.SledAt(s.Time), down = Lab.Gates(s.Time);
            bool goes = Lab.SledGoes(s.Time) && s.Outcome == 0, comes = Lab.SledComes(s.Time) && s.Outcome == 0;
            sled.Root.localPosition = new Vector3(at, 0f, 0f);
            sled.Lamps(comes ? 1.7f : 0.2f);
            // The lamps turn, so each of them comes and goes.
            float beat = comes ? Mathf.Pow(0.5f + 0.5f * Mathf.Sin(s.Time * 15f), 2f) : 0f;
            for (int i = 0; i < 2; i++)
            {
                gates[i].Root.localPosition = new Vector3(i == 0 ? -Lab.Wide : Lab.Wide, -0.63f * down, 0f);
                for (int k = 0; k < 2; k++) beacons[i * 2 + k].Lamps(comes ? 0.25f + 2.2f * (k == 0 ? beat : 1f - beat) : 0.12f);
                alarms[i].enabled = comes;
                alarms[i].intensity = 0.5f + 1.3f * beat;
            }
            if (!goes || dt <= 0f || (spray -= dt) > 0f) return;
            spray = 0.03f;
            float way = Mathf.Sign(at - Lab.SledAt(s.Time - 0.02f));
            for (int k = -1; k <= 1; k += 2) Fx.Sparks(root, new Vector3(at - way * Lab.SledLong, 0.05f, k * 0.36f), Spark, 3, 2.4f, 0.03f, 0.4f);
            // The whole floor feels it, most of all next to it.
            for (int i = 0; i < 2; i++) Shake(i, 0.16f / (1f + (s.Fighters[i].At - new Vector2(at, 0f)).sqrMagnitude * 0.5f));
        }

        // ---------------------------------------------------------------- things that happen

        void Hole(int i, Vector3 at, Vector3 way, float time)
        {
            var d = dummies[i];
            var mine = Lab.Local(i, Lab.DummyAt(i, time), at);
            int n = d.Wounds++ % CrashModel.MostWounds;
            var turned = Quaternion.Euler(0f, -Lab.Dummies[i].Yaw, 0f) * way;
            d.At[n] = new Vector4(mine.x, mine.y, mine.z, Random.Range(0.017f, 0.026f));
            d.Ways[n] = turned;
            d.Body.Wounds(d.At, d.Ways, Mathf.Min(d.Wounds, CrashModel.MostWounds), Foam);
        }

        void Stuffing(Vector3 at, Vector3 away, int count)
        {
            for (int k = 0; k < count; k++)
            {
                int n = nextPlug++ % plugs.Length;
                plugs[n].Shown = true;
                plugs[n].Root.localPosition = at;
                plugFalls[n].Go(away * Random.Range(0.4f, 1.3f) + Vector3.up * Random.Range(0.2f, 1.2f) + Random.insideUnitSphere * 0.5f);
            }
        }

        void Shake(int who, float amount) => Fx.Shake(eyes[who].Cam, amount);

        void React(CrashState s, Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Stab:
                {
                    people[m.Who].Stab(s.Poses[m.Who], m.Bone, m.Spot, m.Way);
                    Fx.Burst(root, m.At, Red, 12, 1.7f, 0.011f, 0.5f, 10f, false, -m.Way * 1.4f);
                    for (int k = 0; k < 3; k++)
                    {
                        var off = Random.insideUnitCircle * 0.35f;
                        Fx.Stain(root, new Vector3(m.At.x - m.Way.x * 0.2f + off.x, 0.004f, m.At.z - m.Way.z * 0.2f + off.y), Red, Random.Range(0.02f, 0.06f), 40f);
                    }
                    eyes[m.Who].Kick -= m.What == (int)Part.Head ? 9f : 4f;
                    Shake(m.Who, 0.55f); Shake(1 - m.Who, 0.18f);
                    break;
                }
                case Happening.LimbLost:
                    Fx.Burst(root, m.At, Red, 16, 2f, 0.013f, 0.6f, 10f);
                    Shake(m.Who, 0.5f);
                    break;
                case Happening.Block:
                    Fx.Sparks(root, m.At, Spark, 9, 2.2f, 0.022f, 0.3f);
                    Fx.Flash(root, m.At - m.Way * 0.1f, new Color(1f, 0.8f, 0.5f), 1.6f, 1.1f, 0.12f);
                    Shake(m.Who, 0.32f); Shake(1 - m.Who, 0.3f);
                    break;
                case Happening.Parry:
                    Fx.Sparks(root, m.At, Spark, 26, 3.4f, 0.027f, 0.45f);
                    Fx.Flash(root, m.At, new Color(1f, 0.92f, 0.7f), 2.8f, 2.4f, 0.18f);
                    eyes[1 - m.Who].Kick += 5f;
                    Shake(m.Who, 0.25f); Shake(1 - m.Who, 0.6f);
                    break;
                case Happening.Stumble:
                    eyes[m.Who].Kick += 7f;
                    Shake(m.Who, 0.4f);
                    break;
                case Happening.SledHit:
                    Fx.Burst(root, m.At, Red, 18, 2.6f, 0.013f, 0.6f, 10f, false, m.Way * 2.5f);
                    Fx.Stain(root, new Vector3(m.At.x, 0.004f, m.At.z), Red, 0.07f, 40f);
                    eyes[m.Who].Kick -= 16f;
                    Shake(m.Who, 1.1f); Shake(1 - m.Who, 0.3f);
                    break;
                case Happening.SledStop:
                    Fx.Sparks(root, m.At, Spark, 22, 3.2f, 0.03f, 0.5f);
                    for (int i = 0; i < 2; i++) Shake(i, 0.3f);
                    break;
                case Happening.Clash: case Happening.Beat:
                    Fx.Sparks(root, m.At, Spark, m.Kind == Happening.Clash ? 18 : 10, 2.8f, 0.024f, 0.35f);
                    Fx.Flash(root, m.At, new Color(1f, 0.85f, 0.6f), 2.2f, 1.6f, 0.14f);
                    Shake(0, 0.35f); Shake(1, 0.35f);
                    break;
                case Happening.Thunk:
                    Hole(m.What, m.At, m.Way, s.Time);
                    Stuffing(m.At, -m.Way, 3);
                    dummies[m.What].Going += new Vector2(m.Way.x, m.Way.z) * Mathf.Lerp(0.5f, 1.5f, m.At.y / 1.6f);
                    Shake(m.Who, 0.12f);
                    break;
                case Happening.Bump:
                    dummies[m.What].Going += new Vector2(m.Way.x, m.Way.z) * 1.4f;
                    Shake(m.Who, 0.1f);
                    break;
                case Happening.ShieldBroken:
                    Fx.Sparks(root, m.At, Spark, 16, 2.6f, 0.026f, 0.45f);
                    Shake(m.Who, 0.7f);
                    break;
                case Happening.ShieldDropped: people[m.Who].DropShield(m.Way * 0.7f + Vector3.up * 0.8f); break;
                case Happening.Down:
                    people[m.Who].DropKnife(Geo.Heading(s.Fighters[m.Who].Yaw + 40f) * 0.9f + Vector3.up * 0.6f);
                    Shake(m.Who, 0.8f);
                    break;
            }
        }

        public void DrawHud(CrashState s) { if (started) hud.Draw(s); }
    }
}
